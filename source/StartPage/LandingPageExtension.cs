using LandingPage.ViewModels;
using LandingPage.Views;
using Playnite.SDK;
using Playnite.SDK.Events;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.IO;
using LandingPage.Models;
using StartPage.SDK;
using LandingPage.Models.Layout;
using LandingPage.ViewModels.Layout;
using LandingPage.ViewModels.GameActivity;
using Newtonsoft.Json;
using PlayniteCommon.UI;
using System.Windows.Data;
using LandingPage.ViewModels.PlayniteAchievements;

namespace LandingPage
{
    public partial class LandingPageExtension : GenericPlugin, IStartPageExtension
    {
#pragma warning disable IDE0052 // Ungelesene private Member entfernen
        internal static readonly ILogger logger = new ExtensionDebugLogger(LogManager.GetLogger());
#pragma warning restore IDE0052 // Ungelesene private Member entfernen

        public static LandingPageExtension Instance { get; private set; } = null;

        internal LandingPageSettingsViewModel SettingsViewModel { get; set; }
        internal LandingPageSettings Settings => SettingsViewModel.Settings;

        private Utils.HostWindowDiagnostics hostWindowDiagnostics;
        private Models.LibraryStatisticsSource libraryStatistics;
        // Step 26.2: the library and the filter results every widget shares. Widgets ask for it from workers too.
        private Models.SharedLibrary sharedLibrary;
        public Models.SharedLibrary SharedLibrary
        {
            get
            {
                if (sharedLibrary != null) return sharedLibrary;
                if (PlayniteApi?.Database?.Games == null) return null;
                var created = new Models.SharedLibrary(PlayniteApi);
                if (System.Threading.Interlocked.CompareExchange(ref sharedLibrary, created, null) != null) created.Dispose();
                return sharedLibrary;
            }
        }
        internal Models.LibraryStatisticsSource LibraryStatistics => libraryStatistics ?? (libraryStatistics = new Models.LibraryStatisticsSource(PlayniteApi));
        private readonly Dictionary<Guid,LibraryStatisticsView> libraryStatisticsViews = new Dictionary<Guid,LibraryStatisticsView>();
        private Dictionary<Guid, FeaturedGameView> featuredGameViews = new Dictionary<Guid, FeaturedGameView>();
        internal Dictionary<Guid, ShelvesViewModel> shelvesViewModels = new Dictionary<Guid, ShelvesViewModel>();

        public Dictionary<string, List<StartPageViewArgs>> AllAvailableViews { get; set; } = new Dictionary<string, List<StartPageViewArgs>>();

        public override Guid Id { get; } = Guid.Parse("a6a3dcf6-9bfe-426c-afb0-9f49409ae0c5");

        internal Lazy<GameActivityViewModel> gameActivityViewModel;

        private BackgroundViewModel backgroundViewModel = null;
        public BackgroundViewModel BackgroundViewModel { get => backgroundViewModel ?? (backgroundViewModel = new BackgroundViewModel(PlayniteApi, this)); }

        internal Uri lastBackgroundUri = null;
        internal double lastBlur = 0;
        internal double lastBackgroundScale = 1;
        internal double lastAnimationDuration = 0;

        internal LandingPageView view = null;
        internal LandingPageView View
        {
            get
            {
                if (view == null)
                {
                    view = new LandingPageView(ViewModel);
                    view.Resources.Add("SettingsModel", SettingsViewModel);
                }
                return view;
            }
        }

        public List<Game> RunningGames { get; } = new List<Game>();

        internal LandingPageViewModel viewModel = null;
        internal LandingPageViewModel ViewModel
        {
            get
            {
                if (viewModel == null)
                {
                    ViewModels.SuccessStory.SuccessStoryViewModel successStory = null;
                    ViewModels.GameActivity.GameActivityViewModel gameActivity = null;
                    var successStoryPath = Directory.GetDirectories(PlayniteApi.Paths.ExtensionsDataPath, "SuccessStory", SearchOption.AllDirectories).FirstOrDefault();
                    if (!string.IsNullOrEmpty(successStoryPath))
                    {
                        successStory = new ViewModels.SuccessStory.SuccessStoryViewModel(successStoryPath, PlayniteApi, SettingsViewModel);
                        successStory.ParseAllAchievements();
                    }
                    else
                    {
                        successStory = new ViewModels.SuccessStory.SuccessStoryViewModel(null, PlayniteApi, SettingsViewModel);
                    }
                    var gameActivityPath = Directory.GetDirectories(PlayniteApi.Paths.ExtensionsDataPath, "GameActivity", SearchOption.AllDirectories).FirstOrDefault();
                    if (!string.IsNullOrEmpty(gameActivityPath))
                    {
                        gameActivity = new ViewModels.GameActivity.GameActivityViewModel(gameActivityPath, PlayniteApi, SettingsViewModel);
                        gameActivity.ParseAllActivites();
                    }
                    else
                    {
                        gameActivity = new ViewModels.GameActivity.GameActivityViewModel(null, PlayniteApi, SettingsViewModel);
                    }
                    viewModel = new LandingPageViewModel(PlayniteApi, this, SettingsViewModel, successStory, gameActivity);
                    foreach (var shelve in Settings.ShelveProperties)
                    {
                        //viewModel.ShelveViewModels.Add(new ShelveViewModel(shelve, PlayniteApi, viewModel));
                    }
                    viewModel.Update(true);
                }
                else
                {
                    viewModel.Update(false);
                }
                return viewModel;
            }
        }

        ProgressBar progressBar = null;
        TextBlock progressText = null;
        Button cancelButton = null;

        public string PlaceholderCoverPath { get; private set; }

        public LandingPageExtension(IPlayniteAPI api) : base(api)
        {
            Instance = this;
            Controls.NumberBoxRepair.Register();
            SettingsViewModel = new LandingPageSettingsViewModel(this);
            DashboardGameFilter.SetGlobal(Settings?.GlobalGameFilter);
            DashboardGameFilter.GlobalChanged += () => BackgroundViewModel?.RefreshAfterGlobalFilter();
            Properties = new GenericPluginProperties
            {
                HasSettings = true
            };

            gameActivityViewModel = new Lazy<GameActivityViewModel>(() =>
            {
                string gameActivityPath = null;
                string path = Path.Combine(PlayniteApi.Paths.ExtensionsDataPath, "afbb1a0d-04a1-4d0c-9afa-c6e42ca855b4", "GameActivity");
                if (Directory.Exists(path))
                {
                    gameActivityPath = path;
                }

                if (!string.IsNullOrEmpty(gameActivityPath))
                {
                    var model = new GameActivityViewModel(gameActivityPath, PlayniteApi, SettingsViewModel);
                    return model;
                }
                return null;
            }, LazyThreadSafetyMode.ExecutionAndPublication);
            Utils.StartupTrace.Start(Application.Current?.Dispatcher);
            StartLaunchIntro();
        }

        // Launch intro: open the global whole-window intro while Playnite is still loading (Desktop mode only).
        private void StartLaunchIntro()
        {
            try
            {
                if (PlayniteApi?.ApplicationInfo?.Mode != ApplicationMode.Desktop) return;
                var intro = Settings?.StartupIntro;
                if (intro == null || !intro.Enabled || !intro.PlayWhileLoading || intro.Coverage != LandingPage.Settings.IntroCoverage.PlayniteWindow
                    || intro.Repeat != LandingPage.Settings.IntroRepeat.OncePerSession) return;
                // Step 25.8: Playnite starts minimized or in the tray: no window to cover yet (see PlayStartupIntroAtLaunch).
                if (Utils.LaunchIntro.StartsHidden(PlayniteApi.Paths?.ConfigurationPath)) { logger.Debug("Launch intro: Playnite starts hidden; waiting for its window."); return; }
                var bounds = Utils.LaunchIntro.MainWindowBounds(PlayniteApi.Paths?.ConfigurationPath,out var maximized);
                if (Utils.LaunchIntro.Start(intro,bounds,maximized || intro.LaunchFullScreen)) Utils.IntroHost.GlobalPlayed = true;
            }
            catch (Exception ex) { logger.Warn(ex,"Launch intro could not start."); }
        }

        internal StartPageView startPageView;
        internal StartPageViewModel startPageViewModel;
        // Step 25.5: one view model per Most played instance (the widget can be on several pages; its timeframes and look are shared settings).
        private readonly Dictionary<Guid, MostPlayedViewModel> mostPlayedViewModels = new Dictionary<Guid, MostPlayedViewModel>();

