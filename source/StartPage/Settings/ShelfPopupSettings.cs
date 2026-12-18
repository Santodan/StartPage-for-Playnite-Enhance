using LandingPage.Models;
using LandingPage.Models.Layout;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace LandingPage.Settings
{
    // Step 25.12: the game details popup of a shelves widget (set for the widget, a shelf can have its own copy).
    // Parts are saved by name in one text ("Header,Source,!Genres,..."; "!" = hidden), so new parts can be added later.
    public enum ShelfPopupPart
    {
        [Description("Logo or title")] Header,
        [Description("Description")] Description,
        [Description("Source")] Source,
        [Description("Platforms")] Platforms,
        [Description("Genres")] Genres,
        [Description("Tags")] Tags,
        [Description("Features")] Features,
        [Description("Categories")] Categories,
        [Description("Developers")] Developers,
        [Description("Publishers")] Publishers,
        [Description("Series")] Series,
        [Description("Time played")] Playtime,
        [Description("Last played")] LastPlayed,
        [Description("Play count")] PlayCount,
        [Description("Release date")] ReleaseDate,
        [Description("Date added")] Added,
        [Description("Completion status")] CompletionStatus,
        [Description("Scores (critic, community, user)")] Scores,
        [Description("Achievements")] Achievements,
        [Description("HowLongToBeat times")] HowLongToBeat,
        [Description("Installed or not")] Installation
    }

    public enum ShelfPopupHeader
    {
        [Description("Logo, or the title when there is no logo")] LogoOrTitle,
        [Description("Title only")] Title,
        [Description("Logo only")] Logo,
        [Description("Logo and title")] LogoAndTitle
    }

    public enum ShelfPopupPlacement
    {
        [Description("Right of the game")] Right,
        [Description("Left of the game")] Left,
        [Description("Above the game")] Above,
        [Description("Below the game")] Below
    }

    public enum ShelfPopupHeight
    {
        [Description("Same height as the cover")] MatchCover,
        [Description("Fixed height")] Fixed,
        [Description("Fit the content (up to the height)")] FitContent
    }

    public enum ShelfPopupAnimation
    {
        [Description("Fade")] Fade,
        [Description("Slide")] Slide,
        [Description("Unfold")] Scroll,
        [Description("None")] None
    }

    public enum ShelfPopupCover
    {
        [Description("Hidden")] Hidden,
        [Description("Left of the details")] Left,
        [Description("Right of the details")] Right,
        [Description("Above the details")] Top
    }

    public enum ShelfPopupOverflow
    {
        [Description("Scroll (move the pointer onto the popup)")] Scroll,
        [Description("Scroll by itself, slowly")] AutoScroll,
        [Description("Cut off")] Cut
    }

    public enum ShelfPopupOverlayArea
    {
        [Description("The whole popup")] Whole,
        [Description("Behind the details only (a card)")] Details
    }

    public enum ShelfPopupFadeEdge
    {
        [Description("No fade (even color)")] None,
        [Description("Clear at the top")] Top,
        [Description("Clear at the bottom")] Bottom,
        [Description("Clear on the left")] Left,
        [Description("Clear on the right")] Right
    }

    public enum ShelfPopupImage
    {
        [Description("Background image")] BackgroundImage,
        [Description("Cover")] Cover
    }

    public class ShelfPopupPartItem : ObservableObject
    {
        public ShelfPopupPart Part { get; set; }
        public string Name => ShelfPopupSettings.PartName(Part);
        private bool show;
        public bool Show { get => show; set => SetValue(ref show, value); }
    }

    public class ShelfPopupSettings : ObservableObject
    {
        public const string DefaultParts = "Header,Source,Features,Playtime,LastPlayed";

        private static double Clamp(double value, double min, double max, double fallback)
            => double.IsNaN(value) || double.IsInfinity(value) ? fallback : Math.Max(min, Math.Min(max, value));
        private static T Known<T>(T value, T fallback) where T : struct => Enum.IsDefined(typeof(T), value) ? value : fallback;
        private static string ColorOr(string value, string fallback)
        {
            try { System.Windows.Media.ColorConverter.ConvertFromString(value ?? string.Empty); return value; }
            catch (Exception) { return fallback; }
        }

        // ---- Content ----
        private string parts = DefaultParts;
        public string Parts { get => parts; set => SetValue(ref parts, Format(Parse(value, false))); }

        private ShelfPopupHeader header = ShelfPopupHeader.LogoOrTitle;
        public ShelfPopupHeader Header { get => header; set => SetValue(ref header, Known(value, ShelfPopupHeader.LogoOrTitle)); }
        private double logoHeight = 50;
        public double LogoHeight { get => logoHeight; set => SetValue(ref logoHeight, Clamp(value, 20, 160, 50)); }

        private ShelfPopupCover cover = ShelfPopupCover.Hidden;
        public ShelfPopupCover Cover { get => cover; set => SetValue(ref cover, Known(value, ShelfPopupCover.Hidden)); }
        private double coverWidth = 100;
        public double CoverWidth { get => coverWidth; set => SetValue(ref coverWidth, Clamp(value, 40, 300, 100)); }

        private bool showLabels = true;
        public bool ShowLabels { get => showLabels; set => SetValue(ref showLabels, value); }
        private int descriptionLines = 4;
        public int DescriptionLines { get => descriptionLines; set => SetValue(ref descriptionLines, Math.Max(1, Math.Min(30, value))); }
        private int listLimit = 4;
        public int ListLimit { get => listLimit; set => SetValue(ref listLimit, Math.Max(0, Math.Min(20, value))); }
        // Time played and last played as Playnite writes them (as before), or in the formats below.
        private bool playniteFormats = true;
        public bool PlayniteFormats { get => playniteFormats; set => SetValue(ref playniteFormats, value); }
        private ShelfPlaytimeFormat playtimeFormat = ShelfPlaytimeFormat.DecimalHours;
        public ShelfPlaytimeFormat PlaytimeFormat { get => playtimeFormat; set => SetValue(ref playtimeFormat, Known(value, ShelfPlaytimeFormat.DecimalHours)); }
        private ShelfInfoDateFormat dateFormat = ShelfInfoDateFormat.Short;
        public ShelfInfoDateFormat DateFormat { get => dateFormat; set => SetValue(ref dateFormat, Known(value, ShelfInfoDateFormat.Short)); }
        private HltbTimeFormat hltbFormat = HltbTimeFormat.HoursMinutes;
        public HltbTimeFormat HltbFormat { get => hltbFormat; set => SetValue(ref hltbFormat, Known(value, HltbTimeFormat.HoursMinutes)); }
        // Achievement progress: the hovered shelf's look (default) or the popup's own look (the shared progress look editor).
        private bool achievementShelfLook = true;
        public bool AchievementShelfLook { get => achievementShelfLook; set => SetValue(ref achievementShelfLook, value); }
        private ProgressLook achievementLook;
        public ProgressLook AchievementLook { get => achievementLook ?? (achievementLook = new ProgressLook()); set => SetValue(ref achievementLook, value ?? new ProgressLook()); }

        // ---- Size and position ----
        private double width = 462;
        public double Width { get => width; set => SetValue(ref width, Clamp(value, 200, 1200, 462)); }
        private ShelfPopupHeight heightMode = ShelfPopupHeight.MatchCover;
        public ShelfPopupHeight HeightMode { get => heightMode; set => SetValue(ref heightMode, Known(value, ShelfPopupHeight.MatchCover)); }
        private double height = 260;
        public double Height { get => height; set => SetValue(ref height, Clamp(value, 120, 1000, 260)); }
        private ShelfPopupPlacement placement = ShelfPopupPlacement.Right;
        public ShelfPopupPlacement Placement { get => placement; set => SetValue(ref placement, Known(value, ShelfPopupPlacement.Right)); }
        private double gap = 0;
        public double Gap { get => gap; set => SetValue(ref gap, Clamp(value, 0, 80, 0)); }
        private double padding = 10;
        public double Padding { get => padding; set => SetValue(ref padding, Clamp(value, 0, 40, 10)); }

        // ---- Timing and animation ----
        private int openDelayMs = 0;
        public int OpenDelayMs { get => openDelayMs; set => SetValue(ref openDelayMs, Math.Max(0, Math.Min(3000, value))); }
        private int closeDelayMs = 160;
        public int CloseDelayMs { get => closeDelayMs; set => SetValue(ref closeDelayMs, Math.Max(0, Math.Min(2000, value))); }
        private ShelfPopupAnimation animation = ShelfPopupAnimation.Fade;
        public ShelfPopupAnimation Animation { get => animation; set => SetValue(ref animation, Known(value, ShelfPopupAnimation.Fade)); }
        private bool fadeBetweenGames = false;
        public bool FadeBetweenGames { get => fadeBetweenGames; set => SetValue(ref fadeBetweenGames, value); }
        // Off: the popup animates even when Windows animations are turned off.
        private bool followWindowsAnimations = true;
        public bool FollowWindowsAnimations { get => followWindowsAnimations; set => SetValue(ref followWindowsAnimations, value); }

        // ---- Behind the details ----
        private ShelfPopupMedia media = ShelfPopupMedia.Trailer;
        public ShelfPopupMedia Media { get => media; set => SetValue(ref media, Known(value, ShelfPopupMedia.Trailer)); }
        private ShelfPopupImage image = ShelfPopupImage.BackgroundImage;
        public ShelfPopupImage Image { get => image; set => SetValue(ref image, Known(value, ShelfPopupImage.BackgroundImage)); }
        // Opacity of the image behind the details (0.3 = the original look).
        private double imageOpacity = .3;
        public double ImageOpacity { get => imageOpacity; set => SetValue(ref imageOpacity, Clamp(value, 0, 1, .3)); }
        private bool imageFade = true;
        public bool ImageFade { get => imageFade; set => SetValue(ref imageFade, value); }
        private bool preferMicroTrailer = false;
        public bool PreferMicroTrailer { get => preferMicroTrailer; set => SetValue(ref preferMicroTrailer, value); }
        private double volume = 0;
        public double Volume { get => volume; set => SetValue(ref volume, Clamp(value, 0, 1, 0)); }
        private double trailerOpacity = 1;
        public double TrailerOpacity { get => trailerOpacity; set => SetValue(ref trailerOpacity, Clamp(value, 0, 1, 1)); }
        private bool loopTrailer = true;
        public bool LoopTrailer { get => loopTrailer; set => SetValue(ref loopTrailer, value); }
        // The trailer follows the game once the pointer rests this long (sweeping along a shelf loads no video).
        private int trailerDelayMs = 250;
        public int TrailerDelayMs { get => trailerDelayMs; set => SetValue(ref trailerDelayMs, Math.Max(0, Math.Min(5000, value))); }
        // Glass: the dashboard behind, blurred, under a tint (the fill color) strong enough to keep the details readable.
        private double glassBlur = 12;
        public double GlassBlur { get => glassBlur; set => SetValue(ref glassBlur, Clamp(value, 0, 60, 12)); }
        private double glassTint = .65;
        public double GlassTint { get => glassTint; set => SetValue(ref glassTint, Clamp(value, 0, 1, .65)); }
        // Trailer from Steam when the game has no trailer file (Extra Metadata Loader), as the Featured game widget does.
        private bool trailerFromSteam = true;
        public bool TrailerFromSteam { get => trailerFromSteam; set => SetValue(ref trailerFromSteam, value); }
        private bool trailerDownloadFromSteam = false;
        public bool TrailerDownloadFromSteam { get => trailerDownloadFromSteam; set => SetValue(ref trailerDownloadFromSteam, value); }
        private bool trailerSteamHighQuality = false;
        public bool TrailerSteamHighQuality { get => trailerSteamHighQuality; set => SetValue(ref trailerSteamHighQuality, value); }

        // ---- Content larger than the popup ----
        private ShelfPopupOverflow overflow = ShelfPopupOverflow.Scroll;
        public ShelfPopupOverflow Overflow { get => overflow; set => SetValue(ref overflow, Known(value, ShelfPopupOverflow.Scroll)); }
        private double autoScrollSpeed = 20;
        public double AutoScrollSpeed { get => autoScrollSpeed; set => SetValue(ref autoScrollSpeed, Clamp(value, 5, 120, 20)); }

        // ---- Overlay behind the text (over the image, trailer or Glass), like the shelf's info background ----
        private bool overlay = false;
        public bool Overlay { get => overlay; set => SetValue(ref overlay, value); }
        private ShelfPopupOverlayArea overlayArea = ShelfPopupOverlayArea.Whole;
        public ShelfPopupOverlayArea OverlayArea { get => overlayArea; set => SetValue(ref overlayArea, Known(value, ShelfPopupOverlayArea.Whole)); }
        private string overlayColor = "#000000";
        public string OverlayColor { get => overlayColor; set => SetValue(ref overlayColor, ColorOr(value, "#000000")); }
        private double overlayOpacity = .6;
        public double OverlayOpacity { get => overlayOpacity; set => SetValue(ref overlayOpacity, Clamp(value, 0, 1, .6)); }
        private ShelfPopupFadeEdge overlayFade = ShelfPopupFadeEdge.None;
        public ShelfPopupFadeEdge OverlayFade { get => overlayFade; set => SetValue(ref overlayFade, Known(value, ShelfPopupFadeEdge.None)); }
        private double overlayFadeLength = .6;
        public double OverlayFadeLength { get => overlayFadeLength; set => SetValue(ref overlayFadeLength, Clamp(value, .1, 1, .6)); }
        private double overlayPadding = 8;
        public double OverlayPadding { get => overlayPadding; set => SetValue(ref overlayPadding, Clamp(value, 0, 40, 8)); }
        private double overlayCornerRadius = 6;
        public double OverlayCornerRadius { get => overlayCornerRadius; set => SetValue(ref overlayCornerRadius, Clamp(value, 0, 40, 6)); }

        // ---- Look ----
        // Theme colors: Playnite's dark fill and item background (as before). Off: the color below (also the Glass tint).
        private bool themeBackground = true;
        public bool ThemeBackground { get => themeBackground; set => SetValue(ref themeBackground, value); }
        private string backgroundColor = "#303030";
        public string BackgroundColor { get => backgroundColor; set => SetValue(ref backgroundColor, ColorOr(value, "#303030")); }
        private double backgroundOpacity = 1;
        public double BackgroundOpacity { get => backgroundOpacity; set => SetValue(ref backgroundOpacity, Clamp(value, 0, 1, 1)); }
        private double cornerRadius = 7;
        public double CornerRadius { get => cornerRadius; set => SetValue(ref cornerRadius, Clamp(value, 0, 40, 7)); }
        private double borderWidth = 0;
        public double BorderWidth { get => borderWidth; set => SetValue(ref borderWidth, Clamp(value, 0, 8, 0)); }
        private string borderColor = "#60FFFFFF";
        public string BorderColor { get => borderColor; set => SetValue(ref borderColor, ColorOr(value, "#60FFFFFF")); }
        private bool shadow = false;
        public bool Shadow { get => shadow; set => SetValue(ref shadow, value); }
        private double shadowSize = 16;
        public double ShadowSize { get => shadowSize; set => SetValue(ref shadowSize, Clamp(value, 2, 40, 16)); }
        // Step 25.12 (owner request: the border and frame options other widgets have, as in the shared panel appearance).
        private PanelFill fillStyle = PanelFill.Solid;
        public PanelFill FillStyle { get => fillStyle; set => SetValue(ref fillStyle, Known(value, PanelFill.Solid)); }
        private string backgroundColor2 = "#101828";
        public string BackgroundColor2 { get => backgroundColor2; set => SetValue(ref backgroundColor2, ColorOr(value, "#101828")); }
        private double gradientEndOpacity = 1;
        public double GradientEndOpacity { get => gradientEndOpacity; set => SetValue(ref gradientEndOpacity, Clamp(value, 0, 1, 1)); }
        private double gradientAngle = 90;
        public double GradientAngle { get => gradientAngle; set => SetValue(ref gradientAngle, Clamp(value, 0, 360, 90)); }
        private bool borderGradient = false;
        public bool BorderGradient { get => borderGradient; set => SetValue(ref borderGradient, value); }
        private string borderColor2 = "#62B6FF";
        public string BorderColor2 { get => borderColor2; set => SetValue(ref borderColor2, ColorOr(value, "#62B6FF")); }
        private double borderAngle = 45;
        public double BorderAngle { get => borderAngle; set => SetValue(ref borderAngle, Clamp(value, 0, 360, 45)); }
        private double borderOpacity = 1;
        public double BorderOpacity { get => borderOpacity; set => SetValue(ref borderOpacity, Clamp(value, 0, 1, 1)); }
        private string shadowColor = "#000000";
        public string ShadowColor { get => shadowColor; set => SetValue(ref shadowColor, ColorOr(value, "#000000")); }
        private double shadowDepth = 2;
        public double ShadowDepth { get => shadowDepth; set => SetValue(ref shadowDepth, Clamp(value, 0, 30, 2)); }
        private double shadowDirection = 315;
        public double ShadowDirection { get => shadowDirection; set => SetValue(ref shadowDirection, Clamp(value, 0, 360, 315)); }
        private double shadowOpacity = .6;
        public double ShadowOpacity { get => shadowOpacity; set => SetValue(ref shadowOpacity, Clamp(value, 0, 1, .6)); }
        private bool glow = false;
        public bool Glow { get => glow; set => SetValue(ref glow, value); }
        private string glowColor = "#62B6FF";
        public string GlowColor { get => glowColor; set => SetValue(ref glowColor, ColorOr(value, "#62B6FF")); }
        private double glowSize = 18;
        public double GlowSize { get => glowSize; set => SetValue(ref glowSize, Clamp(value, 2, 40, 18)); }
        private double glowOpacity = .7;
        public double GlowOpacity { get => glowOpacity; set => SetValue(ref glowOpacity, Clamp(value, 0, 1, .7)); }
        // Lines: under the logo or title, and between the detail rows.
        private bool titleDivider = false;
        public bool TitleDivider { get => titleDivider; set => SetValue(ref titleDivider, value); }
        private bool rowDividers = false;
        public bool RowDividers { get => rowDividers; set => SetValue(ref rowDividers, value); }
        private string dividerColor = "#40FFFFFF";
        public string DividerColor { get => dividerColor; set => SetValue(ref dividerColor, ColorOr(value, "#40FFFFFF")); }
        private double dividerWidth = 1;
        public double DividerWidth { get => dividerWidth; set => SetValue(ref dividerWidth, Clamp(value, .5, 6, 1)); }

        // ---- Text (each part: size, bold, italic, own color; the defaults are the earlier popup) ----
        private string fontFamily = string.Empty;
        public string FontFamily { get => fontFamily; set => SetValue(ref fontFamily, value?.Trim() ?? string.Empty); }
        private System.Windows.TextAlignment titleAlignment = System.Windows.TextAlignment.Center;
        public System.Windows.TextAlignment TitleAlignment { get => titleAlignment; set => SetValue(ref titleAlignment, Known(value, System.Windows.TextAlignment.Center)); }
        private double rowSpacing = 5;
        public double RowSpacing { get => rowSpacing; set => SetValue(ref rowSpacing, Clamp(value, 0, 30, 5)); }
        private double labelGap = 15;
        public double LabelGap { get => labelGap; set => SetValue(ref labelGap, Clamp(value, 0, 60, 15)); }

        private double titleSize = 18;
        public double TitleSize { get => titleSize; set => SetValue(ref titleSize, Clamp(value, 8, 60, 18)); }
        private bool titleBold, titleItalic, titleUseColor;
        public bool TitleBold { get => titleBold; set => SetValue(ref titleBold, value); }
        public bool TitleItalic { get => titleItalic; set => SetValue(ref titleItalic, value); }
        public bool TitleUseColor { get => titleUseColor; set => SetValue(ref titleUseColor, value); }
        private string titleColor = "#FFFFFF";
        public string TitleColor { get => titleColor; set => SetValue(ref titleColor, ColorOr(value, "#FFFFFF")); }

        private double labelSize = 14;
        public double LabelSize { get => labelSize; set => SetValue(ref labelSize, Clamp(value, 6, 40, 14)); }
        private bool labelBold, labelItalic, labelUseColor;
        public bool LabelBold { get => labelBold; set => SetValue(ref labelBold, value); }
        public bool LabelItalic { get => labelItalic; set => SetValue(ref labelItalic, value); }
        public bool LabelUseColor { get => labelUseColor; set => SetValue(ref labelUseColor, value); }
        private string labelColor = "#C8C8C8";
        public string LabelColor { get => labelColor; set => SetValue(ref labelColor, ColorOr(value, "#C8C8C8")); }

        private double textSize = 14;
        public double TextSize { get => textSize; set => SetValue(ref textSize, Clamp(value, 6, 40, 14)); }
        private bool textBold, textItalic, textUseColor;
        public bool TextBold { get => textBold; set => SetValue(ref textBold, value); }
        public bool TextItalic { get => textItalic; set => SetValue(ref textItalic, value); }
        public bool TextUseColor { get => textUseColor; set => SetValue(ref textUseColor, value); }
        private string textColor = "#FFFFFF";
        public string TextColor { get => textColor; set => SetValue(ref textColor, ColorOr(value, "#FFFFFF")); }

        private double descriptionSize = 14;
        public double DescriptionSize { get => descriptionSize; set => SetValue(ref descriptionSize, Clamp(value, 6, 40, 14)); }
        private bool descriptionBold, descriptionItalic, descriptionUseColor;
        public bool DescriptionBold { get => descriptionBold; set => SetValue(ref descriptionBold, value); }
        public bool DescriptionItalic { get => descriptionItalic; set => SetValue(ref descriptionItalic, value); }
        public bool DescriptionUseColor { get => descriptionUseColor; set => SetValue(ref descriptionUseColor, value); }
        private string descriptionColor = "#E6E6E6";
        public string DescriptionColor { get => descriptionColor; set => SetValue(ref descriptionColor, ColorOr(value, "#E6E6E6")); }

        private bool textShadow = false;
        public bool TextShadow { get => textShadow; set => SetValue(ref textShadow, value); }
        private string textShadowColor = "#000000";
        public string TextShadowColor { get => textShadowColor; set => SetValue(ref textShadowColor, ColorOr(value, "#000000")); }
        private double textShadowOpacity = .8;
        public double TextShadowOpacity { get => textShadowOpacity; set => SetValue(ref textShadowOpacity, Clamp(value, 0, 1, .8)); }

        // ---- Parts ----
        public static string PartName(ShelfPopupPart part)
            => typeof(ShelfPopupPart).GetField(part.ToString())?.GetCustomAttributes(typeof(DescriptionAttribute), false).OfType<DescriptionAttribute>().FirstOrDefault()?.Description ?? part.ToString();

        // Every part once, in the saved order; parts the text does not name are added at the end, hidden.
        public static List<ShelfPopupPartItem> Parse(string text) => Parse(text, true);
        private static List<ShelfPopupPartItem> Parse(string text, bool all)
        {
            var list = new List<ShelfPopupPartItem>();
            foreach (var raw in (text ?? DefaultParts).Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var entry = raw.Trim(); var hidden = entry.StartsWith("!", StringComparison.Ordinal);
                if (hidden) entry = entry.Substring(1).Trim();
                if (!Enum.TryParse(entry, true, out ShelfPopupPart part) || !Enum.IsDefined(typeof(ShelfPopupPart), part) || list.Any(item => item.Part == part)) continue;
                list.Add(new ShelfPopupPartItem { Part = part, Show = !hidden });
            }
            if (all)
            foreach (ShelfPopupPart part in Enum.GetValues(typeof(ShelfPopupPart)))
                if (!list.Any(item => item.Part == part)) list.Add(new ShelfPopupPartItem { Part = part, Show = false });
            return list;
        }

        public static string Format(IEnumerable<ShelfPopupPartItem> items)
            => string.Join(",", items.Select(item => (item.Show ? "" : "!") + item.Part));

        public IEnumerable<ShelfPopupPart> VisibleParts() => Parse(Parts).Where(item => item.Show).Select(item => item.Part);
        public bool Shows(ShelfPopupPart part) => VisibleParts().Contains(part);

        public void SetPart(ShelfPopupPart part, bool show)
        {
            var list = Parse(Parts); list.First(item => item.Part == part).Show = show; Parts = Format(list);
        }

        public void MovePart(ShelfPopupPart part, int offset)
        {
            var list = Parse(Parts); var index = list.FindIndex(item => item.Part == part); var target = index + offset;
            if (index < 0 || target < 0 || target >= list.Count) return;
            var moved = list[index]; list.RemoveAt(index); list.Insert(target, moved); Parts = Format(list);
        }

        public ShelfPopupSettings Copy() => DashboardProfiles.Clone(this);
        public void ResetToDefaults()
        {
            var fresh = new ShelfPopupSettings();
            foreach (var property in typeof(ShelfPopupSettings).GetProperties().Where(p => p.CanRead && p.CanWrite && p.GetIndexParameters().Length == 0))
                property.SetValue(this, property.GetValue(fresh));
        }
    }
}
