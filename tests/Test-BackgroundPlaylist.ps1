# Run -STA. Step 25.7 backgrounds and media: new background settings (playlist, schedule, motion, while a game runs,
# boomerang), the playlist and schedule in the background view model, pan/zoom and parallax, the tabbed background editor,
# the media file list, intro/transition "random file from a list" and the window backdrop helper.
# Reuses the in-memory API/window fixture of Test-DashboardPages.
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$fixture = Get-Content (Join-Path $PSScriptRoot 'Test-DashboardPages.ps1') -Raw
$marker = '    $window.Show()'
$prefix = $fixture.Substring(0,$fixture.IndexOf($marker)+$marker.Length)
$playlistTestRoot = Split-Path $PSScriptRoot -Parent
$prefix = $prefix.Replace('$root = Split-Path $PSScriptRoot -Parent','$root = $playlistTestRoot')
$cleanup = $fixture.Substring($fixture.LastIndexOf('} finally {'))
$body = @'
    foreach($type in @([Windows.Controls.TextBox],[Windows.Controls.Expander],[Windows.Controls.CheckBox],[Windows.Controls.ComboBox],[Windows.Controls.Button],[Windows.Controls.ListBox])) {
        if(!$app.Resources.Contains($type)) { $app.Resources.Add($type,[Windows.Style]::new($type)) }
    }
    function Flush-Layout { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle); $window.UpdateLayout() }
    function Pump-For($milliseconds) { $until = [datetime]::UtcNow.AddMilliseconds($milliseconds); do { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::Background); Start-Sleep -Milliseconds 10 } while([datetime]::UtcNow -lt $until) }
    function Get-Descendants($node) { $count = [Windows.Media.VisualTreeHelper]::GetChildrenCount($node); for($i = 0; $i -lt $count; $i++) { $child = [Windows.Media.VisualTreeHelper]::GetChild($node,$i); $child; Get-Descendants $child } }
    function Assert-Fits($border,$label) {
        foreach($element in @(Get-Descendants $border.Child | Where-Object { $_ -is [Windows.FrameworkElement] -and $_.IsVisible -and $_.ActualWidth -gt 0 })) {
            $bounds = $element.TransformToAncestor($border).TransformBounds([Windows.Rect]::new(0,0,$element.ActualWidth,$element.ActualHeight))
            if($bounds.Right -gt $border.ActualWidth + 1) { throw ("$label overflows at width $($border.Width): $($element.GetType().Name) '$($element.Name)' ends at $([Math]::Round($bounds.Right))") }
        }
    }
    function New-Png($path,$color) {
        $pixels = [byte[]]::new(16*16*4); for($i = 0; $i -lt $pixels.Length; $i += 4) { $pixels[$i] = $color; $pixels[$i+1] = 64; $pixels[$i+2] = 255 - $color; $pixels[$i+3] = 255 }
        $bitmap = [Windows.Media.Imaging.BitmapSource]::Create(16,16,96,96,[Windows.Media.PixelFormats]::Bgra32,$null,$pixels,64)
        $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new(); $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
        $stream = [IO.File]::Create($path); try { $encoder.Save($stream) } finally { $stream.Dispose() }
        $path
    }
    $appearanceType = [LandingPage.Settings.BackgroundAppearanceSettings]

    # ---- Settings: defaults, limits, notifications, deep copies, round-trip and older settings ----
    $defaults = $appearanceType::new()
    if($defaults.Boomerang -or $defaults.UsePlaylist -or $defaults.Playlist.Count -or $defaults.UseSchedule -or $defaults.Schedule.Count -or $defaults.WhileGameRuns -ne 'KeepPlaying' -or $defaults.Motion -ne 'None' -or $defaults.Parallax -or $defaults.PlaylistSeconds -ne 30 -or !$defaults.PlaylistWaitsForMedia) { throw 'New background options must start off or neutral' }
    $old = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Zoom":2,"LoopMedia":false}',$appearanceType)
    if($old.Zoom -ne 2 -or $old.UsePlaylist -or $old.Playlist.Count -ne 0 -or $old.Schedule.Count -ne 0 -or $old.Motion -ne 'None' -or $old.WhileGameRuns -ne 'KeepPlaying') { throw 'Older background settings do not load with the new defaults' }
    $limits = $appearanceType::new(); $limits.PlaylistSeconds = 1; $limits.MotionStrength = 9; $limits.GameVolume = -1; $limits.ParallaxStrength = 5; $limits.MotionSeconds = 1; $limits.Motion = [Enum]::ToObject([LandingPage.Settings.BackgroundMotion],99)
    if($limits.PlaylistSeconds -ne 3 -or $limits.MotionStrength -ne .5 -or $limits.GameVolume -ne 0 -or $limits.ParallaxStrength -ne .1 -or $limits.MotionSeconds -ne 5 -or $limits.Motion -ne 'None') { throw 'Background option limits are not applied' }
    $changes = [Collections.Generic.List[string]]::new(); $limits.add_PropertyChanged({ param($s,$e) $changes.Add($e.PropertyName) })
    $limits.Playlist.Add('C:\a.png'); $rule = [LandingPage.Settings.BackgroundScheduleRule]::new(); $limits.Schedule.Add($rule); $rule.From = '07:00'
    if(@($changes | Where-Object { $_ -eq 'Playlist' }).Count -ne 1 -or @($changes | Where-Object { $_ -eq 'Schedule' }).Count -ne 2) { throw "Playlist and schedule edits do not notify ($($changes -join ','))" }
    $original = $appearanceType::new(); $original.UsePlaylist = $true; $original.Playlist.Add('C:\one.png'); $original.Boomerang = $true; $original.Motion = 'PanAndZoom'; $original.Parallax = $true; $original.WhileGameRuns = 'LowerVolume'; $original.GameVolume = .3
    $original.UseSchedule = $true; $originalRule = [LandingPage.Settings.BackgroundScheduleRule]::new(); $originalRule.Path = 'C:\night'; $original.Schedule.Add($originalRule)
    $copy = $original.Copy(); $copy.Playlist.Add('C:\two.png'); $copy.Schedule[0].Path = 'C:\changed'
    if($original.Playlist.Count -ne 1 -or $original.Schedule[0].Path -ne 'C:\night' -or !$copy.Boomerang -or $copy.Motion -ne 'PanAndZoom' -or !$copy.Parallax -or $copy.WhileGameRuns -ne 'LowerVolume' -or $copy.GameVolume -ne .3 -or !$copy.UseSchedule) { throw 'Copy shares the playlist/schedule or misses new options' }
    $clone = [LandingPage.Models.DashboardProfiles]::Clone($original)
    if($clone.Playlist.Count -ne 1 -or $clone.Playlist[0] -ne 'C:\one.png' -or $clone.Schedule.Count -ne 1 -or $clone.Schedule[0].Path -ne 'C:\night' -or !$clone.Boomerang -or $clone.Motion -ne 'PanAndZoom') { throw 'Background options do not survive JSON round-trip (profiles, pages)' }
    $cloneChanged = $false; $clone.add_PropertyChanged({ param($s,$e) if($e.PropertyName -eq 'Schedule') { $script:cloneChanged = $true } }); $clone.Schedule[0].From = '01:00'
    if(!$script:cloneChanged) { throw 'Loaded schedule rules are not observed' }
    $page = [LandingPage.Models.DashboardPage]::new(); $page.Background.Appearance = $original
    $pageCopy = [LandingPage.Models.DashboardProfiles]::Clone($page); if($pageCopy.Background.Appearance.Playlist.Count -ne 1 -or !$pageCopy.Background.Appearance.UseSchedule) { throw 'Page backgrounds lose playlist/schedule' }
    'PASS: new background options default off, keep limits, notify, deep-copy, round-trip with pages and profiles, and older settings load.'

    # ---- Schedule rules ----
    $night = [LandingPage.Settings.BackgroundScheduleRule]::new(); $night.From = '20:00'; $night.To = '06:00'; $night.Path = 'C:\night.png'
    $day = [LandingPage.Settings.BackgroundScheduleRule]::new(); $day.From = '08:00'; $day.To = '18:00'; $day.Days = 'Weekdays'; $day.Path = 'C:\day.png'
    $monday = [datetime]'2026-12-07'
    if(!$night.Matches($monday.AddHours(23)) -or !$night.Matches($monday.AddHours(3)) -or $night.Matches($monday.AddHours(12))) { throw 'Past-midnight background rule does not match correctly' }
    if(!$day.Matches($monday.AddHours(9)) -or $day.Matches($monday.AddDays(5).AddHours(9)) -or $day.Matches($monday.AddHours(19))) { throw 'Weekday background rule does not match correctly' }
    $empty = [LandingPage.Settings.BackgroundScheduleRule]::new(); $empty.From = '00:00'; $empty.To = '00:00'; if($empty.Matches($monday)) { throw 'A rule without a file or folder must not match' }
    $bad = [LandingPage.Settings.BackgroundScheduleRule]::new(); $bad.From = 'soon'; $bad.Path = 'C:\x.png'; if($bad.Matches($monday)) { throw 'A rule with an invalid time must not match' }
    if([LandingPage.Settings.BackgroundScheduleRule]::Active([LandingPage.Settings.BackgroundScheduleRule[]]@($empty,$day,$night),$monday.AddHours(9)) -ne $day) { throw 'The first matching background rule must win' }
    $startRule = [LandingPage.Settings.StartupPageRule]::new(); $startRule.PageId = [guid]::NewGuid(); $startRule.Days = 'Weekends'
    if($startRule.Matches($monday.AddHours(9)) -or !$startRule.Matches($monday.AddDays(5).AddHours(9))) { throw 'Start page rules changed after sharing the day check' }
    'PASS: background time rules (past midnight, weekdays, first match, invalid and empty rules) and start page rules.'

    # ---- Playlist and schedule in the background view model ----
    [LandingPage.LandingPageExtension].GetField('<RunningGames>k__BackingField',$flags).SetValue($plugin,[Collections.Generic.List[Playnite.SDK.Models.Game]]::new())
    $media = Join-Path $tempRoot 'playlist'; $folder = Join-Path $media 'folder'; [void][IO.Directory]::CreateDirectory($folder)
    $one = New-Png (Join-Path $media 'one.png') 10; $two = New-Png (Join-Path $folder 'b.png') 90; $three = New-Png (Join-Path $folder 'c.png') 170
    [IO.File]::WriteAllText((Join-Path $folder 'notes.txt'),'not media')
    $gifPath = Join-Path $media 'clip.gif'; [IO.File]::WriteAllBytes($gifPath,[byte[]](0x47,0x49,0x46))
    $settings = $settingsModel.Settings; Set-Setting $settings 'BackgroundImageUri' $null; Set-Setting $settings 'BackgroundImagePath' $null
    $look = $appearanceType::new(); $look.UsePlaylist = $true; $look.Playlist.Add($one); $look.Playlist.Add($folder); $look.Playlist.Add((Join-Path $media 'missing.png')); $look.Playlist.Add($one)
    Set-Setting $settings 'BackgroundAppearance' $look
    $files = [LandingPage.ViewModels.BackgroundViewModel]::PlaylistFiles($look)
    if($files.Count -ne 3 -or $files[0] -ne $one -or $files[1] -ne $two -or $files[2] -ne $three) { throw "Playlist files are not expanded in order without duplicates or non-media ($($files -join ';'))" }
    function Current { $background.BackgroundImagePath.LocalPath }
    $seen = @(); for($i = 0; $i -lt 4; $i++) { $background.UpdateBackgroundImagePath($true); $seen += (Current) }
    if(($seen -join '|') -ne (@($one,$two,$three,$one) -join '|')) { throw "Playlist does not play in order ($($seen -join '|'))" }
    $background.UpdateBackgroundImagePath($false); if((Current) -ne $one) { throw 'A library update moved the playlist on' }
    $look.PlaylistOrder = 'Shuffle'; $shuffled = @(); for($i = 0; $i -lt 30; $i++) { $background.UpdateBackgroundImagePath($true); $shuffled += (Current) }
    for($i = 1; $i -lt $shuffled.Count; $i++) { if($shuffled[$i] -eq $shuffled[$i-1]) { throw 'Shuffled playlist repeated an item twice in a row' } }
    if(@($shuffled | Select-Object -Unique).Count -ne 3) { throw 'Shuffled playlist did not show every item' }
    $look.PlaylistOrder = 'InOrder'
    # Timing: an image changes after its seconds; a GIF waits for its end when asked to.
    $look.PlaylistSeconds = 3; Set-Field $background 'itemShownAt' ([datetime]::UtcNow); if($background.PlaylistItemDue()) { throw 'Playlist item changed before its time' }
    Set-Field $background 'itemShownAt' ([datetime]::UtcNow.AddSeconds(-5)); if(!$background.PlaylistItemDue()) { throw 'Playlist image does not change after its time' }
    $plugin.RunningGames.Add([Playnite.SDK.Models.Game]::new('Running')); if($background.PlaylistItemDue()) { throw 'Playlist changes while a game runs' }; $plugin.RunningGames.Clear()
    $look.Playlist.Clear(); $look.Playlist.Add($gifPath); $look.Playlist.Add($one); $background.UpdateBackgroundImagePath($true)
    if((Current) -ne $gifPath) { throw 'Playlist did not restart after its items changed' }
    Set-Field $background 'itemShownAt' ([datetime]::UtcNow.AddSeconds(-5)); Set-Field $background 'clipEndedSinceShown' $false
    if($background.PlaylistItemDue()) { throw 'Playlist does not wait for the GIF to end' }
    $background.OnClipEnded([uri]$one); if((Current) -ne $gifPath) { throw 'A clip end from another file moved the playlist' }
    $background.OnClipEnded($background.BackgroundImagePath); if((Current) -ne $one) { throw 'Playlist does not move on when the GIF ends' }
    $background.UpdateBackgroundImagePath($true); Set-Field $background 'itemShownAt' ([datetime]::UtcNow.AddSeconds(-5)); $look.PlaylistWaitsForMedia = $false
    if(!$background.PlaylistItemDue()) { throw 'Playlist waits for a GIF although asked not to' }
    $look.PlaylistWaitsForMedia = $true; Set-Field $background 'itemShownAt' ([datetime]::UtcNow.AddMinutes(-11)); if(!$background.PlaylistItemDue()) { throw 'Playlist waits for a GIF longer than the limit' }
    # Schedule first, then playlist, then the file.
    $look.UseSchedule = $true; $scheduled = [LandingPage.Settings.BackgroundScheduleRule]::new(); $scheduled.From = '00:00'; $scheduled.To = '00:00'; $scheduled.Path = $folder; $look.Schedule.Add($scheduled)
    $background.UpdateBackgroundImagePath($true); if((Current) -notin @($two,$three)) { throw 'An active time rule does not replace the playlist' }
    $kept = Current; $background.UpdateBackgroundImagePath($false); if((Current) -ne $kept) { throw 'A library update changed the scheduled folder pick' }
    Set-Field $background 'itemShownAt' ([datetime]::UtcNow.AddMinutes(-20)); if($background.PlaylistItemDue()) { throw 'The playlist moves on while a time rule is active' }
    [LandingPage.ViewModels.BackgroundViewModel]::Now = [Func[datetime]]{ [datetime]'2026-12-07 12:00' }
    $scheduled.From = '20:00'; $scheduled.To = '22:00'; $background.ScheduleTick()
    if((Current) -notin @($one,$gifPath)) { throw 'Background does not return to the playlist when the time rule ends' }
    [LandingPage.ViewModels.BackgroundViewModel]::Now = [Func[datetime]]{ [datetime]'2026-12-07 21:00' }; $background.ScheduleTick()
    if((Current) -notin @($two,$three)) { throw 'Schedule tick does not switch when a rule starts' }
    [LandingPage.ViewModels.BackgroundViewModel]::Now = [Func[datetime]]{ [datetime]::Now }
    $look.UseSchedule = $false; $look.UsePlaylist = $false; Set-Setting $settings 'BackgroundImagePath' $one; Set-Setting $settings 'BackgroundImageUri' ([uri]$one); $background.UpdateBackgroundImagePath($true)
    if((Current) -ne $one) { throw 'Turning the playlist and schedule off does not restore the chosen file' }
    $background.UpdateSourceTimers(); if($background.GetType().GetField('playlistTimer',$flags).GetValue($background).IsEnabled) { throw 'Playlist timer keeps running after the playlist is off' }
    'PASS: playlist order, shuffle, timing, waiting for GIF/video ends, running games, schedule priority and switching, and fallback to the chosen file.'

    # ---- Motion and parallax on the background view ----
    $bgView = [LandingPage.Views.BackgroundView]::new(); $bgView.DataContext = $background; $bgView.Width = 200; $bgView.Height = 120; $bgView.HorizontalAlignment = 'Left'; $bgView.VerticalAlignment = 'Top'
    [void]$view.Content.Children.Add($bgView); Flush-Layout
    if($bgView.IsMotionRunning -or $bgView.IsParallaxActive -or $bgView.MotionScale -ne 1) { throw 'Background moves without motion options' }
    Set-Setting $settings 'DashboardRespectWindowsAnimations' $true; $look.Motion = 'PanAndZoom'; $look.MotionStrength = .2; Flush-Layout
    if(![Windows.SystemParameters]::ClientAreaAnimation -and $bgView.IsMotionRunning) { throw 'Motion runs although Windows animations are off' }
    Set-Setting $settings 'DashboardRespectWindowsAnimations' $false; $bgView.UpdateMotion()
    if(!$bgView.IsMotionRunning -or $bgView.MotionScale -lt 1.19) { throw "Pan and zoom does not start or does not enlarge the image to hide the edges (running=$($bgView.IsMotionRunning) scale=$($bgView.MotionScale) loaded=$($bgView.IsLoaded) visible=$($bgView.IsVisible) allowed=$([LandingPage.Views.BackgroundView].GetMethod('AnimationsAllowed',$flags + [Reflection.BindingFlags]'Static').Invoke($null,@())) settings=$($bgView.GetValue([LandingPage.Views.BackgroundView]::MotionAppearanceProperty) -eq $look))" }
    $look.Motion = 'None'; $look.Parallax = $true; $look.ParallaxStrength = .05; Flush-Layout
    if($bgView.IsMotionRunning -or !$bgView.IsParallaxActive -or [Math]::Abs($bgView.MotionScale - 1.1) -gt .001) { throw 'Parallax does not enlarge the image by twice its strength' }
    $bgView.MoveParallax(1,-1); Pump-For 600
    $offset = $bgView.ParallaxOffset; if($offset.X -gt -9 -or $offset.Y -lt 5) { throw "Parallax does not move against the mouse ($offset)" }
    $bgView.Visibility = 'Collapsed'; Flush-Layout; if($bgView.IsParallaxActive -or $bgView.MotionScale -ne 1) { throw 'Motion keeps running while the background is hidden' }
    $bgView.Visibility = 'Visible'; $look.Parallax = $false; Flush-Layout
    $replacement = $look.Copy(); $replacement.Motion = 'SlowZoom'; Set-Setting $settings 'BackgroundAppearance' $replacement; Flush-Layout
    if(!$bgView.IsMotionRunning) { throw 'Motion does not follow a page switch (replaced appearance)' }
    $art = [LandingPage.Controls.BackgroundMediaArtwork]::new(); [void]$view.Content.Children.Add($art); $art.MediaUri = [uri]$gifPath
    $clipEvents = 0; $bgView.AddHandler([LandingPage.Controls.BackgroundMediaArtwork]::ClipEndedEvent,[Windows.RoutedEventHandler]{ $script:clipEvents++ })
    [void]$view.Content.Children.Remove($bgView); Flush-Layout
    if($bgView.IsMotionRunning) { throw 'Motion keeps running after the background is unloaded' }
    [void]$view.Content.Children.Remove($art); Set-Setting $settings 'BackgroundAppearance' $look
    'PASS: pan and zoom, parallax against the mouse, hidden/unloaded stop, and motion following a replaced appearance.'

    # ---- While a game is running (playback decision) ----
    $gameArt = [LandingPage.Controls.BackgroundMediaArtwork]::new(); $gameOptions = $appearanceType::new(); $gameOptions.PauseMediaWhenInactive = $false; $gameArt.Appearance = $gameOptions
    [void]$view.Content.Children.Add($gameArt); Flush-Layout
    $wants = $gameArt.GetType().GetMethod('WantsPlayback',$flags)
    if(!$wants.Invoke($gameArt,@())) { throw 'Background media does not want to play normally' }
    [LandingPage.Controls.BackgroundMediaArtwork]::SetGameRunning($true); Flush-Layout
    if(!$wants.Invoke($gameArt,@())) { throw 'Keep playing pauses during a game' }
    $gameOptions.WhileGameRuns = 'Pause'; if($wants.Invoke($gameArt,@())) { throw 'Pause while a game runs is ignored' }
    [LandingPage.Controls.BackgroundMediaArtwork]::SetGameRunning($false); Flush-Layout
    if(!$wants.Invoke($gameArt,@()) -or [LandingPage.Controls.BackgroundMediaArtwork]::GameRunning) { throw 'Playback does not return after the game' }
    [void]$view.Content.Children.Remove($gameArt)
    'PASS: background media keeps playing, or pauses while a game runs, and resumes after.'

    # ---- Tabbed background editor ----
    [LandingPage.Controls.SettingsTabs].GetMethod('ForgetLastPages',[Reflection.BindingFlags]'Static,NonPublic').Invoke($null,@())
    $before = [Newtonsoft.Json.JsonConvert]::SerializeObject($settings)
    $editor = [LandingPage.Views.Settings.BackgroundEditorView]::new(); $editor.DataContext = $settings
    $editorHost = [Windows.Controls.Border]::new(); $editorHost.HorizontalAlignment = 'Left'; $editorHost.Child = $editor; [void]$view.Content.Children.Add($editorHost); Flush-Layout
    $tabs = $editor.FindName('Tabs')
    if((@($tabs.Pages | ForEach-Object Header) -join ',') -ne 'Source,Look,Framing,Motion,Playback,Playnite window') { throw "Background editor tabs are not as expected ($(@($tabs.Pages | ForEach-Object Header) -join ','))" }
    foreach($pageName in @($tabs.Pages | ForEach-Object Header)) { $tabs.ShowPage($pageName); foreach($width in @(300,620)) { $editorHost.Width = $width; Flush-Layout; Assert-Fits $editorHost "Background editor $pageName" } }
    if([Newtonsoft.Json.JsonConvert]::SerializeObject($settings) -ne $before) { throw 'Opening the background editor changed the settings' }
    $tabs.ShowPage('Motion'); [void]$view.Content.Children.Remove($editorHost)
    $again = [LandingPage.Views.Settings.BackgroundEditorView]::new(); $again.DataContext = $settings; if($again.FindName('Tabs').CurrentPage -ne 'Motion') { throw 'Background editor does not reopen on the last tab' }
    $editor.FindName('MotionSelector').SelectedValue = [LandingPage.Settings.BackgroundMotion]::SlowPan; if($look.Motion -ne 'SlowPan') { throw 'Motion selector does not change the active background' }
    $editor.FindName('BoomerangBox').IsChecked = $true; if(!$look.Boomerang) { throw 'Boomerang checkbox does not change the active background' }
    $editor.FindName('UsePlaylistBox').IsChecked = $true; $editor.FindName('PlaylistList').AddFiles([string[]]@($one,$two,$one)); if($look.Playlist.Count -lt 2) { throw 'Playlist list does not add files' }
    $editor.FindName('AddRuleButton').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent)); if($look.Schedule.Count -lt 1) { throw 'Add time rule does not add a rule' }
    $editor.PickFile = [Func[string]]{ $two }; $editor.FindName('BrowseFileButton').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent))
    if((Get-Setting $settings 'BackgroundImagePath') -ne $two -or (Get-Setting $settings 'BackgroundImageUri').LocalPath -ne $two) { throw 'Choosing a file in the editor does not set the background' }
    $chosen = $null; $editor.SetPath = [Action[string]]{ param($p) $script:chosen = $p }; $editor.ApplyPath('  C:\x.png '); if($script:chosen -ne 'C:\x.png') { throw 'The page manager path setter is not used' }
    $look.Zoom = 3; $look.Vignette = .5; $editor.GetType().GetMethod('Reset_Click',$flags).Invoke($editor,@($null,[Windows.RoutedEventArgs]::new()))
    if($look.Zoom -ne 1 -or $look.Vignette -ne 0 -or $look.Motion -ne 'None' -or $look.Boomerang -or !$look.UsePlaylist -or $look.Playlist.Count -lt 2 -or $look.Schedule.Count -lt 1) { throw 'Reset changes the playlist/schedule or misses look options' }
    $pageEditor = $view.FindName('PageBackgroundEditor'); if(!$pageEditor -or !$pageEditor.SetPath) { throw 'The page manager does not host the shared background editor' }
    'PASS: tabbed background editor (six tabs fit 300/620 px, unchanged when opened, reopens on the last tab, live options, playlist, rules, browse, page manager setter, reset keeps the source).'

    # ---- Media file list ----
    $items = [Collections.ObjectModel.ObservableCollection[string]]::new(); $list = [LandingPage.Controls.MediaFileList]::new(); $list.Items = $items
    $list.PickFiles = [Func[Collections.Generic.List[string]]]{ $result = [Collections.Generic.List[string]]::new(); $result.Add('C:\a.gif'); $result.Add('C:\b.mp4'); $result.Add('c:\A.GIF'); ,$result }
    $list.AddFilesButton.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent))
    if(($items -join ',') -ne 'C:\a.gif,C:\b.mp4') { throw "Media list adds duplicates or misses files ($($items -join ','))" }
    if($list.AddFolderButton.Visibility -ne 'Collapsed') { throw 'Folders must be optional in the media list' }
    $list.List.SelectedItem = 'C:\b.mp4'; $list.MoveSelected(-1); if(($items -join ',') -ne 'C:\b.mp4,C:\a.gif') { throw 'Media list does not move items' }
    $list.RemoveSelected(); if(($items -join ',') -ne 'C:\a.gif') { throw 'Media list does not remove items' }
    'PASS: media file list adds without duplicates, reorders and removes.'

    # ---- Intros and transitions: random file from a list ----
    foreach($type in @([LandingPage.Settings.StartupIntroSettings],[LandingPage.Settings.TransitionMediaSettings])) {
        $options = $type::new(); $options.Source = [LandingPage.Settings.IntroMediaSource]::RandomFromList
        if(!$options.UsesList -or $options.UsesFile -or $options.UsesFolder) { throw "$($type.Name) list flags are wrong" }
        if($options.ResolveMedia()) { throw "$($type.Name) resolves media from an empty list" }
        $options.MediaFiles.Add($one); $options.MediaFiles.Add($gifPath); $options.MediaFiles.Add((Join-Path $media 'missing.mp4')); $options.MediaFiles.Add((Join-Path $folder 'notes.txt'))
        $picks = @(); for($i = 0; $i -lt 20; $i++) { $picks += $options.ResolveMedia() }
        if(@($picks | Where-Object { $_ -notin @($one,$gifPath) }).Count) { throw "$($type.Name) picks a missing or unsupported file" }
        for($i = 1; $i -lt $picks.Count; $i++) { if($picks[$i] -eq $picks[$i-1]) { throw "$($type.Name) picked the same file twice in a row" } }
        $round = [LandingPage.Models.DashboardProfiles]::Clone($options); if($round.MediaFiles.Count -ne 4 -or !$round.UsesList) { throw "$($type.Name) list does not round-trip" }
        $legacy = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Enabled":true,"Source":1,"FolderPath":"C:\\x"}',$type); if(!$legacy.UsesFolder -or $legacy.MediaFiles.Count) { throw "$($type.Name) older folder settings changed" }
        $options.Source = [Enum]::ToObject([LandingPage.Settings.IntroMediaSource],99); if(!$options.UsesFile) { throw "$($type.Name) accepts an unknown source" }
        $options.AfterEnd = [LandingPage.Settings.MediaEndBehavior]::Boomerang; if(!$options.RepeatsAfterEnd -or $options.UsesRepeatPart -or $options.AfterEndDescription -notlike '*backwards*') { throw "$($type.Name) boomerang end choice flags are wrong" }
        $options.AfterEnd = [LandingPage.Settings.MediaEndBehavior]::RepeatStart; if(!$options.UsesRepeatPart) { throw "$($type.Name) repeat part flag lost" }
    }
    $introEditor = [LandingPage.Views.Settings.StartupIntroSettingsView]::new(); $introOptions = [LandingPage.Settings.StartupIntroSettings]::new(); $introOptions.Enabled = $true; $introOptions.Source = 'RandomFromList'; $introEditor.DataContext = $introOptions
    $introHost = [Windows.Controls.Border]::new(); $introHost.Width = 420; $introHost.Child = $introEditor; [void]$view.Content.Children.Add($introHost); Flush-Layout
    if(!$introEditor.FindName('ListField').IsVisible -or $introEditor.FindName('FileField').IsVisible -or $introEditor.FindName('FolderField').IsVisible) { throw 'Intro editor does not show the file list for Random file from a list' }
    [void]$view.Content.Children.Remove($introHost)
    'PASS: intros and transitions pick a random existing file from a list (never twice in a row), round-trip, keep older folder settings; boomerang end choice flags; intro editor shows the list.'

    # ---- Glass look: frosted panels and sections, one-click look with undo ----
    $glass = [LandingPage.Models.Layout.PanelAppearance]::new(); $glass.ApplyPreset('Glass')
    if(!$glass.Frosted -or $glass.FrostBlur -ne 24 -or !$glass.BorderGradient -or $glass.BackgroundOpacity -gt .2) { throw 'The Glass preset is not frosted and translucent' }
    $card = [LandingPage.Models.Layout.PanelAppearance]::new(); $card.ApplyPreset('Glass'); $card.ApplyPreset('Card'); if($card.Frosted) { throw 'Other presets keep the frost' }
    $legacyLook = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Enabled":true,"Background":"#000000"}',[LandingPage.Models.Layout.PanelAppearance]); if($legacyLook.Frosted) { throw 'Older panels must not become frosted' }
    $glass.FrostBlur = 500; if($glass.FrostBlur -ne 60) { throw 'Frost blur is not limited' }; $glass.FrostBlur = 24
    Set-Setting $settings 'BackgroundAppearance' $look; $look.Motion = 'None'; $look.UsePlaylist = $false; $look.UseSchedule = $false
    Set-Setting $settings 'BackgroundImagePath' $one; Set-Setting $settings 'BackgroundImageUri' ([uri]$one); $background.UpdateBackgroundImagePath($true)
    $glassHost = [Windows.Controls.Grid]::new(); $glassHost.Width = 320; $glassHost.Height = 200; $glassHost.HorizontalAlignment = 'Left'; $glassHost.VerticalAlignment = 'Top'
    $frostBg = [LandingPage.Views.BackgroundView]::new(); $frostBg.DataContext = $background; [void]$glassHost.Children.Add($frostBg)
    $panel = [Windows.Controls.Border]::new(); $panel.Width = 120; $panel.Height = 80; $panel.Margin = [Windows.Thickness]::new(40,30,0,0); $panel.HorizontalAlignment = 'Left'; $panel.VerticalAlignment = 'Top'; [void]$glassHost.Children.Add($panel)
    [void]$view.Content.Children.Add($glassHost); Flush-Layout
    [LandingPage.Controls.PanelAppearanceFrame]::SetAppearance($panel,$glass); Flush-Layout; Pump-For 300
    $isFrosted = [LandingPage.Controls.PanelAppearanceFrame].GetMethod('IsFrosted',[Reflection.BindingFlags]'Static,NonPublic')
    # Step 25.10 (owner report: slow with a video background, blurry text): the fill, frost and shadow sit on a cached plate
    # behind the panel; the panel's content is not drawn through an effect.
    $plateOf = [LandingPage.Controls.PanelAppearanceFrame].GetMethod('Plate',[Reflection.BindingFlags]'Static,NonPublic')
    $plate = $plateOf.Invoke($null,@($panel))
    if(!$plate -or $panel.Effect -or !$panel.Background -or ($panel.Background -ne [Windows.Media.Brushes]::Transparent -and $panel.Background.Opacity -ne 0) -or !$plate.Parent.CacheMode -or $glassHost.Children.IndexOf($plate.Parent) -ne $glassHost.Children.IndexOf($panel) - 1) { throw 'The panel does not draw its fill and shadow on a cached plate behind its content' }
    if($plate.Parent.Margin -ne $panel.Margin -or $plate.CornerRadius -ne $panel.CornerRadius) { throw 'The plate does not match the panel' }
    if(![LandingPage.Controls.GlassFrost]::FindBackground($panel)) { throw 'A frosted panel does not find the background behind it' }
    if(!$isFrosted.Invoke($null,@($panel)) -or $plate.Background -isnot [Windows.Media.DrawingBrush]) { throw 'The Glass panel is not frosted' }
    $snapshot = [LandingPage.Controls.GlassFrost]::Render($frostBg.Viewport,20)
    if(!$snapshot -or $snapshot.PixelWidth -ne [Math]::Round($frostBg.Viewport.ActualWidth * .25) -or !$snapshot.IsFrozen) { throw 'The frost snapshot is not a small frozen bitmap of the background' }
    $before = [LandingPage.Controls.GlassFrost]::SnapshotCount; $panel.Margin = [Windows.Thickness]::new(80,60,0,0); Flush-Layout
    $frost = $plate.Background.Drawing.Children[0].Brush
    $behind = [LandingPage.Controls.GlassFrost]::FindBackground($panel).Viewport; $expected = $panel.TransformToVisual($behind).Transform([Windows.Point]::new(0,0))
    if([Math]::Abs($frost.Viewport.X + $expected.X) -gt 1 -or [Math]::Abs($frost.Viewport.Y + $expected.Y) -gt 1) { throw "The frost does not follow the panel position ($($frost.Viewport) vs $expected)" }
    $glass.Frosted = $false; Flush-Layout
    if($isFrosted.Invoke($null,@($panel)) -or $plate.Background -is [Windows.Media.DrawingBrush]) { throw 'Turning the frost off leaves it on the panel' }
    $glass.Frosted = $true; Flush-Layout; if(!$isFrosted.Invoke($null,@($panel))) { throw 'Turning the frost back on does not frost the panel' }
    [void]$view.Content.Children.Remove($glassHost); Flush-Layout
    if($isFrosted.Invoke($null,@($panel))) { throw 'An unloaded panel keeps its frost subscription' }
    if($glassHost.Children.Contains($plate.Parent) -or $plateOf.Invoke($null,@($panel))) { throw 'An unloaded panel left its plate behind' }
    'PASS: the Glass preset is frosted, older panels are not, frosted panels paint a small blurred snapshot of the background behind them on a cached plate behind their content (no effect on the content), follow their position, turn off and release when unloaded.'
    $lookPage = $vm.SelectedPage; $looksBefore = @($lookPage.Layout.Enumerate() | Where-Object { $_.ViewProperties -and $_.ViewProperties.ViewId } | ForEach-Object { $_.ViewProperties.Appearance.HistoryKey() })
    $profilesBefore = $vm.Profiles.Count
    $changed = $vm.ApplyLook('Glass',$false)
    if($changed -lt 1 -or $changed -ne $looksBefore.Count -or @($lookPage.Layout.Enumerate() | Where-Object { $_.ViewProperties -and $_.ViewProperties.ViewId -and !$_.ViewProperties.Appearance.Frosted }).Count) { throw "Glass look on this page did not restyle every panel ($changed of $($looksBefore.Count))" }
    if($vm.Profiles.Count -ne $profilesBefore + 1 -or !$vm.CanUndoLook -or $vm.LookStatus -notmatch 'Glass look is on') { throw 'Applying a look does not save a backup profile or report it' }
    if($vm.UndoLook() -ne $changed -or $vm.CanUndoLook) { throw 'Undo does not restore every changed panel' }
    $looksAfter = @($lookPage.Layout.Enumerate() | Where-Object { $_.ViewProperties -and $_.ViewProperties.ViewId } | ForEach-Object { $_.ViewProperties.Appearance.HistoryKey() })
    if(($looksAfter -join '|') -ne ($looksBefore -join '|')) { throw 'Undo does not put back the exact previous look' }
    if($vm.ApplyLook('Nope',$true) -ne 0) { throw 'An unknown look changed panels' }
    'PASS: Glass look on a page restyles every panel, saves a backup profile and reports it; Undo puts back the exact previous look.'

    # ---- Theme colors keep text readable (owner report: a black shelf name over a black background) ----
    $dark = New-Png (Join-Path $media 'dark.png') 0
    $darkPixels = [byte[]]::new(16*16*4); for($i = 3; $i -lt $darkPixels.Length; $i += 4) { $darkPixels[$i] = 255 }
    $darkBitmap = [Windows.Media.Imaging.BitmapSource]::Create(16,16,96,96,[Windows.Media.PixelFormats]::Bgra32,$null,$darkPixels,64)
    $darkEncoder = [Windows.Media.Imaging.PngBitmapEncoder]::new(); $darkEncoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($darkBitmap)); $darkStream = [IO.File]::Create($dark); try { $darkEncoder.Save($darkStream) } finally { $darkStream.Dispose() }
    Set-Setting $settings 'WidgetColorMode' ([LandingPage.Controls.DashboardColorMode]::Theme); Set-Setting $settings 'KeepThemeTextReadable' $true
    $look.Fit = 'Stretch'; Set-Setting $settings 'BackgroundImagePath' $dark; Set-Setting $settings 'BackgroundImageUri' ([uri]$dark); $background.UpdateBackgroundImagePath($true)
    $readHost = [Windows.Controls.Grid]::new(); $readHost.Width = 320; $readHost.Height = 200; $readHost.HorizontalAlignment = 'Left'; $readHost.VerticalAlignment = 'Top'
    $readBg = [LandingPage.Views.BackgroundView]::new(); $readBg.DataContext = $background; [void]$readHost.Children.Add($readBg)
    $widgetHost = [Windows.Controls.StackPanel]::new(); $widgetHost.Margin = [Windows.Thickness]::new(20); [void]$readHost.Children.Add($widgetHost)
    $shelfName = [Windows.Controls.TextBlock]::new(); $shelfName.Text = 'Recently played'; $shelfName.Foreground = [Windows.Media.SolidColorBrush]::new([Windows.Media.Color]::FromRgb(10,10,10))
    $lightName = [Windows.Controls.TextBlock]::new(); $lightName.Text = 'Already light'; $lightName.Foreground = [Windows.Media.Brushes]::White
    [void]$widgetHost.Children.Add($shelfName); [void]$widgetHost.Children.Add($lightName)
    [void]$view.Content.Children.Add($readHost); Flush-Layout
    [LandingPage.Controls.WidgetPalette]::SetAppearance($widgetHost,[LandingPage.Models.Layout.PanelAppearance]::new()); Flush-Layout; Pump-For 900
    $nameColor = $shelfName.Foreground.Color
    if([LandingPage.Controls.AdaptiveColors]::Luminance($nameColor) -lt .5) { throw "A dark theme text over a dark background is not made readable ($nameColor)" }
    if($lightName.Foreground -ne [Windows.Media.Brushes]::White) { throw 'Readable theme text was changed' }
    Set-Setting $settings 'KeepThemeTextReadable' $false; [LandingPage.Controls.AdaptiveColors]::NotifyChanged(); Flush-Layout; Pump-For 500
    if($shelfName.Foreground.Color -ne [Windows.Media.Color]::FromRgb(10,10,10)) { throw 'Turning Keep text readable off does not give the theme color back' }
    Set-Setting $settings 'KeepThemeTextReadable' $true; [void]$view.Content.Children.Remove($readHost); Flush-Layout
    $loadedSettings = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"BlurAmount":1}',[LandingPage.LandingPageSettings]); if(!(Get-Setting $loadedSettings 'KeepThemeTextReadable')) { throw 'Keep text readable must be on for existing settings' }
    'PASS: with theme colors, unreadable text over the background switches to readable text, readable text stays, and the option gives the theme color back.'

    # ---- Readable / Material You: inner overlays and icons that cannot be recolored (owner reports) ----
    $light = Join-Path $media 'light.png'
    $lightPixels = [byte[]]::new(16*16*4); for($i = 0; $i -lt $lightPixels.Length; $i++) { $lightPixels[$i] = 255 }
    $lightBitmap = [Windows.Media.Imaging.BitmapSource]::Create(16,16,96,96,[Windows.Media.PixelFormats]::Bgra32,$null,$lightPixels,64)
    $lightEncoder = [Windows.Media.Imaging.PngBitmapEncoder]::new(); $lightEncoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($lightBitmap)); $lightStream = [IO.File]::Create($light); try { $lightEncoder.Save($lightStream) } finally { $lightStream.Dispose() }
    Set-Setting $settings 'BackgroundImagePath' $light; Set-Setting $settings 'BackgroundImageUri' ([uri]$light); $background.UpdateBackgroundImagePath($true)
    $overlayHost = [Windows.Controls.Grid]::new(); $overlayHost.Width = 320; $overlayHost.Height = 200; $overlayHost.HorizontalAlignment = 'Left'; $overlayHost.VerticalAlignment = 'Top'
    $overlayBg = [LandingPage.Views.BackgroundView]::new(); $overlayBg.DataContext = $background; [void]$overlayHost.Children.Add($overlayBg)
    $overlayWidget = [Windows.Controls.StackPanel]::new(); $overlayWidget.Margin = [Windows.Thickness]::new(20); [void]$overlayHost.Children.Add($overlayWidget)
    $plainText = [Windows.Controls.TextBlock]::new(); $plainText.Text = 'On the background'; [void]$overlayWidget.Children.Add($plainText)
    $overlay = [Windows.Controls.Border]::new(); $overlay.Background = [Windows.Media.SolidColorBrush]::new([Windows.Media.Color]::FromArgb(230,0,0,0))
    $overlayText = [Windows.Controls.TextBlock]::new(); $overlayText.Text = 'On a dark overlay'; $overlay.Child = $overlayText; [void]$overlayWidget.Children.Add($overlay)
    $bound = [Windows.Media.SolidColorBrush]::new(); [void][Windows.Data.BindingOperations]::SetBinding($bound,[Windows.Media.SolidColorBrush]::ColorProperty,[Windows.Data.Binding]::new('Missing'))
    $looseIcon = [Windows.Controls.Image]::new(); $looseIcon.Width = 24; $looseIcon.Height = 24
    $looseIcon.Source = [Windows.Media.DrawingImage]::new([Windows.Media.GeometryDrawing]::new($bound,$null,[Windows.Media.RectangleGeometry]::new([Windows.Rect]::new(0,0,24,24))))
    $looseSource = $looseIcon.Source; [void]$overlayWidget.Children.Add($looseIcon)
    # Owner report: Wrapped's covers (about 36 x 49) turned into solid shapes. Images inside an element marked
    # KeepImageColors keep their colors; a plain small icon is still tinted.
    $coverPixels = [byte[]]::new(36*49*4); for($i = 0; $i -lt $coverPixels.Length; $i += 4) { $coverPixels[$i] = 40; $coverPixels[$i+1] = 120; $coverPixels[$i+2] = 200; $coverPixels[$i+3] = 255 }
    $coverBitmap = [Windows.Media.Imaging.BitmapSource]::Create(36,49,96,96,[Windows.Media.PixelFormats]::Bgra32,$null,$coverPixels,36*4); $coverBitmap.Freeze()
    $coverPanel = [Windows.Controls.StackPanel]::new(); [LandingPage.Controls.WidgetPalette]::SetKeepImageColors($coverPanel,$true)
    $cover = [Windows.Controls.Image]::new(); $cover.Width = 36; $cover.Height = 49; $cover.Source = $coverBitmap; [void]$coverPanel.Children.Add($cover); [void]$overlayWidget.Children.Add($coverPanel)
    # Step 25.10 (owner report: covers and achievement icons painted solid in shelves and achievement widgets): only glyphs
    # (one color on a transparent background) are tinted; a small colorful picture anywhere keeps its colors.
    $glyphPixels = [byte[]]::new(24*24*4); for($y = 0; $y -lt 24; $y++) { for($x = 0; $x -lt 24; $x++) { if([Math]::Abs($x - 12) + [Math]::Abs($y - 12) -lt 9) { $i = ($y * 24 + $x) * 4; $glyphPixels[$i] = 255; $glyphPixels[$i+1] = 255; $glyphPixels[$i+2] = 255; $glyphPixels[$i+3] = 255 } } }
    $iconBitmap = [Windows.Media.Imaging.BitmapSource]::Create(24,24,96,96,[Windows.Media.PixelFormats]::Bgra32,$null,$glyphPixels,24*4); $iconBitmap.Freeze()
    $plainIcon = [Windows.Controls.Image]::new(); $plainIcon.Width = 24; $plainIcon.Height = 24; $plainIcon.Source = $iconBitmap; [void]$overlayWidget.Children.Add($plainIcon)
    $photoPixels = [byte[]]::new(32*32*4); for($i = 0; $i -lt $photoPixels.Length; $i += 4) { $k = $i / 4; $photoPixels[$i] = ($k * 7) % 256; $photoPixels[$i+1] = ($k * 13) % 256; $photoPixels[$i+2] = 200 - ($k % 150); $photoPixels[$i+3] = 255 }
    $photoBitmap = [Windows.Media.Imaging.BitmapSource]::Create(32,32,96,96,[Windows.Media.PixelFormats]::Bgra32,$null,$photoPixels,32*4); $photoBitmap.Freeze()
    $smallPicture = [Windows.Controls.Image]::new(); $smallPicture.Width = 32; $smallPicture.Height = 32; $smallPicture.Source = $photoBitmap; [void]$overlayWidget.Children.Add($smallPicture)
    # Owner report (Glassnite, DuplicateHider's Library statistics): column headers stayed dark while all other text was light.
    # (Mirrored here: light headers over a light background.) The theme's header template binds its TextBlock to the header's Foreground (TemplateBinding).
    $listXaml = '
