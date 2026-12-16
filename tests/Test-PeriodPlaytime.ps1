# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$ErrorActionPreference = 'Stop'
$build = Join-Path (Split-Path $PSScriptRoot -Parent) 'source/StartPage/bin/Release'
Add-Type -AssemblyName PresentationFramework
foreach ($name in @('Newtonsoft.Json','Playnite.SDK','StartPage.SDK','StartPage.SDK.Async','felixkmh.PlayniteCommon','StartPagePlugin')) { [void][Reflection.Assembly]::LoadFrom((Join-Path $build ($name+'.dll'))) }
$now = [datetime]::SpecifyKind([datetime]'2026-11-12T12:00:00',[DateTimeKind]::Local)
$sessions = [Collections.Generic.List[LandingPage.Models.GameActivity.Session]]::new()
function Add-Session([datetime]$local,[uint64]$seconds) { $session = [LandingPage.Models.GameActivity.Session]::new(); $session.DateSession = [datetime]::SpecifyKind($local,[DateTimeKind]::Local).ToUniversalTime(); $session.ElapsedSeconds = $seconds; $sessions.Add($session) }
Add-Session '2026-11-12T09:00:00' 7200
Add-Session '2026-11-11T23:30:00' 3600
Add-Session '2026-11-08T10:00:00' 3600
Add-Session '2026-10-31T23:30:00' 3600
Add-Session '2025-12-31T23:30:00' 3600
Add-Session '2026-11-13T10:00:00' 7200
Add-Session '2026-11-12T11:30:00' 7200
$totals = [LandingPage.Models.PeriodPlaytime]::Calculate($sessions,$now,[DayOfWeek]::Monday)
if($totals.TodaySeconds -ne 10800 -or $totals.WeekSeconds -ne 12600 -or $totals.MonthSeconds -ne 18000 -or $totals.YearSeconds -ne 21600) { throw ('Period totals or split boundary sessions are incorrect: ' + [Newtonsoft.Json.JsonConvert]::SerializeObject($totals)) }
$sunday = [LandingPage.Models.PeriodPlaytime]::Calculate($sessions,$now,[DayOfWeek]::Sunday)
if($sunday.WeekSeconds -ne 16200) { throw 'Custom week start did not include Sunday' }
$empty = [LandingPage.Models.PeriodPlaytime]::Calculate([LandingPage.Models.GameActivity.Session[]]@(),$now,[DayOfWeek]::Monday)
if($empty.TodaySeconds -ne 0 -or $empty.YearSeconds -ne 0) { throw 'Empty history should produce zero recorded hours' }
$session = [LandingPage.Models.GameActivity.Session]::new(); $session.DateSession = [datetime]::SpecifyKind($now.AddHours(-1).ToUniversalTime(),[DateTimeKind]::Unspecified); $session.ElapsedSeconds = 3600
$legacy = [LandingPage.Models.PeriodPlaytime]::Calculate([LandingPage.Models.GameActivity.Session[]]@($session),$now,[DayOfWeek]::Monday)
if($legacy.TodaySeconds -ne 3600) { throw 'Offset-less legacy UTC timestamps were interpreted incorrectly' }
$options = [LandingPage.Settings.LibraryStatisticsSettings]::new(); $options.ShowTodayPlaytime = $true; $options.ShowWeekPlaytime = $true; $options.ShowMonthPlaytime = $true; $options.ShowYearPlaytime = $true; $options.WeekStartsOn = [DayOfWeek]::Sunday
$clone = [LandingPage.Models.DashboardProfiles].GetMethod('Clone').MakeGenericMethod([LandingPage.Settings.LibraryStatisticsSettings]).Invoke($null,@($options))
if(!$clone.ShowTodayPlaytime -or !$clone.ShowWeekPlaytime -or !$clone.ShowMonthPlaytime -or !$clone.ShowYearPlaytime -or $clone.WeekStartsOn -ne [DayOfWeek]::Sunday) { throw 'Period settings did not persist in profiles' }
'PASS: day/week/month/year totals, local calendar boundaries, cross-midnight/month/year sessions, custom week start, ongoing/future limits, legacy timestamps, empty history and settings persistence.'

