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
    $popup = $null; try { $popup = [LandingPage.Views.GameDetailsPopup]::new() } catch { 'NOTE: the details popup needs Playnite add-ons here; only its settings were checked.' }
    if($popup) {
        $popup.ShowTrailer = $false; if($popup.FindName('VideoHost').Visibility -ne 'Collapsed') { throw 'Background image only still shows the trailer player' }
        $popup.ShowTrailer = $true; if($popup.FindName('VideoHost').Visibility -ne 'Visible') { throw 'The trailer player does not come back' }
    }
    'PASS: the details popup keeps the trailer by default, can show the background image only, limits its image opacity and loads older widgets unchanged.'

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
    [LandingPage.Controls.ShelfHover]::SetIsHovered($items[0],$true); Flush-Look
    if($buttons.Visibility -ne 'Visible') { throw 'Play and info buttons do not show on the hovered cover' }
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
    $shelf.MetadataOverlayVertical = [Windows.VerticalAlignment]::Top; $shelf.MetadataOverlayHorizontal = [Windows.HorizontalAlignment]::Right; $shelf.MetadataOverlayMargin = 6; Flush-Look
    if ($card.VerticalAlignment -ne 'Top' -or $card.HorizontalAlignment -ne 'Right' -or $card.Margin.Top -ne 6) { throw 'Over-artwork position is not applied' }
    $shelf.MetadataOverlayOnHover = $true; Flush-Look
    if ($card.Opacity -ne 0) { throw 'Hover-only info shows without hovering' }
    [LandingPage.Controls.ShelfHover]::SetIsHovered($items[0],$true); Flush-Look
    if ($card.Opacity -ne 1) { throw 'Hover-only info does not show on the hovered game' }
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
    [void]$applySelection.Invoke($shelfModel,@(,$lookGames)); Flush-Look
    if ($shelfModel.IsLargeShelf -or $shelfModel.IsLoadingGames -or $shelfModel.Games.Count -ne 3 -or $shelfView.GameListBox.ItemContainerGenerator.ContainerFromIndex(2) -eq $null) { throw 'A shelf that became small again did not go back to its normal panel' }
    $items = @(0..2 | ForEach-Object { $shelfView.GameListBox.ItemContainerGenerator.ContainerFromIndex($_) })
    'PASS: large shelves load in steps with a progress bar, keep their order and only build visible covers; small shelves return to normal.'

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
    $controllerProperty = [LandingPage.Controls.ShelfHover].GetField('ControllerProperty',[Reflection.BindingFlags]'Static,NonPublic').GetValue($null)
    if($mpItem.GetValue($controllerProperty) -eq $null -or [LandingPage.Controls.ShelfHover]::GetSettings($mpItem) -ne $mpLook.Hover) { throw 'Most Played does not use the shelf hover effects' }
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
    [void]$view.Content.Children.Remove($mpHost)
    'PASS: Most Played renders with the shelf hover engine, headings, rank and playtime badges, spacing and fading.'
'@
Invoke-Expression ($prefix + "`n" + $body + "`n" + $cleanup)
