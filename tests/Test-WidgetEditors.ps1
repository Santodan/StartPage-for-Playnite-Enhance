# Run -STA. Step 25.17: every widget's settings window (one place per option, search, reset, shared look editor) and the move of
# the fonts and text colors that were set twice into the Appearance tab. Reuses the dashboard fixture.
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$fixture = Get-Content (Join-Path $PSScriptRoot 'Test-DashboardPages.ps1') -Raw
$marker = '    $window.Show()'
$prefix = $fixture.Substring(0,$fixture.IndexOf($marker)+$marker.Length)
$editorsTestRoot = Split-Path $PSScriptRoot -Parent
$prefix = $prefix.Replace('$root = Split-Path $PSScriptRoot -Parent','$root = $editorsTestRoot')
$cleanup = $fixture.Substring($fixture.LastIndexOf('} finally {'))
$body = @'
    foreach($type in @([Windows.Controls.TextBox],[Windows.Controls.Expander],[Windows.Controls.CheckBox],[Windows.Controls.ComboBox],[Windows.Controls.Button],[Windows.Controls.ListBox])) {
        if(!$app.Resources.Contains($type)) { $app.Resources.Add($type,[Windows.Style]::new($type)) }
    }
    function Flush { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle); $window.UpdateLayout() }
    $hidden = [Reflection.BindingFlags]'NonPublic,Public,Instance'
    function Internal($target,$name) { $target.GetType().GetProperty($name,$hidden).GetValue($target) }
    function Search($target,$text) { [void]$target.GetType().GetMethod('ApplySearch',$hidden).Invoke($target,@($text)) }
    function Json($value) { [Newtonsoft.Json.JsonConvert]::SerializeObject($value) }
    function Load($json,$type) { [Newtonsoft.Json.JsonConvert]::DeserializeObject($json,$type) }
    function Tree($node) { for($i = 0; $i -lt [Windows.Media.VisualTreeHelper]::GetChildrenCount($node); $i++) { $child = [Windows.Media.VisualTreeHelper]::GetChild($node,$i); $child; Tree $child } }
    $propsType = [LandingPage.Models.Layout.ViewProperties]; $lookType = [LandingPage.Models.Layout.PanelAppearance]

    # ---- Saved layouts: fonts and text colors that were in the widget move to Appearance and look the same ----
    $old = Load '{"ViewId":"TextWidget","ShowLabel":true,"TextSettings":{"Text":"Hi","FontFamily":"Consolas","UseCustomColor":true,"Color":"#FF112233"},"Appearance":{"Enabled":false,"FontFamily":"Arial","CustomizeText":true,"TextColor":"#445566","CustomizeIcons":true,"Title":"Kept hidden"}}' $propsType
    $look = $old.Appearance
    if($look.FontFamily -ne 'Consolas' -or !$look.CustomizeText -or $look.TextColor -ne '#FF112233' -or $look.TitleUsesFont) { throw "The Text widget's font or color did not move: $(Json $look)" }
    if($look.CustomizeIcons -or $look.Title -ne '') { throw 'Colors that were not shown (custom panel off) appear after the update' }
    $saved = Json $old
    if($old.TextSettings.UseCustomColor -or (Json $old.TextSettings) -match 'FontFamily|"Color"') { throw 'The moved font or color is still saved in the widget' }
    $again = Load $saved $propsType
    if((Json $again) -ne $saved) { throw 'A moved layout changes when it is loaded again' }
    foreach($case in @(
        @('NotesWidget','"NotesSettings":{"FontFamily":"Georgia","UseCustomColor":true,"Color":"#AABBCC"}','Georgia','#AABBCC'),
        @('ShortcutWidget','"ShortcutSettings":{"LabelFont":"Georgia","CustomTextColor":true,"TextColor":"#AABBCC"}','Georgia','#AABBCC'),
        @('DigitalClock','"ClockSettings":{"FontFamily":"Georgia"}','Georgia',$null),
        @('DividerWidget','"DividerSettings":{"LabelFont":"Georgia"}','Georgia',$null),
        @('MusicNowPlaying','"NowPlayingSettings":{"FontFamily":"Georgia"}','Georgia',$null))) {
        $moved = (Load ('{"ViewId":"'+$case[0]+'",'+$case[1]+'}') $propsType).Appearance
        if($moved.FontFamily -ne $case[2] -or $moved.CustomizeText -ne [bool]$case[3] -or ($case[3] -and $moved.TextColor -ne $case[3])) { throw "$($case[0]): the font or color did not move ($($moved.FontFamily), $($moved.TextColor))" }
    }
    # The settings can come before the id in a file, and an untouched widget must not get a font or a color.
    if((Load '{"ClockSettings":{"FontFamily":"Georgia"},"ViewId":"DigitalClock"}' $propsType).Appearance.FontFamily -ne 'Georgia') { throw 'The move depends on the order in the file' }
    $plain = (Load '{"ViewId":"TextWidget","TextSettings":{"Text":"Hi","Color":"#FF112233"}}' $propsType).Appearance
    if($plain.FontFamily -or $plain.CustomizeText) { throw 'A widget without its own font or color got one' }
    $border = Load '{"Enabled":true,"BorderGradient":true,"GradientAngle":45,"FontFamily":"Arial","CustomizeText":true}' $lookType
    if($border.BorderGradientAngle -ne 45 -or $border.FontFamily -ne 'Arial' -or !$border.CustomizeText -or $border.BorderFill -ne 'LinearGradient') { throw 'A custom panel lost its border angle, font or text color' }
    'PASS: fonts and text colors saved in the widgets move to Appearance once, hidden ones stay hidden, and the layout loads the same again.'

    # ---- Every widget: opens, leaves its settings alone, has one reset button, finds its options ----
    $ids = @($plugin.GetAvailableStartPageViews().Views | ForEach-Object ViewId) + 'LibraryChart' | Select-Object -Unique
    $noEditor = @('GameShelves','MostPlayed','WeeklyActivity')
    $opened = 0
    foreach($id in $ids) {
        $node = [LandingPage.Models.Layout.GridNode]::new(); $node.ViewProperties = $propsType::new(); $node.ViewProperties.ViewId = $id; $node.ViewProperties.PluginId = $plugin.Id
        $model = [LandingPage.ViewModels.Layout.GridNodeViewModel]::new($node)
        $editor = [LandingPage.Views.PanelAppearanceView]::new(); $editor.DataContext = $model
        $box = [Windows.Controls.Border]::new(); $box.Width = 520; $box.HorizontalAlignment = 'Left'; $box.Child = $editor
        # Collections some editors fill (sections, buttons) are created when first read.
        $before = $null; [void](Json $node.ViewProperties); [void]$view.Content.Children.Add($box); Flush; $before = Json $node.ViewProperties
        if($id -notin $noEditor) {
            ++$opened
            if(!(Internal $editor 'HasWidgetSettings')) { throw "${id}: no settings in the Widget tab" }
            if($editor.FindName('ResetWidgetButton').Visibility -ne 'Visible') { throw "${id}: no Reset widget settings button" }
            $content = @(Tree $editor.FindName('BuiltInWidgetSettings'))
            if(@($content | Where-Object { $_ -is [Windows.Controls.Button] -and $_.Content -eq 'Reset options' }).Count) { throw "${id}: a second reset button" }
        }
        Search $editor 'hover color'; Flush
        if($id -notin @('MostPlayed') -and $editor.FindName('SearchStatus').Text) { throw "${id}: the search did not find the hover color in Appearance" }
        Search $editor 'zzqx'; if($editor.FindName('SearchStatus').Text -ne 'No match') { throw "${id}: nonsense was found" }
        Search $editor ''
        if((Json $node.ViewProperties) -ne $before) { throw "${id}: opening or searching changed the settings" }
        [void]$view.Content.Children.Remove($box)
    }
    if($opened -lt 30) { throw "Only $opened widget editors were checked" }
    "PASS: $opened widget editors open unchanged, with one reset button and a search that covers both tabs."

    # ---- Reset widget settings: options back to default, what the user put in stays ----
    foreach($id in $ids | Where-Object { $_ -notin $noEditor }) {
        $properties = $propsType::new(); $properties.ViewId = $id
        if(!$properties.ResetWidgetSettings()) { throw "${id}: cannot be reset" }
        $fresh = $propsType::new(); $fresh.ViewId = $id; $fresh.InstanceId = $properties.InstanceId; [void]$fresh.AchievementSettings; [void]$properties.AchievementSettings
        if((Json $properties) -ne (Json $fresh)) { throw "${id}: reset is not the default" }
    }
    $properties = $propsType::new(); $properties.ViewId = 'TextWidget'; $properties.TextSettings.Text = 'Mine'; $properties.TextSettings.FontSize = 60; $properties.Appearance.FontFamily = 'Arial'
    [void]$properties.ResetWidgetSettings()
    if($properties.TextSettings.Text -ne 'Mine' -or $properties.TextSettings.FontSize -eq 60 -or $properties.Appearance.FontFamily -ne 'Arial') { throw 'Text: reset lost the text, kept the size, or touched Appearance' }
    $properties = $propsType::new(); $properties.ViewId = 'NotesWidget'; [void]$properties.NotesSettings.Add('Buy milk'); $properties.NotesSettings.FontSize = 40; [void]$properties.ResetWidgetSettings()
    if($properties.NotesSettings.Items.Count -ne 1 -or $properties.NotesSettings.FontSize -eq 40) { throw 'Notes: reset lost the notes or kept the size' }
    $properties = $propsType::new(); $properties.ViewId = 'ShortcutWidget'; $entry = [LandingPage.Settings.ShortcutEntry]::new(); $entry.Target = 'x'; $properties.ShortcutSettings.Items.Add($entry); $properties.ShortcutSettings.IconSize = 200; [void]$properties.ResetWidgetSettings()
    if($properties.ShortcutSettings.Items.Count -ne 1 -or $properties.ShortcutSettings.IconSize -eq 200) { throw 'Shortcuts: reset lost the shortcuts or kept the size' }
    'PASS: Reset widget settings gives every widget its defaults and keeps text, notes and shortcuts.'

    # ---- The shared look editor ----
    $node = [LandingPage.Models.Layout.GridNode]::new(); $node.ViewProperties = $propsType::new(); $node.ViewProperties.ViewId = 'TextWidget'
    $editor = [LandingPage.Views.PanelAppearanceView]::new(); $editor.DataContext = [LandingPage.ViewModels.Layout.GridNodeViewModel]::new($node)
    $box = [Windows.Controls.Border]::new(); $box.Width = 520; $box.Child = $editor; [void]$view.Content.Children.Add($box); Flush
    $lookEditor = $editor.FindName('LookEditor'); $tabs = $lookEditor.FindName('AppearanceTabs')
    @(Tree $editor.FindName('BuiltInWidgetSettings') | Where-Object { $_ -is [LandingPage.Controls.SettingsTabs] })[0].ShowPage('Look'); Flush
    $link = @(Tree $editor.FindName('BuiltInWidgetSettings') | Where-Object { $_ -is [LandingPage.Controls.AppearanceLink] })[0]
    if(!$link) { throw 'The Text widget has no button to its font and color' }
    $tabs.ShowPage('Effects')
    [void][Windows.Controls.Button].GetMethod('OnClick',[Reflection.BindingFlags]'NonPublic,Instance').Invoke($link,@()); Flush
    if($editor.FindName('AppearanceTabButton').IsChecked -ne $true -or $tabs.CurrentPage -ne 'Colors') { throw 'The button did not open Appearance > Colors' }
    $look = $node.ViewProperties.Appearance
    if($lookEditor.FindName('AppearanceOptions').IsEnabled -or !$lookEditor.FindName('TextColorPicker').IsEnabled -or !$lookEditor.FindName('PanelFontBox').IsEnabled) { throw 'Without the custom panel, text color and font must work and the frame must not' }
    $tabs.ShowPage('Frame'); Flush
    $spacing = @(Tree $lookEditor | Where-Object { $_ -is [LandingPage.Controls.SettingsSlider] -and $_.Label -eq 'Space around the text' })[0]
    $spacing.Slider.Value = 33; Flush; if($node.ViewProperties.TextSettings.Padding -ne 33) { throw 'Space around the text does not save' }
    $look.Enabled = $true; $look.BackgroundFill = 'LinearGradient'; Flush
    $stops = @(Tree $lookEditor.FindName('BackgroundGradientOptions') | Where-Object { $_ -is [LandingPage.Controls.GradientStopsEditor] })[0]
    $stops.Add(); $stops.Add(); Flush
    if($stops.Count -ne 2 -or $look.BackgroundStops -notmatch '@0\.5' -or $look.BackgroundStops -notmatch '@0\.25') { throw "Gradient colors are not added in the widest gap: $($look.BackgroundStops)" }
    $brush = [LandingPage.Controls.PanelAppearanceFrame]::CreateBackground($look); if($brush.GradientStops.Count -ne 4) { throw 'The added colors are not drawn' }
    for($i = 0; $i -lt 10; $i++) { $stops.Add() }; if($stops.Count -ne 6 -or $stops.AddButton.IsEnabled) { throw 'The number of gradient colors is not limited' }
    $look.BackgroundStops = 'bad;#FF0000@0.3;#00FF00@x'; if($look.BackgroundStops -ne '#FFFF0000@0.3' -or $stops.Count -ne 1) { throw 'Invalid gradient colors are not dropped' }
    $look.BorderFill = 'RadialGradient'; $look.BorderStops = '#FFFFFF@0.5'; $brush = [LandingPage.Controls.PanelAppearanceFrame]::CreateBorderBrush($look)
    if($brush -isnot [Windows.Media.RadialGradientBrush] -or $brush.GradientStops.Count -ne 3) { throw 'The radial border is not drawn' }
    $look.TitleFill = 'LinearGradient'; $look.TitleStops = '#FF0000@0.5'; if($look.TitleBrush -isnot [Windows.Media.LinearGradientBrush] -or $look.TitleBrush.GradientStops.Count -ne 3) { throw 'The title gradient is not drawn' }
    $copy = Load (Json $look) $lookType; if((Json $copy) -ne (Json $look)) { throw 'The new look values do not round-trip' }
    $look.Reset(); $default = $lookType::new(); if((Json $look) -ne (Json $default) -or ![object]::ReferenceEquals($look,$node.ViewProperties.Appearance)) { throw 'Reset appearance is not the default' }
    [void]$view.Content.Children.Remove($box)
    $section = [LandingPage.Views.Settings.PanelLookEditor]::new(); $section.Section = $true; $section.DataContext = $lookType::new(); [void]$view.Content.Children.Add($section); Flush
    if($section.FindName('FontOptions').Visibility -ne 'Collapsed' -or $section.FindName('HoverOptions').Visibility -ne 'Collapsed' -or @($section.FindName('AppearanceTabs').Tabs | Where-Object Visibility -eq 'Visible').Count -ne 3) { throw 'A section shows options it does not have' }
    [void]$view.Content.Children.Remove($section)
    'PASS: the look editor links from the widget, edits font and colors without a custom panel, gradients with up to 8 colors, radial borders and title gradients, resets, and hides what sections lack.'

    # ---- The accent and hover colors reach the panel ----
    $frame = [LandingPage.Controls.PanelAppearanceFrame]; $static = [Reflection.BindingFlags]'NonPublic,Static'
    $panel = [Windows.Controls.Border]::new(); $panel.Width = 200; $panel.Height = 100; $child = [Windows.Shapes.Rectangle]::new(); $child.SetResourceReference([Windows.Shapes.Shape]::FillProperty,'GlyphBrush'); $panel.Child = $child
    $look = $lookType::new(); $look.CustomizeAccent = $true; $look.AccentColor = '#FF8800'; $frame::SetAppearance($panel,$look); [void]$view.Content.Children.Add($panel); Flush
    if($child.Fill.Color.ToString() -ne '#FFFF8800') { throw 'The accent color does not reach theme parts without a custom panel' }
    $look.CustomizeAccent = $false; Flush; if($child.Fill -and $child.Fill.Color.ToString() -eq '#FFFF8800') { throw 'Turning the accent off keeps it' }
    $look.Enabled = $true; $look.Background = '#000000'; $look.BackgroundOpacity = 1; $look.HoverFill = $true; $look.HoverFillColor = '#00FF00'; $look.HoverDuration = 40; Flush
    [void]$frame.GetMethod('SimulateHover',$static).Invoke($null,@($panel,$true)); $watch = [Diagnostics.Stopwatch]::StartNew()
    $fill = { $plate = $frame.GetMethod('Plate',$static).Invoke($null,@($panel)); if($plate) { $plate.Background } else { $panel.Background } }
    while((& $fill).Color.G -lt 250 -and $watch.ElapsedMilliseconds -lt 3000) { Flush; Start-Sleep -Milliseconds 10 }
    if((& $fill).Color.G -lt 250) { throw "The hover color is not shown ($((& $fill).Color))" }
    [void]$frame.GetMethod('SimulateHover',$static).Invoke($null,@($panel,$false)); $watch.Restart()
    while((& $fill).Color.G -gt 5 -and $watch.ElapsedMilliseconds -lt 3000) { Flush; Start-Sleep -Milliseconds 10 }
    if((& $fill).Color.G -gt 5) { throw 'The hover color stays' }
    [void]$view.Content.Children.Remove($panel)
    'PASS: accent and hover colors reach the panel and go away again.'

    # ---- One style in every editor file ----
    $source = Join-Path $root 'source/StartPage'
    $files = @(Get-ChildItem (Join-Path $source 'Views/Settings/*.xaml')) + (Get-Item (Join-Path $source 'Views/PanelAppearanceView.xaml'),(Join-Path $source 'LandingPageSettingsView.xaml'))
    foreach($file in $files) {
        $text = [IO.File]::ReadAllText($file.FullName)
        $rules = @(
            @('Content="Reset options"','say what the reset button resets'), @('\((milliseconds|pixels)\)','units are (ms) and (px)'),
            @('Fonts\.SystemFontFamilies','font lists open with FontList.Lazy'), @('Label="(Corners|Rounded corners)"','the label is Corner radius'),
            @('Windows animation preference','the wording is Windows animation setting'), @('<CheckBox [^>]*Content="Italic"','size, bold and italic are a TextFormatBar'), @('<Style TargetType="CheckBox"(?:(?!ContentTemplate|</Style>)[\s\S])*</Style>','long check box labels wrap'), @('<TextBlock [^>]*Text="[^"{]*"[^>]*FontWeight="SemiBold"','headings are SettingsHeading'))
        # The cover shape has a logarithmic slider.
        if($file.Name -ne 'LandingPageSettingsView.xaml') { $rules += ,@('<Slider ','sliders are SettingsSlider') }
        foreach($rule in $rules) { if($text -match $rule[0]) { throw "$($file.Name): $($rule[1]) ('$($Matches[0])')" } }
    }
    $pages = [IO.File]::ReadAllText((Join-Path $source 'Views/StartPageView.xaml'))
    $main = [IO.File]::ReadAllText((Join-Path $source 'LandingPageSettingsView.xaml'))
    foreach($option in @('ShowPageIndicator','WrapPages','RespectWindowsAnimations')) { if($main -match "Settings\.$option\b" -and $pages -match "IsChecked=`"\{Binding [^}]*\b$option\b") { throw "$option is in the extension settings and in the page manager" } }
    "PASS: $($files.Count) editor files use the same labels, units, headings, sliders and reset wording."
'@
Invoke-Expression ($prefix + "`n" + $body + "`n" + $cleanup)
