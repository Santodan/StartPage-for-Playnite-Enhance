using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.ComponentModel;
using System.Windows.Data;
using LandingPage.Settings;
namespace LandingPage.Views.Settings
{
    public sealed class StatisticColorLookup : IMultiValueConverter
    {
        public object Convert(object[] values,Type targetType,object parameter,System.Globalization.CultureInfo culture)
            {
            if(values.Length < 2 || !(values[0] is StatisticsCounter counter) || !(values[1] is IEnumerable<CounterPlacement> positions)) return null;
            var placement = positions.FirstOrDefault(item => item?.Counter == counter);
            return parameter as string == "Position" ? (object)placement : placement?.Colors;
        }
        public object[] ConvertBack(object value,Type[] targetTypes,object parameter,System.Globalization.CultureInfo culture) => throw new NotSupportedException();
    }
    public sealed class InverseGlobalColorConverter : IValueConverter
    {
        public object Convert(object value,Type type,object parameter,System.Globalization.CultureInfo culture) => !(value is bool flag && flag);
        public object ConvertBack(object value,Type type,object parameter,System.Globalization.CultureInfo culture) => !(value is bool flag && flag);
    }
    public partial class LibraryStatisticsSettingsView : UserControl
    {
        public static readonly DependencyProperty ChartOnlyProperty = DependencyProperty.Register(nameof(ChartOnly),typeof(bool),typeof(LibraryStatisticsSettingsView),new PropertyMetadata(false,(sender,args) => ((LibraryStatisticsSettingsView)sender).UpdateMode()));
        public bool ChartOnly { get => (bool)GetValue(ChartOnlyProperty); set => SetValue(ChartOnlyProperty,value); }
        public static readonly DependencyProperty ChildChartProperty = DependencyProperty.Register(nameof(ChildChart),typeof(bool),typeof(LibraryStatisticsSettingsView),new PropertyMetadata(false,(sender,args) => ((LibraryStatisticsSettingsView)sender).UpdateMode()));
        public bool ChildChart { get => (bool)GetValue(ChildChartProperty); set => SetValue(ChildChartProperty,value); }
        private ObservableCollection<LibraryStatisticsSettings> observedCharts;
        private bool rebuilding;
        private bool Manager => ChartOnly && !ChildChart;
        // Step 25.4: tabbed pages. Each section under Pages lists its pages in Tag; the editor reopens on the last page used.
        internal static string LastStatisticsPage = "CountersPage", LastChartPage = "ChartPage";
        // Layout, Text and Colors are sub-pages of the Look tab; the Look tab reopens the sub-page used last.
        internal static string LastStatisticsLookPage = "LayoutPage", LastChartLookPage = "TextPage";
        private static readonly string[] StatisticsPages = { "CountersPage","PeriodsPage","AchievementsPage","BreakdownsPage","GoalsPage","LayoutPage","TextPage","ColorsPage" };
        private static readonly string[] ChartPages = { "ChartPage","DataPage","LabelsPage","TextPage","ColorsPage" };
        private static readonly string[] LookPages = { "LayoutPage","TextPage","ColorsPage" };
        public string CurrentPage { get; private set; }
        private string[] ModePages => ChartOnly ? ChartPages : StatisticsPages;
        public void ShowPage(string page)
        {
            if(Pages == null) return;
            var pages = ModePages;
            if(page == "LookPage") page = ChartOnly ? LastChartLookPage : LastStatisticsLookPage;
            if(!pages.Contains(page)) page = pages[0];
            CurrentPage = page;
            if(ChartOnly) LastChartPage = page; else LastStatisticsPage = page;
            var inLook = LookPages.Contains(page);
            if(inLook) { if(ChartOnly) LastChartLookPage = page; else LastStatisticsLookPage = page; }
            foreach(FrameworkElement section in Pages.Children)
                section.Visibility = !Manager && ((section.Tag as string) ?? string.Empty).Split(' ').Contains(page) ? Visibility.Visible : Visibility.Collapsed;
            foreach(var tab in PageTabs.Child is Panel panel ? panel.Children.OfType<RadioButton>() : Enumerable.Empty<RadioButton>())
            {
                var tag = tab.Tag as string; var look = tag == "LookPage";
                tab.Visibility = look || pages.Contains(tag) ? Visibility.Visible : Visibility.Collapsed;
                if((look ? inLook : tag == page) && tab.IsChecked != true) tab.IsChecked = true;
            }
            SubPageTabs.Visibility = inLook && !Manager ? Visibility.Visible : Visibility.Collapsed;
            foreach(var tab in SubPageTabs.Child is Panel subPanel ? subPanel.Children.OfType<RadioButton>() : Enumerable.Empty<RadioButton>())
            {
                tab.Visibility = pages.Contains(tab.Tag as string) ? Visibility.Visible : Visibility.Collapsed;
                if((tab.Tag as string) == page && tab.IsChecked != true) tab.IsChecked = true;
            }
        }
        private void Page_Checked(object sender,RoutedEventArgs args)
        {
            if(sender is RadioButton button && button.Tag is string page && page != CurrentPage && Pages != null) ShowPage(page);
        }
        private void UpdateMode()
        {
            if(CounterOptions == null) return;
            foreach(var element in new FrameworkElement[] {CounterOptions,AchievementCounterOptions,CounterGridOptions,PeriodOptions,ComparisonOptions,GoalOptions,ComparisonColorOptions,StatisticGroupOptions,RowsOption,ValueTextOptions,CounterLabelStrikeToggle,CounterLabelTextOptions,CounterRenderingOptions,ValueSizeLabel,ValueSizeInput,TileWidthLabel,TileWidthInput}) element.Visibility = ChartOnly ? Visibility.Collapsed : Visibility.Visible;
            ChartOptions.Visibility = ChartDataOptions.Visibility = ChartLabelOptions.Visibility = ChartPaletteOptions.Visibility = ChartOnly && ChildChart ? Visibility.Visible : Visibility.Collapsed;
            ColorsHeading.Text = ChartOnly ? "Colors" : "Global colors";
            GlobalTextColorToggle.CustomColorLabel = ChartOnly ? "Use custom label color" : "Use custom global text color";
            ChartColors.Visibility = ScopeOptions.Visibility = LayoutTextOptions.Visibility = Manager ? Visibility.Collapsed : Visibility.Visible;
            MultiChartOptions.Visibility = Manager ? Visibility.Visible : Visibility.Collapsed;
            PageTabs.Visibility = Manager ? Visibility.Collapsed : Visibility.Visible;
            ShowChartOption.Visibility = Visibility.Collapsed;
            ShowPage(ChartOnly ? LastChartPage : LastStatisticsPage);
            WatchCharts();
        }
        public LibraryStatisticsSettingsView()
        {
            InitializeComponent();
            GoalLookEditor.Presets = ProgressLookEditor.GoalPresets; GoalLookEditor.Placeholders = ProgressLookEditor.GoalPlaceholders; GoalLookEditor.Defaults = () => LibraryStatisticsSettings.DefaultGoalLook();
            UpdateMode();
            // Measures offered by each custom counter list (set here: XAML cannot create these enum values from text).
            CustomPlaytimeCounterListEditor.Tag = new[] { Models.CustomPeriodMeasure.Playtime,Models.CustomPeriodMeasure.GamesPlayed,Models.CustomPeriodMeasure.Sessions,Models.CustomPeriodMeasure.DaysPlayed,Models.CustomPeriodMeasure.AveragePerDay };
            CustomAchievementCounterListEditor.Tag = new[] { Models.CustomPeriodMeasure.Achievements,Models.CustomPeriodMeasure.AchievementDays,Models.CustomPeriodMeasure.AchievementGames };
            ConfigureCounterPicker(CounterPicker, nameof(LibraryStatisticsSettings.AdditionalCounters),
                StatisticsCounter.Total, StatisticsCounter.Installed, StatisticsCounter.Unplayed, StatisticsCounter.Completed,
                StatisticsCounter.TotalPlaytime, StatisticsCounter.AveragePlaytime, StatisticsCounter.PlayedGames);
            ConfigureCounterPicker(PeriodCounterPicker, nameof(LibraryStatisticsSettings.PeriodCounters),
                StatisticsCounter.Today, StatisticsCounter.Week, StatisticsCounter.Month, StatisticsCounter.Year);
            DataContextChanged += (s,e) => { WatchCharts(); UpdateCustomLists(); };
            UpdateCustomLists();
            Loaded += (s,e) => { WatchCharts(); }; Unloaded += (s,e) => { if(observedCharts != null) observedCharts.CollectionChanged -= ChartsChanged; observedCharts = null; };
        }
        private static readonly Dictionary<StatisticsCounter, string> BuiltInCounterProperties =
            new Dictionary<StatisticsCounter, string>
            {
                { StatisticsCounter.Total, nameof(LibraryStatisticsSettings.ShowTotal) },
                { StatisticsCounter.Installed, nameof(LibraryStatisticsSettings.ShowInstalled) },
                { StatisticsCounter.Unplayed, nameof(LibraryStatisticsSettings.ShowUnplayed) },
                { StatisticsCounter.Completed, nameof(LibraryStatisticsSettings.ShowCompleted) },
                { StatisticsCounter.TotalPlaytime, nameof(LibraryStatisticsSettings.ShowPlaytime) },
                { StatisticsCounter.AveragePlaytime, nameof(LibraryStatisticsSettings.ShowAveragePlaytime) },
                { StatisticsCounter.PlayedGames, nameof(LibraryStatisticsSettings.ShowPlayedGames) },
                { StatisticsCounter.Today, nameof(LibraryStatisticsSettings.ShowTodayPlaytime) },
                { StatisticsCounter.Week, nameof(LibraryStatisticsSettings.ShowWeekPlaytime) },
                { StatisticsCounter.Month, nameof(LibraryStatisticsSettings.ShowMonthPlaytime) },
                { StatisticsCounter.Year, nameof(LibraryStatisticsSettings.ShowYearPlaytime) },
            };

