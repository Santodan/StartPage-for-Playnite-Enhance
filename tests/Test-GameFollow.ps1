# Run -STA. Step 25.10 (owner request): the dashboard default for which game game widgets follow (General > Game
# widgets): settings and older configs, Featured/game detail/achievement/extension widgets on Dashboard default, live
# changes, keeping the last hovered game, and "Use the dashboard default on every game widget".
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$ErrorActionPreference = 'Stop'
$build = Join-Path (Split-Path $PSScriptRoot -Parent) 'source/StartPage/bin/Release'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
foreach ($name in @('Newtonsoft.Json','Playnite.SDK','StartPage.SDK','StartPage.SDK.Async','felixkmh.PlayniteCommon','StartPagePlugin')) { [void][Reflection.Assembly]::LoadFrom((Join-Path $build ($name + '.dll'))) }
function Pump($milliseconds = 30) {
    $until = [datetime]::UtcNow.AddMilliseconds($milliseconds)
    do { $frame = [Windows.Threading.DispatcherFrame]::new(); [void][Windows.Threading.Dispatcher]::CurrentDispatcher.BeginInvoke([Windows.Threading.DispatcherPriority]::Background,[Action]{ $frame.Continue = $false }); [Windows.Threading.Dispatcher]::PushFrame($frame); Start-Sleep -Milliseconds 5 } while ([datetime]::UtcNow -lt $until)
}
$json = [Newtonsoft.Json.JsonConvert]; $D = [LandingPage.Settings.GameFollowDefaults]

# Settings.
$follow = [LandingPage.Settings.GameFollowSettings]::new()
if ($follow.Mode -ne 'HoveredOrSelected' -or !$follow.KeepHovered -or $follow.HoverDelayMs -ne 150) { throw 'Game widget defaults are wrong' }
$follow.HoverDelayMs = 99999; if ($follow.HoverDelayMs -ne 3000) { throw 'Hover delay is not clamped' }
$old = [LandingPage.LandingPageSettings].GetProperty('GameFollow').GetValue($json::DeserializeObject('{}',[LandingPage.LandingPageSettings]))
if (!$old -or $old.Mode -ne 'HoveredOrSelected' -or !$old.KeepHovered) { throw 'Older configs do not load as hovered (kept), else selected' }
$savedOff = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Mode":0,"KeepLastHovered":false,"HoverDelayMs":150}',$follow.GetType()); if (!$savedOff.KeepHovered) { throw 'The old default saved as off must not stay off' }
$chosenOff = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"KeepHovered":false}',$follow.GetType()); if ($chosenOff.KeepHovered) { throw 'Turning keep off was not remembered' }
$follow.Mode = 'Selected'; $follow.KeepHovered = $true
$copy = $json::DeserializeObject($json::SerializeObject($follow),[LandingPage.Settings.GameFollowSettings])
if ($copy.Mode -ne 'Selected' -or !$copy.KeepHovered) { throw 'Game widget defaults did not round-trip' }
'PASS: game widget defaults, limits, older configs and round-trip.'

