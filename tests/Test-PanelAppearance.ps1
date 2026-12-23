# Run -STA. Shared widget panel appearance (Models/Layout/ViewProperties.cs PanelAppearance + Controls/PanelAppearanceFrame.cs):
# legacy defaults, round-trip, gradients, shadow, hover effects, idle animations, presets and section reuse.
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$ErrorActionPreference = 'Stop'
$build = Join-Path (Split-Path $PSScriptRoot -Parent) 'source/StartPage/bin/Release'
Add-Type -AssemblyName PresentationFramework
foreach ($name in @('Newtonsoft.Json','Playnite.SDK','StartPage.SDK','StartPage.SDK.Async','felixkmh.PlayniteCommon','StartPagePlugin')) { [void][Reflection.Assembly]::LoadFrom((Join-Path $build ($name + '.dll'))) }
$frameType = [LandingPage.Controls.PanelAppearanceFrame]
$flags = [Reflection.BindingFlags]'NonPublic,Static'
function Pump { [Windows.Threading.Dispatcher]::CurrentDispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle) }
function Idle-Running($border) { [bool]$frameType.GetMethod('IsIdleRunning',$flags).Invoke($null,@($border)) }
function Hover($border,$on) { [void]$frameType.GetMethod('SimulateHover',$flags).Invoke($null,@($border,$on)) }
function Wait-Value([scriptblock]$read,$expected,$label) {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    while ($watch.ElapsedMilliseconds -lt 3000) { Pump; if ([Math]::Abs((& $read) - $expected) -lt 0.001) { return } ; Start-Sleep -Milliseconds 15 }
    throw "$label did not reach $expected (is $(& $read))"
}

# Old config.json without the new properties keeps the original look.
$legacy = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Enabled":true,"Background":"#202020","Shadow":true,"BorderWidth":2}',[LandingPage.Models.Layout.PanelAppearance])
if ($legacy.BackgroundFill -ne 'Solid' -or $legacy.BorderGradient -or $legacy.ShadowBlur -ne 16 -or $legacy.ShadowDepth -ne 3 -or $legacy.ShadowOpacity -ne 0.4 -or $legacy.HasHoverEffect -or $legacy.IdleAnimation -ne 'None' -or $legacy.TitleBold -or $legacy.BorderOpacity -ne 1) { throw 'Legacy panel appearance does not load with the original look' }
$legacyBrush = $frameType::CreateBackground($legacy)
if ($legacyBrush -isnot [Windows.Media.SolidColorBrush] -or $legacyBrush.Color.ToString() -ne '#FF202020' -or $legacyBrush.Opacity -ne 0.6) { throw 'Legacy background is no longer the solid color at the saved opacity' }
$legacyShadow = $frameType::CreateShadow($legacy)
if ($legacyShadow.BlurRadius -ne 16 -or $legacyShadow.ShadowDepth -ne 3 -or $legacyShadow.Opacity -ne 0.4) { throw 'Legacy shadow changed' }
'PASS: old panel appearance loads with the original solid fill and shadow.'

# Round-trip, bounds and the layout-history key.
$a = [LandingPage.Models.Layout.PanelAppearance]::new()
$a.Enabled = $true; $a.BackgroundFill = 'LinearGradient'; $a.BackgroundColor2 = '#FF0000'; $a.GradientEndOpacity = 0.5; $a.GradientAngle = 0
$a.BorderGradient = $true; $a.BorderColor2 = '#00FF00'; $a.BorderOpacity = 0.5; $a.ShadowColor = '#112233'; $a.ShadowBlur = 30; $a.GlowColor = '#00FFFF'
$a.TitleBold = $true; $a.TitleDivider = $true; $a.HoverScale = 1.1; $a.HoverLift = 6; $a.HoverGlow = $true; $a.HoverDuration = 0; $a.IdleAnimation = 'Float'; $a.IdleIntensity = 0.8
$copy = [Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($a),[LandingPage.Models.Layout.PanelAppearance])
if ($copy.BackgroundFill -ne 'LinearGradient' -or $copy.BackgroundColor2 -ne '#FF0000' -or !$copy.BorderGradient -or $copy.ShadowBlur -ne 30 -or !$copy.TitleBold -or !$copy.TitleDivider -or $copy.HoverScale -ne 1.1 -or $copy.IdleAnimation -ne 'Float' -or $copy.IdleIntensity -ne 0.8 -or $copy.GlowColor -ne '#00FFFF') { throw 'New panel appearance values did not round-trip' }
$before = $copy.HistoryKey(); $copy.HoverLift = 7
if ($copy.HistoryKey() -eq $before) { throw 'Layout history does not notice new appearance values' }
$bounded = [LandingPage.Models.Layout.PanelAppearance]::new(); $bounded.HoverScale = 9; $bounded.IdleDuration = 0; $bounded.HoverDuration = -5; $bounded.GradientAngle = 999
if ($bounded.HoverScale -ne 1.2 -or $bounded.IdleDuration -ne 0.5 -or $bounded.HoverDuration -ne 0 -or $bounded.GradientAngle -ne 360) { throw 'Panel appearance values are not bounded' }
$failed = $false; try { $bounded.BackgroundColor2 = 'not a color' } catch { $failed = $true }
if (!$failed) { throw 'Invalid gradient color was accepted' }
'PASS: new appearance values round-trip, are bounded and reach the layout history key.'

