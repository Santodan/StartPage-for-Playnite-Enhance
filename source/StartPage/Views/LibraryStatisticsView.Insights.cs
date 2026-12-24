using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LandingPage.Models;
using LandingPage.Settings;

namespace LandingPage.Views
{
    // Step 25.4: playtime formats, more periods, comparisons with the previous period, goals and charts over time.
    public sealed partial class LibraryStatisticsView
    {
        private ObservableCollection<StatisticCounterOption> observedPeriodOptions;
        private ObservableCollection<CustomPeriodCounter> observedCustomCounters;
        private ObservableCollection<StatisticsPeriod> observedSharedPeriods;
        private List<PeriodSession> historySessions;
        private DateTime historyTime;
        private LibraryStatisticsTotals currentTotals;

        private string FormatTime(decimal seconds) => PeriodPlaytime.Format(seconds,Settings?.PlaytimeFormat ?? ShelfPlaytimeFormat.DecimalHours);

        private static string Days(int days) => days == 1 ? "1 day" : days.ToString("N0")+" days";

        private string PeriodValue(StatisticsCounter counter)
        {
            var p = periodTotals;
            if(p == null) return "\u2014";
            switch(counter)
            {
                case StatisticsCounter.Yesterday: return FormatTime(p.YesterdaySeconds);
                case StatisticsCounter.LastWeek: return FormatTime(p.LastWeekSeconds);
                case StatisticsCounter.LastMonth: return FormatTime(p.LastMonthSeconds);
                case StatisticsCounter.LastYear: return FormatTime(p.LastYearSeconds);
                case StatisticsCounter.Last7Days: return FormatTime(p.Last7DaysSeconds);
                case StatisticsCounter.Last30Days: return FormatTime(p.Last30DaysSeconds);
                case StatisticsCounter.GamesPlayedWeek: return p.GamesPlayedWeek.ToString("N0");
                case StatisticsCounter.GamesPlayedMonth: return p.GamesPlayedMonth.ToString("N0");
                case StatisticsCounter.SessionsWeek: return p.SessionsWeek.ToString("N0");
                case StatisticsCounter.SessionsMonth: return p.SessionsMonth.ToString("N0");
                case StatisticsCounter.DaysPlayedMonth: return p.DaysPlayedMonth.ToString("N0");
                case StatisticsCounter.DaysPlayedYear: return p.DaysPlayedYear.ToString("N0");
                case StatisticsCounter.CurrentStreak: return Days(p.CurrentStreak);
                case StatisticsCounter.LongestStreak: return Days(p.LongestStreak);
                default: return "\u2014";
            }
        }

        private static bool IsTimeCounter(StatisticsCounter counter)
        {
            switch(counter)
            {
                case StatisticsCounter.TotalPlaytime: case StatisticsCounter.AveragePlaytime: case StatisticsCounter.Today: case StatisticsCounter.Week:
                case StatisticsCounter.Month: case StatisticsCounter.Year: case StatisticsCounter.MedianPlaytime: case StatisticsCounter.LongestPlaytime:
                case StatisticsCounter.AverageAllPlaytime: case StatisticsCounter.InstalledPlaytime: case StatisticsCounter.CompletedPlaytime: case StatisticsCounter.UninstalledPlaytime:
                case StatisticsCounter.Yesterday: case StatisticsCounter.LastWeek: case StatisticsCounter.LastMonth: case StatisticsCounter.LastYear:
                case StatisticsCounter.Last7Days: case StatisticsCounter.Last30Days: return true;
                default: return false;
            }
        }
        private static bool IsPercentCounter(StatisticsCounter counter)
            => counter == StatisticsCounter.InstalledPercent || counter == StatisticsCounter.PlayedPercent || counter == StatisticsCounter.CompletedPercent || counter == StatisticsCounter.FavoritesPercent
            || counter == StatisticsCounter.AchievementCompletion || counter == StatisticsCounter.AverageGameCompletion;

