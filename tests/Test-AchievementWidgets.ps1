# powershell.exe -NoProfile -ExecutionPolicy Bypass -STA -File tests/Test-AchievementWidgets.ps1
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$build = Join-Path $root 'source\StartPage\bin\Release'
Add-Type -AssemblyName PresentationFramework
foreach ($name in @('Gu.Wpf.NumericInput','Newtonsoft.Json','Playnite.SDK','StartPage.SDK','StartPage.SDK.Async','felixkmh.PlayniteCommon','SqlNado','StartPagePlugin')) {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $build ($name + '.dll')))
}
$assembly = [LandingPage.Views.AchievementWidgetView].Assembly
$flags = [Reflection.BindingFlags]'Instance,Public,NonPublic'
$static = [Reflection.BindingFlags]'Static,Public,NonPublic'
function Field($obj,$name,$value) { $obj.GetType().GetField($name,$flags).SetValue($obj,$value) }
function Render($view) { [void]$view.GetType().GetMethod('Render',([Reflection.BindingFlags]'Instance,NonPublic,DeclaredOnly')).Invoke($view,@()); return $view.Content.Content }
function Texts($node) {
    if ($node -is [Windows.Controls.TextBlock]) { $node.Text }
    if ($node -is [Windows.Controls.Panel]) { foreach ($child in $node.Children) { Texts $child } }
    elseif ($node -is [Windows.Controls.Border]) { Texts $node.Child }
}
$progressType = $assembly.GetType('LandingPage.Models.ShelfAchievementProgress')
$dictType = [Collections.Generic.Dictionary`2].MakeGenericType([guid],$progressType)
$data = [Activator]::CreateInstance($dictType)
$games = [Collections.Generic.List[Playnite.SDK.Models.Game]]::new()
foreach ($entry in @(@('Alpha',8,10),@('Beta',10,10),@('Gamma',0,20),@('Hidden',9,10))) {
    $game = [Playnite.SDK.Models.Game]::new(); $game.Id = [guid]::NewGuid(); $game.Name = $entry[0]; $game.Hidden = $game.Name -eq 'Hidden'
    $games.Add($game)
    $progress = [Activator]::CreateInstance($progressType)
    $progress.Total = $entry[2]; $progress.Unlocked = $entry[1]; $data.Add($game.Id,$progress)
}
$views = @()
try {
    foreach ($id in @('AchievementProgress','AchievementFinishNext','AchievementGoals')) {
        $view = [LandingPage.Views.AchievementWidgetView]::new($id); $views += $view
        $view.Settings.ShowArtwork = $false
        Field $view 'visible' $true; Field $view 'games' $games; Field $view 'progress' $data
        $panel = Render $view
        if ($id -eq 'AchievementProgress') {
            if ($panel.Children.Count -ne 3 -or $panel -isnot [Windows.Controls.WrapPanel]) { throw 'Progress cards should exclude hidden games and include completed games' }
            $view.Settings.MinimumPercent = 75; $view.Settings.MaximumRemaining = 2
            if ((Render $view).Children.Count -ne 2) { throw 'Progress/remaining filters did not apply' }
            $view.Settings.TitleSize = 29; $view.Settings.DetailSize = 17; $view.Settings.CustomTextColors = $true; $view.Settings.TitleColor = '#FF8800'
            $view.Settings.CardWidth = 333; $view.Settings.BorderWidth = 4; $view.Settings.ProgressStyle = [LandingPage.Settings.AchievementProgressStyle]::Both
            $panel = Render $view; $card = $panel.Children[0]
            if ($card.Width -ne 333 -or $card.BorderThickness.Left -ne 4) { throw 'Independent card appearance did not apply' }
            $countsStyle = $view.Settings.TextStyles['Counts']; $countsStyle.UseDefaults = $false; $countsStyle.Size = 22; $countsStyle.Bold = $true
            $percentStyle = $view.Settings.TextStyles['Percentage']; $percentStyle.UseDefaults = $false; $percentStyle.Size = 19; $percentStyle.Italic = $true
            $card = (Render $view).Children[0]
            $inline = @($card.Child.Children[0].Children[0].Children[1].Inlines)
            if ($inline[0].FontSize -ne 22 -or $inline[0].FontWeight -ne [Windows.FontWeights]::Bold -or $inline[2].FontSize -ne 19 -or $inline[2].FontStyle -ne [Windows.FontStyles]::Italic) { throw 'Independent count/percentage text styles were not applied to the actual card text' }
            $title = $card.Child.Children[0].Children[0].Children[0]
            if ($title.FontSize -ne 29 -or $title.Foreground.Color.ToString() -ne '#FFFF8800') { throw 'Text customization must work without general appearance enabled' }
        }
        elseif ($id -eq 'AchievementFinishNext') {
            if ($panel.Children.Count -ne 2 -or ((Texts $panel) -join '|') -match 'Beta|Hidden') { throw 'Finish next includes completed/hidden games' }
            if (((Texts $panel.Children[0]) -join '|') -notmatch 'Alpha') { throw 'Finish next does not prioritize fewest remaining' }
            $view.Settings.DetailBold = $true; $view.Settings.DetailItalic = $true; $view.Settings.DetailSize = 20
            $panel = Render $view; $runs = @($panel.Children[0].Child.Children[0].Children[0].Children[1].Inlines)
            if ($runs[0].FontSize -ne 20 -or $runs[0].FontWeight -ne [Windows.FontWeights]::Bold -or $runs[0].FontStyle -ne [Windows.FontStyles]::Italic) { throw 'Finish-next metadata does not respect the independent shared detail style' }

        }
        else {
            if (((Texts $panel) -join '|') -notmatch 'Add games') { throw 'Empty goal state is missing' }
            $goal = [LandingPage.Settings.AchievementGoal]::new(); $goal.GameId = $games[0].Id; $goal.GameName = 'Alpha'; $goal.TargetPercent = 75
            $view.Settings.Goals.Add($goal)
            $panel = Render $view
            if ($panel.Children.Count -ne 1 -or ((Texts $panel) -join '|') -notmatch 'reached') { throw 'Per-game percentage target was not applied' }
            $goalStyle = $view.Settings.TextStyles['Goal']; $goalStyle.UseDefaults = $false; $goalStyle.Size = 27; $goalStyle.Bold = $true
            $targetText = (Render $view).Children[0].Child.Children[0].Children[0].Children[2]
            if ($targetText.FontSize -ne 27 -or $targetText.FontWeight -ne [Windows.FontWeights]::Bold) { throw 'Goal target formatting was not applied' }
            $goal.TargetPercent = 90
            if (((Texts (Render $view)) -join '|') -match 'reached') { throw 'Unreached target was incorrectly completed' }
        }
    }
    $sourceSettings = $views[2].Settings
    $selectedId = $games[0].Id; $hoveredId = $games[1].Id
    $sourceSettings.GameSource = [LandingPage.Settings.AchievementGoalSource]::SelectedGame
    if ($sourceSettings.ResolveGoalGame($selectedId,$hoveredId) -ne $selectedId) { throw 'Selected goal source did not select the library game' }
    $sourceSettings.GameSource = [LandingPage.Settings.AchievementGoalSource]::HoveredGame
    if ($sourceSettings.ResolveGoalGame($selectedId,$hoveredId) -ne $hoveredId -or $sourceSettings.ResolveGoalGame($selectedId,$null)) { throw 'Hovered goal source used selection instead' }
    $sourceSettings.GameSource = [LandingPage.Settings.AchievementGoalSource]::HoveredOrSelectedGame
    if ($sourceSettings.ResolveGoalGame($selectedId,$hoveredId) -ne $hoveredId -or $sourceSettings.ResolveGoalGame($selectedId,$null) -ne $selectedId) { throw 'Combined goal source precedence is wrong' }
    $sourceSettings.TargetPercent = 65
    $view = $views[0]
    $settingsEditor = [LandingPage.Views.Settings.AchievementWidgetSettingsView]::new(); $settingsEditor.DataContext = $view.Settings
    $settingsEditor.Measure([Windows.Size]::new(400,3000)); $settingsEditor.Arrange([Windows.Rect]::new(0,0,400,3000))
    $node = [LandingPage.Models.Layout.ViewProperties]::new(); $node.ViewId = 'AchievementGoals'; $node.AchievementSettings = $views[2].Settings
    $clone = [LandingPage.Models.DashboardProfiles].GetMethod('Clone').MakeGenericMethod([LandingPage.Models.Layout.ViewProperties]); $copy = $clone.Invoke($null,@($node))
    if ($copy.AchievementSettings.Goals.Count -ne 1 -or $copy.AchievementSettings.Goals[0].TargetPercent -ne 90) { throw 'Goals/settings did not survive profile cloning' }
    if ($copy.AchievementSettings.GameSource -ne [LandingPage.Settings.AchievementGoalSource]::HoveredOrSelectedGame -or $copy.AchievementSettings.TargetPercent -ne 65) { throw 'Goal source/default target did not persist' }
    $copy.AchievementSettings.Goals[0].TargetPercent = 20
    if ($node.AchievementSettings.Goals[0].TargetPercent -ne 90) { throw 'Independent snapshots share goals' }
    $node.ViewId = 'DigitalClock'
    if ($node.ShouldSerializeAchievementSettings()) { throw 'Unrelated widgets should not export achievement settings' }
    # Bulk SuccessStory snapshot is cached and never writes the provider data.
    $tempRoot = Join-Path $env:TEMP ('StartPage-achievement-tests-' + [guid]::NewGuid())
    $folder = Join-Path $tempRoot 'cebe6d32-8c46-4459-b993-5a5189d60788\SuccessStory'
    [void][IO.Directory]::CreateDirectory($folder)
    $path = Join-Path $folder ($games[0].Id.ToString() + '.json')
    [IO.File]::WriteAllText($path,'{"Total":10,"Unlocked":8}')
    try {
        $reader = $assembly.GetType('LandingPage.Models.ShelfAchievements').GetMethod('GetSnapshotAsync',$static)
        $first = $reader.Invoke($null,@([LandingPage.Settings.AchievementsProvider]::SuccessStory,[string]$tempRoot))
        $second = $reader.Invoke($null,@([LandingPage.Settings.AchievementsProvider]::SuccessStory,[string]$tempRoot))
        $result = $first.GetAwaiter().GetResult()
        if (![object]::ReferenceEquals($first,$second) -or $result[$games[0].Id].Unlocked -ne 8) { throw 'Provider snapshot was not shared or counts were incorrect' }
        if ([IO.File]::ReadAllText($path) -ne '{"Total":10,"Unlocked":8}') { throw 'Provider cache was modified' }
        $listReader = $assembly.GetType('LandingPage.Models.GameAchievementList').GetMethod('Read',$static)
        [IO.File]::WriteAllText($path,'{"Items":[{"Name":"Earned","Description":"Description","DateUnlocked":"2026-01-01T12:00:00Z","UrlUnlocked":"https://example.com/icon.png"},{"Name":"Locked","DateUnlocked":null}]}')
        $list = $listReader.Invoke($null,@([string]$tempRoot,[LandingPage.Settings.AchievementsProvider]::SuccessStory,$games[0].Id))
        if ($list.Count -ne 2 -or $list[0].Unlocked -ne 1 -or $list[1].Unlocked -ne 0) { throw 'SuccessStory list lost locked/unlocked definitions' }
        $options = [LandingPage.Settings.AchievementWidgetSettings]::Create('GameAchievementList')
        if ($options.GameSource -ne [LandingPage.Settings.AchievementGoalSource]::HoveredOrSelectedGame -or $options.Limit -ne 0) { throw 'List widget should follow hover/selection and show all by default' }
        $listView = [LandingPage.Views.AchievementWidgetView]::new('GameAchievementList'); $views += $listView
        $listView.Settings.ShowArtwork = $false; $listView.Settings.TitleSize = 25; $listView.Settings.ShowDescription = $true
        $rowMethod = $listView.GetType().GetMethod('AchievementRow',$flags)
        foreach ($roleName in @('Description','GameName','UnlockState','UnlockDate')) {
            $style = $listView.Settings.TextStyles[$roleName]; $style.UseDefaults = $false; $style.Size = 21; $style.Bold = $true; $style.Italic = $true
        }
        $row = $rowMethod.Invoke($listView,@('Fixture game',$list[0]))
        $rowText = (Texts $row) -join '|'
        $fields = $row.Child.Children[0].Children
        foreach ($index in @(1,2,3,4)) { if ($fields[$index].FontSize -ne 21 -or $fields[$index].FontWeight -ne [Windows.FontWeights]::Bold -or $fields[$index].FontStyle -ne [Windows.FontStyles]::Italic) { throw 'Game achievement text role did not receive its own formatting' } }

        if ($rowText -notmatch 'Earned' -or $rowText -notmatch 'Description' -or $rowText -notmatch 'Unlocked') { throw 'Achievement list row lost configured fields' }
        $listView.Settings.ShowDescription = $false; $listView.Settings.ShowUnlockDate = $false; $listView.Settings.ShowUnlockState = $false
        $row = $rowMethod.Invoke($listView,@('Fixture game',$list[0]))
        if (((Texts $row) -join '|') -match 'Description|Unlocked') { throw 'Achievement list field toggles did not apply' }
        # Row mode must realize only the visible subset, not load every achievement/icon.
        $rowType = $assembly.GetType('LandingPage.Views.AchievementWidgetView+AchievementListRow')
        $rowsType = [Collections.Generic.List`1].MakeGenericType($rowType)
        $manyRows = [Activator]::CreateInstance($rowsType)
        for ($i=0; $i -lt 1000; $i++) {
            $item = [Activator]::CreateInstance($rowType,$true)
            $rowType.GetField('GameName',$flags).SetValue($item,'Fixture game')
            $rowType.GetField('Entry',$flags).SetValue($item,$list[0]); $manyRows.Add($item)
        }
        $virtual = $listView.GetType().GetMethod('CreateVirtualList',$flags).Invoke($listView,(,$manyRows))
        $virtualWindow = [Windows.Window]::new(); $virtualWindow.Width = 500; $virtualWindow.Height = 350; $virtualWindow.Content = $virtual
        try {
            $virtualWindow.Show(); $virtualWindow.UpdateLayout()
            if (!$virtual.ItemContainerGenerator.ContainerFromIndex(0) -or $virtual.ItemContainerGenerator.ContainerFromIndex(999)) { throw 'Achievement rows are not virtualized' }
            $virtual.ScrollIntoView($manyRows[999]); $virtualWindow.UpdateLayout()
            if (!$virtual.ItemContainerGenerator.ContainerFromIndex(999)) { throw 'Virtual list cannot reach its final achievement' }
        } finally { $virtualWindow.Content = $null; $virtualWindow.Close() }
        'PASS: 1,000 achievement rows realize only visible content and scroll to the final achievement.'
        $options.ListFilter = [LandingPage.Settings.AchievementListFilter]::Locked
        $filter = [LandingPage.Views.AchievementWidgetView].GetMethod('FilterEntries',$static)
        $filtered = @($filter.Invoke($null,@($list,$options)))
        if ($filtered.Count -ne 1 -or $filtered[0].Name -ne 'Locked') { throw 'Locked achievement filter is incorrect' }
        $databasePath = Join-Path $tempRoot 'achievement_cache.db'
        $db = [SqlNado.SQLiteDatabase]::new($databasePath)
        try {
            foreach ($sql in @(
                'CREATE TABLE Games (Id INTEGER PRIMARY KEY, PlayniteGameId TEXT)',
                'CREATE TABLE AchievementDefinitions (Id INTEGER PRIMARY KEY, GameId INTEGER, DisplayName TEXT, Description TEXT, UnlockedIconPath TEXT, LockedIconPath TEXT)',
                'CREATE TABLE UserGameProgress (Id INTEGER PRIMARY KEY, GameId INTEGER, CacheKey TEXT)',
                'CREATE TABLE UserAchievements (AchievementDefinitionId INTEGER, UserGameProgressId INTEGER, Unlocked INTEGER, UnlockTimeUtc TEXT)',
                'INSERT INTO AchievementDefinitions VALUES (1,1,''Earned'',''Description'',''earned.png'',''locked.png'')',
                'INSERT INTO AchievementDefinitions VALUES (2,1,''Locked'',''Still locked'',''earned2.png'',''locked2.png'')',
                'INSERT INTO UserGameProgress VALUES (1,1,NULL)',
                'INSERT INTO UserAchievements VALUES (1,1,1,''2026-01-01T12:00:00Z'')'
            )) { [void]$db.ExecuteNonQuery($sql,[object[]]@()) }
            [void]$db.ExecuteNonQuery('INSERT INTO Games VALUES (1,?)',[object[]]@($games[0].Id.ToString()))
        } finally { $db.Dispose() }
        try {
            $provider = @([Enum]::GetValues([LandingPage.Settings.AchievementsProvider]) | Where-Object { $_ -ne [LandingPage.Settings.AchievementsProvider]::SuccessStory })[0]
            $sqlList = $listReader.Invoke($null,@([string]$tempRoot,[LandingPage.Settings.AchievementsProvider]$provider,$games[0].Id))
            if ($sqlList.Count -ne 2 -or @($sqlList | Where-Object Unlocked -eq 1).Count -ne 1 -or @($sqlList | Where-Object Name -eq 'Locked')[0].Unlocked -ne 0) { throw 'SQLite list must include definitions with no UserAchievements row' }
            if (!$sqlList[0].UnlockedIconPath.StartsWith($tempRoot)) { throw 'Relative cached icons were not resolved' }
            $secondGame = [guid]::NewGuid()
            $db = [SqlNado.SQLiteDatabase]::new($databasePath)
            try {
                [void]$db.ExecuteNonQuery('INSERT INTO Games VALUES (2,?)',[object[]]@($secondGame.ToString()))
                foreach ($sql in @(
                    'INSERT INTO AchievementDefinitions VALUES (3,2,''Other game'',''Other description'',NULL,NULL)',
                    'INSERT INTO UserGameProgress VALUES (2,2,NULL)',
                    'INSERT INTO UserAchievements VALUES (2,1,1,''2026-01-03T12:00:00Z'')',
                    'INSERT INTO UserAchievements VALUES (3,2,1,''2026-01-02T12:00:00Z'')'
                )) { [void]$db.ExecuteNonQuery($sql,[object[]]@()) }
            } finally { $db.Dispose() }
            $recentReader = $assembly.GetType('LandingPage.Models.GameAchievementList').GetMethod('ReadRecent',$static)
            $eligible = [string[]]@($games[0].Id.ToString(),$secondGame.ToString())
            $feed = $recentReader.Invoke($null,@([string]$tempRoot,[LandingPage.Settings.AchievementsProvider]$provider,$eligible,2,1,0,100))
            if ($feed.Count -ne 2 -or $feed[0].Name -ne 'Locked' -or $feed[1].Name -ne 'Other game') { throw 'Recent feed did not apply per-game limits before filling total' }
            $allFeed = $recentReader.Invoke($null,@([string]$tempRoot,[LandingPage.Settings.AchievementsProvider]$provider,$eligible,0,0,0,100))
            if ($allFeed.Count -ne 3) { throw 'Zero limits must allow all recent achievements' }
            $dayFeed = $recentReader.Invoke($null,@([string]$tempRoot,[LandingPage.Settings.AchievementsProvider]$provider,$eligible,0,0,1,100))
            if ($dayFeed.Count -ne 0) { throw 'Recent day range did not filter old unlocks' }
            $ssFeed = $recentReader.Invoke($null,@([string]$tempRoot,[LandingPage.Settings.AchievementsProvider]::SuccessStory,[string[]]@($games[0].Id.ToString()),0,0,0,100))
            if ($ssFeed.Count -ne 1 -or $ssFeed[0].Name -ne 'Earned') { throw 'SuccessStory recent feed must show only unlocked achievements' }
            'PASS: recent feeds from both providers, per-game refill, unlimited counts and date range.'

        } finally { [IO.File]::Delete($databasePath) }
        'PASS: full SuccessStory and SQLite achievement lists, locked definitions without user rows, source defaults, filters and relative icons.'

    } finally { [IO.File]::Delete($path); [IO.Directory]::Delete($folder); [IO.Directory]::Delete((Split-Path $folder)); [IO.Directory]::Delete($tempRoot) }
    'PASS: achievement card rendering, finish-next filters/order, goal targets, independent appearance, settings editor, profile cloning and shared read-only provider snapshots.'
} finally { foreach ($view in $views) { $view.OnViewClosed() } }






