# Run after a Release build using Windows PowerShell: powershell.exe -STA -File tests/Test-AdvancedShelfRules.ps1
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$buildDir = Join-Path $projectRoot 'source\StartPage\bin\Release'
Add-Type -AssemblyName PresentationFramework
foreach ($name in @('Gu.Wpf.NumericInput', 'Newtonsoft.Json', 'Playnite.SDK', 'StartPage.SDK', 'StartPage.SDK.Async', 'felixkmh.PlayniteCommon', 'StartPagePlugin')) {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $buildDir ($name + '.dll')))
}
$today = [datetime]'2026-11-10T12:00:00'
function Assert-Rule($game, $settings, [bool]$expected, [string]$label) {
    if ([LandingPage.Models.ShelfFilterRules]::Matches($game, $settings, $today) -ne $expected) { throw $label }
}
$game = [Playnite.SDK.Models.Game]::new()
$rules = [LandingPage.Models.ShelveProperties]::new()
Assert-Rule $game $rules $true 'Defaults should accept an ordinary game'
$rules.NeverPlayedOnly = $true
Assert-Rule $game $rules $true 'Never played should accept zero time with no activity'
$game.Playtime = 1
Assert-Rule $game $rules $false 'Recorded playtime is not never played'
$game.Playtime = 0; $game.LastActivity = $today.AddDays(-90)
Assert-Rule $game $rules $false 'Recorded activity is not never played'
$rules.ResetAdvancedFilters(); $rules.UseInactivityRule = $true; $rules.InactiveDays = 90
Assert-Rule $game $rules $true 'Inactivity cutoff day should be included'
$game.LastActivity = $today.AddDays(-89)
Assert-Rule $game $rules $false 'Recently played game should be excluded'
$game.LastActivity = $null
Assert-Rule $game $rules $false 'Never played is omitted from inactivity unless selected'
$rules.IncludeNeverPlayedInInactivity = $true
Assert-Rule $game $rules $true 'Never played option should work'
$game.Playtime = 1
Assert-Rule $game $rules $false 'Unknown last activity with playtime is not never played'
$rules.ResetAdvancedFilters(); $rules.UseMinimumAddedAge = $true; $rules.MinimumAddedDays = 7
$rules.UseMaximumAddedAge = $true; $rules.MaximumAddedDays = 30
foreach ($days in @(7, 15, 30)) {
    $game.Added = $today.AddDays(-$days)
    Assert-Rule $game $rules $true ('Added range should include day ' + $days)
}
foreach ($days in @(-1, 0, 6, 31)) {
    $game.Added = $today.AddDays(-$days)
    Assert-Rule $game $rules $false ('Added range should omit day ' + $days)
}
$game.Added = $null
Assert-Rule $game $rules $false 'Missing added date should not match a date range'
$rules.MinimumAddedDays = 31; $game.Added = $today.AddDays(-30)
Assert-Rule $game $rules $false 'Contradictory range should match nothing'
$rules.ResetAdvancedFilters()
$tagA = [guid]::NewGuid(); $tagB = [guid]::NewGuid(); $category = [guid]::NewGuid()
$game.TagIds = [Collections.Generic.List[guid]]::new(); $game.TagIds.Add($tagA)
$game.CategoryIds = [Collections.Generic.List[guid]]::new()
[void]$rules.Tags.Add($tagA); [void]$rules.Categories.Add($category)
Assert-Rule $game $rules $false 'All include groups must match by default'
$rules.FilterMatchMode = [LandingPage.Models.ShelfMatchMode]::Any
Assert-Rule $game $rules $true 'Any include group should allow a matching tag'
$rules.TagFilterAction = [LandingPage.Models.ShelfFilterAction]::Exclude
Assert-Rule $game $rules $false 'Exclusion must veto a game even in any mode'
$rules.TagFilterAction = [LandingPage.Models.ShelfFilterAction]::Include
$rules.Categories.Clear(); [void]$rules.Tags.Add($tagB)
Assert-Rule $game $rules $true 'Any selected value within a group should be the default'
$rules.MatchAllSelectedValues = $true
Assert-Rule $game $rules $false 'All selected tags should require both tags'
$game.TagIds.Add($tagB)
Assert-Rule $game $rules $true 'All selected tags should accept both tags'
$rules.Tags.Clear(); [void]$rules.Tags.Add([guid]::Empty)
Assert-Rule $game $rules $false 'None should not match populated tags'
$game.TagIds.Clear()
Assert-Rule $game $rules $true 'None should match empty tags'
$rules.TagFilterAction = [LandingPage.Models.ShelfFilterAction]::Exclude
Assert-Rule $game $rules $false 'Excluding None should exclude empty tags'
$rules.Tags.Clear(); $rules.FavoritesOnly = $true
Assert-Rule $game $rules $false 'Any matching mode must not bypass favorites-only'
$rules.FavoritesOnly = $false; $game.Hidden = $true
Assert-Rule $game $rules $false 'Hidden-game gate must remain mandatory'
$game.Hidden = $false; $rules.InstalledOnly = $true
Assert-Rule $game $rules $false 'Installation gate must remain mandatory'
$rules.InstalledOnly = $false
$source = [guid]::NewGuid(); $game.SourceId = $source; [void]$rules.Sources.Add($source)
Assert-Rule $game $rules $true 'Source inclusion should work'
$rules.SourceFilterAction = [LandingPage.Models.ShelfFilterAction]::Exclude
Assert-Rule $game $rules $false 'Source exclusion should work'
$rules.NeverPlayedOnly = $true; $rules.MinimumAddedDays = 99
$copy = [Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($rules), [LandingPage.Models.ShelveProperties])
if (!$copy.NeverPlayedOnly -or $copy.MinimumAddedDays -ne 99 -or !$copy.ExcludedSources.Contains($source) -or $copy.Sources.Count -ne 0) { throw 'Existing exclusion migration failed' }
$copy.ResetAdvancedFilters()
if ($copy.NeverPlayedOnly -or $copy.UseInactivityRule -or $copy.MatchAllSelectedValues -or $copy.FilterMatchMode -ne [LandingPage.Models.ShelfMatchMode]::All -or $copy.SourceFilterAction -ne [LandingPage.Models.ShelfFilterAction]::Include) { throw 'Reset advanced rules failed' }
$rules = [LandingPage.Models.ShelveProperties]::new()
$game.TagIds.Clear(); $game.TagIds.Add($tagA)
[void]$rules.Tags.Add($tagA); [void]$rules.ExcludedTags.Add($tagB)
Assert-Rule $game $rules $true 'A matching included tag should pass when an excluded tag is absent'
$game.TagIds.Add($tagB)
Assert-Rule $game $rules $false 'Include and exclude must work together in the same group'
$rules.FilterMatchMode = [LandingPage.Models.ShelfMatchMode]::Any
Assert-Rule $game $rules $false 'Any include mode must not bypass independent exclusions'
$game.TagIds.Remove($tagB) | Out-Null
[void]$rules.ExcludedTags.Add($tagA)
Assert-Rule $game $rules $false 'An identical include/exclude choice must exclude the game'
$copy = [Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($rules), [LandingPage.Models.ShelveProperties])
if (!$copy.Tags.Contains($tagA) -or !$copy.ExcludedTags.Contains($tagA) -or !$copy.ExcludedTags.Contains($tagB)) { throw 'Independent selections did not persist' }
$copy.ResetAdvancedFilters()
if ($copy.ExcludedTags.Count -ne 0) { throw 'Reset did not clear exclusions' }
$rules.NumberOfGames = 120
$many = [Playnite.SDK.Models.Game[]]::new(200)
if (@([LandingPage.Models.ShelfFilterRules]::SelectWindow($many, $rules, 0)).Count -ne 120) { throw 'Shelf count is still capped' }
$rules.UnlimitedGames = $true
if (@([LandingPage.Models.ShelfFilterRules]::SelectWindow($many, $rules, 7)).Count -ne 193) { throw 'Unlimited shelf/skip behavior failed' }
$legacy = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{}', [LandingPage.Models.ShelveProperties])
if ($legacy.NeverPlayedOnly -or $legacy.UseMinimumAddedAge -or $legacy.UseMaximumAddedAge -or $legacy.FilterMatchMode -ne [LandingPage.Models.ShelfMatchMode]::All) { throw 'Legacy defaults changed' }
# Step 25.2: range rules, secondary sort, presets and selection-only properties.
foreach ($name in 'UseRecentActivityRule','UsePlaytimeRule','UsePlayCountRule','UseScoreRule','UseReleaseYearRule','UseRecentlyModifiedRule','UseSecondarySort','UseCustomCoverWidth') {
    if ($legacy.$name) { throw ('New rule is on for saved shelves: ' + $name) }
}
if (!$legacy.ShowShelfName -or $legacy.MaximumScore -ne 100 -or $legacy.CoverWidth -ne 140) { throw 'New shelf defaults changed' }
$rangeGame = [Playnite.SDK.Models.Game]::new(); $rangeGame.Name = 'Range'
$range = [LandingPage.Models.ShelveProperties]::new()
$range.UseRecentActivityRule = $true; $range.RecentActivityDays = 14
Assert-Rule $rangeGame $range $false 'Played-recently rule must skip never-played games'
$rangeGame.LastActivity = $today.AddDays(-14)
Assert-Rule $rangeGame $range $true 'Played-recently cutoff day should be included'
$rangeGame.LastActivity = $today.AddDays(-15)
Assert-Rule $rangeGame $range $false 'Older activity is not recent'
$range.ResetAdvancedFilters()
if ($range.UseRecentActivityRule -or $range.RecentActivityDays -ne 14) { throw 'Reset did not restore the played-recently rule' }
$range.UsePlaytimeRule = $true; $range.MinimumPlaytimeHours = 1; $range.MaximumPlaytimeHours = 10
$rangeGame.Playtime = 1800
Assert-Rule $rangeGame $range $false 'Below minimum playtime should be excluded'
$rangeGame.Playtime = 5 * 3600
Assert-Rule $rangeGame $range $true 'Playtime inside the range should match'
$rangeGame.Playtime = 11 * 3600
Assert-Rule $rangeGame $range $false 'Above maximum playtime should be excluded'
$range.MaximumPlaytimeHours = 0
Assert-Rule $rangeGame $range $true 'Maximum 0 means no upper playtime limit'
$range.ResetAdvancedFilters(); $range.UsePlayCountRule = $true; $range.MinimumPlayCount = 2; $range.MaximumPlayCount = 3
$rangeGame.PlayCount = 1
Assert-Rule $rangeGame $range $false 'Play count below minimum should be excluded'
$rangeGame.PlayCount = 3
Assert-Rule $rangeGame $range $true 'Play count inside range should match'
$range.ResetAdvancedFilters(); $range.UseScoreRule = $true; $range.ScoreRuleField = [LandingPage.Models.ShelfScoreField]::Critic; $range.MinimumScore = 80
Assert-Rule $rangeGame $range $false 'Unscored game excluded by score rule'
$range.IncludeUnscored = $true
Assert-Rule $rangeGame $range $true 'Unscored game kept when asked'
$rangeGame.CriticScore = 75
Assert-Rule $rangeGame $range $false 'Critic score below the range should be excluded'
$rangeGame.CriticScore = 90; $rangeGame.UserScore = 10
Assert-Rule $rangeGame $range $true 'Score rule must use the chosen score'
$range.ResetAdvancedFilters(); $range.UseReleaseYearRule = $true; $range.MinimumReleaseYear = 2000; $range.MaximumReleaseYear = 2010
Assert-Rule $rangeGame $range $false 'Games without a release date are left out by the year rule'
$rangeGame.ReleaseDate = [Playnite.SDK.Models.ReleaseDate]::new(2005)
Assert-Rule $rangeGame $range $true 'Release year in range should match'
$rangeGame.ReleaseDate = [Playnite.SDK.Models.ReleaseDate]::new(2015)
Assert-Rule $rangeGame $range $false 'Release year after the range should be excluded'
$range.MaximumReleaseYear = 0
Assert-Rule $rangeGame $range $true 'Year 0 means no upper limit'
$range.ResetAdvancedFilters(); $range.UseRecentlyModifiedRule = $true; $range.RecentlyModifiedDays = 7
$rangeGame.Modified = $today.AddDays(-3)
Assert-Rule $rangeGame $range $true 'Recently updated game should match'
$rangeGame.Modified = $today.AddDays(-30)
Assert-Rule $rangeGame $range $false 'Old update should be excluded'
$rangeCopy = [Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($range), [LandingPage.Models.ShelveProperties])
if (!$rangeCopy.UseRecentlyModifiedRule -or $rangeCopy.RecentlyModifiedDays -ne 7) { throw 'Range rules did not round-trip' }
'PASS: played recently, playtime, play count, score, release year and recently updated rules, reset and round-trip.'

