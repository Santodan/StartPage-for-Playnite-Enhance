# Run -STA. Step 25.9: game launch hand-over to Splash Plus. Settings (defaults, older configs, limits, round-trip,
# reset), the launch coordinator with a stand-in Splash Plus window (window title SplashAddonPlusSplashScreen):
# media held and released, intros stopped, running background, cancelled starts, every-launch and never modes, the
# splash shown before the game event, custom titles, the launch effect and returning after the game, and the editor.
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
function Wait-Until([scriptblock]$condition,$limit = 4000,$message = 'Timed out') {
    $until = [datetime]::UtcNow.AddMilliseconds($limit)
    while (!(& $condition)) { if ([datetime]::UtcNow -gt $until) { throw $message }; Pump 20 }
}
$json = [Newtonsoft.Json.JsonConvert]
$C = [LandingPage.Utils.GameLaunchCoordinator]
$M = [LandingPage.Controls.BackgroundMediaArtwork]

# ---------------------------------------------------------------- settings
$options = [LandingPage.Settings.GameLaunchSettings]::new()
if ($options.Apply -ne 'WhenSplashShows' -or $options.MediaAction -ne 'Pause' -or $options.MediaResume -ne 'WhenLaunchEnds' -or !$options.StopIntrosAndTransitions -or !$options.RunningBackgroundFromLaunch -or
    $options.Effect -ne 'None' -or $options.EffectCoverage -ne 'PlayniteWindow' -or !$options.WaitForEffect -or $options.ReturnToStartPage -or $options.ReturnToLaunchPage -or $options.ReplayRevealAfterGame -or
    $options.SplashWindowTitles -ne 'SplashAddonPlusSplashScreen' -or $options.MaximumLaunchSeconds -ne 120) { throw 'Game launch defaults are wrong' }
# LandingPageSettings has members differing only in case: read through reflection, not PowerShell's property access.
$launchProperty = [LandingPage.LandingPageSettings].GetProperty('GameLaunch')
$old = $launchProperty.GetValue($json::DeserializeObject('{}',[LandingPage.LandingPageSettings]))
if ($old -eq $null -or $old.Apply -ne 'WhenSplashShows' -or $old.Effect -ne 'None') { throw 'Settings saved before step 25.9 do not load with the default launch options' }
if ($launchProperty.GetValue($json::DeserializeObject('{"GameLaunch":null}',[LandingPage.LandingPageSettings])) -eq $null) { throw 'A null GameLaunch was not replaced by defaults' }
$options.EffectMs = 99999; $options.LowerVolume = 4; $options.MaximumLaunchSeconds = 1; $options.ZoomScale = 9; $options.BlurRadius = -3; $options.Apply = [Enum]::ToObject([LandingPage.Settings.LaunchOptionsApply],77)
if ($options.EffectMs -ne 5000 -or $options.LowerVolume -ne 1 -or $options.MaximumLaunchSeconds -ne 10 -or $options.ZoomScale -ne 2 -or $options.BlurRadius -ne 0 -or $options.Apply -ne 'WhenSplashShows') { throw 'Launch values are not clamped' }
$options.Effect = 'Artwork'; $options.MediaAction = 'LowerVolume'; $options.ReturnToLaunchPage = $true; $options.SplashWindowTitles = "SplashAddonPlusSplashScreen`r`nMy Splash"; $options.LaunchText = 'Go {name} on {platform} from {source}'
$saved = $json::SerializeObject($options)
if ($saved -match '"IsActive"|"HasEffect"|"UsesLowerVolume"|"ChangesMedia"|"SplashTitles"') { throw 'Runtime-only launch flags were serialized' }
$copy = $json::DeserializeObject($saved,[LandingPage.Settings.GameLaunchSettings])
if ($copy.Effect -ne 'Artwork' -or $copy.MediaAction -ne 'LowerVolume' -or !$copy.ReturnToLaunchPage -or @($copy.SplashTitles).Count -ne 2) { throw 'Launch settings did not round-trip' }
if (!$copy.IsSplashTitle(' my splash ') -or $copy.IsSplashTitle('Playnite') -or $copy.IsSplashTitle('')) { throw 'Splash window titles are not matched correctly' }
if ($copy.FormatLaunchText('Halo','PC','Shelf') -ne 'Go Halo on PC from Shelf') { throw "Launch text placeholders: $($copy.FormatLaunchText('Halo','PC','Shelf'))" }
$copy.ResetOptions()
if ($copy.Effect -ne 'None' -or $copy.MediaAction -ne 'Pause' -or $copy.ReturnToLaunchPage -or $copy.SplashWindowTitles -ne 'SplashAddonPlusSplashScreen' -or $copy.LaunchText -ne "Starting {name}$([char]0x2026)") { throw 'Reset options missed a launch option' }
'PASS: launch settings defaults, older configs, limits, round-trip without runtime flags, splash titles, launch text and reset.'

