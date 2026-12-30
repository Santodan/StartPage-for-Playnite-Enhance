# Run -STA. Step 25.2 second pass: renders the real shelf and Most Played views and checks the new look options
# (spacing, corners, border, own cover shape, fading, buttons, shelf name, empty shelves, Most Played headings/badges/hover).
# Reuses the in-memory API/window fixture of Test-DashboardPages.ps1 for the theme resources and the plugin instance.
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$fixture = Get-Content (Join-Path $PSScriptRoot 'Test-DashboardPages.ps1') -Raw
$marker = '    $window.Show()'
$prefix = $fixture.Substring(0,$fixture.IndexOf($marker)+$marker.Length)
$lookTestRoot = Split-Path $PSScriptRoot -Parent
$prefix = $prefix.Replace('$root = Split-Path $PSScriptRoot -Parent','$root = $lookTestRoot')
$cleanup = $fixture.Substring($fixture.LastIndexOf('} finally {'))
$body = @'
    function Flush-Look { try { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle); $window.UpdateLayout() } catch { $e = $_.Exception; $m = ''; while ($e) { $m += ' | ' + $e.Message; $e = $e.InnerException }; throw ('FLUSH' + $m) } }
    function Get-Tree($node) { $count = [Windows.Media.VisualTreeHelper]::GetChildrenCount($node); for($i = 0; $i -lt $count; $i++) { $child = [Windows.Media.VisualTreeHelper]::GetChild($node,$i); $child; Get-Tree $child } }
    function Find-Visual($root,[string]$name) { @(Get-Tree $root | Where-Object { $_ -is [Windows.FrameworkElement] -and $_.Name -eq $name }) }
    function Host-Look($element,$width,$height) { $border = [Windows.Controls.Border]::new(); $border.Width = $width; $border.Height = $height; $border.HorizontalAlignment = 'Left'; $border.VerticalAlignment = 'Top'; $border.Child = $element; [void]$view.Content.Children.Add($border); Flush-Look; $border }
    function Check-CoverClicks($widget,$item,$look) {
        $flags = [Reflection.BindingFlags]'Instance,NonPublic'
        $single = $widget.GetType().GetMethod('ListBoxItem_MouseUp',$flags)
        $double = $widget.GetType().GetMethod('ListBoxItem_MouseDoubleClick',$flags)
        $timer = $widget.GetType().GetField('dispatcherTimer',[Reflection.BindingFlags]'Static,NonPublic')
        $model = $item.DataContext
        $open = $model.OpenCommand; $start = $model.StartCommand
        $script:opened = 0; $script:started = 0
        $model.GetType().GetProperty('OpenCommand').SetValue($model,[Playnite.SDK.RelayCommand]::new([Action]{ $script:opened++ }))
        $model.GetType().GetProperty('StartCommand').SetValue($model,[Playnite.SDK.RelayCommand]::new([Action]{ $script:started++ }))
        $oldClick = $look.ClickAction; $oldDoubleClick = $look.DoubleClickAction
        try {
            $look.ClickAction = 'Play'; $look.DoubleClickAction = 'Play'
            foreach ($name in @('InfoButton','PlayButton')) {
                $button = @(Find-Visual $item $name)[0]
                $hit = $button.InputHitTest([Windows.Point]::new(1,1))
                if (!$hit) { throw "$name padding is not clickable (visible=$($button.IsVisible), size=$($button.ActualWidth)x$($button.ActualHeight), parent=$($button.Parent))" }
                # Hit-test through the whole card, including overlapping artwork and metadata.
                foreach ($localPoint in @([Windows.Point]::new(1,1),[Windows.Point]::new($button.ActualWidth / 2,$button.ActualHeight / 2))) {
                    $point = $button.TranslatePoint($localPoint,$item)
                    $source = $item.InputHitTest($point)
                    $ancestor = $source
                    while ($ancestor -and $ancestor -ne $button) { $ancestor = [Windows.Media.VisualTreeHelper]::GetParent($ancestor) }
                    if ($ancestor -ne $button) { throw "$name is covered by another visual: $source" }
                    $args = [Windows.Input.MouseButtonEventArgs]::new([Windows.Input.Mouse]::PrimaryDevice,0,[Windows.Input.MouseButton]::Left)
                    $args.RoutedEvent = [Windows.UIElement]::PreviewMouseLeftButtonDownEvent
                    $args.Source = $source
                    [void]$single.Invoke($widget,@($item,$args))
                    if ($timer.GetValue($null) -and $timer.GetValue($null).IsEnabled) { throw "$name scheduled a cover click" }
                    [void]$double.Invoke($widget,@($item,$args))
                    if ($script:opened -ne 0 -or $script:started -ne 0) { throw "$name ran a cover double-click" }
                }
            }
            $info = @(Find-Visual $item 'InfoButton')[0]; $play = @(Find-Visual $item 'PlayButton')[0]
            $info.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent,$info))
            $play.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent,$play))
            if ($script:opened -ne 1 -or $script:started -ne 1) { throw 'Explicit Info and Play buttons did not run their own commands' }
            $args = [Windows.Input.MouseButtonEventArgs]::new([Windows.Input.Mouse]::PrimaryDevice,0,[Windows.Input.MouseButton]::Left)
            $args.RoutedEvent = [Windows.UIElement]::PreviewMouseLeftButtonDownEvent
            $args.Source = @(Find-Visual $item 'CoverImage')[0]
            $look.ClickAction = 'OpenInLibrary'
            [void]$single.Invoke($widget,@($item,$args))
            if (!$timer.GetValue($null).IsEnabled) { throw 'Cover single-click was suppressed' }
            [void]$widget.GetType().GetMethod('DispatcherTimer_Tick',[Reflection.BindingFlags]'Static,NonPublic').Invoke($null,@($null,[EventArgs]::Empty))
            [void]$double.Invoke($widget,@($item,$args))
            if ($script:opened -ne 2 -or $script:started -ne 2) { throw 'Cover click settings stopped working' }
        } finally {
            if ($timer.GetValue($null)) { $timer.GetValue($null).Stop() }
            $look.ClickAction = $oldClick; $look.DoubleClickAction = $oldDoubleClick
            $model.GetType().GetProperty('OpenCommand').SetValue($model,$open)
            $model.GetType().GetProperty('StartCommand').SetValue($model,$start)
        }
    }
    # Theme resources the shelf and Most Played templates use that the dashboard fixture does not define.
    $cover = [Windows.Media.DrawingImage]::new([Windows.Media.GeometryDrawing]::new([Windows.Media.Brushes]::Gray,$null,[Windows.Media.RectangleGeometry]::new([Windows.Rect]::new(0,0,2,3))))
    $nullImage = [DashboardTestNullConverter]::new()
    foreach($pair in @(@('DefaultGameCover',$cover),@('ImageStringToImageConverter',$nullImage),@('ImageStringToImageConverterCached',$nullImage),@('ListToStringConverter',$nullImage),@('DateTimeToLastPlayedConverter',$nullImage),@('PlayTimeToStringConverter',$nullImage),@('NormalBrush',[Windows.Media.Brushes]::DimGray),
        @('GridItemBackgroundBrush',[Windows.Media.Brushes]::Black),@('FontSizeLarge',[double]20),@('PopupBackgroundBrush',[Windows.Media.Brushes]::Black),@('NormalBorderBrush',[Windows.Media.Brushes]::DimGray),
        @('WarningBrush',[Windows.Media.Brushes]::Orange),@('GlyphBrush',[Windows.Media.Brushes]::White))) {
        if(!$app.Resources.Contains($pair[0])) { $app.Resources.Add($pair[0],$pair[1]) }
    }
    foreach($type in @([Windows.Controls.ListBox],[Windows.Controls.ListBoxItem],[Windows.Controls.GroupBox],[Windows.Controls.Primitives.ToggleButton],[Windows.Controls.TextBlock],[Windows.Controls.CheckBox],[Windows.Controls.RadioButton])) {
        if(!$app.Resources.Contains($type)) { $app.Resources.Add($type,[Windows.Style]::new($type)) }
    }

    # Shelf: three games, one of them not installed, rendered through the real ShelveView.
    $shelfGames = [Collections.ObjectModel.ObservableCollection[LandingPage.Models.GameModel]]::new()
    $lookGames = [Collections.Generic.List[Playnite.SDK.Models.Game]]::new()
    foreach($index in 1..3) { $g = [Playnite.SDK.Models.Game]::new(); $g.Name = "Look game $index"; $g.IsInstalled = $index -ne 2; $lookGames.Add($g) }
    $shelf = [LandingPage.Models.ShelveProperties]::new(); $shelf.Name = 'Look shelf'; $shelf.GroupBy = [LandingPage.Models.GroupingField]::None
    $shelfWidget = [LandingPage.Settings.ShelvesSettings]::new(); $shelfWidget.MaxCoverWidth = 100; $shelfWidget.HorizontalLabels = $true
    $shelfModel = [LandingPage.ViewModels.ShelveViewModel].GetConstructors()[0].Invoke([object[]]@($shelf,$shelfWidget,$api,$null,$shelfGames))
    $applySelection = [LandingPage.ViewModels.ShelveViewModel].GetMethod('ApplyGameSelection',[Reflection.BindingFlags]'Instance,NonPublic',$null,[Type[]]@([Collections.Generic.IList[Playnite.SDK.Models.Game]]),$null)
    [void]$applySelection.Invoke($shelfModel,@(,$lookGames))
    try { $shelfView = [LandingPage.Views.ShelveView]::new() } catch { $detail = $_.Exception; while ($detail.InnerException) { $detail = $detail.InnerException }; throw ('Shelf view does not load: ' + $detail.Message) }
    $shelfView.DataContext = $shelfModel
    $shelfHost = Host-Look $shelfView 700 320
    # Startup speed: the large settings editor is built when the shelf's settings first open, once, and edits this shelf.
    $editorHost = $shelfView.Template.FindName('ShelfEditorHost',$shelfView)
    if ($null -eq $editorHost -or $null -ne $editorHost.Content) { throw 'The shelf builds its settings editor before it is opened' }
    $settingsPopup = $shelfView.Template.FindName('SettingsPopup',$shelfView)
    $settingsPopup.IsOpen = $true; Flush-Look
    $firstEditor = $editorHost.Content
    if ($firstEditor -isnot [LandingPage.Views.Settings.ShelfEditorView] -or !([object]::ReferenceEquals($firstEditor.DataContext,$shelfModel))) { throw 'Opening the shelf settings does not show its editor' }
    $settingsPopup.IsOpen = $false; Flush-Look; $settingsPopup.IsOpen = $true; Flush-Look
    if (![object]::ReferenceEquals($editorHost.Content,$firstEditor)) { throw 'Reopening the shelf settings builds the editor again' }
    $settingsPopup.IsOpen = $false; Flush-Look
    $items = @(0..2 | ForEach-Object { $shelfView.GameListBox.ItemContainerGenerator.ContainerFromIndex($_) })
    if(@($items | Where-Object { $_ -eq $null }).Count) { throw 'Shelf games were not rendered' }
    if($items[0].Margin.Left -ne 7) { throw ('Default space around games changed: ' + $items[0].Margin) }
    $border = @(Find-Visual $items[0] 'CoverBorder')[0]
    if($border.CornerRadius.TopLeft -ne 10 -or $border.BorderThickness.Left -ne 0) { throw 'Default cover corners or border changed' }
    $imageGrid = @(Find-Visual $items[0] 'ImageGrid')[0]
    if([Math]::Abs($imageGrid.ActualHeight - 100 / [LandingPage.LandingPageSettings].GetProperty('CoverAspectRatio').GetValue($settingsModel.Settings)) -gt 1) { throw ('Cover height does not follow the shared shape: ' + $imageGrid.ActualHeight) }
    $content = @(Find-Visual $items[1] 'GameContent')[0]
    if($content.Opacity -ne 1) { throw 'A game that is not installed is faded by default' }
    $nameText = $shelfView.Template.FindName('ShelfNameText',$shelfView)
    if($nameText.Text -ne 'Look shelf' -or $nameText.FontWeight -ne [Windows.FontWeights]::Bold) { throw 'Default shelf name text changed' }
    'PASS: a rendered shelf keeps its earlier spacing, corners, border, cover shape, opacity and name.'
    # Step 25.11 (owner reports: black flashes in shelves, the ready badge outside the rounded corner): the cover row is rounded
    # by a clip (no VisualBrush opacity mask, which could draw a black frame inside the hover effect's copy of the cover), and
    # the installed / not installed badges sit inside the cover so its rounded corner clips them.
    function Get-Descendants($root) { for($i = 0; $i -lt [Windows.Media.VisualTreeHelper]::GetChildrenCount($root); $i++) { $child = [Windows.Media.VisualTreeHelper]::GetChild($root,$i); $child; Get-Descendants $child } }
    if($imageGrid.OpacityMask -ne $null -or !($imageGrid.Clip -is [Windows.Media.RectangleGeometry]) -or $imageGrid.Clip.RadiusX -ne 10) { throw 'The cover row is not rounded by a clip' }
    $badges = @(Get-Descendants $imageGrid | Where-Object { $_ -is [Windows.Controls.Border] -and $_.HorizontalAlignment -eq 'Right' -and $_.VerticalAlignment -eq 'Top' -and $_.CornerRadius.TopLeft -eq 10 })
    if($badges.Count -lt 2) { throw "The installed / not installed badges are not inside the cover ($($badges.Count))" }
    'PASS: the cover row is rounded by a clip and its ready / not installed badges are clipped by the cover''s rounded corner.'
    # The details popup stays open from one game to the next (it closes a moment after the mouse leaves all games).
    $shelvesModel = [Runtime.Serialization.FormatterServices]::GetUninitializedObject([LandingPage.ViewModels.ShelvesViewModel])
    $shelvesModel.ShowDetails = $true; $shelvesModel.RequestHideDetails()
    if(!$shelvesModel.HidePending -or !$shelvesModel.ShowDetails) { throw 'Leaving a game should only ask the popup to close' }
    $shelvesModel.CancelHideDetails(); $until = [datetime]::UtcNow.AddMilliseconds(300); while([datetime]::UtcNow -lt $until) { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ContextIdle); Start-Sleep -Milliseconds 20 }
    if(!$shelvesModel.ShowDetails) { throw 'Entering the next game in time should keep the popup open' }
    $shelvesModel.RequestHideDetails(); $until = [datetime]::UtcNow.AddMilliseconds(600); while([datetime]::UtcNow -lt $until -and $shelvesModel.ShowDetails) { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ContextIdle); Start-Sleep -Milliseconds 20 }
    if($shelvesModel.ShowDetails) { throw 'The popup did not close after the mouse left the games' }
    'PASS: the details popup stays open while the mouse moves from game to game and closes a moment after it leaves them.'
    # Step 25.7 (owner request): the hover popup shows the trailer (as before) or the background image only, with its opacity.
    $popupOptions = [LandingPage.Settings.ShelvesSettings]::new()
    if($popupOptions.PopupMedia -ne 'Trailer' -or $popupOptions.PopupImageOpacity -ne .3) { throw 'The popup must keep the trailer and the faded image by default' }
    $legacyPopup = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"ShowDetails":true,"TrailerVolume":0.4}',[LandingPage.Settings.ShelvesSettings])
    if($legacyPopup.PopupMedia -ne 'Trailer' -or $legacyPopup.PopupImageOpacity -ne .3 -or $legacyPopup.TrailerVolume -ne .4) { throw 'Older shelf widgets do not load with the earlier popup' }
    $popupOptions.PopupImageOpacity = 4; $popupOptions.PopupMedia = [Enum]::ToObject([LandingPage.Settings.ShelfPopupMedia],9)
    if($popupOptions.PopupImageOpacity -ne 1 -or $popupOptions.PopupMedia -ne 'Trailer') { throw 'Popup options are not limited' }
    $popupOptions.PopupMedia = 'BackgroundImage'; if([LandingPage.Models.DashboardProfiles]::Clone($popupOptions).PopupMedia -ne 'BackgroundImage') { throw 'The popup choice does not round-trip' }
    'PASS: the details popup keeps the trailer by default, can show the background image only, limits its image opacity and loads older widgets unchanged.'

    # Step 25.12: the popup's own settings (parts and order, size and position, timing, background, text) with per-shelf copies.
    function Pump-Look([int]$ms) { $until = [datetime]::UtcNow.AddMilliseconds($ms); while([datetime]::UtcNow -lt $until) { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ContextIdle); Start-Sleep -Milliseconds 20 } }
    $p = [LandingPage.Settings.ShelvesSettings]::new().Popup
    if($p.Parts -ne 'Header,Source,Features,Playtime,LastPlayed' -or $p.Width -ne 462 -or $p.HeightMode -ne 'MatchCover' -or $p.Placement -ne 'Right' -or $p.Media -ne 'Trailer' -or $p.CloseDelayMs -ne 160 -or $p.OpenDelayMs -ne 0 -or $p.TrailerDelayMs -ne 250 -or $p.CornerRadius -ne 7 -or !$p.ThemeBackground -or $p.TitleSize -ne 18 -or $p.TextUseColor -or $p.Overflow -ne 'Scroll' -or !$p.AchievementShelfLook -or $p.AchievementLook -eq $null -or !$p.TrailerFromSteam -or $p.Overlay) { throw 'The popup defaults are not the earlier popup' }
    $legacy = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"ShowDetails":true,"PopupMedia":1,"PopupImageOpacity":0.6,"TrailerVolume":0.2}',[LandingPage.Settings.ShelvesSettings])
    if($legacy.Popup.Media -ne 'BackgroundImage' -or $legacy.Popup.ImageOpacity -ne .6 -or $legacy.Popup.Volume -ne .2) { throw 'Step 25.7 popup options are not moved into the popup settings' }
    $parsed = [LandingPage.Settings.ShelfPopupSettings]::Parse('Genres,!Header,Unknown,Genres,Scores')
    if($parsed.Count -ne [Enum]::GetValues([LandingPage.Settings.ShelfPopupPart]).Count -or $parsed[0].Part -ne 'Genres' -or !$parsed[0].Show -or $parsed[1].Part -ne 'Header' -or $parsed[1].Show -or $parsed[2].Part -ne 'Scores' -or @($parsed | Where-Object Show).Count -ne 2) { throw 'Popup parts are not parsed (order, hidden, unknown, duplicates, missing)' }
    $p.Width = 5; $p.Height = 99999; $p.Gap = -4; $p.Placement = [Enum]::ToObject([LandingPage.Settings.ShelfPopupPlacement],42); $p.BorderColor = 'not a color'; $p.DescriptionLines = 0
    if($p.Width -ne 200 -or $p.Height -ne 1000 -or $p.Gap -ne 0 -or $p.Placement -ne 'Right' -or $p.BorderColor -ne '#60FFFFFF' -or $p.DescriptionLines -ne 1) { throw 'Popup options are not limited' }
    $p.ResetToDefaults(); if($p.Width -ne 462 -or $p.Parts -ne 'Header,Source,Features,Playtime,LastPlayed') { throw 'Reset does not restore the popup' }
    $p.MovePart('Features',-1); $p.SetPart('Genres',$true); $p.SetPart('Source',$false)
    if(($p.VisibleParts() -join ',') -ne 'Header,Features,Playtime,LastPlayed,Genres') { throw ('Moving or showing popup parts failed: ' + ($p.VisibleParts() -join ',')) }
    $saved = [LandingPage.Settings.ShelvesSettings]::new(); $saved.Popup.Width = 520; $saved.Popup.Media = 'Glass'; $saved.Popup.Parts = 'Description,Header'
    $own = [LandingPage.Models.ShelveProperties]::new(); $own.PopupOverride = $saved.Popup.Copy(); $own.PopupOverride.Placement = 'Below'; [void]$saved.ShelveProperties.Add($own)
    $copy = [LandingPage.Models.DashboardProfiles]::Clone($saved)
    if($copy.Popup.Width -ne 520 -or $copy.Popup.Media -ne 'Glass' -or $copy.PopupMedia -ne 'Glass' -or ($copy.Popup.VisibleParts() -join ',') -ne 'Description,Header' -or $copy.ShelveProperties[0].PopupOverride.Placement -ne 'Below' -or $saved.Popup.Placement -ne 'Right') { throw 'Popup settings or a shelf''s own popup do not round-trip' }
    if([LandingPage.Models.ShelveProperties]::AffectsGameSelection('PopupOverride')) { throw 'A shelf''s own popup must not query the library again' }
    $shelfVm = [Runtime.Serialization.FormatterServices]::GetUninitializedObject([LandingPage.ViewModels.ShelveViewModel])
    $shelfVm.ShelveProperties = [LandingPage.Models.ShelveProperties]::new(); $shelfVm.ShelveSettings = $saved
    if($shelfVm.HasOwnPopup -or !([object]::ReferenceEquals($shelfVm.EffectivePopup,$saved.Popup))) { throw 'A shelf without its own popup must use the widget''s' }
    $shelfVm.HasOwnPopup = $true
    if(!$shelfVm.HasOwnPopup -or [object]::ReferenceEquals($shelfVm.EffectivePopup,$saved.Popup) -or $shelfVm.EffectivePopup.Width -ne 520) { throw 'Own popup settings do not start from a copy of the widget''s' }
    $shelfVm.HasOwnPopup = $false; if($shelfVm.ShelveProperties.PopupOverride -ne $null) { throw 'Turning own popup settings off does not go back to the widget''s' }
    # Owner request: one switch first on the Popup tab. Turning it on while the widget's popup is off keeps the widget's other shelves off.
    [void]$saved.ShelveProperties.Add($shelfVm.ShelveProperties); $saved.ShowDetails = $false
    if($shelfVm.ShowPopup) { throw 'The shelf shows the popup although the widget''s popup is off' }
    $shelfVm.ShowPopup = $true
    if(!$shelfVm.ShowPopup -or !$saved.ShowDetails -or $own.HoverShowDetails) { throw 'Turning the popup on for one shelf must not turn it on for the other shelves' }
    $shelfVm.ShowPopup = $false; if($shelfVm.ShelveProperties.HoverShowDetails -or !$saved.ShowDetails) { throw 'Turning the popup off for one shelf must only change that shelf' }
    'PASS: popup settings default to the earlier popup, move the step 25.7 options, parse/limit/reset parts and values, and round-trip with per-shelf copies.'

    # Open and close delays (the close delay follows the hovered shelf's popup settings).
    $delays = [Runtime.Serialization.FormatterServices]::GetUninitializedObject([LandingPage.ViewModels.ShelvesViewModel])
    $delays.PopupSettings = [LandingPage.Settings.ShelfPopupSettings]::new(); $delays.PopupSettings.CloseDelayMs = 400
    $delays.RequestShowDetails(250); if($delays.ShowDetails -or !$delays.ShowPending) { throw 'The popup must wait for the open delay' }
    $delays.RequestHideDetails(); Pump-Look 400; if($delays.ShowDetails) { throw 'Leaving the game before the open delay must not open the popup' }
    $delays.RequestShowDetails(250); Pump-Look 450; if(!$delays.ShowDetails) { throw 'The popup did not open after the delay' }
    $delays.RequestShowDetails(250); if(!$delays.ShowDetails) { throw 'An open popup must move to the next game at once' }
    $delays.RequestHideDetails(); Pump-Look 220; if(!$delays.ShowDetails) { throw 'The close delay setting is not used' }
    Pump-Look 400; if($delays.ShowDetails) { throw 'The popup did not close after the close delay' }
    'PASS: the popup opens after its open delay (not when the pointer left first), follows the next game at once and closes after its close delay.'

    # The popup itself: parts in order, look, size and placement, trailer only once the pointer rests.
    $popup = [LandingPage.Views.GameDetailsPopup]::new()
    $popupSettings = [LandingPage.Settings.ShelfPopupSettings]::new(); $popup.Settings = $popupSettings
    [LandingPage.Views.GameDetailsPopup]::TrailerSource = [Func[Playnite.SDK.Models.Game,bool,Uri]]{ param($g,$micro) $null }
    $logoField = [LandingPage.Views.GameDetailsPopup].GetField('LogoSource',[Reflection.BindingFlags]'Static,NonPublic'); $logoField.SetValue($null,[Func[Playnite.SDK.Models.Game,string]]{ param($g) $null })
    $popupGame = [Playnite.SDK.Models.Game]::new(); $popupGame.Name = 'Popup game'; $popupGame.Description = '<p>First <b>line</b> &amp; more</p><br/>Second'
    $popupGame.CriticScore = 85; $popupGame.UserScore = 70; $popupGame.IsInstalled = $true
    $popup.PlacementTarget = $items[0]; $popup.DataContext = [LandingPage.Models.GameModel]::new($popupGame); $popup.Refresh()
    $rows = @($popup.ShownRows)
    if($rows[0] -ne 'Title: Popup game' -or !($rows[1] -like '*: Playnite') -or @($rows | Where-Object { $_ -like '*Features*' }).Count -ne 0 -or $rows.Count -ne 4) { throw ('Default popup rows changed: ' + ($rows -join ' | ')) }
    $popupSettings.Parts = 'Scores,Description,Installation,Header'; $popup.Refresh(); $rows = @($popup.ShownRows)
    if($rows.Count -ne 4 -or $rows[0] -ne ('Scores: Critic 85  ' + [char]0xB7 + '  User 70') -or $rows[1] -ne ("Description: First line & more`nSecond") -or $rows[2] -ne 'Installed: Installed' -or $rows[3] -ne 'Title: Popup game') { throw ('Popup parts are not shown in their order: ' + ($rows -join ' | ')) }
    $popupSettings.ShowLabels = $false; $popup.Refresh(); if(@($popup.ShownRows)[0] -ne ('Critic 85  ' + [char]0xB7 + '  User 70')) { throw 'Labels are not hidden' }
    if([LandingPage.Views.GameDetailsPopup]::HltbText([LandingPage.Models.HltbTimes]@{ MainStory = 36000; Completionist = 90000 },'Hours') -ne ('Main 10 h  ' + [char]0xB7 + '  Completionist 25 h')) { throw 'HowLongToBeat times are not written' }
    $popupSettings.Cover = 'Left'; $popup.Refresh(); if(@($popup.ShownRows)[0] -ne 'Cover' -or !($popup.Details -is [Windows.Controls.ScrollViewer]) -or !($popup.Details.Content -is [Windows.Controls.DockPanel])) { throw 'The cover is not placed beside the details, in a scrollable area' }
    if(!$popup.FindName('Root').IsHitTestVisible) { throw 'A scrollable popup must take the pointer' }
    $popupSettings.Overflow = 'Cut'; $popup.Refresh(); if(!($popup.Details -is [Windows.Controls.DockPanel]) -or $popup.FindName('Root').IsHitTestVisible) { throw 'Cut off content must not scroll or take the pointer' }
    $popupSettings.Overflow = 'AutoScroll'; $popup.Refresh(); if(![LandingPage.Controls.ContentAutoScroll]::GetEnabled($popup.Details)) { throw 'Scroll by itself is not applied' }
    $popupSettings.Overflow = 'Cut'; $popup.Refresh()
    $surface = $popup.FindName('Surface'); $video = $popup.FindName('VideoHost'); $art = $popup.FindName('ArtImage'); $glass = $popup.FindName('GlassFill'); $outline = $popup.FindName('Outline')
    if($video.Visibility -ne 'Visible' -or $art.Visibility -ne 'Visible' -or $glass.Visibility -ne 'Collapsed' -or $popup.Width -ne 462) { throw 'The default popup is not the trailer over the image' }
    $popupSettings.Media = 'BackgroundImage'; $popup.Refresh(); if($video.Visibility -ne 'Collapsed' -or $popup.ShowTrailer) { throw 'Image only still shows the trailer player' }
    $popupSettings.Media = 'Glass'; $popupSettings.GlassTint = .7; $popup.Refresh(); if($glass.Visibility -ne 'Visible' -or $art.Visibility -ne 'Collapsed' -or [Math]::Abs($popup.FindName('BaseFill').Background.Opacity - .7) -gt .001) { throw 'Glass does not replace the image under its tint' }
    $popupSettings.Media = 'Color'; $popupSettings.ThemeBackground = $false; $popupSettings.BackgroundColor = '#112233'; $popupSettings.BackgroundOpacity = .5; $popup.Refresh()
    $fill = $popup.FindName('BaseFill').Background; if($art.Visibility -ne 'Collapsed' -or $fill.Color -ne [Windows.Media.Color]::FromRgb(0x11,0x22,0x33) -or $fill.Opacity -ne .5) { throw 'Color only does not use the fill color' }
    $popupSettings.Shadow = $true; $popupSettings.ShadowSize = 10; $popupSettings.Width = 500; $popupSettings.BorderWidth = 2; $popupSettings.CornerRadius = 12; $popup.Refresh()
    if($popup.Width -ne 524 -or $surface.Margin.Left -ne 12 -or $outline.BorderThickness.Left -ne 2 -or $outline.CornerRadius.TopLeft -ne 12) { throw 'Width, shadow, border or corners are not applied' }
    $popupSettings.Shadow = $false; $popup.Refresh()
    # Owner request: the frame options widget panels have (gradient fill and border, border opacity, shadow color/distance/direction/opacity, glow, lines).
    $popupSettings.FillStyle = 'LinearGradient'; $popupSettings.BackgroundColor2 = '#204060'; $popupSettings.BorderGradient = $true; $popupSettings.BorderColor2 = '#00FF00'; $popupSettings.BorderOpacity = .5; $popup.Refresh()
    if(!($popup.FindName('BaseFill').Background -is [Windows.Media.LinearGradientBrush]) -or !($outline.BorderBrush -is [Windows.Media.LinearGradientBrush]) -or $outline.BorderBrush.Opacity -ne .5) { throw 'Gradient fill or gradient border with opacity is not applied' }
    $popupSettings.Shadow = $true; $popupSettings.ShadowSize = 10; $popupSettings.ShadowDepth = 6; $popupSettings.ShadowColor = '#FF0000'; $popupSettings.ShadowDirection = 90; $popupSettings.Glow = $true; $popupSettings.GlowSize = 30; $popupSettings.GlowColor = '#00FFFF'; $popup.Refresh()
    $shadowFx = $popup.FindName('ShadowPlate').Effect; $glowFx = $popup.FindName('GlowPlate').Effect
    if($shadowFx.Color -ne [Windows.Media.Colors]::Red -or $shadowFx.ShadowDepth -ne 6 -or $shadowFx.Direction -ne 90 -or $glowFx.Color -ne [Windows.Media.Colors]::Cyan -or $glowFx.ShadowDepth -ne 0 -or $popup.Width -ne 560) { throw 'Shadow and glow options are not applied (or no room is left for them)' }
    $popupSettings.Shadow = $false; $popupSettings.Glow = $false; $popupSettings.FillStyle = 'Solid'; $popupSettings.BorderGradient = $false; $popup.Refresh()
    if([LandingPage.Views.GameDetailsPopup]::PopupHeight($popupSettings,100,0) -ne 204.75 -or [LandingPage.Views.GameDetailsPopup]::PopupHeight($popupSettings,300,0) -ne 315) { throw 'Same height as the cover changed' }
    $popupSettings.HeightMode = 'Fixed'; $popupSettings.Height = 300; $popup.Refresh(); if([LandingPage.Views.GameDetailsPopup]::PopupHeight($popupSettings,100,0) -ne 300 -or $popup.Height -ne 300) { throw 'Fixed height is not applied' }
    $popupSettings.HeightMode = 'FitContent'; $popup.Refresh(); if([LandingPage.Views.GameDetailsPopup]::PopupHeight($popupSettings,100,120) -ne 120 -or [LandingPage.Views.GameDetailsPopup]::PopupHeight($popupSettings,100,900) -ne 300) { throw 'Fit the content is not limited by the height' }
    $popupSettings.HeightMode = 'MatchCover'; $popup.Refresh()
    if($popup.Placement -ne 'Right') { throw 'The popup does not open right of the game' }
    $popupSettings.Placement = 'Left'; $popup.Refresh(); if($popup.Placement -ne 'Left') { throw 'Left placement is not applied' }
    $popupSettings.Placement = 'Above'; $popupSettings.Gap = 10; $popup.Refresh(); if($popup.Placement -ne 'Top' -or [Math]::Abs($popup.PlacementRectangle.Width - 500) -gt .01) { throw 'Above placement is not applied' }
    $popupSettings.Placement = 'Below'; $popup.Refresh(); if($popup.Placement -ne 'Bottom') { throw 'Below placement is not applied' }
    $popupSettings.FollowWindowsAnimations = $false; $popupSettings.Animation = 'Slide'; $popup.Refresh(); if($popup.PopupAnimation -ne 'Slide') { throw 'Slide animation is not applied' }
    $popupSettings.Animation = 'None'; $popup.Refresh(); if($popup.PopupAnimation -ne 'None') { throw 'No animation is not applied' }
    $popupSettings.ShowLabels = $true; $popupSettings.TextSize = 20; $popupSettings.TextUseColor = $true; $popupSettings.TextColor = '#FF0000'; $popupSettings.TextItalic = $true; $popupSettings.LabelBold = $true; $popupSettings.Parts = 'Installation'; $popupSettings.Cover = 'Hidden'; $popup.Refresh()
    $label = @($popup.Details.Children | Where-Object { $_ -is [Windows.Controls.TextBlock] })[0]; $text = @($popup.Details.Children | Where-Object { $_ -is [Windows.Controls.TextBlock] })[1]
    if($text.FontSize -ne 20 -or $text.Foreground.Color -ne [Windows.Media.Colors]::Red -or $text.FontStyle -ne [Windows.FontStyles]::Italic -or $label.FontWeight -ne [Windows.FontWeights]::Bold -or $label.FontStyle -eq [Windows.FontStyles]::Italic) { throw 'Text size, style and color per part are not applied' }
    # Owner request: an overlay behind the text, over the whole popup or as a card, evenly or fading in like the shelf's info background.
    $overlay = $popup.FindName('OverlayFill'); if($overlay.Visibility -ne 'Collapsed') { throw 'The overlay shows although it is off' }
    $popupSettings.Overlay = $true; $popupSettings.OverlayColor = '#102030'; $popupSettings.OverlayOpacity = .5; $popup.Refresh()
    if($overlay.Visibility -ne 'Visible' -or $overlay.Background.Color -ne [Windows.Media.Color]::FromRgb(0x10,0x20,0x30) -or $overlay.Background.Opacity -ne .5) { throw 'The whole-popup overlay is not drawn' }
    $popupSettings.OverlayFade = 'Left'; $popupSettings.OverlayFadeLength = .4; $popup.Refresh(); $fadeBrush = $overlay.Background
    if(!($fadeBrush -is [Windows.Media.LinearGradientBrush]) -or $fadeBrush.GradientStops[0].Color.A -ne 0 -or $fadeBrush.GradientStops[1].Offset -ne .4 -or $fadeBrush.StartPoint.X -ne 0 -or $fadeBrush.EndPoint.X -ne 1) { throw 'The overlay does not fade in from the clear edge' }
    $popupSettings.OverlayArea = 'Details'; $popupSettings.OverlayCornerRadius = 9; $popup.Refresh()
    if($overlay.Visibility -ne 'Collapsed' -or !($popup.Details -is [Windows.Controls.Border]) -or $popup.Details.CornerRadius.TopLeft -ne 9 -or !($popup.Details.Background -is [Windows.Media.LinearGradientBrush])) { throw 'The card overlay is not drawn around the details' }
    $popupSettings.Overlay = $false; $popup.Refresh()
    $popupSettings.TitleDivider = $true; $popupSettings.RowDividers = $true; $popupSettings.Parts = 'Header,Installation,Scores'; $popup.Refresh()
    $lines = @($popup.Details.Children | Where-Object { $_ -is [Windows.Controls.Border] -and $_.Height -eq 1 })
    if($lines.Count -ne 2) { throw "Expected a line under the title and one between the two details ($($lines.Count))" }
    $popupSettings.TitleDivider = $false; $popupSettings.RowDividers = $false; $popupSettings.Parts = 'Installation'; $popup.Refresh()
    'PASS: the popup shows its parts in order (labels, description as text, scores, cover beside), the trailer, image, Glass or color behind, width, shadow, border, corners, heights, placements, animations and text.'

    # Trailer: only once the pointer rests on a game, never with image only, stopped when the popup closes.
    $popupSettings.ResetToDefaults(); $popupSettings.TrailerDelayMs = 250; $popupSettings.Volume = 0
    $fakeTrailer = [Uri]::new((Join-Path $env:TEMP 'startpage-popup-test-missing.mp4'))
    [LandingPage.Views.GameDetailsPopup]::TrailerSource = [Func[Playnite.SDK.Models.Game,bool,Uri]]{ param($g,$micro) $fakeTrailer }.GetNewClosure()
    $popup.IsOpen = $true; Flush-Look
    if($popup.TrailerSwitches -ne 0) { throw 'The trailer started before the pointer rested' }
    $other = [Playnite.SDK.Models.Game]::new(); $other.Name = 'Other game'
    $popup.DataContext = [LandingPage.Models.GameModel]::new($other); Pump-Look 100; $popup.DataContext = [LandingPage.Models.GameModel]::new($popupGame); Pump-Look 450
    if($popup.TrailerSwitches -ne 1 -or $popup.TrailerUri -ne $fakeTrailer) { throw ('Sweeping across games must load one trailer, for the game the pointer rests on: ' + $popup.TrailerSwitches) }
    $popupSettings.Media = 'BackgroundImage'; Flush-Look; if($popup.TrailerUri -ne $null) { throw 'Image only keeps the trailer' }
    $popupSettings.Media = 'Trailer'; Pump-Look 450; $popup.IsOpen = $false; Flush-Look
    if($popup.TrailerUri -ne $null) { throw 'Closing the popup does not stop the trailer' }
    # Owner report (no trailer played: no trailer files at all): the Steam trailer when the game has no file.
    $steamTrailer = [Uri]::new('http://video.example/steam-trailer.mp4')
    [LandingPage.Views.GameDetailsPopup]::TrailerSource = [Func[Playnite.SDK.Models.Game,bool,Uri]]{ param($g,$micro) $null }
    [LandingPage.Views.GameDetailsPopup]::SteamTrailerSource = [Func[Playnite.SDK.Models.Game,LandingPage.Settings.ShelfPopupSettings,Threading.Tasks.Task[Uri]]]{ param($g,$s) [Threading.Tasks.Task]::FromResult($steamTrailer) }.GetNewClosure()
    $popup.IsOpen = $true; Pump-Look 450
    if($popup.TrailerUri -ne $steamTrailer) { throw 'Without a trailer file the Steam trailer does not play' }
    $popup.IsOpen = $false; $popupSettings.TrailerFromSteam = $false; $popup.IsOpen = $true; Pump-Look 450
    if($popup.TrailerUri -ne $null) { throw 'The Steam trailer plays although it is turned off' }
    $popup.IsOpen = $false; Flush-Look
    [LandingPage.Views.GameDetailsPopup]::TrailerSource = [Func[Playnite.SDK.Models.Game,bool,Uri]]{ param($g,$micro) $null }
    'PASS: the popup trailer starts only once the pointer rests on a game, is not loaded with image only and stops when the popup closes.'

    # Editor: one row per part, written back in order, every page present.
    $editor = [LandingPage.Views.Settings.ShelfPopupEditor]::new(); $editorSettings = [LandingPage.Settings.ShelfPopupSettings]::new(); $editor.DataContext = $editorSettings
    $editorHost = Host-Look $editor 460 900
    $partList = $editor.FindName('PartList')
    if($partList.Items.Count -ne [Enum]::GetValues([LandingPage.Settings.ShelfPopupPart]).Count) { throw 'The popup editor does not list every part' }
    $editorSettings.MovePart('LastPlayed',-4); Flush-Look; if($partList.Items[0].Part -ne 'LastPlayed') { throw 'The popup editor does not follow the part order' }
    foreach($page in 'Content','Achievements','Size and position','Timing','Background','Frame','Text') { $editor.FindName('Tabs').ShowPage($page); Flush-Look }
    'PASS: the popup editor lists every part in order and opens each page.'

    $shelf.GameSpacing = 12; $shelf.CoverCornerRadius = 3; $shelf.CoverBorderWidth = 2; $shelf.CoverBorderColor = '#FF0000'
    $shelf.UseCustomAspectRatio = $true; $shelf.CoverAspectRatio = 1; $shelf.DimNotInstalled = $true; $shelf.NotInstalledOpacity = 0.4
    $shelf.ShowGameCount = $true; $shelf.CustomizeShelfName = $true; $shelf.ShelfNameSize = 31; $shelf.ShelfNameBold = $false; $shelf.ShelfNameColor = '#0000FF'
    Flush-Look
    if($items[0].Margin.Left -ne 12) { throw 'Space around games is not applied' }
    if($border.CornerRadius.TopLeft -ne 3 -or $border.BorderThickness.Left -ne 2 -or $border.BorderBrush.Color -ne [Windows.Media.Colors]::Red) { throw 'Cover corners or border are not applied' }
    if([Math]::Abs($imageGrid.ActualHeight - 100) -gt 1) { throw ('Own cover shape is not applied: ' + $imageGrid.ActualHeight) }
    if([Math]::Abs($content.Opacity - 0.4) -gt 0.001 -or @(Find-Visual $items[0] 'GameContent')[0].Opacity -ne 1) { throw 'Only games that are not installed should fade' }
    if($nameText.Text -ne 'Look shelf (3)' -or $nameText.FontSize -ne 31 -or $nameText.FontWeight -ne [Windows.FontWeights]::Normal -or $nameText.Foreground.Color -ne [Windows.Media.Colors]::Blue) { throw ('Shelf name options are not applied: ' + $nameText.Text + ' ' + $nameText.FontSize) }
    $buttons = @(Find-Visual $items[0] 'Buttons')[0]
    $navigationHover = [LandingPage.Controls.ShelfHover].GetMethod('SetNavigationHover',[Reflection.BindingFlags]'Static,NonPublic')
    $oldHoverEffect = $shelf.HoverEffect
    $shelf.HoverEffect = 'Lift'
    $navigationHover.Invoke($null,@($items[0],$true))
    if (![LandingPage.Controls.ShelfHover]::GetIsHovered($items[0])) { throw 'Navigation focus did not activate shelf hover' }
    $navigationHover.Invoke($null,@($items[1],$true))
    $navigationHover.Invoke($null,@($items[0],$false))
    if ([LandingPage.Controls.ShelfHover]::GetIsHovered($items[0]) -or ![LandingPage.Controls.ShelfHover]::GetIsHovered($items[1])) {
        throw 'Shelf hover did not follow navigation focus between cards'
    }
    $navigationHover.Invoke($null,@($items[1],$false))
    if ([LandingPage.Controls.ShelfHover]::GetIsHovered($items[1])) { throw 'Shelf hover stayed active after navigation focus left' }
    $shelf.HoverEffect = $oldHoverEffect
    [LandingPage.Controls.ShelfHover]::SetIsHovered($items[0],$true); Flush-Look
    if($buttons.Visibility -ne 'Visible') { throw 'Play and info buttons do not show on the hovered cover' }
    Check-CoverClicks $shelfView $items[0] $shelf
    'PASS: shelf cover buttons and configurable cover clicks act independently.'
    $shelf.ShowCoverButtons = $false; Flush-Look
    if($buttons.Visibility -eq 'Visible') { throw 'Hidden play and info buttons still show' }
    [LandingPage.Controls.ShelfHover]::SetIsHovered($items[0],$false)
    'PASS: spacing, corners, border, own cover shape, fading, shelf name text and count, and hidden cover buttons render.'

    $shelf.DisplayStyle = [LandingPage.Models.ShelfDisplayStyle]::CoverGrid; $shelf.CardWidth = 90; $shelf.CardCornerRadius = 8; Flush-Look
    $gridItem = $shelfView.GameListBox.ItemContainerGenerator.ContainerFromIndex(0)
    $gridImage = @(Find-Visual $gridItem 'ImageGrid')[0]
    if([Math]::Abs($gridImage.ActualHeight - 90) -gt 1 -or !($gridImage.Clip -is [Windows.Media.RectangleGeometry]) -or $gridImage.Clip.RadiusX -ne 8) { throw ('Grid cards ignore the own shape or the corner radius: ' + $gridImage.ActualHeight) }
    $shelf.CardCornerRadius = 0; Flush-Look
    if($gridImage.Clip -ne $null) { throw 'Square grid cards keep a rounded clip' }
    $shelf.UseCustomAspectRatio = $false; Flush-Look
    if([Math]::Abs($gridImage.ActualHeight - 126) -gt 1) { throw 'Grid cards lost their earlier fixed shape' }
    $shelf.DisplayStyle = [LandingPage.Models.ShelfDisplayStyle]::CoverRow; Flush-Look
    'PASS: grid cards use the own cover shape and rounded corners, and keep their earlier shape otherwise.'

    # Info placement: the title on the cover (default), the title below with nothing on the cover, and the card over the artwork.
    function Get-InfoCard($item) { $node = @(Find-Visual $item 'MetadataInfo')[0]; while ($node -and !($node -is [Windows.Controls.Border] -and $node.Child -is [Windows.Controls.ScrollViewer])) { $node = [Windows.Media.VisualTreeHelper]::GetParent($node) }; $node }
    $shelf.ShowPlaytime = $true; Flush-Look; $items = @(0..2 | ForEach-Object { $shelfView.GameListBox.ItemContainerGenerator.ContainerFromIndex($_) })
    $coverTitle = @(Find-Visual $items[0] 'NameTextBlock')[0]; $info = @(Find-Visual $items[0] 'MetadataInfo')[0]
    if ($coverTitle.Visibility -ne 'Visible' -or $info.IncludeTitle) { throw 'Below artwork no longer keeps the title on the cover' }
    $shelf.MetadataPosition = [LandingPage.Models.ShelfMetadataPosition]::BelowWithTitle; Flush-Look
    $card = Get-InfoCard $items[0]
    if ($coverTitle.Visibility -eq 'Visible' -or !$info.IncludeTitle -or [Windows.Controls.Grid]::GetRow($card) -ne 1) { throw 'Below artwork with the title still draws on the cover' }
    if (@(Get-Tree $info | Where-Object { $_ -is [Windows.Controls.TextBlock] -and $_.Text -eq 'Look game 1' }).Count -ne 1) { throw 'The title is not shown below the artwork' }
    $shelf.MetadataPosition = [LandingPage.Models.ShelfMetadataPosition]::OverArtwork; Flush-Look
    if ([Windows.Controls.Grid]::GetRow($card) -ne 0 -or $card.VerticalAlignment -ne 'Bottom' -or $card.HorizontalAlignment -ne 'Stretch' -or $card.Margin.Left -ne 0) { throw 'Over artwork lost its earlier position' }
    $shelf.ShowCoverButtons = $true; $shelf.MetadataOverlayVertical = 'Stretch'; Flush-Look
    $overlayButtons = @(Find-Visual $items[0] 'Buttons')[0]
    $overlayButtons.Visibility = 'Visible'; Flush-Look
    Check-CoverClicks $shelfView $items[0] $shelf
    'PASS: the metadata overlay leaves both cover buttons clickable through the complete card.'
    $overlayButtons.ClearValue([Windows.UIElement]::VisibilityProperty)
    $shelf.ShowCoverButtons = $false
    $shelf.MetadataOverlayVertical = [Windows.VerticalAlignment]::Top; $shelf.MetadataOverlayHorizontal = [Windows.HorizontalAlignment]::Right; $shelf.MetadataOverlayMargin = 6; Flush-Look
    if ($card.VerticalAlignment -ne 'Top' -or $card.HorizontalAlignment -ne 'Right' -or $card.Margin.Top -ne 6) { throw 'Over-artwork position is not applied' }
    $shelf.MetadataOverlayOnHover = $true; Flush-Look
    if ($card.Opacity -ne 0 -or $card.IsHitTestVisible) { throw 'Hover-only info shows or takes input without hovering' }
    [LandingPage.Controls.ShelfHover]::SetIsHovered($items[0],$true); Flush-Look
    if ($card.Opacity -ne 1 -or !$card.IsHitTestVisible) { throw 'Hover-only info does not show or accept input on the hovered game' }
    [LandingPage.Controls.ShelfHover]::SetIsHovered($items[0],$false)
    $shelf.MetadataOverlayOnHover = $false; $shelf.MetadataPosition = [LandingPage.Models.ShelfMetadataPosition]::BelowArtwork; $shelf.ShowPlaytime = $false; Flush-Look
    'PASS: info placement keeps the title on the cover by default, can move it below, and positions the over-artwork card (also hover-only).'

    # A large shelf ("Show all matching games") is filled in steps with a progress bar and only builds the covers on screen.
    $manyGames = [Collections.Generic.List[Playnite.SDK.Models.Game]]::new()
    foreach ($index in 1..400) { $g = [Playnite.SDK.Models.Game]::new(); $g.Name = "Many $index"; $g.IsInstalled = $true; $manyGames.Add($g) }
    [void]$applySelection.Invoke($shelfModel,@(,$manyGames))
    if (!$shelfModel.IsLoadingGames -or !$shelfModel.ShowLoading -or !$shelfModel.IsLargeShelf -or $shelfModel.IsEmpty) { throw 'A large shelf is not filled in steps' }
    $loadingSeen = $false; $deadline = [datetime]::UtcNow.AddSeconds(30)
    while ($shelfModel.IsLoadingGames -and [datetime]::UtcNow -lt $deadline) {
        $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::Render)
        if ($shelfView.Template.FindName('ShelfLoadingPanel',$shelfView).IsVisible -and $shelfModel.LoadingProgress -gt 0 -and $shelfModel.LoadingText -match 'of 400') { $loadingSeen = $true }
    }
    Flush-Look
    if ($shelfModel.IsLoadingGames -or $shelfModel.Games.Count -ne 400 -or $shelfModel.GameCount -ne 400) { throw ('A large shelf did not finish loading: ' + $shelfModel.Games.Count) }
    if (!$loadingSeen) { throw 'No progress was shown while the large shelf loaded' }
    if ($shelfView.Template.FindName('ShelfLoadingPanel',$shelfView).Visibility -eq 'Visible') { throw 'The progress bar stays after loading' }
    $realized = @(0..399 | Where-Object { $shelfView.GameListBox.ItemContainerGenerator.ContainerFromIndex($_) -ne $null }).Count
    if ($realized -ge 100 -or $realized -lt 1) { throw ('A large shelf built covers that are off screen: ' + $realized) }
    if (@($shelfModel.Games | ForEach-Object { $_.Game.Name })[0..2] -join ',' -ne 'Many 1,Many 2,Many 3') { throw 'A large shelf lost the game order' }
    # Step 25.16 (owner report: crashes with more than 800 games): a cover grid also builds only the covers near the visible
    # part, reaches every game when scrolled, and keeps its order; covers are kept at the size they are shown.
    $oldStyle = $shelf.DisplayStyle; $oldCard = $shelf.CardWidth
    $hugeGames = [Collections.Generic.List[Playnite.SDK.Models.Game]]::new()
    foreach ($index in 1..2000) { $g = [Playnite.SDK.Models.Game]::new(); $g.Name = "Huge $index"; $g.IsInstalled = $true; $hugeGames.Add($g) }
    $shelf.DisplayStyle = [LandingPage.Models.ShelfDisplayStyle]::CoverGrid; $shelf.CardWidth = 80
    [void]$applySelection.Invoke($shelfModel,@(,$hugeGames)); $deadline = [datetime]::UtcNow.AddSeconds(40)
    while ($shelfModel.IsLoadingGames -and [datetime]::UtcNow -lt $deadline) { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::Background) }
    Flush-Look
    $gridPanel = @(Get-Tree $shelfView.GameListBox | Where-Object { $_ -is [LandingPage.Controls.VirtualizingWrapPanel] })[0]
    if (!$gridPanel) { throw 'A large cover grid is not virtualized' }
    $scroll = $gridPanel.ScrollOwner; $flags = [Reflection.BindingFlags]'Instance,NonPublic'
    function Built { [LandingPage.Controls.VirtualizingWrapPanel].GetProperty('RealizedCount',$flags).GetValue($gridPanel) }
    $columns = [LandingPage.Controls.VirtualizingWrapPanel].GetProperty('Columns',$flags).GetValue($gridPanel)
    if ($shelfModel.Games.Count -ne 2000 -or (Built) -gt 120 -or (Built) -lt $columns -or $columns -lt 4) { throw "Cover grid of 2000 games: $($shelfModel.Games.Count) loaded, $(Built) built, $columns columns" }
    $most = [LandingPage.Controls.VirtualizingWrapPanel].GetProperty('MostRealized',$flags).GetValue($gridPanel)
    if ($most -gt 160) { throw "The first pass of the cover grid built $most covers" }
    foreach ($part in 0,.25,.5,.9,1,.3,0) {
        $scroll.ScrollToVerticalOffset($scroll.ScrollableHeight * $part); Flush-Look
        $shown = @($gridPanel.Children | Where-Object { $p = $_.TranslatePoint([Windows.Point]::new(0,0),$gridPanel); $p.Y -gt -$_.ActualHeight -and $p.Y -lt $gridPanel.ViewportHeight })
        if ((Built) -gt 160 -or $shown.Count -lt $columns) { throw "Scrolled to ${part}: $(Built) covers built, $($shown.Count) in sight" }
        $order = @($shown | Sort-Object { [Math]::Round($_.TranslatePoint([Windows.Point]::new(0,0),$gridPanel).Y) },{ $_.TranslatePoint([Windows.Point]::new(0,0),$gridPanel).X } | ForEach-Object { [int]($_.DataContext.Game.Name -replace '\D') })
        for ($i = 1; $i -lt $order.Count; $i++) { if ($order[$i] -ne $order[$i-1] + 1) { throw "Scrolled to ${part}: the order is broken ($($order -join ','))" } }
        if ($part -eq 1 -and $order[-1] -ne 2000) { throw "The end of the grid shows game $($order[-1]) instead of 2000" }
        if ($part -eq 0 -and $order[0] -ne 1) { throw "The start of the grid shows game $($order[0])" }
    }
    $shelfView.GameListBox.ScrollIntoView($shelfModel.Games[1499]); Flush-Look
    if (!$shelfView.GameListBox.ItemContainerGenerator.ContainerFromIndex(1499)) { throw 'The grid cannot jump to a game that is not built' }
    $shelfModel.Games.RemoveAt(1499); $shelfModel.Games.Move(1490,1495); Flush-Look
    $names = @($gridPanel.Children | ForEach-Object { $_.DataContext.Game.Name }); if ($names -contains 'Huge 1500' -or @($names | Select-Object -Unique).Count -ne $names.Count) { throw 'Removing and moving games left wrong covers' }
    $scroll.ScrollToTop(); $shelf.CardWidth = 160; Flush-Look; Flush-Look
    if ([LandingPage.Controls.VirtualizingWrapPanel].GetProperty('Columns',$flags).GetValue($gridPanel) -ge $columns) { throw 'Wider cards do not change the columns' }
    # Step 25.19: the columns follow the shelf options, whatever size a card has while it is being built (Playnite's placeholder
    # picture is much larger than a card: it left three columns and an endless layout).
    $shelfView.GameListBox.Resources['DefaultGameCover'] = [Windows.Media.Imaging.WriteableBitmap]::new(470,700,96,96,[Windows.Media.PixelFormats]::Bgr32,$null)
    foreach ($look in @(160,7),@(100,2),@(150,20),@(80,7)) {
        $shelf.CardWidth = $look[0]; $shelf.GameSpacing = $look[1]; Flush-Look
        [void]$applySelection.Invoke($shelfModel,@(,$hugeGames)); $shelfView.GameListBox.Items.Refresh(); Flush-Look; Flush-Look
        $gridPanel = @(Get-Tree $shelfView.GameListBox | Where-Object { $_ -is [LandingPage.Controls.VirtualizingWrapPanel] })[0]; $scroll = $gridPanel.ScrollOwner
        foreach ($part in 0,.4,1,.6,0) {
            $scroll.ScrollToVerticalOffset($scroll.ScrollableHeight * $part); Flush-Look; Flush-Look
            $nowColumns = [LandingPage.Controls.VirtualizingWrapPanel].GetProperty('Columns',$flags).GetValue($gridPanel); $wanted = [Math]::Floor(($gridPanel.ActualWidth + .5) / ($look[0] + 2 * $look[1]))
            if ($nowColumns -ne $wanted) { throw "Cards of $($look -join '+') scrolled to ${part}: $nowColumns columns instead of $wanted" }
            $rowTops = @($gridPanel.Children | ForEach-Object { [Math]::Round([Windows.Controls.Primitives.LayoutInformation]::GetLayoutSlot($_).Top) } | Sort-Object -Unique)
            $tallest = ($gridPanel.Children | ForEach-Object { $_.DesiredSize.Height } | Measure-Object -Maximum).Maximum
            for ($i = 1; $i -lt $rowTops.Count; $i++) { if ($rowTops[$i] - $rowTops[$i-1] -gt $tallest + 2) { throw "Cards of $($look -join '+') scrolled to ${part}: rows $($rowTops[$i] - $rowTops[$i-1]) apart, cards $tallest high" } }
        }
    }
    # Step 25.19: the wheel over a card's info scrolls the grid; the info area used to swallow it.
    $infoArea = @(Get-Tree $gridPanel.Children[0] | Where-Object { $_ -is [Windows.Controls.ScrollViewer] })[0]
    if (!$infoArea -or $infoArea.ScrollableHeight -gt 0 -or $scroll.VerticalOffset -ne 0) { throw 'The wheel check needs a card with a short info area' }
    foreach ($kind in 'PreviewMouseWheelEvent','MouseWheelEvent') { $wheel = [Windows.Input.MouseWheelEventArgs]::new([Windows.Input.Mouse]::PrimaryDevice,0,-120); $wheel.RoutedEvent = [Windows.UIElement]::$kind; $infoArea.RaiseEvent($wheel); if ($wheel.Handled) { break } }
    Flush-Look
    if ($scroll.VerticalOffset -le 0) { throw 'The wheel over the info of a card does not scroll the grid' }
    $scroll.ScrollToTop()
    $shelfView.GameListBox.Resources.Remove('DefaultGameCover'); $shelf.GameSpacing = 7; Flush-Look
    $picture = [IO.Path]::Combine([IO.Path]::GetTempPath(),"sp-cover-$([guid]::NewGuid().ToString('N')).png")
    try {
        $big = [Windows.Media.Imaging.WriteableBitmap]::new(600,900,96,96,[Windows.Media.PixelFormats]::Bgr32,$null); $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new(); $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($big)); $file = [IO.File]::Create($picture); $encoder.Save($file); $file.Dispose()
        $converter = [LandingPage.Converters.ShelfArtworkConverter]::new(); $small = $converter.Convert([object[]]@($picture.ToString(),[double]100),[object],'1|1.5',[Globalization.CultureInfo]::InvariantCulture)
        if ($small.PixelWidth -lt 100 -or $small.PixelWidth -gt 330) { throw "A 600 pixel cover on a 100 pixel card is kept at $($small.PixelWidth) pixels" }
        $large = $converter.Convert([object[]]@($picture.ToString(),[double]900),[object],'1|1.5',[Globalization.CultureInfo]::InvariantCulture); if ($large.PixelWidth -ne 600) { throw 'A cover is enlarged beyond its file' }
        # Step 25.19: the grid reads its covers on worker threads; a cover that was read before shows at once.
        $async = [Windows.Controls.Image]::new(); $request = $converter.Convert([object[]]@($picture.ToString(),[double]120),[LandingPage.Controls.CoverRequest],'1|1.5',[Globalization.CultureInfo]::InvariantCulture)
        if ($request -isnot [LandingPage.Controls.CoverRequest]) { throw 'The converter gives no cover request' }
        [LandingPage.Controls.CoverLoader]::SetRequest($async,$request); if ($async.Source) { throw 'A new cover is read on the interface thread' }
        $deadline = [datetime]::UtcNow.AddSeconds(10); while (!$async.Source -and [datetime]::UtcNow -lt $deadline) { Flush-Look; Start-Sleep -Milliseconds 5 }
        if (!$async.Source -or $async.Source.PixelWidth -lt 120) { throw 'The cover never arrived' }
        $again = [Windows.Controls.Image]::new(); [LandingPage.Controls.CoverLoader]::SetRequest($again,$request); if (![object]::ReferenceEquals($again.Source,$async.Source)) { throw 'A cover that was read before must show at once' }
        # A card that moved on to another game never shows the earlier cover.
        $moved = [Windows.Controls.Image]::new(); $slow = $converter.Convert([object[]]@($picture.ToString(),[double]130),[LandingPage.Controls.CoverRequest],'1|1.5',[Globalization.CultureInfo]::InvariantCulture)
        [LandingPage.Controls.CoverLoader]::SetRequest($moved,$slow); [LandingPage.Controls.CoverLoader]::SetRequest($moved,$request); $quietUntil = [datetime]::UtcNow.AddMilliseconds(400); while ([datetime]::UtcNow -lt $quietUntil) { Flush-Look; Start-Sleep -Milliseconds 10 }
        if (![object]::ReferenceEquals($moved.Source,$async.Source)) { throw 'A late cover replaced the current one' }
        # Step 26.2: cover rows read their covers on worker threads too, and another size keeps the picture until it is read.
        $rowConverter = [LandingPage.Converters.RowCoverConverter]::Instance; $culture = [Globalization.CultureInfo]::InvariantCulture
        if ($rowConverter.Convert([object[]]@($picture.ToString(),[double]::NaN,[double]::NaN),[LandingPage.Controls.CoverRequest],$null,$culture) -ne [Windows.DependencyProperty]::UnsetValue) { throw 'A row cover is read before its size is known' }
        $rowRequest = $rowConverter.Convert([object[]]@($picture.ToString(),[double]90,[double]126),[LandingPage.Controls.CoverRequest],$null,$culture)
        if ($rowRequest -isnot [LandingPage.Controls.CoverRequest]) { throw 'A row cover gives no request' }
        $before = $async.Source; [LandingPage.Controls.CoverLoader]::SetRequest($async,$rowRequest)
        if (![object]::ReferenceEquals($async.Source,$before)) { throw 'A cover disappears while its new size is read' }
        $deadline = [datetime]::UtcNow.AddSeconds(10); while ([object]::ReferenceEquals($async.Source,$before) -and [datetime]::UtcNow -lt $deadline) { Flush-Look; Start-Sleep -Milliseconds 5 }
        if ([object]::ReferenceEquals($async.Source,$before) -or !$async.Source) { throw 'The new size of a cover never arrived' }
        $full = [LandingPage.Controls.CoverRequest]::new(); $full.File = $picture; $full.Width = $full.Height = [double]::PositiveInfinity; [LandingPage.Controls.CoverLoader]::SetRequest($async,$full)
        $deadline = [datetime]::UtcNow.AddSeconds(10); while ($async.Source.PixelWidth -ne 600 -and [datetime]::UtcNow -lt $deadline) { Flush-Look; Start-Sleep -Milliseconds 5 }
        if ($async.Source.PixelWidth -ne 600) { throw 'A cover without a size limit is not kept at its full size' }
        if ($converter.Convert(@($null,[double]100),[object],'1|1.5',[Globalization.CultureInfo]::InvariantCulture) -ne [Windows.DependencyProperty]::UnsetValue) { throw 'A game without a cover must show the default cover' }
    } finally { Remove-Item $picture -ErrorAction SilentlyContinue }
    $shelf.NumberOfGames = 200; $shelf.SkippedGames = 200; if ($shelfModel.RangeText -notlike 'Shows games 201 to 400*') { throw "The skip setting is explained as: $($shelfModel.RangeText)" }
    $shelfWidget.SkipGamesInPreviousShelves = $true; if ($shelfModel.RangeText -notlike 'Skipping has no effect*') { throw 'The editor does not say why skipping has no effect' }
    $shelfWidget.SkipGamesInPreviousShelves = $false; $shelf.SkippedGames = 0; $shelf.NumberOfGames = 11
    # Step 26.2: a grouped grid builds only the covers near the visible part of the list, in every group, and reaches every game.
    $groupGames = [Collections.Generic.List[Playnite.SDK.Models.Game]]::new(); $number = 0
    foreach ($part in @(250,10),@(3,20),@(4,30),@(343,40)) { foreach ($index in 1..$part[0]) { $number++; $g = [Playnite.SDK.Models.Game]::new(); $g.Name = "Group game $number"; $g.IsInstalled = $true; $g.Added = [datetime]::new(2026,1,1).AddDays($part[1]); $groupGames.Add($g) } }
    $shelf.CardWidth = 80; $shelf.DisplayStyle = [LandingPage.Models.ShelfDisplayStyle]::CoverGrid; $shelf.GroupBy = [LandingPage.Models.GroupingField]::DateAdded
    $quiet = [datetime]::UtcNow.AddMilliseconds(1500); while([datetime]::UtcNow -lt $quiet) { Flush-Look; Start-Sleep -Milliseconds 20 }
    [void]$applySelection.Invoke($shelfModel,@(,$groupGames)); $deadline = [datetime]::UtcNow.AddSeconds(40)
    while ($shelfModel.IsLoadingGames -and [datetime]::UtcNow -lt $deadline) { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::Background) }
    Flush-Look; Flush-Look
    $wrapType = [LandingPage.Controls.VirtualizingWrapPanel]
    $groupPanels = @(Get-Tree $shelfView.GameListBox | Where-Object { $_ -is $wrapType })
    if ($groupPanels.Count -ne 4) { throw "A grouped grid of 4 groups has $($groupPanels.Count) panels that only build visible covers" }
    $groupScroll = $wrapType.GetField('list',$flags).GetValue($groupPanels[0]); $reached = [Collections.Generic.HashSet[string]]::new(); $mostBuilt = 0
    function Check-Groups([double]$at) {
        $groupScroll.ScrollToVerticalOffset($at); Flush-Look; Flush-Look; $built = 0
        foreach ($p in $groupPanels) {
            $y = $p.TranslatePoint([Windows.Point]::new(0,0),$groupScroll).Y; $tops = $wrapType.GetField('tops',$flags).GetValue($p); $cols = $wrapType.GetProperty('Columns',$flags).GetValue($p); $all = $wrapType.GetField('itemCount',$flags).GetValue($p); $wantedCards = 0
            for ($row = 0; $row -lt $tops.Length - 1; $row++) { if ($y + $tops[$row+1] -gt 1 -and $y + $tops[$row] -lt $groupScroll.ViewportHeight - 1) { $wantedCards += [Math]::Min($cols,$all - $row * $cols) } }
            $seen = 0; foreach ($c in $p.Children) { $slot = [Windows.Controls.Primitives.LayoutInformation]::GetLayoutSlot($c); if ($y + $slot.Bottom -gt 1 -and $y + $slot.Top -lt $groupScroll.ViewportHeight - 1) { $seen++; [void]$reached.Add($c.DataContext.Game.Name) } }
            if ($seen -ne $wantedCards) { throw "A grouped grid scrolled to $at shows $seen of $wantedCards covers in a group" }
            $built += $p.Children.Count
        }
        if ($built -gt $script:mostBuilt) { $script:mostBuilt = $built }
    }
    $at = 0; while ($true) { Check-Groups $at; if ($at -ge $groupScroll.ScrollableHeight) { break }; $at = [Math]::Min($groupScroll.ScrollableHeight,$at + $groupScroll.ViewportHeight * .8) }
    if ($reached.Count -ne 600) { throw "Scrolling through a grouped grid reaches $($reached.Count) of 600 games" }
    if ($mostBuilt -gt 200) { throw "A grouped grid of 600 games builds $mostBuilt covers" }
    foreach ($part in .5,0,1,.2) { Check-Groups ($groupScroll.ScrollableHeight * $part) }
    # Scrolling uses the cards that left for the games that arrive, a few at a time; each shows its own game.
    [void](Check-Groups ($groupScroll.ScrollableHeight * .75)); $panel4 = $groupPanels[3]; $cardsBefore = @($panel4.Children)
    $groupScroll.ScrollToVerticalOffset($groupScroll.VerticalOffset + $groupScroll.ViewportHeight * .9); $window.UpdateLayout(); $stepNow = $wrapType.GetField('builtNow',$flags).GetValue($panel4)
    if ($stepNow -gt 4) { throw "Scrolling built $stepNow covers at once" }
    Flush-Look; Flush-Look
    if (!@($panel4.Children | Where-Object { $cardsBefore -contains $_ -and $_.DataContext }).Count) { throw 'Scrolling does not use covers again' }
    foreach ($c in $panel4.Children) {
        $info = @(Get-Tree $c | Where-Object { $_ -is [LandingPage.Views.ShelfGameInfo] })[0]
        if ($info -and !([object]::ReferenceEquals($info.Model,$c.DataContext))) { throw 'A cover used again keeps the info of its earlier game' }
        if ([LandingPage.Controls.ShelfHover]::GetIsHovered($c)) { throw 'A cover used again keeps the hover state' }
    }
    $cardRoot = @(Get-Tree $panel4.Children[0] | Where-Object { $_ -is [LandingPage.Controls.GameCardGrid] })[0]; $peer = [Windows.Automation.Peers.UIElementAutomationPeer]::CreatePeerForElement($cardRoot)
    if ($peer.GetName() -ne $panel4.Children[0].DataContext.Game.Name -or $peer.GetChildren()) { throw 'A cover is not one item with its game name for accessibility programs' }
    $shelf.GroupBy = [LandingPage.Models.GroupingField]::None
    # The change reloads the shelf from the test library a moment later.
    $quiet = [datetime]::UtcNow.AddMilliseconds(1500); while([datetime]::UtcNow -lt $quiet) { Flush-Look; Start-Sleep -Milliseconds 20 }
    [void]$applySelection.Invoke($shelfModel,@(,$groupGames)); $deadline = [datetime]::UtcNow.AddSeconds(40)
    while ($shelfModel.IsLoadingGames -and [datetime]::UtcNow -lt $deadline) { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::Background) }
    Flush-Look
    if (@(Get-Tree $shelfView.GameListBox | Where-Object { $_ -is $wrapType }).Count -ne 1) { throw 'Turning grouping off does not go back to one grid' }
    "PASS: a grouped cover grid of 600 games builds at most $mostBuilt covers and reaches every game in every group."
    $shelf.DisplayStyle = $oldStyle; $shelf.CardWidth = $oldCard
    # The changed settings reload the shelf a moment later; that must not mix with the next selection.
    $quiet = [datetime]::UtcNow.AddMilliseconds(1500); while([datetime]::UtcNow -lt $quiet) { Flush-Look; Start-Sleep -Milliseconds 20 }
    'PASS: a cover grid of 2000 games builds only the covers near the visible part, reaches every game in order and keeps covers at the size they are shown.'
    [void]$applySelection.Invoke($shelfModel,@(,$lookGames)); Flush-Look
    if ($shelfModel.IsLargeShelf -or $shelfModel.IsLoadingGames -or $shelfModel.Games.Count -ne 3 -or $shelfView.GameListBox.ItemContainerGenerator.ContainerFromIndex(2) -eq $null) { throw "A shelf that became small again did not go back to its normal panel: large $($shelfModel.IsLargeShelf), loading $($shelfModel.IsLoadingGames), $($shelfModel.Games.Count) games" }
    $items = @(0..2 | ForEach-Object { $shelfView.GameListBox.ItemContainerGenerator.ContainerFromIndex($_) })
    'PASS: large shelves load in steps with a progress bar, keep their order and only build visible covers; small shelves return to normal.'
    # Step 26.2: a real cover row and Most Played read their covers on worker threads, at the size they are shown.
    function Check-RowCover($item,$game,[string]$what) {
        $image = @(Find-Visual $item 'CoverImage')[0]; $width = @(Find-Visual $item 'ImageGrid')[0].ActualWidth
        $path = [IO.Path]::Combine([IO.Path]::GetTempPath(),"sp-rowcover-$([guid]::NewGuid().ToString('N')).png")
        try {
            $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new(); $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create([Windows.Media.Imaging.WriteableBitmap]::new(1200,1800,96,96,[Windows.Media.PixelFormats]::Bgr32,$null)))
            $stream = [IO.File]::Create($path); try { $encoder.Save($stream) } finally { $stream.Dispose() }
            if ($image.Source -isnot [Windows.Media.DrawingImage]) { throw "$what does not show the default cover for a game without one" }
            $game.CoverImage = $path
            if ($image.Source -is [Windows.Media.Imaging.BitmapSource]) { throw "$what reads its covers on the interface thread" }
            $deadline = [datetime]::UtcNow.AddSeconds(10); while ($image.Source -isnot [Windows.Media.Imaging.BitmapSource] -and [datetime]::UtcNow -lt $deadline) { Flush-Look; Start-Sleep -Milliseconds 5 }
            if ($image.Source -isnot [Windows.Media.Imaging.BitmapSource]) { throw "$what never shows its cover" }
            if ($image.Source.PixelWidth -lt $width -or $image.Source.PixelWidth -ge 1200) { throw "$what keeps a cover of $($image.Source.PixelWidth) pixels for a width of $width" }
        } finally { $game.CoverImage = $null; Remove-Item $path -ErrorAction SilentlyContinue }
        Flush-Look; if ($image.Source -isnot [Windows.Media.DrawingImage]) { throw "$what keeps the cover of a game that lost it" }
    }
    if ($shelf.DisplayStyle -ne [LandingPage.Models.ShelfDisplayStyle]::CoverRow) { throw 'The cover check needs a cover row' }
    Check-RowCover $items[0] $lookGames[0] 'A cover row'
    'PASS: a cover row reads its covers on worker threads at the size they are shown.'

    $placeholder = [Collections.Generic.List[Playnite.SDK.Models.Game]]::new(); $placeholder.Add([LandingPage.ViewModels.ShelveViewModel]::DummyGame)
    [void]$applySelection.Invoke($shelfModel,@(,$placeholder)); Flush-Look
    $message = $shelfView.Template.FindName('EmptyShelfMessage',$shelfView)
    if(!$shelfModel.IsEmpty -or $shelfModel.GameCount -ne 0 -or $shelfView.GameListBox.Visibility -ne 'Visible' -or $message.Visibility -ne 'Collapsed') { throw 'An empty shelf no longer shows its empty cover by default' }
    $shelf.EmptyShelfBehavior = [LandingPage.Models.EmptyShelfBehavior]::Message; $shelf.EmptyShelfMessage = 'Nothing here yet'; Flush-Look
    if($shelfView.GameListBox.Visibility -ne 'Collapsed' -or $message.Visibility -ne 'Visible' -or $message.Text -ne 'Nothing here yet') { throw 'Empty shelf message is not shown' }
    $shelf.EmptyShelfBehavior = [LandingPage.Models.EmptyShelfBehavior]::Hide; Flush-Look
    if($shelfView.Visibility -ne 'Collapsed') { throw 'An empty shelf set to hide is still shown' }
    [void]$applySelection.Invoke($shelfModel,@(,$lookGames)); Flush-Look
    if($shelfView.Visibility -ne 'Visible' -or $shelfModel.IsEmpty) { throw 'A hidden shelf does not come back when games match again' }
    [void]$view.Content.Children.Remove($shelfHost)
    'PASS: empty shelves show the empty cover, a message or hide, and come back when games match.'

    # Achievement progress: drawn by the shelf info for a game with 12 of 40 and with 40 of 40 achievements.
    $progressType = [LandingPage.Views.ShelfGameInfo].Assembly.GetType('LandingPage.Models.ShelfAchievementProgress')
    function New-Progress($unlocked,$total) { $p = [Activator]::CreateInstance($progressType,$true); $progressType.GetProperty('Unlocked').SetValue($p,$unlocked); $progressType.GetProperty('Total').SetValue($p,$total); $p }
    $addProgress = [LandingPage.Views.ShelfGameInfo].GetMethod('AddAchievementProgress',[Reflection.BindingFlags]'Instance,NonPublic')
    $infoPanel = [LandingPage.Views.ShelfGameInfo].GetField('panel',[Reflection.BindingFlags]'Instance,NonPublic')
    $achShelf = [LandingPage.Models.ShelveProperties]::new(); $achShelf.ShowAchievementProgress = $true
    function Show-Progress($unlocked,$total) {
        $info = [LandingPage.Views.ShelfGameInfo]::new(); $info.Settings = $achShelf; $script:achHost = Host-Look $info 240 200
        [void]$addProgress.Invoke($info,@((New-Progress $unlocked $total))); Flush-Look
        $script:achPanel = $infoPanel.GetValue($info); $info
    }
    function Remove-Progress { [void]$view.Content.Children.Remove($script:achHost) }
    $info = Show-Progress 12 40
    $texts = @(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Controls.TextBlock] } | ForEach-Object { $_.Text })
    $bars = @(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Controls.ProgressBar] })
    if ($texts -notcontains 'Achievements: 12/40 (30%)' -or $bars.Count -ne 1 -or $bars[0].Height -ne 5 -or $bars[0].Value -ne 30) { throw ('Default achievement progress changed: ' + ($texts -join '|')) }
    if ([Windows.Controls.Panel]::GetZIndex($achPanel.Children[0]) -ne 0 -or !($achPanel.Children[$achPanel.Children.Count - 1] -is [Windows.Controls.ProgressBar])) { throw 'The bar is no longer below the text by default' }
    Remove-Progress
    $achShelf.AchievementTextTemplate = '{unlocked}/{total}'; $achShelf.AchievementBarPosition = [LandingPage.Models.ShelfAchievementBarPosition]::AboveText
    $achShelf.AchievementCustomColors = $true; $achShelf.AchievementBarColor = '#FF00FF00'; $achShelf.AchievementBarHeight = 9; $achShelf.AchievementBarCornerRadius = 4; $achShelf.AchievementBarWidth = 120
    $info = Show-Progress 12 40
    $track = $achPanel.Children[0]
    if (!($track -is [Windows.Controls.Border]) -or $track.Height -ne 9 -or $track.Width -ne 120 -or $track.CornerRadius.TopLeft -ne 4) { throw 'Custom bar size, corners, width or position above the text' }
    $fillBorder = @(Get-Tree $track | Where-Object { $_ -is [Windows.Controls.Border] -and $_.Background -is [Windows.Media.SolidColorBrush] -and $_.Background.Color -eq [Windows.Media.Colors]::Lime })
    if ($fillBorder.Count -ne 1 -or [Math]::Abs($fillBorder[0].ActualWidth - 36) -gt 1.5) { throw ('Custom bar fill color or 30% width: ' + $(if($fillBorder){$fillBorder[0].ActualWidth})) }
    if (@(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Controls.TextBlock] -and $_.Text -eq '12/40' }).Count -ne 1) { throw 'Custom achievement text template' }
    Remove-Progress
    $achShelf.AchievementStyle = [LandingPage.Models.ShelfAchievementStyle]::Ring; $achShelf.AchievementHighlightComplete = $true; $achShelf.AchievementCompleteColor = '#FFFF0000'
    $achShelf.AchievementCompleteTemplate = 'Completed!'; $achShelf.ShowAchievementTrophy = $true; $achShelf.AchievementTrophyOnlyComplete = $true
    $info = Show-Progress 12 40
    if (@(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Shapes.Ellipse] }).Count -ne 1 -or @(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Controls.TextBlock] -and $_.Text -eq '30%' }).Count -ne 1) { throw 'Ring style with its percentage' }
    if (@(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Controls.TextBlock] -and $_.Text -eq '12/40' }).Count) { throw 'Ring-only style still shows the text' }
    if (@(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Shapes.Path] -and $_.Stretch -eq 'Uniform' }).Count) { throw 'Trophy shows before every achievement is unlocked' }
    Remove-Progress
    $achShelf.AchievementStyle = [LandingPage.Models.ShelfAchievementStyle]::RingAndText
    $info = Show-Progress 40 40
    $done = @(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Controls.TextBlock] -and $_.Text -eq 'Completed!' })
    $trophy = @(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Shapes.Path] -and $_.Stretch -eq 'Uniform' })
    if ($done.Count -ne 1 -or $done[0].Foreground.Color -ne [Windows.Media.Colors]::Red -or $trophy.Count -ne 1 -or $trophy[0].Fill.Color -ne [Windows.Media.Colors]::Red) { throw 'Completed text, completed color and trophy' }
    if (@(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Controls.TextBlock] -and $_.Text -eq [string][char]0x2713 }).Count -ne 1) { throw 'A completed ring does not show a check mark' }
    Remove-Progress
    $achShelf.ResetAchievementLook(); $achShelf.ShowAchievementTrophy = $false
    $info = Show-Progress 12 40
    if (@(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Controls.ProgressBar] }).Count -ne 1) { throw 'Reset achievement progress did not bring back the theme bar' }
    Remove-Progress
    'PASS: achievement progress keeps its default text and theme bar, and renders templates, custom bars, positions, rings, completed text/colors and the trophy.'

    # More progress types, fill effects and animations (12 of 40 = 30%).
    $achShelf.ResetAchievementLook(); $achShelf.ShowAchievementTrophy = $false; $achShelf.AchievementCustomColors = $true; $achShelf.AchievementBarColor = '#FF00FF00'; $achShelf.AchievementBarHeight = 10
    function Filled($root) { @(Get-Tree $root | Where-Object { $_ -is [Windows.Controls.Border] -and $_.Background -is [Windows.Media.SolidColorBrush] -and $_.Background.Color -eq [Windows.Media.Colors]::Lime }) }
    $achShelf.AchievementStyle = [LandingPage.Models.ShelfAchievementStyle]::Segments; $achShelf.AchievementSegments = 10
    $info = Show-Progress 12 40
    $segments = @(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Controls.Primitives.UniformGrid] })
    if ($segments.Count -ne 1 -or $segments[0].Children.Count -ne 10 -or (Filled $segments[0]).Count -ne 3) { throw ('Segmented bar: ' + (Filled $segments[0]).Count + ' filled') }
    if (@(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Controls.TextBlock] -and $_.Text -eq 'Achievements: 12/40 (30%)' }).Count -ne 1) { throw 'Segmented bar hides the text by default' }
    Remove-Progress
    $achShelf.AchievementBarHeight = 10; $info = Show-Progress 14 40
    $partial = @(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Controls.Grid] -and $_.ColumnDefinitions.Count -eq 2 -and [Math]::Abs($_.ColumnDefinitions[0].Width.Value - 0.5) -lt 0.01 })
    if ($partial.Count -ne 1) { throw 'The partly reached segment is not half filled (35%)' }
    Remove-Progress
    $achShelf.AchievementStyle = [LandingPage.Models.ShelfAchievementStyle]::Dots; $achShelf.AchievementHideText = $true
    $info = Show-Progress 12 40
    if ((Filled $achPanel).Count -ne 3 -or @(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Controls.TextBlock] -and $_.Text -match 'Achievements' }).Count) { throw 'Dots or hiding the text' }
    Remove-Progress
    $achShelf.AchievementStyle = [LandingPage.Models.ShelfAchievementStyle]::Line
    $info = Show-Progress 12 40
    if (@(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Shapes.Ellipse] }).Count -ne 1 -or (Filled $achPanel).Count -ne 1) { throw 'Line with a marker' }
    Remove-Progress
    $achShelf.AchievementStyle = [LandingPage.Models.ShelfAchievementStyle]::PerAchievement; $achShelf.AchievementBarHeight = 5
    $info = Show-Progress 12 40
    $wrap = @(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Controls.WrapPanel] })[0]
    if ($wrap.Children.Count -ne 40 -or (Filled $wrap).Count -ne 12) { throw 'One block per achievement' }
    Remove-Progress
    $info = Show-Progress 120 300
    $wrap = @(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Controls.WrapPanel] })[0]
    if ($wrap.Children.Count -ne 100 -or (Filled $wrap).Count -ne 40) { throw ('Grouped blocks for 300 achievements: ' + $wrap.Children.Count) }
    Remove-Progress
    $achShelf.AchievementStyle = [LandingPage.Models.ShelfAchievementStyle]::Gauge; $achShelf.AchievementHideText = $false
    $info = Show-Progress 12 40
    $arcs = @(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Shapes.Path] -and $_.Data -is [Windows.Media.PathGeometry] })
    if ($arcs.Count -ne 2 -or @(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Controls.TextBlock] -and $_.Text -eq '30%' }).Count -ne 1) { throw 'Half-circle gauge' }
    Remove-Progress
    $achShelf.AchievementStyle = [LandingPage.Models.ShelfAchievementStyle]::Stars
    $info = Show-Progress 12 40
    $clipped = @(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Controls.StackPanel] -and $_.Clip -is [Windows.Media.RectangleGeometry] })
    $starWidth = $clipped[0].Parent.Width
    if ($clipped.Count -ne 1 -or [Math]::Abs($clipped[0].Clip.Rect.Width - $starWidth * 0.3) -gt 0.5 -or @(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Shapes.Path] }).Count -ne 10) { throw 'Stars filled to 30%' }
    Remove-Progress
    $achShelf.AchievementStyle = [LandingPage.Models.ShelfAchievementStyle]::TextAndBar; $achShelf.AchievementBarType = [LandingPage.Models.ProgressBarType]::Solid; $achShelf.AchievementBarHeight = 12; $achShelf.AchievementPercentInBar = $true; $achShelf.AchievementTrackBorder = $true
    foreach ($effect in 'Gradient','Stripes','Glossy','Glow') {
        $achShelf.AchievementFill = [Enum]::Parse([LandingPage.Models.ShelfAchievementFill],$effect)
        $info = Show-Progress 12 40
        $fillPart = @(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Controls.Border] -and ($_.Background -is [Windows.Media.LinearGradientBrush] -or $_.Background -is [Windows.Media.DrawingBrush] -or ($_.Background -is [Windows.Media.SolidColorBrush] -and $_.Background.Color -eq [Windows.Media.Colors]::Lime)) })[0]
        $ok = switch ($effect) { 'Gradient' { $fillPart.Background -is [Windows.Media.LinearGradientBrush] } 'Stripes' { $fillPart.Background -is [Windows.Media.DrawingBrush] } 'Glossy' { $fillPart.Child -is [Windows.Controls.Border] } 'Glow' { $fillPart.Effect -is [Windows.Media.Effects.DropShadowEffect] } }
        if (!$ok) { throw ('Fill effect ' + $effect) }
        if (@(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Controls.TextBlock] -and $_.Text -eq '30%' }).Count -ne 1) { throw 'Percentage inside the bar' }
        if (@(Get-Tree $achPanel | Where-Object { $_ -is [Windows.Controls.Border] -and $_.BorderThickness.Left -eq 1 }).Count -lt 1) { throw 'Track outline' }
        Remove-Progress
    }
    $animationsField = [LandingPage.Views.ShelfGameInfo].GetField('AnimationsEnabled',[Reflection.BindingFlags]'Static,NonPublic'); $realAnimations = $animationsField.GetValue($null)
    try {
        $animationsField.SetValue($null,[Func[bool]]{ $true })
        $achShelf.AchievementFill = [LandingPage.Models.ShelfAchievementFill]::Solid; $achShelf.AchievementAnimation = [LandingPage.Models.ShelfAchievementAnimation]::GrowIn
        $info = Show-Progress 12 40; $barRoot = $achPanel.Children[$achPanel.Children.Count - 1]
        if (!($barRoot.RenderTransform -is [Windows.Media.ScaleTransform]) -or !$barRoot.RenderTransform.HasAnimatedProperties) { throw 'Fill-in animation' }
        Remove-Progress
        $achShelf.AchievementAnimation = [LandingPage.Models.ShelfAchievementAnimation]::Shimmer
        $info = Show-Progress 12 40; $barRoot = $achPanel.Children[$achPanel.Children.Count - 1]
        if (!($barRoot.OpacityMask -is [Windows.Media.LinearGradientBrush]) -or !$barRoot.OpacityMask.RelativeTransform.HasAnimatedProperties) { throw 'Shimmer animation' }
        Remove-Progress; Flush-Look
        if ($barRoot.OpacityMask.RelativeTransform.HasAnimatedProperties) { throw 'Shimmer kept running after the progress left the screen' }
        $animationsField.SetValue($null,[Func[bool]]{ $false })
        $info = Show-Progress 12 40; $barRoot = $achPanel.Children[$achPanel.Children.Count - 1]
        if ($barRoot.OpacityMask) { throw 'Animations play although Windows animations are off and the shelf follows that' }
        Remove-Progress
    } finally { $animationsField.SetValue($null,$realAnimations) }
    # Owner report: on a narrow card, stars (or a gauge) beside the text left it a few pixels, so it wrapped one letter per line.
    $achShelf.ResetAchievementLook(); $achShelf.ShowAchievementTrophy = $true; $achShelf.CustomizeMetadataText = $true; $achShelf.MetadataWrap = $true
    foreach ($ringSize in 28,96) { $achShelf.AchievementRingSize = $ringSize
    foreach ($narrowStyle in 'Stars','Gauge','RingAndText') {
        $achShelf.AchievementStyle = [Enum]::Parse([LandingPage.Models.ShelfAchievementStyle],$narrowStyle)
        $info = [LandingPage.Views.ShelfGameInfo]::new(); $info.Settings = $achShelf; $achHost = Host-Look $info 130 300
        [void]$addProgress.Invoke($info,@((New-Progress 12 40))); Flush-Look
        $label = @(Get-Tree $info | Where-Object { $_ -is [Windows.Controls.TextBlock] -and $_.Text -eq 'Achievements: 12/40 (30%)' })[0]
        $graphic = @(Get-Tree $info | Where-Object { $_ -is [Windows.Controls.Viewbox] })[0]
        if (!$graphic) { throw ($narrowStyle + ' graphic is not shrink-to-fit') }
        if (!$label -or $label.ActualWidth -lt 60 -or $label.ActualHeight -gt 50) { throw ($narrowStyle + ' (size ' + $ringSize + ') squeezes the achievement text on a narrow card: ' + [int]$label.ActualWidth + 'x' + [int]$label.ActualHeight) }
        $right = $graphic.TransformToAncestor($info).TransformBounds([Windows.Rect]::new(0,0,$graphic.ActualWidth,$graphic.ActualHeight)).Right
        if ($right -gt 131) { throw ($narrowStyle + ' (size ' + $ringSize + ') graphic does not fit a narrow card: ends at ' + [int]$right) }
        [void]$view.Content.Children.Remove($achHost)
    } }
    $achShelf.CustomizeMetadataText = $false; $achShelf.MetadataWrap = $false
    $achShelf.ResetAchievementLook()
    'PASS: segmented bar (partial block), dots, line with marker, blocks per achievement (grouped), gauge, stars, every fill effect, percentage inside, track outline, fill-in and shimmer animations (stopped when removed, off with Windows animations).'

    # Info card: order, layout (lines, row, chips), formats and texts on a real ShelfGameInfo with a game.
    $cardGame = [Playnite.SDK.Models.Game]::new(); $cardGame.Name = 'Card game'; $cardGame.Playtime = 45000; $cardGame.PlayCount = 3; $cardGame.Favorite = $true; $cardGame.IsInstalled = $false
    $cardShelf = [LandingPage.Models.ShelveProperties]::new(); $cardShelf.ShowPlaytime = $true; $cardShelf.ShowPlayCount = $true; $cardShelf.ShowFavoriteBadge = $true; $cardShelf.ShowInstallationStatus = $true
    $cardInfo = [LandingPage.Views.ShelfGameInfo]::new(); $cardInfo.IncludeTitle = $false; $cardInfo.Settings = $cardShelf; $cardInfo.Model = [LandingPage.Models.GameModel]::new($cardGame)
    $cardHost = Host-Look $cardInfo 320 220
    function Card-Texts { Flush-Look; @(Get-Tree $cardInfo | Where-Object { $_ -is [Windows.Controls.TextBlock] } | ForEach-Object { $_.Text }) }
    $lines = Card-Texts
    $playtimeLine = $lines | Where-Object { $_ -match '^Playtime: 12[.,]5 h$' }
    if (!$playtimeLine -or ($lines -join '|') -notmatch 'Played: 3 times\|.*Favorite\|Not installed$') { throw ('Default info card: ' + ($lines -join '|')) }
    $cardShelf.MoveInfoItem('Installation', -15); $cardShelf.PlaytimeFormat = [LandingPage.Models.ShelfPlaytimeFormat]::HoursMinutes; $cardShelf.NotInstalledText = 'Not on this PC'; $cardShelf.FavoriteText = 'Loved'
    $lines = Card-Texts
    if ($lines[0] -ne 'Not on this PC' -or $lines -notcontains 'Playtime: 12 h 30 min' -or $lines -notcontains 'Loved') { throw ('Info order, playtime format or texts: ' + ($lines -join '|')) }
    $cardShelf.InstallationDisplay = [LandingPage.Models.ShelfInstallationDisplay]::OnlyInstalled
    if ((Card-Texts) -contains 'Not on this PC') { throw 'Installation status shows for a game that is not installed' }
    $cardShelf.InfoLayout = [LandingPage.Models.ShelfInfoLayout]::Row; $cardShelf.InfoSeparator = ' | '
    $lines = Card-Texts; $flow = @(Get-Tree $cardInfo | Where-Object { $_ -is [Windows.Controls.WrapPanel] })
    if ($flow.Count -ne 1 -or @($lines | Where-Object { $_ -eq ' | ' }).Count -ne 2) { throw ('Row layout with separators: ' + ($lines -join '#')) }
    $cardShelf.InfoLayout = [LandingPage.Models.ShelfInfoLayout]::Chips; $cardShelf.InfoChipColor = '#FF0000FF'; $cardShelf.InfoChipCornerRadius = 5
    $lines = Card-Texts; $chips = @(Get-Tree $cardInfo | Where-Object { $_ -is [Windows.Controls.Border] -and $_.Background -is [Windows.Media.SolidColorBrush] -and $_.Background.Color -eq [Windows.Media.Colors]::Blue })
    if ($chips.Count -ne 3 -or $chips[0].CornerRadius.TopLeft -ne 5 -or ($lines -contains ' | ')) { throw ('Chips layout: ' + $chips.Count) }
    $cardShelf.InfoTextShadow = $true; Flush-Look
    if (!($cardInfo.Effect -is [Windows.Media.Effects.DropShadowEffect]) -or $cardInfo.Effect.Color -ne [Windows.Media.Colors]::Black) { throw 'Info text shadow' }
    # Step 25.11: the shadow has its own color (Info text tab) and is not reset with the info layout.
    $cardShelf.InfoShadowColor = '#FF0000'; Flush-Look
    if ($cardInfo.Effect.Color -ne [Windows.Media.Colors]::Red) { throw 'The info text shadow color was not applied' }
    $cardShelf.ResetInfoLayout(); $lines = Card-Texts
    if (!$cardInfo.Effect -or ($lines -join '|') -notmatch '^Playtime: 12[.,]5 h\|Played: 3 times\|') { throw ('Reset info layout did not restore the card (or reset the shadow): ' + ($lines -join '|')) }
    $cardShelf.InfoTextShadow = $false; Flush-Look; if ($cardInfo.Effect) { throw 'Turning the info text shadow off left it on' }
    # The fade's length (Info background tab): from clear to the full color over that share of the area.
    $fadeBrush = [LandingPage.Controls.MetadataBackgroundConverter]::new().Convert(@('#000000',1.0,$true,[Windows.VerticalAlignment]::Bottom,0.3),[object],$null,[Globalization.CultureInfo]::InvariantCulture)
    if ($fadeBrush.GradientStops[1].Offset -ne 0.3 -or $fadeBrush.GradientStops[0].Color.A -ne 0) { throw 'The fade length was not used' }
    $fadeTop = [LandingPage.Controls.MetadataBackgroundConverter]::new().Convert(@('#000000',1.0,$true,[Windows.VerticalAlignment]::Top,0.3),[object],$null,[Globalization.CultureInfo]::InvariantCulture)
    if ([Math]::Abs($fadeTop.GradientStops[1].Offset - 0.7) -gt .001) { throw 'The fade length from the top was not used' }
    $oldFade = [LandingPage.Controls.MetadataBackgroundConverter]::new().Convert(@('#000000',1.0,$true,[Windows.VerticalAlignment]::Bottom),[object],$null,[Globalization.CultureInfo]::InvariantCulture)
    if ($oldFade.GradientStops[1].Offset -ne 0.6) { throw 'Without a length the fade should stay as before (0.6)' }
    [void]$view.Content.Children.Remove($cardHost)
    'PASS: the info card keeps its default lines and renders the chosen order, playtime format, texts, installation filter, row with separators, chips, text shadow with its own color and the fade length.'

    # Most Played: a light view model with two ranked games, rendered through the real MostPlayedView.
    $mpModel = [Runtime.Serialization.FormatterServices]::GetUninitializedObject([LandingPage.ViewModels.GameActivity.MostPlayedViewModel])
    $mpModel.GetType().GetField('settings',[Reflection.BindingFlags]'Instance,NonPublic').SetValue($mpModel,$settingsModel)
    $mpGroups = [Collections.ObjectModel.ObservableCollection[LandingPage.Models.GameGroup]]::new()
    $mpModel.GetType().GetField('specialGames',[Reflection.BindingFlags]'Instance,NonPublic').SetValue($mpModel,$mpGroups)
    $mpGroup = [LandingPage.Models.GameGroup]::new(); $mpGroup.Label = 'This month'
    foreach($index in 0..1) { $m = [LandingPage.Models.GameModel]::new($lookGames[$index]); $m.Rank = $index + 1; $m.Caption = ('{0} h' -f (5 - $index)); $mpGroup.Games.Add($m) }
    $mpGroups.Add($mpGroup)
    try { $mpView = [LandingPage.Views.MostPlayedView]::new() } catch { $detail = $_.Exception; while ($detail.InnerException) { $detail = $detail.InnerException }; throw ('Most Played view does not load: ' + $detail.Message) }
    $mpView.DataContext = $mpModel
    $mpHost = Host-Look $mpView 600 300
    $mpLook = [LandingPage.LandingPageSettings].GetProperty('MostPlayedLook').GetValue($settingsModel.Settings)
    $groupList = @(Find-Visual $mpView 'GroupList')[0]
    $mpItem = $groupList.ItemContainerGenerator.ContainerFromIndex(0)
    if(!$mpItem -or $mpItem.Margin.Left -ne 7) { throw 'Most Played games are not rendered with the earlier spacing' }
    # Most Played's buttons are revealed by the image grid's actual IsMouseOver.
    $mpButtons = @(Find-Visual $mpItem 'Buttons')[0]
    $mpButtons.Visibility = 'Visible'; Flush-Look
    Check-CoverClicks $mpView $mpItem $mpLook.Shelf
    $mpButtons.ClearValue([Windows.UIElement]::VisibilityProperty); Flush-Look
    'PASS: Most Played cover buttons and configurable cover clicks act independently.'
    $controllerProperty = [LandingPage.Controls.ShelfHover].GetField('ControllerProperty',[Reflection.BindingFlags]'Static,NonPublic').GetValue($null)
    if($mpItem.GetValue($controllerProperty) -eq $null -or [LandingPage.Controls.ShelfHover]::GetSettings($mpItem) -ne $mpLook.Shelf) { throw 'Most Played does not use the shelf hover effects' }
    $heading = @(Get-Tree $mpView | Where-Object { $_ -is [Windows.Controls.TextBlock] -and $_.Style -ne $null -and $_.Style.BasedOn -ne $null -and @(Get-Tree $_ | Where-Object { $_ -is [Windows.Controls.TextBlock] -and $_.Text -eq 'This month' }).Count })[0]
    if(!$heading -or !$heading.IsVisible -or $heading.HorizontalAlignment -ne 'Left') { throw 'Most Played heading is not shown on the left' }
    $rank = @(Find-Visual $mpItem 'RankPill')[0]; $stat = @(Find-Visual $mpItem 'StatPill')[0]
    if($rank.Visibility -ne 'Collapsed' -or $stat.Visibility -ne 'Collapsed') { throw 'Rank or playtime badges show by default' }
    $mpLook.ShowRank = $true; $mpLook.ShowStats = $true; $mpLook.GameSpacing = 15; $mpLook.HeadingAlignment = [Windows.HorizontalAlignment]::Right; $mpLook.CustomizeHeading = $true; $mpLook.HeadingSize = 27; Flush-Look
    $rankText = @(Get-Tree $rank | Where-Object { $_ -is [Windows.Controls.TextBlock] })[0].Text
    $statText = @(Get-Tree $stat | Where-Object { $_ -is [Windows.Controls.TextBlock] })[0].Text
    if($rank.Visibility -ne 'Visible' -or $rankText -ne '#1' -or $stat.Visibility -ne 'Visible' -or $statText -ne '5 h') { throw ('Rank and playtime badges: ' + $rankText + ' / ' + $statText) }
    if($mpItem.Margin.Left -ne 15 -or $heading.HorizontalAlignment -ne 'Right' -or $heading.FontSize -ne 27) { throw 'Most Played spacing or heading options are not applied' }
    $mpLook.DimNotInstalled = $true; Flush-Look
    $mpSecond = $groupList.ItemContainerGenerator.ContainerFromIndex(1)
    if([Math]::Abs(@(Find-Visual $mpSecond 'GameContent')[0].Opacity - 0.5) -gt 0.001) { throw 'Most Played does not fade games that are not installed' }
    $mpLook.ShowHeadings = $false; Flush-Look
    if($heading.IsVisible) { throw 'Most Played headings cannot be hidden' }
    $mpLook.ResetLook(); Flush-Look
    if($heading.IsVisible -ne $true -or $rank.Visibility -ne 'Collapsed' -or $mpItem.Margin.Left -ne 7) { throw 'Most Played reset look did not restore the view' }
    # Step 25.19: the shelf look in Most Played. Covers fit the widget, also with info lines below them.
    $mpShelf = $mpLook.Shelf
    $mpCover = @(Find-Visual $mpItem 'ImageGrid')[0]
    if ([Math]::Abs($mpCover.ActualWidth - $mpView.CoverWidth) -gt 1 -or $mpView.CoverWidth -gt 140.5) { throw "Most Played cover width $($mpCover.ActualWidth) / $($mpView.CoverWidth)" }
    Check-RowCover $mpItem $lookGames[0] 'Most Played'
    $mpShelf.MetadataPosition = [LandingPage.Models.ShelfMetadataPosition]::BelowWithTitle; $mpShelf.ShowPlaytime = $true; $mpShelf.ShowInstallationStatus = $true
    foreach($pass in 1..4) { Flush-Look }
    $mpInfo = @(Get-Tree $mpItem | Where-Object { $_ -is [LandingPage.Views.ShelfGameInfo] })[0]
    if (!$mpInfo.IsVisible -or @(Get-Tree $mpInfo | Where-Object { $_ -is [Windows.Controls.TextBlock] -and $_.Text -like 'Playtime:*' }).Count -ne 1) { throw 'Most Played shows no info card' }
    $mpBottom = $mpInfo.TransformToAncestor($mpView).Transform([Windows.Point]::new(0,$mpInfo.ActualHeight)).Y
    if ($mpBottom -gt $mpView.ActualHeight + 1) { throw "Most Played info is cut off: $mpBottom of $($mpView.ActualHeight)" }
    if (@(Find-Visual $mpItem 'NameTextBlock')[0].Visibility -ne 'Hidden') { throw 'Most Played draws the title on the cover too' }
    $mpShelf.UseCustomCoverWidth = $true; $mpShelf.CoverWidth = 210; $mpShelf.UseCustomAspectRatio = $true; $mpShelf.CoverAspectRatio = 1; $mpShelf.CoverCornerRadius = 25; Flush-Look
    if ($mpCover.ActualWidth -ne 210 -or $mpCover.ActualHeight -ne 210 -or [LandingPage.Controls.RoundedClip]::GetRadius($mpCover) -ne 25) { throw 'Most Played own cover width, shape or corners' }
    $mpShelf.CardWidth = 150
    foreach($style in @('CoverGrid','CompactList','WideCards','CoverRow')) {
        $mpShelf.DisplayStyle = [LandingPage.Models.ShelfDisplayStyle]$style; Flush-Look; Flush-Look
        $groupList = @(Find-Visual $mpView 'GroupList')[0]; $styled = $groupList.ItemContainerGenerator.ContainerFromIndex(0); $other = $groupList.ItemContainerGenerator.ContainerFromIndex(1)
        $size = @(Find-Visual $styled 'ImageGrid')[0]; $expected = switch($style) { CoverGrid { 150 } CompactList { 32 } WideCards { 240 } CoverRow { 210 } }
        if ([Math]::Abs($size.ActualWidth - $expected) -gt 0.5) { throw "Most Played $style is $($size.ActualWidth) wide" }
        $first = $styled.TransformToAncestor($groupList).Transform([Windows.Point]::new(0,0)); $second = $other.TransformToAncestor($groupList).Transform([Windows.Point]::new(0,0))
        if (($style -eq 'CompactList') -ne ($second.Y -gt $first.Y)) { throw "Most Played $style lays the games out wrongly" }
    }
    # Popup: the shelf popup with this widget's own settings, on or off.
    $mpItem = $groupList.ItemContainerGenerator.ContainerFromIndex(0)
    $mpPopup = $mpView.FindName('DetailsPopup'); $showMpPopup = $mpView.GetType().GetMethod('ShowPopup',[Reflection.BindingFlags]'Instance,NonPublic')
    [LandingPage.LandingPageSettings].GetProperty('ShowDetails').SetValue($settingsModel.Settings,$true)
    $mpShelf.PopupOverride.OpenDelayMs = 60000; [void]$showMpPopup.Invoke($mpView,@($mpGroup.Games[0],$mpItem))
    if ($mpPopup.IsOpen -or $mpPopup.Settings -ne $mpShelf.PopupOverride -or $mpPopup.DataContext -ne $mpGroup.Games[0]) { throw 'Most Played popup ignores its settings' }
    $mpShelf.PopupOverride.OpenDelayMs = 0; [void]$showMpPopup.Invoke($mpView,@($mpGroup.Games[0],$mpItem))
    if (!$mpPopup.IsOpen) { throw 'Most Played popup does not open' }
    $mpShelf.HoverShowDetails = $false
    if ($mpPopup.IsOpen) { throw 'Turning the Most Played popup off leaves it open' }
    [void]$showMpPopup.Invoke($mpView,@($mpGroup.Games[0],$mpItem)); if ($mpPopup.IsOpen) { throw 'Most Played popup shows while off' }
    # Step 25.19: the banner stack, here and on a shelf.
    $stackType = [LandingPage.Controls.CardStackPanel]
    $stackType.GetField('AnimationsEnabled',[Reflection.BindingFlags]'Static,NonPublic').SetValue($null,[Func[bool]]{ $false })
    $mpShelf.StackWidth = 300; $mpShelf.DisplayStyle = [LandingPage.Models.ShelfDisplayStyle]::CardStack; foreach($pass in 1..3) { Flush-Look }
    $mpStack = @(Get-Tree $mpView | Where-Object { $_ -is $stackType })[0]
    if (!$mpStack -or $mpStack.FrontIndex -ne 0 -or @(Get-Tree $mpStack.Front | Where-Object { $_ -is [LandingPage.Views.StackedGameCard] }).Count -ne 1) { throw 'Most Played does not draw the banner stack' }
    $stackBottom = $mpStack.TransformToAncestor($mpView).Transform([Windows.Point]::new(0,$mpStack.ActualHeight)).Y
    if ($stackBottom -gt $mpView.ActualHeight + 1) { throw "The Most Played banner stack is cut off: $stackBottom of $($mpView.ActualHeight)" }

    $stackGames = [Collections.Generic.List[Playnite.SDK.Models.Game]]::new(); $stackFiles = @()
    foreach($index in 1..6) {
        $drawing = [Windows.Media.DrawingVisual]::new(); $context = $drawing.RenderOpen()
        $context.DrawRectangle([Windows.Media.LinearGradientBrush]::new([Windows.Media.Color]::FromRgb(40*$index,200-30*$index,90+20*$index),[Windows.Media.Color]::FromRgb(20,30,30*$index),35),$null,[Windows.Rect]::new(0,0,640,360)); $context.Close()
        $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new(640,360,96,96,[Windows.Media.PixelFormats]::Pbgra32); $bitmap.Render($drawing)
        $file = Join-Path ([IO.Path]::GetTempPath()) "startpage-stack-$PID-$index.png"; $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new(); $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
        $stream = [IO.File]::Create($file); $encoder.Save($stream); $stream.Dispose(); $stackFiles += $file
        $g = [Playnite.SDK.Models.Game]::new(); $g.Name = "Stack game $index"; $g.BackgroundImage = $file; $g.IsInstalled = $true; $g.Playtime = 45840; $g.LastActivity = [datetime]::Now.AddDays(-$index); $stackGames.Add($g)
    }
    try {
        $stackShelf = [LandingPage.Models.ShelveProperties]::CreatePreset([LandingPage.Models.ShelfPreset]::ContinuePlaying)
        $stackModel = [LandingPage.ViewModels.ShelveViewModel].GetConstructors()[0].Invoke([object[]]@($stackShelf,$shelfWidget,$api,$null,[Collections.ObjectModel.ObservableCollection[LandingPage.Models.GameModel]]::new()))
        [void]$applySelection.Invoke($stackModel,@(,$stackGames))
        $stackView = [LandingPage.Views.ShelveView]::new(); $stackView.DataContext = $stackModel
        $stackHost = Host-Look $stackView 620 330; Flush-Look
        $stack = @(Get-Tree $stackView | Where-Object { $_ -is $stackType })[0]
        if (!$stack) { throw 'The shelf does not draw the banner stack' }
        function Card-Name($card) { $card.DataContext.Game.Name }
        $cards = @(0..5 | ForEach-Object { $stackView.GameListBox.ItemContainerGenerator.ContainerFromIndex($_) })
        if ((Card-Name $stack.Front) -ne 'Stack game 1' -or @($cards | Where-Object { $_.Visibility -eq 'Visible' }).Count -ne 4) { throw 'The stack should show the first game and three behind it' }
        if (@(Get-Tree $cards[5] | Where-Object { $_ -is [LandingPage.Views.StackedGameCard] }).Count) { throw 'A banner that is not shown was built' }
        $grid = @(Find-Visual $cards[0] 'ImageGrid')[0]
        if ([Math]::Abs($cards[0].RenderSize.Width / $cards[0].RenderSize.Height - $grid.ActualWidth / $grid.ActualHeight) -gt 0.2 -or $grid.ActualWidth -lt 300) { throw "Banner size $($grid.ActualWidth)x$($grid.ActualHeight)" }
        $edges = @($cards[0..3] | ForEach-Object { $_.TransformToAncestor($stack).TransformBounds([Windows.Rect]::new($_.RenderSize)) })
        foreach($i in 1..3) { if ($edges[$i].Right -le $edges[$i-1].Right + 5 -or $edges[$i].Height -ge $edges[$i-1].Height) { throw 'The banners behind do not peek out on the right' } }
        if ($edges[3].Right -gt $stack.ActualWidth + 1) { throw 'The last banner is cut off' }
        $text = (@(Get-Tree $cards[0] | Where-Object { $_ -is [Windows.Controls.TextBlock] -and $_.IsVisible } | ForEach-Object Text) -join '|')
        if ($text -notmatch 'Stack game 1' -or $text -notmatch '12 h 44 min' -or $text -match 'Playtime:') { throw "Continue playing text: $text" }
        if ($env:STACK_PNG) {
            $shot = [Windows.Media.Imaging.RenderTargetBitmap]::new(620,330,96,96,[Windows.Media.PixelFormats]::Pbgra32); $shot.Render($stackView)
            $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new(); $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($shot)); $stream = [IO.File]::Create($env:STACK_PNG); $encoder.Save($stream); $stream.Dispose()
        }
        # Arrows, wrapping around, and clicks: a banner behind comes forward and never starts its game.
        $next = @(Find-Visual $cards[0] 'NextButton')[0]
        $next.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent,$next)); Flush-Look
        if ((Card-Name $stack.Front) -ne 'Stack game 2' -or $cards[4].Visibility -ne 'Visible' -or $cards[0].Visibility -ne 'Collapsed') { throw 'The next arrow does not flip the stack' }
        if (!$stackType::BlocksClick($cards[1]) -or !$stackType::BlocksClick($cards[2])) { throw 'A click during a flip or on a banner behind is not kept from the game' }
        Pump-Look 550
        if ($stackType::BlocksClick($cards[1])) { throw 'The front banner cannot be clicked' }
        $stack.Flip(-2); Flush-Look; if ((Card-Name $stack.Front) -ne 'Stack game 6') { throw 'The stack does not wrap around backwards' }
        $press = [Windows.Input.MouseButtonEventArgs]::new([Windows.Input.Mouse]::PrimaryDevice,0,[Windows.Input.MouseButton]::Left); $press.RoutedEvent = [Windows.Input.Mouse]::PreviewMouseDownEvent
        @(Find-Visual $cards[1] 'Artwork')[0].RaiseEvent($press); Flush-Look
        if ((Card-Name $stack.Front) -ne 'Stack game 2' -or !$press.Handled) { throw 'Clicking a banner behind does not bring it forward' }
        if ($stack.MoveFront(-1) -eq $null -or $stack.MoveFront(-1) -ne $null) { throw 'Left should flip back to the first game and then leave the stack' }
        # The chosen game stays in front when the order changes; an untouched stack shows the first game.
        $stack.Flip(2); Flush-Look; $front = Card-Name $stack.Front
        $moved = [Collections.Generic.List[Playnite.SDK.Models.Game]]::new($stackGames); $moved.Reverse(); [void]$applySelection.Invoke($stackModel,@(,$moved)); Flush-Look; Flush-Look
        if ((Card-Name $stack.Front) -ne $front) { throw "A refresh changed the front banner from $front to $(Card-Name $stack.Front)" }
        # Every side stays inside the widget, also with one game, and with the animation on.
        foreach($side in 'Left','Above','Below','Right') {
            $stackShelf.StackSide = [LandingPage.Models.ShelfStackSide]$side; Flush-Look
            foreach($card in @($stack.Children | Where-Object { $_.Visibility -eq 'Visible' })) {
                $box = $card.TransformToAncestor($stack).TransformBounds([Windows.Rect]::new($card.RenderSize))
                if ($box.Left -lt -1 -or $box.Top -lt -1 -or $box.Right -gt $stack.ActualWidth + 1 -or $box.Bottom -gt $stack.ActualHeight + 1) { throw "A banner leaves the stack ($side): $box in $($stack.RenderSize)" }
            }
        }
        $stackType.GetField('AnimationsEnabled',[Reflection.BindingFlags]'Static,NonPublic').SetValue($null,[Func[bool]]{ $true })
        $before = $stack.FrontIndex; $stack.Flip(1); $stack.Flip(1); Pump-Look 700; Flush-Look
        if ($stack.FrontIndex -ne ($before + 2) % 6 -or $stack.HasAnimatedProperties -or @($stack.Children | Where-Object { $_.Visibility -eq 'Visible' }).Count -ne 4 -or $stack.Front.Opacity -ne 1) { throw 'An animated flip does not settle' }
        $single = [Collections.Generic.List[Playnite.SDK.Models.Game]]::new(); $single.Add($stackGames[0]); [void]$applySelection.Invoke($stackModel,@(,$single)); Flush-Look; Flush-Look
        $stack.Flip(1); if ((Card-Name $stack.Front) -ne 'Stack game 1') { throw 'A stack with one game' }
        $stackShelf.DisplayStyle = [LandingPage.Models.ShelfDisplayStyle]::CoverRow; Flush-Look; Flush-Look
        if (@(Get-Tree $stackView | Where-Object { $_ -is $stackType }).Count -or !@(Find-Visual $stackView 'CoverBorder').Count) { throw 'Leaving the banner stack does not bring the cover row back' }
        [void]$view.Content.Children.Remove($stackHost)
    } finally { foreach($file in $stackFiles) { Remove-Item $file -ErrorAction SilentlyContinue } }
    'PASS: the banner stack draws, flips (arrows, clicks, wrap-around), keeps its game, stays inside the widget and builds only what it shows.'
    $mpLook.EmptyMessage = 'Nothing here'; $mpGroups.Clear(); Flush-Look
    if (!$mpView.FindName('EmptyText').IsVisible) { throw 'Most Played empty message' }
    'PASS: Most Played has the shelf display styles, cover size and shape, info card, popup and an empty message.'
    [void]$view.Content.Children.Remove($mpHost)
    'PASS: Most Played renders with the shelf hover engine, headings, rank and playtime badges, spacing and fading.'
'@
Invoke-Expression ($prefix + "`n" + $body + "`n" + $cleanup)
