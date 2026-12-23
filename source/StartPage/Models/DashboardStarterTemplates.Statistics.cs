using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Controls;
using LandingPage.Models.Layout;
using LandingPage.Settings;

namespace LandingPage.Models
{
    // Step 25.18 (owner request): the Statistics and Activity pages: a strip of counters over two rows of charts.
    public static partial class DashboardStarterTemplates
    {
        private const double CounterStripHeight = 210;

        private static GridNode Counters(Guid pluginId, string title, int columns, params StatisticsCounter[] counters)
        {
            var node = Statistics(pluginId, false); Decorate(node, title);
            var options = node.ViewProperties.LibraryStatisticsSettings;
            options.CounterColumns = columns;
            options.ShowTotal = counters.Contains(StatisticsCounter.Total); options.ShowInstalled = counters.Contains(StatisticsCounter.Installed);
            options.ShowUnplayed = counters.Contains(StatisticsCounter.Unplayed); options.ShowCompleted = counters.Contains(StatisticsCounter.Completed);
            options.ShowPlaytime = counters.Contains(StatisticsCounter.TotalPlaytime); options.ShowAveragePlaytime = counters.Contains(StatisticsCounter.AveragePlaytime);
            options.ShowPlayedGames = counters.Contains(StatisticsCounter.PlayedGames); options.ShowTodayPlaytime = counters.Contains(StatisticsCounter.Today);
            options.ShowWeekPlaytime = counters.Contains(StatisticsCounter.Week); options.ShowMonthPlaytime = counters.Contains(StatisticsCounter.Month);
            options.ShowYearPlaytime = counters.Contains(StatisticsCounter.Year);
            foreach (var option in options.AdditionalCounters.Concat(options.PeriodCounters)) option.Enabled = counters.Contains(option.Counter);
            // Every counter has a place of its own in the grid; by default they would leave holes.
            for (var index = 0; index < counters.Length; ++index)
            {
                var place = options.CounterPlacements.First(item => item.Counter == counters[index]);
                place.Row = index / columns + 1; place.Column = index % columns + 1;
            }
            return node;
        }

        // The chart names itself, so the panel has no second title.
        private static GridNode ChartPanel(Guid pluginId, string title, StatisticsBreakdown breakdown, StatisticsMetric metric, StatisticsChartStyle style, Action<LibraryStatisticsSettings> setup = null)
        {
            var node = GuideWidget(pluginId, "LibraryChart", "");
            var options = Chart(breakdown, metric, style); options.ChartTitle = title; options.GroupLimit = 8;
            // The rest of the library would dwarf the games in the chart.
            if (breakdown == StatisticsBreakdown.Games) options.CombineOtherGroups = false;
            setup?.Invoke(options);
            node.ViewProperties.LibraryStatisticsSettings = options;
            return Weight(node, 1);
        }

        private static GridNode PlaytimeBySource(Guid pluginId) => ChartPanel(pluginId, "Playtime by source", StatisticsBreakdown.Sources, StatisticsMetric.Playtime, StatisticsChartStyle.Bars);

        // history: GameActivity records when games were played. Without it the page shows what the library itself knows.
        private static GridNode StatisticsCounters(Guid pluginId, bool history) => Height(history
            ? Counters(pluginId, "Library overview", 6, StatisticsCounter.Total, StatisticsCounter.Installed, StatisticsCounter.Unplayed, StatisticsCounter.Completed, StatisticsCounter.Favorites, StatisticsCounter.PlayedPercent,
                StatisticsCounter.TotalPlaytime, StatisticsCounter.AveragePlaytime, StatisticsCounter.LongestPlaytime, StatisticsCounter.Week, StatisticsCounter.Month, StatisticsCounter.Year)
            : Counters(pluginId, "Library overview", 6, StatisticsCounter.Total, StatisticsCounter.Installed, StatisticsCounter.Unplayed, StatisticsCounter.Completed, StatisticsCounter.Favorites, StatisticsCounter.PlayedPercent,
                StatisticsCounter.TotalPlaytime, StatisticsCounter.AveragePlaytime, StatisticsCounter.MedianPlaytime, StatisticsCounter.LongestPlaytime, StatisticsCounter.CompletedPercent, StatisticsCounter.TotalLaunches), CounterStripHeight);

