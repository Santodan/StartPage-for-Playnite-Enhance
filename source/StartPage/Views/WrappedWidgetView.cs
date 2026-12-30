using System;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using LandingPage.Settings;
using LandingPage.Utils;
using Playnite.SDK.Models;

namespace LandingPage.Views
{
    // Step 25.10 (owner request): Playnite Wrapped on the dashboard: this (or the last) week, month or year as Wrapped
    // calculates it: total time against the period before, sessions and days played, the longest session and the top games
    // with their share; a click opens Wrapped's story of the period or of a game.
    public sealed class WrappedWidgetView : UserControl
    {
        public static readonly DependencyProperty SettingsProperty = DependencyProperty.Register(nameof(Settings),typeof(WrappedWidgetSettings),typeof(WrappedWidgetView),
            new PropertyMetadata(null,(s,e) => ((WrappedWidgetView)s).SettingsChanged()));
        public WrappedWidgetSettings Settings { get => (WrappedWidgetSettings)GetValue(SettingsProperty); set => SetValue(SettingsProperty,value); }
        private WrappedWidgetSettings placeholder; private bool hadRealSettings;
        private void SettingsChanged() { if (!ReferenceEquals(Settings,placeholder)) hadRealSettings = true; else if (hadRealSettings) return; Attach(); }

        // Test hooks.
        public Func<string,bool,bool,Task<WrappedSummary>> SummarySource { get; set; } = WrappedBridge.LoadAsync;
        public Func<Guid,Game> FindGame { get; set; } = id => { try { return LandingPageExtension.Instance?.PlayniteApi?.Database?.Games?.Get(id); } catch (Exception) { return null; } };
        public Func<string,string> ResolvePath { get; set; } = path => { try { return string.IsNullOrEmpty(path) ? null : LandingPageExtension.Instance?.PlayniteApi?.Database?.GetFullFilePath(path) ?? path; } catch (Exception) { return null; } };
        public Func<object,bool> OpenPeriod { get; set; } = WrappedBridge.Open;
        public Func<Guid,bool> OpenGame { get; set; } = WrappedBridge.OpenGame;

