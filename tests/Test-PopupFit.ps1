# Owner report (step 25.3): StartPage drop-downs reaching past the Playnite window could not be clicked there; they now stay inside.
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$build = Join-Path $root 'source/StartPage/bin/Release'
Add-Type -AssemblyName PresentationFramework
foreach ($name in @('Newtonsoft.Json','Playnite.SDK','StartPage.SDK','StartPage.SDK.Async','felixkmh.PlayniteCommon','StartPagePlugin')) { [void][Reflection.Assembly]::LoadFrom((Join-Path $build ($name + '.dll'))) }
$app = [Windows.Application]::new()
function Pump { $window.UpdateLayout(); $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle) }
function New-Box($top) {
    $box = [Windows.Controls.ComboBox]::new(); $box.Width = 200; $box.VerticalAlignment = 'Top'; $box.Margin = [Windows.Thickness]::new(20,$top,0,0)
    for ($i = 0; $i -lt 80; $i++) { [void]$box.Items.Add("Item $i") }
    $box
}
try {
    $window = [Windows.Window]::new(); $window.Width = 600; $window.Height = 500; $window.Opacity = 0; $window.ShowActivated = $false
    $grid = [Windows.Controls.Grid]::new(); $window.Content = $grid
    # A StartPage-owned host (an editor kit control) and a plain host.
    $ours = [LandingPage.Controls.SettingsField]::new(); $ours.Label = 'Field'; [void]$grid.Children.Add($ours)
    $bottomBox = New-Box 0; [void]$ours.Children.Add($bottomBox); $ours.Margin = [Windows.Thickness]::new(0,380,0,0)
    $plainPanel = [Windows.Controls.StackPanel]::new(); [void]$grid.Children.Add($plainPanel)
    $plainBox = New-Box 380; [void]$plainPanel.Children.Add($plainBox)
    $window.Show(); Pump
    if (![LandingPage.Controls.PopupFit]::BelongsToStartPage($bottomBox) -or [LandingPage.Controls.PopupFit]::BelongsToStartPage($plainBox)) { throw 'StartPage ownership check is wrong' }
    $content = $window.Content
    $bounds = $bottomBox.TransformToAncestor($content).TransformBounds([Windows.Rect]::new(0,0,$bottomBox.ActualWidth,$bottomBox.ActualHeight))
    [LandingPage.Controls.PopupFit]::Fit($bottomBox)
    $popup = $bottomBox.Template.FindName('PART_Popup',$bottomBox)
    if ($popup.Placement -ne [Windows.Controls.Primitives.PlacementMode]::Top) { throw 'A drop-down near the bottom did not open above its box' }
    if ($bottomBox.MaxDropDownHeight -gt $bounds.Top) { throw ('Drop-down taller than the room above: ' + $bottomBox.MaxDropDownHeight + ' > ' + $bounds.Top) }
    $ours.Margin = [Windows.Thickness]::new(0,20,0,0); Pump
    [LandingPage.Controls.PopupFit]::Fit($bottomBox)
    $bounds = $bottomBox.TransformToAncestor($content).TransformBounds([Windows.Rect]::new(0,0,$bottomBox.ActualWidth,$bottomBox.ActualHeight))
    if ($popup.Placement -ne [Windows.Controls.Primitives.PlacementMode]::Bottom -or $bottomBox.MaxDropDownHeight -gt ($content.ActualHeight - $bounds.Bottom)) { throw 'A drop-down near the top did not open below within the window' }
    'PASS: StartPage drop-downs open on the side with more room and stay inside the window; other drop-downs are left alone.'
} finally { if ($window) { $window.Close() } }
