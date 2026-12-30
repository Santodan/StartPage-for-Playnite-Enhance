using LandingPage.Converters;
using LandingPage.Models;
using LandingPage.Models.GameActivity;
using LandingPage.Models.Layout;
using Playnite.SDK;
using Playnite.SDK.Data;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PlayniteCommon.UI;
using System.IO;
using LandingPage.Settings;

namespace LandingPage
{
    // Step 25.8: Random = a different built-in effect (fade, slides, zooms, wipe) on every switch.
    public enum DashboardTransition { None, Fade, Slide, SlideFade, ZoomIn, ZoomOut, Wipe, Custom, Random }
    // Step 25.13: how the dashboard settings open: separate panels (as before) or one window with every page, widget and the profiles listed on the left.
    public enum DashboardSettingsWindowStyle { Panels, OneWindow }
    public enum DashboardSlideDirection { Automatic, Left, Right, Up, Down }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum BackgroundImageSource
    {
        [Description("LOC_SPG_BackgroundImageSourceLastPlayed")]
        LastPlayed,
        [Description("LOC_SPG_BackgroundImageSourceLastAdded")]
        LastAdded,
        [Description("LOC_SPG_BackgroundImageSourceMostPlayed")]
        MostPlayed,
        [Description("LOC_SPG_BackgroundImageSourceRandom")]
        Random,
        [Description("LOC_SPG_BackgroundImageSourceLastSelected")]
        LastSelected,
        [Description("LOC_SPG_BackgroundImageSourceLastHovered")]
        LastHovered
    }

    [Serializable]
    public class LayoutProperties : ObservableObject
    {
        internal GridLength upperRowHeight = new GridLength(1.0, GridUnitType.Star);
        public GridLength UpperRowHeight { get => upperRowHeight; set => SetValue(ref upperRowHeight, value); }

        internal GridLength lowerRowHeight = new GridLength(1.2, GridUnitType.Star);
        public GridLength LowerRowHeight { get => lowerRowHeight; set => SetValue(ref lowerRowHeight, value); }
    }

    public class LandingPageSettings : ObservableObject
    {
        private BackgroundAppearanceSettings backgroundAppearance = new BackgroundAppearanceSettings();
        public BackgroundAppearanceSettings BackgroundAppearance { get => backgroundAppearance; set => SetValue(ref backgroundAppearance,value ?? new BackgroundAppearanceSettings()); }
        private bool checkForUpdatesAutomatically = true;
        public bool CheckForUpdatesAutomatically { get => checkForUpdatesAutomatically; set => SetValue(ref checkForUpdatesAutomatically,value); }

        // workaround to get this module to be loaded by Playnite
        private Gu.Wpf.NumericInput.DoubleBox _ = new Gu.Wpf.NumericInput.DoubleBox();

        private AchievementsProvider _achievementsProvider = AchievementsProvider.SuccessStory;
        public AchievementsProvider SelectedAchievementsProvider
        {
            get => _achievementsProvider;
            set => SetValue(ref _achievementsProvider, value);
        }

        private bool hideScrollbarInShelves = false;
        public bool HideScrollbarInShelves { get => hideScrollbarInShelves; set => SetValue(ref hideScrollbarInShelves, value); }

        private bool fixGridSize = false;
        public bool FixGridSize { get => fixGridSize; set => SetValue(ref fixGridSize, value); }

        private double fixedGridHeight = 1080;
        public double FixedGridHeight { get => fixedGridHeight; set => SetValue(ref fixedGridHeight, value); }