# The default as seen by the widgets.
$script:live = [LandingPage.Settings.GameFollowSettings]::new()
$D::Source = [Func[LandingPage.Settings.GameFollowSettings]]{ $script:live }
$script:raised = 0; $handler = [EventHandler]{ $script:raised++ }; $D::add_Changed($handler)
$featured = [LandingPage.Settings.FeaturedGameSettings]::new(); $featured.Source = 'DashboardDefault'
if ($featured.EffectiveSource -ne 'HoveredOrSelectedGame') { throw 'Dashboard default did not resolve to hovered, else selected' }
$null = $D::Current; $script:live.Mode = 'Hovered'
if ($featured.EffectiveSource -ne 'HoveredGame' -or $script:raised -lt 1) { throw 'Changing the default did not reach the widgets' }
$script:live.KeepHovered = $true; $script:live.HoverDelayMs = 700
if (!$featured.EffectiveKeepLastHoveredGame -or $featured.EffectiveHoverDelay -ne 700) { throw 'Keep last hovered and the delay do not follow the default' }
$featured.Source = 'SelectedGame'; $featured.KeepLastHoveredGame = $false
if ($featured.EffectiveSource -ne 'SelectedGame' -or $featured.EffectiveKeepLastHoveredGame) { throw "A widget's own source must win" }
if ($json::SerializeObject($featured) -match 'EffectiveSource|FollowsDashboard') { throw 'Runtime values were saved' }
# Selection with the default.
$a = [Playnite.SDK.Models.Game]::new('Selected'); $a.Id = [guid]::NewGuid(); $b = [Playnite.SDK.Models.Game]::new('Hovered'); $b.Id = [guid]::NewGuid()
$both = [Collections.Generic.List[Playnite.SDK.Models.Game]]::new(); $both.Add($a); $both.Add($b)
$featured.Source = 'DashboardDefault'; $script:live.Mode = 'Selected'
$pick = [LandingPage.Models.FeaturedGameSelection]::Select($both,$featured,$null,$false,$a.Id,$b.Id)
if ($pick.Name -ne 'Selected') { throw 'Dashboard default "selected" picked the hovered game' }
$script:live.Mode = 'HoveredOrSelected'; if ([LandingPage.Models.FeaturedGameSelection]::Select($both,$featured,$null,$false,$a.Id,$b.Id).Name -ne 'Hovered') { throw 'Hovered, else selected picked the selected game' }
$ach = [LandingPage.Settings.AchievementWidgetSettings]::new(); $ach.GameSource = 'DashboardDefault'; $script:live.Mode = 'Selected'
if ($ach.ResolveGoalGame($a.Id,$b.Id) -ne $a.Id -or $ach.EffectiveGameSource -ne 'SelectedGame') { throw 'Achievement widgets do not follow the default' }
$detail = [LandingPage.Models.GameDetailWidgets]::CreateSettings('GameDetailTitle'); if ($detail.Source -ne 'DashboardDefault') { throw 'New game detail widgets should follow the dashboard default' }
if ([LandingPage.Settings.HowLongToBeatWidgetSettings]::new().Source -ne 'DashboardDefault' -or [LandingPage.Settings.ExtensionElementSettings]::new().Source -ne 'DashboardDefault') { throw 'New extension widgets should follow the dashboard default' }
'PASS: Featured, game detail, achievement and extension widgets follow the dashboard default, live, with their own source still winning.'

# An extension widget switches game when the default changes, and keeps the last hovered game when asked.
$window = [Windows.Window]::new(); $window.Width = 400; $window.Height = 300; $window.Left = -3000; $window.ShowActivated = $false; $window.Show(); Pump 60
try {
    $script:hovered = $b; $script:keptOnly = $false
    $view = [LandingPage.Views.HowLongToBeatWidgetView]::new()
    $view.SelectedGame = [Func[Playnite.SDK.Models.Game]]{ $a }
    $view.HoveredGame = [Func[bool,Playnite.SDK.Models.Game]]{ param($keep) if ($script:keptOnly) { if ($keep) { $b } else { $null } } else { $script:hovered } }
    $view.TimesSource = [Func[Playnite.SDK.Models.Game,LandingPage.Models.HltbTimeKind,LandingPage.Models.HltbTimes]]{ param($g,$k) $null }
    $script:live.Mode = 'Selected'; $script:live.KeepHovered = $false
    $window.Content = $view; Pump 80; $view.UpdateGame($true)
    if ($view.Game.Name -ne 'Selected') { throw "Dashboard default selected: widget shows $($view.Game.Name)" }
    $script:live.Mode = 'HoveredOrSelected'; Pump 60
    if ($view.Game.Name -ne 'Hovered') { throw 'The widget did not follow the changed default' }
    $script:keptOnly = $true; $view.UpdateGame(); if ($view.Game.Name -ne 'Selected') { throw 'Without keep last hovered the selected game should come back' }
    $script:live.KeepHovered = $true; Pump 60; if ($view.Game.Name -ne 'Hovered') { throw 'Keep last hovered did not keep the hovered game' }
    'PASS: an extension widget follows default changes live and keeps the last hovered game when asked.'
} finally { $window.Close() }