function New-SortGame([string]$name, [int]$count, [bool]$installed) { $g = [Playnite.SDK.Models.Game]::new(); $g.Name = $name; $g.PlayCount = $count; $g.IsInstalled = $installed; $g.Id = [guid]::NewGuid(); $g }
$sortGames = [Collections.Generic.List[Playnite.SDK.Models.Game]]::new()
$sortGames.Add((New-SortGame 'B' 5 $false)); $sortGames.Add((New-SortGame 'C' 5 $true)); $sortGames.Add((New-SortGame 'A' 9 $false))
$sortShelf = [LandingPage.Models.ShelveProperties]::new(); $sortShelf.SortBy = [LandingPage.Models.SortingField]::PlayCount; $sortShelf.Order = [LandingPage.Models.Order]::Descending
$sortShelf.UseSecondarySort = $true; $sortShelf.ThenBy = [LandingPage.Models.SortingField]::Name; $sortShelf.ThenOrder = [LandingPage.Models.Order]::Descending
$sorted = @([LandingPage.ViewModels.ShelveViewModel]::SortGames($sortGames, $sortShelf) | ForEach-Object Name) -join ''
if ($sorted -ne 'ACB') { throw ('Play count then name descending sorted as ' + $sorted) }
$sortShelf.ThenBy = [LandingPage.Models.SortingField]::InstallationStatus; $sortShelf.ThenOrder = [LandingPage.Models.Order]::Descending
$sorted = @([LandingPage.ViewModels.ShelveViewModel]::SortGames($sortGames, $sortShelf) | ForEach-Object Name) -join ''
if ($sorted -ne 'ACB') { throw ('Installed-first secondary sort gave ' + $sorted) }
$sortShelf.ThenOrder = [LandingPage.Models.Order]::Ascending
$sorted = @([LandingPage.ViewModels.ShelveViewModel]::SortGames($sortGames, $sortShelf) | ForEach-Object Name) -join ''
if ($sorted -ne 'ABC') { throw ('Not-installed-first secondary sort gave ' + $sorted) }
$sortShelf.ThenBy = [LandingPage.Models.SortingField]::Random
if ($sortShelf.ThenBy -ne [LandingPage.Models.SortingField]::Name) { throw 'Random was accepted as a secondary sort' }
$sortShelf.SortBy = [LandingPage.Models.SortingField]::Random
$bigList = [Collections.Generic.List[Playnite.SDK.Models.Game]]::new(); 1..200 | ForEach-Object { $bigList.Add((New-SortGame ('G' + $_) 0 $false)) }
$orders = 1..4 | ForEach-Object { ,@([LandingPage.ViewModels.ShelveViewModel]::SortGames([Collections.Generic.List[Playnite.SDK.Models.Game]]::new($bigList), $sortShelf) | ForEach-Object Name) }
if (@($orders | Where-Object { $_.Count -ne 200 -or @($_ | Sort-Object -Unique).Count -ne 200 }).Count) { throw 'Random shuffle lost or repeated games' }
if (@($orders | ForEach-Object { $_ -join ',' } | Sort-Object -Unique).Count -lt 2) { throw 'Random shelves always come out in the same order' }
foreach ($preset in [Enum]::GetValues([LandingPage.Models.ShelfPreset])) {
    $made = [LandingPage.Models.ShelveProperties]::CreatePreset($preset)
    if (!$made -or [string]::IsNullOrWhiteSpace($made.Name)) { throw ('Preset has no name: ' + $preset) }
}
if (![LandingPage.Models.ShelveProperties]::CreatePreset([LandingPage.Models.ShelfPreset]::NeverPlayed).NeverPlayedOnly) { throw 'Never played preset' }
if ([LandingPage.Models.ShelveProperties]::CreatePreset([LandingPage.Models.ShelfPreset]::RecentlyUpdated).SortBy -ne [LandingPage.Models.SortingField]::Modified) { throw 'Recently updated preset' }
if ([LandingPage.Models.ShelveProperties]::AffectsGameSelection('CoverWidth') -or [LandingPage.Models.ShelveProperties]::AffectsGameSelection('HoverScale') -or ![LandingPage.Models.ShelveProperties]::AffectsGameSelection('UsePlaytimeRule') -or ![LandingPage.Models.ShelveProperties]::AffectsGameSelection('ThenBy')) { throw 'Display-only properties are not separated from selection properties' }
$widget = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{}', [LandingPage.Settings.ShelvesSettings])
if ($widget.ShelfAlignment -ne [Windows.VerticalAlignment]::Bottom -or $widget.ShelfSpacing -ne 0) { throw 'Saved shelf widgets do not keep shelves at the bottom without spacing' }
$widget.ShelfSpacing = 500; if ($widget.ShelfSpacing -ne 100) { throw 'Shelf spacing not clamped' }
'PASS: play count/name and installation secondary sorts, Random excluded as secondary, random shuffles, presets, display-only properties and widget defaults.'