        // The global page transition (used by every page without its own). It is stored in the original Dashboard*
        // properties below so existing configs load and save unchanged; editors bind to GlobalTransition.
        private Settings.PageTransitionSettings globalTransition;
        [DontSerialize, Newtonsoft.Json.JsonIgnore]
        public Settings.PageTransitionSettings GlobalTransition
        {
            get
            {
                if (globalTransition == null) { globalTransition = new Settings.PageTransitionSettings(); globalTransition.PropertyChanged += GlobalTransitionChanged; }
                return globalTransition;
            }
        }
        private void GlobalTransitionChanged(object sender, System.ComponentModel.PropertyChangedEventArgs args)
        {
            switch (args.PropertyName)
            {
                case nameof(Settings.PageTransitionSettings.Transition): OnPropertyChanged(nameof(DashboardTransition)); break;
                case nameof(Settings.PageTransitionSettings.DurationMs): OnPropertyChanged(nameof(DashboardTransitionMilliseconds)); break;
                case nameof(Settings.PageTransitionSettings.Direction): OnPropertyChanged(nameof(DashboardSlideDirection)); break;
                case nameof(Settings.PageTransitionSettings.Custom): OnPropertyChanged(nameof(DashboardCustomTransition)); break;
                case nameof(Settings.PageTransitionSettings.Media): OnPropertyChanged(nameof(DashboardTransitionMedia)); break;
            }
        }
        public DashboardTransitionPreset DashboardCustomTransition { get => GlobalTransition.Custom; set => GlobalTransition.Custom = value; }
        private ObservableCollection<DashboardTransitionPreset> dashboardTransitionPresets = new ObservableCollection<DashboardTransitionPreset>();
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public ObservableCollection<DashboardTransitionPreset> DashboardTransitionPresets { get => dashboardTransitionPresets; set => SetValue(ref dashboardTransitionPresets, value ?? new ObservableCollection<DashboardTransitionPreset>()); }
        public DashboardTransition DashboardTransition { get => GlobalTransition.Transition; set => GlobalTransition.Transition = value; }
        // Optional image/GIF/video played during the global transition (global, not part of dashboard profiles).
        public Settings.TransitionMediaSettings DashboardTransitionMedia { get => GlobalTransition.Media; set => GlobalTransition.Media = value; }
        public DashboardSlideDirection DashboardSlideDirection { get => GlobalTransition.Direction; set => GlobalTransition.Direction = value; }
        private bool preserveWindowedStartupSize = true;
        public bool PreserveWindowedStartupSize { get => preserveWindowedStartupSize; set => SetValue(ref preserveWindowedStartupSize,value); }
        private bool enableDashboardDiagnostics;
        public bool EnableDashboardDiagnostics { get => enableDashboardDiagnostics; set => SetValue(ref enableDashboardDiagnostics, value); }
        private Settings.DebugLogSettings debugLog;
        public Settings.DebugLogSettings DebugLog { get => debugLog ?? (debugLog = new Settings.DebugLogSettings()); set => SetValue(ref debugLog, value ?? new Settings.DebugLogSettings()); }
        private bool dashboardRespectWindowsAnimations = true;
        public bool DashboardRespectWindowsAnimations { get => dashboardRespectWindowsAnimations; set => SetValue(ref dashboardRespectWindowsAnimations, value); }
        public int DashboardTransitionMilliseconds { get => GlobalTransition.DurationMs; set => GlobalTransition.DurationMs = value; }
        // Custom Playnite window sizes for the toolbar's window size button (shared by every toolbar).
        private ObservableCollection<Settings.WindowSizePreset> customWindowSizes = new ObservableCollection<Settings.WindowSizePreset>();
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public ObservableCollection<Settings.WindowSizePreset> CustomWindowSizes { get => customWindowSizes; set => SetValue(ref customWindowSizes, value ?? new ObservableCollection<Settings.WindowSizePreset>()); }
        // Shared toolbar: when on, every toolbar widget shows the settings of the source toolbar (by panel instance id),
        // except toolbars that keep their own (ToolbarWidgetSettings.KeepOwnToolbar).
        private bool useSharedToolbar;
        public bool UseSharedToolbar { get => useSharedToolbar; set => SetValue(ref useSharedToolbar, value); }
        private Guid sharedToolbarId;
        public Guid SharedToolbarId { get => sharedToolbarId; set => SetValue(ref sharedToolbarId, value); }
        // Optional image/GIF/video intro when Playnite starts or StartPage opens. Off for existing configs.
        private Settings.StartupIntroSettings startupIntro;
        public Settings.StartupIntroSettings StartupIntro { get => startupIntro ?? (startupIntro = new Settings.StartupIntroSettings()); set => SetValue(ref startupIntro, value ?? new Settings.StartupIntroSettings()); }
        // Optional reveal when StartPage opens. Configs saved before this setting existed load with Effect = None.
        private Settings.StartupAnimationSettings startupAnimation;
        public Settings.StartupAnimationSettings StartupAnimation { get => startupAnimation ?? (startupAnimation = new Settings.StartupAnimationSettings()); set => SetValue(ref startupAnimation, value ?? new Settings.StartupAnimationSettings()); }

        // Step 26.1: what may play and move. Settings saved before this step load with Quality, which changes nothing.
        private Settings.PerformanceSettings performance;
        public Settings.PerformanceSettings Performance { get => performance ?? (performance = new Settings.PerformanceSettings()); set => SetValue(ref performance, value ?? new Settings.PerformanceSettings()); }

        // Step 25.9: starting games from StartPage together with splash screen add-ons such as Splash Plus.
        // Step 25.10: options for other extensions (UniPlaySong and the others on the Extensions page).
        // Step 25.10: the game that game widgets follow by default (General > Game widgets).
        private Settings.GameFollowSettings gameFollow;
        public Settings.GameFollowSettings GameFollow { get => gameFollow ?? (gameFollow = new Settings.GameFollowSettings()); set { SetValue(ref gameFollow, value ?? new Settings.GameFollowSettings()); Settings.GameFollowDefaults.Raise(); } }
        // Step 25.18 (owner request): right-clicking a game in a widget opens Playnite's game menu (General > Game widgets).
        private bool usePlayniteGameMenu = true;
        public bool UsePlayniteGameMenu { get => usePlayniteGameMenu; set => SetValue(ref usePlayniteGameMenu, value); }
        // Step 25.17 (owner request): the games every widget leaves out (General > Global game filter). Not part of a profile: its
        // tags and genres belong to this library, and a loaded profile must not bring excluded games back.
        private Settings.GameListFilter globalGameFilter;
        public Settings.GameListFilter GlobalGameFilter { get => globalGameFilter ?? (globalGameFilter = new Settings.GameListFilter()); set => SetValue(ref globalGameFilter, value ?? new Settings.GameListFilter()); }
        // Widgets the Add widget menu leaves out, as "plugin id/view id" (General > Choose your widgets). Not part of a profile.
        private ObservableCollection<string> hiddenWidgets;
        public ObservableCollection<string> HiddenWidgets { get => hiddenWidgets ?? (hiddenWidgets = new ObservableCollection<string>()); set => SetValue(ref hiddenWidgets, value ?? new ObservableCollection<string>()); }
        // Step 25.10: music players and online accounts (Extensions > Music).
        private Settings.MusicSettings music;
        public Settings.MusicSettings Music { get => music ?? (music = new Settings.MusicSettings()); set => SetValue(ref music, value ?? new Settings.MusicSettings()); }
        private Settings.ExtensionIntegrationSettings extensions;
        public Settings.ExtensionIntegrationSettings Extensions { get => extensions ?? (extensions = new Settings.ExtensionIntegrationSettings()); set => SetValue(ref extensions, value ?? new Settings.ExtensionIntegrationSettings()); }
        private Settings.GameLaunchSettings gameLaunch;
        public Settings.GameLaunchSettings GameLaunch { get => gameLaunch ?? (gameLaunch = new Settings.GameLaunchSettings()); set => SetValue(ref gameLaunch, value ?? new Settings.GameLaunchSettings()); }

