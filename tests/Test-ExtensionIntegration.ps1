# Run -STA. Step 25.10: compatibility with other extensions. The extension catalog, the Extension element widget
# (hosts another extension's theme element for the hovered/selected/last played game; a compiled stand-in extension
# plays the other extension), the UniPlaySong bridge (pauses its music while a StartPage video with sound plays) and
# the Extensions settings page with one tab per extension.
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$ErrorActionPreference = 'Stop'
$build = Join-Path (Split-Path $PSScriptRoot -Parent) 'source/StartPage/bin/Release'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
foreach ($name in @('Newtonsoft.Json','Playnite.SDK','StartPage.SDK','StartPage.SDK.Async','felixkmh.PlayniteCommon','StartPagePlugin')) { [void][Reflection.Assembly]::LoadFrom((Join-Path $build ($name + '.dll'))) }
function Pump($milliseconds = 30) {
    $until = [datetime]::UtcNow.AddMilliseconds($milliseconds)
    do { $frame = [Windows.Threading.DispatcherFrame]::new(); [void][Windows.Threading.Dispatcher]::CurrentDispatcher.BeginInvoke([Windows.Threading.DispatcherPriority]::Background,[Action]{ $frame.Continue = $false }); [Windows.Threading.Dispatcher]::PushFrame($frame); Start-Sleep -Milliseconds 5 } while ([datetime]::UtcNow -lt $until)
}
$json = [Newtonsoft.Json.JsonConvert]
$Catalog = [LandingPage.Utils.ExtensionCatalog]
$Bridge = [LandingPage.Utils.UniPlaySongBridge]

# A stand-in extension: GetGameViewControl returns a PluginUserControl that records the games it was given.
$wpf = @('PresentationFramework','PresentationCore','WindowsBase','System.Xaml') | ForEach-Object { [Reflection.Assembly]::LoadWithPartialName($_).Location }
$refs = $wpf + @((Join-Path $build 'Playnite.SDK.dll'),'System.dll','System.Core.dll')
Add-Type -ReferencedAssemblies $refs -TypeDefinition @"
using System; using System.Collections.Generic; using System.Windows.Controls;
using Playnite.SDK; using Playnite.SDK.Controls; using Playnite.SDK.Models; using Playnite.SDK.Plugins;
public class FakeElement : PluginUserControl {
    public List<string> Games = new List<string>();
    public FakeElement() { Content = new TextBlock { Text = "fake element" }; }
    public override void GameContextChanged(Game oldContext, Game newContext) { Games.Add(newContext == null ? "(none)" : newContext.Name); }
}
// Built like Playnite's own: a plugin's API object, the root they share, its extension factory and the registered elements.
public class FakeSupport { public Plugin Source { get; set; } public List<string> ElementList { get; set; } }
public class FakeFactory { public List<FakeSupport> CustomElementList = new List<FakeSupport>(); }
public class FakeRootApi { private readonly FakeFactory extensions = new FakeFactory(); public FakeFactory Factory { get { return extensions; } } }
public class FakeApi { public FakeRootApi RootApi { get; set; } }
public class FakeExtension : GenericPlugin {
    public static Guid FakeId = Guid.Parse("a1b2c3d4-e5f6-7890-abcd-ef1234567890"); // UniPlaySong's id, so the catalog knows it
    public int Calls; public FakeElement Last; public bool Throw;
    private readonly FakeSettings settings = new FakeSettings(); public FakeSettings Settings { get { return settings; } }
    public FakeExtension() : base(null) { }
    public override Guid Id { get { return FakeId; } }
    public override Control GetGameViewControl(GetGameViewControlArgs args) {
        Calls++;
        if (Throw) throw new InvalidOperationException("broken extension");
        if (args.Name == "MusicControl" || args.Name == "TypedElement") { Last = new FakeElement(); return Last; }
        return null;
    }
}
public class FakeSettings { public bool ThemeOverlayActive { get; set; } }
public class OtherWithElements : GenericPlugin { public static Guid OtherId = Guid.Parse("11111111-2222-3333-4444-000000000001"); public OtherWithElements() : base(null) { } public override Guid Id { get { return OtherId; } } }
public class OtherWithout : GenericPlugin { public static Guid OtherId = Guid.Parse("11111111-2222-3333-4444-000000000002"); public OtherWithout() : base(null) { } public override Guid Id { get { return OtherId; } } }
"@