# Step 25.4: previous periods, same point in the previous period, rolling windows, days played and streaks.
$p = $totals
$expected = @{ YesterdaySeconds = 1800; YesterdayToDateSeconds = 0; LastWeekSeconds = 3600; LastMonthSeconds = 1800; LastYearSeconds = 1800; Last7DaysSeconds = 16200; Last30DaysSeconds = 19800; Previous7DaysSeconds = 3600; SessionsWeek = 3; DaysPlayedMonth = 4; DaysPlayedYear = 6; CurrentStreak = 2; LongestStreak = 2 }
foreach($name in $expected.Keys) { if($p.$name -ne $expected[$name]) { throw ("$name was " + $p.$name + ", expected " + $expected[$name]) } }
# Same point in the previous week: Monday 00:00 to Thursday 12:00 of last week.
$toDate = [Collections.Generic.List[LandingPage.Models.GameActivity.Session]]::new()
foreach($item in @(@('2026-11-04T10:00:00',3600),@('2026-11-07T10:00:00',3600))) { $s = [LandingPage.Models.GameActivity.Session]::new(); $s.DateSession = [datetime]::SpecifyKind([datetime]$item[0],[DateTimeKind]::Local).ToUniversalTime(); $s.ElapsedSeconds = $item[1]; $toDate.Add($s) }
$weekCompare = [LandingPage.Models.PeriodPlaytime]::Calculate($toDate,$now,[DayOfWeek]::Monday)
if($weekCompare.LastWeekSeconds -ne 7200 -or $weekCompare.LastWeekToDateSeconds -ne 3600) { throw 'Last week to date should stop at the same point of the week' }
# Games played and buckets use the game of each session.
$gameA = [guid]::NewGuid(); $gameB = [guid]::NewGuid()
$withGames = @(
 [LandingPage.Models.PeriodSession]@{ GameId = $gameA; DateSession = [datetime]::SpecifyKind([datetime]'2026-11-10T10:00:00',[DateTimeKind]::Local).ToUniversalTime(); ElapsedSeconds = 3600 },
 [LandingPage.Models.PeriodSession]@{ GameId = $gameB; DateSession = [datetime]::SpecifyKind([datetime]'2026-11-11T10:00:00',[DateTimeKind]::Local).ToUniversalTime(); ElapsedSeconds = 1800 },
 [LandingPage.Models.PeriodSession]@{ GameId = $gameA; DateSession = [datetime]::SpecifyKind([datetime]'2026-10-20T10:00:00',[DateTimeKind]::Local).ToUniversalTime(); ElapsedSeconds = 7200 })