        public override IEnumerable<GameMenuItem> GetGameMenuItems(GetGameMenuItemsArgs args)
        {
            if (args.Games.Count == 1 && !string.IsNullOrEmpty(args.Games[0].BackgroundImage))
            {
                Action<GameMenuItemActionArgs> action = null;
                var path = args.Games[0].BackgroundImage;
                if (path.StartsWith("http", StringComparison.InvariantCultureIgnoreCase)
                    || File.Exists(path))
                {
                    if (Uri.TryCreate(path, UriKind.RelativeOrAbsolute, out var url))
                    {
                        action = a => { Settings.BackgroundImageUri = url; Settings.BackgroundImagePath = a.Games[0].Name; };
                    }
                    ;
                }
                else if (PlayniteApi.Database.GetFullFilePath(path) is string databasePath)
                {
                    if (Uri.TryCreate(databasePath, UriKind.RelativeOrAbsolute, out var url))
                    {
                        action = a => { Settings.BackgroundImageUri = url; Settings.BackgroundImagePath = a.Games[0].Name; };
                    }
                    ;
                }
                if (action != null)
                {
                    yield return new GameMenuItem
                    {
                        Action = action,
                        Description = ResourceProvider.GetString("LOC_SPG_SetGameAsBackground")
                    };
                }
            }
        }


        private static Image CreateSidebarIcon()
        {
            var bitmap = new System.Windows.Media.Imaging.BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            bitmap.DecodePixelWidth = 64;
            bitmap.UriSource = new Uri(Path.Combine(Path.GetDirectoryName(typeof(LandingPageExtension).Assembly.Location), "icon.png"));
            bitmap.EndInit();
            bitmap.Freeze();
            return new Image { Source = bitmap, Width = 24, Height = 24, Stretch = Stretch.Uniform };
        }

        public override IEnumerable<SidebarItem> GetSidebarItems()
        {
            var items = new List<SidebarItem>();



            items.Add(new SidebarItem
            {
                Type = SiderbarItemType.View,
                Title = "Start Page",
                Visible = true,
                Opened = ViewOpened,
                Closed = ViewClosed,
                Icon = new TextBlock { Text = "", FontFamily = ResourceProvider.GetResource<FontFamily>("FontIcoFont") }
            });

            return items;
        }

        public override void OnDesktopControllerButtonStateChanged(OnControllerButtonStateChangedArgs args)
        {
            if (args.State != ControllerInputState.Pressed) return;
            Application.Current?.Dispatcher.InvokeAsync(() =>
            {
                if (PlayniteApi.ApplicationInfo.Mode != ApplicationMode.Desktop) return;
                try
                {
                    if (LandingPageSettingsView.TryCaptureControllerInput(args.Button)) return;
                    if (isViewOpen) startPageView?.NavigateWithController(args.Button);
                }
                catch (Exception ex) { logger.Warn(ex, "Dashboard controller navigation failed."); }
            });
        }

        private Control ViewOpened()
        {
            Task initTask = Task.CompletedTask;
            if (startPageView == null)
            {
                Utils.StartupTrace.Step("creating the dashboard");
                DashboardPages.Ensure(Settings);
                startPageViewModel = new StartPageViewModel(PlayniteApi, this, SettingsViewModel, new GridNodeViewModel(Settings.GridLayout), BackgroundViewModel);
                Utils.StartupTrace.Step("dashboard model created");

                Application.Current.Dispatcher.BeginInvoke(new Action(async () =>
                {
                    // async void lambda: a failure must not reach Playnite's dispatcher.
                    try { Utils.StartupTrace.Step("initializing the widgets"); await startPageViewModel.Inititalize(); Utils.StartupTrace.Step("widgets initialized and opened"); Models.TextPlaceholders.WarmFontNames(); }
                    catch (Exception ex) { logger.Error(ex, "StartPage dashboard initialization failed."); }
                }), System.Windows.Threading.DispatcherPriority.Background);


                var view = new StartPageView
                {
                    DataContext = startPageViewModel
                };
                Utils.StartupTrace.Step("dashboard view created");

                BindDashboardProgress(view);

                startPageView = view;
            }
            else
            {
                Application.Current.Dispatcher.BeginInvoke(new Action(async () =>
                {
                    // async void lambda: a failure must not reach Playnite's dispatcher.
                    try { await Task.Delay(100); await startPageViewModel.Opened(); }
                    catch (Exception ex) { logger.Error(ex, "StartPage dashboard could not be opened again."); }
                }), System.Windows.Threading.DispatcherPriority.Background);
            }

            Application.Current.Dispatcher.InvokeAsync(() =>
            {
                if (globalBackground is BackgroundView)
                {
                    UpdateGlobalBackgroundVisibility();
                }
            });

            isViewOpen = true;
            UpdateGlobalBackgroundVisibility();
            QueuePlayniteChrome();

            return startPageView;
        }

        private async void ViewClosed()
        {
            isViewOpen = false;
            UpdateGlobalBackgroundVisibility();
            QueuePlayniteChrome();
            if (startPageView?.DataContext is StartPageViewModel model)
            {
                // async void: an exception here would reach Playnite's dispatcher and crash it.
                try { await model.Closed(); }
                catch (Exception ex) { logger.Error(ex, "Unable to close the StartPage dashboard cleanly."); }
            }

        }

        // Step 25.18: hides the SDK method: safe against interrupted writes, skips unchanged settings, never throws.
        internal bool SavePluginSettings(LandingPageSettings settings) => Utils.SettingsStore.Save(Utils.SettingsStore.PathFor(this), settings);

        private Dictionary<string,Guid> previewFallbackGames;
        internal event EventHandler FeaturedFallbackChanged;
        internal void NotifyPreviewFallbackChanged() => FeaturedFallbackChanged?.Invoke(this,EventArgs.Empty);
        internal Game GetPreviewFallback(Settings.FeaturedGameSettings options, bool ignoreGlobalFilter = false)
        {
            Func<Game,bool> matches = candidate => DashboardGameFilter.Matches(candidate, ignoreGlobalFilter) && (options.IncludeHidden || !candidate.Hidden) && (!options.InstalledOnly || candidate.IsInstalled)
                && ((options.Source != LandingPage.Settings.FeaturedGameSource.RandomFavorite && !options.FavoritesOnly) || candidate.Favorite);
            var layout = Settings.GridLayout;
            if(layout != null && shelvesViewModels != null)
            {
                foreach(var node in layout.Enumerate())
                {
                    var properties = node.ViewProperties;
                    if(properties?.ViewId != "GameShelves" || !shelvesViewModels.TryGetValue(properties.InstanceId,out var shelves)) continue;
                    foreach(var shelf in shelves.ShelveViewModels)
                    {
                        var models = shelf.CollectionViewSource?.View?.Cast<object>().OfType<Models.GameModel>() ?? shelf.Games;
                        foreach(var model in models)
                        {
                            if(model.Game == null) continue;
                            var candidate = PlayniteApi.Database.Games.Get(model.Game.Id);
                            if(matches(candidate)) return candidate;
                        }
                    }
                }
            }
            if(previewFallbackGames == null) previewFallbackGames = new Dictionary<string,Guid>();
            var key = Settings.ActiveDashboardPageId+":"+ignoreGlobalFilter+":"+options.IncludeHidden+":"+options.InstalledOnly+":"+(options.Source == LandingPage.Settings.FeaturedGameSource.RandomFavorite || options.FavoritesOnly);
            if(previewFallbackGames.TryGetValue(key,out var id) && matches(PlayniteApi.Database.Games.Get(id))) return PlayniteApi.Database.Games.Get(id);
            var randomOptions = new Settings.FeaturedGameSettings { Source = options.Source == LandingPage.Settings.FeaturedGameSource.RandomFavorite || options.FavoritesOnly ? LandingPage.Settings.FeaturedGameSource.RandomFavorite : LandingPage.Settings.FeaturedGameSource.Random, IncludeHidden = options.IncludeHidden, InstalledOnly = options.InstalledOnly };
            var random = Models.FeaturedGameSelection.Select(Models.SharedLibrary.Shown(ignoreGlobalFilter),randomOptions,null,false);
            if(random != null) previewFallbackGames[key] = random.Id;
            return random;
        }
        internal event EventHandler FeaturedSelectionChanged;
        internal event EventHandler FeaturedHoverChanged;
        internal Game FeaturedSelectedGame { get; private set; }
        internal Game FeaturedHoveredGame { get; private set; }
        internal Game LastFeaturedHoveredGame { get; private set; }
        private object featuredHoverOwner, featuredHoverGroup;
        // Step 25.18 (owner report): with "keep the last hovered game", widgets that show the hovered, else the selected game stay on
        // the last hovered one until another game is selected (they went back to the library list's selection at once).
        private bool selectedAfterHover;
        internal static bool KeepsHovered(bool keepLast) => keepLast && Instance?.selectedAfterHover != true;
        internal void SetFeaturedHoveredGame(Game game, object owner, object group)
        {
            if (game == null && !ReferenceEquals(owner,featuredHoverOwner)) return;
            featuredHoverOwner = game == null ? null : owner;
            featuredHoverGroup = game == null ? null : group;
            if (game != null) { LastFeaturedHoveredGame = game; selectedAfterHover = false; }
            if (ReferenceEquals(FeaturedHoveredGame,game)) return;
            FeaturedHoveredGame = game;
            ExtensionDiagnostics.RecordAsync(this,$"Game preview hover context: game={game?.Id}, last={LastFeaturedHoveredGame?.Id}.");
            FeaturedHoverChanged?.Invoke(this,EventArgs.Empty);
        }
        internal void ClearFeaturedHoveredGame(object group)
        {
            if (ReferenceEquals(group,featuredHoverGroup)) SetFeaturedHoveredGame(null,featuredHoverOwner,group);
        }