$mp = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Timeframe":2,"SkippedGames":1}', [LandingPage.Models.GameActivity.MostPlayedOptions])
if ($mp.GameCount -ne 1 -or $mp.Label -ne '' -or $mp.RankBy -ne [LandingPage.Models.GameActivity.MostPlayedRank]::Playtime -or $mp.SkippedGames -ne 1) { throw 'Saved Most Played rows changed' }
$monday = [datetime]'2026-11-11'
$mp.Timeframe = [LandingPage.Models.GameActivity.Timeframe]::ThisMonth; if ($mp.StartDate($monday) -ne [datetime]'2026-11-01') { throw 'This month start' }
$mp.Timeframe = [LandingPage.Models.GameActivity.Timeframe]::ThisYear; if ($mp.StartDate($monday) -ne [datetime]'2026-01-01') { throw 'This year start' }
$mp.Timeframe = [LandingPage.Models.GameActivity.Timeframe]::CustomDays; $mp.CustomDays = 45
if ($mp.StartDate($monday) -ne $monday.AddDays(-45) -or $mp.DisplayLabel -ne 'Last 45 days') { throw 'Custom days timeframe' }
$mp.Timeframe = [LandingPage.Models.GameActivity.Timeframe]::AllTime; if ($null -ne $mp.StartDate($monday)) { throw 'All time has a start date' }
$mp.Label = 'Favourites lately'; if ($mp.DisplayLabel -ne 'Favourites lately') { throw 'Custom heading ignored' }
if ([Newtonsoft.Json.JsonConvert]::SerializeObject($mp).Contains('DisplayLabel')) { throw 'Display label was saved' }
$mp.GameCount = 99; if ($mp.GameCount -ne 50) { throw 'Game count not clamped' }
'PASS: Most Played rows keep saved values, calendar and custom timeframes, headings and limits.'