$games = [LandingPage.Models.PeriodPlaytime]::Calculate([LandingPage.Models.PeriodSession[]]$withGames,$now,[DayOfWeek]::Monday)
if($games.GamesPlayedWeek -ne 2 -or $games.GamesPlayedMonth -ne 2 -or $games.SessionsMonth -ne 2) { throw 'Games played or sessions per period are wrong' }
$buckets = [LandingPage.Models.PeriodPlaytime]::SessionBuckets([LandingPage.Models.PeriodSession[]]$withGames,$now,[LandingPage.Settings.StatisticsTimeBucket]::Month,3,[DayOfWeek]::Monday)
if($buckets.Count -ne 3 -or $buckets[0].Seconds -ne 0 -or $buckets[1].Seconds -ne 7200 -or $buckets[1].Games -ne 1 -or $buckets[2].Seconds -ne 5400 -or $buckets[2].Games -ne 2 -or $buckets[2].Start -ne [datetime]'2026-11-01') { throw 'Monthly session buckets are wrong' }
$days = [LandingPage.Models.PeriodPlaytime]::Buckets($now,[LandingPage.Settings.StatisticsTimeBucket]::Week,2,[DayOfWeek]::Monday)
if($days[1].Start -ne [datetime]'2026-11-09' -or $days[0].Start -ne [datetime]'2026-11-02') { throw 'Weekly buckets should start on the chosen weekday' }
# Comparison text and formats (DecimalHours keeps the old "N1 h" text).
if([LandingPage.Models.PeriodPlaytime]::Format(5400,[LandingPage.Models.ShelfPlaytimeFormat]::DecimalHours) -ne (1.5).ToString('N1')+' h' -or [LandingPage.Models.PeriodPlaytime]::Format(5400,[LandingPage.Models.ShelfPlaytimeFormat]::HoursMinutes) -ne '1 h 30 min') { throw 'Playtime formats are wrong' }
'PASS: previous periods, same point in the previous period, rolling 7/30 days, games/sessions/days played, streaks, session buckets and playtime formats.'
# Comparison and goal decorations on a counter tile.
$flags = [Reflection.BindingFlags]'Instance,NonPublic,Public'
$view = [LandingPage.Views.LibraryStatisticsView]::new()
$view.Settings.Comparison = [LandingPage.Settings.StatisticsComparison]::ToDate
$view.Settings.ShowWeekPlaytime = $true
$view.Settings.EnsureStatisticOptions()
($view.Settings.CounterPlacements | Where-Object Counter -eq ([LandingPage.Settings.StatisticsCounter]::Week)).Goal = 2
$view.GetType().GetField('periodTotals',$flags).SetValue($view,$weekCompare)
$tile = [Windows.Controls.StackPanel]::new()
$view.GetType().GetMethod('DecorateCounter',$flags).Invoke($view,@($tile,[LandingPage.Settings.StatisticsCounter]::Week))
$texts = @($tile.Children | Where-Object { $_ -is [Windows.Controls.TextBlock] } | ForEach-Object Text)
if(!($texts -match 'vs last week') -or !($texts -match [char]0x25BC)) { throw ('Falling comparison text missing: ' + ($texts -join '|')) }
$goal = @($tile.Children | Where-Object Name -eq 'StatisticGoal')
function Get-Logical($root) { $root; foreach($child in [Windows.LogicalTreeHelper]::GetChildren($root)) { if($child -is [Windows.DependencyObject]) { Get-Logical $child } } }
$goalText = @(Get-Logical $goal[0] | Where-Object Name -eq 'StatisticGoalText')
if($goal.Count -ne 1 -or !(@(Get-Logical $goal[0]) | Where-Object { $_ -is [Windows.Controls.Border] -or $_ -is [Windows.Controls.ProgressBar] }) -or $goalText.Count -ne 1 -or $goalText[0].Text -notmatch '^0([.,]0)? h of 2([.,]0)? h \(0%\)$') { throw ('Goal bar or text missing: ' + ($goalText | ForEach-Object Text)) }
# Step 25.4: goals use the shared progress look (shelf styles, colors, text templates, trophy).
$view.Settings.GoalLook.AchievementStyle = [LandingPage.Models.ShelfAchievementStyle]::Ring; $view.Settings.GoalLook.AchievementCustomColors = $true; $view.Settings.GoalLook.AchievementBarColor = '#FF112233'; $view.Settings.GoalLook.ShowAchievementTrophy = $true
$view.Settings.GoalLook.AchievementStyle = [LandingPage.Models.ShelfAchievementStyle]::RingAndText; $view.Settings.GoalLook.AchievementTextTemplate = '{remaining} left of {goal}'
$tile = [Windows.Controls.StackPanel]::new(); $view.GetType().GetMethod('DecorateCounter',$flags).Invoke($view,@($tile,[LandingPage.Settings.StatisticsCounter]::Week))
$parts = @(Get-Logical @($tile.Children | Where-Object Name -eq 'StatisticGoal')[0])
$arc = @($parts | Where-Object { $_ -is [Windows.Shapes.Path] -and $_.Stroke -is [Windows.Media.SolidColorBrush] -and $_.Stroke.Color.ToString() -eq '#FF112233' })
if(!$arc -or !(@($parts | Where-Object Name -eq 'StatisticGoalText')[0].Text -match '^2([.,]0)? h left of 2([.,]0)? h$') -or @($parts | Where-Object { $_ -is [Windows.Shapes.Path] -and $_.Width -gt 0 -and $_.Stretch -eq 'Uniform' }).Count -lt 1) { throw 'Goal ring, own color, template or trophy failed' }
$view.Settings.GoalLook = [LandingPage.Settings.LibraryStatisticsSettings]::DefaultGoalLook()
$view.Settings.ComparisonFormat = [LandingPage.Settings.StatisticsComparisonFormat]::PreviousValue
$tile = [Windows.Controls.StackPanel]::new(); $view.GetType().GetMethod('DecorateCounter',$flags).Invoke($view,@($tile,[LandingPage.Settings.StatisticsCounter]::Week))
if(!(@($tile.Children)[0].Text -like 'Last week: *')) { throw 'Previous value comparison format failed' }
$view.Settings.Comparison = [LandingPage.Settings.StatisticsComparison]::Off
$tile = [Windows.Controls.StackPanel]::new(); $view.GetType().GetMethod('DecorateCounter',$flags).Invoke($view,@($tile,[LandingPage.Settings.StatisticsCounter]::Today))
if($tile.Children.Count -ne 0) { throw 'Counters without a goal or comparison should stay unchanged' }
# New options persist in profiles; old settings without them load with neutral defaults.
$saved = [LandingPage.Settings.LibraryStatisticsSettings]::new(); $saved.EnsureStatisticOptions()
$saved.PlaytimeFormat = [LandingPage.Models.ShelfPlaytimeFormat]::HoursMinutes; $saved.Comparison = [LandingPage.Settings.StatisticsComparison]::WholePeriod; $saved.GoalLook.AchievementStyle = [LandingPage.Models.ShelfAchievementStyle]::Segments; $saved.GoalLook.AchievementFill = [LandingPage.Models.ShelfAchievementFill]::Glow
$saved.TimeBucket = [LandingPage.Settings.StatisticsTimeBucket]::Week; $saved.TimeBucketCount = 26; $saved.ChartSort = [LandingPage.Settings.StatisticsChartSort]::Name; $saved.ShowTrendLine = $true; $saved.ChartGoal = 12; $saved.ShowCenterTotal = $true; $saved.CombineOtherGroups = $false
$saved.Breakdown = [LandingPage.Settings.StatisticsBreakdown]::PlaytimeOverTime; $saved.ChartStyle = [LandingPage.Settings.StatisticsChartStyle]::Area
($saved.PeriodCounters | Where-Object Counter -eq ([LandingPage.Settings.StatisticsCounter]::CurrentStreak)).Enabled = $true
($saved.CounterPlacements | Where-Object Counter -eq ([LandingPage.Settings.StatisticsCounter]::Completed)).Goal = 100
$round = [LandingPage.Models.DashboardProfiles].GetMethod('Clone').MakeGenericMethod([LandingPage.Settings.LibraryStatisticsSettings]).Invoke($null,@($saved))
if($round.PlaytimeFormat -ne 'HoursMinutes' -or $round.Comparison -ne 'WholePeriod' -or $round.GoalLook.AchievementBarType -ne 'Segments' -or $round.GoalLook.AchievementFill -ne 'Glow' -or [object]::ReferenceEquals($round.GoalLook,$saved.GoalLook) -or $round.TimeBucket -ne 'Week' -or $round.TimeBucketCount -ne 26 -or $round.ChartSort -ne 'Name' -or !$round.ShowTrendLine -or $round.ChartGoal -ne 12 -or !$round.ShowCenterTotal -or $round.CombineOtherGroups -or $round.Breakdown -ne 'PlaytimeOverTime' -or $round.ChartStyle -ne 'Area') { throw 'Step 25.4 chart/counter options did not persist' }
if(!($round.PeriodCounters | Where-Object Counter -eq ([LandingPage.Settings.StatisticsCounter]::CurrentStreak)).Enabled -or ($round.CounterPlacements | Where-Object Counter -eq ([LandingPage.Settings.StatisticsCounter]::Completed)).Goal -ne 100 -or !$round.NeedsSessionHistory) { throw 'Period counters or goals did not persist' }
$legacy = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"ShowTotal":true,"ChartStyle":3,"Breakdown":8,"CounterPlacements":[{"Counter":0,"Row":2,"Column":1}]}',[LandingPage.Settings.LibraryStatisticsSettings]); $legacy.EnsureStatisticOptions()
if($legacy.ChartStyle -ne 'VerticalBars' -or $legacy.Breakdown -ne 'PlaytimeRanges' -or $legacy.Comparison -ne 'Off' -or $legacy.PlaytimeFormat -ne 'DecimalHours' -or $legacy.PeriodCounters.Count -ne 14 -or @($legacy.PeriodCounters | Where-Object Enabled).Count -ne 0 -or $legacy.CounterPlacements[0].Goal -ne 0 -or $legacy.CounterPlacements[0].Row -ne 2 -or $legacy.NeedsSessionHistory) { throw 'Old statistics settings did not load with neutral step 25.4 defaults' }
'PASS: comparison and goal decorations, step 25.4 options in profiles and old settings loading unchanged.'