# Brushes: linear gradient direction/end opacity, radial fill, gradient border.
$linear = $frameType::CreateBackground($a)
if ($linear -isnot [Windows.Media.LinearGradientBrush] -or $linear.StartPoint.X -ne 0 -or $linear.EndPoint.X -ne 1 -or $linear.GradientStops[1].Color.A -ne 128) { throw 'Linear gradient angle or end opacity is wrong' }
$a.BackgroundFill = 'RadialGradient'
if ($frameType::CreateBackground($a) -isnot [Windows.Media.RadialGradientBrush]) { throw 'Radial fill is not a radial gradient' }
$borderBrush = $frameType::CreateBorderBrush($a)
if ($borderBrush -isnot [Windows.Media.LinearGradientBrush] -or $borderBrush.Opacity -ne 0.5 -or $borderBrush.GradientStops[1].Color.ToString() -ne '#FF00FF00') { throw 'Gradient border is wrong' }
'PASS: linear, radial and border gradients follow the settings.'

# Live panel: attached frame draws the look, hover animates, idle runs only while visible and when allowed.
$window = [Windows.Window]::new(); $window.Width = 400; $window.Height = 300; $window.Left = -2000; $window.Top = -2000; $window.ShowInTaskbar = $false; $window.ShowActivated = $false
$border = [Windows.Controls.Border]::new(); $border.Child = [Windows.Controls.TextBlock]::new(); $window.Content = $border
$panel = [LandingPage.Models.Layout.PanelAppearance]::new(); $panel.Enabled = $true; $panel.Shadow = $true; $panel.ShadowColor = '#112233'; $panel.CornerRadius = 12
$frameType::SetAppearance($border,$panel)
$window.Show(); Pump
try {
    if ($border.Background -isnot [Windows.Media.SolidColorBrush] -or $border.CornerRadius.TopLeft -ne 12 -or $border.Effect.Color.ToString() -ne '#FF112233') { throw 'Panel frame did not draw the appearance' }
    if ($border.RenderTransform -is [Windows.Media.TransformGroup]) { throw 'A panel without hover or animation still gets a transform' }
    $panel.BackgroundFill = 'LinearGradient'; Pump
    if ($border.Background -isnot [Windows.Media.LinearGradientBrush]) { throw 'Panel frame does not follow appearance changes' }
    'PASS: panel frame draws fill, corner radius and shadow, and follows changes.'
    # Step 25.7 (review): a font for all the widget's text, also text styled through the theme's FontFamily resource.
    $themed = [Windows.Controls.TextBlock]::new(); $themed.SetResourceReference([Windows.Controls.TextBlock]::FontFamilyProperty,'FontFamily'); $window.Resources['FontFamily'] = [Windows.Media.FontFamily]::new('Arial')
    $fontHost = [Windows.Controls.StackPanel]::new(); [void]$fontHost.Children.Add($themed); $border.Child = $fontHost; Pump
    if ($themed.FontFamily.Source -ne 'Arial' -or $panel.FontFamily -ne '') { throw 'Panels must keep the theme font by default' }
    $panel.FontFamily = ' Georgia '; Pump
    if ($panel.FontFamily -ne 'Georgia' -or $themed.FontFamily.Source -ne 'Georgia') { throw 'The panel font does not reach text styled by the theme' }
    $plain = [Windows.Controls.TextBlock]::new(); [void]$fontHost.Children.Add($plain); Pump
    if ($plain.FontFamily.Source -ne 'Georgia') { throw 'The panel font does not reach text without a style' }
    $own = [Windows.Controls.TextBlock]::new(); $own.FontFamily = [Windows.Media.FontFamily]::new('Consolas'); [void]$fontHost.Children.Add($own); Pump
    if ($own.FontFamily.Source -ne 'Consolas') { throw 'Text with its own font must keep it' }
    $panel.FontFamily = ''; Pump
    if ($themed.FontFamily.Source -ne 'Arial' -or $plain.FontFamily.Source -eq 'Georgia') { throw 'Clearing the panel font does not give the theme font back' }
    $panel.FontFamily = 'Georgia'; $panel.Enabled = $false; Pump; if ($themed.FontFamily.Source -ne 'Georgia' -or $border.ReadLocalValue([Windows.Controls.Border]::BackgroundProperty) -ne [Windows.DependencyProperty]::UnsetValue) { throw 'The font needs the custom panel, or the panel is drawn without it' }
    $panel.Enabled = $true; $panel.FontFamily = ''; $border.Child = [Windows.Controls.TextBlock]::new(); Pump
    'PASS: the panel font reaches themed and plain text, keeps text with its own font, and returns to the theme font.'

    $panel.HoverScale = 1.1; $panel.HoverLift = 8; $panel.HoverDuration = 60; $panel.HoverHighlightBorder = $true; $panel.HoverBorderColor = '#FF0000'; $panel.BorderWidth = 2; Pump
    $group = $border.RenderTransform
    if ($group -isnot [Windows.Media.TransformGroup]) { throw 'Hover effect did not give the panel a transform' }
    $scale = @($group.Children | Where-Object { $_ -is [Windows.Media.ScaleTransform] })[1]; $move = @($group.Children | Where-Object { $_ -is [Windows.Media.TranslateTransform] })[1]
    Hover $border $true
    Wait-Value { $scale.ScaleX } 1.1 'Hover grow'
    Wait-Value { $move.Y } -8 'Hover lift'
    Wait-Value { $border.BorderBrush.Color.R - $border.BorderBrush.Color.G } 255 "Hover border highlight ($($border.BorderBrush.Color))"
    Hover $border $false
    Wait-Value { $scale.ScaleX } 1 'Hover-out grow'
    Wait-Value { $move.Y } 0 'Hover-out lift'
    'PASS: hover grows, lifts and highlights the border, and returns on leave.'

    $frameType.GetField('SystemAnimationsEnabled',$flags).SetValue($null,[Func[bool]]{ $true })
    $panel.IdleAnimation = 'Pulse'; Pump
    if (!(Idle-Running $border)) { throw 'Idle animation did not start' }
    $border.Visibility = 'Collapsed'; Pump
    if (Idle-Running $border) { throw 'Idle animation kept running while the panel was hidden' }
    $border.Visibility = 'Visible'; Pump
    if (!(Idle-Running $border)) { throw 'Idle animation did not resume when the panel was shown' }
    $frameType.GetField('SystemAnimationsEnabled',$flags).SetValue($null,[Func[bool]]{ $false })
    $panel.IdleIntensity = 0.7; Pump
    if (Idle-Running $border) { throw 'Idle animation ignored the Windows animation setting' }
    $panel.RespectWindowsAnimations = $false; Pump
    if (!(Idle-Running $border)) { throw 'Idle animation did not run after opting out of the Windows setting' }
    foreach ($mode in [Enum]::GetNames([LandingPage.Models.Layout.PanelIdleAnimation])) { $panel.IdleAnimation = $mode; Pump }
    $panel.Enabled = $false; Pump
    if ($border.ReadLocalValue([Windows.Controls.Border]::BackgroundProperty) -ne [Windows.DependencyProperty]::UnsetValue -or $border.Effect -or (Idle-Running $border)) { throw 'Turning custom appearance off did not restore the theme look' }
    'PASS: idle animations start, pause while hidden, follow the Windows setting, all modes apply, and turning off restores the theme.'
} finally { $window.Close() }