        // Step 25.13 (launcher dashboards): a click on a dashboard game makes it the selected game for the game widgets
        // (Source: selected game, or hovered or selected), like a launcher's game page, without leaving StartPage. Playnite's
        // own selection is not changed; selecting a game in Playnite's library later replaces it.
        public void ShowGameOnDashboard(Game game)
        {
            if (game == null) return;
            selectedAfterHover |= game.Id != FeaturedSelectedGame?.Id || FeaturedHoveredGame == null;
            FeaturedSelectedGame = game;
            if (viewModel != null) viewModel.LastSelectedGame = game;
            backgroundViewModel?.ShowDashboardGame(game);
            ExtensionDiagnostics.RecordAsync(this,$"Game shown on the dashboard: {game.Id}.");
            FeaturedSelectionChanged?.Invoke(this, EventArgs.Empty);
            DashboardGameShown?.Invoke(this, EventArgs.Empty);
        }
        internal event EventHandler DashboardGameShown;

        public override void OnGameSelected(OnGameSelectedEventArgs args)
        {
            ExtensionDiagnostics.Record(this, "Lifecycle: OnGameSelected");
            var selectedGame = args.NewValue?.FirstOrDefault();
            if (selectedGame != null && selectedGame.Id != FeaturedSelectedGame?.Id) selectedAfterHover = true;
            FeaturedSelectedGame = selectedGame;
            FeaturedSelectionChanged?.Invoke(this, EventArgs.Empty);
            if (viewModel != null)
            {
                if (args.NewValue?.FirstOrDefault() is Game last)
                {
                    viewModel.LastSelectedGame = last;
                }
            }
            if (backgroundViewModel is BackgroundViewModel model)
            {
                if (args.NewValue?.FirstOrDefault() is Game last)
                {
                    model.LastSelectedGame = last;
                }
            }
        }

        public override void OnGameInstalled(OnGameInstalledEventArgs args)
        {
            ExtensionDiagnostics.Record(this, "Lifecycle: OnGameInstalled");
            // Add code to be executed when game is finished installing.
        }

        public override void OnGameStarted(OnGameStartedEventArgs args)
        {
            ExtensionDiagnostics.Record(this, "Lifecycle: OnGameStarted");
            if (RunningGames.Count == 0 || RunningGames.All(game => game.Id == args.Game.Id))
            {
                ShowRunningGameBackground(args.Game);
            }
            RunningGames.AddMissing(args.Game);
            // Step 25.7: background GIFs/videos can pause, mute or turn down while a game runs.
            Controls.BackgroundMediaArtwork.SetGameRunning(true);
            RunOnUi(() => Utils.GameLaunchCoordinator.GameStarted(args.Game));
        }

        // Step 25.9: a game is about to start (Splash Plus shows its splash screen now).
        public override void OnGameStarting(OnGameStartingEventArgs args)
        {
            ExtensionDiagnostics.Record(this, "Lifecycle: OnGameStarting");
            RunOnUi(() => Utils.GameLaunchCoordinator.GameStarting(args.Game));
        }

        public override void OnGameStopped(OnGameStoppedEventArgs args)
        {
            ExtensionDiagnostics.Record(this, "Lifecycle: OnGameStopped");
            // Step 25.5: achievement widgets, shelves and statistics refresh after a game closes (new unlocks), not on a timer.
            Models.AchievementDataWatcher.NotifyGameStopped();
            RunningGames.RemoveAll(game => game.Id == args.Game.Id);
            Controls.BackgroundMediaArtwork.SetGameRunning(RunningGames.Count > 0);
            var anyRunning = RunningGames.Count > 0;
            RunOnUi(() => Utils.GameLaunchCoordinator.GameStopped(args.Game, anyRunning));
            if (startPageViewModel == null)
            {
                return;
            }
            if (RunningGames.Count == 0)
            {
                RestoreRunningGameBackground();
            }
            else
            {
                if (!string.IsNullOrEmpty(RunningGames.Last().BackgroundImage) && Uri.TryCreate(PlayniteApi.Database.GetFullFilePath(RunningGames.Last().BackgroundImage), UriKind.RelativeOrAbsolute, out var uri))
                {
                    startPageViewModel.BackgroundViewModel.BackgroundImagePath = uri;
                }
            }
        }

        private void GamesUpdatedForLaunch(object sender, ItemUpdatedEventArgs<Game> args)
        {
            if (Utils.GameLaunchCoordinator.Current == null || args?.UpdatedItems == null) return;
            foreach (var update in args.UpdatedItems)
            {
                var game = update.NewData;
                RunOnUi(() => Utils.GameLaunchCoordinator.GameUpdated(game));
            }
        }

        private static void RunOnUi(Action action)
        {
            var dispatcher = Application.Current?.Dispatcher;
            Action safe = () => { try { action(); } catch (Exception ex) { logger.Error(ex, "StartPage game launch handling failed."); } };
            if (dispatcher == null || dispatcher.CheckAccess()) safe();
            else dispatcher.BeginInvoke(safe);
        }

        // "Show the running game's background": switches the dashboard background to the game's (step 25.9: already when
        // the game starts, under a splash screen). Safe to call again for the same launch.
        private bool runningBackgroundShown;
        internal void ShowRunningGameBackground(Game game)
        {
            if (game == null || startPageViewModel?.BackgroundViewModel == null || !Settings.ShowCurrentlyPlayedBackground) return;
            if (!runningBackgroundShown)
            {
                runningBackgroundShown = true;
                lastBackgroundUri = startPageViewModel.BackgroundViewModel.BackgroundImagePath;
                lastBlur = Settings.BlurAmount;
                lastBackgroundScale = Settings.RenderScale;
                lastAnimationDuration = Settings.AnimationDuration;
                Settings.AnimationDuration = 0;
                if (Settings.DisableBlurForCurrentlyPlayed)
                {
                    Settings.BlurAmount = 0;
                    Settings.RenderScale = 1;
                }
            }
            if (!string.IsNullOrEmpty(game.BackgroundImage) && Uri.TryCreate(PlayniteApi.Database.GetFullFilePath(game.BackgroundImage), UriKind.RelativeOrAbsolute, out var uri))
            {
                startPageViewModel.BackgroundViewModel.BackgroundImagePath = uri;
            }
        }

        // Puts the dashboard background back after the last game closed, or when a start was cancelled.
        internal void RestoreRunningGameBackground()
        {
            if (RunningGames.Count > 0 || !runningBackgroundShown) return;
            runningBackgroundShown = false;
            if (lastBackgroundUri != null && startPageViewModel?.BackgroundViewModel != null)
            {
                startPageViewModel.BackgroundViewModel.BackgroundImagePath = lastBackgroundUri;
            }
            Settings.BlurAmount = lastBlur;
            Settings.RenderScale = lastBackgroundScale;
            Settings.AnimationDuration = lastAnimationDuration;
            lastBackgroundUri = null;
        }

        // Step 25.9: a game is starting: end intros, page transitions and the dashboard reveal so their sound and motion
        // do not play under the splash screen.
        internal void StopDashboardMotionForLaunch()
        {
            Utils.IntroHost.SkipCurrent();
            startPageView?.StopMotionForLaunch();
        }

