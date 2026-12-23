using System;
using LandingPage.Models;

namespace LandingPage.Settings
{
    // Step 25.10: StartPage's own widgets built on other extensions' data (HowLongToBeat, screenshots, Extra Metadata
    // Loader trailer and logo, UniPlaySong). The base holds which game they follow and the common look.
    public abstract class ExtensionGameWidgetSettings : ObservableObjectExt
    {
        protected static int Limit(int value,int min,int max) => Math.Max(min,Math.Min(max,value));
        protected static double Limit(double value,double min,double max) => double.IsNaN(value) || double.IsInfinity(value) ? min : Math.Max(min,Math.Min(max,value));

        private ExtensionGameSource source = ExtensionGameSource.DashboardDefault;
        public ExtensionGameSource Source { get => source; set => SetValue(ref source,Enum.IsDefined(typeof(ExtensionGameSource),value) ? value : ExtensionGameSource.DashboardDefault); }
        private int hoverDelayMs = 250;
        public int HoverDelayMs { get => hoverDelayMs; set => SetValue(ref hoverDelayMs,Limit(value,0,3000)); }
        private bool keepLastHovered = true;
        public bool KeepLastHovered { get => keepLastHovered; set => SetValue(ref keepLastHovered,value); }
        private bool showGameName;
        public bool ShowGameName { get => showGameName; set => SetValue(ref showGameName,value); }
        private bool showMessages = true;
        public bool ShowMessages { get => showMessages; set => SetValue(ref showMessages,value); }
        private double textSize = 14;
        public double TextSize { get => textSize; set => SetValue(ref textSize,Limit(value,8,48)); }

        public virtual void ResetOptions() { Source = ExtensionGameSource.DashboardDefault; HoverDelayMs = 250; KeepLastHovered = true; ShowGameName = false; ShowMessages = true; TextSize = 14; }
    }

    // ---------------------------------------------------------------- HowLongToBeat
    public enum HltbLayout { Rows, Compact, Tiles }
    public enum HltbTimeFormat { HoursMinutes, Hours, HoursDecimal }

    public sealed class HowLongToBeatWidgetSettings : ExtensionGameWidgetSettings
    {
        private HltbTimeKind timeKind = HltbTimeKind.FollowHowLongToBeat;
        public HltbTimeKind TimeKind { get => timeKind; set => SetValue(ref timeKind,Enum.IsDefined(typeof(HltbTimeKind),value) ? value : HltbTimeKind.FollowHowLongToBeat); }
        private HltbLayout layout = HltbLayout.Rows;
        public HltbLayout Layout { get => layout; set => SetValue(ref layout,Enum.IsDefined(typeof(HltbLayout),value) ? value : HltbLayout.Rows); }
        private HltbTimeFormat timeFormat = HltbTimeFormat.HoursMinutes;
        public HltbTimeFormat TimeFormat { get => timeFormat; set => SetValue(ref timeFormat,Enum.IsDefined(typeof(HltbTimeFormat),value) ? value : HltbTimeFormat.HoursMinutes); }
        private bool showMainStory = true, showMainExtra = true, showCompletionist = true, showSolo, showCoOp, showVs;
        public bool ShowMainStory { get => showMainStory; set => SetValue(ref showMainStory,value); }
        public bool ShowMainExtra { get => showMainExtra; set => SetValue(ref showMainExtra,value); }
        public bool ShowCompletionist { get => showCompletionist; set => SetValue(ref showCompletionist,value); }
        public bool ShowSolo { get => showSolo; set => SetValue(ref showSolo,value); }
        public bool ShowCoOp { get => showCoOp; set => SetValue(ref showCoOp,value); }
        public bool ShowVs { get => showVs; set => SetValue(ref showVs,value); }
        private string mainStoryLabel = "Main story", mainExtraLabel = "Main + extras", completionistLabel = "Completionist", soloLabel = "Solo", coOpLabel = "Co-op", vsLabel = "Versus";
        public string MainStoryLabel { get => mainStoryLabel; set => SetValue(ref mainStoryLabel,string.IsNullOrWhiteSpace(value) ? "Main story" : value); }
        public string MainExtraLabel { get => mainExtraLabel; set => SetValue(ref mainExtraLabel,string.IsNullOrWhiteSpace(value) ? "Main + extras" : value); }
        public string CompletionistLabel { get => completionistLabel; set => SetValue(ref completionistLabel,string.IsNullOrWhiteSpace(value) ? "Completionist" : value); }
        public string SoloLabel { get => soloLabel; set => SetValue(ref soloLabel,string.IsNullOrWhiteSpace(value) ? "Solo" : value); }
        public string CoOpLabel { get => coOpLabel; set => SetValue(ref coOpLabel,string.IsNullOrWhiteSpace(value) ? "Co-op" : value); }
        public string VsLabel { get => vsLabel; set => SetValue(ref vsLabel,string.IsNullOrWhiteSpace(value) ? "Versus" : value); }
        // Your playtime as a bar against each time, and as a line.
        private bool showProgress = true, showPlaytime = true, showPercent = true, openOnClick = true, hideEmptyTimes = true;
        public bool ShowProgress { get => showProgress; set => SetValue(ref showProgress,value); }
        public bool ShowPlaytime { get => showPlaytime; set => SetValue(ref showPlaytime,value); }
        public bool ShowPercent { get => showPercent; set => SetValue(ref showPercent,value); }
        public bool OpenOnClick { get => openOnClick; set => SetValue(ref openOnClick,value); }
        public bool HideEmptyTimes { get => hideEmptyTimes; set => SetValue(ref hideEmptyTimes,value); }
        private string barColor = "#FF4FA3E0", completeColor = "#FF4CAF50", trackColor = "#33FFFFFF";
        public string BarColor { get => barColor; set => SetValue(ref barColor,string.IsNullOrWhiteSpace(value) ? "#FF4FA3E0" : value.Trim()); }
        public string CompleteColor { get => completeColor; set => SetValue(ref completeColor,string.IsNullOrWhiteSpace(value) ? "#FF4CAF50" : value.Trim()); }
        public string TrackColor { get => trackColor; set => SetValue(ref trackColor,string.IsNullOrWhiteSpace(value) ? "#33FFFFFF" : value.Trim()); }
        private double barHeight = 8, barRadius = 4;
        public double BarHeight { get => barHeight; set => SetValue(ref barHeight,Limit(value,2,40)); }
        public double BarRadius { get => barRadius; set => SetValue(ref barRadius,Limit(value,0,20)); }
        private int tileColumns = 3;
        public int TileColumns { get => tileColumns; set => SetValue(ref tileColumns,Limit(value,1,6)); }
        private string emptyText = "No HowLongToBeat data for this game yet.";
        public string EmptyText { get => emptyText; set => SetValue(ref emptyText,value ?? string.Empty); }

