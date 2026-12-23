# Run -STA. Step 25.10: StartPage's own widgets built on other extensions' data: HowLongToBeat times, Screenshots
# (Screenshot Utilities, Steam Store Screenshots Viewer), Trailer and Game logo (Extra Metadata Loader, ImageRotater),
# Music now playing (UniPlaySong), Steam news and Playnite Wrapped, plus ImageRotater and screenshots in the Image widget
# and ImageRotater artwork in the Featured game. The data readers run against a temporary copy of the extensions' folders.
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
$json = [Newtonsoft.Json.JsonConvert]
$Data = [LandingPage.Models.ExtensionData]
$Catalog = [LandingPage.Utils.ExtensionCatalog]
$root = Join-Path ([IO.Path]::GetTempPath()) ('sp-ext-widgets-' + [guid]::NewGuid()); $dataRoot = Join-Path $root 'ExtensionsData'; $configRoot = Join-Path $root 'Playnite'
function New-Png($path,$color) {
    [void][IO.Directory]::CreateDirectory((Split-Path $path))
    $visual = [Windows.Media.DrawingVisual]::new(); $dc = $visual.RenderOpen(); $dc.DrawRectangle([Windows.Media.SolidColorBrush]::new($color),$null,[Windows.Rect]::new(0,0,32,18)); $dc.Close()
    $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new(32,18,96,96,[Windows.Media.PixelFormats]::Pbgra32); $bitmap.Render($visual)
    $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new(); $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap)); $stream = [IO.File]::Create($path); $encoder.Save($stream); $stream.Dispose()
}
function Write-Json($path,$text) { [void][IO.Directory]::CreateDirectory((Split-Path $path)); [IO.File]::WriteAllText($path,$text) }

# Stand-in UniPlaySong player (the members StartPage reads from IMusicPlaybackService).
$refs = @((Join-Path $build 'Playnite.SDK.dll'),'System.dll')
Add-Type -ReferencedAssemblies $refs -TypeDefinition @"
using System; using Playnite.SDK.Models;
public class FakePlayback {
    public string CurrentSongPath { get; set; } public Game CurrentGame { get; set; } public bool IsPlaying { get; set; } public bool IsPaused { get; set; }
    public TimeSpan Position = TimeSpan.FromSeconds(30); public TimeSpan Total = TimeSpan.FromSeconds(120); public int Nexts; public string LastCall;
    public TimeSpan? GetCurrentSongCurrentTime() { return Position; } public TimeSpan? GetCurrentSongTotalTime() { return Total; }
    public static FakePlayback Current; public static object Get() { return Current; }
    public void Pause() { IsPaused = true; LastCall = "Pause"; } public void Resume() { IsPaused = false; IsPlaying = true; LastCall = "Resume"; } public void SkipToNextSong() { Nexts++; CurrentSongPath = @"C:\music\04 - Next Song.mp3"; }
}
"@

# Stand-in Playnite Wrapped with the real names and shapes (checked against PlayniteWrapped.dll): Period is a struct,
# WrappedCalculator.Calculate(period, sessions, achievements, library, options), the plugin's History(), OpenWrapped(Period?)
# and OpenGameWrapped(ICollection<Guid>).
Add-Type -TypeDefinition @"
using System; using System.Collections.Generic; using System.Threading.Tasks;
namespace PlayniteWrapped.Stats {
    public enum PeriodKind { Week, Month, Year, All }
    public struct Period {
        public PeriodKind Kind { get; set; } public DateTime Start { get; set; } public DateTime End { get; set; }
        public static Period Containing(PeriodKind kind, DateTime day, DayOfWeek first) { var start = kind == PeriodKind.Month ? new DateTime(day.Year, day.Month, 1) : new DateTime(day.Year, 1, 1); return new Period { Kind = kind, Start = start, End = kind == PeriodKind.Month ? start.AddMonths(1) : start.AddYears(1) }; }
        public Period Previous() { return new Period { Kind = Kind, Start = Kind == PeriodKind.Month ? Start.AddMonths(-1) : Start.AddYears(-1), End = Start }; }
    }
    public class CalcOptions { public bool ExcludeHidden { get; set; } public DateTime NowLocal { get; set; } public DayOfWeek FirstDayOfWeek { get; set; } }
    public class SessionHighlight { public Guid GameId { get; set; } public TimeSpan Duration { get; set; } }
    public class GameStat { public Guid GameId { get; set; } public TimeSpan Time { get; set; } }
    public class WrappedReport {
        public TimeSpan TotalTime { get; set; } public TimeSpan? PreviousTotalTime { get; set; } public int SessionCount { get; set; } public int ActiveDays { get; set; }
        public TimeSpan AverageSession { get; set; } public SessionHighlight LongestSession { get; set; } public IReadOnlyList<GameStat> TopGames { get; set; }
    }
    public static class WrappedCalculator {
        public static Guid First, Second; public static Period LastPeriod; public static CalcOptions LastOptions; public static object LastSessions;
        public static WrappedReport Calculate(Period period, IReadOnlyList<string> sessions, object achievements, object library, CalcOptions options) {
            LastPeriod = period; LastOptions = options; LastSessions = sessions;
            return new WrappedReport { TotalTime = TimeSpan.FromMinutes(330), PreviousTotalTime = TimeSpan.FromMinutes(300), SessionCount = 7, ActiveDays = 4, AverageSession = TimeSpan.FromMinutes(47),
                LongestSession = new SessionHighlight { GameId = Second, Duration = TimeSpan.FromHours(2) },
                TopGames = new List<GameStat> { new GameStat { GameId = First, Time = TimeSpan.FromHours(3) }, new GameStat { GameId = Second, Time = TimeSpan.FromMinutes(150) } } };
        }
    }
}
namespace PlayniteWrapped.Data { public class LibrarySnapshot { public object Library { get; set; } public IReadOnlyList<string> Sessions { get; set; } public object Achievements { get; set; } } }
namespace PlayniteWrapped {
    public class WrappedPlugin {
        public static WrappedPlugin Instance; public static Func<object> Source() { return () => Instance; }
        public string Opened;
        public Task<PlayniteWrapped.Data.LibrarySnapshot> History() { return Task.FromResult(new PlayniteWrapped.Data.LibrarySnapshot { Sessions = new List<string> { "s" }, Library = "lib", Achievements = "ach" }); }
        public void OpenWrapped() { Opened = "start"; }
        public void OpenWrapped(PlayniteWrapped.Stats.Period? period) { Opened = period.HasValue ? period.Value.Kind + " " + period.Value.Start.ToString("yyyy-MM") : "null"; }
        public void OpenGameWrapped(ICollection<Guid> games) { foreach (var game in games) Opened = "game " + game; }
    }
}
"@