        private ObservableCollection<DashboardProfile> dashboardProfiles = new ObservableCollection<DashboardProfile>();
        // Step 25.10 (owner report: leaving the settings was very slow with 43 MB of profiles in config.json): once the
        // profile store is open, the profiles live in profiles.json and every settings object (also copies) shows that one
        // list; config.json no longer carries them. Older configs still load their profiles here (then moved over).
        public ObservableCollection<DashboardProfile> DashboardProfiles
        {
            get => Utils.ProfileStore.Profiles ?? dashboardProfiles;
            set { if (Utils.ProfileStore.Active) return; SetValue(ref dashboardProfiles, value ?? new ObservableCollection<DashboardProfile>()); }
        }
        public bool ShouldSerializeDashboardProfiles() => !Utils.ProfileStore.Active;
        private ObservableCollection<DashboardPage> dashboardPages = new ObservableCollection<DashboardPage>();
        public ObservableCollection<DashboardPage> DashboardPages { get => dashboardPages; set => SetValue(ref dashboardPages, value); }
        private Guid activeDashboardPageId;
        public Guid ActiveDashboardPageId { get => activeDashboardPageId; set => SetValue(ref activeDashboardPageId, value); }

        private GridNode gridLayout = null;
        public GridNode GridLayout { get => gridLayout; set => SetValue(ref gridLayout, value); }

        private double padding = 0;
        public double Padding { get => padding; set => SetValue(ref padding, value); }

        private bool horizontalShelveLabels = false;
        public bool HorizontalShelveLabels { get => horizontalShelveLabels; set => SetValue(ref horizontalShelveLabels, value); }

        private string startPage = ResourceProvider.GetString("LOCLibrary");
        public string StartPage { get => startPage; set => SetValue(ref startPage, value); }

        private bool showClock = true;
        public bool ShowClock { get => showClock; set => SetValue(ref showClock, value); }

        private bool showDetails = true;
        public bool ShowDetails { get => showDetails; set => SetValue(ref showDetails, value); }

        private bool showRecentAchievements = true;
        public bool ShowRecentAchievements { get => showRecentAchievements; set => SetValue(ref showRecentAchievements, value); }

        private bool showRecentGames = true;
        public bool ShowRecentGames { get => showRecentGames; set => SetValue(ref showRecentGames, value); }

        private bool showMostPlayedGames = true;
        public bool ShowMostPlayedGames { get => showMostPlayedGames; set => SetValue(ref showMostPlayedGames, value); }

        private bool showAddedGames = true;
        public bool ShowAddedGames { get => showAddedGames; set => SetValue(ref showAddedGames, value); }

        private bool showFavoriteGames = false;
        public bool ShowFavoriteGames { get => showFavoriteGames; set => SetValue(ref showFavoriteGames, value); }

        private bool showTitleOnCover = true;
        public bool ShowTitleOnCover { get => showTitleOnCover; set => SetValue(ref showTitleOnCover, value); }

        private int maxNumberRecentAchievements = 50;
        public int MaxNumberRecentAchievements { get => maxNumberRecentAchievements; set => SetValue(ref maxNumberRecentAchievements, value); }

        private int maxNumberRecentAchievementsPerGame = 5;
        public int MaxNumberRecentAchievementsPerGame { get => maxNumberRecentAchievementsPerGame; set => SetValue(ref maxNumberRecentAchievementsPerGame, value); }

        private bool enableNotifications = true;
        public bool EnableNotifications { get => enableNotifications; set => SetValue(ref enableNotifications, value); }

        private bool enableGlobalProgressBar = false;
        public bool EnableGlobalProgressBar { get => enableGlobalProgressBar; set => SetValue(ref enableGlobalProgressBar, value); }

        private bool enableGameActivity = true;
        public bool EnableGameActivity { get => enableGameActivity; set => SetValue(ref enableGameActivity, value); }

        private bool minimizeNotificationsOnLaunch = false;
        public bool MinimizeNotificationsOnLaunch { get => minimizeNotificationsOnLaunch; set => SetValue(ref minimizeNotificationsOnLaunch, value); }

        private bool showNotificationButtons = true;
        public bool ShowNotificationButtons { get => showNotificationButtons; set => SetValue(ref showNotificationButtons, value); }

        private bool enableStartupOverride = false;
        public bool EnableStartupOverride { get => enableStartupOverride; set => SetValue(ref enableStartupOverride, value); }

        public bool switchWithLowPriority = false;
        public bool SwitchWithLowPriority { get => switchWithLowPriority; set => SetValue(ref switchWithLowPriority, value); }

        private bool keepInMemory = true;
        public bool KeepInMemory { get => keepInMemory; set => SetValue(ref keepInMemory, value); }

        private double blurAmount = 20;
        public double BlurAmount { get => blurAmount; set { SetValue(ref blurAmount, value); OnPropertyChanged(nameof(BlurAmountScaled)); } }

        private double coverAspectRatio = 0.71794;
        public double CoverAspectRatio { get => coverAspectRatio; set { SetValue(ref coverAspectRatio, value); } }

        private double maxCoverWidth = 140;
        public double MaxCoverWidth { get => maxCoverWidth; set { SetValue(ref maxCoverWidth, value); } }

        private int numberOfGames = 10;
        public int NumberOfGames { get => numberOfGames; set { SetValue(ref numberOfGames, value); } }

        [DontSerialize]
        public double BlurAmountScaled { get => Math.Round(blurAmount / renderScale); }

