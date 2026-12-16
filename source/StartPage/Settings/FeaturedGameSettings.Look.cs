using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using LandingPage.Converters;
using LandingPage.Models;

namespace LandingPage.Settings
{
    // Step 25.3: options for the Featured game widget and the Game: widgets. Every default reproduces the earlier look.
    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum FeaturedEmptyBehavior
    {
        [Description("Show a game from the shelves or a random game")] Fallback,
        [Description("Show a message")] Message,
        [Description("Show nothing")] Empty
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum FeaturedArtworkType
    {
        [Description("Background image")] Background,
        [Description("Cover image")] Cover,
        [Description("Icon")] Icon,
        [Description("Logo (Extra Metadata Loader)")] Logo,
        [Description("Trailer video (Extra Metadata Loader)")] Trailer,
        [Description("Slideshow (background, cover and description images)")] Slideshow,
        // Step 25.10 (owner request: ImageRotater as an option in the widgets): appended so saved layouts keep their choice.
        [Description("ImageRotater background (the next one each time)")] ImageRotaterBackground,
        [Description("ImageRotater cover (the next one each time)")] ImageRotaterCover,
        [Description("ImageRotater logo")] ImageRotaterLogo,
        [Description("Slideshow of the ImageRotater backgrounds")] ImageRotaterSlideshow
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum FeaturedOverlayStyle
    {
        [Description("Even (whole artwork)")] Solid,
        [Description("Fade up from the bottom")] FadeFromBottom,
        [Description("Fade down from the top")] FadeFromTop,
        [Description("Fade in from the left")] FadeFromLeft,
        [Description("Fade in from the right")] FadeFromRight,
        [Description("Darker edges (vignette)")] Vignette
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum FeaturedArtworkMotion
    {
        [Description("None")] None,
        [Description("Slow zoom in and out")] SlowZoom,
        [Description("Slow pan from side to side")] Pan,
        [Description("Slow pan and zoom")] PanAndZoom
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum FeaturedGameTransition
    {
        [Description("None")] None,
        [Description("Fade")] Fade,
        [Description("Slide up")] SlideUp,
        [Description("Slide from the right")] SlideLeft,
        [Description("Zoom in")] Zoom
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum FeaturedDescriptionSource
    {
        [Description("Description")] Description,
        [Description("Notes")] Notes,
        [Description("Description, or the notes when it is empty")] DescriptionOrNotes,
        [Description("Notes, or the description when they are empty")] NotesOrDescription
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum FeaturedScoreFormat
    {
        [Description("Number (85)")] Number,
        [Description("Out of 100 (85/100)")] OutOf100,
        [Description("Out of 10 (8.5/10)")] OutOf10,
        [Description("Stars (★★★★☆)")] Stars,
        [Description("Bar with the number")] Bar
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum FeaturedLinkStyle
    {
        [Description("Buttons")] Buttons,
        [Description("Text links")] TextLinks,
        [Description("Chips (small pills)")] Chips
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum FeaturedButtonStyle
    {
        [Description("Theme buttons")] Theme,
        [Description("Flat text")] Flat,
        [Description("Pills with their own color")] Pill
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum SimilarGameClickAction
    {
        [Description("Show it in the game widgets")] ShowInGameWidgets,
        [Description("Select it in the library")] OpenInLibrary,
        [Description("Play (or install)")] Play,
        [Description("Nothing")] Nothing
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum SimilarGamesSource
    {
        [Description("Your library")] Library,
        [Description("The store (Steam and GOG games)")] Stores,
        [Description("Your library and the store")] LibraryAndStores
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum SimilarGamesGrouping
    {
        [Description("No groups")] None,
        [Description("Library or store (Steam, Epic, GOG...)")] Source,
        [Description("Platform")] Platform
    }

    public partial class FeaturedGameSettings : IProgressLook
    {
        private static string ValidColor(string value, string fallback)
        {
            try { System.Windows.Media.ColorConverter.ConvertFromString(value ?? string.Empty); return value; }
            catch (Exception) { return fallback; }
        }
        private static int ClampInt(int value, int min, int max) => Math.Max(min, Math.Min(max, value));

        // ---- Game source ----
        private bool favoritesOnly;
        public bool FavoritesOnly { get => favoritesOnly; set => SetValue(ref favoritesOnly, value); }
        private int candidateCount = 1;
        // Sorted sources (last played, recently added, most played, top rated, recently updated) pick among the first N games.
        public int CandidateCount { get => candidateCount; set => SetValue(ref candidateCount, ClampInt(value, 1, 50)); }
        private double rotateMinutes;
        // 0 = off. Random sources pick again and sorted sources move to the next of their first N games.
        public double RotateMinutes { get => rotateMinutes; set => SetValue(ref rotateMinutes, Clamp(value, 0, 1440)); }
        private ShelfScoreField topRatedScore = ShelfScoreField.User;
        public ShelfScoreField TopRatedScore { get => topRatedScore; set => SetValue(ref topRatedScore, value); }
        private FeaturedEmptyBehavior emptyBehavior = FeaturedEmptyBehavior.Fallback;
        public FeaturedEmptyBehavior EmptyBehavior { get => emptyBehavior; set => SetValue(ref emptyBehavior, value); }
        private string emptyMessage = "No game to show";
        public string EmptyMessage { get => emptyMessage; set => SetValue(ref emptyMessage, value ?? string.Empty); }

        // ---- Title ----
        private bool titleBold = true;
        public bool TitleBold { get => titleBold; set => SetValue(ref titleBold, value); }
        private bool titleItalic;
        public bool TitleItalic { get => titleItalic; set => SetValue(ref titleItalic, value); }
        private TextAlignment titleAlignment = TextAlignment.Left;
        public TextAlignment TitleAlignment { get => titleAlignment; set => SetValue(ref titleAlignment, value); }
        private int titleMaxLines;
        // 0 = wrap without a limit; otherwise the title ends with "..." after this many lines.
        public int TitleMaxLines { get => titleMaxLines; set => SetValue(ref titleMaxLines, ClampInt(value, 0, 10)); }
        private bool showLogo;
        // Extra Metadata Loader's Logo.png instead of the title text, when the game has one.
        public bool ShowLogo { get => showLogo; set => SetValue(ref showLogo, value); }
        private double logoMaxHeight = 120;
        public double LogoMaxHeight { get => logoMaxHeight; set => SetValue(ref logoMaxHeight, Clamp(value, 24, 600)); }
        private double logoMaxWidth = 480;
        public double LogoMaxWidth { get => logoMaxWidth; set => SetValue(ref logoMaxWidth, Clamp(value, 48, 1400)); }
        private bool showSubtitle;
        public bool ShowSubtitle { get => showSubtitle; set => SetValue(ref showSubtitle, value); }
        private bool subtitleYear = true, subtitlePlatform = true, subtitleDeveloper = true, subtitleGenre, subtitleSeries;
        public bool SubtitleYear { get => subtitleYear; set => SetValue(ref subtitleYear, value); }
        public bool SubtitlePlatform { get => subtitlePlatform; set => SetValue(ref subtitlePlatform, value); }
        public bool SubtitleDeveloper { get => subtitleDeveloper; set => SetValue(ref subtitleDeveloper, value); }
        public bool SubtitleGenre { get => subtitleGenre; set => SetValue(ref subtitleGenre, value); }
        public bool SubtitleSeries { get => subtitleSeries; set => SetValue(ref subtitleSeries, value); }
        private string subtitleSeparator = " · ";
        public string SubtitleSeparator { get => subtitleSeparator; set => SetValue(ref subtitleSeparator, value ?? string.Empty); }

        // ---- Text ----
        private TextAlignment textAlignment = TextAlignment.Left;
        // Plain text, metadata and headings (formatted descriptions keep their own HTML alignment).
        public TextAlignment TextAlignment { get => textAlignment; set => SetValue(ref textAlignment, value); }
        private bool textShadow;
        public bool TextShadow { get => textShadow; set => SetValue(ref textShadow, value); }
        private double textShadowOpacity = 0.8;
        public double TextShadowOpacity { get => textShadowOpacity; set => SetValue(ref textShadowOpacity, Clamp(value, 0, 1)); }
        private double textShadowBlur = 4;
        public double TextShadowBlur { get => textShadowBlur; set => SetValue(ref textShadowBlur, Clamp(value, 0, 30)); }
        private string textShadowColor = "#000000";
        public string TextShadowColor { get => textShadowColor; set => SetValue(ref textShadowColor, ValidColor(value, "#000000")); }
        private double sectionSpacing;
        // Extra space between sections in the automatic layout.
        public double SectionSpacing { get => sectionSpacing; set => SetValue(ref sectionSpacing, Clamp(value, 0, 80)); }

        // ---- Section headings ----
        private double headingSize;
        // 0 = the metadata text size (earlier look).
        public double HeadingSize { get => headingSize; set => SetValue(ref headingSize, value <= 0 || double.IsNaN(value) ? 0 : Clamp(value, 8, 64)); }
        private bool headingBold = true, headingItalic, headingLine;
        public bool HeadingBold { get => headingBold; set => SetValue(ref headingBold, value); }
        public bool HeadingItalic { get => headingItalic; set => SetValue(ref headingItalic, value); }
        public bool HeadingLine { get => headingLine; set => SetValue(ref headingLine, value); }
        private bool headingUppercase;
        public bool HeadingUppercase { get => headingUppercase; set => SetValue(ref headingUppercase, value); }
        private bool useCustomHeadingColor;
        public bool UseCustomHeadingColor { get => useCustomHeadingColor; set => SetValue(ref useCustomHeadingColor, value); }
        private string headingColor = "#FFFFFF";
        public string HeadingColor { get => headingColor; set => SetValue(ref headingColor, ValidColor(value, "#FFFFFF")); }
        private string detailsHeading = "Game details", libraryHeading = "Library information", scoresHeading = "Scores", linksHeading = "Links",
            descriptionHeading = string.Empty, activityHeading = string.Empty, actionsHeading = string.Empty, similarHeading = "More like this";
        public string DetailsHeading { get => detailsHeading; set => SetValue(ref detailsHeading, value ?? string.Empty); }
        public string LibraryHeading { get => libraryHeading; set => SetValue(ref libraryHeading, value ?? string.Empty); }
        public string ScoresHeading { get => scoresHeading; set => SetValue(ref scoresHeading, value ?? string.Empty); }
        public string LinksHeading { get => linksHeading; set => SetValue(ref linksHeading, value ?? string.Empty); }
        public string DescriptionHeading { get => descriptionHeading; set => SetValue(ref descriptionHeading, value ?? string.Empty); }
        public string ActivityHeading { get => activityHeading; set => SetValue(ref activityHeading, value ?? string.Empty); }
        public string ActionsHeading { get => actionsHeading; set => SetValue(ref actionsHeading, value ?? string.Empty); }
        public string SimilarHeading { get => similarHeading; set => SetValue(ref similarHeading, value ?? string.Empty); }

        // ---- Fields (activity, details, library information, scores) ----
        private ShelfInfoLayout fieldLayout = ShelfInfoLayout.Lines;
        public ShelfInfoLayout FieldLayout { get => fieldLayout; set => SetValue(ref fieldLayout, value); }
        private bool nameEachField = true;
        public bool NameEachField { get => nameEachField; set => SetValue(ref nameEachField, value); }
        private bool boldFieldNames;
        public bool BoldFieldNames { get => boldFieldNames; set => SetValue(ref boldFieldNames, value); }
        private string fieldSeparator = " · ";
        public string FieldSeparator { get => fieldSeparator; set => SetValue(ref fieldSeparator, value ?? string.Empty); }
        private string chipColor = "#59000000";
        public string ChipColor { get => chipColor; set => SetValue(ref chipColor, ValidColor(value, "#59000000")); }
        private double chipCornerRadius = 8;
        public double ChipCornerRadius { get => chipCornerRadius; set => SetValue(ref chipCornerRadius, Clamp(value, 0, 20)); }
        private int nameLimit;
        // Most names per list (genres, tags, ...); the rest become "+N". 0 = all.
        public int NameLimit { get => nameLimit; set => SetValue(ref nameLimit, ClampInt(value, 0, 30)); }
        private ShelfInfoDateFormat dateFormat = ShelfInfoDateFormat.Short;
        public ShelfInfoDateFormat DateFormat { get => dateFormat; set => SetValue(ref dateFormat, value); }
        private ShelfPlaytimeFormat playtimeFormat = ShelfPlaytimeFormat.DecimalHours;
        public ShelfPlaytimeFormat PlaytimeFormat { get => playtimeFormat; set => SetValue(ref playtimeFormat, value); }

        // Extra fields (all off, so existing widgets keep their sections).
        private bool showSeries, showAgeRatings, showRegions;
        public bool ShowSeries { get => showSeries; set => SetValue(ref showSeries, value); }
        public bool ShowAgeRatings { get => showAgeRatings; set => SetValue(ref showAgeRatings, value); }
        public bool ShowRegions { get => showRegions; set => SetValue(ref showRegions, value); }
        private bool showLibrarySource, showLibraryLastPlayed, showLibraryPlaytime, showLibraryPlayCount, showLibraryFavorite, showModified, showInstallDirectory;
        public bool ShowLibrarySource { get => showLibrarySource; set => SetValue(ref showLibrarySource, value); }
        public bool ShowLibraryLastPlayed { get => showLibraryLastPlayed; set => SetValue(ref showLibraryLastPlayed, value); }
        public bool ShowLibraryPlaytime { get => showLibraryPlaytime; set => SetValue(ref showLibraryPlaytime, value); }
        public bool ShowLibraryPlayCount { get => showLibraryPlayCount; set => SetValue(ref showLibraryPlayCount, value); }
        public bool ShowLibraryFavorite { get => showLibraryFavorite; set => SetValue(ref showLibraryFavorite, value); }
        public bool ShowModified { get => showModified; set => SetValue(ref showModified, value); }
        public bool ShowInstallDirectory { get => showInstallDirectory; set => SetValue(ref showInstallDirectory, value); }
        private FeaturedScoreFormat scoreFormat = FeaturedScoreFormat.Number;
        public FeaturedScoreFormat ScoreFormat { get => scoreFormat; set => SetValue(ref scoreFormat, value); }
        private string scoreBarColor = "#62B6FF";
        public string ScoreBarColor { get => scoreBarColor; set => SetValue(ref scoreBarColor, ValidColor(value, "#62B6FF")); }

        // Activity: more lines and the shelf's achievement progress looks.
        private bool showActivityPlayCount, showActivityCompletion, showActivityFavorite, showActivityInstallation, showActivityAdded;
        public bool ShowActivityPlayCount { get => showActivityPlayCount; set => SetValue(ref showActivityPlayCount, value); }
        public bool ShowActivityCompletion { get => showActivityCompletion; set => SetValue(ref showActivityCompletion, value); }
        public bool ShowActivityFavorite { get => showActivityFavorite; set => SetValue(ref showActivityFavorite, value); }
        public bool ShowActivityInstallation { get => showActivityInstallation; set => SetValue(ref showActivityInstallation, value); }
        public bool ShowActivityAdded { get => showActivityAdded; set => SetValue(ref showActivityAdded, value); }
        private ShelfAchievementStyle achievementStyle = ShelfAchievementStyle.TextAndBar;
        public ShelfAchievementStyle AchievementStyle { get => achievementStyle; set { if (ProgressStyles.SplitLegacy(ref value, out var bar)) AchievementBarType = bar; SetValue(ref achievementStyle, value); } }
        private ProgressBarType achievementBarType;
        public ProgressBarType AchievementBarType { get => achievementBarType; set => SetValue(ref achievementBarType, value); }
        // Step 25.5: the ring, gauge and stars have their own colors, fill effect and animation unless they use the bar's look.
        private bool achievementRingSameAsBar = true, achievementRingCustomColors;
        public bool AchievementRingSameAsBar { get => achievementRingSameAsBar; set => SetValue(ref achievementRingSameAsBar, value); }
        public bool AchievementRingCustomColors { get => achievementRingCustomColors; set => SetValue(ref achievementRingCustomColors, value); }
        private string achievementRingColor = "#62B6FF", achievementRingTrackColor = "#40FFFFFF", achievementRingGradientColor = "#B388FF";
        public string AchievementRingColor { get => achievementRingColor; set => SetValue(ref achievementRingColor, ValidColor(value, "#62B6FF")); }
        public string AchievementRingTrackColor { get => achievementRingTrackColor; set => SetValue(ref achievementRingTrackColor, ValidColor(value, "#40FFFFFF")); }
        public string AchievementRingGradientColor { get => achievementRingGradientColor; set => SetValue(ref achievementRingGradientColor, ValidColor(value, "#B388FF")); }
        private ShelfAchievementFill achievementRingFill = ShelfAchievementFill.Solid;
        public ShelfAchievementFill AchievementRingFill { get => achievementRingFill; set => SetValue(ref achievementRingFill, value); }
        private ShelfAchievementAnimation achievementRingAnimation = ShelfAchievementAnimation.None;
        public ShelfAchievementAnimation AchievementRingAnimation { get => achievementRingAnimation; set => SetValue(ref achievementRingAnimation, value); }
        private int achievementRingAnimationMs = 700;
        public int AchievementRingAnimationMs { get => achievementRingAnimationMs; set => SetValue(ref achievementRingAnimationMs, Math.Max(100, Math.Min(5000, value))); }
        private LandingPage.Settings.AchievementDataSource achievementDataSource;
        /// <summary>Step 25.5: where the achievement progress is read.</summary>
        public LandingPage.Settings.AchievementDataSource AchievementDataSource { get => achievementDataSource; set => SetValue(ref achievementDataSource, value); }
        private ShelfAchievementFill achievementFill = ShelfAchievementFill.Solid;
        public ShelfAchievementFill AchievementFill { get => achievementFill; set => SetValue(ref achievementFill, value); }
        private ShelfAchievementAnimation achievementAnimation = ShelfAchievementAnimation.None;
        public ShelfAchievementAnimation AchievementAnimation { get => achievementAnimation; set => SetValue(ref achievementAnimation, value); }
        private string achievementTextTemplate = ShelveProperties.DefaultAchievementTemplate;
        public string AchievementTextTemplate { get => achievementTextTemplate; set => SetValue(ref achievementTextTemplate, value ?? string.Empty); }
        private double achievementBarHeight = 5;
        public double AchievementBarHeight { get => achievementBarHeight; set => SetValue(ref achievementBarHeight, Clamp(value, 1, 24)); }
        private double achievementRingSize = 28;
        public double AchievementRingSize { get => achievementRingSize; set => SetValue(ref achievementRingSize, Clamp(value, 12, 120)); }
        private bool achievementCustomColors;
        public bool AchievementCustomColors { get => achievementCustomColors; set => SetValue(ref achievementCustomColors, value); }
        private string achievementBarColor = "#62B6FF", achievementTrackColor = "#40FFFFFF", achievementCompleteColor = "#FFD54F";
        public string AchievementBarColor { get => achievementBarColor; set => SetValue(ref achievementBarColor, ValidColor(value, "#62B6FF")); }
        public string AchievementTrackColor { get => achievementTrackColor; set => SetValue(ref achievementTrackColor, ValidColor(value, "#40FFFFFF")); }
        public string AchievementCompleteColor { get => achievementCompleteColor; set => SetValue(ref achievementCompleteColor, ValidColor(value, "#FFD54F")); }
        private bool achievementHighlightComplete;
        public bool AchievementHighlightComplete { get => achievementHighlightComplete; set => SetValue(ref achievementHighlightComplete, value); }
        // Step 25.4: the rest of the shelf's achievement progress options (the shared progress look and editor).
        private string achievementCompleteTemplate = string.Empty, achievementTextColor = "#FFFFFF", achievementGradientColor = "#B388FF";
        public string AchievementCompleteTemplate { get => achievementCompleteTemplate; set => SetValue(ref achievementCompleteTemplate, value ?? string.Empty); }
        private ShelfAchievementBarPosition achievementBarPosition = ShelfAchievementBarPosition.BelowText;
        public ShelfAchievementBarPosition AchievementBarPosition { get => achievementBarPosition; set => SetValue(ref achievementBarPosition, value); }
        private double achievementBarCornerRadius, achievementBarWidth, achievementRingThickness = 4, achievementTextSize, achievementTrophySize, achievementSegmentGap = 2;
        public double AchievementBarCornerRadius { get => achievementBarCornerRadius; set => SetValue(ref achievementBarCornerRadius, Clamp(value, 0, 12)); }
        public double AchievementBarWidth { get => achievementBarWidth; set => SetValue(ref achievementBarWidth, Clamp(value, 0, 400)); }
        private double achievementGap, achievementBarGap;
        public double AchievementGap { get => achievementGap; set => SetValue(ref achievementGap, Clamp(value, 0, 200)); }
        public double AchievementBarGap { get => achievementBarGap; set => SetValue(ref achievementBarGap, Clamp(value, 0, 100)); }
        private bool achievementBarVertical;
        public bool AchievementBarVertical { get => achievementBarVertical; set => SetValue(ref achievementBarVertical, value); }
        public double AchievementRingThickness { get => achievementRingThickness; set => SetValue(ref achievementRingThickness, Clamp(value, 1, 16)); }
        public double AchievementTextSize { get => achievementTextSize; set => SetValue(ref achievementTextSize, Clamp(value, 0, 72)); }
        public double AchievementTrophySize { get => achievementTrophySize; set => SetValue(ref achievementTrophySize, Clamp(value, 0, 64)); }
        public double AchievementSegmentGap { get => achievementSegmentGap; set => SetValue(ref achievementSegmentGap, Clamp(value, 0, 12)); }
        private bool achievementRingPercent = true, achievementCustomTextColor, achievementTextBold, showAchievementTrophy = true, achievementTrophyOnlyComplete,
            achievementHideWhenNone, achievementHideWhenComplete, achievementHideText, achievementPercentInBar, achievementTrackBorder;
        public bool AchievementRingPercent { get => achievementRingPercent; set => SetValue(ref achievementRingPercent, value); }
        public bool AchievementCustomTextColor { get => achievementCustomTextColor; set => SetValue(ref achievementCustomTextColor, value); }
        public string AchievementTextColor { get => achievementTextColor; set => SetValue(ref achievementTextColor, ValidColor(value, "#FFFFFF")); }
        public bool AchievementTextBold { get => achievementTextBold; set => SetValue(ref achievementTextBold, value); }
        public bool ShowAchievementTrophy { get => showAchievementTrophy; set => SetValue(ref showAchievementTrophy, value); }
        public bool AchievementTrophyOnlyComplete { get => achievementTrophyOnlyComplete; set => SetValue(ref achievementTrophyOnlyComplete, value); }
        public bool AchievementHideWhenNone { get => achievementHideWhenNone; set => SetValue(ref achievementHideWhenNone, value); }
        public bool AchievementHideWhenComplete { get => achievementHideWhenComplete; set => SetValue(ref achievementHideWhenComplete, value); }
        public bool AchievementHideText { get => achievementHideText; set => SetValue(ref achievementHideText, value); }
        private int achievementSegments = 10, achievementAnimationMs = 700;
        public int AchievementSegments { get => achievementSegments; set => SetValue(ref achievementSegments, Math.Max(2, Math.Min(40, value))); }
        public string AchievementGradientColor { get => achievementGradientColor; set => SetValue(ref achievementGradientColor, ValidColor(value, "#B388FF")); }
        public int AchievementAnimationMs { get => achievementAnimationMs; set => SetValue(ref achievementAnimationMs, Math.Max(100, Math.Min(5000, value))); }
        public bool AchievementPercentInBar { get => achievementPercentInBar; set => SetValue(ref achievementPercentInBar, value); }
        public bool AchievementTrackBorder { get => achievementTrackBorder; set => SetValue(ref achievementTrackBorder, value); }
        bool IProgressLook.ProgressFollowsWindowsAnimations => !PlayAnimationsAnyway;

        // ---- Description ----
        private FeaturedDescriptionSource descriptionSource = FeaturedDescriptionSource.Description;
        public FeaturedDescriptionSource DescriptionSource { get => descriptionSource; set => SetValue(ref descriptionSource, value); }

        // ---- Links ----
        private FeaturedLinkStyle linkStyle = FeaturedLinkStyle.Buttons;
        public FeaturedLinkStyle LinkStyle { get => linkStyle; set => SetValue(ref linkStyle, value); }
        private bool showLinkIcons;
        public bool ShowLinkIcons { get => showLinkIcons; set => SetValue(ref showLinkIcons, value); }
        private int maxLinks;
        public int MaxLinks { get => maxLinks; set => SetValue(ref maxLinks, ClampInt(value, 0, 50)); }
        private string linkFilter = string.Empty;
        // Comma-separated link names to show (empty = all), in this order.
        public string LinkFilter { get => linkFilter; set => SetValue(ref linkFilter, value ?? string.Empty); }

        // ---- Actions ----
        private bool showFavoriteButton, showFolderButton, showManualButton, showFirstLinkButton;
        public bool ShowFavoriteButton { get => showFavoriteButton; set => SetValue(ref showFavoriteButton, value); }
        public bool ShowFolderButton { get => showFolderButton; set => SetValue(ref showFolderButton, value); }
        public bool ShowManualButton { get => showManualButton; set => SetValue(ref showManualButton, value); }
        public bool ShowFirstLinkButton { get => showFirstLinkButton; set => SetValue(ref showFirstLinkButton, value); }
        private bool showAnotherGameButton = true;
        // Random sources and sorted sources with more than one candidate.
        public bool ShowAnotherGameButton { get => showAnotherGameButton; set => SetValue(ref showAnotherGameButton, value); }
        private FeaturedButtonStyle buttonStyle = FeaturedButtonStyle.Theme;
        public FeaturedButtonStyle ButtonStyle { get => buttonStyle; set => SetValue(ref buttonStyle, value); }
        private bool buttonsVertical;
        public bool ButtonsVertical { get => buttonsVertical; set => SetValue(ref buttonsVertical, value); }
        private HorizontalAlignment buttonAlignment = HorizontalAlignment.Left;
        public HorizontalAlignment ButtonAlignment { get => buttonAlignment; set => SetValue(ref buttonAlignment, value); }
        private double buttonSpacing = 8;
        public double ButtonSpacing { get => buttonSpacing; set => SetValue(ref buttonSpacing, Clamp(value, 0, 40)); }
        private double buttonFontSize;
        // 0 = the earlier size (theme size, or the text size on Game: widgets).
        public double ButtonFontSize { get => buttonFontSize; set => SetValue(ref buttonFontSize, value <= 0 || double.IsNaN(value) ? 0 : Clamp(value, 8, 40)); }
        private double buttonPaddingScale = 1;
        public double ButtonPaddingScale { get => buttonPaddingScale; set => SetValue(ref buttonPaddingScale, Clamp(value, 0.5, 3)); }
        private string buttonColor = "#3A7BD5";
        public string ButtonColor { get => buttonColor; set => SetValue(ref buttonColor, ValidColor(value, "#3A7BD5")); }
        private string buttonTextColor = "#FFFFFF";
        public string ButtonTextColor { get => buttonTextColor; set => SetValue(ref buttonTextColor, ValidColor(value, "#FFFFFF")); }
        private double buttonCornerRadius = 14;
        public double ButtonCornerRadius { get => buttonCornerRadius; set => SetValue(ref buttonCornerRadius, Clamp(value, 0, 30)); }
        private bool showButtonIcons;
        public bool ShowButtonIcons { get => showButtonIcons; set => SetValue(ref showButtonIcons, value); }
        private string playLabel = "Play", installLabel = "Install", libraryLabel = "Open in library";
        public string PlayLabel { get => playLabel; set => SetValue(ref playLabel, string.IsNullOrWhiteSpace(value) ? "Play" : value); }
        public string InstallLabel { get => installLabel; set => SetValue(ref installLabel, string.IsNullOrWhiteSpace(value) ? "Install" : value); }
        public string LibraryLabel { get => libraryLabel; set => SetValue(ref libraryLabel, string.IsNullOrWhiteSpace(value) ? "Open in library" : value); }

        // ---- Artwork ----
        private FeaturedArtworkType? savedArtworkType;
        // Saved as a normal public property: Playnite's settings serializer skips private members, so the earlier private
        // "SavedArtworkType" was never written and the choice fell back to background/cover after every restart or update.
        // Older settings without ArtworkType still get their cover/background choice from UseCoverArtwork.
        public FeaturedArtworkType ArtworkType
        {
            get => savedArtworkType ?? (UseCoverArtwork ? FeaturedArtworkType.Cover : FeaturedArtworkType.Background);
            set { savedArtworkType = value; UseCoverArtwork = value == FeaturedArtworkType.Cover; NotifyPropertyChanged(nameof(ArtworkType), null, value); }
        }
        private HorizontalAlignment artworkHorizontalAlignment = HorizontalAlignment.Stretch;
        public HorizontalAlignment ArtworkHorizontalAlignment { get => artworkHorizontalAlignment; set => SetValue(ref artworkHorizontalAlignment, value); }
        private VerticalAlignment artworkVerticalAlignment = VerticalAlignment.Stretch;
        public VerticalAlignment ArtworkVerticalAlignment { get => artworkVerticalAlignment; set => SetValue(ref artworkVerticalAlignment, value); }
        private double artworkZoom = 1;
        public double ArtworkZoom { get => artworkZoom; set => SetValue(ref artworkZoom, Clamp(value, 1, 3)); }
        private double artworkBlur;
        public double ArtworkBlur { get => artworkBlur; set => SetValue(ref artworkBlur, Clamp(value, 0, 60)); }
        private bool artworkGrayscale;
        public bool ArtworkGrayscale { get => artworkGrayscale; set => SetValue(ref artworkGrayscale, value); }
        private double artworkCornerRadius;
        public double ArtworkCornerRadius { get => artworkCornerRadius; set => SetValue(ref artworkCornerRadius, Clamp(value, 0, 80)); }
        private bool artworkFlip;
        public bool ArtworkFlip { get => artworkFlip; set => SetValue(ref artworkFlip, value); }
        private FeaturedOverlayStyle overlayStyle = FeaturedOverlayStyle.Solid;
        public FeaturedOverlayStyle OverlayStyle { get => overlayStyle; set => SetValue(ref overlayStyle, value); }
        private FeaturedArtworkMotion artworkMotion = FeaturedArtworkMotion.None;
        public FeaturedArtworkMotion ArtworkMotion { get => artworkMotion; set => SetValue(ref artworkMotion, value); }
        private double artworkMotionSeconds = 30;
        public double ArtworkMotionSeconds { get => artworkMotionSeconds; set => SetValue(ref artworkMotionSeconds, Clamp(value, 4, 300)); }
        private double artworkMotionAmount = 0.12;
        public double ArtworkMotionAmount { get => artworkMotionAmount; set => SetValue(ref artworkMotionAmount, Clamp(value, 0.02, 0.5)); }
        private bool playAnimationsAnyway;
        // Motion, transitions and slideshow fades follow the Windows animation preference unless this is on.
        public bool PlayAnimationsAnyway { get => playAnimationsAnyway; set => SetValue(ref playAnimationsAnyway, value); }
        private bool trailerMuted = true, trailerLoop = true;
        public bool TrailerMuted { get => trailerMuted; set => SetValue(ref trailerMuted, value); }
        public bool TrailerLoop { get => trailerLoop; set => SetValue(ref trailerLoop, value); }
        private double trailerVolume = 0.5;
        public double TrailerVolume { get => trailerVolume; set => SetValue(ref trailerVolume, Clamp(value, 0, 1)); }
        private double trailerDelaySeconds;
        // The still artwork shows first; the trailer starts after the game stays for this long.
        public double TrailerDelaySeconds { get => trailerDelaySeconds; set => SetValue(ref trailerDelaySeconds, Clamp(value, 0, 60)); }
        private bool preferMicroTrailer;
        public bool PreferMicroTrailer { get => preferMicroTrailer; set => SetValue(ref preferMicroTrailer, value); }
        private bool trailerFromSteam = true;
        // Steam games without a downloaded trailer: ask Steam's store API for the game's trailers and stream one.
        public bool TrailerFromSteam { get => trailerFromSteam; set => SetValue(ref trailerFromSteam, value); }
        private bool trailerDownloadFromSteam;
        // Newer Steam trailers cannot be streamed: allow downloading their video once into StartPage's cache (off by default).
        public bool TrailerDownloadFromSteam { get => trailerDownloadFromSteam; set => SetValue(ref trailerDownloadFromSteam, value); }
        private bool trailerSteamHighQuality;
        // Steam trailers in the best quality (movie_max, several times larger) instead of 480p.
        public bool TrailerSteamHighQuality { get => trailerSteamHighQuality; set => SetValue(ref trailerSteamHighQuality, value); }
        private bool trailerShowArtworkBehind;
        // Keep the still artwork visible behind a playing trailer (off: the artwork hides once the trailer shows).
        public bool TrailerShowArtworkBehind { get => trailerShowArtworkBehind; set => SetValue(ref trailerShowArtworkBehind, value); }
        private bool trailerEndShowArtwork;
        // A trailer that does not repeat: go back to the artwork when it ends (off: keep its last frame, the earlier behaviour).
        public bool TrailerEndShowArtwork { get => trailerEndShowArtwork; set => SetValue(ref trailerEndShowArtwork, value); }
        // Step 25.6: video controls over the trailer that appear when the mouse moves over it and hide after a few seconds.
        private bool trailerShowControls, trailerControlsAtTop;
        public bool TrailerShowControls { get => trailerShowControls; set => SetValue(ref trailerShowControls, value); }
        public bool TrailerControlsAtTop { get => trailerControlsAtTop; set => SetValue(ref trailerControlsAtTop, value); }
        private bool trailerControlsVolume = true;
        public bool TrailerControlsVolume { get => trailerControlsVolume; set => SetValue(ref trailerControlsVolume, value); }
        private double trailerControlsHideSeconds = 2.5;
        public double TrailerControlsHideSeconds { get => trailerControlsHideSeconds; set => SetValue(ref trailerControlsHideSeconds, Clamp(value, 0.5, 15)); }
        private double trailerControlsScale = 1;
        public double TrailerControlsScale { get => trailerControlsScale; set => SetValue(ref trailerControlsScale, Clamp(value, 0.75, 2)); }
        private double slideshowSeconds = 6;
        public double SlideshowSeconds { get => slideshowSeconds; set => SetValue(ref slideshowSeconds, Clamp(value, 2, 120)); }
        private bool slideshowIncludeCover = true;
        public bool SlideshowIncludeCover { get => slideshowIncludeCover; set => SetValue(ref slideshowIncludeCover, value); }
        private FeaturedGameTransition gameTransition = FeaturedGameTransition.None;
        public FeaturedGameTransition GameTransition { get => gameTransition; set => SetValue(ref gameTransition, value); }
        private int transitionMilliseconds = 300;
        public int TransitionMilliseconds { get => transitionMilliseconds; set => SetValue(ref transitionMilliseconds, ClampInt(value, 50, 3000)); }
        private GameClickAction artworkClickAction = GameClickAction.Nothing, artworkDoubleClickAction = GameClickAction.Nothing;
        public GameClickAction ArtworkClickAction { get => artworkClickAction; set => SetValue(ref artworkClickAction, value); }
        public GameClickAction ArtworkDoubleClickAction { get => artworkDoubleClickAction; set => SetValue(ref artworkDoubleClickAction, value); }

        // ---- Similar games ----
        private bool showSimilarGames;
        public bool ShowSimilarGames { get => showSimilarGames; set => SetValue(ref showSimilarGames, value); }
        private int similarCount = 6;
        public int SimilarCount { get => similarCount; set => SetValue(ref similarCount, ClampInt(value, 1, 30)); }
        private bool similarByGenres = true, similarByTags = true, similarByDevelopers = true, similarBySeries = true,
            similarByPublishers, similarByCategories, similarByFeatures, similarByPlatforms, similarInstalledOnly, similarShowNames = true, similarRandomOrder;
        public bool SimilarByGenres { get => similarByGenres; set => SetValue(ref similarByGenres, value); }
        public bool SimilarByTags { get => similarByTags; set => SetValue(ref similarByTags, value); }
        public bool SimilarByDevelopers { get => similarByDevelopers; set => SetValue(ref similarByDevelopers, value); }
        public bool SimilarBySeries { get => similarBySeries; set => SetValue(ref similarBySeries, value); }
        public bool SimilarByPublishers { get => similarByPublishers; set => SetValue(ref similarByPublishers, value); }
        public bool SimilarByCategories { get => similarByCategories; set => SetValue(ref similarByCategories, value); }
        public bool SimilarByFeatures { get => similarByFeatures; set => SetValue(ref similarByFeatures, value); }
        public bool SimilarByPlatforms { get => similarByPlatforms; set => SetValue(ref similarByPlatforms, value); }
        public bool SimilarInstalledOnly { get => similarInstalledOnly; set => SetValue(ref similarInstalledOnly, value); }
        public bool SimilarShowNames { get => similarShowNames; set => SetValue(ref similarShowNames, value); }
        // Shuffle the best matches instead of always showing them best first.
        public bool SimilarRandomOrder { get => similarRandomOrder; set => SetValue(ref similarRandomOrder, value); }
        private double similarCoverWidth = 90;
        public double SimilarCoverWidth { get => similarCoverWidth; set => SetValue(ref similarCoverWidth, Clamp(value, 32, 300)); }
        private double similarCornerRadius = 6;
        public double SimilarCornerRadius { get => similarCornerRadius; set => SetValue(ref similarCornerRadius, Clamp(value, 0, 30)); }
        private SimilarGamesSource similarSource = SimilarGamesSource.Library;
        // Store suggestions need the shown game to come from Playnite's Steam or GOG library; owned suggestions become your games.
        public SimilarGamesSource SimilarSource { get => similarSource; set => SetValue(ref similarSource, value); }
        private int similarPerGroup;
        // With groups: the most games in each group (0 = no per-group limit; Number of games limits the whole list).
        public int SimilarPerGroup { get => similarPerGroup; set => SetValue(ref similarPerGroup, ClampInt(value, 0, 30)); }
        // True when each group gets its own limit instead of one limit for the whole list.
        [Newtonsoft.Json.JsonIgnore]
        public bool SimilarLimitPerGroup => SimilarGroupBy != SimilarGamesGrouping.None && SimilarPerGroup > 0;
        private SimilarGamesGrouping similarGroupBy = SimilarGamesGrouping.None;
        public SimilarGamesGrouping SimilarGroupBy { get => similarGroupBy; set => SetValue(ref similarGroupBy, value); }
        private bool similarHideOwnedStoreGames;
        // Store suggestions: leave out the ones already in the library (otherwise they show as your games).
        public bool SimilarHideOwnedStoreGames { get => similarHideOwnedStoreGames; set => SetValue(ref similarHideOwnedStoreGames, value); }
        private bool similarShowSourceNote = true;
        // A short line under store suggestions saying which store they came from (and that Steam's is read from its web page).
        public bool SimilarShowSourceNote { get => similarShowSourceNote; set => SetValue(ref similarShowSourceNote, value); }
        private GameListFilter similarFilter;
        // Include/exclude lists like a shelf's Filters page; applied to library games (store games you own included).
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public GameListFilter SimilarFilter
        {
            get { if (similarFilter == null) { similarFilter = new GameListFilter(); similarFilter.PropertyChanged += SimilarFilterChanged; } return similarFilter; }
            set
            {
                if (similarFilter != null) similarFilter.PropertyChanged -= SimilarFilterChanged;
                similarFilter = value ?? new GameListFilter(); similarFilter.PropertyChanged += SimilarFilterChanged;
                NotifyPropertyChanged(nameof(SimilarFilter), null, similarFilter);
            }
        }
        private void SimilarFilterChanged(object sender, System.ComponentModel.PropertyChangedEventArgs args) => NotifyPropertyChanged(nameof(SimilarFilter), null, similarFilter);
        private SimilarGameClickAction similarClickAction = SimilarGameClickAction.ShowInGameWidgets;
        public SimilarGameClickAction SimilarClickAction { get => similarClickAction; set => SetValue(ref similarClickAction, value); }

        // ---- Synchronizing game widgets ----
        // The "Use on every game widget on this page" buttons copy these groups.
        public static readonly string[] SourceProperties = { nameof(Source), nameof(HoverDelayMilliseconds), nameof(KeepLastHoveredGame), nameof(PinnedGameId), nameof(PinnedGameName),
            nameof(InstalledOnly), nameof(IncludeHidden), nameof(FavoritesOnly), nameof(CandidateCount), nameof(RotateMinutes), nameof(TopRatedScore), nameof(EmptyBehavior), nameof(EmptyMessage) };
        public static readonly string[] TextLookProperties = { nameof(UseCustomTextColor), nameof(TitleColor), nameof(TextColor), nameof(TitleSize), nameof(TextSize),
            nameof(MatchMetadataTextSize), nameof(MetadataTextSize), nameof(MatchMetadataTextColor), nameof(UseCustomMetadataColor), nameof(MetadataTextColor),
            nameof(MatchMetadataIconSize), nameof(MetadataIconSize), nameof(ShowSectionHeadings), nameof(TitleBold), nameof(TitleItalic), nameof(TitleAlignment), nameof(TitleMaxLines),
            nameof(TextAlignment), nameof(TextShadow), nameof(TextShadowOpacity), nameof(TextShadowBlur), nameof(TextShadowColor),
            nameof(HeadingSize), nameof(HeadingBold), nameof(HeadingItalic), nameof(HeadingLine), nameof(HeadingUppercase), nameof(UseCustomHeadingColor), nameof(HeadingColor),
            nameof(FieldLayout), nameof(NameEachField), nameof(BoldFieldNames), nameof(FieldSeparator), nameof(ChipColor), nameof(ChipCornerRadius), nameof(NameLimit),
            nameof(DateFormat), nameof(PlaytimeFormat), nameof(ScoreFormat), nameof(ScoreBarColor), nameof(LinkStyle), nameof(ButtonStyle), nameof(ButtonFontSize),
            nameof(ButtonPaddingScale), nameof(ButtonColor), nameof(ButtonTextColor), nameof(ButtonCornerRadius), nameof(ShowButtonIcons), nameof(GameTransition), nameof(TransitionMilliseconds) };
        public void CopyTo(FeaturedGameSettings target, IEnumerable<string> names)
        {
            if (target == null || ReferenceEquals(target, this)) return;
            foreach (var name in names)
            {
                var property = typeof(FeaturedGameSettings).GetProperty(name);
                if (property != null && property.CanWrite) property.SetValue(target, property.GetValue(this));
            }
        }
        // The game widgets with this widget's source and hover delay stay synchronized; this applies those values to other widgets.
        public void CopySourceTo(FeaturedGameSettings target) => CopyTo(target, SourceProperties);
        public void CopyTextLookTo(FeaturedGameSettings target) => CopyTo(target, TextLookProperties);

        // Automatic sources that pick one game from a sorted list.
        [Newtonsoft.Json.JsonIgnore]
        public bool IsSortedSource => Source == FeaturedGameSource.LastPlayed || Source == FeaturedGameSource.LastAdded || Source == FeaturedGameSource.MostPlayed
            || Source == FeaturedGameSource.TopRated || Source == FeaturedGameSource.RecentlyUpdated;
        [Newtonsoft.Json.JsonIgnore]
        public bool IsRandomSource => Source == FeaturedGameSource.Random || Source == FeaturedGameSource.RandomFavorite || Source == FeaturedGameSource.RandomUnplayed;
    }
}
