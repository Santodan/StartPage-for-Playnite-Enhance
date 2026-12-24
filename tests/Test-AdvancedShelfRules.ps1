# Run after a Release build using Windows PowerShell: powershell.exe -STA -File tests/Test-AdvancedShelfRules.ps1
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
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

# Step 25.2 second pass: look, clicks, empty shelves, more info lines, sort and group fields, Most Played look.
$look = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Name":"Saved"}', [LandingPage.Models.ShelveProperties])
if ($look.CoverCornerRadius -ne 10 -or $look.CardCornerRadius -ne 0 -or $look.GameSpacing -ne 7 -or $look.CoverBorderWidth -ne 0 -or $look.UseCustomAspectRatio -or $look.DimNotInstalled -or !$look.ShowCoverButtons) { throw 'Saved shelves do not keep their cover look' }
if ($look.CustomizeShelfName -or $look.ShowGameCount -or !$look.ShowGroupHeaders -or $look.EmptyShelfBehavior -ne [LandingPage.Models.EmptyShelfBehavior]::Placeholder) { throw 'Saved shelves do not keep their name and empty-shelf look' }
if ($look.ClickAction -ne [LandingPage.Models.GameClickAction]::OpenInLibrary -or $look.DoubleClickAction -ne [LandingPage.Models.GameClickAction]::Play -or !$look.ShowInfoLabels) { throw 'Saved shelves do not keep their clicks and info labels' }
if ($look.MetadataPosition -ne [LandingPage.Models.ShelfMetadataPosition]::BelowArtwork -or $look.MetadataOverlayVertical -ne [Windows.VerticalAlignment]::Bottom -or $look.MetadataOverlayHorizontal -ne [Windows.HorizontalAlignment]::Stretch -or $look.MetadataOverlayMargin -ne 0 -or $look.MetadataOverlayOnHover -or [int][LandingPage.Models.ShelfMetadataPosition]::OverArtwork -ne 1) { throw 'Saved shelves do not keep their info placement' }
foreach ($name in 'ShowCompletionStatus','ShowReleaseYear','ShowUserScore','ShowCriticScore','ShowCommunityScore','ShowPlayCount','ShowDateAdded','ShowGenres','ShowDevelopers','ShowPublishers') { if ($look.$name) { throw ('New info line is on for saved shelves: ' + $name) } }
$look.CoverCornerRadius = 500; $look.GameSpacing = -3; $look.CoverAspectRatio = 99; $look.NotInstalledOpacity = 0
if ($look.CoverCornerRadius -ne 60 -or $look.GameSpacing -ne 0 -or $look.CoverAspectRatio -ne 3 -or $look.NotInstalledOpacity -ne 0.1) { throw 'Look values are not clamped' }
$badColor = $false; try { $look.CoverBorderColor = 'not a color' } catch { $badColor = $true }
if (!$badColor -or $look.CoverBorderColor -ne '#FFFFFF') { throw 'An invalid border color was accepted' }
foreach ($name in 'CoverCornerRadius','GameSpacing','CoverAspectRatio','ShelfNameColor','EmptyShelfBehavior','ClickAction','ShowGenres','ShowInfoLabels') {
    if ([LandingPage.Models.ShelveProperties]::AffectsGameSelection($name)) { throw ('Look option queries the library again: ' + $name) }
}
$look.CardCornerRadius = 12; $look.ShowGenres = $true; $look.ClickAction = [LandingPage.Models.GameClickAction]::Play; $look.EmptyShelfBehavior = [LandingPage.Models.EmptyShelfBehavior]::Hide
$look.HoverEffect = [LandingPage.Models.ShelfHoverEffect]::Pop; $look.UsePlaytimeRule = $true
$lookCopy = [LandingPage.Models.ShelveProperties]::new(); $lookCopy.Name = 'Other'
[LandingPage.Models.ShelveProperties]::CopyLook($look, $lookCopy)
if ($lookCopy.CardCornerRadius -ne 12 -or !$lookCopy.ShowGenres -or $lookCopy.ClickAction -ne [LandingPage.Models.GameClickAction]::Play -or $lookCopy.EmptyShelfBehavior -ne [LandingPage.Models.EmptyShelfBehavior]::Hide) { throw 'Use this look on every shelf did not copy the look' }
if ($lookCopy.Name -ne 'Other' -or $lookCopy.HoverEffect -ne [LandingPage.Models.ShelfHoverEffect]::Classic -or $lookCopy.UsePlaytimeRule) { throw 'Copying the look changed the name, hover or rules' }
$lookRound = [LandingPage.Models.DashboardProfiles]::Clone($lookCopy)
if ($lookRound.CardCornerRadius -ne 12 -or !$lookRound.ShowGenres -or $lookRound.EmptyShelfBehavior -ne [LandingPage.Models.EmptyShelfBehavior]::Hide) { throw 'Look options do not survive a profile round-trip' }
[LandingPage.Models.ShelveProperties]::CopyLook([LandingPage.Models.ShelveProperties]::new(), $lookCopy)
if ($lookCopy.CardCornerRadius -ne 0 -or $lookCopy.ShowGenres -or $lookCopy.ClickAction -ne [LandingPage.Models.GameClickAction]::OpenInLibrary) { throw 'Reset look did not restore the defaults' }
# Step 25.11 (owner report: "Use this look on every shelf" seemed to do nothing with one shelf in the widget): the shelves
# a look or hover goes to: this widget's other shelves, every shelf on the dashboard page shown, or on every page.
$copyType = [LandingPage.LandingPageSettings]; $copySettings = [Activator]::CreateInstance($copyType)
$instances = [Collections.Generic.Dictionary[Guid,LandingPage.Settings.ShelvesSettings]]::new()
function New-ShelfWidget($count) { $widget = [LandingPage.Settings.ShelvesSettings]::new(); foreach ($n in 1..$count) { $widget.ShelveProperties.Add([LandingPage.Models.ShelveProperties]::new()) }; $id = [Guid]::NewGuid(); $instances[$id] = $widget; $node = [LandingPage.Models.Layout.GridNode]::new(); $node.ViewProperties = [LandingPage.Models.Layout.ViewProperties]::new(); $node.ViewProperties.ViewId = 'GameShelves'; $node.ViewProperties.InstanceId = $id; @{ Widget = $widget; Node = $node } }
$widgetA = New-ShelfWidget 1; $widgetB = New-ShelfWidget 2; $widgetC = New-ShelfWidget 3
$pageRoot = [LandingPage.Models.Layout.GridNode]::new(); $pageRoot.Children.Add($widgetA.Node); $pageRoot.Children.Add($widgetB.Node)
$otherRoot = [LandingPage.Models.Layout.GridNode]::new(); $otherRoot.Children.Add($widgetC.Node)
$otherPage = [LandingPage.Models.DashboardPage]::new(); $otherPage.Layout = $otherRoot
$copyType.GetProperty('ShelveInstanceSettings').SetValue($copySettings,$instances); $copyType.GetProperty('GridLayout').SetValue($copySettings,$pageRoot)
$copyType.GetProperty('DashboardPages').GetValue($copySettings).Add($otherPage)
$source = $widgetA.Widget.ShelveProperties[0]
$scope = [LandingPage.Models.ShelfCopyScope]
if ([LandingPage.Models.ShelveProperties]::CopyTargets($copySettings,$widgetA.Widget,$source,$scope::ThisWidget).Count -ne 0) { throw 'A widget with one shelf has no other shelf of its own' }
$onPage = [LandingPage.Models.ShelveProperties]::CopyTargets($copySettings,$widgetA.Widget,$source,$scope::ThisPage)
if ($onPage.Count -ne 2 -or $onPage.Contains($source) -or !$onPage.Contains($widgetB.Widget.ShelveProperties[1])) { throw "This dashboard page should reach the 2 shelves of the other widget on it ($($onPage.Count))" }
# Step 25.19: styles go both ways between shelves and Most Played, without what only a shelf shows.
$mostShelf = [LandingPage.LandingPageSettings].GetProperty('MostPlayedLook').GetValue($copySettings).Shelf
$toMost = [LandingPage.Models.ShelveProperties]::CopyTargets($copySettings,$widgetA.Widget,$source,$scope::MostPlayed)
if ($toMost.Count -ne 1 -or !([object]::ReferenceEquals($toMost[0],$mostShelf))) { throw 'The Most Played copy target' }
$fromMost = [LandingPage.Models.ShelveProperties]::CopyTargets($copySettings,$null,$mostShelf,$scope::AllPages)
if ($fromMost.Count -lt 2 -or $fromMost -contains $mostShelf) { throw 'Most Played does not find the shelves to copy to' }
$styleA = [LandingPage.Models.ShelveProperties]::new(); $styleB = [LandingPage.Models.ShelveProperties]::new()
$styleA.GameSpacing = 13; $styleA.ShowPlaytime = $true; $styleA.DisplayStyle = [LandingPage.Models.ShelfDisplayStyle]::CoverGrid; $styleA.InstalledOnly = $true; $styleA.ShowGameCount = $false
$styleB.Name = 'Keep'; $styleB.ShowGameCount = $true; $styleB.ShelfNameSize = 30; $styleB.EmptyShelfMessage = 'Mine'
[LandingPage.Models.ShelveProperties]::CopySharedLook($styleA,$styleB)
if ($styleB.GameSpacing -ne 13 -or !$styleB.ShowPlaytime -or $styleB.DisplayStyle -ne $styleA.DisplayStyle) { throw 'The shared look was not copied' }
if ($styleB.Name -ne 'Keep' -or !$styleB.ShowGameCount -or $styleB.ShelfNameSize -ne 30 -or $styleB.EmptyShelfMessage -ne 'Mine' -or $styleB.InstalledOnly) { throw 'Copying the Most Played look changed shelf-only options or filters' }
'PASS: look and hover copy targets between shelves and Most Played.'
$everywhere = [LandingPage.Models.ShelveProperties]::CopyTargets($copySettings,$widgetA.Widget,$source,$scope::AllPages)
if ($everywhere.Count -ne 5 -or !$everywhere.Contains($widgetC.Widget.ShelveProperties[2])) { throw "Every page should reach the 5 other shelves, also on the other page ($($everywhere.Count))" }
$source.CardCornerRadius = 9; foreach ($target in $everywhere) { [LandingPage.Models.ShelveProperties]::CopyLook($source,$target) }
if (@($instances.Values | ForEach-Object { $_.ShelveProperties } | Where-Object { $_.CardCornerRadius -ne 9 }).Count) { throw 'The look did not reach every shelf' }
'PASS: Use this look/hover on reaches this widget''s other shelves, every shelf on the dashboard page shown, or every shelf on every page (none for a single-shelf widget alone).'
# Sorting and grouping by the first developer, publisher, series, platform, source and genre.
function New-Named([type]$type, [string]$name) { $item = $type::new(); $item.Name = $name; $item }
$companies = [Collections.Generic.List[Playnite.SDK.Models.Company]]::new(); $companies.Add((New-Named ([Playnite.SDK.Models.Company]) 'Zeta')); $companies.Add((New-Named ([Playnite.SDK.Models.Company]) 'apple')); $companies.Add((New-Named ([Playnite.SDK.Models.Company]) ' '))
if ([LandingPage.Models.GameModel]::FirstName($companies) -ne 'apple' -or $null -ne [LandingPage.Models.GameModel]::FirstName([Playnite.SDK.Models.Company[]]@())) { throw 'First name of a list is not the alphabetically first' }
$decadeGame = [Playnite.SDK.Models.Game]::new(); $decadeGame.Name = 'Decade'; $model = [LandingPage.Models.GameModel]::new($decadeGame)
if ($null -ne $model.ReleaseDecade) { throw 'Release decade without a date' }
$decadeGame.ReleaseDate = [Playnite.SDK.Models.ReleaseDate]::new(1997); if ($model.ReleaseDecade -ne '1990s') { throw 'Release decade' }
$model.Caption = '3 h'; $model.Rank = 2; if ($model.Caption -ne '3 h' -or $model.Rank -ne 2) { throw 'Game caption and rank' }
foreach ($field in 'Developer','Publisher','Series','Platform','Source','Genre') { if ($null -eq [LandingPage.ViewModels.ShelveViewModel].GetMethod('SortPropertyPath',[Reflection.BindingFlags]'Static,NonPublic').Invoke($null, @([LandingPage.Models.SortingField]::$field))) { throw ('No live sort path for ' + $field) } }
if ([int][LandingPage.Models.SortingField]::Favorite -ne 15 -or [int][LandingPage.Models.GroupingField]::Favorite -ne 10) { throw 'Saved sort or group numbers moved' }
$groupShelf = [LandingPage.Models.ShelveProperties]::new(); $groupShelf.GroupBy = [LandingPage.Models.GroupingField]::Developer
$cvs = [Windows.Data.CollectionViewSource]::new(); $cvs.Source = [Collections.ObjectModel.ObservableCollection[LandingPage.Models.GameModel]]::new()
[LandingPage.ViewModels.ShelveViewModel].GetMethod('UpdateGrouping',[Reflection.BindingFlags]'Static,NonPublic').Invoke($null, @($groupShelf, $cvs)) | Out-Null
if ($cvs.GroupDescriptions.Count -ne 1 -or $cvs.GroupDescriptions[0].PropertyName -ne 'DeveloperName' -or $cvs.GroupDescriptions[0].Converter.Convert($null, [string], $null, $null) -ne 'Other games') { throw 'Developer grouping' }
'PASS: shelf look defaults, clamping and colors, look-only options, copy and reset look, first-name helper, live sort paths, release decade and developer grouping.'
$mpLook = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{}', [LandingPage.Models.GameActivity.MostPlayedLookSettings])
if (!$mpLook.ShowHeadings -or !$mpLook.ShowHeadingLine -or $mpLook.CustomizeHeading -or $mpLook.ShowStats -or $mpLook.ShowRank -or $mpLook.CoverCornerRadius -ne 10 -or $mpLook.GameSpacing -ne 7) { throw 'Most Played look defaults changed' }
if ($mpLook.Shelf.HoverEffect -ne [LandingPage.Models.ShelfHoverEffect]::Classic -or $mpLook.ClickAction -ne [LandingPage.Models.GameClickAction]::OpenInLibrary) { throw 'Most Played hover or clicks changed' }
$oldConfig = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"MostPlayedOptions":[{"Timeframe":2}]}', [LandingPage.LandingPageSettings])
$oldLook = [LandingPage.LandingPageSettings].GetProperty('MostPlayedLook').GetValue($oldConfig)  # LandingPageSettings needs reflection in PowerShell
if ($null -eq $oldLook -or !$oldLook.ShowHeadings) { throw 'Old configs get no Most Played look' }
$mpLook.ShowRank = $true; $mpLook.Shelf.HoverEffect = [LandingPage.Models.ShelfHoverEffect]::Lift; $mpLook.HeadingAlignment = [Windows.HorizontalAlignment]::Center
$mpRound = [LandingPage.Models.DashboardProfiles]::Clone($mpLook)
if (!$mpRound.ShowRank -or $mpRound.Shelf.HoverEffect -ne [LandingPage.Models.ShelfHoverEffect]::Lift -or $mpRound.HeadingAlignment -ne [Windows.HorizontalAlignment]::Center) { throw 'Most Played look does not round-trip' }
$mpLook.ResetLook(); if ($mpLook.ShowRank -or $mpLook.HeadingAlignment -ne [Windows.HorizontalAlignment]::Left) { throw 'Most Played Reset look' }
if ([LandingPage.Models.GameActivity.MostPlayedLookSettings]::FormatStat([LandingPage.Models.GameActivity.MostPlayedRank]::Playtime, 5400) -notmatch '^1[.,]5 h$') { throw 'Playtime stat' }
if ([LandingPage.Models.GameActivity.MostPlayedLookSettings]::FormatStat([LandingPage.Models.GameActivity.MostPlayedRank]::Playtime, 1200) -ne '20 min') { throw 'Short playtime stat' }
if ([LandingPage.Models.GameActivity.MostPlayedLookSettings]::FormatStat([LandingPage.Models.GameActivity.MostPlayedRank]::Sessions, 1) -ne '1 session') { throw 'Session stat' }
# Step 25.19: the look saved before Most Played had a shelf's options (its Hover object holds unused defaults for the rest).
$oldMp = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"CoverCornerRadius":22,"GameSpacing":3,"CoverBorderWidth":2,"CoverBorderColor":"#FF0000","DimNotInstalled":true,"ShowCoverButtons":false,"ClickAction":2,"Hover":{"HoverEffect":4,"HoverDirection":2,"CoverCornerRadius":10,"GameSpacing":7,"IgnoreHidden":true,"ClickAction":0}}', [LandingPage.Models.GameActivity.MostPlayedLookSettings])
$oldShelf = $oldMp.Shelf
if ($oldShelf.CoverCornerRadius -ne 22 -or $oldShelf.GameSpacing -ne 3 -or $oldShelf.CoverBorderWidth -ne 2 -or $oldShelf.CoverBorderColor -ne '#FF0000' -or !$oldShelf.DimNotInstalled -or $oldShelf.ShowCoverButtons -or [int]$oldShelf.ClickAction -ne 2) { throw 'Old Most Played covers and clicks were not kept' }
if ([int]$oldShelf.HoverEffect -ne 4 -or $oldShelf.IgnoreHidden -or $null -eq $oldShelf.PopupOverride) { throw 'Old Most Played hover was not kept' }
$oldShelf.DisplayStyle = [LandingPage.Models.ShelfDisplayStyle]::WideCards; $oldShelf.ShowPlaytime = $true; $oldShelf.InstalledOnly = $true; $oldShelf.PopupOverride.OpenDelayMs = 700; $oldMp.EmptyMessage = 'None'
[void]$oldShelf.Platforms.Add([guid]'11111111-1111-1111-1111-111111111111')
$json = [Newtonsoft.Json.JsonConvert]::SerializeObject($oldMp)
if ($json -match '^\{[^{]*"GameSpacing"' -or $json -match '"Hover":') { throw 'The old Most Played names are still saved' }
foreach ($copy in @([Newtonsoft.Json.JsonConvert]::DeserializeObject($json, [LandingPage.Models.GameActivity.MostPlayedLookSettings]), [LandingPage.Models.DashboardProfiles]::Clone($oldMp))) {
    if ($copy.Shelf.GameSpacing -ne 3 -or [int]$copy.Shelf.DisplayStyle -ne 3 -or !$copy.Shelf.ShowPlaytime -or !$copy.Shelf.InstalledOnly -or $copy.Shelf.PopupOverride.OpenDelayMs -ne 700 -or $copy.Shelf.Platforms.Count -ne 1 -or $copy.EmptyMessage -ne 'None' -or [int]$copy.Shelf.HoverEffect -ne 4) { throw 'The Most Played shelf options do not round-trip' }
}
'PASS: Most Played keeps old covers, clicks and hover, and saves the shelf options.'
'PASS: Most Played look defaults, old configs, round-trip, reset and playtime/session text.'