# Use the dashboard default on every game widget (all pages; pinned and other sources stay).
$settings = [LandingPage.LandingPageSettings]::new()
$templates = [LandingPage.Models.DashboardStarterTemplates]::Create($settings,[guid]'a6a3dcf6-9bfe-426c-afb0-9f49409ae0c5')
$pages = [Collections.ObjectModel.ObservableCollection[LandingPage.Models.DashboardPage]]::new()
foreach ($t in $templates) { foreach ($p in $t.Profile.Snapshot.Pages) { $pages.Add($p) } }
[LandingPage.LandingPageSettings].GetProperty('DashboardPages').SetValue($settings,$pages)
$nodes = @($pages | ForEach-Object { $_.Layout.Enumerate() } | Where-Object { $_.ViewProperties })
# The extension widgets were on the step 25.10 test dashboard; later test dashboards may not have them, so add them here.
foreach ($id in 'ExtensionElement','HowLongToBeatTimes') {
    if (@($nodes | Where-Object { $_.ViewProperties.ViewId -eq $id }).Count) { continue }
    $extra = [LandingPage.Models.Layout.GridNode]::new(); $extra.ViewProperties = [LandingPage.Models.Layout.ViewProperties]::new(); $extra.ViewProperties.ViewId = $id
    $pages[0].Layout.Children.Add($extra); $nodes += $extra
}
$featuredNodes = @($nodes | Where-Object { $_.ViewProperties.ViewId -eq 'FeaturedGame' })
if (!$featuredNodes.Count) { throw 'Test setup: no Featured game in the starters' }
$pinned = $featuredNodes[0].ViewProperties.FeaturedGameSettings; $pinned.Source = 'Pinned'
$elements = @($nodes | Where-Object { $_.ViewProperties.ViewId -eq 'ExtensionElement' }); $elements[0].ViewProperties.ExtensionElementSettings.Source = 'Hovered'
$hltbNode = @($nodes | Where-Object { $_.ViewProperties.ViewId -eq 'HowLongToBeatTimes' })[0]; $hltbNode.ViewProperties.HowLongToBeatSettings.Source = 'Selected'
# An Image widget showing a game's pictures follows too; one showing a file is left alone.
$imageNode = @($nodes | Where-Object { $_.ViewProperties.ViewId -eq 'TextWidget' })[0]
if (!$imageNode) { throw 'Test setup: no Text widget to turn into an Image widget' }
$gameImage = [LandingPage.Settings.ImageWidgetSettings]::new(); $gameImage.Source = 'GameArtwork'; $gameImage.GameSource = 'Hovered'
$imageNode.ViewProperties.ViewId = 'ImageWidget'; $imageNode.ViewProperties.ImageSettings = $gameImage
$count =[LandingPage.Models.GameFollowApply]::UseDashboardDefaultEverywhere($settings)
if ($count -lt 2) { throw "Too few widgets switched: $count" }
if ($pinned.Source -ne 'Pinned') { throw 'A pinned Featured game was changed' }
if ($elements[0].ViewProperties.ExtensionElementSettings.Source -ne 'DashboardDefault' -or $hltbNode.ViewProperties.HowLongToBeatSettings.Source -ne 'DashboardDefault') { throw 'An extension widget was not switched' }
if ($gameImage.GameSource -ne 'DashboardDefault') { throw 'An Image widget showing game pictures was not switched' }
if ([LandingPage.Settings.ImageWidgetSettings]::new().GameSource -ne 'DashboardDefault') { throw 'New Image widgets should follow the dashboard default' }
$left = @($nodes | Where-Object { $_.ViewProperties.ViewId -like 'GameDetail*' -and $_.ViewProperties.GameDetailSettings.Source -in 'SelectedGame','HoveredGame','HoveredOrSelectedGame' })
if ($left.Count) { throw 'Game detail widgets were left on their own hover source' }
if ([LandingPage.Models.GameFollowApply]::UseDashboardDefaultEverywhere($settings) -ne 0) { throw 'A second run should find nothing to switch' }
"PASS: Use the dashboard default on every game widget switched $count widget(s) on every page, kept pinned sources, and a second run finds nothing."
$D::remove_Changed($handler); $D::Source = $null
