# Run -STA. Step 25.17 (owner request) global game filter: games left out in the extension settings (for example the tag NSFW)
# appear in no widget unless that widget ignores the filter. Settings (older configs, round-trip, not in profiles), the filter
# itself, lists, launcher, random game, shortcuts, extension widgets, shelves, statistics and game backgrounds, live changes, the
# option in a widget's settings and the editor on the settings page. Reuses the in-memory fixture of Test-DashboardPages.
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$fixture = Get-Content (Join-Path $PSScriptRoot 'Test-DashboardPages.ps1') -Raw
$marker = '    $window.Show()'
$prefix = $fixture.Substring(0,$fixture.IndexOf($marker)+$marker.Length)
$filterTestRoot = Split-Path $PSScriptRoot -Parent
$prefix = $prefix.Replace('$root = Split-Path $PSScriptRoot -Parent','$root = $filterTestRoot')
$cleanup = $fixture.Substring($fixture.LastIndexOf('} finally {'))
$body = @'
    foreach($type in @([Windows.Controls.TextBox],[Windows.Controls.Expander],[Windows.Controls.CheckBox],[Windows.Controls.ComboBox],[Windows.Controls.Button],[Windows.Controls.ListBox],[Windows.Controls.ListBoxItem])) {
        if(!$app.Resources.Contains($type)) { $app.Resources.Add($type,[Windows.Style]::new($type)) }
    }
    function Flush-Layout { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle); $window.UpdateLayout() }
    $static = [Reflection.BindingFlags]'Static,Public,NonPublic'
    $filterType = [LandingPage.LandingPageExtension].Assembly.GetType('LandingPage.DashboardGameFilter')
    function Set-Global($value) { [void]$filterType.GetMethod('SetGlobal',$static).Invoke($null,@($value)) }
    function Passes($game,$ignore) { $filterType.GetMethod('Matches',$static,$null,[type[]]@([Playnite.SDK.Models.Game],[bool]),$null).Invoke($null,@($game,$ignore)) }
    $settings = $settingsModel.Settings
    $nsfw = [guid]::NewGuid()
    $games = @(foreach($name in 'Alpha','Beta','Naughty','Delta') { $game = [Playnite.SDK.Models.Game]::new($name); $game.TagIds = [Collections.Generic.List[guid]]::new(); $game.Playtime = 3600; $game.BackgroundImage = "C:/art/$name.png"; $game.LastActivity = [datetime]::Now.AddDays(-5); $game })
    $naughty = $games[2]; $naughty.TagIds.Add($nsfw); $naughty.LastActivity = [datetime]::Now; $naughty.Playtime = 999999
    [DashboardTestProxy]::FeaturedFixtureGames.Clear(); $games | ForEach-Object { [DashboardTestProxy]::FeaturedFixtureGames.Add($_) }; $plugin.SharedLibrary.Invalidate()

    # ---- settings ----
    $older = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"BlurAmount":3}',[LandingPage.LandingPageSettings])
    if(!(Get-Setting $older 'GlobalGameFilter').IsEmpty) { throw 'Older settings must load without a global filter' }
    (Get-Setting $older 'GlobalGameFilter').Set('Tags',$true,$nsfw,$true)
    $round = [Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($older),[LandingPage.LandingPageSettings])
    if(!(Get-Setting $round 'GlobalGameFilter').Get('Tags',$true).Contains($nsfw)) { throw 'The global filter does not round-trip' }
    $profileJson = [Newtonsoft.Json.JsonConvert]::SerializeObject([LandingPage.Models.DashboardProfiles]::Capture($settings,'p')); if($profileJson -match 'GlobalGameFilter"\s*:\s*\{') { throw 'The global filter travels with profiles' }
    $properties = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"ViewId":"GameLibraryList"}',[LandingPage.Models.Layout.ViewProperties])
    if($properties.IgnoreGlobalGameFilter -or !$properties.ShowsGames) { throw 'Older widgets must follow the global filter' }
    $properties.IgnoreGlobalGameFilter = $true
    $json = [Newtonsoft.Json.JsonConvert]::SerializeObject($properties); if($json -match 'ShowsGames' -or ![Newtonsoft.Json.JsonConvert]::DeserializeObject($json,[LandingPage.Models.Layout.ViewProperties]).IgnoreGlobalGameFilter) { throw 'The widget choice does not round-trip' }
    [void]$properties.ResetWidgetSettings(); if($properties.IgnoreGlobalGameFilter) { throw 'Reset widget settings keeps ignoring the filter' }
    foreach($id in 'DigitalClock','NotesWidget','PageTabs','GameFilters') { $other = [LandingPage.Models.Layout.ViewProperties]::new(); $other.ViewId = $id; if($other.ShowsGames) { throw "$id shows no games" } }
    'PASS: older settings and widgets load unchanged, the filter and the widget choice round-trip, profiles do not carry the filter.'

    # ---- the filter ----
    $global = [LandingPage.Settings.GameListFilter]::new(); $global.Set('Tags',$true,$nsfw,$true)
    if(!(Passes $naughty $false)) { throw 'Nothing may be filtered without a global filter' }
    Set-Global $global
    if((Passes $naughty $false) -or !(Passes $naughty $true) -or !(Passes $games[0] $false)) { throw 'The global filter does not leave out the tagged game' }
    $global.Clear(); if(Passes $naughty $false) { throw 'Editing the settings changes the dashboard before saving' }
    Set-Global $global; if(!(Passes $naughty $false)) { throw 'Clearing the filter does not bring games back' }
    $global.Set('Tags',$true,$nsfw,$true)

    # ---- widgets on the dashboard ----
    $source = [Func[Collections.Generic.IEnumerable[Playnite.SDK.Models.Game]]]{ ,[Playnite.SDK.Models.Game[]]$games }
    function Attach($view,$viewId) { $p = [LandingPage.Models.Layout.ViewProperties]::new(); $p.ViewId = $viewId; [void]$filterType.GetMethod('Attach',$static).Invoke($null,@($view,$p)); $p }
    $launcher = [LandingPage.Views.LauncherView]::new('LauncherBrowser'); $launcher.Options = [LandingPage.Settings.LauncherSettings]::new(); $launcher.GamesSource = $source; $launcherChoice = Attach $launcher 'LauncherBrowser'
    $second = [LandingPage.Views.LauncherView]::new('LauncherBrowser'); $second.Options = [LandingPage.Settings.LauncherSettings]::new(); $second.GamesSource = $source; $secondChoice = Attach $second 'LauncherBrowser'; $secondChoice.IgnoreGlobalGameFilter = $true
    $follow = [LandingPage.Views.HowLongToBeatWidgetView]::new(); $follow.TimesSource = [Func[Playnite.SDK.Models.Game,LandingPage.Models.HltbTimeKind,LandingPage.Models.HltbTimes]]{ param($g,$k) $null }
    $follow.SelectedGame = [Func[Playnite.SDK.Models.Game]]{ $naughty }; $follow.HoveredGame = [Func[bool,Playnite.SDK.Models.Game]]{ param($keep) $null }; $followChoice = Attach $follow 'HowLongToBeatTimes'
    $shortcuts = [LandingPage.Views.ShortcutWidgetView]::new(); $shortcutChoice = Attach $shortcuts 'ShortcutWidget'
    foreach($widget in $launcher,$second,$follow,$shortcuts) { [void]$view.Content.Children.Add($widget) }
    Flush-Layout
    $tiles = $launcher.FindName('Games'); $secondTiles = $second.FindName('Games')
    if($tiles.Items.Count -ne 4 -or $secondTiles.Items.Count -ne 4) { throw "Test setup: launcher tiles $($tiles.Items.Count) and $($secondTiles.Items.Count)" }
    Set-Global $global; Flush-Layout
    if($tiles.Items.Count -ne 3 -or @($tiles.Items | Where-Object { $_.Game.Id -eq $naughty.Id }).Count) { throw 'An excluded game stays in a widget' }
    if($secondTiles.Items.Count -ne 4) { throw 'A widget that ignores the filter lost a game' }
    if($follow.Game) { throw 'A widget following the selected game shows an excluded game' }
    $launcherChoice.IgnoreGlobalGameFilter = $true; $followChoice.IgnoreGlobalGameFilter = $true; Flush-Layout
    if($tiles.Items.Count -ne 4 -or !$follow.Game -or $follow.Game.Id -ne $naughty.Id) { throw 'Ignoring the filter does not show the games at once' }
    $launcherChoice.IgnoreGlobalGameFilter = $false; $followChoice.IgnoreGlobalGameFilter = $false; Flush-Layout
    if($tiles.Items.Count -ne 3 -or $follow.Game) { throw 'Following the filter again does not hide the games' }
    # The tag is added to a game: only that needs a refresh.
    $before = [Playnite.SDK.Models.Game]::new('x'); $after = [Playnite.SDK.Models.Game]::new('x'); $after.TagIds = [Collections.Generic.List[guid]]::new(); $after.TagIds.Add($nsfw)
    $changes = $filterType.GetMethod('ChangesGlobal',$static)
    if(!$changes.Invoke($null,@(,[Playnite.SDK.ItemUpdatedEventArgs[Playnite.SDK.Models.Game]]::new($before,$after).UpdatedItems)) -or $changes.Invoke($null,@(,[Playnite.SDK.ItemUpdatedEventArgs[Playnite.SDK.Models.Game]]::new($before,$before).UpdatedItems))) { throw 'A game that gets the excluded tag is not noticed' }
    foreach($widget in $launcher,$second,$follow,$shortcuts) { [void]$view.Content.Children.Remove($widget) }
    'PASS: excluded games leave lists and game widgets at once, a widget that ignores the filter keeps them, and both follow live changes.'

    # ---- shelves, statistics, last played, fallback ----
    $rules = [LandingPage.Models.ShelveProperties]::new(); $rules.NumberOfGames = 10
    $shelf = [LandingPage.ViewModels.ShelveViewModel]::new($rules,[LandingPage.Settings.ShelvesSettings]::new(),$null,$null,$null)
    $getGames = $shelf.GetType().GetMethod('GetGames',$flags); $library = [Playnite.SDK.Models.Game[]]$games
    if(@($getGames.Invoke($shelf,@($rules,$library,$null))).Count -ne 3) { throw 'A shelf shows an excluded game' }
    $shelves = [Runtime.Serialization.FormatterServices]::GetUninitializedObject([LandingPage.ViewModels.ShelvesViewModel]); $shelves.IgnoreGlobalGameFilter = $true
    $shelf.GetType().GetProperty('ParentViewModel',$flags).SetValue($shelf,$shelves); if(@($getGames.Invoke($shelf,@($rules,$library,$null))).Count -ne 4) { throw 'A shelf widget cannot ignore the filter' }
    $index = [LandingPage.Models.LibraryStatisticsIndex]::new(); $games | ForEach-Object { $index.Update($_) }; $stats = [LandingPage.Settings.LibraryStatisticsSettings]::new()
    if($index.Calculate($stats,$null,$null,$false).Total -ne 3 -or $index.Calculate($stats,$null,$null,$true).Total -ne 4 -or $index.Calculate($stats,$null,$null,$false).Total -ne 3) { throw 'Statistics count excluded games (or mix up cached results)' }
    if($index.IncludedGameIds($stats,$false).Contains($naughty.Id) -or !$index.IncludedGameIds($stats,$true).Contains($naughty.Id)) { throw 'Period statistics count excluded games' }
    $last = $filterType.GetMethod('LastPlayed',$static); $probe = [Windows.Controls.Border]::new()
    if($last.Invoke($null,@($probe)).Id -eq $naughty.Id) { throw 'Last played shows an excluded game' }
    $fallback = $plugin.GetType().GetMethod('GetPreviewFallback',$flags); $options = [LandingPage.Settings.FeaturedGameSettings]::new()
    for($i = 0; $i -lt 12; $i++) { Set-Field $plugin 'previewFallbackGames' $null; if($fallback.Invoke($plugin,@($options,$false)).Id -eq $naughty.Id) { throw 'The fallback game is an excluded game' } }
    'PASS: shelves, statistics, the last played game and the fallback game leave excluded games out, unless the widget ignores the filter.'

    # ---- game backgrounds ----
    $background = $vm.BackgroundViewModel
    Set-Setting $settings 'BackgroundImageUri' $null; Set-Setting $settings 'BackgroundImagePath' $null
    foreach($kind in 'LastPlayed','MostPlayed','LastAdded','Random') {
        Set-Setting $settings 'BackgroundImageSource' ([LandingPage.BackgroundImageSource]$kind); $background.UpdateBackgroundImagePath($true); Flush-Layout
        if(!$background.BackgroundSourceGame -or $background.BackgroundSourceGame.Game.Id -eq $naughty.Id) { throw "The $kind background shows an excluded game (or nothing)" }
    }
    Set-Global $null; Set-Setting $settings 'BackgroundImageSource' ([LandingPage.BackgroundImageSource]::LastPlayed); $background.UpdateBackgroundImagePath($true); Flush-Layout
    if($background.BackgroundSourceGame.Game.Id -ne $naughty.Id) { throw 'Test setup: the last played background is another game' }
    Set-Global $global; $background.UpdateBackgroundImagePath($false); Flush-Layout
    if($background.BackgroundSourceGame.Game.Id -eq $naughty.Id) { throw 'The background keeps showing a game that was just excluded' }
    'PASS: game backgrounds leave excluded games out and replace a picture that is no longer allowed.'

    # ---- the editors ----
    $editor = [LandingPage.Views.Settings.GameListFilterEditor]::new(); $editor.Category = 'Tags'; $editor.DataContext = $global
    $window.Content = $editor; Flush-Layout
    if($editor.FindName('ExcludeBox').Tag -ne 'Tags|Exclude' -or $editor.FindName('Summary').Text -notlike 'Tags: without*') { throw 'The filter editor does not open on tags with a summary' }
    $none = @($editor.FindName('IncludeBox').Items)[0]; $none.IsChecked = $true; if(!$global.Get('Tags',$false).Contains([guid]::Empty) -or $editor.FindName('Summary').Text -notmatch 'only \(None\); without') { throw 'Ticking an item does not change the filter and its summary' }
    $editor.FindName('FilterCategory').SelectedIndex = 1; if($editor.FindName('IncludeBox').Tag -ne 'Genres|Include') { throw 'The category does not switch the lists' }
    $editor.FindName('ClearFiltersButton').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent)); if(!$global.IsEmpty -or $editor.FindName('Summary').Visibility -ne 'Collapsed') { throw 'Clear filters does not clear every category' }
    $widgetEditor = [LandingPage.Views.PanelAppearanceView]::new(); $window.Content = $widgetEditor
    foreach($case in @(@('GameLibraryList','Visible'),@('GameShelves','Visible'),@('DigitalClock','Collapsed'))) {
        $node = [LandingPage.Models.Layout.GridNode]::new(); $node.ViewProperties = [LandingPage.Models.Layout.ViewProperties]::new(); $node.ViewProperties.ViewId = $case[0]
        $holder = [pscustomobject]@{ GridNode = $node }; $widgetEditor.FindName('GlobalFilterSection').DataContext = $holder; Flush-Layout
        if($widgetEditor.FindName('GlobalFilterSection').Visibility -ne $case[1]) { throw "Ignore the global game filter is $($widgetEditor.FindName('GlobalFilterSection').Visibility) for $($case[0])" }
    }
    'PASS: the shared filter editor (category, ticks, summary, clear) and the option in the settings of widgets that show games.'
    Set-Global $null
'@
Invoke-Expression ($prefix + "`n" + $body + "`n" + $cleanup)
