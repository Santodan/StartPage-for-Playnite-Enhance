using System;
using System.Collections.Generic;
using System.Linq;
using LandingPage.Models.GameActivity;
using LandingPage.Settings;
namespace LandingPage.Models
{
    /// <summary>A GameActivity session with the game it belongs to (Guid.Empty when unknown).</summary>
    public sealed class PeriodSession
    {
        public Guid GameId { get; set; }
        public DateTime DateSession { get; set; }
        public ulong ElapsedSeconds { get; set; }
    }
    public sealed class PeriodBucket
    {
        public DateTime Start { get; internal set; }
        public DateTime End { get; internal set; }
        public string Label { get; internal set; }
        public decimal Seconds { get; internal set; }
        public int Games { get; internal set; }
        public int Sessions { get; internal set; }
    }
    public sealed class PeriodPlaytime
    {
        public decimal TodaySeconds { get; private set; }
        public decimal WeekSeconds { get; private set; }
        public decimal MonthSeconds { get; private set; }
        public decimal YearSeconds { get; private set; }
        // Step 25.4: previous calendar periods, the same point in them, and rolling windows.
        public decimal YesterdaySeconds { get; private set; }
        public decimal LastWeekSeconds { get; private set; }
        public decimal LastMonthSeconds { get; private set; }
        public decimal LastYearSeconds { get; private set; }
        public decimal YesterdayToDateSeconds { get; private set; }
        public decimal LastWeekToDateSeconds { get; private set; }
        public decimal LastMonthToDateSeconds { get; private set; }
        public decimal LastYearToDateSeconds { get; private set; }
        public decimal Last7DaysSeconds { get; private set; }
        public decimal Last30DaysSeconds { get; private set; }
        public decimal Previous7DaysSeconds { get; private set; }
        public decimal Previous30DaysSeconds { get; private set; }
        public int GamesPlayedWeek { get; private set; }
        public int GamesPlayedMonth { get; private set; }
        public int SessionsWeek { get; private set; }
        public int SessionsMonth { get; private set; }
        public int DaysPlayedMonth { get; private set; }
        public int DaysPlayedYear { get; private set; }
        public int CurrentStreak { get; private set; }
        public int LongestStreak { get; private set; }

        public static PeriodPlaytime Calculate(IEnumerable<Session> sessions,DateTime now,DayOfWeek weekStartsOn)
            => Calculate((sessions ?? Enumerable.Empty<Session>()).Where(session => session != null).Select(session => new PeriodSession { DateSession = session.DateSession,ElapsedSeconds = session.ElapsedSeconds }),now,weekStartsOn);

        public static DateTime WeekStart(DateTime day,DayOfWeek weekStartsOn) => day.Date.AddDays(-((7+(int)day.DayOfWeek-(int)weekStartsOn)%7));

        // GameActivity writes UTC session timestamps. Older offset-less values are UTC too.
        private static bool Interval(PeriodSession session,DateTime end,out DateTime start,out DateTime finish)
        {
            start = finish = default;
            if(session == null || session.DateSession == DateTime.MinValue || session.ElapsedSeconds == 0) return false;
            start = session.DateSession.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(session.DateSession,DateTimeKind.Utc) : session.DateSession.ToUniversalTime();
            if(start >= end) return false;
            finish = start.AddSeconds(Math.Min((double)session.ElapsedSeconds,(end-start).TotalSeconds));
            if(finish > end) finish = end;
            return finish > start;
        }