# Step 25.4: achievement counters and achievements by period.
$g1 = [guid]::NewGuid(); $g2 = [guid]::NewGuid(); $g3 = [guid]::NewGuid(); $hiddenGame = [guid]::NewGuid()
$achGames = [Collections.Generic.List[Tuple[guid,int,int]]]::new()
foreach($row in @(@($g1,10,10),@($g2,3,12),@($g3,0,8),@($hiddenGame,5,5))) { $achGames.Add([Tuple]::Create([guid]$row[0],[int]$row[1],[int]$row[2])) }
$achUnlocks = [Collections.Generic.List[Tuple[guid,string,datetime]]]::new()
function Add-Unlock($game,$name,[datetime]$local) { $achUnlocks.Add([Tuple]::Create([guid]$game,[string]$name,[datetime]::SpecifyKind($local,[DateTimeKind]::Local).ToUniversalTime())) }
Add-Unlock $g1 'Today A' '2026-11-12T09:00:00'; Add-Unlock $g2 'Today B' '2026-11-12T11:30:00'; Add-Unlock $g1 'Yesterday' '2026-11-11T20:00:00'
Add-Unlock $g2 'Last week' '2026-11-04T10:00:00'; Add-Unlock $g2 'Last week late' '2026-11-07T10:00:00'; Add-Unlock $g1 'October' '2026-10-20T10:00:00'
Add-Unlock $hiddenGame 'Hidden' '2026-11-12T10:00:00'
$included = [Collections.Generic.HashSet[guid]]::new(); foreach($id in @($g1,$g2,$g3)) { [void]$included.Add($id) }
$ach = [LandingPage.Models.AchievementStatistics]::Calculate($achGames,$achUnlocks,$included,$now,[DayOfWeek]::Monday)
$expectedAch = @{ Unlocked = 13; Total = 30; Remaining = 17; GamesWithAchievements = 3; PerfectGames = 1; StartedGames = 1; Today = 2; Yesterday = 1; Week = 3; LastWeek = 2; LastWeekToDate = 1; Month = 5; LastMonth = 1; Last7Days = 4; DaysWithUnlocksMonth = 4; DatedUnlocks = 6; LatestName = 'Today B' }
foreach($name in $expectedAch.Keys) { if($ach.$name -ne $expectedAch[$name]) { throw ("Achievement $name was " + $ach.$name + ", expected " + $expectedAch[$name]) } }
if([Math]::Abs($ach.CompletionPercent - 43.333) -gt .01 -or [Math]::Abs($ach.AverageGamePercent - 41.667) -gt .01) { throw 'Achievement completion percentages are wrong' }
# Rendered on the widget with comparisons and goals.
$achView = [LandingPage.Views.LibraryStatisticsView]::new()
$achView.Settings.EnsureStatisticOptions(); $achView.Settings.Comparison = [LandingPage.Settings.StatisticsComparison]::ToDate
($achView.Settings.CounterPlacements | Where-Object Counter -eq ([LandingPage.Settings.StatisticsCounter]::PerfectGames)).Goal = 4
$achView.GetType().GetField('achievementTotals',$flags).SetValue($achView,$ach)
if($achView.GetType().GetMethod('AchievementValue',$flags).Invoke($achView,@([LandingPage.Settings.StatisticsCounter]::AchievementCompletion)) -notmatch '^43[.,]3%$') { throw 'Achievement completion value text is wrong' }
$tile = [Windows.Controls.StackPanel]::new(); $achView.GetType().GetMethod('DecorateCounter',$flags).Invoke($achView,@($tile,[LandingPage.Settings.StatisticsCounter]::AchievementsWeek))
if(!(@($tile.Children)[0].Text -match '2 \(\+200%\) vs last week')) { throw ('Achievement week comparison wrong: ' + @($tile.Children)[0].Text) }
$tile = [Windows.Controls.StackPanel]::new(); $achView.GetType().GetMethod('DecorateCounter',$flags).Invoke($achView,@($tile,[LandingPage.Settings.StatisticsCounter]::PerfectGames))
if(@($tile.Children | Where-Object Name -eq 'StatisticGoal').Count -ne 1) { throw 'Achievement goal is not drawn' }
$achSettings = [LandingPage.Settings.LibraryStatisticsSettings]::new(); $achSettings.EnsureStatisticOptions()
if($achSettings.NeedsAchievements -or $achSettings.AchievementCounters.Count -ne 20) { throw 'Achievement counters should exist and start off' }
($achSettings.AchievementCounters | Where-Object Counter -eq ([LandingPage.Settings.StatisticsCounter]::AchievementsMonth)).Enabled = $true
$achRound = [LandingPage.Models.DashboardProfiles].GetMethod('Clone').MakeGenericMethod([LandingPage.Settings.LibraryStatisticsSettings]).Invoke($null,@($achSettings))
if(!$achRound.NeedsAchievements -or !$achRound.NeedsAchievementDates -or !$achRound.IsCounterEnabled([LandingPage.Settings.StatisticsCounter]::AchievementsMonth)) { throw 'Achievement counters did not persist' }
'PASS: achievement totals, perfect/in-progress games, completion, unlocks by period with scope, comparison, goal and persistence.'