# Media volume math (the fade drives the progress from 0 to 1).
$M::SetLaunchMedia('LowerVolume',.2,.5)
if ([Math]::Abs($M::LaunchAdjustedVolume(.8) - .5) -gt .0001 -or $M::LaunchPaused) { throw 'Lowered launch volume is wrong' }
$M::SetLaunchMedia('Pause',.2,.5); if ([Math]::Abs($M::LaunchAdjustedVolume(.8) - .4) -gt .0001 -or $M::LaunchPaused) { throw 'Half-faded pause volume is wrong' }
$M::SetLaunchMedia('Pause',.2,1); if (!$M::LaunchPaused -or $M::LaunchAdjustedVolume(.8) -ne 0) { throw 'A finished pause fade did not pause' }
$M::SetLaunchMedia('Pause',.2,0); if ($M::LaunchPaused -or $M::LaunchAction -ne 'KeepPlaying' -or $M::LaunchAdjustedVolume(.8) -ne .8) { throw 'Releasing the launch media did not restore it' }
'PASS: launch media volume, pause and release.'

# ---------------------------------------------------------------- coordinator with stand-ins
$script:opts = [LandingPage.Settings.GameLaunchSettings]::new(); $script:opts.MediaFadeMs = 0
$script:started = [Collections.Generic.List[string]]::new(); $script:stops = 0; $script:backgrounds = 0; $script:restores = 0; $script:after = [Collections.Generic.List[object]]::new()
$C::OptionsSource = [Func[LandingPage.Settings.GameLaunchSettings]]{ $script:opts }
$C::SplashPlusInstalled = [Func[bool]]{ $true }
$C::StartGameAction = [Action[Playnite.SDK.Models.Game]]{ param($game) $script:started.Add($game.Name) }
$C::StopDashboardMotion = [Action]{ $script:stops++ }
$C::EngageRunningBackground = [Action[Playnite.SDK.Models.Game]]{ param($game) $script:backgrounds++ }
$C::CancelRunningBackground = [Action]{ $script:restores++ }
$C::AfterGame = [Action[LandingPage.Utils.LaunchRecord]]{ param($record) $script:after.Add($record) }
$C::ResolveFile = [Func[string,string]]{ param($path) $path }
$C::CurrentPageId = [Func[Guid]]{ $script:pageId }
$script:pageId = [guid]::NewGuid()
$C::Hook()
function New-Game($name) { $game = [Playnite.SDK.Models.Game]::new($name); $game.Id = [guid]::NewGuid(); $game }
function Show-Splash($title = 'SplashAddonPlusSplashScreen') {
    $splash = [Windows.Window]::new(); $splash.Title = $title; $splash.Width = 200; $splash.Height = 120; $splash.ShowActivated = $false; $splash.WindowStyle = 'None'; $splash.ShowInTaskbar = $false
    $splash.Left = -3000; $splash.Show(); Pump 60; $splash
}
function Reset-Run { $C::Reset(); $script:stops = 0; $script:backgrounds = 0; $script:restores = 0; $script:after.Clear(); $script:started.Clear() }