<ListView xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" Height="80" Background="Transparent">
  <ListView.Resources>
    <Style TargetType="GridViewColumnHeader">
      <Setter Property="Foreground" Value="#FFF0F0F0" />
      <Setter Property="Template"><Setter.Value>
        <ControlTemplate TargetType="GridViewColumnHeader">
          <Border Padding="8,5" Background="Transparent">
            <TextBlock Foreground="{TemplateBinding Foreground}"><ContentPresenter VerticalAlignment="Center" /></TextBlock>
          </Border>
          <ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter Property="Foreground" Value="#FFFFFFFF" /></Trigger></ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value></Setter>
    </Style>
  </ListView.Resources>
  <ListView.View><GridView><GridViewColumn Header="Platform" Width="90" /><GridViewColumn Header="Games" Width="60" /></GridView></ListView.View>
</ListView>'
    $statsList = [Windows.Markup.XamlReader]::Parse($listXaml); [void]$overlayWidget.Children.Add($statsList)
    [void]$view.Content.Children.Add($overlayHost); Flush-Layout
    function Header-Texts($root) { $found = @(); $stack = [Collections.Stack]::new(); $stack.Push($root); while($stack.Count) { $node = $stack.Pop(); if($node -is [Windows.Controls.TextBlock] -and $node.Text -in @('Platform','Games')) { $found += $node }; for($c = 0; $c -lt [Windows.Media.VisualTreeHelper]::GetChildrenCount($node); $c++) { $stack.Push([Windows.Media.VisualTreeHelper]::GetChild($node,$c)) } }; $found }
    foreach($colorMode in @('Readable','MaterialYou')) {
        Set-Setting $settings 'WidgetColorMode' ([Enum]::Parse([LandingPage.Controls.DashboardColorMode],$colorMode))
        [LandingPage.Controls.WidgetPalette]::SetAppearance($overlayWidget,[LandingPage.Models.Layout.PanelAppearance]::new()); [LandingPage.Controls.AdaptiveColors]::NotifyChanged(); Flush-Layout; Pump-For 3000
        $onOverlay = $overlayText.Foreground.Color
        if([LandingPage.Controls.AdaptiveColors]::Contrast($onOverlay,[Windows.Media.Color]::FromRgb(0,0,0)) -lt 3) { throw "$colorMode text on a dark overlay is not readable ($onOverlay)" }
        $behindWidget = [LandingPage.Controls.AdaptiveColors]::BackgroundBehind($overlayWidget); if($behindWidget -and $colorMode -eq 'Readable' -and [LandingPage.Controls.AdaptiveColors]::Contrast($plainText.Foreground.Color,[Windows.Media.Color]$behindWidget) -lt 3) { throw "$colorMode text on the background is not readable ($($plainText.Foreground.Color) on $behindWidget)" }
        if(![object]::ReferenceEquals($looseIcon.Source,$looseSource)) { throw "$colorMode recolored an icon that cannot be frozen" }
        if(![object]::ReferenceEquals($cover.Source,$coverBitmap)) { throw "$colorMode tinted a cover in a widget that keeps image colors" }
        if([object]::ReferenceEquals($plainIcon.Source,$iconBitmap)) { throw "$colorMode did not tint a one-color icon (glyph)" }
        if(![object]::ReferenceEquals($smallPicture.Source,$photoBitmap)) { throw "$colorMode tinted a small colorful picture (cover / achievement icon)" }
        $headers = @(Header-Texts $statsList); if($headers.Count -lt 2) { throw "The list headers were not found ($($headers.Count))" }
        $textColor = $plainText.Foreground.Color
        foreach($header in $headers) { $shown = $header.Foreground.Color; if($shown -ne $textColor) { throw "$colorMode left a list column header '$($header.Text)' in $shown while other text is $textColor" } }
        [LandingPage.Controls.WidgetPalette]::SetAppearance($overlayWidget,$null); Flush-Layout
    }
    Set-Setting $settings 'WidgetColorMode' ([LandingPage.Controls.DashboardColorMode]::Theme); [void]$view.Content.Children.Remove($overlayHost); Flush-Layout
    'PASS: Readable and Material You keep text readable on dark overlays inside a widget, leave icons that cannot be recolored instead of crashing, keep the colors of covers in widgets marked KeepImageColors, and tint only one-color glyphs (small colorful pictures anywhere keep their colors).'

    # ---- One line choice per edge: theme line, no line, or StartPage's own line ----
    $edges = $appearanceType::new(); $edges.ShowSidebarLine = $true; $edges.HideSidebarSeparator = $true
    if($edges.ShowSidebarLine) { throw "Hiding Playnite's sidebar line keeps StartPage's own line" }
    $edges.ShowSidebarLine = $true; if($edges.HideSidebarSeparator) { throw "StartPage's sidebar line keeps the hide option on" }
    $edges.HideTopBarSeparator = $true; $edges.ShowTopBarLine = $true; if($edges.HideTopBarSeparator) { throw 'The top bar choices are not exclusive' }
    $edgesOld = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"ShowSidebarLine":true,"ShowTopBarLine":true}',$appearanceType); if(!$edgesOld.ShowSidebarLine -or !$edgesOld.ShowTopBarLine) { throw 'Older line settings changed' }
    'PASS: each edge has one line choice (theme, hidden or StartPage own), and older settings keep their lines.'

    # ---- Window backdrop helper ----
    $translucent = [LandingPage.Utils.WindowBackdrop]::Translucent([Windows.Media.SolidColorBrush]::new([Windows.Media.Color]::FromArgb(255,10,20,30)),.25)
    if($translucent.Color.A -ne 64 -or $translucent.Color.R -ne 10 -or !$translucent.IsFrozen) { throw 'Theme brush is not made partly transparent' }
    $probeWindow = [Windows.Window]::new(); $probeWindow.Width = 200; $probeWindow.Height = 120; $probeWindow.ShowActivated = $false; $probeWindow.ShowInTaskbar = $false; $probeWindow.Left = -3000
    $probeWindow.Resources['WindowBackgourndBrush'] = [Windows.Media.Brushes]::DarkBlue; $probeWindow.Background = [Windows.Media.Brushes]::Black
    if([LandingPage.Utils.WindowBackdrop]::Apply($probeWindow,'Mica',.3,$true) -notlike '*window*') { throw 'Backdrop on a window without a handle should wait' }
    $probeWindow.Show(); Flush-Layout
    $source = [Windows.Interop.HwndSource]::FromHwnd([Windows.Interop.WindowInteropHelper]::new($probeWindow).Handle); $originalColor = $source.CompositionTarget.BackgroundColor
    $status = [LandingPage.Utils.WindowBackdrop]::Apply($probeWindow,'Acrylic',.3,$true)
    if([LandingPage.Utils.WindowBackdrop]::IsSupported) {
        if(![LandingPage.Utils.WindowBackdrop]::IsApplied($probeWindow) -or $status -notlike 'On*' -or $source.CompositionTarget.BackgroundColor.A -ne 0 -or $probeWindow.Resources['WindowBackgourndBrush'].Color.A -ne [Math]::Round(255*.3) -or $probeWindow.Background.Color.A -ne [Math]::Round(255*.3)) { throw "Backdrop not applied ($status)" }
        $status = [LandingPage.Utils.WindowBackdrop]::Apply($probeWindow,'Mica',.5,$false); if($probeWindow.Resources['WindowBackgourndBrush'].Color.A -ne [Math]::Round(255*.5)) { throw 'Changing the backdrop does not start from the theme brush' }
    } elseif($status -notlike 'Not available*' -or [LandingPage.Utils.WindowBackdrop]::IsApplied($probeWindow)) { throw "Unsupported Windows must leave the window alone ($status)" } else { "NOTE: Windows build $([LandingPage.Utils.WindowBackdrop]::WindowsBuild) has no system backdrop; only the fallback was checked." }
    if([LandingPage.Utils.WindowBackdrop]::Apply($probeWindow,'Off',.3,$true) -ne 'Off.') { throw 'Off does not report Off' }
    if([LandingPage.Utils.WindowBackdrop]::IsApplied($probeWindow) -or $source.CompositionTarget.BackgroundColor -ne $originalColor -or $probeWindow.Resources['WindowBackgourndBrush'] -ne [Windows.Media.Brushes]::DarkBlue -or $probeWindow.Background -ne [Windows.Media.Brushes]::Black) { throw 'Turning the backdrop off does not restore the window' }
    $probeWindow.Close()
    $loaded = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"BlurAmount":3}',[LandingPage.LandingPageSettings])
    if((Get-Setting $loaded 'WindowBackdrop') -ne 'Off' -or (Get-Setting $loaded 'WindowBackdropOpacity') -ne .35 -or !(Get-Setting $loaded 'WindowBackdropDark')) { throw 'Older settings do not load with the window backdrop off' }
    if([Newtonsoft.Json.JsonConvert]::SerializeObject($loaded) -like '*WindowBackdropStatus*') { throw 'The backdrop status must not be saved' }
    'PASS: window backdrop applies (Windows 11) or leaves the window alone, restores the original window, and older settings load with it off.'
'@
Invoke-Expression ($prefix + "`n" + $body + "`n" + $cleanup)