function Get-LogicalDescendants($root) { foreach ($child in [Windows.LogicalTreeHelper]::GetChildren($root)) { if ($child -is [Windows.DependencyObject]) { $child; Get-LogicalDescendants $child } } }
$app = [Windows.Application]::new()
try {
    [void]$app.Resources.Add([Windows.Controls.TextBox], [Windows.Style]::new([Windows.Controls.TextBox]))
    [void]$app.Resources.Add([Windows.Controls.TextBlock], [Windows.Style]::new([Windows.Controls.TextBlock]))
    $view = [LandingPage.Views.AdvancedShelfRulesView]::new(); $view.DataContext = $legacy
    $view.Measure([Windows.Size]::new(360, 900)); $view.Arrange([Windows.Rect]::new(0, 0, 360, 900))
    $view.Dispatcher.Invoke([Action]{}, [Windows.Threading.DispatcherPriority]::ApplicationIdle)
    $neverPlayedBox = Get-LogicalDescendants $view | Where-Object {
        $_ -is [Windows.Controls.CheckBox] -and $_.GetBindingExpression([Windows.Controls.Primitives.ToggleButton]::IsCheckedProperty).ParentBinding.Path.Path -eq 'NeverPlayedOnly'
    }
    $inactiveDaysBox = Get-LogicalDescendants $view | Where-Object {
        $_ -is [Gu.Wpf.NumericInput.IntBox] -and $_.GetBindingExpression([Gu.Wpf.NumericInput.IntBox]::ValueProperty).ParentBinding.Path.Path -eq 'InactiveDays'
    }
    $neverPlayedBox.IsChecked = $true
    $inactiveDaysBox.Value = 90
    if (!$legacy.NeverPlayedOnly -or $legacy.InactiveDays -ne 90) { throw 'Advanced rules UI bindings failed' }
    $view.FindName('MinimumReleaseYearBox').Value = 1999
    $view.FindName('ScoreFieldBox').SelectedIndex = 2
    if ($legacy.MinimumReleaseYear -ne 1999 -or $legacy.ScoreRuleField -ne [LandingPage.Models.ShelfScoreField]::Community) { throw 'New rule controls do not edit the shelf' }
} finally { $app.Shutdown() }