# Step 25.4: every progress graphic uses the shared progress look (shelf styles, fills, colors, text and trophy).
$legacy = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"ProgressStyle":2,"RingSize":80,"BarHeight":10,"ProgressColor":"#FF123456","TrackColor":"#FF222222","CompleteColor":"#FF00AA00","ShowPercent":false,"CustomizeRecentProgress":true}',[LandingPage.Settings.AchievementWidgetSettings])
$look = $legacy.ProgressLook
if ($look.AchievementStyle -ne 'RingAndBar' -or $look.AchievementRingSize -ne 80 -or $look.AchievementRingThickness -ne 10 -or $look.AchievementBarHeight -ne 10 -or !$look.AchievementCustomColors -or $look.AchievementBarColor -ne '#FF123456' -or $look.AchievementTrackColor -ne '#FF222222' -or !$look.AchievementHighlightComplete -or $look.AchievementCompleteColor -ne '#FF00AA00' -or $look.AchievementRingPercent -or !$look.AchievementHideText) { throw 'Old achievement card graphic did not convert to the progress look' }
$recentLook = $legacy.RecentProgressLook
if ($recentLook.AchievementStyle -ne 'BarOnly' -or $recentLook.AchievementBarHeight -ne 2 -or !$recentLook.AchievementCustomColors -or $recentLook.AchievementBarColor -ne '#FF123456') { throw 'Old Recent achievements bar did not convert' }
$legacy.ProgressStyle = [LandingPage.Settings.AchievementProgressStyle]::Ring
if ($legacy.ProgressLook.AchievementStyle -ne 'Ring') { throw 'The old graphic choice no longer updates the look' }
$legacy.ProgressLook.AchievementStyle = [LandingPage.Models.ShelfAchievementStyle]::Segments; $legacy.ShowProgressGraphic = $false; $legacy.ShowProgressGraphic = $true
if ($legacy.ProgressLook.AchievementStyle -ne 'TextAndBar' -or $legacy.ProgressLook.AchievementBarType -ne 'Segments') { throw 'Hiding and showing the graphic reset its style' }
$legacy.ProgressLook.AchievementFill = [LandingPage.Models.ShelfAchievementFill]::Stripes; $legacy.RecentProgressLook.AchievementStyle = [LandingPage.Models.ShelfAchievementStyle]::Dots
$cloned = [LandingPage.Models.DashboardProfiles].GetMethod('Clone').MakeGenericMethod([LandingPage.Settings.AchievementWidgetSettings]).Invoke($null,@($legacy))
if ($cloned.ProgressLook.AchievementBarType -ne 'Segments' -or $cloned.ProgressLook.AchievementFill -ne 'Stripes' -or $cloned.RecentProgressLook.AchievementBarType -ne 'Dots' -or [object]::ReferenceEquals($cloned.ProgressLook,$legacy.ProgressLook)) { throw 'Progress looks did not persist in profiles' }
# The card draws the chosen style: segments with the custom color.
$segmentView = [LandingPage.Views.AchievementWidgetView]::new('AchievementProgress')
try {
    $segmentView.Settings.ShowArtwork = $false; $segmentView.Settings.ProgressLook = $cloned.ProgressLook
    Field $segmentView 'visible' $true; Field $segmentView 'games' $games; Field $segmentView 'progress' $data
    $card = (Render $segmentView).Children[0]
    $graphic = @($card.Child.Children | Where-Object Name -eq 'ProgressGraphic')
    if ($graphic.Count -ne 1 -or $graphic[0].Children[0] -isnot [Windows.Controls.Primitives.UniformGrid] -or $graphic[0].Children[0].Columns -ne 10) { throw 'Achievement card did not draw the segmented progress look' }
    $segmentView.Settings.ShowProgressGraphic = $false
    if (@((Render $segmentView).Children[0].Child.Children | Where-Object Name -eq 'ProgressGraphic').Count -ne 0) { throw 'Hidden progress graphic is still drawn' }
} finally { $segmentView.OnViewClosed() }
# The shared look is implemented by shelves, the Featured game settings and the stand-alone look with the same option names.
$featured = [LandingPage.Settings.FeaturedGameSettings]::new(); $featured.AchievementStyle = [LandingPage.Models.ShelfAchievementStyle]::Gauge; $featured.AchievementSegments = 7; $featured.AchievementTextBold = $true
$copy = [LandingPage.Models.ProgressLook]::new(); $copy.CopyFrom($featured)
if ($copy.AchievementStyle -ne 'Gauge' -or $copy.AchievementSegments -ne 7 -or !$copy.AchievementTextBold -or ![LandingPage.Models.IProgressLook].IsAssignableFrom([LandingPage.Models.ShelveProperties])) { throw 'Progress look options do not match between widgets' }
$featuredClone = [LandingPage.Models.DashboardProfiles].GetMethod('Clone').MakeGenericMethod([LandingPage.Settings.FeaturedGameSettings]).Invoke($null,@($featured))
if ($featuredClone.AchievementStyle -ne 'Gauge' -or $featuredClone.AchievementSegments -ne 7 -or !$featuredClone.AchievementTextBold -or !$featuredClone.ShowAchievementTrophy) { throw 'Featured game progress options did not persist' }
# Recent achievements: the group bar redraws from its look.
$hostControl = [LandingPage.Controls.ProgressGraphicHost]::new(); $hostControl.Total = 1; $hostControl.Value = 0.25; $hostControl.Look = $cloned.RecentProgressLook
if ($hostControl.Content -isnot [Windows.Controls.StackPanel] -or !@($hostControl.Content.Children | Where-Object { $_ -is [Windows.Controls.Primitives.UniformGrid] }) -or !(@(Texts $hostControl.Content) -contains '25%')) { throw 'Recent achievements group progress did not use its look' }
'PASS: achievement cards and Recent achievements use the shared progress look; old graphics convert; looks persist in profiles; shelves and game widgets share the option names.'

