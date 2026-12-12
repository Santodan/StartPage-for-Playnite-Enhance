# Run -STA. Step 25.6 utility widgets: Text, Clock, Image, Divider / spacer media and label, Shortcuts, Notes / checklist and
# their tabbed editors. Reuses the in-memory API/window fixture without executing the full dashboard suite.
$fixture = Get-Content (Join-Path $PSScriptRoot 'Test-DashboardPages.ps1') -Raw
$marker = '    $window.Show()'
$prefix = $fixture.Substring(0,$fixture.IndexOf($marker)+$marker.Length)
$utilityTestRoot = Split-Path $PSScriptRoot -Parent
$prefix = $prefix.Replace('$root = Split-Path $PSScriptRoot -Parent','$root = $utilityTestRoot')
$cleanup = $fixture.Substring($fixture.LastIndexOf('} finally {'))
$body = @'
    foreach($type in @([Windows.Controls.TextBox],[Windows.Controls.Expander],[Windows.Controls.CheckBox],[Windows.Controls.ComboBox],[Windows.Controls.Button])) {
        if(!$app.Resources.Contains($type)) { $app.Resources.Add($type,[Windows.Style]::new($type)) }
    }
    function Flush-Utility { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle); $window.UpdateLayout() }
    function Get-Descendants($node) { $count = [Windows.Media.VisualTreeHelper]::GetChildrenCount($node); for($k = 0; $k -lt $count; $k++) { $child = [Windows.Media.VisualTreeHelper]::GetChild($node,$k); $child; Get-Descendants $child } }
    function Json($value) { [Newtonsoft.Json.JsonConvert]::SerializeObject($value) }
    function Host($element,$width,$height) { $border = [Windows.Controls.Border]::new(); $border.Width = $width; if($height) { $border.Height = $height }; $border.HorizontalAlignment = 'Left'; $border.VerticalAlignment = 'Top'; $border.Child = $element; [void]$view.Content.Children.Add($border); Flush-Utility; $border }
    function Unhost($border) { $border.Child = $null; [void]$view.Content.Children.Remove($border); Flush-Utility }
    function Pixels($element) {
        Flush-Utility
        $width = [int][Math]::Max(1,[Math]::Ceiling($element.ActualWidth)); $height = [int][Math]::Max(1,[Math]::Ceiling($element.ActualHeight))
        $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new($width,$height,96,96,[Windows.Media.PixelFormats]::Pbgra32); $bitmap.Render($element)
        $data = [byte[]]::new($width*$height*4); $bitmap.CopyPixels($data,$width*4,0)
        $count = 0; for($index=3;$index -lt $data.Length;$index+=4) { if($data[$index] -gt 0) { $count++ } }; $count
    }
    function Save-Png($path,$color) {
        $bitmap = [Windows.Media.Imaging.WriteableBitmap]::new(8,8,96,96,[Windows.Media.PixelFormats]::Bgra32,$null)
        $pixels = [byte[]]::new(8*8*4); for($i=0;$i -lt $pixels.Length;$i+=4) { $pixels[$i] = $color[0]; $pixels[$i+1] = $color[1]; $pixels[$i+2] = $color[2]; $pixels[$i+3] = 255 }
        $bitmap.WritePixels([Windows.Int32Rect]::new(0,0,8,8),$pixels,32,0)
        $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new(); $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
        $stream = [IO.File]::Create($path); try { $encoder.Save($stream) } finally { $stream.Dispose() }
    }
    $mediaFolder = Join-Path $tempRoot 'utility-media'; [void][IO.Directory]::CreateDirectory($mediaFolder)
    $pngA = Join-Path $mediaFolder 'alpha.png'; $pngB = Join-Path $mediaFolder 'beta.png'; $pngC = Join-Path $mediaFolder 'gamma.png'
    Save-Png $pngA @(0,0,255); Save-Png $pngB @(0,255,0); Save-Png $pngC @(255,0,0)

    # Catalog and factory: the new Notes / checklist widget.
    $catalog = @($plugin.GetAvailableStartPageViews().Views | Where-Object ViewId -eq 'NotesWidget')
    if($catalog.Count -ne 1 -or !$catalog[0].AllowMultipleInstances) { throw 'Notes / checklist widget missing or single-instance only' }
    if(!($plugin.GetStartPageView('NotesWidget',[guid]::NewGuid()) -is [LandingPage.Views.NotesWidgetView])) { throw 'Notes widget factory does not create the notes view' }
    'PASS: the Notes / checklist widget is registered, allows several instances and is created by the factory.'

    # Old layouts load with the earlier look; new options round-trip through profile clones.
    $legacy = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"ViewId":"TextWidget","TextSettings":{"Text":"Hi {there}","FontSize":30},"ClockSettings":{"TimeSize":90},"ImageSettings":{"ImagePath":"C:\\x.png","Link":"https://example.com"}}',[LandingPage.Models.Layout.ViewProperties])
    $t = $legacy.TextSettings; $c = $legacy.ClockSettings; $i = $legacy.ImageSettings
    if($t.UsePlaceholders -or $t.TextCase -ne 'AsTyped' -or $t.ShadowEnabled -or $t.ShrinkToFit -or $t.FontFamily -ne '' -or $t.LineHeight -ne 0 -or $t.TextOpacity -ne 1) { throw 'Old text widgets do not load with the earlier look' }
    if($c.Style -ne 'Digital' -or !$c.ShowTime -or $c.ShowGreeting -or $c.TimeZoneId -ne '' -or $c.DatePosition -ne 'Below' -or !$c.ShowDesignator -or $c.LeadingZero -or $c.TimeBold) { throw 'Old clocks do not load with the earlier look' }
    if($i.Source -ne 'File' -or $i.ClickAction -ne 'OpenLink' -or $i.CornerRadius -ne 0 -or $i.ShowCaption -or $i.FlipHorizontal -or $i.HorizontalAlignment -ne 'Center') { throw 'Old image widgets do not load with the earlier look' }
    $legacyDivider = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Mode":0,"LineThickness":3}',[LandingPage.Settings.DividerWidgetSettings])
    if($legacyDivider.HasMedia -or $legacyDivider.LabelText -ne '' -or !$legacyDivider.CutLine -or $legacyDivider.OrnamentPosition -ne 'Center') { throw 'Old dividers do not load without media and label' }
    $legacyShortcut = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Layout":0,"Items":[{"Kind":3,"Target":"https://example.com"}]}',[LandingPage.Settings.ShortcutWidgetSettings])
    if($legacyShortcut.HoverEffect -ne 'Theme' -or $legacyShortcut.GameArt -ne 'Icon' -or !$legacyShortcut.ShowTooltips -or $legacyShortcut.Columns -ne 4 -or $legacyShortcut.Items[0].BackgroundColor -ne '' -or $legacyShortcut.Items[0].Kind -ne 'Website') { throw 'Old shortcut widgets do not load with the earlier look' }
    $props = [LandingPage.Models.Layout.ViewProperties]::new(); $props.ViewId = 'NotesWidget'
    if(!(Json $props).Contains('NotesSettings')) { throw 'Notes settings are not saved with a notes widget' }
    $props.ViewId = 'TextWidget'; if((Json $props).Contains('NotesSettings')) { throw 'Notes settings are saved for other widgets' }
    $props.ViewId = 'NotesWidget'
    $n = $props.NotesSettings; [void]$n.Add('Finish Hollow Knight'); [void]$n.Add('Buy DLC'); $n.Items[0].Done = $true; $n.DoneHandling = 'MoveToBottom'; $n.FontSize = 18
    $t.UsePlaceholders = $true; $t.TextCase = 'Uppercase'; $t.ShadowEnabled = $true; $t.ShadowColor = '#FF112233'; $t.FontFamily = 'Consolas'; $t.Link = 'https://example.org'
    $c.Style = 'AnalogAndDigital'; $c.TimeZoneId = 'Tokyo Standard Time'; $c.ZoneLabel = 'Tokyo'; $c.ShowGreeting = $true; $c.AnalogCustomColors = $true; $c.HandColor = '#FFFF0000'; $c.DatePosition = 'Left'
    $i.Source = 'Folder'; $i.FolderPath = $mediaFolder; $i.CornerRadius = 12; $i.ClickAction = 'NextImage'; $i.ShowCaption = $true; $i.CaptionText = '{file}'
    $props.TextSettings = $t; $props.ClockSettings = $c; $props.ImageSettings = $i
    $props.DividerSettings.MediaPath = $pngA; $props.DividerSettings.LabelText = 'Favorites'; $props.DividerSettings.MediaPlacement = 'Repeat'
    $props.ShortcutSettings.Layout = 'Grid'; $props.ShortcutSettings.HoverEffect = 'Glow'; $entry = [LandingPage.Settings.ShortcutEntry]::new(); $entry.Kind = 'Command'; $entry.Target = 'steam://open/games'; $entry.BackgroundColor = '#80336699'; $props.ShortcutSettings.Items.Add($entry)
    $props.ViewId = 'TextWidget'
    $clone = [LandingPage.Models.DashboardProfiles]::Clone($props)
    if($clone.TextSettings.TextCase -ne 'Uppercase' -or !$clone.TextSettings.UsePlaceholders -or $clone.TextSettings.ShadowColor -ne '#FF112233' -or $clone.TextSettings.Link -ne 'https://example.org') { throw 'Text widget options do not survive a profile copy' }
    if($clone.ClockSettings.Style -ne 'AnalogAndDigital' -or $clone.ClockSettings.TimeZoneId -ne 'Tokyo Standard Time' -or $clone.ClockSettings.HandColor -ne '#FFFF0000' -or $clone.ClockSettings.DatePosition -ne 'Left') { throw 'Clock options do not survive a profile copy' }
    if($clone.ImageSettings.Source -ne 'Folder' -or $clone.ImageSettings.CornerRadius -ne 12 -or $clone.ImageSettings.ClickAction -ne 'NextImage') { throw 'Image options do not survive a profile copy' }
    foreach($id in @('DividerWidget','ShortcutWidget','NotesWidget')) {
        $props.ViewId = $id; $copy = [LandingPage.Models.DashboardProfiles]::Clone($props)
        if($id -eq 'DividerWidget' -and ($copy.DividerSettings.MediaPath -ne $pngA -or $copy.DividerSettings.LabelText -ne 'Favorites' -or $copy.DividerSettings.MediaPlacement -ne 'Repeat')) { throw 'Divider media and label do not survive a profile copy' }
        if($id -eq 'ShortcutWidget' -and ($copy.ShortcutSettings.Layout -ne 'Grid' -or $copy.ShortcutSettings.HoverEffect -ne 'Glow' -or $copy.ShortcutSettings.Items[0].Kind -ne 'Command' -or $copy.ShortcutSettings.Items[0].BackgroundColor -ne '#80336699')) { throw 'Shortcut options do not survive a profile copy' }
        if($id -eq 'NotesWidget' -and ($copy.NotesSettings.Items.Count -ne 2 -or !$copy.NotesSettings.Items[0].Done -or $copy.NotesSettings.DoneHandling -ne 'MoveToBottom' -or $copy.NotesSettings.Items[1].Text -ne 'Buy DLC')) { throw 'Notes do not survive a profile copy' }
    }
    $copy.NotesSettings.Items[0].Text = 'Changed'; if($n.Items[0].Text -ne 'Finish Hollow Knight') { throw 'Profile copy shares note items' }
    try { $entry.BackgroundColor = 'not a color'; throw 'bad' } catch { if($_.Exception.Message -eq 'bad') { throw 'An invalid shortcut color is accepted' } }
    'PASS: old text, clock, image, divider and shortcut settings load with the earlier look; every new option and the notes survive profile copies independently.'

    # Live values.
    [LandingPage.Models.TextPlaceholders]::CountsProvider = [Func[LandingPage.Models.TextPlaceholders+LibraryCounts]]{ $counts = [LandingPage.Models.TextPlaceholders+LibraryCounts]::new(); $counts.Games = 1234; $counts.Installed = 56; $counts.Favorites = 7; $counts.Played = 300; $counts.Hours = 42.4; $counts }
    $morning = [DateTime]::new(2026,12,25,9,5,0)
    if([LandingPage.Models.TextPlaceholders]::Expand('{greeting}',$morning) -ne 'Good morning') { throw 'Morning greeting is wrong' }
    if([LandingPage.Models.TextPlaceholders]::Expand('{greeting}',[DateTime]::new(2026,12,25,20,0,0)) -ne 'Good evening') { throw 'Evening greeting is wrong' }
    if([LandingPage.Models.TextPlaceholders]::Expand('{days-until:2027-01-01} days',$morning) -ne '7 days') { throw 'Days until is wrong' }
    if([LandingPage.Models.TextPlaceholders]::Expand('{days-since:2026-12-20}',$morning) -ne '5') { throw 'Days since is wrong' }
    if([LandingPage.Models.TextPlaceholders]::Expand('{installed} of {games}, {favorites} favorites, {hours} h',$morning) -ne ('56 of '+(1234).ToString('N0')+', 7 favorites, 42 h')) { throw 'Library counts are wrong' }
    if([LandingPage.Models.TextPlaceholders]::Expand('{time:HH:mm} {unknown} {days-until:nope}',$morning) -ne '09:05 {unknown} {days-until:nope}') { throw 'Custom formats or unknown values are not handled' }
    if([LandingPage.Models.TextPlaceholders]::ApplyCase('hello world','TitleCase') -ne 'Hello World' -or [LandingPage.Models.TextPlaceholders]::ApplyCase('Hi','Uppercase') -ne 'HI') { throw 'Letter case is not applied' }
    'PASS: live values (greeting, library counts, days until/since, custom formats) expand and unknown braces stay as typed; letter case applies.'

    # Text widget: placeholders, case, font, shadow, line height and shrink to fit.
    $textView = [LandingPage.Views.TextWidgetView]::new(); $textSettings = [LandingPage.Settings.TextWidgetSettings]::new(); $textView.Settings = $textSettings
    $textHost = Host $textView 220 80
    $textSettings.Text = '{games} games'; Flush-Utility
    if($textView.DisplayText -ne '{games} games') { throw 'Placeholders expand while they are off' }
    $textSettings.UsePlaceholders = $true; $textSettings.TextCase = 'Uppercase'; Flush-Utility
    if($textView.DisplayText -ne ((1234).ToString('N0')+' GAMES')) { throw 'Text widget does not show live values in the chosen case' }
    $block = $textView.FindName('WidgetText')
    $textSettings.FontFamily = 'Consolas'; $textSettings.ShadowEnabled = $true; $textSettings.LineHeight = 40; $textSettings.Underline = $true; Flush-Utility
    if($block.FontFamily.Source -ne 'Consolas' -or !($block.Effect -is [Windows.Media.Effects.DropShadowEffect]) -or $block.LineHeight -ne 40 -or !$block.TextDecorations) { throw 'Font, shadow, line height or underline are not applied' }
    $textSettings.FontFamily = ''; $textSettings.ShadowEnabled = $false; Flush-Utility
    if($block.ReadLocalValue([Windows.Controls.TextBlock]::FontFamilyProperty) -ne [Windows.DependencyProperty]::UnsetValue -or $block.Effect) { throw 'Clearing the font or shadow keeps them' }
    $textSettings.LineHeight = 0; $textSettings.UsePlaceholders = $false; $textSettings.Text = ('A long note that cannot fit this small panel at its size. ' * 6); $textSettings.FontSize = 40; $textSettings.ShrinkToFit = $true; Flush-Utility; Flush-Utility
    if($block.FontSize -ge 40 -or $block.FontSize -lt 8) { throw ('Shrink to fit did not lower the font size: '+$block.FontSize) }
    $textSettings.ShrinkToFit = $false; Flush-Utility
    if($block.FontSize -ne 40) { throw 'Turning shrink to fit off does not restore the font size' }
    Unhost $textHost
    'PASS: text widget applies live values, letter case, font, shadow, line height and underline, and shrinks long text to fit.'

    # Clock: analog face, date-only, positions, zone, designator, leading zero and greeting.
    $clockModel = [LandingPage.Models.Clock]::new($false); $clockOptions = [LandingPage.Settings.ClockSettings]::new(); $clockModel.Settings = $clockOptions
    $update = $clockModel.GetType().GetMethod('UpdateTime',$flags)
    $clockOptions.TimeFormat = 'TwelveHour'; $clockOptions.LeadingZero = $true; $update.Invoke($clockModel,@($morning,$false))
    if($clockModel.TimeString -ne '09:05') { throw ('Leading zero is not applied: '+$clockModel.TimeString) }
    $clockOptions.ShowDesignator = $false; $update.Invoke($clockModel,@($morning,$false))
    if($clockModel.T -ne '') { throw 'AM/PM is shown while hidden' }
    $clockOptions.GreetingText = '{greeting}!'; $update.Invoke($clockModel,@($morning,$false))
    if($clockModel.GreetingString -ne 'Good morning!') { throw 'Clock greeting is wrong' }
    $utc = [DateTime]::SpecifyKind([DateTime]::new(2026,6,1,12,0,0),'Utc'); $clockOptions.TimeZoneId = 'Tokyo Standard Time'
    if($clockOptions.ConvertTime($utc).Hour -ne 21) { throw 'Time zone conversion is wrong' }
    $clockOptions.TimeZoneId = 'No Such Zone'; if($clockOptions.ConvertTime($morning) -ne $morning) { throw 'An unknown time zone does not fall back to local time' }
    $clockOptions.TimeZoneId = ''
    if($clockOptions.NeedsSeconds) { throw 'A digital clock without seconds ticks every second' }
    $clockOptions.Style = 'Analog'; if(!$clockOptions.NeedsSeconds) { throw 'An analog second hand does not tick every second' }
    $clockView = [LandingPage.Views.ClockView]::new(); $clockView.Settings = $clockOptions; $clockHost = Host $clockView 420 360
    $face = $clockView.FindName('AnalogFace'); $digits = $clockView.FindName('ClockTextBlock'); $date = $clockView.FindName('DateStringTextBlock'); $greeting = $clockView.FindName('GreetingTextBlock'); $timePart = $clockView.FindName('TimePart')
    if($face.Visibility -ne 'Visible' -or $digits.Visibility -ne 'Collapsed') { throw 'Analog style does not show only the face' }
    if((Pixels $face) -le 0) { throw 'The analog face draws nothing' }
    # Regression (owner report: applying the test template crashed Playnite): themes can use an animated or bound text brush,
    # which cannot be frozen; the face must still draw with it.
    $animatedText = [Windows.Media.SolidColorBrush]::new([Windows.Media.Colors]::White)
    $animatedText.BeginAnimation([Windows.Media.SolidColorBrush]::ColorProperty,[Windows.Media.Animation.ColorAnimation]::new([Windows.Media.Colors]::White,[Windows.Media.Colors]::LightGray,[Windows.Duration]::new([TimeSpan]::FromSeconds(30))))
    if($animatedText.CanFreeze) { throw 'Test brush should not be freezable' }
    $clockView.Resources['TextBrush'] = $animatedText; $face.InvalidateVisual(); Flush-Utility
    if((Pixels $face) -le 0 -or $face.GetType().GetField('renderFailed',$flags).GetValue($face)) { throw 'The analog face fails with an animated theme text brush' }
    $clockView.Resources.Remove('TextBrush')
    $clockOptions.Style = 'AnalogAndDigital'; Flush-Utility
    if($face.Visibility -ne 'Visible' -or $digits.Visibility -ne 'Visible') { throw 'Analog and digital does not show both' }
    # Step 25.7 (owner request): where the digital time goes next to the analog face.
    if($clockView.ShownDigitalPosition -ne 'Below' -or $clockOptions.DigitalPosition -ne 'Below') { throw 'The digital time must stay below the analog face by default' }
    foreach($place in @('Above','Left','Right','Below')) {
        $clockOptions.DigitalPosition = $place; Flush-Utility
        if($clockView.ShownDigitalPosition -ne $place) { throw "The digital time is not $place of the analog face" }
        $facePoint = $face.TransformToAncestor($clockView).Transform([Windows.Point]::new(0,0)); $digitsPoint = $digits.TransformToAncestor($clockView).Transform([Windows.Point]::new(0,0))
        $ok = switch($place) { 'Above' { $digitsPoint.Y -lt $facePoint.Y } 'Below' { $digitsPoint.Y -gt $facePoint.Y } 'Left' { $digitsPoint.X -lt $facePoint.X } 'Right' { $digitsPoint.X -gt $facePoint.X } }
        if(!$ok) { throw "The digital time is not drawn $place of the analog face" }
    }
    $digitalOnly = [LandingPage.Settings.ClockSettings]::new(); $digitalOnly.DigitalPosition = 'Left'; if($digitalOnly.ShowsBoth) { throw 'The digital position option must only apply to Analog and digital' }
    $legacyClock = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"Style":2}',[LandingPage.Settings.ClockSettings]); if($legacyClock.DigitalPosition -ne 'Below') { throw 'Older clocks must keep the digital time below' }
    $clockOptions.ShowGreeting = $true; $clockOptions.GreetingText = 'Hello'
    foreach($side in @('Left','Right')) {
        $clockOptions.GreetingPosition = $side; Flush-Utility
        $greetingBlock = $clockView.FindName('GreetingTextBlock'); $clockLayout = $clockView.FindName('ClockLayout')
        if($clockLayout.Orientation -ne 'Horizontal' -or ($clockLayout.Children.IndexOf($greetingBlock) -eq 0) -ne ($side -eq 'Left')) { throw "The greeting is not $side of the clock" }
    }
    $clockOptions.GreetingPosition = 'Above'; Flush-Utility
    $clockOptions.ShowGreeting = $true; $clockOptions.GreetingPosition = 'Below'; $clockOptions.DatePosition = 'Left'; $clockOptions.ZoneLabel = 'Home'; Flush-Utility
    $layout = $clockView.FindName('ClockLayout'); $core = $layout.Children[0]
    if($layout.Children[1] -ne $greeting -or $greeting.Visibility -ne 'Visible') { throw 'Greeting is not below the clock' }
    if($core.Orientation -ne 'Horizontal' -or $core.Children[0] -ne $date -or $core.Children[1] -ne $timePart) { throw 'Date is not left of the time' }
    if($clockView.FindName('ZoneTextBlock').Text -ne 'Home') { throw 'Zone label is not shown' }
    $clockOptions.ShowTime = $false; Flush-Utility
    if($timePart.Visibility -ne 'Collapsed' -or $date.Visibility -ne 'Visible') { throw 'Turning the time off does not leave a date-only widget' }
    $clockOptions.ShowTime = $true; $clockOptions.TimeBold = $true; $clockOptions.FontFamily = 'Georgia'; $clockOptions.ShadowEnabled = $true; Flush-Utility
    if($digits.FontWeight -ne [Windows.FontWeights]::Bold -or $digits.FontFamily.Source -ne 'Georgia' -or !$layout.Effect) { throw 'Clock bold, font or shadow are not applied' }
    Unhost $clockHost
    'PASS: clock shows analog, digital or both, date-only, date/greeting/digital time positions, zone label, time zones, AM/PM, leading zero, greeting, font, bold and shadow.'
    # Step 25.7 (owner report: dates in Portuguese on an English system): the language of dates and times can be chosen.
    $dateSettings = $settingsModel.Settings; $fixed = [datetime]'2026-12-07 09:30'
    if((Get-Setting ([Newtonsoft.Json.JsonConvert]::DeserializeObject('{"BlurAmount":1}',[LandingPage.LandingPageSettings])) 'DateLanguage') -ne '') { throw 'Older settings must keep the Windows regional format' }
    Set-Setting $dateSettings 'DateLanguage' 'pt-PT'
    if([LandingPage.Utils.DisplayCulture]::Current.Name -ne 'pt-PT') { throw 'Choosing a language does not change the date culture' }
    $languageClock = [LandingPage.Models.Clock]::new($false); $languageOptions = [LandingPage.Settings.ClockSettings]::new(); $languageClock.Settings = $languageOptions; [void]$languageClock.GetType().GetMethod('UpdateTime',$flags).Invoke($languageClock,@($fixed,$false))
    if($languageClock.DateString -notmatch 'dezembro') { throw "The clock date is not in Portuguese ($($languageClock.DateString))" }
    if([LandingPage.Models.TextPlaceholders]::Expand('{month} {weekday}',$fixed) -ne 'dezembro segunda-feira') { throw "Text widget values are not in Portuguese ($([LandingPage.Models.TextPlaceholders]::Expand('{month} {weekday}',$fixed)))" }
    Set-Setting $dateSettings 'DateLanguage' 'en-GB'; [void]$languageClock.GetType().GetMethod('UpdateTime',$flags).Invoke($languageClock,@($fixed,$false))
    if($languageClock.DateString -notmatch 'December' -or [LandingPage.Models.TextPlaceholders]::Expand('{weekday}',$fixed) -ne 'Monday') { throw "Switching to English does not change the date ($($languageClock.DateString))" }
    Set-Setting $dateSettings 'DateLanguage' 'windows-language'
    if([LandingPage.Utils.DisplayCulture]::Current.TwoLetterISOLanguageName -ne [Globalization.CultureInfo]::CurrentUICulture.TwoLetterISOLanguageName) { throw 'Windows display language is not used' }
    Set-Setting $dateSettings 'DateLanguage' 'xx-NOPE'; if(![object]::ReferenceEquals([LandingPage.Utils.DisplayCulture]::Current,[Globalization.CultureInfo]::CurrentCulture)) { throw 'An unknown language must fall back to the regional format' }
    $choices = [LandingPage.Utils.DisplayCulture]::Options; if($choices.Count -lt 50 -or $choices[0].Code -ne '' -or $choices[1].Code -ne 'windows-language' -or $choices[2].Code -ne 'playnite') { throw 'The date language choices are incomplete' }
    Set-Setting $dateSettings 'DateLanguage' ''
    'PASS: dates and times follow the chosen language (Portuguese, English, Windows display language), unknown ones fall back, and older settings keep the regional format.'

    # Step 25.7 (review): the Divider's media and the Image widget get boomerang / pause while a game runs, like backgrounds.
    $mediaCheck = [LandingPage.Controls.WidgetMediaView]::new(); $mediaCheck.Boomerang = $true; $mediaCheck.PauseDuringGames = $true
    $innerMedia = $mediaCheck.GetType().GetField('media',$flags).GetValue($mediaCheck)
    if(!$innerMedia.Boomerang -or $innerMedia.WhileGameRuns -ne 'Pause') { throw 'Widget media does not take boomerang or pause during games' }
    $mediaCheck.PauseDuringGames = $false; if($innerMedia.WhileGameRuns -ne 'KeepPlaying') { throw 'Widget media keeps pausing during games' }
    $imagePlayback = [LandingPage.Settings.ImageWidgetSettings]::new(); $imagePlayback.PauseDuringGames = $true; $imageMedia = [LandingPage.Settings.BackgroundAppearanceSettings]::new(); $imagePlayback.ApplyTo($imageMedia)
    if($imageMedia.WhileGameRuns -ne 'Pause') { throw 'The Image widget does not pause during games' }
    $oldDivider = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"MediaPath":"x.gif"}',[LandingPage.Settings.DividerWidgetSettings]); $oldImage = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"ImagePath":"x.gif"}',[LandingPage.Settings.ImageWidgetSettings])
    if($oldDivider.MediaBoomerang -or $oldDivider.MediaPauseDuringGames -or $oldImage.PauseDuringGames) { throw 'Older widgets must keep playing as before' }
    'PASS: Divider media and the Image widget offer boomerang and pause while a game runs; older widgets play as before.'
    # Divider / spacer: image on the line with a label, the line gap, behind and repeated media.
    $dividerView = [LandingPage.Views.DividerWidgetView]::new(); $dividerOptions = [LandingPage.Settings.DividerWidgetSettings]::new(); $dividerView.Settings = $dividerOptions
    $dividerOptions.CustomColor = $true; $dividerOptions.Color = '#FF00FF'; $dividerOptions.LineOpacity = 1; $dividerOptions.LineThickness = 4; $dividerOptions.Inset = 0
    $dividerHost = Host $dividerView 400 60
    $drawing = $dividerView.GetType().GetField('drawing',$flags).GetValue($dividerView)
    $fullLine = Pixels $drawing
    $dividerOptions.LabelText = 'Favorites'; $dividerOptions.MediaPath = $pngA; $dividerOptions.MediaSize = 20; Flush-Utility
    $ornament = $dividerView.GetType().GetProperty('Ornament',$flags).GetValue($dividerView); $gap = $drawing.GetType().GetProperty('Gap',$flags).GetValue($drawing)
    $ornamentMedia = $dividerView.GetType().GetProperty('OrnamentMedia',$flags).GetValue($dividerView)
    if($ornament.Visibility -ne 'Visible' -or !$ornamentMedia.HasMedia -or $gap.IsEmpty) { throw 'Image and label are not placed on the line with a gap' }
    $center = $ornament.Margin.Left + $ornament.ActualWidth/2
    if([Math]::Abs($center - 200) -gt 2) { throw ('Image and label are not centered on the line: '+$center) }
    $cut = Pixels $drawing
    if($cut -ge $fullLine) { throw 'The line is not cut around the image and label' }
    $dividerOptions.OrnamentPosition = 'Start'; Flush-Utility
    if($ornament.Margin.Left -gt 1) { throw 'Start position does not move the label to the line start' }
    $dividerOptions.CutLine = $false; Flush-Utility
    if((Pixels $drawing) -ne $fullLine) { throw 'Turning the gap off does not draw the whole line' }
    $dividerOptions.MediaPlacement = 'Behind'; Flush-Utility
    $behind = $dividerView.GetType().GetProperty('BehindMedia',$flags).GetValue($dividerView)
    if($behind.Visibility -ne 'Visible' -or !$behind.HasMedia -or $ornamentMedia.Visibility -ne 'Collapsed') { throw 'Behind placement does not fill the widget' }
    $dividerOptions.Mode = 'Spacer'; Flush-Utility
    if(!$behind.HasMedia -or $behind.Visibility -ne 'Visible') { throw 'A spacer cannot show an image' }
    $dividerOptions.Mode = 'Divider'; $dividerOptions.MediaPlacement = 'Repeat'; $dividerOptions.LabelText = ''; Flush-Utility
    $repeat = $dividerView.GetType().GetProperty('RepeatedMedia',$flags).GetValue($dividerView)
    if($repeat.Visibility -ne 'Visible' -or !($repeat.Fill -is [Windows.Media.DrawingBrush]) -or [Math]::Abs($repeat.ActualWidth - 400) -gt 1) { throw 'Repeated images are not drawn along the line' }
    $dividerOptions.Orientation = 'Vertical'; $dividerHost.Width = 60; $dividerHost.Height = 300; Flush-Utility; Flush-Utility
    if([Math]::Abs($repeat.ActualHeight - 300) -gt 1) { throw 'Repeated images do not follow a vertical divider' }
    $dividerOptions.MediaPath = ''; Flush-Utility
    if($repeat.Visibility -ne 'Collapsed' -or $behind.HasMedia -or $ornament.Visibility -ne 'Collapsed') { throw 'Clearing the media leaves it on the divider' }
    Unhost $dividerHost
    'PASS: divider shows an image/GIF/video and a label on the line (centered or at an end, with or without a gap), behind it or in a spacer, and repeated along horizontal and vertical lines.'

    # Image widget: folder slideshow, caption, corners, flips, blur and click action.
    $imageView = [LandingPage.Views.ImageWidgetView]::new(); $imageOptions = [LandingPage.Settings.ImageWidgetSettings]::new(); $imageView.Settings = $imageOptions
    $imageHost = Host $imageView 200 150
    $imageOptions.FadeSlides = $false; $imageOptions.Source = 'Folder'; $imageOptions.FolderPath = $mediaFolder; Flush-Utility
    if($imageView.Slides.Count -ne 3 -or $imageView.CurrentPath -ne $pngA -or !$imageView.ImageSource) { throw 'Folder slideshow does not start on the first image' }
    $imageOptions.NextImage(); Flush-Utility
    if($imageView.CurrentPath -ne $pngB) { throw 'Next image does not advance the slideshow' }
    $imageOptions.ShowCaption = $true; $imageOptions.CaptionText = '{file} {index}/{count}'; Flush-Utility
    if($imageView.FindName('CaptionText').Text -ne 'beta 2/3' -or $imageView.FindName('CaptionBar').Visibility -ne 'Visible') { throw 'Caption does not show the file name and position' }
    $imageOptions.CornerRadius = 20; $imageOptions.FlipHorizontal = $true; $imageOptions.Blur = 5; $imageOptions.ClickAction = 'NextImage'; Flush-Utility
    $frame = $imageView.FindName('ImageFrame')
    if(!$frame.Clip -or $frame.RenderTransform.ScaleX -ne -1 -or !($frame.Effect -is [Windows.Media.Effects.BlurEffect]) -or !$imageView.IsClickable) { throw 'Corners, flip, blur or click action are not applied' }
    $imageOptions.ClickAction = 'Nothing'; Flush-Utility; if($imageView.IsClickable) { throw 'Nothing as click action still shows a hand cursor' }
    $imageOptions.Source = 'File'; $imageOptions.ImagePath = $pngC; Flush-Utility
    if($imageView.CurrentPath -ne $pngC -or $imageView.Slides.Count -ne 0) { throw 'Switching back to one file keeps the slideshow' }
    $imageOptions.Source = 'Folder'; $imageOptions.FolderPath = (Join-Path $mediaFolder 'missing'); Flush-Utility
    if($imageView.Status -notmatch 'not found') { throw 'A missing slideshow folder shows no message' }
    Unhost $imageHost
    'PASS: image widget plays a folder slideshow with captions, rounded corners, flips, blur and click actions.'

    # Random file from a folder on every load: shared picker, Image widget (one per load), divider and the intro resolver.
    $randomFolder = Join-Path $tempRoot 'random-media'; [void][IO.Directory]::CreateDirectory($randomFolder)
    foreach($name in @('one.png','two.png','three.png')) { Copy-Item $pngA (Join-Path $randomFolder $name) }
    Set-Content (Join-Path $randomFolder 'notes.txt') 'not media'
    $previous = $null
    for($k=0;$k -lt 25;$k++) {
        $pick = [LandingPage.Utils.MediaFolder]::PickRandom($randomFolder,$false,$null)
        if(!$pick -or $pick -like '*.txt' -or $pick -eq $previous) { throw ('The folder picker repeated a file or picked a non-media file: '+$pick) }
        $previous = $pick
    }
    if([LandingPage.Utils.MediaFolder]::PickRandom((Join-Path $randomFolder 'missing'),$false,$null)) { throw 'A missing folder returned a file' }
    $introPicks = @(1..6 | ForEach-Object { [LandingPage.Settings.StartupIntroSettings]::ResolveMedia('RandomFromFolder',$null,$randomFolder,$null) })
    for($k=1;$k -lt $introPicks.Count;$k++) { if($introPicks[$k] -eq $introPicks[$k-1]) { throw 'Intro and transition folders repeat the same file twice in a row' } }
    $loadImage = [LandingPage.Views.ImageWidgetView]::new(); $loadOptions = [LandingPage.Settings.ImageWidgetSettings]::new(); $loadOptions.Source = 'Folder'; $loadOptions.FolderPath = $randomFolder; $loadOptions.OnePerLoad = $true; $loadImage.Settings = $loadOptions
    $loadHost = Host $loadImage 200 120; $firstLoad = $loadImage.CurrentPath
    if(!$firstLoad -or !$loadImage.ImageSource -or $loadImage.GetType().GetField('slideTimer',$flags).GetValue($loadImage).IsEnabled) { throw 'One random file per load does not show a file or still runs the slideshow' }
    Unhost $loadHost; $loadHost = Host $loadImage 200 120
    if($loadImage.CurrentPath -eq $firstLoad) { throw 'The Image widget shows the same file after a reload' }
    Unhost $loadHost
    if([Newtonsoft.Json.JsonConvert]::DeserializeObject('{"MediaPath":"x.png"}',[LandingPage.Settings.DividerWidgetSettings]).MediaSource -ne 'File') { throw 'Old dividers do not keep their single file' }
    $folderDivider = [LandingPage.Views.DividerWidgetView]::new(); $folderOptions = [LandingPage.Settings.DividerWidgetSettings]::new(); $folderOptions.MediaSource = 'RandomFromFolder'; $folderOptions.MediaFolder = $randomFolder; $folderDivider.Settings = $folderOptions
    $folderHost = Host $folderDivider 300 50; $firstDivider = $folderDivider.GetType().GetProperty('CurrentMediaPath',$flags).GetValue($folderDivider)
    if(!$folderOptions.HasMedia -or !$firstDivider -or !$folderDivider.GetType().GetProperty('OrnamentMedia',$flags).GetValue($folderDivider).HasMedia) { throw 'A divider folder does not show a random file' }
    $folderOptions.MediaSize = 30; Flush-Utility
    if($folderDivider.GetType().GetProperty('CurrentMediaPath',$flags).GetValue($folderDivider) -ne $firstDivider) { throw 'Changing a divider option picks a new random file before a reload' }
    Unhost $folderHost; $folderHost = Host $folderDivider 300 50
    if($folderDivider.GetType().GetProperty('CurrentMediaPath',$flags).GetValue($folderDivider) -eq $firstDivider) { throw 'The divider shows the same file after a reload' }
    Unhost $folderHost
    'PASS: folders give a different random image, GIF or video on each load (Image widget, divider, intros and transitions), skip non-media files and keep old single-file settings.'

    # StartPage logo intro: bundled with the extension, playable, and one click sets it up.
    $logoIntro = [LandingPage.Settings.StartupIntroSettings]::BundledLogoIntro
    if(!$logoIntro -or ![IO.File]::Exists($logoIntro)) { throw 'The StartPage logo intro is not bundled' }
    $introPlayer = [LandingPage.Controls.BackgroundMediaArtwork]::new(); $introLook = [LandingPage.Settings.BackgroundAppearanceSettings]::new(); $introLook.PauseMediaWhenInactive = $false; $introPlayer.Appearance = $introLook
    $introHost = Host $introPlayer 320 180; $introPlayer.MediaUri = [Uri]::new($logoIntro)
    $deadline = [DateTime]::Now.AddSeconds(10); while(!$introPlayer.HasVideoPlayer -and !$introPlayer.MediaError -and [DateTime]::Now -lt $deadline) { Flush-Utility; Start-Sleep -Milliseconds 100 }
    if(!$introPlayer.HasVideoPlayer -or [Math]::Abs($introPlayer.VideoDuration.TotalSeconds - 4.2) -gt 0.3) { throw ('The logo intro does not play: '+$introPlayer.MediaError+' '+$introPlayer.VideoDuration) }
    $introPlayer.MediaUri = $null; Unhost $introHost
    $introOptions = [LandingPage.Settings.StartupIntroSettings]::new(); $introOptions.Source = 'RandomFromFolder'
    $introEditor = [LandingPage.Views.Settings.StartupIntroSettingsView]::new(); $introEditor.DataContext = $introOptions; $introEditorHost = Host $introEditor 400
    $introEditor.GetType().GetProperty('Options',$flags) | Out-Null
    $introEditor.FindName('LogoIntroButton').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent)); Flush-Utility
    if(!$introOptions.Enabled -or $introOptions.Source -ne 'File' -or $introOptions.MediaPath -ne $logoIntro -or $introOptions.ResolveMedia($null) -ne $logoIntro) { throw 'Use the StartPage logo intro does not set up the intro' }
    if($introOptions.Length -ne 'UntilDashboardLoaded' -or $introOptions.MinimumMs -ne 4200 -or $introOptions.AfterEnd -ne 'RepeatEnd' -or $introOptions.AfterEndRepeatMs -ne 2000) { throw 'The logo intro does not loop its pulsing end until Playnite has loaded' }
    Unhost $introEditorHost
    'PASS: the StartPage logo intro is bundled, plays (4.2 s video), and one click turns it on, repeating its pulsing last 2 s until Playnite has loaded.'

    # Shortcuts: launcher grid, link/command and file shortcuts, hover effects and per-shortcut colors.
    $command = [LandingPage.Settings.ShortcutEntry]::new(); $command.Kind = 'Command'; $command.Target = 'ms-settings:display'
    $info = $null; $error2 = $null
    if(![LandingPage.Utils.ShortcutLauncher]::TryCreateStartInfo($command,[ref]$info,[ref]$error2)) { throw ('A link shortcut is rejected: '+$error2) }
    $command.Target = 'not a link'; if([LandingPage.Utils.ShortcutLauncher]::TryCreateStartInfo($command,[ref]$info,[ref]$error2)) { throw 'An invalid link shortcut is accepted' }
    $fileEntry = [LandingPage.Settings.ShortcutEntry]::new(); $fileEntry.Kind = 'File'; $fileEntry.Target = $pngA
    if(![LandingPage.Utils.ShortcutLauncher]::TryCreateStartInfo($fileEntry,[ref]$info,[ref]$error2)) { throw 'A file shortcut is rejected' }
    $fileEntry.Target = (Join-Path $mediaFolder 'missing.txt'); if([LandingPage.Utils.ShortcutLauncher]::TryCreateStartInfo($fileEntry,[ref]$info,[ref]$error2)) { throw 'A missing file shortcut is accepted' }
    $shortcutView = [LandingPage.Views.ShortcutWidgetView]::new(); $shortcutOptions = [LandingPage.Settings.ShortcutWidgetSettings]::new(); $shortcutView.Settings = $shortcutOptions
    for($k=0;$k -lt 5;$k++) { $item = [LandingPage.Settings.ShortcutEntry]::new(); $item.Kind = 'Website'; $item.Target = 'https://example.com/'+$k; $item.Label = 'Site '+$k; $shortcutOptions.Items.Add($item) }
    $shortcutOptions.Items[1].BackgroundColor = '#FF123456'; $shortcutOptions.Items[2].Tooltip = 'Custom tip'
    $shortcutOptions.Layout = 'Grid'; $shortcutOptions.Columns = 3; $shortcutOptions.HoverEffect = 'Grow'; $shortcutOptions.SingleLineLabels = $true; $shortcutOptions.ShowIcons = $false
    $shortcutHost = Host $shortcutView 360 300; Flush-Utility; Flush-Utility
    $grid = $shortcutView.Content.Content
    if(!($grid -is [Windows.Controls.Primitives.UniformGrid]) -or $grid.Columns -ne 3 -or $grid.Children.Count -ne 5) { throw 'Launcher grid does not use the chosen columns' }
    $buttons = @($grid.Children)
    if(!($buttons[0].RenderTransform -is [Windows.Media.TransformGroup])) { throw 'Grow hover effect is not prepared' }
    if($buttons[1].Content.Background.Color.ToString() -ne '#FF123456') { throw 'A shortcut''s own color is not used' }
    if($buttons[2].ToolTip -ne 'Custom tip') { throw 'A shortcut''s own tooltip is not used' }
    $shortcutOptions.ShowTooltips = $false; Flush-Utility; Flush-Utility
    if(@($shortcutView.Content.Content.Children)[0].ToolTip) { throw 'Tooltips stay while turned off' }
    Unhost $shortcutHost
    'PASS: shortcuts support a launcher grid, link and file shortcuts, hover effects, own colors and tooltips.'

    # Notes / checklist: counter, done handling, edits on the dashboard save a moment later, editor text form.
    $saveCount = [Collections.ArrayList]::new(); [LandingPage.Views.NotesWidgetView]::SaveOverride = [Action]({ [void]$saveCount.Add(1) }.GetNewClosure())
    $notesView = [LandingPage.Views.NotesWidgetView]::new(); $notes = [LandingPage.Settings.NotesWidgetSettings]::new(); $notesView.Settings = $notes
    [void]$notes.Add('One'); [void]$notes.Add('Two'); [void]$notes.Add('Three')
    $notesHost = Host $notesView 300 260; Flush-Utility
    $list = $notesView.GetType().GetProperty('List',$flags).GetValue($notesView)
    if($list.Children.Count -ne 3 -or !$notesView.GetType().GetProperty('AddBox',$flags).GetValue($notesView)) { throw 'Checklist does not show its items and add box' }
    $check = $list.Children[0].Children[0]; $check.IsChecked = $true; Flush-Utility
    if(!$notes.Items[0].Done) { throw 'Ticking an item on the dashboard does not save it' }
    $counter = $notesView.GetType().GetProperty('Counter',$flags).GetValue($notesView)
    if($counter.Text -ne '1 of 3 done') { throw ('Counter is wrong: '+$counter.Text) }
    $notes.DoneHandling = 'MoveToBottom'; Flush-Utility
    $list = $notesView.GetType().GetProperty('List',$flags).GetValue($notesView)
    if($list.Children[2].Tag -ne $notes.Items[0]) { throw 'Done items are not moved to the bottom' }
    $notes.DoneHandling = 'Hide'; Flush-Utility
    if($notesView.GetType().GetProperty('List',$flags).GetValue($notesView).Children.Count -ne 2) { throw 'Done items are not hidden' }
    $deadline = [DateTime]::Now.AddSeconds(4); while($saveCount.Count -eq 0 -and [DateTime]::Now -lt $deadline) { Flush-Utility; Start-Sleep -Milliseconds 100 }
    if($saveCount.Count -lt 1) { throw 'Dashboard edits are not saved' }
    $notes.AllowEditing = $false; Flush-Utility
    if($notesView.GetType().GetProperty('AddBox',$flags).GetValue($notesView)) { throw 'Read-only notes still show the add box' }
    $notes.Mode = 'Notes'; $notes.NotesText = 'Free text'; Flush-Utility
    $box = $notesView.GetType().GetProperty('NotesBox',$flags).GetValue($notesView)
    if(!$box -or $box.Text -ne 'Free text' -or !$box.IsReadOnly) { throw 'Free notes are not shown read-only' }
    Unhost $notesHost; [LandingPage.Views.NotesWidgetView]::SaveOverride = $null
    $keptId = $notes.Items[1].Id
    if([LandingPage.Views.Settings.NotesWidgetSettingsView]::Format($notes) -ne ("[x] One`r`nTwo`r`nThree")) { throw 'Editor text form is wrong' }
    [LandingPage.Views.Settings.NotesWidgetSettingsView]::Parse($notes,"Two`n[x] Four`n`n[ ] Three")
    if($notes.Items.Count -ne 3 -or $notes.Items[0].Id -ne $keptId -or $notes.Items[1].Text -ne 'Four' -or !$notes.Items[1].Done -or $notes.Items[2].Done) { throw 'Editor text form is not applied or loses item ids' }
    'PASS: notes widget ticks, counts, moves or hides done items, saves dashboard edits, has read-only and free-notes modes, and the editor list form keeps items.'

    # The test dashboard has a shelf widget: give the fixture plugin its shelf registry (Test-DashboardPages sets it later).
    if(!$plugin.GetType().GetField('shelvesViewModels',$flags).GetValue($plugin)) { Set-Field $plugin 'shelvesViewModels' ([Collections.Generic.Dictionary[guid,LandingPage.ViewModels.ShelvesViewModel]]::new()) }
    # Step 25.7: one test dashboard (the current step's) replaces the earlier test starters; its media is bundled with the extension.
    $testTemplate = @([LandingPage.Models.DashboardStarterTemplates]::Create([LandingPage.LandingPageSettings]::new(),[guid]'a6a3dcf6-9bfe-426c-afb0-9f49409ae0c5') | Where-Object Key -eq 'test-step')[0]
    $templateMedia = @($testTemplate.Profile.Snapshot.Pages[0].Background.Appearance.Playlist) + @($testTemplate.Profile.Snapshot.Pages[0].Layout.Enumerate() | Where-Object { $_.ViewProperties -and $_.ViewProperties.ViewId -eq 'ImageWidget' } | ForEach-Object { $_.ViewProperties.ImageSettings.ImagePath })
    if($templateMedia.Count -lt 2 -or @($templateMedia | Where-Object { ![IO.File]::Exists($_) }).Count) { throw ('Test dashboard media is missing: '+($templateMedia -join ';')) }
    'PASS: the test dashboard uses the media bundled with the extension.'

    # Update my pages: refresh pages added earlier from a starter in place (including pages from before the stamp existed).
    $vmTemplate = @($vm.StarterProfiles | Where-Object Key -eq 'test-step')[0]
    if($testTemplate.Profile.Snapshot.Pages.Count -ne 1 -or $vmTemplate.RetiredPages -notcontains 'Step 25.6 trailer') { throw 'The test template still has the trailer page or does not retire it' }
    $vm.AppendProfilePages = $true
    $task = $vm.ApplyDashboardProfileAsync($vm.AddStarterProfile($vmTemplate),$true); Wait-Task $task
    if(!$task.Result) { throw 'Could not add the test starter pages' }
    $widgetsPage = @($vm.Pages | Where-Object Name -eq 'Step 25.7 Material You and toolbar')[0]
    if(!$widgetsPage -or $widgetsPage.StarterKey -ne 'test-step') { throw 'Starter pages are not stamped with their starter' }
    # Make it look like a page added by an older build: no stamp, an older layout, plus the retired trailer page.
    $widgetsPage.StarterKey = $null; $widgetsPage.Icon = 'T'; $widgetsPage.Layout = [LandingPage.Models.DashboardPages]::CreateDefaultLayout()
    $oldTrailer = [LandingPage.Models.DashboardPage]::new(); $oldTrailer.Name = 'Step 25.6 trailer'; $vm.Pages.Add($oldTrailer)
    # A page from an earlier test starter (retired key): removed by Update my pages of the current test dashboard.
    $oldKeyed = [LandingPage.Models.DashboardPage]::new(); $oldKeyed.Name = 'Step 25.5 leftovers'; $oldKeyed.StarterKey = 'test-utility'; $vm.Pages.Add($oldKeyed)
    foreach($fixturePage in $vm.Pages) { if(!($fixturePage.Background.RenderScale -gt 0)) { $fixturePage.Background = [LandingPage.Models.DashboardBackground]::Capture($settingsModel.Settings) } }
    $ownNames = @($vm.Pages | Where-Object { $_.Name -notlike 'Step 25.*' } | ForEach-Object Name) -join ','
    $widgetsIndex = $vm.Pages.IndexOf($widgetsPage); $profilesBefore = $vm.Profiles.Count
    $task = $vm.UpdateStarterPagesAsync($vmTemplate); Wait-Task $task
    if(!$task.Result) { throw ('Update my pages failed: '+$vm.ProfileStatus) }
    $updated = @($vm.Pages | Where-Object Name -eq 'Step 25.7 Material You and toolbar')
    if($updated.Count -ne 1 -or @($vm.Pages | Where-Object Name -eq 'Step 25.6 trailer').Count) { throw 'The starter page was duplicated or the retired page was kept' }
    $updatedDividers = @($updated[0].Layout.Enumerate() | Where-Object { $_.ViewProperties -and $_.ViewProperties.ViewId -eq 'NotesWidget' })
    if($updatedDividers.Count -ne 1 -or $updated[0].Icon -ne 'T' -or $updated[0].StarterKey -ne 'test-step' -or $vm.Pages.IndexOf($updated[0]) -ne $widgetsIndex) { throw 'The page was not refreshed in place with its icon kept' }
    if((@($vm.Pages | Where-Object { $_.Name -notlike 'Step 25.*' } | ForEach-Object Name) -join ',') -ne $ownNames) { throw 'Update my pages changed other pages' }
    if($vm.Profiles.Count -le $profilesBefore -or $vm.ProfileStatus -notmatch '1 page\(s\) refreshed, 0 added, 2 removed' -or @($vm.Pages | Where-Object Name -eq 'Step 25.5 leftovers').Count) { throw ('Update did not back up or report: '+$vm.ProfileStatus) }
    $task = $vm.UpdateStarterPagesAsync($vmTemplate); Wait-Task $task
    if(!$task.Result -or $vm.ProfileStatus -notmatch '1 page\(s\) refreshed, 0 added, 0 removed') { throw 'A second update does not refresh the stamped page' }
    # Toolbar button: updates the starter of the page shown; a page not from a starter has nothing to update.
    if(!([LandingPage.Controls.NativeToolbarCatalog]::Discover($null,$null) | Where-Object Id -eq 'page.starter-update')) { throw 'The toolbar does not offer Update this page from its starter' }
    $starterPage = @($vm.Pages | Where-Object Name -eq 'Step 25.7 Material You and toolbar')[0]
    $task = $vm.SwitchPageAsync($starterPage); Wait-Task $task
    if($vm.StarterForPage($vm.SelectedPage).Key -ne 'test-step') { throw 'The current page does not find its starter' }
    $task = $vm.UpdateCurrentStarterAsync(); Wait-Task $task
    if(!$task.Result -or $vm.ProfileStatus -notmatch '\d page\(s\) refreshed') { throw ('The toolbar update did not refresh the current page: '+$vm.ProfileStatus) }
    $ownPage = @($vm.Pages | Where-Object { $_.Name -notlike 'Step 25.*' })[0]
    $task = $vm.SwitchPageAsync($ownPage); Wait-Task $task
    $pagesBefore = $vm.Pages.Count; $task = $vm.UpdateCurrentStarterAsync(); Wait-Task $task
    if($task.Result -or $vm.Pages.Count -ne $pagesBefore) { throw 'The toolbar update changed a page that was not added from a starter' }
    if(!$vm.UpdateCurrentStarterCommand) { throw 'The toolbar command is missing' }
    # Shared toolbar: kept through Update my pages and full profile applies; Follow the main dashboard's toolbar reconnects it.
    $appSettings = $settingsModel.Settings
    $starterToolbar = @(@($vm.Pages | Where-Object Name -eq 'Step 25.7 Material You and toolbar')[0].Layout.Enumerate() | Where-Object { $_.ViewProperties -and $_.ViewProperties.ViewId -eq 'ToolbarWidget' })[0].ViewProperties
    Set-Setting $appSettings 'SharedToolbarId' $starterToolbar.InstanceId; Set-Setting $appSettings 'UseSharedToolbar' $true
    $task = $vm.UpdateStarterPagesAsync($vmTemplate); Wait-Task $task
    $sharedPage = $null; $sharedSource = [LandingPage.Models.SharedToolbar]::FindSource($appSettings,[ref]$sharedPage)
    if(!$task.Result -or !$sharedSource -or $sharedPage.Name -ne 'Step 25.7 Material You and toolbar') { throw 'Update my pages lost the shared toolbar that was on the refreshed page' }
    $savedShared = $vm.SaveDashboardProfile('Shared toolbar check')
    $task = $vm.ApplyDashboardProfileAsync($savedShared,$false); Wait-Task $task
    if(!$task.Result -or ![LandingPage.Models.SharedToolbar]::FindSource($appSettings,[ref]$sharedPage)) { throw 'Applying a profile lost the shared toolbar' }
    Set-Setting $appSettings 'SharedToolbarId' ([guid]::NewGuid())
    if([LandingPage.Models.SharedToolbar]::FindSource($appSettings,[ref]$sharedPage)) { throw 'The broken link check is wrong' }
    $mainToolbar = [LandingPage.Models.SharedToolbar]::MainToolbar($appSettings,[ref]$sharedPage)
    $follower = [LandingPage.Settings.ToolbarWidgetSettings]::new(); $follower.KeepOwnToolbar = $true
    if($mainToolbar) {
        $reconnectEditor = [LandingPage.Controls.SharedToolbarEditor]::new(); $reconnectEditor.GlobalSettings = $appSettings; $reconnectEditor.OwnSettings = $follower; $reconnectEditor.InstanceId = [guid]::NewGuid()
        $reconnectHost = Host $reconnectEditor 420
        if($reconnectEditor.FollowMainButton.Visibility -ne 'Visible') { throw 'Follow the main dashboard''s toolbar is not offered for a lost toolbar' }
        $reconnectEditor.FollowMainButton.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent)); Flush-Utility
        $source = [LandingPage.Models.SharedToolbar]::FindSource($appSettings,[ref]$sharedPage)
        if(!$source -or $source.InstanceId -ne $mainToolbar.InstanceId -or $follower.KeepOwnToolbar -or $sharedPage.Id -ne $vm.Pages[0].Id) { throw 'Follow the main dashboard''s toolbar does not reconnect to the first page''s toolbar' }
        if(![object]::ReferenceEquals([LandingPage.Models.SharedToolbar]::Effective($appSettings,$follower,$reconnectEditor.InstanceId),$mainToolbar.ToolbarSettings)) { throw 'The reconnected toolbar does not show the main toolbar' }
        if($reconnectEditor.FollowMainButton.Visibility -ne 'Collapsed') { throw 'Follow the main dashboard''s toolbar is still offered after reconnecting' }
        Unhost $reconnectHost
    } elseif([LandingPage.Models.SharedToolbar]::FollowMain($appSettings,$follower)) { throw 'Reconnected although the main dashboard has no toolbar' }
    Set-Setting $appSettings 'UseSharedToolbar' $false
    'PASS: the shared toolbar survives Update my pages and profile applies, and Follow the main dashboard''s toolbar reconnects a lost one.'

    # Random background on every page switch, for pages that share the background.
    $bgFolder = Join-Path $tempRoot 'random-backgrounds'; [void][IO.Directory]::CreateDirectory($bgFolder)
    foreach($name in @('a.png','b.png','c.png')) { Copy-Item $pngA (Join-Path $bgFolder $name) }
    if((Get-Setting $appSettings 'RandomizeBackgroundOnPageSwitch')) { throw 'Randomizing on page switch is on by default' }
    Set-Setting $appSettings 'EnableGlobalBackground' $true
    foreach($fixturePage in $vm.Pages) { $fixturePage.UseGlobalBackground = $true }
    Set-Setting $appSettings 'BackgroundImagePath' $bgFolder; Flush-Utility
    $pageA = $vm.Pages[0]; $pageB = $vm.Pages[1]
    $task = $vm.SwitchPageAsync($pageA); Wait-Task $task; Flush-Utility
    if(!$vm.GetType().GetMethod('HasRandomBackground',$flags).Invoke($vm,$null)) { throw 'A background folder is not seen as random' }
    $before = [string]$vm.BackgroundViewModel.BackgroundImagePath
    $task = $vm.SwitchPageAsync($pageB); Wait-Task $task; Flush-Utility
    if([string]$vm.BackgroundViewModel.BackgroundImagePath -ne $before) { throw 'A shared random background changed on a page switch while the option is off' }
    Set-Setting $appSettings 'RandomizeBackgroundOnPageSwitch' $true
    $task = $vm.SwitchPageAsync($pageA); Wait-Task $task; Flush-Utility
    $after = [string]$vm.BackgroundViewModel.BackgroundImagePath
    if(!$after -or $after -eq $before -or $after -notlike '*random-backgrounds*') { throw ('A shared random background did not change on a page switch: '+$before+' -> '+$after) }
    Set-Setting $appSettings 'BackgroundImagePath' $pngA; Flush-Utility
    if($vm.GetType().GetMethod('HasRandomBackground',$flags).Invoke($vm,$null)) { throw 'A single background file is seen as random' }
    Set-Setting $appSettings 'RandomizeBackgroundOnPageSwitch' $false; Set-Setting $appSettings 'BackgroundImagePath' $null; Set-Setting $appSettings 'EnableGlobalBackground' $false
    'PASS: New random background on every page switch picks another file for pages sharing a random background (off by default).'

    # Sidebar and top bar: background options, intros and transition media over the whole Playnite window.
    $legacyBg = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"ExcludeSidebar":true}',[LandingPage.Settings.BackgroundAppearanceSettings])
    $legacyCopy = $legacyBg.Copy(); $legacyCopy.ExcludeSidebar = $false
    if(!$legacyBg.ExcludeTopBar -or $legacyCopy.ExcludeTopBar) { throw 'Old "keep out of the sidebar" settings no longer keep the background out of the top bar' }
    $splitBg = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"ExcludeSidebar":true,"ExcludeTopBar":false}',[LandingPage.Settings.BackgroundAppearanceSettings])
    if($splitBg.ExcludeTopBar -or !$splitBg.ExcludeSidebar -or [Newtonsoft.Json.JsonConvert]::DeserializeObject('{}',[LandingPage.Settings.BackgroundAppearanceSettings]).ExcludeTopBar) { throw 'The top bar option is not separate' }
    $intro0 = [LandingPage.Settings.StartupIntroSettings]::new(); $trans0 = [LandingPage.Settings.TransitionMediaSettings]::new()
    if(!$intro0.CoverSidebar -or !$intro0.CoverTopBar -or $trans0.CoverWindow -or !$trans0.CoverSidebar -or !$trans0.CoverTopBar) { throw 'Coverage defaults are wrong' }
    # A window shaped like Playnite: root grid > dock panel with a 60 px sidebar, a 40 px top bar and the content view.
    $fake = [Windows.Window]::new(); $fake.Width = 800; $fake.Height = 500; $fake.ShowInTaskbar = $false; $fake.WindowStyle = 'None'; $fake.Left = -3000; $fake.ShowActivated = $false
    $root = [Windows.Controls.Grid]::new(); $dock = [Windows.Controls.DockPanel]::new(); $dock.LastChildFill = $true
    $side = [Windows.Controls.Border]::new(); $side.Width = 60; [Windows.Controls.DockPanel]::SetDock($side,'Left'); [void]$dock.Children.Add($side)
    $top = [Windows.Controls.Border]::new(); $top.Height = 40; [Windows.Controls.DockPanel]::SetDock($top,'Top'); [void]$dock.Children.Add($top)
    $content = [Windows.Controls.Grid]::new(); $content.Name = 'PART_ContentView'; [void]$dock.Children.Add($content)
    $startArea = [Windows.Controls.Grid]::new(); [void]$content.Children.Add($startArea)
    [void]$root.Children.Add($dock); $fake.Content = $root
    try {
        $fake.Show(); $fake.UpdateLayout(); Flush-Utility
        $area = [LandingPage.Utils.PlayniteWindowArea]
        $all = $area::Exclusions($root,$true,$true); $sideOnly = $area::Exclusions($root,$true,$false); $topOnly = $area::Exclusions($root,$false,$true); $none = $area::Exclusions($root,$false,$false)
        if($all.Left -ne 60 -or $all.Top -ne 40 -or $sideOnly.Left -ne 60 -or $sideOnly.Top -ne 0 -or $topOnly.Left -ne 0 -or $topOnly.Top -ne 40 -or $none.Left -ne 0 -or $none.Top -ne 0) { throw ('Sidebar / top bar exclusions are wrong: '+$all+' | '+$sideOnly+' | '+$topOnly) }
        # Intro over the whole window (root grid), with and without the top bar.
        $introOpts = [LandingPage.Settings.StartupIntroSettings]::new(); $introOpts.Enabled = $true; $introOpts.Source = 'File'; $introOpts.MediaPath = $pngA; $introOpts.Length = 'FixedTime'; $introOpts.FixedMs = 500; $introOpts.FadeInMs = 0; $introOpts.ExitMs = 0
        $introOpts.CoverTopBar = $false
        $introTask = [LandingPage.Utils.IntroHost]::PlayAsync([LandingPage.Utils.IntroHost]::Target('PlayniteWindow',$startArea),$introOpts,[Func[bool]]{ $true },$null)
        Flush-Utility; $introHostEl = [LandingPage.Utils.IntroHost]::LastHost
        if(![object]::ReferenceEquals($introHostEl.Parent,$root) -or $introHostEl.Margin.Top -ne 40 -or $introHostEl.Margin.Left -ne 0 -or [Math]::Abs($introHostEl.ActualWidth - $root.ActualWidth) -gt 1) { throw ('The intro does not cover the window as chosen: parent '+$introHostEl.Parent+', margin '+$introHostEl.Margin) }
        Wait-Task $introTask; Flush-Utility
        if($root.Children.Contains($introHostEl)) { throw 'The intro host stays in the window after the intro' }
        $introOpts.Coverage = 'StartPageArea'
        $introTask = [LandingPage.Utils.IntroHost]::PlayAsync($startArea,$introOpts,[Func[bool]]{ $true },$null); Flush-Utility
        if(![object]::ReferenceEquals([LandingPage.Utils.IntroHost]::LastHost,$startArea)) { throw 'StartPage area intros left the StartPage area' }
        Wait-Task $introTask
        # Transition media: moved over the window for Instead/Over, back into StartPage afterwards; Revealed stays.
        $layer = [LandingPage.Controls.TransitionMediaLayer]::new(); [Windows.Controls.Panel]::SetZIndex($layer,899); [void]$startArea.Children.Add($layer); Flush-Utility
        $transOpts = [LandingPage.Settings.TransitionMediaSettings]::new(); $transOpts.CoverWindow = $true; $transOpts.CoverSidebar = $false; $transOpts.Placement = 'Instead'
        if(!$layer.Prepare($transOpts,$pngA,$true)) { throw 'Transition media did not prepare' }
        Flush-Utility
        if(![object]::ReferenceEquals($layer.Parent,$root) -or $layer.Margin.Left -ne 60 -or $layer.Margin.Top -ne 0 -or !$layer.IsOverWindow) { throw ('Transition media is not over the window as chosen: '+$layer.Parent+' '+$layer.Margin) }
        $layer.Clear(); Flush-Utility
        if(![object]::ReferenceEquals($layer.Parent,$startArea) -or [Windows.Controls.Panel]::GetZIndex($layer) -ne 899 -or $layer.Margin.Left -ne 0) { throw 'Transition media did not return to the StartPage area' }
        $transOpts.CoverWindow = $false; $transOpts.Placement = 'RevealedByEffect'; [void]$layer.Prepare($transOpts,$pngA,$true)
        if(![object]::ReferenceEquals($layer.Parent,$startArea)) { throw 'Media without Show it over the whole Playnite window left the StartPage area' }
        $layer.Clear()
        # Revealed by the effect over the whole window (owner report: with an effect the media left the sidebar and top bar
        # visible): a wipe brings the media in over the whole window, it plays, then the wipe uncovers the new page.
        $outgoingPage = [Windows.Controls.Border]::new(); $outgoingPage.Background = [Windows.Media.Brushes]::Red; [void]$startArea.Children.Add($outgoingPage)
        $incomingPage = [Windows.Controls.Border]::new(); $incomingPage.Background = [Windows.Media.Brushes]::Green; [void]$startArea.Children.Insert(0,$incomingPage); Flush-Utility
        $player = [LandingPage.Controls.TransitionPlayer]::new($outgoingPage,$incomingPage,$layer)
        $pageTransition = [LandingPage.Settings.PageTransitionSettings]::new(); $pageTransition.Transition = 'Wipe'; $pageTransition.DurationMs = 200; $pageTransition.Direction = 'Left'
        $pageTransition.Media.Enabled = $true; $pageTransition.Media.Placement = 'RevealedByEffect'; $pageTransition.Media.CoverWindow = $true; $pageTransition.Media.Length = 'FixedTime'; $pageTransition.Media.FixedMs = 400
        $player.Configure($pageTransition,$true,$pngA); Flush-Utility
        if(![object]::ReferenceEquals($layer.Parent,$root) -or $layer.Margin.Left -ne 0 -or $layer.Margin.Top -ne 0 -or $layer.Opacity -ne 0) { throw 'Revealed by the effect over the window does not start hidden over the whole window' }
        $neverAbort = [Threading.Tasks.TaskCompletionSource[bool]]::new().Task
        $play = $player.PlayAsync($neverAbort,$null)
        # Wait for the media to be fully in (animations can lag under load), before the hold ends.
        $deadline = [DateTime]::Now.AddMilliseconds(1500)
        while([DateTime]::Now -lt $deadline -and !($layer.Clip -and [Math]::Abs($layer.Clip.Rect.Width - $root.ActualWidth) -le 1)) { Flush-Utility; Start-Sleep -Milliseconds 10 }
        $clipRect = $layer.Clip.Rect
        if($layer.Opacity -ne 1 -or [Math]::Abs($clipRect.Width - $root.ActualWidth) -gt 1 -or [Math]::Abs($clipRect.Height - $root.ActualHeight) -gt 1) { throw ('The wipe did not bring the media in over the whole window: '+$clipRect) }
        Wait-Task $play; Flush-Utility
        if([Math]::Abs($layer.Clip.Rect.Width) -gt 1) { throw 'The wipe did not uncover the new page from the whole-window media' }
        $player.Reset(); Flush-Utility
        if(![object]::ReferenceEquals($layer.Parent,$startArea)) { throw 'The media did not return to StartPage after the transition' }
    } finally { $fake.Close() }
    'PASS: the background keeps the sidebar and top bar options apart (old settings unchanged); intros and transition media cover the whole Playnite window, with or without the sidebar and top bar, and return afterwards.'
    'PASS: Update my pages refreshes starter pages in place (also unstamped older ones), keeps their icon and position, removes the retired trailer page, leaves other pages alone and saves a backup.'

    # Running along the line: the image moves across (or back and forth, turning around), hops, and stops when turned off.
    $runView = [LandingPage.Views.DividerWidgetView]::new(); $runOptions = [LandingPage.Settings.DividerWidgetSettings]::new(); $runView.Settings = $runOptions
    $runOptions.Inset = 0; $runOptions.MediaPath = $pngA; $runOptions.MediaSize = 20; $runOptions.LabelText = 'Label'
    $runHost = Host $runView 400 60
    $runner = $runView.GetType().GetProperty('Runner',$flags).GetValue($runView); $move = $runView.GetType().GetProperty('RunnerMove',$flags).GetValue($runView); $flip = $runView.GetType().GetProperty('RunnerFlip',$flags).GetValue($runView)
    if($runner.Visibility -ne 'Collapsed') { throw 'A still divider image runs' }
    $runOptions.MediaMotion = 'BackAndForth'; $runOptions.MediaRunSeconds = 1; $runOptions.MediaHopHeight = 10; Flush-Utility
    $ornamentMedia2 = $runView.GetType().GetProperty('OrnamentMedia',$flags).GetValue($runView); $label2 = $runView.GetType().GetProperty('Label',$flags).GetValue($runView)
    if($runner.Visibility -ne 'Visible' -or !$runner.HasMedia -or $ornamentMedia2.Visibility -ne 'Collapsed' -or $label2.Visibility -ne 'Visible') { throw 'The running image does not replace the still one (with the label kept)' }
    if(!$move.HasAnimatedProperties -or !$flip.HasAnimatedProperties) { throw 'Back and forth does not move and turn the image' }
    $xs = @(); $ys = @(); $scales = @()
    $deadline = [DateTime]::Now.AddSeconds(2.2); while([DateTime]::Now -lt $deadline) { Flush-Utility; $xs += $move.X; $ys += $move.Y; $scales += $flip.ScaleX; Start-Sleep -Milliseconds 40 }
    $minX = ($xs | Measure-Object -Minimum).Minimum; $maxX = ($xs | Measure-Object -Maximum).Maximum
    if($maxX - $minX -lt 200 -or $maxX -gt 380.5 -or $minX -lt -0.5) { throw ('The image does not run along the whole line: '+$minX+'..'+$maxX) }
    if(@($scales | Where-Object { $_ -lt 0 }).Count -eq 0 -or @($scales | Where-Object { $_ -gt 0 }).Count -eq 0) { throw 'The image does not turn around' }
    if(($ys | Measure-Object -Minimum).Minimum -gt -3) { throw 'The image does not hop' }
    $runOptions.MediaMotion = 'RunAcross'; $runOptions.MediaFacesLeft = $true; Flush-Utility
    if($flip.HasAnimatedProperties -or $flip.ScaleX -ne -1) { throw 'Run across does not face the image the way it runs' }
    $runOptions.MediaMotionFollowsWindows = $true; $animationsHook = [LandingPage.Views.DividerWidgetView].GetField('SystemAnimationsEnabled',[Reflection.BindingFlags]'Static,NonPublic')
    $savedHook = $animationsHook.GetValue($null); $animationsHook.SetValue($null,[Func[bool]]{ $false }); $runOptions.MediaRunSeconds = 2; Flush-Utility
    if($move.HasAnimatedProperties) { throw 'Movement runs although it should follow Windows animations being off' }
    $animationsHook.SetValue($null,$savedHook); $runOptions.MediaMotionFollowsWindows = $false; Flush-Utility
    if(!$move.HasAnimatedProperties) { throw 'Movement does not run while Windows animations are off by default' }
    $runOptions.MediaMotion = 'Still'; Flush-Utility
    if($move.HasAnimatedProperties -or $runner.Visibility -ne 'Collapsed' -or $ornamentMedia2.Visibility -ne 'Visible') { throw 'Turning movement off does not stop it' }
    $runOptions.MediaMotion = 'RunAcross'; Flush-Utility; Unhost $runHost
    if($move.HasAnimatedProperties) { throw 'A removed divider keeps animating' }
    'PASS: the divider image runs across or back and forth along the line, turns around, hops, faces the right way and stops when off or removed.'

    # Trailer video controls: off for old settings, appear on demand, control a real video and hide again.
    $trailerDefaults = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"TrailerMuted":true}',[LandingPage.Settings.FeaturedGameSettings])
    if($trailerDefaults.TrailerShowControls -or !$trailerDefaults.TrailerControlsVolume -or $trailerDefaults.TrailerControlsHideSeconds -ne 2.5 -or $trailerDefaults.TrailerControlsAtTop) { throw 'Trailer controls defaults are wrong for old settings' }
    $trailerDefaults.TrailerControlsHideSeconds = 99; if($trailerDefaults.TrailerControlsHideSeconds -ne 15) { throw 'Hide delay is not limited' }
    $ffmpeg = Get-Command ffmpeg -ErrorAction SilentlyContinue
    if(!$ffmpeg) { 'SKIP: ffmpeg not found; trailer controls playback not checked.' } else {
        $video = Join-Path $mediaFolder 'trailer.mp4'; & $ffmpeg.Source -hide_banner -loglevel error -f lavfi -i 'testsrc2=size=160x90:rate=10' -t 6 -pix_fmt yuv420p -y $video
        $player = [LandingPage.Controls.BackgroundMediaArtwork]::new(); $look = [LandingPage.Settings.BackgroundAppearanceSettings]::new(); $look.PlayMedia = $true; $look.LoopMedia = $true; $look.VideoMuted = $true; $look.PauseMediaWhenInactive = $false; $player.Appearance = $look
        $stage = [Windows.Controls.Grid]::new(); $stage.Background = [Windows.Media.Brushes]::Transparent; [void]$stage.Children.Add($player)
        $controls = [LandingPage.Controls.VideoControls]::new(); [void]$stage.Children.Add($controls); $controls.Attach($stage,$player); $controls.HideSeconds = 0.5
        $videoHost = Host $stage 320 180; $player.MediaUri = [Uri]::new($video)
        $deadline = [DateTime]::Now.AddSeconds(10); while(!$player.HasVideoPlayer -and [DateTime]::Now -lt $deadline) { Flush-Utility; Start-Sleep -Milliseconds 100 }
        if(!$player.HasVideoPlayer) { throw 'Test video did not open' }
        $controls.IsActive = $false; $controls.Show(); if($controls.IsShown) { throw 'Inactive controls (Edit Mode) appear' }
        $controls.IsActive = $true; $controls.Show(); Flush-Utility
        if(!$controls.IsShown -or $controls.Visibility -ne 'Visible' -or !$controls.IsHitTestVisible) { throw 'Controls do not appear on demand' }
        $controls.TogglePlay(); Flush-Utility
        if(!$player.IsUserPaused -or $player.IsVideoPlaying) { throw 'Pause does not pause the video' }
        $controls.TogglePlay(); Flush-Utility
        if($player.IsUserPaused -or !$player.IsVideoPlaying) { throw 'Play does not resume the video' }
        $player.SeekVideo([TimeSpan]::FromSeconds(3)); Flush-Utility
        if([Math]::Abs($player.VideoPosition.TotalSeconds - 3) -gt 0.6) { throw ('Seeking does not move the video: '+$player.VideoPosition) }
        [void]$controls.GetType().GetMethod('Refresh',$flags).Invoke($controls,$null)
        if($controls.GetType().GetProperty('TimeText',$flags).GetValue($controls).Text -notmatch '^0:0[2-4] / 0:06$') { throw ('Time text is wrong: '+$controls.GetType().GetProperty('TimeText',$flags).GetValue($controls).Text) }
        $player.SetUserVolume(0.3); if($player.EffectiveMuted -or [Math]::Abs($player.EffectiveVolume - 0.3) -gt 0.001) { throw 'Volume does not unmute and set the volume' }
        $player.SetUserMuted($true); if(!$player.EffectiveMuted) { throw 'Mute does not mute' }
        $deadline = [DateTime]::Now.AddSeconds(4); while($controls.IsShown -and [DateTime]::Now -lt $deadline) { Flush-Utility; Start-Sleep -Milliseconds 100 }
        if($controls.IsShown) { throw 'Controls do not hide after the delay' }
        $player.MediaUri = [Uri]::new($video + '?again'); $player.MediaUri = [Uri]::new($video)
        if($player.IsUserPaused -or $player.EffectiveMuted -ne $look.VideoMuted -or $player.EffectiveVolume -ne $look.VideoVolume) { throw 'Control choices are not reset for a new video' }
        $player.MediaUri = $null; Unhost $videoHost
        'PASS: trailer video controls are off for old settings, stay hidden while inactive, appear on demand, play/pause, seek, show the time, mute, set the volume, hide after the delay and reset for a new video.'
    }

    # Random game picker (new widget): filters, picks without repeating recent ones, rolls in the view, empty message.
    if(@($plugin.GetAvailableStartPageViews().Views | Where-Object { $_.ViewId -eq 'RandomGame' -and $_.AllowMultipleInstances }).Count -ne 1 -or !($plugin.GetStartPageView('RandomGame',[guid]::NewGuid()) -is [LandingPage.Views.RandomGameView])) { throw 'The Random game picker is not registered' }
    function New-Game($name,$installed,$hours,$favorite,$hidden) { $g = [Playnite.SDK.Models.Game]::new($name); $g.IsInstalled = $installed; $g.Playtime = [uint64]($hours * 3600); $g.Favorite = $favorite; $g.Hidden = $hidden; $g }
    $games = @((New-Game 'Alpha' $true 0 $false $false),(New-Game 'Bravo' $true 12 $true $false),(New-Game 'Charlie' $false 0 $true $false),(New-Game 'Delta' $true 0.5 $false $false),(New-Game 'Echo' $true 3 $false $true))
    $picker = [LandingPage.Settings.RandomGameSettings]::new()
    $names = { param($s) (@($s.Candidates([Playnite.SDK.Models.Game[]]$games) | ForEach-Object Name) -join ',') }
    if((& $names $picker) -ne 'Alpha,Bravo,Charlie,Delta') { throw 'Hidden games are offered by default' }
    $picker.InstalledOnly = $true; if((& $names $picker) -ne 'Alpha,Bravo,Delta') { throw 'Installed only is wrong' }
    $picker.InstalledOnly = $false; $picker.NeverPlayedOnly = $true; if((& $names $picker) -ne 'Alpha,Charlie') { throw 'Never played only is wrong' }
    $picker.NeverPlayedOnly = $false; $picker.FavoritesOnly = $true; if((& $names $picker) -ne 'Bravo,Charlie') { throw 'Favorites only is wrong' }
    $picker.FavoritesOnly = $false; $picker.MaxPlaytimeHours = 1; $picker.IncludeHidden = $true; if((& $names $picker) -ne 'Alpha,Charlie,Delta') { throw 'Played at most / include hidden is wrong' }
    $picker.MaxPlaytimeHours = 0; $picker.IncludeHidden = $false
    $rng = [Random]::new(5); $seen = @()
    for($k=0;$k -lt 4;$k++) { $seen += $picker.Pick([Playnite.SDK.Models.Game[]]$games,$rng).Name }
    if(@($seen | Select-Object -Unique).Count -ne 4) { throw ('Avoid recent repeats a pick: '+($seen -join ',')) }
    $fifth = $picker.Pick([Playnite.SDK.Models.Game[]]$games,$rng).Name
    if($fifth -eq $seen[3] -or $picker.Recent.Count -ne 4 -or $picker.LastGameId -eq [guid]::Empty) { throw 'Picking after every game was shown repeats the current one or forgets history' }
    $pickerJson = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{}',[LandingPage.Settings.RandomGameSettings])
    if(!$pickerJson.RollOnLoad -or !$pickerJson.AvoidRecent -or $pickerJson.InstalledOnly -or $pickerJson.RollSeconds -ne 1.2 -or $pickerJson.ArtworkClick -ne 'OpenInLibrary') { throw 'Random game picker defaults are wrong' }
    $pickerView = [LandingPage.Views.RandomGameView]::new(); $viewOptions = [LandingPage.Settings.RandomGameSettings]::new(); $viewOptions.RollSeconds = 0; $viewOptions.InstalledOnly = $true
    $pickerView.GamesSource = [Func[Collections.Generic.IEnumerable[Playnite.SDK.Models.Game]]]{ ,[Playnite.SDK.Models.Game[]]$games }.GetNewClosure(); $pickerView.Settings = $viewOptions
    $pickerHost = Host $pickerView 300 360
    $nameBlock = $pickerView.GetType().GetProperty('NameText',$flags).GetValue($pickerView)
    if(!$pickerView.Current -or $pickerView.Current.Name -notin @('Alpha','Bravo','Delta') -or $nameBlock.Text -ne $pickerView.Current.Name) { throw 'The picker does not show a matching game' }
    $before = $pickerView.Current.Name; $pickerView.Roll($false); Flush-Utility
    if($pickerView.Current.Name -eq $before) { throw 'Roll again shows the same game' }
    $viewOptions.RollSeconds = 0.6; $pickerView.Roll($true); Flush-Utility
    if(!$pickerView.IsRolling) { throw 'The roll animation does not run' }
    $deadline = [DateTime]::Now.AddSeconds(4); while($pickerView.IsRolling -and [DateTime]::Now -lt $deadline) { Flush-Utility; Start-Sleep -Milliseconds 30 }
    if($pickerView.IsRolling -or $nameBlock.Text -ne $pickerView.Current.Name -or !$pickerView.GetType().GetProperty('RollButton',$flags).GetValue($pickerView).IsEnabled) { throw 'The roll does not land on the pick' }
    $viewOptions.FavoritesOnly = $true; $viewOptions.NeverPlayedOnly = $true; Flush-Utility  # Charlie is not installed: nothing matches
    $empty = $pickerView.GetType().GetProperty('EmptyText',$flags).GetValue($pickerView)
    if($pickerView.Current -or $empty.Visibility -ne 'Visible') { throw 'No matching game shows no message' }
    Unhost $pickerHost
    if([LandingPage.Views.RandomGameView].GetMethod('Details',[Reflection.BindingFlags]'Static,NonPublic').Invoke($null,@((New-Game 'X' $false 0 $false $false))) -notmatch 'Never played.*not installed') { throw 'Details line is wrong' }
    'PASS: Random game picker filters (installed, never played, favorites, hours, hidden), avoids recent picks, rolls and lands in the view, and explains when nothing matches.'

    # Tabbed editors: expected tabs, reopening on the last page, nothing changes when opened.
    [LandingPage.Controls.SettingsTabs].GetMethod('ForgetLastPages',[Reflection.BindingFlags]'Static,NonPublic').Invoke($null,$null)
    $editors = @(
        @([LandingPage.Views.Settings.TextWidgetSettingsView],[LandingPage.Settings.TextWidgetSettings],'Text,Look,Effects'),
        @([LandingPage.Views.Settings.ClockSettingsView],[LandingPage.Settings.ClockSettings],'Clock,Text,Layout,Effects'),
        @([LandingPage.Views.Settings.ImageWidgetSettingsView],[LandingPage.Settings.ImageWidgetSettings],'Image,Look,Playback,Caption,Click'),
        @([LandingPage.Views.Settings.DividerWidgetSettingsView],[LandingPage.Settings.DividerWidgetSettings],'Divider,Placement,Image,Label,Connections'),
        @([LandingPage.Views.Settings.ShortcutWidgetSettingsView],[LandingPage.Settings.ShortcutWidgetSettings],'Shortcuts,Layout,Look'),
        @([LandingPage.Views.Settings.NotesWidgetSettingsView],[LandingPage.Settings.NotesWidgetSettings],'Items,Behaviour,Look'),
        @([LandingPage.Views.Settings.RandomGameSettingsView],[LandingPage.Settings.RandomGameSettings],'Games,Look,Buttons'))
    foreach($pair in $editors) {
        $settings = $pair[1]::new(); $before = Json $settings
        $editor = $pair[0]::new(); $editor.DataContext = $settings; $border = Host $editor 300
        $tabs = $editor.FindName('Tabs'); $headers = @($tabs.Pages | ForEach-Object { $_.Header }) -join ','
        if($headers -ne $pair[2]) { throw ($pair[0].Name+' tabs are '+$headers) }
        $last = $tabs.Pages[$tabs.Pages.Count-1].Header
        foreach($page in $tabs.Pages) {
            $tabs.ShowPage($page.Header); Flush-Utility
            if($page.Visibility -ne 'Visible' -or @($tabs.Pages | Where-Object { $_.Visibility -eq 'Visible' }).Count -ne 1) { throw ($pair[0].Name+' does not show one page at a time') }
            foreach($element in @(Get-Descendants $page | Where-Object { $_ -is [Windows.FrameworkElement] -and $_.IsVisible -and $_.ActualWidth -gt 0 })) {
                $bounds = $element.TransformToAncestor($border).TransformBounds([Windows.Rect]::new(0,0,$element.ActualWidth,$element.ActualHeight))
                if($bounds.Right -gt $border.ActualWidth + 1) { throw ($pair[0].Name+' page '+$page.Header+' overflows 300 px: '+$element.GetType().Name) }
            }
        }
        Unhost $border
        $again = $pair[0]::new(); $again.DataContext = $settings; $border = Host $again 300
        if($again.FindName('Tabs').CurrentPage -ne $last) { throw ($pair[0].Name+' does not reopen on the last page') }
        Unhost $border
        if((Json $settings) -ne $before) { throw ('Opening '+$pair[0].Name+' changed its settings') }
    }
    'PASS: the seven utility editors have their tabs, show one page at a time, fit 300 px, reopen on the last page and change nothing when opened.'
    [LandingPage.Models.TextPlaceholders]::CountsProvider = $null
'@
Invoke-Expression ($prefix + "`n" + $body + "`n" + $cleanup)
