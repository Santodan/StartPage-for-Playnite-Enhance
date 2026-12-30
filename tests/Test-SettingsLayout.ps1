# Run -STA. Shared widget-editor layout kit (Controls/SettingsLayout.cs) and the editors converted to it.
# Reuses the in-memory API/window fixture so editors render with the dashboard's theme resources.
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$fixture = Get-Content (Join-Path $PSScriptRoot 'Test-DashboardPages.ps1') -Raw
$marker = '    $window.Show()'
$prefix = $fixture.Substring(0,$fixture.IndexOf($marker)+$marker.Length)
$layoutTestRoot = Split-Path $PSScriptRoot -Parent
$prefix = $prefix.Replace('$root = Split-Path $PSScriptRoot -Parent','$root = $layoutTestRoot')
$cleanup = $fixture.Substring($fixture.LastIndexOf('} finally {'))
$body = @'
    foreach($type in @([Windows.Controls.TextBox],[Windows.Controls.Expander],[Windows.Controls.CheckBox],[Windows.Controls.ComboBox],[Windows.Controls.Button])) {
        if(!$app.Resources.Contains($type)) { $app.Resources.Add($type,[Windows.Style]::new($type)) }
    }
    function Flush-Layout { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle); $window.UpdateLayout() }
    function Get-Descendants($node) {
        $count = [Windows.Media.VisualTreeHelper]::GetChildrenCount($node)
        for($i = 0; $i -lt $count; $i++) { $child = [Windows.Media.VisualTreeHelper]::GetChild($node,$i); $child; Get-Descendants $child }
    }
    function Find-Named($root,$name) { @(Get-Descendants $root | Where-Object { $_ -is [Windows.FrameworkElement] -and $_.Name -eq $name })[0] }
    function Host-Editor($editor,$width) { $border = [Windows.Controls.Border]::new(); $border.Width = $width; $border.HorizontalAlignment = 'Left'; $border.Child = $editor; [void]$view.Content.Children.Add($border); Flush-Layout; $border }
    function Get-Ancestry($element) { $node = [Windows.Media.VisualTreeHelper]::GetParent($element); for($i = 0; $node -and $i -lt 8; $i++) { $node.GetType().Name; $node = [Windows.Media.VisualTreeHelper]::GetParent($node) } }
    # Every visible element must stay within the editor width: no clipped fields or horizontal scrolling.
    function Assert-Fits($border,$label) {
        foreach($element in @(Get-Descendants $border.Child | Where-Object { $_ -is [Windows.FrameworkElement] -and $_.IsVisible -and $_.ActualWidth -gt 0 })) {
            $bounds = $element.TransformToAncestor($border).TransformBounds([Windows.Rect]::new(0,0,$element.ActualWidth,$element.ActualHeight))
            if($bounds.Right -gt $border.ActualWidth + 1) { throw ("$label overflows at width $($border.Width): $($element.GetType().Name) '$($element.Name)$(if($element -is [Windows.Controls.TextBlock]){' '+$element.Text})' ends at $([Math]::Round($bounds.Right)) in $((Get-Ancestry $element) -join ' < ')") }
        }
    }

    # Two-column panel: side by side when wide, one column when narrow, spanning children take a full row.
    $columns = [LandingPage.Controls.SettingsColumns]::new()
    $first = [LandingPage.Controls.SettingsField]::new(); $first.Label = 'First'; [void]$first.Children.Add([Windows.Controls.ComboBox]::new())
    $second = [LandingPage.Controls.SettingsField]::new(); $second.Label = 'Second'; [void]$second.Children.Add([Windows.Controls.ComboBox]::new())
    $wide = [LandingPage.Controls.SettingsSlider]::new(); $wide.Label = 'Spanning slider'; [LandingPage.Controls.SettingsColumns]::SetSpan($wide,$true)
    foreach($child in @($first,$second,$wide)) { [void]$columns.Children.Add($child) }
    $columnsHost = Host-Editor $columns 400
    $secondLeft = $second.TransformToAncestor($columns).Transform([Windows.Point]::new(0,0)).X
    if($columns.ActiveColumns -ne 2 -or $secondLeft -lt 190 -or [Math]::Abs($first.ActualWidth - $second.ActualWidth) -gt 1) { throw "Settings columns are not two equal columns when wide (columns=$($columns.ActiveColumns), second at $secondLeft)" }
    if([Math]::Abs($wide.ActualWidth - 400) -gt 1) { throw 'Spanning slider does not use the full editor width' }
    $columnsHost.Width = 220; Flush-Layout
    $secondTop = $second.TransformToAncestor($columns).Transform([Windows.Point]::new(0,0))
    if($columns.ActiveColumns -ne 1 -or $secondTop.X -gt 1 -or $secondTop.Y -lt $first.ActualHeight - 1 -or [Math]::Abs($first.ActualWidth - 220) -gt 1) { throw 'Settings columns do not stack into one column when narrow' }
    $second.Visibility = 'Collapsed'; Flush-Layout
    if($wide.TransformToAncestor($columns).Transform([Windows.Point]::new(0,0)).Y -gt $first.ActualHeight + 1) { throw 'Collapsed settings fields still reserve space' }
    [void]$view.Content.Children.Remove($columnsHost)
    'PASS: settings columns switch between two equal columns and one stacked column; spanning and collapsed fields lay out correctly.'

    # Slider and numeric box stay synchronized with the bound setting in both directions.
    $image = [LandingPage.Settings.ImageWidgetSettings]::new()
    $imageEditor = [LandingPage.Views.Settings.ImageWidgetSettingsView]::new(); $imageEditor.DataContext = $image
    $imageHost = Host-Editor $imageEditor 520
    $opacity = Find-Named $imageEditor 'OpacitySlider'
    if($opacity.LabelBlock.Text -ne 'Image opacity' -or $opacity.Slider.Maximum -ne 1 -or $opacity.NumberBox.Value -ne $image.Opacity) { throw 'Image opacity slider is not labeled or bound to the setting' }
    $opacity.Slider.Value = 0.4; Flush-Layout
    if([Math]::Abs($image.Opacity - 0.4) -gt 0.001 -or [Math]::Abs($opacity.NumberBox.Value - 0.4) -gt 0.001) { throw 'Moving the opacity slider does not update the setting and numeric box' }
    $image.Opacity = 0.7; Flush-Layout
    if([Math]::Abs($opacity.Slider.Value - 0.7) -gt 0.001 -or [Math]::Abs($opacity.NumberBox.Value - 0.7) -gt 0.001) { throw 'Changing the opacity setting does not update the slider and numeric box' }
    'PASS: settings slider and numeric box stay synchronized with the setting.'

    # Size/B/I/color bar edits the text widget settings directly.
    $text = [LandingPage.Settings.TextWidgetSettings]::new()
    $textEditor = [LandingPage.Views.Settings.TextWidgetSettingsView]::new(); $textEditor.DataContext = $text
    $textHost = Host-Editor $textEditor 520
    $bar = Find-Named $textEditor 'FormatBar'
    if($bar.SizeBox.Value -ne $text.FontSize -or $bar.BoldButton.IsChecked -ne $text.Bold -or $bar.ColorPicker.Visibility -ne 'Collapsed') { throw 'Text format bar does not show the current text settings, or repeats the color of the Appearance tab' }
    $bar.BoldButton.IsChecked = !$text.Bold; $bar.ItalicButton.IsChecked = !$text.Italic; Flush-Layout
    if($text.Bold -ne $bar.BoldButton.IsChecked -or $text.Italic -ne $bar.ItalicButton.IsChecked) { throw 'Text format bar changes are not saved to the text settings' }
    $text.FontSize = 31; Flush-Layout
    if($bar.SizeBox.Value -ne 31) { throw 'Text size changes do not reach the format bar' }
    'PASS: text format bar edits size, bold and italic; the color is in the Appearance tab.'

    # Clock: time/date stay behind the text-element selector, custom date format appears only when chosen.
    $clock = [LandingPage.Settings.ClockSettings]::new()
    $clockEditor = [LandingPage.Views.Settings.ClockSettingsView]::new(); $clockEditor.DataContext = $clock
    $clockHost = Host-Editor $clockEditor 520
    $clockBefore = [Newtonsoft.Json.JsonConvert]::SerializeObject($clock)
    $timeBar = Find-Named $clockEditor 'TimeFormatBar'
    # Step 25.6: the time, date and greeting have their own bold/italic (on the Text tab).
    $clockEditor.FindName('Tabs').ShowPage('Text'); Flush-Layout; $timeBar = Find-Named $clockEditor 'TimeFormatBar'
    if($timeBar.BoldButton.Visibility -ne 'Visible' -or $timeBar.SizeBox.Value -ne $clock.TimeSize) { throw 'Clock time format bar hides bold/italic or shows the wrong size' }
    $timeBar.BoldButton.IsChecked = $true; Flush-Layout
    if(!$clock.TimeBold) { throw 'Clock time bold is not saved' }
    $timeBar.BoldButton.IsChecked = $false; Flush-Layout
    $clockEditor.FindName('TextEditor').ElementSelector.SelectedIndex = 1; Flush-Layout
    $customDate = $clockEditor.FindName('CustomDateFormatField')
    if($customDate.Visibility -ne 'Collapsed') { throw 'Custom date format is shown for a non-custom date format' }
    if([Newtonsoft.Json.JsonConvert]::SerializeObject($clock) -ne $clockBefore) { throw 'Opening the clock editor modified clock settings' }
    $clock.DateFormat = [LandingPage.Settings.ClockDateFormat]::Custom; Flush-Layout
    if($customDate.Visibility -ne 'Visible') { throw 'Custom date format is hidden for the custom date format' }
    'PASS: clock editor keeps time/date behind the selector and shows custom date format only when chosen.'

    # Divider: kit sliders keep the named thickness slider and expose opacity with a numeric box.
    $divider = [LandingPage.Settings.DividerWidgetSettings]::new(); $divider.Decoration = [LandingPage.Settings.DividerDecoration]::Circles; $divider.LineStyle = [LandingPage.Settings.DividerLineStyle]::Custom; $divider.ConnectEnds = $true
    $dividerEditor = [LandingPage.Views.Settings.DividerWidgetSettingsView]::new(); $dividerEditor.DataContext = $divider
    $dividerHost = Host-Editor $dividerEditor 520
    foreach($expander in @(Get-Descendants $dividerEditor | Where-Object { $_ -is [Windows.Controls.Expander] })) { $expander.IsExpanded = $true }; Flush-Layout
    $dividerBefore = [Newtonsoft.Json.JsonConvert]::SerializeObject($divider)
    $dividerOpacity = Find-Named $dividerEditor 'OpacitySlider'
    if(!$dividerOpacity -or $dividerOpacity.NumberBox.Value -ne $divider.LineOpacity) { throw 'Divider opacity is not a labeled slider with a numeric box' }
    $dividerEditor.FindName('ThicknessSlider').Value = 4.5; Flush-Layout
    if($divider.LineThickness -ne 4.5) { throw 'Divider thickness slider no longer updates the setting' }
    $divider.LineThickness = [Newtonsoft.Json.JsonConvert]::DeserializeObject($dividerBefore,[LandingPage.Settings.DividerWidgetSettings]).LineThickness; Flush-Layout
    if([Newtonsoft.Json.JsonConvert]::SerializeObject($divider) -ne $dividerBefore) { throw 'Opening the divider editor modified divider settings' }
    'PASS: divider editor uses kit sliders, keeps named controls and leaves settings untouched when opened.'

    # Shortcut: application entry shows all path rows; label formatting uses the shared bar.
    $shortcut = [LandingPage.Settings.ShortcutWidgetSettings]::new(); $app1 = [LandingPage.Settings.ShortcutEntry]::new(); $app1.Kind = [LandingPage.Settings.ShortcutKind]::Application; $shortcut.Items.Add($app1)
    $shortcutEditor = [LandingPage.Views.Settings.ShortcutWidgetSettingsView]::new(); $shortcutEditor.DataContext = $shortcut
    $shortcutHost = Host-Editor $shortcutEditor 520
    $shortcutEditor.FindName('EntrySelector').SelectedIndex = 0
    foreach($expander in @(Get-Descendants $shortcutEditor | Where-Object { $_ -is [Windows.Controls.Expander] })) { $expander.IsExpanded = $true }; Flush-Layout
    $shortcutBefore = [Newtonsoft.Json.JsonConvert]::SerializeObject($shortcut)
    if($shortcutEditor.FindName('ApplicationFields').Visibility -ne 'Visible' -or $shortcutEditor.FindName('TargetFields').Visibility -ne 'Visible' -or $shortcutEditor.FindName('GameFields').Visibility -ne 'Collapsed') { throw 'Shortcut fields do not follow the application entry type' }
    $labelBar = Find-Named $shortcutEditor 'LabelFormatBar'
    $labelBar.BoldButton.IsChecked = !$shortcut.Bold; Flush-Layout
    if($shortcut.Bold -ne $labelBar.BoldButton.IsChecked) { throw 'Shortcut label format bar does not save bold' }
    $labelBar.BoldButton.IsChecked = !$labelBar.BoldButton.IsChecked; Flush-Layout
    if([Newtonsoft.Json.JsonConvert]::SerializeObject($shortcut) -ne $shortcutBefore) { throw 'Opening the shortcut editor modified shortcut settings' }
    'PASS: shortcut editor shows the fields for the entry type and saves label formatting.'

    function Expand-All($editor) { for($pass = 0; $pass -lt 4; $pass++) { foreach($expander in @(Get-Descendants $editor | Where-Object { $_ -is [Windows.Controls.Expander] })) { $expander.IsExpanded = $true }; Flush-Layout } }

    # Toolbar: default items/groups render with paired fields; opening does not change settings.
    $toolbarSettings = [LandingPage.Settings.ToolbarWidgetSettings]::new(); $toolbarBefore = [Newtonsoft.Json.JsonConvert]::SerializeObject($toolbarSettings)
    $toolbarEditor = [LandingPage.Views.Settings.ToolbarSettingsView]::new(); $toolbarEditor.DataContext = $toolbarSettings
    $toolbarHost = Host-Editor $toolbarEditor 520; $toolbarEditor.FindName('ToolbarTabs').ShowPage('Items'); Flush-Layout
    if($toolbarEditor.FindName('GroupItemsList').Items.Count -lt 1 -or !$toolbarEditor.FindName('OptionPicker')) { throw 'Toolbar editor lost its item list or option picker' }
    $toolbarEditor.FindName('ToolbarTabs').ShowPage('Groups'); Flush-Layout
    $groupOpacity = @(Get-Descendants $toolbarEditor | Where-Object { $_ -is [LandingPage.Controls.SettingsSlider] -and $_.Label -eq 'Background opacity' })
    if(!$groupOpacity.Count -or $groupOpacity[0].NumberBox.Value -ne $toolbarSettings.Groups[0].BackgroundOpacity) { throw 'Toolbar group opacity slider inside the group template does not show the saved value' }
    # Inside a DataTemplate the binding is a template value; inner write-backs must not replace it.
    $groupOpacity[0].Slider.Value = 0.25; Flush-Layout
    if([Math]::Abs($toolbarSettings.Groups[0].BackgroundOpacity - 0.25) -gt 0.001 -or ![Windows.Data.BindingOperations]::GetBindingExpression($groupOpacity[0],[LandingPage.Controls.SettingsSlider]::ValueProperty)) { throw 'Templated settings slider lost its binding to the group opacity' }
    $toolbarSettings.Groups[0].BackgroundOpacity = 0.6; Flush-Layout
    if([Math]::Abs($groupOpacity[0].NumberBox.Value - 0.6) -gt 0.001) { throw 'Templated settings slider does not follow group opacity changes' }
    if([Newtonsoft.Json.JsonConvert]::SerializeObject($toolbarSettings) -ne $toolbarBefore) { throw 'Opening the toolbar editor modified toolbar settings' }
    'PASS: toolbar editor keeps its item list, picker and group opacity slider and leaves settings untouched when opened.'

    # Library statistics and charts: former bare sliders gain numeric boxes; rotation stays a real slider.
    $statsSettings = [LandingPage.Settings.LibraryStatisticsSettings]::new()
    $statsEditor = [LandingPage.Views.Settings.LibraryStatisticsSettingsView]::new(); $statsEditor.DataContext = $statsSettings
    $statsHost = Host-Editor $statsEditor 520; $statsEditor.ShowPage('TextPage'); Expand-All $statsEditor
    $statsBefore = [Newtonsoft.Json.JsonConvert]::SerializeObject($statsSettings)
    $valueOpacity = @(Get-Descendants $statsEditor | Where-Object { $_ -is [LandingPage.Controls.SettingsSlider] -and $_.Label -eq 'Value opacity' })
    if(!$valueOpacity.Count) { throw 'Statistic value opacity is not a labeled slider with a numeric box' }
    $valueOpacity[0].Slider.Value = 0.5; Flush-Layout
    if([Math]::Abs($statsSettings.ValueOpacity - 0.5) -gt 0.001) { throw 'Statistic value opacity slider does not update the setting' }
    $valueOpacity[0].Slider.Value = [Newtonsoft.Json.JsonConvert]::DeserializeObject($statsBefore,[LandingPage.Settings.LibraryStatisticsSettings]).ValueOpacity; Flush-Layout
    if(![object]::ReferenceEquals($statsEditor.FindName('LayoutSection').Children[0],$statsEditor.FindName('CounterGridOptions'))) { throw 'Counter grid options are no longer first on the Layout page' }
    # Step 25.4: tabbed pages; every page fits narrow and wide editors, opening changes nothing and the editor reopens on the last page.
    $tabsEditor = [LandingPage.Views.Settings.LibraryStatisticsSettingsView]::new(); $tabsEditor.DataContext = $statsSettings; $tabsHost = Host-Editor $tabsEditor 520
    foreach($page in @('CountersPage','PeriodsPage','AchievementsPage','BreakdownsPage','GoalsPage','LayoutPage','TextPage','ColorsPage')) {
        $tabsEditor.ShowPage($page); Expand-All $tabsEditor
        if($tabsEditor.CurrentPage -ne $page) { throw "Statistics editor did not show $page" }
        $visible = @($tabsEditor.FindName('Pages').Children | Where-Object { $_.Visibility -eq 'Visible' })
        if($visible.Count -eq 0 -or ($visible | Where-Object { -not (($_.Tag -split ' ') -contains $page) })) { throw "Wrong sections visible on $page" }
        foreach($width in @(280,520)) { $tabsHost.Width = $width; Flush-Layout; Assert-Fits $tabsHost ("Library statistics editor $page") }
    }
    foreach($chartTab in @('ChartTab','DataTab','LabelsTab')) { if($tabsEditor.FindName($chartTab).Visibility -ne 'Collapsed') { throw "Statistics editor shows chart tab $chartTab" } }
    # Step 25.4: Layout, Text and Colors are sub-tabs of Look; the main tabs are one row at 520 px.
    $tabsEditor.ShowPage('TextPage'); Flush-Layout
    if(!$tabsEditor.FindName('LookTab').IsChecked -or $tabsEditor.FindName('SubPageTabs').Visibility -ne 'Visible' -or !$tabsEditor.FindName('TextTab').IsChecked) { throw 'Text page is not shown as Look > Text' }
    $tabsEditor.ShowPage('CountersPage'); Flush-Layout
    if($tabsEditor.FindName('SubPageTabs').Visibility -ne 'Collapsed') { throw 'Look sub-tabs stay visible on another page' }
    $tabsEditor.ShowPage('LookPage'); if($tabsEditor.CurrentPage -ne 'TextPage') { throw 'Look tab does not reopen the last sub-page' }
    $tabsHost.Width = 520; Flush-Layout
    $mainTabs = @($tabsEditor.FindName('PageTabs').Child.Children | Where-Object { $_.Visibility -eq 'Visible' })
    if(@($mainTabs | ForEach-Object { [Math]::Round($_.TranslatePoint([Windows.Point]::new(0,0),$tabsEditor).Y) } | Select-Object -Unique).Count -ne 1) { throw 'Statistics main tabs wrap to a second row at 520 px' }
    [void]$view.Content.Children.Remove($tabsHost)
    if([LandingPage.Views.Settings.LibraryStatisticsSettingsView]::new().CurrentPage -ne 'TextPage') { throw 'Statistics editor does not reopen on the last page' }
    [LandingPage.Views.Settings.LibraryStatisticsSettingsView]::new().ShowPage('CountersPage')
    if([Newtonsoft.Json.JsonConvert]::SerializeObject($statsSettings) -ne $statsBefore) { throw 'Opening the statistics pages changed settings' }
    $chartSettings = [LandingPage.Settings.LibraryStatisticsSettings]::new()
    $chartsEditor = [LandingPage.Views.Settings.LibraryStatisticsSettingsView]::new(); $chartsEditor.ChartOnly = $true; $chartsEditor.DataContext = $chartSettings
    $chartsHost = Host-Editor $chartsEditor 520; Expand-All $chartsEditor
    $chartBefore = [Newtonsoft.Json.JsonConvert]::SerializeObject($chartSettings)
    $selectedChart = $chartsEditor.FindName('ExtraChartEditor').Content; Expand-All $selectedChart
    if($selectedChart.FindName('RotationSlider') -isnot [LandingPage.Controls.SettingsSlider]) { throw 'Chart rotation is no longer a slider' }
    if($chartsEditor.FindName('PageTabs').Visibility -ne 'Collapsed') { throw 'The chart list should not show page tabs' }
    foreach($page in @('ChartPage','DataPage','LabelsPage','TextPage','ColorsPage')) {
        $selectedChart.ShowPage($page); Expand-All $selectedChart
        $visible = @($selectedChart.FindName('Pages').Children | Where-Object { $_.Visibility -eq 'Visible' })
        if($selectedChart.CurrentPage -ne $page -or $visible.Count -eq 0) { throw "Chart editor did not show $page" }
        foreach($width in @(280,520)) { $chartsHost.Width = $width; Flush-Layout; Assert-Fits $chartsHost ("Library chart editor $page") }
    }
    foreach($statsTab in @('CountersTab','PeriodsTab','BreakdownsTab','GoalsTab','LayoutTab')) { if($selectedChart.FindName($statsTab).Visibility -ne 'Collapsed') { throw "Chart editor shows statistics tab $statsTab" } }
    # Final UI pass: options appear only where they apply.
    function Shown($element) { $element.IsVisible }
    $selectedChart.ShowPage('ChartPage'); $chartSettings.ChartStyle = 'Bars'; Flush-Layout
    $rotation = $selectedChart.FindName('RotationSlider')
    if((Shown $rotation)) { throw 'Pie rotation is shown for a bar chart' }
    $chartSettings.ChartStyle = 'Pie'; Flush-Layout
    if(!(Shown $rotation) -or (Shown $selectedChart.FindName('ChartGoalInput'))) { throw 'Pie options or reference lines are not switched for a pie chart' }
    $chartSettings.ChartStyle = 'Line'; Flush-Layout
    if(!(Shown $selectedChart.FindName('ChartGoalInput'))) { throw 'Reference lines are hidden for a line chart' }
    $selectedChart.ShowPage('DataPage'); $chartSettings.Breakdown = 'AddedOverTime'; Flush-Layout
    if((Shown $selectedChart.FindName('ChartPeriodPanel')) -or (Shown $selectedChart.FindName('ChartGroupPanel'))) { throw 'Period and grouping are shown for a chart over time' }
    $chartSettings.Breakdown = 'Sources'; $chartSettings.ChartPeriod = 'Today'; Flush-Layout
    if(!(Shown $selectedChart.FindName('ChartPeriodPanel')) -or (Shown $selectedChart.FindName('ChartCustomPeriodBox'))) { throw 'Custom period picker should appear only for a custom period' }
    $chartSettings.ChartPeriod = 'Custom'; Flush-Layout
    if(!(Shown $selectedChart.FindName('ChartCustomPeriodBox'))) { throw 'Custom period picker is hidden for a custom period' }
    $chartSettings.ChartStyle = [Newtonsoft.Json.JsonConvert]::DeserializeObject($chartBefore,[LandingPage.Settings.LibraryStatisticsSettings]).ChartStyle; $chartSettings.Breakdown = [Newtonsoft.Json.JsonConvert]::DeserializeObject($chartBefore,[LandingPage.Settings.LibraryStatisticsSettings]).Breakdown; $chartSettings.ChartPeriod = 'AllTime'; Flush-Layout
    $selectedChart.ShowPage('ChartPage')
    if([Newtonsoft.Json.JsonConvert]::SerializeObject($chartSettings) -ne $chartBefore) { throw 'Opening the chart pages changed settings' }
    $chartSliders = @(Get-Descendants $selectedChart | Where-Object { $_ -is [LandingPage.Controls.SettingsSlider] } | ForEach-Object Label)
    foreach($label in @('Segment border width (0 = none)','Doughnut hole size')) { if($chartSliders -notcontains $label) { throw "Chart slider '$label' has no numeric box" } }
    'PASS: library statistics/chart editors use labeled sliders with numeric boxes and keep their named sections.'

    # Featured game: format bars, opacity sliders and templated per-section appearance sliders keep their bindings.
    $featuredSettings = [LandingPage.Settings.FeaturedGameSettings]::new(); $featuredBefore = [Newtonsoft.Json.JsonConvert]::SerializeObject($featuredSettings)
    $featuredEditor = [LandingPage.Views.Settings.FeaturedGameSettingsView]::new(); $featuredEditor.DataContext = $featuredSettings
    $featuredHost = Host-Editor $featuredEditor 520; Expand-All $featuredEditor
    # Step 25.3: tabbed pages; every page fits narrow and wide editors.
    foreach($page in @('GamePage','ContentPage','TextPage','ArtworkPage','SectionsPage','ScrollingPage')) {
        $featuredEditor.ShowPage($page); Expand-All $featuredEditor
        if($featuredEditor.FindName($page).Visibility -ne 'Visible' -or $featuredEditor.CurrentPage -ne $page) { throw "Featured editor did not show $page" }
        foreach($width in @(280,520)) { $featuredHost.Width = $width; Flush-Layout; Assert-Fits $featuredHost ("Featured game editor $page") }
    }
    $featuredHost.Width = 520; $featuredEditor.ShowPage('TextPage'); Flush-Layout
    $featuredEditor.ShowPage('ContentPage'); $featuredEditor.FindName('ContentTabs').ShowPage('Similar games'); Flush-Layout
    $filterCategory = @(Get-Descendants $featuredEditor | Where-Object { $_ -is [Windows.Controls.ComboBox] -and $_.Name -eq 'FilterCategory' -and $_.IsVisible })[0]
    if (!$filterCategory) { throw 'Similar games is missing its filter category picker' }
    $filterCategory.SelectedValue = 'Genres'; Flush-Layout
    $visibleFilters = @(Get-Descendants $featuredEditor | Where-Object { $_ -is [Windows.Controls.ComboBox] -and $_.IsVisible -and $_.Tag -match '\|(Include|Exclude)$' })
    if ((@($visibleFilters | ForEach-Object Tag) -join ',') -ne 'Genres|Include,Genres|Exclude') { throw 'Similar games did not show only the selected filter category' }
    $featuredEditor.ShowPage('SectionsPage'); $featuredEditor.FindName('SectionTabs').ShowPage('Appearance'); Flush-Layout
    $sectionPicker = $featuredEditor.FindName('SectionAppearancePicker')
    if ($sectionPicker.Items.Count -ne ($featuredEditor.DataContext.SectionLayouts.Count + 1)) { throw 'Featured appearance picker is missing shared or individual sections' }
    $sectionPicker.SelectedIndex = 1; Flush-Layout
    if ($featuredEditor.FindName('IndividualSectionStyle').Visibility -ne 'Visible' -or $featuredEditor.FindName('SharedSectionStyle').Visibility -ne 'Collapsed') { throw 'The Featured appearance picker did not switch to the selected section' }
    $featuredEditor.ShowPage('TextPage'); Flush-Layout
    $titleBar = $featuredEditor.FindName('TitleFormatBar')
    if(!$titleBar -or $titleBar.SizeBox.Value -ne $featuredSettings.TitleSize -or $titleBar.BoldButton.Visibility -ne 'Visible') { throw 'Featured title size/style/color is not a format bar bound to the title' }
    $titleBar.BoldButton.IsChecked = $false; Flush-Layout
    if($featuredSettings.TitleBold) { throw 'Featured title bold button is not bound to TitleBold' }
    $featuredSettings.TitleBold = $true; Flush-Layout
    $featuredEditor.ShowPage('SectionsPage'); Expand-All $featuredEditor
    foreach($look in @(Get-Descendants $featuredEditor | Where-Object { $_ -is [LandingPage.Views.Settings.PanelLookEditor] })) { $look.FindName('AppearanceTabs').ShowPage('Frame') }; Flush-Layout
    $sectionSliders = @(Get-Descendants $featuredEditor | Where-Object { $_ -is [LandingPage.Controls.SettingsSlider] -and $_.Label -eq 'Background opacity' })
    $perSection = @($sectionSliders | Where-Object { $_.IsVisible -and $featuredEditor.FindName('IndividualSectionStyle').IsAncestorOf($_) })[0]
    if (!$perSection) { throw 'The selected section appearance opacity slider is missing' }
    $sectionAppearance = $perSection.DataContext; $sectionOpacity = $sectionAppearance.BackgroundOpacity
    $perSection.Slider.Value = 0.33; Flush-Layout
    if([Math]::Abs($sectionAppearance.BackgroundOpacity - 0.33) -gt 0.001 -or ![Windows.Data.BindingOperations]::GetBindingExpression($perSection,[LandingPage.Controls.SettingsSlider]::ValueProperty)) { throw 'Per-section appearance slider inside the section template lost its binding' }
    $sectionAppearance.BackgroundOpacity = $sectionOpacity; Flush-Layout
    if([Newtonsoft.Json.JsonConvert]::SerializeObject($featuredSettings) -ne $featuredBefore) { throw 'Opening the featured game editor modified its settings' }
    'PASS: featured game editor uses format bars and kit sliders; templated section appearance sliders keep their bindings.'

    # Game detail and achievement editors keep their section switching and gain columns.
    $artworkId = @([LandingPage.Models.GameDetailWidgets]::Definitions | Where-Object IsArtwork)[0].Id
    $detailSettings = [LandingPage.Settings.FeaturedGameSettings]::new(); $detailBefore = [Newtonsoft.Json.JsonConvert]::SerializeObject($detailSettings)
    $detailEditor = [LandingPage.Views.Settings.GameDetailSettingsView]::new(); $detailEditor.WidgetId = $artworkId; $detailEditor.DataContext = $detailSettings
    $detailHost = Host-Editor $detailEditor 520; Expand-All $detailEditor
    if($detailEditor.FindName('ArtworkTab').Visibility -ne 'Visible' -or $detailEditor.FindName('ContentTab').Visibility -ne 'Collapsed' -or $detailEditor.CurrentPage -notin @('GamePage','ArtworkPage')) { throw 'Game: Artwork editor shows the wrong tabs' }
    foreach($page in @('GamePage','ArtworkPage')) { $detailEditor.ShowPage($page); Expand-All $detailEditor; foreach($width in @(280,520)) { $detailHost.Width = $width; Flush-Layout; Assert-Fits $detailHost ("Game: Artwork editor $page") } }
    $detailHost.Width = 520
    if($detailEditor.FindName('ArtworkOptions').Visibility -ne 'Visible' -or $detailEditor.FindName('ScoresOptions').Visibility -ne 'Collapsed') { throw 'Game detail editor no longer shows only the artwork widget sections' }
    if(!@(Get-Descendants $detailEditor | Where-Object { $_ -is [LandingPage.Controls.SettingsSlider] -and $_.Label -eq 'Image opacity' }).Count) { throw 'Game detail image opacity is not a slider' }
    $achievementSettings = [LandingPage.Settings.AchievementWidgetSettings]::Create('AchievementProgress'); $achievementBefore = [Newtonsoft.Json.JsonConvert]::SerializeObject($achievementSettings)
    $achievementEditor = [LandingPage.Views.Settings.AchievementWidgetSettingsView]::new(); $achievementEditor.WidgetId = 'AchievementProgress'; $achievementEditor.DataContext = $achievementSettings
    $achievementHost = Host-Editor $achievementEditor 520; Expand-All $achievementEditor
    if(@(Get-Descendants $achievementEditor | Where-Object { $_ -is [LandingPage.Controls.SettingsColumns] -and $_.IsVisible }).Count -lt 2) { throw 'Achievement filters and display options are not in columns' }
    'PASS: game detail and achievement editors keep their widget-specific sections and use columns and sliders.'

    # Step 25.5: every achievement editor page fits at 280 and 520 px and opening it changes nothing.
    [void]$view.Content.Children.Remove($achievementHost)
    foreach($id in @('AchievementProgress','AchievementGoals','GameAchievementList','RecentAchivements')) {
        $pageSettings = [LandingPage.Settings.AchievementWidgetSettings]::Create($id); $pageBefore = [Newtonsoft.Json.JsonConvert]::SerializeObject($pageSettings)
        $pageEditor = [LandingPage.Views.Settings.AchievementWidgetSettingsView]::new(); $pageEditor.WidgetId = $id; $pageEditor.DataContext = $pageSettings
        $pageHost = Host-Editor $pageEditor 520
        foreach($page in @('GamesPage','AchievementsPage','ContentPage','ProgressPage','GoalsPage','LayoutPage','TextPage','ColorsPage','LevelsPage')) {
            $pageEditor.ShowPage($page); if($pageEditor.CurrentPage -ne $page) { continue }; Expand-All $pageEditor
            foreach($width in @(280,520)) { $pageHost.Width = $width; Flush-Layout; Assert-Fits $pageHost ("$id editor $page") }
        }
        if([Newtonsoft.Json.JsonConvert]::SerializeObject($pageSettings) -ne $pageBefore) { throw "Opening the $id editor modified its settings" }
        [void]$view.Content.Children.Remove($pageHost)
    }
    'PASS: achievement editors show tabbed pages that fit at 280 and 520 px and opening them changes nothing.'

    # Step 25.3: every Game: widget editor page fits and opening it does not change the settings.
    foreach($id in @('GameDetailActivity','GameDetailLinks','GameDetailActions','GameDetailSimilar')) {
        $pageSettings = [LandingPage.Models.GameDetailWidgets]::CreateSettings($id); $pageBefore = [Newtonsoft.Json.JsonConvert]::SerializeObject($pageSettings)
        $pageEditor = [LandingPage.Views.Settings.GameDetailSettingsView]::new(); $pageEditor.WidgetId = $id; $pageEditor.DataContext = $pageSettings
        $pageHost = Host-Editor $pageEditor 520
        if($pageEditor.FindName('ArtworkTab').Visibility -ne 'Collapsed' -or $pageEditor.FindName('LookTab').Visibility -ne 'Visible') { throw "$id editor shows the wrong tabs" }
        foreach($page in @('GamePage','ContentPage','LookPage','ScrollingPage')) {
            $pageEditor.ShowPage($page); Expand-All $pageEditor
            foreach($width in @(280,520)) { $pageHost.Width = $width; Flush-Layout; Assert-Fits $pageHost ("$id editor $page") }
        }
        if([Newtonsoft.Json.JsonConvert]::SerializeObject($pageSettings) -ne $pageBefore) { throw "Opening the $id editor modified its settings" }
        [void]$view.Content.Children.Remove($pageHost)
    }
    'PASS: Game: widget editors show their tabs, every page fits at 280 and 520 px and opening them changes nothing.'

    # Most played, shelves and the shared panel appearance section.
    $mostPlayedEditor = [LandingPage.Views.Settings.MostPlayedSettingsView]::new(); $mostPlayedEditor.DataContext = $settingsModel
    $mostPlayedHost = Host-Editor $mostPlayedEditor 520
    if($mostPlayedEditor.FindName('TimeframeRows').Items.Count -ne @([LandingPage.LandingPageSettings].GetProperty('MostPlayedOptions').GetValue($settingsModel.Settings)).Count) { throw 'Most played editor lost its timeframe rows' }
    $shelfSettings = [LandingPage.Settings.ShelvesSettings]::new(); $shelfBefore = [Newtonsoft.Json.JsonConvert]::SerializeObject($shelfSettings)
    $shelvesEditor = [LandingPage.Views.Settings.ShelvesSettingsView]::new(); $shelvesEditor.DataContext = [LandingPage.ViewModels.ShelvesSettingsViewModel]::new($settingsModel,$shelfSettings)
    $shelvesHost = Host-Editor $shelvesEditor 520
    $coverSlider = $shelvesEditor.FindName('MaxCoverWidthSlider')
    if($coverSlider.NumberBox.Value -ne $shelfSettings.MaxCoverWidth) { throw 'Shelf cover width slider does not show the saved width' }
    $coverSlider.Slider.Value = 180; Flush-Layout
    if($shelfSettings.MaxCoverWidth -ne 180) { throw 'Shelf cover width slider does not save the width' }
    $shelfSettings.MaxCoverWidth = [Newtonsoft.Json.JsonConvert]::DeserializeObject($shelfBefore,[LandingPage.Settings.ShelvesSettings]).MaxCoverWidth; Flush-Layout
    $panelNode = [LandingPage.Models.Layout.GridNode]::new(); $panelNode.ViewProperties = [LandingPage.Models.Layout.ViewProperties]::new(); $panelNode.ViewProperties.ViewId = 'TextWidget'
    $panelAppearance = [LandingPage.Views.PanelAppearanceView]::new(); $panelAppearance.DataContext = [LandingPage.ViewModels.Layout.GridNodeViewModel]::new($panelNode)
    $panelHost = Host-Editor $panelAppearance 520; Expand-All $panelAppearance
    $appearanceTabs = $panelAppearance.FindName('LookEditor').FindName('AppearanceTabs')
    $appearanceTabs.ShowPage('Frame'); Flush-Layout
    $panelDimensions = Find-Named $panelAppearance 'PanelDimensionColumns'
    if(!$panelDimensions -or @($panelDimensions.Children | Where-Object { $_ -is [LandingPage.Controls.SettingsSlider] }).Count -ne 4) { throw 'Panel border/radius/padding/spacing are not labeled sliders with numeric boxes' }
    @($panelDimensions.Children)[0].Slider.Value = 3; Flush-Layout
    if($panelNode.ViewProperties.Appearance.BorderWidth -ne 3) { throw 'Panel border width slider does not save the width' }
    if ((@($appearanceTabs.Pages | ForEach-Object Header) -join ',') -ne 'Colors,Frame,Title,Effects') { throw 'Panel appearance subtabs are missing' }
    if((Find-Named $panelAppearance 'AppearanceOptions').IsEnabled) { throw 'Panel appearance options are editable while custom appearance is off' }
    $presetButtons = @((Find-Named $panelAppearance 'AppearancePresets').Children)
    if($presetButtons.Count -ne [LandingPage.Models.Layout.PanelAppearance]::PresetNames.Count) { throw 'Panel appearance presets are not listed' }
    $presetButtons[0].RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent)); Flush-Layout
    if(!$panelNode.ViewProperties.Appearance.Enabled -or !(Find-Named $panelAppearance 'AppearanceOptions').IsEnabled) { throw 'Applying a panel preset did not turn on and unlock custom appearance' }
    $appearanceTabs.ShowPage('Effects'); Flush-Layout
    (Find-Named $panelAppearance 'IdleAnimationSelector').SelectedValue = [LandingPage.Models.Layout.PanelIdleAnimation]::Float; Flush-Layout
    if($panelNode.ViewProperties.Appearance.IdleAnimation -ne 'Float') { throw 'Panel animation selector does not save the animation' }
    $panelNode.ViewProperties.Appearance = [LandingPage.Models.Layout.PanelAppearance]::new(); $panelNode.ViewProperties.Appearance.BorderWidth = 3; Flush-Layout
    'PASS: most played rows, shelf sliders and the shared panel appearance sliders edit their settings.'

    # Transition media (Dashboard transitions > GIF or video during the transition): options appear when enabled,
    # file/folder fields follow the source, sliders edit the settings and opening leaves them unchanged.
    $mediaSettings = [LandingPage.Settings.TransitionMediaSettings]::new(); $mediaSettings.Enabled = $true
    $mediaBefore = [Newtonsoft.Json.JsonConvert]::SerializeObject($mediaSettings)
    $mediaEditor = [LandingPage.Views.Settings.TransitionMediaSettingsView]::new(); $mediaEditor.DataContext = $mediaSettings
    $mediaHost = Host-Editor $mediaEditor 520; Expand-All $mediaEditor
    if([Newtonsoft.Json.JsonConvert]::SerializeObject($mediaSettings) -ne $mediaBefore) { throw 'Opening the transition media editor modified its settings' }
    if($mediaEditor.FindName('MediaOptions').Visibility -ne 'Visible' -or $mediaEditor.FindName('PlacementSelector').SelectedValue -ne [LandingPage.Settings.TransitionMediaPlacement]::RevealedByEffect) { throw 'Transition media editor does not show its options or the saved placement' }
    if($mediaEditor.FindName('FileField').Visibility -ne 'Visible' -or $mediaEditor.FindName('FolderField').Visibility -ne 'Collapsed') { throw 'Transition media editor does not show the file field for a file source' }
    $mediaSettings.Source = [LandingPage.Settings.IntroMediaSource]::RandomFromFolder; Flush-Layout
    if($mediaEditor.FindName('FileField').Visibility -ne 'Collapsed' -or $mediaEditor.FindName('FolderField').Visibility -ne 'Visible') { throw 'Transition media editor does not switch to the folder field' }
    $mediaSettings.Source = [LandingPage.Settings.IntroMediaSource]::File; Flush-Layout
    $fadeSlider = @(Get-Descendants $mediaEditor | Where-Object { $_ -is [LandingPage.Controls.SettingsSlider] -and $_.Label -eq 'Fade in/out (ms)' })
    if(!$fadeSlider.Count) { throw 'Transition media fade is not a labeled slider' }
    $fadeSlider[0].Slider.Value = 500; Flush-Layout
    if($mediaSettings.FadeMs -ne 500) { throw 'Transition media fade slider does not save the value' }
    $mediaSettings.Enabled = $false; Flush-Layout
    if($mediaEditor.FindName('MediaOptions').Visibility -ne 'Collapsed') { throw 'Transition media options stay visible when it is off' }
    $mediaSettings.Enabled = $true; Flush-Layout
    'PASS: transition media editor shows its options when on, follows the media source, edits its sliders and leaves settings untouched when opened.'

    # Shared transition editor (extension settings Transitions tab and Manage dashboard pages), fully expanded.
    $pageTransition = [LandingPage.Settings.PageTransitionSettings]::new(); $pageTransition.Media.Enabled = $true
    $pageTransitionBefore = [Newtonsoft.Json.JsonConvert]::SerializeObject($pageTransition)
    $transitionEditor = [LandingPage.Views.Settings.TransitionSettingsView]::new(); $transitionEditor.DataContext = $pageTransition
    $transitionEditor.PresetLibrary = [Collections.ObjectModel.ObservableCollection[LandingPage.Models.DashboardTransitionPreset]]::new()
    $transitionHost = Host-Editor $transitionEditor 520; Expand-All $transitionEditor
    if([Newtonsoft.Json.JsonConvert]::SerializeObject($pageTransition) -ne $pageTransitionBefore) { throw 'Opening the transition editor modified its settings' }
    $pageTransition.Custom.Name = 'Layout preset'
    $transitionEditor.GetType().GetMethod('SaveTransitionPreset_Click',[Reflection.BindingFlags]'Instance,NonPublic').Invoke($transitionEditor,@($null,[Windows.RoutedEventArgs]::new())) | Out-Null
    if($transitionEditor.PresetLibrary.Count -ne 1 -or [object]::ReferenceEquals($transitionEditor.PresetLibrary[0],$pageTransition.Custom)) { throw 'Transition editor did not save an independent preset into its library' }
    if($transitionEditor.FindName('PreviewArea').Visibility -ne 'Collapsed') { throw 'The dashboard page manager editor must not show the preview box' }
    $transitionEditor.PreviewInBox = $true; Flush-Layout
    if($transitionEditor.FindName('PreviewArea').Visibility -ne 'Visible' -or $transitionEditor.FindName('StopPreviewButton').Visibility -ne 'Visible') { throw 'Transition editor does not show its preview box' }
    'PASS: transition editor saves presets into the shared library, switches to a preview box where there is no dashboard, and leaves settings untouched when opened.'

    # Step 25.2: tabbed shelf editor, widget shelf options and Most Played rows.
    $shelfProps = [LandingPage.Models.ShelveProperties]::new(); $shelfWidget = [LandingPage.Settings.ShelvesSettings]::new()
    $shelfModel = [LandingPage.ViewModels.ShelveViewModel].GetConstructors()[0].Invoke([object[]]@($shelfProps,$shelfWidget,$api,[Collections.ObjectModel.ObservableCollection[LandingPage.ViewModels.ShelveViewModel]]::new(),$null))
    $shelfPropsBefore = [Newtonsoft.Json.JsonConvert]::SerializeObject($shelfProps)
    $shelfEditor = [LandingPage.Views.Settings.ShelfEditorView]::new(); $shelfEditor.DataContext = $shelfModel
    # Step 25.5: the shelf's achievement progress uses the shared progress look editor (Bar and Ring sections, copy buttons).
    if ($shelfEditor.FindName('AchievementLookEditor') -isnot [LandingPage.Views.Settings.ProgressLookEditor]) { throw 'The shelf editor does not use the shared progress look editor' }
    $shelfEditorHost = Host-Editor $shelfEditor 520
    foreach($page in 'GamesPage','FiltersPage','RulesPage','LookPage','HoverPage','PopupPage') {
        $shelfEditor.ShowPage($page); Expand-All $shelfEditor
        foreach($other in 'GamesPage','FiltersPage','RulesPage','LookPage','HoverPage','PopupPage') { if(($shelfEditor.FindName($other).Visibility -eq 'Visible') -ne ($other -eq $page)) { throw "Shelf editor shows $other on the $page tab" } }
        foreach($width in @(280,520)) { $shelfEditorHost.Width = $width; Flush-Layout; Assert-Fits $shelfEditorHost ("Shelf editor $page") }
    }
    if([Newtonsoft.Json.JsonConvert]::SerializeObject($shelfProps) -ne $shelfPropsBefore) { throw 'Opening every shelf editor page modified the shelf' }
    # Step 25.12 (owner request): the popup settings are in the shelf's own window too, on its Popup tab: the widget's popup
    # until the shelf gets its own copy.
    $shelfEditor.ShowPage('PopupPage'); Flush-Layout; $popupEditor = $shelfEditor.FindName('PopupEditor')
    if($shelfEditor.FindName('PopupPage').Children[0] -ne $shelfEditor.FindName('ShowPopupBox')) { throw 'The popup on/off switch must be the first setting of the Popup tab' }
    if(!([object]::ReferenceEquals($popupEditor.DataContext,$shelfWidget.Popup)) -or $shelfEditor.FindName('WidgetPopupHint').Visibility -ne 'Visible') { throw 'The shelf Popup tab does not edit the widget''s popup' }
    $shelfEditor.FindName('OwnPopupBox').IsChecked = $true; Flush-Layout
    if($shelfProps.PopupOverride -eq $null -or !([object]::ReferenceEquals($popupEditor.DataContext,$shelfProps.PopupOverride)) -or $shelfEditor.FindName('OwnPopupHint').Visibility -ne 'Visible') { throw 'Own popup settings are not edited on the shelf Popup tab' }
    foreach($width in @(280,520)) { $shelfEditorHost.Width = $width; Flush-Layout; Assert-Fits $shelfEditorHost 'Shelf editor Popup' }
    $shelfEditor.FindName('OwnPopupBox').IsChecked = $false; Flush-Layout; if($shelfProps.PopupOverride -ne $null) { throw 'Own popup settings were not turned off' }
    $shelfEditor.ShowPage('HoverPage'); Flush-Layout
    if($shelfEditor.FindName('CustomHoverSection').Visibility -ne 'Collapsed' -or $shelfEditor.FindName('CustomizeHoverButton').Visibility -ne 'Visible') { throw 'Custom effect section shows for a built-in effect' }
    $shelfEditor.FindName('CustomizeHoverButton').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent)); Expand-All $shelfEditor
    if($shelfProps.HoverEffect -ne [LandingPage.Models.ShelfHoverEffect]::Custom -or $shelfEditor.FindName('CustomHoverSection').Visibility -ne 'Visible' -or $shelfEditor.FindName('CustomizeHoverButton').Visibility -ne 'Collapsed') { throw 'Customize this effect did not open the Custom effect fields' }
    foreach($width in @(280,520)) { $shelfEditorHost.Width = $width; Flush-Layout; Assert-Fits $shelfEditorHost 'Shelf editor Custom effect' }
    $shelfEditor.FindName('CustomScaleSlider').Slider.Value = 1.4; $shelfEditor.FindName('CustomLoopBox').SelectedIndex = 3; Flush-Layout
    if($shelfProps.HoverCustomScale -ne 1.4 -or $shelfProps.HoverCustomLoop -ne [LandingPage.Models.ShelfHoverLoop]::Sway) { throw 'Custom effect fields do not edit the shelf' }
    $animationsField = [LandingPage.Views.Settings.ShelfEditorView].GetField('WindowsAnimationsEnabled',[Reflection.BindingFlags]'Static,NonPublic')
    $realAnimations = $animationsField.GetValue($null)
    try {
        $animationsField.SetValue($null,[Func[bool]]{ $false }); $shelfEditor.UpdateAnimationsNotice(); Flush-Layout
        if($shelfEditor.FindName('AnimationsOffNotice').Visibility -ne 'Visible') { throw 'No notice when Windows animations are off' }
        $shelfEditor.FindName('PlayAnimationsAnywayButton').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent)); Flush-Layout
        if($shelfProps.HoverRespectWindowsAnimations -or $shelfEditor.FindName('AnimationsOffNotice').Visibility -ne 'Collapsed') { throw 'Play hover animations anyway did not turn off the preference' }
        $animationsField.SetValue($null,[Func[bool]]{ $true }); $shelfProps.HoverRespectWindowsAnimations = $true; $shelfEditor.UpdateAnimationsNotice()
        if($shelfEditor.FindName('AnimationsOffNotice').Visibility -ne 'Collapsed') { throw 'Notice shows while Windows animations are on' }
    } finally { $animationsField.SetValue($null,$realAnimations) }
    $shelfProps.ResetHoverAppearance(); $shelfPropsBefore = [Newtonsoft.Json.JsonConvert]::SerializeObject($shelfProps)
    $shelfEditor.FindName('LookTab').IsChecked = $true; Flush-Layout
    if($shelfEditor.CurrentPage -ne 'LookPage' -or $shelfEditor.FindName('LookPage').Visibility -ne 'Visible') { throw 'Shelf editor tab buttons do not switch pages' }
    $shelfEditor.FindName('CustomCoverWidthBox').IsChecked = $true; $shelfEditor.FindName('CoverWidthSlider').Slider.Value = 220; Flush-Layout
    if(!$shelfProps.UseCustomCoverWidth -or $shelfProps.CoverWidth -ne 220 -or $shelfModel.CoverWidth -ne 220) { throw 'Own cover width does not reach the shelf' }
    $shelfProps.UseCustomCoverWidth = $false; $shelfWidget.MaxCoverWidth = 175
    if($shelfModel.CoverWidth -ne 175) { throw 'Shelf without its own width does not follow the widget width' }
    $shelfEditor.ShowPage('GamesPage')
    $shelfEditor.FindName('SecondarySortBox').IsChecked = $true; $shelfEditor.FindName('ThenByBox').SelectedItem = [LandingPage.Models.SortingField]::PlayCount
    $shelfEditor.FindName('SortOrderBox').SelectedIndex = 1
    if(!$shelfProps.UseSecondarySort -or $shelfProps.ThenBy -ne [LandingPage.Models.SortingField]::PlayCount -or $shelfProps.Order -ne [LandingPage.Models.Order]::Descending) { throw 'Sorting controls do not edit the shelf' }
    if(@($shelfEditor.FindName('GroupByBox').Items) -notcontains [LandingPage.Models.GroupingField]::ReleaseYear) { throw 'New groupings are not offered' }
    $reopened = [LandingPage.Views.Settings.ShelfEditorView]::new(); $reopened.DataContext = $shelfModel; $reopenedHost = Host-Editor $reopened 400
    if($reopened.CurrentPage -ne 'GamesPage') { throw 'Shelf editor does not reopen on the last page used' }
    [void]$view.Content.Children.Remove($reopenedHost); [void]$view.Content.Children.Remove($shelfEditorHost)
    $widgetShelves = [LandingPage.Settings.ShelvesSettings]::new()
    $widgetEditor = [LandingPage.Views.Settings.ShelvesSettingsView]::new(); $widgetEditor.DataContext = [LandingPage.ViewModels.ShelvesSettingsViewModel]::new($settingsModel,$widgetShelves)
    $widgetHost = Host-Editor $widgetEditor 520
    # Step 25.12 (owner request): tabs instead of a collapsible section.
    $widgetTabs = $widgetEditor.FindName('WidgetTabs'); if((@($widgetTabs.Pages | ForEach-Object Header) -join ',') -ne 'Layout,Covers' -or $widgetEditor.FindName('PopupEditor') -or $widgetEditor.FindName('SelectedShelfEditor')) { throw 'The shelf widget editor must only have the widget-wide tabs (shelves and popup are in each shelf''s window)' }
    if(@(Get-Descendants $widgetEditor | Where-Object { $_ -is [Windows.Controls.Expander] }).Count) { throw 'The shelf widget editor still has collapsible sections' }
    $widgetTabs.ShowPage('Layout'); Flush-Layout
    $widgetEditor.FindName('ShelfAlignmentBox').SelectedIndex = 1; $widgetEditor.FindName('ShelfSpacingSlider').Slider.Value = 12; Flush-Layout
    if($widgetShelves.ShelfAlignment -ne [Windows.VerticalAlignment]::Top -or $widgetShelves.ShelfSpacing -ne 12) { throw 'Shelf placement and spacing are not saved' }
    foreach($width in @(260,520)) { $widgetHost.Width = $width; Flush-Layout; Assert-Fits $widgetHost 'Shelf widget editor' }
    [void]$view.Content.Children.Remove($widgetHost)
    $mostPlayedRows = [LandingPage.LandingPageSettings].GetProperty('MostPlayedOptions').GetValue($settingsModel.Settings)
    $rowsBefore = $mostPlayedRows.Count
    $mostPlayedEditor.GetType().GetMethod('AddTimeframe_Click',[Reflection.BindingFlags]'Instance,NonPublic').Invoke($mostPlayedEditor,@($null,[Windows.RoutedEventArgs]::new())) | Out-Null; Flush-Layout
    if($mostPlayedRows.Count -ne $rowsBefore + 1 -or $mostPlayedEditor.FindName('TimeframeRows').Items.Count -ne $mostPlayedRows.Count) { throw 'Add timeframe did not add a row' }
    $added = $mostPlayedRows[$mostPlayedRows.Count - 1]
    if($added.Timeframe -eq [LandingPage.Models.GameActivity.Timeframe]::None) { throw 'Add timeframe added an empty row' }
    $removeButton = [Windows.Controls.Button]::new(); $removeButton.DataContext = $added
    $mostPlayedEditor.GetType().GetMethod('RemoveTimeframe_Click',[Reflection.BindingFlags]'Instance,NonPublic').Invoke($mostPlayedEditor,@($removeButton,[Windows.RoutedEventArgs]::new())) | Out-Null
    if($mostPlayedRows.Count -ne $rowsBefore) { throw 'Remove timeframe did not remove the row' }
    foreach($width in @(260,520)) { $mostPlayedHost.Width = $width; Flush-Layout; Assert-Fits $mostPlayedHost 'Most played editor' }
    'PASS: tabbed shelf editor pages fit and switch, own cover width, sorting and groupings, widget shelf placement/spacing, Most Played add/remove rows.'

    # Step 25.2 second pass: clicks, empty shelf, cover look, copy/reset look, hover-only editor and the Most Played pages.
    $lookProps = [LandingPage.Models.ShelveProperties]::new(); $lookProps.Name = 'Look'; $lookOther = [LandingPage.Models.ShelveProperties]::new(); $lookOther.Name = 'Other'
    $lookList = [Collections.ObjectModel.ObservableCollection[LandingPage.ViewModels.ShelveViewModel]]::new()
    $lookModel = [LandingPage.ViewModels.ShelveViewModel].GetConstructors()[0].Invoke([object[]]@($lookProps,[LandingPage.Settings.ShelvesSettings]::new(),$api,$lookList,$null))
    $lookEditor = [LandingPage.Views.Settings.ShelfEditorView]::new(); $lookEditor.DataContext = $lookModel; $lookHost = Host-Editor $lookEditor 400
    $lookEditor.ShowPage('GamesPage'); Flush-Layout
    # No library is loaded here, so a query would fail: writing back unchanged values (as opening the editor does) must not query.
    $lookProps.NumberOfGames = $lookProps.NumberOfGames; $lookProps.MinimumPlaytimeHours = $lookProps.MinimumPlaytimeHours; Flush-Layout
    $lookEditor.FindName('ClickActionBox').SelectedItem = [LandingPage.Models.GameClickAction]::Play; $lookEditor.FindName('DoubleClickActionBox').SelectedItem = [LandingPage.Models.GameClickAction]::Nothing
    if ($lookProps.ClickAction -ne [LandingPage.Models.GameClickAction]::Play -or $lookProps.DoubleClickAction -ne [LandingPage.Models.GameClickAction]::Nothing) { throw 'Click actions do not edit the shelf' }
    $messageField = [Windows.Media.VisualTreeHelper]::GetParent($lookEditor.FindName('EmptyShelfMessageBox'))
    while ($messageField -and !($messageField -is [LandingPage.Controls.SettingsField])) { $messageField = [Windows.Media.VisualTreeHelper]::GetParent($messageField) }
    if ($messageField.IsEnabled) { throw 'Empty-shelf message is editable while the shelf shows an empty cover' }
    $lookEditor.FindName('EmptyShelfBox').SelectedItem = [LandingPage.Models.EmptyShelfBehavior]::Message; Flush-Layout
    if ($lookProps.EmptyShelfBehavior -ne [LandingPage.Models.EmptyShelfBehavior]::Message -or !$messageField.IsEnabled) { throw 'Empty-shelf choice does not enable the message' }
    $lookEditor.ShowPage('LookPage'); Expand-All $lookEditor
    $lookEditor.FindName('GameSpacingSlider').Slider.Value = 14; $lookEditor.FindName('CardCornerSlider').Slider.Value = 8
    $lookEditor.FindName('OwnAspectRatioBox').IsChecked = $true; $lookEditor.FindName('AspectRatioSlider').Slider.Value = 1; Flush-Layout
    if ($lookProps.GameSpacing -ne 14 -or $lookProps.CardCornerRadius -ne 8 -or !$lookProps.UseCustomAspectRatio -or $lookProps.CoverAspectRatio -ne 1) { throw 'Cover look sliders do not edit the shelf' }
    $lookEditor.FindName('ShowGameCountBox').IsChecked = $true; $lookEditor.FindName('InfoLabelsBox').IsChecked = $false
    if (!$lookProps.ShowGameCount -or $lookProps.ShowInfoLabels -or $lookModel.ShelfTitle -notmatch '^Look( \(0\))?$') { throw ('Game count and info label boxes, or the shelf title: ' + $lookModel.ShelfTitle) }
    # Owner request (30 Dec): "every shelf" also reaches the Most Played widget, unless its box is off.
    $pluginType = [LandingPage.LandingPageExtension]; $anyMember = [Reflection.BindingFlags]'Instance,Static,Public,NonPublic'; $pluginNow = $pluginType.GetProperty('Instance',$anyMember).GetValue($null); $settingsNow = $pluginType.GetProperty('Settings',$anyMember).GetValue($pluginNow); $mostPlayedLook = [LandingPage.LandingPageSettings].GetProperty('MostPlayedLook').GetValue($settingsNow); if (!$mostPlayedLook) { throw 'No Most Played settings to check' }; $lookBox = $lookEditor.FindName('LookMostPlayedBox'); $lookScope = $lookEditor.FindName('LookScopeBox')
    foreach ($choice in @(0,'Collapsed'),@(3,'Collapsed'),@(2,'Visible'),@(1,'Visible')) { $lookScope.SelectedIndex = $choice[0]; Flush-Layout; if ($lookBox.Visibility -ne $choice[1]) { throw "Also Most Played is $($lookBox.Visibility) for choice $($choice[0])" } }
    $lookEditor.FindName('LookToAllShelvesButton').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
    if ($mostPlayedLook.Shelf.GameSpacing -ne 14 -or $mostPlayedLook.Shelf.CardCornerRadius -ne 8 -or $lookEditor.FindName('LookCopyStatus').Text -notmatch 'Most Played') { throw 'Use this look on every shelf leaves out Most Played' }
    $lookBox.IsChecked = $false; $lookProps.GameSpacing = 20; $lookEditor.FindName('LookToAllShelvesButton').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
    if ($mostPlayedLook.Shelf.GameSpacing -ne 14) { throw 'Use this look on changes Most Played with its box off' }
    $lookBox.IsChecked = $true; $mostPlayedLook.ResetLook()
    $lookEditor.FindName('ResetLookButton').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent)); Flush-Layout
    if ($lookProps.GameSpacing -ne 7 -or $lookProps.UseCustomAspectRatio -or $lookProps.ClickAction -ne [LandingPage.Models.GameClickAction]::OpenInLibrary -or $lookProps.Name -ne 'Look') { throw 'Reset look did not restore the look only' }
    foreach($width in @(280,520)) { $lookHost.Width = $width; Flush-Layout; Assert-Fits $lookHost 'Shelf editor Look page with the new sections' }
    # Step 25.19: the banner stack's options show only for that style.
    $lookEditor.FindName('LookTabs').ShowPage('Layout'); Flush-Layout
    if ($lookEditor.FindName('StackSection').Visibility -ne 'Collapsed') { throw 'Banner stack options show for another style' }
    $lookProps.DisplayStyle = [LandingPage.Models.ShelfDisplayStyle]::CardStack; Flush-Layout
    if ($lookEditor.FindName('StackSection').Visibility -ne 'Visible') { throw 'Banner stack options are missing' }
    $lookEditor.FindName('StackCardsSlider').Slider.Value = 5; $lookEditor.FindName('StackWidthSlider').Slider.Value = 700; $lookEditor.FindName('StackAutoSlider').Slider.Value = 8
    if ($lookProps.StackCards -ne 5 -or $lookProps.StackWidth -ne 700 -or $lookProps.StackAutoSeconds -ne 8) { throw 'Banner stack options do not edit the shelf' }
    foreach($width in @(280,520)) { $lookHost.Width = $width; Flush-Layout; Assert-Fits $lookHost 'Shelf editor banner stack options' }
    $lookEditor.FindName('ResetLookButton').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent)); Flush-Layout
    if ($lookProps.StackCards -ne 3 -or $lookProps.DisplayStyle -ne [LandingPage.Models.ShelfDisplayStyle]::CoverRow) { throw 'Reset look keeps the banner stack' }
    if ((@($lookEditor.FindName('HoverScopeBox').Items | Where-Object { $_.Visibility -eq 'Visible' }).Count) -ne 4) { throw 'A shelf cannot copy its style to Most Played' }
    # Step 25.11 (owner request): Look and Hover use sub-tabs; the text shadow sits with the info text, the fade with the info background.
    $lookTabs = $lookEditor.FindName('LookTabs'); $hoverTabs = $lookEditor.FindName('HoverTabs')
    if ((@($lookTabs.Pages | ForEach-Object Header) -join ',') -ne 'Layout,Covers,Shelf name,Info,Info layout,Info text,Info background,Achievements' -or (@($hoverTabs.Pages | ForEach-Object Header) -join ',') -ne 'Effect,Size and movement,Timing,Other games,Glow and shadow') { throw 'The shelf editor sub-tabs are not the expected ones' }
    $infoText = $lookEditor.FindName('InfoTextPage'); $infoBack = $lookEditor.FindName('InfoBackgroundPage')
    if (!$infoText.IsAncestorOf($lookEditor.FindName('InfoShadowBox')) -or !$infoText.IsAncestorOf($lookEditor.FindName('InfoShadowColorPicker')) -or !$infoBack.IsAncestorOf($lookEditor.FindName('InfoGradientBox')) -or !$infoBack.IsAncestorOf($lookEditor.FindName('InfoFadeLengthSlider'))) { throw 'The shadow and fade options are not on the Info text and Info background tabs' }
    $lookEditor.FindName('InfoFadeLengthSlider').Slider.Value = 0.35; Flush-Layout; if ([Math]::Abs($lookProps.MetadataGradientLength - 0.35) -gt .001) { throw 'The fade length slider does not edit the shelf' }
    $lookEditor.ShowPage('LookPage')
    foreach($sub in $lookTabs.Pages) { $lookTabs.ShowPage($sub.Header); Flush-Layout; if ($sub.Visibility -ne 'Visible') { throw "Look sub-tab $($sub.Header) does not open" }; foreach($width in @(280,520)) { $lookHost.Width = $width; Flush-Layout; Assert-Fits $lookHost ('Shelf editor Look > ' + $sub.Header) } }
    $lookEditor.ShowPage('HoverPage')
    foreach($sub in $hoverTabs.Pages) { $hoverTabs.ShowPage($sub.Header); Flush-Layout; foreach($width in @(280,520)) { $lookHost.Width = $width; Flush-Layout; Assert-Fits $lookHost ('Shelf editor Hover > ' + $sub.Header) } }
    $hoverTabs.ShowPage('Effect'); $lookTabs.ShowPage('Layout'); $lookEditor.ShowPage('LookPage')
    # Filters and Rules sub-tabs fit too.
    $filterTabs = $lookEditor.FindName('FilterTabs'); $ruleTabs = $lookEditor.FindName('RulesEditor').FindName('RuleTabs')
    if ((@($filterTabs.Pages | ForEach-Object Header) -join ',') -ne 'Platforms,Genres,Categories,Tags,Features,Completion,Sources') { throw 'The Filters sub-tabs are not the expected ones' }
    $lookEditor.ShowPage('FiltersPage')
    foreach($sub in $filterTabs.Pages) { $filterTabs.ShowPage($sub.Header); Flush-Layout; foreach($width in @(280,520)) { $lookHost.Width = $width; Flush-Layout; Assert-Fits $lookHost ('Shelf editor Filters > ' + $sub.Header) } }
    $lookEditor.ShowPage('RulesPage')
    foreach($sub in $ruleTabs.Pages) { $ruleTabs.ShowPage($sub.Header); Flush-Layout; foreach($width in @(280,520)) { $lookHost.Width = $width; Flush-Layout; Assert-Fits $lookHost ('Shelf editor Rules > ' + $sub.Header) } }
    $filterTabs.ShowPage('Platforms'); $ruleTabs.ShowPage('Activity'); $lookEditor.ShowPage('LookPage')
    [void]$view.Content.Children.Remove($lookHost)
    $hoverOnly = [LandingPage.Views.Settings.ShelfEditorView]::new(); $hoverOnly.HoverOnly = $true; $hoverOnly.DataContext = $lookModel; $hoverOnlyHost = Host-Editor $hoverOnly 400
    if ($hoverOnly.CurrentPage -ne 'HoverPage' -or $hoverOnly.FindName('ShelfActions').Visibility -ne 'Collapsed' -or $hoverOnly.FindName('PageTabs').Visibility -ne 'Collapsed' -or $hoverOnly.FindName('HoverToAllShelvesButton').Visibility -ne 'Visible') { throw 'Hover-only editor shows shelf actions or tabs' }
    [void]$view.Content.Children.Remove($hoverOnlyHost)
    $afterHoverOnly = [LandingPage.Views.Settings.ShelfEditorView]::new(); $afterHoverOnly.DataContext = $lookModel; $afterHost = Host-Editor $afterHoverOnly 400
    if ($afterHoverOnly.CurrentPage -ne 'LookPage') { throw 'The hover-only editor changed the page shelf editors reopen on' }
    [void]$view.Content.Children.Remove($afterHost)
    $mpLook = [LandingPage.LandingPageSettings].GetProperty('MostPlayedLook').GetValue($settingsModel.Settings); $mpLookBefore = [Newtonsoft.Json.JsonConvert]::SerializeObject($mpLook)
    if ($mostPlayedEditor.CurrentPage -ne 'TimeframesPage' -or $mostPlayedEditor.FindName('DisplayPage').Visibility -ne 'Collapsed') { throw 'Most Played editor does not open on its timeframes' }
    $mostPlayedEditor.FindName('DisplayTab').IsChecked = $true; Expand-All $mostPlayedEditor
    if ($mostPlayedEditor.FindName('DisplayPage').Visibility -ne 'Visible' -or $mostPlayedEditor.FindName('TimeframesPage').Visibility -ne 'Collapsed') { throw 'Most Played Look tab does not switch pages' }
    if ([Newtonsoft.Json.JsonConvert]::SerializeObject($mpLook) -ne $mpLookBefore) { throw 'Opening the Most Played Look page changed the settings' }
    foreach($width in @(260,520)) { $mostPlayedHost.Width = $width; Flush-Layout; Assert-Fits $mostPlayedHost 'Most played Look page' }
    $mostPlayedEditor.FindName('ShowRankBox').IsChecked = $true; $mostPlayedEditor.FindName('HeadingAlignmentBox').SelectedIndex = 2; Flush-Layout
    if (!$mpLook.ShowRank -or $mpLook.HeadingAlignment -ne [Windows.HorizontalAlignment]::Right) { throw 'Most Played look controls do not edit the settings' }
    $mostPlayedEditor.FindName('ResetMostPlayedDisplayButton').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
    if ($mpLook.ShowRank) { throw 'Most Played Reset display' }
    # Step 25.19: the shelf editor's pages edit the Most Played shelf options, without what only a shelf has.
    foreach($name in @('Filters','Rules','Look','Popup')) {
        $before = [Newtonsoft.Json.JsonConvert]::SerializeObject($mpLook)
        $mostPlayedEditor.FindName($name + 'Tab').IsChecked = $true; Flush-Layout
        $shelfPages = $mostPlayedEditor.FindName('ShelfEditorHost').Content
        if ($shelfPages.CurrentPage -ne ($name + 'Page') -or $shelfPages.FindName($name + 'Page').Visibility -ne 'Visible' -or $shelfPages.FindName('PageTabs').Visibility -ne 'Collapsed') { throw "Most Played $name page" }
        if (!([object]::ReferenceEquals($shelfPages.DataContext.ShelveProperties, $mpLook.Shelf))) { throw "Most Played $name page edits something else" }
        if ([Newtonsoft.Json.JsonConvert]::SerializeObject($mpLook) -ne $before) { throw "Opening the Most Played $name page changed the settings" }
        foreach($width in @(260,520)) { $mostPlayedHost.Width = $width; Flush-Layout; Assert-Fits $mostPlayedHost "Most played $name page" }
    }
    if ($shelfPages.FindName('OwnPopupBox').Visibility -ne 'Collapsed' -or $null -eq $shelfPages.FindName('PopupEditor').DataContext) { throw 'Most Played popup page' }
    $mostPlayedEditor.FindName('LookTab').IsChecked = $true; Flush-Layout
    if (@($shelfPages.FindName('LookTabs').Tabs | Where-Object { $_.Tag -eq $shelfPages.FindName('ShelfNameSection') })[0].Visibility -ne 'Collapsed' -or (@($shelfPages.FindName('LookScopeBox').Items | Where-Object { $_.Visibility -eq 'Visible' } | ForEach-Object { [string]$_.Tag }) -join ',') -ne 'ThisPage,AllPages') { throw 'Most Played shows shelf-only look options' }
    $shelfPages.FindName('LookTabs').ShowPage('Covers'); $shelfPages.FindName('GameSpacingSlider').Slider.Value = 12; Flush-Layout
    if ($mpLook.Shelf.GameSpacing -ne 12) { throw 'Most Played cover options do not edit the settings' }
    $shelfPages.FindName('ResetLookButton').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
    if ($mpLook.Shelf.GameSpacing -ne 7) { throw 'Most Played Reset look' }
    $mostPlayedEditor.FindName('HoverTab').IsChecked = $true; Flush-Layout
    $mpHoverEditor = $mostPlayedEditor.FindName('ShelfEditorHost').Content
    if (!($mpHoverEditor -is [LandingPage.Views.Settings.ShelfEditorView]) -or !$mpHoverEditor.HoverOnly -or !([object]::ReferenceEquals($mpHoverEditor.DataContext.ShelveProperties, $mpLook.Shelf))) { throw 'Most Played Hover page does not edit the Most Played hover' }
    foreach($width in @(260,520)) { $mostPlayedHost.Width = $width; Flush-Layout; Assert-Fits $mostPlayedHost 'Most played Hover page' }
    $mpHoverEditor.FindName('HoverEffectBox').SelectedValue = [LandingPage.Models.ShelfHoverEffect]::Lift
    if ($mpLook.Shelf.HoverEffect -ne [LandingPage.Models.ShelfHoverEffect]::Lift) { throw 'Most Played hover effect not saved' }
    $mpLook.Shelf.ResetHoverAppearance(); $mostPlayedEditor.FindName('TimeframesTab').IsChecked = $true; Flush-Layout
    if ($null -ne $mostPlayedEditor.FindName('ShelfEditorHost').Content) { throw 'Most Played hover editor stays open on another page' }
    'PASS: shelf clicks, empty-shelf message, cover look, copy and reset look, hover-only editor, Most Played Timeframes/Look/Hover pages.'
    # Info order list: 17 lines, moving the selected one updates the shelf and keeps it selected.
    $orderProps = [LandingPage.Models.ShelveProperties]::new()
    $orderModel = [LandingPage.ViewModels.ShelveViewModel].GetConstructors()[0].Invoke([object[]]@($orderProps,[LandingPage.Settings.ShelvesSettings]::new(),$api,$null,[Collections.ObjectModel.ObservableCollection[LandingPage.Models.GameModel]]::new()))
    $orderEditor = [LandingPage.Views.Settings.ShelfEditorView]::new(); $orderEditor.DataContext = $orderModel; $orderHost = Host-Editor $orderEditor 400
    $orderEditor.ShowPage('LookPage'); Expand-All $orderEditor
    $orderList = $orderEditor.FindName('InfoOrderList')
    if (@($orderList.Items).Count -ne 17 -or "$($orderList.Items[0])" -ne 'Playtime') { throw 'Info order list does not show the lines in order' }
    $orderList.SelectedIndex = 14; $orderEditor.FindName('InfoUpButton').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent)); Flush-Layout
    if ([LandingPage.Models.ShelveProperties]::NormalizeInfoOrder($orderProps.InfoOrder)[13] -ne 'Favorite' -or "$($orderList.SelectedItem)" -ne 'Favorite' -or "$($orderList.Items[13])" -ne 'Favorite') { throw 'Moving an info line up' }
    foreach($width in @(280,520)) { $orderHost.Width = $width; Flush-Layout; Assert-Fits $orderHost 'Shelf editor info order and formats' }
    [void]$view.Content.Children.Remove($orderHost)
    'PASS: info order list shows every line and moves the selected one.'

    # Editors fit narrow and wide settings panels and do not modify settings when shown.
    foreach($pair in @(@($textHost,'Text editor'),@($imageHost,'Image editor'),@($clockHost,'Clock editor'),@($dividerHost,'Divider editor'),@($shortcutHost,'Shortcut editor'),@($toolbarHost,'Toolbar editor'),@($statsHost,'Library statistics editor'),@($chartsHost,'Library charts editor'),@($featuredHost,'Featured game editor'),@($detailHost,'Game detail editor'),@($achievementHost,'Achievement editor'),@($mostPlayedHost,'Most played editor'),@($shelvesHost,'Shelves editor'),@($panelHost,'Panel appearance'),@($mediaHost,'Transition media editor'),@($transitionHost,'Transition editor'))) {
        foreach($width in @(260,520)) { $pair[0].Width = $width; Flush-Layout; Assert-Fits $pair[0] $pair[1] }
    }
    $textEditor.FindName('Tabs').ShowPage('Look'); Flush-Layout; $alignment = Find-Named $textEditor 'AlignmentColumns'
    $textHost.Width = 260; Flush-Layout; if($alignment.ActiveColumns -ne 1) { throw 'Text alignment fields stay side by side in a narrow editor' }
    $textHost.Width = 520; Flush-Layout; if($alignment.ActiveColumns -ne 2) { throw 'Text alignment fields are not side by side in a wide editor' }
    foreach($editorPair in @(@([LandingPage.Views.Settings.TextWidgetSettingsView],[LandingPage.Settings.TextWidgetSettings]),@([LandingPage.Views.Settings.ImageWidgetSettingsView],[LandingPage.Settings.ImageWidgetSettings]))) {
        $fresh = $editorPair[1]::new(); $before = [Newtonsoft.Json.JsonConvert]::SerializeObject($fresh)
        $freshEditor = $editorPair[0]::new(); $freshEditor.DataContext = $fresh; $freshHost = Host-Editor $freshEditor 300
        if([Newtonsoft.Json.JsonConvert]::SerializeObject($fresh) -ne $before) { throw ('Opening '+$editorPair[0].Name+' modified its settings') }
        [void]$view.Content.Children.Remove($freshHost)
    }
    if([Newtonsoft.Json.JsonConvert]::SerializeObject($toolbarSettings) -ne $toolbarBefore) { throw 'Resizing the toolbar editor modified toolbar settings' }
    foreach($check in @(@($featuredSettings,$featuredBefore,'featured game'),@($detailSettings,$detailBefore,'game detail'),@($achievementSettings,$achievementBefore,'achievement'),@($shelfSettings,$shelfBefore,'shelf'))) { if([Newtonsoft.Json.JsonConvert]::SerializeObject($check[0]) -ne $check[1]) { throw ('Opening or resizing the '+$check[2]+' editor modified its settings') } }
    if([Newtonsoft.Json.JsonConvert]::SerializeObject($statsSettings) -ne $statsBefore -or [Newtonsoft.Json.JsonConvert]::SerializeObject($chartSettings) -ne $chartBefore) { throw 'Opening or resizing the library editors modified their settings' }
    foreach($editorHost in @($textHost,$imageHost,$clockHost,$dividerHost,$shortcutHost,$toolbarHost,$statsHost,$chartsHost,$featuredHost,$detailHost,$achievementHost,$mostPlayedHost,$shelvesHost,$panelHost)) { [void]$view.Content.Children.Remove($editorHost) }
    'PASS: every converted editor fits 260px and 520px panels and leaves its settings untouched when opened.'

'@
Invoke-Expression ($prefix + "`n" + $body + "`n" + $cleanup)
