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
        Favorite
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
        Favorite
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
        [Description("All games (A to Z)")] AllGames
    }

    public enum ShelfMetadataPosition { BelowArtwork, OverArtwork }

    public enum ShelfTitleDisplay { Default, Show, Hide }

    // New values are appended (saved as numbers).
    public enum ShelfHoverEffect { Classic, None, Dock, Zoom, Lift, Tilt, Bounce, Pop, Wave, Spotlight, Press, Lean, Perspective, Spread, Pulse, Float, Wiggle, Custom }
    public enum ShelfHoverLoop { None, Pulse, Float, Wiggle, Sway, Spin }
    public enum ShelfHoverEnter { Smooth, Overshoot, Bounce }
    public enum ShelfHoverDirection { Up, Down, Center }
    public enum ShelfHoverEasing { Smooth, Linear, Spring, EaseInOut, Snappy, Bounce, Elastic }
    public enum ShelfHoverFalloff { Smooth, Linear, Sharp }

    public enum ShelfDisplayStyle { CoverRow, CoverGrid, CompactList, WideCards }

    public enum ShelfScoreField { User, Critic, Community }

    public partial class ShelveProperties : ObservableObject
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

        private ShelfDisplayStyle displayStyle;
        public ShelfDisplayStyle DisplayStyle { get => displayStyle; set => SetValue(ref displayStyle, value); }
        private double cardWidth = 160;
        public double CardWidth { get => cardWidth; set => SetValue(ref cardWidth,
            double.IsNaN(value) || double.IsInfinity(value) ? 160 : Math.Max(80, Math.Min(500, value))); }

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

        // Properties that only change how a shelf looks; changing them must not query the library again.
        private static readonly HashSet<string> displayOnlyProperties = new HashSet<string>
        {
            nameof(Name), nameof(DisplayStyle), nameof(CardWidth), nameof(MetadataPosition), nameof(MetadataBackground), nameof(MetadataOpacity),
            nameof(CustomizeMetadataText), nameof(MetadataTextColor), nameof(MetadataTitleColor), nameof(MetadataTextSize), nameof(MetadataTitleSize),
            nameof(MetadataTitleBold), nameof(MetadataTextBold), nameof(MetadataItalic), nameof(MetadataWrap), nameof(MetadataTextAlignment),
            nameof(ShowMetadataBackground), nameof(MetadataPadding), nameof(MetadataCornerRadius), nameof(TitleDisplay), nameof(ShowPlaytime),
            nameof(ShowLastPlayed), nameof(ShowSource), nameof(ShowSourceIcon), nameof(ShowPlatformIcons), nameof(ShowAchievementTrophy),
            nameof(MetadataIconSize), nameof(ShowPlatform), nameof(ShowFavoriteBadge), nameof(ShowInstallationStatus), nameof(ShowAchievementProgress),
            nameof(UseCustomCoverWidth), nameof(CoverWidth), nameof(ShowShelfName)
        };
        public static bool AffectsGameSelection(string propertyName)
            => !string.IsNullOrEmpty(propertyName) && !propertyName.StartsWith("Hover", StringComparison.Ordinal) && !displayOnlyProperties.Contains(propertyName);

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