        // The bars' look (shared progress look; starts from the bar height, corners and colors above).
        private ProgressLook progressLook;
        public ProgressLook ProgressLook { get => progressLook ?? (progressLook = WidgetProgress.Bar(BarColor,TrackColor,CompleteColor,BarHeight,BarRadius)); set => SetValue(ref progressLook,value); }

        public override void ResetOptions()
        {
            base.ResetOptions(); TimeKind = HltbTimeKind.FollowHowLongToBeat; Layout = HltbLayout.Rows; TimeFormat = HltbTimeFormat.HoursMinutes;
            ShowMainStory = ShowMainExtra = ShowCompletionist = true; ShowSolo = ShowCoOp = ShowVs = false;
            MainStoryLabel = "Main story"; MainExtraLabel = "Main + extras"; CompletionistLabel = "Completionist"; SoloLabel = "Solo"; CoOpLabel = "Co-op"; VsLabel = "Versus";
            ShowProgress = ShowPlaytime = ShowPercent = OpenOnClick = HideEmptyTimes = true; BarColor = "#FF4FA3E0"; CompleteColor = "#FF4CAF50"; TrackColor = "#33FFFFFF"; BarHeight = 8; BarRadius = 4; TileColumns = 3;
            EmptyText = "No HowLongToBeat data for this game yet."; ProgressLook = null;
        }
    }

    // ---------------------------------------------------------------- screenshots
    public enum ScreenshotSources { All, ScreenshotUtilities, SteamStore }
    public enum ScreenshotLayout { Slideshow, Strip, Grid }
    public enum ScreenshotClick { OpenLarge, NextImage, None }
    public enum ScreenshotArrows { OnHover, Always, Hidden }

