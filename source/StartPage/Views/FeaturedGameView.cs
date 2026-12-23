using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shell;
using LandingPage.Models;
using LandingPage.Controls;
using LandingPage.Settings;
using Playnite.SDK;
using Playnite.SDK.Models;
using StartPage.SDK.Async;

namespace LandingPage.Views
{
    public partial class FeaturedGameView : UserControl, IAsyncStartPageControl, IStartPageViewModel
    {
        public static readonly DependencyProperty SettingsProperty = DependencyProperty.Register(nameof(Settings), typeof(FeaturedGameSettings), typeof(FeaturedGameView), new PropertyMetadata(null, Changed));
        public FeaturedGameSettings Settings { get => (FeaturedGameSettings)GetValue(SettingsProperty); set => SetValue(SettingsProperty, value); }
        public static readonly DependencyProperty DashboardEditModeProperty = DependencyProperty.Register(nameof(DashboardEditMode),typeof(bool),typeof(FeaturedGameView),new PropertyMetadata(false,DashboardEditChanged));
        public bool DashboardEditMode { get => (bool)GetValue(DashboardEditModeProperty); set => SetValue(DashboardEditModeProperty,value); }
        private static void DashboardEditChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            var view = (FeaturedGameView)sender;
            if (!(bool)args.NewValue && view.Settings?.EditSectionLayout == true) view.Settings.EditSectionLayout = false;
            view.UpdateTrailerNotice();
            view.UpdateTrailerControls();
        }
        private readonly GameDetailWidgetDefinition standalone;
        private bool IsStandalone => standalone != null;
        private bool CustomSectionLayout => !IsStandalone && Settings.UseCustomSectionLayout;
        private bool Includes(FeaturedGameSection section) => !IsStandalone || standalone.Section == section;
        private FeaturedGameSettings observed;
        private readonly Grid surface = new Grid { ClipToBounds = true, MinHeight = 180 };
        private readonly Image artwork = new Image { Stretch = Stretch.UniformToFill, IsHitTestVisible = false };
        private readonly Border shade = new Border { IsHitTestVisible = false };
        private readonly StackPanel details = new StackPanel { Margin = new Thickness(24), VerticalAlignment = VerticalAlignment.Bottom };
        private readonly ScrollViewer detailsViewport = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        private readonly FeaturedSectionCanvas sectionCanvas = new FeaturedSectionCanvas();
        private readonly Dictionary<FeaturedGameSection,StackPanel> sectionPanels = new Dictionary<FeaturedGameSection,StackPanel>();
        private StackPanel currentSection;
        private Panel ContentPanel => currentSection ?? details;
        private bool visible, closed, dirty = true, subscribed, shuffle, renderPending, refreshQueued, forceRender = true, usingFallback;
        private long previewRequestedAt;
        private Game game;
        private string artworkPath;
        private readonly System.Windows.Threading.DispatcherTimer hoverTimer;
        private bool UsesHover => Settings.EffectiveSource == FeaturedGameSource.HoveredGame || Settings.EffectiveSource == FeaturedGameSource.HoveredOrSelectedGame;
        private Task refreshTask = Task.CompletedTask;
        public Game FeaturedGame => game;
        private IPlayniteAPI Api => LandingPageExtension.Instance.PlayniteApi;

