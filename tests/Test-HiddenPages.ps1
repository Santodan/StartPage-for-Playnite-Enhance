# Step 26.2: visited pages stay in the window and are only hidden (Views/StartPageView.Pages.cs, Utils/PageLife.cs).
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$ErrorActionPreference = 'Stop'
$fixture = Get-Content (Join-Path $PSScriptRoot 'Test-DashboardPages.ps1') -Raw -Encoding UTF8
$prefix = $fixture.Substring(0,$fixture.IndexOf('    $window.Show()')).Replace('$PSScriptRoot',"'" + $PSScriptRoot + "'")
$cleanup = $fixture.Substring($fixture.LastIndexOf('} finally {'))
$body = @'
    $any = [Reflection.BindingFlags]'NonPublic,Public,Instance,Static'
    $life = [LandingPage.LandingPageExtension].Assembly.GetType('LandingPage.Utils.PageLife')
    function Idle { $view.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ContextIdle) }
    function Set-Shown($page,[bool]$shown) { [void]$life.GetMethod('SetShown',$any).Invoke($null,@($page,$shown)) }
    function Paused { $life.GetProperty('PausedCount',$any).GetValue($null) }

    # ---- The start and stop signals themselves.
    $script:log = [Collections.Generic.List[string]]::new()
    $page = [Windows.Controls.Grid]::new(); $plain = [Windows.Controls.Border]::new(); $keeps = [Windows.Controls.Border]::new()
    [void]$page.Children.Add($plain); [void]$page.Children.Add($keeps)
    [void]$life.GetMethod('Watch',$any).Invoke($null,@($plain,[Action]{ $script:log.Add('start') },[Action]{ $script:log.Add('stop') },$null))
    [void]$life.GetMethod('Watch',$any).Invoke($null,@($keeps,[Action]{ $script:log.Add('start2') },[Action]{ $script:log.Add('stop2') },[Action]{ $script:log.Add('pause2') }))
    $probe = [Windows.Window]::new(); $probe.Width = 200; $probe.Height = 200; $probe.ShowActivated = $false; $probe.Content = $page; $probe.Show(); Idle
    function Expect($want,$label) { $got = (@($script:log) | Sort-Object) -join ','; $script:log.Clear(); if ($got -ne $want) { throw "$label`: '$got' instead of '$want'" } }
    Expect 'start,start2' 'Loading'
    Set-Shown $page $false; Set-Shown $page $false; Expect 'pause2,stop' 'Hiding the page twice'
    Set-Shown $page $true; Expect 'start,start2' 'Showing the page'
    # A widget that hides itself while it is empty has to keep looking.
    $plain.Visibility = 'Collapsed'; Idle; Expect '' 'A widget hiding itself'
    Set-Shown $page $false; $script:log.Clear(); $probe.Content = $null; Idle; Expect 'stop2' 'Unloading a hidden page'
    $probe.Content = $page; Idle; Expect '' 'Loading a hidden page'
    Set-Shown $page $true; Expect 'start,start2' 'Showing it afterwards'
    $probe.Close(); Idle
    'PASS: widgets stop once while their page is hidden, start again when it is shown, and do not start on a hidden page.'

    # ---- Real pages.
    $window.Width = 1200; $window.Height = 700; $window.Show(); $window.UpdateLayout()
    Set-Setting $settingsModel.Settings 'EnableGlobalBackground' $false
    Set-Setting $settingsModel.Settings 'BackgroundImageUri' ([uri]$imagePath); $background.UpdateBackgroundImagePath($true)
    $view.FindName('SceneBackground').Visibility = 'Visible'; $window.UpdateLayout()
    function New-Page($name) {
        $page = [LandingPage.Models.DashboardPages]::Add($settingsModel.Settings,$name)
        $layout = [LandingPage.Models.Layout.GridNode]::new(); $layout.Orientation = 'Vertical'
        foreach ($i in 1..2) {
            $node = [LandingPage.Models.Layout.GridNode]::new(); $node.Size = [Windows.GridLength]::new(1,'Star')
            $props = [LandingPage.Models.Layout.ViewProperties]::new(); $props.ViewId = 'DigitalClock'; $props.PluginId = $plugin.Id; $props.InstanceId = [guid]::NewGuid()
            $look = $props.Appearance; $look.Enabled = $true; $look.Shadow = $true; $look.Frosted = $true; $look.FrostBlur = 24; $look.CornerRadius = 14; $look.BackgroundOpacity = .5
            [LandingPage.Models.Layout.ViewProperties].GetField('view',$flags).SetValue($props,$plugin.GetStartPageView('DigitalClock',$props.InstanceId))
            $node.ViewProperties = $props; $layout.Children.Add($node)
        }
        $page.Layout = $layout; $page
    }
    function Current { [LandingPage.Views.StartPageView].GetProperty('CurrentPageView',$any).GetValue($view) }
    function Go($page) { Wait-Task ($vm.SwitchPageAsync($page)); Idle; if ($vm.SelectedPage -ne $page) { throw "The switch to $($page.Name) failed" } }
    function Find-Plates($element) {
        if ($element -is [Windows.Controls.Border]) { $plate = [LandingPage.Controls.PanelAppearanceFrame].GetMethod('Plate',$any).Invoke($null,@($element)); if ($plate) { $plate } }
        for ($i = 0; $i -lt [Windows.Media.VisualTreeHelper]::GetChildrenCount($element); $i++) { Find-Plates ([Windows.Media.VisualTreeHelper]::GetChild($element,$i)) }
    }
    $pageA = New-Page 'Keep A'; $pageB = New-Page 'Keep B'; $pagesHost = $view.FindName('PagesHost')
    Go $pageA; $viewA = Current; $platesA = @(Find-Plates $viewA)
    if ($platesA.Count -lt 2) { throw "Page A has $($platesA.Count) panels" }
    Go $pageB; $viewB = Current
    if ([object]::ReferenceEquals($viewA,$viewB) -or $viewA.Visibility -ne 'Collapsed' -or !$viewA.IsLoaded -or $viewB.Visibility -ne 'Visible') { throw 'The old page is not kept hidden behind the new one' }
    $pausedB = Paused; if ($pausedB -lt 2) { throw "Only $pausedB parts of the hidden page stopped" }
    $snapshots = [LandingPage.Controls.GlassFrost]::SnapshotCount; if ($snapshots -lt 1) { throw 'No frost was drawn, so the check below would prove nothing' }
    foreach ($round in 1..6) { Go $pageA; Go $pageB }
    $taken = [LandingPage.Controls.GlassFrost]::SnapshotCount - $snapshots
    if ($taken -ge 6) { throw "Returning draws the frost again: $taken times in 12 switches" }
    if ((Paused) -ne $pausedB) { throw "Stopped parts pile up: $pausedB, then $(Paused)" }
    # A look changed while the page is hidden is applied when it is shown.
    $pageA.Layout.Children[0].ViewProperties.Appearance.CornerRadius = 31
    if ($platesA | Where-Object { $_.CornerRadius.TopLeft -eq 31 }) { throw 'A hidden panel was drawn again' }
    Go $pageA; $platesNow = @(Find-Plates (Current))
    if (![object]::ReferenceEquals($viewA,(Current)) -or ![object]::ReferenceEquals($platesNow[0],$platesA[0])) { throw 'Returning built the page again' }
    if (!($platesNow | Where-Object { $_.CornerRadius.TopLeft -eq 31 })) { throw 'A look changed while hidden was not applied' }
    "PASS: returning shows the same page and panels, frost was drawn $taken times in 12 switches, and changes made meanwhile are applied."

    # The transition picture draws every bitmap cache in the window: a hidden panel must not have one.
    foreach ($plate in $platesA) { if (!$plate.Parent.CacheMode) { throw 'A visible panel is not cached' } }
    foreach ($plate in @(Find-Plates $viewB)) { if ($plate.Parent.CacheMode) { throw 'A panel on a hidden page keeps its bitmap cache' } }
    'PASS: only panels on the visible page have a bitmap cache.'

    # ---- Performance settings: without kept pages, hidden ones are released at once and returning builds them again.
    $policy = [LandingPage.LandingPageExtension].Assembly.GetType('LandingPage.Utils.PerformancePolicy'); $use = $policy.GetMethod('Use',$any)
    $speed = [LandingPage.Settings.PerformanceSettings]::new(); $speed.Customize(); [void]$use.Invoke($null,@($speed))
    try {
        if (!$pagesHost.Children.Contains($viewB)) { throw 'Using the settings released a page that should be kept' }
        $speed.Custom.KeepPages = $false; Idle
        if ($pagesHost.Children.Count -ne 1 -or ![object]::ReferenceEquals($pagesHost.Children[0],$viewA)) { throw 'Turning the option off keeps hidden pages' }
        foreach ($round in 1..2) { foreach ($next in $pageB,$pageA) {
            Go $next; if ($pagesHost.Children.Count -ne 1) { throw 'A page is kept although the option is off' }
            if (@(Find-Plates (Current)).Count -lt 2) { throw 'A page that was built again misses its panels' }
        } }
        if ((Paused) -ne 0) { throw "$(Paused) parts of released pages are remembered" }
        $speed.Custom.KeepPages = $true; Go $pageB; if ($pagesHost.Children.Count -ne 2) { throw 'Turning the option on does not keep pages' }
        $viewB = Current
    } finally { [void]$use.Invoke($null,@($null)) }
    'PASS: without Keep visited pages in memory only the visible page exists, and it can be changed at any time.'

    # ---- Deleted pages leave nothing behind.
    Go $pageB; $count = $pagesHost.Children.Count
    Wait-Task ($vm.RemovePageQuickAsync($pageB)); Idle
    if ($vm.Pages.Contains($pageB)) { throw 'The page was not deleted' }
    if ($pagesHost.Children.Contains($viewB) -or $viewB.DataContext -ne $null) { throw 'The view of a deleted page is kept' }
    $visible = @($pagesHost.Children | Where-Object { $_.Visibility -eq 'Visible' }); if ($visible.Count -ne 1 -or ![object]::ReferenceEquals($visible[0],(Current))) { throw "$($visible.Count) pages are visible" }
    'PASS: the view of a deleted page is released and exactly one page is visible.'
'@
Invoke-Expression ($prefix + "`n" + $body + "`n" + $cleanup)
