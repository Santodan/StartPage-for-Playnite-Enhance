# Step 26.3: extra layouts of a page for other window sizes: matching, 100 crossings without losing or copying a widget,
# hysteresis, editing/undo in an extra layout, page switches, copies, profiles, old configurations and the Layouts card.
# Runs -STA on the Test-DashboardPages fixture with temporary settings only. Monitor and scaling values are simulated.
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$fixture = Get-Content (Join-Path $PSScriptRoot 'Test-DashboardPages.ps1') -Raw
$marker = '    $window.Show()'
$prefix = $fixture.Substring(0,$fixture.IndexOf($marker)+$marker.Length)
$layoutTestRoot = Split-Path $PSScriptRoot -Parent
$prefix = $prefix.Replace('$root = Split-Path $PSScriptRoot -Parent','$root = $layoutTestRoot')
$cleanup = $fixture.Substring($fixture.LastIndexOf('} finally {'))
$body = @'
    $static = [Reflection.BindingFlags]'Static,Public,NonPublic'
    $layoutsType = [LandingPage.Models.PageLayouts]
    function Call-Static($type,$name,[object[]]$arguments) { $type.GetMethod($name,$static).Invoke($null,$arguments) }
    function Call-Member($target,$name,[object[]]$arguments) { $target.GetType().GetMethod($name,$flags).Invoke($target,$arguments) }
    function Idle { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle); $window.UpdateLayout(); $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle) }
    function Pause($milliseconds) { Wait-Task ([Threading.Tasks.Task]::Delay($milliseconds)); Idle }
    function Area($width,$height=800,$maximized=$false,$monitor='\\.\DISPLAY1',$scale=100) {
        $area = [LandingPage.Models.LayoutEnvironment]::new(); $area.Width = $width; $area.Height = $height; $area.Maximized = $maximized; $area.Monitor = $monitor; $area.Scale = $scale; $area
    }
    # Reports a size like the view does and runs the check the 200 ms timer would run.
    function Go($area) { Call-Member $vm 'UpdateLayoutArea' @($area); Wait-Task (Call-Member $vm 'CheckLayoutAsync' @()) }
    function Show-Layout($layout) { Wait-Task (Call-Member $vm 'ShowLayoutAsync' @($layout)); Idle }
    function Add-Layout($kind) { Wait-Task (Call-Member $vm 'AddLayoutAsync' @($kind)); Idle; $vm.ShownLayout }
    function Cell($name,$weight=1) {
        $node = [LandingPage.Models.Layout.GridNode]::new(); $node.Size = [Windows.GridLength]::new($weight,[Windows.GridUnitType]::Star)
        $node.ViewProperties = [LandingPage.Models.Layout.ViewProperties]::new(); $node.ViewProperties.PluginId = $plugin.Id; $node.ViewProperties.ViewId = 'TextWidget'
        $node.ViewProperties.TextSettings.Text = $name; $node.ViewProperties.StartPageViewArgs = $textArgs
        [LandingPage.Models.Layout.ViewProperties].GetField('view',$flags).SetValue($node.ViewProperties,[DashboardTestWidget]::new()); $node
    }
    function New-Group($orientation,$children,$weight=1) {
        $node = [LandingPage.Models.Layout.GridNode]::new(); $node.Orientation = $orientation; $node.Size = [Windows.GridLength]::new($weight,[Windows.GridUnitType]::Star)
        foreach($child in $children) { $node.Children.Add($child) }; $node
    }
    function Control-Of($properties) { [LandingPage.Models.Layout.ViewProperties].GetField('view',$flags).GetValue($properties) }
    function Names($node) { (@($node.Enumerate() | Where-Object ViewProperties | ForEach-Object { $_.ViewProperties.TextSettings.Text }) | Sort-Object) -join ',' }
    function Shown { Names $vm.RootNodeViewModel.GridNode }
    function Node-Of($root,$name) { @($root.Enumerate() | Where-Object { $_.ViewProperties -and $_.ViewProperties.TextSettings.Text -eq $name })[0] }
    function Model-Of($name) { @($vm.RootNodeViewModel.GetType().GetProperty('AllNodes',$flags).GetValue($vm.RootNodeViewModel) | Where-Object { $_.GridNode.ViewProperties -and $_.GridNode.ViewProperties.TextSettings.Text -eq $name })[0] }
    function Ui($name) { $view.FindName($name) } # named controls are internal
    function Json($value) { [Newtonsoft.Json.JsonConvert]::SerializeObject($value) }
    function Ids($arrangement) { @($arrangement.Enumerate() | Where-Object { $_.WidgetId } | ForEach-Object { $_.WidgetId }) }

    $plugin.GetType().GetField('startPageViewModel',$flags).SetValue($plugin,$vm)
    $textArgs = [LandingPage.Models.Layout.StartPageViewArgs]::new(); $textArgs.ViewId = 'TextWidget'; $textArgs.Name = 'Text'; $textArgs.PluginId = $plugin.Id; $textArgs.AllowMultipleInstances = $true
    $plugin.AllAvailableViews['StartPage'].Add($textArgs)

    # ----- Matching -----
    $match = [LandingPage.Models.PageLayout]::new()
    function Fits($area,$margin=0) { Call-Member $match 'Matches' @($area,[double]$margin) }
    if(!(Fits (Area 500))) { throw 'A layout without conditions does not match' }
    $match.MinWidth = 900; $match.MaxWidth = 1400
    if((Fits (Area 899)) -or !(Fits (Area 900)) -or !(Fits (Area 1399)) -or (Fits (Area 1400)) -or !(Fits (Area 1410) 24) -or (Fits (Area 1424) 24) -or !(Fits (Area 876) 24)) { throw 'Width limits are wrong' }
    $match.MinWidth = 0; $match.MaxWidth = 0; $match.Shape = 'Portrait'
    if((Fits (Area 1000 800)) -or !(Fits (Area 800 1000))) { throw 'Portrait is wrong' }
    $match.Shape = 'Any'; $match.MinAspect = 2.1
    if((Fits (Area 1920 1080)) -or !(Fits (Area 3440 1440))) { throw 'The aspect ratio is wrong' }
    $match.MinAspect = 0; $match.Window = 'Maximized'
    if((Fits (Area 1000)) -or !(Fits (Area 1000 800 $true))) { throw 'The window state is wrong' }
    $match.Window = 'Any'; $match.Monitor = '\\.\DISPLAY2'
    if((Fits (Area 1000)) -or !(Fits (Area 1000 800 $false '\\.\DISPLAY2'))) { throw 'The monitor is wrong' }
    $match.Monitor = ''; $match.MinScale = 150; $match.MaxScale = 200
    if((Fits (Area 1000 800 $false $null 125)) -or !(Fits (Area 1000 800 $false $null 150)) -or !(Fits (Area 1000 800 $false $null 200)) -or (Fits (Area 1000 800 $false $null 225))) { throw 'Display scaling is wrong' }
    $match.MinWidth = [double]::NaN; $match.MaxWidth = -5; $match.ContentScale = 5000; $match.PageHeight = [double]::PositiveInfinity
    if($match.MinWidth -ne 0 -or $match.MaxWidth -ne 0 -or $match.ContentScale -ne 200 -or $match.PageHeight -ne 0) { throw 'Impossible values were kept' }
    'PASS: layouts match on width, shape, aspect ratio, window state, monitor and scaling; impossible values are dropped.'

    # ----- Old configurations -----
    $old = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Name":"Old","Layout":{"Children":[]}}',[LandingPage.Models.DashboardPage])
    if($old.Layouts.Count -ne 0 -or (Json $old) -match '"Layouts"|WidgetId') { throw 'A page without extra layouts is saved differently than before' }
    $damaged = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Name":"Bad","Layouts":[null,{"Name":"x"},{"Name":"ok","Arrangement":{"Children":[]}}]}',[LandingPage.Models.DashboardPage])
    Call-Static $layoutsType 'Clean' @($damaged)
    if($damaged.Layouts.Count -ne 1 -or $damaged.Layouts[0].Name -ne 'ok') { throw 'Damaged layouts were not dropped' }
    'PASS: old pages load and save unchanged and damaged layouts are dropped.'

    # ----- A page with four widgets -----
    $settings = $vm.Settings.Settings
    $page = [LandingPage.Models.DashboardPages]::Add($settings,'Responsive')
    $page.Layout = New-Group 'Horizontal' @((Cell 'A' 2),(New-Group 'Vertical' @((Cell 'B'),(Cell 'C')) 1),(Cell 'D' 1))
    $plainPage = [LandingPage.Models.DashboardPages]::Add($settings,'Plain')
    Call-Member $vm 'RefreshNavigation' @()
    Wait-Task ($vm.SwitchPageAsync($page)); Pause 50
    if((Shown) -ne 'A,B,C,D') { throw "The test page shows $(Shown)" }
    $controls = @{}; foreach($name in 'A','B','C','D') { $controls[$name] = Control-Of (Node-Of $vm.RootNodeViewModel.GridNode $name).ViewProperties }
    Go (Area 1600)
    $normalJson = Json $vm.RootNodeViewModel.GridNode
    if($vm.LayoutChoices.Count -ne 1 -or !$vm.ShowsNormalLayout -or $vm.AddLayoutCommand.CanExecute('Single')) { throw 'A page without extra layouts is not plain, or layouts can be added outside Edit Mode' }

    $vm.EnterEditModeCommand.Execute($null); Idle
    $compact = Add-Layout 'Single'
    if($compact.Name -ne 'Compact' -or $compact.MaxWidth -ne 900 -or $compact.PageHeight -ne 1280 -or $vm.RootNodeViewModel.GridNode.Orientation -ne 'Vertical' -or $vm.RootNodeViewModel.GridNode.Children.Count -ne 4) { throw 'One column is not four widgets below each other' }
    $two = Add-Layout 'Two'
    if($vm.RootNodeViewModel.GridNode.Children.Count -ne 2 -or (Shown) -ne 'A,B,C,D') { throw 'Two columns lost a widget' }
    Show-Layout $null
    $vm.ExitEditModeCommand.Execute($null); Idle
    if((Json $vm.RootNodeViewModel.GridNode) -ne $normalJson) { throw 'Adding layouts changed the normal layout' }
    'PASS: one and two columns are made from the page and the normal layout stays as it was.'

    # ----- 100 crossings -----
    $compactJson = Json $compact; $opened = $controls['A'].OpenCount; $closed = $controls['A'].CloseCount
    foreach($step in 1..100) {
        $width = @(800,1200,1600)[$step % 3]; Go (Area $width)
        $expected = @('Compact','Two columns','')[$step % 3]
        if([string]$vm.ShownLayout.Name -ne $expected) { throw "Step ${step}: $width px shows '$($vm.ShownLayout.Name)'" }
        if((Shown) -ne 'A,B,C,D') { throw "Step ${step}: shows $(Shown)" }
        if((Names $page.Layout) -ne 'A,B,C,D' -or ![object]::ReferenceEquals((Get-Setting $settings 'GridLayout'),$page.Layout)) { throw "Step ${step}: the saved page lost a widget" }
    }
    Go (Area 1600); Idle
    foreach($name in $controls.Keys) {
        $live = Control-Of (Node-Of $vm.RootNodeViewModel.GridNode $name).ViewProperties
        if(![object]::ReferenceEquals($live,$controls[$name]) -or !$live.Parent) { throw "Widget $name was rebuilt or is not on screen" }
    }
    if($controls['A'].OpenCount -ne $opened -or $controls['A'].CloseCount -ne $closed) { throw 'Widgets that stay on screen were closed and opened again' }
    if((Json $vm.RootNodeViewModel.GridNode) -ne $normalJson -or (Json $compact) -ne $compactJson) { throw '100 crossings changed a saved layout' }
    'PASS: 100 crossings keep every widget, its control and both saved layouts.'

    # ----- No flipping at the limit, and waiting while resizing -----
    Go (Area 880); if($vm.ShownLayout -ne $compact) { throw 'Compact is not used at 880' }
    foreach($width in 905,899,915,901) { Go (Area $width); if($vm.ShownLayout -ne $compact) { throw "Flipped at $width" } }
    Go (Area 930); if($vm.ShownLayout -ne $two) { throw 'Did not leave Compact at 930' }
    Go (Area 890); if($vm.ShownLayout -ne $compact) { throw 'Compact comes before the looser limit of a later layout' }
    Go (Area 1600)
    foreach($width in 1500,1200,1000,850,700) { Call-Member $vm 'UpdateLayoutArea' @((Area $width)); Idle; if($vm.ShownLayout) { throw 'A layout changed while the window was being resized' } }
    Pause 450; if($vm.ShownLayout -ne $compact) { throw 'The layout did not change after resizing ended' }
    Go (Area 1600)
    'PASS: no flipping at a limit, and a layout changes only after resizing stops.'

    # ----- Edit Mode never switches by itself; undo stays inside one layout -----
    $vm.EnterEditModeCommand.Execute($null); Idle
    Go (Area 700); Pause 300; if($vm.ShownLayout) { throw 'A layout switched during Edit Mode' }
    $vm.SelectedLayoutId = $compact.Id; Pause 50
    if($vm.ShownLayout -ne $compact -or $vm.LayoutHistory.CanUndo -or $vm.LayoutHistory.Root -ne $vm.RootNodeViewModel) { throw 'Selecting a layout did not open it with its own undo' }
    $closed = $controls['B'].CloseCount
    (Model-Of 'B').RemoveViewCommand.Execute($null); Pause 50
    [void]$vm.LayoutHistory.Checkpoint()
    if((Shown) -ne 'A,C,D' -or !$vm.HasUnplacedWidgets -or $vm.UnplacedWidgets.Count -ne 1) { throw 'Removing a widget did not leave it out of this layout' }
    if($controls['B'].CloseCount -ne $closed + 1) { throw 'The widget left out was not told' }
    $opened = $controls['B'].OpenCount
    $vm.UndoLayoutCommand.Execute($null); Pause 50
    if((Shown) -ne 'A,B,C,D' -or $vm.HasUnplacedWidgets) { throw "Undo did not bring the widget back ($(Shown))" }
    if(![object]::ReferenceEquals((Control-Of (Node-Of $vm.RootNodeViewModel.GridNode 'B').ViewProperties),$controls['B']) -or $controls['B'].OpenCount -ne $opened + 1) { throw 'Undo did not reopen the same widget' }
    (Model-Of 'B').RemoveViewCommand.Execute($null); Pause 50; [void]$vm.LayoutHistory.Checkpoint()
    $vm.PlaceWidgetCommand.Execute($vm.UnplacedWidgets[0]); Pause 50
    if((Shown) -ne 'A,B,C,D') { throw 'Place did not put the widget back' }
    (Model-Of 'B').RemoveViewCommand.Execute($null); Pause 50; [void]$vm.LayoutHistory.Checkpoint()
    # A widget added here belongs to the page.
    $vm.RootNodeViewModel.GridNode.Children.Add((Cell 'E')); Idle; [void]$vm.LayoutHistory.Checkpoint()
    Show-Layout $null
    if((Shown) -ne 'A,B,C,D,E') { throw "The normal layout shows $(Shown)" }
    if($compact.Arrangement.Enumerate().Where({ $_.ViewProperties }).Count -or (Ids $compact.Arrangement).Count -ne 4) { throw 'The layout stores widgets instead of four ids' }
    # Deleting in the normal layout deletes it from the page.
    (Model-Of 'D').RemoveViewCommand.Execute($null); Pause 50; [void]$vm.LayoutHistory.Checkpoint()
    Show-Layout $compact
    if((Shown) -ne 'A,C,E') { throw "After deleting D, Compact shows $(Shown)" }
    $vm.ExitEditModeCommand.Execute($null); Pause 400
    Go (Area 1600); if((Shown) -ne 'A,B,C,E') { throw "Normal shows $(Shown) after Edit Mode" }
    Go (Area 700); if((Shown) -ne 'A,C,E') { throw "Compact shows $(Shown) after Edit Mode" }
    'PASS: editing, undo, Place, adding and deleting widgets in an extra layout.'

    # ----- Page height and widget size -----
    if(!$vm.RootNodeViewModel.HasPageHeight -or $vm.RootNodeViewModel.PageHeight -ne 1280) { throw 'The page height of the layout is not used' }; Idle
    if((Ui 'StartPageScrollViewer').ExtentHeight -lt 1200) { throw "The page does not scroll ($((Ui 'StartPageScrollViewer').ExtentHeight))" }
    Go (Area 1600); Idle
    if($vm.RootNodeViewModel.HasPageHeight -or (Ui 'StartPageScrollViewer').ExtentHeight -gt (Ui 'StartPageScrollViewer').ViewportHeight + 1) { throw 'The normal layout kept the page height' }
    'PASS: a layout with its own page height scrolls and the normal layout fits the window again.'

    # ----- Page switches -----
    Wait-Task ($vm.SwitchPageAsync($plainPage)); Idle; Go (Area 700)
    if($vm.ShownLayout) { throw 'A plain page shows an extra layout' }
    Wait-Task ($vm.SwitchPageAsync($page)); Idle
    if($vm.ShownLayout -ne $compact -or (Shown) -ne 'A,C,E') { throw 'The page did not open in the layout for this size' }
    Wait-Task ($vm.SwitchPageAsync($plainPage)); Idle; Go (Area 1600); Wait-Task ($vm.SwitchPageAsync($page)); Idle
    if($vm.ShownLayout -or (Shown) -ne 'A,B,C,E') { throw 'The page did not open in its normal layout' }
    if((Control-Of (Node-Of $vm.RootNodeViewModel.GridNode 'B').ViewProperties) -ne $controls['B'] -or !$controls['B'].Parent) { throw 'B is not on screen after the page switch' }
    'PASS: a page opens directly in the layout for the current size.'

    # ----- Copies, profiles and closing -----
    Go (Area 700)
    Call-Member $vm 'CaptureFinishedPage' @()
    if((Names $page.Layout) -ne 'A,B,C,E') { throw 'Closing Playnite in Compact would lose widgets' }
    $loaded = [Newtonsoft.Json.JsonConvert]::DeserializeObject((Json $page),[LandingPage.Models.DashboardPage])
    if($loaded.Layouts.Count -ne 2 -or (Ids $loaded.Layouts[0].Arrangement).Count -ne 3 -or $loaded.Layouts[0].MaxWidth -ne 900) { throw "Layouts do not survive saving: $($loaded.Layouts.Count) layouts, $((Ids $loaded.Layouts[0].Arrangement).Count) ids, max $($loaded.Layouts[0].MaxWidth)" }
    Wait-Task ($vm.DuplicatePageAsync($page)); Idle
    $copy = $vm.SelectedPage
    if($copy -eq $page -or $copy.Layouts.Count -ne 2) { throw 'The copied page has no layouts' }
    $copyIds = @($copy.Layout.Enumerate() | Where-Object ViewProperties | ForEach-Object { $_.ViewProperties.InstanceId })
    $originalIds = @($page.Layout.Enumerate() | Where-Object ViewProperties | ForEach-Object { $_.ViewProperties.InstanceId })
    if(@($copyIds | Where-Object { $originalIds -contains $_ }).Count) { throw 'The copy shares widgets' }
    if(@(Ids $copy.Layouts[0].Arrangement | Where-Object { $copyIds -contains $_ }).Count -ne 3) { throw 'Layouts of the copy point to the wrong widgets' }
    Go (Area 700); if((Shown) -ne 'A,C,E') { throw "The copy in Compact shows $(Shown)" }
    $profile = [LandingPage.Models.DashboardProfiles]::Import([LandingPage.Models.DashboardProfiles]::Export([LandingPage.Models.DashboardProfiles]::Capture($settings,'Saved')))
    $profilePage = @($profile.Snapshot.Pages | Where-Object { $_.Name -eq $page.Name })[0]
    if($profilePage.Layouts.Count -ne 2) { throw 'A profile lost the layouts' }
    $profileIds = @($profilePage.Layout.Enumerate() | Where-Object ViewProperties | ForEach-Object { $_.ViewProperties.InstanceId })
    if(@(Ids $profilePage.Layouts[0].Arrangement | Where-Object { $profileIds -contains $_ }).Count -ne 3) { throw 'Layouts in a profile point to the wrong widgets' }
    'PASS: saving, copying a page and profiles keep the layouts and their widgets.'

    # ----- The Layouts card, with the real window -----
    Wait-Task ($vm.SwitchPageAsync($page)); Idle
    $vm.EnterEditModeCommand.Execute($null); Idle
    Call-Member $view 'ShowLayouts_Click' @($null,$null); Idle
    if((Ui 'LayoutsCard').Visibility -ne 'Visible' -or (Ui 'LayoutList').Items.Count -ne 3) { throw 'The card does not list the three layouts' }
    (Ui 'LayoutList').SelectedIndex = 1; Pause 50
    if($vm.ShownLayout -ne $compact -or (Ui 'LayoutEditor').Visibility -ne 'Visible' -or (Ui 'LayoutMaxWidthBox').Text -notmatch '900') { throw 'Selecting Compact in the list did not open it' }
    (Ui 'LayoutPreviewToggle').IsChecked = $true; Idle
    if((Ui 'PagesHost').MaxWidth -ne 899) { throw "Preview width is $((Ui 'PagesHost').MaxWidth)" }
    if((Ui 'LayoutStatusText').Text -notmatch 'Now: \d+ x \d+ px') { throw 'The card does not explain the current size' }
    Call-Member $view 'LayoutUseMonitor_Click' @($null,$null); if(!$compact.Monitor) { throw 'The real monitor was not found' }
    Call-Member $view 'LayoutUseMonitor_Click' @($null,$null); if($compact.Monitor) { throw 'Any monitor did not come back' }
    $copyLayout = Add-Layout 'Copy'; if($copyLayout.Enabled -or (Ui 'LayoutList').Items.Count -ne 4) { throw 'A copy must start switched off' }
    $vm.MoveLayoutUpCommand.Execute($null); if($page.Layouts.IndexOf($copyLayout) -ne 1) { throw 'Move up failed' }
    Wait-Task (Call-Member $vm 'ShowLayoutAsync' @($null)); [void]$page.Layouts.Remove($copyLayout)
    $vm.ExitEditModeCommand.Execute($null); Idle
    if((Ui 'LayoutsCard').Visibility -ne 'Collapsed' -or ![double]::IsInfinity((Ui 'PagesHost').MaxWidth)) { throw 'Leaving Edit Mode did not close the card and its preview' }
    $window.Width = 760; Pause 500
    if($vm.ShownLayout -ne $compact) { throw 'Making the real window narrow did not use Compact' }
    $window.Width = 1150; Pause 500
    if($vm.ShownLayout -ne $two) { throw 'Making the real window wider did not use Two columns' }
    'PASS: the Layouts card, its preview and resizing the real window.'
'@
Invoke-Expression ($prefix+"`n"+$body+"`n"+$cleanup)
