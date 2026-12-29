# Run -STA. Extension settings window (roadmap step 24, Transitions tab from 25.8): tab structure, every live setting still has a control, dead
# legacy options stay hidden, edits save, opening changes nothing, tabs fit a narrow window, polished English labels.
# Reuses the in-memory API/window fixture.
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$fixture = Get-Content (Join-Path $PSScriptRoot 'Test-DashboardPages.ps1') -Raw
$marker = '    $window.Show()'
$prefix = $fixture.Substring(0,$fixture.IndexOf($marker)+$marker.Length)
$windowTestRoot = Split-Path $PSScriptRoot -Parent
$prefix = $prefix.Replace('$root = Split-Path $PSScriptRoot -Parent','$root = $windowTestRoot')
$cleanup = $fixture.Substring($fixture.LastIndexOf('} finally {'))
$body = @'
    function Pump-For($milliseconds) {
        $until = [datetime]::UtcNow.AddMilliseconds($milliseconds)
        do { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::Background); Start-Sleep -Milliseconds 10 } while ([datetime]::UtcNow -lt $until)
        $window.UpdateLayout()
    }
    function Get-Descendants($node) { $count = [Windows.Media.VisualTreeHelper]::GetChildrenCount($node); for($i = 0; $i -lt $count; $i++) { $child = [Windows.Media.VisualTreeHelper]::GetChild($node,$i); $child; Get-Descendants $child } }
    foreach($type in @([Windows.Controls.TextBox],[Windows.Controls.Expander],[Windows.Controls.CheckBox],[Windows.Controls.ComboBox],[Windows.Controls.Button],[Windows.Controls.TabControl],[Windows.Controls.TabItem],[Windows.Controls.Slider])) { if(!$app.Resources.Contains($type)) { $app.Resources.Add($type,[Windows.Style]::new($type)) } }
    # Binding paths of every element in a subtree (including bindings inside templates of our own controls).
    function Get-BindingPaths($node) {
        foreach ($element in @($node) + @(Get-Descendants $node)) {
            if (!($element -is [Windows.DependencyObject])) { continue }
            $values = $element.GetLocalValueEnumerator()
            while ($values.MoveNext()) {
                $expression = [Windows.Data.BindingOperations]::GetBindingExpressionBase($element,$values.Current.Property)
                if ($expression -is [Windows.Data.BindingExpression] -and $expression.ParentBinding.Path) { $expression.ParentBinding.Path.Path }
            }
        }
    }
    $settingsObject = $settingsModel.Settings
    $before = [Newtonsoft.Json.JsonConvert]::SerializeObject($settingsObject)
    $settingsView = [LandingPage.LandingPageSettingsView]::new(); $settingsView.DataContext = $settingsModel
    $settingsHost = [Windows.Controls.Border]::new(); $settingsHost.Width = 560; $settingsHost.Height = 700; $settingsHost.HorizontalAlignment = 'Left'; $settingsHost.VerticalAlignment = 'Top'; $settingsHost.Child = $settingsView
    [void]$view.Content.Children.Add($settingsHost); $window.UpdateLayout(); Pump-For 100
    $tabs = $settingsView.FindName('SettingsTabs')
    $names = @($tabs.Items | ForEach-Object Name)
    if (($names -join ',') -ne 'GeneralTab,DashboardTab,NavigationTab,ShortcutsTab,EditModeTab,PerformanceTab,CoversTab,BackgroundTab,PlayniteChromeTab,TransitionsTab,IntroTab,ExtensionsTab,ToolsTab') { throw "Settings pages are not the expected thirteen: $($names -join ',')" }
    if ($tabs.Tag -ne 'Narrow') { throw 'At 560px the page list should move above the content' }
    $groups = @($tabs.Items | Where-Object { $_.Tag } | ForEach-Object { $_.Name + '=' + $_.Tag }) -join ','
    if ($groups -ne 'GeneralTab=Behaviour,CoversTab=Look and feel,ExtensionsTab=Integrations,ToolsTab=Maintenance') { throw "Settings page groups are wrong: $groups" }
    # Step 25.9: the Extensions page has one tab per extension (pills), Splash Plus first, holding the game launch editor.
    $extensionTabs = $settingsView.FindName('ExtensionTabs')
    if (!$extensionTabs -or !$extensionTabs.Pills -or (@($extensionTabs.Pages | ForEach-Object Header) -join ',') -ne 'Splash Plus,Extra Metadata,HowLongToBeat,Steam News,Screenshot Utilities,Steam Screenshots,ImageRotater,UniPlaySong,Music,Wrapped' -or @($extensionTabs.Pages | Select-Object -Skip 1 | Where-Object { $_.Header -ne 'Music' -and !($_.Children[0] -is [LandingPage.Controls.ExtensionInfoView]) }).Count -or !($settingsView.FindName('MusicEditor') -is [LandingPage.Views.Settings.MusicSettingsView]) -or !$settingsView.FindName('GameFollowSelector') -or !$settingsView.FindName('UseGameFollowEverywhereButton') -or !($extensionTabs.Pages[0].Children[0] -is [LandingPage.Views.Settings.GameLaunchSettingsView])) { throw 'The Extensions page does not have one tab per extension (Splash Plus with the game launch editor, the others with their information)' }
    # Step 25.16 (owner request): sub tabs instead of sections that fold away, everywhere. Allowed: the color picker's own drop-down
    # and the panel editor's Widget / Appearance switch, which has no visible header.
    $folding = @(Get-ChildItem (Join-Path $root 'source/StartPage') -Recurse -Filter *.xaml | Where-Object { $_.FullName -notmatch '\\(obj|bin)\\' -and $_.Name -ne 'ColorPicker.xaml' } | ForEach-Object { $file = $_; [regex]::Matches([IO.File]::ReadAllText($file.FullName),'<Expander [^>]*') | Where-Object Value -notmatch 'GeneralAppearanceSection' | ForEach-Object { $file.Name } })
    if ($folding.Count) { throw "Folding sections are back in: $($folding -join ', ')" }
    if ((@($settingsView.FindName('BackgroundTabs').Pages | ForEach-Object Header) -join ',') -ne 'Picture,Every page,Widget colors,Window backdrop') { throw 'The Background page has no sub tabs' }
    'PASS: settings and widget editors use sub tabs instead of folding sections.'
    # The Background page and Covers and shelves show Playnite's window live. Nothing there moves the sidebar or offers its options.
    $previewType = [LandingPage.Controls.PlayniteWindowPreview]; $hooks = @{}; foreach ($hook in 'FindWindow','IsDashboardOpen','CanOpenDashboard','OpenDashboard') { $hooks[$hook] = $previewType.GetField($hook,[Reflection.BindingFlags]'NonPublic,Static') }
    $oldHooks = @{}; foreach ($hook in $hooks.Keys) { $oldHooks[$hook] = $hooks[$hook].GetValue($null) }
    $member = { param($target,$name) $previewType.GetProperty($name,[Reflection.BindingFlags]'NonPublic,Instance').GetValue($target) }
    $playnite = [Windows.Window]::new(); $playnite.Width = 800; $playnite.Height = 500; $playnite.Left = -3000; $playnite.ShowActivated = $false; $playnite.Background = 'Purple'; $playnite.Show()
    $script:dashboardOpen = $false; $script:opened = 0
    try {
        $hooks.FindWindow.SetValue($null,[Func[Windows.Window]]{ $playnite }); $hooks.IsDashboardOpen.SetValue($null,[Func[bool]]{ $script:dashboardOpen }); $hooks.CanOpenDashboard.SetValue($null,[Func[bool]]{ $true }); $hooks.OpenDashboard.SetValue($null,[Action]{ $script:opened++; $script:dashboardOpen = $true })
        foreach ($name in 'BackgroundPreview','CoversPreview') {
            $script:dashboardOpen = $false; $tabs.SelectedItem = $settingsView.FindName($name.Replace('Preview','Tab')); Pump-For 500; $live = $settingsView.FindName($name)
            if (!(& $member $live 'IsLive') -or !(& $member $live 'OffersDashboard')) { throw "$name does not show the window, or does not offer to open StartPage" }
            if ([LandingPage.Utils.PlayniteChrome]::PreviewReveal) { throw "$name must leave the sidebar alone" }
            $button = @(Get-Descendants $live | Where-Object { $_ -is [Windows.Controls.Button] })[0]; $button.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent)); Pump-For 300
            if (!$script:dashboardOpen -or (& $member $live 'OffersDashboard') -or (& $member $live 'Message') -notlike '*live*') { throw "$name does not open StartPage" }
        }
        $tabs.SelectedItem = $settingsView.FindName('GeneralTab'); Pump-For 100; if (& $member $live 'IsLive') { throw 'The preview keeps running on another page' }
    } finally { foreach ($hook in $hooks.Keys) { $hooks[$hook].SetValue($null,$oldHooks[$hook]) }; $playnite.Close() }
    'PASS: the Background and Covers pages show Playnite live, offer to open StartPage, and stop when another page is chosen.'
    $paths = [Collections.Generic.HashSet[string]]::new()
    foreach ($tab in $tabs.Items) {
        $tabs.SelectedItem = $tab; Pump-For 120
        $content = $tab.Content
        if ($tab.Name -eq 'ShortcutsTab') {
            $keymapTabs = $settingsView.FindName('KeymapTabs')
            if ($tab.Header -ne 'Keymaps' -or (@($keymapTabs.Pages | ForEach-Object Header) -join ',') -ne 'Keyboard,Controller') {
                throw 'Keymaps must contain separate Keyboard and Controller pages'
            }
            $keymapTabs.ShowPage('Keyboard'); Pump-For 120
            foreach ($path in @(Get-BindingPaths $content)) { [void]$paths.Add($path) }
            $keymapTabs.ShowPage('Controller'); Pump-For 120
            $captureAction = $settingsView.FindName('ControllerCaptureAction')
            $captureAction.SelectedValue = [Windows.Input.Key]::Enter
            if ($captureAction.SelectedValue -ne [Windows.Input.Key]::Enter -or !$settingsView.FindName('ControllerCaptureButton').IsVisible) {
                throw 'The Controller tab must offer an action selector and button capture'
            }
            $binding = @(Get-Descendants $content | Where-Object { $_ -is [Windows.Controls.ComboBox] -and $_.DataContext -is [LandingPage.Settings.ControllerBinding] -and $_.DataContext.Button -eq 'A' })[0]
            if (!$binding -or $binding.SelectedValue -ne [Windows.Input.Key]::Enter) { throw 'Controller keymap did not display the default A action' }
            $label = @(Get-Descendants $content | Where-Object { $_ -is [Windows.Controls.TextBlock] -and $_.DataContext -eq $binding.DataContext -and $_.Text -eq 'A' })[0]
            if (!$label -or $label.Foreground -ne $label.FindResource('TextBrush')) { throw 'The controller button label must use the theme text brush' }
            $binding.SetCurrentValue([Windows.Controls.ComboBox]::SelectedValueProperty,[Windows.Input.Key]::Apps)
            if ($binding.DataContext.Action -ne [Windows.Input.Key]::Apps) { throw 'Changing the controller dropdown did not update its action' }
            $binding.SetCurrentValue([Windows.Controls.ComboBox]::SelectedValueProperty,[Windows.Input.Key]::Enter)
        }
        foreach ($path in @(Get-BindingPaths $content)) { [void]$paths.Add($path) }
        # Step 25.7: the shared background editor binds relative to the settings (DataContext = Settings).
        foreach ($editor in @(Get-Descendants $content | Where-Object { $_ -is [LandingPage.Views.Settings.BackgroundEditorView] })) { foreach ($path in @(Get-BindingPaths $editor)) { [void]$paths.Add('Settings.' + $path) } }
        # Nothing may extend past the visible width of the tab (no clipped controls or sideways scrolling).
        # Content starts after the scroll area padding; the visible edge is padding + viewport width.
        $limit = $content.ViewportWidth; if (!$limit -or $limit -le 0) { $limit = $content.ActualWidth - $content.Padding.Left - $content.Padding.Right }; $limit += $content.Padding.Left
        foreach ($element in @(Get-Descendants $(if ($content -is [Windows.Controls.ContentControl]) { $content.Content } else { $content }) | Where-Object { $_ -is [Windows.FrameworkElement] -and $_.IsVisible -and $_.ActualWidth -gt 0 })) {
            $bounds = $element.TransformToAncestor($content).TransformBounds([Windows.Rect]::new(0,0,$element.ActualWidth,$element.ActualHeight))
            if ($bounds.Right -gt $limit + 1 -and !($element -is [Windows.Controls.Primitives.Popup])) { throw "Tab $($tab.Name) overflows at 560px: $($element.GetType().Name) ends at $([Math]::Round($bounds.Right)) of $([Math]::Round($limit))" }
        }
    }
    $required = 'EnableStartupOverride','StartPage','StartPageOptions','MoveToTopOfList','PreserveWindowedStartupSize','LockLayout','FixGridSize','FixedGridHeight','EnableGlobalProgressBar',
        'EnableNotifications','MinimizeNotificationsOnLaunch','ShowNotificationButtons','EnableTagCreation','SelectedAchievementsProvider',
        'CoverAspectRatio','DownScaleCovers','HideScrollbarInShelves','MaxCoverWidth','ShowTitleOnCover','ShowDetails','SkipGamesInPreviousShelves',
        'EnableGlobalBackground','ShowBackgroundOutsideStartPage','GlobalBackgroundOpacity','BackgroundImageSource','BackgroundImagePath','BackgroundRefreshInterval','AnimationDuration',
        'BlurAmount','OverlayOpacity','NoiseOpacity','BackgroundGameInfoOpacity','ShowCurrentlyPlayedBackground','DisableBlurForCurrentlyPlayed','BackgroundAppearance','StartupIntro','GameLaunch','GlobalTransition','PlayniteChrome','DashboardRespectWindowsAnimations',
        'CheckForUpdatesAutomatically','EnableDashboardDiagnostics'
    $missing = @($required | Where-Object { !$paths.Contains('Settings.' + $_) })
    if ($missing.Count) { throw "Settings without a control: $($missing -join ', ')" }
    foreach ($other in @('OriginalSettingsPath','OriginalImportStatus','DebugLogPath')) { if (!$paths.Contains($other)) { throw "Settings window lost the $other binding" } }
    $dead = @('NumberOfGames','ShowClock','ShowMostPlayedGames','EnableGameActivity','ShowRecentAchievements','KeepInMemory') | Where-Object { $paths.Contains('Settings.' + $_) }
    if ($dead.Count) { throw "Options that no longer affect the dashboard are shown: $($dead -join ', ')" }
    'PASS: twelve pages in four groups, every live setting has a control, legacy options with no effect are hidden, and no page overflows at 560px (pages listed above).'

    # Wide: the pages sit in a left column (like PlayniteAchievements) and the content still fits.
    $settingsHost.Width = 1000; $window.UpdateLayout(); Pump-For 120
    if ($tabs.Tag) { throw 'At 1000px the page list should be a left column' }
    $navBorder = $tabs.Template.FindName('NavBorder',$tabs)
    if ($navBorder.ActualWidth -lt 150 -or $navBorder.ActualHeight -lt 200) { throw "The left page column is missing: $($navBorder.ActualWidth)x$($navBorder.ActualHeight)" }
    foreach ($tab in $tabs.Items) {
        $tabs.SelectedItem = $tab; Pump-For 80
        $content = $tab.Content
        $limit = $content.ViewportWidth; if (!$limit -or $limit -le 0) { $limit = $content.ActualWidth - $content.Padding.Left - $content.Padding.Right }; $limit += $content.Padding.Left
        foreach ($element in @(Get-Descendants $(if ($content -is [Windows.Controls.ContentControl]) { $content.Content } else { $content }) | Where-Object { $_ -is [Windows.FrameworkElement] -and $_.IsVisible -and $_.ActualWidth -gt 0 })) {
            $bounds = $element.TransformToAncestor($content).TransformBounds([Windows.Rect]::new(0,0,$element.ActualWidth,$element.ActualHeight))
            if ($bounds.Right -gt $limit + 1 -and !($element -is [Windows.Controls.Primitives.Popup])) { throw "Page $($tab.Name) overflows at 1000px: $($element.GetType().Name) ends at $([Math]::Round($bounds.Right)) of $([Math]::Round($limit))" }
        }
    }
    # Search hides pages without a match and opens the first match.
    $tabs.SelectedItem = $settingsView.FindName('GeneralTab'); Pump-For 40
    $search = $settingsView.FindName('SettingsSearch')
    $search.Text = 'swipe'; Pump-For 40
    $visible = @($tabs.Items | Where-Object { $_.Visibility -eq 'Visible' } | ForEach-Object Name)
    if (($visible -join ',') -ne 'NavigationTab' -or $tabs.SelectedItem.Name -ne 'NavigationTab') { throw "Search for swipe shows $($visible -join ',') and opens $($tabs.SelectedItem.Name)" }
    $search.Text = 'restart playnite'; Pump-For 40
    if (@($tabs.Items | Where-Object { $_.Visibility -eq 'Visible' } | ForEach-Object Name) -notcontains 'DashboardTab') { throw 'Search with two words missed the restart option' }
    # The match is on a sub tab: that tab comes forward, also on a page chosen from the results.
    $search.Text = 'mica'; Pump-For 40
    if ($tabs.SelectedItem.Name -ne 'BackgroundTab' -or $settingsView.FindName('BackgroundTabs').CurrentPage -ne 'Window backdrop') { throw "Search for mica opens $($tabs.SelectedItem.Name) / $($settingsView.FindName('BackgroundTabs').CurrentPage)" }
    $search.Text = 'hover delay'; Pump-For 40
    if ($settingsView.FindName('GeneralTab').Visibility -ne 'Visible') { throw 'Search missed the hover delay' }
    $tabs.SelectedItem = $settingsView.FindName('GeneralTab'); Pump-For 40; if ($settingsView.FindName('GeneralTabs').CurrentPage -ne 'Game widgets') { throw 'Search does not open the sub tab with the match' }
    $search.Text = 'zzqx'; Pump-For 40
    if (@($tabs.Items | Where-Object { $_.Visibility -eq 'Visible' }).Count -ne 0 -or $settingsView.FindName('SearchStatus').Text -ne 'No matching settings') { throw 'A search without matches did not say so' }
    $search.Text = ''; Pump-For 40
    if (@($tabs.Items | Where-Object { $_.Visibility -ne 'Visible' }).Count) { throw 'Clearing the search did not show every page again' }
    $settingsHost.Width = 560; $window.UpdateLayout(); Pump-For 60
    'PASS: wide window shows the page column without overflow; search filters pages by their settings, reports no matches and clears.'

    if ([Newtonsoft.Json.JsonConvert]::SerializeObject($settingsObject) -ne $before) { throw 'Opening the settings window changed saved settings' }
    $tabs.SelectedItem = $settingsView.FindName('CoversTab'); Pump-For 80
    $coverWidth = $settingsView.FindName('DefaultCoverWidthSlider'); $original = Get-Setting $settingsObject 'MaxCoverWidth'
    $coverWidth.Slider.Value = 173; Pump-For 30
    if ((Get-Setting $settingsObject 'MaxCoverWidth') -ne 173) { throw 'Default cover width slider does not save' }
    Set-Setting $settingsObject 'MaxCoverWidth' $original; Pump-For 30
    if ($coverWidth.NumberBox.Value -ne $original) { throw 'Default cover width slider does not follow the setting' }
    # Transitions tab: the global transition editor edits the same transition the dashboard uses, with the saved presets and no preview.
    $tabs.SelectedItem = $settingsView.FindName('TransitionsTab'); Pump-For 80
    $globalEditor = $settingsView.FindName('GlobalTransitionEditor')
    $globalTransition = Get-Setting $settingsObject 'GlobalTransition'
    if (![object]::ReferenceEquals($globalEditor.DataContext,$globalTransition) -or ![object]::ReferenceEquals($globalEditor.PresetLibrary,(Get-Setting $settingsObject 'DashboardTransitionPresets')) -or !$globalEditor.PreviewInBox -or $globalEditor.FindName('PreviewArea').Visibility -ne 'Visible') { throw 'Transitions tab does not edit the global transition with the saved presets and a preview box' }
    $originalDuration = Get-Setting $settingsObject 'DashboardTransitionMilliseconds'
    $globalTransition.DurationMs = 345; Pump-For 30
    if ((Get-Setting $settingsObject 'DashboardTransitionMilliseconds') -ne 345) { throw 'Global transition editor does not save into the transition settings' }
    Set-Setting $settingsObject 'DashboardTransitionMilliseconds' $originalDuration; Pump-For 30
    # Preview plays in the box between the two sample pages (no dashboard behind the settings window).
    $box = $globalEditor.FindName('PreviewBox'); $wasFirst = $box.ShowingFirst
    $originalEffect = Get-Setting $settingsObject 'DashboardTransition'
    Set-Setting $settingsObject 'DashboardTransition' ([LandingPage.DashboardTransition]::Wipe); Set-Setting $settingsObject 'DashboardTransitionMilliseconds' 80
    $preview = $globalEditor.PreviewInBoxAsync(); $until = [datetime]::UtcNow.AddSeconds(10)
    while (!$preview.IsCompleted) { if ([datetime]::UtcNow -gt $until) { throw 'The settings preview did not finish' }; Pump-For 20 }
    if ($box.ShowingFirst -eq $wasFirst -or $box.IsPlaying -or $box.LastPlayer.ActiveTransition -ne [LandingPage.DashboardTransition]::Wipe) { throw 'The settings preview did not play the global transition between the sample pages' }
    Set-Setting $settingsObject 'DashboardTransition' $originalEffect; Set-Setting $settingsObject 'DashboardTransitionMilliseconds' $originalDuration; Pump-For 30
    'PASS: the Transitions tab edits the global page transition with the shared saved presets and previews it in a box.'
    [void]$view.Content.Children.Remove($settingsHost)
    'PASS: opening the window keeps saved settings unchanged and its controls save and follow settings.'

    # Polished English labels: no trailing colons or "Shelve" spelling in the settings labels.
    [xml]$strings = Get-Content (Join-Path $windowTestRoot 'source\StartPage\Localization\en_US.xaml') -Raw -Encoding UTF8
    $text = @{}; foreach ($node in $strings.DocumentElement.ChildNodes) { if ($node.Key) { $text[$node.Key] = $node.InnerText } }
    foreach ($key in 'LOC_SPG_BlurAmount','LOC_SPG_OverlayOpacity','LOC_SPG_NoiseOpacity','LOC_SPG_BackgroundGameInfoOpacity','LOC_SPG_BackgroundAnimationDuration','LOC_SPG_BackgroundRefreshInterval','LOC_SPG_BackgroundImageSource','LOC_SPG_BackgroundImagePath','LOC_SPG_FixGridHeight','LOC_SPG_HideShelveScrollbar') {
        if (!$text.ContainsKey($key) -or $text[$key].TrimEnd() -match ':$' -or $text[$key] -match 'Shelve') { throw "Label $key is not polished: '$($text[$key])'" }
    }
    'PASS: settings labels use sentence case without trailing colons.'
    # Step 25.11 (owner request): the window the settings open in widens so the page list sits on the left, and gets its
    # own minimum width back when the settings close.
    $settingsWindow = [Windows.Window]::new(); $settingsWindow.Width = 500; $settingsWindow.Height = 500; $settingsWindow.Left = -3000; $settingsWindow.ShowActivated = $false; $settingsWindow.MinWidth = 200
    $wideView = [LandingPage.LandingPageSettingsView]::new(); $wideView.DataContext = $settingsModel; $settingsWindow.Content = $wideView
    $settingsWindow.Show(); Pump-For 200
    if ($wideView.ActualWidth -lt [LandingPage.LandingPageSettingsView]::NarrowWidth -or $wideView.FindName('SettingsTabs').Tag -eq 'Narrow' -or $settingsWindow.MinWidth -lt [LandingPage.LandingPageSettingsView]::NarrowWidth) { throw "The settings window did not widen for the page list on the left (page $($wideView.ActualWidth), window $($settingsWindow.ActualWidth), minimum $($settingsWindow.MinWidth))" }
    $settingsWindow.Content = $null; Pump-For 50
    if ($settingsWindow.MinWidth -ne 200) { throw "The window's own minimum width was not given back ($($settingsWindow.MinWidth))" }
    $settingsWindow.Close()
    'PASS: the settings window opens wide enough for the page list on the left, cannot be made narrower while open, and gets its own minimum width back.'
    # Step 25.11 (owner request): the size the window had when the settings were closed comes back next time (also after a restart).
    $sizeFile = Join-Path ([IO.Path]::GetTempPath()) ('startpage-settings-window-' + [Guid]::NewGuid().ToString('N') + '.json')
    [LandingPage.LandingPageSettingsView]::WindowSizeFileOverride = $sizeFile
    try {
        $first = [Windows.Window]::new(); $first.Width = 500; $first.Height = 400; $first.Left = -3000; $first.Top = 0; $first.ShowActivated = $false
        $first.Content = [LandingPage.LandingPageSettingsView]::new(); $first.Content.DataContext = $settingsModel; $first.Show(); Pump-For 150
        $first.Width = 1000; $first.Height = 650; Pump-For 80
        $first.Content = $null; Pump-For 50; $first.Close()
        if (!(Test-Path $sizeFile)) { throw 'The settings window size was not saved' }
        $second = [Windows.Window]::new(); $second.Width = 500; $second.Height = 400; $second.Left = -3000; $second.Top = 0; $second.ShowActivated = $false
        $second.Content = [LandingPage.LandingPageSettingsView]::new(); $second.Content.DataContext = $settingsModel; $second.Show(); Pump-For 150
        if ([Math]::Abs($second.ActualWidth - 1000) -gt 2 -or [Math]::Abs($second.ActualHeight - 650) -gt 2) { throw "The saved size did not come back ($($second.ActualWidth) x $($second.ActualHeight))" }
        $second.Content = $null; Pump-For 50; $second.Close()
        'PASS: the settings window opens again at the size it had when the settings were last closed.'
    } finally { [LandingPage.LandingPageSettingsView]::WindowSizeFileOverride = $null; Remove-Item $sizeFile -ErrorAction SilentlyContinue }

'@
Invoke-Expression ($prefix + "`n" + $body + "`n" + $cleanup)
