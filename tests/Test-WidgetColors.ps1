# Run -STA. Step 25.7 widget colors and toolbar buttons: readable text over any background, the Material You palette
# (from the background or a seed color, panel surfaces, panel/section color modes, the Material You look) and the toolbar
# button look (styles, colors, per-button color, padding, icon size, hover). Reuses the in-memory fixture of Test-DashboardPages.
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$fixture = Get-Content (Join-Path $PSScriptRoot 'Test-DashboardPages.ps1') -Raw
$marker = '    $window.Show()'
$prefix = $fixture.Substring(0,$fixture.IndexOf($marker)+$marker.Length)
$colorsTestRoot = Split-Path $PSScriptRoot -Parent
$prefix = $prefix.Replace('$root = Split-Path $PSScriptRoot -Parent','$root = $colorsTestRoot')
$cleanup = $fixture.Substring($fixture.LastIndexOf('} finally {'))
$body = @'
    foreach($type in @([Windows.Controls.TextBox],[Windows.Controls.Expander],[Windows.Controls.CheckBox],[Windows.Controls.ComboBox],[Windows.Controls.Button])) {
        if(!$app.Resources.Contains($type)) { $app.Resources.Add($type,[Windows.Style]::new($type)) }
    }
    function Flush-Layout { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle); $window.UpdateLayout() }
    function Pump-For($milliseconds) { $until = [datetime]::UtcNow.AddMilliseconds($milliseconds); do { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::Background); Start-Sleep -Milliseconds 10 } while([datetime]::UtcNow -lt $until) }
    function New-Png($path,[byte]$r,[byte]$g,[byte]$b) {
        $pixels = [byte[]]::new(32*32*4); for($i = 0; $i -lt $pixels.Length; $i += 4) { $pixels[$i] = $b; $pixels[$i+1] = $g; $pixels[$i+2] = $r; $pixels[$i+3] = 255 }
        $bitmap = [Windows.Media.Imaging.BitmapSource]::Create(32,32,96,96,[Windows.Media.PixelFormats]::Bgra32,$null,$pixels,128)
        $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new(); $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
        $stream = [IO.File]::Create($path); try { $encoder.Save($stream) } finally { $stream.Dispose() }; $path
    }
    $colors = [LandingPage.Controls.AdaptiveColors]; $settings = $settingsModel.Settings

    # ---- color math and the Material You palette ----
    if($colors::ReadableText([Windows.Media.Colors]::Black) -ne $colors::LightText -or $colors::ReadableText([Windows.Media.Colors]::White) -ne $colors::DarkText) { throw 'Readable text does not contrast with black/white' }
    foreach($probe in @('#1E1E1E','#F0E6D2','#3060C0','#E0C020','#808080','#204020')) {
        $c = [Windows.Media.ColorConverter]::ConvertFromString($probe); if($colors::Contrast($c,$colors::ReadableText($c)) -lt 4.5) { throw "Readable text on $probe is below 4.5:1" }
    }
    foreach($seed in @('#C03030','#2060E0','#30A050','#808080','#6750A4')) {
        foreach($dark in @($true,$false)) {
            $p = $colors::Material([Windows.Media.ColorConverter]::ConvertFromString($seed),$dark)
            if($p.Dark -ne $dark -or $colors::Contrast($p.Surface,$p.OnSurface) -lt 7 -or $colors::Contrast($p.Surface,$p.Primary) -lt 3) { throw "Material palette from $seed (dark=$dark) is not readable" }
        }
    }
    $redPalette = $colors::Material([Windows.Media.Colors]::Red,$true); $h = 0; $s = 0; $l = 0; $colors::ToHsl($redPalette.Primary,[ref]$h,[ref]$s,[ref]$l)
    if(($h -gt 15 -and $h -lt 345) -or $s -lt .3) { throw 'The Material palette does not keep the seed hue' }
    $mixed = $colors::Over([Windows.Media.Colors]::White,.5,[Windows.Media.Colors]::Black); if([Math]::Abs($mixed.R - 128) -gt 1) { throw 'Color compositing is wrong' }
    'PASS: readable text reaches 4.5:1 on any color; Material You palettes (dark and light) keep the seed hue with 7:1 text and 3:1 accents.'

    # ---- settings: defaults, older settings, presets, profiles ----
    $fresh = [LandingPage.LandingPageSettings]::new()
    if((Get-Setting $fresh 'WidgetColorMode') -ne 'Theme' -or !(Get-Setting $fresh 'MaterialSeedFromBackground') -or (Get-Setting $fresh 'MaterialTone') -ne 'Automatic') { throw 'Widget colors must default to the theme' }
    $old = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"BlurAmount":3}',[LandingPage.LandingPageSettings]); if((Get-Setting $old 'WidgetColorMode') -ne 'Theme') { throw 'Older settings change widget colors' }
    $look = [LandingPage.Models.Layout.PanelAppearance]::new(); if($look.ColorMode -ne 'Dashboard') { throw 'Panels must follow the dashboard by default' }
    $look.ApplyPreset('Material You'); if($look.ColorMode -ne 'MaterialYou' -or !$look.Enabled -or $look.CornerRadius -lt 16) { throw 'The Material You preset is wrong' }
    $look.ApplyPreset('Card'); if($look.ColorMode -ne 'Dashboard') { throw 'Other presets keep the Material You colors' }
    $oldLook = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Enabled":true}',[LandingPage.Models.Layout.PanelAppearance]); if($oldLook.ColorMode -ne 'Dashboard') { throw 'Older panels change their colors' }
    Set-Setting $settings 'WidgetColorMode' ([LandingPage.Controls.DashboardColorMode]::MaterialYou); Set-Setting $settings 'MaterialSeedColor' '#2060E0'
    $profile = [LandingPage.Models.DashboardProfiles]::Capture($settings,'colors'); $target = [LandingPage.LandingPageSettings]::new(); [LandingPage.Models.DashboardProfiles]::ApplyData($target,$profile.Snapshot)
    if((Get-Setting $target 'WidgetColorMode') -ne 'MaterialYou' -or (Get-Setting $target 'MaterialSeedColor') -ne '#2060E0') { throw 'Dashboard profiles do not carry the widget colors' }
    Set-Setting $settings 'WidgetColorMode' ([LandingPage.Controls.DashboardColorMode]::Theme)
    'PASS: widget colors default to the theme, older settings and panels are unchanged, the Material You preset, and profiles carry the dashboard colors.'

    # ---- reading the background ----
    $media = Join-Path $tempRoot 'colors'; [void][IO.Directory]::CreateDirectory($media)
    $darkPng = New-Png (Join-Path $media 'dark.png') 16 18 22; $lightPng = New-Png (Join-Path $media 'light.png') 240 238 230; $redPng = New-Png (Join-Path $media 'red.png') 200 30 40
    Set-Setting $settings 'BlurAmount' ([double]0); Set-Setting $settings 'OverlayOpacity' ([double]0); Set-Setting $settings 'NoiseOpacity' ([double]0)
    function Show-Background($file) {
        Set-Field $background 'backgroundImagePath' ([uri]$file); $background.BackgroundImageQueue.Clear(); $background.BackgroundImageQueue.Add([LandingPage.ViewModels.BackgroundQueueItem]::new([uri]$file,1)); Flush-Layout; Pump-For 300
    }
    $watchedBefore = [LandingPage.Controls.AdaptiveColors]::WatchedCount  # other dashboard widgets may be watched (theme text safeguard)
    $stage = [Windows.Controls.Grid]::new(); $stage.Width = 320; $stage.Height = 200; $stage.HorizontalAlignment = 'Left'; $stage.VerticalAlignment = 'Top'
    $colorBg = [LandingPage.Views.BackgroundView]::new(); $colorBg.DataContext = $background; [void]$stage.Children.Add($colorBg)
    $plainAppearance = [LandingPage.Models.Layout.PanelAppearance]::new()
    $frame = [Windows.Controls.Border]::new(); $frame.Width = 160; $frame.Height = 100; $frame.HorizontalAlignment = 'Left'; $frame.VerticalAlignment = 'Top'; $frame.Margin = [Windows.Thickness]::new(20)
    $hostControl = [Windows.Controls.ContentControl]::new(); $label = [Windows.Controls.TextBlock]::new(); $label.Text = 'Recently played'; $label.Foreground = [Windows.Media.Brushes]::Black; $hostControl.Content = $label
    $titleBlock = [Windows.Controls.TextBlock]::new(); $titleBlock.Text = 'Title'; $titleBlock.Foreground = [Windows.Media.Brushes]::Black
    $panelStack = [Windows.Controls.StackPanel]::new(); [void]$panelStack.Children.Add($titleBlock); [void]$panelStack.Children.Add($hostControl); $frame.Child = $panelStack
    [void]$stage.Children.Add($frame); [void]$view.Content.Children.Add($stage)
    [LandingPage.Controls.WidgetPalette]::SetIsTitle($titleBlock,$true)
    [LandingPage.Controls.PanelAppearanceFrame]::SetAppearance($frame,$plainAppearance); [LandingPage.Controls.WidgetPalette]::SetAppearance($hostControl,$plainAppearance); [LandingPage.Controls.WidgetPalette]::SetAppearance($titleBlock,$plainAppearance)
    Show-Background $redPng
    $source = [LandingPage.Controls.GlassFrost]::SourceFor([LandingPage.Controls.GlassFrost]::FindBackground($frame))
    if(!$source) { throw 'Widgets do not find the background behind them' }
    $source.AddClient(); $average = $source.Average([Windows.Rect]::Empty); $seed = $source.Seed()
    if(!$average -or $average.R -lt 150 -or $average.G -gt 80 -or !$seed -or $seed.R -lt 150) { throw "The background is not read correctly (average $average, seed $seed)" }
    'PASS: the background behind a widget is read (average color and the vibrant seed).'

    # Step 25.19: a chart color (every theme sets one) paints bars, but pie and doughnut slices keep the colors of their legend.
    $chartLook = [LandingPage.Models.Layout.PanelAppearance]::new(); $chartLook.Enabled = $true; $chartLook.CustomizeCharts = $true; $chartLook.ChartColor = '#FF00FF'
    $chartHost = [Windows.Controls.ContentControl]::new(); $chartStack = [Windows.Controls.StackPanel]::new(); $chartHost.Content = $chartStack
    $slice = [LiveCharts.Wpf.Points.PieSlice]::new(); $slice.Fill = [Windows.Media.Brushes]::Red; [void]$chartStack.Children.Add($slice)
    $testBar = [Windows.Controls.Border]::new(); $testBar.Name = 'TestBar'; $testBar.Height = 4; $testBar.Background = [Windows.Media.Brushes]::Red; [void]$chartStack.Children.Add($testBar)
    [void]$panelStack.Children.Add($chartHost); [LandingPage.Controls.WidgetPalette]::SetAppearance($chartHost,$chartLook); Flush-Layout; Pump-For 1500
    if("$($testBar.Background)" -ne '#FFFF00FF') { throw "The chart color does not paint bars ($($testBar.Background))" }
    if("$($slice.Fill)" -ne '#FFFF0000') { throw "The chart color paints pie slices ($($slice.Fill))" }
    [LandingPage.Controls.WidgetPalette]::SetAppearance($chartHost,$null); $panelStack.Children.Remove($chartHost); Flush-Layout
    'PASS: a chart color paints bars and leaves pie slices their own colors.'

    # Step 25.19: Harmony and other themes draw the selection of a row as a shape beside its text; the text must be readable on it.
    $rowTemplate = [Windows.Markup.XamlReader]::Parse('<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="ListBoxItem"><Grid><Border x:Name="SelectedRectangle" Visibility="Collapsed" Background="#F0E040"/><Border Background="Transparent"><ContentPresenter/></Border></Grid><ControlTemplate.Triggers><Trigger Property="IsSelected" Value="True"><Setter TargetName="SelectedRectangle" Property="Visibility" Value="Visible"/></Trigger></ControlTemplate.Triggers></ControlTemplate>')
    $rowLook = [LandingPage.Models.Layout.PanelAppearance]::new(); $rowLook.Enabled = $true; $rowLook.Background = '#101010'; $rowLook.BackgroundOpacity = 1
    $rowHost = [Windows.Controls.ContentControl]::new(); $rowList = [Windows.Controls.ListBox]::new(); $rowList.Background = [Windows.Media.Brushes]::Transparent; $rowHost.Content = $rowList; $rowTexts = @()
    foreach($name in 'One','Two') { $rowItem = [Windows.Controls.ListBoxItem]::new(); $rowItem.Template = $rowTemplate; $rowText = [Windows.Controls.TextBlock]::new(); $rowText.Text = $name; $rowText.Foreground = [Windows.Media.Brushes]::White; $rowItem.Content = $rowText; $rowTexts += $rowText; [void]$rowList.Items.Add($rowItem) }
    [void]$panelStack.Children.Add($rowHost); [LandingPage.Controls.WidgetPalette]::SetAppearance($rowHost,$rowLook); $rowList.SelectedIndex = 0; Flush-Layout; Pump-For 2500
    if($rowTexts[0].Foreground.Color -ne $colors::DarkText) { throw "The selected row is not readable on its selection color ($($rowTexts[0].Foreground))" }
    if($rowTexts[1].Foreground.Color -ne [Windows.Media.Colors]::White) { throw "A row that is not selected changed its text ($($rowTexts[1].Foreground))" }
    $rowList.SelectedIndex = 1; Flush-Layout; Pump-For 2500
    if($rowTexts[0].Foreground.Color -ne [Windows.Media.Colors]::White -or $rowTexts[1].Foreground.Color -ne $colors::DarkText) { throw 'Readable text does not follow the selection' }
    [LandingPage.Controls.WidgetPalette]::SetAppearance($rowHost,$null); $panelStack.Children.Remove($rowHost); Flush-Layout
    'PASS: the text of a selected row is readable on a selection color drawn beside it, and goes back when another row is selected.'

    # Step 25.19: dark text of a light theme over dark artwork (featured game) turns light; without the picture it stays dark.
    $overLook = [LandingPage.Models.Layout.PanelAppearance]::new(); $overLook.Enabled = $true; $overLook.Background = '#FBEFF3'; $overLook.BackgroundOpacity = 1; $overLook.CustomizeText = $true; $overLook.TextColor = '#3A1626'
    $overHost = [Windows.Controls.ContentControl]::new(); $overStack = [Windows.Controls.StackPanel]::new(); $overHost.Content = $overStack
    $plainText = [Windows.Controls.TextBlock]::new(); $plainText.Text = 'Plain'; $overPicture = [Windows.Controls.StackPanel]::new(); $pictureText = [Windows.Controls.TextBlock]::new(); $pictureText.Text = 'Over artwork'; [void]$overPicture.Children.Add($pictureText); [void]$overStack.Children.Add($plainText); [void]$overStack.Children.Add($overPicture)
    $average = [LandingPage.Views.FeaturedGameView].GetMethod('AverageColor',[Reflection.BindingFlags]'Static,NonPublic').Invoke($null,@([Windows.Media.Imaging.BitmapImage]::new([uri](New-Png (Join-Path $tempRoot 'art.png') 20 24 30))))
    if([Math]::Abs($average.R - 20) -gt 2 -or [Math]::Abs($average.B - 30) -gt 2 -or $average.A -ne 255) { throw "The artwork color is wrong ($average)" }
    $surfaceProperty = [LandingPage.Controls.WidgetPalette].GetField('SurfaceProperty',[Reflection.BindingFlags]'Static,NonPublic').GetValue($null)
    $overPicture.SetValue($surfaceProperty,[Func[Nullable[Windows.Media.Color],Nullable[Windows.Media.Color]]]{ param($under) $average })
    [void]$panelStack.Children.Add($overHost); [LandingPage.Controls.WidgetPalette]::SetAppearance($overHost,$overLook); Flush-Layout; Pump-For 1500
    if("$($plainText.Foreground)" -ne '#FF3A1626') { throw "The theme's text color is not used on its own panel ($($plainText.Foreground))" }
    if($pictureText.Foreground.Color -ne $colors::LightText) { throw "Dark text over dark artwork is not readable ($($pictureText.Foreground))" }
    [LandingPage.Controls.WidgetPalette]::SetAppearance($overHost,$null); $panelStack.Children.Remove($overHost); Flush-Layout
    'PASS: text over a picture is readable on the picture, not only on its panel.'

    # ---- readable text ----
    $adaptiveText = [LandingPage.Controls.WidgetPalette].GetMethod('AdaptiveText',[Reflection.BindingFlags]'Static,NonPublic')
    Show-Background $darkPng; $source.Refresh()
    Set-Setting $settings 'WidgetColorMode' ([LandingPage.Controls.DashboardColorMode]::Readable); [LandingPage.Controls.AdaptiveColors]::NotifyChanged(); Flush-Layout; Pump-For 500
    if($label.Foreground.Color -ne $colors::LightText) { throw "Readable mode leaves dark text on a dark background ($($label.Foreground))" }
    Show-Background $lightPng; $source.Refresh(); $until = [datetime]::UtcNow.AddSeconds(6); do { Pump-For 200 } while($label.Foreground.Color -ne $colors::DarkText -and [datetime]::UtcNow -lt $until); Pump-For 300  # a new background is followed once it rests
    if($label.Foreground.Color -ne $colors::DarkText) { throw "Readable text does not follow a light background ($($label.Foreground))" }
    if($titleBlock.Foreground.Color -ne $colors::DarkText) { throw 'The panel title of a plain panel is not made readable' }
    $plainAppearance.Enabled = $true; $plainAppearance.Background = '#000000'; $plainAppearance.BackgroundOpacity = .9; Flush-Layout; Pump-For 700
    if($label.Foreground.Color -ne $colors::LightText) { throw 'Readable text ignores the panel fill' }
    if($titleBlock.Foreground -ne [Windows.Media.Brushes]::Black) { throw 'A custom panel title color was repainted' }
    $plainAppearance.CustomizeText = $true; $plainAppearance.TextColor = '#FF00FF'; Flush-Layout; Pump-For 500
    if($label.Foreground.Color.ToString() -ne '#FFFF00FF') { throw 'A panel''s own text color does not win over readable colors' }
    $plainAppearance.CustomizeText = $false; $plainAppearance.ColorMode = 'Theme'; Flush-Layout; Pump-For 300
    # With theme colors the readability safeguard (on by default) still lifts black text off the near-black fill; without it the theme color stays.
    if([LandingPage.Controls.AdaptiveColors]::Luminance($label.Foreground.Color) -lt .5) { throw 'With Keep text readable, black text on a black panel stays unreadable' }
    Set-Setting $settings 'KeepThemeTextReadable' $false; [LandingPage.Controls.AdaptiveColors]::NotifyChanged(); Flush-Layout; Pump-For 300
    if($label.Foreground -ne [Windows.Media.Brushes]::Black) { throw 'A panel set to Theme keeps adaptive colors' }
    Set-Setting $settings 'KeepThemeTextReadable' $true
    $plainAppearance.ColorMode = 'Dashboard'; $plainAppearance.Enabled = $false; Set-Setting $settings 'WidgetColorMode' ([LandingPage.Controls.DashboardColorMode]::Theme); [LandingPage.Controls.AdaptiveColors]::NotifyChanged(); Flush-Layout; Pump-For 300
    if($label.Foreground -ne [Windows.Media.Brushes]::Black -or $titleBlock.Foreground -ne [Windows.Media.Brushes]::Black) { throw 'Theme colors are not restored' }
    'PASS: readable text and titles follow the background and the panel fill, own colors win, Theme panels and the Theme setting restore the original colors.'

    # ---- Material You ----
    Show-Background $redPng; $source.Refresh()
    Set-Setting $settings 'WidgetColorMode' ([LandingPage.Controls.DashboardColorMode]::MaterialYou); Set-Setting $settings 'MaterialSeedFromBackground' $true; [LandingPage.Controls.AdaptiveColors]::NotifyChanged(); Flush-Layout; Pump-For 600
    $hasSurface = [LandingPage.Controls.PanelAppearanceFrame].GetMethod('HasMaterialSurface',[Reflection.BindingFlags]'Static,NonPublic')
    if(!$hasSurface.Invoke($null,@($frame)) -or $frame.Background -isnot [Windows.Media.SolidColorBrush]) { throw 'Plain panels get no Material You surface' }
    $colors::ToHsl($frame.Background.Color,[ref]$h,[ref]$s,[ref]$l); if(($h -gt 25 -and $h -lt 335)) { throw "The surface does not follow the background seed (hue $h)" }
    $text = $adaptiveText.Invoke($null,@($hostControl)); if(!$text -or $colors::Contrast($text,$frame.Background.Color) -lt 4.5) { throw 'Material You text is not readable on its surface' }
    # Step 25.16 (owner report: text and progress bars flicker): while the background fades from one game to the next, colors
    # change once to the final palette, not with every step, and never go back to the theme colors or to the text color between.
    $fadeHost = [Windows.Controls.ContentControl]::new(); $fadeStack = [Windows.Controls.StackPanel]::new(); $fadeText = [Windows.Controls.TextBlock]::new(); $fadeText.Text = 'Playtime'; $fadeText.Foreground = [Windows.Media.Brushes]::Black
    $fadeBar = [Windows.Controls.ProgressBar]::new(); $fadeBar.Width = 80; $fadeBar.Height = 8; $fadeBar.Value = 40; $fadeBar.Foreground = [Windows.Media.Brushes]::Black; [void]$fadeStack.Children.Add($fadeText); [void]$fadeStack.Children.Add($fadeBar)
    $fadeHost.Content = $fadeStack; [void]$panelStack.Children.Add($fadeHost); [LandingPage.Controls.WidgetPalette]::SetAppearance($fadeHost,$plainAppearance); Flush-Layout; Pump-For 1500
    if($fadeBar.Foreground -eq [Windows.Media.Brushes]::Black -or $fadeText.Foreground -eq [Windows.Media.Brushes]::Black) { throw 'The palette does not reach progress bars and text' }
    $script:barColors = [Collections.Generic.List[string]]::new(); $script:textColors = [Collections.Generic.List[string]]::new(); $foreground = [Windows.Controls.Control]::ForegroundProperty; $textForeground = [Windows.Controls.TextBlock]::ForegroundProperty
    $barWatch = [ComponentModel.DependencyPropertyDescriptor]::FromProperty($foreground,[Windows.Controls.ProgressBar]); $textWatch = [ComponentModel.DependencyPropertyDescriptor]::FromProperty($textForeground,[Windows.Controls.TextBlock])
    $onBar = [EventHandler]{ $script:barColors.Add($fadeBar.Foreground.ToString()) }; $onText = [EventHandler]{ $script:textColors.Add($fadeText.Foreground.ToString()) }
    $barWatch.AddValueChanged($fadeBar,$onBar); $textWatch.AddValueChanged($fadeText,$onText)
    foreach($step in 1..12) { $share = $step / 12; $file = New-Png (Join-Path $media "fade$step.png") (200 - 180 * $share) (30 + 60 * $share) (40 + 170 * $share)
        Set-Field $background 'backgroundImagePath' ([uri]$file); $background.BackgroundImageQueue.Clear(); $background.BackgroundImageQueue.Add([LandingPage.ViewModels.BackgroundQueueItem]::new([uri]$file,1)); $source.Refresh(); Pump-For 130 }
    $until = [datetime]::UtcNow.AddSeconds(10); do { Pump-For 500; $colors::ToHsl($fadeBar.Foreground.Color,[ref]$h,[ref]$s,[ref]$l) } while(($h -lt 180 -or $h -gt 260) -and [datetime]::UtcNow -lt $until); Pump-For 1500
    $barWatch.RemoveValueChanged($fadeBar,$onBar); $textWatch.RemoveValueChanged($fadeText,$onText)
    if($script:barColors.Count -lt 1 -or $script:barColors.Count -gt 2 -or $script:textColors.Count -gt 2) { throw "A background fade changed the progress bar $($script:barColors.Count) times ($($script:barColors -join ',')) and the text $($script:textColors.Count) times ($($script:textColors -join ','))" }
    $colors::ToHsl($fadeBar.Foreground.Color,[ref]$h,[ref]$s,[ref]$l); if($h -lt 180 -or $h -gt 260) { throw "After the fade the progress bar does not have the new color (hue $h)" }
    [void]$panelStack.Children.Remove($fadeHost); Show-Background $redPng; $source.Refresh(); Pump-For 2000
    "PASS: a background fade of 12 steps recolors a progress bar $($script:barColors.Count) time(s) and text $($script:textColors.Count) time(s)."
    Set-Setting $settings 'MaterialSeedFromBackground' $false; Set-Setting $settings 'MaterialSeedColor' '#2060E0'; [LandingPage.Controls.AdaptiveColors]::NotifyChanged(); Flush-Layout; Pump-For 600
    $colors::ToHsl($frame.Background.Color,[ref]$h,[ref]$s,[ref]$l); if($h -lt 190 -or $h -gt 250) { throw "The surface does not use the chosen seed color (hue $h)" }
    Set-Setting $settings 'MaterialTone' ([LandingPage.Controls.MaterialTone]::Light); [LandingPage.Controls.AdaptiveColors]::NotifyChanged(); Flush-Layout; Pump-For 600
    if($colors::IsDark($frame.Background.Color)) { throw 'The light tone does not give light surfaces' }
    Set-Setting $settings 'MaterialSurfaces' $false; [LandingPage.Controls.AdaptiveColors]::NotifyChanged(); Flush-Layout; Pump-For 300
    if($hasSurface.Invoke($null,@($frame))) { throw 'Turning tonal surfaces off keeps them' }
    $plainAppearance.ApplyPreset('Material You'); Flush-Layout; Pump-For 300
    if(!$hasSurface.Invoke($null,@($frame))) { throw 'A Material You panel does not use the palette surface' }
    Set-Setting $settings 'MaterialSurfaces' $true; Set-Setting $settings 'MaterialTone' ([LandingPage.Controls.MaterialTone]::Automatic); Set-Setting $settings 'WidgetColorMode' ([LandingPage.Controls.DashboardColorMode]::Theme); Set-Setting $settings 'MaterialSeedFromBackground' $true
    [LandingPage.Controls.AdaptiveColors]::NotifyChanged(); Flush-Layout; Pump-For 300
    if(!$hasSurface.Invoke($null,@($frame))) { throw 'A Material You panel must keep its palette with the dashboard on Theme' }
    $plainAppearance.ApplyPreset('Card'); $plainAppearance.Enabled = $false; Flush-Layout; Pump-For 300
    if($hasSurface.Invoke($null,@($frame)) -or $label.Foreground -ne [Windows.Media.Brushes]::Black) { throw 'Leaving Material You does not restore the panel' }
    $source.RemoveClient(); [void]$view.Content.Children.Remove($stage); Flush-Layout
    if([LandingPage.Controls.AdaptiveColors]::WatchedCount -gt $watchedBefore) { throw 'Unloaded widgets are still watched' }
    'PASS: Material You surfaces and text from the background seed or a chosen color, light/dark tone, surfaces off, Material You panels independent of the dashboard setting, and clean restore and unload.'
    $vmLooks = $vm.ApplyLook('Material You',$false)
    if($vmLooks -lt 1 -or @($vm.SelectedPage.Layout.Enumerate() | Where-Object { $_.ViewProperties -and $_.ViewProperties.ViewId -and $_.ViewProperties.Appearance.ColorMode -ne 'MaterialYou' }).Count) { throw 'Material You look on this page did not restyle every panel' }
    [void]$vm.UndoLook(); if(@($vm.SelectedPage.Layout.Enumerate() | Where-Object { $_.ViewProperties -and $_.ViewProperties.ViewId -and $_.ViewProperties.Appearance.ColorMode -eq 'MaterialYou' }).Count) { throw 'Undo did not remove the Material You look' }
    'PASS: Material You look on a page and Undo.'

    # ---- toolbar buttons ----
    $toolbar = [LandingPage.Settings.ToolbarWidgetSettings]::new()
    if($toolbar.ButtonStyle -ne 'Theme' -or $toolbar.IconSize -ne 22 -or $toolbar.ButtonHover -ne 'None' -or $toolbar.UseButtonTextColor) { throw 'Toolbar buttons must default to the theme' }
    $oldToolbar = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"FontSize":16}',[LandingPage.Settings.ToolbarWidgetSettings]); if($oldToolbar.ButtonStyle -ne 'Theme') { throw 'Older toolbars change their buttons' }
    $themeButton = [Windows.Controls.Button]::new(); [LandingPage.Controls.ToolbarButtonLook]::Apply($themeButton,$null,$toolbar)
    if($themeButton.Template -or $themeButton.Padding.Left -ne 10) { throw 'The Theme style replaces the theme''s button' }
    $toolbar.ButtonStyle = 'Filled'; $toolbar.ButtonColor = '#102030'; $toolbar.ButtonOpacity = .5; $toolbar.ButtonHeight = 40; $toolbar.ButtonPaddingX = 14; $toolbar.ButtonHover = 'Grow'
    $toolbar.UseButtonTextColor = $true; $toolbar.ButtonTextColor = '#FFCC00'
    $filled = [Windows.Controls.Button]::new(); [LandingPage.Controls.ToolbarButtonLook]::Apply($filled,$null,$toolbar)
    if(!$filled.Template -or $filled.Background.Color.ToString() -ne '#FF102030' -or $filled.Background.Opacity -ne .5 -or $filled.Height -ne 40 -or $filled.Padding.Left -ne 14) { throw 'Filled buttons do not use the chosen look' }
    if($filled.Foreground.Color.ToString() -ne '#FFFFCC00' -or $filled.Resources['TextBrush'].Color.ToString() -ne '#FFFFCC00' -or $filled.RenderTransform -isnot [Windows.Media.TransformGroup]) { throw 'Text/icon color or the hover effect is missing' }
    $entry = [LandingPage.Settings.ToolbarEntry]::new(); $entry.UseColor = $true; $entry.Color = '#C03030'
    $own = [Windows.Controls.Button]::new(); [LandingPage.Controls.ToolbarButtonLook]::Apply($own,$entry,$toolbar); if($own.Background.Color.ToString() -ne '#FFC03030') { throw 'A button''s own color is ignored' }
    $toolbar.ButtonStyle = 'Outlined'; $outlined = [Windows.Controls.Primitives.ToggleButton]::new(); [LandingPage.Controls.ToolbarButtonLook]::Apply($outlined,$null,$toolbar)
    if($outlined.Background -ne [Windows.Media.Brushes]::Transparent -or $outlined.BorderThickness.Left -lt 1 -or !($outlined.Template.Triggers | Where-Object { $_.Property -eq [Windows.Controls.Primitives.ToggleButton]::IsCheckedProperty })) { throw 'Outlined toggle buttons lack the outline or the pressed-in state' }
    $toolbar.ButtonStyle = 'Pill'; $pill = [Windows.Controls.Button]::new(); $pill.Content = 'Pill'; [LandingPage.Controls.ToolbarButtonLook]::Apply($pill,$null,$toolbar)
    $pillHost = [Windows.Controls.Border]::new(); $pillHost.Child = $pill; [void]$view.Content.Children.Add($pillHost); Flush-Layout
    $chrome = $pill.Template.FindName('Chrome',$pill); if(!$chrome -or $chrome.CornerRadius.TopLeft -lt 100) { throw 'Pill buttons are not fully rounded' }
    [void]$view.Content.Children.Remove($pillHost)
    $toolbar.ResetButtons(); if($toolbar.ButtonStyle -ne 'Theme' -or $toolbar.ButtonHeight -ne 0 -or $toolbar.UseButtonTextColor) { throw 'Reset buttons does not restore the defaults' }
    $round = [LandingPage.Models.DashboardProfiles]::Clone($toolbar); $toolbar.Items[0].UseColor = $true; $round = [LandingPage.Models.DashboardProfiles]::Clone($toolbar); if(!$round.Items[0].UseColor) { throw 'Button colors do not round-trip' }
    $editor = [LandingPage.Views.Settings.ToolbarSettingsView]::new(); $editor.DataContext = $toolbar; $editorHost = [Windows.Controls.Border]::new(); $editorHost.Width = 300; $editorHost.Child = $editor; [void]$view.Content.Children.Add($editorHost); Flush-Layout
    $editor.FindName('ToolbarTabs').ShowPage('Buttons'); Flush-Layout
    $editor.FindName('ButtonStyleSelector').SelectedValue = [LandingPage.Settings.ToolbarButtonStyle]::Flat; if($toolbar.ButtonStyle -ne 'Flat') { throw 'The toolbar editor does not change the button style' }
    [void]$view.Content.Children.Remove($editorHost)
    'PASS: toolbar buttons keep the theme by default, or use Flat/Filled/Outlined/Pill looks with colors, a button''s own color, text/icon color, size, padding, hover effect, pressed-in state, reset, round-trip and the editor.'
'@
Invoke-Expression ($prefix + "`n" + $body + "`n" + $cleanup)
