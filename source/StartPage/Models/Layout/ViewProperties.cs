using Playnite.SDK.Data;
using StartPage.SDK;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LandingPage.Models.Layout
{
    public class ViewProperties : ObservableObject
    {
        // Step 25.17: the font and text color of the Text, Clock, Notes, Shortcut, Divider and Music widgets were set twice
        // (in the widget and in Appearance). They are now only in Appearance; saved ones move there when a layout is loaded.
        [System.Runtime.Serialization.OnDeserialized]
        internal void AfterLoad(System.Runtime.Serialization.StreamingContext context) => MoveTextLook();
        internal void MoveTextLook()
        {
            switch (ViewId)
            {
                case "TextWidget": MoveFont(TextSettings.FontFamily, () => TextSettings.FontFamily = null); MoveColor(TextSettings.UseCustomColor, TextSettings.Color, () => TextSettings.UseCustomColor = false); break;
                case "NotesWidget": MoveFont(NotesSettings.FontFamily, () => NotesSettings.FontFamily = null); MoveColor(NotesSettings.UseCustomColor, NotesSettings.Color, () => NotesSettings.UseCustomColor = false); break;
                case "ShortcutWidget": MoveFont(ShortcutSettings.LabelFont, () => ShortcutSettings.LabelFont = null); MoveColor(ShortcutSettings.CustomTextColor, ShortcutSettings.TextColor, () => ShortcutSettings.CustomTextColor = false); break;
                case "DigitalClock": MoveFont(ClockSettings.FontFamily, () => ClockSettings.FontFamily = null); break;
                case "DividerWidget": MoveFont(DividerSettings.LabelFont, () => DividerSettings.LabelFont = null); break;
                case "MusicNowPlaying": MoveFont(NowPlayingSettings.FontFamily, () => NowPlayingSettings.FontFamily = null); break;
            }
        }
        // Step 25.17: "Reset widget settings", the same for every widget: its options go back to the defaults; what the user put in
        // it (text, notes, shortcuts, the chosen picture, element or page labels) stays. False for widgets without options here.
        public bool ResetWidgetSettings()
        {
            IgnoreGlobalGameFilter = false;
            switch (ViewId)
            {
                case "TextWidget": TextSettings = new Settings.TextWidgetSettings { Text = TextSettings.Text, Link = TextSettings.Link, UsePlaceholders = TextSettings.UsePlaceholders }; return true;
                case "NotesWidget": NotesSettings = new Settings.NotesWidgetSettings { Items = NotesSettings.Items, NotesText = NotesSettings.NotesText, Mode = NotesSettings.Mode }; return true;
                case "ShortcutWidget": ShortcutSettings = new Settings.ShortcutWidgetSettings { Items = ShortcutSettings.Items }; return true;
                case "ImageWidget":
                    var image = ImageSettings;
                    ImageSettings = new Settings.ImageWidgetSettings { Source = image.Source, ImagePath = image.ImagePath, FolderPath = image.FolderPath, Artwork = image.Artwork, GameSource = image.GameSource, CaptionText = image.CaptionText };
                    return true;
                case "DividerWidget": DividerSettings = new Settings.DividerWidgetSettings { LabelText = DividerSettings.LabelText }; return true;
                case "DigitalClock": ClockSettings = new Settings.ClockSettings(); return true;
                case "RandomGame": RandomGameSettings = new Settings.RandomGameSettings(); return true;
                case "GameLibraryList": GameLibraryListSettings = new Settings.GameLibraryListSettings(); return true;
                case "GameFilters": GameFilterSettings = new Settings.GameFilterSettings(); return true;
                case "PageTabs": PageTabsSettings = new Settings.PageTabsSettings { Overrides = PageTabsSettings.Overrides }; return true;
                case "LauncherBrowser": case "LauncherRail": case "LauncherSpotlight": LauncherSettings = new Settings.LauncherSettings(); return true;
                case "ToolbarWidget": ToolbarSettings = new Settings.ToolbarWidgetSettings(); return true;
                case "FeaturedGame": FeaturedGameSettings = new Settings.FeaturedGameSettings(); return true;
                case "LibraryStatistics": LibraryStatisticsSettings = new Settings.LibraryStatisticsSettings(); return true;
                case "LibraryChart": LibraryStatisticsSettings = Settings.LibraryStatisticsSettings.CreateChartSettings(); return true;
                case "ExtensionElement": ExtensionElementSettings.ResetOptions(); return true;
                case "HowLongToBeatTimes": HowLongToBeatSettings.ResetOptions(); return true;
                case "GameScreenshots": ScreenshotsSettings.ResetOptions(); return true;
                case "GameTrailer": TrailerSettings.ResetOptions(); return true;
                case "GameLogo": LogoSettings.ResetOptions(); return true;
                case "MusicNowPlaying": NowPlayingSettings.ResetOptions(); return true;
                case "SteamNews": SteamNewsSettings.ResetOptions(); return true;
                case "PlayniteWrapped": WrappedSettings.ResetOptions(); return true;
            }
            if (GameDetailWidgets.Find(ViewId) != null) { GameDetailSettings = GameDetailWidgets.CreateSettings(ViewId); return true; }
            if (Settings.AchievementWidgetSettings.IsWidget(ViewId)) { AchievementSettings = Settings.AchievementWidgetSettings.Create(ViewId); return true; }
            return false;
        }

        // Step 25.17: this widget also shows the games the global game filter leaves out.
        private bool ignoreGlobalGameFilter;
        public bool IgnoreGlobalGameFilter { get => ignoreGlobalGameFilter; set => SetValue(ref ignoreGlobalGameFilter, value); }
        private static readonly HashSet<string> gameWidgets = new HashSet<string>
        {
            "GameShelves", "MostPlayed", "WeeklyActivity", "RandomGame", "FeaturedGame", "GameLibraryList", "LauncherBrowser", "LauncherRail", "LauncherSpotlight",
            "LibraryStatistics", "LibraryChart", "ShortcutWidget", "ImageWidget", "ExtensionElement", "HowLongToBeatTimes", "GameScreenshots", "GameTrailer", "GameLogo",
            "SteamNews", "PlayniteWrapped"
        };
        [Newtonsoft.Json.JsonIgnore, DontSerialize]
        public bool ShowsGames => ViewId != null && (gameWidgets.Contains(ViewId) || GameDetailWidgets.Find(ViewId) != null || Settings.AchievementWidgetSettings.IsWidget(ViewId));

        private void MoveFont(string font, Action clear)
        {
            if (string.IsNullOrWhiteSpace(font)) return;
            // The title kept the panel's own font.
            if (ShowLabel) Appearance.TitleUsesFont = false;
            Appearance.FontFamily = font; clear();
        }
        private void MoveColor(bool used, string color, Action clear)
        {
            if (!used) return;
            Appearance.TextColor = color; Appearance.CustomizeText = true; clear();
        }

        private Settings.AchievementWidgetSettings achievementSettings;
        public Settings.AchievementWidgetSettings AchievementSettings {
            get => achievementSettings ?? (achievementSettings = Settings.AchievementWidgetSettings.Create(ViewId));
            set => SetValue(ref achievementSettings,value ?? Settings.AchievementWidgetSettings.Create(ViewId));
        }
        internal void MigrateRecentAchievementSettings(int total,int perGame)
        {
            if (ViewId != "RecentAchivements" || achievementSettings != null) return;
            achievementSettings = Settings.AchievementWidgetSettings.Create(ViewId);
            achievementSettings.Limit = Math.Max(0,total); achievementSettings.PerGameLimit = Math.Max(0,perGame);
        }
        public bool ShouldSerializeAchievementSettings() => Settings.AchievementWidgetSettings.IsWidget(ViewId) && (ViewId != "RecentAchivements" || achievementSettings != null);
        [DontSerialize, Newtonsoft.Json.JsonIgnore]
        public bool IsAchievementWidget => Settings.AchievementWidgetSettings.IsWidget(ViewId);
        private PanelAppearance appearance = new PanelAppearance();
        public PanelAppearance Appearance { get => appearance; set => SetValue(ref appearance, value ?? new PanelAppearance()); }
        private Settings.LibraryStatisticsSettings libraryStatisticsSettings;
        public Settings.LibraryStatisticsSettings LibraryStatisticsSettings { get => libraryStatisticsSettings ?? (libraryStatisticsSettings = ViewId == "LibraryChart" ? Settings.LibraryStatisticsSettings.CreateChartSettings() : new Settings.LibraryStatisticsSettings()); set => SetValue(ref libraryStatisticsSettings,value ?? (ViewId == "LibraryChart" ? Settings.LibraryStatisticsSettings.CreateChartSettings() : new Settings.LibraryStatisticsSettings())); }
        public bool ShouldSerializeLibraryStatisticsSettings() => ViewId == "LibraryStatistics" || ViewId == "LibraryChart";
        // Step 25.18: like every other widget's settings, these five are saved only with their own widget (they were more than half
        // of config.json: each widget stored them all).
        private Settings.ClockSettings clockSettings;
        public Settings.ClockSettings ClockSettings { get => clockSettings ?? (clockSettings = new Settings.ClockSettings()); set => SetValue(ref clockSettings, value ?? new Settings.ClockSettings()); }
        public bool ShouldSerializeClockSettings() => ViewId == null || ViewId == "DigitalClock";
        private Settings.TextWidgetSettings textSettings;
        public Settings.TextWidgetSettings TextSettings { get => textSettings ?? (textSettings = new Settings.TextWidgetSettings()); set => SetValue(ref textSettings, value ?? new Settings.TextWidgetSettings()); }
        public bool ShouldSerializeTextSettings() => ViewId == null || ViewId == "TextWidget";
        private Settings.DividerWidgetSettings dividerSettings;
        public Settings.DividerWidgetSettings DividerSettings { get => dividerSettings ?? (dividerSettings = new Settings.DividerWidgetSettings()); set => SetValue(ref dividerSettings,value ?? new Settings.DividerWidgetSettings()); }
        public bool ShouldSerializeDividerSettings() => ViewId == "DividerWidget";
        private Settings.ShortcutWidgetSettings shortcutSettings;
        public Settings.ShortcutWidgetSettings ShortcutSettings { get => shortcutSettings ?? (shortcutSettings = new Settings.ShortcutWidgetSettings()); set => SetValue(ref shortcutSettings,value ?? new Settings.ShortcutWidgetSettings()); }
        public bool ShouldSerializeShortcutSettings() => ViewId == "ShortcutWidget";
        private Settings.NotesWidgetSettings notesSettings;
        public Settings.NotesWidgetSettings NotesSettings { get => notesSettings ?? (notesSettings = new Settings.NotesWidgetSettings()); set => SetValue(ref notesSettings,value ?? new Settings.NotesWidgetSettings()); }
        public bool ShouldSerializeNotesSettings() => ViewId == "NotesWidget";
        private Settings.PageTabsSettings pageTabsSettings;
        public Settings.PageTabsSettings PageTabsSettings
        {
            get => pageTabsSettings ?? (pageTabsSettings = new Settings.PageTabsSettings());
            set => SetValue(ref pageTabsSettings, value ?? new Settings.PageTabsSettings());
        }
        public bool ShouldSerializePageTabsSettings() => ViewId == "PageTabs";
        private Settings.GameFilterSettings gameFilterSettings;
        public Settings.GameFilterSettings GameFilterSettings
        {
            get => gameFilterSettings ?? (gameFilterSettings = new Settings.GameFilterSettings());
            set => SetValue(ref gameFilterSettings, value ?? new Settings.GameFilterSettings());
        }
        public bool ShouldSerializeGameFilterSettings() => ViewId == "GameFilters";

        [DontSerialize, Newtonsoft.Json.JsonIgnore]
        public bool IsLauncher => ViewId == "LauncherBrowser" || ViewId == "LauncherRail" || ViewId == "LauncherSpotlight";
        private Settings.LauncherSettings launcherSettings;
        public Settings.LauncherSettings LauncherSettings
        {
            get => launcherSettings ?? (launcherSettings = new Settings.LauncherSettings());
            set => SetValue(ref launcherSettings, value ?? new Settings.LauncherSettings());
        }
        public bool ShouldSerializeLauncherSettings() => IsLauncher;

        private Settings.GameLibraryListSettings gameLibraryListSettings;
        public Settings.GameLibraryListSettings GameLibraryListSettings { get => gameLibraryListSettings ?? (gameLibraryListSettings = new Settings.GameLibraryListSettings()); set => SetValue(ref gameLibraryListSettings,value ?? new Settings.GameLibraryListSettings()); }
        public bool ShouldSerializeGameLibraryListSettings() => ViewId == "GameLibraryList";
        private Settings.RandomGameSettings randomGameSettings;
        public Settings.RandomGameSettings RandomGameSettings { get => randomGameSettings ?? (randomGameSettings = new Settings.RandomGameSettings()); set => SetValue(ref randomGameSettings,value ?? new Settings.RandomGameSettings()); }
        public bool ShouldSerializeRandomGameSettings() => ViewId == "RandomGame";
        // Step 25.10: Extension element widget.
        private Settings.ExtensionElementSettings extensionElementSettings;
        public Settings.ExtensionElementSettings ExtensionElementSettings { get => extensionElementSettings ?? (extensionElementSettings = new Settings.ExtensionElementSettings()); set => SetValue(ref extensionElementSettings,value ?? new Settings.ExtensionElementSettings()); }
        public bool ShouldSerializeExtensionElementSettings() => ViewId == "ExtensionElement";
        // Step 25.10: StartPage widgets built on other extensions' data.
        private Settings.HowLongToBeatWidgetSettings howLongToBeatSettings;
        public Settings.HowLongToBeatWidgetSettings HowLongToBeatSettings { get => howLongToBeatSettings ?? (howLongToBeatSettings = new Settings.HowLongToBeatWidgetSettings()); set => SetValue(ref howLongToBeatSettings,value ?? new Settings.HowLongToBeatWidgetSettings()); }
        public bool ShouldSerializeHowLongToBeatSettings() => ViewId == "HowLongToBeatTimes";
        private Settings.ScreenshotsWidgetSettings screenshotsSettings;
        public Settings.ScreenshotsWidgetSettings ScreenshotsSettings { get => screenshotsSettings ?? (screenshotsSettings = new Settings.ScreenshotsWidgetSettings()); set => SetValue(ref screenshotsSettings,value ?? new Settings.ScreenshotsWidgetSettings()); }
        public bool ShouldSerializeScreenshotsSettings() => ViewId == "GameScreenshots";
        private Settings.TrailerWidgetSettings trailerSettings;
        public Settings.TrailerWidgetSettings TrailerSettings { get => trailerSettings ?? (trailerSettings = new Settings.TrailerWidgetSettings()); set => SetValue(ref trailerSettings,value ?? new Settings.TrailerWidgetSettings()); }
        public bool ShouldSerializeTrailerSettings() => ViewId == "GameTrailer";
        private Settings.LogoWidgetSettings logoSettings;
        public Settings.LogoWidgetSettings LogoSettings { get => logoSettings ?? (logoSettings = new Settings.LogoWidgetSettings()); set => SetValue(ref logoSettings,value ?? new Settings.LogoWidgetSettings()); }
        public bool ShouldSerializeLogoSettings() => ViewId == "GameLogo";
        private Settings.NowPlayingWidgetSettings nowPlayingSettings;
        public Settings.NowPlayingWidgetSettings NowPlayingSettings { get => nowPlayingSettings ?? (nowPlayingSettings = new Settings.NowPlayingWidgetSettings()); set => SetValue(ref nowPlayingSettings,value ?? new Settings.NowPlayingWidgetSettings()); }
        public bool ShouldSerializeNowPlayingSettings() => ViewId == "MusicNowPlaying";
        private Settings.SteamNewsWidgetSettings steamNewsSettings;
        public Settings.SteamNewsWidgetSettings SteamNewsSettings { get => steamNewsSettings ?? (steamNewsSettings = new Settings.SteamNewsWidgetSettings()); set => SetValue(ref steamNewsSettings,value ?? new Settings.SteamNewsWidgetSettings()); }
        public bool ShouldSerializeSteamNewsSettings() => ViewId == "SteamNews";
        private Settings.WrappedWidgetSettings wrappedSettings;
        public Settings.WrappedWidgetSettings WrappedSettings { get => wrappedSettings ?? (wrappedSettings = new Settings.WrappedWidgetSettings()); set => SetValue(ref wrappedSettings,value ?? new Settings.WrappedWidgetSettings()); }
        public bool ShouldSerializeWrappedSettings() => ViewId == "PlayniteWrapped";
        private Settings.ImageWidgetSettings imageSettings;
        public Settings.ImageWidgetSettings ImageSettings { get => imageSettings ?? (imageSettings = new Settings.ImageWidgetSettings()); set => SetValue(ref imageSettings, value ?? new Settings.ImageWidgetSettings()); }
        public bool ShouldSerializeImageSettings() => ViewId == null || ViewId == "ImageWidget";
        private Settings.FeaturedGameSettings gameDetailSettings;
        public Settings.FeaturedGameSettings GameDetailSettings { get => gameDetailSettings ?? (gameDetailSettings = GameDetailWidgets.CreateSettings(ViewId)); set => SetValue(ref gameDetailSettings,value ?? GameDetailWidgets.CreateSettings(ViewId)); }
        [DontSerialize, Newtonsoft.Json.JsonIgnore]
        public bool IsGameDetailWidget => GameDetailWidgets.Find(ViewId) != null;
        public bool ShouldSerializeGameDetailSettings() => ViewId?.StartsWith("GameDetail",StringComparison.Ordinal) == true;
        private Settings.FeaturedGameSettings featuredGameSettings;
        public Settings.FeaturedGameSettings FeaturedGameSettings { get => featuredGameSettings ?? (featuredGameSettings = new Settings.FeaturedGameSettings()); set => SetValue(ref featuredGameSettings, value ?? new Settings.FeaturedGameSettings()); }
        public bool ShouldSerializeFeaturedGameSettings() => ViewId == null || ViewId == "FeaturedGame";
        private Settings.ToolbarWidgetSettings toolbarSettings;
        public Settings.ToolbarWidgetSettings ToolbarSettings { get => toolbarSettings ?? (toolbarSettings = new Settings.ToolbarWidgetSettings()); set => SetValue(ref toolbarSettings, value ?? new Settings.ToolbarWidgetSettings()); }
        public bool ShouldSerializeToolbarSettings() => ViewId == null || ViewId == "ToolbarWidget";
        private string viewId;
        public string ViewId { get => viewId; set { SetValue(ref viewId,value); OnPropertyChanged(nameof(IsGameDetailWidget)); } }
        private Guid instanceId = Guid.NewGuid();
        public Guid InstanceId { get => instanceId; set => SetValue(ref instanceId, value); }
        private Guid pluginId; 
        public Guid PluginId { get => pluginId ; set => SetValue(ref pluginId, value); }
        private bool showLabel = false;
        public bool ShowLabel { get => showLabel; set=> SetValue(ref showLabel, value); }

        [DontSerialize]
        internal object view = null;

        [DontSerialize]
        private StartPageViewArgsBase startPageViewArgs = null;
        [DontSerialize]
        public StartPageViewArgsBase StartPageViewArgs { get => startPageViewArgs; set => SetValue(ref startPageViewArgs, value); }
    }

    public class PanelAppearance : ObservableObjectExt
    {
        private bool enabled;
        public bool Enabled { get => enabled; set => SetValue(ref enabled, value); }
        private string title = string.Empty;
        public string Title { get => title; set => SetValue(ref title, value ?? string.Empty); }
        private string background = "#202020";
        public string Background { get => background; set { ValidateColor(value); SetValue(ref background, value); } }
        private string borderColor = "#808080";
        public string BorderColor { get => borderColor; set { ValidateColor(value); SetValue(ref borderColor, value); } }
        // Step 25.7 (review: only six widgets could choose a font): a font for all the widget's text, blank = the theme's.
        // Widgets with their own font option (Text, Clock, Notes, ...) keep theirs.
        private string fontFamily = string.Empty;
        public string FontFamily { get => fontFamily; set => SetValue(ref fontFamily, (value ?? string.Empty).Trim()); }
        // Step 25.17: the title uses that font too (off for widgets whose own font moved here while their title was shown).
        private bool titleUsesFont = true;
        public bool TitleUsesFont { get => titleUsesFont; set => SetValue(ref titleUsesFont, value); }
        private string titleColor = "#FFFFFF";
        public string TitleColor { get => titleColor; set { ValidateColor(value); SetValue(ref titleColor, value); } }
        private bool customizeText;
        public bool CustomizeText { get => customizeText; set => SetValue(ref customizeText, value); }
        private bool customizeIcons;
        public bool CustomizeIcons { get => customizeIcons; set => SetValue(ref customizeIcons, value); }
        private string iconColor = "#FFFFFF";
        public string IconColor { get => iconColor; set { ValidateColor(value); SetValue(ref iconColor, value); } }
        private bool customizeCharts;
        public bool CustomizeCharts { get => customizeCharts; set => SetValue(ref customizeCharts, value); }
        private bool customizeHighlights;
        public bool CustomizeHighlights { get => customizeHighlights; set => SetValue(ref customizeHighlights, value); }
        // Step 25.17: the accent color of theme-styled parts inside the widget (the theme's GlyphBrush).
        private bool customizeAccent;
        public bool CustomizeAccent { get => customizeAccent; set => SetValue(ref customizeAccent, value); }
        private string accentColor = "#2196F3";
        public string AccentColor { get => accentColor; set { ValidateColor(value); SetValue(ref accentColor, value); } }
        private string textColor = "#FFFFFF";
        public string TextColor { get => textColor; set { ValidateColor(value); SetValue(ref textColor, value); } }
        private string chartColor = "#2196F3";
        public string ChartColor { get => chartColor; set { ValidateColor(value); SetValue(ref chartColor, value); } }
        private string highlightColor = "#607D8B";
        public string HighlightColor { get => highlightColor; set { ValidateColor(value); SetValue(ref highlightColor, value); } }
        private double backgroundOpacity = 0.6;
        public double BackgroundOpacity { get => backgroundOpacity; set => SetValue(ref backgroundOpacity, Clamp(value, 0, 1)); }
        private double borderWidth;
        public double BorderWidth { get => borderWidth; set => SetValue(ref borderWidth, Clamp(value, 0, 10)); }
        private double cornerRadius = 8;
        public double CornerRadius { get => cornerRadius; set => SetValue(ref cornerRadius, Clamp(value, 0, 100)); }
        private double padding = 8;
        public double Padding { get => padding; set => SetValue(ref padding, Clamp(value, 0, 100)); }
        private double margin;
        public double Margin { get => margin; set => SetValue(ref margin, Clamp(value, 0, 100)); }
        private double titleSize = 16;
        public double TitleSize { get => titleSize; set => SetValue(ref titleSize, Clamp(value, 8, 72)); }
        private System.Windows.TextAlignment titleAlignment = System.Windows.TextAlignment.Left;
        public System.Windows.TextAlignment TitleAlignment { get => titleAlignment; set => SetValue(ref titleAlignment, value); }
        private bool shadow;
        public bool Shadow { get => shadow; set => SetValue(ref shadow, value); }
        // Step 25.7 (Glass look): frosted glass. The panel shows a blurred copy of the dashboard background behind it, under
        // its own fill (keep the fill translucent). Off for existing panels.
        private bool frosted;
        public bool Frosted { get => frosted; set => SetValue(ref frosted, value); }
        // Step 25.7: this panel's colors: follow the dashboard setting (default), keep the theme/own colors, readable text, or
        // Material You (also the panel fill, from the palette surface).
        private Controls.PanelColorMode colorMode = Controls.PanelColorMode.Dashboard;
        public Controls.PanelColorMode ColorMode { get => colorMode; set => SetValue(ref colorMode, Enum.IsDefined(typeof(Controls.PanelColorMode), value) ? value : Controls.PanelColorMode.Dashboard); }
        private double frostBlur = 24;
        public double FrostBlur { get => frostBlur; set => SetValue(ref frostBlur, Clamp(value, 4, 60)); }

        // Fill and border: solid (the original look) or a two-color gradient.
        private PanelFill backgroundFill = PanelFill.Solid;
        public PanelFill BackgroundFill { get => backgroundFill; set => SetValue(ref backgroundFill, Enum.IsDefined(typeof(PanelFill), value) ? value : PanelFill.Solid); }
        private string backgroundColor2 = "#101010";
        public string BackgroundColor2 { get => backgroundColor2; set { ValidateColor(value); SetValue(ref backgroundColor2, value); } }
        private double gradientEndOpacity = 1;
        public double GradientEndOpacity { get => gradientEndOpacity; set => SetValue(ref gradientEndOpacity, Clamp(value, 0, 1)); }
        private double gradientAngle = 90;
        public double GradientAngle { get => gradientAngle; set => SetValue(ref gradientAngle, Clamp(value, 0, 360)); }
        private bool borderGradient;
        public bool BorderGradient { get => borderGradient; set => SetValue(ref borderGradient, value); }
        private string borderColor2 = "#2196F3";
        public string BorderColor2 { get => borderColor2; set { ValidateColor(value); SetValue(ref borderColor2, value); } }
        // Step 25.17: extra colors between the first and the end color ("#RRGGBB@0.5;...", see PanelGradientStops), a radial border, and its own angle.
        private string backgroundStops = string.Empty;
        public string BackgroundStops { get => backgroundStops; set => SetValue(ref backgroundStops, PanelGradientStops.Normalize(value)); }
        private string borderStops = string.Empty;
        public string BorderStops { get => borderStops; set => SetValue(ref borderStops, PanelGradientStops.Normalize(value)); }
        private bool borderRadial;
        public bool BorderRadial { get => borderRadial; set => SetValue(ref borderRadial, value); }
        private double borderGradientAngle = 90;
        public double BorderGradientAngle { get => borderGradientAngle; set => SetValue(ref borderGradientAngle, Clamp(value, 0, 360)); }
        // The border as one choice, like the background fill.
        [DontSerialize, Newtonsoft.Json.JsonIgnore]
        public PanelFill BorderFill
        {
            get => !BorderGradient ? PanelFill.Solid : BorderRadial ? PanelFill.RadialGradient : PanelFill.LinearGradient;
            set { BorderRadial = value == PanelFill.RadialGradient; BorderGradient = value != PanelFill.Solid; }
        }
        private double borderOpacity = 1;
        public double BorderOpacity { get => borderOpacity; set => SetValue(ref borderOpacity, Clamp(value, 0, 1)); }

        // Shadow details (defaults match the original fixed shadow).
        private string shadowColor = "#000000";
        public string ShadowColor { get => shadowColor; set { ValidateColor(value); SetValue(ref shadowColor, value); } }
        private double shadowBlur = 16;
        public double ShadowBlur { get => shadowBlur; set => SetValue(ref shadowBlur, Clamp(value, 0, 80)); }
        private double shadowDepth = 3;
        public double ShadowDepth { get => shadowDepth; set => SetValue(ref shadowDepth, Clamp(value, 0, 40)); }
        private double shadowDirection = 315;
        public double ShadowDirection { get => shadowDirection; set => SetValue(ref shadowDirection, Clamp(value, 0, 360)); }
        private double shadowOpacity = 0.4;
        public double ShadowOpacity { get => shadowOpacity; set => SetValue(ref shadowOpacity, Clamp(value, 0, 1)); }
        private string glowColor = "#2196F3";
        public string GlowColor { get => glowColor; set { ValidateColor(value); SetValue(ref glowColor, value); } }

        // Title style.
        private PanelFill titleFill = PanelFill.Solid;
        public PanelFill TitleFill { get => titleFill; set => SetValue(ref titleFill, Enum.IsDefined(typeof(PanelFill), value) ? value : PanelFill.Solid); }
        private string titleColor2 = "#2196F3";
        public string TitleColor2 { get => titleColor2; set { ValidateColor(value); SetValue(ref titleColor2, value); } }
        private string titleStops = string.Empty;
        public string TitleStops { get => titleStops; set => SetValue(ref titleStops, PanelGradientStops.Normalize(value)); }
        private double titleGradientAngle;
        public double TitleGradientAngle { get => titleGradientAngle; set => SetValue(ref titleGradientAngle, Clamp(value, 0, 360)); }
        [DontSerialize, Newtonsoft.Json.JsonIgnore]
        public System.Windows.Media.Brush TitleBrush => Controls.PanelAppearanceFrame.CreateTitleBrush(this);
        private bool titleBold;
        public bool TitleBold { get => titleBold; set => SetValue(ref titleBold, value); }
        private bool titleItalic;
        public bool TitleItalic { get => titleItalic; set => SetValue(ref titleItalic, value); }
        private bool titleDivider;
        public bool TitleDivider { get => titleDivider; set => SetValue(ref titleDivider, value); }

        // Hover effects (all off by default).
        // Step 25.17: a color the panel's background turns to under the mouse.
        private bool hoverFill;
        public bool HoverFill { get => hoverFill; set => SetValue(ref hoverFill, value); }
        private string hoverFillColor = "#2196F3";
        public string HoverFillColor { get => hoverFillColor; set { ValidateColor(value); SetValue(ref hoverFillColor, value); } }
        private double hoverScale = 1;
        public double HoverScale { get => hoverScale; set => SetValue(ref hoverScale, Clamp(value, 1, 1.2)); }
        private double hoverLift;
        public double HoverLift { get => hoverLift; set => SetValue(ref hoverLift, Clamp(value, 0, 30)); }
        private bool hoverGlow;
        public bool HoverGlow { get => hoverGlow; set => SetValue(ref hoverGlow, value); }
        private bool hoverHighlightBorder;
        public bool HoverHighlightBorder { get => hoverHighlightBorder; set => SetValue(ref hoverHighlightBorder, value); }
        private string hoverBorderColor = "#FFFFFF";
        public string HoverBorderColor { get => hoverBorderColor; set { ValidateColor(value); SetValue(ref hoverBorderColor, value); } }
        private double hoverBrighten;
        public double HoverBrighten { get => hoverBrighten; set => SetValue(ref hoverBrighten, Clamp(value, 0, 1)); }
        private int hoverDuration = 180;
        public int HoverDuration { get => hoverDuration; set => SetValue(ref hoverDuration, Math.Max(0, Math.Min(1500, value))); }
        private PanelEasing hoverEasing = PanelEasing.Smooth;
        public PanelEasing HoverEasing { get => hoverEasing; set => SetValue(ref hoverEasing, Enum.IsDefined(typeof(PanelEasing), value) ? value : PanelEasing.Smooth); }

        // Looping ambient animation.
        private PanelIdleAnimation idleAnimation = PanelIdleAnimation.None;
        public PanelIdleAnimation IdleAnimation { get => idleAnimation; set => SetValue(ref idleAnimation, Enum.IsDefined(typeof(PanelIdleAnimation), value) ? value : PanelIdleAnimation.None); }
        private double idleDuration = 4;
        public double IdleDuration { get => idleDuration; set => SetValue(ref idleDuration, Clamp(value, 0.5, 30)); }
        private double idleIntensity = 0.5;
        public double IdleIntensity { get => idleIntensity; set => SetValue(ref idleIntensity, Clamp(value, 0, 1)); }
        private bool respectWindowsAnimations = true;
        public bool RespectWindowsAnimations { get => respectWindowsAnimations; set => SetValue(ref respectWindowsAnimations, value); }

        [DontSerialize, Newtonsoft.Json.JsonIgnore]
        public bool HasHoverEffect => HoverScale > 1.0001 || HoverLift > 0 || HoverGlow || HoverHighlightBorder || HoverBrighten > 0 || HoverFill;

        // Step 25.17: the font, the text, icon, chart, highlight and accent colors and the custom title no longer need the
        // custom panel (each has its own switch). Before, they were kept but not shown while the custom panel was off: they
        // are turned off when such a panel is loaded, so it looks the same. The border had the background's angle.
        private int contentVersion = 1;
        public int ContentVersion { get => contentVersion; set => contentVersion = value; }
        [System.Runtime.Serialization.OnDeserializing]
        internal void BeforeLoad(System.Runtime.Serialization.StreamingContext context) => contentVersion = 0;
        [System.Runtime.Serialization.OnDeserialized]
        internal void AfterLoad(System.Runtime.Serialization.StreamingContext context)
        {
            if (contentVersion == 0) UpgradeContent();
        }
        // Also for looks saved in "My themes" before step 25.17.
        internal void UpgradeContent()
        {
            contentVersion = 1; BorderGradientAngle = GradientAngle;
            if (Enabled) return;
            FontFamily = string.Empty; Title = string.Empty;
            CustomizeText = CustomizeIcons = CustomizeCharts = CustomizeHighlights = false;
        }

        public PanelAppearance()
        {
            PropertyChanged += (sender, args) =>
            {
                switch (args.PropertyName)
                {
                    case nameof(TitleColor): case nameof(TitleFill): case nameof(TitleColor2): case nameof(TitleStops): case nameof(TitleGradientAngle): OnPropertyChanged(nameof(TitleBrush)); break;
                    case nameof(BorderGradient): case nameof(BorderRadial): OnPropertyChanged(nameof(BorderFill)); break;
                }
            };
        }
        private void OnPropertyChanged(string name) => NotifyPropertyChanged(name, null, null);

        // Change-detection key for layout history: every persisted appearance value.
        public string HistoryKey() => Newtonsoft.Json.JsonConvert.SerializeObject(this);

        public static readonly string[] PresetNames = { "Card", "Glass", "Material You", "Gradient", "Neon", "Outline", "Minimal" };

        // The theme's look again, in place (editors and panels stay bound to this object).
        public void Reset()
        {
            var defaults = new PanelAppearance();
            foreach (var property in typeof(PanelAppearance).GetProperties())
                if (property.CanRead && property.CanWrite) property.SetValue(this, property.GetValue(defaults));
        }

        // Quick starting points; keeps the title, text/icon/chart colors and spacing the user already chose.
        public void ApplyPreset(string name)
        {
            Enabled = true; BorderGradient = false; BorderRadial = false; BorderGradientAngle = 90; HoverFill = false; BackgroundStops = BorderStops = string.Empty; BackgroundFill = PanelFill.Solid; BorderOpacity = 1; GradientEndOpacity = 1; GradientAngle = 90;
            ShadowColor = "#000000"; ShadowDirection = 315; IdleAnimation = PanelIdleAnimation.None;
            HoverScale = 1; HoverLift = 0; HoverGlow = false; HoverHighlightBorder = false; HoverBrighten = 0; Frosted = false; ColorMode = Controls.PanelColorMode.Dashboard;
            switch (name)
            {
                case "Card":
                    Background = "#1C1F26"; BackgroundOpacity = 0.85; BorderWidth = 0; CornerRadius = 10; Shadow = true; ShadowBlur = 18; ShadowDepth = 4; ShadowOpacity = 0.45;
                    HoverLift = 4; HoverScale = 1.01; break;
                case "Glass":
                    // Step 25.7: frosted background, a light top-left sheen on the border fading toward the bottom right.
                    Background = "#FFFFFF"; BackgroundOpacity = 0.10; BorderColor = "#FFFFFF"; BorderColor2 = "#40FFFFFF"; BorderGradient = true; BorderWidth = 1; BorderOpacity = 0.45; CornerRadius = 16;
                    Shadow = true; ShadowBlur = 28; ShadowDepth = 3; ShadowOpacity = 0.28; Frosted = true; FrostBlur = 24;
                    BackgroundFill = PanelFill.LinearGradient; BackgroundColor2 = "#FFFFFF"; GradientEndOpacity = 0.25; GradientAngle = BorderGradientAngle = 135; HoverBrighten = 0.06; HoverHighlightBorder = true; HoverBorderColor = "#FFFFFF"; break;
                case "Material You":
                    // Step 25.7: tonal surface and text, icon, chart and highlight colors from the Material You palette.
                    Background = "#1C1B1F"; BackgroundOpacity = 0.82; BorderWidth = 0; CornerRadius = 22; Shadow = true; ShadowBlur = 18; ShadowDepth = 2; ShadowOpacity = 0.22;
                    ColorMode = Controls.PanelColorMode.MaterialYou; HoverBrighten = 0.06; HoverScale = 1.01; break;
                case "Gradient":
                    Background = "#283C86"; BackgroundColor2 = "#45A247"; BackgroundFill = PanelFill.LinearGradient; GradientAngle = 135; BackgroundOpacity = 0.75; BorderWidth = 0; CornerRadius = 12;
                    Shadow = true; ShadowBlur = 16; ShadowDepth = 3; ShadowOpacity = 0.4; HoverScale = 1.015; break;
                case "Neon":
                    Background = "#0B0B14"; BackgroundOpacity = 0.8; BorderColor = "#00E5FF"; BorderColor2 = "#FF00C8"; BorderGradient = true; BorderWidth = 2; CornerRadius = 10;
                    Shadow = true; ShadowColor = "#00E5FF"; ShadowBlur = 20; ShadowDepth = 0; ShadowOpacity = 0.6; GlowColor = "#FF00C8"; HoverGlow = true;
                    IdleAnimation = PanelIdleAnimation.RotateGradient; IdleDuration = 6; break;
                case "Outline":
                    Background = "#000000"; BackgroundOpacity = 0; BorderColor = "#FFFFFF"; BorderWidth = 1; BorderOpacity = 0.35; CornerRadius = 8; Shadow = false;
                    HoverHighlightBorder = true; HoverBorderColor = "#FFFFFF"; break;
                case "Minimal":
                    Background = "#000000"; BackgroundOpacity = 0.25; BorderWidth = 0; CornerRadius = 6; Shadow = false; break;
            }
        }

        private static double Clamp(double value, double min, double max)
            => double.IsNaN(value) || double.IsInfinity(value) ? min : Math.Max(min, Math.Min(max, value));

        private static void ValidateColor(string value)
        {
            try { System.Windows.Media.ColorConverter.ConvertFromString(value ?? string.Empty); }
            catch (Exception) { throw new ArgumentException("Enter a color name or #RRGGBB / #AARRGGBB."); }
        }
    }

    // The extra colors of a gradient, between its first (0) and end (1) color, saved as text so copies, undo and saved looks
    // treat them like any other option: "#RRGGBB@0.25;#AARRGGBB@0.6".
    public static class PanelGradientStops
    {
        public const int Maximum = 6;
        public static List<KeyValuePair<System.Windows.Media.Color, double>> Parse(string value)
        {
            var stops = new List<KeyValuePair<System.Windows.Media.Color, double>>();
            foreach (var part in (value ?? string.Empty).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var at = part.IndexOf('@'); if (at < 0 || stops.Count >= Maximum) continue;
                if (!double.TryParse(part.Substring(at + 1).Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var position) || double.IsNaN(position)) continue;
                try { if (System.Windows.Media.ColorConverter.ConvertFromString(part.Substring(0, at).Trim()) is System.Windows.Media.Color color) stops.Add(new KeyValuePair<System.Windows.Media.Color, double>(color, Math.Max(0, Math.Min(1, position)))); }
                catch (FormatException) { }
            }
            return stops;
        }
        public static string Format(IEnumerable<KeyValuePair<System.Windows.Media.Color, double>> stops)
            => string.Join(";", stops.Take(Maximum).Select(stop => stop.Key.ToString(System.Globalization.CultureInfo.InvariantCulture) + "@" + Math.Round(stop.Value, 3).ToString(System.Globalization.CultureInfo.InvariantCulture)));
        public static string Normalize(string value) => Format(Parse(value));
    }

    // Saved as numbers: append new values at the end.
    public enum PanelFill { Solid, LinearGradient, RadialGradient }
    public enum PanelEasing { Smooth, Linear, Spring, Snappy, Bounce, Elastic }
    public enum PanelIdleAnimation { None, Breathe, Float, Pulse, GlowPulse, RotateGradient, ColorShift, Sway }

    public class StartPageViewArgs : StartPageViewArgsBase
    {
        public StartPageViewArgs() : base() {}
        public StartPageViewArgs(Guid pluginId)
        {
            PluginId = pluginId;
        }
        public StartPageViewArgs(StartPageViewArgsBase baseArgs, Guid pluginId) : this(pluginId)
        {
            var props = GetType().GetProperties();
            foreach(var baseProp in typeof(StartPageViewArgsBase).GetProperties())
            {
                var targetProp = props.FirstOrDefault(prop => prop.Name == baseProp.Name && prop.PropertyType == baseProp.PropertyType);
                if(targetProp != null)
                {
                    targetProp.SetValue(this, baseProp.GetValue(baseArgs), null);
                }
            }
            
        }
        public Guid PluginId { get; set; }
    }
}
