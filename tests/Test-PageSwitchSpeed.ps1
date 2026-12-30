# Run -STA. Step 26.2, waits at a page switch: the picture of the old page draws panel shadows small (Controls/PanelPlateHost.cs)
# and pictures kept as web addresses are downloaded on worker threads (Controls/CoverLoader.cs).
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$ErrorActionPreference = 'Stop'
$build = Join-Path (Split-Path $PSScriptRoot -Parent) 'source/StartPage/bin/Release'
Add-Type -AssemblyName PresentationFramework
foreach ($name in @('Newtonsoft.Json','Playnite.SDK','StartPage.SDK','StartPage.SDK.Async','felixkmh.PlayniteCommon','StartPagePlugin')) { [void][Reflection.Assembly]::LoadFrom((Join-Path $build ($name + '.dll'))) }
Add-Type -TypeDefinition @'
using System; using System.Collections.Concurrent; using System.Threading;
public static class FakeWeb {
    public static string File; public static int Wait = 300; public static readonly ConcurrentQueue<string> Asked = new ConcurrentQueue<string>(); public static readonly ConcurrentQueue<int> Threads = new ConcurrentQueue<int>();
    public static string Get(string url) { Asked.Enqueue(url); Threads.Enqueue(Thread.CurrentThread.ManagedThreadId); Thread.Sleep(Wait); if (url.Contains("throws")) throw new InvalidOperationException("offline"); return url.Contains("missing") ? "" : File; }
    public static Func<string,string> Download { get { return Get; } }
}
'@
$static = [Reflection.BindingFlags]'NonPublic,Public,Static'; $instance = [Reflection.BindingFlags]'NonPublic,Public,Instance'
$assembly = [LandingPage.LandingPageExtension].Assembly
function Pump { [Windows.Threading.Dispatcher]::CurrentDispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle) }
function Wait-For([scriptblock]$check,$label) { $watch = [Diagnostics.Stopwatch]::StartNew(); while (!(& $check)) { if ($watch.ElapsedMilliseconds -gt 10000) { throw $label }; Pump; Start-Sleep -Milliseconds 10 } }
# As in Playnite: work that waited for a worker continues on the interface thread.
[Threading.SynchronizationContext]::SetSynchronizationContext([Windows.Threading.DispatcherSynchronizationContext]::new([Windows.Threading.Dispatcher]::CurrentDispatcher))
$temp = Join-Path ([IO.Path]::GetTempPath()) ('StartPageSwitch-' + [guid]::NewGuid().ToString('N')); [void][IO.Directory]::CreateDirectory($temp)
$window = [Windows.Window]::new(); $window.Width = 1300; $window.Height = 800; $window.ShowActivated = $false; $window.WindowStyle = 'None'
try {
    # ---- the picture of the page ----
    $scene = [Windows.Controls.Grid]::new(); $scene.Background = [Windows.Media.LinearGradientBrush]::new([Windows.Media.Colors]::SteelBlue,[Windows.Media.Colors]::Beige,20)
    foreach ($i in 0..2) { $scene.ColumnDefinitions.Add([Windows.Controls.ColumnDefinition]::new()) }; foreach ($i in 0..1) { $scene.RowDefinitions.Add([Windows.Controls.RowDefinition]::new()) }
    foreach ($i in 0..5) {
        $look = [LandingPage.Models.Layout.PanelAppearance]::new(); $look.Enabled = $true; $look.Background = '#203040'; $look.BackgroundOpacity = .55; $look.Shadow = $true; $look.ShadowBlur = 28; $look.ShadowDepth = 6; $look.ShadowOpacity = .7; $look.Margin = 22; $look.CornerRadius = 14; $look.BorderWidth = 2; $look.BorderColor = '#FFFFFF'
        $cell = [Windows.Controls.Grid]::new(); [Windows.Controls.Grid]::SetColumn($cell,$i % 3); [Windows.Controls.Grid]::SetRow($cell,[int][Math]::Floor($i / 3))
        $panel = [Windows.Controls.Border]::new(); $text = [Windows.Controls.TextBlock]::new(); $text.Text = 'Sharp text ' * 30; $text.TextWrapping = 'Wrap'; $text.Foreground = 'White'; $panel.Child = $text
        [void]$cell.Children.Add($panel); [void]$scene.Children.Add($cell); [LandingPage.Controls.PanelAppearanceFrame]::SetAppearance($panel,$look)
    }
    $window.Content = $scene; $window.Show(); Pump
    $hostType = $assembly.GetType('LandingPage.Controls.PanelPlateHost')
    $drawSmall = $hostType.GetMethod('DrawSmall',$static); $restore = $hostType.GetMethod('Restore',$instance)
    function Picture {
        $visual = [Windows.Media.DrawingVisual]::new(); $context = $visual.RenderOpen(); $area = [Windows.Rect]::new(0,0,$scene.ActualWidth,$scene.ActualHeight); $brush = [Windows.Media.VisualBrush]::new($scene); $brush.ViewboxUnits = 'Absolute'; $brush.Viewbox = $area; $brush.Stretch = 'Fill'; $context.DrawRectangle($brush,$null,$area); $context.Close()
        $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new([int]$scene.ActualWidth,[int]$scene.ActualHeight,96,96,[Windows.Media.PixelFormats]::Pbgra32); $bitmap.Render($visual)
        $bytes = [byte[]]::new($bitmap.PixelWidth * 4 * $bitmap.PixelHeight); $bitmap.CopyPixels($bytes,$bitmap.PixelWidth * 4,0); ,$bytes
    }
    function Compare-Picture($a,$b) { $worst = 0; $sum = 0; $n = 0; for ($at = 0; $at -lt $a.Length; $at += 211) { $gap = [Math]::Abs([int]$a[$at] - [int]$b[$at]); $sum += $gap; $n++; if ($gap -gt $worst) { $worst = $gap } }; [pscustomobject]@{ Average = $sum / $n; Worst = $worst } }
    [void](Picture); $full = $null; $small = $null; $fullMs = $smallMs = [long]::MaxValue
    foreach ($pass in 1..4) {
        $watch = [Diagnostics.Stopwatch]::StartNew(); $full = Picture; $fullMs = [Math]::Min($fullMs,$watch.ElapsedMilliseconds)
        $watch = [Diagnostics.Stopwatch]::StartNew(); $plates = $drawSmall.Invoke($null,@($scene)); $count = $plates.Count
        try { $small = Picture } finally { foreach ($plate in $plates) { [void]$restore.Invoke($plate,$null) } }
        $smallMs = [Math]::Min($smallMs,$watch.ElapsedMilliseconds)
    }
    if ($count -ne 6) { throw "$count of 6 panels were drawn small" }
    $gap = Compare-Picture $full $small; $after = Compare-Picture $full (Picture)
    # What leaving the shadows out would look like: the check has to be able to see them.
    $plateList = $drawSmall.Invoke($null,@($scene)); foreach ($plate in $plateList) { $plate.Opacity = 0 }; $without = Compare-Picture $full (Picture); foreach ($plate in $plateList) { $plate.ClearValue([Windows.UIElement]::OpacityProperty); [void]$restore.Invoke($plate,$null) }
    if ($without.Average -lt 5) { throw 'The comparison does not notice missing panels' }
    if ($gap.Average -gt 1.5) { throw "The page picture changed: average $($gap.Average), worst $($gap.Worst)" }
    if ($after.Worst -gt 1) { throw "The panels were not put back: worst $($after.Worst)" }
    if ($smallMs -ge $fullMs) { throw "Drawing the shadows small is not faster: $fullMs ms full, $smallMs ms small" }
    "PASS: the page picture looks the same with small shadows (average $([Math]::Round($gap.Average,2)), worst $($gap.Worst) of 255; without panels $([Math]::Round($without.Average,1))), the panels are put back, $fullMs ms full and $smallMs ms small."
    # Hovering a Glass panel must not draw its frost and shadow again.
    $glass = [LandingPage.Models.Layout.PanelAppearance]::new(); $glass.Enabled = $true; $glass.ApplyPreset('Glass'); $glass.HoverDuration = 0; $glass.RespectWindowsAnimations = $false
    $glassCell = [Windows.Controls.Grid]::new(); $glassPanel = [Windows.Controls.Border]::new(); [void]$glassCell.Children.Add($glassPanel); [void]$scene.Children.Add($glassCell); [LandingPage.Controls.PanelAppearanceFrame]::SetAppearance($glassPanel,$glass); Pump
    $controller = $glassPanel.GetValue([LandingPage.Controls.PanelAppearanceFrame].GetField('ControllerProperty',$static).GetValue($null))
    $fill = $controller.GetType().GetField('background',$instance).GetValue($controller); $hover = $controller.GetType().GetMethod('SetHover',$instance)
    if ($glassPanel.Background.Opacity -ne 0) { throw 'A panel is brightened without the mouse' }
    [void]$hover.Invoke($controller,@($true)); Pump
    if ($fill.HasAnimatedProperties) { throw 'Hovering changes the cached plate' }
    $together = 1 - (1 - $glass.BackgroundOpacity) * (1 - $glassPanel.Background.Opacity)
    if ([Math]::Abs($together - $glass.BackgroundOpacity - $glass.HoverBrighten) -gt .001) { throw "Hovering brightens to $together" }
    [void]$hover.Invoke($controller,@($false)); Pump; if ($glassPanel.Background.Opacity -ne 0) { throw 'The brightening stays after the mouse left' }
    'PASS: hovering brightens a panel as before without drawing its frost and shadow again.'
    $scene.Children.Clear(); Pump
    if ($hostType.GetField('loaded',$static).GetValue($null).Count -ne 0) { throw 'Removed panels are still remembered' }
    'PASS: removed panels are not remembered.'

    # ---- media on another thread (the launch intro) ----
    Add-Type -ReferencedAssemblies WindowsBase,PresentationCore,PresentationFramework,System.Xaml -TypeDefinition 'public static class OtherThread { public static object Made; public static void Make(System.Type type) { var ready = new System.Threading.ManualResetEvent(false); var t = new System.Threading.Thread(() => { Made = System.Activator.CreateInstance(type); ready.Set(); System.Windows.Threading.Dispatcher.Run(); }); t.SetApartmentState(System.Threading.ApartmentState.STA); t.IsBackground = true; t.Start(); ready.WaitOne(); } }'
    [OtherThread]::Make($assembly.GetType('LandingPage.Controls.BackgroundMediaArtwork'))
    [void][OtherThread]::Made.GetType().GetMethod('GameStateChanged',$instance).Invoke([OtherThread]::Made,@($null,[EventArgs]::Empty))
    [OtherThread]::Made.Dispatcher.InvokeShutdown()
    'PASS: performance changes reach media on another thread without an error.'

    # ---- pictures from the web ----
    [FakeWeb]::File = Join-Path $temp 'art.png'
    $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new(); $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create([Windows.Media.Imaging.BitmapSource]::Create(640,360,96,96,[Windows.Media.PixelFormats]::Bgr32,$null,[byte[]]::new(640*360*4),640*4)))
    $stream = [IO.File]::Create([FakeWeb]::File); $encoder.Save($stream); $stream.Close()
    $converterType = [LandingPage.Converters.ShelfArtworkConverter]; $converterType.GetField('WebDownload',$static).SetValue($null,[FakeWeb]::Download)
    $default = [Windows.Media.DrawingImage]::new(); $window.Resources['DefaultGameCover'] = $default
    $row = [Windows.Controls.StackPanel]::new(); $window.Content = $row
    function Add-Image($file) { $image = [Windows.Controls.Image]::new(); [void]$row.Children.Add($image); $request = [LandingPage.Controls.CoverRequest]::new(); $request.File = $file; $request.Width = 160; $request.Height = 90; [LandingPage.Controls.CoverLoader]::SetRequest($image,$request); $image }
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $images = @(foreach ($i in 1..5) { Add-Image "https://example.invalid/$i.png" }) + @(Add-Image 'https://example.invalid/1.png')
    $held = $watch.ElapsedMilliseconds
    if ($held -ge 300) { throw "Five web pictures held the interface for $held ms" }
    Wait-For { !($images | Where-Object { $_.Source -isnot [Windows.Media.Imaging.BitmapSource] }) } 'The web pictures were not shown'
    if ([FakeWeb]::Asked.Count -ne 5) { throw "Five addresses were downloaded $([FakeWeb]::Asked.Count) times" }
    if ([FakeWeb]::Threads -contains [Threading.Thread]::CurrentThread.ManagedThreadId) { throw 'A picture was downloaded on the interface thread' }
    if ($images[0].Source.PixelWidth -ge 640) { throw 'A web picture is kept larger than it is shown' }
    $again = Add-Image 'https://example.invalid/2.png'; if ($again.Source -isnot [Windows.Media.Imaging.BitmapSource] -or [FakeWeb]::Asked.Count -ne 5) { throw 'A downloaded picture was not shown at once' }
    "PASS: five web pictures (1500 ms of downloads) held the interface for $held ms, are downloaded once each on workers, sized for their card and shown at once the next time."
    $failed = @((Add-Image 'https://example.invalid/missing.png'),(Add-Image 'https://example.invalid/throws.png')); Wait-For { !($failed | Where-Object { $_.Source -ne $default }) } 'A failed download does not show the default cover'
    $asked = [FakeWeb]::Asked.Count; $retry = Add-Image 'https://example.invalid/missing.png'; Wait-For { [FakeWeb]::Asked.Count -eq $asked + 1 -and $retry.Source -eq $default } 'A failed download was not tried again'
    'PASS: a failed download shows the default cover and is tried again the next time.'
    # A card that got another game while its picture was downloading keeps the new one; without a request the style's picture returns.
    $image = Add-Image 'https://example.invalid/slow.png'; $image.ClearValue([LandingPage.Controls.CoverLoader]::RequestProperty); Pump; Start-Sleep -Milliseconds 500; Pump
    if ($image.Source -ne $default) { throw 'An outdated download replaced the picture' }
    $styled = [Windows.Controls.Image]::new(); $style = [Windows.Style]::new([Windows.Controls.Image]); $own = [Windows.Media.DrawingImage]::new(); $style.Setters.Add([Windows.Setter]::new([Windows.Controls.Image]::SourceProperty,$own)); $styled.Style = $style; [void]$row.Children.Add($styled)
    $request = [LandingPage.Controls.CoverRequest]::new(); $request.File = 'https://example.invalid/2.png'; $request.Width = 160; $request.Height = 90
    [LandingPage.Controls.CoverLoader]::SetRequest($styled,$request); if ($styled.Source -eq $own) { throw 'The requested picture is not shown' }
    $styled.ClearValue([LandingPage.Controls.CoverLoader]::RequestProperty); if ($styled.Source -ne $own) { throw 'The picture of the style did not return' }
    'PASS: outdated downloads are ignored and the picture of the style returns without a request.'
    # No shelf template may load a picture while the page is laid out.
    foreach ($view in 'ShelveView','StackedGameCard','MostPlayedView') {
        $xaml = Get-Content (Join-Path $PSScriptRoot "../source/StartPage/Views/$view.xaml") -Raw
        if ($xaml -match 'Property="Source"><Setter.Value><MultiBinding Converter="\{StaticResource ShelfArtworkConverter' -or $xaml -match '<Image.Source><MultiBinding Converter="\{StaticResource ShelfArtworkConverter') { throw "$view still loads pictures on the interface thread" }
    }
    'PASS: shelves, the banner stack and Most played ask for their artwork through the background loader.'

    # ---- transition media ----
    # Moving the media layer over the window raises Unloaded and Loaded late: the opened GIF has to stay open.
    $gif = Join-Path $temp 'transition.gif'; $encoder = [Windows.Media.Imaging.GifBitmapEncoder]::new()
    foreach ($shade in 0,120,240) { $pixels = [byte[]]::new(64*36*4); for ($at = 0; $at -lt $pixels.Length; $at++) { $pixels[$at] = $shade }; $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create([Windows.Media.Imaging.BitmapSource]::Create(64,36,96,96,[Windows.Media.PixelFormats]::Bgr32,$null,$pixels,64*4))) }
    $stream = [IO.File]::Create($gif); $encoder.Save($stream); $stream.Close()
    $places = [Windows.Controls.Grid]::new(); $from = [Windows.Controls.Grid]::new(); $to = [Windows.Controls.Grid]::new(); [void]$places.Children.Add($from); [void]$places.Children.Add($to); $window.Content = $places
    $layer = [LandingPage.Controls.TransitionMediaLayer]::new(); [void]$from.Children.Add($layer); Pump
    $artwork = $layer.Artwork; $generation = $artwork.GetType().GetField('generation',$instance); $script:ready = 0; $script:late = 0
    $artwork.add_MediaReady({ $script:ready++ }); $artwork.add_Loaded({ $script:late++ })
    $from.Children.Remove($layer); [void]$to.Children.Add($layer)
    [void]$layer.Prepare([LandingPage.Settings.TransitionMediaSettings]::new(),$gif,$true); $opened = $generation.GetValue($artwork); $layer.Start()
    Wait-For { $script:ready -ge 1 -and $script:late -ge 1 } 'The moved transition GIF did not open'
    $watch = [Diagnostics.Stopwatch]::StartNew(); while ($watch.ElapsedMilliseconds -lt 400) { Pump; Start-Sleep -Milliseconds 10 }
    if ($generation.GetValue($artwork) -ne $opened -or $script:ready -ne 1) { throw "The transition GIF was opened again after moving (ready $($script:ready) times)" }
    $to.Children.Remove($layer); Pump
    if ($artwork.GetType().GetField('cancellation',$instance).GetValue($artwork)) { throw 'Removed transition media stayed open' }
    'PASS: a transition GIF is opened once when its layer moves over the window, and closed when it is removed.'
} finally { $window.Close(); Remove-Item $temp -Recurse -Force -ErrorAction SilentlyContinue }
