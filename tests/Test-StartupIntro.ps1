# Run -STA. Startup intros (roadmap step 22): settings persistence, media resolution, playback length modes,
# skip/exit effects, coverage targets, page intros on page switch, the global intro on open, coordination with
# the dashboard reveal and the editor. Reuses the in-memory API/window fixture.
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$fixture = Get-Content (Join-Path $PSScriptRoot 'Test-DashboardPages.ps1') -Raw
$marker = '    $window.Show()'
$prefix = $fixture.Substring(0,$fixture.IndexOf($marker)+$marker.Length)
$introTestRoot = Split-Path $PSScriptRoot -Parent
$prefix = $prefix.Replace('$root = Split-Path $PSScriptRoot -Parent','$root = $introTestRoot')
$cleanup = $fixture.Substring($fixture.LastIndexOf('} finally {'))
$body = @'
    function Pump-For($milliseconds) {
        $until = [datetime]::UtcNow.AddMilliseconds($milliseconds)
        do { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::Background); Start-Sleep -Milliseconds 10 } while ([datetime]::UtcNow -lt $until)
        $window.UpdateLayout()
    }
    function Wait-Intro($task,$limit = 15000) {
        $until = [datetime]::UtcNow.AddMilliseconds($limit)
        while (!$task.IsCompleted) { if ([datetime]::UtcNow -gt $until) { throw 'Intro did not finish in time' }; $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::Background); Start-Sleep -Milliseconds 10 }
        $task.Result
    }
    $static = [Reflection.BindingFlags]'Static,Public,NonPublic'
    # GetAdorners returns null (not an empty array) when nothing is adorned.
    function Count-Adorners($element) { $found = [Windows.Documents.AdornerLayer]::GetAdornerLayer($element).GetAdorners($element); if ($found) { $found.Count } else { 0 } }
    $json = { param($value) [Newtonsoft.Json.JsonConvert]::SerializeObject($value) }
    $introRoot = Join-Path $env:TEMP ('StartPage-intro-tests-' + [guid]::NewGuid()); [void][IO.Directory]::CreateDirectory($introRoot)
    # A real PNG for still-image intros.
    $png = Join-Path $introRoot 'intro.png'
    $visual = [Windows.Media.DrawingVisual]::new(); $dc = $visual.RenderOpen(); $dc.DrawRectangle([Windows.Media.Brushes]::OrangeRed,$null,[Windows.Rect]::new(0,0,64,36)); $dc.Close()
    $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new(64,36,96,96,[Windows.Media.PixelFormats]::Pbgra32); $bitmap.Render($visual)
    $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new(); $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = [IO.File]::Create($png); $encoder.Save($stream); $stream.Dispose()
    $ffmpeg = Get-Command ffmpeg -ErrorAction SilentlyContinue
    $gif = $null
    if ($ffmpeg) { $gif = Join-Path $introRoot 'intro.gif'; & $ffmpeg.Source -hide_banner -loglevel error -f lavfi -i 'testsrc2=size=64x32:rate=10' -t 0.6 -loop -1 -y $gif }

    try {
    # Settings: off by default globally and per page, old configs load, clamping, media resolution, round-trip.
    $fresh = [LandingPage.LandingPageSettings]::new(); $global = Get-Setting $fresh 'StartupIntro'
    if ($global.Enabled -or $global.Coverage -ne 'PlayniteWindow' -or $global.Length -ne 'UntilMediaEnds' -or $global.Media.Fit -ne 'Fit' -or $global.Media.LoopMedia -or $global.Media.VideoMuted) { throw 'Startup intro defaults are wrong' }
    $legacyPage = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Name":"Old page"}',[LandingPage.Models.DashboardPage])
    if ($legacyPage.Intro.Enabled -or (Get-Setting ([Newtonsoft.Json.JsonConvert]::DeserializeObject('{}',[LandingPage.LandingPageSettings])) 'StartupIntro').Enabled) { throw 'Configs saved before intros do not load with intros off' }
    $global.FixedMs = 1; $global.MaximumMs = 999999; $global.ExitMs = -4
    if ($global.FixedMs -ne 500 -or $global.MaximumMs -ne 60000 -or $global.ExitMs -ne 0) { throw 'Intro values are not clamped' }
    $global.MediaPath = (Join-Path $introRoot 'missing.mp4')
    if ($global.ResolveMedia()) { throw 'A missing intro file resolved to media' }
    $global.MediaPath = $png
    if ($global.ResolveMedia() -ne $png) { throw 'The chosen intro file did not resolve' }
    $global.Source = 'RandomFromFolder'; $global.FolderPath = $introRoot
    if (@($png,$gif) -notcontains $global.ResolveMedia() -or !$global.UsesFolder) { throw 'Random folder intro did not pick a supported file' }
    $saved = & $json $global
    if ($saved -match '"UsesFolder"' -or $saved -match '"UsesFixedTime"') { throw 'Runtime-only intro flags were serialized' }
    $global.Enabled = $true; $global.Exit = 'Curtain'; $global.ResetOptions()
    if (!$global.Enabled -or $global.FolderPath -ne $introRoot -or $global.Exit -ne 'Fade' -or $global.ExitMs -ne 600) { throw 'Reset options changed the intro media or missed an option' }
    # Page intros travel with profiles.
    $pageSettings = [LandingPage.LandingPageSettings]::new(); $profilePage = [LandingPage.Models.DashboardPages]::Ensure($pageSettings)
    $profilePage.Intro.Enabled = $true; $profilePage.Intro.MediaPath = $png; $profilePage.Intro.Repeat = 'EveryTime'
    $profile = [LandingPage.Models.DashboardProfiles]::Capture($pageSettings,'Intro profile')
    $capturedPage = @($profile.Snapshot.Pages)[0]
    if (!$capturedPage.Intro.Enabled -or $capturedPage.Intro.MediaPath -ne $png -or $capturedPage.Intro.Repeat -ne 'EveryTime') { throw 'Dashboard profiles did not carry the page intro' }
    $capturedPage.Intro.MediaPath = 'changed'
    if ($profilePage.Intro.MediaPath -ne $png) { throw 'Profile page intro shares state with the live page' }
    'PASS: intro defaults, legacy load, clamping, file/folder resolution, runtime flags, reset and page intros in profiles.'

    # Playback on a stage element (StartPage-area coverage path).
    $stage = [Windows.Controls.Grid]::new(); $stage.Width = 320; $stage.Height = 180; $stage.HorizontalAlignment = 'Left'; $stage.VerticalAlignment = 'Top'
    [void]$layout.Children.Add($stage); $window.UpdateLayout()
    function New-Intro($length) { $intro = [LandingPage.Settings.StartupIntroSettings]::new(); $intro.Enabled = $true; $intro.MediaPath = $png; $intro.Length = $length; $intro.FadeInMs = 0; $intro.ExitMs = 100; $intro.MinimumMs = 0; $intro }
    $introHost = [LandingPage.Utils.IntroHost]
    $fixed = New-Intro 'FixedTime'; $fixed.FixedMs = 1500
    $watch = [Diagnostics.Stopwatch]::StartNew(); $task = $introHost::PlayAsync($stage,$fixed,$null); Pump-For 60
    if (!$introHost::IsPlaying -or (Count-Adorners $stage) -ne 1 -or $introHost::Current.Artwork.Source -eq $null) { throw 'Fixed-time intro did not cover the target with the image' }
    if (!(Wait-Intro $task) -or $watch.ElapsedMilliseconds -lt 1500 -or $watch.ElapsedMilliseconds -gt 4000) { throw "Fixed-time intro length was $($watch.ElapsedMilliseconds) ms" }
    if ((Count-Adorners $stage) -ne 0 -or $introHost::Current) { throw 'Intro left its overlay behind' }
    $ready = $false; $loaded = New-Intro 'UntilDashboardLoaded'; $loaded.MinimumMs = 200; $loaded.MaximumMs = 6000
    $watch.Restart(); $task = $introHost::PlayAsync($stage,$loaded,[Func[bool]]{ $script:ready }); Pump-For 700
    if (!$introHost::IsPlaying) { throw 'Until-loaded intro ended before the dashboard was ready' }
    $script:ready = $true; [void](Wait-Intro $task)
    if ($watch.ElapsedMilliseconds -gt 2500) { throw 'Until-loaded intro did not end once the dashboard was ready' }
    $capped = New-Intro 'UntilDashboardLoaded'; $capped.MaximumMs = 1000
    $watch.Restart(); [void](Wait-Intro ($introHost::PlayAsync($stage,$capped,[Func[bool]]{ $false })))
    if ($watch.ElapsedMilliseconds -gt 2600) { throw 'Intro ignored its maximum length' }
    $long = New-Intro 'FixedTime'; $long.FixedMs = 8000
    $watch.Restart(); $task = $introHost::PlayAsync($stage,$long,$null); Pump-For 200; $presenter = $introHost::Current; $introHost::SkipCurrent(); [void](Wait-Intro $task)
    if (!$presenter.WasSkipped -or $watch.ElapsedMilliseconds -gt 2000) { throw 'Skipping did not end the intro' }
    $missing = New-Intro 'UntilMediaEnds'; $missing.MediaPath = (Join-Path $introRoot 'none.mp4')
    if (Wait-Intro ($introHost::PlayAsync($stage,$missing,$null))) { throw 'An intro without media played in until-media-ends mode' }
    foreach ($exit in @('Fade','ZoomIn','ZoomOut','Spotlight','Curtain','Cut','SlideUp','SlideDown','SlideLeft','SlideRight','Wipe','Blur')) {
        $effect = New-Intro 'FixedTime'; $effect.FixedMs = 500; $effect.Exit = $exit; $effect.ExitMs = 200
        $task = $introHost::PlayAsync($stage,$effect,$null); $exitSeen = $false
        while (!$task.IsCompleted) { if ($introHost::Current -and $introHost::Current.IsExiting -and !$introHost::IsPlaying) { $exitSeen = $true }; Pump-For 15 }
        if (!$task.Result -or ($exit -ne 'Cut' -and !$exitSeen)) { throw "Exit $exit did not run its exit phase" }
        if ((Count-Adorners $stage) -ne 0) { throw "Exit $exit left its overlay behind" }
    }
    if ($gif) {
        $media = New-Intro 'UntilMediaEnds'; $media.MediaPath = $gif; $media.MaximumMs = 8000
        $watch.Restart(); $task = $introHost::PlayAsync($stage,$media,$null); [void](Wait-Intro $task)
        if ($watch.ElapsedMilliseconds -lt 400 -or $watch.ElapsedMilliseconds -gt 6000) { throw "GIF intro did not end with the GIF ($($watch.ElapsedMilliseconds) ms)" }
        $looping = New-Intro 'UntilMediaEnds'; $looping.MediaPath = $gif; $looping.Media.LoopMedia = $true; $looping.FixedMs = 900
        $watch.Restart(); [void](Wait-Intro ($introHost::PlayAsync($stage,$looping,$null)))
        if ($watch.ElapsedMilliseconds -lt 850 -or $watch.ElapsedMilliseconds -gt 3000) { throw 'Looping GIF intro did not fall back to the fixed time' }
        'PASS: GIF intro ends with the GIF; a looping GIF uses the fixed time.'
    } else { 'NOTE: ffmpeg not found; GIF intro length checks skipped.' }
    # Step 25.8: a sequence plays every file of the list in order (still images for SequenceImageMs) and the intro ends after the last one.
    $png2 = Join-Path $introRoot 'intro2.png'; [IO.File]::Copy($png,$png2)
    $sequence = New-Intro 'UntilMediaEnds'; $sequence.Source = 'Sequence'; $sequence.MediaFiles.Add($png); $sequence.MediaFiles.Add((Join-Path $introRoot 'gone.png')); $sequence.MediaFiles.Add($png2)
    $sequence.SequenceImageMs = 500; $sequence.MaximumMs = 10000
    if (($sequence.SequenceFiles() -join ';') -ne "$png;$png2" -or $sequence.ResolveMedia() -ne $png) { throw 'Sequence files are not the existing files in order' }
    $watch.Restart(); $task = $introHost::PlayAsync($stage,$sequence,$null); $indexes = @{}
    while (!$task.IsCompleted) { if ($introHost::Current) { $indexes[$introHost::Current.SequenceIndex] = $introHost::Current.PlayedMedia }; Pump-For 15 }
    if (!$task.Result -or $watch.ElapsedMilliseconds -lt 950 -or $watch.ElapsedMilliseconds -gt 5000) { throw "Sequence intro did not last two images ($($watch.ElapsedMilliseconds) ms)" }
    if ($indexes[0] -ne $png -or $indexes[1] -ne $png2) { throw 'Sequence intro did not show the files in order' }
    $emptySequence = New-Intro 'UntilMediaEnds'; $emptySequence.Source = 'Sequence'; $emptySequence.MediaFiles.Add((Join-Path $introRoot 'gone.png'))
    if (Wait-Intro ($introHost::PlayAsync($stage,$emptySequence,$null))) { throw 'A sequence without existing files played' }
    $loopSequence = New-Intro 'UntilMediaEnds'; $loopSequence.Source = 'Sequence'; $loopSequence.MediaFiles.Add($png); $loopSequence.MediaFiles.Add($png2); $loopSequence.SequenceImageMs = 300; $loopSequence.Media.LoopMedia = $true; $loopSequence.FixedMs = 1500
    $watch.Restart(); $task = $introHost::PlayAsync($stage,$loopSequence,$null); $wrapped = $false; $last = 0
    while (!$task.IsCompleted) { if ($introHost::Current) { $now = $introHost::Current.SequenceIndex; if ($now -lt $last) { $wrapped = $true }; $last = $now }; Pump-For 15 }
    if (!$wrapped -or $watch.ElapsedMilliseconds -lt 1400) { throw 'A looping sequence did not start again and use the fixed time' }
    if ($gif) {
        $mixed = New-Intro 'UntilMediaEnds'; $mixed.Source = 'Sequence'; $mixed.MediaFiles.Add($png); $mixed.MediaFiles.Add($gif); $mixed.SequenceImageMs = 400; $mixed.MaximumMs = 10000
        $watch.Restart(); $task = $introHost::PlayAsync($stage,$mixed,$null); $sawGif = $false
        while (!$task.IsCompleted) { if ($introHost::Current -and $introHost::Current.Artwork.MediaUri) { $sawGif = $true }; Pump-For 15 }
        if (!$sawGif -or $watch.ElapsedMilliseconds -lt 800) { throw 'A sequence did not play its GIF after the image' }
    }
    if ((Count-Adorners $stage) -ne 0) { throw 'Sequence intros left their overlay behind' }
    # Owner report: the launch intro gave up at its maximum while Playnite was still frozen. holdUntil can now keep it up past
    # the maximum (up to the given limit), and still ends as soon as the condition is met.
    $held = New-Intro 'FixedTime'; $held.FixedMs = 500; $held.MaximumMs = 1000; $script:respond = $false
    $watch.Restart(); $task = $introHost::PlayAsync($stage,$held,$null,[Func[bool]]{ $script:respond }); [void](Wait-Intro $task)
    if ($watch.ElapsedMilliseconds -gt 2300) { throw 'Without a hold limit the intro did not stop at its maximum' }
    $presenterHeld = [LandingPage.Controls.IntroPresenter]::new(); [void]$stage.Children.Add($presenterHeld); $window.UpdateLayout()
    $watch.Restart(); $task = $presenterHeld.PlayAsync($held,$null,[Func[bool]]{ $script:respond },2500); [void](Wait-Intro $task)
    if ($watch.ElapsedMilliseconds -lt 2400) { throw "The hold limit did not keep the intro past its maximum ($($watch.ElapsedMilliseconds) ms)" }
    $watch.Restart(); $task = $presenterHeld.PlayAsync($held,$null,[Func[bool]]{ $script:respond },10000); Pump-For 900; $script:respond = $true; [void](Wait-Intro $task)
    if ($watch.ElapsedMilliseconds -gt 2500) { throw 'The held intro did not end once Playnite responded' }
    [void]$stage.Children.Remove($presenterHeld)
    if ([LandingPage.Utils.LaunchIntro]::HoldForPlayniteMs -ne 60000) { throw 'The launch intro does not wait up to 60 s for Playnite' }
    # Sound fade-out: the artwork lowers its volume scale to 0 and a new file restores it.
    $artwork = [LandingPage.Controls.BackgroundMediaArtwork]::new(); [void]$stage.Children.Add($artwork); $window.UpdateLayout()
    $artwork.FadeOutSound(150); Pump-For 400
    if ($artwork.VolumeScale -ne 0) { throw "The sound fade did not reach silence ($($artwork.VolumeScale))" }
    $artwork.MediaUri = [Uri]::new($png2); Pump-For 30
    if ($artwork.VolumeScale -ne 1) { throw 'A new file did not restore the full volume' }
    [void]$stage.Children.Remove($artwork)
    [void]$layout.Children.Remove($stage)
    'PASS: fixed time, until loaded (with minimum/maximum), skip, missing media, all exit effects (slides, wipe, blur), sequences in order, looping and with a GIF, sound fade-out and overlay cleanup.'

    # Step 25.8: Playnite started minimized or closed to the tray: no launch window; the intro waits for the window.
    $launchType = [LandingPage.Utils.LaunchIntro]
    if (!$launchType::StartsHidden('{"StartMinimized":true}',@('Playnite.DesktopApp.exe'))) { throw 'Start minimized was not detected' }
    if (!$launchType::StartsHidden('{"EnableTray":true}',@('Playnite.DesktopApp.exe','--startclosedtotray'))) { throw 'Start closed to tray was not detected' }
    if ($launchType::StartsHidden('{"EnableTray":false}',@('Playnite.DesktopApp.exe','--startclosedtotray'))) { throw 'Closed to tray without a tray icon counted as hidden' }
    if ($launchType::StartsHidden('{"StartMinimized":false}',@('Playnite.DesktopApp.exe')) -or $launchType::StartsHidden('not json',$null) -or $launchType::StartsHidden($null,$null)) { throw 'A normal start counted as hidden' }
    $hiddenWindow = [Windows.Window]::new(); $hiddenWindow.Width = 200; $hiddenWindow.Height = 150; $hiddenWindow.ShowInTaskbar = $false
    if ($introHost::IsShown($hiddenWindow)) { throw 'A window never shown counts as shown' }
    $shownTask = $introHost::WaitUntilShownAsync($hiddenWindow); Pump-For 50
    if ($shownTask.IsCompleted) { throw 'The intro did not wait for the hidden window' }
    $hiddenWindow.WindowState = 'Minimized'; $hiddenWindow.Show(); Pump-For 80
    if ($shownTask.IsCompleted) { throw 'The intro played into a minimized window' }
    $hiddenWindow.WindowState = 'Normal'; Pump-For 120
    if (!$shownTask.IsCompleted) { throw 'The intro did not start when the window was restored' }
    $hiddenWindow.Close()
    $hiddenDefaults = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Enabled":true}',[LandingPage.Settings.StartupIntroSettings])
    if (!$hiddenDefaults.PlayWhenWindowOpens -or !$hiddenDefaults.FadeOutSound -or $hiddenDefaults.SequenceImageMs -ne 2500) { throw 'Older intro settings do not get the new defaults' }
    $hiddenDefaults.PlayWhenWindowOpens = $false; $hiddenDefaults.FadeOutSound = $false; $hiddenDefaults.SequenceImageMs = 50; $hiddenDefaults.Source = 'Sequence'
    $roundTrip = [Newtonsoft.Json.JsonConvert]::DeserializeObject((& $json $hiddenDefaults),[LandingPage.Settings.StartupIntroSettings])
    if ($roundTrip.PlayWhenWindowOpens -or $roundTrip.FadeOutSound -or $roundTrip.SequenceImageMs -ne 300 -or $roundTrip.Source -ne 'Sequence') { throw 'New intro options do not round-trip (or the image time is not clamped)' }
    $roundTrip.ResetOptions()
    if (!$roundTrip.PlayWhenWindowOpens -or !$roundTrip.FadeOutSound -or $roundTrip.SequenceImageMs -ne 2500 -or $roundTrip.Source -ne 'Sequence') { throw 'Reset options did not restore the new options or changed the source' }
    'PASS: minimized and tray starts are detected, the intro waits for a shown, restored window, and the new options load, round-trip and reset.'

    # Coverage targets: the StartPage view or the whole window content.
    if (![object]::ReferenceEquals($introHost::Target('StartPageArea',$view),$view) -or ![object]::ReferenceEquals($introHost::Target('PlayniteWindow',$view),$window.Content)) { throw 'Intro coverage did not pick the StartPage area or the whole window' }
    'PASS: coverage picks the StartPage area or the whole Playnite window.'

    # Page intros on switching pages, and the global intro when StartPage opens.
    $introHost::ResetSession()
    $settingsObject = $vm.Settings.Settings
    $pages = Get-Setting $settingsObject 'DashboardPages'
    $origin = $vm.SelectedPage
    $introPage = [LandingPage.Models.DashboardPages]::Add($settingsObject,'Intro page')
    $introPage.Intro.Enabled = $true; $introPage.Intro.MediaPath = $png; $introPage.Intro.Length = 'FixedTime'; $introPage.Intro.FixedMs = 500
    $introPage.Intro.Coverage = 'StartPageArea'; $introPage.Intro.FadeInMs = 0; $introPage.Intro.ExitMs = 0; $introPage.Intro.Repeat = 'OncePerSession'
    $viewType = [LandingPage.Views.StartPageView]
    $viewType.GetMethod('WatchIntroModel',$flags).Invoke($view,@())
    function Switch-To($page) {
        $switch = $vm.SwitchPageAsync($page)
        try { $null = Wait-Task $switch } catch { $detail = $switch.Exception; while ($detail.InnerException) { $detail = $detail.InnerException }; throw ('Switch to ' + $page.Name + ' failed: ' + $detail.GetType().Name + ': ' + $detail.Message + ' @ ' + ($detail.StackTrace -split "`n" | Select-Object -First 3) -join ' | ') }
        if ($vm.SelectedPage.Id -ne $page.Id) { throw ('Could not switch to page ' + $page.Name + '; still on ' + $vm.SelectedPage.Name + '; canChange=' + $vm.CanChangePages) }
    }
    # Counts intros that started during the action: a 500 ms page intro can start and end within a slow page switch
    # (the switch includes its transition), so looking for a playing intro afterwards was timing-dependent.
    function Played-During($action) {
        $script:lastIntro = '(none)'; $before = $introHost::StartedCount; $null = & $action
        $until = [datetime]::UtcNow.AddMilliseconds(1500)
        while ($introHost::StartedCount -eq $before -and [datetime]::UtcNow -lt $until) { Pump-For 20 }
        if ($introHost::Current) { $script:lastIntro = $introHost::Current.PlayedMedia + ' page=' + $vm.SelectedPage.Name + ' global=' + $introHost::GlobalPlayed }
        # Let a started intro finish so the next check starts with nothing playing.
        $done = [datetime]::UtcNow.AddMilliseconds(5000); while ($introHost::Current -and [datetime]::UtcNow -lt $done) { Pump-For 20 }
        return [bool]($introHost::StartedCount -gt $before)
    }
    if (!(Played-During { Switch-To $introPage })) { throw 'Switching to a page with an intro did not play it' }
    Switch-To $origin
    if (Played-During { Switch-To $introPage }) { throw 'A first-switch-only page intro played twice in one session' }
    $introPage.Intro.Repeat = 'EveryTime'; Switch-To $origin
    if (!(Played-During { Switch-To $introPage })) { throw 'An every-switch page intro did not play again' }
    Switch-To $origin
    $globalIntro = Get-Setting $settingsObject 'StartupIntro'
    $globalIntro.Enabled = $true; $globalIntro.MediaPath = $png; $globalIntro.Length = 'FixedTime'; $globalIntro.FixedMs = 500; $globalIntro.Coverage = 'StartPageArea'; $globalIntro.FadeInMs = 0; $globalIntro.ExitMs = 0
    $globalIntro.Repeat = 'OncePerSession'; $introHost::GlobalPlayed = $true
    if (Played-During { $viewType.GetMethod('BeginIntroOnOpen',$flags).Invoke($view,@()) }) { throw ('A once-per-session global intro played after Playnite already showed it: ' + $script:lastIntro) }
    $globalIntro.Repeat = 'EveryTime'
    if (!(Played-During { $viewType.GetMethod('BeginIntroOnOpen',$flags).Invoke($view,@()) })) { throw 'An every-open global intro did not play when StartPage opened' }
    'PASS: page intros on first or every switch, and the global intro once per session or on every StartPage open.'

    # Owner report (step 26.2): the whole-window intro at Playnite's start must not play in Fullscreen mode.
    $apiField = [Playnite.SDK.Plugins.Plugin].GetField('PlayniteApi',$flags); $usualApi = $apiField.GetValue($plugin); $script:mode = [Playnite.SDK.ApplicationMode]::Fullscreen
    $handlerType = [Func[System.Runtime.Remoting.Messaging.IMethodCallMessage,object]]
    $info = [DashboardTestProxy]::new([Playnite.SDK.IPlayniteInfoAPI],($handlerType{ param($call) if ($call.MethodName -eq 'get_Mode') { $script:mode } })).GetTransparentProxy()
    $modeApi = [DashboardTestProxy]::new([Playnite.SDK.IPlayniteAPI],($handlerType{ param($call) if ($call.MethodName -eq 'get_ApplicationInfo') { $info } })).GetTransparentProxy()
    $atLaunch = [LandingPage.LandingPageExtension].GetMethod('PlayStartupIntroAtLaunch',$flags)
    $globalIntro.Coverage = 'PlayniteWindow'; $globalIntro.Repeat = 'OncePerSession'; $introHost::GlobalPlayed = $false; $apiField.SetValue($plugin,$modeApi)
    try {
        if ((Played-During { $atLaunch.Invoke($plugin,@()) }) -or $introHost::GlobalPlayed) { throw 'The startup intro played in Fullscreen mode' }
        $script:mode = [Playnite.SDK.ApplicationMode]::Desktop
        if (!(Played-During { $atLaunch.Invoke($plugin,@()) })) { throw 'The startup intro did not play in Desktop mode' }
    } finally { $apiField.SetValue($plugin,$usualApi); $globalIntro.Coverage = 'StartPageArea'; $introHost::GlobalPlayed = $true }
    'PASS: the startup intro plays when Playnite starts in Desktop mode and never in Fullscreen mode.'

    # The dashboard reveal waits behind a playing intro and starts as the intro exits.
    $reveal = Get-Setting $settingsObject 'StartupAnimation'; $reveal.Effect = 'Fade'; $reveal.DurationMs = 150
    $viewType.GetField('DashboardAnimationsEnabled',$flags).SetValue($view,[Func[bool]]{ $true })
    # A long intro, skipped after the check: a slow pump can no longer outlast it, and the check runs only while it covers.
    $cover = New-Intro 'FixedTime'; $cover.FixedMs = 3000; $cover.ExitMs = 200
    $introTask = $introHost::PlayAsync($view,$cover,$null)
    $revealTask = $viewType.GetMethod('PlayStartupAnimationAsync',$flags).Invoke($view,@($true)); Pump-For 400
    if (!$introHost::IsPlaying) { throw 'The covering intro ended before the reveal check' }
    if ($revealTask.IsCompleted -or $view.StartupAnimator.IsRunning) { throw 'The dashboard reveal started while the intro covered the dashboard' }
    $introHost::SkipCurrent(); [void](Wait-Intro $introTask); Wait-Task $revealTask
    if (!$revealTask.Result) { throw 'The dashboard reveal did not run after the intro' }
    $viewType.GetMethod('CancelStartupAnimation',$flags).Invoke($view,@()); $reveal.Effect = 'None'; $globalIntro.Enabled = $false
    'PASS: the dashboard reveal waits for the intro and runs as it exits.'

    # Launch intro: its own window and UI thread while Playnite loads, held until Playnite reports it is ready.
    $launch = [LandingPage.Utils.LaunchIntro]
    $maximized = $false
    $normal = $launch::ParseBounds('{"Positions":{"Main_V2":{"Position":{"X":193.0,"Y":146.0},"Size":{"X":2119.0,"Y":1186.0},"State":0}}}',[ref]$maximized)
    if ($normal.X -ne 193 -or $normal.Width -ne 2119 -or $maximized) { throw 'Saved Playnite window bounds were not read' }
    $newer = $launch::ParseBounds('{"Positions":{"Main_V2":{"Position":{"X":1.0,"Y":2.0},"Size":{"X":800.0,"Y":600.0},"State":0},"Main_V3":{"Position":{"X":320.0,"Y":160.0},"Size":{"X":1920.0,"Y":1080.0},"State":0}}}',[ref]$maximized)
    if($newer.X -ne 320 -or $newer.Width -ne 1920) { throw "The intro does not use Playnite's current window position ($newer)" }
    if(-not ('BannerWindow' -as [type])) { Add-Type 'using System;using System.Runtime.InteropServices;public static class BannerWindow{[DllImport("user32.dll",CharSet=CharSet.Unicode)]public static extern IntPtr CreateWindowEx(int e,string c,string t,int s,int x,int y,int w,int h,IntPtr p,IntPtr m,IntPtr i,IntPtr l);[DllImport("user32.dll")]public static extern bool DestroyWindow(IntPtr h);}' }
    $isBanner = $launch.GetMethod('IsLoadingBanner',[Reflection.BindingFlags]'Static,NonPublic'); $plain = [BannerWindow]::CreateWindowEx(0,'Static','x',0,0,0,500,320,[IntPtr]::Zero,[IntPtr]::Zero,[IntPtr]::Zero,[IntPtr]::Zero)
    try { if($isBanner.Invoke($null,@($plain))) { throw 'A normal window is taken for the loading banner' } } finally { [void][BannerWindow]::DestroyWindow($plain) }
    [void]$launch::ParseBounds('{"Positions":{"Main_V2":{"Position":{"X":0.0,"Y":0.0},"Size":{"X":1600.0,"Y":900.0},"State":2}}}',[ref]$maximized)
    if (!$maximized) { throw 'A maximized Playnite window was not detected' }
    if (!$launch::ParseBounds('not json',[ref]$maximized).IsEmpty -or !$launch::ParseBounds('{"Positions":{}}',[ref]$maximized).IsEmpty) { throw 'Invalid window positions did not fall back' }
    $fallback = $launch::Visible([Windows.Rect]::new(-90000,-90000,800,600))
    if ($fallback.Width -lt 200 -or !$fallback.IntersectsWith([Windows.Rect]::new([Windows.SystemParameters]::VirtualScreenLeft,[Windows.SystemParameters]::VirtualScreenTop,[Windows.SystemParameters]::VirtualScreenWidth,[Windows.SystemParameters]::VirtualScreenHeight))) { throw 'Off-screen bounds were not moved onto a screen' }
    function Wait-Launch($limit) { $until = [datetime]::UtcNow.AddMilliseconds($limit); while ($launch::IsRunning -and [datetime]::UtcNow -lt $until) { Pump-For 30 }; !$launch::IsRunning }
    $area = [Windows.Rect]::new(40,40,320,180)
    $early = New-Intro 'FixedTime'; $early.FixedMs = 400; $early.MaximumMs = 15000; $early.ExitMs = 100
    if (!$launch::Start($early,$area,$false)) { throw 'Launch intro did not start' }
    Pump-For 1200
    if (!$launch::IsRunning -or !$introHost::IsPlaying -or !$launch::Window) { throw 'Launch intro did not hold until Playnite was ready' }
    if ($launch::Start($early,$area,$false)) { throw 'A second launch intro started while one was running' }
    $launch::PlayniteReady = $true
    if (!(Wait-Launch 4000)) { throw 'Launch intro did not end once Playnite was ready' }
    if ($introHost::IsPlaying -or $launch::Window -or $launch::Dispatcher) { throw 'Launch intro left its window or thread behind' }
    $capped = New-Intro 'FixedTime'; $capped.FixedMs = 300; $capped.MaximumMs = 1200; $capped.ExitMs = 0
    $watch.Restart(); [void]$launch::Start($capped,$area,$false)
    # Step 25.8 (owner report): past its maximum it keeps covering a Playnite that does not respond yet, and ends once it does.
    if (Wait-Launch 3000) { throw 'Launch intro revealed Playnite before it responded' }
    $launch::PlayniteReady = $true
    if (!(Wait-Launch 4000) -or $watch.ElapsedMilliseconds -gt 8000) { throw 'Launch intro did not end once Playnite responded after its maximum' }
    $skippable = New-Intro 'FixedTime'; $skippable.FixedMs = 9000; $skippable.MaximumMs = 20000; $skippable.ExitMs = 0
    [void]$launch::Start($skippable,$area,$false); Pump-For 500; $launch::Skip()
    if (!(Wait-Launch 3000)) { throw 'Skipping did not end the launch intro' }
    $noMedia = New-Intro 'UntilMediaEnds'; $noMedia.MediaPath = (Join-Path $introRoot 'none.mp4')
    if ($launch::Start($noMedia,$area,$false)) { throw 'A launch intro without media started' }
    if ($gif) {
        # GIF frames decode and present on the launch intro's own UI thread.
        $gifLaunch = New-Intro 'UntilMediaEnds'; $gifLaunch.MediaPath = $gif; $gifLaunch.MaximumMs = 8000; $gifLaunch.ExitMs = 0
        $watch.Restart(); [void]$launch::Start($gifLaunch,$area,$false); $launch::PlayniteReady = $true
        $frameSeen = $false; $until = [datetime]::UtcNow.AddSeconds(8)
        while ($launch::IsRunning -and [datetime]::UtcNow -lt $until) { $presenter = $launch::Presenter; if ($presenter -and $presenter.PlayedMedia -eq $gif) { $frameSeen = $true }; Pump-For 30 }
        if (!$frameSeen -or $launch::IsRunning -or $watch.ElapsedMilliseconds -lt 400 -or $watch.ElapsedMilliseconds -gt 6500) { throw "GIF launch intro did not play to its end on its own thread ($($watch.ElapsedMilliseconds) ms)" }
    }
    'PASS: launch intro reads saved window bounds, runs on its own thread, holds until Playnite is ready, honors maximum and skip, and cleans up.'

    # Editors: global wording in settings, page wording in the page manager, folder field toggles.
    $editor = [LandingPage.Views.Settings.StartupIntroSettingsView]::new(); $editor.DataContext = [LandingPage.Settings.StartupIntroSettings]::new(); $editor.DataContext.Enabled = $true
    [void]$view.Content.Children.Add($editor); $window.UpdateLayout(); Pump-For 50
    if ($editor.FindName('RepeatOnce').Content -ne 'When Playnite starts' -or $editor.FindName('PlayOnOpenToggle').Visibility -ne 'Collapsed') { throw 'Global intro editor uses page wording' }
    if ($editor.FindName('FileField').Visibility -ne 'Visible' -or $editor.FindName('FolderField').Visibility -ne 'Collapsed') { throw 'Intro editor does not show the file field for a single file' }
    # Step 25.8: tabs like the other editors; the sequence options and the minimized-start option.
    if ((@($editor.FindName('Tabs').Pages | ForEach-Object Header) -join ',') -ne 'Media,When,Length,Exit,Framing') { throw 'The intro editor does not have its five tabs' }
    if ($editor.FindName('SequenceOptions').Visibility -ne 'Collapsed' -or $editor.FindName('HiddenStartOptions').Visibility -ne 'Visible') { throw 'Intro editor shows sequence options for a file or hides the minimized-start option' }
    $editor.DataContext.Source = 'Sequence'; Pump-For 30
    if ($editor.FindName('SequenceOptions').Visibility -ne 'Visible' -or $editor.FindName('ListField').Visibility -ne 'Visible' -or $editor.FindName('FileField').Visibility -ne 'Collapsed') { throw 'Intro editor does not show the list and sequence options for a sequence' }
    $editor.FindName('Tabs').ShowPage('Exit'); Pump-For 30
    if (@($editor.FindName('ExitSelector').Items | Where-Object { "$($_.Tag)" -in @('Blur','SlideUp','SlideDown','SlideLeft','SlideRight','Wipe') }).Count -ne 6 -or $editor.FindName('FadeOutSoundToggle').IsChecked -ne $true) { throw 'The Exit tab lacks the new exits or the sound fade' }
    $editor.DataContext.Source = 'RandomFromFolder'; Pump-For 30
    if ($editor.FindName('FileField').Visibility -ne 'Collapsed' -or $editor.FindName('FolderField').Visibility -ne 'Visible') { throw 'Intro editor does not switch to the folder field' }
    if ($editor.FindName('LaunchOptions').Visibility -ne 'Visible') { throw 'Launch options are hidden for the whole-window startup intro' }
    $editor.DataContext.Coverage = 'StartPageArea'; Pump-For 30
    if ($editor.FindName('LaunchOptions').Visibility -ne 'Collapsed') { throw 'Launch options are shown for a StartPage-area intro' }
    $editor.DataContext.Coverage = 'PlayniteWindow'; $editor.DataContext.Repeat = 'EveryTime'; Pump-For 30
    if ($editor.FindName('LaunchOptions').Visibility -ne 'Collapsed') { throw 'Launch options are shown for an every-open intro' }
    $editor.DataContext.Repeat = 'OncePerSession'
    $editor.IsPageIntro = $true
    if ($editor.FindName('RepeatOnce').Content -notmatch 'this page' -or $editor.FindName('PlayOnOpenToggle').Visibility -ne 'Visible' -or $editor.FindName('LaunchOptions').Visibility -ne 'Collapsed') { throw 'Page intro editor does not use page wording' }
    if ($editor.FindName('HiddenStartOptions').Visibility -ne 'Collapsed') { throw 'A page intro editor shows the minimized-start option' }
    [void]$view.Content.Children.Remove($editor)
    $view.ShowPages(); Pump-For 50
    $pageEditor = $view.FindName('PageIntroEditor')
    if (!$pageEditor.IsPageIntro -or ![object]::ReferenceEquals($pageEditor.DataContext,$vm.SelectedPage.Intro)) { throw 'Page manager intro editor is not bound to the selected page' }
    $view.GetType().GetMethod('ClosePages_Click',$flags).Invoke($view,@($null,[Windows.RoutedEventArgs]::new()))
    'PASS: intro editors use global/page wording, switch file/folder fields and bind the page manager to the selected page.'

    # Editor preview: "until the dashboard has loaded" cannot be simulated, so a clip plays to its end; with a repeated
    # part, the preview then repeats that part three times before it ends.
    if ($gif) {
        $previewSettings = [LandingPage.Settings.StartupIntroSettings]::new(); $previewSettings.Enabled = $true; $previewSettings.MediaPath = $gif
        $previewSettings.Length = 'UntilDashboardLoaded'; $previewSettings.MinimumMs = 0; $previewSettings.FadeInMs = 0; $previewSettings.ExitMs = 0
        $previewSettings.AfterEnd = 'RepeatEnd'; $previewSettings.AfterEndRepeatMs = 300
        $previewEditor = [LandingPage.Views.Settings.StartupIntroSettingsView]::new(); $previewEditor.DataContext = $previewSettings
        [void]$view.Content.Children.Add($previewEditor); $window.UpdateLayout(); Pump-For 50
        $previewEditor.GetType().GetMethod('Preview_Click',$flags).Invoke($previewEditor,@($null,[Windows.RoutedEventArgs]::new()))
        $watch = [Diagnostics.Stopwatch]::StartNew(); $previewPresenter = $null; $until = [datetime]::UtcNow.AddSeconds(15)
        do {
            Pump-For 20
            # Keep the presenter: it records the repeats played when it starts to exit, after which it is no longer Current
            # (sampling the live count could miss the last repeat, which ends the preview within one poll).
            if ($introHost::Current) { $previewPresenter = $introHost::Current }
            if ([datetime]::UtcNow -gt $until) { throw 'The intro preview did not finish' }
        } while ($previewEditor.FindName('PreviewStatus').Text -notmatch 'finished|could not')
        $status = $previewEditor.FindName('PreviewStatus').Text
        $mostRepeats = if ($previewPresenter) { $previewPresenter.RepeatsPlayed } else { 0 }
        if ($mostRepeats -lt 3 -or $watch.ElapsedMilliseconds -lt 1100 -or $status -notmatch 'whole clip.*last 300 ms 3 times') { throw "The intro preview did not play the whole clip and repeat the last part three times ($mostRepeats repeats, $($watch.ElapsedMilliseconds) ms, '$status')" }
        if ($previewSettings.Length -ne 'UntilDashboardLoaded' -or $previewSettings.MaximumMs -eq 60000) { throw 'The intro preview changed the saved intro settings' }
        $previewSettings.AfterEnd = 'HoldLastFrame'
        $previewEditor.GetType().GetMethod('Preview_Click',$flags).Invoke($previewEditor,@($null,[Windows.RoutedEventArgs]::new()))
        $watch.Restart(); $until = [datetime]::UtcNow.AddSeconds(15)
        do { Pump-For 20; if ([datetime]::UtcNow -gt $until) { throw 'The plain intro preview did not finish' } } while ($previewEditor.FindName('PreviewStatus').Text -notmatch 'finished|could not')
        if ($watch.ElapsedMilliseconds -lt 400 -or $previewEditor.FindName('PreviewStatus').Text -notmatch 'whole clip') { throw "The intro preview of an until-loaded intro did not play the whole clip ($($watch.ElapsedMilliseconds) ms)" }
        [void]$view.Content.Children.Remove($previewEditor)
        'PASS: the intro preview plays the whole clip, then the repeated part three times, without changing the saved settings.'
    } else { 'SKIP: ffmpeg not found; intro preview of the repeated part not checked.' }
    } finally { $introHost::ResetSession(); Remove-Item -Recurse -Force $introRoot -ErrorAction SilentlyContinue }

'@
Invoke-Expression ($prefix + "`n" + $body + "`n" + $cleanup)
