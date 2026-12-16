using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using LandingPage.Models;
using LandingPage.Settings;
using LandingPage.Utils;
using Playnite.SDK.Models;

namespace LandingPage.Views
{
    // Step 25.10: HowLongToBeat times of a game (read from HowLongToBeat's data), with your playtime as progress.
    public sealed class HowLongToBeatWidgetView : ExtensionGameWidgetView<HowLongToBeatWidgetSettings>
    {
        // Test hook: the times of a game (HowLongToBeat's data by default).
        public Func<Game,HltbTimeKind,HltbTimes> TimesSource { get; set; } = (game,kind) => ExtensionData.HowLongToBeat(game?.Id ?? Guid.Empty,kind);
        public Func<bool> Installed { get; set; } = () => ExtensionCatalog.IsInstalled(ExtensionCatalog.HowLongToBeatId);
        public HltbTimes Times { get; private set; }
        public IReadOnlyList<string> ShownRows => rows;
        private readonly List<string> rows = new List<string>();

        public HowLongToBeatWidgetView() : base(nameof(Models.Layout.ViewProperties.HowLongToBeatSettings)) { }

        public static string Format(long seconds,HltbTimeFormat format)
        {
            if (seconds <= 0) return "--";
            var hours = seconds / 3600d;
            switch (format)
            {
                case HltbTimeFormat.Hours: return Math.Max(1,(int)Math.Round(hours)).ToString(CultureInfo.CurrentCulture) + " h";
                case HltbTimeFormat.HoursDecimal: return hours.ToString(hours < 10 ? "0.#" : "0",CultureInfo.CurrentCulture) + " h";
                default:
                    var whole = (int)(seconds / 3600); var minutes = (int)(seconds % 3600 / 60);
                    return whole == 0 ? minutes + "m" : minutes == 0 ? whole + "h" : whole + "h " + minutes + "m";
            }
        }

        protected override void Render(Game game)
        {
            Body.Children.Clear(); rows.Clear(); Times = null;
            var options = Settings; if (options == null) return;
            if (game == null) { ShowMessage(NoGameMessage); return; }
            Times = TimesSource?.Invoke(game,options.TimeKind);
            if (Times == null || Times.IsEmpty)
            {
                ShowMessage(Installed?.Invoke() == false ? "HowLongToBeat is not installed (or is turned off)." : options.EmptyText);
                return;
            }
            var playtime = (long)game.Playtime;
            var entries = new List<Tuple<string,long>>();
            void Add(bool show,string label,long value) { if (show && (value > 0 || !options.HideEmptyTimes)) entries.Add(Tuple.Create(label,value)); }
            Add(options.ShowMainStory,options.MainStoryLabel,Times.MainStory); Add(options.ShowMainExtra,options.MainExtraLabel,Times.MainExtra); Add(options.ShowCompletionist,options.CompletionistLabel,Times.Completionist);
            Add(options.ShowSolo,options.SoloLabel,Times.Solo); Add(options.ShowCoOp,options.CoOpLabel,Times.CoOp); Add(options.ShowVs,options.VsLabel,Times.Vs);
            if (entries.Count == 0) { ShowMessage(options.EmptyText); return; }
            HideMessage();
            var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4) };
            switch (options.Layout)
            {
                case HltbLayout.Compact:
                    var line = string.Join("  ·  ",entries.Select(entry => entry.Item1 + " " + Format(entry.Item2,options.TimeFormat)));
                    panel.Children.Add(Text(line,options.TextSize,false)); rows.Add(line);
                    break;
                case HltbLayout.Tiles:
                    var grid = new UniformGrid { Columns = Math.Min(options.TileColumns,entries.Count) };
                    foreach (var entry in entries)
                    {
                        var tile = new StackPanel { Margin = new Thickness(4) };
                        tile.Children.Add(Text(Format(entry.Item2,options.TimeFormat),options.TextSize + 6,true,TextAlignment.Center));
                        tile.Children.Add(Text(entry.Item1,options.TextSize - 2,false,TextAlignment.Center,.75));
                        if (options.ShowProgress && entry.Item2 > 0) tile.Children.Add(Bar(playtime,entry.Item2,options));
                        grid.Children.Add(tile); rows.Add(entry.Item1 + " " + Format(entry.Item2,options.TimeFormat));
                    }
                    panel.Children.Add(grid);
                    break;
                default:
                    foreach (var entry in entries)
                    {
                        var row = new Grid { Margin = new Thickness(0,3,0,3) };
                        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1,GridUnitType.Star) }); row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                        row.Children.Add(Text(entry.Item1,options.TextSize,false));
                        var value = entry.Item2 > 0 && options.ShowPercent && options.ShowProgress ? Format(entry.Item2,options.TimeFormat) + "  " + Percent(playtime,entry.Item2) : Format(entry.Item2,options.TimeFormat);
                        var time = Text(value,options.TextSize,true); Grid.SetColumn(time,1); row.Children.Add(time);
                        panel.Children.Add(row);
                        if (options.ShowProgress && entry.Item2 > 0) panel.Children.Add(Bar(playtime,entry.Item2,options));
                        rows.Add(entry.Item1 + " " + value);
                    }
                    break;
            }
            if (options.ShowPlaytime) panel.Children.Add(Text("You: " + (playtime > 0 ? Format(playtime,options.TimeFormat) : "not played yet"),options.TextSize - 1,false,TextAlignment.Left,.8,new Thickness(0,6,0,0)));
            var host = new Border { Child = panel, Background = Brushes.Transparent };
            if (options.OpenOnClick && !string.IsNullOrEmpty(Times.Url))
            {
                host.Cursor = Cursors.Hand; host.ToolTip = "Open on HowLongToBeat";
                var url = Times.Url;
                host.MouseLeftButtonUp += (s,e) => { if (InEditMode()) return; try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch (Exception ex) { LandingPageExtension.logger?.Warn(ex,"Opening HowLongToBeat failed."); } };
            }
            Body.Children.Add(new ScrollViewer { Content = host, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
        }

        private static string Percent(long playtime,long target) => Math.Min(999,(int)Math.Round(playtime * 100d / target)) + "%";

        // Owner request: the shared progress look (the bar, ring, gauge, segments... of the other widgets).
        private static FrameworkElement Bar(long playtime,long target,HowLongToBeatWidgetSettings options)
            => new Controls.ProgressGraphicHost { Look = options.ProgressLook, Value = Math.Min(playtime,target), Total = target, DefaultTemplate = "{percent}%", Margin = new Thickness(0,2,0,4) };

        private static TextBlock Text(string text,double size,bool bold,TextAlignment alignment = TextAlignment.Left,double opacity = 1,Thickness? margin = null)
        {
            var block = new TextBlock { Text = text, FontSize = Math.Max(8,size), FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, TextAlignment = alignment, Opacity = opacity, TextWrapping = TextWrapping.Wrap, Margin = margin ?? new Thickness(0) };
            block.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");
            return block;
        }
    }
}
