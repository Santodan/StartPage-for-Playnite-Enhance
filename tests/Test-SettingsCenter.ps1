# Run -STA. Step 25.13 "One window" dashboard settings: the setting (default separate panels, older settings, round-trip),
# the list on the left (Pages, Profiles, every widget of every page, search), opening each editor on the right (switching
# to a widget's page), keeping one window while switching, closing it with any editor, widths, and All dashboard settings
# in either mode. Reuses the in-memory fixture of Test-DashboardPages.
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$fixture = Get-Content (Join-Path $PSScriptRoot 'Test-DashboardPages.ps1') -Raw
$marker = '    $window.Show()'
$prefix = $fixture.Substring(0,$fixture.IndexOf($marker)+$marker.Length)
$centerTestRoot = Split-Path $PSScriptRoot -Parent
$prefix = $prefix.Replace('$root = Split-Path $PSScriptRoot -Parent','$root = $centerTestRoot')
$cleanup = $fixture.Substring($fixture.LastIndexOf('} finally {'))
$body = @'
    foreach($type in @([Windows.Controls.TextBox],[Windows.Controls.Expander],[Windows.Controls.CheckBox],[Windows.Controls.ComboBox],[Windows.Controls.Button],[Windows.Controls.ListBox],[Windows.Controls.ListBoxItem])) {
        if(!$app.Resources.Contains($type)) { $app.Resources.Add($type,[Windows.Style]::new($type)) }
    }
    function Flush-Layout { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle); $window.UpdateLayout() }
    function Pump-Until([scriptblock]$condition, $milliseconds = 8000) { $until = [datetime]::UtcNow.AddMilliseconds($milliseconds); while(!(& $condition) -and [datetime]::UtcNow -lt $until) { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::Background); Start-Sleep -Milliseconds 10 }; Flush-Layout }
    function Call-Private($name, [object[]]$arguments = @()) { $method = [LandingPage.Views.StartPageView].GetMethods($flags) | Where-Object { $_.Name -eq $name -and $_.GetParameters().Count -eq $arguments.Count } | Select-Object -First 1; $method.Invoke($view,$arguments) }
    function Visible($name) { $view.FindName($name).Visibility -eq [Windows.Visibility]::Visible }
    $settings = $settingsModel.Settings
    [LandingPage.Controls.NumberBoxRepair]::Register() # as Playnite does when the extension loads

    # ---- the setting ----
    if((Get-Setting ([LandingPage.LandingPageSettings]::new()) 'DashboardSettingsWindow') -ne 'Panels') { throw 'The dashboard settings must open as separate panels by default' }
    $older = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"BlurAmount":3}',[LandingPage.LandingPageSettings]); if((Get-Setting $older 'DashboardSettingsWindow') -ne 'Panels') { throw 'Older settings change how the dashboard settings open' }
    Set-Setting $older 'DashboardSettingsWindow' ([LandingPage.DashboardSettingsWindowStyle]::OneWindow)
    $round = [Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($older),[LandingPage.LandingPageSettings]); if((Get-Setting $round 'DashboardSettingsWindow') -ne 'OneWindow') { throw 'The setting does not round-trip' }
    Set-Setting $older 'DashboardSettingsWindow' ([Enum]::ToObject([LandingPage.DashboardSettingsWindowStyle],99)); if((Get-Setting $older 'DashboardSettingsWindow') -ne 'Panels') { throw 'An unknown value is kept' }
    if(!([LandingPage.Controls.NativeToolbarCatalog]::Discover($null,$null) | Where-Object Id -eq 'dashboard.settings')) { throw 'The toolbar does not offer All dashboard settings' }
    if(!$view.FindName('AllSettingsEntry')) { throw 'The dashboard menu has no All dashboard settings' }
    'PASS: the dashboard settings open as separate panels by default (older settings too), One window round-trips, and the toolbar and menu offer All dashboard settings.'

    # ---- separate panels (as before) ----
    $view.ShowPages(); Flush-Layout
    if(!(Visible 'PagesOverlay') -or (Visible 'SettingsCenterOverlay') -or $view.FindName('PagesPanel').Width -ne 440) { throw 'Separate panels mode changed the page manager' }
    Wait-Task (Call-Private 'ClosePagesAsync' @($false)); if(Visible 'PagesOverlay') { throw 'The page manager did not close' }

    # ---- one window ----
    $centerPage = [LandingPage.Models.DashboardPages]::Add($settings,'Center page'); $centerPage.Layout.Children.Clear()
    function New-Widget($viewId, $title) {
        $node = [LandingPage.Models.Layout.GridNode]::new(); $properties = [LandingPage.Models.Layout.ViewProperties]::new()
        $properties.ViewId = $viewId; $properties.PluginId = $plugin.Id; $properties.InstanceId = [guid]::NewGuid(); $properties.Appearance.Title = $title
        $node.ViewProperties = $properties; $centerPage.Layout.Children.Add($node); $properties
    }
    $clock = New-Widget 'DigitalClock' 'My clock'; $notes = New-Widget 'NotesWidget' ''
    $clock.ClockSettings.Style = 'AnalogAndDigital'
    $vm.SaveCurrentPage()
    Set-Setting $settings 'DashboardSettingsWindow' ([LandingPage.DashboardSettingsWindowStyle]::OneWindow)
    $startPage = $vm.SelectedPage
    $view.ShowPages(); Pump-Until { $view.IsSettingsCenterOpen -and (Visible 'PagesOverlay') }
    if(!(Visible 'SettingsCenterOverlay') -or !(Visible 'PagesOverlay') -or $view.CurrentSettingsCenterEntry.Kind -ne 'pages') { throw 'Manage dashboard pages does not open the one window at Pages' }
    $entries = @($view.SettingsCenterEntries)
    if(@($entries | Where-Object Kind -eq 'pages').Count -ne 1 -or @($entries | Where-Object Kind -eq 'profiles').Count -ne 1) { throw 'The list lacks Pages or Profiles' }
    $clockEntry = @($entries | Where-Object { $_.Kind -eq 'widget' -and $_.InstanceId -eq $clock.InstanceId })[0]
    $notesEntry = @($entries | Where-Object { $_.Kind -eq 'widget' -and $_.InstanceId -eq $notes.InstanceId })[0]
    if(!$clockEntry -or $clockEntry.Title -ne 'My clock' -or !$notesEntry -or [string]::IsNullOrWhiteSpace($notesEntry.Title) -or $clockEntry.Page.Id -ne $centerPage.Id) { throw 'The list does not show every widget with its name and page' }
    $pagesPanel = $view.FindName('PagesPanel'); $editorHost = $view.FindName('SettingsCenterEditorHost'); $pagesContent = $view.FindName('PagesContent')
    if(![object]::ReferenceEquals($editorHost.Child,$pagesContent) -or $pagesPanel.Visibility -ne 'Collapsed' -or $view.FindName('PagesOverlay').IsHitTestVisible) { throw 'The page manager is not shown inside the one window' }
    if(![LandingPage.Controls.FloatingPanel]::GetEnabled($view.FindName('SettingsCenterPanel'))) { throw 'The one window cannot be moved and resized as a whole' }
    'PASS: in One window mode, Manage dashboard pages opens one window: the list (Pages, Profiles, every widget by page and name) and the page manager inside it, moved and resized together.'

    Wait-Task ($view.OpenSettingsCenterEntryAsync(@($entries | Where-Object Kind -eq 'profiles')[0]))
    if(!(Visible 'ProfilesOverlay') -or (Visible 'PagesOverlay') -or !(Visible 'SettingsCenterOverlay') -or ![object]::ReferenceEquals($editorHost.Child,$view.FindName('ProfilesContent'))) { throw 'Picking Profiles does not swap the editor and keep the window' }
    if(![object]::ReferenceEquals($pagesContent.Parent.Parent,$pagesPanel) -or $pagesPanel.Visibility -ne 'Visible' -or !$view.FindName('PagesOverlay').IsHitTestVisible) { throw 'The page manager was not put back in its own panel' }
    $view.FindName('BrowseDashboardLayoutsButton').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent))
    Pump-Until { $view.FindName('ThemeTabs').CurrentPage -eq 'Dashboard layouts' }
    if(!$view.IsSettingsCenterOpen -or ![object]::ReferenceEquals($editorHost.Child,$pagesContent) -or $view.FindName('ThemeTabs').CurrentPage -ne 'Dashboard layouts') { throw 'Browse dashboard layouts did not keep the settings window open at the gallery' }
    Wait-Task ($view.OpenSettingsCenterEntryAsync($clockEntry)); Pump-Until { Visible 'AppearanceOverlay' }
    if($vm.SelectedPage.Id -ne $centerPage.Id -or !(Visible 'AppearanceOverlay') -or (Visible 'ProfilesOverlay') -or !(Visible 'SettingsCenterOverlay')) { throw 'Picking a widget on another page does not switch to it and open its editor' }
    if($view.FindName('AppearanceEditor').DataContext.GridNode.ViewProperties.InstanceId -ne $clock.InstanceId -or ![object]::ReferenceEquals($editorHost.Child,$view.FindName('AppearanceEditorHost'))) { throw 'The widget editor shows another widget or is not inside the window' }
    Wait-Task ($view.OpenSettingsCenterEntryAsync($notesEntry))
    if($view.FindName('AppearanceEditor').DataContext.GridNode.ViewProperties.InstanceId -ne $notes.InstanceId -or !(Visible 'AppearanceOverlay')) { throw 'Picking the next widget does not show its editor' }
    $list = $view.FindName('SettingsCenterList'); $selected = $list.SelectedItem
    if(!$selected -or $selected.Tag.InstanceId -ne $notes.InstanceId) { throw 'The list does not mark the widget being edited' }
    $view.FindName('SettingsCenterSearch').Text = 'my clock'; Flush-Layout
    if(@($view.SettingsCenterEntries).Count -ne 1 -or $view.SettingsCenterEntries[0].InstanceId -ne $clock.InstanceId) { throw 'The search box does not filter the list' }
    $view.FindName('SettingsCenterSearch').Text = ''; Flush-Layout
    'PASS: picking Profiles, a widget on another page (the page switches) and the next widget swaps the editor in the same window; the list marks the current item and the search box filters it.'

    # Closing any editor closes the window; the gear opens it at its widget.
    Call-Private 'CloseAppearance' | Out-Null; Flush-Layout
    if((Visible 'SettingsCenterOverlay') -or $view.IsSettingsCenterOpen -or $editorHost.Child -or $view.FindName('AppearancePanel').Visibility -ne 'Visible' -or ![object]::ReferenceEquals($view.FindName('AppearanceEditorHost').Parent.Parent,$view.FindName('AppearancePanel'))) { throw 'Closing the editor does not close the window and put the editor back' }
    $clockNode = @($vm.RootNodeViewModel.AllNodes | Where-Object { $_.GridNode.ViewProperties -and $_.GridNode.ViewProperties.InstanceId -eq $clock.InstanceId })[0]
    Call-Private 'ShowAppearance' @($clockNode.psobject.BaseObject) | Out-Null; Pump-Until { $view.IsSettingsCenterOpen -and (Visible 'AppearanceOverlay') }
    if(!$view.IsSettingsCenterOpen -or $view.CurrentSettingsCenterEntry.InstanceId -ne $clock.InstanceId) { throw 'A widget gear does not open the window at that widget' }
    Wait-Task ($view.CloseSettingsCenterAsync())
    if((Visible 'SettingsCenterOverlay') -or (Visible 'AppearanceOverlay') -or (Visible 'PagesOverlay') -or (Visible 'ProfilesOverlay')) { throw 'Close does not close the window and its editor' }
    'PASS: closing the editor or the window closes both and puts the editor back in its own panel; a widget gear opens the window at that widget.'

    # Step 25.17 (owner report): in Edit Mode, picking a widget of another page left that page out of Edit Mode.
    Wait-Task ($vm.SwitchPageAsync($startPage)); $vm.EnterEditModeCommand.Execute($null); Flush-Layout
    $view.ShowPages(); Pump-Until { $view.IsSettingsCenterOpen -and (Visible 'PagesOverlay') }
    $clockEntry = @($view.SettingsCenterEntries | Where-Object { $_.Kind -eq 'widget' -and $_.InstanceId -eq $clock.InstanceId })[0]
    Wait-Task ($view.OpenSettingsCenterEntryAsync($clockEntry)); Pump-Until { Visible 'AppearanceOverlay' }
    if($vm.SelectedPage.Id -ne $centerPage.Id -or !$vm.IsEditMode -or !$vm.RootNodeViewModel.EditModeEnabled) { throw 'Picking a widget of another page in Edit Mode leaves Edit Mode' }
    if(![object]::ReferenceEquals($vm.LayoutHistory.Root,$vm.RootNodeViewModel)) { throw 'Undo does not follow Edit Mode to the page of the picked widget' }
    # Owner report: valid numbers framed red. The boxes are built while hidden, so WPF drew the frame after its error was gone.
    function Tree($node) { for($i = 0; $i -lt [Windows.Media.VisualTreeHelper]::GetChildrenCount($node); $i++) { $child = [Windows.Media.VisualTreeHelper]::GetChild($node,$i); $child; Tree $child } }
    function Leftover-Frames { @(Tree $window | Where-Object { $_.GetType().Name -eq 'TemplatedAdorner' -and ![Windows.Controls.Validation]::GetHasError($_.AdornedElement) }) }
    foreach($picked in @($clock,$notes,$clock)) {
        Wait-Task ($view.OpenSettingsCenterEntryAsync(@($view.SettingsCenterEntries | Where-Object InstanceId -eq $picked.InstanceId)[0])); Pump-Until { $false } 400
        $frames = @(Leftover-Frames); if($frames.Count) { throw "$($frames.Count) valid number box(es) of the $($picked.ViewId) settings keep a red frame" }
    }
    if(@(Tree $view.FindName('AppearanceEditor') | Where-Object { $_ -is [Gu.Wpf.NumericInput.BaseBox] }).Count -eq 0) { throw 'Test setup: no number boxes were shown' }
    Wait-Task ($view.CloseSettingsCenterAsync()); if(!$vm.IsEditMode) { throw 'Closing the settings window ends Edit Mode' }
    $vm.ExitEditModeCommand.Execute($null); $vm.EnterEditModeCommand.Execute($null)
    Wait-Task ($vm.SwitchPageAsync($startPage)); if($vm.IsEditMode) { throw 'An ordinary page switch must still end Edit Mode' }
    Wait-Task ($vm.SwitchPageAsync($centerPage))
    'PASS: in Edit Mode, picking a widget of another page keeps Edit Mode (with undo) on that page, and no valid number box keeps a red frame.'

    # All dashboard settings in separate panels mode.
    Set-Setting $settings 'DashboardSettingsWindow' ([LandingPage.DashboardSettingsWindowStyle]::Panels)
    $view.ShowSettingsCenter(); Pump-Until { $view.IsSettingsCenterOpen -and (Visible 'PagesOverlay') }
    if(!$view.IsSettingsCenterOpen -or !(Visible 'PagesOverlay')) { throw 'All dashboard settings does not open the window in separate panels mode' }
    Wait-Task ($view.OpenSettingsCenterEntryAsync(@($view.SettingsCenterEntries | Where-Object Kind -eq 'profiles')[0]))
    if(!(Visible 'ProfilesOverlay') -or !(Visible 'SettingsCenterOverlay')) { throw 'The window does not stay open while switching in separate panels mode' }
    Wait-Task ($view.CloseSettingsCenterAsync())
    $view.ShowPages(); Flush-Layout
    if((Visible 'SettingsCenterOverlay') -or !(Visible 'PagesOverlay')) { throw 'After All dashboard settings, Manage dashboard pages must open alone again' }
    Wait-Task (Call-Private 'ClosePagesAsync' @($false))
    Wait-Task ($vm.SwitchPageAsync($startPage))
    'PASS: All dashboard settings opens the window in separate panels mode too, and the separate panels come back afterwards.'
'@
Invoke-Expression ($prefix + "`n" + $body + "`n" + $cleanup)