    public sealed class ScreenshotsWidgetSettings : ExtensionGameWidgetSettings
    {
        private ScreenshotSources sources = ScreenshotSources.All;
        public ScreenshotSources Sources { get => sources; set => SetValue(ref sources,Enum.IsDefined(typeof(ScreenshotSources),value) ? value : ScreenshotSources.All); }
        private ScreenshotLayout layout = ScreenshotLayout.Slideshow;
        public ScreenshotLayout Layout { get => layout; set => SetValue(ref layout,Enum.IsDefined(typeof(ScreenshotLayout),value) ? value : ScreenshotLayout.Slideshow); }
        private ScreenshotClick clickAction = ScreenshotClick.OpenLarge;
        public ScreenshotClick ClickAction { get => clickAction; set => SetValue(ref clickAction,Enum.IsDefined(typeof(ScreenshotClick),value) ? value : ScreenshotClick.OpenLarge); }
        private int maxImages = 12, slideSeconds = 5, fadeMs = 500, gridColumns = 3;
        public int MaxImages { get => maxImages; set => SetValue(ref maxImages,Limit(value,1,100)); }
        public int SlideSeconds { get => slideSeconds; set => SetValue(ref slideSeconds,Limit(value,0,120)); }
        public int FadeMs { get => fadeMs; set => SetValue(ref fadeMs,Limit(value,0,3000)); }
        public int GridColumns { get => gridColumns; set => SetValue(ref gridColumns,Limit(value,1,8)); }
        private bool fill = true, showCounter = true, shuffle, pauseOnHover = true;
        public bool Fill { get => fill; set => SetValue(ref fill,value); }
        public bool ShowCounter { get => showCounter; set => SetValue(ref showCounter,value); }
        public bool Shuffle { get => shuffle; set => SetValue(ref shuffle,value); }
        public bool PauseOnHover { get => pauseOnHover; set => SetValue(ref pauseOnHover,value); }
        // Step 25.10 (owner report: no buttons to change images): previous/next arrows over the slideshow.
        private ScreenshotArrows arrows = ScreenshotArrows.OnHover;
        public ScreenshotArrows Arrows { get => arrows; set => SetValue(ref arrows,Enum.IsDefined(typeof(ScreenshotArrows),value) ? value : ScreenshotArrows.OnHover); }
        private double cornerRadius = 6, spacing = 6, thumbnailHeight = 90;
        public double CornerRadius { get => cornerRadius; set => SetValue(ref cornerRadius,Limit(value,0,40)); }
        public double Spacing { get => spacing; set => SetValue(ref spacing,Limit(value,0,40)); }
        public double ThumbnailHeight { get => thumbnailHeight; set => SetValue(ref thumbnailHeight,Limit(value,30,400)); }
        private string emptyText = "No screenshots for this game. Download them with Screenshot Utilities or open the game in Steam Store Screenshots Viewer.";
        public string EmptyText { get => emptyText; set => SetValue(ref emptyText,value ?? string.Empty); }

        public override void ResetOptions()
        {
            base.ResetOptions(); Sources = ScreenshotSources.All; Layout = ScreenshotLayout.Slideshow; ClickAction = ScreenshotClick.OpenLarge;
            MaxImages = 12; SlideSeconds = 5; FadeMs = 500; GridColumns = 3; Fill = true; ShowCounter = true; Shuffle = false; PauseOnHover = true; Arrows = ScreenshotArrows.OnHover; CornerRadius = 6; Spacing = 6; ThumbnailHeight = 90;
            EmptyText = "No screenshots for this game. Download them with Screenshot Utilities or open the game in Steam Store Screenshots Viewer.";
        }
    }

    // ---------------------------------------------------------------- trailer and logo
    public enum TrailerFallback { Nothing, Background, Cover, ImageRotaterBackground }
    public enum LogoFallback { GameName, Nothing, Cover }

    // Owner request: "similar things should all have the same customization in all widgets". The bars of the HowLongToBeat,
    // Music now playing and Playnite Wrapped widgets use the shared progress look (the one shelves, the Featured game,
    // achievement widgets and statistics goals use) and its editor. A widget saved before starts from its old bar options.
    public static class WidgetProgress
    {
        public static Models.ProgressLook Bar(string bar,string track,string complete,double height,double radius)
        {
            var look = new Models.ProgressLook { AchievementStyle = Models.ShelfAchievementStyle.BarOnly, AchievementBarHeight = height, AchievementBarCornerRadius = radius,
                AchievementCustomColors = true, AchievementBarColor = bar, AchievementTrackColor = track, AchievementHideText = true };
            if (!string.IsNullOrEmpty(complete)) { look.AchievementHighlightComplete = true; look.AchievementCompleteColor = complete; }
            return look;
        }
    }