# ---------------------------------------------------------------- catalog
$known = @($Catalog::Known)
$ids = @($known | ForEach-Object Id)
if ($known.Count -ne 9 -or @($ids | Select-Object -Unique).Count -ne 9) { throw "The catalog should list nine extensions with distinct ids ($($known.Count))" }
foreach ($item in $known) { if (!$item.Name -or !$item.Author -or $item.Url -notlike 'https://github.com/*' -or !$item.Uses) { throw "Catalog entry $($item.Name) is incomplete" } }
$names = ($known | ForEach-Object Name) -join ','
foreach ($expected in 'Splash Plus','Extra Metadata Loader','HowLongToBeat','Steam News and Players Viewer','Screenshot Utilities','Steam Store Screenshots Viewer','ImageRotater','UniPlaySong','Playnite Wrapped') { if ($names -notmatch [regex]::Escape($expected)) { throw "The catalog lacks $expected" } }
if (@($known | Where-Object { $_.Name -ne 'Splash Plus' -and $_.Elements.Count -eq 0 }).Count) { throw 'Every extension except Splash Plus should list its theme elements' }
if ($Catalog::Find($Catalog::HowLongToBeatId).Elements.Name -notcontains 'PluginProgressBar' -or $Catalog::Find($Catalog::ExtraMetadataLoaderId).Elements.Name -notcontains 'VideoLoaderControl') { throw 'Known element names are missing' }
$Catalog::InstalledPlugins = [Func[Collections.Generic.IEnumerable[Playnite.SDK.Plugins.Plugin]]]{ ,([Playnite.SDK.Plugins.Plugin[]]@()) }
if ($Catalog::IsInstalled($Catalog::UniPlaySongId) -or $Catalog::Status($Catalog::UniPlaySongId) -notmatch 'not installed') { throw 'A missing extension is not reported as not installed' }
$fake = [FakeExtension]::new()
$Catalog::InstalledPlugins = [Func[Collections.Generic.IEnumerable[Playnite.SDK.Plugins.Plugin]]]{ ,([Playnite.SDK.Plugins.Plugin[]]@($fake)) }
if (!$Catalog::IsInstalled($Catalog::UniPlaySongId) -or $Catalog::Status($Catalog::UniPlaySongId) -notmatch 'UniPlaySong .*is installed') { throw "An installed extension is not reported: $($Catalog::Status($Catalog::UniPlaySongId))" }
'PASS: catalog of nine extensions with authors, links, uses and theme elements; installed and missing status.'

