# powershell.exe -STA -File tests/Test-StarterProfiles.ps1
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$build = Join-Path $root 'source\StartPage\bin\Release'
Add-Type -AssemblyName PresentationFramework
foreach ($name in @('Gu.Wpf.NumericInput','Newtonsoft.Json','Playnite.SDK','StartPage.SDK','StartPage.SDK.Async','felixkmh.PlayniteCommon','StartPagePlugin')) {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $build ($name + '.dll')))
}
$context = [LandingPage.LandingPageSettings]::new()
$settingsType = [LandingPage.LandingPageSettings]
$providerProperty = $settingsType.GetProperty('SelectedAchievementsProvider')
$provider = [Enum]::GetValues($providerProperty.PropertyType)[1]; $providerProperty.SetValue($context,$provider)
$settingsType.GetProperty('BackgroundImagePath').SetValue($context,'Z:\Private\my-background.jpg')
$settingsType.GetProperty('BackgroundImageUri').SetValue($context,[uri]'file:///Z:/Private/my-background.jpg')
$builtin = [guid]'a6a3dcf6-9bfe-426c-afb0-9f49409ae0c5'
$templates = [LandingPage.Models.DashboardStarterTemplates]::Create($context,$builtin)
if ($templates.Count -ne 12 -or (@($templates | ForEach-Object Key) -join ',') -ne 'beginner,expert,retro-arcade,minimal,achievements,library,spotlight,inspector,insights,achievement-cards,layers,test-step') { throw 'Expected eleven starter templates and the test dashboard' }
if ($settingsType.GetProperty('DashboardPages').GetValue($context).Count -ne 0 -or $settingsType.GetProperty('BackgroundImagePath').GetValue($context) -ne 'Z:\Private\my-background.jpg') { throw 'Generating templates changed the live dashboard' }
$allowed = @('NotesWidget','ShortcutWidget','DividerWidget','RandomGame','PageTabs','GameFilters','LauncherBrowser','LauncherRail','LauncherSpotlight','DigitalClock','TextWidget','ToolbarWidget','GameShelves','RecentAchivements','FeaturedGame','GameDetailArtwork','GameDetailTitle','GameDetailDescription','GameDetailActivity','GameDetailActions','GameDetailDetails','GameLibraryList','LibraryStatistics','LibraryChart','AchievementProgress','AchievementFinishNext','ImageWidget','DividerWidget','ShortcutWidget','NotesWidget','RandomGame','ExtensionElement','HowLongToBeatTimes','GameScreenshots','GameTrailer','GameLogo','MusicNowPlaying','SteamNews','PlayniteWrapped')
$previewHashes = [Collections.Generic.HashSet[string]]::new()
$output = Join-Path $env:TEMP ('StartPage-starter-previews-' + [guid]::NewGuid())
[void][IO.Directory]::CreateDirectory($output)
foreach ($template in $templates) {
    [LandingPage.Models.DashboardProfiles]::Validate($template.Profile)
    if ($template.HasPageChoices) {
        for ($i = 1; $i -le $template.Profile.Snapshot.Pages.Count; $i++) {
            $template.PageChoice = $i
            $one = $template.SelectedLayout.Profile
            [LandingPage.Models.DashboardProfiles]::Validate($one)
            $only = $one.Snapshot.Pages[0]
            $shelfCount = @($only.Layout.Enumerate() | Where-Object { $_.ViewProperties.ViewId -eq 'GameShelves' }).Count
            if ($one.Snapshot.Pages.Count -ne 1 -or $only.Id -ne $one.Snapshot.ActivePageId -or $one.Snapshot.Shelves.Count -ne $shelfCount -or $only.Name -ne $template.Profile.Snapshot.Pages[$i-1].Name) { throw "Single-page extraction failed for $($template.Name)" }
        }
        $template.PageChoice = 0
    }
    if (!$template.Description -or !$template.Notes) { throw 'Starter cards need descriptions and dependency notes' }
    $snapshot = $template.Profile.Snapshot
    $shelfIds = [Collections.Generic.HashSet[guid]]::new()
    foreach ($page in $snapshot.Pages) {
        $toolbarCount = 0
        foreach ($node in $page.Layout.Enumerate()) {
            $view = $node.ViewProperties
            if (!$view) { continue }
            if ($view.PluginId -ne $builtin -or $view.ViewId -notin $allowed) { throw 'Starter should use supported built-in widgets only' }
            if ($view.ViewId -eq 'ToolbarWidget') { ++$toolbarCount; if ($view.ToolbarSettings.Items.Count -ne 7) { throw 'Starter navigation/profile toolbar is incomplete' } }
            if ($view.ViewId -eq 'GameShelves') { [void]$shelfIds.Add($view.InstanceId) }
        }
        if ($toolbarCount -ne 1) { throw 'Every starter page needs navigation' }
        if ($page.Background.ImageUri -or $page.Background.ImagePath) { throw 'Starters must not embed private background paths' }
    }
    if ($snapshot.Shelves.Count -ne $shelfIds.Count) { throw 'Starter shelves are not mapped to widget instances' }
    foreach ($id in $shelfIds) { if (!$snapshot.Shelves.ContainsKey($id)) { throw 'Missing starter shelf configuration' } }
    if ($snapshot.SharedSettings['SelectedAchievementsProvider'].ToObject($providerProperty.PropertyType) -ne $provider) { throw 'Achievement template should respect the selected data provider' }
    $json = [LandingPage.Models.DashboardProfiles]::Export($template.Profile)
    $copy = [LandingPage.Models.DashboardProfiles]::Import($json)
    if ($copy.Snapshot.Pages.Count -ne $snapshot.Pages.Count) { throw 'Starter profile export/import failed' }

    $preview = [LandingPage.Controls.DashboardTemplatePreview]::new(); $preview.Layout = $snapshot.Pages[0].Layout; $preview.Shelves = $snapshot.Shelves
    $preview.Measure([Windows.Size]::new(400,160)); $preview.Arrange([Windows.Rect]::new(0,0,400,160)); $preview.UpdateLayout()
    $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new(400,160,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($preview)
    $pixels = [byte[]]::new(400*160*4); $bitmap.CopyPixels($pixels,400*4,0)
    $hash = [Convert]::ToBase64String([Security.Cryptography.SHA256]::Create().ComputeHash($pixels))
    if (!$previewHashes.Add($hash)) { throw 'Starter previews must show distinct layouts' }
    $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new(); $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = [IO.File]::Create((Join-Path $output ($template.Key + '.png')))
    try { $encoder.Save($stream) } finally { $stream.Dispose() }
}
$library = $templates | Where-Object Key -eq 'library'
if ($library.Profile.Snapshot.Pages.Count -ne 2 -or $library.Profile.Snapshot.Pages[1].Name -ne 'Backlog') { throw 'Library starter should include a navigable backlog page' }
$backlogRules = @($library.Profile.Snapshot.Shelves.Values | ForEach-Object { $_.ShelveProperties })
if (!($backlogRules | Where-Object NeverPlayedOnly) -or !($backlogRules | Where-Object InstalledOnly) -or !($backlogRules | Where-Object FavoritesOnly)) { throw 'Library starter is missing useful shelf rules' }
$achievement = $templates | Where-Object Key -eq 'achievements'
if (!@($achievement.Profile.Snapshot.Shelves.Values | ForEach-Object { $_.ShelveProperties } | Where-Object ShowAchievementProgress)) { throw 'Achievement starter lacks progress metadata' }
$minimal = $templates | Where-Object Key -eq 'minimal'
$prepared = [LandingPage.Models.DashboardProfiles]::Prepare($minimal.Profile,$builtin)
$prepared.Pages[0].Name = 'Edited copy'
if ($minimal.Profile.Snapshot.Pages[0].Name -ne 'Home') { throw 'Applying/editing a template changes the recipe' }
$other = [LandingPage.Models.DashboardStarterTemplates]::Create($context,$builtin)
($other | Where-Object Key -eq 'minimal').Profile.Snapshot.Pages[0].Name = 'Separate gallery'
if ($minimal.Profile.Snapshot.Pages[0].Name -ne 'Home') { throw 'Starter generations share mutable data' }
$spotlight = $templates | Where-Object Key -eq 'spotlight'
$feature = @($spotlight.Profile.Snapshot.Pages[0].Layout.Enumerate() | Where-Object { $_.ViewProperties.ViewId -eq 'FeaturedGame' })[0]
if ($feature.ViewProperties.FeaturedGameSettings.Source -ne [LandingPage.Settings.FeaturedGameSource]::HoveredOrSelectedGame) { throw 'Spotlight does not follow hover/selection' }
$inspector = $templates | Where-Object Key -eq 'inspector'
$details = @($inspector.Profile.Snapshot.Pages[0].Layout.Enumerate() | Where-Object { $_.ViewProperties.ViewId -like 'GameDetail*' })
if ($details.Count -ne 5 -or @($details | Where-Object { $_.ViewProperties.GameDetailSettings.Source -ne [LandingPage.Settings.FeaturedGameSource]::DashboardDefault }).Count) { throw 'Inspector sections do not follow the same game' }
$description = @($details | Where-Object { $_.ViewProperties.ViewId -eq 'GameDetailDescription' })[0]
if ($description.ViewProperties.GameDetailSettings.DescriptionLength -ne 0 -or !$description.ViewProperties.GameDetailSettings.ShowDescriptionImages) { throw 'Inspector is missing full HTML description/images' }
$insights = $templates | Where-Object Key -eq 'insights'
$chart = @($insights.Profile.Snapshot.Pages[0].Layout.Enumerate() | Where-Object { $_.ViewProperties.ViewId -eq 'LibraryChart' })[0].ViewProperties.LibraryStatisticsSettings
if ($chart.ExtraCharts.Count -ne 2 -or $chart.ChartStyle -ne [LandingPage.Settings.StatisticsChartStyle]::Doughnut -or $chart.ExtraCharts[0].Metric -ne [LandingPage.Settings.StatisticsMetric]::Playtime -or $chart.ExtraCharts[1].ChartStyle -ne [LandingPage.Settings.StatisticsChartStyle]::VerticalBars) { throw 'Insights requires three independent chart recipes' }
$beginner = $templates | Where-Object Key -eq 'beginner'
$beginnerViews = @($beginner.Profile.Snapshot.Pages[0].Layout.Enumerate() | Where-Object ViewProperties | ForEach-Object ViewProperties)
if ($beginner.Profile.Snapshot.Pages.Count -ne 1 -or $beginnerViews.ViewId -notcontains 'GameLibraryList' -or ($beginnerViews | Where-Object ViewId -eq 'FeaturedGame').FeaturedGameSettings.Source -ne 'SelectedGame') { throw 'Beginner needs a single page with search and selected game details' }
$expert = $templates | Where-Object Key -eq 'expert'
if (($expert.Profile.Snapshot.Pages.Name -join ',') -ne 'Expert: Library,Expert: Backlog,Expert: Insights') { throw 'Expert should organize its widgets across three task-focused pages' }
$retro = $templates | Where-Object Key -eq 'retro-arcade'
$retroPage = $retro.Profile.Snapshot.Pages[0]
$retroViews = @($retroPage.Layout.Enumerate() | Where-Object ViewProperties | ForEach-Object ViewProperties)
if ($retroPage.ThemeKey -ne 'retro-arcade' -or $retroPage.UseGlobalBackground -or ($retroViews | Where-Object ViewId -eq 'GameLibraryList').GameLibraryListSettings.Grouping -ne 'Platform' -or $retroViews.ViewId -notcontains 'RandomGame') { throw 'Retro Arcade needs its own look, platform browser and random picker' }
$layers = $templates | Where-Object Key -eq 'layers'
$groups = @($layers.Profile.Snapshot.Pages | ForEach-Object { $_.Layout.Enumerate() } | Where-Object BackgroundChild)
$looks = @($groups | ForEach-Object LayerLook)
if ($layers.Profile.Snapshot.Pages.Count -ne 2 -or $groups.Count -ne 6 -or !($looks | Where-Object ShowTopOnHover) -or !($looks | Where-Object Blur) -or !($looks | Where-Object CornerRadius) -or !($looks | Where-Object TopMargin) -or @($looks | Where-Object Shade | ForEach-Object ShadeFrom | Select-Object -Unique).Count -ne 4 -or !($groups | Where-Object BackgroundLayer -eq 'Last')) { throw 'The Layers starter must show every layer setting' }
'PASS: eleven portable starters and the test dashboard, page navigation, shelf recipes, achievement provider, independent snapshots, profile round-trip, and distinct rendered previews.'
('Preview artifacts: ' + $output)

# Provider-backed dashboard: discover capabilities rather than adding duplicate achievement widgets.
$externalPlugin = [guid]::NewGuid()
$ids = @('PlayniteAchievements_GameSummariesGrid','PlayniteAchievements_RecentUnlocksGrid','PlayniteAchievements_Showcase_Statistics','PlayniteAchievements_Showcase_ActivityCalendar')
$views = [Collections.Generic.List[LandingPage.Models.Layout.StartPageViewArgs]]::new()
foreach ($id in $ids) {
    $view = [LandingPage.Models.Layout.StartPageViewArgs]::new($externalPlugin)
    $view.ViewId = $id; $view.Name = $id; $view.AllowMultipleInstances = $true
    $views.Add($view)
}
$integrated = [LandingPage.Models.DashboardStarterTemplates]::Create($context,$builtin,$views)
if ($integrated.Count -ne 13) { throw 'Enabled provider should offer the achievement dashboard starter' }
$dashboard = $integrated | Where-Object Key -eq 'provider-achievements'
[LandingPage.Models.DashboardProfiles]::Validate($dashboard.Profile)
$nodes = @($dashboard.Profile.Snapshot.Pages[0].Layout.Enumerate() | Where-Object ViewProperties)
$external = @($nodes | Where-Object { $_.ViewProperties.PluginId -eq $externalPlugin })
if ($external.Count -ne 4 -or @($external | Where-Object { $_.ViewProperties.ViewId -notin $ids }).Count) { throw 'Dashboard must use the four advertised external widgets' }
if (@($nodes | Where-Object { $_.ViewProperties.ViewId -eq 'ToolbarWidget' -and $_.Size.IsAuto }).Count -ne 1 -or $dashboard.Profile.Snapshot.Shelves.Count) { throw 'Achievement dashboard needs a toolbar and no leftover shelf data' }
$copy = [LandingPage.Models.DashboardProfiles]::Import([LandingPage.Models.DashboardProfiles]::Export($dashboard.Profile))
$prepared = [LandingPage.Models.DashboardProfiles]::Prepare($copy,$builtin)
foreach ($node in $external) {
    if (!@($prepared.Pages[0].Layout.Enumerate() | Where-Object { $_.ViewProperties.InstanceId -eq $node.ViewProperties.InstanceId -and $_.ViewProperties.PluginId -eq $externalPlugin })) { throw 'External widget identity lost in profile round-trip' }
}
$again = [LandingPage.Models.DashboardStarterTemplates]::Create($context,$builtin,$views) | Where-Object Key -eq 'provider-achievements'
$againIds = @($again.Profile.Snapshot.Pages[0].Layout.Enumerate() | Where-Object { $_.ViewProperties.PluginId -eq $externalPlugin } | ForEach-Object { $_.ViewProperties.InstanceId })
if (@($external | Where-Object { $_.ViewProperties.InstanceId -in $againIds }).Count) { throw 'New starter generations must not reuse external widget instances' }
$views[0].AllowMultipleInstances = $false
if ([LandingPage.Models.DashboardStarterTemplates]::Create($context,$builtin,$views).Count -ne 12) { throw 'Single-instance providers must not be duplicated by a starter' }
$views[0].AllowMultipleInstances = $true
$views[0].PluginId = [guid]::NewGuid()
if ([LandingPage.Models.DashboardStarterTemplates]::Create($context,$builtin,$views).Count -ne 12) { throw 'Capabilities from unrelated providers must not be combined' }
$views.RemoveAt(0)
if ([LandingPage.Models.DashboardStarterTemplates]::Create($context,$builtin,$views).Count -ne 12) { throw 'Incomplete providers must keep the portable fallback gallery' }
'PASS: achievement integration discovery, missing/partial/single-instance providers, fresh instances and profile persistence.'