        public WrappedSummary Summary { get; private set; }
        public TextBlock TitleText { get; } = new TextBlock { FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
        public TextBlock TotalText { get; } = new TextBlock { FontWeight = FontWeights.Bold };
        public TextBlock ComparisonText { get; } = new TextBlock { Opacity = .8, TextWrapping = TextWrapping.Wrap };
        public TextBlock RhythmText { get; } = new TextBlock { Opacity = .85, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,6,0,0) };
        public TextBlock LongestText { get; } = new TextBlock { Opacity = .85, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,2,0,0) };
        public StackPanel TopPanel { get; } = new StackPanel { Margin = new Thickness(0,10,0,0) };
        public Button OpenButton { get; } = new Button { Content = "Open Wrapped", Padding = new Thickness(12,4,12,4), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0,10,0,0) };
        public TextBlock MessageText { get; } = new TextBlock { TextWrapping = TextWrapping.Wrap, Opacity = .75, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Visibility = Visibility.Collapsed };
        private readonly StackPanel content = new StackPanel();
        private readonly DispatcherTimer refresh = new DispatcherTimer { Interval = TimeSpan.FromMinutes(5) };
        private WrappedWidgetSettings observed;
        private int request;

        public WrappedWidgetView()
        {
            DashboardGameFilter.Watch(this, Render);
            Controls.WidgetPalette.SetKeepImageColors(this,true); // the covers are pictures, not icons
            foreach (var text in new[] { TitleText, TotalText, ComparisonText, RhythmText, LongestText, MessageText }) text.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");
            foreach (var element in new FrameworkElement[] { TitleText, TotalText, ComparisonText, RhythmText, LongestText, TopPanel, OpenButton }) content.Children.Add(element);
            var root = new Grid { Margin = new Thickness(6) };
            root.Children.Add(new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
            root.Children.Add(MessageText);
            Content = root;
            OpenButton.Click += (s,e) => { if (!InEditMode()) OpenPeriod?.Invoke(Summary?.Period); };
            var gate = new Utils.RefreshGate(); refresh.Tick += (s,e) => { if (gate.Due()) Reload(); };
            Settings = placeholder = new WrappedWidgetSettings();
            SetBinding(SettingsProperty,new Binding("DataContext.GridNode.ViewProperties.WrappedSettings") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor,typeof(GridNodeView),1), FallbackValue = Settings, TargetNullValue = Settings });
            Utils.PageLife.Watch(this, () => { Attach(); refresh.Start(); },
                () => { refresh.Stop(); if (observed != null) observed.PropertyChanged -= Changed; observed = null; });
        }

        private void Attach()
        {
            if (observed != null) observed.PropertyChanged -= Changed;
            observed = IsLoaded ? Settings : null;
            if (observed != null) { observed.PropertyChanged += Changed; Reload(); }
        }

        private void Changed(object sender,PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(WrappedWidgetSettings.Period) || e.PropertyName == nameof(WrappedWidgetSettings.Which) || e.PropertyName == nameof(WrappedWidgetSettings.ExcludeHidden)) Reload();
            else Render();
        }

        // Asks Wrapped for the period in the background, then draws it.
        public Task Reload()
        {
            var options = Settings; if (options == null) return Task.CompletedTask;
            var ticket = ++request;
            if (Summary == null) Message("Reading Playnite Wrapped…");
            Task<WrappedSummary> load;
            try { load = SummarySource?.Invoke(options.Period.ToString(),options.Which == WrappedWhich.Previous,options.ExcludeHidden) ?? Task.FromResult<WrappedSummary>(null); }
            catch (Exception ex) { load = Task.FromResult(new WrappedSummary { Error = ex.Message }); }
            return load.ContinueWith(task => Dispatcher.BeginInvoke(new Action(() =>
            {
                if (ticket != request) return;
                Summary = task.Status == TaskStatus.RanToCompletion ? task.Result : new WrappedSummary { Error = task.Exception?.GetBaseException().Message };
                Render();
            })));
        }

        public void Render()
        {
            var options = Settings; var summary = Summary; if (options == null || summary == null) return;
            if (!string.IsNullOrEmpty(summary.Error)) { Message(summary.Error); return; }
            MessageText.Visibility = Visibility.Collapsed; content.Visibility = Visibility.Visible;
            TitleText.Text = (options.TitleFormat ?? string.Empty).Replace("{period}",PeriodName(summary,options)).Trim();
            TitleText.FontSize = options.TextSize + 2; TitleText.Visibility = string.IsNullOrEmpty(TitleText.Text) ? Visibility.Collapsed : Visibility.Visible;
            TotalText.Text = summary.HasData ? Hours(summary.Total) : "Nothing played yet"; TotalText.FontSize = summary.HasData ? options.TotalSize : options.TextSize + 4;
            ComparisonText.Text = Comparison(summary,options); ComparisonText.FontSize = options.TextSize;
            ComparisonText.Visibility = options.ShowComparison && !string.IsNullOrEmpty(ComparisonText.Text) ? Visibility.Visible : Visibility.Collapsed;
            RhythmText.Text = summary.Sessions + " session" + (summary.Sessions == 1 ? "" : "s") + "  ·  " + summary.ActiveDays + " day" + (summary.ActiveDays == 1 ? "" : "s") + " played" + (summary.Sessions > 0 ? "  ·  " + Hours(summary.Average) + " a session" : string.Empty);
            RhythmText.FontSize = options.TextSize; RhythmText.Visibility = options.ShowRhythm && summary.HasData ? Visibility.Visible : Visibility.Collapsed;
            var longestGame = summary.LongestGame.HasValue && DashboardGameFilter.Includes(summary.LongestGame.Value, DashboardGameFilter.Ignores(this)) ? FindGame?.Invoke(summary.LongestGame.Value) : null;
            LongestText.Text = summary.Longest > TimeSpan.Zero ? "Longest session: " + Hours(summary.Longest) + (longestGame != null ? " in " + longestGame.Name : string.Empty) : string.Empty;
            LongestText.FontSize = options.TextSize; LongestText.Visibility = options.ShowLongest && !string.IsNullOrEmpty(LongestText.Text) ? Visibility.Visible : Visibility.Collapsed;
            TopPanel.Children.Clear();
            var max = summary.Top.Count == 0 ? 0 : summary.Top.Max(item => item.Value.TotalSeconds);
            foreach (var item in summary.Top.Where(item => DashboardGameFilter.Includes(item.Key, DashboardGameFilter.Ignores(this))).Take(DashboardGameFilter.CountOr(options.TopCount))) TopPanel.Children.Add(Row(item.Key,item.Value,max,options,summary));
            TopPanel.Visibility = TopPanel.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            OpenButton.Visibility = options.ShowOpenButton ? Visibility.Visible : Visibility.Collapsed;
        }

        private FrameworkElement Row(Guid id,TimeSpan time,double max,WrappedWidgetSettings options,WrappedSummary summary)
        {
            var game = FindGame?.Invoke(id);
            var row = new Grid { Margin = new Thickness(0,0,0,6), Background = Brushes.Transparent, Cursor = options.GameClick == WrappedGameClick.Nothing ? null : Cursors.Hand };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1,GridUnitType.Star) });
            if (options.ShowCovers)
            {
                var cover = TrailerWidgetView.Load(ResolvePath?.Invoke(game?.CoverImage),200);
                if (cover != null) row.Children.Add(new Border { Child = new Image { Source = cover, Stretch = Stretch.UniformToFill }, Width = options.TextSize * 2.6, Height = options.TextSize * 3.5, CornerRadius = new CornerRadius(3), ClipToBounds = true, Margin = new Thickness(0,0,8,0) });
            }
            var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var line = new DockPanel();
            var hours = new TextBlock { Text = Hours(time), FontSize = options.TextSize, Opacity = .85, Margin = new Thickness(8,0,0,0) }; hours.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");
            DockPanel.SetDock(hours,Dock.Right); line.Children.Add(hours);
            var name = new TextBlock { Text = game?.Name ?? "Unknown game", FontSize = options.TextSize, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis }; name.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");
            line.Children.Add(name); texts.Children.Add(line);
            // Owner request: the shared progress look; the bar is the game's time against the top game's.
            texts.Children.Add(new Controls.ProgressGraphicHost { Look = options.ProgressLook, Value = time.TotalSeconds, Total = Math.Max(1,max), DefaultTemplate = "{percent}%", Margin = new Thickness(0,4,0,0) });
            Grid.SetColumn(texts,1); row.Children.Add(texts);
            row.MouseLeftButtonUp += (s,e) =>
            {
                if (InEditMode()) return;
                if (options.GameClick == WrappedGameClick.WrappedStory) OpenGame?.Invoke(id);
                else if (options.GameClick == WrappedGameClick.SelectInLibrary) { try { var api = LandingPageExtension.Instance?.PlayniteApi; api?.MainView.SwitchToLibraryView(); api?.MainView.SelectGame(id); } catch (Exception) { } }
            };
            return row;
        }

        private static string PeriodName(WrappedSummary summary,WrappedWidgetSettings options)
        {
            var culture = Utils.DisplayCulture.Current;
            switch (options.Period)
            {
                case WrappedPeriod.Week: return options.Which == WrappedWhich.Current ? "week" : "week of " + summary.Start.ToString("d MMM",culture);
                case WrappedPeriod.Month: return options.Which == WrappedWhich.Current ? "month" : summary.Start.ToString("MMMM yyyy",culture);
                default: return options.Which == WrappedWhich.Current ? "year" : summary.Start.Year.ToString(culture);
            }
        }

        private static string Comparison(WrappedSummary summary,WrappedWidgetSettings options)
        {
            if (!summary.Previous.HasValue || summary.Previous.Value <= TimeSpan.Zero) return summary.HasData ? "Nothing played the " + Unit(options) + " before" : string.Empty;
            var change = (summary.Total.TotalSeconds - summary.Previous.Value.TotalSeconds) / summary.Previous.Value.TotalSeconds * 100;
            return (change >= 0 ? "+" : "−") + Math.Abs(Math.Round(change)) + "% than the " + Unit(options) + " before (" + Hours(summary.Previous.Value) + ")";
        }

        private static string Unit(WrappedWidgetSettings options) => options.Period == WrappedPeriod.Week ? "week" : options.Period == WrappedPeriod.Month ? "month" : "year";

        public static string Hours(TimeSpan time)
        {
            var hours = (int)time.TotalHours;
            return hours == 0 ? time.Minutes + "m" : time.Minutes == 0 ? hours + "h" : hours + "h " + time.Minutes + "m";
        }

        private void Message(string text) { MessageText.Text = text; MessageText.FontSize = Settings?.TextSize ?? 14; MessageText.Visibility = Visibility.Visible; content.Visibility = Visibility.Collapsed; }

        private bool InEditMode()
        {
            DependencyObject parent = this;
            while (parent != null && !(parent is GridNodeView)) parent = VisualTreeHelper.GetParent(parent);
            return (parent as FrameworkElement)?.DataContext is ViewModels.Layout.GridNodeViewModel model && model.EditModeEnabled;
        }
    }
}