        private double animationDuration = 1;
        public double AnimationDuration { get => animationDuration; set => SetValue(ref animationDuration, value); }

        private int backgroundRefreshInterval = 0;
        public int BackgroundRefreshInterval { get => backgroundRefreshInterval; set => SetValue(ref backgroundRefreshInterval, value); }

        private double backgroundGameInfoOpacity = 0.11;
        public double BackgroundGameInfoOpacity { get => backgroundGameInfoOpacity; set => SetValue(ref backgroundGameInfoOpacity, value); }

        private double overlayOpacity = 0.1;
        public double OverlayOpacity { get => overlayOpacity; set => SetValue(ref overlayOpacity, value); }

        private double noiseOpacity = 0.15;
        public double NoiseOpacity { get => noiseOpacity; set => SetValue(ref noiseOpacity, value); }

        private double renderScale = 0.05;
        public double RenderScale { get => renderScale; set { SetValue(ref renderScale, value); OnPropertyChanged(nameof(BlurAmountScaled)); } }

        private LayoutProperties layoutSettings = new LayoutProperties();
        public LayoutProperties LayoutSettings { get => layoutSettings; set => SetValue(ref layoutSettings, value); }

        private bool moveToTopOfList = false;
        public bool MoveToTopOfList { get => moveToTopOfList; set => SetValue(ref moveToTopOfList, value); }

        private string backgroundImagePath = null;
        public string BackgroundImagePath { get => backgroundImagePath; set => SetValue(ref backgroundImagePath, value); }

        private Uri backgroundImageUri = null;
        public Uri BackgroundImageUri { get => backgroundImageUri; set => SetValue(ref backgroundImageUri, value); }

        private BackgroundImageSource backgroundImageSource = BackgroundImageSource.LastPlayed;
        public BackgroundImageSource BackgroundImageSource { get => backgroundImageSource; set => SetValue(ref backgroundImageSource, value); }

        private Guid? lastRandomBackgroundId = null;
        public Guid? LastRandomBackgroundId { get => lastRandomBackgroundId; set => SetValue(ref lastRandomBackgroundId, value); }

        private ObservableCollection<ShelveProperties> shelveProperties = null;
        public ObservableCollection<ShelveProperties> ShelveProperties { get => shelveProperties; set => SetValue(ref shelveProperties, value); }

        private Dictionary<Guid, ObservableCollection<ShelveProperties>> shelveInstances = new Dictionary<Guid, ObservableCollection<ShelveProperties>>();
        public Dictionary<Guid, ObservableCollection<ShelveProperties>> ShelveInstances { get => shelveInstances; set => SetValue(ref shelveInstances, value); }

        private Dictionary<Guid, Settings.ShelvesSettings> shelveInstanceSettings = null;
        public Dictionary<Guid, Settings.ShelvesSettings> ShelveInstanceSettings { get => shelveInstanceSettings; set => SetValue(ref shelveInstanceSettings, value); }

        // Step 25.4: custom periods for the Library statistics counters and charts (shared by every widget, kept in profiles).
        private ObservableCollection<Models.StatisticsPeriod> statisticsPeriods = new ObservableCollection<Models.StatisticsPeriod>(Models.StatisticsPeriod.Defaults());
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public ObservableCollection<Models.StatisticsPeriod> StatisticsPeriods
        {
            get => statisticsPeriods;
            set => SetValue(ref statisticsPeriods, value == null ? new ObservableCollection<Models.StatisticsPeriod>(Models.StatisticsPeriod.Defaults()) : new ObservableCollection<Models.StatisticsPeriod>(value.Where(period => period != null)));
        }

        private static ObservableCollection<MostPlayedOptions> DefaultMostPlayedOptions() => new ObservableCollection<MostPlayedOptions>
        {
            new MostPlayedOptions { Timeframe = Timeframe.Last14Days },
            new MostPlayedOptions { Timeframe = Timeframe.Last3Month },
            new MostPlayedOptions { Timeframe = Timeframe.AllTime }
        };
        private ObservableCollection<MostPlayedOptions> mostPlayedOptions = DefaultMostPlayedOptions();
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public ObservableCollection<MostPlayedOptions> MostPlayedOptions
        {
            get => mostPlayedOptions;
            set => SetValue(ref mostPlayedOptions, value == null ? DefaultMostPlayedOptions()
                : value.Any(option => option == null) ? new ObservableCollection<MostPlayedOptions>(value.Where(option => option != null)) : value);
        }

        // Step 25.2 second pass: look, clicks and hover of the Most Played widgets (old configs get the earlier look).
        private MostPlayedLookSettings mostPlayedLook = new MostPlayedLookSettings();
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public MostPlayedLookSettings MostPlayedLook { get => mostPlayedLook ?? (mostPlayedLook = new MostPlayedLookSettings()); set => SetValue(ref mostPlayedLook, value ?? new MostPlayedLookSettings()); }

        private bool skipGamesInPreviousShelves = false;
        public bool SkipGamesInPreviousShelves { get => skipGamesInPreviousShelves; set => SetValue(ref skipGamesInPreviousShelves, value); }

        private bool skipGamesInPreviousMostPlayed = false;
        public bool SkipGamesInPreviousMostPlayed { get => skipGamesInPreviousMostPlayed; set => SetValue(ref skipGamesInPreviousMostPlayed, value); }

        private bool enableTagCreation = false;
        public bool EnableTagCreation { get => enableTagCreation; set => enableTagCreation = value; }

        private bool downScaleCovers = true;
        public bool DownScaleCovers { get => downScaleCovers; set => SetValue(ref downScaleCovers, value); }