        // Step 25.9: after the last game closed: back to StartPage, to the page the game was started from, and the reveal.
        internal async void AfterGameClosed(Utils.LaunchRecord record)
        {
            try
            {
                var options = Settings?.GameLaunch;
                if (options == null || !options.IsActive || !(options.ReturnToStartPage || options.ReturnToLaunchPage || options.ReplayRevealAfterGame)) return;
                if (PlayniteApi.ApplicationInfo.Mode != ApplicationMode.Desktop) return;
                // Playnite restores (or reopens) its window after the game: wait for it, at most 30 s.
                var window = Utils.IntroHost.MainWindow();
                await Task.WhenAny(Utils.IntroHost.WaitUntilShownAsync(window), Task.Delay(30000));
                await Task.Delay(250);
                if (!Utils.IntroHost.IsShown(window)) return;
                var opened = false;
                if (options.ReturnToStartPage && !(startPageView?.IsVisible ?? false)) opened = OpenStartPageView();
                if (options.ReturnToLaunchPage && record != null && record.FromStartPage && record.PageId != Guid.Empty && startPageViewModel != null
                    && startPageViewModel.SelectedPageId != record.PageId && Settings.DashboardPages.FirstOrDefault(item => item.Id == record.PageId) is Models.DashboardPage page)
                {
                    await startPageViewModel.SwitchPageAsync(page);
                }
                if (options.ReplayRevealAfterGame && !opened && startPageView?.IsVisible == true) await startPageView.PlayStartupAnimationAsync(true);
            }
            catch (Exception ex) { logger.Warn(ex, "Returning to StartPage after the game failed."); }
        }

        // Selects StartPage in Playnite's sidebar (unsupported: Playnite has no API to open a sidebar view).
        internal bool OpenStartPageView()
        {
            try
            {
                var window = Utils.IntroHost.MainWindow(); if (window == null) return false;
                var panel = UiHelper.FindVisualChildren<StackPanel>(window, "PART_PanelSideBarItems").FirstOrDefault(); if (panel == null) return false;
                var button = panel.Children.OfType<Button>().FirstOrDefault(child => child.ToolTip?.ToString() == "Start Page");
                if (button?.Command == null || !button.Command.CanExecute(button)) return false;
                button.Command.Execute(button);
                return true;
            }
            catch (Exception ex) { logger.Debug(ex, "Could not open StartPage from the sidebar."); return false; }
        }

        public override void OnGameUninstalled(OnGameUninstalledEventArgs args)
        {
            ExtensionDiagnostics.Record(this, "Lifecycle: OnGameUninstalled");
            // Add code to be executed when game is uninstalled.
        }

        // Whole-window startup intro when Playnite launches. StartPage-area intros wait for StartPage to open.
        private void PlayStartupIntroAtLaunch()
        {
            // Owner report (step 26.2): the intro also played over Playnite's Fullscreen window. StartPage is Desktop only.
            if (PlayniteApi?.ApplicationInfo?.Mode != ApplicationMode.Desktop) return;
            if (Utils.LaunchIntro.IsRunning)
            {
                // The launch intro is already covering Playnite: tell it the window is up, and when the dashboard is ready.
                Application.Current?.Dispatcher.BeginInvoke(new Action(() => Utils.LaunchIntro.PlayniteReady = true),System.Windows.Threading.DispatcherPriority.ContextIdle);
                var started = DateTime.UtcNow;
                var readiness = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
                readiness.Tick += (sender,args) =>
                {
                    // Step 25.8 (owner report: the intro ended, the library showed, then StartPage opened still loading): when
                    // StartPage opens at startup, wait for its dashboard instead of giving up after 2 s; the intro's own
                    // maximum still bounds this. Without the startup override another view opens first: 2 s.
                    var ready = startPageViewModel != null ? !startPageViewModel.IsLoading && startPageViewModel.IsSelectedPageInitialized
                        : (DateTime.UtcNow - started).TotalSeconds >= (Settings.EnableStartupOverride ? 60 : 2);
                    if (ready || !Utils.LaunchIntro.IsRunning) { Utils.LaunchIntro.DashboardReady = true; readiness.Stop(); Utils.StartupTrace.Step("dashboard ready for the launch intro"); }
                };
                readiness.Start();
                return;
            }
            var intro = Settings.StartupIntro;
            if (!intro.Enabled || intro.Coverage != LandingPage.Settings.IntroCoverage.PlayniteWindow || Utils.IntroHost.GlobalPlayed) return;
            Utils.IntroHost.GlobalPlayed = true;
            Application.Current?.Dispatcher.BeginInvoke(new Action(async () =>
            {
                try
                {
                    // Step 25.8: Playnite started minimized or in the tray: play when its window is first shown, or skip.
                    var main = Utils.IntroHost.MainWindow();
                    if (!Utils.IntroHost.IsShown(main))
                    {
                        if (!intro.PlayWhenWindowOpens) return;
                        await Utils.IntroHost.WaitUntilShownAsync(main);
                    }
                    var target = Utils.IntroHost.Target(LandingPage.Settings.IntroCoverage.PlayniteWindow,startPageView);
                    await Utils.IntroHost.PlayAsync(target,intro,() => startPageViewModel == null || (!startPageViewModel.IsLoading && startPageViewModel.IsSelectedPageInitialized));
                }
                catch (Exception ex) { logger.Warn(ex,"Startup intro failed at launch."); }
            }),System.Windows.Threading.DispatcherPriority.Loaded);
        }

