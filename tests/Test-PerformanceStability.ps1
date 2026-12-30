# Step 25.18: saving and loading that survives interrupted or damaged files, smaller settings, pictures decoded at the size
# needed, the shared cover cache, updates that change no list, and editors and Edit Mode built only when used.
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$ErrorActionPreference = 'Stop'
$fixture = Get-Content (Join-Path $PSScriptRoot 'Test-DashboardPages.ps1') -Raw -Encoding UTF8
$prefix = $fixture.Substring(0,$fixture.IndexOf('    $window.Show()')).Replace('$PSScriptRoot',"'" + $PSScriptRoot + "'")
$cleanup = $fixture.Substring($fixture.LastIndexOf('} finally {'))
$body = @'
    $root18 = Join-Path $tempRoot 'step2518'; [void][IO.Directory]::CreateDirectory($root18)
    $config = Join-Path $root18 'config.json'; $store = [LandingPage.Utils.SettingsStore]
    # ---- Saving: compact, skipped when nothing changed, the previous file kept.
    $saved = $settingsModel.Settings
    $before = $store::Writes
    if (!$store::Save($config,$saved) -or !(Test-Path $config)) { throw 'The settings were not saved' }
    if ((Get-Content $config -Raw).Contains("`n  ")) { throw 'The settings are still saved indented' }
    if (!$store::Save($config,$saved) -or $store::Writes -ne $before + 1) { throw 'Unchanged settings were written again' }
    $first = [IO.File]::ReadAllText($config)
    Set-Setting $saved 'BlurAmount' ([double]41)
    if (!$store::Save($config,$saved) -or $store::Writes -ne $before + 2) { throw 'Changed settings were not written' }
    if ([IO.File]::ReadAllText($config + '.bak') -ne $first -or (Test-Path ($config + '.tmp'))) { throw 'The previous settings were not kept as a backup' }
    if ([Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText($config))['BlurAmount'].ToString() -ne '41') { throw 'The saved settings are not the current ones' }
    # A file that cannot be written: false and no exception (it used to reach Playnite's dispatcher).
    $lock = [IO.File]::Open($config,'Open','Read','None'); Set-Setting $saved 'BlurAmount' ([double]42)
    try { if ($store::Save($config,$saved)) { throw 'A failed save was reported as saved' } } finally { $lock.Dispose() }
    if (!$store::Save($config,$saved)) { throw 'Saving does not work again after a failure' }
    'PASS: settings are saved compactly through a temporary file with a backup, only when changed, and a failed save does not throw.'

    # ---- Damaged profiles.json: restored from its backup, the damaged file kept.
    $profileFolder = Join-Path $root18 'profiles'; $P = [LandingPage.Utils.ProfileStore]
    try {
        $list = [Collections.ObjectModel.ObservableCollection[LandingPage.Models.DashboardProfile]]::new()
        $profile = [LandingPage.Models.DashboardProfile]::new(); $profile.Id = [guid]::NewGuid(); $profile.Name = 'Kept'; $list.Add($profile)
        $P::Open($profileFolder,$list); [void]$P::SaveNow(); $P::Close()
        $file = Join-Path $profileFolder 'profiles.json'; if (!(Test-Path ($file + '.bak'))) { throw 'Profiles have no backup file' }
        foreach ($damage in @('','[{"Name":"Ke')) {
            [IO.File]::WriteAllText($file,$damage); $P::Open($profileFolder,$null)
            if (!$P::Active -or $P::Profiles.Count -ne 1 -or $P::Profiles[0].Name -ne 'Kept') { throw 'Damaged profiles were not restored from the backup' }
            if ([IO.File]::ReadAllText($file + '.unreadable') -ne $damage) { throw 'The damaged profile file was not kept' }
            $P::Close()
        }
    } finally { $P::Close() }
    'PASS: damaged or empty profile files are restored from the backup.'

    # ---- A running game's temporary background never becomes the shared background.
    Set-Setting $saved 'EnableGlobalBackground' $true; $pageBefore = $vm.SelectedPage.UseGlobalBackground; $vm.SelectedPage.UseGlobalBackground = $true
    Set-Field $plugin 'lastBackgroundUri' ([uri]'file:///C:/dashboard.png'); Set-Field $plugin 'lastBlur' ([double]23); Set-Field $plugin 'lastBackgroundScale' ([double]0.5); Set-Field $plugin 'lastAnimationDuration' ([double]1.5)
    Set-Setting $saved 'BlurAmount' ([double]0); $vm.CaptureCurrentPage()
    $shared = Get-Setting $saved 'GlobalDashboardBackground'
    if ($shared.Blur -ne 23 -or $shared.RenderScale -ne 0.5) { throw "A running game's blur was stored in the shared background: $($shared.Blur)" }
    Set-Field $plugin 'lastBackgroundUri' $null; $vm.SelectedPage.UseGlobalBackground = $pageBefore
    'PASS: the settings changed while a game runs stay out of the shared background.'

    # ---- Pictures: never larger than asked, never enlarged; the cache keeps to its limit.
    function Write-Picture($path,$w,$h) { $bitmap = [Windows.Media.Imaging.BitmapSource]::Create($w,$h,96,96,[Windows.Media.PixelFormats]::Bgr32,$null,[byte[]]::new($w*$h*4),$w*4); $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new(); $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap)); $stream = [IO.File]::Create($path); $encoder.Save($stream); $stream.Dispose() }
    $large = Join-Path $root18 'large.png'; $small = Join-Path $root18 'small.png'; Write-Picture $large 1200 600; Write-Picture $small 40 20
    $image = [LandingPage.Utils.BoundedImage]::LoadFile($large,300); if ($image.PixelWidth -ne 300 -or $image.PixelHeight -ne 150 -or !$image.IsFrozen) { throw 'A large picture was not reduced' }
    if ([LandingPage.Utils.BoundedImage]::LoadFile($small,300).PixelWidth -ne 40) { throw 'A small picture was enlarged' }
    [IO.File]::WriteAllText((Join-Path $root18 'broken.png'),'no picture'); if ([LandingPage.Utils.BoundedImage]::LoadFile((Join-Path $root18 'broken.png'),300)) { throw 'A broken picture did not give nothing' }
    [IO.File]::Delete($large)
    $cache = [LandingPage.Utils.ImageCache]::new(3 * 40 * 20 * 4)
    foreach ($key in 'a','b','c') { $cache.Add($key,[LandingPage.Utils.BoundedImage]::LoadFile($small,300)) }
    $found = $null; [void]$cache.TryGet('a',[ref]$found); $cache.Add('d',[LandingPage.Utils.BoundedImage]::LoadFile($small,300))
    if ($cache.Count -ne 3 -or !$cache.TryGet('a',[ref]$found) -or $cache.TryGet('b',[ref]$found)) { throw 'The picture cache does not drop the least recently used picture' }
    $cache.Limit = 40 * 20 * 4; if ($cache.Count -ne 1 -or $cache.Bytes -ne $cache.Limit -or !$cache.TryGet('a',[ref]$found)) { throw 'A lower limit does not drop the least recently used pictures at once' }
    $cache.Limit = 2 * 40 * 20 * 4; $cache.Add('e',[LandingPage.Utils.BoundedImage]::LoadFile($small,300)); if ($cache.Count -ne 2) { throw 'A higher limit does not keep more pictures' }
    $converter = [LandingPage.Converters.UriToBitmapImageConverter]::new(); $culture = [Globalization.CultureInfo]::InvariantCulture
    $one = $converter.Convert($small,[object],$null,$culture); if (![object]::ReferenceEquals($one,$converter.Convert($small,[object],$null,$culture))) { throw 'The same cover was decoded twice' }
    Write-Picture $small 60 20; [IO.File]::SetLastWriteTimeUtc($small,[datetime]::UtcNow.AddMinutes(1)); if ($converter.Convert($small,[object],$null,$culture).PixelWidth -ne 60) { throw 'A replaced cover still shows the old picture' }
    'PASS: pictures are decoded no larger than needed and covers are shared from a bounded cache.'

    # ---- Starting and stopping a game does not count as a library change.
    $old = [Playnite.SDK.Models.Game]::new('Game'); $new = [Playnite.SDK.Models.Game]::new('Game'); $new.Id = $old.Id; $new.GameId = $old.GameId; $new.IsRunning = $true
    $update = [Playnite.SDK.ItemUpdateEvent[Playnite.SDK.Models.Game]]::new($old,$new)
    if ([LandingPage.Utils.GameUpdates]::ChangesLists($update)) { throw 'A starting game searches the library again' }
    $tags = [Collections.Generic.List[guid]]::new(); $tags.Add([guid]::NewGuid()); $new.TagIds = $tags; if (![LandingPage.Utils.GameUpdates]::ChangesLists($update)) { throw 'A changed tag is ignored' }
    'PASS: game state changes do not refresh the lists, other changes do.'

    # ---- Built only when used.
    $options = [LandingPage.Views.Settings.GameWidgetOptionsView]::new(); $options.Parts = 'Title,Links'
    $groups = $options.FindName('Groups'); if ((@($groups.Children | ForEach-Object Tag) -join ',') -ne 'Title,Links') { throw 'The game options build groups that are not shown' }
    $options.Parts = 'Links,Source'; if ((@($groups.Children | Where-Object { $_.Visibility -eq 'Visible' } | ForEach-Object Tag) -join ',') -ne 'Source,Links') { throw 'Changed parts are not shown in order' }
    $node = [LandingPage.Models.Layout.GridNode]::new(); foreach ($i in 0,1) { $node.Children.Add([LandingPage.Models.Layout.GridNode]::new()) }
    $model = [LandingPage.ViewModels.Layout.GridNodeViewModel]::new($node); $host18 = [LandingPage.Views.GridNodeView]::new(); $host18.DataContext = $model
    Wait-Task ($model.InititalizeGrid())
    $panel = @($model.View.Children | Where-Object { $_ -is [LandingPage.Views.GridNodeView] })[0]
    if (!$panel -or $panel.FindName('EditPanel')) { throw 'Panels build their Edit Mode parts before Edit Mode is used' }
    $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::Background)
    $model.EditModeEnabled = $true; $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::Background)
    $panel = @($model.View.Children | Where-Object { $_ -is [LandingPage.Views.GridNodeView] })[0]
    if (!$panel.FindName('EditPanel') -or !$panel.FindName('WidgetPicker')) { throw 'Edit Mode has no panel menu' }
    # Rebuilding a layout leaves no old panels listening to it.
    function Listeners($item) { $type = $item.GetType(); while ($type) { $field = $type.GetField('PropertyChanged',[Reflection.BindingFlags]'Instance,NonPublic'); if ($field) { $handler = $field.GetValue($item); if (!$handler) { return 0 }; return $handler.GetInvocationList().Count }; $type = $type.BaseType }; throw 'No PropertyChanged field' }
    Wait-Task ($model.InititalizeGrid()); $count = Listeners $node.Children[0]
    foreach ($i in 1..4) { Wait-Task ($model.InititalizeGrid()) }
    if ((Listeners $node.Children[0]) -gt $count) { throw "Rebuilding the layout piles up listeners: $count -> $(Listeners $node.Children[0])" }
    'PASS: options and Edit Mode parts are built when first used, and rebuilding a layout leaves nothing behind.'

    # ---- Playnite's game menu for the game under the mouse.
    $gameMenu = [LandingPage.LandingPageExtension].Assembly.GetType('LandingPage.Utils.PlayniteGameMenu'); $public = [Reflection.BindingFlags]'Static,Public'
    $menuGame = [Playnite.SDK.Models.Game]::new('Right-clicked'); [DashboardTestProxy]::FeaturedFixtureGames.Add($menuGame)
    $row = [LandingPage.Views.GameListRow]::new(); $row.Game = $menuGame; $rowHost = [Windows.Controls.Border]::new(); $rowHost.DataContext = $row; $rowText = [Windows.Controls.TextBlock]::new(); $rowHost.Child = $rowText
    $at = $gameMenu.GetMethod('GameAt',$public)
    if ($at.Invoke($null,@($rowText,$null)).Id -ne $menuGame.Id) { throw 'The game of a list row was not found' }
    $header = [LandingPage.Views.GameListRow]::new(); $header.IsHeader = $true; $rowHost.DataContext = $header; if ($at.Invoke($null,@($rowText,$null))) { throw 'A heading has no game' }
    $stranger = [LandingPage.Views.GameListRow]::new(); $stranger.Game = [Playnite.SDK.Models.Game]::new('Not in the library'); $rowHost.DataContext = $stranger; if ($at.Invoke($null,@($rowText,$null))) { throw 'A game that is not in the library has no menu' }
    if ($gameMenu.GetMethod('Open',$public).Invoke($null,@($menuGame,$rowText,[Windows.Controls.Primitives.PlacementMode]::MousePoint))) { throw 'Without Playnite there is no Playnite menu' }
    $create = $gameMenu.GetField('Factory',$public); $before18 = $create.GetValue($null); $script:made18 = [Windows.Controls.ContextMenu]::new()
    try { $create.SetValue($null,[Func[Playnite.SDK.Models.Game,Windows.Controls.ContextMenu]]{ param($g) $script:made18 }); $opened = $gameMenu.GetMethod('Open',$public).Invoke($null,@($menuGame,$rowText,[Windows.Controls.Primitives.PlacementMode]::MousePoint))
        if (!$opened -or !$made18.IsOpen -or $made18.PlacementTarget -ne $rowText) { throw 'The game menu was not opened at the game' } } finally { $made18.IsOpen = $false; $create.SetValue($null,$before18) }
    if (!(Get-Setting ([LandingPage.LandingPageSettings]::new()) 'UsePlayniteGameMenu')) { throw 'Playnite''s game menu should be on by default' }
    'PASS: the game under the mouse is found for Playnite''s menu, and StartPage''s menu stays when that is not available.'

    # ---- Keep the last hovered game until another one is selected.
    $any = [Reflection.BindingFlags]'Instance,Static,Public,NonPublic'; $ext = [LandingPage.LandingPageExtension]
    $one = [Playnite.SDK.Models.Game]::new('Library selection'); $two = [Playnite.SDK.Models.Game]::new('Hovered'); $three = [Playnite.SDK.Models.Game]::new('Clicked later'); $owner18 = [object]::new()
    $keeps = { $ext.GetMethod('KeepsHovered',$any).Invoke($null,@($true)) }; $hoverTo = { param($g) $ext.GetMethod('SetFeaturedHoveredGame',$any).Invoke($plugin,@($g,$owner18,$owner18)) }
    $plugin.ShowGameOnDashboard($one); if (& $keeps) { throw 'A selected game must replace an older hovered one' }
    & $hoverTo $two; & $hoverTo $null; if (!(& $keeps)) { throw 'The library selection replaced the last hovered game' }
    $plugin.ShowGameOnDashboard($three); if (& $keeps) { throw 'Selecting another game must show it' }
    & $hoverTo $two; & $hoverTo $null; $plugin.ShowGameOnDashboard($three); if (& $keeps) { throw 'Clicking the selected game again must show it' }
    if ($ext.GetMethod('KeepsHovered',$any).Invoke($null,@($false))) { throw 'Without keep last hovered nothing is kept' }
    # The owner's Home page: a Featured game widget on the dashboard default, with untouched settings.
    foreach ($g in $one,$two,$three) { [DashboardTestProxy]::FeaturedFixtureGames.Add($g) }
    $hero = $plugin.GetStartPageView('FeaturedGame',[guid]::NewGuid()); $hero.Settings.Source = 'DashboardDefault'; $hero.Settings.IncludeHidden = $true
    $plugin.ShowGameOnDashboard($one); Wait-Task ($hero.OnViewShownAsync()); if ($hero.FeaturedGame.Id -ne $one.Id) { throw 'The selected library game is not shown' }
    & $hoverTo $two; Wait-Task ($hero.OnViewShownAsync()); if ($hero.FeaturedGame.Id -ne $two.Id) { throw 'The hovered shelf game is not shown' }
    & $hoverTo $null; $until = [datetime]::UtcNow.AddMilliseconds(400); while ([datetime]::UtcNow -lt $until) { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle); Start-Sleep -Milliseconds 20 }
    Wait-Task ($hero.OnViewShownAsync()); if ($hero.FeaturedGame.Id -ne $two.Id) { throw "Leaving the shelf went back to the library selection: $($hero.FeaturedGame.Name)" }
    $plugin.ShowGameOnDashboard($three); Wait-Task ($hero.OnViewShownAsync()); if ($hero.FeaturedGame.Id -ne $three.Id) { throw 'A newly selected library game is not shown' }
    # Animations that never leave the interface thread idle must not hold back a page or shelf that is loading.
    $spin = @{ Until = [datetime]::UtcNow.AddSeconds(5); Frame = [Windows.Threading.DispatcherFrame]::new(); Watch = [Diagnostics.Stopwatch]::StartNew(); Pause = [LandingPage.Utils.DispatcherPause]::Breathe() }
    $spin.Draw = [Action]{ Start-Sleep -Milliseconds 5; if ($spin.Pause.IsCompleted -or [datetime]::UtcNow -gt $spin.Until) { $spin.Frame.Continue = $false } else { [void]$app.Dispatcher.BeginInvoke([Windows.Threading.DispatcherPriority]::Render,$spin.Draw) } }
    [void]$app.Dispatcher.BeginInvoke([Windows.Threading.DispatcherPriority]::Render,$spin.Draw); [Windows.Threading.Dispatcher]::PushFrame($spin.Frame)
    if (!$spin.Pause.IsCompleted) { throw 'Running animations hold back loading' }
    $recent = [LandingPage.Settings.AchievementWidgetSettings]::Create('RecentAchivements'); if ($recent.Limit -ne 50 -or $recent.PerGameLimit -ne 5) { throw 'Recent achievements should show 50 in total, 5 per game' }
    'PASS: widgets stay on the last hovered game until another game is selected; recent achievements default to 50 and 5 per game.'

    # ---- The debug log: written in order by a worker, complete after Flush.
    Set-Setting $saved 'EnableDashboardDiagnostics' $true
    $diagnostics = [LandingPage.LandingPageExtension].Assembly.GetType('LandingPage.ExtensionDiagnostics'); $static = [Reflection.BindingFlags]'Static,NonPublic'
    foreach ($i in 1..200) { [void]$diagnostics.GetMethod('Record',$static).Invoke($null,@($plugin,"step2518 line $i.")) }
    [void]$diagnostics.GetMethod('Flush',$static).Invoke($null,$null)
    $lines = @(Get-Content ($diagnostics.GetMethod('GetPath',$static).Invoke($null,@($plugin))) | Where-Object { $_ -match 'step2518 line (\d+)' } | ForEach-Object { [int]($_ -replace '.*step2518 line (\d+).*','$1') })
    if ($lines.Count -ne 200 -or $lines[0] -ne 1 -or $lines[199] -ne 200 -or (Compare-Object $lines (1..200) -SyncWindow 0)) { throw "The debug log lost or mixed lines: $($lines.Count)" }
    Set-Setting $saved 'EnableDashboardDiagnostics' $false
    'PASS: debug lines are written together, in order.'

    # ---- Step 26.2: topics of the debug log, menus, mouse and memory.
    Set-Setting $saved 'EnableDashboardDiagnostics' $true
    $topics = Get-Setting $saved 'DebugLog'; $wanted = $diagnostics.GetMethod('Wanted',$static)
    foreach ($case in @(@('Menus','Menu timing: x'),@('Menus','Shelf hover performance: x'),@('Memory','Memory: x'),@('Pages','Page picture: x'),@('Library','Shelf query worker: x'))) {
        if (!$wanted.Invoke($null,@($topics,$case[1]))) { throw "'$($case[1])' is not recorded although everything is on" }
        $topics.($case[0]) = $false; if ($wanted.Invoke($null,@($topics,$case[1]))) { throw "'$($case[1])' is recorded without its topic" }
        if (!$wanted.Invoke($null,@($topics,'ERROR | x'))) { throw 'Errors must always be recorded' }; $topics.($case[0]) = $true
    }
    $trace = [LandingPage.LandingPageExtension].Assembly.GetType('LandingPage.Utils.InteractionTrace')
    $menuWindow = [Windows.Window]::new(); $menuWindow.Width = 200; $menuWindow.Height = 200; $menuWindow.ShowActivated = $false; $target = [Windows.Controls.Border]::new(); $menuWindow.Content = $target
    [void]$trace.GetMethod('Hook',$static).Invoke($null,@($menuWindow)); $menuWindow.Show()
    $menu = [Windows.Controls.ContextMenu]::new(); $menu.PlacementTarget = $target; [void]$menu.Items.Add([Windows.Controls.MenuItem]::new())
    $menu.IsOpen = $true; $menuWindow.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ContextIdle); $menu.IsOpen = $false
    [void]$trace.GetMethod('Memory',$static).Invoke($null,@('test26')); [void]$trace.GetMethod('Unhook',$static).Invoke($null,$null); $menuWindow.Close()
    $file = $diagnostics.GetMethod('GetPath',$static).Invoke($null,@($plugin)); $until = [DateTime]::UtcNow.AddSeconds(10)
    do { Start-Sleep -Milliseconds 50; [void]$diagnostics.GetMethod('Flush',$static).Invoke($null,$null); $text = Get-Content $file -Raw } until (($text -match 'Memory: test26; working set \d+ MB' -and $text -match 'Menu timing: ContextMenu on Border, 1 items') -or [DateTime]::UtcNow -gt $until)
    if ($text -notmatch 'Memory: test26; working set \d+ MB') { throw 'The memory in use is not recorded' }
    if ($text -notmatch 'Menu timing: ContextMenu on Border, 1 items') { throw 'An opened menu is not recorded' }
    Set-Setting $saved 'EnableDashboardDiagnostics' $false
    'PASS: the debug log records only the chosen topics, always errors, and times menus and memory.'
'@
Invoke-Expression ($prefix + "`n" + $body + "`n" + $cleanup)