        public static PeriodPlaytime Calculate(IEnumerable<PeriodSession> sessions,DateTime now,DayOfWeek weekStartsOn)
        {
            var day = now.Date;
            var week = WeekStart(day,weekStartsOn);
            var month = new DateTime(now.Year,now.Month,1,0,0,0,DateTimeKind.Local);
            var year = new DateTime(now.Year,1,1,0,0,0,DateTimeKind.Local);
            var end = now.ToUniversalTime();
            Func<DateTime,DateTime> utc = value => DateTime.SpecifyKind(value,DateTimeKind.Local).ToUniversalTime();
            var dayU = utc(day); var weekU = utc(week); var monthU = utc(month); var yearU = utc(year);
            var yesterdayU = utc(day.AddDays(-1)); var lastWeekU = utc(week.AddDays(-7)); var lastMonthU = utc(month.AddMonths(-1)); var lastYearU = utc(year.AddYears(-1));
            // "To date": the same amount of time into the previous period (capped at its end).
            Func<DateTime,DateTime,DateTime,DateTime> toDate = (previousStart,currentStart,previousEnd) => { var cut = previousStart+(end-currentStart); return cut < previousEnd ? cut : previousEnd; };
            var yesterdayCut = toDate(yesterdayU,dayU,dayU); var lastWeekCut = toDate(lastWeekU,weekU,weekU);
            var lastMonthCut = toDate(lastMonthU,monthU,monthU); var lastYearCut = toDate(lastYearU,yearU,yearU);
            var last7 = end.AddDays(-7); var last30 = end.AddDays(-30); var previous7 = end.AddDays(-14); var previous30 = end.AddDays(-60);
            var result = new PeriodPlaytime();
            var weekGames = new HashSet<Guid>(); var monthGames = new HashSet<Guid>();
            var playedDays = new HashSet<DateTime>();
            foreach(var session in sessions ?? Enumerable.Empty<PeriodSession>())
            {
                if(!Interval(session,end,out var start,out var finish)) continue;
                result.TodaySeconds += Overlap(start,finish,dayU,end);
                result.WeekSeconds += Overlap(start,finish,weekU,end);
                result.MonthSeconds += Overlap(start,finish,monthU,end);
                result.YearSeconds += Overlap(start,finish,yearU,end);
                result.YesterdaySeconds += Overlap(start,finish,yesterdayU,dayU);
                result.LastWeekSeconds += Overlap(start,finish,lastWeekU,weekU);
                result.LastMonthSeconds += Overlap(start,finish,lastMonthU,monthU);
                result.LastYearSeconds += Overlap(start,finish,lastYearU,yearU);
                result.YesterdayToDateSeconds += Overlap(start,finish,yesterdayU,yesterdayCut);
                result.LastWeekToDateSeconds += Overlap(start,finish,lastWeekU,lastWeekCut);
                result.LastMonthToDateSeconds += Overlap(start,finish,lastMonthU,lastMonthCut);
                result.LastYearToDateSeconds += Overlap(start,finish,lastYearU,lastYearCut);
                result.Last7DaysSeconds += Overlap(start,finish,last7,end);
                result.Last30DaysSeconds += Overlap(start,finish,last30,end);
                result.Previous7DaysSeconds += Overlap(start,finish,previous7,last7);
                result.Previous30DaysSeconds += Overlap(start,finish,previous30,last30);
                if(Overlap(start,finish,weekU,end) > 0) { result.SessionsWeek++; if(session.GameId != Guid.Empty) weekGames.Add(session.GameId); }
                if(Overlap(start,finish,monthU,end) > 0) { result.SessionsMonth++; if(session.GameId != Guid.Empty) monthGames.Add(session.GameId); }
                // Every local day the session touches counts as a day played.
                var localDay = start.ToLocalTime().Date; var lastDay = finish.AddTicks(-1).ToLocalTime().Date;
                for(var date = localDay; date <= lastDay && playedDays.Count < 100000; date = date.AddDays(1)) playedDays.Add(date);
            }
            result.GamesPlayedWeek = weekGames.Count; result.GamesPlayedMonth = monthGames.Count;
            result.DaysPlayedMonth = playedDays.Count(date => date >= month && date <= day);
            result.DaysPlayedYear = playedDays.Count(date => date >= year && date <= day);
            // A streak still counts today when the last play was yesterday.
            var streakDay = playedDays.Contains(day) ? day : day.AddDays(-1);
            while(playedDays.Contains(streakDay)) { result.CurrentStreak++; streakDay = streakDay.AddDays(-1); }
            var run = 0; DateTime? previous = null;
            foreach(var date in playedDays.Where(item => item <= day).OrderBy(item => item))
            {
                run = previous.HasValue && (date-previous.Value).TotalDays == 1 ? run+1 : 1;
                previous = date; if(run > result.LongestStreak) result.LongestStreak = run;
            }
            return result;
        }