    public sealed class TrailerWidgetSettings : ExtensionGameWidgetSettings
    {
        private bool preferMicro = true, muted = true, loop = true, fill = true, showControls = true, controlsVolume = true;
        public bool PreferMicro { get => preferMicro; set => SetValue(ref preferMicro,value); }
        // Owner report (no trailer played): Extra Metadata Loader can stream Steam trailers without keeping a file. Without a
        // file, the widget plays the game's Steam trailer too (like the Featured game), optionally downloaded and in high quality.
        private bool fromSteam = true, downloadFromSteam, steamHighQuality;
        public bool FromSteam { get => fromSteam; set => SetValue(ref fromSteam,value); }
        public bool DownloadFromSteam { get => downloadFromSteam; set => SetValue(ref downloadFromSteam,value); }
        public bool SteamHighQuality { get => steamHighQuality; set => SetValue(ref steamHighQuality,value); }
        public bool Muted { get => muted; set => SetValue(ref muted,value); }
        public bool Loop { get => loop; set => SetValue(ref loop,value); }
        public bool Fill { get => fill; set => SetValue(ref fill,value); }
        public bool ShowControls { get => showControls; set => SetValue(ref showControls,value); }
        public bool ControlsVolume { get => controlsVolume; set => SetValue(ref controlsVolume,value); }
        private double volume = .5, opacity = 1;
        public double Volume { get => volume; set => SetValue(ref volume,Limit(value,0,1)); }
        public double Opacity { get => opacity; set => SetValue(ref opacity,Limit(value,0,1)); }
        // Waits this long on a game before the video starts (moving across a shelf does not start each trailer).
        private int startDelayMs = 400;
        public int StartDelayMs { get => startDelayMs; set => SetValue(ref startDelayMs,Limit(value,0,5000)); }
        private TrailerFallback fallback = TrailerFallback.Background;
        public TrailerFallback Fallback { get => fallback; set => SetValue(ref fallback,Enum.IsDefined(typeof(TrailerFallback),value) ? value : TrailerFallback.Background); }
        private double cornerRadius;
        public double CornerRadius { get => cornerRadius; set => SetValue(ref cornerRadius,Limit(value,0,40)); }

        public override void ResetOptions()
        {
            base.ResetOptions(); FromSteam = true; DownloadFromSteam = false; SteamHighQuality = false; PreferMicro = true; Muted = true; Loop = true; Fill = true; ShowControls = true; ControlsVolume = true; Volume = .5; Opacity = 1; StartDelayMs = 400; Fallback = TrailerFallback.Background; CornerRadius = 0;
        }
    }

    public sealed class LogoWidgetSettings : ExtensionGameWidgetSettings
    {
        // ImageRotater's logos first (when the game has some), rotating on each game change.
        private bool useImageRotater = true, rotateImageRotater, dropShadow = true;
        public bool UseImageRotater { get => useImageRotater; set => SetValue(ref useImageRotater,value); }
        public bool RotateImageRotater { get => rotateImageRotater; set => SetValue(ref rotateImageRotater,value); }
        public bool DropShadow { get => dropShadow; set => SetValue(ref dropShadow,value); }
        private LogoFallback fallback = LogoFallback.GameName;
        public LogoFallback Fallback { get => fallback; set => SetValue(ref fallback,Enum.IsDefined(typeof(LogoFallback),value) ? value : LogoFallback.GameName); }
        private double maxScale = 1, opacity = 1, shadowBlur = 12;
        public double MaxScale { get => maxScale; set => SetValue(ref maxScale,Limit(value,.1,1)); }
        public double Opacity { get => opacity; set => SetValue(ref opacity,Limit(value,0,1)); }
        public double ShadowBlur { get => shadowBlur; set => SetValue(ref shadowBlur,Limit(value,0,60)); }
        private System.Windows.HorizontalAlignment horizontal = System.Windows.HorizontalAlignment.Center;
        public System.Windows.HorizontalAlignment Horizontal { get => horizontal; set => SetValue(ref horizontal,value); }
        private System.Windows.VerticalAlignment vertical = System.Windows.VerticalAlignment.Center;
        public System.Windows.VerticalAlignment Vertical { get => vertical; set => SetValue(ref vertical,value); }
        private int fadeMs = 300;
        public int FadeMs { get => fadeMs; set => SetValue(ref fadeMs,Limit(value,0,3000)); }

        public override void ResetOptions()
        {
            base.ResetOptions(); UseImageRotater = true; RotateImageRotater = false; DropShadow = true; Fallback = LogoFallback.GameName; MaxScale = 1; Opacity = 1; ShadowBlur = 12;
            Horizontal = System.Windows.HorizontalAlignment.Center; Vertical = System.Windows.VerticalAlignment.Center; FadeMs = 300;
        }
    }

    // ---------------------------------------------------------------- Steam news
    // Hub: the cover beside the title, date and summary (like the Steam News Hub); Card: the cover on top; List: several items.
    public enum SteamNewsLayout { Hub, Card, List }
    public enum SteamNewsOpen { PlayniteWindow, Browser, Steam, Nothing }