        /// <summary>The counter's value as a number: seconds for playtime, percent (0-100) for percentages, otherwise a count. Null when it has no number.</summary>
        internal double? CounterNumber(StatisticsCounter counter)
        {
            var t = currentTotals; var p = periodTotals;
            Func<decimal,int,double> percent = (count,total) => total == 0 ? 0 : (double)(count*100m/total);
            Func<Dictionary<Guid,int>,double> missing = counts => counts.TryGetValue(Guid.Empty,out var value) ? value : 0;
            Func<Dictionary<Guid,int>,double> distinct = counts => counts.Keys.Count(id => id != Guid.Empty);
            if(LibraryStatisticsSettings.IsAchievementCounter(counter)) return AchievementNumber(counter);
            if(LibraryStatisticsSettings.IsPeriodCounter(counter))
            {
                if(p == null) return null;
                switch(counter)
                {
                    case StatisticsCounter.Today: return (double)p.TodaySeconds;
                    case StatisticsCounter.Week: return (double)p.WeekSeconds;
                    case StatisticsCounter.Month: return (double)p.MonthSeconds;
                    case StatisticsCounter.Year: return (double)p.YearSeconds;
                    case StatisticsCounter.Yesterday: return (double)p.YesterdaySeconds;
                    case StatisticsCounter.LastWeek: return (double)p.LastWeekSeconds;
                    case StatisticsCounter.LastMonth: return (double)p.LastMonthSeconds;
                    case StatisticsCounter.LastYear: return (double)p.LastYearSeconds;
                    case StatisticsCounter.Last7Days: return (double)p.Last7DaysSeconds;
                    case StatisticsCounter.Last30Days: return (double)p.Last30DaysSeconds;
                    case StatisticsCounter.GamesPlayedWeek: return p.GamesPlayedWeek;
                    case StatisticsCounter.GamesPlayedMonth: return p.GamesPlayedMonth;
                    case StatisticsCounter.SessionsWeek: return p.SessionsWeek;
                    case StatisticsCounter.SessionsMonth: return p.SessionsMonth;
                    case StatisticsCounter.DaysPlayedMonth: return p.DaysPlayedMonth;
                    case StatisticsCounter.DaysPlayedYear: return p.DaysPlayedYear;
                    case StatisticsCounter.CurrentStreak: return p.CurrentStreak;
                    case StatisticsCounter.LongestStreak: return p.LongestStreak;
                }
            }
            if(t == null) return null;
            switch(counter)
            {
                case StatisticsCounter.Total: return t.Total;
                case StatisticsCounter.Installed: return t.Installed;
                case StatisticsCounter.Unplayed: return t.Unplayed;
                case StatisticsCounter.Completed: return t.Completed;
                case StatisticsCounter.TotalPlaytime: return (double)t.PlaytimeSeconds;
                case StatisticsCounter.AveragePlaytime: return t.GamesWithPlaytime == 0 ? 0 : (double)(t.PlaytimeSeconds/t.GamesWithPlaytime);
                case StatisticsCounter.PlayedGames: return t.GamesWithPlaytime;
                case StatisticsCounter.NotInstalled: return t.Total-t.Installed;
                case StatisticsCounter.Hidden: return t.Hidden;
                case StatisticsCounter.Favorites: return t.Favorites;
                case StatisticsCounter.SourceCount: return distinct(t.Sources);
                case StatisticsCounter.PlatformCount: return distinct(t.Platforms);
                case StatisticsCounter.GenreCount: return distinct(t.Genres);
                case StatisticsCounter.CategoryCount: return distinct(t.Categories);
                case StatisticsCounter.TagCount: return distinct(t.Tags);
                case StatisticsCounter.FeatureCount: return distinct(t.Features);
                case StatisticsCounter.DeveloperCount: return distinct(t.Developers);
                case StatisticsCounter.PublisherCount: return distinct(t.Publishers);
                case StatisticsCounter.StatusCount: return distinct(t.CompletionStatuses);
                case StatisticsCounter.PlayedIncludingDates: return t.Total-t.Unplayed;
                case StatisticsCounter.NeverLaunched: return t.NeverLaunched;
                case StatisticsCounter.TotalLaunches: return (double)t.TotalLaunches;
                case StatisticsCounter.InstalledPercent: return percent(t.Installed,t.Total);
                case StatisticsCounter.PlayedPercent: return percent(t.Total-t.Unplayed,t.Total);
                case StatisticsCounter.CompletedPercent: return percent(t.Completed,t.Total);
                case StatisticsCounter.FavoritesPercent: return percent(t.Favorites,t.Total);
                case StatisticsCounter.MedianPlaytime: return (double)t.MedianPlaytimeSeconds;
                case StatisticsCounter.LongestPlaytime: return t.LongestPlaytimeSeconds;
                case StatisticsCounter.AverageAllPlaytime: return t.Total == 0 ? 0 : (double)(t.PlaytimeSeconds/t.Total);
                case StatisticsCounter.InstalledPlaytime: return (double)t.InstalledPlaytime;
                case StatisticsCounter.CompletedPlaytime: return (double)t.CompletedPlaytime;
                case StatisticsCounter.UninstalledPlaytime: return (double)(t.PlaytimeSeconds-t.InstalledPlaytime);
                case StatisticsCounter.NoSource: return missing(t.Sources);
                case StatisticsCounter.NoPlatform: return missing(t.Platforms);
                case StatisticsCounter.NoGenre: return missing(t.Genres);
                case StatisticsCounter.NoCategory: return missing(t.Categories);
                case StatisticsCounter.NoTags: return missing(t.Tags);
                case StatisticsCounter.NoFeatures: return missing(t.Features);
                case StatisticsCounter.NoCompletionStatus: return missing(t.CompletionStatuses);
                case StatisticsCounter.MissingCover: return t.MissingCover;
                case StatisticsCounter.MissingBackground: return t.MissingBackground;
                case StatisticsCounter.MissingIcon: return t.MissingIcon;
                case StatisticsCounter.MissingDescription: return t.MissingDescription;
                case StatisticsCounter.NoReleaseDate: return t.NoReleaseDate;
                default: return null;
            }
        }