        private void ConfigureCounterPicker(ComboBox picker, string collectionName, params StatisticsCounter[] builtIn)
        {
            var choices = new CompositeCollection();
            foreach (var counter in builtIn) choices.Add(new StatisticCounterOption { Counter = counter });
            var extras = new CollectionContainer();
            BindingOperations.SetBinding(extras, CollectionContainer.CollectionProperty,
                new Binding("DataContext." + collectionName) { Source = this });
            choices.Add(extras);
            picker.ItemsSource = choices;
            picker.SelectedIndex = 0;
        }

        private void CounterEnabled_Loaded(object sender, RoutedEventArgs args) => BindCounterEnabled((CheckBox)sender);

        private void CounterEnabled_DataContextChanged(object sender, DependencyPropertyChangedEventArgs args) =>
            BindCounterEnabled((CheckBox)sender);

        private void BindCounterEnabled(CheckBox checkBox)
        {
            if (!(checkBox.DataContext is StatisticCounterOption option))
            {
                BindingOperations.ClearBinding(checkBox, CheckBox.IsCheckedProperty);
                return;
            }

            BuiltInCounterProperties.TryGetValue(option.Counter, out var property);
            checkBox.SetBinding(CheckBox.IsCheckedProperty, new Binding(property == null ? nameof(StatisticCounterOption.Enabled) : "DataContext." + property)
            {
                Source = property == null ? (object)option : this,
                Mode = BindingMode.TwoWay
            });
        }

