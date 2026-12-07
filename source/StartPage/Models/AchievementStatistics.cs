using System;
using System.Collections.Generic;
using System.Linq;

namespace LandingPage.Models
{
    /// <summary>
    /// Step 25.4: achievement counters for the Library statistics widget, from the selected achievement provider
    /// (SuccessStory or Playnite Achievements): lifetime totals per game and unlocks per local calendar period.
    /// </summary>
    public sealed class AchievementStatistics
    {
        public int Unlocked { get; private set; }
        public int Total { get; private set; }
        public int Remaining => Math.Max(0, Total - Unlocked);
        public double CompletionPercent => Total == 0 ? 0 : 100d * Unlocked / Total;
        public int GamesWithAchievements { get; private set; }
        public int PerfectGames { get; private set; }
        public int StartedGames { get; private set; }
        public double AverageGamePercent { get; private set; }
        /// <summary>Unlocks with a date (period counters need them).</summary>
        public int DatedUnlocks { get; private set; }
        public int Today { get; private set; }
        public int Yesterday { get; private set; }
        public int YesterdayToDate { get; private set; }
        public int Week { get; private set; }
        public int LastWeek { get; private set; }
        public int LastWeekToDate { get; private set; }
        public int Month { get; private set; }
        public int LastMonth { get; private set; }
        public int LastMonthToDate { get; private set; }
        public int Year { get; private set; }
        public int LastYear { get; private set; }
        public int LastYearToDate { get; private set; }
        public int Last7Days { get; private set; }
        public int Last30Days { get; private set; }
        public int Previous7Days { get; private set; }
        public int Previous30Days { get; private set; }
        public int DaysWithUnlocksMonth { get; private set; }
        public string LatestName { get; private set; }
        public Guid LatestGameId { get; private set; }
        public DateTime? LatestOn { get; private set; }

        /// <summary>Unlock times are UTC unless marked local (both providers store UTC).</summary>
        public static DateTime ToLocal(DateTime value) => value.Kind == DateTimeKind.Local ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc).ToLocalTime();

        /// <param name="games">(game, unlocked, total) for every game with achievement data.</param>
        /// <param name="unlocks">(game, achievement name, unlock time) for unlocked achievements; may be null.</param>
        /// <param name="included">Games in the widget's scope (hidden/installed filters); null = all.</param>
        public static AchievementStatistics Calculate(IEnumerable<Tuple<Guid, int, int>> games, IEnumerable<Tuple<Guid, string, DateTime>> unlocks,
            ICollection<Guid> included, DateTime now, DayOfWeek weekStartsOn)
        {
            var result = new AchievementStatistics();
            var percents = new List<double>();
            foreach (var game in games ?? Enumerable.Empty<Tuple<Guid, int, int>>())
            {
                if (game == null || game.Item3 <= 0 || (included != null && !included.Contains(game.Item1))) continue;
                var unlocked = Math.Max(0, Math.Min(game.Item2, game.Item3));
                result.GamesWithAchievements++; result.Unlocked += unlocked; result.Total += game.Item3;
                if (unlocked >= game.Item3) result.PerfectGames++; else if (unlocked > 0) result.StartedGames++;
                percents.Add(100d * unlocked / game.Item3);
            }
            result.AverageGamePercent = percents.Count == 0 ? 0 : percents.Average();

            var day = now.Date; var week = PeriodPlaytime.WeekStart(day, weekStartsOn);
            var month = new DateTime(now.Year, now.Month, 1); var year = new DateTime(now.Year, 1, 1);
            Func<DateTime, DateTime, DateTime, DateTime> toDate = (previousStart, currentStart, previousEnd) => { var cut = previousStart + (now - currentStart); return cut < previousEnd ? cut : previousEnd; };
            var yesterday = day.AddDays(-1); var lastWeek = week.AddDays(-7); var lastMonth = month.AddMonths(-1); var lastYear = year.AddYears(-1);
            var yesterdayCut = toDate(yesterday, day, day); var lastWeekCut = toDate(lastWeek, week, week);
            var lastMonthCut = toDate(lastMonth, month, month); var lastYearCut = toDate(lastYear, year, year);
            var last7 = now.AddDays(-7); var last30 = now.AddDays(-30); var previous7 = now.AddDays(-14); var previous30 = now.AddDays(-60);
            var days = new HashSet<DateTime>();
            Func<DateTime, DateTime, DateTime, bool> within = (time, from, to) => time >= from && time < to;
            foreach (var unlock in unlocks ?? Enumerable.Empty<Tuple<Guid, string, DateTime>>())
            {
                if (unlock == null || unlock.Item3 == DateTime.MinValue || (included != null && !included.Contains(unlock.Item1))) continue;
                var time = ToLocal(unlock.Item3);
                if (time > now) time = now;
                result.DatedUnlocks++;
                if (!result.LatestOn.HasValue || time > result.LatestOn.Value) { result.LatestOn = time; result.LatestName = unlock.Item2; result.LatestGameId = unlock.Item1; }
                if (time >= day) result.Today++;
                if (within(time, yesterday, day)) result.Yesterday++;
                if (within(time, yesterday, yesterdayCut)) result.YesterdayToDate++;
                if (time >= week) result.Week++;
                if (within(time, lastWeek, week)) result.LastWeek++;
                if (within(time, lastWeek, lastWeekCut)) result.LastWeekToDate++;
                if (time >= month) { result.Month++; days.Add(time.Date); }
                if (within(time, lastMonth, month)) result.LastMonth++;
                if (within(time, lastMonth, lastMonthCut)) result.LastMonthToDate++;
                if (time >= year) result.Year++;
                if (within(time, lastYear, year)) result.LastYear++;
                if (within(time, lastYear, lastYearCut)) result.LastYearToDate++;
                if (time >= last7) result.Last7Days++;
                if (time >= last30) result.Last30Days++;
                if (within(time, previous7, last7)) result.Previous7Days++;
                if (within(time, previous30, last30)) result.Previous30Days++;
            }
            result.DaysWithUnlocksMonth = days.Count;
            return result;
        }
    }
}