        /// <summary>The previous period's value (seconds) and its name for counters that can be compared.</summary>
        internal bool TryGetPrevious(StatisticsCounter counter,out decimal current,out decimal previous,out string name) => TryGetPrevious(counter,out current,out previous,out name,out _);
        internal bool TryGetPrevious(StatisticsCounter counter,out decimal current,out decimal previous,out string name,out bool count)
        {
            current = previous = 0; name = null; count = false;
            if(Settings.Comparison == StatisticsComparison.Off) return false;
            var whole = Settings.Comparison == StatisticsComparison.WholePeriod;
            var a = achievementTotals;
            if(LibraryStatisticsSettings.IsAchievementCounter(counter))
            {
                if(a == null || a.DatedUnlocks == 0) return false;
                count = true;
                switch(counter)
                {
                    case StatisticsCounter.AchievementsToday: current = a.Today; previous = whole ? a.Yesterday : a.YesterdayToDate; name = "yesterday"; return true;
                    case StatisticsCounter.AchievementsWeek: current = a.Week; previous = whole ? a.LastWeek : a.LastWeekToDate; name = "last week"; return true;
                    case StatisticsCounter.AchievementsMonth: current = a.Month; previous = whole ? a.LastMonth : a.LastMonthToDate; name = "last month"; return true;
                    case StatisticsCounter.AchievementsYear: current = a.Year; previous = whole ? a.LastYear : a.LastYearToDate; name = "last year"; return true;
                    case StatisticsCounter.AchievementsLast7Days: current = a.Last7Days; previous = a.Previous7Days; name = "the previous 7 days"; return true;
                    case StatisticsCounter.AchievementsLast30Days: current = a.Last30Days; previous = a.Previous30Days; name = "the previous 30 days"; return true;
                    default: return false;
                }
            }
            var p = periodTotals; if(p == null) return false;
            switch(counter)
            {
                case StatisticsCounter.Today: current = p.TodaySeconds; previous = whole ? p.YesterdaySeconds : p.YesterdayToDateSeconds; name = "yesterday"; return true;
                case StatisticsCounter.Week: current = p.WeekSeconds; previous = whole ? p.LastWeekSeconds : p.LastWeekToDateSeconds; name = "last week"; return true;
                case StatisticsCounter.Month: current = p.MonthSeconds; previous = whole ? p.LastMonthSeconds : p.LastMonthToDateSeconds; name = "last month"; return true;
                case StatisticsCounter.Year: current = p.YearSeconds; previous = whole ? p.LastYearSeconds : p.LastYearToDateSeconds; name = "last year"; return true;
                case StatisticsCounter.Last7Days: current = p.Last7DaysSeconds; previous = p.Previous7DaysSeconds; name = "the previous 7 days"; return true;
                case StatisticsCounter.Last30Days: current = p.Last30DaysSeconds; previous = p.Previous30DaysSeconds; name = "the previous 30 days"; return true;
                default: return false;
            }
        }