        // Step 25.1: page navigation and Edit Mode preferences. Defaults keep older configs behaving as before.
        private bool confirmPlayniteRestart = true;
        // The toolbar's Restart Playnite button asks first (it always asks while a game is running).
        public bool ConfirmPlayniteRestart { get => confirmPlayniteRestart; set => SetValue(ref confirmPlayniteRestart, value); }
        private bool pageNavigationWrapAround = false;
        public bool PageNavigationWrapAround { get => pageNavigationWrapAround; set => SetValue(ref pageNavigationWrapAround, value); }
        private bool enablePageKeyboardShortcuts = true;
        // Ctrl+PageUp/PageDown, Ctrl+1..9, Ctrl+E (Edit Mode), Ctrl+Z/Ctrl+Y in Edit Mode.
        public bool EnablePageKeyboardShortcuts { get => enablePageKeyboardShortcuts; set => SetValue(ref enablePageKeyboardShortcuts, value); }
        private Settings.ShortcutSettings shortcuts = new Settings.ShortcutSettings();
        // Gestures for the dashboard keyboard shortcuts (rebindable in the extension settings).
        public Settings.ShortcutSettings Shortcuts { get => shortcuts; set => SetValue(ref shortcuts, value ?? new Settings.ShortcutSettings()); }
        private bool enableSwipePageNavigation = true;
        // Touch swipes and touchpad sideways scrolling switch pages (sideways scrolling over a shelf scrolls the shelf).
        public bool EnableSwipePageNavigation { get => enableSwipePageNavigation; set => SetValue(ref enableSwipePageNavigation, value); }
        private bool enableMouseButtonPageNavigation = true;
        // Mouse back/forward buttons switch pages; the wheel over the toolbar page selector too.
        public bool EnableMouseButtonPageNavigation { get => enableMouseButtonPageNavigation; set => SetValue(ref enableMouseButtonPageNavigation, value); }
        private Guid? startupPageId = null;
        // Page StartPage opens on when Playnite starts; null = the last page used.
        public Guid? StartupPageId { get => startupPageId; set => SetValue(ref startupPageId, value == Guid.Empty ? null : value); }
        private System.Collections.ObjectModel.ObservableCollection<Settings.StartupPageRule> startupPageRules = new System.Collections.ObjectModel.ObservableCollection<Settings.StartupPageRule>();
        // Time-of-day start pages; the first matching rule wins over StartupPageId.
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public System.Collections.ObjectModel.ObservableCollection<Settings.StartupPageRule> StartupPageRules { get => startupPageRules; set => SetValue(ref startupPageRules, value ?? new System.Collections.ObjectModel.ObservableCollection<Settings.StartupPageRule>()); }
        private bool switchByScheduleWhileRunning = false;
        // When a time rule starts while Playnite runs, switch to its page.
        public bool SwitchByScheduleWhileRunning { get => switchByScheduleWhileRunning; set => SetValue(ref switchByScheduleWhileRunning, value); }
        private bool autoRotatePages = false;
        public bool AutoRotatePages { get => autoRotatePages; set => SetValue(ref autoRotatePages, value); }
        private int autoRotateSeconds = 30;
        public int AutoRotateSeconds { get => autoRotateSeconds; set => SetValue(ref autoRotateSeconds, Math.Max(3, Math.Min(3600, value))); }
        private bool autoRotatePauseOnHover = true;
        public bool AutoRotatePauseOnHover { get => autoRotatePauseOnHover; set => SetValue(ref autoRotatePauseOnHover, value); }
        private bool editModeShowPanelSizes = true;
        public bool EditModeShowPanelSizes { get => editModeShowPanelSizes; set => SetValue(ref editModeShowPanelSizes, value); }
        private double editModeSnap = 0;
        // Divider drag step in pixels while resizing panels (0 = free).
        public double EditModeSnap { get => editModeSnap; set => SetValue(ref editModeSnap, Math.Max(0, Math.Min(200, value))); }
        private bool showEditModeTips = true;
        public bool ShowEditModeTips { get => showEditModeTips; set => SetValue(ref showEditModeTips, value); }
        private bool showEmptyPageHint = true;
        public bool ShowEmptyPageHint { get => showEmptyPageHint; set => SetValue(ref showEmptyPageHint, value); }
        private bool editModeQuickButtons = true;
        // Small split/duplicate/lock/remove buttons on a panel while the mouse is over it in Edit Mode.
        public bool EditModeQuickButtons { get => editModeQuickButtons; set => SetValue(ref editModeQuickButtons, value); }
        private string editModeAccentColor = "#FFFFFF";
        // Color of panel outlines, highlights and drop targets in Edit Mode.
        public string EditModeAccentColor { get => editModeAccentColor; set => SetValue(ref editModeAccentColor, string.IsNullOrWhiteSpace(value) ? "#FFFFFF" : value.Trim()); }

        // Step 25.16: the welcome guide opens with StartPage until it is used or closed. Only new installations and a reset turn it
        // on, so settings saved by earlier versions load with it off.
        private bool welcomeGuidePending = false;
        public bool WelcomeGuidePending { get => welcomeGuidePending; set => SetValue(ref welcomeGuidePending, value); }

        private bool lockLayout = false;
        public bool LockLayout { get => lockLayout; set => SetValue(ref lockLayout, value); }
        private DashboardSettingsWindowStyle dashboardSettingsWindow = DashboardSettingsWindowStyle.Panels;
        public DashboardSettingsWindowStyle DashboardSettingsWindow { get => dashboardSettingsWindow; set => SetValue(ref dashboardSettingsWindow, Enum.IsDefined(typeof(DashboardSettingsWindowStyle), value) ? value : DashboardSettingsWindowStyle.Panels); }

