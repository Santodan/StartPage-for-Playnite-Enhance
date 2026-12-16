using System;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace LandingPage.Settings
{
    public enum RecentAchievementGroupOrder { RecentUnlock, Name }
    public enum RecentAchievementGrouping { Game, UnlockDay, Source, Platform, None }
    public enum AchievementListFilter { All, Locked, Unlocked }
    public enum AchievementListOrder { ProviderOrder, Name, RecentUnlock, LockedFirst, UnlockedFirst, RarestFirst, MostCommonFirst, OldestUnlock, ClosestToUnlock }
    public enum AchievementGoalSource { PinnedGames, SelectedGame, HoveredGame, HoveredOrSelectedGame,
        // Step 25.10: follow the dashboard default.
        DashboardDefault }
    public enum AchievementCardLayout { Rows, Cards }
    public enum AchievementProgressStyle { Bar, Ring, Both, None }
    public enum AchievementGameOrder { ProgressDescending, RemainingAscending, Name, LastPlayed, ProgressAscending, MostAchievements, MostRemaining }
    public enum AchievementTextRole { Description, GameName, Counts, Percentage, Remaining, UnlockState, UnlockDate, Goal, GroupTitle, Rarity }
    // Step 25.5: rarity (the share of players who unlocked an achievement), unlock timelines and card actions.
    public enum AchievementListGrouping { None, UnlockState, Rarity, UnlockMonth, UnlockDay }
    public enum AchievementRarityFormat { TierAndPercent, Percent, Tier }
    public enum AchievementRarityTier { Unknown, Common, Uncommon, Rare, UltraRare }
    public enum AchievementClickAction { SelectGame, StartGame, None }
    public sealed class AchievementTextStyle : ObservableObjectExt
    {
        private bool useDefaults = true, bold, italic, useCustomColor;
        private double size = 13;
        private string color = "#FFFFFF";
        public bool UseDefaults { get => useDefaults; set => SetValue(ref useDefaults,value); }
        public bool Bold { get => bold; set { SetValue(ref bold,value,nameof(Bold),nameof(FontWeight)); } }
        public bool Italic { get => italic; set { SetValue(ref italic,value,nameof(Italic),nameof(FontStyle)); } }
        public bool UseCustomColor { get => useCustomColor; set => SetValue(ref useCustomColor,value); }
        public double Size { get => size; set => SetValue(ref size,double.IsNaN(value) || double.IsInfinity(value) ? 13 : Math.Max(8,Math.Min(100,value))); }
        public string Color { get => color; set { try { SetValue(ref color,((System.Windows.Media.Color)ColorConverter.ConvertFromString(value)).ToString()); } catch { } } }
        [Playnite.SDK.Data.DontSerialize,Newtonsoft.Json.JsonIgnore] public FontWeight FontWeight => Bold ? FontWeights.Bold : FontWeights.Normal;
        [Playnite.SDK.Data.DontSerialize,Newtonsoft.Json.JsonIgnore] public FontStyle FontStyle => Italic ? FontStyles.Italic : FontStyles.Normal;
    }
    public sealed class AchievementGoal : ObservableObjectExt
    {
        public Guid GameId { get; set; }
        public string GameName { get; set; }
        private double targetPercent = 100;
        public double TargetPercent { get => targetPercent; set { var old = targetPercent; SetValue(ref targetPercent, double.IsNaN(value) || double.IsInfinity(value) ? 100 : Math.Max(1, Math.Min(100, value))); if (old != targetPercent) Notified = false; } }
        // Step 25.5: goal notifications. Plain properties (no change events) so recording them never re-renders the widget.
        // A goal notifies once when it is seen below its target and later at or above it; changing the target re-arms it.
        public bool WasBelowTarget { get; set; }
        public bool Notified { get; set; }
    }
    public sealed class AchievementWidgetSettings : ObservableObjectExt
    {
        private bool customizeRecentIconSize, customizeRecentTypography, customizeRecentProgress, showRecentExtraDetails, showRecentGameName;
        public bool CustomizeRecentIconSize { get => customizeRecentIconSize; set => SetValue(ref customizeRecentIconSize,value); }
        public bool CustomizeRecentTypography { get => customizeRecentTypography; set => SetValue(ref customizeRecentTypography,value); }
        public bool CustomizeRecentProgress { get => customizeRecentProgress; set => SetValue(ref customizeRecentProgress,value); }
        public bool ShowRecentExtraDetails { get => showRecentExtraDetails; set => SetValue(ref showRecentExtraDetails,value); }
        public bool ShowRecentGameName { get => showRecentGameName; set => SetValue(ref showRecentGameName,value); }
        private RecentAchievementGroupOrder recentGroupOrder;
        public RecentAchievementGroupOrder RecentGroupOrder { get => recentGroupOrder; set => SetValue(ref recentGroupOrder,value); }
        private RecentAchievementGrouping recentGrouping;
        public RecentAchievementGrouping RecentGrouping { get => groupByGame ? recentGrouping : RecentAchievementGrouping.None; set { SetValue(ref recentGrouping,value); GroupByGame = value != RecentAchievementGrouping.None; } }
        private bool showGroupProgress = true;
        public bool ShowGroupProgress { get => showGroupProgress; set => SetValue(ref showGroupProgress,value); }
        private string gameNameFilter = "", sourceNameFilter = "", platformNameFilter = "";
        public string GameNameFilter { get => gameNameFilter; set => SetValue(ref gameNameFilter,value ?? ""); }
        public string SourceNameFilter { get => sourceNameFilter; set => SetValue(ref sourceNameFilter,value ?? ""); }
        public string PlatformNameFilter { get => platformNameFilter; set => SetValue(ref platformNameFilter,value ?? ""); }
        private bool detailBold;
        private bool? detailItalic;
        public bool DetailBold { get => detailBold; set => SetValue(ref detailBold,value); }
        public bool DetailItalic { get => detailItalic ?? Italic; set => SetValue(ref detailItalic,(bool?)value); }
        private Dictionary<string,AchievementTextStyle> textStyles = Enum.GetValues(typeof(AchievementTextRole)).Cast<AchievementTextRole>().ToDictionary(role => role.ToString(),role => new AchievementTextStyle());
        public Dictionary<string,AchievementTextStyle> TextStyles { get => textStyles; set {
            var styles = value ?? new Dictionary<string,AchievementTextStyle>();
            foreach (AchievementTextRole role in Enum.GetValues(typeof(AchievementTextRole))) if (!styles.TryGetValue(role.ToString(),out var style) || style == null) styles[role.ToString()] = new AchievementTextStyle();
            SetValue(ref textStyles,styles);
        } }
        private int perGameLimit = 5, recentDays;
        public int PerGameLimit { get => perGameLimit; set => SetValue(ref perGameLimit,Math.Max(0,value)); }
        public int RecentDays { get => recentDays; set => SetValue(ref recentDays,Math.Max(0,value)); }
        private bool groupByGame = true;
        public bool GroupByGame { get => groupByGame; set => SetValue(ref groupByGame,value); }
        private AchievementListFilter listFilter;
        public AchievementListFilter ListFilter { get => listFilter; set => SetValue(ref listFilter,value); }
        private AchievementListOrder listOrder;
        public AchievementListOrder ListOrder { get => listOrder; set => SetValue(ref listOrder,value); }
        private bool showDescription = true, showUnlockDate = true, showUnlockState = true;
        public bool ShowDescription { get => showDescription; set => SetValue(ref showDescription,value); }
        public bool ShowUnlockDate { get => showUnlockDate; set => SetValue(ref showUnlockDate,value); }
        public bool ShowUnlockState { get => showUnlockState; set => SetValue(ref showUnlockState,value); }
        private bool keepLastHoveredGame = true;
        public bool KeepLastHoveredGame { get => keepLastHoveredGame; set => SetValue(ref keepLastHoveredGame,value); }
        private AchievementGoalSource gameSource;
        public AchievementGoalSource GameSource { get => gameSource; set => SetValue(ref gameSource,value); }
        private double targetPercent = 100;
        public double TargetPercent { get => targetPercent; set => SetValue(ref targetPercent,Clamp(value,1,100)); }
        public Guid? ResolveGoalGame(Guid? selected, Guid? hovered) => EffectiveGameSource == AchievementGoalSource.HoveredOrSelectedGame ? hovered ?? selected
            : EffectiveGameSource == AchievementGoalSource.HoveredGame ? hovered : EffectiveGameSource == AchievementGoalSource.SelectedGame ? selected : null;
        [Newtonsoft.Json.JsonIgnore] public AchievementGoalSource EffectiveGameSource => GameSource == AchievementGoalSource.DashboardDefault ? GameFollowDefaults.ToAchievement(GameFollowDefaults.Current.Mode) : GameSource;
        [Newtonsoft.Json.JsonIgnore] public bool EffectiveKeepLastHoveredGame => GameSource == AchievementGoalSource.DashboardDefault ? GameFollowDefaults.Current.KeepLastHovered : KeepLastHoveredGame;
        private AchievementCardLayout layout;
        public AchievementCardLayout Layout { get => layout; set => SetValue(ref layout,value); }
        private AchievementProgressStyle progressStyle;
        public AchievementProgressStyle ProgressStyle { get => progressStyle; set { SetValue(ref progressStyle,value); if (progressLook != null && value != AchievementProgressStyle.None) progressLook.AchievementStyle = StyleFor(value); } }
        // Step 25.4: the full progress look of the cards (shelf styles, fills, animations, colors, text, trophy) and of the
        // Recent achievements group bar. Settings saved before 25.4 get a look made from their old graphic, sizes and colors.
        private Models.ProgressLook progressLook, recentProgressLook;
        public Models.ProgressLook ProgressLook { get => progressLook ?? (progressLook = LegacyCardLook()); set => SetValue(ref progressLook,value ?? LegacyCardLook()); }
        public Models.ProgressLook RecentProgressLook { get => recentProgressLook ?? (recentProgressLook = LegacyRecentLook()); set => SetValue(ref recentProgressLook,value ?? LegacyRecentLook()); }
        /// <summary>Cards show a progress graphic (the old "None" graphic hides it).</summary>
        [Playnite.SDK.Data.DontSerialize,Newtonsoft.Json.JsonIgnore]
        public bool ShowProgressGraphic { get => ProgressStyle != AchievementProgressStyle.None; set { if (value == ShowProgressGraphic) return; SetValue(ref progressStyle,value ? AchievementProgressStyle.Bar : AchievementProgressStyle.None,nameof(ProgressStyle)); NotifyPropertyChanged(nameof(ShowProgressGraphic),!value,value); } }
        private static Models.ShelfAchievementStyle StyleFor(AchievementProgressStyle style) => style == AchievementProgressStyle.Ring ? Models.ShelfAchievementStyle.Ring : style == AchievementProgressStyle.Both ? Models.ShelfAchievementStyle.RingAndBar : Models.ShelfAchievementStyle.BarOnly;
        public const string DefaultCardTemplate = "{unlocked}/{total} ({percent}%)";
        private Models.ProgressLook LegacyCardLook() => new Models.ProgressLook {
            AchievementStyle = StyleFor(ProgressStyle), AchievementHideText = true, AchievementRingSize = RingSize, AchievementRingThickness = Math.Min(BarHeight,RingSize/4),
            AchievementRingPercent = ShowPercent, AchievementBarHeight = Math.Min(24,BarHeight), AchievementCustomColors = true, AchievementBarColor = ProgressColor,
            AchievementTrackColor = TrackColor, AchievementHighlightComplete = true, AchievementCompleteColor = CompleteColor };
        private Models.ProgressLook LegacyRecentLook() => new Models.ProgressLook {
            AchievementStyle = Models.ShelfAchievementStyle.BarOnly, AchievementBarHeight = 2, AchievementCustomColors = CustomizeRecentProgress, AchievementBarColor = ProgressColor,
            AchievementAnimation = Models.ShelfAchievementAnimation.GrowIn, AchievementAnimationMs = 1000 };
        private AchievementGameOrder order;
        public AchievementGameOrder Order { get => order; set => SetValue(ref order,value); }
        private double minimumPercent;
        public double MinimumPercent { get => minimumPercent; set => SetValue(ref minimumPercent,Clamp(value,0,100)); }
        private int maximumRemaining;
        public int MaximumRemaining { get => maximumRemaining; set => SetValue(ref maximumRemaining,Math.Max(0,value)); }
        private int limit = 12;
        public int Limit { get => limit; set => SetValue(ref limit,Math.Max(0,value)); }
        private bool includeHidden, installedOnly, favoritesOnly, includeCompleted = true, showArtwork = true,
            showTitle = true, showCounts = true, showPercent = true, showRemaining = true, bold = true, italic;
        public bool IncludeHidden { get => includeHidden; set => SetValue(ref includeHidden,value); }
        public bool InstalledOnly { get => installedOnly; set => SetValue(ref installedOnly,value); }
        public bool FavoritesOnly { get => favoritesOnly; set => SetValue(ref favoritesOnly,value); }
        public bool IncludeCompleted { get => includeCompleted; set => SetValue(ref includeCompleted,value); }
        public bool ShowArtwork { get => showArtwork; set => SetValue(ref showArtwork,value); }
        public bool ShowTitle { get => showTitle; set => SetValue(ref showTitle,value); }
        public bool ShowCounts { get => showCounts; set => SetValue(ref showCounts,value); }
        public bool ShowPercent { get => showPercent; set => SetValue(ref showPercent,value); }
        public bool ShowRemaining { get => showRemaining; set => SetValue(ref showRemaining,value); }
        public bool Bold { get => bold; set => SetValue(ref bold,value); }
        public bool Italic { get => italic; set => SetValue(ref italic,value); }
        private double titleSize = 18, detailSize = 13, cardWidth = 260, artworkSize = 54, spacing = 8,
            barHeight = 8, ringSize = 64, borderWidth = 1, cornerRadius = 8, padding = 12, backgroundOpacity = .2;
        public double TitleSize { get => titleSize; set => SetValue(ref titleSize,Clamp(value,8,100)); }
        public double DetailSize { get => detailSize; set => SetValue(ref detailSize,Clamp(value,8,100)); }
        public double CardWidth { get => cardWidth; set => SetValue(ref cardWidth,Clamp(value,140,1000)); }
        public double ArtworkSize { get => artworkSize; set => SetValue(ref artworkSize,Clamp(value,20,200)); }
        public double Spacing { get => spacing; set => SetValue(ref spacing,Clamp(value,0,100)); }
        public double BarHeight { get => barHeight; set => SetValue(ref barHeight,Clamp(value,2,50)); }
        public double RingSize { get => ringSize; set => SetValue(ref ringSize,Clamp(value,30,200)); }
        public double BorderWidth { get => borderWidth; set => SetValue(ref borderWidth,Clamp(value,0,20)); }
        public double CornerRadius { get => cornerRadius; set => SetValue(ref cornerRadius,Clamp(value,0,100)); }
        public double Padding { get => padding; set => SetValue(ref padding,Clamp(value,0,100)); }
        public double BackgroundOpacity { get => backgroundOpacity; set => SetValue(ref backgroundOpacity,Clamp(value,0,1)); }
        private TextAlignment alignment;
        public TextAlignment Alignment { get => alignment; set => SetValue(ref alignment,value); }
        private bool customTextColors;
        public bool CustomTextColors { get => customTextColors; set => SetValue(ref customTextColors,value); }
        private string titleColor = "#FFFFFF", detailColor = "#FFFFFF", progressColor = "#42B5F5", completeColor = "#66BB6A",
            trackColor = "#404040", cardColor = "#808080", borderColor = "#606060";
        public string TitleColor { get => titleColor; set => SetValue(ref titleColor,Color(value)); }
        public string DetailColor { get => detailColor; set => SetValue(ref detailColor,Color(value)); }
        public string ProgressColor { get => progressColor; set => SetValue(ref progressColor,Color(value)); }
        public string CompleteColor { get => completeColor; set => SetValue(ref completeColor,Color(value)); }
        public string TrackColor { get => trackColor; set => SetValue(ref trackColor,Color(value)); }
        public string CardColor { get => cardColor; set => SetValue(ref cardColor,Color(value)); }
        public string BorderColor { get => borderColor; set => SetValue(ref borderColor,Color(value)); }
        // Step 25.5: rarity, hidden achievements, points, list groups and the game summary, games filters, card clicks, refresh and goal notifications.
        private bool showRarity, colorByRarity, rarityBorders, showPoints, hideHiddenLocked, showListSummary, notifyGoalReached, showAchievementProgress, showTrophyType;
        /// <summary>Progress inside locked achievements (for example 37/100), drawn with the widget's progress look.</summary>
        public bool ShowAchievementProgress { get => showAchievementProgress; set => SetValue(ref showAchievementProgress,value); }
        /// <summary>The trophy type (bronze, silver, gold, platinum) in the rarity line.</summary>
        public bool ShowTrophyType { get => showTrophyType; set => SetValue(ref showTrophyType,value); }
        public bool ShowRarity { get => showRarity; set => SetValue(ref showRarity,value); }
        public bool ColorByRarity { get => colorByRarity; set => SetValue(ref colorByRarity,value); }
        public bool RarityBorders { get => rarityBorders; set => SetValue(ref rarityBorders,value); }
        public bool ShowPoints { get => showPoints; set => SetValue(ref showPoints,value); }
        public bool HideHiddenLocked { get => hideHiddenLocked; set => SetValue(ref hideHiddenLocked,value); }
        public bool ShowListSummary { get => showListSummary; set => SetValue(ref showListSummary,value); }
        public bool NotifyGoalReached { get => notifyGoalReached; set => SetValue(ref notifyGoalReached,value); }
        private AchievementRarityFormat rarityFormat;
        public AchievementRarityFormat RarityFormat { get => rarityFormat; set => SetValue(ref rarityFormat,value); }
        private AchievementListGrouping listGrouping;
        public AchievementListGrouping ListGrouping { get => listGrouping; set => SetValue(ref listGrouping,value); }
        private AchievementClickAction clickAction;
        public AchievementClickAction ClickAction { get => clickAction; set => SetValue(ref clickAction,value); }
        private double maximumRarity = 100, ultraRareThreshold = 5, rareThreshold = 10, uncommonThreshold = 50;
        /// <summary>Only achievements unlocked by at most this share of players (100 = any; achievements without rarity are hidden below 100).</summary>
        public double MaximumRarity { get => maximumRarity; set => SetValue(ref maximumRarity,Clamp(value,0.1,100)); }
        public double UltraRareThreshold { get => ultraRareThreshold; set => SetValue(ref ultraRareThreshold,Clamp(value,0.1,100)); }
        public double RareThreshold { get => rareThreshold; set => SetValue(ref rareThreshold,Clamp(value,0.1,100)); }
        public double UncommonThreshold { get => uncommonThreshold; set => SetValue(ref uncommonThreshold,Clamp(value,0.1,100)); }
        // Step 25.5: per-level settings (rarity tiers and trophy types): name, color, badge and whether the level is shown.
        private Dictionary<string,AchievementLevelStyle> levelStyles = AchievementLevels.CreateDefaults();
        public Dictionary<string,AchievementLevelStyle> LevelStyles { get => levelStyles; set {
            var styles = value ?? new Dictionary<string,AchievementLevelStyle>();
            foreach (var level in AchievementLevels.All) if (!styles.TryGetValue(level.ToString(),out var style) || style == null) styles[level.ToString()] = AchievementLevels.CreateDefault(level);
            SetValue(ref levelStyles,styles);
        } }
        public AchievementLevelStyle LevelStyle(AchievementLevel level) => LevelStyles.TryGetValue(level.ToString(),out var style) && style != null ? style : (LevelStyles[level.ToString()] = AchievementLevels.CreateDefault(level));
        private AchievementColorSource colorSource;
        /// <summary>Automatic: the trophy type when the achievement has one (bronze and silver differ), otherwise its rarity.</summary>
        public AchievementColorSource ColorSource { get => colorSource; set => SetValue(ref colorSource,value); }
        // The rarity icon and the trophy icon are separate options, like the rarity and trophy type texts.
        private bool showRarityBadge, showTrophyBadge, trophyFromRarity = true;
        /// <summary>Achievements without a trophy type get the trophy matching their rarity (Ultra rare platinum ... Common bronze).</summary>
        public bool TrophyFromRarity { get => trophyFromRarity; set => SetValue(ref trophyFromRarity,value); }
        public bool ShowRarityBadge { get => showRarityBadge; set => SetValue(ref showRarityBadge,value,nameof(ShowRarityBadge),nameof(ShowLevelBadge)); }
        public bool ShowTrophyBadge { get => showTrophyBadge; set => SetValue(ref showTrophyBadge,value,nameof(ShowTrophyBadge),nameof(ShowLevelBadge)); }
        [Playnite.SDK.Data.DontSerialize,Newtonsoft.Json.JsonIgnore] public bool ShowLevelBadge => ShowRarityBadge || ShowTrophyBadge;
        /// <summary>The levels whose icons an achievement shows, in order: rarity first, then the trophy type when it has one.</summary>
        public List<AchievementLevel> BadgeLevels(double? rarity,string trophyType)
        {
            var levels = new List<AchievementLevel>();
            if (ShowRarityBadge) levels.Add(AchievementLevels.FromTier(TierOf(rarity)));
            var trophy = AchievementLevels.FromTrophy(trophyType);
            // Steam and most stores have no trophy types: like Playnite Achievements, the trophy then follows the rarity.
            if (!trophy.HasValue && TrophyFromRarity) trophy = AchievementLevels.TrophyForTier(TierOf(rarity));
            if (ShowTrophyBadge && trophy.HasValue) levels.Add(trophy.Value);
            return levels;
        }
        private double badgeSize = 16;
        public double BadgeSize { get => badgeSize; set => SetValue(ref badgeSize,Clamp(value,8,64)); }
        /// <summary>The level that colors an achievement and picks its badge.</summary>
        public AchievementLevel LevelOf(double? rarity,string trophyType)
        {
            var trophy = AchievementLevels.FromTrophy(trophyType);
            if (ColorSource != AchievementColorSource.Rarity && trophy.HasValue) return trophy.Value;
            return AchievementLevels.FromTier(TierOf(rarity));
        }
        /// <summary>False when the achievement's rarity tier or trophy type is hidden.</summary>
        public bool IsLevelShown(double? rarity,string trophyType)
        {
            var trophy = AchievementLevels.FromTrophy(trophyType);
            return LevelStyle(AchievementLevels.FromTier(TierOf(rarity))).Show && (!trophy.HasValue || LevelStyle(trophy.Value).Show);
        }
        public string LevelName(AchievementLevel level) { var name = LevelStyle(level).Name; return string.IsNullOrWhiteSpace(name) ? AchievementLevels.DefaultName(level) : name.Trim(); }
        // The earlier tier colors, kept for code that uses them; they are the level styles' colors (not saved separately).
        [Playnite.SDK.Data.DontSerialize,Newtonsoft.Json.JsonIgnore] public string UltraRareColor { get => LevelStyle(AchievementLevel.UltraRare).Color; set => LevelStyle(AchievementLevel.UltraRare).Color = value; }
        [Playnite.SDK.Data.DontSerialize,Newtonsoft.Json.JsonIgnore] public string RareColor { get => LevelStyle(AchievementLevel.Rare).Color; set => LevelStyle(AchievementLevel.Rare).Color = value; }
        [Playnite.SDK.Data.DontSerialize,Newtonsoft.Json.JsonIgnore] public string UncommonColor { get => LevelStyle(AchievementLevel.Uncommon).Color; set => LevelStyle(AchievementLevel.Uncommon).Color = value; }
        [Playnite.SDK.Data.DontSerialize,Newtonsoft.Json.JsonIgnore] public string CommonColor { get => LevelStyle(AchievementLevel.Common).Color; set => LevelStyle(AchievementLevel.Common).Color = value; }
        private AchievementDataSource dataSource;
        /// <summary>Step 25.5: where this widget reads its achievements.</summary>
        public AchievementDataSource DataSource { get => dataSource; set => SetValue(ref dataSource,value); }
        private int columnsPerRow;
        /// <summary>Cards or rows side by side (0 = automatic: cards wrap by Card width, rows stack); they stretch to fill the width.</summary>
        public int ColumnsPerRow { get => columnsPerRow; set => SetValue(ref columnsPerRow,Math.Max(0,Math.Min(12,value))); }
        // Step 25.5: the widget refreshes when it appears, when the achievement extension saves and when a game closes; checking
        // every N seconds is optional (off by default).
        private bool periodicRefresh, refreshOnGameClosed = true;
        public bool PeriodicRefresh { get => periodicRefresh; set => SetValue(ref periodicRefresh,value); }
        public bool RefreshOnGameClosed { get => refreshOnGameClosed; set => SetValue(ref refreshOnGameClosed,value); }
        private int minimumTotal, refreshSeconds = 60;
        /// <summary>Games with fewer achievements are left out (0 = any).</summary>
        public int MinimumTotal { get => minimumTotal; set => SetValue(ref minimumTotal,Math.Max(0,value)); }
        public int RefreshSeconds { get => refreshSeconds; set => SetValue(ref refreshSeconds,Math.Max(5,Math.Min(3600,value))); }
        public AchievementRarityTier TierOf(double? percent) => !percent.HasValue || percent.Value <= 0 ? AchievementRarityTier.Unknown
            : percent.Value <= UltraRareThreshold ? AchievementRarityTier.UltraRare : percent.Value <= RareThreshold ? AchievementRarityTier.Rare
            : percent.Value <= UncommonThreshold ? AchievementRarityTier.Uncommon : AchievementRarityTier.Common;
        public string TierColor(AchievementRarityTier tier) => LevelStyle(AchievementLevels.FromTier(tier)).Color;
        public string LevelColor(double? rarity,string trophyType) => LevelStyle(LevelOf(rarity,trophyType)).Color;
        public static string TierName(AchievementRarityTier tier) => tier == AchievementRarityTier.UltraRare ? "Ultra rare" : tier == AchievementRarityTier.Unknown ? "Unknown rarity" : tier.ToString();
        /// <summary>The rarity and points line of an achievement, or an empty string when there is nothing to show.</summary>
        public string RarityText(double? percent,int? points,string trophyType = null)
        {
            var parts = new List<string>();
            if (ShowTrophyType && !string.IsNullOrWhiteSpace(trophyType)) { var trophy = AchievementLevels.FromTrophy(trophyType);
                parts.Add(trophy.HasValue ? LevelName(trophy.Value) : System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(trophyType.Trim().ToLowerInvariant())); }
            if (ShowRarity && percent.HasValue && percent.Value > 0) {
                var value = percent.Value.ToString(percent.Value < 1 ? "0.##" : "0.#",System.Globalization.CultureInfo.CurrentCulture) + "%";
                var tier = LevelName(AchievementLevels.FromTier(TierOf(percent)));
                parts.Add(RarityFormat == AchievementRarityFormat.Percent ? value : RarityFormat == AchievementRarityFormat.Tier ? tier : tier + ", " + value);
            }
            if (ShowPoints && points.HasValue && points.Value > 0) parts.Add(points.Value + " pts");
            return string.Join("  ·  ",parts);
        }
        private ObservableCollection<AchievementGoal> goals = new ObservableCollection<AchievementGoal>();
        public ObservableCollection<AchievementGoal> Goals { get => goals; set => SetValue(ref goals,value ?? new ObservableCollection<AchievementGoal>()); }
        private static double Clamp(double n,double min,double max) => double.IsNaN(n) || double.IsInfinity(n) ? min : Math.Max(min,Math.Min(max,n));
        private static string Color(string value) { try { return ((System.Windows.Media.Color)ColorConverter.ConvertFromString(value)).ToString(); } catch { return "#FFFFFF"; } }
        private static void MigrateLayout(Models.Layout.GridNode layout,int total,int perGame)
        {
            if (layout == null) return;
            foreach (var node in layout.Enumerate()) node.ViewProperties?.MigrateRecentAchievementSettings(total,perGame);
        }
        public static void MigrateLegacy(LandingPageSettings settings)
        {
            if (settings == null) return;
            MigrateLayout(settings.GridLayout,settings.MaxNumberRecentAchievements,settings.MaxNumberRecentAchievementsPerGame);
            if (settings.DashboardPages != null) foreach (var page in settings.DashboardPages)
                MigrateLayout(page?.Layout,settings.MaxNumberRecentAchievements,settings.MaxNumberRecentAchievementsPerGame);
            if (settings.GridNodePresets != null) foreach (var preset in settings.GridNodePresets)
                MigrateLayout(preset?.Node,settings.MaxNumberRecentAchievements,settings.MaxNumberRecentAchievementsPerGame);
            if (settings.DashboardProfiles != null) foreach (var profile in settings.DashboardProfiles)
                MigrateLegacySnapshot(profile?.Snapshot,settings.MaxNumberRecentAchievements,settings.MaxNumberRecentAchievementsPerGame);
        }
        public static void MigrateLegacySnapshot(Models.DashboardSnapshot snapshot,int total = 20,int perGame = 5)
        {
            if (snapshot?.Pages == null) return;
            if (snapshot.SharedSettings != null) {
                if (snapshot.SharedSettings.TryGetValue("MaxNumberRecentAchievements",out var count) && count.Type == Newtonsoft.Json.Linq.JTokenType.Integer) total = count.ToObject<int>();
                if (snapshot.SharedSettings.TryGetValue("MaxNumberRecentAchievementsPerGame",out count) && count.Type == Newtonsoft.Json.Linq.JTokenType.Integer) perGame = count.ToObject<int>();
            }
            foreach (var page in snapshot.Pages) MigrateLayout(page?.Layout,total,perGame);
        }
        public static bool IsWidget(string id) => id == "AchievementProgress" || id == "AchievementFinishNext" || id == "AchievementGoals" || id == "GameAchievementList" || id == "RecentAchivements";
        public static AchievementWidgetSettings Create(string id)
        {
            var settings = CreateBase(id);
            // Step 25.5: a new Game achievements list shows text with its bars (the summary and the progress inside achievements, 9/10).
            if (id == "GameAchievementList") { settings.ProgressLook.AchievementStyle = Models.ShelfAchievementStyle.TextAndBar; settings.ProgressLook.AchievementHideText = false; }
            return settings;
        }
        private static AchievementWidgetSettings CreateBase(string id) => new AchievementWidgetSettings {
            ArtworkSize = id == "RecentAchivements" ? 35 : 54,
            GameSource = id == "GameAchievementList" ? AchievementGoalSource.HoveredOrSelectedGame : AchievementGoalSource.PinnedGames,
            Limit = id == "GameAchievementList" ? 0 : id == "RecentAchivements" ? 20 : 12,
            ListOrder = id == "RecentAchivements" ? AchievementListOrder.RecentUnlock : AchievementListOrder.ProviderOrder,
            Layout = id == "AchievementProgress" ? AchievementCardLayout.Cards : AchievementCardLayout.Rows,
            ProgressStyle = id == "AchievementProgress" ? AchievementProgressStyle.Ring : AchievementProgressStyle.Bar,
            IncludeCompleted = id != "AchievementFinishNext", Order = id == "AchievementFinishNext" ? AchievementGameOrder.RemainingAscending : AchievementGameOrder.ProgressDescending };
    }
}
