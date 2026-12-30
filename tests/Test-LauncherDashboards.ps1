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
    function Pump-Until([scriptblock]$done) { $limit = [datetime]::UtcNow.AddSeconds(10); while(!(& $done) -and [datetime]::UtcNow -lt $limit) { Pump-For 50 } } # a busy PC needs longer, a stuck widget still fails
    function Pump-For($milliseconds) { $until = [datetime]::UtcNow.AddMilliseconds($milliseconds); do { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::Background); Start-Sleep -Milliseconds 10 } while([datetime]::UtcNow -lt $until) }
    $settings = $settingsModel.Settings
    # The Cinema trailer asks for the running games once its delay is over (on a slow PC that is within this test).
    $plugin.GetType().GetField('<RunningGames>k__BackingField',$flags).SetValue($plugin,[Collections.Generic.List[Playnite.SDK.Models.Game]]::new())
    # The fixture prefix creates this registry later in Test-DashboardPages; replacing a dashboard with shelves needs it.
    if(!$plugin.GetType().GetField('shelvesViewModels',$flags).GetValue($plugin)) { Set-Field $plugin 'shelvesViewModels' ([Collections.Generic.Dictionary[guid,LandingPage.ViewModels.ShelvesViewModel]]::new()) }

    # ---- the launcher layouts ----
    $launchers = @([LandingPage.Models.DashboardStarterTemplates]::CreateLaunchers($settings,$plugin.Id))
    if((@($launchers | ForEach-Object Key) -join ',') -ne 'launcher-steam,launcher-epic,launcher-gog,launcher-xbox,launcher-playstation,launcher-switch,launcher-big-picture,launcher-console-home,launcher-cinema,launcher-vertical,launcher-gallery') { throw 'Launcher dashboards are missing' }
    if(@([LandingPage.Models.DashboardStarterTemplates]::Create($settings,$plugin.Id)).Count -ne 11) { throw 'Launcher dashboards must stay separate from the eleven starters' }
    foreach($launcher in $launchers) {
        $presetThemes = @{'launcher-console-home'='playstation';'launcher-cinema'='big-picture';'launcher-vertical'='gog';'launcher-gallery'='steam'}
        $theme = @([LandingPage.Models.DashboardThemes]::Launchers | Where-Object { 'launcher-' + $_.Key -eq $launcher.Key -or $_.Key -eq $presetThemes[$launcher.Key] })[0]
        $pages = @($launcher.Profile.Snapshot.Pages)
        if($pages.Count -lt 1 -or [string]::IsNullOrWhiteSpace($launcher.Name) -or [string]::IsNullOrWhiteSpace($launcher.Description)) { throw "Launcher $($launcher.Key) has no pages, name or description" }
        foreach($page in $pages) {
            if($page.ThemeKey -ne $theme.Key -or $page.StarterKey -ne $launcher.Key -or $page.AccentColor -ne $theme.Accent -or !$page.UseOwnTransition -or $page.Transition.Transition -ne $theme.Transition) { throw "Page $($page.Name) does not carry the $($theme.Name) theme" }
            $nodes = @($page.Layout.Enumerate() | Where-Object { $_.ViewProperties })
            if ($presetThemes.ContainsKey($launcher.Key)) {
                $savedHome = [LandingPage.Models.DashboardProfiles]::Clone($page)
                if (!$savedHome.HideCaption -or !$savedHome.AutoHideSidebar -or !$savedHome.ShowInputHints -or !$savedHome.CenterFocusedGame -or !$savedHome.EdgeToEdge -or @($nodes | Where-Object { $_.ViewProperties.ViewId -eq 'PageTabs' }).Count -ne 1) { throw 'Home layout lost page settings or editable page tabs' }
                if ($nodes.ViewProperties.ViewId -contains 'LauncherBrowser' -or $nodes.ViewProperties.ViewId -notcontains 'LauncherSpotlight' -or $nodes.ViewProperties.ViewId -notcontains 'GameFilters' -or $page.Layout.Children[2].BackgroundLayer -eq 'None') { throw "Missing editable layers on $($page.Name)" }
            }
            foreach($node in $nodes) {
                $look = $node.ViewProperties.Appearance
                if($look.Enabled -and ($look.Background -ne $theme.Surface -or $look.HoverScale -ne 1 -or $look.HoverLift -ne 0)) { throw "A panel on $($page.Name) is not in the theme colors" }
                if($node.ViewProperties.ViewId -eq 'ToolbarWidget' -and ($node.ViewProperties.ToolbarSettings.ButtonStyle -ne $theme.ToolbarStyle -or $node.ViewProperties.ToolbarSettings.ButtonHover -ne 'None')) { throw "A toolbar on $($page.Name) is not themed" }
                if($node.ViewProperties.ViewId -eq 'PageTabs' -and ($node.ViewProperties.PageTabsSettings.ButtonStyle -ne $theme.ToolbarStyle -or $node.ViewProperties.PageTabsSettings.ButtonColor -ne $theme.Surface)) { throw "Starter tab theme failed on $($page.Name)" }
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
    foreach($launcher in $launchers | Where-Object Key -in 'launcher-steam','launcher-epic','launcher-big-picture') {
        foreach($page in $launcher.Profile.Snapshot.Pages) {
            $tabs = @($page.Layout.Enumerate() | Where-Object { $_.ViewProperties.ViewId -eq 'PageTabs' })
            if($tabs.Count -ne 1 -or $tabs[0].ViewProperties.PageTabsSettings.Vertical -ne ($launcher.Key -eq 'launcher-epic')) { throw "Wrong page navigation on $($page.Name)" }
        }
    }
    $news = @(Widgets 'launcher-steam' | Where-Object ViewId -eq 'SteamNews')
    if($news.Count -ne 1 -or $news[0].SteamNewsSettings.Source -ne 'Selected' -or $news[0].SteamNewsSettings.Layout -ne 'List') { throw 'Steam news must follow the selected game' }
    $quick = @(Widgets 'launcher-epic' | Where-Object ViewId -eq 'GameLibraryList' | ForEach-Object GameLibraryListSettings)
    if($quick.Count -ne 2 -or @($quick | Where-Object { $_.Filter -ne 'Installed' -or $_.Sort -ne 'LastPlayed' -or $_.ClickAction -ne 'Play' }).Count) { throw 'Both Epic pages need Quick Launch' }
    if(@(Widgets 'launcher-gog' | Where-Object { $_.ViewId -eq 'GameDetailScores' -and $_.GameDetailSettings.Source -eq 'SelectedGame' }).Count -ne 1) { throw 'Missing GOG ratings' }
    if(@(Widgets 'launcher-xbox' | Where-Object { $_.ViewId -eq 'GameDetailSimilar' -and $_.GameDetailSettings.Source -eq 'HoveredOrSelectedGame' }).Count -ne 1) { throw 'Missing Xbox recommendations' }
    if(@(Widgets 'launcher-playstation' | Where-Object { $_.ViewId -eq 'GameLogo' -and $_.LogoSettings.Source -eq 'Hovered' -and $_.LogoSettings.Fallback -eq 'GameName' }).Count -ne 1) { throw 'Missing PlayStation logo or title fallback' }
    foreach($launcher in $launchers | Where-Object Key -in 'launcher-switch','launcher-big-picture','launcher-playstation') {
        foreach($page in $launcher.Profile.Snapshot.Pages) {
            if(!$page.ShowInputHints -or !$page.CenterFocusedGame -or !$page.EdgeToEdge) { throw "Missing controller layout on $($page.Name)" }
        }
    }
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
    # The background follows whatever happened last: pointing at a game or opening one on the dashboard. Only on a page with a list and no
    # shelves the selected game is "the game I point at" (owner report: the Game details background never changed).
    function New-ArtGame($name,$art = $true) { $game = [Playnite.SDK.Models.Game]::new($name); if($art) { $game.BackgroundImage = 'file:///' + $tempRoot.Replace('\','/') + '/' + $name + '.png' }; $game }
    function Shown-Art { [IO.Path]::GetFileNameWithoutExtension($hoverBackground.BackgroundImagePath.LocalPath) }
    function New-PageOf([string[]]$ids) { $root = [LandingPage.Models.Layout.GridNode]::new(); foreach($id in $ids) { $node = [LandingPage.Models.Layout.GridNode]::new(); $node.ViewProperties = [LandingPage.Models.Layout.ViewProperties]::new(); $node.ViewProperties.PluginId = $plugin.Id; $node.ViewProperties.ViewId = $id; $root.Children.Add($node) }; ,$root }
    $selectedField = $plugin.GetType().GetField('<FeaturedSelectedGame>k__BackingField',$flags); $selectedBefore = $selectedField.GetValue($plugin)
    $backgroundField = $plugin.GetType().GetField('backgroundViewModel',$flags); $backgroundBefore = $backgroundField.GetValue($plugin); $backgroundField.SetValue($plugin,$hoverBackground)
    Set-Setting $hoverSettings.Settings 'GridLayout' (New-PageOf 'GameShelves','GameLibraryList')
    $plugin.ShowGameOnDashboard((New-ArtGame 'opened')); Pump-For 500; if((Shown-Art) -ne 'opened') { throw "Opening a game on the dashboard left the background on $(Shown-Art)" }
    $hoverBackground.LastHoveredGame = New-ArtGame 'pointed'; Pump-For 500; if((Shown-Art) -ne 'pointed') { throw 'Pointing at a game after opening one must win' }
    $hoverBackground.LastSelectedGame = New-ArtGame 'library'; Pump-For 500; if((Shown-Art) -ne 'pointed') { throw "Selecting a game in Playnite's library must not move a hovered background" }
    $hoverBackground.LastHoveredGame = New-ArtGame 'plain' $false; Pump-For 500; if((Shown-Art) -ne 'pointed') { throw 'A game without a picture must keep the background' }
    Set-Setting $hoverSettings.Settings 'GridLayout' (New-PageOf 'GameLibraryList','GameDetailTitle')
    foreach($name in 'listA','listB','listC') { $plugin.ShowGameOnDashboard((New-ArtGame $name)) }
    if((Shown-Art) -ne 'pointed') { throw 'Going through a list loads every background' }
    Pump-For 500; if((Shown-Art) -ne 'listC') { throw "The background does not follow the list: $(Shown-Art)" }
    # Back on that page after pointing at something elsewhere, the page still shows its selected game.
    Set-Field $hoverBackground 'followedGame' (New-ArtGame 'elsewhere'); [void]$hoverBackground.GetType().GetMethod('RefreshPageBackground',$flags).Invoke($hoverBackground,@()); if((Shown-Art) -ne 'listC') { throw 'The page with the list opens with another background' }
    Set-Setting $hoverSettings.Settings 'GridLayout' (New-PageOf 'GameShelves'); [void]$hoverBackground.GetType().GetMethod('RefreshPageBackground',$flags).Invoke($hoverBackground,@()); if((Shown-Art) -ne 'elsewhere') { throw 'A page with shelves must keep the last game pointed at' }
    Set-Setting $hoverSettings.Settings 'BackgroundImageSource' ([LandingPage.BackgroundImageSource]::LastSelected)
    $plugin.ShowGameOnDashboard((New-ArtGame 'chosen')); Pump-For 100; if((Shown-Art) -ne 'chosen') { throw 'The selected-game background ignores games opened on the dashboard' }
    $backgroundField.SetValue($plugin,$backgroundBefore); $selectedField.SetValue($plugin,$selectedBefore)
    $hoverBackground.Unsubscribe()
    'PASS: rapid hover queues only the final game background, and it follows the game pointed at, opened on the dashboard or selected in a list.'
    # The launcher layouts start with a limited library grid (large grids are virtualized since 25.16). Check the actual selection window with a large library,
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
                'PageTabs' { 60 }
                'GameFilters' { 40 }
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
                if ($definition.Height.IsAuto -and $node.Children[$i].ViewProperties.ViewId -eq 'GameFilters') {
                    # Model a single dropdown row in this otherwise empty grid.
                    $definition.MinHeight = 40
                }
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

    foreach ($widgetId in 'LauncherBrowser','LauncherRail','LauncherSpotlight') {
        $catalogEntry = @($plugin.GetAvailableStartPageViews().Views | Where-Object ViewId -eq $widgetId)
        if ($catalogEntry.Count -ne 1 -or !$catalogEntry[0].AllowMultipleInstances) { throw "Missing widget $widgetId" }
        if ($plugin.GetStartPageView($widgetId,[guid]::NewGuid()) -isnot [LandingPage.Views.LauncherView]) { throw "Missing factory $widgetId" }
    }
    $browser = [LandingPage.Views.LauncherView]::new('LauncherBrowser')
    $browser.Options = [LandingPage.Settings.LauncherSettings]::new()
    $browser.GamesSource = [Func[Collections.Generic.IEnumerable[Playnite.SDK.Models.Game]]]{ ,[Playnite.SDK.Models.Game[]]$games }
    $spotlight = [LandingPage.Views.LauncherView]::new('LauncherSpotlight')
    $spotlight.Options = [LandingPage.Settings.LauncherSettings]::new()
    [void]$view.Content.Children.Add($browser)
    [void]$view.Content.Children.Add($spotlight)
    Flush-Layout
    $tiles = $browser.FindName('Games')
    foreach ($placement in 'Top','Left','Bottom','Grid') {
        $browser.Options.Layout = $placement
        $browser.Rebuild()
        Flush-Layout
        if ($tiles.Items.Count -ne 5 -or !$tiles.ItemContainerGenerator.ContainerFromIndex(0)) { throw "Missing launcher covers in $placement" }
    }
    $platform = [Playnite.SDK.Models.Platform]::new()
    $platform.Name = 'Test Console'
    [DashboardTestProxy]::FixturePlatforms.Add($platform)
    $games[3].PlatformIds = [Collections.Generic.List[guid]]::new()
    $games[3].PlatformIds.Add($platform.Id)
    $filters = $plugin.GetStartPageView('GameFilters',[guid]::NewGuid())
    $filters.GamesSource = $browser.GamesSource
    $filters.DataContext = [LandingPage.Settings.GameFilterSettings]::new()
    [void]$view.Content.Children.Add($filters)
    Flush-Layout
    if ($filters.ActualHeight -lt 40 -or $filters.Children[1].ToolTip -ne 'platforms') { throw 'Platform selector missing' }
    $filters.Children[0].SelectedIndex = 3
    Flush-Layout
    if ($tiles.Items.Count -ne 2) { throw 'Shared favorites failed' }
    $rules = [LandingPage.Models.ShelveProperties]::new()
    $rules.NumberOfGames = 2
    $shelfVm = [LandingPage.ViewModels.ShelveViewModel]::new($rules,[LandingPage.Settings.ShelvesSettings]::new(),$null,$null,$null)
    $getGames = $shelfVm.GetType().GetMethod('GetGames',$flags)
    $selection = $getGames.Invoke($shelfVm,@($rules,[Playnite.SDK.Models.Game[]]$games,$null))
    if (($selection.Name | Sort-Object) -join ',' -ne 'Alpha,Doom') { throw ('Shelf failed shared favorites ' + $selection.Name) }
    [DashboardTestProxy]::FeaturedFixtureGames.Add($games[3]); $plugin.SharedLibrary.Invalidate()
    $countBox = @($filters.Children | Where-Object { $_ -is [Windows.Controls.ComboBox] -and $_.IsEditable })[0]
    $countBox.SelectedItem = '1 game'
    Flush-Layout
    $selection = $getGames.Invoke($shelfVm,@($rules,[Playnite.SDK.Models.Game[]]$games,$null))
    if ($tiles.Items.Count -ne 1 -or $selection.Count -ne 1) { throw 'Count did not limit both favorites lists' }
    $filters.Children[0].SelectedIndex = 0
    $countBox.SelectedItem = '3 games'
    Flush-Layout
    $selection = $getGames.Invoke($shelfVm,@($rules,[Playnite.SDK.Models.Game[]]$games,$null))
    if ($tiles.Items.Count -ne 3 -or $selection.Count -ne 3 -or $rules.NumberOfGames -ne 2) { throw 'Game count must override a smaller shelf size without changing it' }
    $countBox.SelectedIndex = 0
    $filters.Children[0].SelectedIndex = 3
    $filters.Children[1].SelectedIndex = 1
    if ($tiles.Items.Count -ne 1 -or $browser.CurrentGame.Name -ne 'Doom' -or $spotlight.CurrentGame.Name -ne 'Doom') { throw "Platform filter items=$($filters.Children[1].Items.Count) games=$($tiles.Items.Count) browser=$($browser.CurrentGame.Name) spotlight=$($spotlight.CurrentGame.Name)" }
    $second = [LandingPage.Views.GameFilterView]::new()
    $second.GamesSource = $browser.GamesSource
    $second.DataContext = [LandingPage.Settings.GameFilterSettings]::new()
    [void]$view.Content.Children.Add($second)
    Flush-Layout
    $second.Children[0].SelectedIndex = 2
    if ($tiles.Items.Count -ne 0) { throw 'Two filter widgets must intersect' }
    $reset = @($second.Children | Where-Object { $_ -is [Windows.Controls.Button] })[0]
    $reset.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))
    if ($tiles.Items.Count -ne 1 -or $browser.CurrentGame.Name -ne 'Doom') { throw 'Reset affected other widget' }
    $searchGrid = @($second.Children | Where-Object { $_ -is [Windows.Controls.Grid] })[0]
    $searchGrid.Children[0].Text = 'Alpha'
    Pump-For 350
    if ($tiles.Items.Count -ne 0) { throw 'Name search did not intersect the shared platform filter' }
    $second.Visibility = 'Collapsed'
    Flush-Layout
    if ($tiles.Items.Count -ne 1) { throw 'Hidden search leaked into page' }
    [void]$view.Content.Children.Remove($second)
    [void][DashboardTestProxy]::FeaturedFixtureGames.Remove($games[3]); $plugin.SharedLibrary.Invalidate()
    $filters.Children[1].SelectedIndex = 0
    $filters.DataContext.ShowGames = $false
    if ($tiles.Items.Count -ne 5) { throw 'Disabled dropdown still filters' }
    $filters.DataContext.ShowGames = $true
    [void]$view.Content.Children.Remove($filters)
    Flush-Layout
    $tiles.SelectedIndex = 1
    Flush-Layout
    if ($browser.CurrentGame.Id -ne $tiles.SelectedItem.Game.Id -or $spotlight.CurrentGame.Id -ne $browser.CurrentGame.Id) { throw "Launcher spotlight lost game selection: tile=$($tiles.SelectedItem.Game.Name), browser=$($browser.CurrentGame.Name), spotlight=$($spotlight.CurrentGame.Name)" }
    $browser.Options.Filter = 'Favorites'
    $browser.Rebuild()
    if ($tiles.Items.Count -ne 2) { throw 'Launcher favorites failed' }
    $browser.FindName('Search').Text = 'doom'
    $browser.Rebuild()
    if ($tiles.Items.Count -ne 1 -or $spotlight.CurrentGame.Name -ne 'Doom') { throw 'Launcher search failed' }
    $browser.GetType().GetMethod('OpenDetails',$flags).Invoke($browser,@())
    Flush-Layout
    if (!$browser.FindName('Details').IsVisible -or $browser.FindName('BrowseSurface').IsVisible) { throw 'Launcher details did not replace the browser' }
    if (!$browser.GetType().GetMethod('CloseDetails',$flags).Invoke($browser,@()) -or $browser.CurrentGame.Name -ne 'Doom') { throw 'Launcher back lost selection' }
    [void]$view.Content.Children.Remove($spotlight)
    [void]$view.Content.Children.Remove($browser)
    'PASS: four launcher layouts, shared spotlight, filters and search.'

    $cinema = @($launchers | Where-Object Key -eq 'launcher-cinema')[0]
    $savedCinema = [LandingPage.Models.DashboardProfiles]::Import([LandingPage.Models.DashboardProfiles]::Export($cinema.Profile))
    $savedTabs = @($savedCinema.Snapshot.Pages[0].Layout.Enumerate() | Where-Object { $_.ViewProperties.ViewId -eq 'PageTabs' })[0].ViewProperties.PageTabsSettings
    $override = [LandingPage.Settings.ToolbarEntry]::new()
    $override.UseColor = $true
    $override.Color = '#AABBCC'
    $savedTabs.Overrides[$savedCinema.Snapshot.Pages[0].Id] = $override
    $prepared = [LandingPage.Models.DashboardProfiles]::Prepare($savedCinema,$plugin.Id)
    $preparedTabs = @($prepared.Pages[0].Layout.Enumerate() | Where-Object { $_.ViewProperties.ViewId -eq 'PageTabs' })[0].ViewProperties.PageTabsSettings
    if ($preparedTabs.Overrides[$prepared.Pages[0].Id].Color -ne '#AABBCC') { throw 'Per-page color lost while assigning new page IDs' }
    $cinemaLayers = $savedCinema.Snapshot.Pages[0].Layout.Children[2]
    if ($cinemaLayers.BackgroundLayer -ne 'First' -or $cinemaLayers.Children[1].ViewProperties.LauncherSettings.Layout -ne 'Bottom' -or !$cinemaLayers.Children[0].ViewProperties.LauncherSettings.PreviewTrailer) { throw 'Cinema settings lost in profile export' }

    # ---- the Game library list widget ----
    $old = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"ViewId":"GameLibraryList"}',[LandingPage.Models.Layout.ViewProperties])
    $defaults = $old.GameLibraryListSettings
    if($defaults.Filter -ne 'All' -or !$defaults.ShowSearch -or !$defaults.ShowFavorites -or $defaults.RecentCount -ne 5 -or $defaults.ClickAction -ne 'ShowOnDashboard' -or $defaults.DoubleClickAction -ne 'Play') { throw 'The Game library list defaults are wrong' }
    $defaults.RowHeight = 999; $defaults.RecentCount = -4; if($defaults.RowHeight -ne 80 -or $defaults.RecentCount -ne 0) { throw 'Game library list values are not limited' }
    $defaults.Grouping = [LandingPage.Settings.LibraryListGrouping]::Platform; $round = [LandingPage.Models.DashboardProfiles]::Clone($old); if($round.GameLibraryListSettings.Grouping -ne 'Platform') { throw 'Game library list settings do not round-trip' }
    $list = [LandingPage.Views.GameLibraryListView]::new(); $list.Settings = [LandingPage.Settings.GameLibraryListSettings]::new(); $listGames = [Collections.Generic.List[Playnite.SDK.Models.Game]]::new([Playnite.SDK.Models.Game[]]$games); $list.GamesSource = [Delegate]::CreateDelegate([Func[Collections.Generic.IEnumerable[Playnite.SDK.Models.Game]]],$listGames,$listGames.GetType().GetMethod('AsReadOnly')); <# compiled: a script block cannot run on the worker #> $list.IconPath = [Func[Playnite.SDK.Models.Game,string]]{ param($g) $null }
    $script:actions = @(); $list.RunAction = [Action[Playnite.SDK.Models.Game,LandingPage.Models.GameClickAction]]{ param($g,$a) $script:actions += ($a.ToString() + ':' + $g.Name) }
    $host2 = [Windows.Controls.Border]::new(); $host2.Width = 300; $host2.Height = 500; $host2.Child = $list; [void]$view.Content.Children.Add($host2); Flush-Layout
    function Texts { @($list.Rows | ForEach-Object { if($_.IsHeader) { '#' + $_.Text } else { $_.Text } }) -join '|' }
    $list.Rebuild()
    if((Texts) -ne '#Favorites (2)|Alpha|Doom|#Recent (4)|beta|2048|Alpha|Doom|#All games (5)|2048|Alpha|beta|Celeste|Doom') { throw ('Sections are wrong: ' + (Texts)) }
    if(@($list.Rows | Where-Object { !$_.IsHeader -and $_.Game.Name -eq 'beta' })[0].TextOpacity -ge 1) { throw 'Games that are not installed are not dimmed' }
    $limitedList = [LandingPage.Views.GameFilterView]::new()
    $limitedList.DataContext = [LandingPage.Settings.GameFilterSettings]::new()
    $limitedList.DataContext.DefaultCount = 3
    [void]$view.Content.Children.Add($limitedList)
    Flush-Layout
    Pump-For 400 # the list is searched by a worker
    if (@($list.Rows | Where-Object { !$_.IsHeader }).Count -ne 3) { throw 'Counted library list repeated games in multiple sections' }
    [void]$view.Content.Children.Remove($limitedList)
    Flush-Layout
    $list.Settings.Filter = [LandingPage.Settings.LibraryListFilter]::Installed; $list.Settings.ShowFavorites = $false; $list.Settings.RecentCount = 0; $list.Rebuild()
    if((Texts) -ne '#Installed (3)|Alpha|Celeste|Doom') { throw ('The Installed filter is wrong: ' + (Texts)) }
    [void]$view.Content.Children.Add($filters)
    Flush-Layout
    $filters.Children[0].SelectedIndex = 3
    Pump-For 400
    if ((Texts) -ne '#Installed (2)|Alpha|Doom') { throw ('Combined filters failed ' + (Texts)) }
    $filters.Children[0].SelectedIndex = 2
    Pump-For 400
    if (@($list.Rows | Where-Object { !$_.IsHeader }).Count) { throw 'No-match filters leaked games' }
    [void]$view.Content.Children.Remove($filters)
    Flush-Layout
    Pump-For 400
    if ((Texts) -ne '#Installed (3)|Alpha|Celeste|Doom') { throw 'Filter remained after removing widget' }
    'PASS: shared filters combine with local rules, clear on removal and update launcher and library list.'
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
    $steamChoice = @($vm.LauncherDashboards | Where-Object Key -eq 'launcher-steam')[0]
    $steamChoice.PageChoice = 2
    $one = $steamChoice.SelectedLayout
    $task = $vm.ApplyDashboardLayoutAsync($one,$true); Wait-Task $task
    if (!$task.Result -or $vm.Pages.Count -ne 2 -or $vm.SelectedPage.Name -ne 'Steam: Game' -or $steamChoice.Profile.Snapshot.Pages.Count -ne 2) { throw 'Single-page selection imported its siblings or modified the gallery' }
    $vm.SelectedPage.Name = 'My game details'
    $task = $vm.UpdateCurrentStarterAsync(); Wait-Task $task
    if (!$task.Result -or $vm.Pages.Count -ne 2 -or $vm.SelectedPage.Name -ne 'My game details') { throw 'Refreshing an individually added page imported siblings or lost the custom name' }
    $steamChoice.PageChoice = 0
    if ($steamChoice.SelectedLayout.Profile.Snapshot.Pages.Count -ne 2) { throw 'All pages did not reset the picker' }
    $task = $vm.ApplyDashboardLayoutAsync($cinema,$true); Wait-Task $task
    Flush-Layout
    if (!$task.Result -or $vm.SelectedPage.StarterKey -ne 'launcher-cinema' -or $vm.SelectedPage.Name -ne 'Home - Cinema' -or $vm.SelectedPage.Layout.Children[2].Children[1].ViewProperties.LauncherSettings.Layout -ne 'Bottom') { throw 'Cinema does not open with a bottom carousel' }
    $editor = [LandingPage.Views.PanelAppearanceView]::new()
    $editor.DataContext = @($vm.RootNodeViewModel.AllNodes | Where-Object { $_.GridNode.ViewProperties.ViewId -eq 'LauncherRail' })[0]
    [void]$view.Content.Children.Add($editor)
    Flush-Layout
    if ($editor.FindName('BuiltInWidgetSettings').Visibility -ne 'Visible') { throw 'Launcher widget settings are missing' }
    $tabsNode = @($vm.RootNodeViewModel.AllNodes | Where-Object { $_.GridNode.ViewProperties.ViewId -eq 'PageTabs' })[0]
    $filterNode = @($vm.RootNodeViewModel.AllNodes | Where-Object { $_.GridNode.ViewProperties.ViewId -eq 'GameFilters' })[0]
    $editor.DataContext = $filterNode
    Flush-Layout
    if (!$filterNode -or $editor.FindName('BuiltInWidgetSettings').Visibility -ne 'Visible') { throw 'Missing game filter editor' }
    $filterNode.GridNode.ViewProperties.GameFilterSettings.ShowTags = $true
    if (![LandingPage.Models.DashboardProfiles]::Clone($filterNode.GridNode.ViewProperties).GameFilterSettings.ShowTags) { throw 'Game filter settings did not round-trip' }
    $editor.DataContext = $tabsNode
    Flush-Layout
    if (!$tabsNode -or $editor.FindName('BuiltInWidgetSettings').Visibility -ne 'Visible') { throw 'Missing Page tabs editor' }
    function Find-TabControl($parent, $name) {
        if ($parent.Name -eq $name) { return $parent }
        for ($i=0; $i -lt [Windows.Media.VisualTreeHelper]::GetChildrenCount($parent); $i++) {
            $found = Find-TabControl ([Windows.Media.VisualTreeHelper]::GetChild($parent,$i)) $name
            if ($found) { return $found }
        }
    }
    $sizeField = Find-TabControl ($editor.FindName('BuiltInWidgetSettings')) 'TabFormatBar'
    $picker = Find-TabControl ($editor.FindName('BuiltInWidgetSettings')) 'TabPagePicker'
    if ($picker.Items.Count -ne $vm.Pages.Count) { throw 'Per-page button editor lost the list of pages' }
    if (!$sizeField.SizeBox -or $sizeField.SizeBox.IsReadOnly) { throw 'Tab size field missing or read-only' }
    $sizeField.SizeBox.SetCurrentValue($sizeField.SizeBox.GetType()::ValueProperty,[double]21)
    Flush-Layout
    $tabOptions = $tabsNode.GridNode.ViewProperties.PageTabsSettings
    if ($tabOptions.TextSize -ne 21) { throw 'Tab size field did not update settings' }
    $tabsNode.GridNode.ViewProperties.PageTabsSettings.ShowIcons = $false
    $pageStrip = $plugin.GetStartPageView('PageTabs',[guid]::NewGuid())
    $pageStrip.Height = 64
    $pageStrip.Foreground = [Windows.Media.Brushes]::Black
    [void]$view.Content.Children.Add($pageStrip)
    Flush-Layout
    if ($pageStrip.SelectedItem -ne $vm.SelectedPage -or $pageStrip.Items.Count -ne $vm.NavigationPages.Count) { throw 'Page tabs lost dashboard navigation' }
    $firstTab = $pageStrip.ItemContainerGenerator.ContainerFromIndex(0)
    $surface = $firstTab.Template.FindName('Surface',$firstTab)
    $tabLabel = $surface.Child.Content.Children[-1]
    if ($tabLabel.Foreground.Color -ne [Windows.Media.Colors]::White -or $tabLabel.Text -ne $vm.NavigationPages[0].Name) { throw 'Inactive page tab lost its contrasting label' }
    $pageStrip.Options = $tabOptions
    $tabOptions.ButtonStyle = 'Filled'
    $tabOptions.ButtonColor = '#112233'
    $tabOptions.ActiveColor = '#334455'
    $tabOptions.ButtonWidth = 160
    $tabOptions.ButtonCornerRadius = 13
    $tabOptions.Bold = $true
    Flush-Layout
    $surface = $firstTab.Template.FindName('Surface',$firstTab)
    $button = $surface.Child
    $tabLabel = $button.Content.Children[-1]
    if ($button.Background.Color.ToString() -ne '#FF112233' -or $button.Width -ne 160 -or $button.Template.FindName('Chrome',$button).CornerRadius.TopLeft -ne 13 -or $tabLabel.FontSize -ne 21 -or $tabLabel.FontWeight -ne [Windows.FontWeights]::Bold) { throw 'Page tab style failed to update' }
    $activeTab = $pageStrip.ItemContainerGenerator.ContainerFromItem($vm.SelectedPage)
    $activeButton = $activeTab.Template.FindName('Surface',$activeTab).Child
    if (!$activeButton.IsChecked -or $activeButton.Template.FindName('Chrome',$activeButton).Background.Color.ToString() -ne '#FF334455') { throw 'Page tab selected style failed' }
    $theme = @($vm.Themes | Where-Object Key -eq 'steam')[0]
    $comparison = [LandingPage.Settings.ToolbarWidgetSettings]::new()
    $theme.ApplyToToolbar($comparison)
    $vm.ThemeToolbars = $false
    [void]$vm.ApplyTheme($theme,$false)
    if ($tabOptions.ButtonColor -ne '#112233') { throw 'Disabled toolbar theme changed tabs' }
    [void]$vm.UndoLook()
    $vm.ThemeToolbars = $true
    [void]$vm.ApplyTheme($theme,$false)
    Flush-Layout
    foreach ($prop in 'ButtonStyle','ButtonHover','ButtonOpacity','ButtonColor','HoverColor','ActiveColor','ButtonTextColor','ButtonCornerRadius','ButtonBorderWidth','ButtonBorderColor') {
        if ($tabOptions.$prop -ne $comparison.$prop) { throw "Tab theme mismatch for $prop" }
    }
    $firstTab = $pageStrip.ItemContainerGenerator.ContainerFromIndex(0)
    $surface = $firstTab.Template.FindName('Surface',$firstTab)
    if ($surface.Child.Effect) { throw 'The glow is drawn without the mouse on the button' }
    $enter = [Windows.Input.MouseEventArgs]::new([Windows.Input.Mouse]::PrimaryDevice,0); $enter.RoutedEvent = [Windows.Input.Mouse]::MouseEnterEvent; $surface.Child.RaiseEvent($enter)
    if ($surface.Child.Effect -isnot [Windows.Media.Effects.DropShadowEffect]) { throw "Steam glow missing hover=$($tabOptions.ButtonHover) options=$($surface.Options.ButtonHover) loaded=$($surface.IsLoaded) style=$($surface.Child.Background)" }
    [void]$vm.UndoLook()
    Flush-Layout
    if ($tabOptions.ButtonColor -ne '#112233' -or $tabOptions.ButtonCornerRadius -ne 13) { throw 'Theme undo lost tab settings' }
    $firstTab = $pageStrip.ItemContainerGenerator.ContainerFromIndex(0)
    $surface = $firstTab.Template.FindName('Surface',$firstTab)
    $targetPage = $vm.NavigationPages[0]
    $entry = @($picker.Items | Where-Object Name -eq $targetPage.Name)[0].Entry
    $oldIcon = $targetPage.Icon
    $targetPage.Icon = 'X'
    $tabOptions.ShowIcons = $true
    $tabOptions.IconAboveLabel = $true
    $tabOptions.IconSize = 23
    $tabOptions.ButtonStyle = 'Pill'
    $tabOptions.ButtonHover = 'Grow'
    Flush-Layout
    $firstTab = $pageStrip.ItemContainerGenerator.ContainerFromItem($targetPage)
    $surface = $firstTab.Template.FindName('Surface',$firstTab)
    $button = $surface.Child
    if ($button.Content.Orientation -ne 'Vertical' -or $button.Content.Children[0].FontSize -ne 23 -or $button.Template.FindName('Chrome',$button).CornerRadius.TopLeft -ne 999) { throw "Pill layout failed: orientation=$($button.Content.Orientation) icon=$($button.Content.Children[0].FontSize) style=$($surface.Options.ButtonStyle) loaded=$($surface.IsLoaded) icons=$($pageStrip.ShowIcons)" }
    $tabOptions.ShowLabels = $false
    $tabOptions.ButtonStyle = 'Flat'
    Flush-Layout
    if ($surface.Child.Content.Children.Count -ne 1 -or $surface.Child.Background.Color.A -ne 0) { throw 'Flat icon-only page tab failed' }
    $tabOptions.ButtonStyle = 'Theme'
    Flush-Layout
    if ($surface.Child.ReadLocalValue([Windows.Controls.Control]::TemplateProperty) -ne [Windows.DependencyProperty]::UnsetValue) { throw 'Theme tab did not use native button template' }
    $targetPage.Icon = $oldIcon
    $tabOptions.ShowLabels = $true
    $tabOptions.ShowIcons = $false
    $entry.Label = 'Custom label'
    $entry.Color = '#234567'
    $entry.UseColor = $true
    $tabOptions.ButtonStyle = 'Outlined'
    $tabOptions.ButtonBorderWidth = 1.5
    $tabOptions.ButtonHover = 'Lift'
    Flush-Layout
    $firstTab = $pageStrip.ItemContainerGenerator.ContainerFromItem($targetPage)
    $surface = $firstTab.Template.FindName('Surface',$firstTab)
    if ($surface.Child.BorderBrush.Color.ToString() -ne '#FF234567' -or $surface.Child.BorderThickness.Left -ne 1.5 -or $surface.Child.Content.Children[-1].Text -ne 'Custom label' -or $targetPage.Name -eq 'Custom label') { throw 'Individual button overrides failed' }
    $surface.Child.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent))
    $deadline = [datetime]::UtcNow.AddSeconds(15)
    while ((!$vm.CanChangePages -or $vm.SelectedPage -ne $targetPage) -and [datetime]::UtcNow -lt $deadline) { Pump-For 20 }
    if ($vm.SelectedPage -ne $targetPage) { throw 'Page tabs failed to navigate' }
    [void]$view.Content.Children.Remove($pageStrip)
    $tabsCopy = [LandingPage.Models.DashboardProfiles]::Clone($tabsNode.GridNode.ViewProperties)
    if ($tabsCopy.PageTabsSettings.ButtonWidth -ne 160 -or $tabsCopy.PageTabsSettings.Background -ne "#112233" -or $tabsCopy.PageTabsSettings.TextSize -ne 21 -or $tabsCopy.PageTabsSettings.ShowIcons) { throw 'Page tabs options did not round-trip' }
    [void]$view.Content.Children.Remove($editor)
    $cover = [Windows.Media.DrawingImage]::new([Windows.Media.GeometryDrawing]::new([Windows.Media.Brushes]::Gray,$null,[Windows.Media.RectangleGeometry]::new([Windows.Rect]::new(0,0,2,3))))
    $nullImage = [DashboardTestNullConverter]::new()
    foreach($pair in @(@('DefaultGameCover',$cover),@('ImageStringToImageConverter',$nullImage),@('ImageStringToImageConverterCached',$nullImage),@('ListToStringConverter',$nullImage),@('DateTimeToLastPlayedConverter',$nullImage),@('PlayTimeToStringConverter',$nullImage),@('NormalBrush',[Windows.Media.Brushes]::DimGray),
        @('GridItemBackgroundBrush',[Windows.Media.Brushes]::Black),@('FontSizeLarge',[double]20),@('PopupBackgroundBrush',[Windows.Media.Brushes]::Black),@('NormalBorderBrush',[Windows.Media.Brushes]::DimGray),
        @('WarningBrush',[Windows.Media.Brushes]::Orange),@('GlyphBrush',[Windows.Media.Brushes]::White))) {
        if(!$app.Resources.Contains($pair[0])) { $app.Resources.Add($pair[0],$pair[1]) }
    }
    foreach($key in 'InvertedObjectEqualityToVisibilityConverter','InvertedBooleanToVisibilityConverter') {
        if (!$app.Resources.Contains($key)) { $app.Resources.Add($key,[Windows.Controls.BooleanToVisibilityConverter]::new()) }
    }
    foreach($type in [Windows.Controls.GroupBox],[Windows.Controls.Primitives.ToggleButton],[Windows.Controls.TextBlock],[Windows.Controls.ScrollViewer]) {
        if (!$app.Resources.Contains($type)) { $app.Resources.Add($type,[Windows.Style]::new($type)) }
    }
    foreach ($arg in $plugin.GetAvailableStartPageViews().Views | Where-Object { $_.ViewId -in 'GameShelves','LauncherSpotlight','LauncherBrowser','LauncherRail','ImageWidget','TextWidget','DigitalClock','ToolbarWidget' -or $_.ViewId -like 'GameDetail*' }) {
        $plugin.AllAvailableViews['StartPage'].Add([LandingPage.Models.Layout.StartPageViewArgs]::new($arg,$plugin.Id))
    }
    # Adding Fullscreen layers: an empty background and one empty panel over all of it, drawn stacked while editing.
    $stackNode = [LandingPage.Models.Layout.GridNode]::new()
    $stack = [LandingPage.ViewModels.Layout.GridNodeViewModel]::new($stackNode)
    $stack.EditModeEnabled = $true
    Wait-Task ($stack.InititalizeGrid())
    $groups = @($stack.WidgetMenuEntries | ForEach-Object Children)
    if (@(($groups | Where-Object Name -eq 'Library').Children | Where-Object Name -eq 'Fullscreen layers').Count) { throw 'Fullscreen layers is still in Library' }
    $layerItem = @(($groups | Where-Object Name -eq 'General').Children | Where-Object Name -eq 'Fullscreen layers')[0]
    if (!$layerItem.Command.CanExecute($null)) { throw 'Fullscreen layers not available in General' }
    $stackHost = [LandingPage.Views.GridNodeView]::new()
    $stackHost.DataContext = $stack
    $stackHost.Height = 600
    $stackHost.Width = 1000
    [void]$view.Content.Children.Add($stackHost)
    $layerItem.Command.Execute($null)
    Pump-For 200
    if ($stackNode.BackgroundLayer -ne 'Full' -or $stackNode.Children.Count -ne 2 -or $stackNode.ViewCount -ne 0) { throw 'Fullscreen layers must start with two empty layers' }
    $stackBack = $stack.View.Children[0]; $stackFront = $stack.View.Children[2]
    foreach ($layer in $stackBack,$stackFront) { if ([Math]::Abs($layer.ActualHeight - 600) -gt 1 -or [Math]::Abs($layer.ActualWidth - 1000) -gt 1) { throw "A layer does not cover the area in Edit Mode: $($layer.ActualWidth) x $($layer.ActualHeight)" } }
    if (!$stackHost.FindName('LayerBar').IsVisible -or $stackHost.FindName('LayerInfo').Text -notmatch '1000 . 600 px') { throw "Layer bar missing or without the size: $($stackHost.FindName('LayerInfo').Text)" }
    if (!$stack.IsEditingBackground -or !$stackBack.FindName('EditPanel').IsVisible -or $stackFront.FindName('EditPanel').IsVisible -or $stackFront.IsHitTestVisible) { throw 'A new layered area must start by editing its background' }
    $picture = [LandingPage.Models.Layout.ViewProperties]::new(); $picture.PluginId = $plugin.Id; $picture.ViewId = 'ImageWidget'
    $stackNode.Children[0].ViewProperties = $picture
    Pump-For 200
    if (!$stackHost.FindName('BackgroundSettingsButton').IsEnabled) { throw 'Background settings stay disabled after adding the background widget' }
    $stackHost.FindName('EditLayerButton').Command.Execute($null)
    Flush-Layout
    if ($stackBack.FindName('EditPanel').IsVisible -or !$stackFront.FindName('EditPanel').IsVisible -or !$stackFront.IsHitTestVisible) { throw 'Could not switch to the widgets on top' }
    $stackFront.DataContext.SplitVerticallyCommand.Execute($null)
    Flush-Layout
    if ($stackNode.Children.Count -ne 3 -or $stackNode.BackgroundChild.ViewProperties -ne $picture) { throw 'Splitting the top layer lost the background' }
    $title = [LandingPage.Models.Layout.ViewProperties]::new(); $title.PluginId = $plugin.Id; $title.ViewId = 'TextWidget'
    $stackNode.Children[2].ViewProperties = $title
    Flush-Layout
    $stackBack = $stack.View.Children[0]
    $lower = $stack.View.Children[4]
    if ([Math]::Abs($stackBack.ActualHeight - 600) -gt 1 -or $lower.ActualHeight -gt 310 -or $lower.ActualHeight -lt 280 -or $lower.DataContext.SizeText -ne '50%') { throw "Wrong stacked sizes: $($stackBack.ActualHeight), $($lower.ActualHeight), $($lower.DataContext.SizeText)" }
    if ($stackBack.DataContext.CanResize) { throw 'A background without its own space can be resized' }
    $stack.EditModeEnabled = $false
    Flush-Layout
    if ($stackHost.FindName('LayerBar').IsVisible) { throw 'Layer bar shown outside Edit Mode' }
    $reached = $stackHost.InputHitTest([Windows.Point]::new(500,150))
    $overEmpty = $stack.View.Children[2]
    if ($reached -and ($reached -eq $overEmpty -or $overEmpty.IsAncestorOf($reached))) { throw 'An empty panel blocks clicks on the background' }
    $stackCopy = [LandingPage.Models.DashboardProfiles]::Clone($stackNode)
    if ($stackCopy.BackgroundLayer -ne 'Full' -or $stackCopy.Children.Count -ne 3) { throw 'Lost the layered area when copying' }
    $stack.EditModeEnabled = $true
    $stack.LayerMode = 'Last'
    Flush-Layout
    if ($stackNode.BackgroundLayer -ne 'Last' -or $stackNode.Children[2].ViewProperties -ne $picture -or $stackNode.Children[1].ViewProperties -ne $title) { throw 'Changing the layer mode changed the background widget' }
    $stack.LayerMode = 'Full'
    Flush-Layout
    if ($stackNode.Children[0].ViewProperties -ne $picture -or !$stack.View.Children[0].DataContext.HasView) { throw 'The background was lost when its clear area was removed' }
    $stack.View.Children[0].DataContext.RemovePanelCommand.Execute($null)
    Flush-Layout
    if ($stackNode.BackgroundLayer -ne 'None' -or $stackNode.Children.Count -ne 2 -or $stackNode.Children[1].ViewProperties -ne $title) { throw 'Removing the background did not leave a plain split' }
    $stack.View.Children[2].DataContext.LayerOverCommand.Execute($null)
    Flush-Layout
    $wrapped = $stackNode.Children[1]
    if ($wrapped.BackgroundLayer -ne 'Full' -or $wrapped.BackgroundChild.ViewProperties -ne $title -or $stack.View.Children[2].DataContext.IsEditingBackground) { throw 'Could not place a layer over an existing widget' }
    [void]$view.Content.Children.Remove($stackHost)

    # Layer look and arrangements.
    $lookNode = [LandingPage.Models.Layout.GridNode]::new()
    $lookModel = [LandingPage.ViewModels.Layout.GridNodeViewModel]::new($lookNode)
    $lookModel.EditModeEnabled = $true
    Wait-Task ($lookModel.InititalizeGrid())
    $lookHost = [LandingPage.Views.GridNodeView]::new(); $lookHost.DataContext = $lookModel; $lookHost.Height = 600; $lookHost.Width = 900
    [void]$view.Content.Children.Add($lookHost)
    $lookModel.AddLayersCommand.Execute($null)
    $photo = [LandingPage.Models.Layout.ViewProperties]::new(); $photo.PluginId = $plugin.Id; $photo.ViewId = 'ImageWidget'
    $caption = [LandingPage.Models.Layout.ViewProperties]::new(); $caption.PluginId = $plugin.Id; $caption.ViewId = 'TextWidget'
    $lookNode.Children[0].ViewProperties = $photo; $lookNode.Children[1].ViewProperties = $caption
    if ($lookNode.ShouldSerializeLayerLook()) { throw 'A default layer look is saved' }
    $viewField = [LandingPage.Models.Layout.ViewProperties].GetField('view',[Reflection.BindingFlags]'Instance,NonPublic')
    $captionView = $viewField.GetValue($caption)
    foreach ($case in @('Bottom',2),@('Corners',7),@('Center',5),@('Left',2)) {
        $lookModel.ArrangeLayersCommand.Execute($case[0]); Flush-Layout
        $top = $lookNode.Children[1]
        $leaves = @($top.Enumerate() | Where-Object IsLeaf)
        if ($lookNode.Children.Count -ne 2 -or $lookNode.BackgroundChild.ViewProperties -ne $photo -or $leaves.Count -ne $case[1] -or @($leaves | Where-Object ViewProperties -eq $caption).Count -ne 1) { throw "Arrangement $($case[0]) is wrong: $($leaves.Count) panels" }
        if (!$captionView -or $viewField.GetValue($caption) -ne $captionView -or !$captionView.IsVisible) { throw "Arrangement $($case[0]) lost or recreated the widget" }
    }
    if ([Math]::Abs($captionView.TransformToAncestor($lookHost).Transform([Windows.Point]::new(0,0)).X) -gt 40 -or $captionView.ActualWidth -gt 310) { throw 'The left column is not on the left' }
    $second = [LandingPage.Models.Layout.ViewProperties]::new(); $second.PluginId = $plugin.Id; $second.ViewId = 'TextWidget'
    $lookNode.Children[1].Children[1].ViewProperties = $second
    if ($lookModel.ArrangeLayersCommand.CanExecute('Bottom') -or !$lookModel.ArrangeLayersCommand.CanExecute('Sides')) { throw 'An arrangement without room for every widget is offered' }
    $lookBack = $lookModel.View.Children[0]; $lookTop = $lookModel.View.Children[2]
    $look = $lookNode.LayerLook
    $look.Shade = 0.5; $look.ShadeFrom = 'Bottom'; $look.Blur = 12; $look.CornerRadius = 20; $look.TopMargin = 30
    Flush-Layout
    $shade = $lookModel.View.Children[3]
    if ($shade -isnot [Windows.Controls.Border] -or $shade.Background.Opacity -ne 0.5 -or [Math]::Abs($shade.ActualHeight - 600) -gt 1 -or [Windows.Controls.Panel]::GetZIndex($shade) -ge [Windows.Controls.Panel]::GetZIndex($lookTop)) { throw 'The shade is not between the background and the widgets on top' }
    if (!$lookBack.Effect -or $lookTop.Effect -or $lookBack.Clip.RadiusX -ne 20) { throw 'Blur or rounded corners are not limited to the background' }
    if ([Math]::Abs($lookTop.ActualWidth - 840) -gt 1 -or [Math]::Abs($lookTop.ActualHeight - 540) -gt 1) { throw "Space around the top widgets is wrong: $($lookTop.ActualWidth) x $($lookTop.ActualHeight)" }
    $lookModel.IsEditingBackground = $true
    if ($lookBack.Effect) { throw 'The background is blurred while it is edited' }
    $lookModel.IsEditingBackground = $false
    if (@($lookModel.AllNodes).Count -ne 5) { throw "The shade is counted as a panel: $(@($lookModel.AllNodes).Count)" }
    $look.ShowTopOnHover = $true
    if ($lookTop.Opacity -ne 1) { throw 'Widgets on top are hidden in Edit Mode' }
    $lookModel.EditModeEnabled = $false; Flush-Layout
    if (!$lookModel.View.IsMouseOver -and $lookTop.Opacity -ne 0) { throw 'Widgets on top stay visible without the mouse' }
    $lookCopy = [LandingPage.Models.DashboardProfiles]::Clone($lookNode)
    if ($lookCopy.LayerLook.Blur -ne 12 -or $lookCopy.LayerLook.ShadeFrom -ne 'Bottom' -or !$lookCopy.LayerLook.ShowTopOnHover) { throw 'Lost the layer look when copying' }
    $capture = [LandingPage.ViewModels.Layout.LayoutHistory].GetMethod('Capture',[Reflection.BindingFlags]'Static,NonPublic')
    $keyBefore = $capture.Invoke($null,@($lookNode,$false)).StructureKey; $look.Shade = 0.8
    if ($capture.Invoke($null,@($lookNode,$false)).StructureKey -eq $keyBefore) { throw 'Undo does not notice layer look changes' }
    $lookModel.EditModeEnabled = $true
    $lookModel.ResetLayerLookCommand.Execute($null); Flush-Layout
    if ($lookBack.Effect -or $lookBack.Clip -or $lookTop.Margin.Left -ne 0 -or $lookModel.View.Children.Count -ne 3) { throw 'Reset left layer styling behind' }
    $look.Blur = 9
    if ($lookBack.Effect) { throw 'A replaced layer look still changes the panels' }
    [void]$view.Content.Children.Remove($lookHost)
    'PASS: layer shade, blur, corners, space and hover apply to the right layer, survive copies and undo; arrangements keep widgets.'
    'PASS: Fullscreen layers starts empty in General, shows both layers and its size in Edit Mode, and keeps its background when edited.'

    foreach ($g in $games) { [DashboardTestProxy]::FeaturedFixtureGames.Add($g) }; $plugin.SharedLibrary.Invalidate()
    # A shelf over a spotlight that keeps its own space, as the Home layouts use it.
    $layerNode = [LandingPage.Models.DashboardStarterTemplates].GetMethod('FullscreenLayers',[Reflection.BindingFlags]'Static,NonPublic').Invoke($null,@($settingsModel.Settings,$plugin.Id,$null))
    $layerModel = [LandingPage.ViewModels.Layout.GridNodeViewModel]::new($layerNode)
    $layerModel.EditModeEnabled = $true
    Wait-Task ($layerModel.InititalizeGrid())
    foreach ($node in $layerModel.AllNodes) { Wait-Task ($node.InitializeAndOpenViewAsync()) }
    $layerHost = [LandingPage.Views.GridNodeView]::new()
    $layerHost.DataContext = $layerModel
    $layerHost.Height = 600
    [void]$view.Content.Children.Add($layerHost)
    Pump-For 350
    $front = $layerModel.View.Children[0]
    $back = $layerModel.View.Children[2]
    if ($layerNode.Children[0].ViewProperties.ViewId -ne 'GameShelves' -or $layerNode.Children[1].ViewProperties.ViewId -ne 'LauncherSpotlight' -or !$front.DataContext.HasView -or !$back.DataContext.HasView) { throw "Layer failure: $($layerNode.Children[0].ViewProperties.ViewId) $($front.DataContext.HasView) $($front.DataContext.IsLoading) $($front.DataContext.View.Children.Count), $($layerNode.Children[1].ViewProperties.ViewId) $($back.DataContext.HasView) $($back.DataContext.View.Children.Count)" }
    if ([Windows.Controls.Grid]::GetRow($back) -ne 2 -or [Windows.Controls.Grid]::GetRowSpan($back) -ne 1) { throw 'Editing must expose both layers' }
    $layerModel.EditModeEnabled = $false
    Flush-Layout
    if ([Windows.Controls.Grid]::GetRowSpan($back) -ne 3 -or [Windows.Controls.Panel]::GetZIndex($back) -ge 0 -or $back.ActualHeight -le $front.ActualHeight) { throw 'Spotlight did not fill the background' }
    $liveShelf = $front.DataContext.View.Children[0].DataContext.ShelveViewModels[0]
    $liveSpotlight = $back.DataContext.View.Children[0]
    $countFilter = [LandingPage.Views.GameFilterView]::new()
    $countFilter.DataContext = [LandingPage.Settings.GameFilterSettings]::new()
    $countFilter.DataContext.DefaultCount = 1
    [void]$view.Content.Children.Add($countFilter)
    Pump-Until { $liveShelf.GameCount -eq 1 -and $liveSpotlight.CurrentGame.Id -eq $liveShelf.Games[0].Game.Id }
    if ($liveShelf.GameCount -ne 1 -or $liveSpotlight.CurrentGame.Id -ne $liveShelf.Games[0].Game.Id) { throw "Live count or spotlight failed: shelf $($liveShelf.GameCount), game $($liveShelf.Games[0].Game.Name), spotlight $($liveSpotlight.CurrentGame.Name)" }
    $countFilter.DataContext.DefaultCount = 3
    Pump-Until { $liveShelf.GameCount -eq 3 }; Pump-For 300
    if ($liveShelf.GameCount -ne 3) { throw 'Count-only change did not refresh live shelf' }
    $plugin.ShowGameOnDashboard($liveShelf.Games[1].Game)
    Flush-Layout
    if ($liveSpotlight.CurrentGame.Id -ne $liveShelf.Games[1].Game.Id) { throw 'Selecting a shelf game failed to update the background' }
    # Pointing at a game of the shelf moves the text and the buttons to it, and it stays while the pointer goes to the buttons
    # (owner report: always the first game).
    $hoverGroup = $front.DataContext.View.Children[0].DataContext; $third = $liveShelf.Games[2].Game
    $setHover = $plugin.GetType().GetMethod('SetFeaturedHoveredGame',$flags); $tileA = [object]::new(); $tileB = [object]::new()
    [void]$setHover.Invoke($plugin,@($liveShelf.Games[0].Game.psobject.BaseObject,$tileA,$hoverGroup.psobject.BaseObject)); [void]$setHover.Invoke($plugin,@($third.psobject.BaseObject,$tileB,$hoverGroup.psobject.BaseObject))
    if ($liveSpotlight.CurrentGame.Id -ne $liveShelf.Games[1].Game.Id) { throw 'The spotlight must wait until the pointer rests' }
    Pump-For 300
    if ($liveSpotlight.CurrentGame.Id -ne $third.Id -or $liveSpotlight.FindName('Title').Text -ne $third.Name -or !$liveSpotlight.FindName('Play').IsEnabled) { throw "The spotlight does not follow the pointer: $($liveSpotlight.CurrentGame.Name)" }
    [void]$setHover.Invoke($plugin,@($null,$tileB,$hoverGroup.psobject.BaseObject)); Pump-For 300
    $liveSpotlight.Rebuild(); if ($liveSpotlight.CurrentGame.Id -ne $third.Id) { throw 'The spotlight must keep the game when the pointer leaves the shelf' }
    $stranger = [Playnite.SDK.Models.Game]::new('Not in this shelf'); [void]$setHover.Invoke($plugin,@($stranger.psobject.BaseObject,$tileA,$hoverGroup.psobject.BaseObject)); Pump-For 300
    if ($liveSpotlight.CurrentGame.Id -ne $third.Id) { throw 'The spotlight follows a game of another shelf' }
    [void]$setHover.Invoke($plugin,@($null,$tileA,$hoverGroup.psobject.BaseObject))
    $plugin.ShowGameOnDashboard($liveShelf.Games[1].Game); if ($liveSpotlight.CurrentGame.Id -ne $liveShelf.Games[1].Game.Id) { throw 'A later selection must win over the game pointed at' }
    $plugin.ShowGameOnDashboard($stranger); if ($liveSpotlight.CurrentGame.Id -ne $liveShelf.Games[1].Game.Id) { throw 'Selecting a game that is not in the shelf must not jump to the first game' }
    $plugin.ShowGameOnDashboard($liveShelf.Games[1].Game)
    [void]$view.Content.Children.Remove($countFilter)
    Pump-For 600
    if ($liveShelf.GameCount -lt 5) { throw 'Removing count filter did not restore live shelf' }
    $copy = [LandingPage.Models.DashboardProfiles]::Clone($layerNode)
    if ($copy.BackgroundLayer -ne 'Last' -or !$copy.Children[1].ViewProperties.LauncherSettings.FollowShelf) { throw 'Lost layered settings when copying' }
    $layerModel.EditModeEnabled = $true
    $front.DataContext.LayerPanelCommand.Execute('None')
    $layerModel.EditModeEnabled = $false
    if ([Windows.Controls.Grid]::GetRow($back) -ne 2 -or [Windows.Controls.Grid]::GetRowSpan($back) -ne 1) { throw 'Layering did not turn off' }
    $layerModel.EditModeEnabled = $true
    $front.DataContext.LayerPanelCommand.Execute('First')
    $layerModel.EditModeEnabled = $false
    Flush-Layout
    if ([Windows.Controls.Grid]::GetRowSpan($front) -ne 3 -or [Windows.Controls.Panel]::GetZIndex($front) -ge 0) { throw 'First panel could not become the background' }
    $layerModel.EditModeEnabled = $true
    $front.DataContext.LayerPanelCommand.Execute('Last')
    $front.DataContext.SplitIntoCommand.Execute('H2')
    Flush-Layout
    $extra = $front.DataContext.View.Children[2].DataContext
    $extraWidget = [LandingPage.Models.Layout.ViewProperties]::new()
    $extraWidget.PluginId = $plugin.Id
    $extraWidget.ViewId = 'LauncherRail'
    $extra.GridNode.ViewProperties = $extraWidget
    if (!$extra.HasView) { throw 'Could not add a different widget to the foreground' }
    $layerModel.EditModeEnabled = $false
    Flush-Layout
    if ($front.DataContext.GridNode.Children[0].ViewProperties.ViewId -ne 'GameShelves' -or [Windows.Controls.Grid]::GetRowSpan($back) -ne 3 -or $extra.Parent -ne $front.DataContext) { throw 'Splitting a foreground layer broke nesting' }
    [void]$view.Content.Children.Remove($layerHost)
    # The Layers example: every widget of both pages opens, and each background covers its area.
    $example = @([LandingPage.Models.DashboardStarterTemplates]::Create($settingsModel.Settings,$plugin.Id) | Where-Object Key -eq 'layers')[0]
    foreach ($pair in $example.Profile.Snapshot.Shelves.GetEnumerator()) { (Get-Setting $settingsModel.Settings 'ShelveInstanceSettings')[$pair.Key] = $pair.Value }
    foreach ($examplePage in $example.Profile.Snapshot.Pages) {
        $exampleModel = [LandingPage.ViewModels.Layout.GridNodeViewModel]::new($examplePage.Layout)
        Wait-Task ($exampleModel.InititalizeGrid())
        $exampleHost = [LandingPage.Views.GridNodeView]::new(); $exampleHost.DataContext = $exampleModel; $exampleHost.Width = 1280; $exampleHost.Height = 720
        [void]$view.Content.Children.Add($exampleHost)
        foreach ($node in $exampleModel.AllNodes) { Wait-Task ($node.InitializeAndOpenViewAsync()) }
        Pump-For 400
        foreach ($node in @($exampleModel.AllNodes)) {
            if ($node.IsLeaf -and $node.GridNode.ViewProperties -and (!$node.HasView -or $node.View.Children[0].Tag -eq 'StartPage.MissingWidget')) { throw "$($node.GridNode.ViewProperties.ViewId) is missing on $($examplePage.Name)" }
            if ($node.IsLayerGroup) {
                $back = @($node.View.Children | Where-Object { $_.DataContext -eq $node.BackgroundModel })[0]
                if ([Math]::Abs($back.ActualHeight - $node.View.ActualHeight) -gt 1 -or [Math]::Abs($back.ActualWidth - $node.View.ActualWidth) -gt 1 -or $back.ActualHeight -lt 100) { throw "The background of '$($node.GridNode.Name)' does not cover its area" }
            }
        }
        foreach ($node in @($exampleModel.AllNodes) | Where-Object { $_.GridNode.ViewProperties.ViewId -eq 'GameDetailTitle' }) {
            $pending = [Collections.Generic.Queue[Windows.DependencyObject]]::new(); $pending.Enqueue($node.View.Children[0]); $heading = $null
            while ($pending.Count -and !$heading) { $item = $pending.Dequeue(); if ($item -is [Windows.Controls.TextBlock] -and $item.Text) { $heading = $item } else { for ($i = 0; $i -lt [Windows.Media.VisualTreeHelper]::GetChildrenCount($item); $i++) { $pending.Enqueue([Windows.Media.VisualTreeHelper]::GetChild($item,$i)) } } }
            if (!$heading -or $heading.FontSize -ne $node.GridNode.ViewProperties.GameDetailSettings.TitleSize -or $heading.Foreground.Color.ToString() -ne '#FFFFFFFF') { throw "A game title on $($examplePage.Name) was drawn without its own settings: $($heading.FontSize) $($heading.Foreground)" }
        }
        [void]$view.Content.Children.Remove($exampleHost)
    }
    'PASS: the Layers example opens all its widgets over full-size backgrounds.'
    foreach ($preset in $launchers | Where-Object Key -in 'launcher-cinema','launcher-vertical','launcher-gallery') {
        $group = [LandingPage.Models.DashboardProfiles]::Clone($preset.Profile.Snapshot.Pages[0].Layout.Children[2])
        $model = [LandingPage.ViewModels.Layout.GridNodeViewModel]::new($group)
        Wait-Task ($model.InititalizeGrid())
        foreach ($node in $model.AllNodes) { Wait-Task ($node.InitializeAndOpenViewAsync()) }
        $panel = [LandingPage.Views.GridNodeView]::new()
        $panel.DataContext = $model
        $panel.Height = 600
        $panel.Width = 1000
        [void]$view.Content.Children.Add($panel)
        Pump-For 350
        $index = if ($group.BackgroundLayer -eq 'First') { 0 } else { 2 }
        $spotHost = $model.View.Children[$index]
        $spot = $spotHost.DataContext.View.Children[0]
        $rail = $model.View.Children[2-$index].DataContext.View.Children[0]
        if (!$spot -or !$rail) { throw "Missing views in $($preset.Key): $spot / $rail, $($model.View.Children.Count) panels" }
        $margin = $spot.FindName('Hero').Margin
        if (($index -eq 0 -and $margin.Bottom -lt 100) -or ($index -eq 2 -and $margin.Left -lt 100)) { throw "Spotlight overlaps $($preset.Key) selector: $margin" }
        $rail.GetType().GetMethod('OpenDetails',$flags).Invoke($rail,@())
        Flush-Layout
        if (!$spot.FindName('Details').IsVisible -or [Windows.Controls.Panel]::GetZIndex($spotHost) -lt 1) { throw "Details behind $($preset.Key) selector" }
        if (!$spot.GetType().GetMethod('CloseDetails',$flags).Invoke($spot,@()) -or [Windows.Controls.Panel]::GetZIndex($spotHost) -ge 0) { throw "Back failed in $($preset.Key)" }
        [void]$view.Content.Children.Remove($panel)
    }
    $convert = [LandingPage.ViewModels.Layout.GridNodeViewModel]::new([LandingPage.Models.Layout.GridNode]::new())
    $convert.EditModeEnabled = $true
    Wait-Task ($convert.InititalizeGrid())
    $oldBrowser = [LandingPage.Models.Layout.ViewProperties]::new()
    $oldBrowser.ViewId = 'LauncherBrowser'
    $oldBrowser.PluginId = $plugin.Id
    $convert.GridNode.ViewProperties = $oldBrowser
    $convert.GridNode.ViewProperties.LauncherSettings.TileSize = 175
    $convert.ConvertBrowserCommand.Execute($null)
    if ($convert.GridNode.Children[0].ViewProperties.ViewId -ne 'LauncherRail' -or $convert.GridNode.Children[0].ViewProperties.LauncherSettings.TileSize -ne 175 -or $convert.GridNode.Children[1].ViewProperties.ViewId -ne 'LauncherSpotlight') { throw 'Browser conversion lost settings' }
    'PASS: count override, editable layers, profile copy and browser conversion.'
    $tabs = $view.FindName('ThemeTabs')
    if(@($tabs.Pages | ForEach-Object Header) -notcontains 'Dashboard layouts') { throw 'The Theme tab has no Dashboard layouts gallery' }
    $complete = @($view.FindName('CompleteDashboardList').Items | ForEach-Object Key)
    $individual = @($view.FindName('IndividualDashboardList').Items | ForEach-Object Key)
    $launcherKeys = @($view.FindName('LauncherDashboardList').Items | ForEach-Object Key)
    $expected = @($launchers | ForEach-Object Key) + @($vm.StarterProfiles | ForEach-Object Key)
    $entries = $complete + $launcherKeys + $individual
    if(($complete -join ',') -ne 'beginner,expert,library' -or ($launcherKeys -join ',') -ne (@($launchers | ForEach-Object Key) -join ',') -or $entries.Count -ne $expected.Count -or @($expected | Where-Object { $_ -notin $entries }).Count) { throw 'The gallery must show each launcher and starter in the right tab' }
    $card = $view.FindName('LauncherDashboardList').ItemTemplate.LoadContent()
    $card.DataContext = $steamChoice
    [void]$view.Content.Children.Add($card)
    Flush-Layout
    $layoutPicker = Find-TabControl $card 'LayoutPagePicker'
    if ($layoutPicker.Items.Count -ne 3 -or $layoutPicker.SelectedIndex -ne 0) { throw 'Layout picker should default to All pages' }
    $layoutPicker.SetCurrentValue([Windows.Controls.Primitives.Selector]::SelectedIndexProperty, [int]2)
    Flush-Layout
    if ($steamChoice.SelectedLayout.Profile.Snapshot.Pages.Count -ne 1 -or $steamChoice.AddCaption -ne 'Add this page') { throw 'Layout card selection did not narrow the page list' }
    $view.Content.Children.Remove($card)
    $layoutTabs = $view.FindName('DashboardLayoutTabs')
    if(($layoutTabs.Pages.Header -join ',') -ne 'Complete dashboards,Launcher layouts,Individual layouts') { throw 'The layout gallery needs three distinct tabs' }
    foreach($page in $layoutTabs.Pages) {
        $layoutTabs.ShowPage($page.Header)
        if(@($layoutTabs.Pages | Where-Object Visibility -eq 'Visible').Count -ne 1 -or $page.Visibility -ne 'Visible') { throw 'The gallery must show just the selected layout type' }
    }
    'PASS: a launcher dashboard adds its pages (opening the first) or becomes the whole dashboard, with a backup profile, its theme and Update this page from its starter; the Theme tab lists them.'
'@
Invoke-Expression ($prefix + "`n" + $body + "`n" + $cleanup)