# Presets turn the look on and keep title and text colors.
$preset = [LandingPage.Models.Layout.PanelAppearance]::new(); $preset.Title = 'Mine'; $preset.CustomizeText = $true; $preset.TextColor = '#ABCDEF'
foreach ($name in [LandingPage.Models.Layout.PanelAppearance]::PresetNames) { $preset.ApplyPreset($name) }
$preset.ApplyPreset('Neon')
if (!$preset.Enabled -or !$preset.BorderGradient -or $preset.IdleAnimation -ne 'RotateGradient' -or $preset.Title -ne 'Mine' -or $preset.TextColor -ne '#ABCDEF' -or !$preset.CustomizeText) { throw 'Preset did not apply or overwrote the title/text colors' }
$preset.ApplyPreset('Minimal')
if ($preset.BorderGradient -or $preset.IdleAnimation -ne 'None' -or $preset.HoverGlow) { throw 'A later preset kept effects from the previous one' }
'PASS: presets enable the look, replace each other cleanly and keep title and text colors.'
# Step 25.8 (owner report: slow start): font boxes read the installed fonts only when opened, keeping the typed text.
$fontBox = [Windows.Controls.ComboBox]::new(); $fontBox.IsEditable = $true; $fontBox.Text = 'My Font'
[LandingPage.Controls.FontList]::SetLazy($fontBox,$true)
if ($fontBox.ItemsSource -ne $null) { throw 'A lazy font box read the fonts before it was opened' }
$fill = [LandingPage.Controls.FontList].GetMethod('Fill',[Reflection.BindingFlags]'NonPublic,Static')
[void]$fill.Invoke($null,@($fontBox,[EventArgs]::Empty))
if (@($fontBox.ItemsSource).Count -lt 1 -or $fontBox.Text -ne 'My Font') { throw 'Opening a lazy font box did not list the fonts or lost its text' }
'PASS: font boxes list the installed fonts only when opened and keep their text.'