# ---------------------------------------------------------------- settings
$options = [LandingPage.Settings.ExtensionElementSettings]::new()
if ($options.ExtensionId -ne [guid]::Empty -or $options.Source -ne 'DashboardDefault' -or $options.HoverDelayMs -ne 300 -or !$options.KeepLastHovered -or $options.Zoom -ne 1 -or !$options.Stretch -or $options.HasElement) { throw 'Extension element defaults are wrong' }
$options.Zoom = 9; $options.HoverDelayMs = -5; if ($options.Zoom -ne 3 -or $options.HoverDelayMs -ne 0) { throw 'Extension element values are not clamped' }
$options.ExtensionId = $Catalog::HowLongToBeatId; $options.ElementName = ' PluginProgressBar '; $options.Source = 'LastPlayed'
$copy = $json::DeserializeObject($json::SerializeObject($options),[LandingPage.Settings.ExtensionElementSettings])
if ($copy.ExtensionId -ne $Catalog::HowLongToBeatId -or $copy.ElementName -ne 'PluginProgressBar' -or $copy.Source -ne 'LastPlayed' -or $json::SerializeObject($options) -match 'HasElement') { throw 'Extension element settings did not round-trip' }
$copy.ResetOptions(); if ($copy.Source -ne 'DashboardDefault' -or $copy.Zoom -ne 1 -or $copy.ElementName -ne 'PluginProgressBar') { throw 'Reset changed the element or missed an option' }
$props = [LandingPage.Models.Layout.ViewProperties]::new(); $props.ViewId = 'ExtensionElement'; $props.ExtensionElementSettings.ElementName = 'Cover'
$propsJson = $json::SerializeObject($props)
if ($propsJson -notmatch 'ExtensionElementSettings' -or $json::DeserializeObject($propsJson,[LandingPage.Models.Layout.ViewProperties]).ExtensionElementSettings.ElementName -ne 'Cover') { throw 'Panel settings do not keep the extension element' }
$props.ViewId = 'TextWidget'; if ($json::SerializeObject($props) -match 'ExtensionElementSettings') { throw 'Other widgets save extension element settings' }
$launchProperty = [LandingPage.LandingPageSettings].GetProperty('Extensions')
$integration = $launchProperty.GetValue($json::DeserializeObject('{}',[LandingPage.LandingPageSettings]))
if (!$integration -or !$integration.PauseUniPlaySongForVideos -or $integration.UniPlaySongResumeDelayMs -ne 600) { throw 'Settings saved before step 25.10 do not load with the extension defaults' }
$integration.UniPlaySongResumeDelayMs = 99999; $integration.UniPlaySongMinimumVolume = 5; if ($integration.UniPlaySongResumeDelayMs -ne 10000 -or $integration.UniPlaySongMinimumVolume -ne 1) { throw 'UniPlaySong values are not clamped' }
$integration.ResetUniPlaySong(); if ($integration.UniPlaySongResumeDelayMs -ne 600 -or $integration.UniPlaySongMinimumVolume -ne .02) { throw 'UniPlaySong reset is wrong' }
'PASS: extension element and extension settings defaults, limits, round-trip, panel storage, older configs and reset.'

