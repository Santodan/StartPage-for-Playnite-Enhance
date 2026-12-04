using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;
using LandingPage.Models;

namespace LandingPage.Views
{
    public class ShelfGameInfo : UserControl
    {
        public static readonly DependencyProperty ModelProperty = DependencyProperty.Register(
            nameof(Model), typeof(GameModel), typeof(ShelfGameInfo), new PropertyMetadata(null, Changed));
        public GameModel Model { get => (GameModel)GetValue(ModelProperty); set => SetValue(ModelProperty, value); }
        public static readonly DependencyProperty SettingsProperty = DependencyProperty.Register(
            nameof(Settings), typeof(ShelveProperties), typeof(ShelfGameInfo), new PropertyMetadata(null, Changed));
        public ShelveProperties Settings { get => (ShelveProperties)GetValue(SettingsProperty); set => SetValue(SettingsProperty, value); }
        public static readonly DependencyProperty IncludeTitleProperty = DependencyProperty.Register(
            nameof(IncludeTitle), typeof(bool), typeof(ShelfGameInfo), new PropertyMetadata(true, Changed));
        public bool IncludeTitle { get => (bool)GetValue(IncludeTitleProperty); set => SetValue(IncludeTitleProperty, value); }

        public static readonly DependencyProperty DefaultTitleVisibleProperty = DependencyProperty.Register(
            nameof(DefaultTitleVisible), typeof(bool), typeof(ShelfGameInfo), new PropertyMetadata(true, Changed));
        public bool DefaultTitleVisible { get => (bool)GetValue(DefaultTitleVisibleProperty); set => SetValue(DefaultTitleVisibleProperty, value); }

        // Optional host overrides separate font sizing from custom color selection.
        public double? TextSizeOverride { get; set; }
        public Brush TextBrushOverride { get; set; }

        private readonly StackPanel panel = new StackPanel();
        private GameModel observedModel;
        private Game observedGame;
        private ShelveProperties observedSettings;
        private LandingPageSettings globalSettings;
        private int generation;
        private readonly DispatcherTimer achievementTimer;

        public ShelfGameInfo()
        {
            Content = panel;
            achievementTimer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher) { Interval = TimeSpan.FromSeconds(10) };
            achievementTimer.Tick += (sender, args) => Refresh(true);
            Loaded += (sender, args) => Rebind();
            Unloaded += (sender, args) => { generation++; achievementTimer.Stop(); Unsubscribe(); };
        }

        private static void Changed(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            var view = (ShelfGameInfo)sender;
            if (view.IsLoaded) view.Rebind();
        }

        private void Rebind()
        {
            Unsubscribe();
            observedSettings = Settings;
            observedModel = Model;
            observedGame = Model?.Game;
            globalSettings = LandingPageExtension.Instance?.Settings;
            if (observedSettings != null) observedSettings.PropertyChanged += Updated;
            if (observedModel != null) observedModel.PropertyChanged += ModelUpdated;
            if (observedGame != null) observedGame.PropertyChanged += Updated;
            if (globalSettings != null) globalSettings.PropertyChanged += ProviderUpdated;
            Refresh();
        }

        private void ModelUpdated(object sender, PropertyChangedEventArgs args)
        {
            if (!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(new Action(() => { if (IsLoaded) Rebind(); })); return; }
            if (IsLoaded) Rebind();
        }
        private void Updated(object sender, PropertyChangedEventArgs args)
        {
            if (!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(new Action(() => { if (IsLoaded) Refresh(); })); return; }
            if (IsLoaded) Refresh();
        }
        private void ProviderUpdated(object sender, PropertyChangedEventArgs args)
        {
            if (args.PropertyName == nameof(LandingPageSettings.SelectedAchievementsProvider)) Updated(sender, args);
        }

        private void Unsubscribe()
        {
            if (observedSettings != null) observedSettings.PropertyChanged -= Updated;
            if (observedModel != null) observedModel.PropertyChanged -= ModelUpdated;
            if (observedGame != null) observedGame.PropertyChanged -= Updated;
            if (globalSettings != null) globalSettings.PropertyChanged -= ProviderUpdated;
            observedSettings = null; observedModel = null; observedGame = null; globalSettings = null;
        }