        internal string ComparisonText(decimal current,decimal previous,string name,out int direction) => ComparisonText(current,previous,name,false,out direction);
        internal string ComparisonText(decimal current,decimal previous,string name,bool count,out int direction)
        {
            var difference = current-previous;
            direction = Math.Abs(difference) < (count ? 0.5m : 30) ? 0 : Math.Sign(difference);
            var arrow = direction > 0 ? "\u25B2 " : direction < 0 ? "\u25BC " : "= ";
            Func<decimal,string> format = value => count ? value.ToString("N0") : FormatTime(value);
            var change = format(Math.Abs(difference));
            var percent = previous > 0 ? (difference/previous).ToString("+0%;-0%;0%") : null;
            var suffix = Settings.ShowComparisonPeriod ? " vs "+name : string.Empty;
            switch(Settings.ComparisonFormat)
            {
                case StatisticsComparisonFormat.PreviousValue:
                    direction = 0; return char.ToUpper(name[0])+name.Substring(1)+": "+format(previous);
                case StatisticsComparisonFormat.Difference: return arrow+change+suffix;
                case StatisticsComparisonFormat.Percent: return arrow+(percent ?? change)+suffix;
                default: return arrow+change+(percent != null && direction != 0 ? " ("+percent+")" : string.Empty)+suffix;
            }
        }

        private Brush SettingBrush(string color)
        {
            try { var brush = (Brush)new BrushConverter().ConvertFromString(color); brush.Freeze(); return brush; }
            catch { return Brushes.Gray; }
        }

        private string GoalNumber(StatisticsCounter counter,double value)
        {
            if(IsTimeCounter(counter)) return FormatTime((decimal)value);
            if(IsPercentCounter(counter)) return value.ToString("0.#")+"%";
            return value.ToString("N0");
        }

        private void DecorateCounter(StackPanel tile,StatisticsCounter counter)
        {
            if(TryGetPrevious(counter,out var current,out var previous,out var name,out var isCount))
            {
                var text = LabelText(ComparisonText(current,previous,name,isCount,out var direction));
                text.Name = "StatisticComparison"; text.Margin = tile.Orientation == Orientation.Horizontal ? new Thickness(Settings.Spacing,0,0,0) : new Thickness(0,2,0,0); text.VerticalAlignment = VerticalAlignment.Center;
                if(Settings.ComparisonSize > 0) text.FontSize = Settings.ComparisonSize;
                else text.FontSize = Math.Max(8,Settings.LabelSize*0.9);
                if(direction != 0 && Settings.ColorComparison) { text.Foreground = SettingBrush(direction > 0 ? Settings.ComparisonUpColor : Settings.ComparisonDownColor); Controls.WidgetPalette.SetPreserveTextColor(text,true); }
                text.ToolTip = isCount ? "Now: "+current.ToString("N0")+", "+name+": "+previous.ToString("N0") : "Now: "+FormatTime(current)+", "+name+": "+FormatTime(previous);
                tile.Children.Add(text);
            }
            var placement = Settings.CounterPlacements.FirstOrDefault(item => item?.Counter == counter);
            var goal = placement?.Goal ?? 0;
            if(goal <= 0) return;
            var number = CounterNumber(counter);
            if(!number.HasValue) return;
            // Goals for playtime are entered in hours.
            var target = IsTimeCounter(counter) ? goal*3600 : goal;
            AddGoal(tile,number.Value,target,value => GoalNumber(counter,value));
        }

        // Step 25.4: a goal drawn by the shared progress graphic, with the widget's goal look (every shelf progress option).
        private void AddGoal(StackPanel tile,double number,double target,Func<double,string> format)
        {
            var look = Settings.GoalLook;
            if(target <= 0 || !Controls.ProgressGraphic.Shows(look,number,target)) return;
            var reached = number >= target;
            var percent = 100*number/target;
            var goalText = Controls.ProgressGraphic.Text(look,reached,LibraryStatisticsSettings.DefaultGoalTemplate,template => Controls.ProgressGraphic.Fill(template,format(number),format(target),percent,format(Math.Max(0,target-number))));
            var host = (StackPanel)Controls.ProgressGraphic.BuildPanel(new Controls.ProgressGraphic.Request {
                Look = look, Value = number, Total = target, Text = goalText, Resources = this, IconSize = Math.Max(10,Settings.LabelSize),
                Tooltip = format(number)+" of "+format(target)+" ("+Math.Floor(Math.Min(100,percent)).ToString("0")+"%)",
                MakeLabel = value => { var caption = LabelText(value); caption.Name = "StatisticGoalText"; caption.FontSize = Math.Max(8,Settings.LabelSize*0.85); caption.TextAlignment = TextAlignment.Left; return caption; } });
            host.Name = "StatisticGoal"; host.Margin = new Thickness(0,4,0,0);
            if(tile.Orientation == Orientation.Horizontal) { host.Width = Math.Max(60,Settings.TileWidth); host.VerticalAlignment = VerticalAlignment.Center; host.Margin = new Thickness(Settings.Spacing,0,0,0); }
            tile.Children.Add(host);
        }

