using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using LandingPage.Converters;
using LandingPage.Settings;

namespace LandingPage.Models
{
    // Step 25.4: custom periods. The list lives in the StartPage settings (shared by every statistics widget and chart, kept in
    // dashboard profiles); widgets pick periods from it and can add or delete entries from their own settings.
    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum StatisticsPeriodKind
    {
        [Description("Last N days")] LastDays,
        [Description("Last N weeks")] LastWeeks,
        [Description("Last N months")] LastMonths,
        [Description("Last N years")] LastYears,
        [Description("Since a date")] SinceDate,
        [Description("Between two dates")] DateRange,
        [Description("This calendar week, month or year plus the N before it")] CalendarPeriods
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum StatisticsCalendarUnit
    {
        [Description("Weeks")] Week,
        [Description("Months")] Month,
        [Description("Years")] Year
    }

    public sealed class StatisticsPeriod : ObservableObjectExt
    {
        private Guid id = Guid.NewGuid();
        public Guid Id { get => id; set => SetValue(ref id, value == Guid.Empty ? Guid.NewGuid() : value); }
        private string name = "Custom period";
        public string Name { get => name; set => SetValue(ref name, string.IsNullOrWhiteSpace(value) ? "Custom period" : value); }
        private StatisticsPeriodKind kind = StatisticsPeriodKind.LastDays;
        public StatisticsPeriodKind Kind { get => kind; set => SetValue(ref kind, value); }
        private int amount = 14;
        /// <summary>N for the "last N" and calendar kinds.</summary>
        public int Amount { get => amount; set => SetValue(ref amount, Math.Max(0, Math.Min(3650, value))); }
        private StatisticsCalendarUnit unit = StatisticsCalendarUnit.Month;
        public StatisticsCalendarUnit Unit { get => unit; set => SetValue(ref unit, value); }
        private DateTime from = DateTime.Today.AddMonths(-1), to = DateTime.Today;
        public DateTime From { get => from; set => SetValue(ref from, value.Date); }
        /// <summary>Last day included (between two dates).</summary>
        public DateTime To { get => to; set => SetValue(ref to, value.Date); }

        /// <summary>The period in local time: [start, end). Ends now unless it is a fixed range that ended earlier.</summary>
        public void Resolve(DateTime now, DayOfWeek weekStartsOn, out DateTime start, out DateTime end)
        {
            end = now;
            switch (Kind)
            {
                case StatisticsPeriodKind.LastWeeks: start = now.AddDays(-7 * Math.Max(1, Amount)); break;
                case StatisticsPeriodKind.LastMonths: start = now.AddMonths(-Math.Max(1, Amount)); break;
                case StatisticsPeriodKind.LastYears: start = now.AddYears(-Math.Max(1, Amount)); break;
                case StatisticsPeriodKind.SinceDate: start = From; break;
                case StatisticsPeriodKind.DateRange:
                    start = From <= To ? From : To; var last = (From <= To ? To : From).AddDays(1);
                    if (last < end) end = last; break;
                case StatisticsPeriodKind.CalendarPeriods:
                    var current = Unit == StatisticsCalendarUnit.Week ? PeriodPlaytime.WeekStart(now.Date, weekStartsOn)
                        : Unit == StatisticsCalendarUnit.Year ? new DateTime(now.Year, 1, 1) : new DateTime(now.Year, now.Month, 1);
                    start = Unit == StatisticsCalendarUnit.Week ? current.AddDays(-7 * Amount) : Unit == StatisticsCalendarUnit.Year ? current.AddYears(-Amount) : current.AddMonths(-Amount); break;
                default: start = now.AddDays(-Math.Max(1, Amount)); break;
            }
            if (start > end) start = end;
        }

        /// <summary>The same length right before the period (for comparisons).</summary>
        public static void Previous(DateTime start, DateTime end, out DateTime previousStart, out DateTime previousEnd)
        { previousEnd = start; previousStart = start - (end - start); }

        public string Describe(DateTime now, DayOfWeek weekStartsOn)
        {
            Resolve(now, weekStartsOn, out var start, out var end);
            return start.ToString("d", Utils.DisplayCulture.Current) + " \u2013 " + (end >= now ? "now" : end.AddDays(-1).ToString("d", Utils.DisplayCulture.Current));
        }

        public static List<StatisticsPeriod> Defaults() => new List<StatisticsPeriod>
        {
            new StatisticsPeriod { Name = "Last 14 days", Kind = StatisticsPeriodKind.LastDays, Amount = 14 },
            new StatisticsPeriod { Name = "Last 3 months", Kind = StatisticsPeriodKind.LastMonths, Amount = 3 },
            new StatisticsPeriod { Name = "Last 6 months", Kind = StatisticsPeriodKind.LastMonths, Amount = 6 }
        };

        /// <summary>The shared list in the StartPage settings (empty when the plugin is not loaded, as in tests).</summary>
        public static System.Collections.ObjectModel.ObservableCollection<StatisticsPeriod> Shared
            => LandingPageExtension.Instance?.SettingsViewModel?.Settings?.StatisticsPeriods ?? fallback;
        private static readonly System.Collections.ObjectModel.ObservableCollection<StatisticsPeriod> fallback = new System.Collections.ObjectModel.ObservableCollection<StatisticsPeriod>(Defaults());
        public static StatisticsPeriod Find(Guid id) => Shared.FirstOrDefault(period => period != null && period.Id == id);
    }

    /// <summary>What a custom-period counter shows.</summary>
    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum CustomPeriodMeasure
    {
        [Description("Playtime")] Playtime,
        [Description("Games played")] GamesPlayed,
        [Description("Sessions")] Sessions,
        [Description("Days played")] DaysPlayed,
        [Description("Average playtime per day")] AveragePerDay,
        [Description("Achievements unlocked")] Achievements,
        [Description("Days with unlocks")] AchievementDays,
        [Description("Games with unlocks")] AchievementGames
    }

    /// <summary>A counter for a custom period, with its own colors, position and goal.</summary>
    public sealed class CustomPeriodCounter : ObservableObjectExt
    {
        private Guid periodId;
        public Guid PeriodId { get => periodId; set { SetValue(ref periodId, value); NotifyPropertyChanged(nameof(Title), null, null); } }
        private CustomPeriodMeasure measure;
        public CustomPeriodMeasure Measure { get => measure; set { SetValue(ref measure, value); NotifyPropertyChanged(nameof(Title), null, null); } }
        private bool enabled = true;
        public bool Enabled { get => enabled; set => SetValue(ref enabled, value); }
        private string label = string.Empty;
        /// <summary>Empty = "Playtime (Last 14 days)".</summary>
        public string Label { get => label; set { SetValue(ref label, value ?? string.Empty); NotifyPropertyChanged(nameof(Title), null, null); } }
        private CounterPlacement placement = new CounterPlacement();
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public CounterPlacement Placement { get => placement; set => SetValue(ref placement, value ?? new CounterPlacement()); }
        [Playnite.SDK.Data.DontSerialize, Newtonsoft.Json.JsonIgnore]
        public bool IsAchievement => Measure >= CustomPeriodMeasure.Achievements;
        [Playnite.SDK.Data.DontSerialize, Newtonsoft.Json.JsonIgnore]
        public bool IsTime => Measure == CustomPeriodMeasure.Playtime || Measure == CustomPeriodMeasure.AveragePerDay;
        [Playnite.SDK.Data.DontSerialize, Newtonsoft.Json.JsonIgnore]
        public string Title => DisplayLabel();
        public string DisplayLabel()
        {
            if (!string.IsNullOrWhiteSpace(Label)) return Label;
            var period = StatisticsPeriod.Find(PeriodId)?.Name ?? "missing period";
            var measureName = typeof(CustomPeriodMeasure).GetField(Measure.ToString())?.GetCustomAttributes(typeof(DescriptionAttribute), false).OfType<DescriptionAttribute>().FirstOrDefault()?.Description ?? Measure.ToString();
            return measureName + " (" + period + ")";
        }
    }

    /// <summary>Totals of recorded sessions and dated unlocks inside a time range.</summary>
    public sealed class RangeTotals
    {
        public decimal Seconds { get; internal set; }
        public int Sessions { get; internal set; }
        public HashSet<Guid> Games { get; } = new HashSet<Guid>();
        public HashSet<DateTime> Days { get; } = new HashSet<DateTime>();
        public Dictionary<Guid, decimal> GameSeconds { get; } = new Dictionary<Guid, decimal>();
        public int Achievements { get; internal set; }
        public HashSet<DateTime> AchievementDays { get; } = new HashSet<DateTime>();
        public Dictionary<Guid, int> GameAchievements { get; } = new Dictionary<Guid, int>();
        public double SpanDays { get; internal set; }

        /// <param name="sessions">Recorded sessions (may be null).</param>
        /// <param name="unlocks">(game, name, unlock time UTC) (may be null).</param>
        public static RangeTotals Calculate(IEnumerable<PeriodSession> sessions, IEnumerable<Tuple<Guid, string, DateTime>> unlocks, DateTime startLocal, DateTime endLocal, DateTime now)
        {
            var result = new RangeTotals { SpanDays = Math.Max(1, Math.Ceiling((endLocal - startLocal).TotalDays)) };
            var lower = DateTime.SpecifyKind(startLocal, DateTimeKind.Local).ToUniversalTime();
            var upper = DateTime.SpecifyKind(endLocal, DateTimeKind.Local).ToUniversalTime(); var nowUtc = now.ToUniversalTime();
            if (upper > nowUtc) upper = nowUtc;
            foreach (var session in sessions ?? Enumerable.Empty<PeriodSession>())
            {
                if (session == null || session.DateSession == DateTime.MinValue || session.ElapsedSeconds == 0) continue;
                var start = session.DateSession.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(session.DateSession, DateTimeKind.Utc) : session.DateSession.ToUniversalTime();
                var finish = start.AddSeconds(session.ElapsedSeconds);
                var from = start < lower ? lower : start; var to = finish > upper ? upper : finish;
                if (to <= from) continue;
                var seconds = (decimal)(to - from).TotalSeconds;
                result.Seconds += seconds; result.Sessions++;
                if (session.GameId != Guid.Empty) { result.Games.Add(session.GameId); result.GameSeconds.TryGetValue(session.GameId, out var time); result.GameSeconds[session.GameId] = time + seconds; }
                for (var day = from.ToLocalTime().Date; day <= to.AddTicks(-1).ToLocalTime().Date; day = day.AddDays(1)) result.Days.Add(day);
            }
            foreach (var unlock in unlocks ?? Enumerable.Empty<Tuple<Guid, string, DateTime>>())
            {
                if (unlock == null || unlock.Item3 == DateTime.MinValue) continue;
                var time = AchievementStatistics.ToLocal(unlock.Item3);
                if (time < startLocal || time >= endLocal || time > now) continue;
                result.Achievements++; result.AchievementDays.Add(time.Date);
                result.GameAchievements.TryGetValue(unlock.Item1, out var count); result.GameAchievements[unlock.Item1] = count + 1;
            }
            return result;
        }

        /// <summary>The value of a custom counter: seconds for playtime measures, otherwise a count.</summary>
        public decimal Value(CustomPeriodMeasure measure)
        {
            switch (measure)
            {
                case CustomPeriodMeasure.GamesPlayed: return Games.Count;
                case CustomPeriodMeasure.Sessions: return Sessions;
                case CustomPeriodMeasure.DaysPlayed: return Days.Count;
                case CustomPeriodMeasure.AveragePerDay: return Seconds / (decimal)SpanDays;
                case CustomPeriodMeasure.Achievements: return Achievements;
                case CustomPeriodMeasure.AchievementDays: return AchievementDays.Count;
                case CustomPeriodMeasure.AchievementGames: return GameAchievements.Count;
                default: return Seconds;
            }
        }
    }
}