# Step 25.10 (owner report: a slow dashboard with a video background, blurry text): a panel in a layout cell draws its fill
# and shadow on a cached plate behind its content, so the content (text) is not drawn through the shadow effect.
$window = [Windows.Window]::new(); $window.Width = 400; $window.Height = 300; $window.Left = -2000; $window.Top = -2000; $window.ShowInTaskbar = $false; $window.ShowActivated = $false
$cell = [Windows.Controls.Grid]::new(); $border = [Windows.Controls.Border]::new(); $border.Child = [Windows.Controls.TextBlock]::new(); [void]$cell.Children.Add($border); $window.Content = $cell
$panel = [LandingPage.Models.Layout.PanelAppearance]::new(); $panel.Enabled = $true; $panel.Shadow = $true; $panel.ShadowColor = '#112233'; $panel.CornerRadius = 12; $panel.Margin = 6
$frameType::SetAppearance($border,$panel); $window.Show(); Pump
$plateOf = $frameType.GetMethod('Plate',[Reflection.BindingFlags]'Static,NonPublic')
try {
    $plate = $plateOf.Invoke($null,@($border))
    if (!$plate -or $border.Effect -or $plate.Effect.Color.ToString() -ne '#FF112233' -or $plate.Background -isnot [Windows.Media.SolidColorBrush] -or $border.Background -ne [Windows.Media.Brushes]::Transparent) { throw 'The fill and shadow are not on the plate (or the content still has the effect)' }
    if ($cell.Children[0] -ne $plate.Parent -or $plate.Parent.IsHitTestVisible -or $plate.Parent.CacheMode -isnot [Windows.Media.BitmapCache] -or $plate.Parent.Margin.Left -ne 6 -or $plate.CornerRadius.TopLeft -ne 12) { throw 'The plate is not a cached, non-clickable layer under the panel, matching it' }
    $panel.BackgroundFill = 'LinearGradient'; Pump; if ($plate.Background -isnot [Windows.Media.LinearGradientBrush]) { throw 'The plate does not follow appearance changes' }
    $panel.HoverLift = 8; $panel.HoverDuration = 60; Pump
    if ($plate.Parent.RenderTransform -ne $border.RenderTransform -or $border.RenderTransform -isnot [Windows.Media.TransformGroup]) { throw 'Hover effects do not move the plate with the panel' }
    $border.Visibility = 'Collapsed'; Pump; if ($plate.Parent.Visibility -ne 'Collapsed') { throw 'A hidden panel left its plate visible' }
    $border.Visibility = 'Visible'; $panel.Enabled = $false; Pump
    if ($plateOf.Invoke($null,@($border)) -or $cell.Children.Count -ne 1 -or $border.ReadLocalValue([Windows.Controls.Border]::BackgroundProperty) -ne [Windows.DependencyProperty]::UnsetValue) { throw 'Turning the look off left the plate or the fill' }
    'PASS: a panel in a layout cell draws fill and shadow on a cached plate behind its content (no effect on the text), follows changes, hover and visibility, and turning the look off removes it.'
} finally { $window.Close() }