# ---------------------------------------------------------------- the widget
$window = [Windows.Window]::new(); $window.Width = 420; $window.Height = 300; $window.Left = -3000; $window.ShowActivated = $false; $window.Show(); Pump 60
try {
    $script:selected = [Playnite.SDK.Models.Game]::new('Selected game'); $script:hovered = $null; $script:last = [Playnite.SDK.Models.Game]::new('Last played')
    $view = [LandingPage.Views.ExtensionElementView]::new()
    $view.SelectedGame = [Func[Playnite.SDK.Models.Game]]{ $script:selected }
    $view.HoveredGame = [Func[bool,Playnite.SDK.Models.Game]]{ param($keep) $script:hovered }
    $view.LastPlayedGame = [Func[Playnite.SDK.Models.Game]]{ $script:last }
    $view.FindPlugin = [Func[guid,Playnite.SDK.Plugins.Plugin]]{ param($id) if ($id -eq [FakeExtension]::FakeId) { $fake } else { $null } }
    $window.Content = $view; Pump 60
    if ($view.Message -notmatch 'Choose an extension') { throw "An empty widget should ask for an extension: $($view.Message)" }
    $view.Settings.HoverDelayMs = 0
    $view.Settings.ExtensionId = [FakeExtension]::FakeId; $view.Settings.ElementName = 'MusicControl'; Pump 40
    if (!($view.Element -is [FakeElement]) -or $view.Element.GameContext.Name -ne 'Selected game' -or $view.Message) { throw "The element was not hosted for the selected game (message: $($view.Message))" }
    $script:hovered = [Playnite.SDK.Models.Game]::new('Hovered game'); $view.UpdateGame()
    if ($view.Element.GameContext.Name -ne 'Hovered game') { throw 'The hovered game did not win over the selected game' }
    $calls = $fake.Calls; $view.Settings.Source = 'Selected'; Pump 30
    if ($view.Element.GameContext.Name -ne 'Selected game' -or $fake.Calls -ne $calls) { throw 'Switching the source rebuilt the element or kept the hovered game' }
    $view.Settings.Source = 'LastPlayed'; Pump 30; if ($view.Element.GameContext.Name -ne 'Last played') { throw 'Last played source failed' }
    $script:last = $null; $view.UpdateGame(); if ($view.Message -notmatch 'No game has been played') { throw "No last played game should say so: $($view.Message)" }
    $script:last = [Playnite.SDK.Models.Game]::new('Back again'); $view.UpdateGame(); if ($view.Message) { throw 'The message stayed after a game came back' }
    $view.Settings.Zoom = 1.5; Pump 20
    $hostControl = [Windows.Media.VisualTreeHelper]::GetParent($view.Element); while ($hostControl -and !($hostControl -is [Windows.Controls.ContentControl] -and $hostControl -ne $view)) { $hostControl = [Windows.Media.VisualTreeHelper]::GetParent($hostControl) }
    if (!$hostControl -or $hostControl.LayoutTransform.ScaleX -ne 1.5) { throw 'Zoom did not scale the element' }
    $view.Settings.ShowGameName = $true; Pump 20; if ($view.FindName('x') -ne $null -or $view.Content.Children[0].Text -ne 'Back again') { throw 'The game name is not shown' }
    # Missing pieces: an element the extension does not have, a missing extension, a throwing extension.
    $view.Settings.ElementName = 'NoSuchElement'; Pump 30; if ($view.Element -or $view.Message -notmatch 'has no element called NoSuchElement') { throw "An unknown element should say so: $($view.Message)" }
    $view.Settings.ElementName = 'TypedElement'; Pump 30; if (!($view.Element -is [FakeElement])) { throw 'A typed element name of an extension was not hosted' }
    $view.Settings.ExtensionId = $Catalog::HowLongToBeatId; Pump 30; if ($view.Element -or $view.Message -notmatch 'HowLongToBeat is not installed') { throw "A missing extension should say so: $($view.Message)" }
    $fake.Throw = $true; $view.Settings.ExtensionId = [FakeExtension]::FakeId; Pump 30
    if ($view.Element -or $view.Message -notmatch 'could not be created') { throw "A throwing extension should be caught: $($view.Message)" }
    $fake.Throw = $false
    $view.Settings.ShowMessages = $false; $view.Settings.ElementName = 'NoSuch2'; Pump 30; if ($view.MessageText.Visibility -eq 'Visible') { throw 'Messages stay visible when turned off' }
    'PASS: extension element widget hosts the element for the hovered, selected or last played game, zooms, names the game, and explains missing extensions, elements and errors.'
    # Owner report: a widget moved onto another panel kept saying to choose an extension. While a panel moves, the view's
    # settings binding falls back to a blank placeholder; once real settings were shown, that placeholder is ignored.
    $moved = [LandingPage.Views.ExtensionElementView]::new(); $moved.FindPlugin = $view.FindPlugin
    $moved.SelectedGame = [Func[Playnite.SDK.Models.Game]]{ $script:selected }; $moved.HoveredGame = [Func[bool,Playnite.SDK.Models.Game]]{ param($keep) $null }
    $placeholder = $moved.Settings
    $real = [LandingPage.Settings.ExtensionElementSettings]::new(); $real.ExtensionId = [FakeExtension]::FakeId; $real.ElementName = 'MusicControl'
    $window.Content = $moved; Pump 60; $moved.Settings = $real; Pump 60
    $element = $moved.Element; if (!($element -is [FakeElement])) { throw 'Test setup: the element was not built' }
    $moved.Settings = $placeholder; Pump 30
    if (!([object]::ReferenceEquals($moved.Element,$element)) -or $moved.Message) { throw "The blank placeholder replaced the element while moving: $($moved.Message)" }
    $moved.Settings = $real; Pump 30
    if (!([object]::ReferenceEquals($moved.Element,$element)) -or $moved.Message) { throw 'The moved widget did not keep its element' }
    'PASS: a moved Extension element keeps its element and settings.'


    # The editor lists the known extensions (installed marked) and other installed ones, and fills the first element.
    $editorSettings = [LandingPage.Settings.ExtensionElementSettings]::new()
    $editor = [LandingPage.Views.Settings.ExtensionElementSettingsView]::new(); $editor.DataContext = $editorSettings; $window.Content = $editor; Pump 80
    $choices = @($editor.FindName('ExtensionSelector').ItemsSource)
    if ($choices.Count -lt 8 -or @($choices | Where-Object { $_.Name -like '*(not installed)' }).Count -ne 7 -or @($choices | Where-Object Name -eq 'UniPlaySong').Count -ne 1) { throw "Editor extension choices are wrong: $(($choices | ForEach-Object Name) -join '; ')" }
    $editor.FindName('ExtensionSelector').SelectedItem = @($choices | Where-Object { $_.Id -eq $Catalog::HowLongToBeatId })[0]; Pump 30
    if ($editorSettings.ExtensionId -ne $Catalog::HowLongToBeatId -or $editorSettings.ElementName -ne 'PluginButton' -and $editorSettings.ElementName -ne 'PluginProgressBar') { throw "Choosing an extension did not pick its first element: $($editorSettings.ElementName)" }
    if (@($editor.FindName('ElementSelector').ItemsSource).Count -ne 3 -or $editor.FindName('ExtensionStatus').Text -notmatch 'not installed') { throw 'The element list or status did not follow the extension' }
    # Owner request: only extensions that have elements. Playnite's list of registered elements decides and names them.
    $with = [OtherWithElements]::new(); $without = [OtherWithout]::new()
    $Catalog::InstalledPlugins = [Func[Collections.Generic.IEnumerable[Playnite.SDK.Plugins.Plugin]]]{ ,([Playnite.SDK.Plugins.Plugin[]]@($fake,$with,$without)) }
    $api = [FakeApi]::new(); $api.RootApi = [FakeRootApi]::new(); $support = [FakeSupport]::new(); $support.Source = $with; $support.ElementList = [Collections.Generic.List[string]]@('NowPlayingPanel','BigButton'); $api.RootApi.Factory.CustomElementList.Add($support)
    $read = $Catalog.GetMethod('ReadRegisteredElements',[Reflection.BindingFlags]'Static,NonPublic').Invoke($null,[object[]]@($api))
    if (!$read -or ($read[[OtherWithElements]::OtherId] -join ',') -ne 'NowPlayingPanel,BigButton') { throw 'Playnite''s list of registered elements was not read' }
    $registered = [Collections.Generic.Dictionary[guid,Collections.Generic.List[string]]]::new(); $list = [Collections.Generic.List[string]]::new(); $list.Add('NowPlayingPanel'); $list.Add('BigButton'); $registered[[OtherWithElements]::OtherId] = $list
    $Catalog::RegisteredElements = [Func[Collections.Generic.Dictionary[guid,Collections.Generic.List[string]]]]{ $registered }
    $others = @([LandingPage.Views.Settings.ExtensionElementSettingsView]::Choices() | Where-Object { $_.Name -like 'Other installed*' })
    if ($others.Count -ne 1 -or $others[0].Id -ne [OtherWithElements]::OtherId -or (@($others[0].Elements | ForEach-Object Name) -join ',') -ne 'NowPlayingPanel,BigButton') { throw "Only extensions with elements should be offered, with their elements: $(($others | ForEach-Object Name) -join '; ')" }
    $Catalog::RegisteredElements = [Func[Collections.Generic.Dictionary[guid,Collections.Generic.List[string]]]]{ $null }
    if (@([LandingPage.Views.Settings.ExtensionElementSettingsView]::Choices() | Where-Object { $_.Name -like 'Other installed*' }).Count -ne 2) { throw 'Without Playnite''s element list every other extension should be offered' }
    $Catalog::InstalledPlugins = [Func[Collections.Generic.IEnumerable[Playnite.SDK.Plugins.Plugin]]]{ ,([Playnite.SDK.Plugins.Plugin[]]@($fake)) }
    'PASS: the editor lists the extensions and their elements; other extensions only with elements (named from Playnite''s list).'
} finally { $window.Close() }