$game = [Playnite.SDK.Models.Game]::new('Test Game'); $game.Id = [guid]::NewGuid(); $game.Playtime = 5 * 3600
$steamGame = [Playnite.SDK.Models.Game]::new('Steam Game'); $steamGame.Id = [guid]::NewGuid(); $steamGame.PluginId = $Data::SteamLibraryId; $steamGame.GameId = '3220090'
$linkGame = [Playnite.SDK.Models.Game]::new('Linked'); $linkGame.Id = [guid]::NewGuid(); $linkGame.Links = [Collections.ObjectModel.ObservableCollection[Playnite.SDK.Models.Link]]::new(); $linkGame.Links.Add([Playnite.SDK.Models.Link]::new('Steam','https://store.steampowered.com/app/440/Team_Fortress_2/'))
try {
    $Data::ExtensionsDataRoot = [Func[string]]{ $dataRoot }; $Data::ConfigurationRoot = [Func[string]]{ $configRoot }
    [LandingPage.Models.StoreSimilarGames]::ExtraMetadataFolderOverride = (Join-Path $dataRoot '705fdbca-e1fc-4004-b839-1d040b8b4429')

    # ---------------------------------------------------------------- data readers
    $hltb = Join-Path $dataRoot ('e08cd51f-9c9a-4ee3-a094-fde03b55492f/HowLongToBeat/' + $game.Id + '.json')
    Write-Json $hltb ('{"Items":[{"Name":"Test Game","Url":"https://howlongtobeat.com/game/1","GameHltbData":{"MainStoryClassic":36000,"MainStoryMedian":32400,"MainExtraClassic":72000,"CompletionistClassic":144000,"SoloClassic":0}}]}')
    $times = $Data::HowLongToBeat($game.Id,'Classic')
    if ($times.MainStory -ne 36000 -or $times.MainExtra -ne 72000 -or $times.Completionist -ne 144000 -or $times.Url -notlike '*howlongtobeat*' -or $times.IsEmpty) { throw 'HowLongToBeat classic times were not read' }
    if ($Data::HowLongToBeat($game.Id,'Median').MainStory -ne 32400 -or $Data::HowLongToBeat($game.Id,'Median').MainExtra -ne 72000) { throw 'Median times should fall back to classic where missing' }
    if ($Data::HowLongToBeat($game.Id,'FollowHowLongToBeat').Kind -ne 'Classic') { throw 'Without its config HowLongToBeat figures should be classic' }
    Write-Json (Join-Path $dataRoot 'e08cd51f-9c9a-4ee3-a094-fde03b55492f/config.json') '{"UseHtltbClassic":true,"UseHtltbMedian":true}'
    if ($Data::HowLongToBeat($game.Id,'FollowHowLongToBeat').MainStory -ne 32400) { throw 'Following HowLongToBeat did not use its Median setting' }
    if ($Data::HowLongToBeat([guid]::NewGuid(),'Classic') -ne $null) { throw 'A game without HowLongToBeat data returned times' }
    Write-Json (Join-Path $dataRoot ('e08cd51f-9c9a-4ee3-a094-fde03b55492f/HowLongToBeat/' + $linkGame.Id + '.json')) 'not json'
    if ($Data::HowLongToBeat($linkGame.Id,'Classic') -ne $null) { throw 'Broken HowLongToBeat data should read as none' }

    $local = Join-Path $dataRoot ('485d682f-73e9-4d54-b16f-b8dd49e88f90/' + $game.Id + '/local/shot1.png'); New-Png $local ([Windows.Media.Colors]::OrangeRed)
    Write-Json (Join-Path $dataRoot ('485d682f-73e9-4d54-b16f-b8dd49e88f90/' + $game.Id + '/local/local.json')) '{"name":"Local","screenshots":[{"path":"shot1.png","sortOrder":1},{"path":"https://example.com/a.jpg","thumbnailPath":"https://example.com/a_t.jpg","sortOrder":0},{"path":"missing.png","sortOrder":2}]}'
    $su = @($Data::ScreenshotUtilities($game.Id))
    if ($su.Count -ne 2 -or $su[0].Full -ne 'https://example.com/a.jpg' -or $su[0].Thumbnail -ne 'https://example.com/a_t.jpg' -or $su[1].Full -ne $local -or $su[1].Provider -ne 'Local') { throw "Screenshot Utilities screenshots were not read in order: $($su | ForEach-Object Full)" }
    Write-Json (Join-Path $dataRoot ('485d682f-73e9-4d54-b16f-b8dd49e88f90/' + $game.Id + '/ignored/ignored.json')) '{"IgnoreGame":true,"screenshots":[{"path":"https://example.com/x.jpg"}]}'
    if (@($Data::ScreenshotUtilities($game.Id)).Count -ne 2) { throw 'An ignored provider was read' }
    $steamFolder = Join-Path $dataRoot '8e77fe31-5e62-41e2-8fa2-64844cfd5b6b'
    Write-Json (Join-Path $steamFolder 'appdetails/3220090_appdetails.json') '{"success":true,"data":{"screenshots":[{"id":0,"path_thumbnail":"https://cdn.example/ss_aaa.600x338.jpg?t=1","path_full":"https://cdn.example/ss_aaa.1920x1080.jpg?t=1"},{"id":1,"path_thumbnail":"https://cdn.example/ss_bbb.600x338.jpg","path_full":"https://cdn.example/ss_bbb.1920x1080.jpg"}]}}'
    New-Png (Join-Path $steamFolder 'ScreenshotsCache/ss_aaa.600x338.jpg') ([Windows.Media.Colors]::SteelBlue)
    $steam = @($Data::SteamStore($steamGame))
    if ($steam.Count -ne 2 -or $steam[0].Thumbnail -ne (Join-Path $steamFolder 'ScreenshotsCache/ss_aaa.600x338.jpg') -or $steam[1].Thumbnail -notlike 'https://*' -or $steam[0].Origin -ne 'SteamStore') { throw 'Steam store screenshots or their cached thumbnails were not read' }
    if ($Data::SteamId($steamGame) -ne '3220090' -or $Data::SteamId($linkGame) -ne '440' -or $Data::SteamId($game)) { throw 'Steam ids are wrong' }
    $both = [LandingPage.Views.ScreenshotsWidgetView]::Load($steamGame,'All'); if (@($both).Count -ne 2) { throw 'Steam screenshots of a Steam game should be listed' }
    'PASS: data readers: HowLongToBeat (kinds, fallbacks, its own setting, missing and broken data), Screenshot Utilities (order, local and web files, ignored), Steam store (cache), Steam ids.'

    $eml = Join-Path $configRoot ('ExtraMetadata/games/' + $game.Id); New-Png (Join-Path $eml 'Logo.png') ([Windows.Media.Colors]::Gold)
    [IO.File]::WriteAllBytes((Join-Path $eml 'VideoTrailer.mp4'),[byte[]](0,0,0,24)); [IO.File]::WriteAllBytes((Join-Path $eml 'VideoMicrotrailer.mp4'),[byte[]](0,0,0,24))
    if ($Data::Logo($game.Id) -ne (Join-Path $eml 'Logo.png') -or $Data::Trailer($game.Id,$true) -notlike '*Microtrailer.mp4' -or $Data::Trailer($game.Id,$false) -notlike '*VideoTrailer.mp4' -or $Data::Logo($steamGame.Id)) { throw 'Extra Metadata Loader files were not found' }
    $rot = Join-Path $dataRoot ('72b7d457-0621-429b-8368-665bc53ff896/Images/' + $game.Id + '/logos'); New-Png (Join-Path $rot 'a.png') ([Windows.Media.Colors]::Red); New-Png (Join-Path $rot 'b.png') ([Windows.Media.Colors]::Blue)
    [IO.File]::WriteAllText((Join-Path $rot 'notes.txt'),'x')
    if (@($Data::ImageRotater($game.Id,'Logos')).Count -ne 2) { throw 'ImageRotater images were not listed (or a text file was)' }
    $first = $Data::ImageRotaterPick($game.Id,'Logos',$true); $second = $Data::ImageRotaterPick($game.Id,'Logos',$true)
    if ($first -eq $second -or $Data::ImageRotaterPick($game.Id,'Logos',$false) -notlike '*a.png') { throw 'ImageRotater rotation is wrong' }
    'PASS: Extra Metadata Loader logo and trailers, ImageRotater images and rotation.'

    # ---------------------------------------------------------------- settings
    $vp = [LandingPage.Models.Layout.ViewProperties]
    foreach ($case in @(@('HowLongToBeatTimes','HowLongToBeatSettings','Layout','Tiles'),@('GameScreenshots','ScreenshotsSettings','Layout','Grid'),@('GameTrailer','TrailerSettings','Muted',$false),@('GameLogo','LogoSettings','Fallback','Cover'),@('MusicNowPlaying','NowPlayingSettings','Layout','Card'),@('PlayniteWrapped','WrappedSettings','Period','Month'))) {
        $props = $vp::new(); $props.ViewId = $case[0]; $props.($case[1]).($case[2]) = $case[3]
        $text = $json::SerializeObject($props); $back = $json::DeserializeObject($text,$vp)
        if ("$($back.($case[1]).($case[2]))" -ne "$($case[3])") { throw "$($case[0]) settings did not round-trip" }
        $props.ViewId = 'TextWidget'; if ($json::SerializeObject($props) -match $case[1]) { throw "Other widgets save $($case[1])" }
    }
    $h = [LandingPage.Settings.HowLongToBeatWidgetSettings]::new()
    if ($h.TimeKind -ne 'FollowHowLongToBeat' -or !$h.ShowMainStory -or $h.ShowSolo -or $h.Layout -ne 'Rows' -or !$h.ShowProgress) { throw 'HowLongToBeat widget defaults are wrong' }
    $h.BarHeight = 99; $h.TileColumns = 0; $h.MainStoryLabel = ' '; if ($h.BarHeight -ne 40 -or $h.TileColumns -ne 1 -or $h.MainStoryLabel -ne 'Main story') { throw 'HowLongToBeat widget values are not clamped' }
    $h.Layout = 'Compact'; $h.Source = 'Selected'; $h.ResetOptions(); if ($h.Layout -ne 'Rows' -or $h.Source -ne 'DashboardDefault') { throw 'HowLongToBeat reset is wrong' }
    $s = [LandingPage.Settings.ScreenshotsWidgetSettings]::new(); $s.MaxImages = 0; $s.SlideSeconds = 999; if ($s.MaxImages -ne 1 -or $s.SlideSeconds -ne 120) { throw 'Screenshot values are not clamped' }
    $wr = [LandingPage.Settings.WrappedWidgetSettings]::new()
    if ($wr.Period -ne 'Year' -or $wr.Which -ne 'Current' -or $wr.TopCount -ne 5 -or !$wr.ExcludeHidden -or $wr.GameClick -ne 'WrappedStory') { throw 'Wrapped widget defaults are wrong' }
    $wr.TopCount = 99; $wr.TextSize = 1; if ($wr.TopCount -ne 10 -or $wr.TextSize -ne 8) { throw 'Wrapped widget values are not clamped' }
    $wr.Period = 'Week'; $wr.TitleFormat = 'x'; $wr.ResetOptions(); if ($wr.Period -ne 'Year' -or $wr.TitleFormat -ne 'Your {period} in games') { throw 'Wrapped reset is wrong' }
    'PASS: the six widgets save their settings only for their own panels, defaults, limits and reset.'

    # ---------------------------------------------------------------- widgets
    $window = [Windows.Window]::new(); $window.Width = 480; $window.Height = 360; $window.Left = -3000; $window.ShowActivated = $false; $window.Show(); Pump 60
    $script:selected = $game
    function Use($view) { $view.SelectedGame = [Func[Playnite.SDK.Models.Game]]{ $script:selected }; $view.HoveredGame = [Func[bool,Playnite.SDK.Models.Game]]{ param($k) $null }; $view.ResolvePath = [Func[string,string]]{ param($p) $p }; $window.Content = $view; Pump 80; $view.UpdateGame($true); Pump 40 }

    $hv = [LandingPage.Views.HowLongToBeatWidgetView]::new(); $hv.Installed = [Func[bool]]{ $true }; Use $hv
    if (@($hv.ShownRows).Count -ne 3 -or $hv.ShownRows[0] -notlike 'Main story 9h*' -or $hv.ShownRows[0] -notlike '*56%') { throw "HowLongToBeat rows are wrong: $($hv.ShownRows -join ' | ')" }
    $hv.Settings.TimeKind = 'Classic'; Pump 30; if ($hv.ShownRows[0] -notlike 'Main story 10h*50%') { throw "Classic figures: $($hv.ShownRows[0])" }
    $hv.Settings.Layout = 'Compact'; Pump 30; if (@($hv.ShownRows).Count -ne 1 -or $hv.ShownRows[0] -notmatch 'Completionist 40h') { throw "Compact layout: $($hv.ShownRows)" }
    $hv.Settings.TimeFormat = 'HoursDecimal'; Pump 30; if ($hv.ShownRows[0] -notmatch 'Main story 10 h') { throw "Decimal hours: $($hv.ShownRows)" }
    $hv.Settings.Layout = 'Tiles'; $hv.Settings.ShowSolo = $true; Pump 30; if (@($hv.ShownRows).Count -ne 3) { throw 'An empty Solo time should be hidden' }
    $hv.Settings.HideEmptyTimes = $false; Pump 30; if (@($hv.ShownRows).Count -ne 4 -or $hv.ShownRows[3] -notlike 'Solo --') { throw "Empty times should show -- when not hidden: $($hv.ShownRows -join ' | ')" }
    $script:selected = $steamGame; $hv.UpdateGame(); if ($hv.Message -ne $hv.Settings.EmptyText) { throw "A game without data should say so: $($hv.Message)" }
    $hv.Installed = [Func[bool]]{ $false }; $hv.UpdateGame($true); if ($hv.Message -notmatch 'not installed') { throw 'A missing HowLongToBeat should say so' }
    $script:selected = $null; $hv.UpdateGame(); if ($hv.Message -notmatch 'Select or hover') { throw 'No game should ask for one' }
    if ([LandingPage.Views.HowLongToBeatWidgetView]::Format(5400,'HoursMinutes') -ne '1h 30m' -or [LandingPage.Views.HowLongToBeatWidgetView]::Format(0,'Hours') -ne '--') { throw 'Time formats are wrong' }
    'PASS: HowLongToBeat widget rows, figures, layouts, formats, empty times and messages.'

    $script:selected = $game
    $sv = [LandingPage.Views.ScreenshotsWidgetView]::new(); Use $sv
    if (@($sv.Shots).Count -ne 2 -or $sv.Counter.Text -ne '1 / 2') { throw "Slideshow did not load the screenshots: $(@($sv.Shots).Count) $($sv.Counter.Text)" }
    $sv.Next(); if ($sv.Index -ne 1 -or $sv.Counter.Text -ne '2 / 2') { throw 'Next did not move the slideshow' }
    $sv.Next(); if ($sv.Index -ne 0) { throw 'The slideshow did not wrap around' }
    # Owner report: no buttons to change images. Arrows appear on hover by default, move the slideshow, and can be hidden.
    if (!$sv.NextButton -or !$sv.PreviousButton -or $sv.NextButton.Opacity -ne 0) { throw "The slideshow has no previous/next arrows (hidden until hover): next $([bool]$sv.NextButton), opacity $($sv.NextButton.Opacity), arrows $($sv.Settings.Arrows), layout $($sv.Settings.Layout)" }
    function Click-Arrow($button) { $up = [Windows.Input.MouseButtonEventArgs]::new([Windows.Input.Mouse]::PrimaryDevice,0,[Windows.Input.MouseButton]::Left); $up.RoutedEvent = [Windows.UIElement]::MouseLeftButtonUpEvent; $button.RaiseEvent($up); $up.Handled }
    if (!(Click-Arrow $sv.NextButton) -or $sv.Index -ne 1) { throw 'The next arrow did not move the slideshow (or let the click through)' }
    [void](Click-Arrow $sv.PreviousButton); if ($sv.Index -ne 0) { throw 'The previous arrow did not move the slideshow back' }
    $sv.Settings.Arrows = 'Always'; Pump 40; if (!$sv.NextButton -or $sv.NextButton.Opacity -ne 1) { throw 'Always-on arrows are not visible' }
    $sv.Settings.Arrows = 'Hidden'; Pump 40; if ($sv.NextButton) { throw 'Hidden arrows are still shown' }
    $sv.Settings.Arrows = 'OnHover'; Pump 40
    $sv.Settings.Layout = 'Grid'; Pump 40; if ($sv.ImagesShown -ne 2) { throw 'The grid did not show every screenshot' }
    $sv.Settings.MaxImages = 1; Pump 40; if (@($sv.Shots).Count -ne 1) { throw 'At most was ignored' }
    $large = $sv.OpenLarge(0); Pump 60
    if (!$large -or !$large.IsVisible) { throw 'The large viewer did not open' }
    $esc = [Windows.Input.KeyEventArgs]::new([Windows.Input.Keyboard]::PrimaryDevice,[Windows.PresentationSource]::FromVisual($large),0,[Windows.Input.Key]::Escape); $esc.RoutedEvent = [Windows.UIElement]::KeyDownEvent
    $large.RaiseEvent($esc); Pump 60; if ($large.IsVisible) { throw 'Esc did not close the large viewer' }
    $sv.Settings.Sources = 'SteamStore'; Pump 40; if ($sv.Message -ne $sv.Settings.EmptyText) { throw 'A game without Steam screenshots should say so' }
    'PASS: Screenshots widget slideshow, wrap-around, grid, limit, large viewer and empty message.'

    $tv = [LandingPage.Views.TrailerWidgetView]::new(); $script:steamAsked = 0
    $tv.SteamTrailerSource = [Func[Playnite.SDK.Models.Game,LandingPage.Models.SteamTrailerOptions,Threading.Tasks.Task[Uri]]]{ param($g,$o) $script:steamAsked++; [Threading.Tasks.Task]::FromResult([Uri]$null) }
    Use $tv; $tv.Settings.StartDelayMs = 0; $tv.UpdateGame($true); Pump 40
    if ($tv.PlayingFile -notlike '*Microtrailer.mp4' -or $tv.Player.MediaUri -eq $null -or !$tv.Player.Appearance.VideoMuted) { throw "The trailer was not played (muted micro trailer first): $($tv.PlayingFile)" }
    $tv.Settings.PreferMicro = $false; Pump 30; if ($tv.PlayingFile -notlike '*VideoTrailer.mp4') { throw 'The full trailer was not preferred' }
    $tv.Settings.StartDelayMs = 300; $script:selected = $steamGame; $tv.UpdateGame(); Pump 30
    $steamGame.BackgroundImage = (Join-Path $rot 'a.png'); $tv.UpdateGame($true); Pump 30
    if ($tv.PlayingFile -or $tv.StillFile -notlike '*a.png' -or $tv.Still.Source -eq $null) { throw "Without a trailer the background should show: $($tv.StillFile)" }
    $tv.Settings.Fallback = 'Nothing'; Pump 30; if ($tv.Still.Source -ne $null) { throw 'Fallback Nothing still showed an image' }
    $script:selected = $game; $tv.UpdateGame(); Pump 30; if ($tv.Player.MediaUri -ne $null) { throw 'The start delay did not wait' }
    Pump 450; if ($tv.Player.MediaUri -eq $null) { throw 'The trailer did not start after the delay' }
    # Owner report: Extra Metadata Loader streaming Steam trailers keeps no file: the Steam trailer plays.
    if (!$tv.Settings.FromSteam -or $tv.Settings.DownloadFromSteam) { throw 'Steam trailer defaults are wrong' }
    $script:selected = $steamGame; $tv.Settings.Fallback = 'Background'
    $tv.SteamTrailerSource = [Func[Playnite.SDK.Models.Game,LandingPage.Models.SteamTrailerOptions,Threading.Tasks.Task[Uri]]]{ param($g,$o) $script:steamOptions = $o; [Threading.Tasks.Task]::FromResult([Uri]'http://video.akamai.steamstatic.com/store_trailers/1/movie480.mp4') }
    $tv.UpdateGame($true); Pump 80
    if ($tv.PlayingFile -notlike 'http://video.akamai.steamstatic.com/*' -or $tv.Player.MediaUri -eq $null -or $script:steamOptions.PreferMicro -ne $tv.Settings.PreferMicro -or $script:steamOptions.AllowDownload) { throw "The Steam trailer did not play: $($tv.PlayingFile)" }
    $tv.Settings.FromSteam = $false; Pump 60; if ($tv.Player.MediaUri -ne $null -or $tv.StillFile -notlike '*a.png') { throw 'Steam trailers off still played one' }
    $script:selected = $game
    'PASS: Trailer widget micro/full trailer, muted, start delay, fallbacks and the Steam trailer without a file.'

    $lv = [LandingPage.Views.LogoWidgetView]::new(); Use $lv
    if ($lv.LogoFile -notlike '*a.png' -or $lv.Logo.Source -eq $null) { throw "ImageRotater's logo should come first: $($lv.LogoFile)" }
    $lv.Settings.UseImageRotater = $false; Pump 30; if ($lv.LogoFile -notlike '*Logo.png') { throw 'Extra Metadata Loader logo was not used' }
    $script:selected = $steamGame; $lv.UpdateGame(); Pump 30; if ($lv.NameText.Text -ne 'Steam Game' -or $lv.Logo.Source) { throw 'Without a logo the game name should show' }
    $lv.Settings.Fallback = 'Nothing'; Pump 30; if ($lv.NameText.Visibility -eq 'Visible' -or $lv.Logo.Source) { throw 'Fallback Nothing still showed something' }
    'PASS: Game logo widget ImageRotater first, Extra Metadata Loader, name fallback.'

    $fake = [FakePlayback]::new(); $fake.CurrentSongPath = 'C:\music\03 - Main Theme_Remix.mp3'; $fake.CurrentGame = $game; $fake.IsPlaying = $true
    [FakePlayback]::Current = $fake; [LandingPage.Utils.UniPlaySongPlayer]::ServiceSource = [Func[object]][Delegate]::CreateDelegate([Func[object]],[FakePlayback].GetMethod('Get'))
    $state = [LandingPage.Utils.UniPlaySongPlayer]::Read()
    if (!$state.Available -or $state.Title -ne 'Main Theme Remix' -or $state.Game.Name -ne 'Test Game' -or $state.Duration.TotalSeconds -ne 120) { throw "UniPlaySong was not read: $($state.Title)" }
    $nv = [LandingPage.Views.NowPlayingWidgetView]::new(); $nv.ResolvePath = [Func[string,string]]{ param($p) $p }; $nv.Settings.Source = 'UniPlaySong'; $window.Content = $nv; Pump 80; $nv.Refresh()
    if ($nv.TitleText.Text -ne 'Main Theme Remix' -or $nv.GameText.Text -ne 'Test Game' -or $nv.TimeText.Text -ne '0:30 / 2:00' -or $nv.SilentText.Visibility -eq 'Visible') { throw 'Now playing did not show the song' }
    $nv.PlayButton.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent)); Pump 350; if ($fake.LastCall -ne 'Pause' -or $nv.PlayButton.ToolTip -ne 'Play' -or !($nv.PlayButton.Content -is [Windows.Shapes.Path])) { throw "Play/pause did not pause: last=$($fake.LastCall) content=$($nv.PlayButton.Content) kind=$($nv.State.Kind) active=$($nv.State.IsActive)" }
    $nv.PlayButton.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent)); Pump 350; if ($fake.LastCall -ne 'Resume') { throw 'Play/pause did not resume' }
    $nv.NextButton.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent)); Pump 350; if ($fake.Nexts -ne 1 -or $nv.TitleText.Text -ne 'Next Song') { throw 'Next did not skip' }
    # Owner request: text options like other widgets, and current/total times.
    $nv.Settings.TitleStyle.Custom = $true; $nv.Settings.TitleStyle.Size = 30; $nv.Settings.TitleStyle.Italic = $true; $nv.Settings.TitleStyle.UseColor = $true; $nv.Settings.TitleStyle.Color = '#FFFF0000'; Pump 30
    if ($nv.TitleText.FontSize -ne 30 -or $nv.TitleText.FontStyle -ne 'Italic' -or $nv.TitleText.Foreground.Color.ToString() -ne '#FFFF0000') { throw "Line styles were not applied: $($nv.TitleText.FontSize) $($nv.TitleText.FontFamily)" }
    $nv.Settings.TitleStyle.Custom = $false; Pump 30; if ($nv.TitleText.FontSize -ne 16 -or $nv.TitleText.FontStyle -ne 'Normal') { throw 'Turning a line style off did not restore it' }
    $nv.Settings.TimeFormat = 'CurrentTotalAndRemaining'; Pump 30; if ($nv.TimeText.Text -ne ('0:30 / 2:00  (' + [char]0x2212 + '1:30)')) { throw "Time format: $($nv.TimeText.Text)" }
    $nv.Settings.TimesBesideBar = $true; Pump 30; if ($nv.TimeText.Parent -eq $null -or $nv.TimeText.Parent.GetType().Name -ne 'DockPanel') { throw 'Times beside the bar were not moved' }
    # Owner requests: the shared progress look; long text cut, wrapped or scrolling; smooth text; icons.
    if (!($nv.Progress.Content -is [Windows.Controls.StackPanel]) -or $nv.Settings.ProgressLook.AchievementBarColor -ne '#FF4FA3E0' -or $nv.Settings.ProgressLook.AchievementStyle -ne 'BarOnly') { throw 'The progress does not use the shared look (from the old Progress color)' }
    $nv.Settings.ProgressLook.AchievementStyle = 'TextAndBar'; $nv.Settings.ProgressLook.AchievementHideText = $false; Pump 30; $nv.Refresh()
    if ($nv.TimeText.Visibility -eq 'Visible') { throw 'A look with text should take over the times' }
    $nv.Settings.ProgressLook.AchievementStyle = 'BarOnly'; $nv.Refresh()
    if ([Windows.Media.TextOptions]::GetTextFormattingMode($nv) -ne 'Ideal') { throw 'Text formatting should be Ideal (smooth) by default' }
    $nv.TitleText.Text = 'A very long song title that cannot fit in this small widget at all, really'
    $nv.Settings.TextOverflow = 'Wrap'; Pump 30; if ($nv.TitleText.TextWrapping -ne 'Wrap' -or $nv.TitleText.TextTrimming -ne 'None') { throw 'Wrap was not applied' }
    $nv.Settings.TextOverflow = 'Scroll'; Pump 30; if ($nv.TitleText.Parent.Scroll -ne $true -or $nv.TitleText.TextWrapping -ne 'NoWrap') { throw 'Scroll was not applied' }
    $nv.Settings.TextOverflow = 'Trim'; Pump 30; if ($nv.TitleText.TextTrimming -ne 'CharacterEllipsis' -or $nv.TitleText.Parent.Scroll) { throw 'Trim was not applied' }
    $nv.Settings.ButtonSize = 24; Pump 30; if ($nv.NextButton.Content.Width -ne 24) { throw 'Button size was not applied' }
    $marquee = [LandingPage.Controls.MarqueeHost]::new(); $marquee.Width = 80; $marquee.Child = [Windows.Controls.TextBlock]@{ Text = 'This line is much wider than eighty pixels' }; $marquee.Scroll = $true
    $window.Content = $marquee; Pump 60; if ($marquee.Overflow -le 0 -or $marquee.ActualWidth -ne 80) { throw "The scrolling line was not measured at full width: $($marquee.Overflow)" }
    # Owner report: the title did not scroll. In the widget itself: a long title moves after the pause at its start.
    $window.Content = $nv; Pump 60
    $nv.StateSource = [Func[LandingPage.Utils.NowPlayingState]]{ $st = [LandingPage.Utils.NowPlayingState]::new(); $st.Available = $true; $st.Kind = 'WindowsMedia'; $st.SourceName = 'foobar2000'; $st.Title = 'An extremely long song title that will never fit inside this small widget panel at all'; $st.Artist = 'Megadeth'; $st.IsPlaying = $true; $st }
    $window.Width = 360; $nv.Settings.TextOverflow = 'Scroll'; $nv.Settings.ScrollSpeed = 200; $nv.Refresh(); Pump 200
    $host1 = $nv.TitleText.Parent; $start = $nv.TitleText.RenderTransform.X
    Pump 2600; $moved = $nv.TitleText.RenderTransform.X
    if ($host1.Overflow -le 0 -or $moved -ge -1) { throw "The long title did not scroll: overflow=$($host1.Overflow) x=$start -> $moved" }
    $nv.Settings.TextOverflow = 'Trim'; $nv.StateSource = $null; $window.Width = 480; Pump 60
    # Owner report: red error rectangles on valid settings numbers. A stale error on a valid value is cleared; invalid text goes back.
    $numberBox = [Gu.Wpf.NumericInput.DoubleBox]::new(); $numberBox.MinValue = 8; $numberBox.MaxValue = 48; $numberBox.Value = 26
    $window.Content = $numberBox; Pump 80
    $textBindingProperty = [Gu.Wpf.NumericInput.BaseBox].GetProperty('TextBindingExpression',[Reflection.BindingFlags]'Instance,NonPublic')
    $expr = $textBindingProperty.GetValue($numberBox)
    [Windows.Controls.Validation]::MarkInvalid($expr,[Windows.Controls.ValidationError]::new([Windows.Controls.ExceptionValidationRule]::new(),$expr,'stale',$null))
    if (![Windows.Controls.Validation]::GetHasError($numberBox)) { throw 'Test setup: the error was not set' }
    if (![LandingPage.Controls.NumberBoxRepair]::Repair($numberBox) -or [Windows.Controls.Validation]::GetHasError($numberBox)) { throw 'A stale error on a valid value was not cleared' }
    $numberBox.Text = '999'; Pump 40
    [Windows.Controls.Validation]::MarkInvalid($expr,[Windows.Controls.ValidationError]::new([Windows.Controls.ExceptionValidationRule]::new(),$expr,'too big',$null))
    if ([LandingPage.Controls.NumberBoxRepair]::Repair($numberBox)) { throw 'An out-of-range value should stay invalid' }
    # The case in the owner's log: checked on the placeholder 0 (below 40), then the real value arrives.
    [LandingPage.Controls.NumberBoxRepair]::Register() # as Playnite does when the extension loads
    $late = [Gu.Wpf.NumericInput.DoubleBox]::new(); $late.MinValue = 40; $late.MaxValue = 600; $lateSource = [Windows.Controls.Slider]::new(); $lateSource.Maximum = 1000; $lateSource.Value = 0; $lateBinding = [Windows.Data.Binding]::new('Value'); $lateBinding.Source = $lateSource; $lateBinding.Mode = 'TwoWay'; [void]$late.SetBinding([Gu.Wpf.NumericInput.DoubleBox]::ValueProperty,$lateBinding); $window.Content = $late; Pump 80
    $lateExpr = $textBindingProperty.GetValue($late)
    [Windows.Controls.Validation]::MarkInvalid($lateExpr,[Windows.Controls.ValidationError]::new([Windows.Controls.ExceptionValidationRule]::new(),$lateExpr,'Please enter a value between 40 and 600.',$null))
    # Step 25.12 (owner report, log: text '0' value 0): a saved value outside the range (0 = not set) is not marked red.
    Pump 800; if ([Windows.Controls.Validation]::GetHasError($late)) { throw ('A saved value outside the box range is still marked red: text=' + $late.Text + ' value=' + $late.Value + ' repair=' + [LandingPage.Controls.NumberBoxRepair]::Repair($late)) }
    if ($late.MinValue -ne 40 -or $late.MaxValue -ne 600 -or $lateSource.Value -ne 0) { throw 'Clearing the stale error changed the allowed range or saved value' }
    $late.Text = '20'; Pump 120; if ([LandingPage.Controls.NumberBoxRepair]::Repair($late) -or $lateSource.Value -ne 0) { throw 'A typed number outside the range of a bound box was accepted' }
    $lateSource.Value = 160; Pump 120
    if ([Windows.Controls.Validation]::GetHasError($late)) { throw 'The red mark stayed after the real value arrived' }
    # Step 25.13 (owner report: Face size 160 and Hand thickness 1 stayed red): a valid number with the box's own range error
    # left on its text binding (its BindingInError is a Binding, as the Playnite log showed) must be cleared.
    $staleSource = [Windows.Controls.Slider]::new(); $staleSource.Maximum = 10000; $staleSource.Value = 160
    $stale = [Gu.Wpf.NumericInput.DoubleBox]::new(); $stale.MinValue = 40; $stale.MaxValue = 800
    [void][Windows.Data.BindingOperations]::SetBinding($stale,[Gu.Wpf.NumericInput.DoubleBox]::ValueProperty,[Windows.Data.Binding]@{ Path = [Windows.PropertyPath]::new('Value'); Source = $staleSource; Mode = 'TwoWay' })
    $previousContent = $window.Content; $window.Content = $stale; Pump 200
    $staleText = $textBindingProperty.GetValue($stale)
    [Windows.Controls.Validation]::MarkInvalid($staleText,[Windows.Controls.ValidationError]::new([Windows.Controls.ExceptionValidationRule]::new(),[Windows.Data.Binding]::new(),'Please enter a value between 40 and 800.',$null))
    if (![Windows.Controls.Validation]::GetHasError($stale) -or [Windows.Controls.Validation]::GetErrors($stale)[0].BindingInError -isnot [Windows.Data.Binding]) { throw 'Test setup: the stale range error was not set' }
    Pump 100
    if ([Windows.Controls.Validation]::GetHasError($stale) -or $staleSource.Value -ne 160) { throw 'A valid number keeps the box''s stale range error (the red mark)' }
    $stale.Text = '5000'; Pump 100
    if (![Windows.Controls.Validation]::GetHasError($stale) -or [LandingPage.Controls.NumberBoxRepair]::Repair($stale) -or $staleSource.Value -ne 160) { throw 'A typed number outside the range must still be refused' }
    $localizedSource = [Windows.Controls.Slider]::new(); $localizedSource.Value = 0.125
    $localized = [Gu.Wpf.NumericInput.DoubleBox]::new()
    $localized.Language = [Windows.Markup.XmlLanguage]::GetLanguage('pt-PT')
    $localized.Culture = [Globalization.CultureInfo]::GetCultureInfo('pt-PT')
    $localized.MinValue = 0.1; $localized.MaxValue = 1
    [void]$localized.SetBinding([Gu.Wpf.NumericInput.DoubleBox]::ValueProperty, [Windows.Data.Binding]@{ Path = [Windows.PropertyPath]::new('Value'); Source = $localizedSource; Mode = 'TwoWay' })
    $window.Content = $localized; Pump 100
    $localizedText = $textBindingProperty.GetValue($localized)
    [Windows.Controls.Validation]::MarkInvalid($localizedText,[Windows.Controls.ValidationError]::new([Windows.Controls.ExceptionValidationRule]::new(),$localizedText.ParentBinding,'stale',$null))
    Pump 100
    if ([Windows.Controls.Validation]::GetHasError($localized) -or $localized.Text -notmatch ',' -or $localizedSource.Value -ne 0.125) { throw "Localized number: text=$($localized.Text), saved=$($localizedSource.Value), error=$([Windows.Controls.Validation]::GetHasError($localized))" }
    $localized.Text = 'letters'; Pump 100
    if (![Windows.Controls.Validation]::GetHasError($localized) -or $localizedSource.Value -ne 0.125) { throw 'Invalid text in a numeric setting was accepted' }
    $window.Content = $previousContent; Pump 40
    $window.Content = $nv; Pump 40
    $window.Content = $nv; Pump 60
    $nv.Settings.TimesBesideBar = $false; Pump 30; if ($nv.TimeText.Parent.GetType().Name -ne 'StackPanel') { throw 'Times did not go back under the bar' }
    # Owner request: the order of the lines.
    $nv.Refresh(); Pump 30
    if (($nv.ShownOrder -join ',') -ne 'Title,Artist,Album,Game,Player,Progress,Times,Buttons') { throw "Default line order: $($nv.ShownOrder -join ',')" }
    $nv.Settings.MoveLine('Progress',-5); $nv.Settings.MoveLine('Buttons',-10); $nv.Refresh(); Pump 30
    if ($nv.Settings.LineOrder -ne 'Buttons,Progress,Title,Artist,Album,Game,Player,Times' -or ($nv.ShownOrder -join ',') -ne $nv.Settings.LineOrder) { throw "Moved lines: $($nv.Settings.LineOrder) / $($nv.ShownOrder -join ',')" }
    $info = $nv.TitleText.Parent.Parent; if ($info.Children[0] -ne $nv.PlayButton.Parent) { throw 'The buttons are not drawn first' }
    $nv.Settings.TimesBesideBar = $true; $nv.Refresh(); Pump 30; if ($nv.ShownOrder -contains 'Times') { throw 'Times beside the progress should go with the progress' }
    $nv.Settings.TimesBesideBar = $false; $nv.Refresh(); Pump 30; if ($nv.ShownOrder -notcontains 'Times') { throw 'Times should come back as a line' }
    $nv.Settings.LineOrder = 'Album,bogus,Title,Album'; if ($nv.Settings.LineOrder -ne 'Album,Title,Artist,Game,Player,Progress,Times,Buttons') { throw "Order was not cleaned: $($nv.Settings.LineOrder)" }
    $nv.Settings.ShowAlbum = $true; $nv.Settings.LineOrder = 'Title,Artist,Album'; $nv.Refresh(); Pump 30
    $orderEditor = [LandingPage.Views.Settings.NowPlayingWidgetSettingsView]::new(); $orderEditor.DataContext = $nv.Settings; $window.Content = $orderEditor; Pump 80
    $list = $orderEditor.FindName('OrderList'); if (@($list.ItemsSource).Count -ne 8 -or $list.ItemsSource[0].Key -ne 'Title') { throw 'The order list does not show the lines' }
    $list.SelectedIndex = 2; $orderEditor.FindName('OrderUpButton').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent)); Pump 30
    if ($nv.Settings.LineOrder -notlike 'Title,Album,Artist,*' -or $list.SelectedItem.Key -ne 'Album') { throw "Move up in the editor: $($nv.Settings.LineOrder)" }
    $window.Content = $nv; Pump 40; $nv.Settings.LineOrder = ''; $nv.Settings.ShowAlbum = $false
    $json2 = $json::SerializeObject($nv.Settings); $back2 = $json::DeserializeObject($json2,[LandingPage.Settings.NowPlayingWidgetSettings])
    if ($back2.TimeFormat -ne 'CurrentTotalAndRemaining' -or $back2.TitleStyle.Size -ne 30 -or $back2.TitleStyle.Color -ne '#FFFF0000' -or $back2.ProgressLook.AchievementStyle -ne 'BarOnly') { throw 'Now playing text settings did not round-trip' }
    $old2 = $json::DeserializeObject('{"TextSize":20,"BarColor":"#FF112233"}',[LandingPage.Settings.NowPlayingWidgetSettings]); if ($old2.TimeFormat -ne 'CurrentAndTotal' -or $old2.TitleStyle.Custom -or !$old2.CenterCardText -or $old2.TextOverflow -ne 'Trim' -or $old2.ProgressLook.AchievementBarColor -ne '#FF112233' -or $old2.LineOrder -ne 'Title,Artist,Album,Game,Player,Progress,Times,Buttons') { throw 'An older Now playing widget did not load with the defaults (its color as the progress look)' }
    $oldH = $json::DeserializeObject('{"BarColor":"#FF010203","BarHeight":12}',[LandingPage.Settings.HowLongToBeatWidgetSettings]); if ($oldH.ProgressLook.AchievementBarColor -ne '#FF010203' -or $oldH.ProgressLook.AchievementBarHeight -ne 12 -or !$oldH.ProgressLook.AchievementHighlightComplete) { throw 'An older HowLongToBeat widget did not keep its bar as the progress look' }
    $fake.CurrentSongPath = $null; $nv.Refresh(); if ($nv.SilentText.Visibility -ne 'Visible') { throw 'Silence should show its text' }
    $nv.Settings.HideWhenSilent = $true; $nv.Refresh(); if ($nv.SilentText.Visibility -eq 'Visible') { throw 'Hide when silent was ignored' }
    [LandingPage.Utils.UniPlaySongPlayer]::ServiceSource = [Func[object]]{ $null }; $nv.Settings.HideWhenSilent = $false; $nv.Refresh()
    if ($nv.SilentText.Text -notmatch 'not installed') { throw 'A missing UniPlaySong should say so' }
    'PASS: Music now playing reads UniPlaySong, play/pause, next, line styles and font, time formats, times beside the bar, silence and a missing UniPlaySong.'

    # Steam news (owner request: like the Steam News Hub, with pictures): feed parsing and the widget.
    $rss = '<?xml version="1.0"?><rss><channel><title>Game</title><item><title>Big Update &amp; More</title><link>https://store.steampowered.com/news/app/1/view/1</link><pubDate>Fri, 11 Dec 2026 08:09:35 +0000</pubDate><description>&lt;p&gt;Greetings, &lt;b&gt;players&lt;/b&gt;!&lt;/p&gt;&lt;img src="https://img/in-body.png"&gt;&lt;p&gt;Second paragraph with more words.&lt;/p&gt;</description><enclosure url="https://img/cover.jpg" length="0" type="image/jpeg"/></item><item><title>Hotfix</title><link>https://store.steampowered.com/news/app/1/view/2</link><pubDate>Thu, 10 Dec 2026 05:00:00 +0000</pubDate><description>&lt;img src="https://img/first.png"&gt;&lt;p&gt;Fixed things.&lt;/p&gt;</description></item></channel></rss>'
    $parsed = [LandingPage.Models.SteamNews]::Parse($rss)
    if ($parsed.Count -ne 2 -or $parsed[0].Title -ne 'Big Update & More' -or $parsed[0].Cover -ne 'https://img/cover.jpg' -or $parsed[1].Cover -ne 'https://img/first.png' -or !$parsed[0].Date -or $parsed[0].Date.ToUniversalTime().Hour -ne 8) { throw 'Steam news feed was not read (title, cover, first picture, date)' }
    if ($parsed[0].Summary(0) -notmatch '^Greetings, players!\s+Second paragraph' -or $parsed[0].Summary(12).Length -gt 13) { throw "Steam news summary is wrong: $($parsed[0].Summary(0))" }
    if ([LandingPage.Models.SteamNews]::Parse('not xml').Count -ne 0) { throw 'A broken feed should read as no news' }
    # Owner report (text drawn over itself): YouTube embeds, iframes, positioning and Steam's div tables are cleaned.
    $dirty = '<p>Hi</p><div onclick="javascript:ReplaceWithYouTubeEmbed( this );" data-youtube="abc123" class="sharedFilePreviewYouTubeVideo"><img src="x.gif"/><iframe src="y"></iframe><iframe style="position:absolute;top:0;left:0;width:100%"></iframe></div><span style="position:absolute;color:red">x</span><div class="bb_table"><colgroup><col /><col /></colgroup><div class="bb_table_tr"><div class="bb_table_td">A</div><div class="bb_table_td"><div>B</div></div></div></div><script>alert(1)</script>'
    $clean = [LandingPage.Models.SteamNewsItem]::CleanArticle($dirty)
    foreach ($bad in 'iframe','onclick','position','colgroup','<col','<script','bb_table') { if ($clean -match [regex]::Escape($bad)) { throw "The article still has $bad : $clean" } }
    if ($clean -notmatch 'img\.youtube\.com/vi/abc123/hqdefault\.jpg' -or $clean -notmatch 'youtube\.com/watch\?v=abc123' -or $clean -notmatch 'style="color:red"') { throw "The YouTube link or other styles were lost: $clean" }
    if ($clean -notmatch '<table[^>]*><tr><td[^>]*>A</td><td[^>]*><div>B</div></td></tr></table>') { throw "Steam's div table did not become a table: $clean" }
    $script:opened = $null
    $nw = [LandingPage.Views.SteamNewsWidgetView]::new()
    $nw.SelectedGame = [Func[Playnite.SDK.Models.Game]]{ $script:selected }; $nw.HoveredGame = [Func[bool,Playnite.SDK.Models.Game]]{ param($k) $null }; $nw.ResolvePath = [Func[string,string]]{ param($p) $p }
    $nw.SteamIdSource = [Func[Playnite.SDK.Models.Game,bool,string]]{ param($g,$n) if ($g.Name -eq 'Steam Game') { '3220090' } else { $null } }
    $nw.NewsSource = [Func[string,string,Threading.Tasks.Task[Collections.Generic.List[LandingPage.Models.SteamNewsItem]]]]{ param($id,$lang) [Threading.Tasks.Task]::FromResult($parsed) }
    $nw.ImageLoader = [Func[string,Windows.Media.ImageSource]]{ param($u) [Windows.Media.Imaging.BitmapImage]::new([Uri]::new((Join-Path $rot 'a.png'))) }
    $nw.OpenLink = [Action[string,LandingPage.Settings.SteamNewsOpen]]{ param($l,$h) $script:opened = "$h $l" }
    $script:selected = $steamGame; $window.Content = $nw; Pump 80; $nw.UpdateGame($true); Pump 150
    if ($nw.Items.Count -ne 2 -or $nw.TitleText.Text -ne 'Big Update & More' -or $nw.Cover.Source -eq $null -or $nw.CounterText.Text -ne '1 / 2') { throw "Steam news did not show the first item with its picture: $($nw.Items.Count) $($nw.TitleText.Text)" }
    $nw.NextButton.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent)); Pump 30
    if ($nw.TitleText.Text -ne 'Hotfix' -or $nw.CounterText.Text -ne '2 / 2') { throw 'Next did not show the next news' }
    $click = [Windows.Input.MouseButtonEventArgs]::new([Windows.Input.Mouse]::PrimaryDevice,0,'Left'); $click.RoutedEvent = [Windows.UIElement]::MouseLeftButtonUpEvent; $nw.TitleText.RaiseEvent($click)
    if ($script:opened -ne 'PlayniteWindow https://store.steampowered.com/news/app/1/view/2') { throw "A click did not open the news: $script:opened" }
    # Owner request: the Card picture's height is a share of the panel.
    $nw.Settings.Layout = 'Card'; $nw.Settings.CardCoverHeight = .25; Pump 80
    $cardGrid = $nw.Cover.Parent.Parent
    if ($cardGrid.RowDefinitions[0].Height.Value -ne .25 -or $cardGrid.RowDefinitions[1].Height.Value -ne .75 -or !$cardGrid.RowDefinitions[0].Height.IsStar) { throw 'The Card picture height was not used' }
    $nw.Settings.CoverFill = $true; Pump 40; if ($nw.Cover.Stretch -ne 'UniformToFill') { throw 'Fill the frame was ignored' }
    $nw.Settings.Layout = 'List'; Pump 60; if ($nw.Message) { throw 'The list layout showed a message' }
    $nw.Settings.MaxItems = 1; $nw.UpdateGame($true); Pump 150; if ($nw.Items.Count -ne 1) { throw 'At most was ignored' }
    $script:selected = $game; $nw.UpdateGame(); Pump 60; if ($nw.Message -notmatch 'Steam game') { throw "A game without a Steam id should say so: $($nw.Message)" }
    $nw.NewsSource = [Func[string,string,Threading.Tasks.Task[Collections.Generic.List[LandingPage.Models.SteamNewsItem]]]]{ param($id,$lang) [Threading.Tasks.Task]::FromResult([Collections.Generic.List[LandingPage.Models.SteamNewsItem]]::new()) }
    $script:selected = $steamGame; $nw.UpdateGame(); Pump 150; if ($nw.Message -ne $nw.Settings.EmptyText) { throw 'A game without news should say so' }
    # Owner report: the header pictures did not show in Playnite. Pictures now come through StartPage's HTTP client in the
    # background (the test hook ImageLoader off): the cover appears when it arrives; a picture that fails hides its frame.
    $nw.NewsSource = [Func[string,string,Threading.Tasks.Task[Collections.Generic.List[LandingPage.Models.SteamNewsItem]]]]{ param($id,$lang) [Threading.Tasks.Task]::FromResult($parsed) }
    $nw.ImageLoader = $null; $nw.Settings.Layout = 'Hub'; $nw.Settings.MaxItems = 10
    $script:pending = [Threading.Tasks.TaskCompletionSource[Windows.Media.Imaging.BitmapSource]]::new()
    $nw.ImageDownloader = [Func[string,Threading.Tasks.Task[Windows.Media.Imaging.BitmapSource]]]{ param($a) $script:pending.Task }
    $nw.UpdateGame($true); Pump 150
    if ($nw.Cover.Source -ne $null -or !$nw.Cover.Parent -or $nw.Cover.Parent.Visibility -ne 'Visible') { throw 'The cover frame should wait for its picture' }
    $picture = [Windows.Media.Imaging.BitmapImage]::new([Uri]::new((Join-Path $rot 'a.png'))); $picture.Freeze()
    $script:pending.SetResult($picture); Pump 100
    if ($nw.Cover.Source -eq $null) { throw 'The downloaded cover was not shown' }
    $nw.ImageDownloader = [Func[string,Threading.Tasks.Task[Windows.Media.Imaging.BitmapSource]]]{ param($a) [Threading.Tasks.Task]::FromResult([Windows.Media.Imaging.BitmapSource]$null) }
    $nw.UpdateGame($true); Pump 150
    if ($nw.Cover.Parent.Visibility -ne 'Collapsed') { throw 'A cover that could not be loaded should hide its frame' }
    'PASS: Steam news: feed (cover, first picture, date, summary), the widget with its picture, next, click to open, list, limit and messages.'

    # ---------------------------------------------------------------- Playnite Wrapped (owner request: a widget for it)
    $B = [LandingPage.Utils.WrappedBridge]
    [PlayniteWrapped.Stats.WrappedCalculator]::First = $game.Id; [PlayniteWrapped.Stats.WrappedCalculator]::Second = $steamGame.Id
    [PlayniteWrapped.WrappedPlugin]::Instance = $null; $B::PluginSource = [PlayniteWrapped.WrappedPlugin]::Source()
    if ($B::LoadAsync('Year',$false,$true).Result.Error -notmatch 'not installed') { throw 'A missing Wrapped should say so' }
    $plugin = [PlayniteWrapped.WrappedPlugin]::new(); [PlayniteWrapped.WrappedPlugin]::Instance = $plugin
    $sum = $B::LoadAsync('Month',$true,$false).Result
    if ($sum.Error) { throw "Wrapped was not read: $($sum.Error)" }
    $expected = [datetime]::new([datetime]::Now.Year,[datetime]::Now.Month,1).AddMonths(-1)
    if ($sum.Start -ne $expected -or $sum.Total.TotalMinutes -ne 330 -or $sum.Previous.TotalMinutes -ne 300 -or $sum.Sessions -ne 7 -or $sum.ActiveDays -ne 4 -or $sum.LongestGame -ne $steamGame.Id -or $sum.Top.Count -ne 2 -or $sum.Top[0].Key -ne $game.Id) { throw "Wrapped's report was not read: $($sum.Start) $($sum.Total)" }
    $opts = [PlayniteWrapped.Stats.WrappedCalculator]::LastOptions
    if ($opts.ExcludeHidden -or [PlayniteWrapped.Stats.WrappedCalculator]::LastPeriod.Kind -ne 'Month' -or [PlayniteWrapped.Stats.WrappedCalculator]::LastSessions.Count -ne 1) { throw 'Wrapped was not asked with the widget options and its own history' }
    if (!$B::Open($sum.Period) -or $plugin.Opened -ne ('Month ' + $expected.ToString('yyyy-MM'))) { throw "Open did not open Wrapped on the period: $($plugin.Opened)" }
    if (!$B::Open($null) -or $plugin.Opened -ne 'start') { throw 'Open without a period did not open Wrapped' }
    if (!$B::OpenGame($game.Id) -or $plugin.Opened -ne "game $($game.Id)") { throw "OpenGame did not open the game's story: $($plugin.Opened)" }
    # Every version (owner report: 1.3.0 was refused): more calculator arguments, no calculator, and nothing StartPage knows.
    # Its own assembly: Add-Type refuses names it already has.
    $code = @"