$rules = [LandingPage.Models.ShelveProperties]::new()
$game = [Playnite.SDK.Models.Game]::new()
$game.Name = 'Space Quest [IV]'
$game.InstallDirectory = 'D:\Games\Steam\Space Quest'
$rules.IncludedInstallPathPatterns = 'd:/games/*'
Assert-Rule $game $rules $true 'Path wildcards should ignore case, normalize slashes, and include subfolders'
$rules.ExcludedInstallPathPatterns = '*\Steam\*'
Assert-Rule $game $rules $false 'Excluded subfolder must veto included directory'
$rules.ExcludedInstallPathPatterns = ''
$rules.IncludedNamePatterns = "Other*`r`nSpace ?uest [IV]"
Assert-Rule $game $rules $true 'Any line should match; question mark matches one character and brackets are literal'
$rules.ExcludedNamePatterns = '*Quest*'
$rules.FilterMatchMode = [LandingPage.Models.ShelfMatchMode]::Any
Assert-Rule $game $rules $false 'Name exclusions must veto matches even in Any mode'
$rules.ExcludedNamePatterns = ''
$rules.IncludedNamePatterns = 'Quest'
Assert-Rule $game $rules $false 'Patterns must match the full name'
$rules.IncludedNamePatterns = '*Quest*'
Assert-Rule $game $rules $true 'Surrounding stars should match a substring'
$rules.IncludedInstallPathPatterns = 'D:\GamesOther\*'
Assert-Rule $game $rules $false 'Directory boundaries must be respected'
$rules.IncludedInstallPathPatterns = 'D:\Games\*'
$game.InstallDirectory = $null
Assert-Rule $game $rules $false 'Missing path must not match an include path'
$rules.IncludedInstallPathPatterns = ''
Assert-Rule $game $rules $true 'Blank include path should permit missing paths'
$rules.IncludedInstallPathPatterns = 'D:\Games\*'
$rules.ExcludedInstallPathPatterns = '*\Excluded\*'
$rules.ExcludedNamePatterns = '*Demo*'
$copy = [Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($rules), [LandingPage.Models.ShelveProperties])
foreach ($property in @('IncludedNamePatterns','ExcludedNamePatterns','IncludedInstallPathPatterns','ExcludedInstallPathPatterns')) {
    if ($copy.$property -ne $rules.$property) { throw "Wildcard persistence: $property" }
}
$copy.ResetAdvancedFilters()
foreach ($property in @('IncludedNamePatterns','ExcludedNamePatterns','IncludedInstallPathPatterns','ExcludedInstallPathPatterns')) {
    if ($copy.$property -ne '') { throw "Wildcard reset: $property" }
}
'PASS: wildcard names/paths, exclusions, multiline patterns, literal punctuation, missing paths, slash normalization, persistence and reset.'
'PASS: activity/date boundaries, independent include/exclude selections, all/any matching, None handling, mandatory gates, exclusion migration, unlimited/count/skip behavior, persistence/reset/defaults, and UI bindings.'