# ---------------------------------------------------------------- UniPlaySong bridge
$realRead = $Bridge::ReadFlag; $realWrite = $Bridge::WriteFlag
$script:flag = $false; $script:writes = 0; $script:installed = $true
$script:bridgeOptions = [LandingPage.Settings.ExtensionIntegrationSettings]::new(); $script:bridgeOptions.UniPlaySongResumeDelayMs = 0
$Bridge::OptionsSource = [Func[LandingPage.Settings.ExtensionIntegrationSettings]]{ $script:bridgeOptions }
$Bridge::ReadFlag = [Func[Nullable[bool]]]{ if ($script:installed) { [Nullable[bool]]$script:flag } else { $null } }
$Bridge::WriteFlag = [Action[bool]]{ param($value) $script:flag = $value; $script:writes++ }
$Bridge::Reset()
$a = [object]::new(); $b = [object]::new()
$Bridge::SetAudible($a,$true); if (!$script:flag -or !$Bridge::HoldsMusic) { throw 'An audible StartPage video did not pause UniPlaySong' }
$Bridge::SetAudible($b,$true); $Bridge::SetAudible($a,$false); if (!$script:flag -or $script:writes -ne 1) { throw 'The music came back while another video was still audible' }
$Bridge::SetAudible($b,$false); if ($script:flag -or $Bridge::HoldsMusic) { throw 'The music did not come back when no video was audible' }
# A theme already paused it: StartPage neither takes nor clears that pause.
$script:flag = $true; $script:writes = 0; $Bridge::SetAudible($a,$true); $Bridge::SetAudible($a,$false)
if (!$script:flag -or $script:writes -ne 0) { throw "StartPage changed a pause it did not make (writes $script:writes)" }
# Turned off, or UniPlaySong not installed: nothing.
$script:flag = $false; $script:bridgeOptions.PauseUniPlaySongForVideos = $false; $Bridge::SetAudible($a,$true); if ($script:flag) { throw 'The option off still paused the music' }
$Bridge::SetAudible($a,$false); $script:bridgeOptions.PauseUniPlaySongForVideos = $true
$script:installed = $false; $Bridge::SetAudible($a,$true); if ($script:flag -or $Bridge::HoldsMusic) { throw 'A missing UniPlaySong was paused' }
$Bridge::SetAudible($a,$false); $script:installed = $true
# The resume delay keeps the music paused between two videos.
$script:bridgeOptions.UniPlaySongResumeDelayMs = 300; $Bridge::SetAudible($a,$true); $Bridge::SetAudible($a,$false); Pump 60
if (!$script:flag) { throw 'The music came back before the resume delay' }
$Bridge::SetAudible($b,$true); Pump 400; if (!$script:flag) { throw 'The next video did not keep the music paused' }
$Bridge::SetAudible($b,$false); Pump 500; if ($script:flag) { throw 'The music did not come back after the resume delay' }
if ($Bridge::IsAudible($true,.8) -or $Bridge::IsAudible($false,.01) -or !$Bridge::IsAudible($false,.5)) { throw 'Audible volume rule is wrong' }
$Bridge::SetAudible($a,$true); $Bridge::Release(); if ($script:flag) { throw 'Release did not give the music back' }
$Bridge::Reset()
# The real flag through reflection: the stand-in UniPlaySong (installed above) has Settings.ThemeOverlayActive.
$Bridge::ReadFlag = $realRead; $Bridge::WriteFlag = $realWrite; $script:bridgeOptions.UniPlaySongResumeDelayMs = 0
$Bridge::SetAudible($a,$true); if (!$fake.Settings.ThemeOverlayActive) { throw 'The bridge did not set UniPlaySong''s ThemeOverlayActive' }
$Bridge::SetAudible($a,$false); if ($fake.Settings.ThemeOverlayActive) { throw 'The bridge did not clear UniPlaySong''s ThemeOverlayActive' }
$Bridge::Reset()
'PASS: UniPlaySong pauses while a StartPage video is audible, waits between videos, leaves a theme''s pause alone, and does nothing when off or not installed.'