        public override void OnApplicationStarted(OnApplicationStartedEventArgs args)
        {
            ExtensionDiagnostics.Record(this, "Lifecycle: OnApplicationStarted");
            Utils.StartupTrace.Step("Playnite started (OnApplicationStarted)");
            StartUpdateChecks();
            Application.Current.Deactivated += OnApplicattionDeactivated;
            // Keep StartPage's drop-downs and context menus inside the Playnite window (owner report, step 25.3).
            Controls.PopupFit.Register();
            // Step 25.9: recognise splash screen windows (Splash Plus) and cancelled game starts.
            Utils.GameLaunchCoordinator.Hook();
            _ = SharedLibrary; // hears about changes before the widgets do
            PlayniteApi.Database.Games.ItemUpdated += GamesUpdatedForLaunch;
            PlayniteApi.Database.Games.ItemUpdated += (s, e) => { if (DashboardGameFilter.ChangesGlobal(e.UpdatedItems)) Application.Current?.Dispatcher.BeginInvoke(new Action(DashboardGameFilter.RaiseGlobal)); };
            // set cover path
            var extensionPath = typeof(LandingPageExtension).Assembly.Location;
            extensionPath = Path.GetDirectoryName(extensionPath);
            PlaceholderCoverPath = Path.Combine(PlayniteApi.Paths.ConfigurationPath, extensionPath, "PlaceholderCover.png");

            // create tags
            if (Settings.EnableTagCreation)
            {
                if (Settings.IgnoreTagId == Guid.Empty || PlayniteApi.Database.Tags.Get(Settings.IgnoreTagId) == null)
                {
                    Settings.IgnoreTagId = PlayniteApi.Database.Tags.Add("[SPG] Ignored").Id;
                }
                if (Settings.IgnoreMostPlayedTagId == Guid.Empty || PlayniteApi.Database.Tags.Get(Settings.IgnoreMostPlayedTagId) == null)
                {
                    Settings.IgnoreMostPlayedTagId = PlayniteApi.Database.Tags.Add("[SPG] Most Played Ignored").Id;
                }
            }
            //Settings.IgnoreTagId = PlayniteApi.Database.Tags.Add("[SPG] Ignored").Id;
            //Settings.IgnoreMostPlayedTagId = PlayniteApi.Database.Tags.Add("[SPG] Most Played Ignored").Id;
            PlayStartupIntroAtLaunch();
            AnnounceWelcomeGuide();
            var switchWithLowPrio = false;
            var parentWindow = Application.Current.Windows.Cast<Window>().FirstOrDefault(w => w.Name == "WindowMain");
            parentWindow?.Dispatcher.Invoke(() =>
            {
                hostWindowDiagnostics?.Dispose();
                hostWindowDiagnostics = new Utils.HostWindowDiagnostics(this,parentWindow);
                if (UiHelper.FindVisualChildren<ProgressBar>(parentWindow, "PART_ProgressGlobal").FirstOrDefault() is ProgressBar bar)
                {
                    progressBar = bar;
                }
                if (UiHelper.FindVisualChildren<TextBlock>(parentWindow, "PART_TextProgressText").FirstOrDefault() is TextBlock info)
                {
                    progressText = info;
                }
                if (UiHelper.FindVisualChildren<Button>(parentWindow, "PART_ButtonProgressCancel").FirstOrDefault() is Button bt)
                {
                    cancelButton = bt;
                }
            });
            //Settings.SwitchWithLowPriority = true;
            //SavePluginSettings(Settings);
            if (Settings.EnableStartupOverride || Settings.MoveToTopOfList)
            {
                logger.Debug("Looking for Playnite's main window.");
                var mainWindow = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.Name == "WindowMain");
                if (mainWindow == null)
                    logger.Debug("MainWindow could not be found.");
                if (mainWindow is Window)
                {
                    mainWindow.Dispatcher.InvokeAsync(new Action(async () =>
                    {
                        try
                        {
                            if (UiHelper.FindVisualChildren<StackPanel>(mainWindow, "PART_PanelSideBarItems").FirstOrDefault() is StackPanel panel)
                            {
                                IEnumerable<FrameworkElement> children = UiHelper.FindVisualChildren(panel);
                                int retries = 20;
                                IEnumerable<Button> sideBarButtons = panel.Children.OfType<Button>();
                                int delay = 50;
                                while (sideBarButtons.FirstOrDefault(child => child.ToolTip?.ToString() == Settings.StartPage) == null && retries > 0)
                                {
                                    logger.Debug($"Could not find any side bar items. Waiting {delay}ms and retrying. Remaining retries: {retries}.");
                                    await Task.Delay(delay);
                                    sideBarButtons = panel.Children.OfType<Button>();
                                    retries--;
                                }
                                logger.Debug($"Found side bar items:\n{string.Join("\n", sideBarButtons.Select(a => (a.ToolTip?.ToString())).OfType<string>())}");
                                if (sideBarButtons.FirstOrDefault(child => child.ToolTip?.ToString() == Settings.StartPage) is Button element)
                                {
                                    var childIndex = -1;
                                    if (Settings.MoveToTopOfList)
                                    {
                                        childIndex = panel.Children.Cast<FrameworkElement>().ToList().FindIndex(c => c.ToolTip?.ToString() == "Start Page");
                                        if (childIndex == -1)
                                            logger.Debug("Could not find StartPage side bar element.");
                                    }

                                    await panel.Dispatcher.BeginInvoke(new Action(() =>
                                    {
                                        if (childIndex > -1)
                                        {
                                            var child = panel.Children[childIndex];
                                            panel.Children.RemoveAt(childIndex);
                                            panel.Children.Insert(0, child);
                                        }

                                        if (Settings.EnableStartupOverride)
                                        {
                                            if (element.Command.CanExecute(element))
                                            {
                                                Utils.StartupTrace.Step("opening StartPage from the sidebar");
                                                element.Command.Execute(element);
                                                Utils.StartupTrace.Step("StartPage selected in the sidebar");
                                            }
                                        }
                                    }), switchWithLowPrio ? System.Windows.Threading.DispatcherPriority.ApplicationIdle : System.Windows.Threading.DispatcherPriority.DataBind);
                                }
                                else
                                {
                                    logger.Debug("Could not find StartPage side bar button.");
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            logger.Debug(ex, "Failed to move Start Page icon or open StartPage.");
                        }
                    }), switchWithLowPrio ? System.Windows.Threading.DispatcherPriority.ApplicationIdle : System.Windows.Threading.DispatcherPriority.DataBind);
                }
            }
            foreach (var plugin in PlayniteApi.Addons.Plugins)
            {
                if (plugin is IStartPageExtension extension)
                {
                    // Another extension's failure (or the same name used twice) must not stop StartPage from starting.
                    try
                    {
                        if (extension.GetAvailableStartPageViews() is StartPageExtensionArgs extensionArgs
                            && extensionArgs.Views != null
                            && extensionArgs.Views.Any())
                        {
                            var name = string.IsNullOrEmpty(extensionArgs.ExtensionName) ? plugin.GetType().Name : extensionArgs.ExtensionName;
                            var views = extensionArgs.Views.Select(v => new StartPageViewArgs(v, plugin.Id)).ToList();
                            if (AllAvailableViews.TryGetValue(name, out var listed)) listed.AddRange(views); else AllAvailableViews.Add(name, views);
                        }
                    }
                    catch (Exception ex) { logger.Error(ex, $"The widgets of the extension {plugin.GetType().Name} could not be listed."); }
                }
            }

            SetGlobalBackground();

            SettingsViewModel.SettingsChanged += SettingsViewModel_SettingsChanged;
            SettingsViewModel.PropertyChanged += (s, e) => { if (e.PropertyName == nameof(LandingPageSettingsViewModel.Settings)) { DashboardGameFilter.SetGlobal(Settings?.GlobalGameFilter); ApplyWindowBackdrop(); ApplyPlayniteChrome(); Utils.PerformancePolicy.Use(Settings?.Performance); Controls.AdaptiveColors.NotifyChanged(); Utils.DisplayCulture.Choice = Settings?.DateLanguage; } };
            ApplyWindowBackdrop();
            Utils.PerformancePolicy.Use(Settings?.Performance); Utils.PerformancePolicy.Hook(Utils.PlayniteWindowArea.MainWindow()); Utils.InteractionTrace.Hook(Utils.PlayniteWindowArea.MainWindow());
            Utils.PlayniteChrome.ToggleGesture = () => Settings?.EnablePageKeyboardShortcuts == true ? Settings.Shortcuts?.ToggleSidebar : null;
            QueuePlayniteChrome();
            Utils.DisplayCulture.Choice = Settings?.DateLanguage;
        }

        // Step 25.7: the Windows 11 window backdrop follows the settings live (also while the settings window is open, and
        // back after Cancel). Never in Fullscreen mode.
        private LandingPageSettings backdropSettings;
        internal void ApplyWindowBackdrop()
        {
            try
            {
                var settings = Settings; if (settings == null) return;
                if (!ReferenceEquals(backdropSettings, settings))
                {
                    if (backdropSettings != null) backdropSettings.PropertyChanged -= BackdropSettingChanged;
                    backdropSettings = settings; backdropSettings.PropertyChanged += BackdropSettingChanged;
                }
                if (PlayniteApi.ApplicationInfo.Mode == ApplicationMode.Fullscreen) { settings.WindowBackdropStatus = "Off in Fullscreen mode."; return; }
                var window = Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.Name == "WindowMain");
                if (window == null) { settings.WindowBackdropStatus = settings.WindowBackdrop == Utils.WindowBackdropKind.Off ? "Off." : "Applied when Playnite's window is open."; return; }
                settings.WindowBackdropStatus = Utils.WindowBackdrop.Apply(window, settings.WindowBackdrop, settings.WindowBackdropOpacity, settings.WindowBackdropDark);
            }
            catch (Exception ex) { logger.Warn(ex, "Window backdrop failed."); }
        }
        private void BackdropSettingChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(LandingPageSettings.PlayniteChrome)) ApplyPlayniteChrome();
            if (e.PropertyName == nameof(LandingPageSettings.Performance)) Utils.PerformancePolicy.Use(Settings?.Performance);
            if (e.PropertyName == nameof(LandingPageSettings.GlobalGameFilter)) DashboardGameFilter.SetGlobal(Settings?.GlobalGameFilter);
            if (e.PropertyName == nameof(LandingPageSettings.WindowBackdrop) || e.PropertyName == nameof(LandingPageSettings.WindowBackdropOpacity) || e.PropertyName == nameof(LandingPageSettings.WindowBackdropDark)) ApplyWindowBackdrop();
            // Step 25.7: widget colors (readable, Material You) repaint every widget.
            switch (e.PropertyName)
            {
                case nameof(LandingPageSettings.WidgetColorMode): case nameof(LandingPageSettings.MaterialSeedFromBackground): case nameof(LandingPageSettings.MaterialSeedColor):
                case nameof(LandingPageSettings.MaterialTone): case nameof(LandingPageSettings.MaterialSurfaces): case nameof(LandingPageSettings.MaterialSurfaceOpacity): case nameof(LandingPageSettings.KeepThemeTextReadable):
                    Controls.AdaptiveColors.NotifyChanged(); break;
            }
        }

        // Step 25.11: Playnite's sidebar and caption strip follow the settings live (also while the settings window is open,
        // and back after Cancel), only while StartPage is open unless "everywhere"; never in Fullscreen mode.
        private Settings.PlayniteChromeSettings chromeSettings;
        // The settings page shows Playnite's window live, so there the look is on in every view.
        private bool previewChrome;
        internal bool PreviewChrome { get => previewChrome; set { if (previewChrome == value) return; previewChrome = value; ApplyPlayniteChrome(); } }
        internal void ApplyPlayniteChrome()
        {
            try
            {
                var chrome = Settings?.PlayniteChrome; if (chrome == null) return;
                if (!ReferenceEquals(chromeSettings, chrome))
                {
                    if (chromeSettings != null) chromeSettings.Changed -= ChromeSettingChanged;
                    chromeSettings = chrome; chromeSettings.Changed += ChromeSettingChanged;
                }
                if (PlayniteApi.ApplicationInfo.Mode == ApplicationMode.Fullscreen) { Utils.PlayniteChrome.Restore(); chrome.Status = "Off in Fullscreen mode."; return; }
                Utils.PlayniteChrome.ApplyPage(Utils.PlayniteWindowArea.MainWindow(), chrome, isViewOpen || previewChrome, startPageViewModel?.SelectedPage);
            }
            catch (Exception ex) { logger.Warn(ex, "Changing Playnite's sidebar or top bar failed."); }
        }
        private void ChromeSettingChanged(object sender, EventArgs e) => ApplyPlayniteChrome();
        // After the view switch has laid out the window (the sidebar template and its buttons exist).
        private void QueuePlayniteChrome() => Application.Current?.Dispatcher.BeginInvoke(new Action(ApplyPlayniteChrome), System.Windows.Threading.DispatcherPriority.Loaded);

        private void SettingsViewModel_SettingsChanged(object sender, LandingPageSettings e)
        {
            ExtensionDiagnostics.Record(this, "Settings saved.");
            DashboardGameFilter.SetGlobal(e?.GlobalGameFilter);
            SetGlobalBackground();
        }

        private void BindDashboardProgress(StartPageView view)
        {
            if (!Settings.EnableGlobalProgressBar)
            {
                BindingOperations.ClearBinding(view.ProgressbarGrid, UIElement.VisibilityProperty);
                view.ProgressbarGrid.Visibility = Visibility.Collapsed;
                return;
            }
            if (progressText is TextBlock && progressBar is ProgressBar && cancelButton is Button)
            {
                view.ProgressbarGrid.SetBinding(UIElement.VisibilityProperty, new Binding(nameof(progressBar.Visibility)) { Source = progressBar });
                view.ProgressText.SetBinding(TextBlock.TextProperty, new Binding(nameof(progressText.Text)) { Source = progressText });
                view.ProgressBar.SetBinding(ProgressBar.ValueProperty, new Binding(nameof(progressBar.Value)) { Source = progressBar });
                view.ProgressBar.SetBinding(ProgressBar.MaximumProperty, new Binding(nameof(progressBar.Maximum)) { Source = progressBar });
                view.ProgressCancelButton.Command = cancelButton.Command;
            }
        }

        internal void RefreshDashboardPresentation()
        {
            if (Application.Current.Windows.OfType<Window>().Any(window => window.Name == "WindowMain"))
            {
                SetGlobalBackground();
            }
            if (startPageView is StartPageView view) BindDashboardProgress(view);
        }

        internal void UpdateGlobalBackgroundVisibility()
        {
            if (globalBackground == null) return;
            globalBackground.Visibility = (Settings.EnableGlobalBackground || Settings.BackgroundAppearance.AffectsPlayniteWindow)
                && (isViewOpen || Settings.ShowBackgroundOutsideStartPage) ? Visibility.Visible : Visibility.Collapsed;
            // Step 25.10: a theme's own whole-window background (Glassnite Desktop) is hidden while StartPage's shows.
            // The theme's glass pane under the view (Glassnite Desktop) is hidden while StartPage is open (owner report: it
            // cost a lot of performance under StartPage's animations, and StartPage covers it anyway).
            try { Utils.ThemeWindowBackground.Apply(Window.GetWindow(globalBackground) ?? Utils.PlayniteWindowArea.MainWindow(),Settings.HideThemeWindowBackground && globalBackground.Visibility == Visibility.Visible,Settings.HideThemeWindowBackground && isViewOpen); }
            catch (Exception ex) { logger.Debug(ex,"Hiding the theme's window background failed."); }
            if (isViewOpen) globalBackground.Opacity = 1;
            else globalBackground.SetBinding(UIElement.OpacityProperty,
                new Binding("Settings.GlobalBackgroundOpacity") { Source = SettingsViewModel });
        }
        private void SetGlobalBackground()
        {
            logger.Debug("Looking for Playnite's main window.");
            var mainWindow = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.Name == "WindowMain");
            if (mainWindow == null)
                logger.Debug("MainWindow could not be found.");
            if (mainWindow is Window)
            {
                mainWindow.Dispatcher.InvokeAsync(() =>
                {
                    try
                    {
                        if (UiHelper.FindVisualChildren<Grid>(mainWindow).FirstOrDefault() is Grid grid)
                        {
                            if (!grid.Children.OfType<BackgroundView>().Any())
                            {
                                globalBackground = new BackgroundView() { IsGlobalBackground = true, DataContext = BackgroundViewModel };
                                if (!isViewOpen)
                                {
                                    globalBackground.SetBinding(UIElement.OpacityProperty, new Binding("Settings.GlobalBackgroundOpacity") { Source = SettingsViewModel });
                                }

                                grid.Children.Insert(0, globalBackground);
                            }
                            UpdateGlobalBackgroundVisibility();
                        }
                    }
                    catch (Exception ex)
                    {
                        logger.Debug(ex, "Failed to find background image control.");
                    }
                });
            }
        }

        private void UnsetGlobalBackground()
        {
            logger.Debug("Looking for Playnite's main window.");
            var mainWindow = Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.Name == "WindowMain");
            if (mainWindow == null)
                logger.Debug("MainWindow could not be found.");
            if (mainWindow is Window)
            {
                mainWindow.Dispatcher.InvokeAsync(() =>
                {
                    try
                    {
                        if (UiHelper.FindVisualChildren<Grid>(mainWindow).FirstOrDefault() is Grid grid)
                        {
                            if (grid.Children.OfType<BackgroundView>().FirstOrDefault() is BackgroundView view)
                            {
                                BindingOperations.ClearAllBindings(view);
                                grid.Children.Remove(view);
                                globalBackground = null;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        logger.Debug(ex, "Failed to remove background image control.");
                    }
                }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            }
        }

        private void OnApplicattionDeactivated(object sender, EventArgs e)
        {
            ExtensionDiagnostics.Record(this,"Application deactivated; dashboard edit state preserved.");
        }

        public override void OnApplicationStopped(OnApplicationStoppedEventArgs args)
        {
            ExtensionDiagnostics.Record(this, "Lifecycle: OnApplicationStopped");
            Utils.UniPlaySongBridge.Release(); Utils.PerformancePolicy.Unhook(); Utils.InteractionTrace.Unhook();
            try { Utils.PlayniteChrome.Restore(); } catch (Exception ex) { logger.Warn(ex, "Playnite's sidebar could not be given back."); }
            try { Utils.WindowBackdrop.Restore(Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.Name == "WindowMain")); } catch (Exception ex) { logger.Warn(ex, "Window backdrop could not be removed."); }
            StopUpdateChecks();
            hostWindowDiagnostics?.Dispose(); hostWindowDiagnostics = null;
            foreach(var stats in libraryStatisticsViews.Values) stats.OnViewClosed();
            libraryStatistics?.Dispose(); sharedLibrary?.Dispose();
            if (featuredGameViews != null) { foreach (var featured in featuredGameViews.Values) featured.OnViewClosed(); featuredGameViews.Clear(); }
            // Add code to be executed when Playnite is shutting down.
            if (viewModel is LandingPageViewModel)
            {
                // Settings.ShelveProperties = viewModel.ShelveViewModels.Select(svm => svm.ShelveProperties).ToList();
            }
            if (startPageView?.DataContext is StartPageViewModel startPageViewModel)
            {
                if (lastBackgroundUri != null)
                {
                    if (startPageViewModel.BackgroundViewModel != null)
                        startPageViewModel.BackgroundViewModel.BackgroundImagePath = lastBackgroundUri;
                    Settings.BlurAmount = lastBlur;
                    Settings.RenderScale = lastBackgroundScale;
                    Settings.AnimationDuration = lastAnimationDuration;
                }
                startPageViewModel.CaptureCurrentPage();
                Settings.GridLayout = startPageViewModel.RootNodeViewModel.GridNode;
                foreach (var vm in shelvesViewModels)
                {
                    vm.Value.Shelves.TTL = 5;
                    Settings.ShelveInstanceSettings[vm.Key] = vm.Value.Shelves;
                }
                foreach (var page in Settings.DashboardPages)
                    foreach (var node in page.Layout.Enumerate())
                        if (node.ViewProperties is ViewProperties properties
                            && Settings.ShelveInstanceSettings.TryGetValue(properties.InstanceId, out var savedShelf)) savedShelf.TTL = 5;
                if (shelvesViewModels.Count > 0)
                {
                    Settings.ShelveInstanceSettings = Settings.ShelveInstanceSettings
                        .Where(item => item.Value.TTL > 0)
                        .ToDictionary(item => item.Key, item => item.Value);
                    foreach (var settings in Settings.ShelveInstanceSettings)
                    {
                        settings.Value.TTL--;
                    }
                }
            }


            // collapse layout
            if (Settings.GridLayout != null)
            {
                GridNode.Minimize(Settings.GridLayout, null);
            }
            SavePluginSettings(Settings);
            Utils.ProfileStore.Flush(); // a queued save would not run any more
            ExtensionDiagnostics.Flush();
        }

        public override void OnLibraryUpdated(OnLibraryUpdatedEventArgs args)
        {
            ExtensionDiagnostics.Record(this, "Lifecycle: OnLibraryUpdated");
            // Add code to be executed when library is updated.
        }

        public override ISettings GetSettings(bool firstRunSettings)
        {
            return SettingsViewModel;
        }

        public override UserControl GetSettingsView(bool firstRunSettings)
        {
            ExtensionDiagnostics.Record(this, "Settings view opened.");
            return new LandingPageSettingsView();
        }

        public StartPageExtensionArgs GetAvailableStartPageViews()
        {
            var views = new List<StartPageViewArgsBase>();
            var args = new StartPageExtensionArgs() { ExtensionName = "StartPage", Views = views };

            views.Add(new StartPageViewArgsBase
            {
                ViewId = "RecentAchivements",
                Name = ResourceProvider.GetString("LOC_SPG_RecentAchievementsView"),
                Description = ResourceProvider.GetString("LOC_SPG_RecentAchievementsDescription"),
                HasSettings = false,
                // Step 25.5: every instance has its own settings, so it can be on several pages.
                AllowMultipleInstances = true,
            });

            string gameActivityPath = null;
            string path2 = Path.Combine(PlayniteApi.Paths.ExtensionsDataPath, "afbb1a0d-04a1-4d0c-9afa-c6e42ca855b4", "GameActivity");
            if (Directory.Exists(path2))
            {
                gameActivityPath = path2;
            }
            if (!string.IsNullOrEmpty(gameActivityPath))
            {
                views.Add(new StartPageViewArgsBase
                {
                    ViewId = "WeeklyActivity",
                    Name = ResourceProvider.GetString("LOC_SPG_WeeklyActivityView"),
                    Description = ResourceProvider.GetString("LOC_SPG_WeeklyActivityDescription"),
                    AllowMultipleInstances = true
                });
            }

            views.Add(new StartPageViewArgsBase
            {
                ViewId = "GameShelves",
                Name = ResourceProvider.GetString("LOC_SPG_ShelvesView"),
                Description = ResourceProvider.GetString("LOC_SPG_ShelvesViewDescription"),
                HasSettings = true,
                AllowMultipleInstances = true
            });
            views.Add(new StartPageViewArgsBase
            {
                ViewId = "MostPlayed",
                Name = ResourceProvider.GetString("LOC_SPG_MostPlayedView"),
                Description = ResourceProvider.GetString("LOC_SPG_MostPlayedDescription"),
                HasSettings = true,
                AllowMultipleInstances = true
            });
            views.Add(new StartPageViewArgsBase
            {
                ViewId = "DigitalClock",
                Name = ResourceProvider.GetString("LOC_SPG_ClockView"),
                Description = ResourceProvider.GetString("LOC_SPG_ClockViewDescription"),
                AllowMultipleInstances = true,
            });
            views.Add(new StartPageViewArgsBase
            {
                ViewId = "TextWidget",
                Name = "Text",
                Description = "Custom headings and notes. Configure text and formatting in Appearance.",
                AllowMultipleInstances = true
            });
            views.Add(new StartPageViewArgsBase
            {
                ViewId = "ToolbarWidget", Name = "Toolbar",
                Description = "Configurable Playnite toolbar actions and dashboard page navigation. Configure in Appearance.",
                AllowMultipleInstances = true
            });
            views.Add(new StartPageViewArgsBase
            {
                ViewId = "ImageWidget",
                Name = "Image",
                Description = "Local images, banners, and logos with an optional website link. Configure in Appearance.",
                AllowMultipleInstances = true
            });
            views.Add(new StartPageViewArgsBase { ViewId = "DividerWidget", Name = "Divider / spacer", Description = "Configurable horizontal or vertical separator lines and empty space.", AllowMultipleInstances = true });
            views.Add(new StartPageViewArgsBase { ViewId = "ShortcutWidget", Name = "Shortcuts", Description = "Game, application, folder, file, website and link buttons, or a launcher grid, with configurable labels and icons.", AllowMultipleInstances = true });
            views.Add(new StartPageViewArgsBase { ViewId = "RandomGame", Name = "Random game picker", Description = "What should I play? Rolls through your games and lands on one, with filters, Roll again and Play.", AllowMultipleInstances = true });
            // Step 25.10: another extension's theme element (trailer, HowLongToBeat, Steam news, screenshots, music player...) for a game.
            views.Add(new StartPageViewArgsBase { ViewId = "ExtensionElement", Name = "Extension element", Description = "Shows a part another extension offers to themes, for the hovered, selected or last played game: Extra Metadata Loader trailers, HowLongToBeat times, Steam news and players, screenshots, UniPlaySong players, ImageRotater artwork and more.", AllowMultipleInstances = true });
            views.Add(new StartPageViewArgsBase { ViewId = "HowLongToBeatTimes", Name = "HowLongToBeat times", Description = "How long the hovered or selected game takes to beat (main story, extras, completionist...) from HowLongToBeat, with your playtime as progress.", AllowMultipleInstances = true });
            views.Add(new StartPageViewArgsBase { ViewId = "GameScreenshots", Name = "Screenshots", Description = "The game's screenshots from Screenshot Utilities and Steam Store Screenshots Viewer, as a slideshow, strip or grid; click to view them large.", AllowMultipleInstances = true });
            views.Add(new StartPageViewArgsBase { ViewId = "GameTrailer", Name = "Trailer", Description = "The game's trailer or micro trailer from Extra Metadata Loader, with video controls; its background without one.", AllowMultipleInstances = true });
            views.Add(new StartPageViewArgsBase { ViewId = "GameLogo", Name = "Game logo", Description = "The game's logo from Extra Metadata Loader or ImageRotater, else its name.", AllowMultipleInstances = true });
            views.Add(new StartPageViewArgsBase { ViewId = "MusicNowPlaying", Name = "Music now playing", Description = "What UniPlaySong is playing, with the game, progress and play/pause/next.", AllowMultipleInstances = true });
            views.Add(new StartPageViewArgsBase { ViewId = "SteamNews", Name = "Steam news", Description = "The hovered or selected game's Steam news with its pictures, like the Steam News Hub: picture, title, date and summary or the whole article, previous/next, click to read it.", AllowMultipleInstances = true });
            views.Add(new StartPageViewArgsBase { ViewId = "PlayniteWrapped", Name = "Playnite Wrapped", Description = "Your week, month or year in games as Playnite Wrapped counts it: total time against the period before, sessions, the longest session and the top games; opens Wrapped's story.", AllowMultipleInstances = true });
            views.Add(new StartPageViewArgsBase { ViewId = "PageTabs", Name = "Page tabs", Description = "Switch dashboard pages with a horizontal row or vertical list of named tabs.", AllowMultipleInstances = true });
            views.Add(new StartPageViewArgsBase { ViewId = "GameFilters", Name = "Game filters", Description = "Filter games across this dashboard with dropdowns and search.", AllowMultipleInstances = true });
            views.Add(new StartPageViewArgsBase { ViewId = "LauncherBrowser", Name = "Fullscreen game browser", Description = "Browse a cover gallery or rail with live game artwork, filters, previews and actions.", AllowMultipleInstances = true });
            views.Add(new StartPageViewArgsBase { ViewId = "LauncherRail", Name = "Game carousel", Description = "A cover row, column or gallery that drives selected-game widgets.", AllowMultipleInstances = true });
            views.Add(new StartPageViewArgsBase { ViewId = "LauncherSpotlight", Name = "Game spotlight", Description = "Artwork, logo, trailer, details and actions for the dashboard selection.", AllowMultipleInstances = true });
            views.Add(new StartPageViewArgsBase { ViewId = "GameLibraryList", Name = "Game library list", Description = "A searchable list of your games like a launcher's library sidebar (Steam, Xbox, GOG Galaxy): favorites, recent, every game with its icon; a click shows the game on the dashboard, a double-click plays.", AllowMultipleInstances = true });
            views.Add(new StartPageViewArgsBase { ViewId = "NotesWidget", Name = "Notes / checklist", Description = "A checklist or free notes you edit right on the dashboard (backlog, to-do, reminders).", AllowMultipleInstances = true });
            foreach (var entry in new[] { new[] { "AchievementProgress", "Achievement progress cards" }, new[] { "AchievementFinishNext", "Achievement finish next" }, new[] { "AchievementGoals", "Achievement goals" }, new[] { "GameAchievementList", "Game achievements list" } })
                views.Add(new StartPageViewArgsBase { ViewId = entry[0], Name = entry[1], Description = entry[0] == "GameAchievementList" ? "Individual achievements for the selected, hovered or pinned game. Configure in Appearance." : "Customizable achievement cards, rings, bars and game targets. Configure in Appearance.", AllowMultipleInstances = true });
            views.Add(new StartPageViewArgsBase { ViewId = "LibraryChart", Name = "Library chart", Description = "An independent library graph for game counts or playtime. Add multiple charts and configure each in Appearance.", AllowMultipleInstances = true });
            views.Add(new StartPageViewArgsBase { ViewId = "LibraryStatistics", Name = "Library statistics", Description = "Configurable game counters and total playtime. Configure in Appearance.", AllowMultipleInstances = true });
            foreach (var definition in Models.GameDetailWidgets.Definitions)
                views.Add(new StartPageViewArgsBase { ViewId = definition.Id, Name = definition.Name,
                    Description = "An independent game detail widget. Follow the selected or hovered game and configure fields in Appearance.", AllowMultipleInstances = true });
            views.Add(new StartPageViewArgsBase { ViewId = "FeaturedGame", Name = "Featured game",
                Description = "Pinned or automatic featured game with artwork, description and actions. Configure in Appearance.", AllowMultipleInstances = true });
            return args;
        }

        private Dictionary<Guid, AchievementWidgetView> achievementWidgetViews = new Dictionary<Guid, AchievementWidgetView>();
        private Task gameActivityTask = Task.CompletedTask;
        private BackgroundView globalBackground;
        internal BackgroundView GlobalBackgroundView => globalBackground as BackgroundView;
        private bool isViewOpen;

        public object GetStartPageView(string id, Guid instanceId)
        {
            if (LandingPage.Settings.AchievementWidgetSettings.IsWidget(id)) { if (achievementWidgetViews == null) achievementWidgetViews = new Dictionary<Guid, AchievementWidgetView>(); var achievement = new AchievementWidgetView(id); achievementWidgetViews[instanceId] = achievement; return achievement; }
            if(id == "LibraryStatistics" || id == "LibraryChart") { var stats = new LibraryStatisticsView(id == "LibraryChart"); libraryStatisticsViews[instanceId] = stats; return stats; }
            var detail = Models.GameDetailWidgets.Find(id);
            if (id == "FeaturedGame" || detail != null)
            {
                if (featuredGameViews == null) featuredGameViews = new Dictionary<Guid, FeaturedGameView>();
                var featured = new FeaturedGameView(detail); featuredGameViews[instanceId] = featured;
                return featured;
            }
            if (id == "GameShelves")
            {
                var viewModel = new ShelvesViewModel(PlayniteApi, this, SettingsViewModel, instanceId);
                // A recreated instance replaces its stale view model instead of failing on a duplicate key.
                if (shelvesViewModels.TryGetValue(instanceId, out var stale)) stale.OnViewClosed();
                shelvesViewModels[instanceId] = viewModel;
                return new ShelvesView { DataContext = viewModel };
            }
            if (id == "MostPlayed")
            {
                string gameActivityPath = null;
                string path = Path.Combine(PlayniteApi.Paths.ExtensionsDataPath, "afbb1a0d-04a1-4d0c-9afa-c6e42ca855b4", "GameActivity");
                if (Directory.Exists(path))
                {
                    gameActivityPath = path;
                }

                if (!string.IsNullOrEmpty(gameActivityPath))
                {
                    if (mostPlayedViewModels.TryGetValue(instanceId, out var stalePlayed)) stalePlayed.OnViewClosed();
                    var mostPlayedViewModel = mostPlayedViewModels[instanceId] = new MostPlayedViewModel(PlayniteApi, SettingsViewModel, gameActivityViewModel.Value);
                    var view = new MostPlayedView() { DataContext = mostPlayedViewModel };

                    return view;
                }
            }
            if (id == "ToolbarWidget") return new ToolbarWidgetView();
            if (id == "DividerWidget") return new DividerWidgetView();
            if (id == "ShortcutWidget") return new ShortcutWidgetView();
            if (id == "NotesWidget") return new NotesWidgetView();
            if (id == "PageTabs") return PageTabsView.CreateWidget();
            if (id == "GameFilters") return new GameFilterView();
            if (id == "LauncherBrowser" || id == "LauncherRail" || id == "LauncherSpotlight") return new LauncherView(id);
            if (id == "GameLibraryList") return new GameLibraryListView();
            if (id == "RandomGame") return new RandomGameView();
            if (id == "ExtensionElement") return new ExtensionElementView();
            if (id == "HowLongToBeatTimes") return new HowLongToBeatWidgetView();
            if (id == "GameScreenshots") return new ScreenshotsWidgetView();
            if (id == "GameTrailer") return new TrailerWidgetView();
            if (id == "GameLogo") return new LogoWidgetView();
            if (id == "MusicNowPlaying") return new NowPlayingWidgetView();
            if (id == "SteamNews") return new SteamNewsWidgetView();
            if (id == "PlayniteWrapped") return new WrappedWidgetView();
            if (id == "ImageWidget")
            {
                return new ImageWidgetView();
            }
            if (id == "TextWidget")
            {
                return new TextWidgetView();
            }
            if (id == "DigitalClock")
            {
                return new ClockView();
            }
            if (id == "WeeklyActivity")
            {
                string gameActivityPath = null;
                string path = Path.Combine(PlayniteApi.Paths.ExtensionsDataPath, "afbb1a0d-04a1-4d0c-9afa-c6e42ca855b4", "GameActivity");
                if (Directory.Exists(path))
                {
                    gameActivityPath = path;
                }
                if (!string.IsNullOrEmpty(gameActivityPath))
                {
                    var view = new GameActivityView() { DataContext = gameActivityViewModel.Value };
                    return view;
                }
            }
            return null;
        }

        public Control GetStartPageViewSettings(string id, Guid instanceId)
        {
            if (id == "MostPlayed")
            {
                return new Views.Settings.MostPlayedSettingsView() { DataContext = SettingsViewModel };
            }
            if (id == "GameShelves")
            {
                shelvesViewModels.TryGetValue(instanceId, out var liveShelves);
                return new Views.Settings.ShelvesSettingsView() { DataContext = new ViewModels.ShelvesSettingsViewModel(SettingsViewModel, Settings.ShelveInstanceSettings[instanceId], liveShelves) };
            }
            if (id == "RecentAchivements")
            {
                return new Views.Settings.AchievementsSettingsView() { DataContext = new AchievementsSettingsViewModel(Settings) };
            }
            return null;
        }

        public void OnViewRemoved(string viewId, Guid instanceId)
        {
            if (achievementWidgetViews?.TryGetValue(instanceId,out var achievement) == true) { achievement.OnViewClosed(); achievementWidgetViews.Remove(instanceId); }
            if((viewId == "LibraryStatistics" || viewId == "LibraryChart") && libraryStatisticsViews.TryGetValue(instanceId,out var stats)) { stats.OnViewClosed(); libraryStatisticsViews.Remove(instanceId); }
            if ((viewId == "FeaturedGame" || Models.GameDetailWidgets.Find(viewId) != null) && featuredGameViews?.TryGetValue(instanceId, out var featured) == true)
            { featured.OnViewClosed(); featuredGameViews.Remove(instanceId); }
            if (viewId == "GameShelves")
            {
                // Shelves on pages that were never opened have no view model; still drop their settings.
                if (shelvesViewModels.TryGetValue(instanceId, out var shelves)) shelves.OnViewClosed();
                shelvesViewModels.Remove(instanceId);
                Settings.ShelveInstanceSettings.Remove(instanceId);
            }
            if (viewId == "MostPlayed")
            {
                if (mostPlayedViewModels.TryGetValue(instanceId, out var played)) played.OnViewClosed();
                mostPlayedViewModels.Remove(instanceId);
            }
        }
    }
}
