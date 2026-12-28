# Step 25.1: Edit Mode undo/redo/discard, panel sizes, limits, responsive hiding, lock, split into, drop zones,
# copy/paste/duplicate, page navigation (hidden pages, wrap-around, shortcuts, auto-rotation, start page) and
# duplicating/creating pages. Runs -STA on the Test-DashboardPages fixture with temporary settings only.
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
    function Call-Static($type,$name,[object[]]$arguments) { $type.GetMethod($name,$static).Invoke($null,$arguments) }
    function Call-Member($target,$name,[object[]]$arguments) { $target.GetType().GetMethod($name,$flags).Invoke($target,$arguments) }
    function Get-Member($target,$name) { $target.GetType().GetProperty($name,$flags).GetValue($target) }
    function Idle { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle); $window.UpdateLayout(); $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle) }
    $gridType = [LandingPage.ViewModels.Layout.GridNodeViewModel]
    $controllerCases = @{
        DPadUp = 'Up'; DPadDown = 'Down'; DPadLeft = 'Left'; DPadRight = 'Right'
        LeftStickUp = 'Up'; LeftStickDown = 'Down'; LeftStickLeft = 'Left'; LeftStickRight = 'Right'
        A = 'Enter'; B = 'Escape'; X = 'Apps'
        LeftShoulder = 'PageUp'; TriggerLeft = 'PageUp'; RightShoulder = 'PageDown'; TriggerRight = 'PageDown'
        Guide = 'None'
    }
    $controllerShortcuts = [LandingPage.Settings.ShortcutSettings]::new()
    foreach ($button in $controllerCases.Keys) {
        $argument = [Enum]::Parse([Playnite.SDK.Events.ControllerInput], $button)
        $key = Call-Member $controllerShortcuts 'ControllerKey' @($argument)
        $expectedKey = [Enum]::Parse([Windows.Input.Key], $controllerCases[$button])
        if ($key -ne $expectedKey) { throw "Controller button $button mapped to $key" }
    }
    $bound = Call-Member $controllerShortcuts 'BindControllerInput' @([Playnite.SDK.Events.ControllerInput]::A,[Windows.Input.Key]::Apps)
    if (!$bound -or $bound.Button -ne 'A' -or $bound.Action -ne 'Apps') { throw 'A captured controller button did not bind to the selected action' }
    if (Call-Member $controllerShortcuts 'BindControllerInput' @([Playnite.SDK.Events.ControllerInput]::Guide,[Windows.Input.Key]::Apps)) {
        throw 'An unsupported controller input was bound'
    }
    ($controllerShortcuts.ControllerBindings | Where-Object Button -eq 'X').Action = [Windows.Input.Key]::None
    $roundTrip = [LandingPage.Models.DashboardProfiles]::Clone($controllerShortcuts)
    if ($roundTrip.ControllerBindings.Count -ne $controllerShortcuts.ControllerBindings.Count -or
        (Call-Member $roundTrip 'ControllerKey' @([Playnite.SDK.Events.ControllerInput]::A)) -ne [Windows.Input.Key]::Apps -or
        (Call-Member $roundTrip 'ControllerKey' @([Playnite.SDK.Events.ControllerInput]::X)) -ne [Windows.Input.Key]::None) {
        throw 'Controller remapping or unassignment did not survive serialization'
    }
    $roundTrip.ResetControllerBindings()
    if ((Call-Member $roundTrip 'ControllerKey' @([Playnite.SDK.Events.ControllerInput]::A)) -ne [Windows.Input.Key]::Enter) {
        throw 'Reset did not restore the default controller mapping'
    }
    'PASS: Desktop controller defaults, remapping, unassignment, persistence and reset.'
    $plugin.GetType().GetField('startPageViewModel',$flags).SetValue($plugin,$vm)
    $textArgs = [LandingPage.Models.Layout.StartPageViewArgs]::new(); $textArgs.ViewId = 'TextWidget'; $textArgs.Name = 'Text'; $textArgs.PluginId = $plugin.Id; $textArgs.AllowMultipleInstances = $true
    $plugin.AllAvailableViews['StartPage'].Add($textArgs)
    function Layout-Cell($name,$weight=1) {
        $node = [LandingPage.Models.Layout.GridNode]::new(); $node.Size = [Windows.GridLength]::new($weight,[Windows.GridUnitType]::Star)
        if($name) {
            $node.ViewProperties = [LandingPage.Models.Layout.ViewProperties]::new(); $node.ViewProperties.PluginId = $plugin.Id; $node.ViewProperties.ViewId = 'TextWidget'
            $node.ViewProperties.TextSettings.Text = $name; $node.ViewProperties.StartPageViewArgs = $textArgs
            $control = [Windows.Controls.TextBlock]::new(); $control.Text = $name
            [LandingPage.Models.Layout.ViewProperties].GetField('view',$flags).SetValue($node.ViewProperties,$control)
        }; $node
    }
    function Layout-Group($orientation,$children,$weight=1) {
        $node = [LandingPage.Models.Layout.GridNode]::new(); $node.Orientation = $orientation; $node.Size = [Windows.GridLength]::new($weight,[Windows.GridUnitType]::Star)
        foreach($child in $children) { $node.Children.Add($child) }; $node
    }
    function Find-Model($model,$node) {
        if($model.GridNode -eq $node) { return $model }
        foreach($child in $model.View.Children) { if($child -is [LandingPage.Views.GridNodeView]) { $found = Find-Model $child.DataContext $node; if($found) { return $found } } }
    }
    function Find-Instance($root,$id) { @($root.Enumerate() | Where-Object { $_.ViewProperties -and $_.ViewProperties.InstanceId -eq $id })[0] }
    function Control-Of($properties) { [LandingPage.Models.Layout.ViewProperties].GetField('view',$flags).GetValue($properties) }

    # ----- Parsing helpers -----
    $parent = Layout-Group 'Horizontal' @((Layout-Cell 'x' 1),(Layout-Cell 'y' 2))
    $probeNode = [LandingPage.Models.Layout.GridNode]::new(); $parent.Children.Add($probeNode)
    $size = Call-Static $gridType 'ParseSize' @('40%',$probeNode,$parent)
    if(!$size.IsStar -or [math]::Abs($size.Value - 2) -gt 0.0001) { throw '40% of three star units did not become a 2* share' }
    $size = Call-Static $gridType 'ParseSize' @('300px',$probeNode,$parent); if(!$size.IsAbsolute -or $size.Value -ne 300) { throw '300px did not become a fixed size' }
    $size = Call-Static $gridType 'ParseSize' @('250',$probeNode,$parent); if(!$size.IsAbsolute -or $size.Value -ne 250) { throw 'A plain number did not become pixels' }
    $size = Call-Static $gridType 'ParseSize' @('auto',$probeNode,$parent); if(!$size.IsAuto) { throw 'auto did not become fit content' }
    $size = Call-Static $gridType 'ParseSize' @('3*',$probeNode,$parent); if(!$size.IsStar -or $size.Value -ne 3) { throw '3* did not become a weight' }
    foreach($bad in @('abc','0%','100%','-5','')) { if((Call-Static $gridType 'ParseSize' @($bad,$probeNode,$parent)) -ne $null) { throw "Invalid size '$bad' was accepted" } }
    $split = Call-Static $gridType 'ParseSplit' @('H3'); if($split.Item1 -ne 'Horizontal' -or $split.Item2.Count -ne 3) { throw 'H3 is not three columns' }
    $split = Call-Static $gridType 'ParseSplit' @('V1:2'); if($split.Item1 -ne 'Vertical' -or $split.Item2[1] -ne 2) { throw 'V1:2 ratios lost' }
    foreach($bad in @('X2','H1','H0:1','')) { if((Call-Static $gridType 'ParseSplit' @($bad)) -ne $null) { throw "Invalid split '$bad' was accepted" } }
    $panelSize = [Windows.Size]::new(100,100)
    if((Call-Static $gridType 'ZoneAt' @([Windows.Point]::new(5,50),$panelSize)) -ne 'Left' -or (Call-Static $gridType 'ZoneAt' @([Windows.Point]::new(50,50),$panelSize)) -ne 'Center' -or
       (Call-Static $gridType 'ZoneAt' @([Windows.Point]::new(50,95),$panelSize)) -ne 'Bottom' -or (Call-Static $gridType 'ZoneAt' @([Windows.Point]::new(96,40),$panelSize)) -ne 'Right') { throw 'Drop zones do not follow the outer quarter rule' }
    'PASS: size, split, limit and drop-zone parsing.'

    # ----- Persistence and old configurations -----
    $defaultNode = [LandingPage.Models.Layout.GridNode]::new()
    $json = [Newtonsoft.Json.JsonConvert]::SerializeObject($defaultNode)
    if($json -match 'PanelGap' -or $defaultNode.EffectivePanelGap -ne 5 -or $defaultNode.Locked) { throw 'Default panel options changed the saved layout or the default gap' }
    $legacy = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Orientation":1,"Children":[{"Padding":3}]}',[LandingPage.Models.Layout.GridNode])
    if($legacy.PanelGap -ne -1 -or $legacy.Children[0].MinSize -ne 0 -or $legacy.Children[0].HideBelowWidth -ne 0 -or $legacy.Children[0].Locked) { throw 'Old layouts do not load with neutral panel options' }
    $optioned = Layout-Cell 'Opt'; $optioned.Locked = $true; $optioned.MinSize = 120; $optioned.MaxSize = 400; $optioned.HideBelowWidth = 1300; $optioned.Name = 'Hero'; $optioned.PanelGap = 12
    $round = [LandingPage.Models.DashboardProfiles]::Clone($optioned)
    if(!$round.Locked -or $round.MinSize -ne 120 -or $round.MaxSize -ne 400 -or $round.HideBelowWidth -ne 1300 -or $round.Name -ne 'Hero' -or $round.PanelGap -ne 12) { throw 'Panel options did not round-trip' }
    $outer = Layout-Group 'Vertical' @($optioned); [LandingPage.Models.Layout.GridNode]::Minimize($outer,$null)
    if(!$outer.Locked -or $outer.MinSize -ne 120 -or $outer.Name -ne 'Hero') { throw 'Collapsing a single-child layout lost panel options' }
    $oldSettings = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{}',[LandingPage.LandingPageSettings])
    if(!(Get-Setting $oldSettings 'EnablePageKeyboardShortcuts') -or !(Get-Setting $oldSettings 'EnableMouseButtonPageNavigation') -or (Get-Setting $oldSettings 'PageNavigationWrapAround') -or (Get-Setting $oldSettings 'AutoRotatePages') -or
       (Get-Setting $oldSettings 'AutoRotateSeconds') -ne 30 -or (Get-Setting $oldSettings 'StartupPageId') -ne $null -or !(Get-Setting $oldSettings 'ShowEditModeTips') -or !(Get-Setting $oldSettings 'ShowEmptyPageHint') -or (Get-Setting $oldSettings 'EditModeSnap') -ne 0 -or (Get-Setting $oldSettings 'EditModeAccentColor') -ne '#FFFFFF') { throw 'New navigation/Edit Mode settings have unexpected defaults' }
    $pageJson = [LandingPage.Models.DashboardPage]::new(); $pageJson.Name = 'Stats'; $pageJson.Icon = [char]0x2605; $pageJson.AccentColor = '#FF8800'; $pageJson.HideFromNavigation = $true
    $pageRound = [LandingPage.Models.DashboardProfiles]::Clone($pageJson)
    if(!$pageRound.HideFromNavigation -or $pageRound.Icon -ne $pageJson.Icon -or $pageRound.AccentColor -ne '#FF8800' -or $pageRound.DisplayName -ne ($pageJson.Icon + '  Stats')) { throw 'Page icon, color or hidden flag did not round-trip' }
    if([Newtonsoft.Json.JsonConvert]::SerializeObject($pageJson) -match 'DisplayName') { throw 'DisplayName is runtime-only but was saved' }
    $oldPage = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Name":"Old"}',[LandingPage.Models.DashboardPage])
    if($oldPage.HideFromNavigation -or $oldPage.Icon -or $oldPage.DisplayName -ne 'Old') { throw 'Old pages load hidden or with an icon' }
    $profileSettings = [LandingPage.LandingPageSettings]::new(); [void][LandingPage.Models.DashboardPages]::Ensure($profileSettings); Set-Setting $profileSettings 'PageNavigationWrapAround' ($true); Set-Setting $profileSettings 'AutoRotateSeconds' (45)
    $captured = [LandingPage.Models.DashboardProfiles]::Capture($profileSettings,'Nav')
    if(!$captured.Snapshot.SharedSettings.ContainsKey('PageNavigationWrapAround') -or !$captured.Snapshot.SharedSettings.ContainsKey('AutoRotateSeconds')) { throw 'Profiles do not carry navigation preferences' }
    'PASS: panel and page options persist, old configurations load with neutral defaults, profiles carry navigation preferences.'

    # ----- Live layout editing with undo/redo/discard -----
    $a = Layout-Cell 'A'; $b = Layout-Cell 'B'; $c = Layout-Cell 'C'
    $ctlA = Control-Of $a.ViewProperties; $ctlB = Control-Of $b.ViewProperties; $ctlC = Control-Of $c.ViewProperties
    $idA = $a.ViewProperties.InstanceId; $idB = $b.ViewProperties.InstanceId; $idC = $c.ViewProperties.InstanceId
    $rootNode = Layout-Group 'Horizontal' @($a,$b,$c)
    $root = $gridType::new($rootNode); $root.EditModeEnabled = $true; Wait-Task ($root.InititalizeGrid())
    $layoutHost = [LandingPage.Views.GridNodeView]::new(); $layoutHost.DataContext = $root; $layoutHost.Width = 900; $layoutHost.Height = 500
    [void]$view.Content.Children.Add($layoutHost); Idle
    $history = [LandingPage.ViewModels.Layout.LayoutHistory]::new(); $history.Begin($root)
    if($history.CanUndo -or $history.HasChanges -or $history.Checkpoint()) { throw 'A fresh history already has changes' }
    $modelA = Find-Model $root $a
    if(!$modelA.SplitIntoCommand.CanExecute('H3')) { throw 'Split into is unavailable on a widget panel' }
    $modelA.SplitIntoCommand.Execute('H3'); Idle
    if($a.Children.Count -ne 3 -or $a.Orientation -ne 'Horizontal' -or $a.Children[0].ViewProperties.InstanceId -ne $idA -or !$ctlA.Parent -or $a.ViewProperties) { throw 'Split into 3 columns did not keep the widget in the first panel' }
    if(!$history.Checkpoint() -or !$history.CanUndo -or !$history.HasChanges) { throw 'The split was not recorded as an undo step' }
    if(!$history.Undo()) { throw 'Undo failed' }; Idle
    $restoredA = Find-Instance $rootNode $idA
    if($rootNode.Children.Count -ne 3 -or !$restoredA.IsLeaf -or $rootNode.Children[0] -ne $restoredA -or ![object]::ReferenceEquals((Control-Of $restoredA.ViewProperties),$ctlA) -or !$ctlA.Parent) { throw 'Undo did not restore the panel with its live widget' }
    if(!$history.CanRedo -or $history.HasChanges) { throw 'Undo did not return to the starting layout' }
    if(!$history.Redo()) { throw 'Redo failed' }; Idle
    if((Find-Instance $rootNode $idA) -eq $null -or $rootNode.Children[0].Children.Count -ne 3) { throw 'Redo did not split again' }
    [void]$history.Undo(); Idle
    'PASS: split into columns, undo restores the panel and reuses the live widget, redo reapplies.'

    $modelB = Find-Model $root (Find-Instance $rootNode $idB)
    $modelB.RemoveViewCommand.Execute($null); Idle
    if((Find-Instance $rootNode $idB) -ne $null) { throw 'Remove widget did not remove it' }
    [void]$history.Checkpoint(); [void]$history.Undo(); Idle
    $back = Find-Instance $rootNode $idB
    if($back -eq $null -or $back.ViewProperties.TextSettings.Text -ne 'B' -or !(Find-Model $root $back).HasView) { throw 'Undo did not bring back a removed widget with its settings' }
    'PASS: undo brings back a removed widget, recreated with its settings.'

    # Lock
    $nodeC = Find-Instance $rootNode $idC; $modelC = Find-Model $root $nodeC
    $modelC.ToggleLockCommand.Execute($null); Idle
    if(!$nodeC.Locked -or $modelC.RemovePanelCommand.CanExecute($null) -or $modelC.SplitIntoCommand.CanExecute('H2') -or $modelC.RemoveViewCommand.CanExecute($null) -or $modelC.FixedSizeCommand.CanExecute($null) -or $modelC.CanResize) { throw 'A locked panel can still be removed, split or resized' }
    $splitters = @($root.View.Children | Where-Object { $_ -is [Windows.Controls.GridSplitter] })
    if($splitters[1].IsEnabled -or !$splitters[0].IsEnabled) { throw 'Only the dividers next to the locked panel should be disabled' }
    $modelC.ToggleLockCommand.Execute($null); Idle
    if($nodeC.Locked -or !$splitters[1].IsEnabled) { throw 'Unlock did not restore editing' }
    'PASS: locking a panel blocks remove/split/resize and its dividers.'

    # Sizes
    $modelC.FixedSizeCommand.Execute($null); Idle
    if(!$nodeC.Size.IsAbsolute -or $nodeC.Size.Value -lt 100) { throw 'Fixed at current size did not use the panel width' }
    $modelC.ProportionalSizeCommand.Execute($null); Idle
    if(!$nodeC.Size.IsStar) { throw 'Proportional size did not return to a share' }
    $modelC.FitContentSizeCommand.Execute($null); Idle
    if(!$nodeC.Size.IsAuto) { throw 'Fit content did not size to the widget' }
    $modelC.DistributeEvenlyCommand.Execute($null); Idle
    if(@($rootNode.Children | Where-Object { !$_.Size.IsStar -or $_.Size.Value -ne 1 }).Count) { throw 'Make equal did not give every panel the same share' }
    if($modelC.SizeDescription -notmatch '33% share') { throw "Size description is wrong: $($modelC.SizeDescription)" }
    'PASS: fixed, proportional, fit-content and equal panel sizes with a readable size description.'

    # Limits, responsive hiding, panel gap
    $nodeB = Find-Instance $rootNode $idB
    $nodeB.MinSize = 150; $nodeB.MaxSize = 200; Idle
    $columnB = $root.View.ColumnDefinitions[2]
    if($columnB.MinWidth -ne 150 -or $columnB.MaxWidth -ne 200 -or [math]::Round((Find-Model $root $nodeB).View.ActualWidth) -gt 200) { throw 'Size limits were not applied to the column' }
    $nodeC.HideBelowWidth = 5000; Idle
    $elementC = @($root.View.Children | Where-Object { $_.DataContext -eq $modelC })[0]
    if(!$modelC.IsHiddenBySize -or $elementC.Visibility -ne 'Visible') { throw 'A responsive-hidden panel must stay visible, marked, in Edit Mode' }
    $root.EditModeEnabled = $false; Idle
    if($elementC.Visibility -ne 'Collapsed' -or $root.View.ColumnDefinitions[4].MaxWidth -ne 0 -or $root.View.ColumnDefinitions[3].Width.Value -ne 0) { throw 'The responsive panel and its divider were not hidden outside Edit Mode' }
    $nodeC.HideBelowWidth = 0; Idle
    if($elementC.Visibility -ne 'Visible' -or $root.View.ColumnDefinitions[3].Width.Value -ne 5) { throw 'Clearing the rule did not show the panel again' }
    $rootNode.PanelGap = 0; Idle
    if($root.View.ColumnDefinitions[1].Width.Value -ne 0) { throw 'A 0 px panel gap was not applied' }
    $root.EditModeEnabled = $true; Idle
    if($root.View.ColumnDefinitions[1].Width.Value -ne 5) { throw 'Dividers must stay 5 px wide in Edit Mode' }
    $rootNode.PanelGap = 14; Idle
    if($root.View.ColumnDefinitions[1].Width.Value -ne 14) { throw 'A custom panel gap was not applied' }
    $rootNode.PanelGap = -1; $nodeB.MinSize = 0; $nodeB.MaxSize = 0; Idle
    Set-Setting $vm.Settings.Settings 'EditModeSnap' ([double]20); Call-Member $root 'ApplyAllConstraints' @()
    if($splitters[0].DragIncrement -ne 20) { throw 'Divider snapping was not applied' }
    Set-Setting $vm.Settings.Settings 'EditModeSnap' ([double]0); Call-Member $root 'ApplyAllConstraints' @()
    'PASS: size limits, responsive hiding (marked in Edit Mode), panel gap and divider snapping.'

    # Drop zones: edge insert (move), centre copy, rules
    $modelA = Find-Model $root (Find-Instance $rootNode $idA); $modelB = Find-Model $root (Find-Instance $rootNode $idB); $modelC = Find-Model $root (Find-Instance $rootNode $idC)
    if((Call-Member $modelA 'CanDrop' @($modelA,$false,'Center')) -or (Call-Member $modelA 'CanDrop' @($modelB,$true,'Center'))) { throw 'Dropping on itself or copying onto an occupied panel was allowed' }
    if(!(Call-Member $modelB 'Drop' @($modelC,$false,'Bottom'))) { throw 'Edge drop was refused' }; Idle
    $nodeB = Find-Instance $rootNode $idB; $nodeC = Find-Instance $rootNode $idC
    $bParent = @($rootNode.Enumerate() | Where-Object { $_.Children.Contains($nodeB) })[0]
    if($rootNode.Children.Count -ne 2 -or $bParent.Orientation -ne 'Vertical' -or $bParent.Children.IndexOf($nodeC) -ne 1 -or !$ctlC.Parent) { throw 'Edge drop did not move the widget below the target and remove its empty panel' }
    [void]$history.Checkpoint()
    $emptyHost = @($rootNode.Enumerate() | Where-Object { $_.IsLeaf -and !$_.ViewProperties })
    $modelA = Find-Model $root (Find-Instance $rootNode $idA)
    $modelA.SplitIntoCommand.Execute('V2'); Idle
    $empty = (Find-Instance $rootNode $idA); $emptyNode = @($rootNode.Enumerate() | Where-Object { $_.IsLeaf -and !$_.ViewProperties })[0]
    $emptyModel = Find-Model $root $emptyNode; $modelA = Find-Model $root (Find-Instance $rootNode $idA)
    if(!(Call-Member $emptyModel 'Drop' @($modelA,$true,'Center'))) { throw 'Copying into an empty panel was refused' }; Idle
    $copies = @($rootNode.Enumerate() | Where-Object { $_.ViewProperties -and $_.ViewProperties.TextSettings.Text -eq 'A' })
    if($copies.Count -ne 2 -or $copies[0].ViewProperties.InstanceId -eq $copies[1].ViewProperties.InstanceId) { throw 'Ctrl-drop did not create an independent copy' }
    'PASS: drop on an edge moves the widget beside the target, drop in the middle of an empty panel with Ctrl copies it.'

    # Copy/paste, duplicate, appearance, swap
    $modelA = Find-Model $root (Find-Instance $rootNode $idA)
    $modelA.GridNode.ViewProperties.Appearance.Enabled = $true; $modelA.GridNode.ViewProperties.Appearance.Background = '#FF112233'
    $modelA.CopyAppearanceCommand.Execute($null)
    $modelB = Find-Model $root (Find-Instance $rootNode $idB)
    $modelB.PasteAppearanceCommand.Execute($null)
    if(!$modelB.GridNode.ViewProperties.Appearance.Enabled -or $modelB.GridNode.ViewProperties.Appearance.Background -ne '#FF112233') { throw 'Paste appearance did not copy the panel appearance' }
    $before = @($rootNode.Enumerate() | Where-Object ViewProperties).Count
    $modelB.DuplicateWidgetCommand.Execute('right'); Idle
    $bCopies = @($rootNode.Enumerate() | Where-Object { $_.ViewProperties -and $_.ViewProperties.TextSettings.Text -eq 'B' })
    if($bCopies.Count -ne 2 -or @($rootNode.Enumerate() | Where-Object ViewProperties).Count -ne $before + 1) { throw 'Duplicate did not add an independent copy' }
    $modelB = Find-Model $root (Find-Instance $rootNode $idB)
    $modelB.CopyWidgetCommand.Execute($null)
    $modelB.SplitIntoCommand.Execute('H2'); Idle
    $pasteTarget = Find-Model $root (@($rootNode.Enumerate() | Where-Object { $_.IsLeaf -and !$_.ViewProperties })[0])
    if(!$pasteTarget.PasteWidgetCommand.CanExecute($null)) { throw 'Paste is unavailable on an empty panel' }
    $pasteTarget.PasteWidgetCommand.Execute($null); Idle
    $bCopies = @($rootNode.Enumerate() | Where-Object { $_.ViewProperties -and $_.ViewProperties.TextSettings.Text -eq 'B' })
    if($bCopies.Count -ne 3 -or @($bCopies | ForEach-Object { $_.ViewProperties.InstanceId } | Select-Object -Unique).Count -ne 3) { throw 'Paste did not add a third independent B' }
    $leftModel = Find-Model $root (Find-Instance $rootNode $idB)
    $nextModel = @($leftModel.Parent.GetType().GetProperty('ChildModels',$flags).GetValue($leftModel.Parent))[1]
    $nextText = $nextModel.GridNode.ViewProperties.TextSettings.Text
    $leftModel.SwapWithNextCommand.Execute($null); Idle
    if($leftModel.GridNode.ViewProperties.TextSettings.Text -ne $nextText -or $nextModel.GridNode.ViewProperties.InstanceId -ne $idB) { throw 'Swap with next panel did not exchange the widgets' }
    'PASS: copy/paste appearance, duplicate, copy/paste widget and swap with the next panel.'

    [void]$history.Checkpoint()
    if(!$history.HasChanges -or !$history.Discard()) { throw 'Discard had nothing to restore' }; Idle
    $texts = @($rootNode.Children | ForEach-Object { $_.ViewProperties.TextSettings.Text }) -join ','
    if($texts -ne 'A,B,C' -or $history.HasChanges -or !$history.CanUndo) { throw "Discard did not restore the starting layout (got $texts)" }
    foreach($id in @($idA,$idB,$idC)) { $control = Control-Of (Find-Instance $rootNode $id).ViewProperties; if(!$control -or !$control.Parent) { throw 'Discard dropped a live widget' } }
    if((Find-Instance $rootNode $idA).ViewProperties.Appearance.Enabled) { throw 'Discard did not restore the widget appearance' }
    if(!$ctlC.Parent) { throw 'Discard replaced an unchanged widget control' }
    [void]$history.Undo(); Idle
    if(!$history.HasChanges) { throw 'Undo after discard did not bring the edits back' }
    $history.End(); [void]$view.Content.Children.Remove($layoutHost)
    'PASS: discard restores the starting layout and can itself be undone.'

    # ----- Dashboard edit session -----
    $vm.EnterEditModeCommand.Execute($null)
    if(!$vm.IsEditMode -or $vm.LayoutHistory.Root -ne $vm.RootNodeViewModel -or !$vm.ShowEditTips) { throw 'Entering Edit Mode did not start an undo session with tips' }
    $vm.HideEditTipsCommand.Execute($null); if($vm.ShowEditTips) { throw 'Hide did not hide the tips' }
    $vm.RootNodeViewModel.GridNode.Padding = 17; [void]$vm.LayoutHistory.Checkpoint()
    if(!$vm.UndoLayoutCommand.CanExecute($null)) { throw 'Undo is unavailable after a change' }
    $vm.UndoLayoutCommand.Execute($null); Idle
    if($vm.RootNodeViewModel.GridNode.Padding -eq 17) { throw 'Dashboard undo did not revert the change' }
    if(!(Call-Member $view 'HandleShortcut' @([Windows.Input.Key]::Y,[Windows.Input.ModifierKeys]::Control,$null))) { throw 'Ctrl+Y was not handled in Edit Mode' }; Idle
    if($vm.RootNodeViewModel.GridNode.Padding -ne 17) { throw 'Ctrl+Y did not redo' }
    $vm.ClearPageCommand.Execute($null); Idle
    if(@($vm.RootNodeViewModel.GridNode.Enumerate() | Where-Object ViewProperties).Count -ne 0) { throw 'Clear page left widgets' }
    $vm.UndoLayoutCommand.Execute($null); Idle
    $vm.ExitEditModeCommand.Execute($null); Idle
    if($vm.IsEditMode -or $vm.LayoutHistory.Root -ne $null) { throw 'Leaving Edit Mode did not end the undo session' }
    if(!(Call-Member $view 'HandleShortcut' @([Windows.Input.Key]::E,[Windows.Input.ModifierKeys]::Control,$null)) -or !$vm.IsEditMode) { throw 'Ctrl+E did not enter Edit Mode' }
    $vm.ExitEditModeCommand.Execute($null); Idle
    if((Call-Member $view 'HandleShortcut' @([Windows.Input.Key]::E,[Windows.Input.ModifierKeys]::Control,[Windows.Controls.TextBox]::new()))) { throw 'Shortcuts fired while typing in a text box' }
    'PASS: Edit Mode session undo/redo, Ctrl+Y, clear page, Ctrl+E and no shortcuts while typing.'

    # ----- Navigation: hidden pages, wrap-around, shortcuts, rotation -----
    $settings = $vm.Settings.Settings
    while($vm.Pages.Count -lt 4) { [void][LandingPage.Models.DashboardPages]::Add($settings,'Nav') }
    Call-Member $vm 'RefreshNavigation' @()
    Wait-Task ($vm.SwitchPageAsync($vm.Pages[0]))
    $p = @($vm.Pages)
    $p[1].HideFromNavigation = $true
    $nav = @($vm.NavigationPages)
    if($nav -contains $p[1] -or $nav.Count -ne $p.Count - 1) { throw 'A hidden page is still offered for navigation' }
    if((Call-Member $vm 'NeighborPage' @(1,$false)) -ne $p[2]) { throw 'Next did not skip the hidden page' }
    Set-Setting $settings 'PageNavigationWrapAround' ($false)
    if($vm.PreviousPageCommand.CanExecute($null)) { throw 'Previous is available on the first page without wrap-around' }
    Set-Setting $settings 'PageNavigationWrapAround' ($true)
    if(!$vm.PreviousPageCommand.CanExecute($null) -or (Call-Member $vm 'NeighborPage' @(-1,$true)) -ne $p[$p.Count-1]) { throw 'Wrap-around does not lead from the first page to the last' }
    if(!(Call-Member $view 'HandleShortcut' @([Windows.Input.Key]::PageDown,[Windows.Input.ModifierKeys]::Control,$null))) { throw 'Ctrl+PageDown was not handled' }
    Wait-Task ([Threading.Tasks.Task]::Delay(50)); for($i=0; $i -lt 50 -and $vm.IsSwitchingPage; $i++) { Idle }
    if($vm.SelectedPage -ne $p[2]) { throw 'Ctrl+PageDown did not open the next visible page' }
    [void](Call-Member $view 'HandleShortcut' @([Windows.Input.Key]::D1,[Windows.Input.ModifierKeys]::Control,$null)); for($i=0; $i -lt 50 -and $vm.IsSwitchingPage; $i++) { Idle }; Idle
    if($vm.SelectedPage -ne $p[0]) { throw 'Ctrl+1 did not open the first page' }
    Set-Setting $settings 'AutoRotateSeconds' (3); Set-Setting $settings 'AutoRotatePages' ($true); $vm.IsPointerOverDashboard = $false
    for($i=0; $i -lt 3; $i++) { Wait-Task (Call-Member $vm 'RotationTickAsync' @()) }
    for($i=0; $i -lt 50 -and $vm.IsSwitchingPage; $i++) { Idle }
    if($vm.SelectedPage -ne $p[2]) { throw 'Auto-rotation did not move to the next visible page' }
    $vm.IsPointerOverDashboard = $true; Set-Setting $settings 'AutoRotatePauseOnHover' ($true)
    for($i=0; $i -lt 4; $i++) { Wait-Task (Call-Member $vm 'RotationTickAsync' @()) }
    if($vm.SelectedPage -ne $p[2]) { throw 'Auto-rotation ignored the mouse over the dashboard' }
    Set-Setting $settings 'AutoRotatePages' ($false); $vm.IsPointerOverDashboard = $false; Set-Setting $settings 'PageNavigationWrapAround' ($false); $p[1].HideFromNavigation = $false
    'PASS: hidden pages are skipped, wrap-around, Ctrl+PageDown, Ctrl+1 and auto-rotation with hover pause.'

    # ----- Toolbar items -----
    $catalog = [LandingPage.Controls.NativeToolbarCatalog]::Discover($null,$null)
    foreach($id in @('page.dots','page.edit','page.duplicate','page.first','page.last')) { if(!($catalog | Where-Object Id -eq $id)) { throw "Toolbar item $id is missing" } }
    'PASS: page dots, Edit Mode, duplicate, first and last page toolbar items are offered.'

    # ----- Duplicating and creating pages, reordering, start page -----
    $source = $vm.SelectedPage
    $sourceWidget = Layout-Cell 'Dup'; $vm.RootNodeViewModel.GridNode.Children.Add($sourceWidget); Idle
    $count = $vm.Pages.Count
    Wait-Task ($vm.DuplicatePageAsync($source)); Idle
    $dup = $vm.Pages[$vm.Pages.IndexOf($source) + 1]
    $dupWidget = @($dup.Layout.Enumerate() | Where-Object { $_.ViewProperties -and $_.ViewProperties.TextSettings.Text -eq 'Dup' })[0]
    if($vm.Pages.Count -ne $count + 1 -or $vm.SelectedPage -ne $dup -or $dup.Id -eq $source.Id -or $dup.Name -notmatch '\(copy\)' -or !$dupWidget -or $dupWidget.ViewProperties.InstanceId -eq $sourceWidget.ViewProperties.InstanceId) { throw 'Duplicate page did not create an independent copy after the source' }
    $vm.BeginPageEditing()
    $options = @($vm.PageStartOptions)
    if($options.Count -lt 2 -or $options[1].Name -ne 'Copy of the current page') { throw 'Start-from options are missing' }
    $vm.SelectedPageStart = $options[1]; $vm.NewPageName = 'Clone'
    $created = Call-Member $vm 'CreatePageFromStart' @('Clone')
    if($created.Name -ne 'Clone' -or !$vm.Pages.Contains($created) -or @($created.Layout.Enumerate() | Where-Object ViewProperties).Count -ne @($dup.Layout.Enumerate() | Where-Object ViewProperties).Count) { throw 'Create page from a copy of the current page failed' }
    $profile = [LandingPage.Models.DashboardProfiles]::Capture($settings,'Saved')
    $profile = [LandingPage.Models.DashboardProfiles]::Import([LandingPage.Models.DashboardProfiles]::Export($profile))
    (Get-Setting $settings 'DashboardProfiles').Add($profile); Call-Member $vm 'RefreshPageStartOptions' @()
    $fromProfile = @($vm.PageStartOptions | Where-Object { $_.Name -like 'Saved profile*' })[0]
    if(!$fromProfile) { throw 'Saved profile pages are not offered as a start' }
    $vm.SelectedPageStart = $fromProfile
    $profilePage = Call-Member $vm 'CreatePageFromStart' @('From profile')
    $existingIds = @((Get-Setting $settings 'DashboardPages') | Where-Object { $_ -ne $profilePage } | ForEach-Object { $_.Layout.Enumerate() } | Where-Object ViewProperties | ForEach-Object { $_.ViewProperties.InstanceId })
    if(@($profilePage.Layout.Enumerate() | Where-Object { $_.ViewProperties -and $existingIds -contains $_.ViewProperties.InstanceId }).Count) { throw 'A page from a profile shares widget instances with existing pages' }
    Wait-Task ($vm.EndPageEditingAsync($false)); Idle
    if($vm.Pages.Contains($created) -or $vm.Pages.Contains($profilePage)) { throw 'Cancelling the page manager kept the created pages' }
    $last = $vm.Pages[$vm.Pages.Count-1]
    $vm.MovePageTo($last,0)
    if($vm.Pages[0] -ne $last) { throw 'Dragging a page to the top of the order did not move it' }
    'PASS: duplicate page, create from a copy or a profile page (independent widgets), cancel removes them, drag reorder.'

    $startSettings = [LandingPage.LandingPageSettings]::new(); $startFirst = [LandingPage.Models.DashboardPages]::Ensure($startSettings)
    $startSecond = [LandingPage.Models.DashboardPages]::Add($startSettings,'Start here'); $startSecond.UseGlobalBackground = $false; $startSecond.Background.Blur = 42
    Set-Setting $startSettings 'StartupPageId' ($startSecond.Id)
    [LandingPage.ViewModels.StartPageViewModel].GetField('startupPageApplied',$static).SetValue($null,$false)
    [LandingPage.ViewModels.StartPageViewModel].GetMethod('ApplyStartupPage',$static,$null,[type[]]@([LandingPage.LandingPageSettings]),$null).Invoke($null,@($startSettings))
    if((Get-Setting $startSettings 'ActiveDashboardPageId') -ne $startSecond.Id -or ![object]::ReferenceEquals((Get-Setting $startSettings 'GridLayout'),$startSecond.Layout) -or (Get-Setting $startSettings 'BlurAmount') -ne 42) { throw 'The start page was not opened with its own layout and background' }
    if($startFirst.Layout -eq $startSecond.Layout) { throw 'Opening the start page overwrote the last page layout' }
    Set-Setting $startSettings 'ActiveDashboardPageId' ($startFirst.Id)
    [LandingPage.ViewModels.StartPageViewModel].GetMethod('ApplyStartupPage',$static,$null,[type[]]@([LandingPage.LandingPageSettings]),$null).Invoke($null,@($startSettings))
    if((Get-Setting $startSettings 'ActiveDashboardPageId') -ne $startFirst.Id) { throw 'The start page must apply only once per session' }
    'PASS: the start page opens once per session with its own layout and background.'

    # ----- Time-of-day start pages -----
    $settings = $vm.Settings.Settings  # the page manager's Cancel replaced the settings object
    $rule = [LandingPage.Settings.StartupPageRule]::new(); $rule.From = '22:00'; $rule.To = '02:00'; $rule.PageId = $startSecond.Id; $rule.Days = 'Friday'
    $friday = [datetime]'2026-12-04T23:30:00'; $saturdayEarly = [datetime]'2026-12-05T01:00:00'; $saturdayLate = [datetime]'2026-12-05T23:30:00'
    if(!$rule.Matches($friday) -or !$rule.Matches($saturdayEarly) -or $rule.Matches($saturdayLate) -or $rule.Matches([datetime]'2026-12-04T12:00:00')) { throw 'An overnight Friday rule does not match the right times' }
    $rule.Days = 'Weekdays'; $rule.From = '9'; $rule.To = '17:30'
    if(!$rule.Matches([datetime]'2026-12-02T09:00:00') -or $rule.Matches([datetime]'2026-12-02T17:30:00') -or $rule.Matches([datetime]'2026-12-05T10:00:00')) { throw 'A weekday daytime rule does not match the right times' }
    $ruleSettings = [LandingPage.LandingPageSettings]::new(); $ruleFirst = [LandingPage.Models.DashboardPages]::Ensure($ruleSettings); $ruleSecond = [LandingPage.Models.DashboardPages]::Add($ruleSettings,'Evening')
    $evening = [LandingPage.Settings.StartupPageRule]::new(); $evening.From = '18:00'; $evening.To = '23:59'; $evening.PageId = $ruleSecond.Id
    (Get-Setting $ruleSettings 'StartupPageRules').Add($evening)
    [LandingPage.ViewModels.StartPageViewModel].GetField('startupPageApplied',$static).SetValue($null,$false)
    [LandingPage.ViewModels.StartPageViewModel].GetMethod('ApplyStartupPage',$static,$null,[type[]]@([LandingPage.LandingPageSettings],[datetime]),$null).Invoke($null,@($ruleSettings,[datetime]'2026-12-02T08:00:00'))
    if((Get-Setting $ruleSettings 'ActiveDashboardPageId') -ne $ruleFirst.Id) { throw 'A time rule applied outside its time' }
    [LandingPage.ViewModels.StartPageViewModel].GetField('startupPageApplied',$static).SetValue($null,$false)
    [LandingPage.ViewModels.StartPageViewModel].GetMethod('ApplyStartupPage',$static,$null,[type[]]@([LandingPage.LandingPageSettings],[datetime]),$null).Invoke($null,@($ruleSettings,[datetime]'2026-12-02T19:00:00'))
    if((Get-Setting $ruleSettings 'ActiveDashboardPageId') -ne $ruleSecond.Id) { throw 'The evening rule did not choose its page' }
    $oldRules = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{}',[LandingPage.LandingPageSettings])
    if((Get-Setting $oldRules 'StartupPageRules').Count -ne 0 -or (Get-Setting $oldRules 'SwitchByScheduleWhileRunning')) { throw 'Old configs gained time rules' }
    $liveRule = [LandingPage.Settings.StartupPageRule]::new(); $liveRule.From = '10:00'; $liveRule.To = '11:00'; $liveRule.PageId = $vm.Pages[1].Id
    $rotationTimer = [LandingPage.ViewModels.StartPageViewModel].GetField('rotationTimer',$flags).GetValue($vm); $rotationTimer.Stop()  # it checks the schedule against the real clock
    (Get-Setting $settings 'StartupPageRules').Add($liveRule); Set-Setting $settings 'SwitchByScheduleWhileRunning' ($true)
    Wait-Task ($vm.SwitchPageAsync($vm.Pages[0]))
    [LandingPage.ViewModels.StartPageViewModel].GetField('scheduleInitialized',$flags).SetValue($vm,$false)
    Wait-Task (Call-Member $vm 'CheckScheduleAsync' @([datetime]'2026-12-02T09:59:00'))
    Wait-Task (Call-Member $vm 'CheckScheduleAsync' @([datetime]'2026-12-02T10:00:30')); for($i=0; $i -lt 50 -and $vm.IsSwitchingPage; $i++) { Idle }
    if($vm.SelectedPage -ne $vm.Pages[1]) { throw 'The page did not switch when its time rule started' }
    Wait-Task ($vm.SwitchPageAsync($vm.Pages[0]))
    Wait-Task (Call-Member $vm 'CheckScheduleAsync' @([datetime]'2026-12-02T10:05:00'))
    if($vm.SelectedPage -ne $vm.Pages[0]) { throw 'The schedule pulled the user back to the rule page within the same rule' }
    (Get-Setting $settings 'StartupPageRules').Clear(); Set-Setting $settings 'SwitchByScheduleWhileRunning' ($false); $rotationTimer.Start()
    'PASS: time rules (overnight, weekdays) choose the start page, old configs have none, and a starting rule switches once while running.'

    # ----- Export and import a single page -----
    $exportSource = $vm.SelectedPage
    $exportWidget = Layout-Cell 'Exported'; $vm.RootNodeViewModel.GridNode.Children.Add($exportWidget); Idle
    $json = Call-Member $vm 'ExportPage' @($exportSource)
    $exported = [LandingPage.Models.DashboardProfiles]::Import($json)
    if($exported.Snapshot.Pages.Count -ne 1 -or $exported.Snapshot.Pages[0].Name -ne $exportSource.Name) { throw 'Export did not write exactly the current page' }
    $countBefore = $vm.Pages.Count
    $imported = @(Call-Member $vm 'ImportPages' @($json))
    $importedWidget = @($imported[0].Layout.Enumerate() | Where-Object { $_.ViewProperties -and $_.ViewProperties.TextSettings.Text -eq 'Exported' })[0]
    if($vm.Pages.Count -ne $countBefore + 1 -or $imported[0].Id -eq $exportSource.Id -or !$importedWidget -or $importedWidget.ViewProperties.InstanceId -eq $exportWidget.ViewProperties.InstanceId) { throw 'Import did not add an independent copy of the page' }
    'PASS: a single page exports to a profile-format file and imports as an independent new page.'

    # ----- Restart Playnite -----
    $restartHelper = $plugin.GetType().Assembly.GetType('LandingPage.Utils.PlayniteRestart')
    if(!($catalog | Where-Object Id -eq 'app.restart')) { throw 'Restart Playnite is not offered in the toolbar' }
    if($restartHelper.GetProperty('IsAvailable',$static).GetValue($null)) { throw 'Restart claimed to be available without Playnite' }
    $restartHelper.GetMethod('Request',$static).Invoke($null,@($plugin))
    Add-Type -TypeDefinition 'namespace Playnite { public class PlayniteApplication { static PlayniteApplication current = new PlayniteApplication(); public static PlayniteApplication Current { get { return current; } } public int Restarts; public bool Saved; public void Restart(bool saveSettings) { Restarts++; Saved = saveSettings; } } }'
    if(!$restartHelper.GetProperty('IsAvailable',$static).GetValue($null)) { throw 'Restart did not find PlayniteApplication.Restart' }
    Set-Setting $settings 'ConfirmPlayniteRestart' ($false)
    $restartHelper.GetMethod('Request',$static).Invoke($null,@($plugin))
    $fakeApp = [Playnite.PlayniteApplication]::Current
    if($fakeApp.Restarts -ne 1 -or !$fakeApp.Saved) { throw 'Restart did not call Playnite restart with saving' }
    Set-Setting $settings 'ConfirmPlayniteRestart' ($true)
    'PASS: the toolbar offers Restart Playnite, fails safely without Playnite and restarts through Playnite with saving.'

    # ----- Widget settings undo, editor sessions -----
    $u1 = Layout-Cell 'Before'; $u2 = Layout-Cell 'Other'; $undoRoot = Layout-Group 'Horizontal' @($u1,$u2)
    $uModel = $gridType::new($undoRoot); $uModel.EditModeEnabled = $true; Wait-Task ($uModel.InititalizeGrid())
    $uHost = [LandingPage.Views.GridNodeView]::new(); $uHost.DataContext = $uModel; $uHost.Width = 600; $uHost.Height = 300; [void]$view.Content.Children.Add($uHost); Idle
    $uHistory = [LandingPage.ViewModels.Layout.LayoutHistory]::new(); $uHistory.Begin($uModel)
    $uId = $u1.ViewProperties.InstanceId; $uControl = Control-Of $u1.ViewProperties
    $u1.ViewProperties.TextSettings.Text = 'After'
    if(!$uHistory.Checkpoint()) { throw 'A widget setting change was not recorded' }
    [void]$uHistory.Undo(); Idle
    $uBack = Find-Instance $undoRoot $uId
    if($uBack.ViewProperties.TextSettings.Text -ne 'Before' -or [object]::ReferenceEquals((Control-Of $uBack.ViewProperties),$uControl)) { throw 'Undo did not rebuild the widget with its previous settings' }
    $otherControl = Control-Of (Find-Instance $undoRoot $u2.ViewProperties.InstanceId).ViewProperties
    if(![object]::ReferenceEquals($otherControl,(Control-Of $u2.ViewProperties)) -or !$otherControl.Parent) { throw 'Undo rebuilt an unchanged widget' }
    $chart = [LandingPage.Models.Layout.ViewProperties]::new(); $chart.ViewId = 'LibraryChart'
    $plain = ([LandingPage.ViewModels.Layout.LayoutHistory]).GetMethod('Normalized',$static).Invoke($null,@($chart))
    $chart.LibraryStatisticsSettings.EditCharts = $true
    if($plain -ne ([LandingPage.ViewModels.Layout.LayoutHistory]).GetMethod('Normalized',$static).Invoke($null,@($chart))) { throw 'Turning chart editing on counted as a settings change' }
    $uHistory.Paused = $true
    $mark = Call-Member $uHistory 'Mark' @()
    (Find-Instance $undoRoot $uId).ViewProperties.TextSettings.Text = 'Editing'
    if($uHistory.Checkpoint()) { throw 'A paused history recorded a step while an editor was open' }
    $uHistory.Paused = $false
    if(!(Call-Member $uHistory 'RevertTo' @($mark))) { throw 'Revert found nothing to revert' }; Idle
    if((Find-Instance $undoRoot $uId).ViewProperties.TextSettings.Text -ne 'Before') { throw 'Revert did not restore the editor changes' }
    [void]$uHistory.Undo(); Idle
    if((Find-Instance $undoRoot $uId).ViewProperties.TextSettings.Text -ne 'Editing') { throw 'A revert cannot be undone' }
    'PASS: undo rebuilds only widgets whose settings changed, editor toggles are not edits, an open editor is one step and Revert restores it.'

    # ----- Panel properties editor -----
    $pModel = Find-Model $uModel (Find-Instance $undoRoot $u2.ViewProperties.InstanceId)
    $pModel.SizeText = '250px'; if(!$pModel.GridNode.Size.IsAbsolute -or $pModel.GridNode.Size.Value -ne 250 -or $pModel.SizeError) { throw 'Typing a pixel size did not apply it' }
    $pModel.SizeText = 'wide'; if(!$pModel.SizeError -or !$pModel.GridNode.Size.IsAbsolute) { throw 'An invalid size was applied or not reported' }
    $pModel.SizeText = 'auto'; if(!$pModel.GridNode.Size.IsAuto -or $pModel.SizeError) { throw 'auto did not apply' }
    $pModel.UseCurrentWidthCommand.Execute($null)
    if($pModel.GridNode.HideBelowWidth -le $uModel.View.ActualWidth) { throw 'Now did not use the current StartPage width' }
    $pModel.GridNode.HideBelowWidth = 0
    $vm.EnterEditModeCommand.Execute($null); Idle
    $rootLeaf = @($vm.RootNodeViewModel.AllNodes | Where-Object { $_.IsLeaf -and $_.Parent })[0]
    $rootLeaf.PanelPropertiesCommand.Execute($null); Idle
    if($view.FindName('PanelPropertiesOverlay').Visibility -ne 'Visible' -or $view.FindName('PanelPropertiesEditor').DataContext -ne $rootLeaf -or !$vm.LayoutHistory.Paused) { throw 'Panel properties did not open as one editor session' }
    $rootLeaf.GridNode.Name = 'Hero panel'
    Call-Member $view 'ClosePanelProperties' @(); Idle
    if($view.FindName('PanelPropertiesOverlay').Visibility -eq 'Visible' -or $vm.LayoutHistory.Paused -or !$vm.LayoutHistory.CanUndo) { throw 'Closing panel properties did not record one step' }
    $vm.ExitEditModeCommand.Execute($null); Idle
    $uHistory.End(); [void]$view.Content.Children.Remove($uHost)
    'PASS: panel properties editor applies typed sizes, reports bad ones, uses the current size and records one undo step.'

    # ----- Configurable shortcuts, swipe and touchpad -----
    $shortcuts = Get-Setting $settings 'Shortcuts'
    $parsedKey = [Windows.Input.Key]::None; $parsedModifiers = [Windows.Input.ModifierKeys]::None
    $parsedOk = [LandingPage.Settings.ShortcutSettings]::TryParse('ctrl+shift+pgdn',[ref]$parsedKey,[ref]$parsedModifiers)
    if(!$parsedOk -or $parsedKey -ne [Windows.Input.Key]::PageDown -or $parsedModifiers -ne ([Windows.Input.ModifierKeys]::Control -bor [Windows.Input.ModifierKeys]::Shift)) { throw "Shortcut text did not parse: $parsedOk $parsedKey $parsedModifiers" }
    if([LandingPage.Settings.ShortcutSettings]::Format([Windows.Input.Key]::D3,[Windows.Input.ModifierKeys]::Alt) -ne 'Alt+3') { throw 'Shortcut formatting is wrong' }
    $oldShortcuts = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{}',[LandingPage.LandingPageSettings])
    if((Get-Setting $oldShortcuts 'Shortcuts').NextPage -ne 'Ctrl+PageDown' -or !(Get-Setting $oldShortcuts 'EnableSwipePageNavigation') -or !(Get-Setting $oldShortcuts 'ConfirmPlayniteRestart')) { throw 'Old configs do not get the default shortcuts, swipe and restart confirmation' }
    Wait-Task ($vm.SwitchPageAsync($vm.Pages[0]))
    $shortcuts.NextPage = 'F6'
    if((Call-Member $view 'HandleShortcut' @([Windows.Input.Key]::PageDown,[Windows.Input.ModifierKeys]::Control,$null))) { throw 'The old gesture still works after rebinding' }
    if(!(Call-Member $view 'HandleShortcut' @([Windows.Input.Key]::F6,[Windows.Input.ModifierKeys]::None,$null))) { throw 'The rebound F6 shortcut was not handled' }
    for($i=0; $i -lt 50 -and $vm.IsSwitchingPage; $i++) { Idle }
    if($vm.SelectedPage -ne $vm.Pages[1]) { throw 'F6 did not open the next page' }
    $shortcuts.PageNumberModifier = 'Alt'
    if((Call-Member $view 'HandleShortcut' @([Windows.Input.Key]::D1,[Windows.Input.ModifierKeys]::Control,$null))) { throw 'Ctrl+1 still works with the Alt page modifier' }
    if(!(Call-Member $view 'HandleShortcut' @([Windows.Input.Key]::D1,[Windows.Input.ModifierKeys]::Alt,$null))) { throw 'Alt+1 was not handled' }
    for($i=0; $i -lt 50 -and $vm.IsSwitchingPage; $i++) { Idle }
    $shortcuts.PreviousPage = 'F6'
    if($shortcuts.Conflicts -notmatch 'F6') { throw 'A shortcut used twice was not reported' }
    $shortcuts.Reset()
    if($shortcuts.NextPage -ne 'Ctrl+PageDown' -or $shortcuts.PageNumberModifier -ne 'Ctrl' -or $shortcuts.Conflicts) { throw 'Reset did not restore the default shortcuts' }
    Wait-Task ($vm.SwitchPageAsync($vm.Pages[0]))
    if(!(Call-Member $view 'Swipe' @([Windows.Point]::new(500,300),[Windows.Point]::new(250,320),$null))) { throw 'A left swipe did not switch pages' }
    for($i=0; $i -lt 50 -and $vm.IsSwitchingPage; $i++) { Idle }
    if($vm.SelectedPage -ne $vm.Pages[1]) { throw 'A left swipe did not open the next page' }
    if((Call-Member $view 'Swipe' @([Windows.Point]::new(500,300),[Windows.Point]::new(440,300),$null))) { throw 'A short drag counted as a swipe' }
    $scroller = [Windows.Controls.ScrollViewer]::new(); $scroller.HorizontalScrollBarVisibility = 'Auto'; $scroller.Width = 100
    $wide = [Windows.Controls.Border]::new(); $wide.Width = 600; $wide.Height = 20; $scroller.Content = $wide; [void]$view.Content.Children.Add($scroller); Idle
    if((Call-Member $view 'Swipe' @([Windows.Point]::new(500,300),[Windows.Point]::new(200,300),$wide))) { throw 'A swipe on a sideways-scrolling shelf switched pages' }
    $wheelHandled = Call-Member $view 'HandleHorizontalWheel' @(120,$wide); Idle
    if(!$wheelHandled -or $scroller.HorizontalOffset -le 0) { throw 'Touchpad sideways scrolling did not scroll the shelf under the mouse' }
    [void]$view.Content.Children.Remove($scroller)
    [LandingPage.Views.StartPageView].GetField('lastWheelSwitch',$flags).SetValue($view,[datetime]::MinValue)
    $before = $vm.SelectedPage
    [void](Call-Member $view 'HandleHorizontalWheel' @(-200,$null)); if($vm.SelectedPage -ne $before) { throw 'A small sideways scroll switched pages' }
    [void](Call-Member $view 'HandleHorizontalWheel' @(-200,$null)); for($i=0; $i -lt 50 -and $vm.IsSwitchingPage; $i++) { Idle }
    if($vm.SelectedPage -ne $vm.Pages[0]) { throw 'Enough sideways scrolling to the left did not open the previous page' }
    'PASS: rebound and page-number shortcuts, conflict warning and reset, swipe, short drags and shelves ignored, touchpad scrolling scrolls shelves or switches pages.'

    # ----- Edit Mode stays responsive: button states and the periodic check do not serialize every widget -----
    for($k = 0; $k -lt 40; $k++) { $vm.RootNodeViewModel.GridNode.Children.Add((Layout-Cell ('Perf ' + $k))) }; Idle
    $vm.EnterEditModeCommand.Execute($null); Idle
    $watch = [Diagnostics.Stopwatch]::StartNew()
    for($k = 0; $k -lt 300; $k++) { [void]$vm.UndoLayoutCommand.CanExecute($null); [void]$vm.RedoLayoutCommand.CanExecute($null) }
    $canExecuteMs = $watch.ElapsedMilliseconds
    # Best of three: other tests run at the same time.
    $idleMs = (1..3 | ForEach-Object { $watch.Restart(); for($k = 0; $k -lt 20; $k++) { [void]$vm.LayoutHistory.CheckpointIfChanged() }; $watch.ElapsedMilliseconds } | Measure-Object -Minimum).Minimum
    $watch.Restart(); for($k = 0; $k -lt 20; $k++) { [void]$vm.LayoutHistory.Checkpoint() }; $fullMs = $watch.ElapsedMilliseconds
    "NOTE: 600 undo/redo state checks $canExecuteMs ms; 20 periodic checks $idleMs ms; 20 full checkpoints $fullMs ms (40+ widgets)"
    if($canExecuteMs -gt 50) { throw "Undo/redo button states are slow ($canExecuteMs ms for 600 checks)" }
    if($idleMs -gt [Math]::Max(60,$fullMs / 2)) { throw "The periodic Edit Mode check is not cheaper than a full capture ($idleMs vs $fullMs ms)" }
    $stepsBefore = $vm.LayoutHistory.UndoCount
    $vm.RootNodeViewModel.GridNode.Children[0].Padding = 9
    [void]$vm.LayoutHistory.CheckpointIfChanged(); Idle
    if($vm.LayoutHistory.UndoCount -le $stepsBefore) { throw 'The cheap periodic check missed a padding change' }
    if($fullMs -gt 2000) { throw "Full undo snapshots are slow ($fullMs ms for 20)" }
    $vm.ExitEditModeCommand.Execute($null); Idle
    'PASS: Edit Mode button states and periodic checks stay cheap with many widgets, and still notice layout changes.'

    # ----- A widget its extension no longer knows keeps its place and settings when it is put in a panel -----
    $cell = $vm.RootNodeViewModel.AllNodes | Where-Object { $_.GridNode.Children.Count -eq 0 } | Select-Object -Last 1
    $unknown = [LandingPage.Models.Layout.ViewProperties]::new(); $unknown.PluginId = $plugin.Id; $unknown.ViewId = 'WidgetOfTheFuture'
    $cell.GridNode.ViewProperties = $unknown; Idle
    if(![object]::ReferenceEquals($cell.GridNode.ViewProperties,$unknown)) { throw 'An unknown widget was cleared' }
    if(!$cell.HasView -or (Control-Of $unknown).Tag -ne 'StartPage.MissingWidget') { throw 'An unknown widget needs the unavailable message' }
    $gone = [LandingPage.Models.Layout.ViewProperties]::new(); $gone.PluginId = [guid]::NewGuid(); $gone.ViewId = 'WidgetOfAMissingExtension'
    $cell.GridNode.ViewProperties = $gone; Idle
    if((Control-Of $gone).Tag -ne 'StartPage.MissingWidget' -or $cell.View.Children.Count -ne 1) { throw 'A widget of a missing extension needs one unavailable message' }
    'PASS: unknown widgets and widgets of missing extensions keep their saved data and show why they are empty.'

    # ----- Choose your widgets: hidden widgets leave the Add widget menu only -----
    $settings = $settingsModel.Settings; $choices = [LandingPage.Settings.WidgetChoices]
    if((Get-Setting $settings 'HiddenWidgets').Count) { throw 'Nothing may be hidden by default' }
    $clockArgs = [LandingPage.Models.Layout.StartPageViewArgs]::new(); $clockArgs.ViewId = 'DigitalClock'; $clockArgs.Name = 'Clock'; $clockArgs.PluginId = $plugin.Id; $clockArgs.AllowMultipleInstances = $true
    $plugin.AllAvailableViews['StartPage'].Add($clockArgs)
    function Menu-Names { $names = @(); foreach($folder in $cell.WidgetMenuEntries) { foreach($entry in $folder.Children) { $names += $entry.Name; $names += @($entry.Children | ForEach-Object Name) } }; $names }
    $statics = [Reflection.BindingFlags]'Static,NonPublic,Public'; $groups = $choices.GetMethod('Groups',$statics).Invoke($null,[object[]]@($settings.PSObject.BaseObject,$plugin.AllAvailableViews.PSObject.BaseObject,[guid]$plugin.Id))
    $all = @($groups | ForEach-Object { $_.Widgets }); if($all.Count -ne @($plugin.AllAvailableViews.Values | ForEach-Object { $_ }).Count -or @($all | Where-Object { !$_.IsShown }).Count) { throw 'Every widget must be listed and shown' }
    $clock = @($all | Where-Object Name -eq 'Clock')[0]; $views = $vm.RootNodeViewModel.GridNode.ViewCount
    $clock.IsShown = $false; if((Menu-Names) -contains 'Clock' -or (Menu-Names) -notcontains 'Text') { throw "The menu ignores the choice: $((Menu-Names) -join ',')" }
    $saved = [Newtonsoft.Json.JsonConvert]::SerializeObject((Get-Setting $settings 'HiddenWidgets')); if($saved -ne ('["' + $plugin.Id + '/DigitalClock"]')) { throw "Unexpected saved form: $saved" }
    $clock.IsShown = $true; if((Menu-Names) -notcontains 'Clock') { throw 'A widget that is shown again is missing from the menu' }
    [void]$choices.GetMethod('HideUnused',$statics).Invoke($null,[object[]]@($settings.PSObject.BaseObject,$groups.PSObject.BaseObject)); if($clock.IsShown -or !@($all | Where-Object Name -eq 'Text')[0].IsShown) { throw 'Only the widgets on a dashboard may stay' }
    if($vm.RootNodeViewModel.GridNode.ViewCount -ne $views) { throw 'Hiding widgets changed the dashboard' }
    [void]$choices.GetMethod('ShowAll',$statics).Invoke($null,[object[]](,$groups.PSObject.BaseObject)); if((Get-Setting $settings 'HiddenWidgets').Count) { throw 'Show all left widgets hidden' }
    $loaded = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"BlurAmount":5,"HiddenWidgets":["a/b"]}',[LandingPage.LandingPageSettings]); if(@(Get-Setting $loaded 'HiddenWidgets').Count -ne 1) { throw 'Hidden widgets do not load' }
    if((Get-Setting ([Newtonsoft.Json.JsonConvert]::DeserializeObject('{"BlurAmount":5}',[LandingPage.LandingPageSettings])) 'HiddenWidgets').Count) { throw 'Older settings must show every widget' }
    'PASS: hidden widgets leave the Add widget menu, dashboards stay as they are, and older settings show every widget.'
'@
Invoke-Expression ($prefix + "`n" + $body + "`n" + $cleanup)
