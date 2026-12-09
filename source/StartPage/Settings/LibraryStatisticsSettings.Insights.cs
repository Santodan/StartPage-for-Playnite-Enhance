using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using LandingPage.Models;
using LandingPage.Converters;

namespace LandingPage.Settings
{
    // Step 25.4: comparisons, goals, number formats and time-based charts.
    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum StatisticsComparison
    {
        [Description("Off")] Off,
        [Description("Same point in the previous period")] ToDate,
        [Description("Whole previous period")] WholePeriod
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum StatisticsComparisonFormat
    {
        [Description("Difference and percent (+1.5 h, +25%)")] DifferenceAndPercent,
        [Description("Difference (+1.5 h)")] Difference,
        [Description("Percent (+25%)")] Percent,
        [Description("Previous value (last week: 6 h)")] PreviousValue
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum StatisticsChartPeriod
    {
        [Description("All time")] AllTime,
        [Description("Today")] Today,
        [Description("Yesterday")] Yesterday,
        [Description("This week")] ThisWeek,
        [Description("Last week")] LastWeek,
        [Description("This month")] ThisMonth,
        [Description("Last month")] LastMonth,
        [Description("This year")] ThisYear,
        [Description("Last year")] LastYear,
        [Description("Last 7 days")] Last7Days,
        [Description("Last 30 days")] Last30Days,
        [Description("A custom period")] Custom
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum StatisticsTimeBucket
    {
        [Description("Days")] Day,
        [Description("Weeks")] Week,
        [Description("Months")] Month,
        [Description("Years")] Year
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum StatisticsChartSort
    {
        [Description("Largest first")] ValueDescending,
        [Description("Smallest first")] ValueAscending,
        [Description("By name")] Name
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum StatisticsChartLabelContent
    {
        [Description("Name, value and percent")] NameValuePercent,
        [Description("Name and value")] NameValue,
        [Description("Name and percent")] NamePercent,
        [Description("Value only")] Value,
        [Description("Percent only")] Percent,
        [Description("Name only")] Name
    }

    public partial class LibraryStatisticsSettings
    {
        private AchievementDataSource achievementDataSource;
        /// <summary>Step 25.5: where the achievement counters and charts read their data.</summary>
        public AchievementDataSource AchievementDataSource { get => achievementDataSource; set => SetValue(ref achievementDataSource,value); }
        internal static readonly StatisticsCounter[] PeriodCounterIds =
        {
            StatisticsCounter.Yesterday, StatisticsCounter.LastWeek, StatisticsCounter.LastMonth, StatisticsCounter.LastYear,
            StatisticsCounter.Last7Days, StatisticsCounter.Last30Days, StatisticsCounter.GamesPlayedWeek, StatisticsCounter.GamesPlayedMonth,
            StatisticsCounter.SessionsWeek, StatisticsCounter.SessionsMonth, StatisticsCounter.DaysPlayedMonth, StatisticsCounter.DaysPlayedYear,
            StatisticsCounter.CurrentStreak, StatisticsCounter.LongestStreak
        };
        public static bool IsPeriodCounter(StatisticsCounter counter)
            => counter == StatisticsCounter.Today || counter == StatisticsCounter.Week || counter == StatisticsCounter.Month || counter == StatisticsCounter.Year || PeriodCounterIds.Contains(counter);
        public static bool IsTimeBreakdown(StatisticsBreakdown breakdown)
            => breakdown == StatisticsBreakdown.AddedOverTime || breakdown == StatisticsBreakdown.PlaytimeOverTime || breakdown == StatisticsBreakdown.ReleaseYears || breakdown == StatisticsBreakdown.AchievementsOverTime;
        public static bool IsAchievementBreakdown(StatisticsBreakdown breakdown) => breakdown >= StatisticsBreakdown.AchievementsOverTime && breakdown <= StatisticsBreakdown.AchievementsByGame;
        /// <summary>Breakdowns that can be limited to a period (recorded sessions in the period instead of lifetime playtime).</summary>
        public static bool SupportsChartPeriod(StatisticsBreakdown breakdown)
            => breakdown != StatisticsBreakdown.AddedOverTime && breakdown != StatisticsBreakdown.PlaytimeOverTime && breakdown != StatisticsBreakdown.AchievementsOverTime
            && breakdown != StatisticsBreakdown.ReleaseYears && breakdown != StatisticsBreakdown.AchievementStatus && breakdown != StatisticsBreakdown.AchievementCompletionRanges;

        // Step 25.4: counters for custom periods (the periods themselves are shared in the StartPage settings).
        private ObservableCollection<CustomPeriodCounter> customCounters = new ObservableCollection<CustomPeriodCounter>();
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public ObservableCollection<CustomPeriodCounter> CustomCounters { get => customCounters; set => SetValue(ref customCounters, value == null ? new ObservableCollection<CustomPeriodCounter>() : new ObservableCollection<CustomPeriodCounter>(value.Where(item => item != null))); }
        // The period a chart covers (sessions/unlocks in that period instead of lifetime totals).
        private StatisticsChartPeriod chartPeriod;
        public StatisticsChartPeriod ChartPeriod { get => chartPeriod; set => SetValue(ref chartPeriod, value); }
        private Guid chartPeriodId;
        public Guid ChartPeriodId { get => chartPeriodId; set => SetValue(ref chartPeriodId, value); }

        private ObservableCollection<StatisticCounterOption> periodCounters = new ObservableCollection<StatisticCounterOption>(PeriodCounterIds.Select(counter => new StatisticCounterOption { Counter = counter }));
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public ObservableCollection<StatisticCounterOption> PeriodCounters { get => periodCounters; set => SetValue(ref periodCounters, value ?? new ObservableCollection<StatisticCounterOption>()); }
        public void EnsurePeriodCounters()
        {
            foreach (var counter in AchievementCounterIds)
                if (!AchievementCounters.Any(item => item != null && item.Counter == counter)) AchievementCounters.Add(new StatisticCounterOption { Counter = counter });
            foreach (var counter in PeriodCounterIds)
                if (!PeriodCounters.Any(item => item != null && item.Counter == counter)) PeriodCounters.Add(new StatisticCounterOption { Counter = counter });
        }
        // Step 25.4: achievement counters (selected achievement provider): lifetime totals and unlocks per period.
        internal static readonly StatisticsCounter[] AchievementCounterIds = Enum.GetValues(typeof(StatisticsCounter)).Cast<StatisticsCounter>()
            .Where(counter => counter >= StatisticsCounter.AchievementsUnlocked && counter <= StatisticsCounter.LatestAchievement).ToArray();
        public static bool IsAchievementCounter(StatisticsCounter counter) => counter >= StatisticsCounter.AchievementsUnlocked && counter <= StatisticsCounter.LatestAchievement;
        public static bool IsAchievementPeriod(StatisticsCounter counter) => counter >= StatisticsCounter.AchievementsToday && counter <= StatisticsCounter.LatestAchievement;
        private ObservableCollection<StatisticCounterOption> achievementCounters = new ObservableCollection<StatisticCounterOption>(AchievementCounterIds.Select(counter => new StatisticCounterOption { Counter = counter }));
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public ObservableCollection<StatisticCounterOption> AchievementCounters { get => achievementCounters; set => SetValue(ref achievementCounters, value ?? new ObservableCollection<StatisticCounterOption>()); }
        [Playnite.SDK.Data.DontSerialize, Newtonsoft.Json.JsonIgnore]
        public bool NeedsAchievements => AchievementCounters.Any(item => item != null && item.Enabled) || CustomCounters.Any(item => item != null && item.Enabled && item.IsAchievement);
        [Playnite.SDK.Data.DontSerialize, Newtonsoft.Json.JsonIgnore]
        public bool NeedsAchievementDates => AchievementCounters.Any(item => item != null && item.Enabled && IsAchievementPeriod(item.Counter)) || CustomCounters.Any(item => item != null && item.Enabled && item.IsAchievement);

        [Playnite.SDK.Data.DontSerialize, Newtonsoft.Json.JsonIgnore]
        public bool NeedsSessionHistory => ShowTodayPlaytime || ShowWeekPlaytime || ShowMonthPlaytime || ShowYearPlaytime || PeriodCounters.Any(item => item != null && item.Enabled)
            || CustomCounters.Any(item => item != null && item.Enabled && !item.IsAchievement);

        // Counter values
        private ShelfPlaytimeFormat playtimeFormat = ShelfPlaytimeFormat.DecimalHours;
        public ShelfPlaytimeFormat PlaytimeFormat { get => playtimeFormat; set => SetValue(ref playtimeFormat, value); }

        // Comparison with the previous period
        private StatisticsComparison comparison;
        private StatisticsComparisonFormat comparisonFormat;
        private bool showComparisonPeriod = true, colorComparison = true;
        private string comparisonUpColor = "#66BB6A", comparisonDownColor = "#EF5350";
        private double comparisonSize = 0;
        public StatisticsComparison Comparison { get => comparison; set => SetValue(ref comparison, value); }
        public StatisticsComparisonFormat ComparisonFormat { get => comparisonFormat; set => SetValue(ref comparisonFormat, value); }
        public bool ShowComparisonPeriod { get => showComparisonPeriod; set => SetValue(ref showComparisonPeriod, value); }
        public bool ColorComparison { get => colorComparison; set => SetValue(ref colorComparison, value); }
        public string ComparisonUpColor { get => comparisonUpColor; set => SetValue(ref comparisonUpColor, SafeColor(value, "#66BB6A")); }
        public string ComparisonDownColor { get => comparisonDownColor; set => SetValue(ref comparisonDownColor, SafeColor(value, "#EF5350")); }
        /// <summary>0 = the label size.</summary>
        public double ComparisonSize { get => comparisonSize; set => SetValue(ref comparisonSize, Clamp(value, 0, 100)); }

        // Goals: one progress look for every goal (step 25.4), with every option of the shelf's achievement progress.
        public const string DefaultGoalTemplate = "{value} of {goal} ({percent}%)";
        public static readonly string DefaultGoalCompleteTemplate = "\u2713 Goal reached ({goal})";
        public static ProgressLook DefaultGoalLook() => new ProgressLook { AchievementStyle = ShelfAchievementStyle.TextAndBar, AchievementBarHeight = 6, AchievementBarCornerRadius = 3,
            AchievementTextTemplate = DefaultGoalTemplate, AchievementCompleteTemplate = DefaultGoalCompleteTemplate };
        private ProgressLook goalLook = DefaultGoalLook();
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public ProgressLook GoalLook { get => goalLook; set => SetValue(ref goalLook, value ?? DefaultGoalLook()); }
        private string chartGoalColor = "#66BB6A";
        public string ChartGoalColor { get => chartGoalColor; set => SetValue(ref chartGoalColor, SafeColor(value, "#66BB6A")); }

        // Charts over time
        private StatisticsTimeBucket timeBucket = StatisticsTimeBucket.Month;
        private int timeBucketCount = 12;
        public StatisticsTimeBucket TimeBucket { get => timeBucket; set => SetValue(ref timeBucket, value); }
        public int TimeBucketCount { get => timeBucketCount; set => SetValue(ref timeBucketCount, Math.Max(1, Math.Min(366, value))); }

        // Chart data and labels
        private StatisticsChartSort chartSort;
        private StatisticsChartLabelContent labelContent;
        private bool combineOtherGroups = true;
        public StatisticsChartSort ChartSort { get => chartSort; set => SetValue(ref chartSort, value); }
        public StatisticsChartLabelContent LabelContent { get => labelContent; set => SetValue(ref labelContent, value); }
        public bool CombineOtherGroups { get => combineOtherGroups; set => SetValue(ref combineOtherGroups, value); }

        // Reference lines (bar, line and area charts)
        private bool showTrendLine, showAverageLine, lineSmoothing = true, showLinePoints = true, showCenterTotal;
        private double chartGoal, areaOpacity = 0.35, lineThickness = 2;
        private string centerLabel = string.Empty;
        public bool ShowTrendLine { get => showTrendLine; set => SetValue(ref showTrendLine, value); }
        public bool ShowAverageLine { get => showAverageLine; set => SetValue(ref showAverageLine, value); }
        /// <summary>Goal line in the chart's unit (hours for playtime, games otherwise). 0 = none.</summary>
        public double ChartGoal { get => chartGoal; set => SetValue(ref chartGoal, Clamp(value, 0, 1000000)); }
        public bool LineSmoothing { get => lineSmoothing; set => SetValue(ref lineSmoothing, value); }
        public bool ShowLinePoints { get => showLinePoints; set => SetValue(ref showLinePoints, value); }
        public double AreaOpacity { get => areaOpacity; set => SetValue(ref areaOpacity, Clamp(value, 0, 1)); }
        public double LineThickness { get => lineThickness; set => SetValue(ref lineThickness, Clamp(value, 0.5, 12)); }
        public bool ShowCenterTotal { get => showCenterTotal; set => SetValue(ref showCenterTotal, value); }
        /// <summary>Text under the doughnut total; blank = "Games" or "Hours".</summary>
        public string CenterLabel { get => centerLabel; set => SetValue(ref centerLabel, value ?? string.Empty); }

        private static string SafeColor(string value, string fallback)
        {
            try { return ((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(value ?? string.Empty)).ToString(); }
            catch { return fallback; }
        }
    }
}