        private void WatchCharts()
        {
            if(!ChartOnly && DataContext is LibraryStatisticsSettings statisticSettings)
            {
                var api = LandingPageExtension.Instance?.PlayniteApi;
                foreach(var option in statisticSettings.StatisticGroups.Where(item => item != null && item.SupportsSelection))
                {
                    var choices = new List<StatisticSelectionChoice> { new StatisticSelectionChoice { Id = Guid.Empty,Name = option.Group == StatisticGroup.Sources ? "Playnite / no source" : "No platform" } };
                    if(option.Group == StatisticGroup.Sources && api?.Database.Sources != null) choices.AddRange(api.Database.Sources.Select(item => new StatisticSelectionChoice { Id = item.Id,Name = item.Name }).OrderBy(item => item.Name));
                    if(option.Group == StatisticGroup.Platforms && api?.Database.Platforms != null) choices.AddRange(api.Database.Platforms.Select(item => new StatisticSelectionChoice { Id = item.Id,Name = item.Name }).OrderBy(item => item.Name));
                    if(!choices.Any(item => item.Id == option.SelectedId)) choices.Add(new StatisticSelectionChoice { Id = option.SelectedId,Name = "Unavailable saved selection" });
                    if(!option.Choices.Select(item => item.Id+":"+item.Name).SequenceEqual(choices.Select(item => item.Id+":"+item.Name))) { option.Choices.Clear(); foreach(var choice in choices) option.Choices.Add(choice); }
                }
            }
            if(observedCharts != null) observedCharts.CollectionChanged -= ChartsChanged;
            observedCharts = Manager ? (DataContext as LibraryStatisticsSettings)?.ExtraCharts : null;
            if(observedCharts != null) observedCharts.CollectionChanged += ChartsChanged;
            RebuildCharts();
        }
        private void ChartsChanged(object sender,NotifyCollectionChangedEventArgs args) => RebuildCharts();
        private void RebuildCharts()
        {
            if(ExtraChartList == null || !Manager) return;
            var selected = ExtraChartList.SelectedItem;
            var charts = new List<LibraryStatisticsSettings>();
            if(DataContext is LibraryStatisticsSettings settings) { charts.Add(settings); charts.AddRange(settings.ExtraCharts.Where(chart => chart != null)); }
            rebuilding = true; ExtraChartList.ItemsSource = charts;
            ExtraChartList.SelectedItem = charts.Contains(selected) ? selected : charts.FirstOrDefault(); rebuilding = false;
            ShowSelectedChart();
        }
        private void UpdateButtons()
        {
            if(ExtraChartList == null) return;
            var index = ExtraChartList.SelectedIndex; var count = ExtraChartList.Items.Count;
            RemoveChartButton.IsEnabled = count > 1 && index >= 0;
            MoveChartUpButton.IsEnabled = index > 0; MoveChartDownButton.IsEnabled = index >= 0 && index < count-1;
        }
        private void EditCharts_Click(object sender,RoutedEventArgs args)
        {
            if(!(DataContext is LibraryStatisticsSettings settings)) return;
            DependencyObject parent = this;
            while(parent != null && !(parent is StartPageView)) parent = System.Windows.Media.VisualTreeHelper.GetParent(parent);
            if(parent is StartPageView page) { settings.EditCharts = true; page.BeginChartEditing(); }
        }
        private void ResetLabelOffsets_Click(object sender,RoutedEventArgs args)
        { if(DataContext is LibraryStatisticsSettings settings) { settings.LabelOffsetX = settings.LabelOffsetY = 0; foreach(var label in settings.LabelOffsets) label.X = label.Y = 0; } }
        private void GlobalTextColor_Editing(object sender,RoutedEventArgs args)
        {
            if(!(DataContext is LibraryStatisticsSettings settings)) return;
            if(sender is LandingPage.Controls.PopupColorPicker picker) settings.CustomLabelColor = picker.UseCustomColor;
            if(!ChartOnly) settings.ValueColorMode = settings.CustomLabelColor ? StatisticsValueColor.MatchLabels : StatisticsValueColor.Theme;
        }
        private void ThemeValueFont_Click(object sender,RoutedEventArgs args) { if(DataContext is LibraryStatisticsSettings settings) settings.ValueFontFamily = string.Empty; }
        private void ThemeFont_Click(object sender,RoutedEventArgs args) { if(DataContext is LibraryStatisticsSettings settings) settings.LabelFontFamily = string.Empty; }
        // ---- Step 25.4: custom periods (shared list) and counters for them ----
        private void UpdateCustomLists()
        {
            if(CustomPlaytimeCounterList == null) return;
            var settings = DataContext as LibraryStatisticsSettings;
            CustomPlaytimeCounterList.ItemsSource = settings == null ? null : new ListCollectionView(settings.CustomCounters) { Filter = item => item is Models.CustomPeriodCounter counter && !counter.IsAchievement };
            CustomAchievementCounterList.ItemsSource = settings == null ? null : new ListCollectionView(settings.CustomCounters) { Filter = item => item is Models.CustomPeriodCounter counter && counter.IsAchievement };
            CustomPlaytimeCounterList.SelectedIndex = CustomPlaytimeCounterList.HasItems ? 0 : -1;
            CustomAchievementCounterList.SelectedIndex = CustomAchievementCounterList.HasItems ? 0 : -1;
        }
        private void AddPeriod_Click(object sender,RoutedEventArgs args)
        {
            var periods = Models.StatisticsPeriod.Shared;
            periods.Add(new Models.StatisticsPeriod { Name = "Period "+(periods.Count+1) });
        }
        private void DeletePeriod_Click(object sender,RoutedEventArgs args)
        {
            if((sender as FrameworkElement)?.DataContext is Models.StatisticsPeriod period) Models.StatisticsPeriod.Shared.Remove(period);
        }
        private void AddCustomCounter_Click(object sender,RoutedEventArgs args)
        {
            if(!(DataContext is LibraryStatisticsSettings settings)) return;
            var periods = Models.StatisticsPeriod.Shared;
            if(periods.Count == 0) periods.Add(new Models.StatisticsPeriod { Name = "Last 14 days" });
            var achievements = (sender as FrameworkElement)?.Tag as string == "Achievements";
            var row = settings.CounterPlacements.Where(item => item != null).Select(item => item.Row+item.RowSpan-1).Concat(settings.CustomCounters.Select(item => item.Placement.Row+item.Placement.RowSpan-1)).DefaultIfEmpty(0).Max()+1;
            var counter = new Models.CustomPeriodCounter { PeriodId = periods[0].Id, Measure = achievements ? Models.CustomPeriodMeasure.Achievements : Models.CustomPeriodMeasure.Playtime, Placement = new CounterPlacement { Row = Math.Min(100,row) } };
            settings.CustomCounters.Add(counter);
            (achievements ? CustomAchievementCounterList : CustomPlaytimeCounterList).SelectedItem = counter;
        }
        private void RemoveCustomCounter_Click(object sender,RoutedEventArgs args)
        {
            if (!(DataContext is LibraryStatisticsSettings settings) || !((sender as FrameworkElement)?.DataContext is Models.CustomPeriodCounter counter)) return;
            var picker = counter.IsAchievement ? CustomAchievementCounterList : CustomPlaytimeCounterList;
            var index = picker.SelectedIndex;
            settings.CustomCounters.Remove(counter);
            if (picker.HasItems) picker.SelectedIndex = Math.Min(Math.Max(0, index), picker.Items.Count - 1);
        }
        private void ResetCounterPositions_Click(object sender,RoutedEventArgs args) { if(DataContext is LibraryStatisticsSettings settings) settings.ResetCounterPositions(); }
        private void AddChart_Click(object sender,RoutedEventArgs args)
        {
            if(!(DataContext is LibraryStatisticsSettings settings)) return;
            var chart = LibraryStatisticsSettings.CreateChartSettings(); chart.ChartName = "Chart "+(settings.ExtraCharts.Count+2);
            settings.ExtraCharts.Add(chart); ExtraChartList.SelectedItem = chart;
        }
        private void DuplicateChart_Click(object sender,RoutedEventArgs args)
        {
            if(!(DataContext is LibraryStatisticsSettings settings)) return;
            var chart = Models.DashboardProfiles.Clone(ExtraChartList.SelectedItem as LibraryStatisticsSettings ?? settings);
            chart.ExtraCharts.Clear(); chart.ChartName += " copy";
            settings.ExtraCharts.Add(chart); ExtraChartList.SelectedItem = chart;
        }
        private static void CopyChart(LibraryStatisticsSettings from,LibraryStatisticsSettings to)
        {
            var copy = Models.DashboardProfiles.Clone(from);
            foreach(var property in typeof(LibraryStatisticsSettings).GetProperties().Where(property => property.DeclaringType == typeof(LibraryStatisticsSettings) && property.CanRead && property.CanWrite && property.Name != nameof(LibraryStatisticsSettings.ExtraCharts) && property.Name != nameof(LibraryStatisticsSettings.ChartColumns))) property.SetValue(to,property.GetValue(copy));
        }
        private void RemoveChart_Click(object sender,RoutedEventArgs args)
        {
            if(!(DataContext is LibraryStatisticsSettings settings) || settings.ExtraCharts.Count == 0 || !(ExtraChartList.SelectedItem is LibraryStatisticsSettings chart)) return;
            if(ReferenceEquals(chart,settings)) { CopyChart(settings.ExtraCharts[0],settings); settings.ExtraCharts.RemoveAt(0); ExtraChartList.SelectedItem = settings; }
            else settings.ExtraCharts.Remove(chart);
        }
        private void MoveChartUp_Click(object sender,RoutedEventArgs args) => MoveChart(-1);
        private void MoveChartDown_Click(object sender,RoutedEventArgs args) => MoveChart(1);
        private void MoveChart(int offset)
        {
            if(!(DataContext is LibraryStatisticsSettings settings) || !(ExtraChartList.SelectedItem is LibraryStatisticsSettings chart)) return;
            var index = ExtraChartList.SelectedIndex; var target = index+offset;
            if(target < 0 || target >= ExtraChartList.Items.Count) return;
            if(index == 0 || target == 0)
            {
                var oldFirst = Models.DashboardProfiles.Clone(settings); oldFirst.ExtraCharts.Clear();
                CopyChart(settings.ExtraCharts[0],settings); settings.ExtraCharts[0] = oldFirst;
                ExtraChartList.SelectedItem = index == 0 ? oldFirst : settings;
            }
            else { settings.ExtraCharts.Move(index-1,target-1); ExtraChartList.SelectedItem = chart; }
            UpdateButtons();
        }
        private void ExtraChart_SelectionChanged(object sender,SelectionChangedEventArgs args) { if(!rebuilding) ShowSelectedChart(); }
        private void ShowSelectedChart()
        {
            if(ExtraChartEditor == null) return;
            ExtraChartEditor.Content = ExtraChartList.SelectedItem is LibraryStatisticsSettings chart
                ? new LibraryStatisticsSettingsView { ChartOnly = true,ChildChart = true,DataContext = chart } : null;
            UpdateButtons();
        }
    }
}
