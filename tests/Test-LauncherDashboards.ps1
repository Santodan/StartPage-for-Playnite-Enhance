# Run -STA. Step 25.13 launcher dashboards: the seven launcher layouts (Steam, Epic Games, GOG Galaxy, Xbox, PlayStation,
# Switch and Big Picture) with their themes, the Game library list widget (sections, filters, search, grouping, clicks, settings), the
# "Show it on the dashboard" click action, applying a launcher dashboard as new pages or as the whole dashboard, and
# Update this page from its starter. Reuses the in-memory fixture of Test-DashboardPages.
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$fixture = Get-Content (Join-Path $PSScriptRoot 'Test-DashboardPages.ps1') -Raw
$marker = '    $window.Show()'
$prefix = $fixture.Substring(0,$fixture.IndexOf($marker)+$marker.Length)
$launcherTestRoot = Split-Path $PSScriptRoot -Parent
$prefix = $prefix.Replace('$root = Split-Path $PSScriptRoot -Parent','$root = $launcherTestRoot')
$cleanup = $fixture.Substring($fixture.LastIndexOf('} finally {'))
$body = @'
    foreach($type in @([Windows.Controls.TextBox],[Windows.Controls.Expander],[Windows.Controls.CheckBox],[Windows.Controls.ComboBox],[Windows.Controls.Button],[Windows.Controls.ListBox],[Windows.Controls.ListBoxItem])) {
        if(!$app.Resources.Contains($type)) { $app.Resources.Add($type,[Windows.Style]::new($type)) }
    }
    function Flush-Layout { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle); $window.UpdateLayout() }
    function Pump-For($milliseconds) { $until = [datetime]::UtcNow.AddMilliseconds($milliseconds); do { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::Background); Start-Sleep -Milliseconds 10 } while([datetime]::UtcNow -lt $until) }
    $settings = $settingsModel.Settings
    # The fixture prefix creates this registry later in Test-DashboardPages; replacing a dashboard with shelves needs it.
    if(!$plugin.GetType().GetField('shelvesViewModels',$flags).GetValue($plugin)) { Set-Field $plugin 'shelvesViewModels' ([Collections.Generic.Dictionary[guid,LandingPage.ViewModels.ShelvesViewModel]]::new()) }

    # ---- the launcher layouts ----
    $launchers = @([LandingPage.Models.DashboardStarterTemplates]::CreateLaunchers($settings,$plugin.Id))
    if((@($launchers | ForEach-Object Key) -join ',') -ne 'launcher-steam,launcher-epic,launcher-gog,launcher-xbox,launcher-playstation,launcher-switch,launcher-big-picture') { throw 'The seven launcher dashboards are missing' }
    if(@([LandingPage.Models.DashboardStarterTemplates]::Create($settings,$plugin.Id)).Count -ne 11) { throw 'Launcher dashboards must not change the starter gallery' }
    foreach($launcher in $launchers) {
        $theme = @([LandingPage.Models.DashboardThemes]::Launchers | Where-Object { 'launcher-' + $_.Key -eq $launcher.Key })[0]
        $pages = @($launcher.Profile.Snapshot.Pages)
        if($pages.Count -lt 1 -or [string]::IsNullOrWhiteSpace($launcher.Name) -or $launcher.Description -notmatch '^Like|Two pages') { throw "Launcher $($launcher.Key) has no pages, name or description" }
        foreach($page in $pages) {
            if($page.ThemeKey -ne $theme.Key -or $page.StarterKey -ne $launcher.Key -or $page.AccentColor -ne $theme.Accent -or !$page.UseOwnTransition -or $page.Transition.Transition -ne $theme.Transition) { throw "Page $($page.Name) does not carry the $($theme.Name) theme" }
            $nodes = @($page.Layout.Enumerate() | Where-Object { $_.ViewProperties })
            foreach($node in $nodes) {
                $look = $node.ViewProperties.Appearance
                if($look.Enabled -and ($look.Background -ne $theme.Surface -or $look.HoverScale -ne 1 -or $look.HoverLift -ne 0)) { throw "A panel on $($page.Name) is not in the theme colors" }
                if($node.ViewProperties.ViewId -eq 'ToolbarWidget' -and ($node.ViewProperties.ToolbarSettings.ButtonStyle -ne $theme.ToolbarStyle -or $node.ViewProperties.ToolbarSettings.ButtonHover -ne 'None')) { throw "A toolbar on $($page.Name) is not themed" }
                if($node.ViewProperties.ViewId -eq 'GameShelves') {
                    $shelfSettings = $launcher.Profile.Snapshot.Shelves[$node.ViewProperties.InstanceId]
                    if($shelfSettings.ShelfAlignment -ne 'Stretch') { throw "Shelves on $($page.Name) must fill their allotted panel" }
                    foreach($shelf in $shelfSettings.ShelveProperties) {
                        if($shelf.HoverEffect -ne 'None' -or !$shelf.HoverGlow -or $shelf.HoverReserveSpace -or ($shelf.ClickAction -ne 'ShowOnDashboard' -and $shelf.ClickAction -ne 'Play') -or $shelf.DoubleClickAction -ne 'Play') { throw "A shelf on $($page.Name) is not set up like the launcher" }
                        if($shelf.UnlimitedGames -or $shelf.NumberOfGames -gt 200) { throw "A shelf on $($page.Name) loads too many games by default" }
                    }
                }
                if($node.ViewProperties.ViewId -eq 'DigitalClock' -and ($node.ViewProperties.ClockSettings.TimeSize -gt 32 -or $node.ViewProperties.ClockSettings.ShowDate)) { throw "The header clock on $($page.Name) is too large" }
            }
            if($theme.TintOpacity -gt 0 -and (!$page.Background.Appearance.TintEnabled -or $page.Background.Appearance.TintColor -ne $theme.Page)) { throw "Page $($page.Name) has no theme tint" }
        }
    }
    function Widgets($key) { @($launchers | Where-Object Key -eq $key)[0].Profile.Snapshot.Pages | ForEach-Object { $_.Layout.Enumerate() } | Where-Object { $_.ViewProperties } | ForEach-Object { $_.ViewProperties } }
    $bigPicture = @($launchers | Where-Object Key -eq 'launcher-big-picture')[0]
    $bigPictureHero = @(Widgets 'launcher-big-picture' | Where-Object ViewId -eq 'FeaturedGame')[0].FeaturedGameSettings
    if($bigPicture.Profile.Snapshot.Pages.Count -ne 2 -or $bigPictureHero.TitleSize -lt 40 -or $bigPictureHero.ButtonFontSize -lt 20 -or !$bigPictureHero.ShowPlayButton -or @($bigPicture.Profile.Snapshot.Pages | Where-Object UseGlobalBackground).Count) { throw 'Big Picture needs its own background, library page and large featured game controls' }
    $steam = @(Widgets 'launcher-steam')
    if(@($steam | Where-Object ViewId -eq 'GameLibraryList').Count -ne 2 -or @($steam | Where-Object { $_.ViewId -eq 'FeaturedGame' -and $_.FeaturedGameSettings.Source -eq 'SelectedGame' }).Count -ne 1 -or @($steam | Where-Object { $_.ViewId -like 'GameDetail*' -and $_.GameDetailSettings.Source -eq 'SelectedGame' }).Count -lt 5) { throw 'The Steam style pages lack the library list, the selected game header or the game page' }
    if(@(Widgets 'launcher-gog' | Where-Object { $_.ViewId -eq 'GameLibraryList' -and $_.GameLibraryListSettings.Grouping -eq 'Source' }).Count -ne 1) { throw 'GOG Galaxy style must group the list by library' }
    if(@(Widgets 'launcher-xbox' | Where-Object { $_.ViewId -eq 'GameLibraryList' -and $_.GameLibraryListSettings.Filter -eq 'Installed' }).Count -ne 1) { throw 'Xbox style must list installed games' }
    $ps = @($launchers | Where-Object Key -eq 'launcher-playstation')[0]; if($ps.Profile.Snapshot.Pages[0].Background.Appearance -eq $null -or $ps.Profile.Snapshot.Pages[0].Background.Source -ne 'LastHovered') { throw 'PlayStation style must show the hovered game as the background' }
    $switch = @($launchers | Where-Object Key -eq 'launcher-switch')[0]; $switchShelf = @($switch.Profile.Snapshot.Shelves.Values)[0].ShelveProperties[0]
    if(!$switchShelf.UseCustomAspectRatio -or $switchShelf.CoverAspectRatio -ne 1 -or $switchShelf.CoverWidth -lt 200) { throw 'Switch style must use large square tiles' }
    $switchPage = $switch.Profile.Snapshot.Pages[0]
    if($switchPage.UseGlobalBackground -or !$switchPage.Background.Appearance.UseBaseColor -or $switchPage.Background.Appearance.BaseColor -ne '#24282E' -or $switchPage.Background.Appearance.ImageOpacity -le 0 -or $switchPage.Background.Source -ne 'LastHovered') { throw 'Switch must have its own dark background with subdued game artwork' }
    if($switchShelf.GroupBy -ne 'None' -or $switchShelf.ShowGroupHeaders -or !$switchShelf.HoverGlow) { throw 'Switch tiles must form an uninterrupted highlighted row' }
    $switchWidgets = @(Widgets 'launcher-switch')
    if(@($switchWidgets | Where-Object { $_.Appearance.Enabled -and ($_.Appearance.BackgroundOpacity -ne 0 -or $_.Appearance.BorderWidth -ne 0 -or $_.Appearance.Shadow) }).Count) { throw 'Switch content panels cover the background' }
    $switchToolbars = @($switchWidgets | Where-Object ViewId -eq 'ToolbarWidget' | ForEach-Object ToolbarSettings)
    if($switchToolbars.Count -ne 2 -or @($switchToolbars | Where-Object { !$_.KeepOwnToolbar }).Count -or $switchToolbars[0].Items.Count -ne 1 -or $switchToolbars[1].Groups[0].Alignment -ne 'Center' -or $switchToolbars[1].ButtonHeight -lt 72 -or @($switchToolbars[1].Items | Where-Object { $_.Label.Length -gt 10 }).Count) { throw 'Switch must use compact navigation and centered, readable controls independently of the shared toolbar' }
    $oldSwitch = [LandingPage.Models.DashboardProfiles]::Clone($switch.Profile.Snapshot)
    $oldSwitch.Pages[0].UseGlobalBackground = $true; $oldSwitch.Pages[0].AccentColor = '#00A6C8'
    $replaced = 0; $added = 0; $removed = 0
    $updatedSwitch = [LandingPage.ViewModels.StartPageViewModel]::MergeStarterPages($oldSwitch,$switch,[ref]$replaced,[ref]$added,[ref]$removed)
    if($replaced -ne 1 -or $updatedSwitch.Pages[0].UseGlobalBackground -or $updatedSwitch.Pages[0].Background.Appearance.BaseColor -ne '#24282E') { throw 'Updating the legacy Switch starter must adopt its new background' }
    $oldSwitch.Pages[0].UseGlobalBackground = $false; $oldSwitch.Pages[0].Background.Appearance.BaseColor = '#112233'
    $updatedSwitch = [LandingPage.ViewModels.StartPageViewModel]::MergeStarterPages($oldSwitch,$switch,[ref]$replaced,[ref]$added,[ref]$removed)
    if($updatedSwitch.Pages[0].Background.Appearance.BaseColor -ne '#112233') { throw 'Updating the Switch starter overwrote a custom page background' }
    'PASS: Switch has a dark independent background, transparent content panels, ungrouped highlighted tiles and centered controls; updating the legacy layout adopts the background while preserving custom ones.'
    $copy = [LandingPage.Models.DashboardProfiles]::Import([LandingPage.Models.DashboardProfiles]::Export(@($launchers | Where-Object Key -eq 'launcher-gog')[0].Profile))
    if(@($copy.Snapshot.Pages[0].Layout.Enumerate() | Where-Object { $_.ViewProperties -and $_.ViewProperties.ViewId -eq 'GameLibraryList' -and $_.ViewProperties.GameLibraryListSettings.Grouping -eq 'Source' }).Count -ne 1 -or $copy.Snapshot.Pages[0].ThemeKey -ne 'gog') { throw 'A launcher dashboard does not survive export and import' }
    'PASS: seven launcher dashboards (Steam, Epic Games, GOG Galaxy, Xbox, PlayStation, Switch and Big Picture) place the right widgets, carry their theme on every panel, toolbar, shelf, transition, tint and accent, stay out of the starter gallery and survive export/import.'

    foreach($key in @('launcher-playstation','launcher-switch')) {
        $previews = @(Widgets $key | Where-Object ViewId -like 'GameDetail*' | ForEach-Object GameDetailSettings)
        if(!$previews.Count -or @($previews | Where-Object { $_.Source -ne 'HoveredGame' -or !$_.KeepLastHoveredGame -or $_.HoverDelayMilliseconds -ne 250 }).Count) { throw "$key previews must keep the last hovered game and wait for the pointer to settle" }
    }
    'PASS: launcher panels, buttons and game tiles keep their hit areas fixed; PlayStation and Switch previews retain the hovered game when the pointer leaves.'

    # A quick pass across several covers should load only the final hovered background.
    $hoverSettings = [Runtime.Serialization.FormatterServices]::GetUninitializedObject([LandingPage.LandingPageSettingsViewModel])
    $hoverSettings.Settings = [LandingPage.LandingPageSettings]::new()
    Set-Setting $hoverSettings.Settings 'BackgroundImageSource' ([LandingPage.BackgroundImageSource]::LastHovered)
    Set-Setting $hoverSettings.Settings 'ShowCurrentlyPlayedBackground' $false
    $hoverBackground = [Runtime.Serialization.FormatterServices]::GetUninitializedObject([LandingPage.ViewModels.BackgroundViewModel])
    $hoverBackground.Settings = $hoverSettings
    Set-Field $hoverBackground 'playniteAPI' $api; Set-Field $hoverBackground 'plugin' $plugin
    Set-Field $hoverBackground 'backgroundImageQueue' ([Collections.ObjectModel.ObservableCollection[LandingPage.ViewModels.BackgroundQueueItem]]::new())
    $hoverBackground.BackgroundImagePath = [uri]('file:///' + $tempRoot.Replace('\','/') + '/initial.png')
    foreach($name in @('one','two','three')) {
        $hoverGame = [Playnite.SDK.Models.Game]::new($name)
        $hoverGame.BackgroundImage = 'file:///' + $tempRoot.Replace('\','/') + '/' + $name + '.png'
        $hoverBackground.LastHoveredGame = $hoverGame
    }
    if($hoverBackground.BackgroundImageQueue.Count -ne 1 -or !$hoverBackground.BackgroundImagePath.AbsoluteUri.EndsWith('initial.png')) { throw 'Rapid hover loaded intermediate backgrounds' }
    Pump-For 500
    if($hoverBackground.BackgroundImageQueue.Count -ne 2 -or !$hoverBackground.BackgroundImagePath.AbsoluteUri.EndsWith('three.png')) { throw 'The background did not settle on the last hovered game' }
    $hoverBackground.Unsubscribe()
    'PASS: rapid hover queues only the final game background.'
    # The cover grids use a non-virtualized wrap panel. Check the actual selection window with a large library,
    # including a serialized profile and a user changing its limit.
    $largeLibrary = [Playnite.SDK.Models.Game[]]@(1..850 | ForEach-Object { [Playnite.SDK.Models.Game]::new("Game $_") })
    foreach($key in @('launcher-epic','launcher-gog')) {
        $profile = @($launchers | Where-Object Key -eq $key)[0].Profile
        $roundTrip = [LandingPage.Models.DashboardProfiles]::Import([LandingPage.Models.DashboardProfiles]::Export($profile))
        $grid = @($roundTrip.Snapshot.Shelves.Values | ForEach-Object ShelveProperties | Where-Object DisplayStyle -eq 'CoverGrid')
        if($grid.Count -ne 1 -or $grid[0].NumberOfGames -ne 200 -or $grid[0].UnlimitedGames) { throw "$key must limit its library grid to 200 games" }
        if(@([LandingPage.Models.ShelfFilterRules]::SelectWindow($largeLibrary,$grid[0],0)).Count -ne 200) { throw "$key selects too many games" }
        $grid[0].NumberOfGames = 250
        if(@([LandingPage.Models.ShelfFilterRules]::SelectWindow($largeLibrary,$grid[0],0)).Count -ne 250) { throw "$key ignores the user's shelf limit" }
    }
    'PASS: Epic and GOG limit cover grids to 200 games from an 850-game library, including after exporting and importing the dashboard; the limit is editable.'

    # Verify the actual grid allocations at a compact desktop viewport and a 2080p-height viewport.
    # Use WPF Grid measurement with the same fixed/star sizes and gaps as GridNodeViewModel.
    function Assert-PanelSpace($node, [double]$width, [double]$height, $pageName) {
        if($node.ViewProperties) {
            $id = $node.ViewProperties.ViewId
            $minimumHeight = switch -Wildcard ($id) {
                'ToolbarWidget' { 60 }
                'DigitalClock' { 60 }
                'GameDetailActions' { 100 }
                'GameDetailTitle' { 100 }
                'GameDetailActivity' { 150 }
                'LibraryStatistics' { 190 }
                'FeaturedGame' { 270 }
                'GameShelves' { 200 }
                default { 140 }
            }
            if($width -lt 160 -or $height -lt $minimumHeight) { throw "$pageName has an undersized $id panel: ${width}x${height}" }
            return
        }
        $horizontal = $node.Orientation -eq 'Horizontal'
        $grid = [Windows.Controls.Grid]::new()
        for($i = 0; $i -lt $node.Children.Count; $i++) {
            if($horizontal) {
                $definition = [Windows.Controls.ColumnDefinition]::new(); $definition.Width = $node.Children[$i].Size
                $grid.ColumnDefinitions.Add($definition)
                if($i -lt $node.Children.Count - 1) { $gap = [Windows.Controls.ColumnDefinition]::new(); $gap.Width = [Windows.GridLength]::new(5); $grid.ColumnDefinitions.Add($gap) }
            } else {
                $definition = [Windows.Controls.RowDefinition]::new(); $definition.Height = $node.Children[$i].Size
                $grid.RowDefinitions.Add($definition)
                if($i -lt $node.Children.Count - 1) { $gap = [Windows.Controls.RowDefinition]::new(); $gap.Height = [Windows.GridLength]::new(5); $grid.RowDefinitions.Add($gap) }
            }
        }
        $grid.Measure([Windows.Size]::new($width,$height))
        $grid.Arrange([Windows.Rect]::new(0,0,$width,$height))
        for($i = 0; $i -lt $node.Children.Count; $i++) {
            if($horizontal) { Assert-PanelSpace $node.Children[$i] $grid.ColumnDefinitions[2*$i].ActualWidth $height $pageName }
            else { Assert-PanelSpace $node.Children[$i] $width $grid.RowDefinitions[2*$i].ActualHeight $pageName }
        }
    }
    foreach($launcher in $launchers) {
        foreach($page in $launcher.Profile.Snapshot.Pages) {
            Assert-PanelSpace $page.Layout 1700 900 $page.Name
            Assert-PanelSpace $page.Layout 3400 2080 $page.Name
        }
    }
    'PASS: every launcher panel has room at both desktop and 2080p-height dashboard viewports.'

    # ---- Show it on the dashboard ----
    if([int][LandingPage.Models.GameClickAction]::ShowOnDashboard -ne 3) { throw 'The new click action must be appended' }
    $selectedProperty = [LandingPage.LandingPageExtension].GetProperty('FeaturedSelectedGame',$flags)
    $games = @(); foreach($spec in @(@('Alpha',$true,$true,3),@('beta',$false,$false,1),@('Celeste',$true,$false,0),@('Doom',$true,$true,5),@('2048',$false,$false,2))) {
        $game = [Playnite.SDK.Models.Game]::new($spec[0]); $game.IsInstalled = $spec[1]; $game.Favorite = $spec[2]; $game.Playtime = [uint64](3600 * $spec[3]); if($spec[3] -gt 0) { $game.LastActivity = [datetime]::Now.AddDays(-$spec[3]) }; $games += $game }
    $plugin.ShowGameOnDashboard($games[2])
    if($selectedProperty.GetValue($plugin).Id -ne $games[2].Id ) { throw 'Show it on the dashboard does not select the game for the game widgets' }
    $model = [LandingPage.Models.GameModel]::new($games[0]); if(!$model.Execute([LandingPage.Models.GameClickAction]::ShowOnDashboard) -or $selectedProperty.GetValue($plugin).Id -ne $games[0].Id) { throw 'A shelf click with Show it on the dashboard does not select the game' }
    'PASS: Show it on the dashboard (appended click action) makes the game the dashboard selection for shelves and the plugin.'

    # ---- the Game library list widget ----
    $old = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"ViewId":"GameLibraryList"}',[LandingPage.Models.Layout.ViewProperties])
    $defaults = $old.GameLibraryListSettings
    if($defaults.Filter -ne 'All' -or !$defaults.ShowSearch -or !$defaults.ShowFavorites -or $defaults.RecentCount -ne 5 -or $defaults.ClickAction -ne 'ShowOnDashboard' -or $defaults.DoubleClickAction -ne 'Play') { throw 'The Game library list defaults are wrong' }
    $defaults.RowHeight = 999; $defaults.RecentCount = -4; if($defaults.RowHeight -ne 80 -or $defaults.RecentCount -ne 0) { throw 'Game library list values are not limited' }
    $defaults.Grouping = [LandingPage.Settings.LibraryListGrouping]::Platform; $round = [LandingPage.Models.DashboardProfiles]::Clone($old); if($round.GameLibraryListSettings.Grouping -ne 'Platform') { throw 'Game library list settings do not round-trip' }
    $list = [LandingPage.Views.GameLibraryListView]::new(); $list.Settings = [LandingPage.Settings.GameLibraryListSettings]::new(); $list.GamesSource = [Func[Collections.Generic.IEnumerable[Playnite.SDK.Models.Game]]]{ ,[Playnite.SDK.Models.Game[]]$games }; $list.IconPath = [Func[Playnite.SDK.Models.Game,string]]{ param($g) $null }
    $script:actions = @(); $list.RunAction = [Action[Playnite.SDK.Models.Game,LandingPage.Models.GameClickAction]]{ param($g,$a) $script:actions += ($a.ToString() + ':' + $g.Name) }
    $host2 = [Windows.Controls.Border]::new(); $host2.Width = 300; $host2.Height = 500; $host2.Child = $list; [void]$view.Content.Children.Add($host2); Flush-Layout
    function Texts { @($list.Rows | ForEach-Object { if($_.IsHeader) { '#' + $_.Text } else { $_.Text } }) -join '|' }
    $list.Rebuild()
    if((Texts) -ne '#Favorites (2)|Alpha|Doom|#Recent (4)|beta|2048|Alpha|Doom|#All games (5)|2048|Alpha|beta|Celeste|Doom') { throw ('Sections are wrong: ' + (Texts)) }
    if(@($list.Rows | Where-Object { !$_.IsHeader -and $_.Game.Name -eq 'beta' })[0].TextOpacity -ge 1) { throw 'Games that are not installed are not dimmed' }
    $list.Settings.Filter = [LandingPage.Settings.LibraryListFilter]::Installed; $list.Settings.ShowFavorites = $false; $list.Settings.RecentCount = 0; $list.Rebuild()
    if((Texts) -ne '#Installed (3)|Alpha|Celeste|Doom') { throw ('The Installed filter is wrong: ' + (Texts)) }
    $list.Settings.Filter = [LandingPage.Settings.LibraryListFilter]::All; $list.Settings.Grouping = [LandingPage.Settings.LibraryListGrouping]::FirstLetter; $list.Rebuild()
    if((Texts) -ne '## (1)|2048|#A (1)|Alpha|#B (1)|beta|#C (1)|Celeste|#D (1)|Doom') { throw ('Grouping by letter is wrong: ' + (Texts)) }
    $list.Settings.Grouping = [LandingPage.Settings.LibraryListGrouping]::None; $list.Settings.Sort = [LandingPage.Settings.LibraryListSort]::Playtime; $list.Settings.ShowPlaytime = $true; $list.Rebuild()
    if((Texts) -ne '#All games (5)|Doom|Alpha|2048|beta|Celeste' -or $list.Rows[1].Detail -ne '5 h') { throw ('Sorting by time played is wrong: ' + (Texts)) }
    $list.SearchBox.Text = 'E'; $list.Rebuild()
    if((Texts) -ne '#Results (2)|beta|Celeste') { throw ('Search is wrong: ' + (Texts)) }
    $list.SearchBox.Text = ''; $list.Rebuild()
    $list.List.SelectedItem = $list.Rows[3]; Flush-Layout
    if($script:actions[-1] -ne 'ShowOnDashboard:2048') { throw ('Selecting a game does not show it on the dashboard: actions=' + ($script:actions -join ',') + ' selected=' + $list.List.SelectedItem.Text + ' items=' + $list.List.Items.Count + ' click=' + $list.Settings.ClickAction) }
    $count = $script:actions.Count; $list.MarkSelected($games[3]); if($script:actions.Count -ne $count -or $list.List.SelectedItem.Game.Name -ne 'Doom') { throw 'A game chosen elsewhere is not marked, or ran the click action' }
    $list.Settings.ClickAction = [LandingPage.Models.GameClickAction]::Play; $count = $script:actions.Count; $list.List.SelectedItem = $list.Rows[4]; if($script:actions.Count -ne $count) { throw 'Play must wait for a click, not the selection' }
    [void]$view.Content.Children.Remove($host2)
    'PASS: the Game library list widget: defaults and limits, round-trip, Favorites/Recent/All sections, dimmed uninstalled games, filters, grouping, sorting with time played, search, selection shows the game, and the dashboard selection is marked.'

    # ---- applying a launcher dashboard ----
    $pagesBefore = $vm.Pages.Count; $profilesBefore = $vm.Profiles.Count
    $steamTemplate = @($vm.LauncherDashboards | Where-Object Key -eq 'launcher-steam')[0]
    $task = $vm.ApplyDashboardLayoutAsync($steamTemplate,$true); Wait-Task $task
    if(!$task.Result -or $vm.Pages.Count -ne $pagesBefore + 2 -or $vm.SelectedPage.Name -ne 'Steam: Library' -or $vm.SelectedPage.ThemeKey -ne 'steam' -or $vm.Profiles.Count -le $profilesBefore) { throw ('Adding the Steam style pages failed: pages ' + $pagesBefore + '->' + $vm.Pages.Count + ' selected=' + $vm.SelectedPage.Name + ' theme=' + $vm.SelectedPage.ThemeKey + ' profiles ' + $profilesBefore + '->' + $vm.Profiles.Count + ' names=' + (($vm.Pages | ForEach-Object Name) -join ';')) }
    if($vm.StarterForPage($vm.SelectedPage).Key -ne 'launcher-steam' -or $vm.CurrentPageThemeName -ne 'Steam style') { throw 'A launcher page does not find its launcher dashboard' }
    $task = $vm.UpdateCurrentStarterAsync(); Wait-Task $task; if(!$task.Result) { throw ('Update this page from its starter fails on a launcher page: ' + $vm.ProfileStatus) }
    $switchTemplate = @($vm.LauncherDashboards | Where-Object Key -eq 'launcher-switch')[0]
    Set-Setting $settingsModel.Settings 'EnableGlobalBackground' $true
    $pagesBefore = $vm.Pages.Count
    $task = $vm.ApplyDashboardLayoutAsync($switchTemplate,$true); Wait-Task $task
    if(!$task.Result -or $vm.Pages.Count -ne $pagesBefore + 1 -or $vm.SelectedPage.Name -ne 'Switch: HOME' -or $vm.SelectedPage.UseGlobalBackground -or (Get-Setting $settingsModel.Settings 'BackgroundAppearance').BaseColor -ne '#24282E') { throw 'Adding Switch must activate its own dark background even with shared backgrounds enabled' }
    $task = $vm.ApplyDashboardLayoutAsync($switchTemplate,$false); Wait-Task $task
    if(!$task.Result -or $vm.Pages.Count -ne 1 -or $vm.SelectedPage.Name -ne 'Switch: HOME' -or $vm.SelectedPage.ThemeKey -ne 'switch') { throw ('Using a launcher dashboard as the whole dashboard failed: ' + $vm.LookStatus) }
    if((Get-Setting $settingsModel.Settings 'BackgroundAppearance').BaseColor -ne '#24282E' -or $vm.SelectedPage.UseGlobalBackground) { throw 'Switch background is not active after application' }
    $tabs = $view.FindName('ThemeTabs')
    if(@($tabs.Pages | ForEach-Object Header) -notcontains 'Dashboard layouts') { throw 'The Theme tab has no Dashboard layouts gallery' }
    $complete = @($view.FindName('CompleteDashboardList').Items | ForEach-Object Key)
    $individual = @($view.FindName('IndividualDashboardList').Items | ForEach-Object Key)
    $launcherKeys = @($view.FindName('LauncherDashboardList').Items | ForEach-Object Key)
    $expected = @($launchers | ForEach-Object Key) + @($vm.StarterProfiles | ForEach-Object Key)
    $entries = $complete + $launcherKeys + $individual
    if(($complete -join ',') -ne 'beginner,expert,library' -or ($launcherKeys -join ',') -ne (@($launchers | ForEach-Object Key) -join ',') -or $entries.Count -ne $expected.Count -or @($expected | Where-Object { $_ -notin $entries }).Count) { throw 'The gallery must show each launcher and starter in the right tab' }
    $layoutTabs = $view.FindName('DashboardLayoutTabs')
    if(($layoutTabs.Pages.Header -join ',') -ne 'Complete dashboards,Launcher layouts,Individual layouts') { throw 'The layout gallery needs three distinct tabs' }
    foreach($page in $layoutTabs.Pages) {
        $layoutTabs.ShowPage($page.Header)
        if(@($layoutTabs.Pages | Where-Object Visibility -eq 'Visible').Count -ne 1 -or $page.Visibility -ne 'Visible') { throw 'The gallery must show just the selected layout type' }
    }
    'PASS: a launcher dashboard adds its pages (opening the first) or becomes the whole dashboard, with a backup profile, its theme and Update this page from its starter; the Theme tab lists them.'
'@
Invoke-Expression ($prefix + "`n" + $body + "`n" + $cleanup)