        private bool showCurrentlyPlayedBackground = true;
        public bool ShowCurrentlyPlayedBackground { get => showCurrentlyPlayedBackground; set => SetValue(ref showCurrentlyPlayedBackground, value); }

        private bool disableBlurForCurrentlyPlayed = true;
        public bool DisableBlurForCurrentlyPlayed { get => disableBlurForCurrentlyPlayed; set => SetValue(ref disableBlurForCurrentlyPlayed, value); }

        private bool enableGlobalBackground = false;
        public bool EnableGlobalBackground { get => enableGlobalBackground; set => SetValue(ref enableGlobalBackground, value); }
        // Step 25.6: a random background (a folder or Random game) picks a new one on every dashboard page switch, also when
        // the pages share the background. Off by default: shared backgrounds stay the same across pages, as before.
        private bool randomizeBackgroundOnPageSwitch = false;
        public bool RandomizeBackgroundOnPageSwitch { get => randomizeBackgroundOnPageSwitch; set => SetValue(ref randomizeBackgroundOnPageSwitch, value); }
        public Models.DashboardBackground GlobalDashboardBackground { get; set; }

        // Step 25.10 (owner report, Glassnite Desktop): hide a theme's own whole-window background while StartPage's shared
        // background shows, so the theme does not paint over it. On by default; older settings load with it on.
        private bool hideThemeWindowBackground = true;
        public bool HideThemeWindowBackground { get => hideThemeWindowBackground; set => SetValue(ref hideThemeWindowBackground, value); }

        private bool showBackgroundOutsideStartPage;
        public bool ShowBackgroundOutsideStartPage { get => showBackgroundOutsideStartPage; set => SetValue(ref showBackgroundOutsideStartPage, value); }

        private double globalBackgroundOpacity = 0.8;
        public double GlobalBackgroundOpacity { get => globalBackgroundOpacity; set => SetValue(ref globalBackgroundOpacity, value); }

        // Step 25.7: widget colors for every panel without its own colors: the theme's (default), readable text and icons picked
        // from what is behind each widget, or a Material You palette from the background (or a seed color). Saved in profiles.
        private Controls.DashboardColorMode widgetColorMode = Controls.DashboardColorMode.Theme;
        public Controls.DashboardColorMode WidgetColorMode { get => widgetColorMode; set => SetValue(ref widgetColorMode, Enum.IsDefined(typeof(Controls.DashboardColorMode), value) ? value : Controls.DashboardColorMode.Theme); }
        private bool materialSeedFromBackground = true;
        public bool MaterialSeedFromBackground { get => materialSeedFromBackground; set => SetValue(ref materialSeedFromBackground, value); }
        private string materialSeedColor = "#6750A4";
        public string MaterialSeedColor { get => materialSeedColor; set { System.Windows.Media.ColorConverter.ConvertFromString(value ?? string.Empty); SetValue(ref materialSeedColor, value); } }
        private Controls.MaterialTone materialTone = Controls.MaterialTone.Automatic;
        public Controls.MaterialTone MaterialTone { get => materialTone; set => SetValue(ref materialTone, Enum.IsDefined(typeof(Controls.MaterialTone), value) ? value : Controls.MaterialTone.Automatic); }
        // Material You also gives panels without their own look a tonal surface (rounded, translucent).
        // Step 25.7: with theme colors, text the theme colors too close to what is behind a widget switches to readable text.
        private bool keepThemeTextReadable = true;
        public bool KeepThemeTextReadable { get => keepThemeTextReadable; set => SetValue(ref keepThemeTextReadable, value); }
        private bool materialSurfaces = true;
        public bool MaterialSurfaces { get => materialSurfaces; set => SetValue(ref materialSurfaces, value); }
        private double materialSurfaceOpacity = .78;
        public double MaterialSurfaceOpacity { get => materialSurfaceOpacity; set => SetValue(ref materialSurfaceOpacity, double.IsNaN(value) || double.IsInfinity(value) ? .78 : Math.Max(0, Math.Min(1, value))); }
        // Step 25.13: my dashboard themes (saved, imported). Older configs load with none.
        private System.Collections.ObjectModel.ObservableCollection<Models.DashboardTheme> customDashboardThemes = new System.Collections.ObjectModel.ObservableCollection<Models.DashboardTheme>();
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public System.Collections.ObjectModel.ObservableCollection<Models.DashboardTheme> CustomDashboardThemes { get => customDashboardThemes; set => SetValue(ref customDashboardThemes, value ?? new System.Collections.ObjectModel.ObservableCollection<Models.DashboardTheme>()); }

        // Step 25.7 (owner report): the language of dates and times (month/weekday names, date and time patterns): "" = Windows
        // regional format (as before), "windows-language", "playnite", or a culture name. Not part of dashboard profiles.
        private string dateLanguage = string.Empty;
        public string DateLanguage { get => dateLanguage; set { SetValue(ref dateLanguage, value ?? string.Empty); Utils.DisplayCulture.Choice = dateLanguage; } }

        // Step 25.7: Windows 11 see-through backdrop for Playnite's main window (not part of dashboard profiles). Off by default.
        private Utils.WindowBackdropKind windowBackdrop = Utils.WindowBackdropKind.Off;
        public Utils.WindowBackdropKind WindowBackdrop { get => windowBackdrop; set => SetValue(ref windowBackdrop, Enum.IsDefined(typeof(Utils.WindowBackdropKind), value) ? value : Utils.WindowBackdropKind.Off); }
        // How much of the theme's own window background stays (0 = none, the backdrop shows fully).
        private double windowBackdropOpacity = .35;
        public double WindowBackdropOpacity { get => windowBackdropOpacity; set => SetValue(ref windowBackdropOpacity, double.IsNaN(value) || double.IsInfinity(value) ? .35 : Math.Max(0, Math.Min(1, value))); }
        private bool windowBackdropDark = true;
        public bool WindowBackdropDark { get => windowBackdropDark; set => SetValue(ref windowBackdropDark, value); }
        private string windowBackdropStatus = string.Empty;
        [DontSerialize, Newtonsoft.Json.JsonIgnore]
        public string WindowBackdropStatus { get => windowBackdropStatus; set => SetValue(ref windowBackdropStatus, value ?? string.Empty); }