        private TextBlock AddText(string value, bool title = false, bool attach = true)
        {
            var text = new TextBlock { Text = value, TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(2, title ? 6 : Settings.InfoLineSpacing, 2, 0), ToolTip = value };
            text.SetResourceReference(StyleProperty, "BaseTextBlockStyle");
            text.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            if (!title) text.FontSize = 12;
            if (Settings.CustomizeMetadataText)
            {
                text.FontSize = title ? Settings.MetadataTitleSize : Settings.MetadataTextSize;
                text.FontWeight = (title ? Settings.MetadataTitleBold : Settings.MetadataTextBold) ? FontWeights.Bold : FontWeights.Normal;
                text.FontStyle = Settings.MetadataItalic ? FontStyles.Italic : FontStyles.Normal;
                text.TextAlignment = Settings.MetadataTextAlignment;
                text.TextWrapping = Settings.MetadataWrap ? TextWrapping.Wrap : TextWrapping.NoWrap;
                text.Foreground = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)
                    System.Windows.Media.ColorConverter.ConvertFromString(title ? Settings.MetadataTitleColor : Settings.MetadataTextColor));
            }
            if (!title && TextSizeOverride.HasValue) text.FontSize = TextSizeOverride.Value;
            if (!title && TextBrushOverride != null) text.Foreground = TextBrushOverride;
            if (attach) panel.Children.Add(text);
            Visibility = Visibility.Visible;
            return text;
        }

        private void AddPlatforms(IEnumerable<Platform> platforms)
        {
            if (!Settings.ShowPlatformIcons)
            {
                if (Settings.ShowPlatform) AddText(ShelveProperties.JoinNames(platforms.Select(p => p.Name), Settings.InfoListLimit));
                return;
            }
            var row = new WrapPanel { Margin = new Thickness(2, 2, 2, 0) };
            if (Settings.CustomizeMetadataText)
                row.HorizontalAlignment = Settings.MetadataTextAlignment == TextAlignment.Center ? HorizontalAlignment.Center
                    : Settings.MetadataTextAlignment == TextAlignment.Right ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            foreach (var platform in platforms)
            {
                ImageSource source = null;
                if (!string.IsNullOrWhiteSpace(platform.Icon))
                {
                    try
                    {
                        source = new Converters.UriToBitmapImageConverter().Convert(platform.Icon, typeof(ImageSource), null,
                            CultureInfo.CurrentCulture) as ImageSource;
                    }
                    catch (Exception ex) { LandingPageExtension.logger.Debug(ex, "Unable to load a platform metadata icon."); }
                }
                var entry = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 8, 2), ToolTip = platform.Name };
                if (source != null) entry.Children.Add(new Image { Source = source, Width = Settings.MetadataIconSize,
                    Height = Settings.MetadataIconSize, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, Settings.ShowPlatform ? 4 : 0, 0), ToolTip = platform.Name });
                if (Settings.ShowPlatform || source == null)
                {
                    var label = AddText(platform.Name, attach: false);
                    label.Margin = new Thickness(0);
                    label.VerticalAlignment = VerticalAlignment.Center;
                    entry.Children.Add(label);
                }
                row.Children.Add(entry);
            }
            if (row.Children.Count > 0) { panel.Children.Add(row); Visibility = Visibility.Visible; }
        }

        // Step 25.2 follow-up: the info lines in the shelf's order, then laid out one per line (the earlier card), in a row
        // with a separator, or as chips. Each line is rendered into the panel and then picked up as one item.
        private void BuildInfo(Game game, ShelveProperties settings, ShelfAchievementProgress progress)
        {
            string Label(string label, string value) => settings.ShowInfoLabels ? label + ": " + value : value;
            string Names<T>(IEnumerable<T> list) where T : DatabaseObject => ShelveProperties.JoinNames(list?.Where(entry => entry != null).Select(entry => entry.Name), settings.InfoListLimit);
            var now = DateTime.Now;
            var items = new List<List<UIElement>>();
            foreach (var key in ShelveProperties.NormalizeInfoOrder(settings.InfoOrder))
            {
                var before = panel.Children.Count;
                switch (key)
                {
                    case "Playtime": if (settings.ShowPlaytime) AddText(Label("Playtime", ShelveProperties.FormatPlaytime(game.Playtime, settings.PlaytimeFormat))); break;
                    case "LastPlayed": if (settings.ShowLastPlayed) AddText(Label("Last played", ShelveProperties.FormatDate(game.LastActivity, settings.InfoDateFormat, now) ?? "Never")); break;
                    case "PlayCount": if (settings.ShowPlayCount) AddText(Label("Played", string.Format(CultureInfo.CurrentCulture, game.PlayCount == 1 ? "{0} time" : "{0} times", game.PlayCount))); break;
                    case "DateAdded": if (settings.ShowDateAdded && game.Added.HasValue) AddText(Label("Added", ShelveProperties.FormatDate(game.Added, settings.InfoDateFormat, now))); break;
                    case "ReleaseYear": if (settings.ShowReleaseYear && game.ReleaseDate.HasValue) AddText(Label("Released", game.ReleaseDate.Value.Year.ToString(CultureInfo.CurrentCulture))); break;
                    case "CompletionStatus": if (settings.ShowCompletionStatus && !string.IsNullOrWhiteSpace(game.CompletionStatus?.Name)) AddText(Label("Status", game.CompletionStatus.Name)); break;
                    case "UserScore": if (settings.ShowUserScore && game.UserScore.HasValue) AddText(Label("User score", game.UserScore.Value.ToString(CultureInfo.CurrentCulture))); break;
                    case "CriticScore": if (settings.ShowCriticScore && game.CriticScore.HasValue) AddText(Label("Critic score", game.CriticScore.Value.ToString(CultureInfo.CurrentCulture))); break;
                    case "CommunityScore": if (settings.ShowCommunityScore && game.CommunityScore.HasValue) AddText(Label("Community score", game.CommunityScore.Value.ToString(CultureInfo.CurrentCulture))); break;
                    case "Genres": if (settings.ShowGenres && game.Genres?.Any() == true) AddText(Label("Genres", Names(game.Genres))); break;
                    case "Developers": if (settings.ShowDevelopers && game.Developers?.Any() == true) AddText(Label("Developer", Names(game.Developers))); break;
                    case "Publishers": if (settings.ShowPublishers && game.Publishers?.Any() == true) AddText(Label("Publisher", Names(game.Publishers))); break;
                    case "Source": if (settings.ShowSource || settings.ShowSourceIcon) AddSource(game); break;
                    case "Platforms": if ((settings.ShowPlatform || settings.ShowPlatformIcons) && game.Platforms?.Any() == true) AddPlatforms(game.Platforms); break;
                    case "Favorite": if (settings.ShowFavoriteBadge && game.Favorite && !string.IsNullOrWhiteSpace(settings.FavoriteText)) AddText(settings.FavoriteText); break;
                    case "Installation":
                        if (settings.ShowInstallationStatus && (settings.InstallationDisplay == ShelfInstallationDisplay.Both
                            || (settings.InstallationDisplay == ShelfInstallationDisplay.OnlyInstalled) == game.IsInstalled))
                        { var text = game.IsInstalled ? settings.InstalledText : settings.NotInstalledText; if (!string.IsNullOrWhiteSpace(text)) AddText(text); }
                        break;
                    case "Achievements": if (progress != null && ShowsAchievementProgress(settings, progress.Unlocked, progress.Total)) AddAchievementProgress(progress); break;
                }
                if (panel.Children.Count == before) continue;
                var item = new List<UIElement>();
                while (panel.Children.Count > before) { var child = panel.Children[before]; panel.Children.RemoveAt(before); item.Add(child); }
                items.Add(item);
            }
            if (settings.InfoLayout == ShelfInfoLayout.Lines || items.Count == 0)
            {
                foreach (var element in items.SelectMany(item => item)) panel.Children.Add(element);
            }
            else
            {
                // Row or chips: text lines and icon rows flow side by side; the achievement progress (several parts) stays a block.
                var flow = new WrapPanel { Margin = new Thickness(2, settings.InfoLineSpacing, 2, 0) };
                if (settings.CustomizeMetadataText)
                    flow.HorizontalAlignment = settings.MetadataTextAlignment == TextAlignment.Center ? HorizontalAlignment.Center
                        : settings.MetadataTextAlignment == TextAlignment.Right ? HorizontalAlignment.Right : HorizontalAlignment.Left;
                var chips = settings.InfoLayout == ShelfInfoLayout.Chips;
                Brush chipBrush = null;
                if (chips) { try { chipBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(settings.InfoChipColor)); chipBrush.Freeze(); } catch (Exception) { } }
                var blocks = new List<UIElement>();
                foreach (var item in items)
                {
                    if (item.Count != 1) { blocks.AddRange(item); continue; }
                    var element = item[0];
                    if (element is FrameworkElement framework) { framework.Margin = new Thickness(0); framework.VerticalAlignment = VerticalAlignment.Center; }
                    if (element is TextBlock text) text.TextWrapping = TextWrapping.NoWrap;
                    if (chips)
                    {
                        flow.Children.Add(new Border { Child = element, Background = chipBrush, CornerRadius = new CornerRadius(settings.InfoChipCornerRadius),
                            Padding = new Thickness(6, 1, 6, 2), Margin = new Thickness(0, 0, 4, 4) });
                    }
                    else
                    {
                        if (flow.Children.Count > 0 && !string.IsNullOrEmpty(settings.InfoSeparator))
                        {
                            var separator = AddText(settings.InfoSeparator, attach: false); separator.Margin = new Thickness(0); separator.ToolTip = null;
                            separator.VerticalAlignment = VerticalAlignment.Center; separator.Opacity = 0.7; separator.TextWrapping = TextWrapping.NoWrap;
                            flow.Children.Add(separator);
                        }
                        flow.Children.Add(element);
                    }
                }
                if (flow.Children.Count > 0) panel.Children.Add(flow);
                foreach (var block in blocks) panel.Children.Add(block);
            }
            Effect = settings.InfoTextShadow ? new System.Windows.Media.Effects.DropShadowEffect { ShadowDepth = 1, BlurRadius = 4, Color = Colors.Black, Opacity = settings.InfoShadowOpacity } : null;
            if (panel.Children.Count > 0) Visibility = Visibility.Visible;
        }

        // Games without achievements show nothing; the shelf can also hide 0% or completed games' progress.
        internal static bool ShowsAchievementProgress(ShelveProperties settings, int unlocked, int total)
            => total > 0 && !(settings.AchievementHideWhenNone && unlocked <= 0) && !(settings.AchievementHideWhenComplete && unlocked >= total);

        // Trophy outline shared by every achievement style.
        private const string TrophyData = "M4,2 L16,2 16,7 C16,11 13,14 10,14 C7,14 4,11 4,7 Z M4,4 L1,4 1,7 C1,10 3,11 6,11 L6,9 C4,9 3,8 3,6 L4,6 Z M16,4 L19,4 19,7 C19,10 17,11 14,11 L14,9 C16,9 17,8 17,6 L16,6 Z M9,14 L11,14 11,17 15,17 15,19 5,19 5,17 9,17 Z";

        // Step 25.2 follow-up: text from a template, a bar (theme or custom colors, height, corners, width, position) or a
        // ring, a trophy, a different text/color when complete, and hiding at 0% or 100%. Defaults draw the earlier line and bar.
        private void AddAchievementProgress(ShelfAchievementProgress progress)
        {
            var s = Settings;
            var complete = progress.Total > 0 && progress.Unlocked >= progress.Total;
            var percentage = progress.Total > 0 ? 100d * progress.Unlocked / progress.Total : 0;
            var style = s.AchievementStyle;
            // The newer types (segments, dots, line, blocks, gauge, stars) show the text too unless "Hide the text" is on.
            var newType = style >= ShelfAchievementStyle.Segments;
            var showText = newType ? !s.AchievementHideText : style != ShelfAchievementStyle.BarOnly && style != ShelfAchievementStyle.Ring;
            var showBar = style == ShelfAchievementStyle.TextAndBar || style == ShelfAchievementStyle.BarOnly;
            var showRing = style == ShelfAchievementStyle.Ring || style == ShelfAchievementStyle.RingAndText;
            var template = complete && !string.IsNullOrWhiteSpace(s.AchievementCompleteTemplate) ? s.AchievementCompleteTemplate
                : string.IsNullOrWhiteSpace(s.AchievementTextTemplate) ? ShelveProperties.DefaultAchievementTemplate : s.AchievementTextTemplate;
            var text = ShelveProperties.FormatAchievementText(template, progress.Unlocked, progress.Total);
            var highlight = complete && s.AchievementHighlightComplete ? BrushFrom(s.AchievementCompleteColor) : null;
            var fill = highlight ?? (s.AchievementCustomColors ? BrushFrom(s.AchievementBarColor) : null);
            var tooltip = ShelveProperties.FormatAchievementText(ShelveProperties.DefaultAchievementTemplate, progress.Unlocked, progress.Total);

            TextBlock label = null;
            if (showText)
            {
                label = AddText(text, attach: false);
                label.ToolTip = tooltip;
                if (s.AchievementTextSize > 0) label.FontSize = s.AchievementTextSize;
                if (s.AchievementTextBold) label.FontWeight = FontWeights.Bold;
                if (highlight != null) label.Foreground = highlight;
                else if (s.AchievementCustomTextColor) label.Foreground = BrushFrom(s.AchievementTextColor);
            }
            var trophy = s.ShowAchievementTrophy && (!s.AchievementTrophyOnlyComplete || complete) ? Trophy(label, highlight) : null;

            FrameworkElement ring = showRing ? Ring(percentage, fill, complete)
                : style == ShelfAchievementStyle.Gauge ? Gauge(percentage, fill, complete)
                : style == ShelfAchievementStyle.Stars ? Stars(percentage, fill) : null;
            FrameworkElement bar = showBar ? Bar(percentage, fill)
                : style == ShelfAchievementStyle.Segments ? Segments(percentage, fill, false)
                : style == ShelfAchievementStyle.Dots ? Segments(percentage, fill, true)
                : style == ShelfAchievementStyle.Line ? Line(percentage, fill)
                : style == ShelfAchievementStyle.PerAchievement ? Blocks(progress.Unlocked, progress.Total, fill) : null;
            if (ring != null) Animate(ring, false, complete);
            if (bar != null) Animate(bar, true, complete);

            // Rings, gauges and stars shrink (never grow) to fit a card narrower than they are.
            if (ring != null) ring = new Viewbox { Child = ring, StretchDirection = StretchDirection.DownOnly, Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
            var barBeside = bar != null && label != null && s.AchievementBarPosition == ShelfAchievementBarPosition.BesideText;
            Panel line;
            if (barBeside)
            {
                // Text with the bar filling the rest of the line.
                var dock = new DockPanel { Margin = new Thickness(2, 2, 2, 0), ToolTip = tooltip, LastChildFill = true };
                if (trophy != null) { DockPanel.SetDock(trophy, Dock.Left); dock.Children.Add(trophy); }
                if (ring != null) { DockPanel.SetDock(ring, Dock.Left); dock.Children.Add(ring); }
                label.Margin = new Thickness(0, 0, 6, 0); label.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(label, Dock.Left); dock.Children.Add(label);
                bar.VerticalAlignment = VerticalAlignment.Center; bar.Margin = new Thickness(0); dock.Children.Add(bar);
                line = dock;
            }
            else
            {
                // Trophy, graphic and text side by side while they fit; otherwise the text moves to the next row at full width
                // (beside a wide graphic on a narrow card it used to wrap one letter per line).
                var wrap = new WrapPanel { Margin = new Thickness(2, 2, 2, 0), ToolTip = tooltip };
                if (trophy != null) wrap.Children.Add(trophy);
                if (ring != null) wrap.Children.Add(ring);
                if (label != null) { label.Margin = new Thickness(0); label.VerticalAlignment = VerticalAlignment.Center; wrap.Children.Add(label); }
                line = wrap;
            }
            var hasLine = line.Children.Count > 0;
            var barAbove = bar != null && !barBeside && s.AchievementBarPosition == ShelfAchievementBarPosition.AboveText && hasLine;
            if (barAbove) panel.Children.Add(bar);
            if (hasLine) panel.Children.Add(line);
            if (bar != null && !barBeside && !barAbove) panel.Children.Add(bar);
            Visibility = Visibility.Visible;
        }

        private static Brush BrushFrom(string color)
        {
            try { var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)); brush.Freeze(); return brush; }
            catch (Exception) { return null; }
        }

        private FrameworkElement Trophy(TextBlock label, Brush highlight)
        {
            var size = Settings.AchievementTrophySize > 0 ? Settings.AchievementTrophySize : Settings.MetadataIconSize;
            var trophy = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(TrophyData), Width = size, Height = size, Stretch = Stretch.Uniform,
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 5, 0)
            };
            if (highlight != null) trophy.Fill = highlight;
            else if (label != null) trophy.SetBinding(Shape.FillProperty, new Binding(nameof(TextBlock.Foreground)) { Source = label });
            else trophy.SetResourceReference(Shape.FillProperty, "TextBrush");
            return trophy;
        }

        // The earlier theme ProgressBar unless custom colors, a highlight, rounded corners or a fixed width are chosen.
        private FrameworkElement Bar(double percentage, Brush fill)
        {
            var s = Settings;
            var width = s.AchievementBarWidth > 0 ? s.AchievementBarWidth : double.NaN;
            if (fill == null && !s.AchievementCustomColors && s.AchievementBarCornerRadius <= 0 && s.AchievementFill == ShelfAchievementFill.Solid
                && !s.AchievementPercentInBar && !s.AchievementTrackBorder)
                return new ProgressBar { Minimum = 0, Maximum = 100, Value = percentage, Height = s.AchievementBarHeight, Width = width,
                    HorizontalAlignment = double.IsNaN(width) ? HorizontalAlignment.Stretch : HorizontalAlignment.Left,
                    Margin = new Thickness(2, 3, 2, 2), IsHitTestVisible = false };
            var radius = new CornerRadius(Math.Min(s.AchievementBarCornerRadius, s.AchievementBarHeight / 2));
            var track = new Border { Height = s.AchievementBarHeight, Width = width, CornerRadius = radius, Margin = new Thickness(2, 3, 2, 2),
                HorizontalAlignment = double.IsNaN(width) ? HorizontalAlignment.Stretch : HorizontalAlignment.Left, IsHitTestVisible = false };
            if (s.AchievementCustomColors) track.Background = BrushFrom(s.AchievementTrackColor);
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0, percentage), GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0, 100 - percentage), GridUnitType.Star) });
            var bar = FillPart(fill, radius);
            grid.Children.Add(bar);
            if (s.AchievementTrackBorder) { track.BorderThickness = new Thickness(1); track.BorderBrush = TrackOutline(); }
            if (s.AchievementPercentInBar && s.AchievementBarHeight >= 8)
            {
                var value = new TextBlock { Text = Math.Floor(percentage).ToString("0", CultureInfo.CurrentCulture) + "%", FontSize = Math.Max(7, s.AchievementBarHeight * 0.72),
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Foreground = Brushes.White,
                    Effect = new System.Windows.Media.Effects.DropShadowEffect { ShadowDepth = 0, BlurRadius = 3, Opacity = 0.9 } };
                Grid.SetColumnSpan(value, 2); grid.Children.Add(value);
            }
            if (!s.AchievementCustomColors)
            {
                // Theme colors: a faint track drawn from the text color behind the fill.
                var faint = new Border { CornerRadius = radius, Opacity = 0.2 }; faint.SetResourceReference(Border.BackgroundProperty, "TextBrush");
                Grid.SetColumnSpan(faint, 2); grid.Children.Insert(0, faint);
            }
            track.Child = grid;
            return track;
        }

        // ---- Shared look of the progress fill: base color, fill effect, track and animations. ----
        private Brush BaseFill(Brush fill)
        {
            if (fill != null) return fill;
            return TryFindResource("GlyphBrush") as Brush ?? Brushes.SteelBlue;
        }

        private static Color ColorOf(Brush brush) => brush is SolidColorBrush solid ? solid.Color : Colors.SteelBlue;

        // The fill effect as a brush (solid, gradient, stripes); glossy and glow are added by FillPart.
        private Brush EffectBrush(Brush fill)
        {
            var s = Settings; var baseBrush = BaseFill(fill);
            switch (s.AchievementFill)
            {
                case ShelfAchievementFill.Gradient:
                    var second = BrushFrom(s.AchievementGradientColor) as SolidColorBrush;
                    var gradient = new LinearGradientBrush(ColorOf(baseBrush), second?.Color ?? Colors.White, 0); gradient.Freeze(); return gradient;
                case ShelfAchievementFill.Stripes:
                    var color = ColorOf(baseBrush); var light = Color.FromArgb(color.A, (byte)Math.Min(255, color.R + 60), (byte)Math.Min(255, color.G + 60), (byte)Math.Min(255, color.B + 60));
                    var group = new DrawingGroup();
                    group.Children.Add(new GeometryDrawing(new SolidColorBrush(color), null, new RectangleGeometry(new Rect(0, 0, 8, 8))));
                    group.Children.Add(new GeometryDrawing(new SolidColorBrush(light), null, Geometry.Parse("M0,8 L8,0 L8,4 L4,8 Z M0,0 L0,4 L4,0 Z")));
                    var stripes = new DrawingBrush(group) { TileMode = TileMode.Tile, Viewport = new Rect(0, 0, 8, 8), ViewportUnits = BrushMappingMode.Absolute, Stretch = Stretch.None };
                    stripes.Freeze(); return stripes;
                default: return baseBrush;
            }
        }

        private Border FillPart(Brush fill, CornerRadius radius)
        {
            var s = Settings;
            var part = new Border { CornerRadius = radius, Background = EffectBrush(fill) };
            if (s.AchievementFill == ShelfAchievementFill.Glossy)
            {
                var shine = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
                shine.GradientStops.Add(new GradientStop(Color.FromArgb(120, 255, 255, 255), 0)); shine.GradientStops.Add(new GradientStop(Color.FromArgb(30, 255, 255, 255), 0.5));
                shine.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 0.51)); shine.Freeze();
                part.Child = new Border { CornerRadius = radius, Background = shine };
            }
            if (s.AchievementFill == ShelfAchievementFill.Glow)
                part.Effect = new System.Windows.Media.Effects.DropShadowEffect { ShadowDepth = 0, BlurRadius = 8, Opacity = 0.9, Color = ColorOf(BaseFill(fill)) };
            return part;
        }

        private Brush TrackBrush()
        {
            if (Settings.AchievementCustomColors) return BrushFrom(Settings.AchievementTrackColor);
            var text = TryFindResource("TextBrush") as SolidColorBrush;
            var color = text?.Color ?? Colors.White;
            var brush = new SolidColorBrush(Color.FromArgb(51, color.R, color.G, color.B)); brush.Freeze(); return brush;
        }

        private Brush TrackOutline()
        {
            var color = (TryFindResource("TextBrush") as SolidColorBrush)?.Color ?? Colors.White;
            var brush = new SolidColorBrush(Color.FromArgb(110, color.R, color.G, color.B)); brush.Freeze(); return brush;
        }

        // A bar cut into blocks (or a row of dots); the block that is partly reached is drawn partly filled.
        private FrameworkElement Segments(double percentage, Brush fill, bool dots)
        {
            var s = Settings; var count = s.AchievementSegments; var gap = s.AchievementSegmentGap;
            var height = dots ? Math.Max(6, s.AchievementBarHeight * 1.6) : s.AchievementBarHeight;
            var reached = percentage / 100 * count;
            var row = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Columns = count, Margin = new Thickness(2, 3, 2, 2), IsHitTestVisible = false,
                Height = height, HorizontalAlignment = HorizontalAlignment.Stretch };
            if (s.AchievementBarWidth > 0) { row.Width = s.AchievementBarWidth; row.HorizontalAlignment = HorizontalAlignment.Left; }
            else if (dots) { row.Width = count * (height + gap); row.HorizontalAlignment = HorizontalAlignment.Left; }
            var radius = new CornerRadius(dots ? height / 2 : Math.Min(s.AchievementBarCornerRadius, height / 2));
            for (var i = 0; i < count; ++i)
            {
                var amount = Math.Max(0, Math.Min(1, reached - i));
                var cell = new Grid { Margin = new Thickness(0, 0, i < count - 1 ? gap : 0, 0) };
                if (dots) { cell.Width = height; cell.HorizontalAlignment = HorizontalAlignment.Left; }
                var trackCell = new Border { CornerRadius = radius, Background = TrackBrush(),
                    BorderThickness = new Thickness(s.AchievementTrackBorder ? 1 : 0), BorderBrush = s.AchievementTrackBorder ? TrackOutline() : null };
                cell.Children.Add(trackCell);
                if (amount > 0)
                {
                    var part = FillPart(fill, radius);
                    if (dots || amount >= 1) { if (dots) part.Opacity = amount; cell.Children.Add(part); }
                    else
                    {
                        // Partly reached: the fill covers that share of the block.
                        cell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(amount, GridUnitType.Star) });
                        cell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - amount, GridUnitType.Star) });
                        Grid.SetColumnSpan(trackCell, 2); cell.Children.Add(part);
                    }
                }
                row.Children.Add(cell);
            }
            return row;
        }

        // A thin line with a round marker where the progress has reached.
        private FrameworkElement Line(double percentage, Brush fill)
        {
            var s = Settings; var marker = Math.Max(8, s.AchievementBarHeight * 2); var thickness = Math.Max(2, s.AchievementBarHeight / 2.5);
            var grid = new Grid { Height = marker, Margin = new Thickness(2 + marker / 2, 3, 2 + marker / 2, 2), IsHitTestVisible = false };
            if (s.AchievementBarWidth > 0) { grid.Width = s.AchievementBarWidth; grid.HorizontalAlignment = HorizontalAlignment.Left; }
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0001, percentage), GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0001, 100 - percentage), GridUnitType.Star) });
            var track = new Border { Height = thickness, CornerRadius = new CornerRadius(thickness / 2), Background = TrackBrush(), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumnSpan(track, 2); grid.Children.Add(track);
            var line = FillPart(fill, new CornerRadius(thickness / 2)); line.Height = thickness; line.VerticalAlignment = VerticalAlignment.Center;
            grid.Children.Add(line);
            var dot = new System.Windows.Shapes.Ellipse { Width = marker, Height = marker, Fill = EffectBrush(fill), HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 0, -marker / 2, 0), Stroke = Brushes.White, StrokeThickness = Math.Max(1, marker / 8) };
            if (s.AchievementFill == ShelfAchievementFill.Glow) dot.Effect = new System.Windows.Media.Effects.DropShadowEffect { ShadowDepth = 0, BlurRadius = 8, Color = ColorOf(BaseFill(fill)) };
            grid.Children.Add(dot);
            return grid;
        }

        // One small square per achievement (grouped when there are very many), unlocked ones filled.
        private FrameworkElement Blocks(int unlocked, int total, Brush fill)
        {
            var s = Settings; var group = Math.Max(1, (int)Math.Ceiling(total / 120d)); var count = (int)Math.Ceiling(total / (double)group);
            var size = Math.Max(4, s.AchievementBarHeight); var gap = Math.Max(1, s.AchievementSegmentGap);
            var radius = new CornerRadius(Math.Min(s.AchievementBarCornerRadius, size / 2));
            var wrap = new WrapPanel { Margin = new Thickness(2, 3, 2, 2), IsHitTestVisible = false };
            if (s.AchievementBarWidth > 0) { wrap.Width = s.AchievementBarWidth; wrap.HorizontalAlignment = HorizontalAlignment.Left; }
            for (var i = 0; i < count; ++i)
            {
                var filled = (i + 1) * group <= unlocked || (i == count - 1 && unlocked >= total);
                Border block = filled ? FillPart(fill, radius) : new Border { CornerRadius = radius, Background = TrackBrush() };
                block.Width = size; block.Height = size; block.Margin = new Thickness(0, 0, gap, gap);
                if (!filled && s.AchievementTrackBorder) { block.BorderThickness = new Thickness(1); block.BorderBrush = TrackOutline(); }
                wrap.Children.Add(block);
            }
            if (group > 1) wrap.ToolTip = "Each block is " + group + " achievements";
            return wrap;
        }

        // A half circle from left to right, with the percentage below its middle.
        private FrameworkElement Gauge(double percentage, Brush fill, bool complete)
        {
            var s = Settings; var size = s.AchievementRingSize * 1.4; var thickness = Math.Min(s.AchievementRingThickness, size / 4);
            var height = size / 2 + thickness / 2;
            var host = new Grid { Width = size, Height = height, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
            host.Children.Add(new System.Windows.Shapes.Path { Data = GaugeGeometry(size, thickness, 100), Stroke = TrackBrush(), StrokeThickness = thickness,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
            var arc = new System.Windows.Shapes.Path { Data = GaugeGeometry(size, thickness, percentage), Stroke = EffectBrush(fill), StrokeThickness = thickness,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
            if (s.AchievementFill == ShelfAchievementFill.Glow) arc.Effect = new System.Windows.Media.Effects.DropShadowEffect { ShadowDepth = 0, BlurRadius = 8, Color = ColorOf(BaseFill(fill)) };
            host.Children.Add(arc);
            if (s.AchievementRingPercent)
            {
                var value = new TextBlock { Text = complete ? "\u2713" : Math.Floor(percentage).ToString("0", CultureInfo.CurrentCulture) + "%",
                    FontSize = Math.Max(7, size * 0.2), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom };
                value.SetResourceReference(StyleProperty, "BaseTextBlockStyle"); value.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
                host.Children.Add(value);
            }
            return host;
        }

        internal static Geometry GaugeGeometry(double size, double thickness, double percentage)
        {
            var radius = (size - thickness) / 2; var center = new Point(size / 2, size / 2);
            var fraction = Math.Max(0, Math.Min(1, percentage / 100));
            if (fraction <= 0) return Geometry.Empty;
            var angle = Math.PI + fraction * Math.PI;
            var start = new Point(center.X - radius, center.Y);
            var end = new Point(center.X + radius * Math.Cos(angle), center.Y + radius * Math.Sin(angle));
            var figure = new PathFigure { StartPoint = start, IsClosed = false };
            figure.Segments.Add(new ArcSegment(end, new Size(radius, radius), 0, false, SweepDirection.Clockwise, true));
            var geometry = new PathGeometry(); geometry.Figures.Add(figure); geometry.Freeze();
            return geometry;
        }

        // Five stars filled from the left by the progress.
        private FrameworkElement Stars(double percentage, Brush fill)
        {
            var s = Settings; var size = Math.Max(10, s.AchievementRingSize * 0.6); var gap = 2.0;
            var width = 5 * size + 4 * gap;
            var star = Geometry.Parse("M10,0 L12.9,6.9 L20,7.6 L14.6,12.3 L16.2,19.3 L10,15.6 L3.8,19.3 L5.4,12.3 L0,7.6 L7.1,6.9 Z");
            StackPanel Row(Brush brush)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal };
                for (var i = 0; i < 5; ++i) row.Children.Add(new System.Windows.Shapes.Path { Data = star, Fill = brush, Width = size, Height = size, Stretch = Stretch.Uniform, Margin = new Thickness(0, 0, i < 4 ? gap : 0, 0) });
                return row;
            }
            var host = new Grid { Width = width, Height = size, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
            host.Children.Add(Row(TrackBrush()));
            var filled = Row(EffectBrush(fill));
            filled.Clip = new RectangleGeometry(new Rect(0, 0, width * Math.Max(0, Math.Min(1, percentage / 100)), size));
            if (s.AchievementFill == ShelfAchievementFill.Glow) filled.Effect = new System.Windows.Media.Effects.DropShadowEffect { ShadowDepth = 0, BlurRadius = 6, Color = ColorOf(BaseFill(fill)) };
            host.Children.Add(filled);
            return host;
        }

        // Optional animations. Looping ones are stopped when the element leaves the screen, and every animation follows the
        // shelf's "Follow Windows animation preference" (off on PCs with Windows animations turned off).
        internal static Func<bool> AnimationsEnabled = () => SystemParameters.ClientAreaAnimation;
        private void Animate(FrameworkElement element, bool barLike, bool complete)
        {
            var s = Settings; var kind = s.AchievementAnimation;
            if (kind == ShelfAchievementAnimation.None || (s.HoverRespectWindowsAnimations && !AnimationsEnabled())) return;
            var duration = TimeSpan.FromMilliseconds(s.AchievementAnimationMs);
            var ease = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            switch (kind)
            {
                case ShelfAchievementAnimation.GrowIn:
                    var grow = new ScaleTransform(barLike ? 0 : 0.4, barLike ? 1 : 0.4);
                    element.RenderTransform = grow; element.RenderTransformOrigin = barLike ? new Point(0, 0.5) : new Point(0.5, 0.5);
                    grow.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(barLike ? 0 : 0.4, 1, duration) { EasingFunction = ease });
                    if (!barLike) grow.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.4, 1, duration) { EasingFunction = ease });
                    break;
                case ShelfAchievementAnimation.FadeIn:
                    element.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, duration) { EasingFunction = ease });
                    break;
                case ShelfAchievementAnimation.PulseComplete:
                    if (!complete) return;
                    element.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0.45, duration) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever });
                    element.Unloaded += (sender, args) => element.BeginAnimation(OpacityProperty, null);
                    break;
                case ShelfAchievementAnimation.Shimmer:
                    // A light band sweeping across the progress, drawn as an opacity mask so it follows any shape.
                    var mask = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5), MappingMode = BrushMappingMode.RelativeToBoundingBox };
                    mask.GradientStops.Add(new GradientStop(Color.FromArgb(150, 0, 0, 0), 0)); mask.GradientStops.Add(new GradientStop(Color.FromArgb(150, 0, 0, 0), 0.4));
                    mask.GradientStops.Add(new GradientStop(Colors.Black, 0.5)); mask.GradientStops.Add(new GradientStop(Color.FromArgb(150, 0, 0, 0), 0.6));
                    mask.GradientStops.Add(new GradientStop(Color.FromArgb(150, 0, 0, 0), 1));
                    var shift = new TranslateTransform(); mask.RelativeTransform = shift; element.OpacityMask = mask;
                    shift.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-1, 1, TimeSpan.FromMilliseconds(Math.Max(600, s.AchievementAnimationMs * 2))) { RepeatBehavior = RepeatBehavior.Forever });
                    element.Unloaded += (sender, args) => shift.BeginAnimation(TranslateTransform.XProperty, null);
                    break;
            }
        }

        // A circular progress ring, optionally with the percentage in its middle.
        private FrameworkElement Ring(double percentage, Brush fill, bool complete)
        {
            var s = Settings; var size = s.AchievementRingSize; var thickness = Math.Min(s.AchievementRingThickness, size / 2 - 1);
            var host = new Grid { Width = size, Height = size, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
            var track = new System.Windows.Shapes.Ellipse { StrokeThickness = thickness };
            if (s.AchievementCustomColors) track.Stroke = BrushFrom(s.AchievementTrackColor);
            else { track.SetResourceReference(Shape.StrokeProperty, "TextBrush"); track.Opacity = 0.2; }
            host.Children.Add(track);
            var arc = new System.Windows.Shapes.Path { StrokeThickness = thickness, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
            if (fill != null) arc.Stroke = fill; else arc.SetResourceReference(Shape.StrokeProperty, "GlyphBrush");
            arc.Data = RingGeometry(size, thickness, percentage);
            host.Children.Add(arc);
            if (s.AchievementRingPercent)
            {
                var value = new TextBlock { Text = complete ? "\u2713" : Math.Floor(percentage).ToString("0", CultureInfo.CurrentCulture) + "%",
                    FontSize = Math.Max(7, size * (complete ? 0.42 : 0.28)), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                value.SetResourceReference(StyleProperty, "BaseTextBlockStyle");
                if (fill != null && complete) value.Foreground = fill; else value.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
                host.Children.Add(value);
            }
            return host;
        }

        internal static Geometry RingGeometry(double size, double thickness, double percentage)
        {
            var radius = (size - thickness) / 2; var center = new Point(size / 2, size / 2);
            var fraction = Math.Max(0, Math.Min(1, percentage / 100));
            if (fraction <= 0) return Geometry.Empty;
            if (fraction >= 0.9999) return new EllipseGeometry(center, radius, radius);
            var angle = fraction * 2 * Math.PI;
            var start = new Point(center.X, center.Y - radius);
            var end = new Point(center.X + radius * Math.Sin(angle), center.Y - radius * Math.Cos(angle));
            var figure = new PathFigure { StartPoint = start, IsClosed = false };
            figure.Segments.Add(new ArcSegment(end, new Size(radius, radius), 0, fraction > 0.5, SweepDirection.Clockwise, true));
            var geometry = new PathGeometry(); geometry.Figures.Add(figure); geometry.Freeze();
            return geometry;
        }

        private void AddSource(Game game)
        {
            var name = Model.Source.Name;
            ImageSource icon = null;
            try
            {
                var libraries = LandingPageExtension.Instance?.PlayniteApi?.Addons.Plugins.OfType<LibraryPlugin>().ToList();
                var library = libraries?.FirstOrDefault(p => p.Id == game.PluginId)
                    ?? libraries?.FirstOrDefault(p => !string.IsNullOrWhiteSpace(name) && name != "Playnite"
                        && p.Name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0);
                if (library != null)
                {
                    if (name == "Playnite") name = library.Name;
                    if (Settings.ShowSourceIcon && !string.IsNullOrWhiteSpace(library.LibraryIcon))
                        icon = new Converters.UriToBitmapImageConverter().Convert(library.LibraryIcon,
                            typeof(ImageSource), null, CultureInfo.CurrentCulture) as ImageSource;
                }
            }
            catch (Exception ex) { LandingPageExtension.logger.Debug(ex, "Unable to load a library metadata icon."); }
            AddSourceBadge(name, icon);
        }

        private void AddSourceBadge(string name, ImageSource icon)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            if (icon == null && Settings.ShowSourceIcon && string.Equals(name, "Playnite", StringComparison.OrdinalIgnoreCase))
                icon = LoadPlayniteIcon(LandingPageExtension.Instance?.PlayniteApi?.Paths.ApplicationPath);
            var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2, 2, 2, 0), ToolTip = name };
            if (Settings.CustomizeMetadataText)
                row.HorizontalAlignment = Settings.MetadataTextAlignment == TextAlignment.Center ? HorizontalAlignment.Center
                    : Settings.MetadataTextAlignment == TextAlignment.Right ? HorizontalAlignment.Right : HorizontalAlignment.Left;
            if (Settings.ShowSourceIcon && icon != null)
                row.Children.Add(new Image { Source = icon, Width = Settings.MetadataIconSize, Height = Settings.MetadataIconSize,
                    Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center, ToolTip = name,
                    Margin = new Thickness(0, 0, Settings.ShowSource ? 4 : 0, 0) });
            if (Settings.ShowSource || !Settings.ShowSourceIcon || icon == null)
            {
                var label = AddText(name, attach: false);
                label.Margin = new Thickness(0);
                label.VerticalAlignment = VerticalAlignment.Center;
                row.Children.Add(label);
            }
            panel.Children.Add(row);
            Visibility = Visibility.Visible;
        }

        private static ImageSource playniteIcon;
        internal static ImageSource LoadPlayniteIcon(string applicationPath)
        {
            if (playniteIcon != null) return playniteIcon;
            if (string.IsNullOrWhiteSpace(applicationPath)) return null;
            try
            {
                var executable = Directory.Exists(applicationPath) ? System.IO.Path.Combine(applicationPath, "Playnite.DesktopApp.exe") : applicationPath;
                if (!File.Exists(executable)) return null;
                using (var icon = System.Drawing.Icon.ExtractAssociatedIcon(executable))
                {
                    if (icon == null) return null;
                    var source = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(icon.Handle,
                        Int32Rect.Empty, System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                    source.Freeze();
                    playniteIcon = source;
                    return source;
                }
            }
            catch (Exception ex) { LandingPageExtension.logger.Debug(ex, "Unable to load the default Playnite source icon."); return null; }
        }

        private Guid renderedGame;
        private LandingPage.Settings.AchievementsProvider renderedProvider;
        private ShelfAchievementProgress renderedProgress;

        private async void Refresh(bool achievementsOnly = false)
        {
            var version = ++generation;
            var game = Model?.Game;
            var settings = Settings;
            if (IsLoaded && settings?.ShowAchievementProgress == true) achievementTimer.Start();
            else achievementTimer.Stop();
            if (game == null || settings == null || string.IsNullOrEmpty(game.Name))
            { panel.Children.Clear(); Visibility = Visibility.Collapsed; return; }
            var plugin = LandingPageExtension.Instance;
            var provider = plugin.Settings.SelectedAchievementsProvider;
            ShelfAchievementProgress progress = null;
            if (settings.ShowAchievementProgress)
            {
                try { progress = await ShelfAchievements.GetAsync(game.Id, provider, plugin.PlayniteApi?.Paths.ExtensionsDataPath); }
                catch (Exception ex) { LandingPageExtension.logger.Debug(ex, "Unable to show optional shelf achievement progress."); }
            }
            await Dispatcher.InvokeAsync(() =>
            {
                if (!IsLoaded || version != generation) return;
                if (achievementsOnly && renderedGame == game.Id && renderedProvider == provider
                    && renderedProgress?.Total == progress?.Total && renderedProgress?.Unlocked == progress?.Unlocked) return;
                renderedGame = game.Id; renderedProvider = provider; renderedProgress = progress;
                // Commit the complete metadata together, retaining the previous progress
                // while the provider is being read rather than collapsing on each poll.
                panel.Children.Clear();
                Visibility = Visibility.Collapsed;
                if (IncludeTitle && settings.TitleDisplay != ShelfTitleDisplay.Hide
                    && (DefaultTitleVisible || settings.TitleDisplay == ShelfTitleDisplay.Show)) AddText(game.Name, true);
                BuildInfo(game, settings, progress);
            });
        }
    }
}
