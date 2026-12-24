# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework
$build = Join-Path (Split-Path $PSScriptRoot -Parent) 'source/StartPage/bin/Release'
foreach($name in @('Newtonsoft.Json','Playnite.SDK','LiveCharts','LiveCharts.Wpf','StartPagePlugin')) { [void][Reflection.Assembly]::LoadFrom((Join-Path $build ($name+'.dll'))) }
Add-Type -ReferencedAssemblies @('PresentationFramework','PresentationCore','WindowsBase','System.Xaml',(Join-Path $build 'StartPagePlugin.dll'),(Join-Path $build 'LiveCharts.dll'),(Join-Path $build 'LiveCharts.Wpf.dll')) -TypeDefinition @'
using System;
using System.Windows.Controls;
using System.Windows.Media;
using LandingPage.Controls;
using LandingPage.Settings;
public static class PlotFixture {
 public static LibraryChartPlot Make(StatisticsChartStyle type) {
  var settings = LibraryStatisticsSettings.CreateChartSettings(); settings.ChartStyle = type; settings.CustomSegmentBorderColor = true; settings.SegmentBorderColor = "#11AA33"; settings.SliceSeparatorWidth = 2.5;
  return new LibraryChartPlot(settings,new [] {"Steam","Epic","GOG"},new [] {60d,25d,15d},
   i => new SolidColorBrush(new [] {Colors.DodgerBlue,Colors.Orange,Colors.MediumSeaGreen}[i]),
   i => new [] {"Steam 60","Epic 25","GOG 15"}[i],i => new TextBlock { FontSize = 14 },(text,i) => {}) { Height = 240 };
 }
 // Step 25.19: 30 dates in a narrow chart; the same names in a chart that is not about dates.
 public static LibraryChartPlot MakeDates(StatisticsBreakdown breakdown) {
  var settings = LibraryStatisticsSettings.CreateChartSettings(); settings.ChartStyle = StatisticsChartStyle.VerticalBars; settings.ShowChartAxes = true; settings.Breakdown = breakdown;
  var names = new string[30]; var values = new double[30]; for(var i = 0; i < 30; i++) { names[i] = (i+1)+" Nov"; values[i] = i+1; }
  return new LibraryChartPlot(settings,names,values,i => new SolidColorBrush(Colors.DodgerBlue),i => "",i => new TextBlock { FontSize = 14 },(text,i) => {}) { Height = 240 };
 }
 // Step 25.4: line/area charts with average, trend and goal lines.
 public static LibraryChartPlot MakeLines(StatisticsChartStyle type) {
  var settings = LibraryStatisticsSettings.CreateChartSettings(); settings.ChartStyle = type; settings.ShowAverageLine = true; settings.ShowTrendLine = true; settings.ChartGoal = 30; settings.LineThickness = 3; settings.AreaOpacity = 0.4;
  return new LibraryChartPlot(settings,new [] {"Jan","Feb","Mar"},new [] {10d,20d,60d},
   i => new SolidColorBrush(Colors.DodgerBlue),i => "",i => new TextBlock { FontSize = 14 },(text,i) => {}) { Height = 240 };
 }
}
'@
$window = [Windows.Window]::new(); $window.Width = 900; $window.Height = 600
$window.Background = [Windows.Media.Brushes]::Black
$window.Resources['TextBrush'] = [Windows.Media.Brushes]::LightSteelBlue
$grid = [Windows.Controls.Primitives.UniformGrid]::new(); $grid.Columns = 2
$plots = @()
$lineStyles = @([LandingPage.Settings.StatisticsChartStyle]::Line,[LandingPage.Settings.StatisticsChartStyle]::Area)
foreach($style in @([enum]::GetValues([LandingPage.Settings.StatisticsChartStyle]) | Where-Object { $lineStyles -notcontains $_ })) {
 $plot = [PlotFixture]::Make($style); $plots += $plot; [void]$grid.Children.Add($plot)
}
$linePlots = @(); foreach($style in $lineStyles) { $plot = [PlotFixture]::MakeLines($style); $linePlots += $plot; [void]$grid.Children.Add($plot) }
$window.Content = $grid
try {
 $window.Show()
 $deadline = [datetime]::UtcNow.AddSeconds(2)
 while([datetime]::UtcNow -lt $deadline) { $window.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle); Start-Sleep -Milliseconds 20 }
 foreach($plot in $plots) {
  if($plot.Chart.Series.Count -ne $(if($plot.Chart -is [LiveCharts.Wpf.PieChart]) { 3 } else { 1 }) -or !$plot.Chart.DisableAnimations -or $plot.ActualHeight -lt 200) { throw 'Chart renderer settings or measurement failed' }
  if($plot.Chart -is [LiveCharts.Wpf.CartesianChart]) {
   if($plot.Chart.AxisX[0].Foreground.Color -ne [Windows.Media.Colors]::LightSteelBlue -or @($plot.Chart.Series[0].ChartPoints).Count -ne 3) { throw 'Theme axis color or linear bar point count failed' }
   $fills = @($plot.Chart.Series[0].ChartPoints | ForEach-Object { $_.Fill.GradientStops[1].Color.ToString() })
   if(@($fills | Select-Object -Unique).Count -ne 3) { throw 'Per-category bar colors were lost' }
  }
  if($plot.Chart.Series[0].Stroke.Color.ToString() -ne '#FF11AA33' -or $plot.Chart.Series[0].StrokeThickness -ne 2.5) { throw 'Segment border color/width did not apply' }
  foreach($series in $plot.Chart.Series) { if($series.Fill -isnot [Windows.Media.LinearGradientBrush]) { throw 'Glossy series fill missing' }; if(@($series.ChartPoints).Count -eq 0) { throw 'Chart has no rendered data points' } }
 }
 $pie = $plots[2]; $originalSeries = $pie.Chart.Series[0]
 $native = @($originalSeries.ChartPoints)[0].View.GetType().GetProperty('Slice').GetValue(@($originalSeries.ChartPoints)[0].View)
 $beforeAngle = $native.RotationAngle
 foreach($angle in @(90,-90,360)) {
  $pie.UpdateRotation($angle)
  $until = [datetime]::UtcNow.AddMilliseconds(250)
  while([datetime]::UtcNow -lt $until) { $window.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle); Start-Sleep -Milliseconds 10 }
  $native = @($originalSeries.ChartPoints)[0].View.GetType().GetProperty('Slice').GetValue(@($originalSeries.ChartPoints)[0].View)
  $expected = (($angle % 360)+360)%360
  if([Math]::Abs($native.RotationAngle-$expected) -gt .1 -or ![object]::ReferenceEquals($originalSeries,$pie.Chart.Series[0])) { throw ('Live rotation did not update actual slice geometry in place: expected='+$expected+', actual='+$native.RotationAngle) }
 }
 $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new(900,600,96,96,[Windows.Media.PixelFormats]::Pbgra32)
 $bitmap.Render($grid); $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new(); $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
 $path = Join-Path $env:TEMP 'startpage-livecharts-preview.png'; $stream = [IO.File]::Create($path); try { $encoder.Save($stream) } finally { $stream.Dispose() }
 $doughnut = $plots[1]; $doughnut.Width = 80; $window.UpdateLayout()
 $window.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle)
 if($doughnut.Chart.InnerRadius -ge 40) { throw 'Doughnut hole did not shrink to fit a narrow widget' }
 foreach($plot in $linePlots) {
  $main = $plot.Chart.Series[0]
  if($main -isnot [LiveCharts.Wpf.LineSeries] -or $main.Stroke.Color -ne [Windows.Media.Colors]::DodgerBlue -or $main.StrokeThickness -ne 3) { throw 'Line/area series style failed' }
  $titles = @($plot.Chart.Series | Select-Object -Skip 1 | ForEach-Object Title)
  if(($titles -join ',') -ne 'Average,Trend,Goal') { throw ('Reference lines missing: ' + ($titles -join ',')) }
  $average = @($plot.Chart.Series[1].Values)[0]; $trend = @($plot.Chart.Series[2].Values); $goal = @($plot.Chart.Series[3].Values)[2]
  if($average -ne 30 -or $goal -ne 30 -or [Math]::Abs($trend[0]-5) -gt .01 -or [Math]::Abs($trend[2]-55) -gt .01) { throw 'Average, trend or goal line values are wrong' }
 }
 if($linePlots[0].Chart.Series[0].Fill -ne [Windows.Media.Brushes]::Transparent -or [Math]::Abs($linePlots[1].Chart.Series[0].Fill.Opacity-0.4) -gt .001) { throw 'Line should be unfilled and area filled at the chosen opacity' }
 $dates = [PlotFixture]::MakeDates([LandingPage.Settings.StatisticsBreakdown]::PlaytimeOverTime); $genres = [PlotFixture]::MakeDates([LandingPage.Settings.StatisticsBreakdown]::Genres)
 $grid.Children.Clear(); [void]$grid.Children.Add($dates); [void]$grid.Children.Add($genres); $grid.Columns = 2
 function Pump-Chart { $until = [datetime]::UtcNow.AddSeconds(1); while([datetime]::UtcNow -lt $until) { $window.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle); Start-Sleep -Milliseconds 20 } }
 function Get-DateLabels($plot) { $found = [Collections.Generic.List[object]]::new(); $queue = [Collections.Generic.Queue[object]]::new(); $queue.Enqueue($plot.Chart)
  while($queue.Count) { $node = $queue.Dequeue(); if($node -is [Windows.Controls.TextBlock] -and $node.Text -like "* Nov" -and $node.Visibility -eq "Visible") { $found.Add([pscustomobject]@{ Left = $node.TranslatePoint([Windows.Point]::new(0,0),$plot).X; Width = $node.ActualWidth }) }; for($i = 0; $i -lt [Windows.Media.VisualTreeHelper]::GetChildrenCount($node); $i++) { $queue.Enqueue([Windows.Media.VisualTreeHelper]::GetChild($node,$i)) } }
  @($found | Sort-Object Left) }
 Pump-Chart; $labels = @(Get-DateLabels $dates)
 if($labels.Count -lt 3) { throw "Only $($labels.Count) dates are shown" }
 for($i = 1; $i -lt $labels.Count; $i++) { if($labels[$i].Left -lt $labels[$i-1].Left+$labels[$i-1].Width) { throw "Dates overlap ($($labels.Count) labels)" } }
 if($genres.Chart.AxisX[0].Separator.Step -ne 1) { throw "Names that are not dates were left out" }
 $narrow = $dates.Chart.AxisX[0].Separator.Step; $grid.Children.Remove($genres); $grid.Columns = 1; $window.Width = 2400; Pump-Chart
 if($dates.Chart.AxisX[0].Separator.Step -ge $narrow) { throw "A wider chart does not show more dates" }
 "PASS: dates below a chart never overlap ($($labels.Count) of 30 shown when narrow), and other names are all kept."
 "PASS: line and area charts with average, trend and goal lines."
 "PASS: all four LiveCharts styles rendered real series with glossy fills and bounded height. Preview: $path"
} finally { $window.Close() }