        // Step 25.11: Playnite's own sidebar and the window's caption strip (not part of dashboard profiles). Defaults change
        // nothing; older settings load with them.
        private Settings.PlayniteChromeSettings playniteChrome = new Settings.PlayniteChromeSettings();
        public Settings.PlayniteChromeSettings PlayniteChrome { get => playniteChrome; set => SetValue(ref playniteChrome, value ?? new Settings.PlayniteChromeSettings()); }

        private ObservableCollection<GridNodePreset> gridNodePresets = new ObservableCollection<GridNodePreset>();
        public ObservableCollection<GridNodePreset> GridNodePresets { get => gridNodePresets; set => SetValue(ref gridNodePresets, value); }

        private Guid ignoreTagId = Guid.Empty;
        public Guid IgnoreTagId
        {
            get => ignoreTagId;
            set => SetValue(ref ignoreTagId, value);
        }

        private Guid ignoreMostPlayedTagId = Guid.Empty;
        public Guid IgnoreMostPlayedTagId
        {
            get => ignoreMostPlayedTagId;
            set => SetValue(ref ignoreMostPlayedTagId, value);
        }

        private bool showHiddenInMostPlayed = false;
        public bool ShowHiddenInMostPlayed { get => showHiddenInMostPlayed; set => SetValue(ref showHiddenInMostPlayed, value); }

        // Playnite serializes settings object to a JSON object and saves it as text file.
        // If you want to exclude some property from being saved then use `JsonDontSerialize` ignore attribute.
        [DontSerialize]
        public IEnumerable<string> StartPageOptions
        {
            get
            {
                var mainWindow = Application.Current.Windows.Cast<Window>().FirstOrDefault(w => w.Name == "WindowMain");
                if (mainWindow is Window)
                {
                    if (UiHelper.FindVisualChildren<StackPanel>(mainWindow, "PART_PanelSideBarItems").FirstOrDefault() is StackPanel panel)
                    {
                        return panel.Children.Cast<FrameworkElement>().Select(e => e.ToolTip?.ToString()).OfType<string>();
                    }
                }
                return new List<string>();
            }
        }
    }

    public class LandingPageSettingsViewModel : ObservableObject, ISettings
    {
        public event EventHandler<LandingPageSettings> SettingsChanged;

        private readonly LandingPageExtension plugin;
        public string DebugLogPath => ExtensionDiagnostics.GetPath(plugin ?? LandingPageExtension.Instance);
        public string OriginalSettingsPath => Path.Combine(plugin.PlayniteApi.Paths.ExtensionsDataPath,
            "a6a3dcf6-9bfe-426c-afb0-9f49409ae0c5", "config.json");
        private string originalImportStatus;
        public string OriginalImportStatus { get => originalImportStatus; private set => SetValue(ref originalImportStatus, value); }
        public void ImportOriginalSettings()
        {
            var path = plugin.PlayniteApi.Dialogs.SelectFile("StartPage settings (config.json)|*.json");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                // Validate completely before touching the settings being edited.
                if (new FileInfo(path).Length > 16 * 1024 * 1024)
                    throw new ArgumentException("The settings file exceeds the 16 MiB import limit.");
                var profile = DashboardProfiles.ImportOriginalSettings(File.ReadAllText(path));
                var name = profile.Name;
                for (int suffix = 2; Settings.DashboardProfiles.Any(item => item.Name == profile.Name); suffix++)
                    profile.Name = name + " (" + suffix + ")";
                Settings.DashboardProfiles.Add(profile);
                OriginalImportStatus = "Imported as saved profile: " + profile.Name + ". Save settings, then open Dashboard profiles to preview or add its page.";
                LandingPageExtension.logger.Info("Original StartPage configuration imported as a saved dashboard profile.");
            }
            catch (Exception ex)
            {
                OriginalImportStatus = "Import failed: " + ex.Message;
                LandingPageExtension.logger.Error(ex, "Original StartPage settings import failed.");
            }
        }
        private LandingPageSettings editingClone { get; set; }

        private LandingPageSettings settings;
        public LandingPageSettings Settings
        {
            get => settings;
            set
            {
                settings = value;
                OnPropertyChanged();
            }
        }

        public ViewModels.GridNodePresetsViewModel GridNodePresetsViewModel => new ViewModels.GridNodePresetsViewModel(plugin);