    public sealed class SteamNewsWidgetSettings : ExtensionGameWidgetSettings
    {
        private SteamNewsLayout layout = SteamNewsLayout.Hub;
        public SteamNewsLayout Layout { get => layout; set => SetValue(ref layout,Enum.IsDefined(typeof(SteamNewsLayout),value) ? value : SteamNewsLayout.Hub); }
        private SteamNewsOpen openWith = SteamNewsOpen.PlayniteWindow;
        public SteamNewsOpen OpenWith { get => openWith; set => SetValue(ref openWith,Enum.IsDefined(typeof(SteamNewsOpen),value) ? value : SteamNewsOpen.PlayniteWindow); }
        private int maxItems = 10, summaryLength = 280, rotateSeconds;
        public int MaxItems { get => maxItems; set => SetValue(ref maxItems,Limit(value,1,30)); }
        public int SummaryLength { get => summaryLength; set => SetValue(ref summaryLength,Limit(value,0,5000)); }
        // 0 = by hand (arrows); otherwise the next item after this many seconds.
        public int RotateSeconds { get => rotateSeconds; set => SetValue(ref rotateSeconds,Limit(value,0,600)); }
        private bool showCover = true, showDate = true, showSummary = true, showArrows = true, showFullArticle, nonSteamGames = true;
        public bool ShowCover { get => showCover; set => SetValue(ref showCover,value); }
        public bool ShowDate { get => showDate; set => SetValue(ref showDate,value); }
        public bool ShowSummary { get => showSummary; set => SetValue(ref showSummary,value); }
        public bool ShowArrows { get => showArrows; set => SetValue(ref showArrows,value); }
        // The whole article with its pictures (scrolls) instead of a summary.
        public bool ShowFullArticle { get => showFullArticle; set => SetValue(ref showFullArticle,value); }
        // Games from other stores with a Steam store link or Extra Metadata Loader's Steam match.
        public bool NonSteamGames { get => nonSteamGames; set => SetValue(ref nonSteamGames,value); }
        private double coverWidth = .45, cornerRadius = 6, titleSize = 20;
        public double CoverWidth { get => coverWidth; set => SetValue(ref coverWidth,Limit(value,.2,.8)); }
        // Owner request: the Card picture took most of the panel. Its height as a share of the panel (the text gets the
        // rest), and whether it fills that frame (cropped) or fits whole.
        private double cardCoverHeight = .4;
        public double CardCoverHeight { get => cardCoverHeight; set => SetValue(ref cardCoverHeight,Limit(value,.1,.9)); }
        private bool coverFill;
        public bool CoverFill { get => coverFill; set => SetValue(ref coverFill,value); }
        public double CornerRadius { get => cornerRadius; set => SetValue(ref cornerRadius,Limit(value,0,30)); }
        public double TitleSize { get => titleSize; set => SetValue(ref titleSize,Limit(value,10,48)); }
        private string language = "english";
        public string Language { get => language; set => SetValue(ref language,string.IsNullOrWhiteSpace(value) ? "english" : value.Trim().ToLowerInvariant()); }
        private string emptyText = "No Steam news for this game.";
        public string EmptyText { get => emptyText; set => SetValue(ref emptyText,value ?? string.Empty); }

        public override void ResetOptions()
        {
            base.ResetOptions(); Layout = SteamNewsLayout.Hub; OpenWith = SteamNewsOpen.PlayniteWindow; MaxItems = 10; SummaryLength = 280; RotateSeconds = 0;
            ShowCover = ShowDate = ShowSummary = ShowArrows = NonSteamGames = true; ShowFullArticle = false; CoverWidth = .45; CardCoverHeight = .4; CoverFill = false; CornerRadius = 6; TitleSize = 20; Language = "english"; EmptyText = "No Steam news for this game.";
        }
    }

    // ---------------------------------------------------------------- Playnite Wrapped
    public enum WrappedPeriod { Week, Month, Year }
    public enum WrappedWhich { Current, Previous }
    public enum WrappedGameClick { WrappedStory, SelectInLibrary, Nothing }