        // Charts over time. Returns null when the breakdown is not time based.
        private List<KeyValuePair<string,double>> TimeSeries(LibraryStatisticsTotals totals,bool time,out string title,out string empty)
        {
            title = null; empty = null;
            var now = DateTime.Now;
            switch(Settings.Breakdown)
            {
                case StatisticsBreakdown.ReleaseYears:
                    title = "By release year";
                    return totals.ReleaseYears.Keys.OrderBy(year => year).Select(year => new KeyValuePair<string,double>(year.ToString(),time ? (double)(totals.ReleaseYearPlaytime.TryGetValue(year,out var seconds) ? seconds : 0) : totals.ReleaseYears[year])).ToList();
                case StatisticsBreakdown.AddedOverTime:
                {
                    title = "Added to the library";
                    var buckets = PeriodPlaytime.Buckets(now,Settings.TimeBucket,Settings.TimeBucketCount,Settings.WeekStartsOn);
                    var values = new double[buckets.Count];
                    foreach(var game in totals.AddedGames)
                    {
                        var added = game.Key.Kind == DateTimeKind.Utc ? game.Key.ToLocalTime() : game.Key;
                        for(var i = 0; i < buckets.Count; i++) if(added >= buckets[i].Start && added < buckets[i].End) { values[i] += time ? game.Value : 1; break; }
                    }
                    return buckets.Select((bucket,index) => new KeyValuePair<string,double>(bucket.Label,values[index])).ToList();
                }
                case StatisticsBreakdown.PlaytimeOverTime:
                {
                    title = time ? "Playtime over time" : "Games played over time";
                    if(historySessions == null) { empty = historyMissing ? "Playtime over time needs GameActivity session history." : "Loading recorded session history..."; return new List<KeyValuePair<string,double>>(); }
                    var buckets = PeriodPlaytime.SessionBuckets(historySessions,historyTime == default ? now : historyTime,Settings.TimeBucket,Settings.TimeBucketCount,Settings.WeekStartsOn);
                    return buckets.Select(bucket => new KeyValuePair<string,double>(bucket.Label,time ? (double)bucket.Seconds : bucket.Games)).ToList();
                }
                case StatisticsBreakdown.AchievementsOverTime:
                {
                    title = "Unlocked over time";
                    if(achievementUnlocks == null) { empty = achievementsMissing ? "Achievement charts need SuccessStory or Playnite Achievements data." : "Loading achievements..."; return new List<KeyValuePair<string,double>>(); }
                    var buckets = PeriodPlaytime.Buckets(now,Settings.TimeBucket,Settings.TimeBucketCount,Settings.WeekStartsOn);
                    var values = new double[buckets.Count];
                    foreach(var unlock in achievementUnlocks)
                    {
                        var at = AchievementStatistics.ToLocal(unlock.Item3);
                        for(var i = 0; i < buckets.Count; i++) if(at >= buckets[i].Start && at < buckets[i].End) { values[i]++; break; }
                    }
                    return buckets.Select((bucket,index) => new KeyValuePair<string,double>(bucket.Label,values[index])).ToList();
                }
                default: return null;
            }
        }