        /// <summary>The last <paramref name="count"/> periods up to now, oldest first.</summary>
        public static List<PeriodBucket> Buckets(DateTime now,StatisticsTimeBucket bucket,int count,DayOfWeek weekStartsOn)
        {
            count = Math.Max(1,Math.Min(366,count));
            DateTime current;
            switch(bucket)
            {
                case StatisticsTimeBucket.Day: current = now.Date; break;
                case StatisticsTimeBucket.Week: current = WeekStart(now.Date,weekStartsOn); break;
                case StatisticsTimeBucket.Year: current = new DateTime(now.Year,1,1); break;
                default: current = new DateTime(now.Year,now.Month,1); break;
            }
            Func<DateTime,int,DateTime> add = (date,steps) => bucket == StatisticsTimeBucket.Day ? date.AddDays(steps) : bucket == StatisticsTimeBucket.Week ? date.AddDays(7*steps) : bucket == StatisticsTimeBucket.Year ? date.AddYears(steps) : date.AddMonths(steps);
            var culture = System.Globalization.CultureInfo.CurrentCulture;
            var result = new List<PeriodBucket>();
            for(var i = count-1; i >= 0; i--)
            {
                var start = add(current,-i); var finish = add(start,1);
                string label;
                switch(bucket)
                {
                    case StatisticsTimeBucket.Day: label = start.ToString("d MMM",culture); break;
                    case StatisticsTimeBucket.Week: label = start.ToString("d MMM",culture); break;
                    case StatisticsTimeBucket.Year: label = start.Year.ToString(culture); break;
                    default: label = start.ToString(start.Year == now.Year ? "MMM" : "MMM yy",culture); break;
                }
                result.Add(new PeriodBucket { Start = start,End = finish,Label = label });
            }
            return result;
        }

        /// <summary>Recorded session time and games played per period, split at period boundaries.</summary>
        public static List<PeriodBucket> SessionBuckets(IEnumerable<PeriodSession> sessions,DateTime now,StatisticsTimeBucket bucket,int count,DayOfWeek weekStartsOn)
        {
            var buckets = Buckets(now,bucket,count,weekStartsOn);
            var end = now.ToUniversalTime();
            var bounds = buckets.Select(item => new { Item = item,Start = DateTime.SpecifyKind(item.Start,DateTimeKind.Local).ToUniversalTime(),End = DateTime.SpecifyKind(item.End,DateTimeKind.Local).ToUniversalTime(),Games = new HashSet<Guid>() }).ToList();
            var first = bounds[0].Start;
            foreach(var session in sessions ?? Enumerable.Empty<PeriodSession>())
            {
                if(!Interval(session,end,out var start,out var finish) || finish <= first) continue;
                foreach(var range in bounds)
                {
                    var seconds = Overlap(start,finish,range.Start,range.End > end ? end : range.End);
                    if(seconds <= 0) continue;
                    range.Item.Seconds += seconds; range.Item.Sessions++;
                    range.Games.Add(session.GameId);
                }
            }
            foreach(var range in bounds) range.Item.Games = range.Games.Count;
            return buckets;
        }

        private static decimal Overlap(DateTime start,DateTime finish,DateTime lower,DateTime upper)
        {
            if(start < lower) start = lower; if(finish > upper) finish = upper;
            return finish > start ? (decimal)(finish-start).TotalSeconds : 0;
        }
        public static string Hours(decimal seconds) => (seconds/3600m).ToString("N1")+" h";
        public static string Format(decimal seconds,ShelfPlaytimeFormat format)
            => format == ShelfPlaytimeFormat.DecimalHours ? Hours(seconds) : ShelveProperties.FormatPlaytime((ulong)Math.Max(0,Math.Round(seconds)),format);
    }
}
