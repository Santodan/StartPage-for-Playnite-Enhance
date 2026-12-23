# Run -STA. Step 25.10: compatibility with themes that restyle or paint over StartPage (owner reports with Glassnite Desktop):
# the theme's own whole-window background is hidden while StartPage's shared background shows, and Edit Mode's split bars
# keep their size under a theme Button style that sets MinWidth = ActualHeight.
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$ErrorActionPreference = 'Stop'
$build = Join-Path (Split-Path $PSScriptRoot -Parent) 'source/StartPage/bin/Release'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
foreach ($name in @('Newtonsoft.Json','Playnite.SDK','StartPage.SDK','StartPage.SDK.Async','felixkmh.PlayniteCommon','Gu.Wpf.NumericInput','StartPagePlugin')) { [void][Reflection.Assembly]::LoadFrom((Join-Path $build ($name + '.dll'))) }
function Pump($milliseconds = 30) {
    $until = [datetime]::UtcNow.AddMilliseconds($milliseconds)
    do { $frame = [Windows.Threading.DispatcherFrame]::new(); [void][Windows.Threading.Dispatcher]::CurrentDispatcher.BeginInvoke([Windows.Threading.DispatcherPriority]::Background,[Action]{ $frame.Continue = $false }); [Windows.Threading.Dispatcher]::PushFrame($frame); Start-Sleep -Milliseconds 5 } while ([datetime]::UtcNow -lt $until)
}
$window = [Windows.Window]::new(); $window.Width = 600; $window.Height = 400; $window.Left = -3000; $window.ShowActivated = $false
try {
    # ---------------------------------------------------------------- the theme's window background
    $T = [LandingPage.Utils.ThemeWindowBackground]
    $root = [Windows.Controls.Grid]::new()
    $themeLayer = [Windows.Controls.Grid]::new(); $themeLayer.Name = 'GdWindowBackground'; $themeLayer.Background = [Windows.Media.Brushes]::DarkRed
    $other = [Windows.Controls.Grid]::new(); $other.Name = 'SomethingElse'
    [void]$root.Children.Add($themeLayer); [void]$root.Children.Add($other); $window.Content = $root; $window.Show(); Pump 60
    $T::Apply($window,$true); Pump 20
    if ($themeLayer.Visibility -ne 'Hidden' -or $other.Visibility -ne 'Visible' -or ($T::HiddenNames -join ',') -ne 'GdWindowBackground') { throw "The theme's background was not hidden (or something else was)" }
    $T::Apply($window,$true); if (@($T::HiddenNames).Count -ne 1) { throw 'Hiding twice remembered the layer twice' }
    $T::Apply($window,$false); if ($themeLayer.Visibility -ne 'Visible' -or @($T::HiddenNames).Count) { throw "The theme's background did not come back" }
    $themeLayer.Visibility = 'Collapsed'; $T::Apply($window,$true); $T::Restore(); if ($themeLayer.Visibility -ne 'Collapsed') { throw "The theme's own visibility was not given back as it was" }
    # The theme's glass pane under the view (Glassnite: GdViewGlass, with a drop shadow effect that slowed StartPage down):
    # hidden only while StartPage is open, and given back with the theme's own style triggers still working.
    $glassStyle = [Windows.Markup.XamlReader]::Parse('<Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="Grid"><Style.Triggers><Trigger Property="Tag" Value="Library"><Setter Property="Visibility" Value="Collapsed"/></Trigger></Style.Triggers></Style>')
    $glass = [Windows.Controls.Grid]::new(); $glass.Name = 'GdViewGlass'; $glass.Style = $glassStyle; [void]$root.Children.Add($glass); Pump 20
    $T::Apply($window,$false,$false); if ($glass.Visibility -ne 'Visible') { throw 'The view glass was hidden while StartPage is closed' }
    $T::Apply($window,$false,$true); if ($glass.Visibility -ne 'Hidden' -or $themeLayer.Visibility -ne 'Collapsed') { throw 'The view glass was not hidden while StartPage is open (or the background changed)' }
    $T::Apply($window,$false,$false); if ($glass.Visibility -ne 'Visible' -or $glass.ReadLocalValue([Windows.UIElement]::VisibilityProperty) -ne [Windows.DependencyProperty]::UnsetValue) { throw 'The view glass was not given back without a value of its own' }
    $glass.Tag = 'Library'; if ($glass.Visibility -ne 'Collapsed') { throw "The theme's own trigger stopped working after StartPage closed" }
    $plain = [Windows.Controls.Grid]::new(); $window.Content = $plain; Pump 20; $T::Apply($window,$true); if (@($T::HiddenNames).Count) { throw 'A theme without the layer should be left alone' }
    $T::Restore()
    $json = [Newtonsoft.Json.JsonConvert]; $settingsType = [LandingPage.LandingPageSettings]
    $hideProperty = $settingsType.GetProperty('HideThemeWindowBackground'); if (!$hideProperty.GetValue([Activator]::CreateInstance($settingsType)) -or !$hideProperty.GetValue($json::DeserializeObject('{}',$settingsType))) { throw 'Hide the theme window background should be on by default (older settings too)' }
    'PASS: a theme''s whole-window background (Glassnite Desktop) is hidden behind StartPage''s and given back as it was; the view glass hidden only while StartPage is open and given back with the theme''s triggers working; other themes untouched; on by default.'

    # ---------------------------------------------------------------- Edit Mode split bars under a theme Button style
    $themeButton = [Windows.Markup.XamlReader]::Parse('<Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="Button"><Setter Property="MinWidth" Value="{Binding ActualHeight, RelativeSource={RelativeSource Self}}"/><Setter Property="Padding" Value="14,6"/></Style>')
    $window.Resources.Add([Windows.Controls.Button],$themeButton)
    $nodeXaml = [IO.File]::ReadAllText((Join-Path (Split-Path $PSScriptRoot -Parent) 'source/StartPage/Views/GridNodeEditLayer.xaml')); $match = [regex]::Match($nodeXaml,'(?s)<Style x:Key="SplitBarButton".*?</Style>')
    $splitStyle = if ($match.Success) { [Windows.Markup.XamlReader]::Parse($match.Value.Replace('<Style x:Key="SplitBarButton"','<Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"')) } else { $null }
    if (!$splitStyle) { throw 'The split bar style is missing' }
    $host2 = [Windows.Controls.Grid]::new(); $host2.Width = 400; $host2.Height = 300
    $bar = [Windows.Controls.Button]::new(); $bar.Style = $splitStyle; $bar.Width = 8; $bar.HorizontalAlignment = 'Center'; $bar.Background = [Windows.Media.Brushes]::White
    $themed = [Windows.Controls.Button]::new(); $themed.Width = 8; $themed.HorizontalAlignment = 'Center'
    [void]$host2.Children.Add($bar); [void]$host2.Children.Add($themed); $window.Content = $host2; Pump 120
    if ($themed.ActualWidth -lt 100) { throw "Test setup: the theme rule did not widen a plain button ($($themed.ActualWidth))" }
    if ($bar.ActualWidth -ne 8) { throw "The vertical split bar became $($bar.ActualWidth) px wide under the theme's button style" }
    'PASS: Edit Mode split bars keep their 8 px size under a theme Button style with MinWidth = ActualHeight (Glassnite Desktop).'
} finally { $window.Close(); [LandingPage.Utils.ThemeWindowBackground]::Restore() }