        // ---- Chart periods and custom-period counters (step 25.4) ----
        /// <summary>Current time for custom periods and chart periods (tests set it).</summary>
        internal Func<DateTime> Clock = () => DateTime.Now;
        private string ChartPeriodRange(out DateTime start,out DateTime end)
        {
            var now = Clock(); var day = now.Date; var week = PeriodPlaytime.WeekStart(day,Settings.WeekStartsOn);
            var month = new DateTime(now.Year,now.Month,1); var year = new DateTime(now.Year,1,1);
            start = now; end = now;
            switch(Settings.ChartPeriod)
            {
                case StatisticsChartPeriod.Today: start = day; return "today";
                case StatisticsChartPeriod.Yesterday: start = day.AddDays(-1); end = day; return "yesterday";
                case StatisticsChartPeriod.ThisWeek: start = week; return "this week";
                case StatisticsChartPeriod.LastWeek: start = week.AddDays(-7); end = week; return "last week";
                case StatisticsChartPeriod.ThisMonth: start = month; return "this month";
                case StatisticsChartPeriod.LastMonth: start = month.AddMonths(-1); end = month; return "last month";
                case StatisticsChartPeriod.ThisYear: start = year; return "this year";
                case StatisticsChartPeriod.LastYear: start = year.AddYears(-1); end = year; return "last year";
                case StatisticsChartPeriod.Last7Days: start = now.AddDays(-7); return "last 7 days";
                case StatisticsChartPeriod.Last30Days: start = now.AddDays(-30); return "last 30 days";
                case StatisticsChartPeriod.Custom:
                    var period = StatisticsPeriod.Find(Settings.ChartPeriodId);
                    if(period == null) return null;
                    period.Resolve(now,Settings.WeekStartsOn,out start,out end); return period.Name;
                default: return null;
            }
        }

        private string CustomValue(CustomPeriodCounter counter,decimal value)
            => counter.IsTime ? FormatTime(value) : counter.Measure == CustomPeriodMeasure.DaysPlayed || counter.Measure == CustomPeriodMeasure.AchievementDays ? Days((int)value) : value.ToString("N0");

        /// <summary>The custom counter's value and the value of the same length before it (null when its data is not loaded yet).</summary>
        internal bool TryCustomValue(CustomPeriodCounter counter,out decimal value,out decimal previous)
        {
            value = previous = 0;
            var period = StatisticsPeriod.Find(counter.PeriodId);
            if(period == null || (counter.IsAchievement ? achievementUnlocks == null : historySessions == null)) return false;
            var now = Clock(); period.Resolve(now,Settings.WeekStartsOn,out var start,out var end);
            StatisticsPeriod.Previous(start,end,out var previousStart,out var previousEnd);
            var sessions = counter.IsAchievement ? null : historySessions; var unlocks = counter.IsAchievement ? achievementUnlocks : null;
            value = RangeTotals.Calculate(sessions,unlocks,start,end,now).Value(counter.Measure);
            previous = RangeTotals.Calculate(sessions,unlocks,previousStart,previousEnd,now).Value(counter.Measure);
            return true;
        }

        private void AddCustomCounters(Panel panel,bool achievements)
        {
            foreach(var counter in Settings.CustomCounters.Where(item => item != null && item.Enabled && item.IsAchievement == achievements))
            {
                var known = TryCustomValue(counter,out var value,out var previous);
                var tile = Add(panel,counter.DisplayLabel(),known ? CustomValue(counter,value) : (StatisticsPeriod.Find(counter.PeriodId) == null ? "Period deleted" : "\u2014"),own: counter.Placement);
                tile.Name = "CustomPeriodCounter";
                var period = StatisticsPeriod.Find(counter.PeriodId);
                if(period != null) tile.ToolTip = period.Name+": "+period.Describe(Clock(),Settings.WeekStartsOn);
                if(!known) continue;
                if(Settings.Comparison != StatisticsComparison.Off)
                {
                    var text = LabelText(ComparisonText(value,previous,"the period before",!counter.IsTime,out var direction));
                    text.Name = "StatisticComparison"; text.FontSize = Settings.ComparisonSize > 0 ? Settings.ComparisonSize : Math.Max(8,Settings.LabelSize*0.9);
                    if(direction != 0 && Settings.ColorComparison) { text.Foreground = SettingBrush(direction > 0 ? Settings.ComparisonUpColor : Settings.ComparisonDownColor); Controls.WidgetPalette.SetPreserveTextColor(text,true); }
                    tile.Children.Add(text);
                }
                if(counter.Placement.Goal > 0)
                    AddGoal(tile,(double)value,counter.IsTime ? counter.Placement.Goal*3600 : counter.Placement.Goal,number => counter.IsTime ? FormatTime((decimal)number) : number.ToString("N0"));
            }
        }