        private static GridNode StatisticsCharts(Guid pluginId, bool history, bool sources)
        {
            var overTime = history ? ChartPanel(pluginId, "Playtime per month", StatisticsBreakdown.PlaytimeOverTime, StatisticsMetric.Playtime, StatisticsChartStyle.VerticalBars)
                : ChartPanel(pluginId, "Games added per month", StatisticsBreakdown.AddedOverTime, StatisticsMetric.GameCount, StatisticsChartStyle.VerticalBars);
            var top = new List<GridNode> { Weight(overTime, 1.4), ChartPanel(pluginId, "Most played games", StatisticsBreakdown.Games, StatisticsMetric.Playtime, StatisticsChartStyle.Bars) };
            if (sources) top.Add(PlaytimeBySource(pluginId));
            return Weight(Stack(Orientation.Vertical, Split(Orientation.Horizontal, 1, top.ToArray()), Split(Orientation.Horizontal, 1,
                ChartPanel(pluginId, "Genres", StatisticsBreakdown.Genres, StatisticsMetric.GameCount, StatisticsChartStyle.Doughnut),
                ChartPanel(pluginId, "Completion status", StatisticsBreakdown.CompletionStatuses, StatisticsMetric.GameCount, StatisticsChartStyle.Doughnut),
                ChartPanel(pluginId, "How long you played your games", StatisticsBreakdown.PlaytimeRanges, StatisticsMetric.GameCount, StatisticsChartStyle.Bars))), 1);
        }

        private static GridNode StatisticsPage(Guid pluginId, bool history) => Weight(Stack(Orientation.Vertical, StatisticsCounters(pluginId, history), StatisticsCharts(pluginId, history, true)), 1);

        // What was played lately. extras (your week, widgets of HowLongToBeat) are spread over the two rows.
        private static GridNode ActivityOverview(Guid pluginId, IReadOnlyList<GridNode> extras)
        {
            var top = extras.Where((node, index) => index % 2 == 0).Select(node => Weight(node, 1)).ToList(); var bottom = extras.Where((node, index) => index % 2 == 1).Select(node => Weight(node, 1)).ToList();
            top.Add(Weight(ChartPanel(pluginId, "Playtime per day", StatisticsBreakdown.PlaytimeOverTime, StatisticsMetric.Playtime, StatisticsChartStyle.VerticalBars,
                chart => { chart.TimeBucket = StatisticsTimeBucket.Day; chart.TimeBucketCount = 30; }), 1.6));
            bottom.Insert(0, Weight(GuideWidget(pluginId, "MostPlayed", "Most played"), 1));
            bottom.Add(ChartPanel(pluginId, "Games of the last 30 days", StatisticsBreakdown.Games, StatisticsMetric.Playtime, StatisticsChartStyle.Bars, chart => chart.ChartPeriod = StatisticsChartPeriod.Last30Days));
            bottom.Add(ChartPanel(pluginId, "Genres played this year", StatisticsBreakdown.Genres, StatisticsMetric.Playtime, StatisticsChartStyle.Doughnut, chart => chart.ChartPeriod = StatisticsChartPeriod.ThisYear));
            return Weight(Stack(Orientation.Vertical,
                Height(Counters(pluginId, "Your playtime", 6, StatisticsCounter.Today, StatisticsCounter.Week, StatisticsCounter.Month, StatisticsCounter.Year, StatisticsCounter.LastWeek, StatisticsCounter.LastMonth,
                    StatisticsCounter.GamesPlayedMonth, StatisticsCounter.SessionsWeek, StatisticsCounter.SessionsMonth, StatisticsCounter.DaysPlayedMonth, StatisticsCounter.CurrentStreak, StatisticsCounter.LongestStreak), CounterStripHeight),
                Split(Orientation.Horizontal, 1, top.ToArray()), Split(Orientation.Horizontal, 1, bottom.ToArray())), 1);
        }

        // The game chosen in the library list: its totals and the charts GameActivity offers.
        private static GridNode GameActivityPage(Guid pluginId, IReadOnlyList<GridNode> charts)
            => BesideLibrary(pluginId, Stack(Orientation.Vertical, Height(GameWidget(pluginId, "GameDetailTitle", "", FeaturedGameSource.SelectedGame), 112),
                Height(GameWidget(pluginId, "GameDetailActivity", "Play activity", FeaturedGameSource.SelectedGame), 170),
                Split(Orientation.Vertical, 1, charts.Select(node => Weight(node, 1)).ToArray())));
    }
}
