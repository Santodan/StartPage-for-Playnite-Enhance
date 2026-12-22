# Run -STA. Step 25.13 dashboard themes: the theme catalog (launcher styles, Glass, Material You, Color palette) and its
# readable colors, what a theme sets on panels, toolbars, shelves, the popup, transitions and backgrounds, applying it to
# one page or every page with each part optional, the backup profile, Reset to the previous look (exact values, also
# after a page switch), the page's ThemeKey (older pages load without one) and the theme menu.
# Reuses the in-memory fixture of Test-DashboardPages.
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$fixture = Get-Content (Join-Path $PSScriptRoot 'Test-DashboardPages.ps1') -Raw
$marker = '    $window.Show()'
$prefix = $fixture.Substring(0,$fixture.IndexOf($marker)+$marker.Length)
$themesTestRoot = Split-Path $PSScriptRoot -Parent
$prefix = $prefix.Replace('$root = Split-Path $PSScriptRoot -Parent','$root = $themesTestRoot')
$cleanup = $fixture.Substring($fixture.LastIndexOf('} finally {'))
$body = @'
    foreach($type in @([Windows.Controls.TextBox],[Windows.Controls.Expander],[Windows.Controls.CheckBox],[Windows.Controls.ComboBox],[Windows.Controls.Button],[Windows.Controls.ListBox])) {
        if(!$app.Resources.Contains($type)) { $app.Resources.Add($type,[Windows.Style]::new($type)) }
    }
    function Flush-Layout { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle); $window.UpdateLayout() }
    $colors = [LandingPage.Controls.AdaptiveColors]; $settings = $settingsModel.Settings
    function C($value) { [Windows.Media.ColorConverter]::ConvertFromString($value) }

    # ---- the catalog ----
    $themes = $vm.Themes
    $keys = @($themes | ForEach-Object { $_.Key })
    foreach($key in @('glass','material-you','palette','steam','xbox','playstation','epic','gog','switch','high-contrast','retro-arcade','big-picture')) { if($keys -notcontains $key) { throw "The theme $key is missing" } }
    if($themes.Count -ne 12 -or @($keys | Select-Object -Unique).Count -ne 12) { throw 'Theme keys must be unique' }
    foreach($theme in $themes) {
        foreach($name in @('Page','Page2','Surface','Surface2','Accent','Text','Title','Border')) { [void](C $theme.$name) }
        if([string]::IsNullOrWhiteSpace($theme.Name) -or [string]::IsNullOrWhiteSpace($theme.Description)) { throw "Theme $($theme.Key) has no name or description" }
        if($theme.Kind -eq 'Launcher' -and $colors::Contrast((C $theme.Surface),(C $theme.Text)) -lt 4.5) { throw "Theme $($theme.Key) text is not readable on its panels" }
        if($theme.Group -eq 'Launcher style' -and $theme.Description -notmatch 'Inspired by') { throw "Launcher theme $($theme.Key) must say it is only inspired by the launcher" }
        if(!$theme.PreviewPage -or !$theme.PreviewSurface -or !$theme.PreviewAccent) { throw "Theme $($theme.Key) has no preview" }
    }
    $switchTheme = @($themes | Where-Object Key -eq 'switch')[0]
    if($switchTheme.Light -or $colors::Contrast((C $switchTheme.Page),(C $switchTheme.Text)) -lt 4.5 -or $colors::Contrast((C $switchTheme.Page),(C $switchTheme.Accent)) -lt 3) { throw 'The Switch style must use a readable dark palette' }
    $switchToolbar = [LandingPage.Settings.ToolbarWidgetSettings]::new()
    $switchTheme.ApplyToToolbar($switchToolbar)
    if($colors::Contrast((C $switchToolbar.ButtonTextColor),(C $switchToolbar.HoverColor)) -lt 4.5) { throw 'Switch toolbar hover loses text contrast' }
    $highContrast = @($themes | Where-Object Key -eq 'high-contrast')[0]
    $savedContrast = [LandingPage.Models.DashboardThemes]::MakeCustom($highContrast,'My contrast')
    $contrastToolbar = [LandingPage.Settings.ToolbarWidgetSettings]::new()
    $contrastPopup = [LandingPage.Settings.ShelfPopupSettings]::new()
    $savedContrast.ApplyToToolbar($contrastToolbar)
    $savedContrast.ApplyToPopup($contrastPopup)
    if($savedContrast.SurfaceOpacity -ne 1 -or $savedContrast.Transition -ne 'None' -or $savedContrast.ShelfHover -ne 'None' -or $contrastPopup.Media -ne 'Color' -or $colors::Contrast((C $contrastToolbar.ButtonTextColor),(C $contrastToolbar.HoverColor)) -lt 4.5) { throw 'High Contrast should retain its solid surfaces, readable hover and stationary effects when saved' }
    foreach($palette in [LandingPage.Models.DashboardThemes]::Palettes) {
        $built = [LandingPage.Models.DashboardThemes]::FromPalette($palette.Base,$palette.Accent,$palette.Light)
        if($colors::Contrast((C $built.Surface),(C $built.Text)) -lt 4.5 -or $colors::Contrast((C $built.Surface),(C $built.Accent)) -lt 3 -or $colors::Contrast((C $built.Surface),(C $built.Title)) -lt 4.5) { throw "Palette $($palette.Name) is not readable" }
        if($built.Light -ne $palette.Light) { throw "Palette $($palette.Name) has the wrong tone" }
    }
    $bad = [LandingPage.Models.DashboardThemes]::FromPalette('nope','#202020',$false); if($colors::Contrast((C $bad.Surface),(C $bad.Accent)) -lt 3) { throw 'A dark accent on a dark palette is not lifted to 3:1' }
    'PASS: twelve themes with readable text, previews and palettes that reach 4.5:1 text and 3:1 accents.'

    # ---- what a theme sets ----
    $steam = @($themes | Where-Object Key -eq 'steam')[0]; $glass = @($themes | Where-Object Key -eq 'glass')[0]; $material = @($themes | Where-Object Key -eq 'material-you')[0]
    $look = [LandingPage.Models.Layout.PanelAppearance]::new(); $steam.ApplyToPanel($look)
    if(!$look.Enabled -or $look.Background -ne $steam.Surface -or $look.TextColor -ne $steam.Text -or !$look.CustomizeText -or $look.IconColor -ne $steam.Accent -or $look.CornerRadius -ne 4 -or $look.ColorMode -ne 'Theme') { throw 'A launcher theme does not style the panel' }
    $glass.ApplyToPanel($look); if(!$look.Frosted -or $look.ColorMode -ne 'Readable' -or $look.CustomizeText) { throw 'Glass must give frosted panels with readable text' }
    $material.ApplyToPanel($look); if($look.ColorMode -ne 'MaterialYou' -or $look.CustomizeText) { throw 'Material You must give Material You panels' }
    $toolbar = [LandingPage.Settings.ToolbarWidgetSettings]::new(); $steam.ApplyToToolbar($toolbar)
    if($toolbar.ButtonStyle -ne 'Filled' -or $toolbar.HoverColor -ne $steam.Accent -or !$toolbar.UseButtonTextColor -or $toolbar.ButtonTextColor -ne $steam.Text) { throw 'A theme does not style toolbar buttons' }
    $shelf = [LandingPage.Models.ShelveProperties]::new(); $steam.ApplyToShelf($shelf)
    if($shelf.HoverEffect -ne 'Zoom' -or $shelf.CoverCornerRadius -ne 2 -or !$shelf.CustomizeShelfName -or $shelf.ShelfNameColor -ne $steam.Title -or !$shelf.HoverGlow) { throw 'A theme does not style shelves' }
    $popup = [LandingPage.Settings.ShelfPopupSettings]::new(); $steam.ApplyToPopup($popup)
    if($popup.ThemeBackground -or $popup.BackgroundColor -ne $steam.Surface -or !$popup.TitleUseColor -or $popup.LabelColor -ne $steam.Accent) { throw 'A theme does not style the game popup' }
    $glass.ApplyToPopup($popup); if($popup.Media -ne 'Glass') { throw 'Glass must give a Glass popup' }
    $backgroundLook = [LandingPage.Settings.BackgroundAppearanceSettings]::new(); $steam.ApplyToBackground($backgroundLook)
    if(!$backgroundLook.TintEnabled -or $backgroundLook.TintColor -ne $steam.Page) { throw 'A theme does not tint the background' }
    $glass.ApplyToBackground($backgroundLook); if($backgroundLook.TintEnabled) { throw 'Glass must not tint the background' }
    'PASS: themes style panels, toolbar buttons, shelves, the game popup and the background tint (Glass frosted and readable, Material You palette panels).'

    # ---- a page to restyle ----
    $themePage = [LandingPage.Models.DashboardPages]::Add($settings,'Themes'); $themePage.Layout.Children.Clear()
    function New-Node($viewId) {
        $node = [LandingPage.Models.Layout.GridNode]::new(); $properties = [LandingPage.Models.Layout.ViewProperties]::new()
        $properties.ViewId = $viewId; $properties.PluginId = $plugin.Id; $properties.InstanceId = [guid]::NewGuid(); $node.ViewProperties = $properties; $themePage.Layout.Children.Add($node); $properties
    }
    $textWidget = New-Node 'TextWidget'; $textWidget.Appearance.Background = '#123456'; $textWidget.Appearance.Title = 'Keep my title'
    $toolbarWidget = New-Node 'ToolbarWidget'
    $shelfWidget = New-Node 'GameShelves'
    $shelves = [LandingPage.Settings.ShelvesSettings]::new($settings); $shelves.ShelveProperties.Add([LandingPage.Models.ShelveProperties]::new()); if($null -eq (Get-Setting $settings 'ShelveInstanceSettings')) { Set-Setting $settings 'ShelveInstanceSettings' ([Collections.Generic.Dictionary[guid,LandingPage.Settings.ShelvesSettings]]::new()) }
    (Get-Setting $settings 'ShelveInstanceSettings')[$shelfWidget.InstanceId] = $shelves
    $shelves.ShelveProperties[0].Name = 'My shelf'
    $themePage.Background.Appearance.TintEnabled = $false
    Wait-Task ($vm.SwitchPageAsync($themePage)); Flush-Layout
    if(![object]::ReferenceEquals($vm.SelectedPage,$themePage)) { throw 'Could not open the theme test page' }
    if($null -ne $themePage.ThemeKey -or $vm.CurrentPageThemeName -notmatch 'None') { throw 'A page starts without a theme' }
    $json = [Newtonsoft.Json.JsonConvert]::SerializeObject($themePage); if($json -match 'ThemeKey') { throw 'A page without a theme must not save ThemeKey' }
    $older = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Name":"Old"}',[LandingPage.Models.DashboardPage]); if($null -ne $older.ThemeKey) { throw 'Older pages change their theme' }

    function Page-State { [Newtonsoft.Json.JsonConvert]::SerializeObject(@($themePage.Layout.Enumerate() | ForEach-Object { if($_.ViewProperties) { $_.ViewProperties.Appearance; $_.ViewProperties.ToolbarSettings } })) + [Newtonsoft.Json.JsonConvert]::SerializeObject($shelves.ShelveProperties[0]) + [Newtonsoft.Json.JsonConvert]::SerializeObject($shelves.Popup) + "|" + $themePage.AccentColor + "|" + $themePage.UseOwnTransition + "|" + (Get-Setting $settings 'BackgroundAppearance').TintEnabled + "|" + [Newtonsoft.Json.JsonConvert]::SerializeObject((Get-Setting $settings 'GlobalTransition')) }
    $before = Page-State; $globalBefore = [Newtonsoft.Json.JsonConvert]::SerializeObject((Get-Setting $settings 'GlobalTransition'))
    $profilesBefore = $vm.Profiles.Count

    # ---- apply to this page ----
    $vm.SelectedTheme = $steam
    if(!$vm.ApplyThemeToPageCommand.CanExecute($null)) { throw 'Apply to this page is not available' }
    $changed = $vm.ApplyTheme($steam,$false)
    if($changed -lt 10 -or $vm.Profiles.Count -ne $profilesBefore + 1 -or !$vm.CanUndoLook -or $vm.LookStatus -notmatch 'Steam style theme is on this page') { throw "Applying a theme does not change options, save a backup or report it ($changed)" }
    if($textWidget.Appearance.Background -ne $steam.Surface -or $textWidget.Appearance.Title -ne 'Keep my title') { throw 'The theme does not restyle the panel or loses its title' }
    if($toolbarWidget.ToolbarSettings.ButtonStyle -ne 'Filled' -or $shelves.ShelveProperties[0].HoverEffect -ne 'Zoom' -or $shelves.Popup.BackgroundColor -ne $steam.Surface) { throw 'The theme does not restyle the toolbar, shelf or popup' }
    if($shelves.ShelveProperties[0].Name -ne 'My shelf') { throw 'The theme changes shelf contents' }
    if($themePage.ThemeKey -ne 'steam' -or $vm.CurrentPageThemeName -ne 'Steam style' -or $themePage.AccentColor -ne $steam.Accent) { throw 'The page does not remember its theme or accent' }
    if(!$themePage.UseOwnTransition -or $themePage.Transition.Transition -ne $steam.Transition -or [Newtonsoft.Json.JsonConvert]::SerializeObject((Get-Setting $settings 'GlobalTransition')) -ne $globalBefore) { throw 'On one page the theme must give the page its own transition and keep the global one' }
    if(!(Get-Setting $settings 'BackgroundAppearance').TintEnabled -or (Get-Setting $settings 'BackgroundAppearance').TintColor -ne $steam.Page) { throw 'The theme does not tint the page background' }
    $vm.CaptureCurrentPage(); if(!$themePage.Background.Appearance.TintEnabled) { throw 'The tint is not saved with the page' }
    if($vm.UndoLook() -lt 10 -or $vm.CanUndoLook) { throw 'Reset to the previous look did not restore the options' }
    if((Page-State) -ne $before -or $null -ne $themePage.ThemeKey) { throw 'Reset to the previous look is not exact' }
    'PASS: a theme on this page restyles panels (titles kept), toolbar, shelves (contents kept), popup, its own transition, tint and accent, saves a backup profile, and Reset puts back the exact values.'

    # ---- parts left out, every page, reset after a page switch ----
    $vm.ThemePanels = $false; $vm.ThemeBackground = $false
    [void]$vm.ApplyTheme($glass,$true)
    if($textWidget.Appearance.Background -ne '#123456' -or (Get-Setting $settings 'BackgroundAppearance').TintEnabled) { throw 'Parts left out are changed' }
    if($toolbarWidget.ToolbarSettings.ButtonStyle -ne 'Pill' -or $shelves.Popup.Media -ne 'Glass' -or (Get-Setting $settings 'GlobalTransition').Transition -ne $glass.Transition -or $themePage.UseOwnTransition) { throw 'On every page the theme must change toolbars, shelves and the global transition' }
    if(@($vm.Pages | Where-Object { $_.ThemeKey -ne 'glass' }).Count) { throw 'Every page must remember the theme' }
    $vm.ThemePanels = $true; $vm.ThemeBackground = $true
    Wait-Task ($vm.SwitchPageAsync($pageA)); Flush-Layout
    [void]$vm.UndoLook()
    Wait-Task ($vm.SwitchPageAsync($themePage)); Flush-Layout
    if((Page-State) -ne $before -or @($vm.Pages | Where-Object { $null -ne $_.ThemeKey }).Count) { throw 'Reset after a page switch is not exact' }
    'PASS: parts can be left out; on every page the global transition changes; Reset works after switching pages.'

    # ---- Color palette, Material You and the old looks ----
    $vm.SelectedTheme = @($vm.Themes | Where-Object Key -eq 'palette')[0]
    if(!$vm.IsPaletteThemeSelected) { throw 'The palette options do not show for the Color palette theme' }
    $vm.UsePaletteCommand.Execute([LandingPage.Models.DashboardThemes]::Palettes[6])
    if(!$vm.PaletteLight -or $vm.SelectedTheme.Key -ne 'palette' -or !$vm.SelectedTheme.Light) { throw 'Picking a palette does not rebuild the selected theme' }
    $vm.PaletteAccent = '#00AA55'; if($vm.SelectedTheme.Accent -eq '#2F6FD6' -or $vm.PaletteAccent -ne '#00AA55') { throw 'A chosen accent does not rebuild the theme' }
    $vm.PaletteAccent = 'not a color'; if($vm.PaletteAccent -ne '#00AA55') { throw 'An invalid color replaced the accent' }
    [void]$vm.ApplyTheme($vm.SelectedTheme,$false); if($textWidget.Appearance.Background -ne $vm.SelectedTheme.Surface) { throw 'The Color palette theme was not applied' }
    [void]$vm.UndoLook()
    $vm.SelectedTheme = @($vm.Themes | Where-Object Key -eq 'material-you')[0]; $vm.ThemeMaterialFromBackground = $false; $vm.ThemeMaterialSeed = '#2060E0'
    $seedBefore = Get-Setting $settings 'MaterialSeedColor'
    [void]$vm.ApplyTheme($vm.SelectedTheme,$false)
    if((Get-Setting $settings 'MaterialSeedFromBackground') -or (Get-Setting $settings 'MaterialSeedColor') -ne '#2060E0' -or $textWidget.Appearance.ColorMode -ne 'MaterialYou') { throw 'Material You with a seed color is not applied' }
    [void]$vm.UndoLook(); if((Get-Setting $settings 'MaterialSeedColor') -ne $seedBefore -or !(Get-Setting $settings 'MaterialSeedFromBackground')) { throw 'Reset does not restore the Material You colors' }
    [void]$vm.ApplyTheme($steam,$false); [void]$vm.ApplyLook('Glass',$false); [void]$vm.UndoLook()
    if($textWidget.Appearance.Background -ne $steam.Surface) { throw 'Undo after a panel look must restore the theme panels' }
    [void]$vm.ApplyLook('Card',$false); [void]$vm.UndoLook(); if($vm.CanUndoLook) { throw 'The theme reset stays after a newer look' }
    'PASS: Color palette (presets, chosen colors, invalid colors ignored), Material You with a seed color (reset restores it), and the panel looks share Reset.'

    # ---- editing a theme, my themes: save, update, delete, export, import ----
    $edited = @($vm.Themes | Where-Object Key -eq 'xbox')[0]; $vm.SelectedTheme = $edited
    $script:previewChanged = $false; $handler = [ComponentModel.PropertyChangedEventHandler]{ param($s,$e) if($e.PropertyName -eq 'PreviewSurface') { $script:previewChanged = $true } }
    $edited.add_PropertyChanged($handler); $edited.Surface = '#403020'; $edited.remove_PropertyChanged($handler)
    if(!$script:previewChanged) { throw 'Editing a theme does not refresh its preview' }
    $edited.Accent = 'not a color'; $edited.CornerRadius = 500; $edited.SurfaceOpacity = [double]::NaN; $edited.TransitionMs = -5
    if($edited.Accent -ne '#3BB33B' -or $edited.CornerRadius -ne 40 -or $edited.SurfaceOpacity -ne .92 -or $edited.TransitionMs -ne 0) { throw 'Invalid theme values are not refused or limited' }
    $vm.RestoreTheme(); if($vm.SelectedTheme.Surface -ne '#1F1F1F' -or $vm.SelectedTheme.Key -ne 'xbox' -or $vm.Themes.IndexOf($vm.SelectedTheme) -lt 0) { throw 'Undo my edits does not restore a built-in theme' }
    $vm.SelectedTheme.Surface = '#403020'
    $mineCount = $vm.Themes.Count
    $mine = $vm.SaveThemeAs('')
    $stored = Get-Setting $settings 'CustomDashboardThemes'
    if(!$mine -or !$mine.IsCustom -or $mine.Name -ne 'Xbox style (mine)' -or $mine.Surface -ne '#403020' -or $vm.Themes.Count -ne $mineCount + 1 -or $vm.MyThemes.Count -ne 1 -or $stored.Count -ne 1 -or [object]::ReferenceEquals($stored[0],$mine)) { throw 'Save as my theme does not add an independent saved theme' }
    $again = $vm.SaveThemeAs('Xbox style (mine)'); if($again.Name -ne 'Xbox style (mine) (2)') { throw 'Saved theme names are not unique' }
    [void]$vm.DeleteTheme($again); if($vm.MyThemes.Count -ne 1 -or $stored.Count -ne 1 -or $vm.Themes.Contains($again)) { throw 'Delete does not remove a theme of mine' }
    if($vm.DeleteTheme(@($vm.Themes | Where-Object Key -eq 'steam')[0])) { throw 'A built-in theme can be deleted' }
    $vm.SelectedTheme = $mine; $mine.Accent = '#FF8800'; $mine.Name = 'Copper'
    if($stored[0].Accent -eq '#FF8800') { throw 'Edits change the saved theme before Save changes' }
    if(!$vm.SaveThemeChanges() -or $stored[0].Accent -ne '#FF8800' -or $stored[0].Name -ne 'Copper') { throw 'Save changes does not update my theme' }
    $mine.Accent = '#000000'; $vm.RestoreTheme(); if($vm.SelectedTheme.Accent -ne '#FF8800' -or $vm.MyThemes[0].Accent -ne '#FF8800') { throw 'Undo my edits does not restore my saved theme' }
    $mine = $vm.SelectedTheme
    [void]$vm.ApplyTheme($mine,$false); if($themePage.ThemeKey -ne $mine.Key -or $vm.CurrentPageThemeName -ne 'Copper (my theme)' -or $textWidget.Appearance.Background -ne '#403020') { throw 'A theme of mine is not applied or named on the page' }
    [void]$vm.UndoLook()
    # Export / import.
    $json = $vm.ExportThemes([LandingPage.Models.DashboardTheme[]]@($mine)); if($json -notmatch 'StartPage dashboard themes' -or $json -match 'Preview' -or $json -match 'IsCustom') { throw 'The theme file has the wrong format' }
    if($vm.ImportThemes($json) -ne 1 -or $vm.MyThemes.Count -ne 2 -or $vm.SelectedTheme.Name -ne 'Copper (2)' -or $vm.SelectedTheme.Key -eq $mine.Key -or $vm.SelectedTheme.Accent -ne '#FF8800') { throw 'Import does not add a copy with a new key and a unique name' }
    $single = '{"Name":"Hand made","Surface":"#112233","Accent":"oops","CornerRadius":999,"Kind":"Launcher"}'
    if($vm.ImportThemes($single) -ne 1 -or $vm.SelectedTheme.Surface -ne '#112233' -or $vm.SelectedTheme.Accent -ne '#2196F3' -or $vm.SelectedTheme.CornerRadius -ne 40) { throw 'A hand-made theme is not checked on import' }
    foreach($badFile in @('not json','{"Something":1}','[]','{"Themes":[]}')) {
        $failed = $false; try { [void][LandingPage.Models.DashboardThemes]::Import($badFile) } catch { $failed = $true }
        if(!$failed) { throw "A bad theme file was accepted: $badFile" }
    }
    # Settings: my themes are saved and older configs load without any.
    $round = [Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($settings),[LandingPage.LandingPageSettings])
    $roundThemes = Get-Setting $round 'CustomDashboardThemes'
    if($roundThemes.Count -ne $stored.Count -or $roundThemes[0].Name -ne 'Copper' -or $roundThemes[0].Accent -ne '#FF8800') { throw 'My themes do not survive saving the settings' }
    $older = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"BlurAmount":3}',[LandingPage.LandingPageSettings]); if((Get-Setting $older 'CustomDashboardThemes').Count -ne 0) { throw 'Older settings get themes' }
    $nulled = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"CustomDashboardThemes":null}',[LandingPage.LandingPageSettings]); if($null -eq (Get-Setting $nulled 'CustomDashboardThemes')) { throw 'A missing theme list is not replaced' }
    foreach($theme in @($vm.MyThemes)) { [void]$vm.DeleteTheme($theme) }
    if($stored.Count -ne 0 -or $vm.MyThemes.Count -ne 0 -or $vm.CurrentPageThemeName -match 'Copper') { throw ('Deleting every theme of mine left some: stored ' + $stored.Count + ', shown ' + $vm.MyThemes.Count + ', page ' + $vm.CurrentPageThemeName) }
    'PASS: themes can be edited (preview follows, invalid values refused), restored, saved as my themes (unique names, independent copies), updated, deleted (built-in ones cannot), applied, exported and imported (new keys, checked values, bad files refused), and saved with the settings.'

    # ---- saved look: keep the current look and bring it back exactly ----
    foreach($widgetLook in @($textWidget,$toolbarWidget,$shelfWidget)) { $widgetLook.Appearance.ApplyPreset('Neon') }; $textWidget.Appearance.TitleColor = '#FF00FF'
    $toolbarWidget.ToolbarSettings.ButtonStyle = 'Outlined'; $shelves.ShelveProperties[0].HoverEffect = 'Wave'; $shelves.ShelveProperties[0].CoverCornerRadius = 17
    $shelves.Popup.CornerRadius = 21; $themePage.AccentColor = '#ABCDEF'
    $liveBackground = Get-Setting $settings 'BackgroundAppearance'; $liveBackground.TintEnabled = $true; $liveBackground.TintColor = '#225544'; $liveBackground.TintOpacity = .4
    (Get-Setting $settings 'GlobalTransition').DurationMs = 777
    Set-Setting $settings 'WidgetColorMode' ([LandingPage.Controls.DashboardColorMode]::Readable)
    $myLook = Page-State
    $saved = $vm.SaveCurrentLook('Before themes')
    $stored = Get-Setting $settings 'CustomDashboardThemes'
    if(!$saved.IsSavedLook -or $saved.Name -ne 'Before themes' -or $saved.Group -ne 'Saved look' -or !$vm.MyThemes.Contains($saved) -or @($stored | Where-Object { $_.Key -eq $saved.Key -and $_.Look }).Count -ne 1) { throw 'Save my current look does not add a saved look to My themes' }
    $panelKey = 'panel:' + $themePage.Id + '/' + $textWidget.InstanceId
    if(!$saved.Look.ContainsKey($panelKey) -or $saved.Look[$panelKey].ContainsKey('Title') -or !$saved.Look.ContainsKey('transition:global') -or !$saved.Look.ContainsKey('settings')) { throw 'The saved look misses parts of the dashboard or keeps panel titles' }
    $shelfKey = 'shelf:' + $shelfWidget.InstanceId + '/0'
    if(!$saved.Look.ContainsKey($shelfKey) -or $saved.Look[$shelfKey].ContainsKey('Name') -or $saved.Look[$shelfKey].ContainsKey('NumberOfGames') -or $saved.Look[$shelfKey]['CoverCornerRadius'] -ne 17) { throw 'The saved look keeps shelf contents or misses the shelf look' }
    if($saved.Surface -ne $textWidget.Appearance.Background -or $saved.Page -ne '#225544') { throw 'The saved look preview does not show the current colors' }
    # Try a theme everywhere, change the shelf contents, add a widget, then bring the saved look back (from a saved copy: JSON values).
    [void]$vm.ApplyTheme($steam,$true); Set-Setting $settings 'WidgetColorMode' ([LandingPage.Controls.DashboardColorMode]::Theme)
    if((Page-State) -eq $myLook) { throw 'The theme did not change the look' }
    $shelves.ShelveProperties[0].Name = 'Renamed after saving'
    $later = New-Node 'TextWidget'
    $copy = [Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($saved),[LandingPage.Models.DashboardTheme])
    [void]$vm.ApplyTheme($copy,$true)
    if($shelves.ShelveProperties[0].Name -ne 'Renamed after saving') { throw 'Restoring a look changed shelf contents' }
    if($later.Appearance.Background -ne $saved.Surface) { throw 'A widget added after saving does not get the look colors' }
    if((Get-Setting $settings 'WidgetColorMode') -ne 'Readable') { throw 'Restoring a look does not bring back the widget colors' }
    if($themePage.ThemeKey -ne $saved.Key -or $vm.CurrentPageThemeName -ne 'Before themes (my theme)') { throw 'The page does not show the saved look' }
    $shelves.ShelveProperties[0].Name = 'My shelf'
    $laterNode = @($themePage.Layout.Children | Where-Object { [object]::ReferenceEquals($_.ViewProperties,$later) })[0]; [void]$themePage.Layout.Children.Remove($laterNode)
    if((Page-State) -ne $myLook) { throw 'Restoring the saved look is not exact' }
    'PASS: Save my current look keeps every look option (not titles or shelf contents) as a saved look in My themes; after a theme, applying it puts back the exact look and widget colors, keeps shelf contents, and gives widgets added later its colors.'
    $back = $vm.ImportThemes($vm.ExportThemes([LandingPage.Models.DashboardTheme[]]@($saved)))
    if($back -ne 1 -or !$vm.SelectedTheme.IsSavedLook -or $vm.SelectedTheme.Group -ne 'Saved look' -or $vm.SelectedTheme.Look.Count -ne $saved.Look.Count) { throw 'A saved look does not survive export and import' }
    foreach($theme in @($vm.MyThemes)) { [void]$vm.DeleteTheme($theme) }
    Set-Setting $settings 'WidgetColorMode' ([LandingPage.Controls.DashboardColorMode]::Theme)
    'PASS: a saved look exports and imports with its values.'

    # ---- the menu ----
    $vm.SelectedTheme = $null
    if($vm.ApplyThemeToPageCommand.CanExecute($null)) { throw 'Apply needs a selected theme' }
    $list = $view.FindName('ThemeList'); if(!$list) { throw 'The theme list is missing' }
    if($list.Items.Count -ne 12) { throw 'The theme menu does not list every theme' }
    foreach($name in @('ApplyThemePageButton','ApplyThemeAllButton','UndoLookButton','PaletteThemeOptions','MaterialThemeOptions','ThemeEditor','SaveThemeAsButton','MyThemeList','ImportThemesButton','ExportThemeButton','ExportMyThemesButton','DeleteThemeButton')) { if(!$view.FindName($name)) { throw "The theme menu misses $name" } }
    $tabs = $view.FindName('ThemeTabs'); if((@($tabs.Pages | ForEach-Object Header) -join ',') -ne 'Themes,Dashboard layouts,Customize,What changes,My themes') { throw 'The theme menu is not split into its five tabs' }
    # The wheel: the theme lists have no ScrollViewer of their own, so the wheel scrolls the page manager.
    $manager = $view.FindName('PageManagerTabs'); $manager.ShowPage('Theme'); $tabs.ShowPage('Themes'); Flush-Layout
    function Find-Scroll($node) { for($i = 0; $i -lt [Windows.Media.VisualTreeHelper]::GetChildrenCount($node); ++$i) { $child = [Windows.Media.VisualTreeHelper]::GetChild($node,$i); if($child -is [Windows.Controls.ScrollViewer]) { return $true }; if(Find-Scroll $child) { return $true } }; return $false }
    foreach($name in @('ThemeList','MyThemeList')) { $themeList = $view.FindName($name); [void]$themeList.ApplyTemplate(); if(Find-Scroll $themeList) { throw "$name keeps a ScrollViewer that catches the mouse wheel" } }
    # The page manager and the profiles are in tabs; opening a section on a hidden tab brings its tab forward.
    if((@($manager.Pages | ForEach-Object Header) -join ',') -ne 'This page,Pages,Motion,Theme') { throw 'The page manager is not split into tabs' }
    if((@($view.FindName('ProfileTabs').Pages | ForEach-Object Header) -join ',') -ne 'My profiles,Clean up') { throw 'The profiles are not split into tabs' }
    if(!$view.FindName('SaveCurrentLookButton') -or !$view.FindName('SavedLookNote')) { throw 'The theme tab has no Save my current look' }
    $reveal = $view.FindName('StartupAnimationSection'); $reveal.Open()
    if($manager.CurrentPage -ne 'Motion') { throw 'Opening a section on a hidden tab does not show its tab' }
    if($reveal.Parent.CurrentPage -ne 'Dashboard reveal' -or (@($reveal.Parent.Pages | ForEach-Object Header) -join ',') -ne 'Page transition,Page intro,Dashboard reveal') { throw 'The Motion tab has no sub tabs' }
    $manager.ShowPage('This page')
    'PASS: the page manager (This page, Pages, Motion, Theme) and profiles (My profiles, Clean up) are in tabs that open on a section''s tab; the theme menu has five tabs (Themes, Dashboard layouts, Customize, What changes, My themes), previews, the editor, my themes with import/export/delete, apply and reset, and lists that let the wheel scroll the page manager.'
'@
Invoke-Expression ($prefix + "`n" + $body + "`n" + $cleanup)