        public LandingPageSettingsViewModel(LandingPageExtension plugin)
        {
            // Injecting your plugin instance is required for Save/Load method because Playnite saves data to a location based on what plugin requested the operation.
            this.plugin = plugin;

            // Load saved settings
            LandingPageSettings savedSettings = null;
            var configPath = Utils.SettingsStore.PathFor(plugin);
            try
            {
                savedSettings = plugin.LoadPluginSettings<LandingPageSettings>();
            }
            catch (Exception ex)
            {
                LandingPageExtension.logger.Error(ex, "Failed to load settings");
            }
            // A damaged or empty file must not be taken for a first start: that would replace every dashboard with the defaults.
            if (savedSettings == null && File.Exists(configPath))
            {
                savedSettings = Utils.SettingsStore.Recover(configPath, out var asideTo);
                var kept = asideTo == null ? string.Empty : $"\n\nThe unreadable file was kept as '{asideTo}'.";
                try
                {
                    plugin.PlayniteApi.Dialogs?.ShowMessage((savedSettings != null
                        ? "The StartPage settings could not be read. The settings from before the last change were restored."
                        : "The StartPage settings could not be read. StartPage starts with its default settings.") + kept, "StartPage Error");
                }
                catch (Exception ex) { LandingPageExtension.logger.Warn(ex, "The settings message could not be shown."); }
            }

            // LoadPluginSettings returns null if not saved data is available.
            if (savedSettings != null)
            {
                Settings = savedSettings;
            }
            else
            {
                LandingPageExtension.logger.Info("No loaded settings found. Falling back to default");
                Settings = new LandingPageSettings { WelcomeGuidePending = true, Performance = new Settings.PerformanceSettings { Preset = LandingPage.Settings.PerformancePreset.Balanced } };
                Settings.ShelveProperties = new ObservableCollection<ShelveProperties> { ShelveProperties.RecentlyPlayed, ShelveProperties.RecentlyAdded };
            }

            // Serialized model getters must not access the plugin while LoadPluginSettings is running.
            LandingPage.Settings.AchievementWidgetSettings.MigrateLegacy(Settings);
            // Step 25.10: profiles move to their own file (profiles.json); the settings file stops carrying them.
            try { Utils.ProfileStore.Open(plugin.GetPluginUserDataPath(), Settings.DashboardProfiles); }
            catch (Exception ex) { LandingPageExtension.logger.Error(ex, "Opening the dashboard profile store failed."); }

            if (Settings.ShelveProperties == null)
            {
                Settings.ShelveProperties = new ObservableCollection<ShelveProperties> { ShelveProperties.RecentlyPlayed, ShelveProperties.RecentlyAdded };
            }

            if (Settings.MostPlayedOptions == null)
            {
                Settings.MostPlayedOptions = new ObservableCollection<MostPlayedOptions> {
                    new MostPlayedOptions { Timeframe = Timeframe.Last14Days },
                    new MostPlayedOptions { Timeframe = Timeframe.Last3Month },
                    new MostPlayedOptions { Timeframe = Timeframe.AllTime    }
                };
            }

            if (Settings.ShelveInstanceSettings == null)
            {
                Settings.ShelveInstanceSettings = Settings.ShelveInstances.ToDictionary(s => s.Key, s => new Settings.ShelvesSettings(Settings) { ShelveProperties = s.Value });
            }

            LandingPageExtension.logger.Info($"Dashboard settings loaded: pages={Settings.DashboardPages?.Count ?? 0}; active={Settings.ActiveDashboardPageId}; config={Path.Combine(plugin.PlayniteApi.Paths.ExtensionsDataPath, plugin.Id.ToString(), "config.json")}.");

        }

        private string editingSnapshot;
        private bool SettingsUnchanged() => editingSnapshot != null && Newtonsoft.Json.Linq.JToken.DeepEquals(
            Newtonsoft.Json.Linq.JToken.Parse(editingSnapshot),
            Newtonsoft.Json.Linq.JToken.Parse(Serialization.ToJson(Settings, false)));

        internal bool HasUnsavedChanges => editingClone != null && !SettingsUnchanged();

        public void BeginEdit()
        {
            // Code executed when settings view is opened and user starts editing values.
            OriginalImportStatus = null;
            editingClone = Serialization.GetClone(Settings);
            editingSnapshot = Serialization.ToJson(Settings, false);
        }

        public void CancelEdit()
        {
            // Code executed when user decides to cancel any changes made since BeginEdit was called.
            // This method should revert any changes made to Option1 and Option2.
            if (editingClone != null && !SettingsUnchanged()) Settings = editingClone;
            else LandingPageExtension.logger.Debug("Settings closed unchanged; preserving live dashboard and caches.");
            editingClone = null; editingSnapshot = null;
        }

        public void EndEdit()
        {
            // Code executed when user decides to confirm changes made since BeginEdit was called.
            // This method should save settings made to Option1 and Option2.
            if (!SettingsUnchanged())
            {
                if (Models.DashboardPages.UsesGlobalBackground(Settings))
                    Settings.GlobalDashboardBackground = Models.DashboardBackground.Capture(Settings);
                else if (!Settings.EnableGlobalBackground && editingClone != null && Models.DashboardPages.UsesGlobalBackground(editingClone))
                {
                    var page = Settings.DashboardPages?.FirstOrDefault(item => item.Id == Settings.ActiveDashboardPageId);
                    if (page?.Background != null)
                    {
                        plugin.BackgroundViewModel.IsApplyingPage = true;
                        try { page.Background.Apply(Settings); }
                        finally { plugin.BackgroundViewModel.IsApplyingPage = false; }
                        plugin.BackgroundViewModel.RefreshPageBackground();
                    }
                }
                plugin.SavePluginSettings(Settings);
                Utils.ProfileStore.SaveNow(); // renamed or edited profiles
                SettingsChanged?.Invoke(this, Settings);
                // Step 25.10: the shared background's visibility and the theme background option apply at once.
                System.Windows.Application.Current?.Dispatcher.BeginInvoke(new Action(() => plugin.UpdateGlobalBackgroundVisibility()));
            }
            else LandingPageExtension.logger.Debug("Settings accepted unchanged; preserving live dashboard and caches.");
            editingClone = null; editingSnapshot = null;
        }

        public bool VerifySettings(out List<string> errors)
        {
            // Code execute when user decides to confirm changes made since BeginEdit was called.
            // Executed before EndEdit is called and EndEdit is not called if false is returned.
            // List of errors is presented to user if verification fails.
            errors = new List<string>();
            return true;
        }
    }
}
