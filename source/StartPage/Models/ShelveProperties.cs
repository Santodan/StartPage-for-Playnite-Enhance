using LandingPage.Converters;
using Playnite.SDK;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LandingPage.Models
{
    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum Order
    {
        [Description("LOCMenuSortAscending")]
        Ascending = 0,
        [Description("LOCMenuSortDescending")]
        Descending = 1
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum SortingField
    {
        [Description("LOCGameNameTitle")]
        Name,
        [Description("LOCGameSortingNameTitle")]
        SortingName,
        [Description("LOCGameLastActivityTitle")]
        LastActivity,
        [Description("LOCDateAddedLabel")]
        DateAdded,
        [Description("LOCTimePlayed")]
        Playtime,
        [Description("LOCGameReleaseDateTitle")]
        ReleaseDate,
        [Description("LOCCriticScore")]
        CriticScore,
        [Description("LOCUserScore")]
        UserScore,
        [Description("LOCCommunityScore")]
        CommunityScore,
        [Description("LOCCompletionStatus")]
        CompletionStatus,
        [Description("LOC_SPG_BackgroundImageSourceRandom")]
        Random,
        [Description("LOCCustomLabel")]
        Custom,
        // Step 25.2: appended so saved shelves keep their numeric values.
        [Description("Recently updated")]
        Modified,
        [Description("Play count")]
        PlayCount,
        [Description("Installation status")]
        InstallationStatus,
        [Description("Favorites")]
        Favorite,
        // Step 25.2 second pass (first name of each list), appended for the same reason.
        [Description("Developer")]
        Developer,
        [Description("Publisher")]
        Publisher,
        [Description("Series")]
        Series,
        [Description("Platform")]
        Platform,
        [Description("Source/library")]
        Source,
        [Description("Genre")]
        Genre
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum GroupingField
    {
        [Description("LOCMenuGroupDont")]
        None,
        [Description("LOCGameLastActivityTitle")]
        LastActivity,
        [Description("LOCDateAddedLabel")]
        DateAdded,
        [Description("LOCCriticScore")]
        CriticScore,
        [Description("LOCUserScore")]
        UserScore,
        [Description("LOCCommunityScore")]
        CommunityScore,
        [Description("LOCLibrary")]
        Library,
        [Description("LOCCompletionStatus")]
        CompletionStatus,
        [Description("Release year")]
        ReleaseYear,
        [Description("Installation status")]
        InstallationStatus,
        [Description("Favorites")]
        Favorite,
        // Step 25.2 second pass, appended (saved as numbers).
        [Description("Platform")]
        Platform,
        [Description("Genre")]
        Genre,
        [Description("Developer")]
        Developer,
        [Description("Publisher")]
        Publisher,
        [Description("Series")]
        Series,
        [Description("Release decade")]
        ReleaseDecade
    }

    // What a click or double-click on a game does (shelves and Most Played).
    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum GameClickAction
    {
        [Description("Select it in the library")] OpenInLibrary,
        [Description("Play (or install)")] Play,
        [Description("Nothing")] Nothing,
        // Step 25.13 (launcher dashboards): the game becomes the dashboard's selected game, so game widgets that follow the
        // selection show it (like a launcher's game page), without leaving StartPage. Appended: saved as a number.
        [Description("Show it on the dashboard")] ShowOnDashboard
    }

    // What a shelf shows when no game matches it.
    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum EmptyShelfBehavior
    {
        [Description("Show an empty cover")] Placeholder,
        [Description("Show a message")] Message,
        [Description("Hide the shelf (shown in Edit Mode)")] Hide
    }

    // Ready-made shelves offered by "Add shelf" (step 25.2).
    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum ShelfPreset
    {
        [Description("Recently played")] RecentlyPlayed,
        [Description("Recently added")] RecentlyAdded,
        [Description("Never played")] NeverPlayed,
        [Description("Not played in a while")] NotPlayedInAWhile,
        [Description("Favorites")] Favorites,
        [Description("Installed games")] Installed,
        [Description("Most played (playtime)")] MostPlayed,
        [Description("Top rated (user score)")] TopRated,
        [Description("Random picks")] RandomPicks,
        [Description("Recently updated")] RecentlyUpdated,
        [Description("All games (A to Z)")] AllGames,
        [Description("Continue playing (banner stack)")] ContinuePlaying
    }

    // BelowWithTitle (appended): the info and the game title below the artwork, nothing drawn over the cover.
    public enum ShelfMetadataPosition { BelowArtwork, OverArtwork, BelowWithTitle }

    public enum ShelfTitleDisplay { Default, Show, Hide }

    // New values are appended (saved as numbers).
    public enum ShelfHoverEffect { Classic, None, Dock, Zoom, Lift, Tilt, Bounce, Pop, Wave, Spotlight, Press, Lean, Perspective, Spread, Pulse, Float, Wiggle, Custom }
    public enum ShelfHoverLoop { None, Pulse, Float, Wiggle, Sway, Spin }
    public enum ShelfHoverEnter { Smooth, Overshoot, Bounce }
    public enum ShelfHoverDirection { Up, Down, Center }
    public enum ShelfHoverEasing { Smooth, Linear, Spring, EaseInOut, Snappy, Bounce, Elastic }
    public enum ShelfHoverFalloff { Smooth, Linear, Sharp }
    // Step 25.11: which shelves "Use this look/hover on" copies to.
    public enum ShelfCopyScope { ThisWidget, ThisPage, AllPages, MostPlayed }

    public enum ShelfDisplayStyle { CoverRow, CoverGrid, CompactList, WideCards, CardStack }
    // Step 25.19: where the banners behind the front one of the banner stack peek out.
    public enum ShelfStackSide { Right, Left, Above, Below }

    public enum ShelfScoreField { User, Critic, Community }

    // How a shelf shows achievement progress (step 25.2 follow-up). TextAndBar is the earlier look.
    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum ShelfAchievementStyle
    {
        [Description("Text and bar")] TextAndBar,
        [Description("Text only")] TextOnly,
        [Description("Bar only")] BarOnly,
        [Description("Ring")] Ring,
        [Description("Ring and text")] RingAndText,
        // Appended (saved as numbers). These show the text too unless "Hide the text" is on.
        [Description("Segmented bar")] Segments,
        [Description("Dots")] Dots,
        [Description("Thin line with a marker")] Line,
        [Description("One block per achievement")] PerAchievement,
        [Description("Half-circle gauge")] Gauge,
        [Description("Stars (five)")] Stars,
        // Step 25.4: ring and bar together (the achievement widgets' "Both").
        [Description("Ring and bar")] RingAndBar,
        // Step 25.5: the graphic and the bar type are separate choices (AchievementBarType); Segments, Dots, Line and PerAchievement
        // above are older combined values, converted to "Text and bar" + their bar type when set.
        [Description("Gauge and bar")] GaugeAndBar,
        [Description("Stars and bar")] StarsAndBar
    }

    // Step 25.5: the kind of bar drawn by every graphic that has one (bar, ring and bar, gauge and bar, stars and bar).
    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum ProgressBarType
    {
        [Description("Solid bar")] Solid,
        [Description("Segmented bar")] Segments,
        [Description("Dots")] Dots,
        [Description("Thin line with a marker")] Line,
        [Description("One block per achievement")] Blocks,
        // Five stars as the bar (with a ring or gauge: Ring and bar + Stars). Sized by the bar height.
        [Description("Stars (five)")] Stars
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum ShelfAchievementFill
    {
        [Description("Solid")] Solid,
        [Description("Gradient (two colors)")] Gradient,
        [Description("Stripes")] Stripes,
        [Description("Glossy")] Glossy,
        [Description("Glow")] Glow
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum ShelfAchievementAnimation
    {
        [Description("None")] None,
        [Description("Fill in when shown")] GrowIn,
        [Description("Fade in when shown")] FadeIn,
        [Description("Pulse when complete (keeps redrawing)")] PulseComplete,
        [Description("Shimmer (keeps redrawing)")] Shimmer
    }

    // Info card layout and formats (step 25.2 follow-up). The first value of each is the earlier behaviour.
    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum ShelfInfoLayout
    {
        [Description("One per line")] Lines,
        [Description("In a row, separated")] Row,
        [Description("Chips (small pills)")] Chips
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum ShelfInfoDateFormat
    {
        [Description("Short date (12/31/2025)")] Short,
        [Description("Long date (Wednesday, December 31, 2025)")] Long,
        [Description("Month and year (December 2025)")] MonthYear,
        [Description("Relative (3 days ago)")] Relative
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum ShelfPlaytimeFormat
    {
        [Description("Hours (12.5 h)")] DecimalHours,
        [Description("Hours and minutes (12 h 30 min)")] HoursMinutes,
        [Description("Minutes (750 min)")] Minutes,
        [Description("Automatic (45 min, 12.5 h)")] Automatic
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum ShelfInstallationDisplay
    {
        [Description("Installed and not installed")] Both,
        [Description("Only when installed")] OnlyInstalled,
        [Description("Only when not installed")] OnlyNotInstalled
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum ShelfAchievementBarPosition
    {
        [Description("Below the text")] BelowText,
        [Description("Above the text")] AboveText,
        [Description("Beside the text")] BesideText,
        // Step 25.5: on the left or right side of an achievement card, vertical along its full height (other places draw it below the text).
        [Description("Left side (vertical)")] LeftSide,
        [Description("Right side (vertical)")] RightSide
    }

    public partial class ShelveProperties : ObservableObject, IProgressLook
    {
        private ShelfHoverEffect hoverEffect = ShelfHoverEffect.Classic;
        public ShelfHoverEffect HoverEffect { get => hoverEffect; set => SetValue(ref hoverEffect, value); }
        private ShelfHoverDirection hoverDirection = ShelfHoverDirection.Up;
        public ShelfHoverDirection HoverDirection { get => hoverDirection; set => SetValue(ref hoverDirection, value); }
        private ShelfHoverEasing hoverEasing = ShelfHoverEasing.Smooth;
        public ShelfHoverEasing HoverEasing { get => hoverEasing; set => SetValue(ref hoverEasing, value); }
        private double hoverScale = 1.25;
        public double HoverScale { get => hoverScale; set => SetValue(ref hoverScale, ClampHover(value, 1, 1.5)); }
        private double hoverRadius = 2;
        public double HoverRadius { get => hoverRadius; set => SetValue(ref hoverRadius, ClampHover(value, 0.5, 4)); }
        private double hoverLift = 12;
        public double HoverLift { get => hoverLift; set => SetValue(ref hoverLift, ClampHover(value, 0, 40)); }
        private double hoverTilt = 6;
        public double HoverTilt { get => hoverTilt; set => SetValue(ref hoverTilt, ClampHover(value, 0, 15)); }
        private int hoverDuration = 160;
        public int HoverDuration { get => hoverDuration; set => SetValue(ref hoverDuration, Math.Max(50, Math.Min(400, value))); }
        private bool hoverDimOthers = false;
        public bool HoverDimOthers { get => hoverDimOthers; set => SetValue(ref hoverDimOthers, value); }
        private double hoverOtherOpacity = 0.65;
        public double HoverOtherOpacity { get => hoverOtherOpacity; set => SetValue(ref hoverOtherOpacity, ClampHover(value, 0.2, 1)); }
        private bool hoverGlow = false;
        public bool HoverGlow { get => hoverGlow; set => SetValue(ref hoverGlow, value); }
        private string hoverGlowColor = "#62B6FF";
        public string HoverGlowColor { get => hoverGlowColor; set { System.Windows.Media.ColorConverter.ConvertFromString(value ?? string.Empty); SetValue(ref hoverGlowColor, value); } }
        private double hoverGlowRadius = 16;
        public double HoverGlowRadius { get => hoverGlowRadius; set => SetValue(ref hoverGlowRadius, ClampHover(value, 0, 24)); }
        private bool hoverShowDetails = true;
        public bool HoverShowDetails { get => hoverShowDetails; set => SetValue(ref hoverShowDetails, value); }
        // Step 25.12: this shelf's own game details popup settings (null = the widget's). Not a Hover* name on purpose:
        // CopyHover copies Hover* values by reference, and shelves must not share one popup object.
        private global::LandingPage.Settings.ShelfPopupSettings popupOverride;
        public global::LandingPage.Settings.ShelfPopupSettings PopupOverride { get => popupOverride; set => SetValue(ref popupOverride, value); }
        private bool hoverReserveSpace = true;
        public bool HoverReserveSpace { get => hoverReserveSpace; set => SetValue(ref hoverReserveSpace, value); }
        private bool hoverRespectWindowsAnimations = true;
        public bool HoverRespectWindowsAnimations { get => hoverRespectWindowsAnimations; set => SetValue(ref hoverRespectWindowsAnimations, value); }
        // Step 25.2 hover options. Defaults keep saved shelves animating exactly as before.
        private int hoverDelay = 0;
        public int HoverDelay { get => hoverDelay; set => SetValue(ref hoverDelay, Math.Max(0, Math.Min(1000, value))); }
        private int hoverExitDuration = 0;
        public int HoverExitDuration { get => hoverExitDuration; set => SetValue(ref hoverExitDuration, Math.Max(0, Math.Min(1000, value))); }
        private ShelfHoverFalloff hoverFalloff = ShelfHoverFalloff.Smooth;
        public ShelfHoverFalloff HoverFalloff { get => hoverFalloff; set => SetValue(ref hoverFalloff, value); }
        private double hoverRotate = 0;
        public double HoverRotate { get => hoverRotate; set => SetValue(ref hoverRotate, ClampHover(value, -20, 20)); }
        private double hoverSpread = 16;
        public double HoverSpread { get => hoverSpread; set => SetValue(ref hoverSpread, ClampHover(value, 0, 80)); }
        private int hoverLoopDuration = 900;
        public int HoverLoopDuration { get => hoverLoopDuration; set => SetValue(ref hoverLoopDuration, Math.Max(200, Math.Min(4000, value))); }
        private bool hoverShrinkOthers = false;
        public bool HoverShrinkOthers { get => hoverShrinkOthers; set => SetValue(ref hoverShrinkOthers, value); }
        private double hoverOtherScale = 0.92;
        public double HoverOtherScale { get => hoverOtherScale; set => SetValue(ref hoverOtherScale, ClampHover(value, 0.6, 1)); }
        private bool hoverBlurOthers = false;
        public bool HoverBlurOthers { get => hoverBlurOthers; set => SetValue(ref hoverBlurOthers, value); }
        private double hoverBlurRadius = 4;
        public double HoverBlurRadius { get => hoverBlurRadius; set => SetValue(ref hoverBlurRadius, ClampHover(value, 0, 20)); }
        private double hoverGlowOpacity = 0.8;
        public double HoverGlowOpacity { get => hoverGlowOpacity; set => SetValue(ref hoverGlowOpacity, ClampHover(value, 0, 1)); }
        private double hoverShadowDepth = 0;
        public double HoverShadowDepth { get => hoverShadowDepth; set => SetValue(ref hoverShadowDepth, ClampHover(value, 0, 30)); }
        private double hoverShadowDirection = 270;
        public double HoverShadowDirection { get => hoverShadowDirection; set => SetValue(ref hoverShadowDirection, ClampHover(value, 0, 360)); }

        // Step 25.2 Custom effect: the hovered game's size, movement, rotation and slant, how it follows the pointer,
        // whether nearby games join in, how it starts and an optional repeating motion.
        private double hoverCustomScale = 1.15;
        public double HoverCustomScale { get => hoverCustomScale; set => SetValue(ref hoverCustomScale, ClampHover(value, 0.5, 2)); }
        private double hoverCustomMoveY = 8;
        public double HoverCustomMoveY { get => hoverCustomMoveY; set => SetValue(ref hoverCustomMoveY, ClampHover(value, -80, 80)); }
        private double hoverCustomMoveX = 0;
        public double HoverCustomMoveX { get => hoverCustomMoveX; set => SetValue(ref hoverCustomMoveX, ClampHover(value, -80, 80)); }
        private double hoverCustomRotate = 0;
        public double HoverCustomRotate { get => hoverCustomRotate; set => SetValue(ref hoverCustomRotate, ClampHover(value, -45, 45)); }
        private double hoverCustomSkew = 0;
        public double HoverCustomSkew { get => hoverCustomSkew; set => SetValue(ref hoverCustomSkew, ClampHover(value, -30, 30)); }
        private double hoverCustomPointerTilt = 0;
        public double HoverCustomPointerTilt { get => hoverCustomPointerTilt; set => SetValue(ref hoverCustomPointerTilt, ClampHover(value, 0, 30)); }
        private double hoverCustomPointerSkew = 0;
        public double HoverCustomPointerSkew { get => hoverCustomPointerSkew; set => SetValue(ref hoverCustomPointerSkew, ClampHover(value, 0, 30)); }
        private double hoverCustomPointerShift = 0;
        public double HoverCustomPointerShift { get => hoverCustomPointerShift; set => SetValue(ref hoverCustomPointerShift, ClampHover(value, 0, 40)); }
        private double hoverCustomOpacity = 1;
        public double HoverCustomOpacity { get => hoverCustomOpacity; set => SetValue(ref hoverCustomOpacity, ClampHover(value, 0.2, 1)); }
        private bool hoverCustomNeighbors = false;
        public bool HoverCustomNeighbors { get => hoverCustomNeighbors; set => SetValue(ref hoverCustomNeighbors, value); }
        private double hoverCustomNeighborStrength = 0.5;
        public double HoverCustomNeighborStrength { get => hoverCustomNeighborStrength; set => SetValue(ref hoverCustomNeighborStrength, ClampHover(value, 0, 1)); }
        private double hoverCustomPush = 0;
        public double HoverCustomPush { get => hoverCustomPush; set => SetValue(ref hoverCustomPush, ClampHover(value, 0, 80)); }
        private ShelfHoverEnter hoverCustomEnter = ShelfHoverEnter.Smooth;
        public ShelfHoverEnter HoverCustomEnter { get => hoverCustomEnter; set => SetValue(ref hoverCustomEnter, value); }
        private ShelfHoverLoop hoverCustomLoop = ShelfHoverLoop.None;
        public ShelfHoverLoop HoverCustomLoop { get => hoverCustomLoop; set => SetValue(ref hoverCustomLoop, value); }
        private double hoverCustomLoopAmount = 6;
        public double HoverCustomLoopAmount { get => hoverCustomLoopAmount; set => SetValue(ref hoverCustomLoopAmount, ClampHover(value, 0, 40)); }

        public static void CopyHover(ShelveProperties source, ShelveProperties target)
        {
            if (source == null || target == null || ReferenceEquals(source, target)) return;
            foreach (var property in typeof(ShelveProperties).GetProperties())
                if (property.Name.StartsWith("Hover", StringComparison.Ordinal) && property.CanRead && property.CanWrite && property.GetIndexParameters().Length == 0)
                    property.SetValue(target, property.GetValue(source));
        }

        // Copies a built-in effect into the Custom fields and switches to Custom, as a starting point.
        public void CustomizeHoverEffect()
        {
            var effect = HoverEffect;
            if (effect == ShelfHoverEffect.Custom) return;
            var grow = effect == ShelfHoverEffect.Classic ? 1.05 : effect == ShelfHoverEffect.None || effect == ShelfHoverEffect.Wave ? 1
                : effect == ShelfHoverEffect.Press ? 1 - Math.Max(0.03, (HoverScale - 1) * 0.5) : HoverScale;
            var rise = effect == ShelfHoverEffect.Dock || effect == ShelfHoverEffect.Lift || effect == ShelfHoverEffect.Bounce
                || effect == ShelfHoverEffect.Wave || effect == ShelfHoverEffect.Float ? HoverLift : 0;
            HoverCustomScale = grow; HoverCustomMoveY = HoverDirection == ShelfHoverDirection.Down ? -rise : rise; HoverCustomMoveX = 0;
            HoverCustomRotate = effect == ShelfHoverEffect.Lean ? HoverTilt : 0; HoverCustomSkew = 0;
            HoverCustomPointerTilt = effect == ShelfHoverEffect.Tilt ? HoverTilt : 0;
            HoverCustomPointerSkew = effect == ShelfHoverEffect.Perspective ? HoverTilt : 0; HoverCustomPointerShift = 0; HoverCustomOpacity = 1;
            HoverCustomNeighbors = effect == ShelfHoverEffect.Dock || effect == ShelfHoverEffect.Wave; HoverCustomNeighborStrength = 1;
            HoverCustomPush = effect == ShelfHoverEffect.Spread ? HoverSpread : 0;
            HoverCustomEnter = effect == ShelfHoverEffect.Bounce ? ShelfHoverEnter.Bounce : effect == ShelfHoverEffect.Pop ? ShelfHoverEnter.Overshoot : ShelfHoverEnter.Smooth;
            HoverCustomLoop = effect == ShelfHoverEffect.Pulse ? ShelfHoverLoop.Pulse : effect == ShelfHoverEffect.Float ? ShelfHoverLoop.Float
                : effect == ShelfHoverEffect.Wiggle ? ShelfHoverLoop.Wiggle : ShelfHoverLoop.None;
            HoverCustomLoopAmount = effect == ShelfHoverEffect.Pulse ? Math.Max(3, (HoverScale - 1) * 40) : effect == ShelfHoverEffect.Wiggle ? Math.Max(2, HoverTilt) : 6;
            if (effect == ShelfHoverEffect.Spotlight) { HoverShrinkOthers = true; HoverDimOthers = true; }
            if (effect == ShelfHoverEffect.Classic) HoverDuration = 100;
            HoverEffect = ShelfHoverEffect.Custom;
        }

        private static double ClampHover(double value, double min, double max) => double.IsNaN(value) || double.IsInfinity(value) ? min : Math.Max(min, Math.Min(max, value));
        public void ResetHoverAppearance()
        {
            HoverEffect = ShelfHoverEffect.Classic; HoverDirection = ShelfHoverDirection.Up; HoverEasing = ShelfHoverEasing.Smooth; HoverScale = 1.25;
            HoverRadius = 2; HoverLift = 12; HoverTilt = 6; HoverDuration = 160; HoverDimOthers = false;
            HoverOtherOpacity = 0.65; HoverGlow = false; HoverGlowColor = "#62B6FF"; HoverGlowRadius = 16;
            HoverReserveSpace = true; HoverRespectWindowsAnimations = true;
            HoverDelay = 0; HoverExitDuration = 0; HoverFalloff = ShelfHoverFalloff.Smooth; HoverRotate = 0; HoverSpread = 16; HoverLoopDuration = 900;
            HoverShrinkOthers = false; HoverOtherScale = 0.92; HoverBlurOthers = false; HoverBlurRadius = 4;
            HoverGlowOpacity = 0.8; HoverShadowDepth = 0; HoverShadowDirection = 270;
            HoverCustomScale = 1.15; HoverCustomMoveY = 8; HoverCustomMoveX = 0; HoverCustomRotate = 0; HoverCustomSkew = 0;
            HoverCustomPointerTilt = 0; HoverCustomPointerSkew = 0; HoverCustomPointerShift = 0; HoverCustomOpacity = 1;
            HoverCustomNeighbors = false; HoverCustomNeighborStrength = 0.5; HoverCustomPush = 0;
            HoverCustomEnter = ShelfHoverEnter.Smooth; HoverCustomLoop = ShelfHoverLoop.None; HoverCustomLoopAmount = 6;
        }

        // Step 26.3: only set on the copy a page layout shows; never saved.
        private double textScale = 1;
        [Newtonsoft.Json.JsonIgnore, Playnite.SDK.Data.DontSerialize]
        public double TextScale { get => textScale; set => SetValue(ref textScale, value); }
        private ShelfDisplayStyle displayStyle;
        public ShelfDisplayStyle DisplayStyle { get => displayStyle; set => SetValue(ref displayStyle, value); }
        private double cardWidth = 160;
        public double CardWidth { get => cardWidth; set => SetValue(ref cardWidth,
            double.IsNaN(value) || double.IsInfinity(value) ? 160 : Math.Max(80, Math.Min(500, value))); }

        // Step 25.19 (owner request): the banner stack, one large banner with the next games behind it.
        private double stackWidth = 460;
        public double StackWidth { get => stackWidth; set => SetValue(ref stackWidth, ClampLook(value, 460, 160, 1600)); }
        private double stackAspectRatio = 1.78;
        public double StackAspectRatio { get => stackAspectRatio; set => SetValue(ref stackAspectRatio, ClampLook(value, 1.78, 0.5, 4)); }
        private double stackCornerRadius = 12;
        public double StackCornerRadius { get => stackCornerRadius; set => SetValue(ref stackCornerRadius, ClampLook(value, 12, 0, 60)); }
        private int stackCards = 3;
        public int StackCards { get => stackCards; set => SetValue(ref stackCards, Math.Max(0, Math.Min(6, value))); }
        private ShelfStackSide stackSide = ShelfStackSide.Right;
        public ShelfStackSide StackSide { get => stackSide; set => SetValue(ref stackSide, value); }
        private double stackOffset = 14;
        public double StackOffset { get => stackOffset; set => SetValue(ref stackOffset, ClampLook(value, 14, 2, 120)); }
        private double stackShrink = 0.05;
        public double StackShrink { get => stackShrink; set => SetValue(ref stackShrink, ClampLook(value, 0.05, 0, 0.2)); }
        private double stackShade = 0.2;
        public double StackShade { get => stackShade; set => SetValue(ref stackShade, ClampLook(value, 0.2, 0, 0.5)); }
        private bool stackShowLogo = true;
        public bool StackShowLogo { get => stackShowLogo; set => SetValue(ref stackShowLogo, value); }
        private double stackLogoHeight = 70;
        public double StackLogoHeight { get => stackLogoHeight; set => SetValue(ref stackLogoHeight, ClampLook(value, 70, 20, 300)); }
        private bool stackShowArrows = true;
        public bool StackShowArrows { get => stackShowArrows; set => SetValue(ref stackShowArrows, value); }
        private bool stackWheel = true;
        public bool StackWheel { get => stackWheel; set => SetValue(ref stackWheel, value); }
        // 0 = only when asked.
        private double stackAutoSeconds;
        public double StackAutoSeconds { get => stackAutoSeconds; set { var seconds = ClampLook(value, 0, 0, 120); SetValue(ref stackAutoSeconds, seconds > 0 ? Math.Max(2, seconds) : 0); } }

        private ShelfMetadataPosition metadataPosition;
        public ShelfMetadataPosition MetadataPosition { get => metadataPosition; set => SetValue(ref metadataPosition, value); }
        private string metadataBackground = "#000000";
        public string MetadataBackground
        {
            get => metadataBackground;
            set
            {
                try { System.Windows.Media.ColorConverter.ConvertFromString(value ?? string.Empty); }
                catch (Exception) { throw new ArgumentException("Enter a valid color."); }
                SetValue(ref metadataBackground, value);
            }
        }
        private double metadataOpacity = 0.7;
        public double MetadataOpacity { get => metadataOpacity; set => SetValue(ref metadataOpacity,
            double.IsNaN(value) || double.IsInfinity(value) ? 0.7 : Math.Max(0, Math.Min(1, value))); }

        private bool customizeMetadataText = false;
        public bool CustomizeMetadataText { get => customizeMetadataText; set => SetValue(ref customizeMetadataText, value); }
        private string metadataTextColor = "#FFFFFF";
        public string MetadataTextColor { get => metadataTextColor; set
            {
                try { System.Windows.Media.ColorConverter.ConvertFromString(value ?? string.Empty); }
                catch (Exception) { throw new ArgumentException("Enter a valid color."); }
                SetValue(ref metadataTextColor, value);
            } }
        private string metadataTitleColor = "#FFFFFF";
        public string MetadataTitleColor { get => metadataTitleColor; set
            {
                try { System.Windows.Media.ColorConverter.ConvertFromString(value ?? string.Empty); }
                catch (Exception) { throw new ArgumentException("Enter a valid color."); }
                SetValue(ref metadataTitleColor, value);
            } }
        private double metadataTextSize = 12;
        public double MetadataTextSize { get => metadataTextSize; set => SetValue(ref metadataTextSize, double.IsNaN(value) || double.IsInfinity(value) ? 12 : Math.Max(8, Math.Min(72, value))); }
        private double metadataTitleSize = 14;
        public double MetadataTitleSize { get => metadataTitleSize; set => SetValue(ref metadataTitleSize, double.IsNaN(value) || double.IsInfinity(value) ? 14 : Math.Max(8, Math.Min(72, value))); }
        private bool metadataTitleBold = true;
        public bool MetadataTitleBold { get => metadataTitleBold; set => SetValue(ref metadataTitleBold, value); }
        private bool metadataTextBold = false;
        public bool MetadataTextBold { get => metadataTextBold; set => SetValue(ref metadataTextBold, value); }
        private bool metadataItalic = false;
        public bool MetadataItalic { get => metadataItalic; set => SetValue(ref metadataItalic, value); }
        private bool metadataWrap = false;
        public bool MetadataWrap { get => metadataWrap; set => SetValue(ref metadataWrap, value); }
        private System.Windows.TextAlignment metadataTextAlignment = System.Windows.TextAlignment.Left;
        public System.Windows.TextAlignment MetadataTextAlignment { get => metadataTextAlignment; set => SetValue(ref metadataTextAlignment, value); }
        private bool showMetadataBackground = true;
        public bool ShowMetadataBackground { get => showMetadataBackground; set => SetValue(ref showMetadataBackground, value); }
        private double metadataPadding = 6;
        public double MetadataPadding { get => metadataPadding; set => SetValue(ref metadataPadding, double.IsNaN(value) || double.IsInfinity(value) ? 6 : Math.Max(0, Math.Min(40, value))); }
        private double metadataCornerRadius = 0;
        public double MetadataCornerRadius { get => metadataCornerRadius; set => SetValue(ref metadataCornerRadius, double.IsNaN(value) || double.IsInfinity(value) ? 0 : Math.Max(0, Math.Min(40, value))); }

        private ShelfTitleDisplay titleDisplay;
        public ShelfTitleDisplay TitleDisplay { get => titleDisplay; set => SetValue(ref titleDisplay, value); }
        private bool showPlaytime;
        public bool ShowPlaytime { get => showPlaytime; set => SetValue(ref showPlaytime, value); }
        private bool showLastPlayed;
        public bool ShowLastPlayed { get => showLastPlayed; set => SetValue(ref showLastPlayed, value); }
        private bool showPlatform;
        public bool ShowPlatform { get => showPlatform; set => SetValue(ref showPlatform, value); }
        private bool showSource;
        public bool ShowSource { get => showSource; set => SetValue(ref showSource, value); }
        private bool showSourceIcon;
        public bool ShowSourceIcon { get => showSourceIcon; set => SetValue(ref showSourceIcon, value); }
        private bool showPlatformIcons;
        public bool ShowPlatformIcons { get => showPlatformIcons; set => SetValue(ref showPlatformIcons, value); }
        private bool showAchievementTrophy;
        public bool ShowAchievementTrophy { get => showAchievementTrophy; set => SetValue(ref showAchievementTrophy, value); }
        private double metadataIconSize = 16;
        public double MetadataIconSize { get => metadataIconSize; set => SetValue(ref metadataIconSize,
            double.IsNaN(value) || double.IsInfinity(value) ? 16 : Math.Max(8, Math.Min(48, value))); }
        private bool showFavoriteBadge;
        public bool ShowFavoriteBadge { get => showFavoriteBadge; set => SetValue(ref showFavoriteBadge, value); }
        private bool showInstallationStatus;
        public bool ShowInstallationStatus { get => showInstallationStatus; set => SetValue(ref showInstallationStatus, value); }
        private bool showAchievementProgress;
        public bool ShowAchievementProgress { get => showAchievementProgress; set => SetValue(ref showAchievementProgress, value); }

        // Step 25.2: secondary sort, per-shelf cover width and shelf name visibility.
        private bool useSecondarySort = false;
        public bool UseSecondarySort { get => useSecondarySort; set => SetValue(ref useSecondarySort, value); }
        private SortingField thenBy = SortingField.Name;
        public SortingField ThenBy { get => thenBy; set => SetValue(ref thenBy, value == SortingField.Random || value == SortingField.Custom ? SortingField.Name : value); }
        private Order thenOrder = Order.Ascending;
        public Order ThenOrder { get => thenOrder; set => SetValue(ref thenOrder, value); }
        private bool useCustomCoverWidth = false;
        public bool UseCustomCoverWidth { get => useCustomCoverWidth; set => SetValue(ref useCustomCoverWidth, value); }
        private double coverWidth = 140;
        public double CoverWidth { get => coverWidth; set => SetValue(ref coverWidth, double.IsNaN(value) || double.IsInfinity(value) ? 140 : Math.Max(40, Math.Min(600, value))); }
        private bool showShelfName = true;
        public bool ShowShelfName { get => showShelfName; set => SetValue(ref showShelfName, value); }

        // Step 25.2 second pass. Every default reproduces the earlier fixed look and behaviour.
        private static double ClampLook(double value, double fallback, double min, double max) => double.IsNaN(value) || double.IsInfinity(value) ? fallback : Math.Max(min, Math.Min(max, value));
        private static string ValidColor(string value)
        {
            try { System.Windows.Media.ColorConverter.ConvertFromString(value ?? string.Empty); }
            catch (Exception) { throw new ArgumentException("Enter a valid color."); }
            return value;
        }
        // Covers
        private double coverCornerRadius = 10;
        public double CoverCornerRadius { get => coverCornerRadius; set => SetValue(ref coverCornerRadius, ClampLook(value, 10, 0, 60)); }
        private double cardCornerRadius = 0;
        public double CardCornerRadius { get => cardCornerRadius; set => SetValue(ref cardCornerRadius, ClampLook(value, 0, 0, 60)); }
        private double gameSpacing = 7;
        public double GameSpacing { get => gameSpacing; set => SetValue(ref gameSpacing, ClampLook(value, 7, 0, 40)); }
        private double coverBorderWidth = 0;
        public double CoverBorderWidth { get => coverBorderWidth; set => SetValue(ref coverBorderWidth, ClampLook(value, 0, 0, 10)); }
        private string coverBorderColor = "#FFFFFF";
        public string CoverBorderColor { get => coverBorderColor; set => SetValue(ref coverBorderColor, ValidColor(value)); }
        private bool useCustomAspectRatio = false;
        public bool UseCustomAspectRatio { get => useCustomAspectRatio; set => SetValue(ref useCustomAspectRatio, value); }
        private double coverAspectRatio = 0.7143;
        public double CoverAspectRatio { get => coverAspectRatio; set => SetValue(ref coverAspectRatio, ClampLook(value, 0.7143, 0.3, 3)); }
        private bool dimNotInstalled = false;
        public bool DimNotInstalled { get => dimNotInstalled; set => SetValue(ref dimNotInstalled, value); }
        private double notInstalledOpacity = 0.5;
        public double NotInstalledOpacity { get => notInstalledOpacity; set => SetValue(ref notInstalledOpacity, ClampLook(value, 0.5, 0.1, 1)); }
        private bool showCoverButtons = true;
        public bool ShowCoverButtons { get => showCoverButtons; set => SetValue(ref showCoverButtons, value); }
        // Shelf name and group labels
        private bool customizeShelfName = false;
        public bool CustomizeShelfName { get => customizeShelfName; set => SetValue(ref customizeShelfName, value); }
        private double shelfNameSize = 20;
        public double ShelfNameSize { get => shelfNameSize; set => SetValue(ref shelfNameSize, ClampLook(value, 20, 8, 72)); }
        private bool shelfNameBold = true;
        public bool ShelfNameBold { get => shelfNameBold; set => SetValue(ref shelfNameBold, value); }
        private bool shelfNameItalic = false;
        public bool ShelfNameItalic { get => shelfNameItalic; set => SetValue(ref shelfNameItalic, value); }
        private string shelfNameColor = "#FFFFFF";
        public string ShelfNameColor { get => shelfNameColor; set => SetValue(ref shelfNameColor, ValidColor(value)); }
        private bool showGameCount = false;
        public bool ShowGameCount { get => showGameCount; set => SetValue(ref showGameCount, value); }
        private bool showGroupHeaders = true;
        public bool ShowGroupHeaders { get => showGroupHeaders; set => SetValue(ref showGroupHeaders, value); }
        // Empty shelf
        private EmptyShelfBehavior emptyShelfBehavior = EmptyShelfBehavior.Placeholder;
        public EmptyShelfBehavior EmptyShelfBehavior { get => emptyShelfBehavior; set => SetValue(ref emptyShelfBehavior, value); }
        private string emptyShelfMessage = "No games match this shelf.";
        public string EmptyShelfMessage { get => emptyShelfMessage; set => SetValue(ref emptyShelfMessage, value ?? string.Empty); }
        // Clicks
        private GameClickAction clickAction = GameClickAction.OpenInLibrary;
        public GameClickAction ClickAction { get => clickAction; set => SetValue(ref clickAction, value); }
        private GameClickAction doubleClickAction = GameClickAction.Play;
        public GameClickAction DoubleClickAction { get => doubleClickAction; set => SetValue(ref doubleClickAction, value); }
        // More info lines
        private bool showInfoLabels = true;
        public bool ShowInfoLabels { get => showInfoLabels; set => SetValue(ref showInfoLabels, value); }
        private bool showCompletionStatus;
        public bool ShowCompletionStatus { get => showCompletionStatus; set => SetValue(ref showCompletionStatus, value); }
        private bool showReleaseYear;
        public bool ShowReleaseYear { get => showReleaseYear; set => SetValue(ref showReleaseYear, value); }
        private bool showUserScore;
        public bool ShowUserScore { get => showUserScore; set => SetValue(ref showUserScore, value); }
        private bool showCriticScore;
        public bool ShowCriticScore { get => showCriticScore; set => SetValue(ref showCriticScore, value); }
        private bool showCommunityScore;
        public bool ShowCommunityScore { get => showCommunityScore; set => SetValue(ref showCommunityScore, value); }
        private bool showPlayCount;
        public bool ShowPlayCount { get => showPlayCount; set => SetValue(ref showPlayCount, value); }
        private bool showDateAdded;
        public bool ShowDateAdded { get => showDateAdded; set => SetValue(ref showDateAdded, value); }
        private bool showGenres;
        public bool ShowGenres { get => showGenres; set => SetValue(ref showGenres, value); }
        private bool showDevelopers;
        public bool ShowDevelopers { get => showDevelopers; set => SetValue(ref showDevelopers, value); }
        private bool showPublishers;
        public bool ShowPublishers { get => showPublishers; set => SetValue(ref showPublishers, value); }
        // Info card order, layout, formats and texts (step 25.2 follow-up). Defaults reproduce the earlier card.
        public static readonly string[] InfoItems = { "Playtime", "LastPlayed", "PlayCount", "DateAdded", "ReleaseYear", "CompletionStatus",
            "UserScore", "CriticScore", "CommunityScore", "Genres", "Developers", "Publishers", "Source", "Platforms", "Favorite", "Installation", "Achievements" };
        private string infoOrder = string.Empty;
        // Comma-separated InfoItems; empty = the default order. Unknown names are ignored and missing ones are added at the end.
        public string InfoOrder { get => infoOrder; set => SetValue(ref infoOrder, value ?? string.Empty); }
        public static IList<string> NormalizeInfoOrder(string order)
        {
            var result = new List<string>();
            foreach (var part in (order ?? string.Empty).Split(','))
            {
                var name = InfoItems.FirstOrDefault(item => string.Equals(item, part.Trim(), StringComparison.OrdinalIgnoreCase));
                if (name != null && !result.Contains(name)) result.Add(name);
            }
            foreach (var item in InfoItems) if (!result.Contains(item)) result.Add(item);
            return result;
        }
        // Moves one info line up (-1) or down (+1) and stores the whole order.
        public void MoveInfoItem(string item, int delta)
        {
            var order = NormalizeInfoOrder(InfoOrder); var index = order.IndexOf(item); var target = index + delta;
            if (index < 0 || target < 0 || target >= order.Count) return;
            order.RemoveAt(index); order.Insert(target, item);
            InfoOrder = string.Join(",", order);
        }
        private ShelfInfoLayout infoLayout = ShelfInfoLayout.Lines;
        public ShelfInfoLayout InfoLayout { get => infoLayout; set => SetValue(ref infoLayout, value); }
        private string infoSeparator = " \u00B7 ";
        public string InfoSeparator { get => infoSeparator; set => SetValue(ref infoSeparator, value ?? string.Empty); }
        private string infoChipColor = "#59000000";
        public string InfoChipColor { get => infoChipColor; set => SetValue(ref infoChipColor, ValidColor(value)); }
        private double infoChipCornerRadius = 8;
        public double InfoChipCornerRadius { get => infoChipCornerRadius; set => SetValue(ref infoChipCornerRadius, ClampLook(value, 8, 0, 20)); }
        private double infoLineSpacing = 2;
        public double InfoLineSpacing { get => infoLineSpacing; set => SetValue(ref infoLineSpacing, ClampLook(value, 2, 0, 24)); }
        private ShelfInfoDateFormat infoDateFormat = ShelfInfoDateFormat.Short;
        public ShelfInfoDateFormat InfoDateFormat { get => infoDateFormat; set => SetValue(ref infoDateFormat, value); }
        private ShelfPlaytimeFormat playtimeFormat = ShelfPlaytimeFormat.DecimalHours;
        public ShelfPlaytimeFormat PlaytimeFormat { get => playtimeFormat; set => SetValue(ref playtimeFormat, value); }
        private int infoListLimit = 0;
        // Most names shown for genres, developers, publishers and platform names (0 = all); the rest become "+N".
        public int InfoListLimit { get => infoListLimit; set => SetValue(ref infoListLimit, Math.Max(0, Math.Min(20, value))); }
        private string favoriteText = "\u2605 Favorite";
        public string FavoriteText { get => favoriteText; set => SetValue(ref favoriteText, value ?? string.Empty); }
        private string installedText = "Installed";
        public string InstalledText { get => installedText; set => SetValue(ref installedText, value ?? string.Empty); }
        private string notInstalledText = "Not installed";
        public string NotInstalledText { get => notInstalledText; set => SetValue(ref notInstalledText, value ?? string.Empty); }
        private ShelfInstallationDisplay installationDisplay = ShelfInstallationDisplay.Both;
        public ShelfInstallationDisplay InstallationDisplay { get => installationDisplay; set => SetValue(ref installationDisplay, value); }
        private bool infoTextShadow = false;
        public bool InfoTextShadow { get => infoTextShadow; set => SetValue(ref infoTextShadow, value); }
        private double infoShadowOpacity = 0.8;
        public double InfoShadowOpacity { get => infoShadowOpacity; set => SetValue(ref infoShadowOpacity, ClampLook(value, 0.8, 0, 1)); }
        private bool metadataBackgroundGradient = false;
        // Over the artwork: the background fades in from transparent instead of being one flat color.
        public bool MetadataBackgroundGradient { get => metadataBackgroundGradient; set => SetValue(ref metadataBackgroundGradient, value); }
        // Step 25.11 (owner request): how much of the info area the fade takes (0.6 = as before: from clear to the full color
        // over 60 %), and the color of the shadow behind the info text (black as before).
        private double metadataGradientLength = 0.6;
        public double MetadataGradientLength { get => metadataGradientLength; set => SetValue(ref metadataGradientLength, ClampLook(value, 0.6, 0.1, 1)); }
        private string infoShadowColor = "#000000";
        public string InfoShadowColor { get => infoShadowColor; set => SetValue(ref infoShadowColor, string.IsNullOrWhiteSpace(value) ? "#000000" : value.Trim()); }

        public static string FormatDate(DateTime? value, ShelfInfoDateFormat format, DateTime now)
        {
            if (!value.HasValue) return null;
            var date = value.Value.ToLocalTime();
            var culture = Utils.DisplayCulture.Current;
            switch (format)
            {
                case ShelfInfoDateFormat.Long: return date.ToString("D", culture);
                case ShelfInfoDateFormat.MonthYear: return date.ToString("Y", culture);
                case ShelfInfoDateFormat.Relative:
                    var days = (int)Math.Floor((now.Date - date.Date).TotalDays);
                    if (days <= 0) return "today";
                    if (days == 1) return "yesterday";
                    if (days < 7) return days + " days ago";
                    if (days < 30) return (days / 7) == 1 ? "1 week ago" : (days / 7) + " weeks ago";
                    if (days < 365) return (days / 30) <= 1 ? "1 month ago" : (days / 30) + " months ago";
                    return (days / 365) == 1 ? "1 year ago" : (days / 365) + " years ago";
                default: return date.ToString("d", culture);
            }
        }

        public static string FormatPlaytime(ulong seconds, ShelfPlaytimeFormat format)
        {
            var culture = System.Globalization.CultureInfo.CurrentCulture;
            var minutes = seconds / 60d; var hours = seconds / 3600d;
            switch (format)
            {
                case ShelfPlaytimeFormat.HoursMinutes:
                    var whole = (ulong)Math.Floor(hours); var rest = (ulong)Math.Floor(minutes - whole * 60);
                    return whole == 0 ? rest + " min" : rest == 0 ? whole + " h" : whole + " h " + rest + " min";
                case ShelfPlaytimeFormat.Minutes: return string.Format(culture, "{0:0} min", Math.Floor(minutes));
                case ShelfPlaytimeFormat.Automatic: return hours < 1 ? string.Format(culture, "{0:0} min", Math.Floor(minutes)) : string.Format(culture, "{0:0.#} h", hours);
                default: return string.Format(culture, "{0:0.#} h", hours);
            }
        }

        // "A, B +3" when a limit is set.
        public static string JoinNames(IEnumerable<string> names, int limit)
        {
            var list = (names ?? Enumerable.Empty<string>()).Where(name => !string.IsNullOrWhiteSpace(name)).ToList();
            if (limit <= 0 || list.Count <= limit) return string.Join(", ", list);
            return string.Join(", ", list.Take(limit)) + " +" + (list.Count - limit);
        }

        public void ResetInfoLayout()
        {
            InfoOrder = string.Empty; InfoLayout = ShelfInfoLayout.Lines; InfoSeparator = " \u00B7 "; InfoChipColor = "#59000000"; InfoChipCornerRadius = 8;
            InfoLineSpacing = 2; InfoDateFormat = ShelfInfoDateFormat.Short; PlaytimeFormat = ShelfPlaytimeFormat.DecimalHours; InfoListLimit = 0;
            FavoriteText = "\u2605 Favorite"; InstalledText = "Installed"; NotInstalledText = "Not installed"; InstallationDisplay = ShelfInstallationDisplay.Both;
            // Step 25.11: the text shadow (Info text tab) and the fade (Info background tab) are no longer reset here.
        }

        // Achievement progress look (step 25.2 follow-up). Defaults reproduce the earlier text line and 5 px theme bar.
        public const string DefaultAchievementTemplate = "Achievements: {unlocked}/{total} ({percent}%)";
        private ShelfAchievementStyle achievementStyle = ShelfAchievementStyle.TextAndBar;
        public ShelfAchievementStyle AchievementStyle { get => achievementStyle; set { if (ProgressStyles.SplitLegacy(ref value, out var bar)) AchievementBarType = bar; SetValue(ref achievementStyle, value); } }
        private ProgressBarType achievementBarType;
        public ProgressBarType AchievementBarType { get => achievementBarType; set => SetValue(ref achievementBarType, value); }
        private string achievementTextTemplate = DefaultAchievementTemplate;
        public string AchievementTextTemplate { get => achievementTextTemplate; set => SetValue(ref achievementTextTemplate, value ?? string.Empty); }
        private string achievementCompleteTemplate = string.Empty;
        public string AchievementCompleteTemplate { get => achievementCompleteTemplate; set => SetValue(ref achievementCompleteTemplate, value ?? string.Empty); }
        private ShelfAchievementBarPosition achievementBarPosition = ShelfAchievementBarPosition.BelowText;
        public ShelfAchievementBarPosition AchievementBarPosition { get => achievementBarPosition; set => SetValue(ref achievementBarPosition, value); }
        private double achievementBarHeight = 5;
        public double AchievementBarHeight { get => achievementBarHeight; set => SetValue(ref achievementBarHeight, ClampLook(value, 5, 1, 24)); }
        private double achievementBarCornerRadius = 0;
        public double AchievementBarCornerRadius { get => achievementBarCornerRadius; set => SetValue(ref achievementBarCornerRadius, ClampLook(value, 0, 0, 12)); }
        private double achievementBarWidth = 0;
        // 0 = the full width of the info; otherwise a fixed width in pixels.
        public double AchievementBarWidth { get => achievementBarWidth; set => SetValue(ref achievementBarWidth, ClampLook(value, 0, 0, 400)); }
        private double achievementGap, achievementBarGap;
        public double AchievementGap { get => achievementGap; set => SetValue(ref achievementGap, ClampLook(value, 0, 0, 200)); }
        public double AchievementBarGap { get => achievementBarGap; set => SetValue(ref achievementBarGap, ClampLook(value, 0, 0, 100)); }
        private bool achievementBarVertical;
        public bool AchievementBarVertical { get => achievementBarVertical; set => SetValue(ref achievementBarVertical, value); }
        private double achievementRingSize = 28;
        public double AchievementRingSize { get => achievementRingSize; set => SetValue(ref achievementRingSize, ClampLook(value, 28, 12, 96)); }
        private double achievementRingThickness = 4;
        public double AchievementRingThickness { get => achievementRingThickness; set => SetValue(ref achievementRingThickness, ClampLook(value, 4, 1, 16)); }
        private bool achievementRingPercent = true;
        public bool AchievementRingPercent { get => achievementRingPercent; set => SetValue(ref achievementRingPercent, value); }
        private bool achievementCustomColors = false;
        public bool AchievementCustomColors { get => achievementCustomColors; set => SetValue(ref achievementCustomColors, value); }
        private string achievementBarColor = "#62B6FF";
        public string AchievementBarColor { get => achievementBarColor; set => SetValue(ref achievementBarColor, ValidColor(value)); }
        private string achievementTrackColor = "#40FFFFFF";
        public string AchievementTrackColor { get => achievementTrackColor; set => SetValue(ref achievementTrackColor, ValidColor(value)); }
        private bool achievementHighlightComplete = false;
        public bool AchievementHighlightComplete { get => achievementHighlightComplete; set => SetValue(ref achievementHighlightComplete, value); }
        private string achievementCompleteColor = "#FFD54F";
        public string AchievementCompleteColor { get => achievementCompleteColor; set => SetValue(ref achievementCompleteColor, ValidColor(value)); }
        private bool achievementCustomTextColor = false;
        public bool AchievementCustomTextColor { get => achievementCustomTextColor; set => SetValue(ref achievementCustomTextColor, value); }
        private string achievementTextColor = "#FFFFFF";
        public string AchievementTextColor { get => achievementTextColor; set => SetValue(ref achievementTextColor, ValidColor(value)); }
        private double achievementTextSize = 0;
        // 0 = the info text size.
        public double AchievementTextSize { get => achievementTextSize; set => SetValue(ref achievementTextSize, ClampLook(value, 0, 0, 72)); }
        private bool achievementTextBold = false;
        public bool AchievementTextBold { get => achievementTextBold; set => SetValue(ref achievementTextBold, value); }
        private double achievementTrophySize = 0;
        // 0 = the icon size of the info.
        public double AchievementTrophySize { get => achievementTrophySize; set => SetValue(ref achievementTrophySize, ClampLook(value, 0, 0, 64)); }
        private bool achievementTrophyOnlyComplete = false;
        public bool AchievementTrophyOnlyComplete { get => achievementTrophyOnlyComplete; set => SetValue(ref achievementTrophyOnlyComplete, value); }
        private bool achievementHideWhenNone = false;
        public bool AchievementHideWhenNone { get => achievementHideWhenNone; set => SetValue(ref achievementHideWhenNone, value); }
        private bool achievementHideWhenComplete = false;
        public bool AchievementHideWhenComplete { get => achievementHideWhenComplete; set => SetValue(ref achievementHideWhenComplete, value); }

        // Fills an achievement text template: {unlocked}, {total}, {percent}, {remaining} (case does not matter).
        public static string FormatAchievementText(string template, int unlocked, int total)
        {
            var percent = total > 0 ? 100d * unlocked / total : 0;
            var text = template ?? string.Empty;
            foreach (var pair in new[] { new[] { "{unlocked}", unlocked.ToString(System.Globalization.CultureInfo.CurrentCulture) },
                new[] { "{total}", total.ToString(System.Globalization.CultureInfo.CurrentCulture) },
                new[] { "{percent}", Math.Floor(percent).ToString("0", System.Globalization.CultureInfo.CurrentCulture) },
                new[] { "{remaining}", Math.Max(0, total - unlocked).ToString(System.Globalization.CultureInfo.CurrentCulture) } })
                text = System.Text.RegularExpressions.Regex.Replace(text, System.Text.RegularExpressions.Regex.Escape(pair[0]), pair[1].Replace("$", "$$"), System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return text;
        }

        // More progress types, fill effects and animations (step 25.2 follow-up). Defaults keep the earlier look.
        private bool achievementHideText = false;
        public bool AchievementHideText { get => achievementHideText; set => SetValue(ref achievementHideText, value); }
        private int achievementSegments = 10;
        public int AchievementSegments { get => achievementSegments; set => SetValue(ref achievementSegments, Math.Max(2, Math.Min(40, value))); }
        private double achievementSegmentGap = 2;
        public double AchievementSegmentGap { get => achievementSegmentGap; set => SetValue(ref achievementSegmentGap, ClampLook(value, 2, 0, 12)); }
        private ShelfAchievementFill achievementFill = ShelfAchievementFill.Solid;
        public ShelfAchievementFill AchievementFill { get => achievementFill; set => SetValue(ref achievementFill, value); }
        private string achievementGradientColor = "#B388FF";
        public string AchievementGradientColor { get => achievementGradientColor; set => SetValue(ref achievementGradientColor, ValidColor(value)); }
        private ShelfAchievementAnimation achievementAnimation = ShelfAchievementAnimation.None;
        public ShelfAchievementAnimation AchievementAnimation { get => achievementAnimation; set => SetValue(ref achievementAnimation, value); }
        private int achievementAnimationMs = 700;
        public int AchievementAnimationMs { get => achievementAnimationMs; set => SetValue(ref achievementAnimationMs, Math.Max(100, Math.Min(5000, value))); }
        // Step 25.5: the ring, gauge and stars have their own colors, fill effect and animation unless they use the bar's look.
        private bool achievementRingSameAsBar = true, achievementRingCustomColors;
        public bool AchievementRingSameAsBar { get => achievementRingSameAsBar; set => SetValue(ref achievementRingSameAsBar, value); }
        public bool AchievementRingCustomColors { get => achievementRingCustomColors; set => SetValue(ref achievementRingCustomColors, value); }
        private string achievementRingColor = "#62B6FF", achievementRingTrackColor = "#40FFFFFF", achievementRingGradientColor = "#B388FF";
        public string AchievementRingColor { get => achievementRingColor; set => SetValue(ref achievementRingColor, ValidColor(value)); }
        public string AchievementRingTrackColor { get => achievementRingTrackColor; set => SetValue(ref achievementRingTrackColor, ValidColor(value)); }
        public string AchievementRingGradientColor { get => achievementRingGradientColor; set => SetValue(ref achievementRingGradientColor, ValidColor(value)); }
        private ShelfAchievementFill achievementRingFill = ShelfAchievementFill.Solid;
        public ShelfAchievementFill AchievementRingFill { get => achievementRingFill; set => SetValue(ref achievementRingFill, value); }
        private ShelfAchievementAnimation achievementRingAnimation = ShelfAchievementAnimation.None;
        public ShelfAchievementAnimation AchievementRingAnimation { get => achievementRingAnimation; set => SetValue(ref achievementRingAnimation, value); }
        private int achievementRingAnimationMs = 700;
        public int AchievementRingAnimationMs { get => achievementRingAnimationMs; set => SetValue(ref achievementRingAnimationMs, Math.Max(100, Math.Min(5000, value))); }
        private global::LandingPage.Settings.AchievementDataSource achievementDataSource;
        /// <summary>Step 25.5: where this shelf reads achievement progress.</summary>
        public global::LandingPage.Settings.AchievementDataSource AchievementDataSource { get => achievementDataSource; set => SetValue(ref achievementDataSource, value); }
        private bool achievementPercentInBar = false;
        public bool AchievementPercentInBar { get => achievementPercentInBar; set => SetValue(ref achievementPercentInBar, value); }
        private bool achievementTrackBorder = false;
        public bool AchievementTrackBorder { get => achievementTrackBorder; set => SetValue(ref achievementTrackBorder, value); }

        // Step 25.4: the shared progress look (ProgressGraphic) follows the shelf's Windows animation option.
        bool IProgressLook.ProgressFollowsWindowsAnimations => HoverRespectWindowsAnimations;

        public void ResetAchievementLook()
        {
            AchievementHideText = false; AchievementSegments = 10; AchievementSegmentGap = 2; AchievementFill = ShelfAchievementFill.Solid;
            AchievementGradientColor = "#B388FF"; AchievementAnimation = ShelfAchievementAnimation.None; AchievementAnimationMs = 700;
            AchievementPercentInBar = false; AchievementTrackBorder = false;
            AchievementStyle = ShelfAchievementStyle.TextAndBar; AchievementTextTemplate = DefaultAchievementTemplate; AchievementCompleteTemplate = string.Empty;
            AchievementBarPosition = ShelfAchievementBarPosition.BelowText; AchievementBarHeight = 5; AchievementBarCornerRadius = 0; AchievementBarWidth = 0; AchievementBarVertical = false; AchievementBarType = ProgressBarType.Solid;
            AchievementRingSameAsBar = true; AchievementRingCustomColors = false; AchievementRingColor = "#62B6FF"; AchievementRingTrackColor = "#40FFFFFF"; AchievementRingGradientColor = "#B388FF";
            AchievementRingFill = ShelfAchievementFill.Solid; AchievementRingAnimation = ShelfAchievementAnimation.None; AchievementRingAnimationMs = 700; AchievementGap = 0; AchievementBarGap = 0;
            AchievementRingSize = 28; AchievementRingThickness = 4; AchievementRingPercent = true; AchievementCustomColors = false; AchievementBarColor = "#62B6FF";
            AchievementTrackColor = "#40FFFFFF"; AchievementHighlightComplete = false; AchievementCompleteColor = "#FFD54F"; AchievementCustomTextColor = false;
            AchievementTextColor = "#FFFFFF"; AchievementTextSize = 0; AchievementTextBold = false; AchievementTrophySize = 0; AchievementTrophyOnlyComplete = false;
            AchievementHideWhenNone = false; AchievementHideWhenComplete = false;
        }

        // Where the info card sits when it is over the artwork, and whether it only shows on the hovered game.
        private System.Windows.VerticalAlignment metadataOverlayVertical = System.Windows.VerticalAlignment.Bottom;
        public System.Windows.VerticalAlignment MetadataOverlayVertical { get => metadataOverlayVertical; set => SetValue(ref metadataOverlayVertical, value); }
        private System.Windows.HorizontalAlignment metadataOverlayHorizontal = System.Windows.HorizontalAlignment.Stretch;
        public System.Windows.HorizontalAlignment MetadataOverlayHorizontal { get => metadataOverlayHorizontal; set => SetValue(ref metadataOverlayHorizontal, value); }
        private double metadataOverlayMargin = 0;
        public double MetadataOverlayMargin { get => metadataOverlayMargin; set => SetValue(ref metadataOverlayMargin, ClampLook(value, 0, 0, 40)); }
        private bool metadataOverlayOnHover = false;
        public bool MetadataOverlayOnHover { get => metadataOverlayOnHover; set => SetValue(ref metadataOverlayOnHover, value); }

        // Step 25.11 (owner report: "Use this look on every shelf" seemed to do nothing with one shelf in the widget): the
        // shelves a look or hover is copied to. This widget's other shelves, every shelf on the dashboard page shown, or every
        // shelf on every dashboard page (each Shelves widget's shelves are in ShelveInstanceSettings by the widget's instance
        // id, the same objects the open widgets show, so they change at once).
        public static List<ShelveProperties> CopyTargets(LandingPageSettings settings, global::LandingPage.Settings.ShelvesSettings widget, ShelveProperties source, ShelfCopyScope scope)
        {
            var targets = new List<ShelveProperties>();
            Action<IEnumerable<ShelveProperties>> add = shelves =>
            {
                if (shelves == null) return;
                foreach (var shelf in shelves) if (shelf != null && !ReferenceEquals(shelf, source) && !targets.Contains(shelf)) targets.Add(shelf);
            };
            if (scope == ShelfCopyScope.MostPlayed) { if (settings != null) add(new[] { settings.MostPlayedLook.Shelf }); return targets; }
            add(widget?.ShelveProperties);
            if (scope == ShelfCopyScope.ThisWidget || settings?.ShelveInstanceSettings == null) return targets;
            var layouts = new List<Layout.GridNode> { settings.GridLayout };
            if (scope == ShelfCopyScope.AllPages && settings.DashboardPages != null) layouts.AddRange(settings.DashboardPages.Select(page => page?.Layout));
            foreach (var layout in layouts.Where(layout => layout != null))
                foreach (var node in layout.Enumerate())
                    if (node?.ViewProperties?.ViewId == "GameShelves" && settings.ShelveInstanceSettings.TryGetValue(node.ViewProperties.InstanceId, out var shelves)) add(shelves?.ShelveProperties);
            return targets;
        }

        // Copies every look-only option (Look tab, clicks and empty-shelf behaviour), but not the shelf name or the hover options.
        public static void CopyLook(ShelveProperties source, ShelveProperties target) => CopyLook(source, target, false);

        // Step 25.19 (owner request): between a shelf and Most Played, what only a shelf shows stays as it is on the target;
        // Most Played has no editor for it, so its unused defaults would reset the shelves.
        public static void CopySharedLook(ShelveProperties source, ShelveProperties target) => CopyLook(source, target, true);
        private static readonly HashSet<string> shelfOnlyLook = new HashSet<string>
        {
            nameof(ShowShelfName), nameof(CustomizeShelfName), nameof(ShelfNameSize), nameof(ShelfNameBold), nameof(ShelfNameItalic), nameof(ShelfNameColor),
            nameof(ShowGameCount), nameof(ShowGroupHeaders), nameof(EmptyShelfBehavior), nameof(EmptyShelfMessage)
        };

        private static void CopyLook(ShelveProperties source, ShelveProperties target, bool sharedOnly)
        {
            if (source == null || target == null || ReferenceEquals(source, target)) return;
            foreach (var name in displayOnlyProperties)
            {
                if (name == nameof(Name) || name == nameof(TextScale) || sharedOnly && shelfOnlyLook.Contains(name)) continue;
                var property = typeof(ShelveProperties).GetProperty(name);
                if (property != null && property.CanRead && property.CanWrite) property.SetValue(target, property.GetValue(source));
            }
        }

        // Properties that only change how a shelf looks; changing them must not query the library again.
        private static readonly HashSet<string> displayOnlyProperties = new HashSet<string>
        {
            nameof(Name), nameof(TextScale), nameof(DisplayStyle), nameof(CardWidth), nameof(MetadataPosition), nameof(MetadataBackground), nameof(MetadataOpacity),
            nameof(CustomizeMetadataText), nameof(MetadataTextColor), nameof(MetadataTitleColor), nameof(MetadataTextSize), nameof(MetadataTitleSize),
            nameof(MetadataTitleBold), nameof(MetadataTextBold), nameof(MetadataItalic), nameof(MetadataWrap), nameof(MetadataTextAlignment),
            nameof(ShowMetadataBackground), nameof(MetadataPadding), nameof(MetadataCornerRadius), nameof(TitleDisplay), nameof(ShowPlaytime),
            nameof(ShowLastPlayed), nameof(ShowSource), nameof(ShowSourceIcon), nameof(ShowPlatformIcons), nameof(ShowAchievementTrophy),
            nameof(MetadataIconSize), nameof(ShowPlatform), nameof(ShowFavoriteBadge), nameof(ShowInstallationStatus), nameof(ShowAchievementProgress),
            nameof(UseCustomCoverWidth), nameof(CoverWidth), nameof(ShowShelfName),
            nameof(CoverCornerRadius), nameof(CardCornerRadius), nameof(GameSpacing), nameof(CoverBorderWidth), nameof(CoverBorderColor),
            nameof(UseCustomAspectRatio), nameof(CoverAspectRatio), nameof(DimNotInstalled), nameof(NotInstalledOpacity), nameof(ShowCoverButtons),
            nameof(CustomizeShelfName), nameof(ShelfNameSize), nameof(ShelfNameBold), nameof(ShelfNameItalic), nameof(ShelfNameColor),
            nameof(ShowGameCount), nameof(ShowGroupHeaders), nameof(EmptyShelfBehavior), nameof(EmptyShelfMessage), nameof(ClickAction),
            nameof(DoubleClickAction), nameof(ShowInfoLabels), nameof(ShowCompletionStatus), nameof(ShowReleaseYear), nameof(ShowUserScore),
            nameof(ShowCriticScore), nameof(ShowCommunityScore), nameof(ShowPlayCount), nameof(ShowDateAdded), nameof(ShowGenres),
            nameof(ShowDevelopers), nameof(ShowPublishers), nameof(MetadataOverlayVertical), nameof(MetadataOverlayHorizontal),
            nameof(MetadataOverlayMargin), nameof(MetadataOverlayOnHover),
            nameof(AchievementStyle), nameof(AchievementBarType), nameof(AchievementDataSource), nameof(AchievementRingSameAsBar), nameof(AchievementRingCustomColors), nameof(AchievementRingColor),
            nameof(AchievementRingTrackColor), nameof(AchievementRingGradientColor), nameof(AchievementRingFill), nameof(AchievementRingAnimation), nameof(AchievementRingAnimationMs), nameof(AchievementTextTemplate), nameof(AchievementCompleteTemplate), nameof(AchievementBarPosition),
            nameof(AchievementBarHeight), nameof(AchievementBarCornerRadius), nameof(AchievementBarWidth), nameof(AchievementBarVertical), nameof(AchievementGap), nameof(AchievementBarGap), nameof(AchievementRingSize),
            nameof(AchievementRingThickness), nameof(AchievementRingPercent), nameof(AchievementCustomColors), nameof(AchievementBarColor),
            nameof(AchievementTrackColor), nameof(AchievementHighlightComplete), nameof(AchievementCompleteColor), nameof(AchievementCustomTextColor),
            nameof(AchievementTextColor), nameof(AchievementTextSize), nameof(AchievementTextBold), nameof(AchievementTrophySize),
            nameof(AchievementTrophyOnlyComplete), nameof(AchievementHideWhenNone), nameof(AchievementHideWhenComplete),
            nameof(AchievementHideText), nameof(AchievementSegments), nameof(AchievementSegmentGap), nameof(AchievementFill), nameof(AchievementGradientColor),
            nameof(AchievementAnimation), nameof(AchievementAnimationMs), nameof(AchievementPercentInBar), nameof(AchievementTrackBorder),
            nameof(InfoOrder), nameof(InfoLayout), nameof(InfoSeparator), nameof(InfoChipColor), nameof(InfoChipCornerRadius), nameof(InfoLineSpacing),
            nameof(InfoDateFormat), nameof(PlaytimeFormat), nameof(InfoListLimit), nameof(FavoriteText), nameof(InstalledText), nameof(NotInstalledText),
            nameof(InstallationDisplay), nameof(InfoTextShadow), nameof(InfoShadowOpacity), nameof(MetadataBackgroundGradient),
            nameof(InfoShadowColor), nameof(MetadataGradientLength),
            nameof(StackWidth), nameof(StackAspectRatio), nameof(StackCornerRadius), nameof(StackCards), nameof(StackSide), nameof(StackOffset), nameof(StackShrink),
            nameof(StackShade), nameof(StackShowLogo), nameof(StackLogoHeight), nameof(StackShowArrows), nameof(StackWheel), nameof(StackAutoSeconds)
        };
        public static bool AffectsGameSelection(string propertyName)
            => !string.IsNullOrEmpty(propertyName) && !propertyName.StartsWith("Hover", StringComparison.Ordinal) && !displayOnlyProperties.Contains(propertyName) && propertyName != nameof(PopupOverride);

        public static ShelveProperties CreatePreset(ShelfPreset preset)
        {
            var shelf = new ShelveProperties { Name = new EnumDescriptionTypeConverter(typeof(ShelfPreset)).ConvertToString(preset), GroupBy = GroupingField.None };
            switch (preset)
            {
                case ShelfPreset.RecentlyPlayed: shelf = RecentlyPlayed; break;
                case ShelfPreset.RecentlyAdded: shelf = RecentlyAdded; break;
                case ShelfPreset.NeverPlayed: shelf.NeverPlayedOnly = true; shelf.SortBy = SortingField.DateAdded; shelf.Order = Order.Descending; break;
                case ShelfPreset.NotPlayedInAWhile: shelf.UseInactivityRule = true; shelf.InactiveDays = 90; shelf.SortBy = SortingField.Playtime; shelf.Order = Order.Descending; break;
                case ShelfPreset.Favorites: shelf.FavoritesOnly = true; shelf.SortBy = SortingField.LastActivity; shelf.Order = Order.Descending; break;
                case ShelfPreset.Installed: shelf.InstalledOnly = true; shelf.SortBy = SortingField.LastActivity; shelf.Order = Order.Descending; break;
                case ShelfPreset.MostPlayed: shelf.SortBy = SortingField.Playtime; shelf.Order = Order.Descending; break;
                case ShelfPreset.TopRated: shelf.SortBy = SortingField.UserScore; shelf.Order = Order.Descending; shelf.UseScoreRule = true; shelf.MinimumScore = 1; break;
                case ShelfPreset.RandomPicks: shelf.SortBy = SortingField.Random; break;
                case ShelfPreset.RecentlyUpdated: shelf.SortBy = SortingField.Modified; shelf.Order = Order.Descending; break;
                case ShelfPreset.AllGames: shelf.SortBy = SortingField.SortingName; shelf.Order = Order.Ascending; shelf.UnlimitedGames = true; break;
                case ShelfPreset.ContinuePlaying:
                    shelf.Name = "Continue playing"; shelf.SortBy = SortingField.LastActivity; shelf.Order = Order.Descending; shelf.DisplayStyle = ShelfDisplayStyle.CardStack;
                    shelf.ShowLastPlayed = true; shelf.ShowPlaytime = true; shelf.ShowInfoLabels = false; shelf.InfoOrder = "LastPlayed,Playtime"; shelf.InfoLayout = ShelfInfoLayout.Row;
                    shelf.InfoDateFormat = ShelfInfoDateFormat.Relative; shelf.PlaytimeFormat = ShelfPlaytimeFormat.HoursMinutes; break;
            }
            return shelf;
        }

        public static ShelveProperties RecentlyPlayed
            => new ShelveProperties { Order = Order.Descending, SortBy = SortingField.LastActivity, GroupBy = GroupingField.LastActivity, Name = ResourceProvider.GetString("LOCQuickFilterRecentlyPlayed") };

        public static ShelveProperties RecentlyAdded
            => new ShelveProperties { Order = Order.Descending, SortBy = SortingField.DateAdded, GroupBy = GroupingField.DateAdded, Name = ResourceProvider.GetString("LOC_SPG_RecentlyAddedGames") };

        private string name = string.Empty;
        public string Name { get => name; set => SetValue(ref name, value); }

        private bool unlimitedGames;
        public bool UnlimitedGames { get => unlimitedGames; set => SetValue(ref unlimitedGames, value); }

        private int numberOfGames = 11;
        public int NumberOfGames { get => numberOfGames; set => SetValue(ref numberOfGames, Math.Max(0, value)); }

        private int skippedGames = 0;
        public int SkippedGames { get => Math.Max(0, skippedGames); set => SetValue(ref skippedGames, Math.Max(0, value)); }

        private Order order = Order.Ascending;
        public Order Order { get => order; set => SetValue(ref order, value); }

        private SortingField sortBy = SortingField.Name;
        public SortingField SortBy { get => sortBy; set => SetValue(ref sortBy, value); }

        private GroupingField groupBy = GroupingField.LastActivity;
        public GroupingField GroupBy { get => groupBy; set => SetValue(ref groupBy, value); }

        private bool ignoreHidden = true;
        public bool IgnoreHidden { get => ignoreHidden; set => SetValue(ref ignoreHidden, value); }

        private bool installedOnly = false;
        public bool InstalledOnly { get => installedOnly; set => SetValue(ref installedOnly, value); }

        private bool favoritesOnly = false;
        public bool FavoritesOnly { get => favoritesOnly; set => SetValue(ref favoritesOnly, value); }

        private HashSet<Guid> categories = new HashSet<Guid>();
        public HashSet<Guid> Categories { get => categories; set => SetValue(ref categories, value); }

        private HashSet<Guid> tags = new HashSet<Guid>();
        public HashSet<Guid> Tags { get => tags; set => SetValue(ref tags, value); }

        private HashSet<Guid> completionStatus = new HashSet<Guid>();
        public HashSet<Guid> CompletionStatus { get => completionStatus; set => SetValue(ref completionStatus, value); }

        private HashSet<Guid> features = new HashSet<Guid>();
        public HashSet<Guid> Features { get => features; set => SetValue(ref features, value); }

        private HashSet<Guid> platforms = new HashSet<Guid>();
        public HashSet<Guid> Platforms { get => platforms; set => SetValue(ref platforms, value); }

        private HashSet<Guid> sources = new HashSet<Guid>();
        public HashSet<Guid> Sources { get => sources; set => SetValue(ref sources, value); }

        private HashSet<Guid> genres = new HashSet<Guid>();
        public HashSet<Guid> Genres { get => genres; set => SetValue(ref genres, value); }
    }
}