    public sealed class WrappedWidgetSettings : ObservableObjectExt
    {
        private static int Limit(int value,int min,int max) => Math.Max(min,Math.Min(max,value));
        private static double Limit(double value,double min,double max) => double.IsNaN(value) ? min : Math.Max(min,Math.Min(max,value));
        private WrappedPeriod period = WrappedPeriod.Year;
        public WrappedPeriod Period { get => period; set => SetValue(ref period,Enum.IsDefined(typeof(WrappedPeriod),value) ? value : WrappedPeriod.Year); }
        private WrappedWhich which = WrappedWhich.Current;
        public WrappedWhich Which { get => which; set => SetValue(ref which,Enum.IsDefined(typeof(WrappedWhich),value) ? value : WrappedWhich.Current); }
        private WrappedGameClick gameClick = WrappedGameClick.WrappedStory;
        public WrappedGameClick GameClick { get => gameClick; set => SetValue(ref gameClick,Enum.IsDefined(typeof(WrappedGameClick),value) ? value : WrappedGameClick.WrappedStory); }
        private int topCount = 5;
        public int TopCount { get => topCount; set => SetValue(ref topCount,Limit(value,0,10)); }
        private bool showComparison = true, showRhythm = true, showLongest = true, showCovers = true, showOpenButton = true, excludeHidden = true;
        public bool ShowComparison { get => showComparison; set => SetValue(ref showComparison,value); }
        public bool ShowRhythm { get => showRhythm; set => SetValue(ref showRhythm,value); }
        public bool ShowLongest { get => showLongest; set => SetValue(ref showLongest,value); }
        public bool ShowCovers { get => showCovers; set => SetValue(ref showCovers,value); }
        public bool ShowOpenButton { get => showOpenButton; set => SetValue(ref showOpenButton,value); }
        public bool ExcludeHidden { get => excludeHidden; set => SetValue(ref excludeHidden,value); }
        private double textSize = 14, totalSize = 34;
        public double TextSize { get => textSize; set => SetValue(ref textSize,Limit(value,8,40)); }
        public double TotalSize { get => totalSize; set => SetValue(ref totalSize,Limit(value,14,90)); }
        private string barColor = "#FFE8A33D";
        public string BarColor { get => barColor; set => SetValue(ref barColor,string.IsNullOrWhiteSpace(value) ? "#FFE8A33D" : value.Trim()); }
        private ProgressLook progressLook;
        public ProgressLook ProgressLook { get => progressLook ?? (progressLook = WidgetProgress.Bar(BarColor,"#32FFFFFF",null,5,2.5)); set => SetValue(ref progressLook,value); }
        private string titleFormat = "Your {period} in games";
        public string TitleFormat { get => titleFormat; set => SetValue(ref titleFormat,value ?? string.Empty); }

        public void ResetOptions()
        {
            Period = WrappedPeriod.Year; Which = WrappedWhich.Current; GameClick = WrappedGameClick.WrappedStory; TopCount = 5;
            ShowComparison = ShowRhythm = ShowLongest = ShowCovers = ShowOpenButton = ExcludeHidden = true; TextSize = 14; TotalSize = 34; BarColor = "#FFE8A33D"; TitleFormat = "Your {period} in games"; ProgressLook = null;
        }
    }

    // ---------------------------------------------------------------- UniPlaySong now playing
    public enum NowPlayingLayout { Row, Card }
    // Owner request: the time as current/total (default), only the current time, the time left, or current/total and left.
    public enum NowPlayingTimeFormat { CurrentAndTotal, Current, Remaining, CurrentTotalAndRemaining }
    // Owner request: long titles: cut with "...", wrap onto more lines, or scroll sideways.
    public enum WidgetTextOverflow { Trim, Wrap, Scroll }