        private void AddCenterTotal(FrameworkElement frame,double sum,bool time)
        {
            if(!(frame is Grid grid) || Settings.ChartStyle != StatisticsChartStyle.Doughnut || !Settings.ShowCenterTotal) return;
            var total = new StackPanel { Name = "ChartCenterTotal",HorizontalAlignment = HorizontalAlignment.Center,VerticalAlignment = VerticalAlignment.Center,IsHitTestVisible = false };
            var value = LabelText(time ? FormatTime((decimal)sum) : sum.ToString("N0")); value.FontSize = Settings.LabelSize*1.8; value.FontWeight = FontWeights.Bold; value.TextAlignment = TextAlignment.Center;
            var caption = LabelText(string.IsNullOrWhiteSpace(Settings.CenterLabel) ? (time ? "Played" : "Games") : Settings.CenterLabel); caption.TextAlignment = TextAlignment.Center;
            total.Children.Add(value); total.Children.Add(caption);
            Panel.SetZIndex(total,10); grid.Children.Add(total);
        }

        private bool ShowsName => Settings.LabelContent != StatisticsChartLabelContent.Value && Settings.LabelContent != StatisticsChartLabelContent.Percent;
        private bool ShowsValue => Settings.LabelContent == StatisticsChartLabelContent.NameValuePercent || Settings.LabelContent == StatisticsChartLabelContent.NameValue || Settings.LabelContent == StatisticsChartLabelContent.Value;
        private bool ShowsPercent => Settings.ShowPercentages && (Settings.LabelContent == StatisticsChartLabelContent.NameValuePercent || Settings.LabelContent == StatisticsChartLabelContent.NamePercent || Settings.LabelContent == StatisticsChartLabelContent.Percent);

        // ---- Achievement counters (step 25.4): the selected achievement provider, refreshed at most every 5 minutes. ----
        private AchievementStatistics achievementTotals;
        private bool achievementsLoading, achievementsDirty = true, achievementsMissing, achievementDatesLoaded;
        private DateTime achievementsLoaded;
        private int achievementGeneration;
        private bool NeedsAchievements => chartOnly ? LibraryStatisticsSettings.IsAchievementBreakdown(Settings.Breakdown) : Settings.NeedsAchievements;
        private bool NeedsAchievementDates => chartOnly ? Settings.Breakdown == StatisticsBreakdown.AchievementsOverTime || (Settings.Breakdown == StatisticsBreakdown.AchievementsByGame && Settings.ChartPeriod != StatisticsChartPeriod.AllTime) : Settings.NeedsAchievementDates;
        // Scope-filtered provider data, kept for charts and custom periods: (game, unlocked, total) and dated unlocks.
        private List<Tuple<Guid,int,int>> achievementGames;
        private List<Tuple<Guid,string,DateTime>> achievementUnlocks;
        internal void MarkAchievementsDirty() { achievementsDirty = true; }

        private async void RefreshAchievements()
        {
            if(!NeedsAchievements || achievementsLoading) return;
            var needDates = NeedsAchievementDates;
            if(!achievementsDirty && achievementTotals != null && (achievementDatesLoaded || !needDates) && DateTime.UtcNow-achievementsLoaded < TimeSpan.FromMinutes(5)) return;
            achievementsLoading = true; achievementsDirty = false; var generation = ++achievementGeneration;
            try
            {
                var plugin = LandingPageExtension.Instance; var root = plugin?.PlayniteApi?.Paths?.ExtensionsDataPath;
                var provider = AchievementSources.Resolve(Settings.AchievementDataSource);
                var included = source?.IncludedGameIds(Settings,DashboardGameFilter.Ignores(this));
                var snapshot = await ShelfAchievements.GetSnapshotAsync(provider,root);
                List<GameAchievementEntry> unlocks = null;
                if(needDates)
                {
                    var eligible = snapshot.Keys.Where(id => included == null || included.Contains(id)).Select(id => id.ToString()).ToArray();
                    unlocks = await GameAchievementList.GetRecentAsync(root,provider,eligible,0,0,0);
                }
                var now = DateTime.Now; var weekStarts = Settings.WeekStartsOn;
                var games = snapshot.Select(pair => Tuple.Create(pair.Key,pair.Value?.Unlocked ?? 0,pair.Value?.Total ?? 0)).ToList();
                var dated = unlocks?.Where(entry => entry?.UnlockedOn != null && Guid.TryParse(entry.GameId,out _)).Select(entry => Tuple.Create(Guid.Parse(entry.GameId),entry.Name,entry.UnlockedOn.Value)).ToList();
                var result = await System.Threading.Tasks.Task.Run(() => AchievementStatistics.Calculate(games,dated,included,now,weekStarts));
                if(generation != achievementGeneration || closed) return;
                achievementTotals = result; achievementsLoaded = DateTime.UtcNow; achievementDatesLoaded = needDates;
                achievementGames = games.Where(game => game.Item3 > 0 && (included == null || included.Contains(game.Item1))).ToList();
                achievementUnlocks = dated?.Where(unlock => included == null || included.Contains(unlock.Item1)).ToList();
                achievementsMissing = snapshot.Count == 0;
            }
            catch(Exception ex) { achievementsMissing = true; LandingPageExtension.logger.Warn(ex,"Unable to read achievements for library statistics."); }
            finally { achievementsLoading = false; if(visible && !closed) Queue(); }
        }

