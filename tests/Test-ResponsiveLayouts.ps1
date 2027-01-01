# Step 26.3: extra layouts of a page for other window sizes: matching, 100 crossings without losing or copying a widget,
# hysteresis, editing/undo in an extra layout, page switches, copies, profiles, old configurations and the Layouts card;
# options of one widget and the background per layout, and selection and scroll position during a change.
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
    # ----- Options of single widgets in a layout, and the background -----
    function Real-Cell($viewId,$name) {
        $node = Cell $name; $node.ViewProperties.ViewId = $viewId; 
        try { $real = $plugin.GetStartPageView($viewId,$node.ViewProperties.InstanceId) } catch { $detail = $_.Exception; while($detail.InnerException) { $detail = $detail.InnerException }; throw "$viewId does not load: $($detail.Message)" }
        [LandingPage.Models.Layout.ViewProperties].GetField('view',$flags).SetValue($node.ViewProperties,$real); $node
    }
    function Pick($name) { $vm.SelectedWidgetId = (Node-Of $vm.RootNodeViewModel.GridNode $name).ViewProperties.InstanceId; $vm.WidgetLook }
    function Effective($toolbar) { Call-Member $toolbar 'EffectiveSettings' @() }
    if(!$plugin.GetType().GetField('shelvesViewModels',$flags).GetValue($plugin)) { Set-Field $plugin 'shelvesViewModels' ([Collections.Generic.Dictionary[guid,LandingPage.ViewModels.ShelvesViewModel]]::new()) }
    # Theme resources the shelf and Most Played templates use that the dashboard fixture does not define.
    $cover = [Windows.Media.DrawingImage]::new([Windows.Media.GeometryDrawing]::new([Windows.Media.Brushes]::Gray,$null,[Windows.Media.RectangleGeometry]::new([Windows.Rect]::new(0,0,2,3))))
    $nullImage = [DashboardTestNullConverter]::new()
    foreach($pair in @(@('DefaultGameCover',$cover),@('ImageStringToImageConverter',$nullImage),@('ImageStringToImageConverterCached',$nullImage),@('ListToStringConverter',$nullImage),@('DateTimeToLastPlayedConverter',$nullImage),@('PlayTimeToStringConverter',$nullImage),@('InvertedObjectEqualityToVisibilityConverter',[DashboardTestNullConverter]::new()),@('NormalBrush',[Windows.Media.Brushes]::DimGray),
        @('GridItemBackgroundBrush',[Windows.Media.Brushes]::Black),@('FontSizeLarge',[double]20),@('PopupBackgroundBrush',[Windows.Media.Brushes]::Black),@('NormalBorderBrush',[Windows.Media.Brushes]::DimGray),
        @('WarningBrush',[Windows.Media.Brushes]::Orange),@('GlyphBrush',[Windows.Media.Brushes]::White))) {
        if(!$app.Resources.Contains($pair[0])) { $app.Resources.Add($pair[0],$pair[1]) }
    }
    foreach($type in @([Windows.Controls.MenuItem],[Windows.Controls.ContextMenu],[Windows.Controls.ListBox],[Windows.Controls.ListBoxItem],[Windows.Controls.GroupBox],[Windows.Controls.Primitives.ToggleButton],[Windows.Controls.TextBlock],[Windows.Controls.CheckBox],[Windows.Controls.RadioButton])) {
        if(!$app.Resources.Contains($type)) { $app.Resources.Add($type,[Windows.Style]::new($type)) }
    }
    $firstShelves = [Collections.ObjectModel.ObservableCollection[LandingPage.Models.ShelveProperties]]::new(); $firstShelves.Add([LandingPage.Models.ShelveProperties]::new())
    Set-Setting $settings 'ShelveInstanceSettings' ([Collections.Generic.Dictionary[guid,LandingPage.Settings.ShelvesSettings]]::new()); Set-Setting $settings 'ShelveProperties' $firstShelves
    $looks = [LandingPage.Models.DashboardPages]::Add($settings,'Looks')
    $looks.Layout = New-Group 'Horizontal' @((Cell 'L'),(Real-Cell 'GameShelves' 'S'),(Real-Cell 'ToolbarWidget' 'T'))
    Call-Member $vm 'RefreshNavigation' @()
    Wait-Task ($vm.SwitchPageAsync($looks)); Pause 50; Go (Area 1600)
    $listBox = [Windows.Controls.ListBox]::new(); $listBox.Height = 90; $listBox.Template = [Windows.Markup.XamlReader]::Parse('<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="ListBox"><ScrollViewer CanContentScroll="False" Height="90"><ItemsPresenter/></ScrollViewer></ControlTemplate>')
    foreach($i in 1..60) { [void]$listBox.Items.Add("Item $i") }
    (Control-Of (Node-Of $vm.RootNodeViewModel.GridNode 'L').ViewProperties).Child = $listBox; Idle
    $scroller = [Windows.Media.VisualTreeHelper]::GetChild($listBox,0)
    $shelves = (Control-Of (Node-Of $vm.RootNodeViewModel.GridNode 'S').ViewProperties).DataContext; $shelf = $shelves.ShelveViewModels[0]
    $toolbar = Control-Of (Node-Of $vm.RootNodeViewModel.GridNode 'T').ViewProperties
    if(!$shelf -or ![object]::ReferenceEquals($shelf.Look,$shelf.ShelveProperties)) { throw 'A shelf without layout options must show its own properties' }
    $shelfJson = Json $shelves.Shelves; $toolbarJson = Json $toolbar.Settings; $backgroundJson = Json (Get-Setting $settings 'BackgroundAppearance')
    if($shelfJson -match 'TextScale') { throw 'The display-only text scale is saved' }
    $style = $shelf.ShelveProperties.DisplayStyle; $coverWidth = $shelf.CoverWidth

    $vm.EnterEditModeCommand.Execute($null); Idle
    if($vm.PlacedWidgets.Count -or $vm.WidgetLook) { throw 'The normal layout offers layout options for widgets' }
    $narrow = Add-Layout 'Single'
    if($vm.PlacedWidgets.Count -ne 3 -or (Json $narrow) -match '"Widgets"') { throw 'A new layout must list three widgets and save no options' }
    $look = Pick 'S'; if(!$vm.WidgetIsShelf -or $vm.WidgetIsToolbar) { throw 'The shelf is not recognised' }
    $look.Style = 'CoverGrid'; $look.Spacing = 3; $look.CoverWidth = 200; $look.TextSize = 150; $look.Details = 'Basic'; Idle
    $shown = $shelf.Look
    if($shown.DisplayStyle -ne 'CoverGrid' -or $shown.GameSpacing -ne 3 -or $shown.CardWidth -ne 200 -or $shelf.CoverWidth -ne 200 -or $shown.TextScale -ne 1.5 -or !$shown.ShowPlaytime -or !$shown.ShowLastPlayed -or $shown.ShowGenres -or $shown.TitleDisplay -ne 'Show') { throw 'The shelf does not show the options of the layout' }
    $look.Details = 'Hide'; if($shelf.Look.ShowPlaytime -or $shelf.Look.TitleDisplay -ne 'Hide') { throw 'Details are not hidden' }
    $look.CoverWidth = 0; $look.Spacing = 2
    foreach($columns in 2,3) {
        $look.Columns = $columns; Idle
        $width = [double]$shelf.GetType().GetField('listWidth',$flags).GetValue($shelf)
        if($width -le 0) { throw 'The shelf does not know the width of its list' }
        $expected = [Math]::Max(80,[Math]::Min(500,[Math]::Floor(($width - [Windows.SystemParameters]::VerticalScrollBarWidth - 6)/$columns - 4)))
        if([Math]::Abs($shelf.Look.CardWidth - $expected) -gt 1) { throw "$columns columns in $width px: cards are $($shelf.Look.CardWidth), expected $expected" }
    }
    # And on screen: that many covers really stand in the first row.
    $games = [Collections.Generic.List[Playnite.SDK.Models.Game]]::new(); foreach($i in 1..9) { $g = [Playnite.SDK.Models.Game]::new(); $g.Name = "Grid $i"; $games.Add($g) }
    [void][LandingPage.ViewModels.ShelveViewModel].GetMethod('ApplyGameSelection',$flags,$null,[Type[]]@([Collections.Generic.IList[Playnite.SDK.Models.Game]]),$null).Invoke($shelf,@(,$games)); Pause 200
    function Find-All($root,$type) { $all = @(); for($i = 0; $i -lt [Windows.Media.VisualTreeHelper]::GetChildrenCount($root); $i++) { $child = [Windows.Media.VisualTreeHelper]::GetChild($root,$i); if($child -is $type) { $all += $child } else { $all += @(Find-All $child $type) } }; $all }
    foreach($columns in 2,3) {
        $look.Columns = $columns; Pause 100
        $list = @(Find-All (Control-Of (Node-Of $vm.RootNodeViewModel.GridNode 'S').ViewProperties) ([Windows.Controls.ListBox]))[0]
        $cards = @(Find-All $list ([Windows.Controls.ListBoxItem])); $tops = @($cards | ForEach-Object { [Math]::Round($_.TranslatePoint([Windows.Point]::new(0,0),$list).Y) })
        $row = @($tops | Where-Object { $_ -eq $tops[0] }).Count
        if($cards.Count -ne 9 -or $row -ne $columns) { throw "$columns columns: $($cards.Count) covers, $row in the first row, list $($list.ActualWidth), card $($shelf.Look.CardWidth)" }
    }
    # Options that are not set keep following the widget.
    $shelf.ShelveProperties.CoverCornerRadius = 21; if($shelf.Look.CoverCornerRadius -ne 21) { throw 'The shelf no longer follows its own settings' }
    $shelf.ShelveProperties.CoverCornerRadius = ($shelfJson | ConvertFrom-Json).ShelveProperties[0].CoverCornerRadius
    $look.Size = 120; Idle; if([Math]::Abs((Model-Of 'S').View.LayoutTransform.ScaleX - 1.2) -gt .001 -or (Model-Of 'L').View.LayoutTransform.Value.M11 -ne 1) { throw 'The size of one widget is wrong' }
    $narrow.ContentScale = 150; Idle; if([Math]::Abs((Model-Of 'S').View.LayoutTransform.ScaleX - 1.8) -gt .001 -or [Math]::Abs((Model-Of 'L').View.LayoutTransform.ScaleX - 1.5) -gt .001) { throw 'Both sizes do not work together' }
    $narrow.ContentScale = 100
    $bar = Pick 'T'; if(!$vm.WidgetIsToolbar) { throw 'The toolbar is not recognised' }
    $bar.Direction = 'Vertical'; $bar.Labels = 'Hide'; $bar.Spacing = 11; $bar.TextSize = 200; Idle
    $effective = Effective $toolbar
    if($effective.Orientation -ne 'Vertical' -or $effective.ShowLabels -or !$effective.ShowIcons -or $effective.Spacing -ne 11 -or $effective.IconSize -ne [Math]::Min(64,2*$toolbar.Settings.IconSize) -or ![object]::ReferenceEquals($effective.Items,$toolbar.Settings.Items)) { throw 'The toolbar does not show the options of the layout' }
    if((Json $shelves.Shelves) -ne $shelfJson -or (Json $toolbar.Settings) -ne $toolbarJson) { throw 'Layout options changed the saved settings of a widget' }
    'PASS: shelf style, columns, cover width, text, details, toolbar and size per layout; the widgets'' own settings are untouched.'

    $narrow.BackgroundFit = 'OriginalSize'; if($narrow.BackgroundFit -ne 'Fill') { throw 'Original size must not be possible per layout' }
    if($vm.BackgroundViewModel.LayoutFraming) { throw 'The background is framed without being asked' }
    $narrow.OwnFraming = $true; $narrow.BackgroundFit = 'Fit'; $narrow.BackgroundX = .2; $narrow.BackgroundZoom = 9
    $frame = $vm.BackgroundViewModel.LayoutFraming
    if(!$frame -or $frame.Fit -ne 'Fit' -or $frame.PositionX -ne .2 -or $frame.Zoom -ne 4) { throw 'The background framing of the layout is not used' }
    $art = [LandingPage.Controls.BackgroundArtwork]::new(); $art.Framing = $frame
    Show-Layout $null
    if($vm.BackgroundViewModel.LayoutFraming -or ![object]::ReferenceEquals($shelf.Look,$shelf.ShelveProperties) -or $shelf.CoverWidth -ne $coverWidth -or (Effective $toolbar) -ne $toolbar.Settings) { throw 'The normal layout kept options of the other one' }
    if((Json (Get-Setting $settings 'BackgroundAppearance')) -ne $backgroundJson) { throw 'The saved background was changed' }
    $vm.ExitEditModeCommand.Execute($null); Idle
    'PASS: background framing per layout, and the normal layout gets everything back.'

    # ----- Selection and scroll position -----
    $listBox.SelectedIndex = 41; $scroller.ScrollToVerticalOffset(300); Idle
    $offset = $scroller.VerticalOffset; if($offset -lt 200) { throw "The test list does not scroll ($offset)" }
    foreach($i in 1..6) {
        Go (Area @(700,1600)[$i % 2]); Idle
        if($listBox.SelectedIndex -ne 41 -or [Math]::Abs($scroller.VerticalOffset - $offset) -gt 1) { throw "Change ${i}: selected $($listBox.SelectedIndex), scrolled to $($scroller.VerticalOffset) instead of $offset" }
    }
    Go (Area 700); Idle
    if($shelf.Look.DisplayStyle -ne 'CoverGrid' -or (Effective $toolbar).Orientation -ne 'Vertical') { throw 'The options did not come back with the layout' }
    'PASS: selection and scroll position survive layout changes, and the options come back.'

    # ----- Saving, copies and the card -----
    Call-Member $vm 'CaptureFinishedPage' @()
    $loaded = [Newtonsoft.Json.JsonConvert]::DeserializeObject((Json $looks),[LandingPage.Models.DashboardPage])
    $shelfId = (Node-Of $looks.Layout 'S').ViewProperties.InstanceId
    if($loaded.Layouts[0].Widgets.Count -ne 2 -or $loaded.Layouts[0].Widgets[$shelfId].Columns -ne 3 -or $loaded.Layouts[0].BackgroundX -ne .2) { throw 'The options do not survive saving' }
    $loaded.Layouts[0].Widgets[[Guid]::NewGuid()] = [LandingPage.Models.WidgetOverride]::new(); $loaded.Layouts[0].Widgets[$shelfId].Columns = 999
    Call-Static $layoutsType 'Clean' @($loaded); if($loaded.Layouts[0].Widgets.Count -ne 2 -or $loaded.Layouts[0].Widgets[$shelfId].Columns -ne 12) { throw 'Impossible options were kept' }
    Wait-Task ($vm.DuplicatePageAsync($looks)); Idle; $looksCopy = $vm.SelectedPage
    $copyIds = @($looksCopy.Layout.Enumerate() | Where-Object ViewProperties | ForEach-Object { $_.ViewProperties.InstanceId })
    if($looksCopy.Layouts[0].Widgets.Count -ne 2 -or @($looksCopy.Layouts[0].Widgets.Keys | Where-Object { $copyIds -contains $_ }).Count -ne 2) { throw 'The options of a copied page point to the wrong widgets' }
    Wait-Task ($vm.SwitchPageAsync($looks)); Idle; $vm.EnterEditModeCommand.Execute($null); Idle
    Show-Layout $narrow; Call-Member $view 'ShowLayouts_Click' @($null,$null); Idle
    [void](Pick 'S'); Idle
    if((Ui 'WidgetLookPicker').Items.Count -ne 3 -or (Ui 'ShelfLookPanel').Visibility -ne 'Visible' -or (Ui 'ToolbarLookPanel').Visibility -eq 'Visible' -or (Ui 'SharedLookPanel').Visibility -ne 'Visible' -or (Ui 'ShelfColumnsSlider').Value -ne 3) { throw 'The card does not show the options of the shelf' }
    (Ui 'ShelfStylePicker').SelectedIndex = 3; (Ui 'WidgetSpacingSlider').Value = 8; Idle
    if($shelf.Look.DisplayStyle -ne 'CompactList' -or $shelf.Look.GameSpacing -ne 8) { throw 'The card does not change the shelf' }
    (Ui 'WidgetLookPicker').SelectedIndex = 0; Idle
    if((Ui 'ShelfLookPanel').Visibility -eq 'Visible' -or (Ui 'SharedLookPanel').Visibility -eq 'Visible' -or (Ui 'WidgetSizeSlider').Value -ne 100) { throw 'The card shows shelf options for a text widget' }
    $second = Add-Layout 'Copy'; if($second.Widgets.Count -ne 2 -or !$second.OwnFraming -or [object]::ReferenceEquals($second.Widgets[$shelfId],$narrow.Widgets[$shelfId])) { throw 'A copied layout lost or shares the options' }
    [void](Pick 'S'); $vm.ResetWidgetLookCommand.Execute($null); Idle
    if($second.Widgets.Count -ne 1 -or ![object]::ReferenceEquals($shelf.Look,$shelf.ShelveProperties) -or $narrow.Widgets.Count -ne 2) { throw 'Reset did not give the shelf its own settings back' }
    if((Json $shelves.Shelves) -ne $shelfJson) { throw 'The card changed the saved shelf' }
    $vm.ExitEditModeCommand.Execute($null); Idle
    'PASS: the options are saved, copied with pages and layouts, edited in the card and reset.'
'@
Invoke-Expression ($prefix+"`n"+$body+"`n"+$cleanup)