# Achievement progress look: old shelves keep the text line and theme bar; templates, reset and the hide rules.
$ach = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"ShowAchievementProgress":true}', [LandingPage.Models.ShelveProperties])
if ($ach.AchievementStyle -ne [LandingPage.Models.ShelfAchievementStyle]::TextAndBar -or $ach.AchievementTextTemplate -ne 'Achievements: {unlocked}/{total} ({percent}%)' -or $ach.AchievementBarHeight -ne 5 -or $ach.AchievementCustomColors -or $ach.AchievementHighlightComplete -or $ach.AchievementHideWhenNone -or $ach.AchievementHideWhenComplete -or $ach.AchievementBarPosition -ne [LandingPage.Models.ShelfAchievementBarPosition]::BelowText) { throw 'Saved shelves do not keep their achievement progress look' }
if ([LandingPage.Models.ShelveProperties]::FormatAchievementText($ach.AchievementTextTemplate, 12, 40) -ne 'Achievements: 12/40 (30%)') { throw 'Default achievement text changed' }
if ([LandingPage.Models.ShelveProperties]::FormatAchievementText('{UNLOCKED} of {Total}, {remaining} left ({percent}%) $1', 39, 40) -ne '39 of 40, 1 left (97%) $1') { throw 'Achievement text tokens' }
$ach.AchievementBarHeight = 99; $ach.AchievementRingSize = 2; if ($ach.AchievementBarHeight -ne 24 -or $ach.AchievementRingSize -ne 12) { throw 'Achievement sizes are not clamped' }
foreach ($name in 'AchievementStyle','AchievementTextTemplate','AchievementBarColor','AchievementHideWhenNone','AchievementRingSize') { if ([LandingPage.Models.ShelveProperties]::AffectsGameSelection($name)) { throw ('Achievement look option queries the library: ' + $name) } }
$showsProgress = [LandingPage.Views.ShelfGameInfo].GetMethod('ShowsAchievementProgress',[Reflection.BindingFlags]'Static,NonPublic')
if (!$showsProgress.Invoke($null,@($ach,0,40)) -or $showsProgress.Invoke($null,@($ach,0,0))) { throw 'Achievement progress shows for the wrong games' }
$ach.AchievementHideWhenNone = $true; $ach.AchievementHideWhenComplete = $true
if ($showsProgress.Invoke($null,@($ach,0,40)) -or $showsProgress.Invoke($null,@($ach,40,40)) -or !$showsProgress.Invoke($null,@($ach,5,40))) { throw 'Hide at 0% or when complete' }
$ach.AchievementStyle = [LandingPage.Models.ShelfAchievementStyle]::Ring; $ach.AchievementCustomColors = $true; $ach.AchievementBarColor = '#FF112233'
$achRound = [LandingPage.Models.DashboardProfiles]::Clone($ach)
if ($achRound.AchievementStyle -ne [LandingPage.Models.ShelfAchievementStyle]::Ring -or $achRound.AchievementBarColor -ne '#FF112233' -or !$achRound.AchievementHideWhenComplete) { throw 'Achievement look does not round-trip' }
$ach.ResetAchievementLook()
if ($ach.AchievementStyle -ne [LandingPage.Models.ShelfAchievementStyle]::TextAndBar -or $ach.AchievementCustomColors -or $ach.AchievementHideWhenNone -or !$ach.ShowAchievementProgress) { throw 'Reset achievement progress' }
$copyTarget = [LandingPage.Models.ShelveProperties]::new(); $ach.AchievementStyle = [LandingPage.Models.ShelfAchievementStyle]::BarOnly
[LandingPage.Models.ShelveProperties]::CopyLook($ach, $copyTarget); if ($copyTarget.AchievementStyle -ne [LandingPage.Models.ShelfAchievementStyle]::BarOnly) { throw 'Use this look on every shelf skips the achievement look' }
'PASS: achievement progress defaults, text tokens, clamping, look-only options, hide rules, round-trip, reset and copy to other shelves.'
$fx = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"AchievementStyle":4}', [LandingPage.Models.ShelveProperties])
if ($fx.AchievementStyle -ne [LandingPage.Models.ShelfAchievementStyle]::RingAndText -or [int][LandingPage.Models.ShelfAchievementStyle]::Segments -ne 5 -or $fx.AchievementFill -ne [LandingPage.Models.ShelfAchievementFill]::Solid -or $fx.AchievementAnimation -ne [LandingPage.Models.ShelfAchievementAnimation]::None -or $fx.AchievementHideText -or $fx.AchievementPercentInBar -or $fx.AchievementTrackBorder -or $fx.AchievementSegments -ne 10) { throw 'Saved achievement styles changed or new effects are on' }
$fx.AchievementSegments = 99; $fx.AchievementAnimationMs = 1; if ($fx.AchievementSegments -ne 40 -or $fx.AchievementAnimationMs -ne 100) { throw 'Segment count or animation length not clamped' }
$fx.AchievementFill = [LandingPage.Models.ShelfAchievementFill]::Stripes; $fx.AchievementAnimation = [LandingPage.Models.ShelfAchievementAnimation]::Shimmer; $fx.ResetAchievementLook()
if ($fx.AchievementFill -ne [LandingPage.Models.ShelfAchievementFill]::Solid -or $fx.AchievementAnimation -ne [LandingPage.Models.ShelfAchievementAnimation]::None -or $fx.AchievementSegments -ne 10) { throw 'Reset achievement progress missed the effects' }
foreach ($name in 'AchievementFill','AchievementAnimation','AchievementSegments') { if ([LandingPage.Models.ShelveProperties]::AffectsGameSelection($name)) { throw ('Achievement effect queries the library: ' + $name) } }
'PASS: achievement progress types and effects keep saved styles, start off, clamp and reset.'