# ---------------------------------------------------------------- settings page tabs
$info = [LandingPage.Controls.ExtensionInfoView]::new(); $info.ExtensionId = $Catalog::ImageRotaterId; $info.BeginInit(); $info.EndInit()
if ($info.StatusText.Text -notmatch 'ImageRotater is not installed' -or $info.UsesText.Text -notmatch 'database' -or $info.ElementsText.Text -notmatch 'Background, Cover, Logo' -or $info.Children[0] -ne $info.StatusText) { throw "The extension tab information is wrong: $($info.StatusText.Text)" }
'PASS: an extension tab shows its status, author, uses, notes and elements.'

# ---------------------------------------------------------------- images in HTML elements (owner report: Steam news without images)
# Steam news images point to a localized address that fails (404) and keep the working one in data-fallback-src; Playnite's
# HtmlRenderer does not fall back and its own loader fails. StartPage loads them through the bubbling ImageLoad event.
$renderer = @('E:/Programs/Playnite/HtmlRenderer.dll','E:/Programs/Playnite/HtmlRenderer.WPF.dll')
if (@($renderer | Where-Object { !(Test-Path $_) }).Count) { 'NOTE: Playnite''s HtmlRenderer was not found; HTML image check skipped.' }
else {
    foreach ($dll in $renderer) { [void][Reflection.Assembly]::LoadFrom($dll) }
    $png = [Windows.Media.Imaging.RenderTargetBitmap]::new(40,20,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $dv = [Windows.Media.DrawingVisual]::new(); $dc = $dv.RenderOpen(); $dc.DrawRectangle([Windows.Media.Brushes]::OrangeRed,$null,[Windows.Rect]::new(0,0,40,20)); $dc.Close(); $png.Render($dv)
    $enc = [Windows.Media.Imaging.PngBitmapEncoder]::new(); $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($png)); $ms = [IO.MemoryStream]::new(); $enc.Save($ms)
    Add-Type -ReferencedAssemblies @('System.dll','System.Core.dll') -TypeDefinition @"
using System; using System.Threading.Tasks;
public static class FakeImages { public static byte[] Png; public static int Asked;
    public static Func<string,Task<byte[]>> Delegate() { return address => { Asked++; return Task.FromResult(address.EndsWith("/english.png") ? null : Png); }; } }
"@
    [FakeImages]::Png = $ms.ToArray(); [LandingPage.Utils.HtmlImageLoader]::Download = [FakeImages]::Delegate()
    $htmlHost = [Windows.Controls.ContentControl]::new()
    if (![LandingPage.Utils.HtmlImageLoader]::Attach($htmlHost)) { throw 'The HTML image loader did not find HtmlRenderer' }
    $panel = New-Object TheArtOfDev.HtmlRenderer.WPF.HtmlPanel
    $panel.Background = [Windows.Media.Brushes]::Black
    $htmlHost.Content = $panel
    $panel.Text = '<html><body><style>img{width:40px;height:20px}</style><img src="https://clan.akamai.steamstatic.com/images/1/abc/english.png" data-fallback-src="https://clan.akamai.steamstatic.com/images/1/abc.png"><p style="color:white">News</p></body></html>'
    $htmlWindow = [Windows.Window]::new(); $htmlWindow.Width = 300; $htmlWindow.Height = 200; $htmlWindow.Left = -3000; $htmlWindow.ShowActivated = $false; $htmlWindow.Content = $htmlHost; $htmlWindow.Show()
    $until = [datetime]::UtcNow.AddSeconds(5); while ([LandingPage.Utils.HtmlImageLoader]::Loaded -lt 1 -and [datetime]::UtcNow -lt $until) { Pump 50 }
    Pump 200
    $shot = [Windows.Media.Imaging.RenderTargetBitmap]::new(60,40,96,96,[Windows.Media.PixelFormats]::Pbgra32); $shot.Render($panel)
    $pixels = [byte[]]::new(60*40*4); $shot.CopyPixels($pixels,60*4,0); $red = 0; for ($i = 0; $i -lt $pixels.Length; $i += 4) { if ($pixels[$i+2] -gt 200 -and $pixels[$i] -lt 80) { $red++ } }
    $htmlWindow.Close()
    if ([LandingPage.Utils.HtmlImageLoader]::Loaded -lt 1 -or [FakeImages]::Asked -ne 2 -or $red -lt 200) { throw "The HTML image was not loaded through the fallback (loaded $([LandingPage.Utils.HtmlImageLoader]::Loaded), asked $([FakeImages]::Asked), red pixels $red)" }
    'PASS: images in an extension element''s HTML load through StartPage, falling back to data-fallback-src when the address fails (Steam news).'
}
