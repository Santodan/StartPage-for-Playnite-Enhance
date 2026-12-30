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
using LandingPage.Controls;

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
            var gate = new Utils.RefreshGate(); achievementTimer.Tick += (sender, args) => { if (gate.Due()) Refresh(true); };
            Utils.PageLife.Watch(this, () => Rebind(),
                () => { generation++; achievementTimer.Stop(); Unsubscribe(); });
        }

        private static void Changed(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            var view = (ShelfGameInfo)sender;
            if (view.IsLoaded) view.Rebind();
        }

        // Step 25.5: progress refreshes as soon as the achievement extension writes; the timer is only a slow safety net then.
        private bool watchingAchievements;
        private void AchievementDataChanged(object sender, EventArgs args) => Dispatcher.BeginInvoke(new Action(() => { if (IsLoaded) Refresh(true); }));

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
            if (observedSettings?.ShowAchievementProgress == true) { AchievementDataWatcher.Changed += AchievementDataChanged; watchingAchievements = true; }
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
            if (watchingAchievements) { AchievementDataWatcher.Changed -= AchievementDataChanged; watchingAchievements = false; }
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
                    case "Achievements": if (progress != null && ProgressGraphic.Shows(ProgressLookOverride ?? settings, progress.Unlocked, progress.Total)) AddAchievementProgress(progress); break;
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
            Color shadowColor; try { shadowColor = (Color)ColorConverter.ConvertFromString(settings.InfoShadowColor); } catch (Exception) { shadowColor = Colors.Black; }
            Effect = settings.InfoTextShadow ? new System.Windows.Media.Effects.DropShadowEffect { ShadowDepth = 1, BlurRadius = 4, Color = shadowColor, Opacity = settings.InfoShadowOpacity } : null;
            if (panel.Children.Count > 0) Visibility = Visibility.Visible;
        }

        // Games without achievements show nothing; the shelf can also hide 0% or completed games' progress.
        internal static bool ShowsAchievementProgress(ShelveProperties settings, int unlocked, int total)
            => total > 0 && !(settings.AchievementHideWhenNone && unlocked <= 0) && !(settings.AchievementHideWhenComplete && unlocked >= total);

        // Trophy outline shared by every achievement style.
        private const string TrophyData = "M4,2 L16,2 16,7 C16,11 13,14 10,14 C7,14 4,11 4,7 Z M4,4 L1,4 1,7 C1,10 3,11 6,11 L6,9 C4,9 3,8 3,6 L4,6 Z M16,4 L19,4 19,7 C19,10 17,11 14,11 L14,9 C16,9 17,8 17,6 L16,6 Z M9,14 L11,14 11,17 15,17 15,19 5,19 5,17 9,17 Z";

        // Step 25.2 follow-up: text from a template, a bar or a ring, a trophy, a different text/color when complete, and hiding at
        // 0% or 100%. Step 25.4: drawn by the shared ProgressGraphic, so every progress bar in StartPage has the same options.
        private void AddAchievementProgress(ShelfAchievementProgress progress)
        {
            var look = ProgressLookOverride ?? Settings;
            var complete = progress.Total > 0 && progress.Unlocked >= progress.Total;
            var parts = ProgressGraphic.Build(new ProgressGraphic.Request
            {
                Look = look, Value = progress.Unlocked, Total = progress.Total, Units = progress.Total, UnitsDone = progress.Unlocked,
                Text = ProgressGraphic.Text(look, complete, ShelveProperties.DefaultAchievementTemplate, template => ShelveProperties.FormatAchievementText(template, progress.Unlocked, progress.Total)),
                Tooltip = ShelveProperties.FormatAchievementText(ShelveProperties.DefaultAchievementTemplate, progress.Unlocked, progress.Total),
                MakeLabel = text => AddText(text, attach: false), IconSize = Settings.MetadataIconSize, Resources = this
            });
            foreach (var part in parts) panel.Children.Add(part);
            Visibility = Visibility.Visible;
        }

        /// <summary>Step 25.4: another progress look (the Featured game and Game: widgets keep theirs on their own settings).</summary>
        public IProgressLook ProgressLookOverride { get; set; }

        // Optional animations follow the shelf's "Follow the Windows animation setting" (off on PCs with Windows animations turned off).
        internal static Func<bool> AnimationsEnabled = () => SystemParameters.ClientAreaAnimation;
        internal static Geometry RingGeometry(double size, double thickness, double percentage) => ProgressGraphic.RingGeometry(size, thickness, percentage);
        internal static Geometry GaugeGeometry(double size, double thickness, double percentage) => ProgressGraphic.GaugeGeometry(size, thickness, percentage);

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
            // Step 25.5: while the watcher runs, progress refreshes when the extension saves or a game closes; no timer then.
            if (IsLoaded && settings?.ShowAchievementProgress == true && !AchievementDataWatcher.IsWatching) achievementTimer.Start();
            else achievementTimer.Stop();
            if (game == null || settings == null || string.IsNullOrEmpty(game.Name))
            { panel.Children.Clear(); Visibility = Visibility.Collapsed; return; }
            var plugin = LandingPageExtension.Instance;
            var provider = LandingPage.Settings.AchievementSources.Resolve(settings.AchievementDataSource);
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