        public FeaturedGameView() : this(null) { }
        internal FeaturedGameView(GameDetailWidgetDefinition standalone)
        {
            DashboardGameFilter.Watch(this, () => { similarResults.Clear(); forceRender = true; dirty = true; QueueRefresh(); });
            this.standalone = standalone;
            if (IsStandalone) { surface.MinHeight = 0; details.Margin = new Thickness(8); }
            hoverTimer = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Loaded,Dispatcher);
            hoverTimer.Tick += async (sender,args) => { hoverTimer.Stop(); if (visible && !closed) await RefreshSafely(); };
            InitializeLook(); detailsViewport.Content = details; surface.Children.Add(detailsViewport); Content = surface;
            Focusable = true;
            Settings = IsStandalone ? GameDetailWidgets.CreateSettings(standalone.Id) : new FeaturedGameSettings();
            SetBinding(DashboardEditModeProperty,new Binding("DataContext.EditModeEnabled") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor,typeof(GridNodeView),1), FallbackValue = false });
            SetBinding(SettingsProperty, new Binding(IsStandalone ? "DataContext.GridNode.ViewProperties.GameDetailSettings" : "DataContext.GridNode.ViewProperties.FeaturedGameSettings")
            { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(GridNodeView), 1), FallbackValue = Settings, TargetNullValue = Settings });
            Loaded += async (sender,args) => { if (!closed) { visible = true; Subscribe(); await RefreshSafely(); } };
            Unloaded += (sender,args) => { visible = false; hoverTimer.Stop(); StopLook(); UpdateAutoScrollActivity(); if (Settings.EditSectionLayout) Settings.EditSectionLayout = false; };
            PreviewKeyDown += (sender,args) => {
                if (args.Key == System.Windows.Input.Key.Escape && Settings.EditSectionLayout)
                { Settings.EditSectionLayout = false; args.Handled = true; }
            };
        }
        private static void Changed(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            var view = (FeaturedGameView)sender;
            if (view.observed != null) view.observed.PropertyChanged -= view.SettingChanged;
            view.observed = args.NewValue as FeaturedGameSettings;
            if (view.observed != null) view.observed.PropertyChanged += view.SettingChanged;
            // Other settings can look different for the same game: render again even when the game stays.
            view.dirty = view.forceRender = true;
            if (view.visible) view.QueueRefresh();
        }
        // Database/import events may arrive on workers. Defer before accessing any
        // dependency property, timer, bound state or WPF visual; never block imports.
        private bool DeferToDispatcher(Action callback)
        {
            if(Dispatcher.CheckAccess()) return closed;
            if(!Dispatcher.HasShutdownStarted && !Dispatcher.HasShutdownFinished)
                Dispatcher.BeginInvoke(new Action(() => { if(!closed) callback(); }),System.Windows.Threading.DispatcherPriority.Loaded);
            return true;
        }
        private void SettingChanged(object sender, PropertyChangedEventArgs args)
        {
            if(DeferToDispatcher(() => SettingChanged(sender,args))) return;
            if (args.PropertyName == nameof(FeaturedGameSettings.HasCustomSectionPositions)) return;
            if (args.PropertyName == nameof(FeaturedGameSettings.UseCustomSectionLayout) && CustomSectionLayout && !Settings.HasCustomSectionPositions)
            {
                foreach (var pair in sectionPanels)
                {
                    var layout = Settings.GetSectionLayout(pair.Key); var element = pair.Value.Parent as SectionAppearanceBorder ?? (FrameworkElement)pair.Value;
                    if (element.ActualWidth <= 0 || element.ActualHeight <= 0) continue;
                    var point = element.TranslatePoint(new Point(),details);
                    layout.X = point.X+24; layout.Y = point.Y+24;
                    layout.Width = element.ActualWidth; layout.Height = element.ActualHeight;
                }
                Settings.HasCustomSectionPositions = true;
            }
            if (args.PropertyName == nameof(FeaturedGameSettings.Source) || args.PropertyName == nameof(FeaturedGameSettings.PinnedGameId)
                || args.PropertyName == nameof(FeaturedGameSettings.KeepLastHoveredGame) || args.PropertyName == nameof(FeaturedGameSettings.HoverDelayMilliseconds)
                || args.PropertyName == nameof(FeaturedGameSettings.InstalledOnly) || args.PropertyName == nameof(FeaturedGameSettings.IncludeHidden))
            {
                if (args.PropertyName == nameof(FeaturedGameSettings.Source)
                    && (Settings.Source == FeaturedGameSource.Random || Settings.Source == FeaturedGameSource.RandomFavorite)) shuffle = true;
                previewRequestedAt = System.Diagnostics.Stopwatch.GetTimestamp(); forceRender = true; dirty = true; QueueRefresh();
            }
            else if (visible) RenderGame();
            else renderPending = true;
        }
        internal void FocusSectionEditor() => Focus();
        private void Subscribe()
        {
            if (subscribed || closed) return;
            subscribed = true;
            Api.Database.Games.ItemUpdated += GamesUpdated;
            Api.Database.Games.ItemCollectionChanged += GamesChanged;
            LandingPageExtension.Instance.FeaturedSelectionChanged += SelectionChanged;
            LandingPageExtension.Instance.FeaturedHoverChanged += HoverChanged;
            LandingPageExtension.Instance.FeaturedFallbackChanged += FallbackChanged;
            GameFollowDefaults.Changed -= DefaultFollowChanged; GameFollowDefaults.Changed += DefaultFollowChanged;
        }
        private void GamesUpdated(object sender, ItemUpdatedEventArgs<Game> args)
        {
            if(DeferToDispatcher(() => GamesUpdated(sender,args))) return;
            if (IsStandalone)
            {
                var context = LandingPageExtension.Instance;
                if (!args.UpdatedItems.Any(item => item.NewData?.Id == game?.Id || item.NewData?.Id == context.FeaturedSelectedGame?.Id
                    || item.NewData?.Id == context.FeaturedHoveredGame?.Id || (UsesHover && item.NewData?.Id == context.LastFeaturedHoveredGame?.Id)
                    || (Settings.Source == FeaturedGameSource.Pinned && item.NewData?.Id == Settings.PinnedGameId))) return;
            }
            // Step 25.18: another game's update can change which game is shown, but not how the shown one looks.
            var lists = Utils.GameUpdates.ChangesLists(args); var shown = game == null || Utils.GameUpdates.Contains(args,game);
            if (!lists && !shown) return;
            previewRequestedAt = System.Diagnostics.Stopwatch.GetTimestamp(); forceRender |= shown || Settings.ShowSimilarGames; dirty = true; QueueRefresh();
        }
        private void GamesChanged(object sender, ItemCollectionChangedEventArgs<Game> args) { if(DeferToDispatcher(() => GamesChanged(sender,args))) return; similarResults.Clear(); previewRequestedAt = System.Diagnostics.Stopwatch.GetTimestamp(); forceRender = true; dirty = true; QueueRefresh(); }
        private void SelectionChanged(object sender, EventArgs args)
        {
            if(DeferToDispatcher(() => SelectionChanged(sender,args))) return;
            if (Settings.EffectiveSource == FeaturedGameSource.SelectedGame || Settings.EffectiveSource == FeaturedGameSource.HoveredOrSelectedGame)
            { previewRequestedAt = System.Diagnostics.Stopwatch.GetTimestamp(); dirty = true; if (!hoverTimer.IsEnabled) QueueRefresh(); }
        }
        private void HoverChanged(object sender, EventArgs args)
        {
            if(DeferToDispatcher(() => HoverChanged(sender,args))) return;
            if (!UsesHover) return;
            previewRequestedAt = System.Diagnostics.Stopwatch.GetTimestamp();
            dirty = true; hoverTimer.Stop();
            if (!visible || closed) return;
            if (Settings.EffectiveHoverDelay == 0) QueueRefresh();
            else { hoverTimer.Interval = TimeSpan.FromMilliseconds(Settings.EffectiveHoverDelay); hoverTimer.Start(); }
        }
        // Step 25.10: the dashboard default changed: widgets that follow it pick their game again.
        private void DefaultFollowChanged(object sender,EventArgs args)
        {
            if(DeferToDispatcher(() => DefaultFollowChanged(sender,args))) return;
            if(Settings?.FollowsDashboard != true) return;
            previewRequestedAt = System.Diagnostics.Stopwatch.GetTimestamp(); dirty = true; QueueRefresh();
        }
        private void FallbackChanged(object sender,EventArgs args)
        {
            if(DeferToDispatcher(() => FallbackChanged(sender,args))) return;
            if(Settings.Source == FeaturedGameSource.Pinned || (!usingFallback && !UsesHover && Settings.EffectiveSource != FeaturedGameSource.SelectedGame)) return;
            dirty = true; QueueRefresh();
        }
        private void QueueRefresh()
        {
            if(DeferToDispatcher(QueueRefresh)) return;
            if (!visible || closed || refreshQueued) return;
            refreshQueued = true;
            Dispatcher.BeginInvoke(new Action(async () => {
                refreshQueued = false;
                if (visible && !closed) await RefreshSafely();
            }), System.Windows.Threading.DispatcherPriority.Loaded);
        }
        private async Task RefreshSafely()
        {
            try { await Refresh(); }
            catch (Exception ex) { LandingPageExtension.logger.Warn(ex,"Unable to refresh featured game widget."); details.Children.Clear(); currentSection = null; detailsViewport.Content = details; AddText("Unable to load a featured game. Check the StartPage debug log."); }
        }
        private Task Refresh()
        {
            if (closed || !visible) return Task.CompletedTask;
            if (!refreshTask.IsCompleted) return refreshTask;
            refreshTask = RefreshCore(); return refreshTask;
        }
        private async Task RefreshCore()
        {
            while (dirty && visible && !closed)
            {
                dirty = false;
                var mustRender = forceRender || renderPending; forceRender = false;
                var debug = LandingPageExtension.Instance.Settings.EnableDashboardDiagnostics;
                var watch = debug ? System.Diagnostics.Stopwatch.StartNew() : null;
                var queueMs = previewRequestedAt == 0 ? 0 : (System.Diagnostics.Stopwatch.GetTimestamp()-previewRequestedAt)*1000d/System.Diagnostics.Stopwatch.Frequency;
                var options = Settings;
                var selectedId = LandingPageExtension.Instance.FeaturedSelectedGame?.Id ?? Api.MainView?.SelectedGames?.FirstOrDefault()?.Id;
                var hoverGame = LandingPageExtension.Instance.FeaturedHoveredGame;
                // Step 25.18: "hovered, else selected" keeps the last hovered game until another one is selected.
                if (hoverGame == null && options.EffectiveKeepLastHoveredGame && (options.EffectiveSource == FeaturedGameSource.HoveredGame || (options.EffectiveSource == FeaturedGameSource.HoveredOrSelectedGame && LandingPageExtension.KeepsHovered(true)))) hoverGame = LandingPageExtension.Instance.LastFeaturedHoveredGame;
                var hoveredId = hoverGame?.Id;
                Game next; var ignoreGlobal = DashboardGameFilter.Ignores(this);
                if (options.Source == FeaturedGameSource.Pinned) next = Api.Database.Games.Get(options.PinnedGameId);
                else if (options.EffectiveSource == FeaturedGameSource.SelectedGame || options.EffectiveSource == FeaturedGameSource.HoveredGame || options.EffectiveSource == FeaturedGameSource.HoveredOrSelectedGame)
                {
                    // These are indexed in-memory lookups. Keep them on the dispatcher:
                    // cloning every setting and scheduling a worker adds latency per widget.
                    var candidates = new List<Game>();
                    if (selectedId.HasValue && Api.Database.Games.Get(selectedId.Value) is Game selected) candidates.Add(selected);
                    if (hoveredId.HasValue && hoveredId != selectedId && Api.Database.Games.Get(hoveredId.Value) is Game hovered) candidates.Add(hovered);
                    next = FeaturedGameSelection.Select(candidates.Where(candidate => DashboardGameFilter.Matches(candidate, ignoreGlobal)),options,game?.Id,false,selectedId,hoveredId);
                }
                else
                {
                    var snapshot = DashboardProfiles.Clone(options);
                    var currentId = game?.Id; var doShuffle = shuffle; shuffle = false;
                    next = await Task.Run(() => FeaturedGameSelection.Select(Api.Database.Games.Where(candidate => DashboardGameFilter.Matches(candidate, ignoreGlobal)).ToList(),snapshot,currentId,doShuffle,selectedId));
                }
                if (!DashboardGameFilter.Matches(next, ignoreGlobal)) next = null;
                usingFallback = next == null && options.Source != FeaturedGameSource.Pinned;
                if(usingFallback && options.EmptyBehavior == FeaturedEmptyBehavior.Fallback) next = LandingPageExtension.Instance.GetPreviewFallback(options, ignoreGlobal);
                if (closed) return;
                if (dirty) { forceRender |= mustRender; continue; }
                var lookupMs = watch?.Elapsed.TotalMilliseconds ?? 0;
                var changed = !ReferenceEquals(game,next);
                if (game?.Id != next?.Id) detailsViewport.ScrollToTop();
                game = next;
                if (visible && (changed || mustRender)) RenderGame();
                else if (!visible) renderPending = true;
                if (debug)
                    _ = ExtensionDiagnostics.RecordAsync(LandingPageExtension.Instance,$"Game preview update: widget={standalone?.Id ?? "FeaturedGame"}, source={options.Source}, game={game?.Id}, requestedToStartMs={queueMs:F1}, configuredHoverDelayMs={options.HoverDelayMilliseconds}, lookupMs={lookupMs:F2}, renderMs={(watch.Elapsed.TotalMilliseconds-lookupMs):F2}, reused={!(changed || mustRender)}.");
                previewRequestedAt = 0;
            }
        }
        private TextBlock AddText(string text, bool title = false)
        {
            var block = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = title ? Settings.TitleSize : Settings.TextSize,
                FontWeight = title && Settings.TitleBold ? FontWeights.SemiBold : FontWeights.Normal, Margin = new Thickness(0,0,0,10),
                TextAlignment = title ? Settings.TitleAlignment : Settings.TextAlignment };
            if (title)
            {
                block.FontStyle = Settings.TitleItalic ? FontStyles.Italic : FontStyles.Normal;
                if (Settings.TitleMaxLines > 0)
                {
                    // Step 25.3: a line limit ends the title with "...".
                    block.TextTrimming = TextTrimming.CharacterEllipsis; block.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
                    block.LineHeight = Math.Ceiling(block.FontSize*1.25); block.MaxHeight = block.LineHeight*Settings.TitleMaxLines;
                }
            }
            block.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");
            if (Settings.UseCustomTextColor) block.Foreground = Brush(title ? Settings.TitleColor : Settings.TextColor);
            ContentPanel.Children.Add(block); return block;
        }
        private static Brush Brush(string color) => new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        private void RenderGame()
        {
            if (closed) return;
            renderPending = false; similarGeneration++;
            details.Children.Clear(); sectionCanvas.Children.Clear(); sectionPanels.Clear(); currentSection = null;
            detailsViewport.Content = CustomSectionLayout ? (UIElement)sectionCanvas : details;
            details.MaxWidth = Settings.ContentWidth; details.HorizontalAlignment = Settings.Alignment; details.VerticalAlignment = Settings.VerticalAlignment;
            detailsViewport.HorizontalAlignment = Settings.Alignment; detailsViewport.VerticalAlignment = Settings.VerticalAlignment; detailsViewport.MaxWidth = Settings.ContentWidth + 48;
            if (CustomSectionLayout)
            {
                detailsViewport.HorizontalAlignment = HorizontalAlignment.Stretch; detailsViewport.VerticalAlignment = VerticalAlignment.Stretch;
                detailsViewport.MaxWidth = double.PositiveInfinity; detailsViewport.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
            }
            else detailsViewport.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            ConfigureAutoScroll(detailsViewport,!CustomSectionLayout);
            var showArtwork = Settings.ShowArtwork && (!IsStandalone || standalone.IsArtwork);
            ApplyArtworkLook(showArtwork);
            if (game == null)
            {
                ClearArtwork(); currentSection = null; detailsViewport.Content = details;
                if(Settings.Source == FeaturedGameSource.Pinned) AddText(Api?.Database?.Games?.Get(Settings.PinnedGameId) != null ? "The pinned game is left out by a game filter." : "Choose a pinned game in this widget's Appearance settings.");
                else if(Settings.EmptyBehavior == FeaturedEmptyBehavior.Message && !string.IsNullOrWhiteSpace(Settings.EmptyMessage)) AddText(Settings.EmptyMessage);
                renderedGameId = null; UpdateLookTimers(); return;
            }
            LoadArtwork(showArtwork);
            if (Includes(FeaturedGameSection.Title) && Settings.ShowTitle) RenderTitle();
            if (Includes(FeaturedGameSection.Description) && Settings.ShowDescription) RenderDescription();
            if (Includes(FeaturedGameSection.Activity) && (Settings.ShowPlaytime || Settings.ShowLastPlayed || Settings.ShowSource || Settings.ShowAchievements
                || Settings.ShowActivityPlayCount || Settings.ShowActivityCompletion || Settings.ShowActivityFavorite || Settings.ShowActivityInstallation || Settings.ShowActivityAdded))
                RenderActivity();
            RenderSections();
            if (Includes(FeaturedGameSection.Actions)) RenderActions();
            if (Includes(FeaturedGameSection.SimilarGames) && Settings.ShowSimilarGames) RenderSimilarGames();
            if (renderedGameId != game.Id) { if (renderedGameId.HasValue) PlayGameTransition(); renderedGameId = game.Id; }
            UpdateLookTimers();
        }
        private void StartSection(FeaturedGameSection section)
        {
            currentSection = new StackPanel(); sectionPanels[section] = currentSection;
            // Step 25.3: optional shadow behind the text (useful over artwork).
            if (Settings.TextShadow)
                currentSection.Effect = new System.Windows.Media.Effects.DropShadowEffect { ShadowDepth = 1, BlurRadius = Settings.TextShadowBlur,
                    Color = (Color)ColorConverter.ConvertFromString(Settings.TextShadowColor), Opacity = Settings.TextShadowOpacity };
            if (!CustomSectionLayout)
            {
                if (Settings.SectionSpacing > 0 && details.Children.Count > 0) details.Children.Add(new Border { Height = Settings.SectionSpacing, IsHitTestVisible = false });
                details.Children.Add(new SectionAppearanceBorder(Settings.GetSectionLayout(section),Settings,currentSection) { Child = currentSection });
                return;
            }
            var frame = new FeaturedSectionFrame(Settings.GetSectionLayout(section),Settings,currentSection);
            frame.SetBinding(FeaturedSectionFrame.EditingProperty,new Binding(nameof(FeaturedGameSettings.EditSectionLayout)) { Source = Settings });
            ConfigureAutoScroll(frame.Viewport,true);
            sectionCanvas.Children.Add(frame);
        }
        private void UpdateAutoScrollActivity()
        {
            ContentAutoScroll.SetEnabled(detailsViewport,visible && !closed && !CustomSectionLayout && Settings.AutoScrollContent);
            foreach (FeaturedSectionFrame frame in sectionCanvas.Children)
                ContentAutoScroll.SetEnabled(frame.Viewport,visible && !closed && Settings.AutoScrollContent);
        }
        private void ConfigureAutoScroll(ScrollViewer viewport, bool enabled)
        {
            ContentAutoScroll.SetEnabled(viewport,visible && enabled && Settings.AutoScrollContent);
            viewport.CanContentScroll = false;
            ContentAutoScroll.SetSpeed(viewport,Settings.AutoScrollSpeed);
            ContentAutoScroll.SetPauseOnHover(viewport,Settings.PauseAutoScrollOnHover);
            BindingOperations.SetBinding(viewport,ContentAutoScroll.PausedProperty,new Binding(nameof(FeaturedGameSettings.EditSectionLayout)) { Source = Settings });
        }
        // ---- Title ----
        private void RenderTitle()
        {
            StartSection(FeaturedGameSection.Title);
            var logo = Settings.ShowLogo ? LoadLocalImage(ExtraMetadataFile(game,"Logo.png")) : null;
            if (logo != null)
            {
                ContentPanel.Children.Add(new Image { Source = logo, Stretch = Stretch.Uniform, MaxHeight = Settings.LogoMaxHeight, MaxWidth = Settings.LogoMaxWidth,
                    HorizontalAlignment = Settings.TitleAlignment == TextAlignment.Center ? HorizontalAlignment.Center : Settings.TitleAlignment == TextAlignment.Right ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                    Margin = new Thickness(0,0,0,10), ToolTip = game.Name });
            }
            else AddText(game.Name,true);
            if (!Settings.ShowSubtitle) return;
            var parts = new List<string>();
            if (Settings.SubtitleYear && game.ReleaseDate.HasValue) parts.Add(game.ReleaseDate.Value.Year.ToString(CultureInfo.CurrentCulture));
            if (Settings.SubtitlePlatform) parts.Add(Names(game.Platforms));
            if (Settings.SubtitleDeveloper) parts.Add(Names(game.Developers));
            if (Settings.SubtitleGenre) parts.Add(Names(game.Genres));
            if (Settings.SubtitleSeries) parts.Add(Names(game.Series));
            parts.RemoveAll(string.IsNullOrWhiteSpace);
            if (parts.Count == 0) return;
            var subtitle = AddMetadataText(string.Join(Settings.SubtitleSeparator,parts));
            subtitle.TextAlignment = Settings.TitleAlignment; subtitle.Opacity = 0.85; subtitle.Margin = new Thickness(0,-4,0,10);
        }
        // ---- Description ----
        private string DescriptionHtml(out bool fromNotes)
        {
            var description = game.Description; var notes = game.Notes; fromNotes = false;
            switch (Settings.DescriptionSource)
            {
                case FeaturedDescriptionSource.Notes: fromNotes = true; break;
                case FeaturedDescriptionSource.DescriptionOrNotes: fromNotes = string.IsNullOrWhiteSpace(description); break;
                case FeaturedDescriptionSource.NotesOrDescription: fromNotes = !string.IsNullOrWhiteSpace(notes); break;
            }
            if (!fromNotes) return description;
            // Notes are plain text: keep their line breaks when the HTML renderer shows them.
            return string.IsNullOrWhiteSpace(notes) ? notes : System.Net.WebUtility.HtmlEncode(notes).Replace("\r\n","\n").Replace("\n","<br>");
        }
        private void RenderDescription()
        {
            var source = DescriptionHtml(out var fromNotes);
            if (Settings.PreserveDescriptionFormatting && !string.IsNullOrWhiteSpace(source))
            {
                var html = FeaturedDescription.Html(source,Settings.DescriptionLength,Settings.ShowDescriptionImages);
                var formatted = LibraryDescriptionRenderer.Create(html,Settings.TextSize,
                    TryFindResource("FontFamily") as FontFamily ?? FontFamily,
                    Settings.UseCustomTextColor ? Brush(Settings.TextColor) : null);
                if (formatted != null)
                {
                    StartSection(FeaturedGameSection.Description); AddHeading(Settings.DescriptionHeading); ContentPanel.Children.Add(formatted);
                    ExtensionDiagnostics.RecordAsync(LandingPageExtension.Instance,$"Description renderer: library HTML, game={game.Id}, notes={fromNotes}, imagesEnabled={Settings.ShowDescriptionImages}, characterLimit={Settings.DescriptionLength}.");
                    return;
                }
            }
            var parts = FeaturedDescription.Parse(source,Settings.DescriptionLength,Settings.ShowDescriptionImages);
            ExtensionDiagnostics.RecordAsync(LandingPageExtension.Instance,$"Description content: game={game.Id}, imagesEnabled={Settings.ShowDescriptionImages}, parsedImages={parts.Count(part => part.ImageUri != null)}, characterLimit={Settings.DescriptionLength}.");
            if (parts.Count == 0) return;
            StartSection(FeaturedGameSection.Description); AddHeading(Settings.DescriptionHeading);
            foreach (var part in parts)
            {
                if (part.ImageUri == null) { if (!string.IsNullOrWhiteSpace(part.Text)) AddText(part.Text); continue; }
                var image = new Image { HorizontalAlignment = HorizontalAlignment.Left, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, Margin = new Thickness(0,0,0,10) };
                image.ImageFailed += (sender,args) => {
                    image.Visibility = Visibility.Collapsed; args.Handled = true;
                    ExtensionDiagnostics.RecordAsync(LandingPageExtension.Instance,$"Description image failed: game={game?.Id}, source={part.ImageUri}, error={args.ErrorException?.Message}.");
                };
                try
                {
                    var bitmap = new System.Windows.Media.Imaging.BitmapImage();
                    bitmap.BeginInit(); bitmap.UriSource = part.ImageUri;
                    bitmap.CreateOptions = System.Windows.Media.Imaging.BitmapCreateOptions.IgnoreColorProfile;
                    bitmap.EndInit();
                    // Preserve the source's natural dimensions; only shrink to fit the section.
                    Action sizeImage = () => { if (bitmap.Width > 0) image.MaxWidth = bitmap.Width; };
                    if (bitmap.IsDownloading) bitmap.DownloadCompleted += (sender,args) => sizeImage();
                    else sizeImage();
                    image.Source = bitmap; ContentPanel.Children.Add(image);
                }
                catch (Exception ex) { LandingPageExtension.logger.Debug(ex,"Unable to display a description image."); }
            }
        }
        // ---- Activity, details, library information and scores ----
        private string Names<T>(IEnumerable<T> values) where T : DatabaseObject
            => values == null ? null : ShelveProperties.JoinNames(values.Select(item => item?.Name),Settings.NameLimit);
        private double MetadataSize => Settings.MatchMetadataTextSize ? Settings.TextSize : Settings.MetadataTextSize;
        private Brush MetadataBrush => Settings.MatchMetadataTextColor
            ? (Settings.UseCustomTextColor ? Brush(Settings.TextColor) : null)
            : (Settings.UseCustomMetadataColor ? Brush(Settings.MetadataTextColor) : null);
        private TextBlock MetadataBlock(string text)
        {
            var block = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = MetadataSize, TextAlignment = Settings.TextAlignment };
            block.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");
            var brush = MetadataBrush; if (brush != null) block.Foreground = brush;
            return block;
        }
        private TextBlock AddMetadataText(string text)
        {
            var block = MetadataBlock(text); block.Margin = new Thickness(0,0,0,4);
            ContentPanel.Children.Add(block); return block;
        }
        // Section heading (step 25.3: own text, size, style, color and an optional line under it).
        private void AddHeading(string text)
        {
            if (!Settings.ShowSectionHeadings || string.IsNullOrWhiteSpace(text)) return;
            var block = MetadataBlock(Settings.HeadingUppercase ? text.ToUpper(CultureInfo.CurrentCulture) : text);
            block.Margin = new Thickness(0,10,0,Settings.HeadingLine ? 3 : 6);
            block.FontWeight = Settings.HeadingBold ? FontWeights.SemiBold : FontWeights.Normal;
            block.FontStyle = Settings.HeadingItalic ? FontStyles.Italic : FontStyles.Normal;
            if (Settings.HeadingSize > 0) block.FontSize = Settings.HeadingSize;
            if (Settings.UseCustomHeadingColor) block.Foreground = Brush(Settings.HeadingColor);
            ContentPanel.Children.Add(block);
            if (!Settings.HeadingLine) return;
            var line = new Border { Height = 1, Opacity = 0.45, Margin = new Thickness(0,0,0,6), Background = block.Foreground };
            if (!Settings.UseCustomHeadingColor && MetadataBrush == null) line.SetResourceReference(Border.BackgroundProperty,"TextBrush");
            ContentPanel.Children.Add(line);
        }
        private sealed class Field
        {
            public string Label, Value; public FrameworkElement Extra;
            public Field(string label, string value, FrameworkElement extra = null) { Label = label; Value = value; Extra = extra; }
        }
        private TextBlock FieldText(Field field)
        {
            var named = Settings.NameEachField && !string.IsNullOrEmpty(field.Label);
            if (!named || !Settings.BoldFieldNames) return MetadataBlock(named ? field.Label + ": " + field.Value : field.Value);
            var block = MetadataBlock(null);
            block.Inlines.Add(new System.Windows.Documents.Run(field.Label + ": ") { FontWeight = FontWeights.SemiBold });
            block.Inlines.Add(new System.Windows.Documents.Run(field.Value));
            return block;
        }
        private FrameworkElement FieldElement(Field field)
        {
            var text = FieldText(field);
            if (field.Extra == null) return text;
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            text.VerticalAlignment = VerticalAlignment.Center; row.Children.Add(text);
            field.Extra.Margin = new Thickness(6,0,0,0); field.Extra.VerticalAlignment = VerticalAlignment.Center; row.Children.Add(field.Extra);
            return row;
        }
        // Step 25.3: the shelf info card's layouts - one per line (earlier look), a row with a separator, or chips.
        private void AddFields(FeaturedGameSection section, string heading, IEnumerable<Field> fields)
        {
            var rows = fields.Where(field => field != null && !string.IsNullOrWhiteSpace(field.Value)).ToList();
            if (rows.Count == 0) return;
            StartSection(section); AddHeading(heading);
            if (Settings.FieldLayout == ShelfInfoLayout.Lines)
            {
                foreach (var row in rows) { var element = FieldElement(row); element.Margin = new Thickness(0,0,0,4); ContentPanel.Children.Add(element); }
                return;
            }
            var flow = new WrapPanel { Margin = new Thickness(0,0,0,4), HorizontalAlignment = Settings.TextAlignment == TextAlignment.Center ? HorizontalAlignment.Center : Settings.TextAlignment == TextAlignment.Right ? HorizontalAlignment.Right : HorizontalAlignment.Left };
            var chips = Settings.FieldLayout == ShelfInfoLayout.Chips;
            foreach (var row in rows)
            {
                var element = FieldElement(row);
                if (element is TextBlock text) text.TextWrapping = TextWrapping.NoWrap;
                if (chips) { flow.Children.Add(Chip(element)); continue; }
                if (flow.Children.Count > 0 && !string.IsNullOrEmpty(Settings.FieldSeparator))
                {
                    var separator = MetadataBlock(Settings.FieldSeparator); separator.Opacity = 0.7; separator.TextWrapping = TextWrapping.NoWrap;
                    flow.Children.Add(separator);
                }
                flow.Children.Add(element);
            }
            ContentPanel.Children.Add(flow);
        }
        private Border Chip(UIElement content) => new Border { Child = content, Background = Brush(Settings.ChipColor), CornerRadius = new CornerRadius(Settings.ChipCornerRadius),
            Padding = new Thickness(7,2,7,3), Margin = new Thickness(0,0,5,5) };
        private string ReleaseDateText(ReleaseDate? value)
        {
            if (!value.HasValue) return null;
            var date = value.Value;
            if (Settings.DateFormat == ShelfInfoDateFormat.Short || !date.Month.HasValue) return date.ToString();
            return ShelveProperties.FormatDate(new DateTime(date.Year,date.Month.Value,date.Day ?? 1,0,0,0,DateTimeKind.Local),
                !date.Day.HasValue && Settings.DateFormat == ShelfInfoDateFormat.Long ? ShelfInfoDateFormat.MonthYear : Settings.DateFormat,DateTime.Now);
        }
        private string DateText(DateTime? value) => value.HasValue ? ShelveProperties.FormatDate(value,Settings.DateFormat,DateTime.Now) : null;
        private Field Score(string label, int? value)
        {
            if (!value.HasValue) return null;
            var score = Math.Max(0,Math.Min(100,value.Value)); var culture = CultureInfo.CurrentCulture;
            switch (Settings.ScoreFormat)
            {
                case FeaturedScoreFormat.OutOf100: return new Field(label,score.ToString(culture)+"/100");
                case FeaturedScoreFormat.OutOf10: return new Field(label,(score/10d).ToString("0.#",culture)+"/10");
                case FeaturedScoreFormat.Stars:
                    var stars = (int)Math.Round(score/20d);
                    return new Field(label,new string('★',stars)+new string('☆',5-stars)) { };
                case FeaturedScoreFormat.Bar:
                    var width = Math.Max(40,MetadataSize*6); var bar = new Grid { Width = width, Height = Math.Max(4,MetadataSize*0.4), ToolTip = score.ToString(culture) };
                    var track = new Border { CornerRadius = new CornerRadius(2), Opacity = 0.25 }; track.SetResourceReference(Border.BackgroundProperty,"TextBrush");
                    bar.Children.Add(track);
                    bar.Children.Add(new Border { CornerRadius = new CornerRadius(2), Background = Brush(Settings.ScoreBarColor), Width = width*score/100d, HorizontalAlignment = HorizontalAlignment.Left });
                    return new Field(label,score.ToString(culture),bar);
                default: return new Field(label,value.Value.ToString(culture));
            }
        }
        private void RenderActivity()
        {
            StartSection(FeaturedGameSection.Activity); AddHeading(Settings.ActivityHeading);
            var size = MetadataSize;
            ContentPanel.Children.Add(new ShelfGameInfo { Model = new GameModel(game), IncludeTitle = false, ProgressLookOverride = Settings,
                TextSizeOverride = size, TextBrushOverride = MetadataBrush, Settings = new ShelveProperties
            {
                ShowPlaytime = Settings.ShowPlaytime, ShowLastPlayed = Settings.ShowLastPlayed, ShowSource = Settings.ShowSource, ShowSourceIcon = Settings.ShowSource,
                ShowAchievementProgress = Settings.ShowAchievements, ShowAchievementTrophy = true, TitleDisplay = ShelfTitleDisplay.Hide,
                MetadataIconSize = Settings.MatchMetadataIconSize ? size : Settings.MetadataIconSize,
                // Step 25.3: more lines and the shelf info card's formats and achievement progress looks.
                ShowPlayCount = Settings.ShowActivityPlayCount, ShowCompletionStatus = Settings.ShowActivityCompletion, ShowFavoriteBadge = Settings.ShowActivityFavorite,
                ShowInstallationStatus = Settings.ShowActivityInstallation, ShowDateAdded = Settings.ShowActivityAdded,
                ShowInfoLabels = Settings.NameEachField, InfoLayout = Settings.FieldLayout, InfoSeparator = Settings.FieldSeparator, InfoChipColor = Settings.ChipColor,
                InfoChipCornerRadius = Settings.ChipCornerRadius, InfoDateFormat = Settings.DateFormat, PlaytimeFormat = Settings.PlaytimeFormat,
                AchievementDataSource = Settings.AchievementDataSource, AchievementStyle = Settings.AchievementStyle, AchievementFill = Settings.AchievementFill, AchievementAnimation = Settings.AchievementAnimation,
                AchievementTextTemplate = Settings.AchievementTextTemplate, AchievementBarHeight = Settings.AchievementBarHeight, AchievementRingSize = Settings.AchievementRingSize,
                AchievementCustomColors = Settings.AchievementCustomColors, AchievementBarColor = Settings.AchievementBarColor, AchievementTrackColor = Settings.AchievementTrackColor,
                AchievementHighlightComplete = Settings.AchievementHighlightComplete, AchievementCompleteColor = Settings.AchievementCompleteColor,
                HoverRespectWindowsAnimations = !Settings.PlayAnimationsAnyway
            } });
        }
        private void RenderSections()
        {
            if (Includes(FeaturedGameSection.GameDetails) && Settings.ShowGameDetails) AddFields(FeaturedGameSection.GameDetails,Settings.DetailsHeading,new[] {
                Settings.ShowPlatforms ? new Field("Platforms",Names(game.Platforms)) : null,
                Settings.ShowGenres ? new Field("Genres",Names(game.Genres)) : null,
                Settings.ShowReleaseDate ? new Field("Release date",ReleaseDateText(game.ReleaseDate)) : null,
                Settings.ShowDevelopers ? new Field("Developers",Names(game.Developers)) : null,
                Settings.ShowPublishers ? new Field("Publishers",Names(game.Publishers)) : null,
                Settings.ShowSeries ? new Field("Series",Names(game.Series)) : null,
                Settings.ShowAgeRatings ? new Field("Age rating",Names(game.AgeRatings)) : null,
                Settings.ShowRegions ? new Field("Region",Names(game.Regions)) : null
            });
            if (Includes(FeaturedGameSection.LibraryInformation) && Settings.ShowLibraryDetails) AddFields(FeaturedGameSection.LibraryInformation,Settings.LibraryHeading,new[] {
                Settings.ShowCompletionStatus ? new Field("Completion status",game.CompletionStatus?.Name) : null,
                Settings.ShowCategories ? new Field("Categories",Names(game.Categories)) : null,
                Settings.ShowTags ? new Field("Tags",Names(game.Tags)) : null,
                Settings.ShowFeatures ? new Field("Features",Names(game.Features)) : null,
                Settings.ShowDateAdded ? new Field("Added",DateText(game.Added)) : null,
                Settings.ShowInstallationStatus ? new Field("Installation",game.IsInstalled ? "Installed" : "Not installed") : null,
                Settings.ShowVersion ? new Field("Version",game.Version) : null,
                Settings.ShowLibrarySource ? new Field("Library",game.Source?.Name) : null,
                Settings.ShowLibraryLastPlayed ? new Field("Last played",DateText(game.LastActivity) ?? "Never") : null,
                Settings.ShowLibraryPlaytime ? new Field("Playtime",ShelveProperties.FormatPlaytime(game.Playtime,Settings.PlaytimeFormat)) : null,
                Settings.ShowLibraryPlayCount ? new Field("Play count",game.PlayCount.ToString(CultureInfo.CurrentCulture)) : null,
                Settings.ShowLibraryFavorite ? new Field("Favorite",game.Favorite ? "Yes" : "No") : null,
                Settings.ShowModified ? new Field("Updated",DateText(game.Modified)) : null,
                Settings.ShowInstallDirectory && game.IsInstalled ? new Field("Folder",game.InstallDirectory) : null
            });
            if (Includes(FeaturedGameSection.Scores) && Settings.ShowScores) AddFields(FeaturedGameSection.Scores,Settings.ScoresHeading,new[] {
                Settings.ShowUserScore ? Score("User score",game.UserScore) : null,
                Settings.ShowCriticScore ? Score("Critic score",game.CriticScore) : null,
                Settings.ShowCommunityScore ? Score("Community score",game.CommunityScore) : null
            });
            if (Includes(FeaturedGameSection.Links) && Settings.ShowLinks && game.Links != null) RenderLinks();
        }
        // ---- Links ----
        public static List<Link> FilterLinks(IEnumerable<Link> source, string filter, int max)
        {
            var links = (source ?? Enumerable.Empty<Link>()).Where(link => link != null && Uri.TryCreate(link.Url,UriKind.Absolute,out var uri)
                && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)).ToList();
            var names = (filter ?? string.Empty).Split(',').Select(name => name.Trim()).Where(name => name.Length > 0).ToList();
            if (names.Count > 0)
                links = names.SelectMany(name => links.Where(link => (link.Name ?? string.Empty).IndexOf(name,StringComparison.CurrentCultureIgnoreCase) >= 0)).Distinct().ToList();
            return max > 0 ? links.Take(max).ToList() : links;
        }
        private static void OpenUrl(string url) => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
        private void RenderLinks()
        {
            var links = FilterLinks(game.Links,Settings.LinkFilter,Settings.MaxLinks);
            if (links.Count == 0) return;
            StartSection(FeaturedGameSection.Links); AddHeading(Settings.LinksHeading);
            var panel = new WrapPanel { HorizontalAlignment = Settings.ButtonAlignment }; ContentPanel.Children.Add(panel);
            foreach (var link in links)
            {
                var url = link.Url; var name = string.IsNullOrWhiteSpace(link.Name) ? link.Url : link.Name;
                Action open = () => OpenUrl(url);
                if (Settings.LinkStyle == FeaturedLinkStyle.Buttons) { AddButton(panel,name,open,LinkIcon(url)); continue; }
                var content = new StackPanel { Orientation = Orientation.Horizontal };
                var icon = LinkIcon(url); if (icon != null) { icon.Margin = new Thickness(0,0,5,0); content.Children.Add(icon); }
                var text = MetadataBlock(name); text.TextWrapping = TextWrapping.NoWrap; text.VerticalAlignment = VerticalAlignment.Center;
                if (Settings.LinkStyle == FeaturedLinkStyle.TextLinks) text.TextDecorations = TextDecorations.Underline;
                content.Children.Add(text);
                FrameworkElement element = Settings.LinkStyle == FeaturedLinkStyle.Chips ? (FrameworkElement)Chip(content) : new Border { Child = content, Background = Brushes.Transparent, Margin = new Thickness(0,0,14,6) };
                element.Cursor = System.Windows.Input.Cursors.Hand; element.ToolTip = url;
                WindowChrome.SetIsHitTestVisibleInChrome(element,true);
                element.MouseLeftButtonUp += (sender,args) => { if (!ActionsBlocked()) { args.Handled = true; Run(open,"Open link"); } };
                panel.Children.Add(element);
            }
        }
        // ---- Actions ----
        private bool AnotherGameAvailable => Settings.ShowAnotherGameButton && (Settings.IsRandomSource || (Settings.IsSortedSource && Settings.CandidateCount > 1));
        private void RenderActions()
        {
            var current = game;
            var actions = new List<Tuple<string,string,Action>>();
            if (Settings.ShowPlayButton) actions.Add(Tuple.Create(current.IsInstalled ? Settings.PlayLabel : Settings.InstallLabel,current.IsInstalled ? "▶" : "⬇",
                (Action)(() => { if (current.IsInstalled) Utils.GameLaunchCoordinator.StartFromStartPage(current,"Featured game"); else Api.InstallGame(current.Id); })));
            if (Settings.ShowLibraryButton) actions.Add(Tuple.Create(Settings.LibraryLabel,"☰",(Action)(() => { Api.MainView.SwitchToLibraryView(); Api.MainView.SelectGame(current.Id); })));
            if (Settings.ShowFavoriteButton) actions.Add(Tuple.Create(current.Favorite ? "Remove from favorites" : "Add to favorites",current.Favorite ? "★" : "☆",
                (Action)(() => { current.Favorite = !current.Favorite; Api.Database.Games.Update(current); })));
            if (Settings.ShowFolderButton && current.IsInstalled && !string.IsNullOrWhiteSpace(current.InstallDirectory))
                actions.Add(Tuple.Create("Open folder","▣",(Action)(() => {
                    var folder = Api.ExpandGameVariables(current,current.InstallDirectory);
                    if (System.IO.Directory.Exists(folder)) OpenUrl(folder);
                })));
            if (Settings.ShowManualButton && !string.IsNullOrWhiteSpace(current.Manual))
                actions.Add(Tuple.Create("Manual","ℹ",(Action)(() => {
                    var manual = current.Manual;
                    if (!Uri.TryCreate(manual,UriKind.Absolute,out var uri) || uri.IsFile) manual = Api.Database.GetFullFilePath(manual);
                    OpenUrl(manual);
                })));
            if (Settings.ShowFirstLinkButton && FilterLinks(current.Links,Settings.LinkFilter,1).FirstOrDefault() is Link first)
                actions.Add(Tuple.Create(string.IsNullOrWhiteSpace(first.Name) ? "Website" : first.Name,"↗",(Action)(() => OpenUrl(first.Url))));
            if (AnotherGameAvailable) actions.Add(Tuple.Create("Another game","↻",(Action)(() => { shuffle = true; dirty = true; QueueRefresh(); })));
            if (actions.Count == 0) return;
            StartSection(FeaturedGameSection.Actions); AddHeading(Settings.ActionsHeading);
            Panel panel = Settings.ButtonsVertical ? (Panel)new StackPanel() : new WrapPanel();
            panel.Margin = new Thickness(0,10,0,0); panel.HorizontalAlignment = Settings.ButtonAlignment;
            ContentPanel.Children.Add(panel);
            foreach (var action in actions) AddButton(panel,action.Item1,action.Item3,Settings.ShowButtonIcons ? action.Item2 : null);
        }
        private bool ActionsBlocked()
        {
            if (Settings.EditSectionLayout) return true;
            DependencyObject ancestor = this;
            while (ancestor != null && !(ancestor is GridNodeView)) ancestor = VisualTreeHelper.GetParent(ancestor);
            return (ancestor as FrameworkElement)?.DataContext is ViewModels.Layout.GridNodeViewModel model && model.EditModeEnabled;
        }
        private static void Run(Action action, string what)
        {
            try { action(); } catch (Exception ex) { LandingPageExtension.logger.Error(ex,"Featured game action failed: "+what); }
        }
        private void AddButton(Panel parent, string text, Action action, object icon = null)
        {
            var button = new Button { Padding = new Thickness(12*Settings.ButtonPaddingScale,6*Settings.ButtonPaddingScale,12*Settings.ButtonPaddingScale,6*Settings.ButtonPaddingScale) };
            var spacing = Settings.ButtonSpacing;
            button.Margin = Settings.ButtonsVertical ? new Thickness(0,0,0,spacing/2) : new Thickness(0,0,spacing,spacing/2);
            if (Settings.ButtonsVertical) button.HorizontalAlignment = Settings.ButtonAlignment == HorizontalAlignment.Stretch ? HorizontalAlignment.Stretch : HorizontalAlignment.Left;
            if (icon is string glyph) button.Content = glyph + "  " + text;
            else if (icon is UIElement image)
            {
                var content = new StackPanel { Orientation = Orientation.Horizontal };
                ((FrameworkElement)image).Margin = new Thickness(0,0,6,0); content.Children.Add(image);
                content.Children.Add(new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center }); button.Content = content;
            }
            else button.Content = text;
            if (IsStandalone)
            {
                button.FontSize = Settings.TextSize;
                if (Settings.UseCustomTextColor) button.Foreground = Brush(Settings.TextColor);
            }
            if (Settings.ButtonFontSize > 0) button.FontSize = Settings.ButtonFontSize;
            if (Settings.ButtonStyle != FeaturedButtonStyle.Theme) StyleButton(button);
            WindowChrome.SetIsHitTestVisibleInChrome(button,true);
            button.Click += (sender,args) => { if (!ActionsBlocked()) Run(action,text); };
            parent.Children.Add(button);
        }
        public Task InitializeAsync() => Task.CompletedTask;
        public Task OnViewShownAsync() { if (closed) return Task.CompletedTask; visible = true; Subscribe(); UpdateAutoScrollActivity(); if (renderPending && !dirty) RenderGame(); else UpdateLookTimers(); return RefreshSafely(); }
        public Task OnViewHiddenAsync() { visible = false; hoverTimer.Stop(); StopLook(); UpdateAutoScrollActivity(); if (Settings.EditSectionLayout) Settings.EditSectionLayout = false; return Task.CompletedTask; }
        public Task OnDayChangedAsync(DateTime time) { dirty = true; return visible ? RefreshSafely() : Task.CompletedTask; }
        public void OnViewClosed()
        {
            closed = true; visible = false; hoverTimer.Stop(); StopLook(); UpdateAutoScrollActivity();
            if (observed != null) observed.PropertyChanged -= SettingChanged;
            if (subscribed)
            {
                Api.Database.Games.ItemUpdated -= GamesUpdated; Api.Database.Games.ItemCollectionChanged -= GamesChanged;
                LandingPageExtension.Instance.FeaturedSelectionChanged -= SelectionChanged;
                LandingPageExtension.Instance.FeaturedHoverChanged -= HoverChanged;
                LandingPageExtension.Instance.FeaturedFallbackChanged -= FallbackChanged;
                GameFollowDefaults.Changed -= DefaultFollowChanged;
                subscribed = false;
            }
        }
    }
}