# Step 25.4: custom periods (shared list), range totals, custom-period counters and chart periods.
$p14 = [LandingPage.Models.StatisticsPeriod]::new(); $p14.Kind = 'LastDays'; $p14.Amount = 14
$s = [datetime]::MinValue; $e = [datetime]::MinValue
$p14.Resolve($now,[DayOfWeek]::Monday,[ref]$s,[ref]$e); if($s -ne $now.AddDays(-14) -or $e -ne $now) { throw 'Last 14 days range is wrong' }
$cal = [LandingPage.Models.StatisticsPeriod]::new(); $cal.Kind = 'CalendarPeriods'; $cal.Unit = 'Month'; $cal.Amount = 1
$cal.Resolve($now,[DayOfWeek]::Monday,[ref]$s,[ref]$e); if($s -ne [datetime]'2026-10-01') { throw 'Calendar months range is wrong' }
$fixed = [LandingPage.Models.StatisticsPeriod]::new(); $fixed.Kind = 'DateRange'; $fixed.From = [datetime]'2026-11-04'; $fixed.To = [datetime]'2026-11-07'
$fixed.Resolve($now,[DayOfWeek]::Monday,[ref]$s,[ref]$e); if($s -ne [datetime]'2026-11-04' -or $e -ne [datetime]'2026-11-08') { throw 'Date range should include its last day' }
$range = [LandingPage.Models.RangeTotals]::Calculate([LandingPage.Models.PeriodSession[]]$withGames,$achUnlocks,[datetime]'2026-11-01',$now,$now)
if($range.Seconds -ne 5400 -or $range.Games.Count -ne 2 -or $range.Sessions -ne 2 -or $range.Days.Count -ne 2 -or $range.Achievements -ne 6 -or $range.GameAchievements.Count -ne 3 -or $range.GameSeconds[$gameA] -ne 3600) { throw ('Range totals are wrong: ' + [Newtonsoft.Json.JsonConvert]::SerializeObject($range)) }
if($range.Value([LandingPage.Models.CustomPeriodMeasure]::GamesPlayed) -ne 2 -or $range.Value([LandingPage.Models.CustomPeriodMeasure]::AchievementDays) -ne 4) { throw 'Custom measures are wrong' }
# A custom-period counter on the widget: value, comparison with the period before, goal, own position.
$shared = [LandingPage.Models.StatisticsPeriod]::Shared
if($shared.Count -lt 3) { throw 'Default custom periods are missing' }
$customView = [LandingPage.Views.LibraryStatisticsView]::new(); $customView.Settings.Comparison = 'WholePeriod'
$clockNow = $now; $customView.GetType().GetField('Clock',$flags).SetValue($customView,[Func[datetime]]{ $clockNow })
$customView.GetType().GetField('historySessions',$flags).SetValue($customView,[Collections.Generic.List[LandingPage.Models.PeriodSession]]$withGames)
$counter = [LandingPage.Models.CustomPeriodCounter]::new(); $counter.PeriodId = $shared[0].Id; $counter.Measure = 'GamesPlayed'; $counter.Placement.Goal = 4
$customView.Settings.CustomCounters.Add($counter)
$panel = [Windows.Controls.WrapPanel]::new()
$customView.GetType().GetMethod('AddCustomCounters',$flags).Invoke($customView,@($panel,$false))
$tile = @($panel.Children)[0]; $texts = @(Get-Logical $tile | Where-Object { $_ -is [Windows.Controls.TextBlock] } | ForEach-Object Text)
if($tile.Name -ne 'CustomPeriodCounter' -or ($texts -notcontains '2') -or !($texts -match 'Games played') -or !($texts -match 'vs the period before') -or !($texts -match '2 of 4')) { throw ('Custom period counter is wrong: ' + ($texts -join '|')) }
$counter.PeriodId = [guid]::NewGuid(); $panel = [Windows.Controls.WrapPanel]::new(); $customView.GetType().GetMethod('AddCustomCounters',$flags).Invoke($customView,@($panel,$false))
if(!(@(Get-Logical @($panel.Children)[0] | Where-Object { $_ -is [Windows.Controls.TextBlock] } | ForEach-Object Text) -contains 'Period deleted')) { throw 'A deleted period is not shown as deleted' }
# Persistence: custom counters and chart periods in profiles; the shared list in the StartPage settings and profiles.
$customSettings = [LandingPage.Settings.LibraryStatisticsSettings]::new(); $customSettings.CustomCounters.Add($counter); $customSettings.ChartPeriod = 'Custom'; $customSettings.ChartPeriodId = $shared[1].Id; $customSettings.Breakdown = 'AchievementsByGame'
$customRound = [LandingPage.Models.DashboardProfiles].GetMethod('Clone').MakeGenericMethod([LandingPage.Settings.LibraryStatisticsSettings]).Invoke($null,@($customSettings))
if($customRound.CustomCounters.Count -ne 1 -or $customRound.CustomCounters[0].Measure -ne 'GamesPlayed' -or $customRound.CustomCounters[0].Placement.Goal -ne 4 -or $customRound.ChartPeriod -ne 'Custom' -or $customRound.ChartPeriodId -ne $shared[1].Id -or $customRound.Breakdown -ne 'AchievementsByGame' -or !$customRound.NeedsSessionHistory) { throw 'Custom counters or chart period did not persist' }
$periodsProperty = [LandingPage.LandingPageSettings].GetProperty('StatisticsPeriods')
$pluginSettings = [LandingPage.LandingPageSettings]::new(); $pluginPeriods = $periodsProperty.GetValue($pluginSettings); $pluginPeriods[0].Name = 'Holidays'
$listType = [Collections.ObjectModel.ObservableCollection[LandingPage.Models.StatisticsPeriod]]
$roundPeriods = [Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($pluginPeriods),$listType)
if($roundPeriods.Count -ne 3 -or $roundPeriods[0].Name -ne 'Holidays' -or $roundPeriods[0].Id -ne $pluginPeriods[0].Id -or $roundPeriods[1].Kind -ne 'LastMonths') { throw 'Shared periods did not persist' }
$periodsProperty.SetValue($pluginSettings,$null); if($periodsProperty.GetValue($pluginSettings).Count -ne 3) { throw 'Missing periods should get the defaults' }
if(![LandingPage.Models.DashboardProfiles].GetField('sharedNames',[Reflection.BindingFlags]'Static,NonPublic').GetValue($null).Contains('StatisticsPeriods')) { throw 'Shared periods are not kept in dashboard profiles' }
$oldPlugin = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{}',[LandingPage.LandingPageSettings]); if($periodsProperty.GetValue($oldPlugin).Count -ne 3) { throw 'Old settings should get the default periods' }
# The library index can total only the games and session time in a period (charts with a period).
$index = [LandingPage.Models.LibraryStatisticsIndex]::new()
$gameOne = [Playnite.SDK.Models.Game]::new(); $gameOne.Id = $gameA; $gameOne.Playtime = 999999; $gameTwo = [Playnite.SDK.Models.Game]::new(); $gameTwo.Id = [guid]::NewGuid(); $gameTwo.Playtime = 5000
$index.Update($gameOne); $index.Update($gameTwo)
$periodSeconds = [Collections.Generic.Dictionary[guid,decimal]]::new(); $periodSeconds[$gameA] = 3600
$periodTotals = $index.Calculate([LandingPage.Settings.LibraryStatisticsSettings]::new(),$null,$periodSeconds)
if($periodTotals.Total -ne 1 -or $periodTotals.PlaytimeSeconds -ne 3600 -or $index.Calculate([LandingPage.Settings.LibraryStatisticsSettings]::new()).Total -ne 2) { throw 'Period totals in the library index are wrong' }
'PASS: custom periods, range totals, custom-period counters (value, comparison, goal, deleted period), chart periods, shared list persistence and period totals.'