        private double? AchievementNumber(StatisticsCounter counter)
        {
            var a = achievementTotals; if(a == null) return null;
            switch(counter)
            {
                case StatisticsCounter.AchievementsUnlocked: return a.Unlocked;
                case StatisticsCounter.AchievementsTotal: return a.Total;
                case StatisticsCounter.AchievementsRemaining: return a.Remaining;
                case StatisticsCounter.AchievementCompletion: return a.CompletionPercent;
                case StatisticsCounter.GamesWithAchievements: return a.GamesWithAchievements;
                case StatisticsCounter.PerfectGames: return a.PerfectGames;
                case StatisticsCounter.StartedAchievementGames: return a.StartedGames;
                case StatisticsCounter.AverageGameCompletion: return a.AverageGamePercent;
                case StatisticsCounter.AchievementsToday: return a.Today;
                case StatisticsCounter.AchievementsYesterday: return a.Yesterday;
                case StatisticsCounter.AchievementsWeek: return a.Week;
                case StatisticsCounter.AchievementsLastWeek: return a.LastWeek;
                case StatisticsCounter.AchievementsMonth: return a.Month;
                case StatisticsCounter.AchievementsLastMonth: return a.LastMonth;
                case StatisticsCounter.AchievementsYear: return a.Year;
                case StatisticsCounter.AchievementsLastYear: return a.LastYear;
                case StatisticsCounter.AchievementsLast7Days: return a.Last7Days;
                case StatisticsCounter.AchievementsLast30Days: return a.Last30Days;
                case StatisticsCounter.AchievementDaysMonth: return a.DaysWithUnlocksMonth;
                default: return null;
            }
        }

        private string AchievementValue(StatisticsCounter counter)
        {
            var a = achievementTotals; if(a == null) return "\u2014";
            if(counter == StatisticsCounter.LatestAchievement)
            {
                if(!a.LatestOn.HasValue) return "None yet";
                var game = LandingPageExtension.Instance?.PlayniteApi?.Database?.Games?.Get(a.LatestGameId)?.Name;
                return (a.LatestName ?? "Achievement")+(string.IsNullOrEmpty(game) ? string.Empty : " ("+game+")");
            }
            var number = AchievementNumber(counter);
            if(!number.HasValue) return "\u2014";
            if(IsPercentCounter(counter)) return number.Value.ToString("0.#")+"%";
            if(counter == StatisticsCounter.AchievementDaysMonth) return Days((int)number.Value);
            return number.Value.ToString("N0");
        }

        private void AddAchievementCounters(Panel panel,StackPanel content)
        {
            if(!NeedsAchievements) return;
            RefreshAchievements();
            if(chartOnly) return;
            foreach(var option in Settings.AchievementCounters.Where(item => item != null && item.Enabled))
            {
                Add(panel,option.Label,AchievementValue(option.Counter),option.Counter);
                if(option.Counter == StatisticsCounter.LatestAchievement && achievementTotals?.LatestOn != null)
                    ((FrameworkElement)panel.Children[panel.Children.Count-1]).ToolTip = achievementTotals.LatestOn.Value.ToString("g",Utils.DisplayCulture.Current);
            }
            if(achievementsMissing) content.Children.Add(LabelText("Achievement counters need SuccessStory or Playnite Achievements data (the provider is chosen in StartPage settings)."));
            else if(achievementTotals == null) content.Children.Add(LabelText("Loading achievements..."));
            else if(Settings.NeedsAchievementDates && achievementTotals.DatedUnlocks == 0 && achievementTotals.Unlocked > 0) content.Children.Add(LabelText("The achievement provider has no unlock dates, so achievements by period show 0."));
        }
    }
}
