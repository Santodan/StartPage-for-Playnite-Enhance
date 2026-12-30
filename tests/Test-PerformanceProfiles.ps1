# Run -STA. Step 26.1: performance presets and situations (minimized, not in front, game, battery, energy saver, idle): old settings
# load with Quality, limits never start or change anything, several reasons hold until all are gone, manual pauses stay.
# Requires ffmpeg only for generating tiny synthetic local test fixtures.
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$fixture = Get-Content (Join-Path $PSScriptRoot 'Test-DashboardPages.ps1') -Raw -Encoding UTF8
$marker = '    $window.Show()'
$prefix = $fixture.Substring(0,$fixture.IndexOf($marker)+$marker.Length).Replace('$PSScriptRoot',"'" + $PSScriptRoot + "'")
$cleanup = $fixture.Substring($fixture.LastIndexOf('} finally {'))
$body = @'
    $P = [LandingPage.Utils.PerformancePolicy]; $S = [LandingPage.Settings.PerformanceSettings]; $any = [Reflection.BindingFlags]'Static,NonPublic,Public'
    function Call($name) { [void]$P.GetMethod($name,$any).Invoke($null,$args) }
    function Hook($name,$value) { $P.GetField($name,$any).SetValue($null,$value) }
    function Pump($condition,$what,$seconds=10) {
        $deadline = [datetime]::UtcNow.AddSeconds($seconds)
        while(!(& $condition)) { if([datetime]::UtcNow -gt $deadline) { throw "Timed out: $what" }; $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::Background); Start-Sleep -Milliseconds 15 }
    }
    function Tick($milliseconds) { $until = [datetime]::UtcNow.AddMilliseconds($milliseconds); while([datetime]::UtcNow -lt $until) { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::Background); Start-Sleep -Milliseconds 10 } }
    $now = @{ Minimized = $false; Unfocused = $false; Battery = $false; Saver = $false; Idle = [timespan]::Zero }
    Hook 'IsMinimized' ([Func[bool]]{ $now.Minimized }); Hook 'IsUnfocused' ([Func[bool]]{ $now.Unfocused }); Hook 'IsOnBattery' ([Func[bool]]{ $now.Battery })
    Hook 'IsEnergySaverOn' ([Func[bool]]{ $now.Saver }); Hook 'IdleTime' ([Func[timespan]]{ $now.Idle })
    $M = [LandingPage.Controls.BackgroundMediaArtwork]

    # ---- Saved settings: older files get Quality, everything survives saving, Custom starts from the preset before it.
    $old = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"BlurAmount":3}',[LandingPage.LandingPageSettings])
    if((Get-Setting $old 'Performance').Preset -ne 'Quality') { throw 'Settings from before step 26.1 must load with Quality' }
    $mine = $S::new(); if($null -ne $mine.Custom) { throw 'Unused Custom values are stored' }
    $mine.Preset = 'UltraLight'; $mine.Preset = 'Custom'
    if($mine.Custom.Video -ne 'Still' -or $mine.Custom.GameRunning -ne 'Pause') { throw 'Custom does not start with the values of the preset before it' }
    if($mine.Custom.KeepPages -or !$S::new().Limits.KeepPages) { throw 'Only Ultra Light builds pages again on every visit' }
    $mine.Custom.KeepPages = $true; if(!$mine.Custom.Copy().KeepPages) { throw 'Keeping pages is not copied' }; $mine.Custom.KeepPages = $false
    $memory = foreach($name in 'UltraLight','Balanced','Quality') { [LandingPage.Settings.PerformanceLimits]::For($name).CoverMemory }; if("$memory" -ne '32 64 128' -or $mine.Custom.CoverMemory -ne 32) { throw "Wrong memory for covers: $memory" }
    $mine.Custom.CoverMemory = 9999; if($mine.Custom.CoverMemory -ne 512) { throw 'The memory for covers has no upper end' }; $mine.Custom.CoverMemory = 208; if($mine.Custom.Copy().CoverMemory -ne 208) { throw 'The memory for covers is not copied' }
    if([Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Preset":3,"Custom":{"KeepPages":false}}',$S).Limits.CoverMemory -ne 128) { throw 'Own values from before this option do not get 128 MB' }
    $mine.Custom.Gif = 'Limited'; $mine.Custom.GifFrameRate = 7; $mine.Custom.Idle = 'Reduce'; $mine.Custom.IdleMinutes = 42; $mine.Preset = 'Balanced'
    $holder = [LandingPage.LandingPageSettings]::new(); Set-Setting $holder 'Performance' $mine
    $back = Get-Setting ([Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($holder),[LandingPage.LandingPageSettings])) 'Performance'
    if($back.Preset -ne 'Balanced' -or $back.Limits.Video -ne 'WhileInFront' -or $back.Custom.Gif -ne 'Limited' -or $back.Custom.GifFrameRate -ne 7 -or $back.Custom.KeepPages -or $back.Custom.CoverMemory -ne 208 -or $back.Custom.IdleMinutes -ne 42) { throw 'Performance settings do not survive saving' }
    $back.Preset = 'Custom'; if($back.Limits.GifFrameRate -ne 7 -or $back.Limits.Idle -ne 'Reduce') { throw 'Custom values are lost while another preset is used' }
    $again = [Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($back),$S); if(!$again.IsCustom -or $again.Limits.GifFrameRate -ne 7) { throw 'A saved Custom preset does not load' }
    $again.Preset = 'Quality'; $again.Customize(); if(!$again.IsCustom -or $again.Limits.Gif -ne 'Play') { throw 'Changing the values of a preset does not copy them' }
    'PASS: older settings load with Quality; presets and own values survive saving.'

    # ---- Several situations: the strictest counts, nothing returns before all are gone, and events come only for real changes.
    $options = $S::new(); Call 'Use' $options; Call 'Hook' $window; $count = @{ N = 0 }; $listen = [EventHandler]{ $count.N++ }; $P::add_Changed($listen)
    $M::SetGameRunning($true); $now.Minimized = $now.Unfocused = $now.Battery = $now.Saver = $true; $now.Idle = [timespan]::FromHours(3); $P::Refresh()
    if($P::Paused -or $P::Video -ne 'Play' -or $P::Gif -ne 'Play' -or $P::GifFrameLimit -ne 0 -or !$P::LoopsAllowed -or $P::Transitions -ne 'Full' -or $count.N -ne 0) { throw 'Quality must change nothing in any situation' }
    $M::SetGameRunning($false); $now.Minimized = $now.Unfocused = $now.Battery = $now.Saver = $false; $now.Idle = [timespan]::Zero
    $options.Preset = 'Custom'; $options.Custom.Minimized = 'Pause'; $options.Custom.Battery = 'Reduce'; $options.Custom.Idle = 'Pause'; $options.Custom.IdleMinutes = 10
    if($count.N -ne 0) { throw 'Options that apply to nothing right now raise a change' }
    $now.Battery = $true; $P::Refresh(); if($P::Paused -or $P::Gif -ne 'Limited' -or $P::GifFrameLimit -ne 12 -or $P::LoopsAllowed -or !$P::ShortAnimationsAllowed -or $P::Transitions -ne 'Simple') { throw 'Reduce does not reduce' }
    $now.Minimized = $true; $P::Refresh(); if(!$P::Paused -or $P::ShortAnimationsAllowed -or $P::Describe() -notlike 'Paused because Playnite is minimized and the PC runs on battery*') { throw "The strictest situation does not count: $($P::Describe())" }
    $now.Idle = [timespan]::FromMinutes(11); $P::Refresh(); $now.Minimized = $false; $P::Refresh(); if(!$P::Paused) { throw 'StartPage returned although the PC is still idle' }
    $now.Idle = [timespan]::Zero; $P::Refresh(); if($P::Paused -or $P::LoopsAllowed) { throw 'Battery no longer reduces after the pause' }
    $now.Battery = $false; $P::Refresh(); if(!$P::LoopsAllowed -or $P::Gif -ne 'Play') { throw 'Nothing applies, but StartPage is still held back' }
    if($count.N -ne 4) { throw "Expected four changes, not $($count.N)" }
    $P::remove_Changed($listen)
    'PASS: the strictest situation counts and everything returns only when none is left.'

    # ---- Page transitions.
    $chosen = [LandingPage.Settings.PageTransitionSettings]::new(); $chosen.Transition = 'Custom'; $chosen.DurationMs = 900; $chosen.Media.Enabled = $true
    $options.Preset = 'Quality'; if(![object]::ReferenceEquals($P::Limit($chosen),$chosen)) { throw 'Quality changes the page transition' }
    $options.Preset = 'Balanced'; $simple = $P::Limit($chosen); if($simple.Transition -ne 'Fade' -or $simple.DurationMs -ne 300 -or $simple.Media.Enabled) { throw 'Balanced does not simplify the page transition' }
    $chosen.Transition = 'Wipe'; $chosen.DurationMs = 200; $simple = $P::Limit($chosen); if($simple.Transition -ne 'Wipe' -or $simple.DurationMs -ne 200) { throw 'A short built-in transition should stay' }
    $options.Preset = 'UltraLight'; if($null -ne $P::Limit($chosen)) { throw 'Ultra Light plays page transitions' }
    if($chosen.DurationMs -ne 200 -or !$chosen.Media.Enabled) { throw 'The saved transition was changed' }
    'PASS: page transitions are simplified or left out without changing the saved ones.'

    # ---- GIFs and videos.
    $options.Preset = 'Quality'
    $ffmpeg = (Get-Command ffmpeg -ErrorAction Stop).Source; $gifPath = Join-Path $tempRoot 'perf.gif'; $videoPath = Join-Path $tempRoot 'perf.mp4'
    & $ffmpeg -hide_banner -loglevel error -f lavfi -i 'testsrc2=size=64x32:rate=20' -t 0.5 -loop 0 -y $gifPath
    & $ffmpeg -hide_banner -loglevel error -f lavfi -i 'testsrc2=size=64x32:rate=10' -t 5 -an -c:v libx264 -pix_fmt yuv420p -movflags +faststart -y $videoPath
    function New-Media($path) {
        $look = [LandingPage.Settings.BackgroundAppearanceSettings]::new(); $look.PauseMediaWhenInactive = $false; $look.WhileGameRuns = 'KeepPlaying'
        $art = $M::new(); $art.Width = 128; $art.Height = 64; $art.Appearance = $look; $art.MediaUri = [uri]$path; [void]$view.Content.Children.Add($art); $art
    }
    $playingField = $M.GetField('playing',$flags); $rateField = $M.GetField('frameRate',$flags); $frameField = $M.GetField('gifFrame',$flags)
    function Playing($art) { $playingField.GetValue($art) }
    $gif = New-Media $gifPath; $video = New-Media $videoPath; $paused = New-Media $videoPath; $off = New-Media $gifPath; $off.Appearance.PlayMedia = $false
    $intro = New-Media $gifPath; $M.GetProperty('IgnoresPerformance',$flags).SetValue($intro,$true)
    $window.UpdateLayout(); Pump { (Playing $gif) -and (Playing $intro) -and $video.HasVideoPlayer -and $paused.HasVideoPlayer -and $frameField.GetValue($off) } 'media opens'
    $paused.SetUserPaused($true); $rate = $gif.Appearance.GifFrameRate; $designs = @($gif,$video,$paused,$off | ForEach-Object { [Newtonsoft.Json.JsonConvert]::SerializeObject($_.Appearance) }) -join '|'
    if(!(Playing $video) -or (Playing $paused) -or $rateField.GetValue($gif) -ne $rate) { throw 'Quality holds media back' }
    # The acceptance check of the roadmap: Ultra Light, start a game, minimize, close the game, restore, back to Quality.
    $options.Preset = 'UltraLight'; if((Playing $gif) -or (Playing $video) -or !(Playing $intro)) { throw 'Ultra Light does not stop GIFs and videos (or stops an intro)' }
    $options.Preset = 'Balanced'; if(!(Playing $gif) -or !(Playing $video) -or $rateField.GetValue($gif) -ne [Math]::Min($rate,12)) { throw 'Balanced does not play with fewer pictures' }
    $M::SetGameRunning($true); if((Playing $gif) -or (Playing $video)) { throw 'Media plays while a game runs' }
    $now.Minimized = $true; $P::Refresh(); $M::SetGameRunning($false); if((Playing $gif) -or (Playing $video)) { throw 'Closing the game started media while Playnite is minimized' }
    $now.Minimized = $false; $P::Refresh(); if(!(Playing $gif) -or !(Playing $video) -or (Playing $paused)) { throw 'Restoring Playnite does not bring the media back, or it undid a manual pause' }
    $now.Unfocused = $true; $P::Refresh(); if((Playing $video) -or !(Playing $gif)) { throw 'In the background, Balanced should stop videos and only slow GIFs' }
    $now.Unfocused = $false; $P::Refresh()
    # Ultra Light: a video opened now shows its first picture, and its play button works.
    $options.Preset = 'UltraLight'; $new = New-Media $videoPath; $window.UpdateLayout(); Pump { $new.HasVideoPlayer } 'the held video opens'; Tick 100
    if(Playing $new) { throw 'A new video starts under Ultra Light' }
    if(!$M.GetField('player',$flags).GetValue($new).ScrubbingEnabled) { throw 'A held video does not show its first picture' }
    $new.SetUserPaused($false); if(!(Playing $new)) { throw 'The play button does nothing under Ultra Light' }
    $M::SetGameRunning($true); if(Playing $new) { throw 'A video the user started keeps playing while a game runs' }; $M::SetGameRunning($false)
    $options.Preset = 'Quality'; if(!(Playing $gif) -or !(Playing $video) -or (Playing $paused) -or (Playing $off) -or $rateField.GetValue($gif) -ne $rate) { throw 'Back to Quality does not restore the design, or starts something that was off' }
    if((@($gif,$video,$paused,$off | ForEach-Object { [Newtonsoft.Json.JsonConvert]::SerializeObject($_.Appearance) }) -join '|') -ne $designs) { throw 'A preset changed the saved options of a widget' }
    foreach($art in $gif,$video,$paused,$off,$intro,$new) { [void]$view.Content.Children.Remove($art) }; Tick 50
    'PASS: GIFs and videos follow preset and situations, manual pauses stay, options that are off stay off, and Quality restores all.'

    # ---- Animations: background motion stands still where it is and goes on; panels stop breathing; Off removes hover movement.
    $settings = $settingsModel.Settings; Set-Setting $settings 'DashboardRespectWindowsAnimations' $false
    $look = Get-Setting $settings 'BackgroundAppearance'; $look.Motion = 'SlowZoom'; $look.MotionStrength = .2; $look.MotionSeconds = 5
    $bg = [LandingPage.Views.BackgroundView]::new(); $bg.DataContext = $vm.BackgroundViewModel; $bg.Width = 200; $bg.Height = 120; [void]$view.Content.Children.Add($bg); $window.UpdateLayout(); Tick 50
    $bg.UpdateMotion(); if(!$bg.IsMotionRunning) { throw 'Background motion does not run with Quality' }
    $options.Preset = 'Custom'; $options.Custom = [LandingPage.Settings.PerformanceLimits]::new(); $options.Custom.Unfocused = 'Reduce'; Tick 300
    $now.Unfocused = $true; $P::Refresh(); Tick 100; $held = $bg.MotionScale; Tick 200; if(!$bg.IsMotionHeld -or $bg.MotionScale -ne $held -or $held -lt 1) { throw 'Background motion does not stand still' }
    $now.Unfocused = $false; $P::Refresh(); if($bg.IsMotionHeld -or !$bg.IsMotionRunning) { throw 'Background motion does not go on' }; if([Math]::Abs($bg.MotionScale - $held) -gt .05) { throw 'Background motion jumps when it goes on' }
    $options.Custom.Animations = 'NoLoops'; $bg.UpdateMotion(); if($bg.IsMotionRunning -or $bg.MotionScale -ne 1) { throw 'Background motion starts although endless animations are off' }
    $options.Custom.Animations = 'All'; if(!$bg.IsMotionRunning) { throw 'Background motion does not start when it is allowed again' }
    [void]$view.Content.Children.Remove($bg); $look.Motion = 'None'

    $frame = [LandingPage.Controls.PanelAppearanceFrame]; $frame.GetField('SystemAnimationsEnabled',$any).SetValue($null,[Func[bool]]{ $true })
    $panel = [LandingPage.Models.Layout.PanelAppearance]::new(); $panel.Enabled = $true; $panel.IdleAnimation = 'Breathe'; $panel.IdleDuration = 2
    $border = [Windows.Controls.Border]::new(); $border.Width = 80; $border.Height = 40; [void]$view.Content.Children.Add($border); $frame::SetAppearance($border,$panel); $window.UpdateLayout(); Tick 100
    if(!$border.HasAnimatedProperties) { throw 'The panel does not breathe with everything allowed' }
    $options.Custom.Animations = 'NoLoops'; Tick 50; if($border.HasAnimatedProperties) { throw 'The panel keeps breathing' }
    $options.Custom.Animations = 'All'; Tick 50; if(!$border.HasAnimatedProperties) { throw 'The panel does not breathe again' }
    [void]$view.Content.Children.Remove($border)
    'PASS: endless animations stop and go on; background motion continues where it stood.'

    # ---- Blur, frost and shadows: hidden always or only while a game runs, and back afterwards.
    $kinds = foreach($name in 'UltraLight','Balanced','Quality') { [LandingPage.Settings.PerformanceLimits]::For($name).Effects }; if("$kinds" -ne 'Hide HideWhileGameRuns Show') { throw "Wrong presets for blur and shadows: $kinds" }
    if([Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Preset":3,"Custom":{"KeepPages":false}}',$S).Limits.Effects -ne 'Show') { throw 'Own values from before this option hide the shadows' }
    Call 'Use' $options; $options.Preset = 'Custom'; $options.Custom.Effects = 'Show'; $options.Custom.GameRunning = 'Nothing'
    $glass = [LandingPage.Models.Layout.PanelAppearance]::new(); $glass.Enabled = $true; $glass.ApplyPreset('Glass'); $glass.Shadow = $true
    $cell = [Windows.Controls.Grid]::new(); $border = [Windows.Controls.Border]::new(); $border.Width = 80; $border.Height = 40; [void]$cell.Children.Add($border); [void]$view.Content.Children.Add($cell); $frame::SetAppearance($border,$glass)
    $blurred = [LandingPage.Views.BackgroundView]::new(); $blurred.DataContext = $background; [void]$view.Content.Children.Add($blurred); $blurBefore = Get-Setting $settingsModel.Settings 'BlurAmount'; Set-Setting $settingsModel.Settings 'BlurAmount' ([double]12); $window.UpdateLayout(); Tick 100
    $plateShadow = { @($cell.Children | ? { $_ -ne $border } | % { $_.Child.Effect } | ? { $_ }).Count }; $look = { "$(& $plateShadow) $([bool]$blurred.FindName('BackgroundItems').Effect)" }
    if((& $look) -ne '1 True') { throw "Shadow and blur are missing with everything allowed: $(& $look)" }
    $options.Custom.Effects = 'HideWhileGameRuns'; Tick 50; if((& $look) -ne '1 True') { throw 'Shadow and blur are hidden without a game' }
    $M::SetGameRunning($true); Tick 50; if((& $look) -ne '0 False' -or !$border.BorderBrush) { throw "Shadow and blur stay while a game runs: $(& $look)" }
    $M::SetGameRunning($false); Tick 50; if((& $look) -ne '1 True') { throw 'Shadow and blur do not return after the game' }
    $options.Custom.Effects = 'Hide'; Tick 50; if((& $look) -ne '0 False' -or !$glass.Shadow) { throw 'Hide leaves shadow or blur, or changes the panel settings' }
    $options.Custom.Effects = 'Show'; Tick 50; if((& $look) -ne '1 True') { throw 'Shadow and blur do not return' }
    Set-Setting $settingsModel.Settings 'BlurAmount' $blurBefore; [void]$view.Content.Children.Remove($cell); [void]$view.Content.Children.Remove($blurred)
    'PASS: blur, frost and shadows are hidden and return without changing the settings.'

    # ---- Repeating updates: every fourth check, none during a pause, and at once afterwards.
    $kinds = foreach($name in 'UltraLight','Balanced','Quality') { [LandingPage.Settings.PerformanceLimits]::For($name).Updates }; if("$kinds" -ne 'LessOften AsSet AsSet') { throw "Wrong presets for repeating updates: $kinds" }
    $options.Preset = 'Custom'; $options.Custom.Updates = 'AsSet'; if($options.Custom.Copy().Updates -ne 'AsSet') { throw 'Repeating updates are not copied' }
    $gateType = $P.Assembly.GetType('LandingPage.Utils.RefreshGate'); $gate = [Activator]::CreateInstance($gateType,$true); $due = { param($always=$false) $gateType.GetMethod('Due',$flags).Invoke($gate,@([bool]$always)) }
    $ran = { param($checks) @(1..$checks | ? { & $due }).Count }
    if((& $ran 8) -ne 8) { throw 'Updates are held back with everything allowed' }
    $options.Custom.Updates = 'LessOften'; if($options.Custom.Copy().Updates -ne 'LessOften' -or (& $ran 8) -ne 2) { throw 'Less often is not every fourth check' }
    $options.Custom.Updates = 'AsSet'; $options.Custom.GameRunning = 'Reduce'; $M::SetGameRunning($true); if((& $ran 8) -ne 2) { throw 'Reduce does not slow repeating updates' }
    $options.Custom.GameRunning = 'Pause'; if((& $ran 8) -ne 0 -or !(& $due $true)) { throw 'A pause does not stop repeating updates, or it stops colors' }
    [void](& $ran 1); $options.Custom.Updates = 'LessOften'; $M::SetGameRunning($false); if((& $ran 1) -ne 1) { throw 'An update missed during a pause does not run at once' }
    $options.Custom.Updates = 'AsSet'; $options.Custom.GameRunning = 'Nothing'
    'PASS: repeating updates run less often, stop during a pause and catch up.'

    # ---- The memory for covers follows the preset at once, without telling the widgets.
    $covers = [LandingPage.Utils.ImageCache]::Covers; Call 'Use' $options; $told = @{ N = 0 }; $hear = [EventHandler]{ $told.N++ }
    $options.Preset = 'Custom'; $options.Custom.CoverMemory = 256; $P::add_Changed($hear); $options.Custom.CoverMemory = 96; $P::remove_Changed($hear)
    if($covers.Limit -ne 96MB -or $told.N -ne 0) { throw "The memory for covers is not used: $($covers.Limit), events $($told.N)" }
    $options.Preset = 'UltraLight'; if($covers.Limit -ne 32MB) { throw 'The preset does not limit the memory for covers' }
    $options.Preset = 'Quality'; if($covers.Limit -ne 128MB) { throw 'Quality does not give covers their memory back' }
    'PASS: the memory for covers follows the performance preset.'

    # ---- Costs nothing when unused: battery, energy saver and idle are only checked while one of them is used.
    $timerOn = { $P.GetProperty('IsChecking',$any).GetValue($null) }
    Call 'Hook' $window; $options.Preset = 'Quality'; if(& $timerOn) { throw 'Quality keeps checking the battery' }
    $options.Preset = 'Balanced'; if(!(& $timerOn)) { throw 'Balanced does not check battery and idle time' }
    $now.Battery = $true; Pump { $P::Gif -eq 'Limited' -and !$P::LoopsAllowed } 'the battery check' 6; $now.Battery = $false
    Call 'Unhook'; if((& $timerOn) -or $P::Paused -or $P::Gif -ne 'Play') { throw 'Closing Playnite leaves limits or a timer behind' }

    # ---- The settings page: presets show their values, only Custom can be changed.
    foreach($type in @([Windows.Controls.ComboBox],[Windows.Controls.Button],[Windows.Controls.Slider],[Windows.Controls.TextBox],[Windows.Controls.CheckBox])) { if(!$app.Resources.Contains($type)) { $app.Resources.Add($type,[Windows.Style]::new($type)) } }
    $options = $S::new(); $editor = [LandingPage.Views.Settings.PerformanceSettingsView]::new(); $editor.DataContext = $options; $editor.Width = 560; [void]$view.Content.Children.Add($editor); $window.UpdateLayout(); Tick 100
    if($editor.FindName('AlwaysOptions').IsEnabled -or $editor.FindName('CustomizeButton').Visibility -ne 'Visible') { throw 'A preset can be edited without choosing Custom' }
    $editor.FindName('PresetSelector').SelectedValue = [LandingPage.Settings.PerformancePreset]::UltraLight; Tick 50
    if($options.Preset -ne 'UltraLight' -or $editor.FindName('VideoSelector').SelectedValue -ne 'Still' -or $editor.FindName('PresetText').Text -notlike '*slow PCs*') { throw 'The page does not show the chosen preset' }
    $editor.FindName('CustomizeButton').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent)); Tick 50
    if(!$options.IsCustom -or !$editor.FindName('AlwaysOptions').IsEnabled) { throw 'The button does not switch to Custom' }
    $editor.FindName('VideoSelector').SelectedValue = [LandingPage.Settings.PerformanceVideo]::Play; $editor.FindName('GameSelector').SelectedValue = [LandingPage.Settings.PerformanceAction]::Reduce
    $editor.FindName('EffectsSelector').SelectedValue = [LandingPage.Settings.PerformanceEffects]::HideWhileGameRuns; if($options.Custom.Effects -ne 'HideWhileGameRuns') { throw 'The page does not change blur and shadows' }
    $editor.FindName('UpdatesSelector').SelectedValue = [LandingPage.Settings.PerformanceUpdates]::LessOften; if($options.Custom.Updates -ne 'LessOften') { throw 'The page does not change repeating updates' }
    $editor.FindName('KeepPagesToggle').IsChecked = $true; if(!$options.Custom.KeepPages) { throw 'The page does not change whether pages are kept' }
    $editor.FindName('CoverMemorySlider').Value = 160; if($options.Custom.CoverMemory -ne 160) { throw 'The page does not change the memory for covers' }
    if($options.Custom.Video -ne 'Play' -or $options.Custom.GameRunning -ne 'Reduce') { throw 'The page does not change the own values' }
    [void]$view.Content.Children.Remove($editor)
    'PASS: checks run only when used; the Performance page shows presets and changes only Custom.'
'@
Invoke-Expression ($prefix + "`n" + $body + "`n" + $cleanup)