using System; using System.Collections.Generic; using System.Threading.Tasks;
namespace PlayniteWrapped.Stats {
    public enum PeriodKind { Week, Month, Year, All }
    public struct Period { public PeriodKind Kind { get; set; } public DateTime Start { get; set; } public DateTime End { get; set; }
        public static Period Containing(PeriodKind kind, DateTime day, DayOfWeek first) { return new Period { Kind = kind, Start = new DateTime(day.Year, 1, 1), End = new DateTime(day.Year + 1, 1, 1) }; }
        public Period Previous() { return this; } }
    public class CalcOptions { public bool ExcludeHidden { get; set; } }
    public class Shot { } public class Marks { } public class Lib { }
    public class Report { public TimeSpan TotalTime { get; set; } }
    public static class WrappedCalculator { public static bool Broken;
        public static Report Calculate(Period p, IReadOnlyList<PlayniteWrapped.Data.Session> all, Marks ach, Lib lib, CalcOptions o, IReadOnlyList<Shot> shots, int later, string more) {
            if (Broken) throw new InvalidOperationException("changed");
            return new Report { TotalTime = TimeSpan.FromHours(all != null && ach != null && lib != null && o != null && shots != null && more == null ? 9 : 1) }; } }
}
namespace PlayniteWrapped.Data {
    public class Session { public Guid GameId { get; set; } public DateTime StartLocal { get; set; } public int Seconds { get; set; } }
    public class Snapshot { public PlayniteWrapped.Stats.Lib Library { get; set; } public IReadOnlyList<Session> Sessions { get; set; } public PlayniteWrapped.Stats.Marks Achievements { get; set; } public IReadOnlyList<PlayniteWrapped.Stats.Shot> Screenshots { get; set; } }
}
namespace PlayniteWrapped {
    public class NewerPlugin { public static Guid Game; public static object Made = new NewerPlugin(); public static Func<object> Source() { return () => Made; } public static void Break() { PlayniteWrapped.Stats.WrappedCalculator.Broken = true; }
        public Task<PlayniteWrapped.Data.Snapshot> History() { var day = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            return Task.FromResult(new PlayniteWrapped.Data.Snapshot { Library = new PlayniteWrapped.Stats.Lib(), Achievements = new PlayniteWrapped.Stats.Marks(), Screenshots = new PlayniteWrapped.Stats.Shot[0],
                Sessions = new[] { new PlayniteWrapped.Data.Session { GameId = Game, StartLocal = day.AddHours(1), Seconds = 3600 }, new PlayniteWrapped.Data.Session { GameId = Game, StartLocal = day.AddHours(5), Seconds = 7200 }, new PlayniteWrapped.Data.Session { GameId = Guid.NewGuid(), StartLocal = day.AddHours(9), Seconds = 1800 }, new PlayniteWrapped.Data.Session { GameId = Game, StartLocal = day.AddDays(-3), Seconds = 1800 } } }); } }
    public class UnknownPlugin { public static Func<object> Source() { return () => new UnknownPlugin(); } }
}
"@
    $made = [Microsoft.CSharp.CSharpCodeProvider]::new(); $wanted = [CodeDom.Compiler.CompilerParameters]::new(); $wanted.GenerateInMemory = $true
    $built = $made.CompileAssemblyFromSource($wanted,$code); if ($built.Errors.HasErrors) { throw "The newer Wrapped stand-in does not compile: $($built.Errors[0])" }
    $other = $built.CompiledAssembly.GetTypes(); $newer = $other | Where-Object Name -eq 'NewerPlugin'; $unknown = $other | Where-Object Name -eq 'UnknownPlugin'
    $newer::Game = $game.Id; $B::PluginSource = $newer::Source(); $sum = $B::LoadAsync('Year',$false,$false).Result
    if ($sum.Error -or $sum.Total.TotalHours -ne 9) { throw "A calculator with more arguments was not used: $($sum.Error) $($sum.Total)" }
    $newer::Break(); $sum = $B::LoadAsync('Month',$false,$false).Result
    if ($sum.Error -or $sum.Total.TotalMinutes -ne 210 -or $sum.Previous.TotalMinutes -ne 30 -or $sum.Sessions -ne 3 -or $sum.ActiveDays -ne 1 -or $sum.Average.TotalMinutes -ne 70 -or $sum.LongestGame -ne $game.Id -or $sum.Longest.TotalHours -ne 2 -or $sum.Top.Count -ne 2 -or $sum.Top[0].Value.TotalHours -ne 3) { throw "Without Wrapped's calculator its sessions were not added up: $($sum.Error) $($sum.Total) $($sum.Sessions)" }
    $oldRoot = [LandingPage.Models.ExtensionData]::ExtensionsDataRoot; $activityRoot = Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid()); $activityFolder = Join-Path $activityRoot 'afbb1a0d-04a1-4d0c-9afa-c6e42ca855b4\GameActivity'
    New-Item -ItemType Directory $activityFolder -Force | Out-Null
    [IO.File]::WriteAllText((Join-Path $activityFolder "$($game.Id).json"),'{"Items":[{"DateSession":"' + [datetime]::UtcNow.ToString('o') + '","ElapsedSeconds":5400}]}'); [IO.File]::WriteAllText((Join-Path $activityFolder "$([guid]::NewGuid()).json"),'broken')
    [LandingPage.Models.ExtensionData]::ExtensionsDataRoot = [Func[string]]{ $activityRoot }.GetNewClosure(); $B::PluginSource = $unknown::Source()
    # Not LoadAsync: a scriptblock root cannot run on the bridge's worker thread.
    $sum = $B::AddUp([LandingPage.Models.ExtensionData]::GameActivitySessions(),'Year',$false,$false,[datetime]::Now)
    if ($sum.Total.TotalMinutes -ne 90 -or $sum.Top[0].Key -ne $game.Id) { throw "GameActivity's sessions were not added up: $($sum.Total)" }
    [LandingPage.Models.ExtensionData]::ExtensionsDataRoot = $oldRoot; Remove-Item $activityRoot -Recurse -Force
    if ($B::LoadAsync('Year',$false,$false).Result.Error) { throw 'An unknown Wrapped version was refused' }
    $B::PluginSource = [PlayniteWrapped.WrappedPlugin]::Source()
    'PASS: every Wrapped version works: more calculator arguments, a changed calculator and an unknown version.'
    'PASS: Wrapped bridge reads the period with Wrapped''s own calculator and history, opens the period, Wrapped and a game.'

    $wv = [LandingPage.Views.WrappedWidgetView]::new()
    $wv.FindGame = [Func[guid,Playnite.SDK.Models.Game]]{ param($id) if ($id -eq $game.Id) { $game } elseif ($id -eq $steamGame.Id) { $steamGame } else { $null } }
    $wv.ResolvePath = [Func[string,string]]{ param($p) $p }
    $window.Content = $wv; Pump 200
    if ($wv.Summary -eq $null -or $wv.Summary.Error) { throw "The Wrapped widget did not load: $($wv.MessageText.Text)" }
    if ($wv.TitleText.Text -ne 'Your year in games' -or $wv.TotalText.Text -ne '5h 30m' -or $wv.ComparisonText.Text -notmatch '^\+10% than the year before \(5h\)' -or $wv.RhythmText.Text -notmatch '^7 sessions .+ 4 days played .+ 47m a session$' -or $wv.LongestText.Text -ne 'Longest session: 2h in Steam Game') { throw "The Wrapped widget text is wrong: $($wv.TitleText.Text) | $($wv.TotalText.Text) | $($wv.ComparisonText.Text) | $($wv.RhythmText.Text) | $($wv.LongestText.Text)" }
    if ($wv.TopPanel.Children.Count -ne 2) { throw "Top games: $($wv.TopPanel.Children.Count)" }
    $wv.Settings.TopCount = 1; Pump 30; if ($wv.TopPanel.Children.Count -ne 1) { throw 'Top games count was ignored' }
    $click = [Windows.Input.MouseButtonEventArgs]::new([Windows.Input.Mouse]::PrimaryDevice,0,'Left'); $click.RoutedEvent = [Windows.UIElement]::MouseLeftButtonUpEvent; $wv.TopPanel.Children[0].RaiseEvent($click)
    if ($plugin.Opened -ne "game $($game.Id)") { throw "A click on a top game did not open its story: $($plugin.Opened)" }
    $wv.OpenButton.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent)); if ($plugin.Opened -notmatch '^Year ') { throw "Open Wrapped did not open the year: $($plugin.Opened)" }
    $wv.Settings.ShowComparison = $false; $wv.Settings.ShowOpenButton = $false; Pump 30
    if ($wv.ComparisonText.Visibility -eq 'Visible' -or $wv.OpenButton.Visibility -eq 'Visible') { throw 'Hidden parts still show' }
    $wv.Settings.Period = 'Month'; $wv.Settings.Which = 'Previous'; Pump 150
    if ($wv.TitleText.Text -ne ('Your ' + $expected.ToString('MMMM yyyy',[LandingPage.Utils.DisplayCulture]::Current) + ' in games')) { throw "The last month's title is wrong: $($wv.TitleText.Text)" }
    [PlayniteWrapped.WrappedPlugin]::Instance = $null; $wv.Reload() | Out-Null; Pump 150
    if ($wv.MessageText.Visibility -ne 'Visible' -or $wv.MessageText.Text -notmatch 'not installed') { throw 'The widget did not say Wrapped is missing' }
    if ([LandingPage.Views.WrappedWidgetView]::Hours([timespan]::FromMinutes(45)) -ne '45m' -or [LandingPage.Views.WrappedWidgetView]::Hours([timespan]::FromHours(12)) -ne '12h') { throw 'Hours format is wrong' }
    'PASS: Wrapped widget title, total, comparison, sessions, longest, top games, click to its story, Open Wrapped, hidden parts, last month and a missing Wrapped.'

    # ---------------------------------------------------------------- ImageRotater and screenshots in the Image widget
    $iv = [LandingPage.Views.ImageWidgetView]::new()
    $script:imageGame = $game
    $iv.Follower.SelectedGame = [Func[Playnite.SDK.Models.Game]]{ $script:imageGame }; $iv.Follower.HoveredGame = [Func[bool,Playnite.SDK.Models.Game]]{ param($k) $null }
    $iv.ResolvePath = [Func[string,string]]{ param($p) $p }
    $iv.Settings.Source = 'GameArtwork'; $iv.Settings.Artwork = 'ImageRotaterLogos'; $iv.Settings.GameSource = 'Selected'; $iv.Settings.FadeSlides = $false
    $window.Content = $iv; Pump 100
    if ($iv.Slides.Count -ne 2 -or $iv.CurrentPath -notlike '*a.png' -or $iv.ImageSource -eq $null) { throw "The Image widget did not show the game's ImageRotater logos: $($iv.Slides.Count) $($iv.CurrentPath) $($iv.Status)" }
    $iv.Settings.NextImage(); Pump 30; if ($iv.CurrentPath -notlike '*b.png') { throw 'Next image did not move through the game pictures' }
    $script:imageGame = $steamGame; [void]$iv.Follower.Update($false); Pump 30
    $iv.Settings.Artwork = 'ImageRotaterBackgrounds'; Pump 30
    if ($iv.CurrentPath -ne $steamGame.BackgroundImage) { throw "Without ImageRotater backgrounds the Playnite background should show: $($iv.CurrentPath)" }
    $iv.Settings.ArtworkFallback = $false; Pump 30; if ($iv.Status -ne 'No ImageRotater backgrounds for Steam Game.') { throw "No pictures should say so: $($iv.Status)" }
    $script:imageGame = $null; [void]$iv.Follower.Update($false); Pump 30; if ($iv.Status -notmatch 'Select or hover') { throw "No game should ask for one: $($iv.Status)" }
    # Web pictures (Steam store screenshots) come through StartPage's HTTP client.
    $script:webAsked = $null
    $iv.WebPictures = [Func[string,Threading.Tasks.Task[Windows.Media.Imaging.BitmapSource]]]{ param($a) $script:webAsked = $a; $b = [Windows.Media.Imaging.BitmapImage]::new([Uri]::new((Join-Path $rot 'b.png'))); $b.Freeze(); [Threading.Tasks.Task]::FromResult([Windows.Media.Imaging.BitmapSource]$b) }
    $iv.Settings.Source = 'File'; $iv.Settings.ImagePath = 'https://example.com/shot.jpg'; Pump 60
    if ($script:webAsked -ne 'https://example.com/shot.jpg' -or $iv.ImageSource -eq $null -or $iv.Status) { throw "A web picture was not shown: $($iv.Status)" }
    $iv.Settings.Source = 'GameArtwork'; $iv.Settings.ImagePath = ''; Pump 30
    $shots = [LandingPage.Settings.ImageWidgetSettings]::new(); $shots.Artwork = 'Screenshots'
    $list = [LandingPage.Views.ImageWidgetView]::GameArtworkSlides($game,$shots,[Func[string,string]]{ param($p) $p })
    if ($list.Count -ne 2 -or $list[0] -ne 'https://example.com/a.jpg' -or $list[1] -ne $local) { throw "Screenshots for the Image widget: $($list -join ', ')" }
    $shots.Artwork = 'Logo'; if ([LandingPage.Views.ImageWidgetView]::GameArtworkSlides($game,$shots,[Func[string,string]]{ param($p) $p })[0] -ne $Data::Logo($game.Id)) { throw 'The Extra Metadata logo was not used' }
    $text = $json::SerializeObject($iv.Settings); $back = $json::DeserializeObject($text,[LandingPage.Settings.ImageWidgetSettings])
    if ($back.Source -ne 'GameArtwork' -or $back.Artwork -ne 'ImageRotaterBackgrounds' -or $back.GameSource -ne 'Selected' -or $back.ArtworkFallback) { throw 'Game artwork settings did not round-trip' }
    $old = $json::DeserializeObject('{"ImagePath":"C:\\x.png"}',[LandingPage.Settings.ImageWidgetSettings])
    if ($old.Source -ne 'File' -or $old.GameSource -ne 'DashboardDefault' -or !$old.ArtworkFallback) { throw 'An older Image widget did not load as one file' }
    'PASS: Image widget game pictures: ImageRotater logos as slides, next, Playnite background fallback, empty and no-game messages, screenshots, logo, saved settings and older widgets.'

    # ImageRotater artwork in the Featured game (and game detail) widgets.
    $fv = [LandingPage.Views.FeaturedGameView]::new()
    [LandingPage.Views.FeaturedGameView].GetField('game',[Reflection.BindingFlags]'Instance,NonPublic').SetValue($fv,$game)
    $still = [LandingPage.Views.FeaturedGameView].GetMethod('StillArtworkPath',[Reflection.BindingFlags]'Instance,NonPublic')
    $fv.Settings.ArtworkType = 'ImageRotaterLogo'; if ($still.Invoke($fv,$null) -notlike '*a.png') { throw 'The ImageRotater logo was not used' }
    $game.CoverImage = 'cover.png'; $fv.Settings.ArtworkType = 'ImageRotaterCover'; if ($still.Invoke($fv,$null) -ne 'cover.png') { throw 'Without ImageRotater covers the Playnite cover should show' }
    $fv.Settings.ArtworkType = 'ImageRotaterSlideshow'; $game.BackgroundImage = 'bg.png'; if ($still.Invoke($fv,$null) -ne 'bg.png') { throw 'Without ImageRotater backgrounds the Playnite background should show' }
    $back = $json::DeserializeObject('{"ArtworkType":7}',[LandingPage.Settings.FeaturedGameSettings]); if ($back.ArtworkType -ne 'ImageRotaterCover') { throw 'The appended artwork types moved' }
    'PASS: Featured game ImageRotater logo, cover and background slideshow with Playnite fallbacks; appended artwork values.'

    # Edit Mode > Add view: the extension widgets have their own group.
    $category = [LandingPage.ViewModels.Layout.GridNodeViewModel].GetMethod('WidgetCategory',[Reflection.BindingFlags]'Static,NonPublic')
    foreach ($id in 'ExtensionElement','HowLongToBeatTimes','GameScreenshots','GameTrailer','GameLogo','MusicNowPlaying','SteamNews','PlayniteWrapped') { if ($category.Invoke($null,@($id)) -ne 'Extensions') { throw "$id is not in the Extensions group" } }
    if ($category.Invoke($null,@('TextWidget')) -ne 'General') { throw 'Other widgets left General' }
    'PASS: the extension widgets are in their own Extensions group of the add menu.'

    # Editors build and bind.
    foreach ($pair in @(@('HowLongToBeatWidgetSettingsView','HowLongToBeatWidgetSettings'),@('ScreenshotsWidgetSettingsView','ScreenshotsWidgetSettings'),@('TrailerWidgetSettingsView','TrailerWidgetSettings'),@('LogoWidgetSettingsView','LogoWidgetSettings'),@('NowPlayingWidgetSettingsView','NowPlayingWidgetSettings'),@('SteamNewsWidgetSettingsView','SteamNewsWidgetSettings'),@('WrappedWidgetSettingsView','WrappedWidgetSettings'),@('ImageWidgetSettingsView','ImageWidgetSettings'))) {
        $editor = New-Object ("LandingPage.Views.Settings." + $pair[0]); $model = New-Object ("LandingPage.Settings." + $pair[1]); $editor.DataContext = $model; $window.Content = $editor; Pump 60
        $layout = $editor.FindName('LayoutSelector'); if ($layout -and $layout.SelectedItem -eq $null) { throw "$($pair[0]) does not show its layout" }
    }
    $editor = [LandingPage.Views.Settings.WrappedWidgetSettingsView]::new(); $editor.DataContext = [LandingPage.Settings.WrappedWidgetSettings]::new(); $window.Content = $editor; Pump 60
    if ($editor.FindName('PeriodSelector').SelectedItem -eq $null -or $editor.FindName('WhichSelector').SelectedItem -eq $null) { throw 'The Wrapped editor does not show its period' }
    $editor = [LandingPage.Views.Settings.ImageWidgetSettingsView]::new(); $model = [LandingPage.Settings.ImageWidgetSettings]::new(); $model.Source = 'GameArtwork'; $editor.DataContext = $model; $window.Content = $editor; Pump 60
    if ($editor.FindName('ArtworkSelector').SelectedItem -eq $null -or $editor.FindName('GameSourceSelector').SelectedItem -eq $null -or !$editor.FindName('GameArtworkFields').IsVisible -or $editor.FindName('FileField').IsVisible) { throw 'The Image editor does not show the game picture choices' }
    # Owner review: music, HowLongToBeat and Wrapped progress editors show no text, trophy or bar position options.
    foreach ($kind in 'NowPlaying','HowLongToBeat','Wrapped') {
        $ed = New-Object ("LandingPage.Views.Settings." + $kind + "WidgetSettingsView"); $ed.DataContext = New-Object ("LandingPage.Settings." + $kind + "WidgetSettings"); $window.Content = $ed; Pump 80
        $look = $ed.FindName('LookEditor')
        if (!$look.PlainProgress -or $look.FindName('TextTab').Visibility -eq 'Visible' -or $look.FindName('TrophyOptions').Visibility -eq 'Visible' -or @($look.FindName('StyleBox').ItemsSource | Where-Object { "$_" -match 'Text' }).Count) { throw "$kind progress editor still shows achievement options" }
        if (!$ed.FindName('Tabs')) { throw "$kind editor has no tabs" }
    }
    if ($ed.FindName('LookEditor').FindName('CompleteOptions').Visibility -eq 'Visible') { throw 'Wrapped should have no completed color' }
    'PASS: the editors open and bind (Wrapped period, Image game pictures); tabbed music, HowLongToBeat and Wrapped editors with plain progress options.'
    $window.Close()
} finally {
    $Data::ExtensionsDataRoot = $null; $Data::ConfigurationRoot = $null; [LandingPage.Utils.WrappedBridge]::PluginSource = $null
    Remove-Item -LiteralPath $root -Recurse -Force -ErrorAction SilentlyContinue
}