try {
    # A: no splash screen, "when a splash screen is shown": StartPage changes nothing.
    Reset-Run; $game = New-Game 'Plain'
    $C::GameStarting($game); Pump 40
    if ($C::Engaged -or $C::MediaHeld -or $script:stops -or $script:backgrounds -or $C::Phase -ne 'Launching') { throw 'A launch without a splash screen changed StartPage' }
    $C::GameStarted($game); if ($C::Phase -ne 'Running') { throw 'The game did not move to Running' }
    $C::GameStopped($game,$false); Pump 40
    if ($C::Phase -ne 'Idle' -or $script:after.Count -ne 1 -or $script:after[0].GameId -ne $game.Id) { throw 'Closing the game did not finish the launch and run the after-game step' }
    'PASS: without a splash screen nothing changes; the game runs and the after-game step follows.'

    # B: Splash Plus shows its window at OnGameStarting: media paused, intros stopped, running background; the splash
    # closes when the game window appears: media back.
    Reset-Run; $game = New-Game 'Splashy'
    $C::GameStarting($game); $splash = Show-Splash
    if (!$C::Engaged -or !$C::MediaHeld -or !$M::LaunchPaused -or $script:stops -ne 1 -or $script:backgrounds -ne 1 -or $C::Phase -ne 'Splash' -or $C::SplashesSeen -ne 1 -or !$C::Current.SplashSeen) { throw "The Splash Plus window was not handled (engaged=$($C::Engaged), paused=$($M::LaunchPaused), stops=$script:stops, backgrounds=$script:backgrounds, phase=$($C::Phase))" }
    $C::GameStarted($game); if ($C::Phase -ne 'Splash' -or !$M::LaunchPaused) { throw 'The launch ended while the splash screen was still shown' }
    $splash.Close(); Pump 60
    if ($C::MediaHeld -or $M::LaunchProgress -ne 0 -or $C::Phase -ne 'Running') { throw 'Closing the splash screen did not bring the media back' }
    $C::GameStopped($game,$false); Pump 30
    if ($script:restores -ne 0) { throw 'A game that ran must not restore the background through the cancel path' }
    'PASS: Splash Plus window pauses StartPage media, ends intros, shows the running background, and closing it resumes the media.'

    # C: the sound fades over the fade time.
    Reset-Run; $script:opts.MediaFadeMs = 400; $game = New-Game 'Fade'
    $C::GameStarting($game); $splash = Show-Splash
    $first = $M::LaunchProgress
    if ($first -ge 1 -or $M::LaunchPaused) { throw "The media paused at once despite the fade ($first)" }
    Wait-Until { $M::LaunchPaused } 3000 'The fade never reached the pause'
    $splash.Close(); Pump 60; Wait-Until { $M::LaunchProgress -eq 0 } 3000 'The media did not fade back in'
    $C::GameStopped($game,$false); $script:opts.MediaFadeMs = 0
    'PASS: the media sound fades out before pausing and back in after the splash screen.'

    # D: a cancelled start (Playnite clears IsLaunching without IsRunning) puts everything back.
    Reset-Run; $game = New-Game 'Cancelled'
    $C::GameStarting($game); $splash = Show-Splash
    $game.IsLaunching = $true; $C::GameUpdated($game)
    $game.IsLaunching = $false; $C::GameUpdated($game); Pump 40
    if ($C::Phase -ne 'Idle' -or $C::MediaHeld -or $script:restores -ne 1 -or !$C::Last.Cancelled) { throw 'A cancelled start did not restore StartPage' }
    $splash.Close(); Pump 40
    if ($C::Phase -ne 'Idle') { throw 'The splash closing after a cancel started a new launch' }
    # An unrelated update before Playnite marked the game as launching is ignored.
    Reset-Run; $game = New-Game 'Early update'; $C::GameStarting($game); $C::GameUpdated($game)
    if ($C::Phase -eq 'Idle') { throw 'An update before IsLaunching ended the launch' }
    $C::GameStopped($game,$false)
    'PASS: a cancelled start restores the background and media; early database updates are ignored.'

    # E: "when the game closes": the media stays paused after the splash screen.
    Reset-Run; $script:opts.MediaResume = 'WhenGameCloses'; $game = New-Game 'Hold'
    $C::GameStarting($game); $splash = Show-Splash; $C::GameStarted($game); $splash.Close(); Pump 40
    if (!$M::LaunchPaused) { throw 'Media resumed at the splash close despite When the game closes' }
    $C::GameStopped($game,$false); Pump 40
    if ($M::LaunchPaused -or $C::MediaHeld) { throw 'Media did not resume when the game closed' }
    $script:opts.MediaResume = 'WhenLaunchEnds'
    'PASS: media can stay paused until the game closes.'

    # F: every launch: StartPage reacts without a splash screen and lets go once the game runs.
    Reset-Run; $script:opts.Apply = 'EveryLaunch'; $game = New-Game 'Every'
    $C::GameStarting($game); if (!$M::LaunchPaused -or $script:stops -ne 1) { throw 'Every launch did not pause the media at OnGameStarting' }
    $C::GameStarted($game); Pump 30; if ($M::LaunchPaused) { throw 'Every launch kept the media paused after the game started' }
    $C::GameStopped($game,$false)
    # G: never: the splash screen is ignored.
    Reset-Run; $script:opts.Apply = 'Never'; $game = New-Game 'Never'
    $C::GameStarting($game); $splash = Show-Splash
    if ($C::Engaged -or $M::LaunchPaused -or $script:stops) { throw 'Never still reacted to the splash screen' }
    # Owner report (step 25.10): Never ignores game starts completely: no launch followed, no splash screen tracked.
    if ($C::Current -or $C::Phase -ne 'Idle') { throw "Never still followed the launch ($($C::Phase))" }
    $splash.Close(); $C::GameStopped($game,$false)
    # Switched to Never while a launch is followed: the launch ends and everything is put back.
    $script:opts.Apply = 'EveryLaunch'; $game = New-Game 'Switched off'; $C::GameStarting($game)
    if (!$M::LaunchPaused) { throw 'Every launch did not pause the media' }
    $script:opts.Apply = 'Never'; $C::GameStarting((New-Game 'Next game')); Pump 40
    if ($C::Current -or $M::LaunchPaused) { throw 'Turning launch options off mid-launch kept StartPage held' }
    $script:opts.Apply = 'WhenSplashShows'
    'PASS: every launch and never modes.'

    # H: the splash window appears before StartPage's OnGameStarting (another extension's event ran first).
    Reset-Run; $game = New-Game 'Order'
    $splash = Show-Splash
    if (!$C::Current.SplashOnly -or !$M::LaunchPaused) { throw 'A splash shown before the game event was not handled' }
    $C::GameStarting($game)
    if ($C::Current.GameId -ne $game.Id -or $C::Current.SplashOnly -or $script:backgrounds -ne 1) { throw 'The early splash was not attached to the starting game' }
    $splash.Close(); Pump 30; $C::GameStarted($game); $C::GameStopped($game,$false)
    # A splash screen without a game (Splash Plus' preview) pauses and resumes on its own.
    Reset-Run; $splash = Show-Splash; if (!$M::LaunchPaused) { throw 'The splash preview did not pause the media' }
    $splash.Close(); Pump 40; if ($C::Phase -ne 'Idle' -or $M::LaunchPaused) { throw 'Closing the splash preview did not restore StartPage' }
    # Custom titles: another splash add-on; unrelated windows are ignored.
    Reset-Run; $script:opts.SplashWindowTitles = "SplashAddonPlusSplashScreen`nOther Splash"; $other = Show-Splash 'Other Splash'
    if ($C::SplashesSeen -ne 1) { throw 'A custom splash window title was not recognised' }
    $other.Close(); $plain = Show-Splash 'Some dialog'; if ($C::SplashesSeen -ne 1) { throw 'An unrelated window was taken for a splash screen' }
    $plain.Close(); Pump 30; $script:opts.SplashWindowTitles = 'SplashAddonPlusSplashScreen'
    'PASS: splash before the game event, splash previews, custom titles and unrelated windows.'

    # I: the launch effect for games started from StartPage, then the game starts; the effect ends with the launch.
    Reset-Run
    $host1 = [Windows.Window]::new(); $host1.Width = 400; $host1.Height = 300; $host1.Left = -3000; $host1.ShowActivated = $false
    $decorator = [Windows.Documents.AdornerDecorator]::new(); $area = [Windows.Controls.Grid]::new(); $area.Background = [Windows.Media.Brushes]::SteelBlue; $decorator.Child = $area; $host1.Content = $decorator
    $host1.Show(); Pump 60
    $C::StartPageView = [Func[Windows.FrameworkElement]]{ $area }
    foreach ($kind in @('Fade','Blur','Zoom','Artwork')) {
        Reset-Run; $script:opts.Effect = $kind; $script:opts.EffectCoverage = 'StartPageArea'; $script:opts.EffectMs = 250; $script:opts.EffectExitMs = 0; $script:opts.ShowLaunchCover = $true
        $game = New-Game "Effect $kind"
        $watch = [Diagnostics.Stopwatch]::StartNew()
        $C::StartFromStartPage($game,'Shelf')
        if ($C::Effect -eq $null -or $C::Effect.Kind -ne $kind -or !$C::Effect.IsShown) { throw "The $kind launch effect was not shown" }
        if ($script:started.Count) { throw 'The game started before the effect finished' }
        Wait-Until { $script:started.Count -eq 1 } 3000 "The game never started after the $kind effect"
        if ($watch.ElapsedMilliseconds -lt 230) { throw "The game started $($watch.ElapsedMilliseconds) ms after a 250 ms effect" }
        if ($kind -ne 'Fade' -and $kind -ne 'Artwork' -and $C::Effect.Snapshot.Source -eq $null) { throw "The $kind effect did not capture the dashboard" }
        if ($C::Effect.Caption.Text -ne "Starting Effect $kind$([char]0x2026)") { throw "Launch text was '$($C::Effect.Caption.Text)'" }
        $C::GameStarting($game)
        if (!$C::Current.FromStartPage -or $C::Current.Source -ne 'Shelf' -or $C::Current.PageId -ne $script:pageId) { throw 'The launch did not remember it came from StartPage' }
        $C::GameStarted($game); Pump 40
        if ($C::Effect -ne $null) { throw "The $kind effect did not end with the launch" }
        $C::GameStopped($game,$false)
    }
    # Not waiting: the game starts at once; "until the game closes" keeps it up while the game runs.
    Reset-Run; $script:opts.Effect = 'Fade'; $script:opts.WaitForEffect = $false; $script:opts.EffectEnd = 'WhenGameCloses'; $game = New-Game 'Covered'
    $C::StartFromStartPage($game,'Featured game'); Pump 60
    if ($script:started.Count -ne 1) { throw 'Start without waiting did not start the game at once' }
    $C::GameStarting($game); $C::GameStarted($game); Pump 30
    if ($C::Effect -eq $null) { throw 'The effect did not stay while the game runs' }
    $C::GameStopped($game,$false); Pump 30
    if ($C::Effect -ne $null) { throw 'The effect stayed after the game closed' }
    if (!$script:after[0].FromStartPage -or $script:after[0].Source -ne 'Featured game') { throw 'The after-game step did not get the StartPage launch' }
    # Only with Splash Plus: no effect without it; Never: no effect either.
    Reset-Run; $script:opts.WaitForEffect = $true; $script:opts.EffectEnd = 'WhenLaunchEnds'; $script:opts.EffectOnlyWithSplash = $true; $C::SplashPlusInstalled = [Func[bool]]{ $false }
    $game = New-Game 'No splash plus'; $C::StartFromStartPage($game,'Shelf'); Pump 60
    if ($C::Effect -ne $null -or $script:started.Count -ne 1) { throw 'The effect played without Splash Plus' }
    $C::GameStarting($game); $C::GameStarted($game); $C::GameStopped($game,$false)
    Reset-Run; $script:opts.EffectOnlyWithSplash = $false; $script:opts.Apply = 'Never'; $game = New-Game 'Never effect'; $C::StartFromStartPage($game,'Shelf'); Pump 60
    if ($C::Effect -ne $null -or $script:started.Count -ne 1) { throw 'The effect played with Never' }
    $script:opts.Apply = 'WhenSplashShows'
    # A click on the effect (after a second) closes it.
    Reset-Run; $game = New-Game 'Click'; $script:opts.WaitForEffect = $false; $C::StartFromStartPage($game,'Shelf'); Pump 60
    $overlay = $C::Effect; Start-Sleep -Milliseconds 1050
    $click = [Windows.Input.MouseButtonEventArgs]::new([Windows.Input.Mouse]::PrimaryDevice,0,'Left'); $click.RoutedEvent = [Windows.UIElement]::MouseLeftButtonUpEvent
    $overlay.RaiseEvent($click); Pump 40
    if ($C::Effect -ne $null) { throw 'Clicking the launch effect did not close it' }
    'PASS: launch effects (fade, blur, zoom, artwork) play before the game starts and end with the launch; start at once, until the game closes, only with Splash Plus, never, click to close.'

    # The editor: every option has a control and the options hide with Never.
    $editor = [LandingPage.Views.Settings.GameLaunchSettingsView]::new(); $editor.DataContext = $script:opts; $editor.Width = 520
    $host1.Content = $editor; Pump 120
    foreach ($name in 'ApplySelector','MediaActionSelector','MediaResumeSelector','LowerVolumeSlider','MediaFadeSlider','StopMotionToggle','RunningBackgroundToggle','EffectSelector','EffectCoverageSelector','EffectLengthSlider',
        'WaitForEffectToggle','OnlyWithSplashToggle','LaunchTextToggle','LaunchTextBox','LaunchCoverToggle','EffectEndSelector','ReturnToStartPageToggle','ReturnToPageToggle','ReplayRevealToggle','SplashTitlesBox','HistoryText','SplashPlusStatus') {
        if ($editor.FindName($name) -eq $null) { throw "The game launch editor has no $name" }
    }
    if ($editor.FindName('HistoryText').Text -notmatch 'closed by a click') { throw "The editor does not list the last launches: $($editor.FindName('HistoryText').Text)" }
    $script:opts.Apply = 'Never'; Pump 60; if ($editor.FindName('LaunchOptions').Visibility -eq 'Visible') { throw 'Launch options stay visible with Never' }
    # Owner request (step 25.10): the Splash Plus tab links to its GitHub page like the other extensions' tabs.
    $splashLink = $editor.FindName('SplashPlusLink'); if (!$splashLink -or $splashLink.NavigateUri.AbsoluteUri -ne 'https://github.com/Ad1Bb/Splash-Plus') { throw 'The Splash Plus tab has no GitHub link' }
    $script:opts.Apply = 'WhenSplashShows'; Pump 60; if ($editor.FindName('LaunchOptions').Visibility -ne 'Visible') { throw 'Launch options did not come back' }
    $editor.FindName('EffectSelector').SelectedValue = [LandingPage.Settings.LaunchEffect]::Blur; if ($script:opts.Effect -ne 'Blur') { throw 'The effect picker does not edit the setting' }
    'PASS: the game launch editor has every option and follows Use these options.'
} finally {
    $C::Reset()
    if ($host1) { $host1.Close() }
}