    public sealed class NowPlayingWidgetSettings : ObservableObjectExt
    {
        private static double Limit(double value,double min,double max) => double.IsNaN(value) ? min : Math.Max(min,Math.Min(max,value));
        // Step 25.10: where it looks: Automatic (whatever plays, Prefer first) or one place; Windows media can be limited to
        // one app (foobar2000, MusicBee, Spotify, a browser...).
        private MusicSourceKind source = MusicSourceKind.Automatic, prefer = MusicSourceKind.UniPlaySong;
        public MusicSourceKind Source { get => source; set => SetValue(ref source,Enum.IsDefined(typeof(MusicSourceKind),value) ? value : MusicSourceKind.Automatic); }
        public MusicSourceKind Prefer { get => prefer; set => SetValue(ref prefer,Enum.IsDefined(typeof(MusicSourceKind),value) && value != MusicSourceKind.Automatic ? value : MusicSourceKind.UniPlaySong); }
        private string windowsApp = string.Empty;
        public string WindowsApp { get => windowsApp; set => SetValue(ref windowsApp,(value ?? string.Empty).Trim()); }
        private bool showArtist = true, showAlbum, showSourceName = true, useTrackArt = true, showPrevious = true;
        public bool ShowArtist { get => showArtist; set => SetValue(ref showArtist,value); }
        public bool ShowAlbum { get => showAlbum; set => SetValue(ref showAlbum,value); }
        public bool ShowSourceName { get => showSourceName; set => SetValue(ref showSourceName,value); }
        // The track's own cover (Windows media, Spotify, Last.fm); UniPlaySong songs show the game's cover.
        public bool UseTrackArt { get => useTrackArt; set => SetValue(ref useTrackArt,value); }
        public bool ShowPrevious { get => showPrevious; set => SetValue(ref showPrevious,value); }
        private NowPlayingLayout layout = NowPlayingLayout.Row;
        public NowPlayingLayout Layout { get => layout; set => SetValue(ref layout,Enum.IsDefined(typeof(NowPlayingLayout),value) ? value : NowPlayingLayout.Row); }
        private bool showCover = true, showGame = true, showProgress = true, showTimes = true, showButtons = true, hideWhenSilent;
        public bool ShowCover { get => showCover; set => SetValue(ref showCover,value); }
        public bool ShowGame { get => showGame; set => SetValue(ref showGame,value); }
        public bool ShowProgress { get => showProgress; set => SetValue(ref showProgress,value); }
        public bool ShowTimes { get => showTimes; set => SetValue(ref showTimes,value); }
        public bool ShowButtons { get => showButtons; set => SetValue(ref showButtons,value); }
        public bool HideWhenSilent { get => hideWhenSilent; set => SetValue(ref hideWhenSilent,value); }
        private double textSize = 14, coverSize = 64;
        public double TextSize { get => textSize; set => SetValue(ref textSize,Limit(value,8,48)); }
        public double CoverSize { get => coverSize; set => SetValue(ref coverSize,Limit(value,24,300)); }
        private string barColor = "#FF4FA3E0";
        public string BarColor { get => barColor; set => SetValue(ref barColor,string.IsNullOrWhiteSpace(value) ? "#FF4FA3E0" : value.Trim()); }
        private string silentText = "No music playing.";
        public string SilentText { get => silentText; set => SetValue(ref silentText,value ?? string.Empty); }
        private NowPlayingTimeFormat timeFormat = NowPlayingTimeFormat.CurrentAndTotal;
        public NowPlayingTimeFormat TimeFormat { get => timeFormat; set => SetValue(ref timeFormat,Enum.IsDefined(typeof(NowPlayingTimeFormat),value) ? value : NowPlayingTimeFormat.CurrentAndTotal); }
        // Times on the bar's line (left of it... right) instead of under it.
        // Owner request: the order of the lines (title, artist, album, game, player, progress, times, buttons).
        public static readonly string[] DefaultOrder = { "Title", "Artist", "Album", "Game", "Player", "Progress", "Times", "Buttons" };
        private string lineOrder = string.Join(",",DefaultOrder);
        public string LineOrder { get => lineOrder; set => SetValue(ref lineOrder,string.Join(",",NormalizeOrder(value))); }
        // Known keys in the saved order, then any missing ones in the default order (older layouts and new lines).
        public static System.Collections.Generic.List<string> NormalizeOrder(string order)
        {
            var result = new System.Collections.Generic.List<string>();
            foreach (var key in (order ?? string.Empty).Split(','))
            {
                var item = key.Trim(); var known = System.Array.Find(DefaultOrder,name => string.Equals(name,item,StringComparison.OrdinalIgnoreCase));
                if (known != null && !result.Contains(known)) result.Add(known);
            }
            foreach (var key in DefaultOrder) if (!result.Contains(key)) result.Add(key);
            return result;
        }
        public void MoveLine(string key,int delta)
        {
            var order = NormalizeOrder(LineOrder); var index = order.IndexOf(key); if (index < 0) return;
            var target = Math.Max(0,Math.Min(order.Count - 1,index + delta)); if (target == index) return;
            order.RemoveAt(index); order.Insert(target,key); LineOrder = string.Join(",",order);
        }
        private bool timesBesideBar;
        public bool TimesBesideBar { get => timesBesideBar; set => SetValue(ref timesBesideBar,value); }
        // Card: the text centered under the cover.
        private bool centerCardText = true;
        public bool CenterCardText { get => centerCardText; set => SetValue(ref centerCardText,value); }
        // Owner request: the text options other widgets have: a font (empty = the theme's) and one style per line.
        // Step 25.17: only read from older layouts; the font is in Appearance now (ViewProperties.MoveTextLook).
        public bool ShouldSerializeFontFamily() => FontFamily.Length > 0;
        private string fontFamily = string.Empty;
        public string FontFamily { get => fontFamily; set => SetValue(ref fontFamily,(value ?? string.Empty).Trim()); }
        private WidgetTextOverflow textOverflow = WidgetTextOverflow.Trim;
        public WidgetTextOverflow TextOverflow { get => textOverflow; set => SetValue(ref textOverflow,Enum.IsDefined(typeof(WidgetTextOverflow),value) ? value : WidgetTextOverflow.Trim); }
        private double scrollSpeed = 30;
        public double ScrollSpeed { get => scrollSpeed; set => SetValue(ref scrollSpeed,Limit(value,5,200)); }
        // Owner report (blurry text): the same text rendering options as Library statistics. Ideal (smooth) by default, also
        // when the theme sets Display; Display is sharper for small text.
        private System.Windows.Media.TextFormattingMode textFormatting = System.Windows.Media.TextFormattingMode.Ideal;
        private System.Windows.Media.TextRenderingMode textRendering = System.Windows.Media.TextRenderingMode.Auto;
        public System.Windows.Media.TextFormattingMode TextFormatting { get => textFormatting; set => SetValue(ref textFormatting,value); }
        public System.Windows.Media.TextRenderingMode TextRendering { get => textRendering; set => SetValue(ref textRendering,value); }
        // The buttons are drawn icons (sharp at any size).
        private double buttonSize = 14;
        public double ButtonSize { get => buttonSize; set => SetValue(ref buttonSize,Limit(value,8,48)); }
        // The progress (shared progress look; starts from Progress color).
        private ProgressLook progressLook;
        public ProgressLook ProgressLook { get => progressLook ?? (progressLook = WidgetProgress.Bar(BarColor,"#3CFFFFFF",null,4,2)); set => SetValue(ref progressLook,value); }
        private WidgetTextStyle titleStyle, artistStyle, gameStyle, sourceStyle, timeStyle;
        public WidgetTextStyle TitleStyle { get => titleStyle ?? (TitleStyle = new WidgetTextStyle(16,true)); set => Style(ref titleStyle,value,nameof(TitleStyle),16,true); }
        public WidgetTextStyle ArtistStyle { get => artistStyle ?? (ArtistStyle = new WidgetTextStyle(14,false)); set => Style(ref artistStyle,value,nameof(ArtistStyle),14,false); }
        public WidgetTextStyle GameStyle { get => gameStyle ?? (GameStyle = new WidgetTextStyle(14,false)); set => Style(ref gameStyle,value,nameof(GameStyle),14,false); }
        public WidgetTextStyle SourceStyle { get => sourceStyle ?? (SourceStyle = new WidgetTextStyle(11,false)); set => Style(ref sourceStyle,value,nameof(SourceStyle),11,false); }
        public WidgetTextStyle TimeStyle { get => timeStyle ?? (TimeStyle = new WidgetTextStyle(11,false)); set => Style(ref timeStyle,value,nameof(TimeStyle),11,false); }
        // A change inside a style is passed on as a change of the style itself, so the widget redraws.
        private void Style(ref WidgetTextStyle field,WidgetTextStyle value,string name,double size,bool bold)
        {
            if (field != null) field.PropertyChanged -= StyleChanged;
            field = value ?? new WidgetTextStyle(size,bold);
            field.PropertyChanged += StyleChanged;
            NotifyPropertyChanged(name,null,null);
        }
        private void StyleChanged(object sender,System.ComponentModel.PropertyChangedEventArgs e) => NotifyPropertyChanged(nameof(TitleStyle),null,null);