# Info card order, layout, formats and texts.
$card = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{}', [LandingPage.Models.ShelveProperties])
if ($card.InfoOrder -ne '' -or $card.InfoLayout -ne [LandingPage.Models.ShelfInfoLayout]::Lines -or $card.InfoLineSpacing -ne 2 -or $card.InfoDateFormat -ne [LandingPage.Models.ShelfInfoDateFormat]::Short -or $card.PlaytimeFormat -ne [LandingPage.Models.ShelfPlaytimeFormat]::DecimalHours -or $card.InfoListLimit -ne 0 -or $card.FavoriteText -ne ([string][char]0x2605 + ' Favorite') -or $card.InstalledText -ne 'Installed' -or $card.NotInstalledText -ne 'Not installed' -or $card.InstallationDisplay -ne [LandingPage.Models.ShelfInstallationDisplay]::Both -or $card.InfoTextShadow -or $card.MetadataBackgroundGradient) { throw 'Saved shelves do not keep their info card' }
$defaultOrder = [LandingPage.Models.ShelveProperties]::NormalizeInfoOrder('')
if ($defaultOrder.Count -ne 17 -or $defaultOrder[0] -ne 'Playtime' -or $defaultOrder[16] -ne 'Achievements') { throw 'Default info order' }
$custom = [LandingPage.Models.ShelveProperties]::NormalizeInfoOrder('favorite, Bogus, Playtime, favorite')
if ($custom.Count -ne 17 -or $custom[0] -ne 'Favorite' -or $custom[1] -ne 'Playtime' -or $custom[2] -ne 'LastPlayed') { throw ('Info order normalization: ' + ($custom -join ',')) }
$card.MoveInfoItem('Favorite', -1); $card.MoveInfoItem('Playtime', -5)
$moved = [LandingPage.Models.ShelveProperties]::NormalizeInfoOrder($card.InfoOrder)
if ($moved.IndexOf('Favorite') -ne 13 -or $moved[0] -ne 'Playtime') { throw ('Moving info lines: ' + ($moved -join ',')) }
$nowDate = [datetime]'2026-12-04T10:00:00'
foreach ($case in @(@(0,'today'),@(1,'yesterday'),@(3,'3 days ago'),@(8,'1 week ago'),@(20,'2 weeks ago'),@(45,'1 month ago'),@(100,'3 months ago'),@(400,'1 year ago'),@(800,'2 years ago'))) {
    $text = [LandingPage.Models.ShelveProperties]::FormatDate($nowDate.AddDays(-$case[0]).ToUniversalTime(), [LandingPage.Models.ShelfInfoDateFormat]::Relative, $nowDate)
    if ($text -ne $case[1]) { throw ('Relative date for ' + $case[0] + ' days: ' + $text) }
}
if ($null -ne [LandingPage.Models.ShelveProperties]::FormatDate($null, [LandingPage.Models.ShelfInfoDateFormat]::Short, $nowDate)) { throw 'A missing date was formatted' }
$fmt = [LandingPage.Models.ShelfPlaytimeFormat]
if ([LandingPage.Models.ShelveProperties]::FormatPlaytime(45000, $fmt::HoursMinutes) -ne '12 h 30 min' -or [LandingPage.Models.ShelveProperties]::FormatPlaytime(2700, $fmt::HoursMinutes) -ne '45 min' -or [LandingPage.Models.ShelveProperties]::FormatPlaytime(7200, $fmt::HoursMinutes) -ne '2 h') { throw 'Hours and minutes playtime' }
if ([LandingPage.Models.ShelveProperties]::FormatPlaytime(45000, $fmt::Minutes) -ne '750 min' -or [LandingPage.Models.ShelveProperties]::FormatPlaytime(2700, $fmt::Automatic) -ne '45 min' -or [LandingPage.Models.ShelveProperties]::FormatPlaytime(45000, $fmt::Automatic) -notmatch '^12[.,]5 h$' -or [LandingPage.Models.ShelveProperties]::FormatPlaytime(45000, $fmt::DecimalHours) -notmatch '^12[.,]5 h$') { throw 'Playtime formats' }
if ([LandingPage.Models.ShelveProperties]::JoinNames([string[]]@('Action','RPG','Indie','Puzzle'), 2) -ne 'Action, RPG +2' -or [LandingPage.Models.ShelveProperties]::JoinNames([string[]]@('Action','','RPG'), 0) -ne 'Action, RPG') { throw 'Name limit' }
foreach ($name in 'InfoOrder','InfoLayout','PlaytimeFormat','FavoriteText','MetadataBackgroundGradient') { if ([LandingPage.Models.ShelveProperties]::AffectsGameSelection($name)) { throw ('Info layout option queries the library: ' + $name) } }
$card.InfoLayout = [LandingPage.Models.ShelfInfoLayout]::Chips; $card.FavoriteText = 'Fav'; $card.ResetInfoLayout()
if ($card.InfoOrder -ne '' -or $card.InfoLayout -ne [LandingPage.Models.ShelfInfoLayout]::Lines -or $card.FavoriteText -ne ([string][char]0x2605 + ' Favorite')) { throw 'Reset info layout' }
$gradient = [LandingPage.Controls.MetadataBackgroundConverter]::new()
$flat = $gradient.Convert(@('#FF112233',0.5,$false,[Windows.VerticalAlignment]::Bottom),[Windows.Media.Brush],$null,$null)
$fade = $gradient.Convert(@('#FF112233',0.5,$true,[Windows.VerticalAlignment]::Bottom),[Windows.Media.Brush],$null,$null)
$fadeTop = $gradient.Convert(@('#FF112233',0.5,$true,[Windows.VerticalAlignment]::Top),[Windows.Media.Brush],$null,$null)
if (!($flat -is [Windows.Media.SolidColorBrush]) -or $flat.Opacity -ne 0.5 -or !($fade -is [Windows.Media.LinearGradientBrush]) -or $fade.GradientStops[0].Color.A -ne 0 -or $fade.GradientStops[2].Color.A -ne 255 -or $fadeTop.GradientStops[0].Color.A -ne 255) { throw 'Info background gradient' }
'PASS: info card defaults, order normalization and moves, relative dates, playtime formats, name limit, look-only options, reset and the background gradient.'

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