# Step 25.5: rarity, hidden achievements, points, groups, timelines, game filters, card clicks, refresh and goal notifications.
$old = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Limit":5,"TextStyles":{"Description":{"UseDefaults":false,"Size":20}}}',[LandingPage.Settings.AchievementWidgetSettings])
if ($old.ShowRarity -or $old.ShowPoints -or $old.HideHiddenLocked -or $old.ShowListSummary -or $old.NotifyGoalReached -or $old.MaximumRarity -ne 100 -or $old.RefreshSeconds -ne 60 -or $old.MinimumTotal -ne 0 -or
    $old.ListGrouping -ne 'None' -or $old.ClickAction -ne 'SelectGame' -or !$old.TextStyles.ContainsKey('Rarity') -or $old.TextStyles['Description'].Size -ne 20) { throw 'Old achievement settings did not load with neutral 25.5 defaults' }
$new = [LandingPage.Settings.AchievementWidgetSettings]::Create('GameAchievementList')
$new.ShowRarity = $true; $new.ShowPoints = $true; $new.ColorByRarity = $true; $new.RarityBorders = $true; $new.HideHiddenLocked = $true; $new.ShowListSummary = $true
$new.MaximumRarity = 20; $new.RareThreshold = 12; $new.UltraRareColor = '#FF010203'; $new.ListGrouping = 'Rarity'; $new.ListOrder = 'RarestFirst'; $new.RarityFormat = 'Percent'
$new.ClickAction = 'StartGame'; $new.RefreshSeconds = 2; $new.MinimumTotal = 15; $new.NotifyGoalReached = $true
if ($new.RefreshSeconds -ne 5) { throw 'Refresh interval is not clamped to 5 seconds' }
$copy = [LandingPage.Models.DashboardProfiles].GetMethod('Clone').MakeGenericMethod([LandingPage.Settings.AchievementWidgetSettings]).Invoke($null,@($new))
foreach ($name in @('ShowRarity','ShowPoints','ColorByRarity','RarityBorders','HideHiddenLocked','ShowListSummary','MaximumRarity','RareThreshold','UltraRareColor','ListGrouping','ListOrder','RarityFormat','ClickAction','RefreshSeconds','MinimumTotal','NotifyGoalReached')) {
    if ("$($copy.$name)" -ne "$($new.$name)") { throw "Achievement option $name did not survive a profile copy" }
}
'PASS: 25.5 achievement options load neutral from old settings and persist in profiles.'
# Rarity tiers and text.
$tiers = [LandingPage.Settings.AchievementWidgetSettings]::new()
if ($tiers.TierOf(3) -ne 'UltraRare' -or $tiers.TierOf(8) -ne 'Rare' -or $tiers.TierOf(30) -ne 'Uncommon' -or $tiers.TierOf(70) -ne 'Common' -or $tiers.TierOf($null) -ne 'Unknown') { throw 'Rarity tiers are wrong' }
$tiers.ShowRarity = $true; $tiers.ShowPoints = $true
if ($tiers.RarityText(7.5,30) -notmatch '^Rare, 7[.,]5%  .  30 pts$' -or $tiers.RarityText($null,$null) -ne '') { throw ('Rarity text is wrong: ' + $tiers.RarityText(7.5,30)) }
$tiers.RarityFormat = 'Tier'; if ($tiers.RarityText(2,$null) -ne 'Ultra rare') { throw 'Rarity tier format is wrong' }
# Providers: SuccessStory percent, hidden flag and points (100% means unknown), and the newer Playnite Achievements columns.
$rarityRoot = Join-Path $env:TEMP ('StartPage-rarity-tests-' + [guid]::NewGuid())
$ssFolder = Join-Path $rarityRoot 'cebe6d32-8c46-4459-b993-5a5189d60788\SuccessStory'; [void][IO.Directory]::CreateDirectory($ssFolder)
$rarityGame = [guid]::NewGuid()
[IO.File]::WriteAllText((Join-Path $ssFolder ($rarityGame.ToString() + '.json')),'{"Items":[{"Name":"Rare one","DateUnlocked":"2026-02-01T12:00:00Z","Percent":3.5,"GamerScore":50},{"Name":"Secret","Description":"Spoiler","DateUnlocked":null,"IsHidden":true,"Percent":40},{"Name":"Unknown","DateUnlocked":"2026-01-01T12:00:00Z","Percent":100}]}')
try {
    $listReader = $assembly.GetType('LandingPage.Models.GameAchievementList').GetMethod('Read',$static)
    $ss = $listReader.Invoke($null,@([string]$rarityRoot,[LandingPage.Settings.AchievementsProvider]::SuccessStory,$rarityGame))
    if ($ss[0].Rarity -ne 3.5 -or $ss[0].Points -ne 50 -or $ss[1].Hidden -ne 1 -or $ss[1].Rarity -ne 40 -or $ss[2].Rarity -ne $null) { throw 'SuccessStory rarity, hidden flag or points were not read' }
    $databasePath = Join-Path $rarityRoot 'achievement_cache.db'
    $db = [SqlNado.SQLiteDatabase]::new($databasePath)
    try {
        foreach ($sql in @(
            'CREATE TABLE Games (Id INTEGER PRIMARY KEY, PlayniteGameId TEXT)',
            'CREATE TABLE AchievementDefinitions (Id INTEGER PRIMARY KEY, GameId INTEGER, DisplayName TEXT, Description TEXT, UnlockedIconPath TEXT, LockedIconPath TEXT, GlobalPercentUnlocked REAL, Hidden INTEGER, Points INTEGER)',
            'CREATE TABLE UserGameProgress (Id INTEGER PRIMARY KEY, GameId INTEGER, CacheKey TEXT)',
            'CREATE TABLE UserAchievements (AchievementDefinitionId INTEGER, UserGameProgressId INTEGER, Unlocked INTEGER, UnlockTimeUtc TEXT)',
            'INSERT INTO AchievementDefinitions VALUES (1,1,''Rare'',''d'',NULL,NULL,2.5,0,90)',
            'INSERT INTO AchievementDefinitions VALUES (2,1,''Common'',''d'',NULL,NULL,80,1,10)',
            'INSERT INTO UserGameProgress VALUES (1,1,NULL)',
            'INSERT INTO UserAchievements VALUES (1,1,1,''2026-01-01T12:00:00Z'')',
            'INSERT INTO UserAchievements VALUES (2,1,1,''2026-01-02T12:00:00Z'')'
        )) { [void]$db.ExecuteNonQuery($sql,[object[]]@()) }
        [void]$db.ExecuteNonQuery('INSERT INTO Games VALUES (1,?)',[object[]]@($rarityGame.ToString()))
    } finally { $db.Dispose() }
    $provider = @([Enum]::GetValues([LandingPage.Settings.AchievementsProvider]) | Where-Object { $_ -ne [LandingPage.Settings.AchievementsProvider]::SuccessStory })[0]
    $pa = @($listReader.Invoke($null,@([string]$rarityRoot,[LandingPage.Settings.AchievementsProvider]$provider,$rarityGame)))
    $rare = @($pa | Where-Object Name -eq 'Rare')[0]; $common = @($pa | Where-Object Name -eq 'Common')[0]
    if ($rare.Rarity -ne 2.5 -or $rare.Points -ne 90 -or $common.Hidden -ne 1) { throw 'Playnite Achievements rarity, hidden flag or points were not read' }
    $recentReader = $assembly.GetType('LandingPage.Models.GameAchievementList').GetMethod('ReadRecent',$static)
    $rareFeed = @($recentReader.Invoke($null,@([string]$rarityRoot,[LandingPage.Settings.AchievementsProvider]$provider,[string[]]@($rarityGame.ToString()),0,0,0,10)))
    if ($rareFeed.Count -ne 1 -or $rareFeed[0].Name -ne 'Rare') { throw 'Recent feed did not apply the rarity filter' }
    'PASS: both providers read rarity, hidden flags and points; older databases fall back; the recent feed filters by rarity.'
    # List filters, orders and groups.
    $o = [LandingPage.Settings.AchievementWidgetSettings]::Create('GameAchievementList')
    $filter = [LandingPage.Views.AchievementWidgetView].GetMethod('FilterEntries',$static)
    $o.ListOrder = 'RarestFirst'; $names = @($filter.Invoke($null,@($ss,$o)) | ForEach-Object Name) -join ','
    if ($names -ne 'Rare one,Secret,Unknown') { throw "Rarest first order is wrong: $names" }
    $o.ListOrder = 'OldestUnlock'; $names = @($filter.Invoke($null,@($ss,$o)) | ForEach-Object Name) -join ','
    if ($names -ne 'Unknown,Rare one,Secret') { throw "Timeline order is wrong: $names" }
    $o.MaximumRarity = 10; $names = @($filter.Invoke($null,@($ss,$o)) | ForEach-Object Name) -join ','
    if ($names -ne 'Rare one') { throw "Rarity filter is wrong: $names" }
    $o.MaximumRarity = 100; $o.ListOrder = 'ProviderOrder'; $o.ListGrouping = 'Rarity'
    $group = [LandingPage.Views.AchievementWidgetView].GetMethod('GroupEntries',$static)
    $entryType = $assembly.GetType('LandingPage.Models.GameAchievementEntry'); $entryList = [Activator]::CreateInstance([Collections.Generic.List`1].MakeGenericType($entryType))
    foreach ($entry in $ss) { $entryList.Add($entry) }
    $groups = @($group.Invoke($null,@($entryList,$o)) | ForEach-Object Key) -join ','
    if ($groups -ne 'Ultra rare,Uncommon,Unknown rarity') { throw "Rarity groups are wrong: $groups" }
    $o.ListGrouping = 'UnlockState'; $groups = @($group.Invoke($null,@($entryList,$o)) | ForEach-Object Key) -join ','
    if ($groups -ne 'Unlocked,Locked') { throw "Unlock groups are wrong: $groups" }
    # Rows: secret hidden achievements, rarity line colored by tier and rarity borders.
    $rowView = [LandingPage.Views.AchievementWidgetView]::new('GameAchievementList')
    try {
        $rowView.Settings.ShowArtwork = $false; $rowView.Settings.HideHiddenLocked = $true; $rowView.Settings.ShowRarity = $true; $rowView.Settings.ColorByRarity = $true; $rowView.Settings.RarityBorders = $true
        $rowMethod = $rowView.GetType().GetMethod('AchievementRow',$flags)
        $secret = $rowMethod.Invoke($rowView,@('Game',$ss[1])); $text = (Texts $secret) -join '|'
        if ($text -notmatch 'Hidden achievement' -or $text -match 'Secret|Spoiler') { throw 'Locked hidden achievement was not kept secret' }
        $rareRow = $rowMethod.Invoke($rowView,@('Game',$ss[0])); $line = @($rareRow.Child.Children[0].Children | Where-Object { $_.Text -match '%' })[0]
        $tierColor = [Windows.Media.ColorConverter]::ConvertFromString($rowView.Settings.UltraRareColor).ToString()
        if (!$line -or $line.Foreground.Color.ToString() -ne $tierColor -or $rareRow.BorderBrush.Color.ToString() -ne $tierColor) { throw 'Rarity line or border is not colored by tier' }
        $rowView.Settings.HideHiddenLocked = $false
        if (((Texts ($rowMethod.Invoke($rowView,@('Game',$ss[1])))) -join '|') -notmatch 'Secret') { throw 'Hidden achievements stay secret with the option off' }
    } finally { $rowView.OnViewClosed() }
    'PASS: rarest first, timeline order, rarity filter, rarity and unlock groups, secret hidden achievements and rarity colors.'
} finally { [IO.Directory]::Delete($rarityRoot,$true) }
# Cards: minimum achievements, new orders, goal notifications.
$cardView = [LandingPage.Views.AchievementWidgetView]::new('AchievementProgress')
try {
    $cardView.Settings.ShowArtwork = $false; Field $cardView 'visible' $true; Field $cardView 'games' $games; Field $cardView 'progress' $data
    $cardView.Settings.MinimumTotal = 15; $titles = @((Render $cardView).Children | ForEach-Object { (Texts $_)[0] })
    if ($titles -join ',' -ne 'Gamma') { throw ('Minimum achievements filter is wrong: ' + ($titles -join ',')) }
    $cardView.Settings.MinimumTotal = 0; $cardView.Settings.Order = 'ProgressAscending'
    if ((Texts (Render $cardView).Children[0])[0] -ne 'Gamma') { throw 'Least progress first order is wrong' }
    $cardView.Settings.Order = 'MostRemaining'
    if ((Texts (Render $cardView).Children[0])[0] -ne 'Gamma') { throw 'Most remaining first order is wrong' }
} finally { $cardView.OnViewClosed() }
$goalView = [LandingPage.Views.AchievementWidgetView]::new('AchievementGoals')
try {
    $goal = [LandingPage.Settings.AchievementGoal]::new(); $goal.GameId = $games[0].Id; $goal.GameName = 'Alpha'; $goal.TargetPercent = 90
    $goalView.Settings.Goals.Add($goal); $goalView.Settings.NotifyGoalReached = $true
    Field $goalView 'visible' $true; Field $goalView 'games' $games; Field $goalView 'progress' $data
    [void](Render $goalView)
    if (!$goal.WasBelowTarget -or $goal.Notified) { throw 'Goal below its target was not armed' }
    $data[$games[0].Id].Unlocked = 9; [void](Render $goalView)
    if (!$goal.Notified) { throw 'Reached goal was not notified' }
    $goal.TargetPercent = 85; if ($goal.Notified) { throw 'Changing the target did not re-arm the goal' }
    $data[$games[0].Id].Unlocked = 8
} finally { $goalView.OnViewClosed() }
'PASS: minimum achievements, least progress and most remaining orders, goal notifications armed below target and re-armed by a new target.'
# Editor: only the widget's tabs; Look opens Layout/Text/Colors; opening changes nothing.
$expected = @{ AchievementProgress = 'Games,Content,Progress,Look'; AchievementGoals = 'Games,Content,Progress,Goals,Look'; GameAchievementList = 'Game,Achievements,Content,Progress,Pinned games,Look'; RecentAchivements = 'Achievements,Content,Progress,Look' }
foreach ($id in $expected.Keys) {
    $settings = [LandingPage.Settings.AchievementWidgetSettings]::Create($id); $before = [Newtonsoft.Json.JsonConvert]::SerializeObject($settings)
    $editor = [LandingPage.Views.Settings.AchievementWidgetSettingsView]::new(); $editor.WidgetId = $id; $editor.DataContext = $settings
    $tabs = @($editor.Content.Children[0].Child.Children | Where-Object Visibility -eq 'Visible' | ForEach-Object Content) -join ','
    if ($tabs -ne $expected[$id]) { throw "$id editor shows tabs $tabs" }
    $editor.ShowPage('LookPage')
    if ($editor.CurrentPage -notin @('LayoutPage','TextPage','ColorsPage','LevelsPage') -or $editor.Content.Children[1].Visibility -ne 'Visible') { throw "$id Look tab did not open its sub-tabs" }
    if ($id -eq 'RecentAchivements') { $editor.ShowPage('LayoutPage'); if ($editor.CurrentPage -eq 'LayoutPage') { throw 'Recent achievements shows the Layout page' } }
    $editor.ShowPage('ContentPage'); if ($editor.CurrentPage -ne 'ContentPage') { throw "$id Content page did not open" }
    if ([Newtonsoft.Json.JsonConvert]::SerializeObject($settings) -ne $before) { throw "Opening the $id editor changed its settings" }
}
'PASS: achievement editors show only their tabs, Look opens its sub-tabs, Recent has no Layout page and opening changes nothing.'
# Step 25.5: Bar position Left side / Right side moves the whole graphic (ring, stars, text and bar) to that side of the card;
# "Vertical bar" turns bars vertical, along the card height on the sides and with Bar width as length elsewhere.
$sideView = [LandingPage.Views.AchievementWidgetView]::new('AchievementProgress')
$sideWindow = [Windows.Window]::new(); $sideWindow.Width = 700; $sideWindow.Height = 500
try {
    $look = $sideView.Settings.ProgressLook
    $look.AchievementStyle = 'RingAndBar'; $look.AchievementHideText = $false; $look.AchievementBarPosition = 'RightSide'; $sideView.Settings.ShowArtwork = $false
    Field $sideView 'visible' $true; Field $sideView 'games' $games; Field $sideView 'progress' $data
    $panel = Render $sideView; $sideWindow.Content = $panel; $sideWindow.Show(); $sideWindow.UpdateLayout()
    $row = $panel.Children[0].Child.Children[0]; $side = $row.Children[0]; $info = $row.Children[1]
    if ($side.Name -ne 'ProgressSide' -or [Windows.Controls.DockPanel]::GetDock($side) -ne 'Right') { throw 'Progress is not on the right side of the card' }
    $column = @($side.Children | Where-Object Name -eq 'ProgressColumn')[0]
    if (!$column -or @($column.Children | Where-Object Name -eq 'ProgressLine').Count -ne 1 -or @($info.Children | Where-Object Name -eq 'ProgressGraphic').Count) { throw 'Ring and text did not move to the side' }
    if (@($side.Children | Where-Object Name -eq 'VerticalProgressBar').Count -or $column.Width -ne 120) { throw 'Bar should stay horizontal in the side column until Vertical bar is on' }
    $look.AchievementBarVertical = $true; $look.AchievementBarPosition = 'LeftSide'
    $panel = Render $sideView; $sideWindow.Content = $panel; $sideWindow.UpdateLayout()
    $row = $panel.Children[0].Child.Children[0]; $side = $row.Children[0]
    $holder = @($side.Children | Where-Object Name -eq 'VerticalProgressBar')[0]
    if ([Windows.Controls.DockPanel]::GetDock($side) -ne 'Left' -or !$holder -or $holder.Child.LayoutTransform.Angle -ne -90 -or $holder.ActualHeight -lt $row.ActualHeight - 1) { throw 'Vertical side bar does not run along the card height' }
    $look.AchievementStyle = 'Stars'; $look.AchievementBarPosition = 'RightSide'
    $panel = Render $sideView; $side = $panel.Children[0].Child.Children[0].Children[0]
    if ($side.Name -ne 'ProgressSide' -or !@($side.Children | Where-Object Name -eq 'ProgressColumn').Count) { throw 'Stars did not move to the side' }
    # Side area: gap, width, one row and stacked arrangements, vertical position.
    $look.AchievementStyle = 'RingAndBar'; $look.AchievementBarVertical = $false; $look.ShowAchievementTrophy = $true
    $look.AchievementGap = 20; $look.SideWidth = 260; $look.SideArrangement = 'Row'; $look.SideAlignment = 'Top'
    $panel = Render $sideView; $sideWindow.Content = $panel; $sideWindow.UpdateLayout()
    $side = $panel.Children[0].Child.Children[0].Children[0]; $column = @($side.Children | Where-Object Name -eq 'ProgressColumn')[0]
    if ($side.Margin.Left -ne 30 -or $side.Width -ne 260 -or $column -isnot [Windows.Controls.DockPanel] -or $column.VerticalAlignment -ne 'Top') { throw 'Side area gap, width, row arrangement or position were not applied' }
    $tops = @($column.Children | ForEach-Object { [Math]::Round($_.TransformToAncestor($column).Transform([Windows.Point]::new(0,$_.ActualHeight/2)).Y) } | Sort-Object -Unique)
    if ($tops.Count -ne 1) { throw 'Row arrangement put the trophy, ring and bar on different lines' }
    $look.SideArrangement = 'Stacked'; $look.SideWidth = 0
    $column = @((Render $sideView).Children[0].Child.Children[0].Children[0].Children | Where-Object Name -eq 'ProgressColumn')[0]
    if ($column -isnot [Windows.Controls.StackPanel] -or $column.Children.Count -lt 3) { throw 'Stacked arrangement did not put each part on its own line' }
    $look.SideArrangement = 'Automatic'; $look.AchievementGap = 0; $look.SideAlignment = 'Center'; $look.ShowAchievementTrophy = $false; $look.AchievementBarVertical = $true
    if ([LandingPage.Models.ProgressLook]::new().AchievementGap -ne 0 -or [LandingPage.Models.ProgressLook]::new().SideArrangement -ne 'Automatic') { throw 'Side area defaults changed' }
    # Vertical bars below the text use Bar width (or 60 px) as their length.
    $look.AchievementStyle = 'BarOnly'; $look.AchievementBarPosition = 'BelowText'; $look.AchievementBarWidth = 80
    $graphic = @((Render $sideView).Children[0].Child.Children | Where-Object Name -eq 'ProgressGraphic')[0]
    $bar = $graphic.Children[$graphic.Children.Count-1]
    if ($bar.LayoutTransform.Angle -ne -90 -or $bar.Width -ne 80) { throw 'Vertical bar below the text is not vertical with its length' }
    # Gaps work for every progress look through the shared renderer (a shelf look here), and copy between looks.
    $shelf = [LandingPage.Models.ShelveProperties]::new(); $shelf.AchievementStyle = 'TextAndBar'; $shelf.AchievementGap = 12; $shelf.AchievementBarGap = 7
    $request = [LandingPage.Controls.ProgressGraphic+Request]::new(); $request.Look = $shelf; $request.Value = 3; $request.Total = 10; $request.Text = '3/10'
    $parts = [LandingPage.Controls.ProgressGraphic]::Build($request)
    $plain = [LandingPage.Models.ShelveProperties]::new(); $plain.AchievementStyle = 'TextAndBar'; $request.Look = $plain; $base = [LandingPage.Controls.ProgressGraphic]::Build($request)
    if ($parts[0].Margin.Top - $base[0].Margin.Top -ne 12 -or $parts[1].Margin.Top - $base[1].Margin.Top -ne 7) { throw 'Gap to the content or gap between the bar and the text was not applied' }
    $shelf.AchievementBarPosition = 'BesideText'; $request.Look = $shelf; $beside = [LandingPage.Controls.ProgressGraphic]::Build($request)
    $besideLabel = @($beside[0].Children | Where-Object { $_ -is [Windows.Controls.TextBlock] })[0]
    if ($besideLabel.Margin.Right -ne 13) { throw 'Bar gap beside the text was not applied' }
    $lookCopy = [LandingPage.Models.ProgressLook]::new(); $lookCopy.CopyFrom($shelf)
    if ($lookCopy.AchievementGap -ne 12 -or $lookCopy.AchievementBarGap -ne 7 -or [LandingPage.Models.ShelveProperties]::new().AchievementGap -ne 0) { throw 'Gaps do not copy between looks or do not start at 0' }
    $copy = [LandingPage.Models.DashboardProfiles].GetMethod('Clone').MakeGenericMethod([LandingPage.Settings.AchievementWidgetSettings]).Invoke($null,@($sideView.Settings))
    if (!$copy.ProgressLook.AchievementBarVertical) { throw 'Vertical bar did not persist' }
    $shelfLook = [LandingPage.Models.ShelveProperties]::new(); $shelfLook.AchievementBarVertical = $true; $shelfCopy = [LandingPage.Models.ProgressLook]::new(); $shelfCopy.CopyFrom($shelfLook)
    if (!$shelfCopy.AchievementBarVertical -or [LandingPage.Models.ProgressLook]::new().AchievementBarVertical) { throw 'Vertical bar is not a shared look option that starts off' }
    # Only the achievement cards offer the side positions; the dropdowns show readable names.
    $editor = [LandingPage.Views.Settings.ProgressLookEditor]::new()
    if (@($editor.FindName('BarPositionBox').ItemsSource).Count -ne 3) { throw 'Side bar positions are offered outside achievement cards' }
    $cardEditor = [LandingPage.Views.Settings.AchievementWidgetSettingsView]::new(); $cardEditor.WidgetId = 'AchievementProgress'
    $look = $cardEditor.GetType().GetField('cardLook',$flags).GetValue($cardEditor)
    if (@($look.FindName('BarPositionBox').ItemsSource) -notcontains [LandingPage.Models.ShelfAchievementBarPosition]::LeftSide) { throw 'Achievement cards do not offer the side bar positions' }
    $cardEditor.WidgetId = 'GameAchievementList'; if (@($look.FindName('BarPositionBox').ItemsSource).Count -ne 3) { throw 'The list summary offers side bar positions' }
    if ([LandingPage.Converters.EnumDisplayConverter]::Display([LandingPage.Models.ShelfAchievementBarPosition]::BelowText) -ne 'Below the text' -or [LandingPage.Converters.EnumDisplayConverter]::Display([LandingPage.Models.ShelfAchievementStyle]::BarOnly) -eq 'BarOnly') { throw 'Progress dropdowns do not show readable names' }
} finally { $sideWindow.Close(); $sideView.OnViewClosed() }
'PASS: side positions move the whole graphic (rings and stars too), Vertical bar works on the sides and below the text, persists and is shared; sides only on achievement cards; readable dropdown names.'
# Step 25.5: the graphic and the bar type are separate: every graphic with a bar draws any bar type; old combined styles convert.
$old = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"AchievementStyle":8,"AchievementHideText":true}',[LandingPage.Models.ProgressLook])
if ($old.AchievementStyle -ne 'TextAndBar' -or $old.AchievementBarType -ne 'Blocks') { throw 'Old "one block per achievement" style did not convert to Text and bar + Blocks' }
$shelfOld = [LandingPage.Models.ShelveProperties]::new(); $shelfOld.AchievementStyle = 'Dots'
if ($shelfOld.AchievementStyle -ne 'TextAndBar' -or $shelfOld.AchievementBarType -ne 'Dots') { throw 'Shelf look did not convert the old Dots style' }
if ([LandingPage.Models.ProgressStyles]::Graphics -contains [LandingPage.Models.ShelfAchievementStyle]::Segments -or [LandingPage.Models.ProgressStyles]::Graphics -notcontains [LandingPage.Models.ShelfAchievementStyle]::StarsAndBar) { throw 'Graphic dropdown lists the wrong choices' }
function Build-Parts($look) { $r = [LandingPage.Controls.ProgressGraphic+Request]::new(); $r.Look = $look; $r.Value = 3; $r.Total = 10; $r.Text = '3/10'; $r.Units = 10; $r.UnitsDone = 3; [LandingPage.Controls.ProgressGraphic]::Build($r) }
function Tree($n) { $n; if ($n -is [Windows.Controls.Panel]) { foreach ($c in $n.Children) { Tree $c } } elseif ($n -is [Windows.Controls.Decorator]) { Tree $n.Child } elseif ($n -is [Windows.Controls.ContentControl] -and $n.Content -is [Windows.DependencyObject]) { Tree $n.Content } }
$combo = [LandingPage.Models.ProgressLook]::new(); $combo.AchievementStyle = 'RingAndBar'; $combo.AchievementBarType = 'Segments'; $combo.AchievementSegments = 8
$all = @(Build-Parts $combo | ForEach-Object { Tree $_ })
if (!@($all | Where-Object { $_ -is [Windows.Controls.Viewbox] }).Count -or !@($all | Where-Object { $_ -is [Windows.Controls.Primitives.UniformGrid] -and $_.Columns -eq 8 }).Count) { throw 'Ring and bar did not draw a ring with a segmented bar' }
$combo.AchievementStyle = 'StarsAndBar'; $combo.AchievementBarType = 'Line'
$all = @(Build-Parts $combo | ForEach-Object { Tree $_ })
if (@($all | Where-Object { $_ -is [Windows.Shapes.Path] }).Count -lt 5 -or !@($all | Where-Object { $_ -is [Windows.Shapes.Ellipse] }).Count) { throw 'Stars and bar did not draw stars with the thin line' }
$combo.AchievementStyle = 'GaugeAndBar'; $combo.AchievementBarType = 'Blocks'
$parts = @(Build-Parts $combo); if ($parts.Count -ne 2 -or @($parts[1].Children).Count -ne 10) { throw 'Gauge and bar did not draw a gauge with one block per achievement' }
# Stars as the bar type: a ring with stars (sized by the bar height, three times it).
$combo.AchievementStyle = 'RingAndBar'; $combo.AchievementBarType = 'Stars'; $combo.AchievementBarHeight = 6
$all = @(Build-Parts $combo | ForEach-Object { Tree $_ })
$starPaths = @($all | Where-Object { $_ -is [Windows.Shapes.Path] -and $_.Width -eq 18 })
$starHost = @(Build-Parts $combo)[-1]
if ($starHost.HorizontalAlignment -ne 'Left') { throw 'Stars as the bar are centered instead of starting where the other bars start' }
if (!@($all | Where-Object { $_ -is [Windows.Controls.Viewbox] }).Count -or $starPaths.Count -ne 10) { throw ('Ring and bar with the Stars bar type did not draw a ring and stars sized by the bar height: ' + $starPaths.Count) }
$combo.AchievementStyle = 'BarOnly'; $combo.AchievementBarType = 'Dots'
$parts = @(Build-Parts $combo); if ($parts.Count -ne 1 -or $parts[0] -isnot [Windows.Controls.Primitives.UniformGrid]) { throw 'Bar only with dots should draw only the dots' }
$editor = [LandingPage.Views.Settings.ProgressLookEditor]::new()
if (@($editor.FindName('StyleBox').ItemsSource).Count -ne 10 -or !$editor.FindName('BarTypeBox')) { throw 'The progress editor does not have separate Graphic and Bar type dropdowns' }
'PASS: graphic and bar type are separate (ring, gauge and stars with any bar type), old combined styles convert, editors show both dropdowns.'
# Step 25.5: the ring, gauge and stars have their own colors, fill effect and animation (or the bar's); copy either way; editor sections.
$old = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"AchievementStyle":11,"AchievementFill":1,"AchievementCustomColors":true,"AchievementBarColor":"#FF112233"}',[LandingPage.Models.ProgressLook])
if (!$old.AchievementRingSameAsBar) { throw 'Old looks must keep the ring on the bar look' }
$ringLook = [LandingPage.Models.ProgressLook]::new(); $ringLook.AchievementStyle = 'RingAndBar'; $ringLook.AchievementCustomColors = $true; $ringLook.AchievementBarColor = '#FF112233'
$ringLook.AchievementRingSameAsBar = $false; $ringLook.AchievementRingCustomColors = $true; $ringLook.AchievementRingColor = '#FFAA0000'; $ringLook.AchievementRingFill = 'Gradient'; $ringLook.AchievementRingGradientColor = '#FF00AA00'
$parts = @(Build-Parts $ringLook); $all = @($parts | ForEach-Object { Tree $_ })
$viewbox = @($all | Where-Object { $_ -is [Windows.Controls.Viewbox] })[0]; $arc = @($viewbox.Child.Children | Where-Object { $_ -is [Windows.Shapes.Path] })[0]
if ($arc.Stroke -isnot [Windows.Media.LinearGradientBrush] -or $arc.Stroke.GradientStops[0].Color.ToString() -ne '#FFAA0000' -or $arc.Stroke.GradientStops[1].Color.ToString() -ne '#FF00AA00') { throw 'Ring did not use its own gradient colors' }
$barFill = @($all | Where-Object { $_ -is [Windows.Controls.ProgressBar] -or ($_ -is [Windows.Controls.Border] -and $_.Background -is [Windows.Media.SolidColorBrush] -and $_.Background.Color.ToString() -eq '#FF112233') })
if (!$barFill.Count) { throw 'Bar lost its own color when the ring has its own look' }
$ringLook.AchievementRingSameAsBar = $true
$arc = @(@(@(Build-Parts $ringLook) | ForEach-Object { Tree $_ } | Where-Object { $_ -is [Windows.Controls.Viewbox] })[0].Child.Children | Where-Object { $_ -is [Windows.Shapes.Path] })[0]
if ($arc.Stroke -isnot [Windows.Media.SolidColorBrush] -or $arc.Stroke.Color.ToString() -ne '#FF112233') { throw 'Ring with the bar look did not keep the old drawing' }
$ringLook.AchievementFill = 'Stripes'; $ringLook.AchievementAnimation = 'GrowIn'; [LandingPage.Models.ProgressStyles]::CopyBarToRing($ringLook)
if ($ringLook.AchievementRingSameAsBar -or $ringLook.AchievementRingFill -ne 'Stripes' -or $ringLook.AchievementRingColor -ne '#FF112233' -or $ringLook.AchievementRingAnimation -ne 'GrowIn') { throw 'Copy the bar look to the ring failed' }
$ringLook.AchievementRingFill = 'Glow'; $ringLook.AchievementRingColor = '#FF445566'; [LandingPage.Models.ProgressStyles]::CopyRingToBar($ringLook)
if ($ringLook.AchievementFill -ne 'Glow' -or $ringLook.AchievementBarColor -ne '#FF445566') { throw 'Copy the ring look to the bar failed' }
$shelfRing = [LandingPage.Models.ShelveProperties]::new(); $shelfRing.AchievementRingFill = 'Gradient'; $shelfRing.AchievementRingSameAsBar = $false; $shelfRing.ResetAchievementLook()
if (!$shelfRing.AchievementRingSameAsBar -or $shelfRing.AchievementRingFill -ne 'Solid') { throw 'Shelf reset did not reset the ring look' }
$editor = [LandingPage.Views.Settings.ProgressLookEditor]::new(); $sectionLook = [LandingPage.Models.ProgressLook]::new(); $editor.DataContext = $sectionLook
foreach ($case in @(@('TextOnly','Collapsed','Collapsed'),@('BarOnly','Visible','Collapsed'),@('Gauge','Collapsed','Visible'),@('StarsAndBar','Visible','Visible'))) {
    $sectionLook.AchievementStyle = $case[0]
    if ($editor.FindName('BarSection').Visibility -ne $case[1] -or $editor.FindName('RingSection').Visibility -ne $case[2]) { throw ('Editor sections are wrong for ' + $case[0]) }
}
if ($editor.FindName('CopyBarToRingButton').Visibility -ne 'Visible') { throw 'Copy buttons should show when both the bar and the ring are drawn' }
# Sub-tabs: Bar and Ring stay visible and are greyed out when the graphic does not draw them; one page shows at a time.
$sectionLook.AchievementStyle = 'Gauge'
if ($editor.FindName('BarTab').Visibility -ne 'Visible' -or $editor.FindName('BarTab').IsEnabled -or !$editor.FindName('RingTab').IsEnabled) { throw 'Bar tab should be greyed out (not hidden) for a gauge' }
if ($editor.FindName('UsesHint').Text -notmatch 'Ring, gauge, stars tab') { throw 'The Graphic tab does not say where the gauge options are' }
$editor.ShowPage('BarPage'); if ($editor.CurrentPage -ne 'GraphicPage') { throw 'A greyed-out sub-tab could be opened' }
$editor.ShowPage('RingPage')
$visiblePages = @($editor.FindName('Pages').Children | Where-Object Visibility -eq 'Visible' | ForEach-Object Name)
if ($editor.CurrentPage -ne 'RingPage' -or ($visiblePages -join ',') -ne 'RingPage') { throw ('Sub-tab pages are wrong: ' + ($visiblePages -join ',')) }
$sectionLook.AchievementStyle = 'BarOnly'; if ($editor.CurrentPage -ne 'GraphicPage') { throw 'The ring page stayed open after the graphic lost its ring' }
$sectionLook.AchievementStyle = 'StarsAndBar'; $editor.ShowPage('TextPage')
$reopened = [LandingPage.Views.Settings.ProgressLookEditor]::new(); $reopened.DataContext = $sectionLook
if ($reopened.CurrentPage -ne 'TextPage') { throw 'The progress look editor does not reopen on the last sub-tab' }
$editor.ShowPage('GraphicPage')
$sectionLook.AchievementBarType = 'Solid'; if ($editor.FindName('SegmentOptions').Visibility -ne 'Collapsed') { throw 'Segment options show for a solid bar' }
$sectionLook.AchievementBarType = 'Dots'; if ($editor.FindName('SegmentOptions').Visibility -ne 'Visible') { throw 'Segment options are hidden for dots' }
'PASS: the ring has its own colors, fill effect and animation (old looks keep the bar look), copies either way, sections follow the graphic and bar type; sub-tabs grey out (never hide) Bar and Ring and reopen on the last one.'
# Step 25.5: Playnite Achievements data: only the current user's progress (friends' rows are ignored), unlocked rows counted when the
# saved count is 0 (the fork's Local provider), and a per-widget achievement data source.
$paRoot = Join-Path $env:TEMP ('StartPage-pa-users-' + [guid]::NewGuid()); [void][IO.Directory]::CreateDirectory($paRoot)
$paDb = Join-Path $paRoot 'achievement_cache.db'; $mine = [guid]::NewGuid(); $localGame = [guid]::NewGuid()
$db = [SqlNado.SQLiteDatabase]::new($paDb)
try {
    foreach ($sql in @(
        'CREATE TABLE Users (Id INTEGER PRIMARY KEY, IsCurrentUser INTEGER)',
        'CREATE TABLE Games (Id INTEGER PRIMARY KEY, PlayniteGameId TEXT)',
        'CREATE TABLE AchievementDefinitions (Id INTEGER PRIMARY KEY, GameId INTEGER, DisplayName TEXT, Description TEXT, UnlockedIconPath TEXT, LockedIconPath TEXT)',
        'CREATE TABLE UserGameProgress (Id INTEGER PRIMARY KEY, UserId INTEGER, GameId INTEGER, CacheKey TEXT, TotalAchievements INTEGER, AchievementsUnlocked INTEGER, LastUpdatedUtc TEXT)',
        'CREATE TABLE UserAchievements (AchievementDefinitionId INTEGER, UserGameProgressId INTEGER, Unlocked INTEGER, UnlockTimeUtc TEXT)',
        'INSERT INTO Users VALUES (1,1)', 'INSERT INTO Users VALUES (2,0)',
        'INSERT INTO AchievementDefinitions VALUES (1,1,''A'',NULL,NULL,NULL)', 'INSERT INTO AchievementDefinitions VALUES (2,1,''B'',NULL,NULL,NULL)', 'INSERT INTO AchievementDefinitions VALUES (3,1,''C'',NULL,NULL,NULL)',
        'INSERT INTO AchievementDefinitions VALUES (4,2,''L1'',NULL,NULL,NULL)', 'INSERT INTO AchievementDefinitions VALUES (5,2,''L2'',NULL,NULL,NULL)',
        'INSERT INTO UserGameProgress VALUES (1,1,1,NULL,3,1,NULL)', 'INSERT INTO UserGameProgress VALUES (2,2,1,''friend:x'',3,3,NULL)',
        'INSERT INTO UserGameProgress VALUES (3,1,2,NULL,2,0,NULL)',
        'INSERT INTO UserAchievements VALUES (1,1,1,''2026-01-01T10:00:00Z'')',
        'INSERT INTO UserAchievements VALUES (1,2,1,''2026-01-01T10:00:00Z'')', 'INSERT INTO UserAchievements VALUES (2,2,1,''2026-01-02T10:00:00Z'')', 'INSERT INTO UserAchievements VALUES (3,2,1,''2026-01-03T10:00:00Z'')',
        'INSERT INTO UserAchievements VALUES (4,3,1,''2026-01-04T10:00:00Z'')', 'INSERT INTO UserAchievements VALUES (5,3,0,NULL)'
    )) { [void]$db.ExecuteNonQuery($sql,[object[]]@()) }
    [void]$db.ExecuteNonQuery('INSERT INTO Games VALUES (1,?)',[object[]]@($mine.ToString())); [void]$db.ExecuteNonQuery('INSERT INTO Games VALUES (2,?)',[object[]]@($localGame.ToString()))
} finally { $db.Dispose() }
try {
    $snap = $assembly.GetType('LandingPage.Models.ShelfAchievements').GetMethod('ReadDatabase',$static).Invoke($null,@([string]$paDb))
    if ($snap[$mine].Unlocked -ne 1 -or $snap[$mine].Total -ne 3) { throw ('A friend''s progress was counted as the user''s: ' + $snap[$mine].Unlocked) }
    if ($snap[$localGame].Unlocked -ne 1) { throw 'Unlocked rows were not counted when the saved count is 0 (Local provider)' }
    $provider = @([Enum]::GetValues([LandingPage.Settings.AchievementsProvider]) | Where-Object { $_ -ne [LandingPage.Settings.AchievementsProvider]::SuccessStory })[0]
    $list = @($assembly.GetType('LandingPage.Models.GameAchievementList').GetMethod('Read',$static).Invoke($null,@([string]$paRoot,[LandingPage.Settings.AchievementsProvider]$provider,$mine)))
    if ($list.Count -ne 3 -or @($list | Where-Object Unlocked -eq 1).Count -ne 1) { throw 'Achievement list shows friends'' unlocks' }
    $feed = @($assembly.GetType('LandingPage.Models.GameAchievementList').GetMethod('ReadRecent',$static).Invoke($null,@([string]$paRoot,[LandingPage.Settings.AchievementsProvider]$provider,[string[]]@($mine.ToString(),$localGame.ToString()),0,0,0,100)))
    if ($feed.Count -ne 2 -or @($feed | Where-Object Name -in @('B','C')).Count) { throw 'Recent feed shows friends'' unlocks' }
    'PASS: Playnite Achievements reads only the current user (no friends), counts unlocked rows for providers that save 0, in progress, lists and the recent feed.'
} finally { [IO.Directory]::Delete($paRoot,$true) }
$src = [LandingPage.Settings.AchievementWidgetSettings]::Create('AchievementProgress')
if ($src.DataSource -ne 'StartPageSetting') { throw 'Widgets must follow the StartPage setting by default' }
$src.DataSource = 'SuccessStory'; $copy = [LandingPage.Models.DashboardProfiles].GetMethod('Clone').MakeGenericMethod([LandingPage.Settings.AchievementWidgetSettings]).Invoke($null,@($src))
if ($copy.DataSource -ne 'SuccessStory' -or [LandingPage.Settings.AchievementSources]::Resolve('PlayniteAchievements') -ne 'PlayniteAchievements' -or [LandingPage.Settings.AchievementSources]::Resolve('SuccessStory') -ne 'SuccessStory') { throw 'Achievement data source did not persist or resolve' }
$statSource = [LandingPage.Settings.LibraryStatisticsSettings]::new(); $shelfSource = [LandingPage.Models.ShelveProperties]::new(); $featSource = [LandingPage.Settings.FeaturedGameSettings]::new()
if ($statSource.AchievementDataSource -ne 'StartPageSetting' -or $shelfSource.AchievementDataSource -ne 'StartPageSetting' -or $featSource.AchievementDataSource -ne 'StartPageSetting') { throw 'Statistics, shelves and game widgets must follow the StartPage setting by default' }
'PASS: every achievement widget, statistics, shelves and game widgets can choose their achievement data source (default: the StartPage setting), kept in profiles.'
# Step 25.5 performance: the card fingerprint is an integer hash over the games with achievement data (not a string of the whole
# library), and achievement data changes clear the caches and notify the widgets at once.
$fp = [LandingPage.Views.AchievementWidgetView].GetMethod('Fingerprint',$static)
$lib = [Collections.Generic.List[Playnite.SDK.Models.Game]]::new(); foreach ($g in $games) { $lib.Add($g) }
$noData = [Playnite.SDK.Models.Game]::new(); $noData.Id = [guid]::NewGuid(); $noData.Name = 'No achievements'; $lib.Add($noData)
$before = $fp.Invoke($null,@([LandingPage.Settings.AchievementsProvider]::SuccessStory,$lib,$data))
$noData.Name = 'Renamed'; $noData.Favorite = $true
if ($fp.Invoke($null,@([LandingPage.Settings.AchievementsProvider]::SuccessStory,$lib,$data)) -ne $before) { throw 'Games without achievement data changed the card fingerprint' }
$data[$games[1].Id].Unlocked = 9
$afterProgress = $fp.Invoke($null,@([LandingPage.Settings.AchievementsProvider]::SuccessStory,$lib,$data)); $data[$games[1].Id].Unlocked = 10
if ($afterProgress -eq $before) { throw 'Progress changes did not change the card fingerprint' }
$games[0].Favorite = $true; $afterFlag = $fp.Invoke($null,@([LandingPage.Settings.AchievementsProvider]::SuccessStory,$lib,$data)); $games[0].Favorite = $false
if ($afterFlag -eq $before -or $fp.Invoke($null,@([LandingPage.Settings.AchievementsProvider]::PlayniteAchievements,$lib,$data)) -eq $before) { throw 'Favorite or provider changes did not change the card fingerprint' }
$watcherType = $assembly.GetType('LandingPage.Models.AchievementDataWatcher')
$cacheField = $assembly.GetType('LandingPage.Models.GameAchievementList').GetField('cache',$static)
$cacheType = $cacheField.FieldType; $cacheInstance = $cacheField.GetValue($null)
$cachedType = $assembly.GetType('LandingPage.Models.GameAchievementList+Cached'); $cached = [Activator]::CreateInstance($cachedType,$true)
$cacheInstance['probe'] = $cached
$bulkExpires = $assembly.GetType('LandingPage.Models.ShelfAchievements').GetField('bulkExpires',$static); $bulkExpires.SetValue($null,[DateTime]::UtcNow.AddMinutes(5))
$script:notified = 0; $handler = [EventHandler]{ param($s,$e) $script:notified++ }
$add = $watcherType.GetEvent('Changed',$static).GetAddMethod($true); $remove = $watcherType.GetEvent('Changed',$static).GetRemoveMethod($true)
[void]$add.Invoke($null,@($handler))
try {
    [void]$watcherType.GetMethod('RaiseNow',$static).Invoke($null,@())
    if ($cacheInstance.Count -ne 0 -or $bulkExpires.GetValue($null) -gt [DateTime]::UtcNow -or $script:notified -ne 1) { throw 'An achievement data change did not clear the caches and notify the widgets' }
} finally { [void]$remove.Invoke($null,@($handler)) }
$provider = Get-Content (Join-Path $root 'source\StartPage\PlayniteAchievementsProvider.cs') -Raw
if ($provider -notmatch 'FileSystemWatcher\(watchDir, "achievement_cache\.db\*"\)') { throw 'The legacy watcher misses WAL writes' }
'PASS: cheaper card fingerprint (only games with data), data changes clear caches and refresh widgets at once, WAL writes are watched.'
# Step 25.5: progress inside locked achievements (37/100) and trophy types from Playnite Achievements.
$progRoot = Join-Path $env:TEMP ('StartPage-pa-progress-' + [guid]::NewGuid()); [void][IO.Directory]::CreateDirectory($progRoot)
$progDb = Join-Path $progRoot 'achievement_cache.db'; $progGame = [guid]::NewGuid()
$db = [SqlNado.SQLiteDatabase]::new($progDb)
try {
    foreach ($sql in @(
        'CREATE TABLE Users (Id INTEGER PRIMARY KEY, IsCurrentUser INTEGER)', 'INSERT INTO Users VALUES (1,1)',
        'CREATE TABLE Games (Id INTEGER PRIMARY KEY, PlayniteGameId TEXT)',
        'CREATE TABLE AchievementDefinitions (Id INTEGER PRIMARY KEY, GameId INTEGER, DisplayName TEXT, Description TEXT, UnlockedIconPath TEXT, LockedIconPath TEXT, GlobalPercentUnlocked REAL, Hidden INTEGER, Points INTEGER, TrophyType TEXT)',
        'CREATE TABLE UserGameProgress (Id INTEGER PRIMARY KEY, UserId INTEGER, GameId INTEGER, CacheKey TEXT)',
        'CREATE TABLE UserAchievements (AchievementDefinitionId INTEGER, UserGameProgressId INTEGER, Unlocked INTEGER, UnlockTimeUtc TEXT, ProgressNum INTEGER, ProgressDenom INTEGER)',
        'INSERT INTO AchievementDefinitions VALUES (1,1,''Far'',NULL,NULL,NULL,40,0,10,''bronze'')',
        'INSERT INTO AchievementDefinitions VALUES (2,1,''Close'',NULL,NULL,NULL,20,0,30,''gold'')',
        'INSERT INTO AchievementDefinitions VALUES (3,1,''Done'',NULL,NULL,NULL,60,0,15,''platinum'')',
        'INSERT INTO UserGameProgress VALUES (1,1,1,NULL)',
        'INSERT INTO UserAchievements VALUES (1,1,0,NULL,10,100)', 'INSERT INTO UserAchievements VALUES (2,1,0,NULL,9,10)', 'INSERT INTO UserAchievements VALUES (3,1,1,''2026-01-01T00:00:00Z'',NULL,NULL)'
    )) { [void]$db.ExecuteNonQuery($sql,[object[]]@()) }
    [void]$db.ExecuteNonQuery('INSERT INTO Games VALUES (1,?)',[object[]]@($progGame.ToString()))
} finally { $db.Dispose() }
try {
    $provider = @([Enum]::GetValues([LandingPage.Settings.AchievementsProvider]) | Where-Object { $_ -ne [LandingPage.Settings.AchievementsProvider]::SuccessStory })[0]
    $plist = @($assembly.GetType('LandingPage.Models.GameAchievementList').GetMethod('Read',$static).Invoke($null,@([string]$progRoot,[LandingPage.Settings.AchievementsProvider]$provider,$progGame)))
    $close = @($plist | Where-Object Name -eq 'Close')[0].psobject.BaseObject
    if ($close.ProgressNum -ne 9 -or $close.ProgressDenom -ne 10 -or $close.TrophyType -ne 'gold' -or $close.Rarity -ne 20) { throw 'Achievement progress, trophy type or rarity were not read' }
    $o = [LandingPage.Settings.AchievementWidgetSettings]::Create('GameAchievementList'); $o.ListOrder = 'ClosestToUnlock'
    $entryList = [Activator]::CreateInstance([Collections.Generic.List`1].MakeGenericType($assembly.GetType('LandingPage.Models.GameAchievementEntry'))); foreach ($e in $plist) { $entryList.Add($e) }
    $order = @([LandingPage.Views.AchievementWidgetView].GetMethod('FilterEntries',$static).Invoke($null,@($entryList,$o)) | ForEach-Object Name) -join ','
    if ($order -ne 'Close,Far,Done') { throw "Closest to unlocking order is wrong: $order" }
    $o.ShowTrophyType = $true; $o.ShowRarity = $true; $o.RarityFormat = 'Tier'
    if ($o.RarityText(20,$null,'gold') -notmatch '^Gold  .  Uncommon$') { throw ('Trophy type is not in the rarity line: ' + $o.RarityText(20,$null,'gold')) }
    $progView = [LandingPage.Views.AchievementWidgetView]::new('GameAchievementList')
    try {
        $progView.Settings.ShowArtwork = $false; $rowMethod = $progView.GetType().GetMethod('AchievementRow',$flags)
        $row = $rowMethod.Invoke($progView,@('Game',$close))
        if (@($row.Child.Children[0].Children | Where-Object Name -eq 'AchievementProgressGraphic').Count) { throw 'Achievement progress shows while the option is off' }
        $progView.Settings.ShowAchievementProgress = $true
        $row = $rowMethod.Invoke($progView,@('Game',$close)); $graphic = @($row.Child.Children[0].Children | Where-Object Name -eq 'AchievementProgressGraphic')
        if ($graphic.Count -ne 1 -or ((Texts $graphic[0]) -join '|') -notmatch '9/10') { throw 'Progress inside a locked achievement was not drawn' }
        $done = @($plist | Where-Object Name -eq 'Done')[0].psobject.BaseObject
        if (@(($rowMethod.Invoke($progView,@('Game',$done))).Child.Children[0].Children | Where-Object Name -eq 'AchievementProgressGraphic').Count) { throw 'Unlocked achievements should not show progress' }
    } finally { $progView.OnViewClosed() }
    $legacy = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{}',[LandingPage.Settings.AchievementWidgetSettings])
    if ($legacy.ShowAchievementProgress -or $legacy.ShowTrophyType) { throw 'New list options must start off' }
    'PASS: progress inside locked achievements (read, drawn with the progress look, closest-to-unlock sort) and trophy types in the rarity line.'
} finally { [IO.Directory]::Delete($progRoot,$true) }
# Step 25.5: levels. Automatic colors by trophy type when there is one (bronze and silver differ even in the same rarity tier),
# every level has its own name, color, badge and Show, and badges follow Playnite Achievements.
$lv = [LandingPage.Settings.AchievementWidgetSettings]::Create('GameAchievementList')
$bronze = $lv.LevelColor(30,'bronze'); $silver = $lv.LevelColor(30,'silver')
if ($bronze -eq $silver -or $lv.LevelOf(30,'silver') -ne 'Silver' -or $lv.LevelOf(30,$null) -ne 'Uncommon') { throw 'Bronze and silver trophies in the same rarity tier share a color' }
$lv.ColorSource = 'Rarity'; if ($lv.LevelColor(30,'bronze') -ne $lv.LevelColor(30,'silver')) { throw 'Rarity-only coloring should ignore trophy types' }
$lv.ColorSource = 'Automatic'
$lv.LevelStyle('Rare').Name = 'Shiny'; $lv.ShowRarity = $true; $lv.RarityFormat = 'Tier'
if ($lv.RarityText(8,$null) -ne 'Shiny') { throw 'Custom level names are not used in the rarity line' }
$lv.LevelStyle('Gold').Name = 'Golden'; $lv.ShowTrophyType = $true; if ($lv.RarityText(60,$null,'gold') -notmatch '^Golden') { throw 'Custom trophy level names are not used' }
$lv.LevelStyle('Bronze').Show = $false
if ($lv.IsLevelShown(60,'bronze') -or !$lv.IsLevelShown(60,'silver')) { throw 'Hidden levels are not left out' }
$copy = [LandingPage.Models.DashboardProfiles].GetMethod('Clone').MakeGenericMethod([LandingPage.Settings.AchievementWidgetSettings]).Invoke($null,@($lv))
if ($copy.LevelStyle('Rare').Name -ne 'Shiny' -or $copy.LevelStyle('Bronze').Show -or $copy.LevelStyles.Count -ne 9) { throw 'Level settings did not survive a profile copy' }
$oldLevels = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"LevelStyles":{"Rare":{"Name":"X"}}}',[LandingPage.Settings.AchievementWidgetSettings])
if ($oldLevels.LevelStyles.Count -ne 9 -or $oldLevels.LevelStyle('Gold').Color -ne '#FFFFC83D') { throw 'Missing levels are not filled with defaults' }
$badgeA = [LandingPage.Controls.AchievementBadges]::For('Common',$lv.LevelStyle('Common')); $badgeB = [LandingPage.Controls.AchievementBadges]::For('Silver',$lv.LevelStyle('Silver'))
if ($badgeA -isnot [Windows.Media.DrawingImage] -or !$badgeA.IsFrozen -or [object]::ReferenceEquals($badgeA,$badgeB) -or ![object]::ReferenceEquals($badgeA,[LandingPage.Controls.AchievementBadges]::For('Common',$lv.LevelStyle('Common')))) { throw 'Badges are not built, frozen and cached per look' }
$lv.LevelStyle('Common').BadgeFill = 'LevelColor'; if ([object]::ReferenceEquals($badgeA,[LandingPage.Controls.AchievementBadges]::For('Common',$lv.LevelStyle('Common')))) { throw 'Changing the badge fill did not change the badge' }
$badgeView = [LandingPage.Views.AchievementWidgetView]::new('GameAchievementList')
try {
    $badgeView.Settings.ShowArtwork = $false; $badgeView.Settings.ShowRarityBadge = $true; $badgeView.Settings.ShowTrophyBadge = $true; $badgeView.Settings.ShowRarity = $true
    $entryType = $assembly.GetType('LandingPage.Models.GameAchievementEntry'); $e = [Activator]::CreateInstance($entryType); $e.Name = 'Trophy'; $e.Rarity = 30; $e.TrophyType = 'silver'; $e.Unlocked = 1
    $row = $badgeView.GetType().GetMethod('AchievementRow',$flags).Invoke($badgeView,@('Game',$e))
    $levelRow = @($row.Child.Children[0].Children | Where-Object Name -eq 'LevelRow')[0]
    $badges = @($levelRow.Children | Where-Object Name -eq 'LevelBadge')
    if (!$levelRow -or $badges.Count -ne 2 -or $badges[0].ToolTip -ne 'Uncommon' -or $badges[1].ToolTip -ne 'Silver') { throw ('The rarity badge and the trophy badge are not both shown: ' + (($badges | ForEach-Object ToolTip) -join ',')) }
    $badgeView.Settings.ShowTrophyBadge = $false
    $row = $badgeView.GetType().GetMethod('AchievementRow',$flags).Invoke($badgeView,@('Game',$e)); $only = @(@($row.Child.Children[0].Children | Where-Object Name -eq 'LevelRow')[0].Children | Where-Object Name -eq 'LevelBadge')
    if ($only.Count -ne 1 -or $only[0].ToolTip -ne 'Uncommon') { throw 'With the trophy icon off only the rarity icon should show' }
    $badgeView.Settings.ShowRarityBadge = $false; $badgeView.Settings.ShowTrophyBadge = $true
    $row = $badgeView.GetType().GetMethod('AchievementRow',$flags).Invoke($badgeView,@('Game',$e)); $only = @(@($row.Child.Children[0].Children | Where-Object Name -eq 'LevelRow')[0].Children | Where-Object Name -eq 'LevelBadge')
    if ($only.Count -ne 1 -or $only[0].ToolTip -ne 'Silver') { throw 'With the rarity icon off only the trophy icon should show' }
    $badgeView.Settings.ShowTrophyBadge = $false
    $row = $badgeView.GetType().GetMethod('AchievementRow',$flags).Invoke($badgeView,@('Game',$e))
    if (@($row.Child.Children[0].Children | Where-Object Name -eq 'LevelRow').Count) { throw 'No icon row should be drawn with both icons off' }
    $legacyIcons = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{}',[LandingPage.Settings.AchievementWidgetSettings])
    if ($legacyIcons.ShowRarityBadge -or $legacyIcons.ShowTrophyBadge) { throw 'Icons must start off' }
} finally { $badgeView.OnViewClosed() }
$levelEditor = [LandingPage.Views.Settings.AchievementWidgetSettingsView]::new(); $levelEditor.WidgetId = 'RecentAchivements'; $levelEditor.DataContext = $lv
$levelEditor.ShowPage('LevelsPage'); if ($levelEditor.CurrentPage -ne 'LevelsPage') { throw 'Recent achievements has no Levels page' }
'PASS: levels: trophy types color separately from rarity, custom names, hidden levels, badges like Playnite Achievements, kept in profiles, Levels page.'
# Step 25.5: columns per row for cards and rows (0 = automatic).
$colView = [LandingPage.Views.AchievementWidgetView]::new('AchievementProgress')
try {
    $colView.Settings.ShowArtwork = $false; Field $colView 'visible' $true; Field $colView 'games' $games; Field $colView 'progress' $data
    $auto = Render $colView
    if ($auto -isnot [Windows.Controls.WrapPanel] -or $auto.Children[0].Width -ne $colView.Settings.CardWidth) { throw 'Automatic cards should wrap at the card width' }
    $colView.Settings.ColumnsPerRow = 2; $grid = Render $colView
    if ($grid -isnot [Windows.Controls.Primitives.UniformGrid] -or $grid.Columns -ne 2 -or ![double]::IsNaN($grid.Children[0].Width)) { throw 'Two columns per row did not give a stretching two-column grid' }
    $colView.Settings.Layout = 'Rows'; $colView.Settings.ColumnsPerRow = 3; $grid = Render $colView
    if ($grid -isnot [Windows.Controls.Primitives.UniformGrid] -or $grid.Columns -ne 3) { throw 'Rows did not get three columns per row' }
    $colView.Settings.ColumnsPerRow = 0; if ((Render $colView) -isnot [Windows.Controls.StackPanel]) { throw 'Automatic rows should stack' }
    $colView.Settings.ColumnsPerRow = 40; if ($colView.Settings.ColumnsPerRow -ne 12) { throw 'Columns per row is not limited to 12' }
} finally { $colView.OnViewClosed() }
if ([Newtonsoft.Json.JsonConvert]::DeserializeObject('{}',[LandingPage.Settings.AchievementWidgetSettings]).ColumnsPerRow -ne 0) { throw 'Columns per row must start automatic' }
'PASS: columns per row: automatic wrapping or stacking, or a fixed number of stretching cards or rows per row.'
# Step 25.5: no timer unless "Also check every" is on; refresh when a game closes (optional per widget).
$legacyRefresh = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{}',[LandingPage.Settings.AchievementWidgetSettings])
if ($legacyRefresh.PeriodicRefresh -or !$legacyRefresh.RefreshOnGameClosed) { throw 'Periodic checks must start off and game-closed checks on' }
$timerView = [LandingPage.Views.AchievementWidgetView]::new('AchievementProgress')
try {
    Field $timerView 'visible' $true; Field $timerView 'games' $games; Field $timerView 'progress' $data
    $timer = $timerView.GetType().GetField('timer',$flags).GetValue($timerView)
    [void]$timerView.GetType().GetMethod('StartTimer',$flags).Invoke($timerView,@())
    if ($timer.IsEnabled) { throw 'The refresh timer runs although periodic checks are off' }
    $timerView.Settings.PeriodicRefresh = $true; [void]$timerView.GetType().GetMethod('StartTimer',$flags).Invoke($timerView,@())
    if (!$timer.IsEnabled) { throw 'The refresh timer does not run with periodic checks on' }
    $timerView.Settings.PeriodicRefresh = $false; [void]$timerView.GetType().GetMethod('StartTimer',$flags).Invoke($timerView,@())
    if ($timer.IsEnabled) { throw 'Turning periodic checks off did not stop the timer' }
} finally { $timerView.OnViewClosed() }
$watcherType = $assembly.GetType('LandingPage.Models.AchievementDataWatcher')
$delays = $watcherType.GetField('GameClosedDelaysMs',$static); $oldDelays = $delays.GetValue($null); $delays.SetValue($null,[int[]]@(10,40))
# Script handlers cannot run on the timer thread: count the raises, and check the game-closed flag with a direct call.
$raised = $watcherType.GetField('RaisedCount',$static); $before = [int]$raised.GetValue($null)
try {
    [void]$watcherType.GetMethod('NotifyGameStopped',$static).Invoke($null,@())
    $deadline = [DateTime]::UtcNow.AddSeconds(5); while (([int]$raised.GetValue($null)) - $before -lt 2 -and [DateTime]::UtcNow -lt $deadline) { Start-Sleep -Milliseconds 20 }
    if ((([int]$raised.GetValue($null)) - $before) -ne 2) { throw 'Closing a game did not refresh the widgets twice' }
} finally { $delays.SetValue($null,$oldDelays) }
$script:closedFlag = $null; $closedHandler = [EventHandler]{ param($s,$e) $script:closedFlag = $e.GameClosed }
$evt = $watcherType.GetEvent('Changed',$static); [void]$evt.GetAddMethod($true).Invoke($null,@($closedHandler))
try {
    $raiseClosed = $watcherType.GetMethods($static) | Where-Object { $_.Name -eq 'Raise' -and $_.GetParameters().Count -eq 1 }
    [void]$raiseClosed.Invoke($null,@($true))
    if ($script:closedFlag -ne $true) { throw 'A game-closed refresh is not marked as such' }
} finally { [void]$evt.GetRemoveMethod($true).Invoke($null,@($closedHandler)) }
if ((Get-Content (Join-Path $root 'source/StartPage/LandingPageExtension.cs') -Raw) -notmatch 'AchievementDataWatcher\.NotifyGameStopped\(\)') { throw 'OnGameStopped does not notify the achievement widgets' }
'PASS: no refresh timer unless periodic checks are on; closing a game refreshes the achievement widgets (twice, as a game-closed change).'
# Step 25.5: without a trophy type (Steam), the trophy icon follows the rarity like Playnite Achievements.
$tr = [LandingPage.Settings.AchievementWidgetSettings]::Create('GameAchievementList'); $tr.ShowTrophyBadge = $true
if (!$tr.TrophyFromRarity) { throw 'Trophies from rarity must be on by default' }
$expect = @{ '3' = 'Platinum'; '8' = 'Gold'; '30' = 'Silver'; '70' = 'Bronze' }
foreach ($pair in $expect.GetEnumerator()) { $got = @($tr.BadgeLevels([double]$pair.Key,$null)); if ($got.Count -ne 1 -or "$($got[0])" -ne $pair.Value) { throw "Rarity $($pair.Key)% should give a $($pair.Value) trophy, got $($got -join ',')" } }
if ("$(@($tr.BadgeLevels(3,'b'))[0])" -ne 'Bronze') { throw 'A real trophy type (short code b) must win over the rarity' }
$tr.TrophyFromRarity = $false; if (@($tr.BadgeLevels(3,$null)).Count) { throw 'With trophies from rarity off, games without trophy types should show no trophy' }
'PASS: trophy icons follow the rarity when a game has no trophy types (Steam), real trophy types (and short codes) win.'
# The achievement database is looked for in each extension's own folder only: searching everything below froze Playnite at startup.
$searchRoot = Join-Path ([IO.Path]::GetTempPath()) ('sp-cache-search-' + [guid]::NewGuid())
try {
    $find = [LandingPage.LandingPageSettings].Assembly.GetType('LandingPage.PlayniteAchievementsProvider').GetMethod('FindAchievementCachePath',[Reflection.BindingFlags]'Static,NonPublic')
    $backup = Join-Path $searchRoot 'ext/migration_backups/1'; [void][IO.Directory]::CreateDirectory($backup); Set-Content (Join-Path $backup 'achievement_cache.db') 'x'
    if ($find.Invoke($null,[object[]]@([string]$searchRoot))) { throw 'A backup is not the achievement database' }
    $live = Join-Path $searchRoot 'ext/achievement_cache.db'; Set-Content $live 'x'
    if ([IO.Path]::GetFullPath($find.Invoke($null,[object[]]@([string]$searchRoot))) -ne [IO.Path]::GetFullPath($live)) { throw 'The achievement database was not found' }
    if ($find.Invoke($null,[object[]]@([string](Join-Path $searchRoot 'nothing')))) { throw 'A missing folder has no database' }
} finally { Remove-Item $searchRoot -Recurse -Force -ErrorAction SilentlyContinue }
'PASS: only the achievement database of an extension folder is used; its backups are never opened.'