        public void ResetOptions()
        {
            TextOverflow = WidgetTextOverflow.Trim; ScrollSpeed = 30; TextFormatting = System.Windows.Media.TextFormattingMode.Ideal; TextRendering = System.Windows.Media.TextRenderingMode.Auto; ButtonSize = 14;
            LineOrder = string.Join(",",DefaultOrder); TimeFormat = NowPlayingTimeFormat.CurrentAndTotal; TimesBesideBar = false; CenterCardText = true;
            TitleStyle = new WidgetTextStyle(16,true); ArtistStyle = new WidgetTextStyle(14,false); GameStyle = new WidgetTextStyle(14,false); SourceStyle = new WidgetTextStyle(11,false); TimeStyle = new WidgetTextStyle(11,false);
            Source = MusicSourceKind.Automatic; Prefer = MusicSourceKind.UniPlaySong; WindowsApp = string.Empty; ShowArtist = ShowSourceName = UseTrackArt = ShowPrevious = true; ShowAlbum = false; Layout = NowPlayingLayout.Row; ShowCover = ShowGame = ShowProgress = ShowTimes = ShowButtons = true; HideWhenSilent = false; TextSize = 14; CoverSize = 64; BarColor = "#FF4FA3E0"; SilentText = "No music playing."; ProgressLook = null;
        }
    }
}
