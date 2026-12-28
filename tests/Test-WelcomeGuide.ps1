# Run -STA. Step 25.16 welcome guide: it opens only for new installations (or after a reset), its questions generate
# dashboards, a layout replaces the dashboard or adds pages, and Reset puts every setting back with copies of the old ones.
# Reuses the in-memory fixture of Test-DashboardPages. -Shots <folder> saves a picture of every step.
param([string]$Shots)
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$fixture = Get-Content (Join-Path $PSScriptRoot 'Test-DashboardPages.ps1') -Raw
$marker = '    $window.Show()'
$prefix = $fixture.Substring(0,$fixture.IndexOf($marker)+$marker.Length)
$guideTestRoot = Split-Path $PSScriptRoot -Parent
$prefix = $prefix.Replace('$root = Split-Path $PSScriptRoot -Parent','$root = $guideTestRoot')
$cleanup = $fixture.Substring($fixture.LastIndexOf('} finally {'))
$body = @'
    foreach($type in @([Windows.Controls.TextBox],[Windows.Controls.Expander],[Windows.Controls.CheckBox],[Windows.Controls.ComboBox],[Windows.Controls.Button],[Windows.Controls.ListBox],[Windows.Controls.ListBoxItem])) {
        if(!$app.Resources.Contains($type)) { $app.Resources.Add($type,[Windows.Style]::new($type)) }
    }
    if($Shots) {
        # Readable colors for the pictures only.
        $app.Resources['TextBrush'] = [Windows.Media.Brushes]::White; $app.Resources['GlyphBrush'] = [Windows.Media.Brushes]::DeepSkyBlue
        $app.Resources['PopupBackgroundBrush'] = [Windows.Media.SolidColorBrush]::new([Windows.Media.Color]::FromRgb(28,32,40))
        $window.Width = 1280; $window.Height = 860
    }
    function Pump-For($milliseconds) { $until = [datetime]::UtcNow.AddMilliseconds($milliseconds); do { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::Background); Start-Sleep -Milliseconds 10 } while([datetime]::UtcNow -lt $until); $window.UpdateLayout() }
    function Wait-Until([scriptblock]$condition,$what) { $until = [datetime]::UtcNow.AddSeconds(12); while(!(& $condition)) { if([datetime]::UtcNow -gt $until) { throw "Timed out: $what" }; Pump-For 40 } }
    function Invoke-Member($target,$name,$arguments) { ,$target.GetType().GetMethod($name,$flags).Invoke($target,[object[]]$arguments) }
    # The guide's own members are internal.
    function Test-GuideOpen { $view.GetType().GetProperty('IsWelcomeGuideOpen',$flags).GetValue($view) }
    function Get-Guide { $guideView.DataContext }
    function Step-To($name) { $left = 12; while("$($guide.Step)" -ne $name -and $left--) { $guide.Next() }; if("$($guide.Step)" -ne $name) { throw "The guide did not get to $name" } }
    function Save-Shot($name) {
        if(!$Shots) { return }
        Pump-For 150
        $target = $view.Content; $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new([int]$target.ActualWidth,[int]$target.ActualHeight,96,96,[Windows.Media.PixelFormats]::Pbgra32); $bitmap.Render($target)
        $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new(); $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap)); $stream = [IO.File]::Create((Join-Path $Shots "$name.png")); $encoder.Save($stream); $stream.Dispose()
    }
    $exampleFolder = Join-Path ([IO.Path]::GetTempPath()) ('sp-guide-examples-' + [guid]::NewGuid()); $exampleType = [LandingPage.Settings.ExampleMedia]
    $exampleType.GetProperty('FolderOverride',[Reflection.BindingFlags]'Static,NonPublic').SetValue($null,$exampleFolder); $exampleType.GetProperty('SourceOverride',[Reflection.BindingFlags]'Static,NonPublic').SetValue($null,[Uri]::new((Join-Path $guideTestRoot 'examples/media') + '\').AbsoluteUri)
    $settings = $settingsModel.Settings
    if(!$plugin.GetType().GetField('shelvesViewModels',$flags).GetValue($plugin)) { Set-Field $plugin 'shelvesViewModels' ([Collections.Generic.Dictionary[guid,LandingPage.ViewModels.ShelvesViewModel]]::new()) }
    if(!$plugin.GetType().GetField('libraryStatisticsViews',$flags).GetValue($plugin)) { Set-Field $plugin 'libraryStatisticsViews' ([Collections.Generic.Dictionary[guid,LandingPage.Views.LibraryStatisticsView]]::new()) }
    $starters = [LandingPage.Models.DashboardStarterTemplates]

    # ---- only new installations and a reset turn the guide on ----
    if((Get-Setting ([LandingPage.LandingPageSettings]::new()) 'WelcomeGuidePending') -or (Get-Setting ([Newtonsoft.Json.JsonConvert]::DeserializeObject('{"BlurAmount":5}',[LandingPage.LandingPageSettings])) 'WelcomeGuidePending')) { throw 'Settings saved by an earlier version must not open the welcome guide' }
    Pump-For 200
    if((Test-GuideOpen)) { throw 'The guide opened on an existing dashboard' }

    # ---- every combination of answers gives usable dashboards ----
    $interests = [LandingPage.Models.GuideInterests]; $count = 0
    $looks = @($null,[LandingPage.Models.DashboardThemes]::Glass(),[LandingPage.Models.DashboardThemes]::FromPalette('#EEF4F8','#2F6FD6',$true))
    foreach($mask in 0..31) { foreach($style in [Enum]::GetValues([LandingPage.Models.GuideStyle])) {
        $answers = [LandingPage.Models.GuideAnswers]::new(); $answers.Interests = $mask; $answers.Style = $style
        $answers.Theme = $looks[$mask % 3]; $answers.Background = $mask % 3; $answers.Arrangement = $mask % 2
        $made = @($starters::CreateFromAnswers($answers,$settings,$plugin.Id))
        $topics = @(1,2,4,8,16 | Where-Object { $mask -band $_ }).Count
        if($made.Count -ne $(if($topics -gt 1) { 4 } else { 3 })) { throw "Answers $mask/$style gave $($made.Count) suggestions" }
        if($style -eq 'Couch') { if($made[0].Key -ne 'guide-layers') { throw 'From the couch, the fullscreen artwork must come first' }; $made = @($made | Select-Object -Skip 1) + $made[0] }
        # The layered page has its games over the artwork of the current game.
        $layered = @($made[-1].Profile.Snapshot.Pages[0].Layout.Enumerate() | Where-Object { $_.BackgroundLayer -ne 'None' }); $over = @($layered | ForEach-Object Children | ForEach-Object { $_.ViewProperties.ViewId })
        if($made[-1].Key -ne 'guide-layers' -or $layered.Count -ne 1 -or $over -notcontains 'LauncherSpotlight' -or $over -notcontains $(if($style -eq 'Couch') { 'LauncherRail' } else { 'GameShelves' })) { throw "The fullscreen artwork page has no layers ($mask/$style): $($over -join ',')" }
        if($topics -gt 1 -and $made[0].Key -ne $(if($mask % 2) { 'guide-pages' } else { 'guide-single' })) { throw 'The preferred arrangement must come first' }
        foreach($template in $made) {
            [LandingPage.Models.DashboardProfiles]::Validate($template.Profile); $count++
            foreach($page in $template.Profile.Snapshot.Pages) {
                $ids = @($page.Layout.Enumerate() | Where-Object ViewProperties | ForEach-Object { $_.ViewProperties.ViewId })
                if($ids -notcontains 'ToolbarWidget' -or $ids.Count -lt 3 -or $page.StarterKey -ne $template.Key) { throw "Page $($page.Name) of $($template.Key) is incomplete: $($ids -join ',')" }
                if($answers.Theme -and $page.ThemeKey -ne $answers.Theme.Key) { throw 'The chosen look was not applied' }
            }
            # Every picked topic is somewhere on the dashboard.
            $all = @($template.Profile.Snapshot.Pages | ForEach-Object { $_.Layout.Enumerate() } | Where-Object ViewProperties | ForEach-Object { $_.ViewProperties.ViewId })
            $rules = @($template.Profile.Snapshot.Shelves.Values | ForEach-Object ShelveProperties)
            if(($mask -band 1) -and $all -notcontains 'LauncherRail' -and !@($rules | Where-Object SortBy -eq 'LastActivity').Count) { throw "$($template.Key) lost Continue playing ($mask)" }
            if(($mask -band 2) -and $all -notcontains 'GameLibraryList') { throw "$($template.Key) lost the library ($mask)" }
            if(($mask -band 4) -and !@($rules | Where-Object NeverPlayedOnly).Count) { throw "$($template.Key) lost Find something to play ($mask)" }
            if(($mask -band 8) -and $all -notcontains 'RecentAchivements') { throw "$($template.Key) lost achievements ($mask)" }
            if(($mask -band 16) -and $all -notcontains 'LibraryStatistics') { throw "$($template.Key) lost statistics ($mask)" }
        }
    } }
    # Step 25.19: the banner stack as the look of the main shelf, on every layout and on the user's own pages.
    foreach($style in [Enum]::GetValues([LandingPage.Models.GuideStyle])) { foreach($mask in 1,4,5,31) { foreach($shelfLook in 'Row','Stack') {
        $answers = [LandingPage.Models.GuideAnswers]::new(); $answers.Interests = $mask; $answers.Style = $style; $answers.Arrangement = 1; $answers.Shelf = $shelfLook
        foreach($template in $starters::CreateFromAnswers($answers,$settings,$plugin.Id)) {
            [LandingPage.Models.DashboardProfiles]::Validate($template.Profile)
            $stacks = @($template.Profile.Snapshot.Shelves.Values | ForEach-Object ShelveProperties | Where-Object DisplayStyle -eq 'CardStack')
            $wanted = $shelfLook -eq 'Stack' -and !($style -eq 'Couch' -and $template.Key -eq 'guide-layers')
            if([bool]$stacks.Count -ne $wanted) { throw "$($template.Key) for $style/$mask with $shelfLook has $($stacks.Count) banner stacks" }
            if(@($template.Profile.Snapshot.Shelves.Values | ForEach-Object ShelveProperties | Where-Object { $_.GroupBy -ne 'None' -and ($_.DisplayStyle -ne 'CoverRow' -or $_.SortBy -ne 'LastActivity') }).Count) { throw "$($template.Key) groups a shelf that must stay in one piece" }
            if(@($stacks | Where-Object { $_.SortBy -ne 'LastActivity' -and !$_.NeverPlayedOnly }).Count) { throw 'Only the games to continue or start are a banner stack' }
        }
    } } }
    'PASS: the guide can show the main shelf as a banner stack in every layout.'
    # Suggested widgets must be ones StartPage registers (its registry and factories name them).
    $known = @([regex]::Matches([IO.File]::ReadAllText((Join-Path $root 'source/StartPage/LandingPageExtension.cs')),'"(\w+)"') | ForEach-Object { $_.Groups[1].Value })
    $answers.Interests = 31
    $used = @($starters::CreateFromAnswers($answers,$settings,$plugin.Id) | ForEach-Object { $_.Profile.Snapshot.Pages } | ForEach-Object { $_.Layout.Enumerate() } | Where-Object ViewProperties | ForEach-Object { $_.ViewProperties.ViewId } | Select-Object -Unique)
    $unknown = @($used | Where-Object { $_ -notin $known -and ![LandingPage.Models.GameDetailWidgets]::Find($_) }); if($unknown.Count) { throw "Suggestions use unknown widgets: $($unknown -join ',')" }
    "PASS: $count dashboards generated from every combination of topics and styles are valid, show every picked topic, carry the look and put the preferred arrangement first."

    # ---- first start: the guide opens by itself, asks, suggests ----
    Set-Setting $settings 'WelcomeGuidePending' $true
    [void][LandingPage.Views.WelcomeGuideView]::new() # A broken view fails here with its own message.
    $view.ShowWelcomeGuide($false); Wait-Until { (Test-GuideOpen) } 'opening the guide'
    $guideView = $view.GetType().GetProperty('WelcomeGuide',$flags).GetValue($view); $guide = Get-Guide
    if(!$guide.IsWelcome -or $guide.CanGoBack) { throw 'The guide must start on its welcome page' }
    Pump-For 150
    if(!$guideView.FindName('LogoImage').Source -or !$guideView.FindName('LogoBanner').IsVisible -or $guideView.FindName('HeaderIcon').IsVisible) { throw 'The welcome page must show the StartPage logo' }
    Save-Shot '1-welcome'
    $guide.Start(); Pump-For 100
    if([Windows.Input.Keyboard]::FocusedElement -isnot [Windows.Controls.Primitives.ToggleButton]) { 'NOTE: keyboard focus not checked (the test window is not active).' }
    foreach($option in $guide.Questions[0].Options) { $option.IsSelected = $false }
    if($guide.HasPreviewTemplate) { throw 'Without a topic there is no dashboard to show' }
    $guide.Next(); if($guide.Step -ne 'Topics' -or !$guide.Status) { throw 'Continuing without a topic must explain what is missing' }
    foreach($option in $guide.Questions[0].Options) { $option.IsSelected = $true }
    if($guide.Status) { throw 'Picking a topic must clear the message' }
    Pump-For 50; if(!$guide.HasPreviewTemplate -or !$guideView.FindName('PagesPreview').IsVisible -or $guideView.FindName('SamplePanel').IsVisible) { throw 'The topics must show the dashboard they make' }
    Save-Shot '2-topics'
    $guide.Next(); $layout = $guide.Questions
    $layout[0].Options[2].IsSelected = $true; $layout[1].Options[1].IsSelected = $true
    if(@($layout[0].Options | Where-Object IsSelected).Count -ne 1) { throw 'Style is a single choice' }
    $layout[0].Options[2].IsSelected = $false; if(!$layout[0].Options[2].IsSelected) { throw 'A single choice cannot be left empty' }
    if($guide.PreviewTemplate.Profile.Snapshot.Pages.Count -lt 3) { throw 'The preview must follow the arrangement' }
    $guide.PreviewTemplate.PreviewIndex = 1; $kept = $guide.PreviewTemplate.PreviewPage.Name; $layout[0].Options[0].IsSelected = $true; if($guide.PreviewTemplate.PreviewPage.Name -ne $kept) { throw 'Another style must stay on the page that is shown' }
    $layout[0].Options[2].IsSelected = $true
    $layout[0].Options[0].IsSelected = $true; $layout[2].Options[1].IsSelected = $true
    if("$($guide.Answers.Shelf)" -ne 'Stack' -or !@($guide.PreviewTemplate.Profile.Snapshot.Shelves.Values | ForEach-Object ShelveProperties | Where-Object DisplayStyle -eq 'CardStack').Count) { throw 'The preview must show the banner stack' }
    Pump-For 50; Save-Shot '3b-stack'; $layout[2].Options[0].IsSelected = $true; $layout[0].Options[2].IsSelected = $true
    Save-Shot '3-layout'
    $guide.Next(); $guide.Questions[2].Options[1].IsSelected = $true; Pump-For 50
    if($guide.HasPreviewTemplate -or !$guideView.FindName('SamplePreview').IsVisible -or "$($guide.Sample.Kind)" -ne 'Page' -or !$guide.Sample.Theme) { throw 'The look must show a sample page in its colors' }
    Save-Shot '4-look'
    $guide.Back(); if($guide.Step -ne 'Layout' -or !$guide.Questions[1].Options[1].IsSelected) { throw 'Going back must keep the answers' }
    $guide.Next()
    # The picture question only shows for a background with a picture, and an own file is asked for.
    $looks4 = $guide.Questions; $empty = $vm.IsDashboardUntouched
    if($looks4.Count -ne 3 -or (@($looks4[0].Options | Where-Object { $_.Value -eq 'Keep' }).Count -eq 1) -eq $empty) { throw 'Only an existing dashboard has a background to keep' }
    $plain = @($looks4[0].Options | Where-Object { $_.Value -eq 'Plain' })[0]; $soft = @($looks4[0].Options | Where-Object { $_.Value -eq 'SoftArtwork' })[0]
    $plain.IsSelected = $true; if($looks4[1].IsShown) { throw 'A plain background needs no picture' }
    $soft.IsSelected = $true; if(!$looks4[1].IsShown) { throw 'A picture background must ask which picture' }
    $script:picked = $null; $pick = $vm.GetType().GetField('PickBackgroundFile',$flags); $pick.SetValue($vm,[Func[string]]{ $script:picked })
    $looks4[1].Options[3].IsSelected = $true; if(!$looks4[1].Options[0].IsSelected -or $looks4[1].Options[3].IsSelected) { throw 'Cancelling the file dialog must keep the picture from before' }
    # ---- startup and page changes: the examples, or an own file ----
    $guide.Next(); $motion = $guide.Questions; if($guide.Step -ne 'Motion' -or $motion.Count -ne 4) { throw "The startup and page changes follow the look: $($guide.Step)" }
    if((@($motion | ForEach-Object { @($_.Options | Where-Object IsSelected)[0].Title }) -join ',') -ne $(if($empty) { 'Nothing,Fade,Fade,No clip' } else { 'Keep it as it is,Keep it as it is,Keep it as it is,Keep it as it is' })) { throw "Wrong first choices: $(@($motion | ForEach-Object { @($_.Options | Where-Object IsSelected)[0].Title }) -join ',')" }
    $preview = $guideView.FindName('MotionPreview'); Pump-For 100; if(!$preview.IsVisible) { throw 'The preview must be visible on the startup page' }
    function Get-Played { $preview.GetType().GetProperty('Played',$flags).GetValue($preview) }
    function Wait-Preview($what,$expected) { $goal = $script:playedBefore + 1; Wait-Until { !$preview.IsPlaying -and (Get-Played) -ge $goal } "the preview of $what"; if($preview.Message -notmatch $expected) { throw "Preview of ${what}: $($preview.Message)" } }
    foreach($option in @($motion[1].Options | Where-Object { $_.Value -ne $null }) + @($motion[2].Options | Where-Object Value)) {
        $script:playedBefore = Get-Played; if($option.IsSelected) { $option.IsSelected = $false } else { $option.IsSelected = $true } # pressing the chosen card plays it again
        if($option.Title -eq 'Cascade') { Pump-For 250; Save-Shot '4b-startup' }
        Wait-Preview $option.Title $(if($option.Title -eq 'At once') { 'at once' } else { 'This is how' })
    }
    # The ready-made clips and intros are offered, downloaded when chosen (here from the repository folder) and play.
    $clips = @($motion[3].Options | Where-Object { $_.Value -is [LandingPage.Models.GuideClip] -and $_.Value.File }); $intros = @($motion[0].Options | Where-Object { $_.Value -is [LandingPage.Settings.ExampleMedia] })
    if($clips.Count -ne 10 -or $intros.Count -ne 5) { throw "The packed examples are missing: $($clips.Count) clips, $($intros.Count) intros" }
    foreach($option in $clips) {
        if($option.Title -notin 'Stripes','Pixels','Confetti') { continue }
        $script:playedBefore = Get-Played; $option.IsSelected = $true
        if($option.Title -eq 'Stripes') { Wait-Until { $preview.IsPlaying } 'the clip'; Pump-For 550; $guideView.FindName('GuideScroll').ScrollToEnd(); Save-Shot '4b-clip'; $guideView.FindName('GuideScroll').ScrollToTop() }
        Wait-Preview $option.Title 'pages change'
        $answer = $guide.Answers.Settings.CreateTransition($settings); if(!$answer.Media.Enabled -or $answer.Media.MediaPath -ne $option.Value.File -or $answer.Media.Placement -ne $(if($option.Title -eq 'Confetti') { 'OverEffect' } else { 'Instead' })) { throw "The clip $($option.Title) is not set up" }
    }
    $motion[3].Options | Where-Object Title -eq 'No clip' | ForEach-Object { $_.IsSelected = $true }
    $motion[0].Options | Where-Object Title -eq 'My own picture or video' | ForEach-Object { $_.IsSelected = $true; if($_.IsSelected) { throw 'Cancelling the file dialog must keep the intro from before' } }
    # Quick choices replace the running preview, and leaving the page stops it.
    $script:playedBefore = Get-Played; $motion[1].Options | Where-Object Value -eq 'Rise' | ForEach-Object { $_.IsSelected = $true }; $motion[2].Options | Where-Object Title -eq 'Slide' | ForEach-Object { $_.IsSelected = $true }
    Wait-Preview 'the last choice' 'pages change'; if((Get-Played) -ne $script:playedBefore + 1) { throw 'A replaced preview must not finish' }
    $logo = @($motion[0].Options | Where-Object Title -eq 'The StartPage logo'); if($logo.Count -ne 1) { throw 'The bundled logo intro must be offered' }
    $logo[0].IsSelected = $true; Wait-Until { [LandingPage.Utils.IntroHost]::Current } 'the logo preview'; Pump-For 1500; Save-Shot '4c-logo'
    'PASS: every startup animation and page change can be previewed, a new choice replaces the preview, and the logo intro plays in the sample.'
    $guide.Next(); Wait-Until { !$preview.IsPlaying -and ![LandingPage.Utils.IntroHost]::Current } 'stopping the intro when the page is left'
    if($guide.Step -ne 'Settings' -or $guide.Questions.Count -ne 2) { throw "The settings follow the startup page: $($guide.Step)" }
    Save-Shot '4d-settings'
    $guide.Next(); if($guide.Step -ne 'Sidebar' -or $guide.Progress -ne 'Step 6 of 6') { throw "Without other extensions the sidebar is question page 6 of 6: $($guide.Step) $($guide.Progress)" }
    if($guide.Questions.Count -ne 6 -or $guide.Questions[0].Options.Count -ne 5 -or !$guide.Questions[1].IsShown) { throw 'A new installation gets five places for the sidebar and no Keep choice' }
    $guide.Next(); Pump-For 200
    if(!$guide.IsResults -or $guide.Suggestions.Count -ne 4 -or $guide.Suggestions[0].Key -ne 'guide-layers' -or $guide.Suggestions[1].Key -ne 'guide-pages') { throw "Wrong suggestions: $(@($guide.Suggestions | ForEach-Object Key) -join ',')" }
    Save-Shot '5-results'
    # The arrows go through every page in the picture, around both ends, without changing the pages to use.
    function Flush-Layout { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle); $window.UpdateLayout() }
    function All-Buttons($root,$name) { @([ToolbarTestVisuals]::Buttons($root) | Where-Object { [Windows.Automation.AutomationProperties]::GetName($_) -eq $name -and $_.IsVisible }) }
    $list = $guideView.FindName('SuggestionList'); $card = $list.ItemContainerGenerator.ContainerFromIndex(1); $template = $guide.Suggestions[1]; $templatePages = @($template.Profile.Snapshot.Pages); $picture = @([ToolbarTestVisuals]::Previews($card))[0]
    $nextArrow = (All-Buttons $card 'Next page')[0]; $previousArrow = (All-Buttons $card 'Previous page')[0]; $click = [Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent)
    if($templatePages.Count -lt 3 -or !$nextArrow -or !$previousArrow) { throw 'A suggestion with several pages needs arrows' }
    foreach($i in 1..$templatePages.Count) { $nextArrow.RaiseEvent($click); $expected = $templatePages[$i % $templatePages.Count]; if(![object]::ReferenceEquals($picture.Layout,$expected.Layout) -or $template.PreviewText -ne "$($expected.Name) ($($i % $templatePages.Count + 1) of $($templatePages.Count))") { throw "The next arrow shows $($template.PreviewText) instead of $($expected.Name)" } }
    $previousArrow.RaiseEvent($click); if(![object]::ReferenceEquals($picture.Layout,$templatePages[-1].Layout)) { throw 'The previous arrow must go around to the last page' }
    if($template.PageChoice -ne 0 -or $template.SelectedLayout -ne $template) { throw 'Looking around must not change the pages to use' }
    $template.PageChoice = 2; if(![object]::ReferenceEquals($picture.Layout,$templatePages[1].Layout)) { throw 'Choosing one page must show it' }; $template.PageChoice = 0; Flush-Layout; Save-Shot '5b-arrows'
    # The same menu as Dashboard themes > Dashboard layouts.
    $tabs = $guideView.FindName('AllDashboardTabs'); $themeTabs = $view.FindName('DashboardLayoutTabs')
    if((@($tabs.Pages | ForEach-Object Header) -join ',') -ne (@($themeTabs.Pages | ForEach-Object Header) -join ',')) { throw 'The guide and the theme page list different kinds of dashboards' }
    foreach($kind in @('Complete dashboards','CompleteList','CompleteDashboards'),@('Launcher layouts','LauncherList','LauncherDashboards'),@('Individual layouts','IndividualList','IndividualLayouts')) {
        $tabs.ShowPage($kind[0]); Flush-Layout; $shown = $guideView.FindName($kind[1]); $want = @($vm.($kind[2]))
        if(!$shown.IsVisible -or $shown.Items.Count -ne $want.Count -or !$want.Count) { throw "$($kind[0]) lists $($shown.Items.Count) of $($want.Count)" }
        $first = $shown.ItemContainerGenerator.ContainerFromIndex(0); if(@([ToolbarTestVisuals]::Buttons($first) | Where-Object { $_.Content -eq 'Use this' -and $_.IsVisible }).Count -ne 1) { throw "$($kind[0]) cannot be used from the guide" }
        $guideView.FindName('GuideScroll').ScrollToEnd(); Flush-Layout; Save-Shot "5c-$($kind[1])"; $guideView.FindName('GuideScroll').ScrollToTop()
    }
    $vm.IndividualPageIndex = 2; Flush-Layout; if($guideView.FindName('IndividualList').Items.Count -ne 1) { throw 'Picking one page must show only that page' }
    $vm.IndividualPageIndex = 0; $tabs.ShowPage('Complete dashboards'); Flush-Layout
    'PASS: the guide asks for topics, layout and look, explains a missing answer, keeps answers when going back, suggests four dashboards whose pages can all be previewed, and lists all complete, launcher and individual dashboards.'

    # ---- all pages or only some (owner request) ----
    $several = $guide.Suggestions[1]; $all = @($several.Profile.Snapshot.Pages); $guideView.FindName('GuideScroll').ScrollToTop(); Flush-Layout
    $card = $guideView.FindName('SuggestionList').ItemContainerGenerator.ContainerFromIndex(1); $use = @([ToolbarTestVisuals]::Buttons($card) | Where-Object Content -eq 'Use this')[0]; $use.RaiseEvent($click); Flush-Layout
    if(!$guide.IsChoosing -or $guide.NextCaption -ne 'Use this' -or !$guideView.FindName('NextButton').IsVisible -or !$guideView.FindName('PagesPanel').IsVisible -or $guide.Questions[1].IsShown) { throw "Using several pages must ask which: $($guide.Step)" }
    if((Invoke-Member $guide 'ChosenLayout' @()) -ne $several) { throw 'All pages must be the first choice' }
    $guide.Questions[0].Options[1].IsSelected = $true; $which = $guide.Questions[1]; Save-Shot '5d-choose'
    if(!$which.IsShown -or $which.Options.Count -ne $all.Count -or !$which.Options[0].IsSelected -or @($which.Options | Where-Object IsSelected).Count -ne 1) { throw 'Picking starts with the first page and lists them all' }
    $which.Options[2].IsSelected = $true; if(![object]::ReferenceEquals($guideView.FindName('PagesPreview').Layout,$all[2].Layout)) { throw 'The picked page is not shown' }
    $part = (Invoke-Member $guide 'ChosenLayout' @()); [LandingPage.Models.DashboardProfiles]::Validate($part.Profile)
    if((@($part.Profile.Snapshot.Pages | ForEach-Object Name) -join ',') -ne "$($all[0].Name),$($all[2].Name)" -or $several.Profile.Snapshot.Pages.Count -ne $all.Count) { throw 'Only the picked pages must be used' }
    foreach($option in $which.Options) { $option.IsSelected = $false }; if((Invoke-Member $guide 'ChosenLayout' @()) -or !$guide.Status) { throw 'Without a page there is nothing to use' }
    $guide.Back(); if(!$guide.IsResults -or $guide.Suggestions[1] -ne $several) { throw 'Back must return to the same suggestions' }
    'PASS: a dashboard with several pages asks for all or some of them and shows the picked page.'

    # ---- use a suggestion ----
    $chosen = $guide.Suggestions[0]; $names = @($chosen.Profile.Snapshot.Pages | ForEach-Object Name)
    $profilesBefore = $vm.Profiles.Count
    $task = Invoke-Member $guideView 'ApplyAsync' @($chosen,$false); Wait-Until { $task.IsCompleted } 'applying a suggestion'
    if(!$guide.IsFinished) { throw "The suggestion was not applied: $($guide.Status)" }
    if((@($vm.Pages | ForEach-Object Name) -join ',') -ne ($names -join ',')) { throw "The dashboard has the pages $(@($vm.Pages | ForEach-Object Name) -join ',')" }
    if((Get-Setting $settings 'WelcomeGuidePending')) { throw 'Using a layout must finish the guide' }
    if($vm.IsDashboardUntouched) { throw 'The new dashboard should have widgets' }
    Save-Shot '6-finished'
    $pageCount = $vm.Pages.Count
    $task = Invoke-Member $guideView 'ApplyAsync' @($starters::CreateFromAnswers($answers,$settings,$plugin.Id)[1],$true); Wait-Until { $task.IsCompleted } 'adding pages'
    if(!$guide.IsFinished -or $vm.Pages.Count -le $pageCount -or $vm.Pages.IndexOf($vm.SelectedPage) -ne $pageCount) { throw "Adding pages must keep the others and open the first new page: $($guide.Status)" }
    if(!@($vm.Profiles | Where-Object IsAutomaticBackup).Count) { throw 'Changing an existing dashboard must leave a backup profile' }
    'PASS: a suggestion becomes the dashboard or adds its pages, existing dashboards are backed up, and the guide does not come back by itself.'

    # ---- reset ----
    $theme = [LandingPage.Models.DashboardThemes]::MakeCustom([LandingPage.Models.DashboardThemes]::Glass(),'Mine'); (Get-Setting $settings 'CustomDashboardThemes').Add($theme)
    Set-Setting $settings 'AutoRotatePages' $true; Set-Setting $settings 'PageNavigationWrapAround' $true; Set-Setting $settings 'EditModeSnap' ([double]20)
    (Get-Setting $settings 'StartupIntro').Enabled = $true; (Get-Setting $settings 'Shortcuts').NextPage = 'Ctrl+F9'; $tag = [guid]::NewGuid(); Set-Setting $settings 'IgnoreTagId' $tag
    $hiddenTag = [guid]::NewGuid(); (Get-Setting $settings 'GlobalGameFilter').Set('Tags',$true,$hiddenTag,$true)
    $view.ShowWelcomeGuide($true); Wait-Until { (Get-Guide).IsReset } 'opening the reset page'
    Save-Shot '7-reset'
    if($vm.Pages.Count -lt 2 -or !(Get-Setting $settings 'AutoRotatePages')) { throw 'Opening the reset page must not change anything' }
    $keptProfiles = $vm.Profiles.Count
    $task = Invoke-Member $guideView 'ResetAsync' @(); Wait-Until { $task.IsCompleted } 'the reset'
    if(!(Get-Guide).IsWelcome) { throw "The reset must return to the welcome page: $((Get-Guide).Status)" }
    if($vm.Pages.Count -ne 1 -or !$vm.IsDashboardUntouched -or (Get-Setting $settings 'ShelveInstanceSettings').Count) { throw 'The reset must leave one empty page without leftover shelves' }
    $default = [LandingPage.LandingPageSettings]::new()
    foreach($name in 'AutoRotatePages','PageNavigationWrapAround','EditModeSnap','BlurAmount','OverlayOpacity','BackgroundImagePath','BackgroundImageUri','EnableGlobalBackground') { if((Get-Setting $settings $name) -ne (Get-Setting $default $name)) { throw "$name was not reset" } }
    if((Get-Setting $settings 'StartupIntro').Enabled -or (Get-Setting $settings 'Shortcuts').NextPage -ne (Get-Setting $default 'Shortcuts').NextPage) { throw 'Intro and shortcuts were not reset' }
    if((Get-Setting $settings 'IgnoreTagId') -ne $tag) { throw 'The ignore tag belongs to the Playnite library and must stay' }
    if(!(Get-Setting $settings 'GlobalGameFilter').Get('Tags',$true).Contains($hiddenTag)) { throw 'The reset cleared the global game filter' }
    if(!(Get-Setting $settings 'WelcomeGuidePending')) { throw 'The guide must open again after a reset' }
    if($vm.Profiles.Count -ne $keptProfiles + 1 -or !@($vm.Profiles | Where-Object Name -eq 'Before the reset').Count -or (Get-Setting $settings 'CustomDashboardThemes').Count -ne 1) { throw 'Saved profiles and themes must survive a normal reset, with a backup of the dashboard' }
    $copies = @(Get-ChildItem -LiteralPath $tempRoot -Recurse -Filter config.json | Where-Object { $_.DirectoryName -like '*before-reset-*' })
    if($copies.Count -ne 1 -or ([IO.File]::ReadAllText($copies[0].FullName)) -notmatch '"AutoRotatePages":\s*true') { throw 'The settings from before the reset were not copied' }
    # The backup brings the dashboard back.
    $task = $vm.ApplyDashboardProfileAsync(@($vm.Profiles | Where-Object Name -eq 'Before the reset')[0],$false); Wait-Until { $task.IsCompleted } 'restoring the backup'
    if(!$task.Result -or $vm.Pages.Count -lt 2) { throw 'The backup profile did not bring the dashboard back' }
    $view.ShowWelcomeGuide($true); Wait-Until { (Get-Guide).IsReset } 'the reset page again'
    (Get-Guide).DeleteSaved = $true; $task = Invoke-Member $guideView 'ResetAsync' @(); Wait-Until { $task.IsCompleted } 'the full reset'
    if($vm.Profiles.Count -or (Get-Setting $settings 'CustomDashboardThemes').Count -or $vm.MyThemes.Count) { throw 'The full reset must delete saved profiles and themes' }
    if(!(Get-Setting $settings 'GlobalGameFilter').Get('Tags',$true).Contains($hiddenTag)) { throw 'The full reset cleared the global game filter' }
    'PASS: reset asks first, restores every default, keeps saved items unless asked, copies the old settings, leaves a working backup profile and starts the guide again.'

    # ---- first dashboard of a new installation leaves no backup of an empty page ----
    $task = Invoke-Member $guideView 'ApplyAsync' @($starters::CreateFromAnswers($answers,$settings,$plugin.Id)[0],$false); Wait-Until { $task.IsCompleted } 'the first dashboard'
    if($vm.Profiles.Count) { throw 'An empty dashboard needs no backup profile' }
    Invoke-Member $guideView 'Close' @() | Out-Null; Pump-For 50
    if((Test-GuideOpen)) { throw 'Close did not close the guide' }
    'PASS: the first dashboard leaves no clutter in the profiles and the guide closes.'

    # ---- other extensions ----
    $wpf = @('PresentationFramework','PresentationCore','WindowsBase','System.Xaml') | ForEach-Object { [Reflection.Assembly]::LoadWithPartialName($_).Location }
    Add-Type -ReferencedAssemblies ($wpf + @([Playnite.SDK.Plugins.Plugin].Assembly.Location,'System.dll','System.Core.dll')) -TypeDefinition 'using System; public class GuideFake : Playnite.SDK.Plugins.GenericPlugin { private readonly Guid id; public GuideFake(Guid value) : base(null) { id = value; } public override Guid Id { get { return id; } } }'
    $catalog = [LandingPage.Utils.ExtensionCatalog]
    $script:fakes = [Playnite.SDK.Plugins.Plugin[]]@($catalog::ExtraMetadataLoaderId,$catalog::SteamScreenshotsId,$catalog::HowLongToBeatId,$catalog::NewsViewerId,$catalog::PlayniteWrappedId,$catalog::UniPlaySongId,[guid]'afbb1a0d-04a1-4d0c-9afa-c6e42ca855b4' | ForEach-Object { [GuideFake]::new($_) })
    $catalog::InstalledPlugins = [Func[Collections.Generic.IEnumerable[Playnite.SDK.Plugins.Plugin]]]{ ,$script:fakes }
    function New-Views([guid]$owner,[string[]]$ids,[bool]$multiple) { $list = [Collections.Generic.List[LandingPage.Models.Layout.StartPageViewArgs]]::new(); foreach($id in $ids) { $item = [LandingPage.Models.Layout.StartPageViewArgs]::new($owner); $item.ViewId = $id; $item.Name = "Name of $id"; $item.AllowMultipleInstances = $multiple; $list.Add($item) }; ,$list }
    $achievementsId = [guid]::NewGuid(); $otherId = [guid]::NewGuid(); $oldViews = $plugin.AllAvailableViews
    $views = [Collections.Generic.Dictionary[string,Collections.Generic.List[LandingPage.Models.Layout.StartPageViewArgs]]]::new()
    $views.Add('StartPage',(New-Views $plugin.Id @('WeeklyActivity') $true))
    $views.Add('Playnite Achievements',(New-Views $achievementsId @('PlayniteAchievements_Showcase_Text','PlayniteAchievements_Showcase_Profile','PlayniteAchievements_Showcase_FriendGames','PlayniteAchievements_RecentUnlocksGrid','PlayniteAchievements_GameSummariesGrid','PlayniteAchievements_Showcase_Statistics','PlayniteAchievements_Showcase_ActivityCalendar') $true))
    $views.Add('Other extension',(New-Views $otherId @('One','Two','Three','Four','Five','Six','Seven') $false))
    $views.Add('HowLongToBeat',(New-Views $catalog::HowLongToBeatId @('Hltb') $true))
    $plugin.AllAvailableViews = $views
    $parts = [Collections.Generic.Dictionary[guid,Collections.Generic.List[string]]]::new(); function Add-Parts([guid]$owner,[string[]]$names) { $list = [Collections.Generic.List[string]]::new(); foreach($name in $names) { $list.Add($name) }; $parts[$owner] = $list }
    Add-Parts 'afbb1a0d-04a1-4d0c-9afa-c6e42ca855b4' @('PluginButton','PluginChartTime','PluginChartLog'); Add-Parts $catalog::NewsViewerId @('NewsViewerControl','PlayersInGameViewerControl')
    Add-Parts $catalog::UniPlaySongId @('SpectrumVisualizer','GameRecentTracks'); Add-Parts $achievementsId @('AchievementDataGrid','AchievementPieChart','AchievementBarChart')
    $oldElements = $catalog::RegisteredElements; $catalog::RegisteredElements = [Func[Collections.Generic.Dictionary[guid,Collections.Generic.List[string]]]]{ ,$parts }
    $view.ShowWelcomeGuide($false); Wait-Until { (Test-GuideOpen) -and (Get-Guide).IsWelcome } 'the guide with extensions'
    $guide = Get-Guide; $guide.Start(); $guide.Next()
    if($guide.Step -ne 'Extensions' -or $guide.Progress -ne 'Step 2 of 8') { throw "Installed extensions must be asked about: $($guide.Step) $($guide.Progress)" }
    $found = $guide.Questions[0].Options
    if($found.Count -ne 9 -or @($found | Where-Object IsSelected).Count -ne 7 -or (@($found | Select-Object -Last 2 | ForEach-Object Title) -join ',') -ne 'Playnite Achievements,Other extension') { throw "Wrong extension choices: $(@($found | ForEach-Object Title) -join ',')" }
    if($found[7].Text -match 'Showcase_Text' -or @($found[8].Value.Views).Count -ne 7 -or $found[7].Text -notmatch '^3 pages with 6 of its own widgets') { throw "An extension shows all its useful widgets: $($found[7].Text)" }
    Save-Shot '8-extensions'
    foreach($option in $found) { $option.IsSelected = $true }
    # Step 25.18 (owner request): how the widgets of the picked extensions look.
    $guide.Next(); if($guide.Step -ne 'Widgets' -or @($guide.Questions | Where-Object IsShown).Count -ne 7) { throw "The widgets of the picked extensions must be asked about: $($guide.Step)" }
    Save-Shot '8-widgets'
    $guide.Questions[0].Options[2].IsSelected = $true; $guide.Questions[1].Options[1].IsSelected = $true; $guide.Questions[2].Options[3].IsSelected = $true; $guide.Questions[3].Options[1].IsSelected = $true
    $guide.Questions[4].Options[1].IsSelected = $true; $guide.Questions[5].Options[1].IsSelected = $true; $guide.Questions[6].Options[1].IsSelected = $true
    foreach($template in $starters::CreateFromAnswers($guide.Answers,$settings,$plugin.Id)) { foreach($page in $template.Profile.Snapshot.Pages) { foreach($one in @($page.Layout.Enumerate() | Where-Object ViewProperties | ForEach-Object ViewProperties)) {
        $right = switch($one.ViewId) { 'SteamNews' { $one.SteamNewsSettings.Layout -eq 'List' -and $one.SteamNewsSettings.OpenWith -eq 'Browser' } 'GameScreenshots' { $one.ScreenshotsSettings.Layout -eq 'Grid' } 'GameTrailer' { !$one.TrailerSettings.Muted }
            'HowLongToBeatTimes' { $one.HowLongToBeatSettings.Layout -eq 'Tiles' } 'PlayniteWrapped' { $page.Name -eq 'Wrapped' -or $one.WrappedSettings.Period -eq 'Month' } 'MusicNowPlaying' { $one.NowPlayingSettings.Layout -eq 'Card' } default { $true } }
        if(!$right) { throw "$($template.Key) / $($page.Name): $($one.ViewId) does not look as answered" } } } }
    foreach($question in $guide.Questions) { $question.Options[0].IsSelected = $true }
    $guide.Back(); foreach($option in $found) { $option.IsSelected = $option.Title -eq 'Steam news' }
    if($guide.Progress -ne 'Step 2 of 8') { throw 'Steam news alone is still asked about' }
    $guide.Next(); if(@($guide.Questions | Where-Object IsShown).Count -ne 2) { throw 'Only Steam news should be asked about' }
    $guide.Back(); $found[3].IsSelected = $false; if($guide.Progress -ne 'Step 2 of 7') { throw "Without such an extension the page is left out: $($guide.Progress)" }
    foreach($option in $found) { $option.IsSelected = $true }
    $answers = $guide.Answers; $places = @{}
    foreach($template in $starters::CreateFromAnswers($answers,$settings,$plugin.Id)) {
        [LandingPage.Models.DashboardProfiles]::Validate($template.Profile)
        $all = @($template.Profile.Snapshot.Pages | ForEach-Object { $_.Layout.Enumerate() } | Where-Object ViewProperties | ForEach-Object ViewProperties)
        foreach($id in 'GameTrailer','GameScreenshots','HowLongToBeatTimes','SteamNews','WeeklyActivity','PlayniteWrapped','MusicNowPlaying') { if(!@($all | Where-Object ViewId -eq $id).Count) { throw "$($template.Key) should show $id" } }
        foreach($id in 'One','Four','Seven','Hltb','PlayniteAchievements_RecentUnlocksGrid','PlayniteAchievements_Showcase_Profile','PlayniteAchievements_Showcase_FriendGames') { if(@($all | Where-Object ViewId -eq $id).Count -ne 1) { throw "$($template.Key) should show $id once" } }
        $elements = @($all | Where-Object ViewId -eq 'ExtensionElement' | ForEach-Object { $_.ExtensionElementSettings.ElementName }) -join ','
        if($elements -ne 'PlayersInGameViewerControl,PluginChartTime,PluginChartLog,SpectrumVisualizer,GameRecentTracks,AchievementDataGrid,AchievementPieChart,AchievementBarChart') { throw "$($template.Key) has the wrong extension parts: $elements" }
        if((@($all | Where-Object ViewId -eq 'PlayniteWrapped' | ForEach-Object { $_.WrappedSettings.Period } | Select-Object -Last 3) -join ',') -ne 'Year,Month,Week') { throw 'Wrapped shows the year, month and week' }
        if(@($all | Where-Object ViewId -eq 'One')[0].PluginId -ne $otherId) { throw 'An external widget lost its extension' }
        $places[$template.Key] = @($template.Profile.Snapshot.Pages | ForEach-Object Name) -join ','
    }
    # ---- the user fills the pages (owner request) ----
    Step-To 'Layout'; $before = $guide.Progress; $guide.Questions[1].Options[2].IsSelected = $true
    if($guide.Progress -eq $before -or $guide.PreviewTemplate.Key -ne 'guide-own') { throw 'Choosing the pages must add a step and show them' }
    $guide.Next(); Pump-For 100; $list = $guide.Questions[0]; $cards = @($list.Options | Where-Object IsShown)
    if($guide.Step -ne 'Pages' -or $cards[0].Title -ne 'Home' -or $cards.Count -lt 8 -or @($guide.Questions | Where-Object IsShown).Count -ne 2) { throw "Wrong pages to fill: $(@($cards | ForEach-Object Title) -join ',')" }
    if($list.Hint -match 'Not on any page') { throw "The first pages must show everything that was picked: $($list.Hint)" }
    # Owner report: a page had the player count but not the news.
    $newsPage = @($guide.Answers.Pages | Where-Object { $_.Keys -contains 'players' }); if($newsPage.Count -ne 1 -or ($newsPage[0].Keys -join ',') -ne 'library,news,players' -or $newsPage[0].Name -ne 'News') { throw "The news page: $($newsPage | ForEach-Object { $_.Name + ': ' + ($_.Keys -join ',') })" }
    if(@($guide.Answers.Pages | Where-Object { $_.Name -eq 'Game activity' -and ($_.Keys -join ',') -eq 'library,charts' }).Count -ne 1) { throw "No page with the charts of a game: $(@($guide.Answers.Pages | ForEach-Object Name) -join ',')" }
    $newsViews = @($guide.PreviewTemplate.Profile.Snapshot.Pages | Where-Object Name -eq 'News' | ForEach-Object { $_.Layout.Enumerate() } | Where-Object ViewProperties | ForEach-Object { $_.ViewProperties.ViewId }) -join ','
    if($newsViews -notmatch 'GameLibraryList' -or $newsViews -notmatch 'SteamNews' -or $newsViews -notmatch 'ExtensionElement') { throw "The news page shows $newsViews" }
    Save-Shot '8-pages'
    function Page-Titles($number) { @($guide.Questions[$number].Options | Where-Object { $_.IsShown -and $_.IsSelected } | ForEach-Object Title) -join ',' }
    function Shown-Page { @($guide.PreviewTemplate.PreviewPage.Layout.Enumerate() | Where-Object ViewProperties | ForEach-Object { $_.ViewProperties.ViewId }) }
    # Every suggested page has its content, and its card shows it in the preview.
    foreach($i in 0..($cards.Count - 2)) { $cards[$i].IsSelected = $true; if($guide.PreviewTemplate.PreviewPage.Name -ne $cards[$i].Title) { throw "The preview shows $($guide.PreviewTemplate.PreviewPage.Name) instead of $($cards[$i].Title)" } }
    # A new page: named after its content, or as typed, and shown at once.
    $cards[-1].IsSelected = $true; $added = @($list.Options | Where-Object IsSelected)[0]; $number = [int]$added.Value + 1; $page = $guide.Questions[$number]
    if(!$page.IsShown -or $added.Text -notmatch 'left out' -or @($guide.Answers.Pages).Count -ne $cards.Count - 1) { throw 'A new page starts empty and is left out' }
    $page.Options | Where-Object Title -eq 'Trailer' | ForEach-Object { $_.IsSelected = $true }; if($page.Name -ne 'Trailer' -or (Shown-Page) -notcontains 'GameTrailer') { throw "The page does not show what was picked: $($page.Name)" }
    $page.Options | Where-Object Title -eq 'Screenshots' | ForEach-Object { $_.IsSelected = $true }; if($page.Name -ne 'Media') { throw "Name of the page: $($page.Name)" }
    $page.Name = 'Cinema'; if($added.Title -ne 'Cinema' -or $guide.PreviewTemplate.PreviewPage.Name -ne 'Cinema') { throw 'The typed name is not used' }
    $page.Name = ' '; if($added.Title -ne 'Media') { throw 'An empty name must become automatic' }; $page.Name = 'Cinema'
    # A widget its extension allows once moves instead of being repeated.
    $page.Options | Where-Object Title -eq 'Other extension' | ForEach-Object { $_.IsSelected = $true }
    $made = $starters::CreateFromAnswers($guide.Answers,$settings,$plugin.Id)[0]; [LandingPage.Models.DashboardProfiles]::Validate($made.Profile)
    if(@($made.Profile.Snapshot.Pages | ForEach-Object { $_.Layout.Enumerate() } | Where-Object { $_.ViewProperties.ViewId -eq 'One' }).Count -ne 1) { throw 'A widget allowed once is on two pages' }
    Save-Shot '8-pages-own'
    # Unpicking a topic or extension takes it off the pages and keeps the rest; what is on no page is mentioned.
    @($list.Options)[0].IsSelected = $true; $guide.Questions[1].Options | Where-Object Title -eq 'Now playing' | ForEach-Object { $_.IsSelected = $false }
    foreach($q in 1..16) { $guide.Questions[$q].Options | Where-Object Title -eq 'Your week' | ForEach-Object { $_.IsSelected = $false } }; if($list.Hint -notmatch 'Your week') { throw 'What is on no page must be mentioned' }
    while($guide.Step -ne 'Extensions') { $guide.Back() }; $found[0].IsSelected = $false; Step-To 'Pages'
    if((Page-Titles $number) -ne 'Screenshots,Other extension' -or @($guide.Answers.Pages | ForEach-Object Name) -notcontains 'Cinema') { throw "The edited page changed: $(Page-Titles $number)" }
    foreach($q in 1..16) { foreach($option in $guide.Questions[$q].Options) { $option.IsSelected = $false } }; $guide.Next(); if($guide.Step -ne 'Pages' -or !$guide.Status) { throw 'Without anything on a page there is no dashboard' }
    # Everything on its own and all together gives a valid page.
    $plans = [Collections.Generic.List[LandingPage.Models.GuidePagePlan]]::new(); $keys = @($guide.Questions[1].Options | ForEach-Object { $_.Value.Key })
    foreach($library in $false,$true) { foreach($key in $keys) { $plans.Add([LandingPage.Models.GuidePagePlan]@{ Name = "$key $library"; Keys = [string[]]@(@($key) + $(if($library -and $key -ne 'library') { 'library' })) }) } }; $plans.Add([LandingPage.Models.GuidePagePlan]@{ Name = 'all'; Keys = [string[]]$keys })
    $answers.Arrangement = 'Own'; $answers.Pages = $plans.ToArray(); $made = $starters::CreateFromAnswers($answers,$settings,$plugin.Id)[0]; [LandingPage.Models.DashboardProfiles]::Validate($made.Profile)
    if($made.Key -ne 'guide-own' -or $made.Profile.Snapshot.Pages.Count -ne $plans.Count) { throw "Of $($plans.Count) filled pages $($made.Profile.Snapshot.Pages.Count) were made" }
    foreach($one in $made.Profile.Snapshot.Pages) { if(@($one.Layout.Enumerate() | Where-Object ViewProperties).Count -lt 3) { throw "Page $($one.Name) is empty" } }
    "PASS: the user can fill, name and add pages, the preview follows, and $($plans.Count) kinds of pages are valid."
    $answers.Arrangement = 'SinglePage'; $answers.Pages = [LandingPage.Models.GuidePagePlan[]]@(); while($guide.Step -ne 'Layout') { $guide.Back() }; $guide.Questions[1].Options[0].IsSelected = $true; $guide.Back(); $guide.Back(); $found[0].IsSelected = $true

    $extensionPages = 'Game details,Trailers and screenshots,News,Activity,Game activity,Wrapped,Music,Playnite Achievements,Achievement showcase,Achievement friends,Game achievements,Other extension,Other extension 2'
    if($places['guide-single'] -ne "Home,$extensionPages" -or $places['guide-pages'] -ne "Home,$extensionPages") { throw "Wrong pages: $($places['guide-single']) / $($places['guide-pages'])" }
    # Statistics and activity are full pages (owner report), and only GameActivity brings recorded playtime.
    $answers.Interests = 17
    foreach($with in $true,$false) { $answers.Extensions = $(if($with) { 127 } else { 0 })
        foreach($key in 'guide-single','guide-pages') { $made = @($starters::CreateFromAnswers($answers,$settings,$plugin.Id) | Where-Object Key -eq $key)[0]
            foreach($name in @('Statistics') + @('Activity' | Where-Object { $with })) {
                $views = @(@($made.Profile.Snapshot.Pages | Where-Object Name -eq $name)[0].Layout.Enumerate() | Where-Object ViewProperties | ForEach-Object ViewProperties)
                $counters = @($views | Where-Object ViewId -eq 'LibraryStatistics')[0].LibraryStatisticsSettings; $chartsOn = @($views | Where-Object ViewId -eq 'LibraryChart' | ForEach-Object LibraryStatisticsSettings)
                if($chartsOn.Count -lt $(if($name -eq 'Activity') { 3 } else { 6 })) { throw "$name of $key has only $($chartsOn.Count) charts" }
                $on = @([Enum]::GetValues([LandingPage.Settings.StatisticsCounter]) | Where-Object { $counters.IsCounterEnabled($_) }); $spots = @($counters.CounterPlacements | Where-Object { $_.Counter -in $on } | ForEach-Object { "$($_.Row),$($_.Column)" } | Select-Object -Unique)
                if($on.Count -ne 12 -or $spots.Count -ne 12) { throw "$name of $key has $($on.Count) counters in $($spots.Count) places" }
                if($counters.NeedsSessionHistory -ne $with -or @($chartsOn | Where-Object { $_.Breakdown -eq 'PlaytimeOverTime' -or $_.ChartPeriod -ne 'AllTime' }).Count -gt 0 -ne $with) { throw "$name of $key asks for recorded playtime: $with" }
            } } }
    $answers.Extensions = 127
    # Browsing and one game's details are different pages, and music is not a detail of a game (owner report).
    $answers.Interests = 3; $made = @($starters::CreateFromAnswers($answers,$settings,$plugin.Id) | Where-Object Key -eq 'guide-pages')[0]; $ids = @{}
    foreach($page in $made.Profile.Snapshot.Pages) { $ids[$page.Name] = @($page.Layout.Enumerate() | Where-Object ViewProperties | ForEach-Object { $_.ViewProperties.ViewId }) }
    if($ids['Library'] -notcontains 'GameFilters' -or $ids['Library'] -notcontains 'GameShelves' -or @($ids['Library'] | Where-Object { $_ -like 'GameDetail*' }).Count) { throw "Library should be covers with filters: $($ids['Library'] -join ',')" }
    if($ids['Game details'] -contains 'MusicNowPlaying' -or $ids['Home'] -notcontains 'MusicNowPlaying' -or @('GameLibraryList','GameDetailTitle','GameDetailArtwork','GameDetailDescription','GameDetailDetails','GameDetailActions','GameTrailer','GameScreenshots','HowLongToBeatTimes','SteamNews' | Where-Object { $_ -notin $ids['Game details'] }).Count) { throw "Game details is incomplete or has music: $($ids['Game details'] -join ',')" }
    if($Shots) { $answers.Interests = 19; $made = @($starters::CreateFromAnswers($answers,$settings,$plugin.Id) | Where-Object Key -eq 'guide-pages')[0]; $task = Invoke-Member $guideView 'ApplyAsync' @($made.psobject.BaseObject,$true); Wait-Until { $task.IsCompleted } 'pages for the pictures'; Invoke-Member $guideView 'Close' @() | Out-Null
        foreach($name in @('Library','Statistics') + $extensionPages.Split(',') + 'Home') { $page = @($vm.Pages | Where-Object Name -eq $name)[-1]; $task = $vm.SwitchPageAsync($page); Wait-Until { $task.IsCompleted } "page $name"; Pump-For 600; Save-Shot "14-$name" } ; return }
    # Every subset of the widgets, with and without statistics, is complete and valid.
    $answers.Providers = [LandingPage.Models.GuideProvider[]]@(); $count = 0
    foreach($mask in 0..127) { $answers.Extensions = $mask; $answers.Interests = 1 + 16 * ($mask % 2)
        foreach($template in $starters::CreateFromAnswers($answers,$settings,$plugin.Id)) { [LandingPage.Models.DashboardProfiles]::Validate($template.Profile); $count++
            if(@($template.Profile.Snapshot.Pages | Where-Object Name -eq 'More').Count) { throw 'No page is called More' }
            $have = @($template.Profile.Snapshot.Pages | ForEach-Object { $_.Layout.Enumerate() } | Where-Object ViewProperties | ForEach-Object { $_.ViewProperties.ViewId } | Where-Object { $_ -in 'GameTrailer','GameScreenshots','HowLongToBeatTimes','SteamNews','WeeklyActivity','PlayniteWrapped','MusicNowPlaying' } | Select-Object -Unique).Count
            $want = @(1,2,4,8,16,32,64 | Where-Object { $mask -band $_ }).Count
            if($have -ne $want) { throw "$($template.Key) shows $have of $want extension widgets ($mask)" } } }
    $vm.RefreshStarterProfiles(); $ready = @($vm.CompleteDashboards | Where-Object Key -eq 'extensions')
    if($ready.Count -ne 1 -or (@($ready[0].Profile.Snapshot.Pages | ForEach-Object Name) -join ',') -ne "Home,$extensionPages") { throw 'The installed extensions must have a ready-made dashboard' }
    [LandingPage.Models.DashboardProfiles]::Validate($ready[0].Profile)
    # Parts the installed version does not offer are left out, with the pages that would be empty.
    $parts.Clear(); $vm.RefreshStarterProfiles(); $ready = @($vm.CompleteDashboards | Where-Object Key -eq 'extensions')[0]
    if(@($ready.Profile.Snapshot.Pages | Where-Object Name -eq 'Game achievements').Count -or @($ready.Profile.Snapshot.Pages | ForEach-Object { $_.Layout.Enumerate() } | Where-Object { $_.ViewProperties.ViewId -eq 'ExtensionElement' }).Count) { throw 'Missing extension parts must not be placed' }
    "PASS: installed extensions are found and offered, $count dashboards show exactly the chosen ones, and extensions with their own widgets get a page."

    # ---- the sidebar ----
    $chrome = Get-Setting $settings 'PlayniteChrome'; $chrome.HideTopBar = $true; $chrome.SidebarButtons.Add([LandingPage.Settings.SidebarButtonRule]@{ Title = 'Library'; Hidden = $true })
    if($vm.GetType().GetProperty('HasCustomSidebar',$flags).GetValue($vm)) { throw 'Hidden buttons and the top bar are not sidebar answers' }
    Step-To 'Look'; $guide.Questions[2].Options[1].IsSelected = $true; $look = $guide.Questions[2].Options[1].Theme; Step-To 'Sidebar'
    $asked = $guide.Questions
    $sample = $guideView.FindName('SamplePreview'); function Get-Area($name) { $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle); $sample.GetType().GetProperty($name,$flags).GetValue($sample) }
    # The sample follows every answer: the side, the group of buttons and Playnite's menu button.
    foreach($side in @(1,'Left'),@(2,'Right'),@(3,'Top'),@(4,'Bottom')) {
        $asked[0].Options[$side[0]].IsSelected = $true; $bar = Get-Area 'SidebarArea'
        $ok = switch($side[1]) { 'Left' { $bar.X -eq 0 -and $bar.Height -gt $bar.Width } 'Right' { $bar.Right -eq $sample.ActualWidth -and $bar.Height -gt $bar.Width } 'Top' { $bar.Y -eq 0 -and $bar.Width -gt $bar.Height } 'Bottom' { $bar.Bottom -eq $sample.ActualHeight -and $bar.Width -gt $bar.Height } }
        if(!$sample.IsVisible -or !$ok) { throw "The sample does not show the sidebar on the $($side[1]): $bar" }
    }
    $asked[1].Options[2].IsSelected = $true; $spots = foreach($i in 1..5) { $asked[2].Options[$i].IsSelected = $true; (Get-Area 'MenuButtonArea').X }
    foreach($i in 1..4) { if($spots[$i] -le $spots[$i-1]) { throw "Playnite's menu button does not move in the sample: $spots" } }
    $asked[2].Options[3].IsSelected = $true; $middle = (Get-Area 'MenuButtonArea').X; $asked[1].Options[3].IsSelected = $true; if((Get-Area 'MenuButtonArea').X -le $middle) { throw 'The buttons do not move to the end in the sample' }
    $asked[1].Options[2].IsSelected = $true; $asked[3].Options[1].IsSelected = $true; $asked[4].Options[1].IsSelected = $true; foreach($option in $asked[5].Options) { $option.IsSelected = $true }
    Save-Shot '9-sidebar'
    $guide.Next(); Pump-For 150
    if(!$guide.ChangesSettings -or !$guideView.FindName('SettingsOnlyButton').IsVisible) { throw 'The results must offer to change only the settings' }
    if(![object]::ReferenceEquals((Get-Setting $settings 'PlayniteChrome'),$chrome)) { throw 'Answering must not change the sidebar yet' }
    Save-Shot '10-results-sidebar'
    $pagesBefore = @($vm.Pages | ForEach-Object Id) -join ','
    Invoke-Member $guideView 'ApplySettingsOnly' @() | Out-Null; $made = Get-Setting $settings 'PlayniteChrome'
    if(!$guide.IsFinished -or (@($vm.Pages | ForEach-Object Id) -join ',') -ne $pagesBefore) { throw 'Changing only the sidebar must keep the dashboard' }
    if($made.SidebarPosition -ne 'Bottom' -or $made.SidebarStyle -ne 'GlassDock' -or $made.SidebarMode -ne 'AutoHide' -or !$made.ApplyEverywhere -or $made.SidebarHoverEffect -ne 'Dock' -or $made.SidebarButtonsAlignment -ne 'Center' -or $made.SidebarLogoPosition -ne 'Center' -or $made.SidebarIconGlow -ne 'OnHover' -or $made.DockButtonSize -ne 56 -or !$made.UseSidebarColor -or $made.SidebarColor -ne '#000000' -or $made.SidebarColorOpacity -ne .4) { throw 'The sidebar does not follow the answers' }
    if(!$made.HideTopBar -or @($made.SidebarButtons | Where-Object { $_.Title -eq 'Library' -and $_.Hidden }).Count -ne 1) { throw 'The top bar and the hidden buttons must stay' }
    Pump-For 100; if(!$guide.CanUndoSettings -or !$guideView.FindName('UndoSettingsButton').IsVisible) { throw 'The old sidebar must be one click away' }
    Save-Shot '11-finished-sidebar'
    Invoke-Member $guide 'UndoSettings' @() | Out-Null
    if(![object]::ReferenceEquals((Get-Setting $settings 'PlayniteChrome'),$chrome) -or $guide.CanUndoSettings) { throw 'Put my old sidebar back did not' }
    # A sidebar the user already changed is kept unless another place is picked.
    $chrome.SidebarPosition = 'Right'; $view.ShowWelcomeGuide($false); Wait-Until { (Get-Guide).IsWelcome } 'the guide with a changed sidebar'
    $guide = Get-Guide; $guide.Start(); $guide.Next(); foreach($option in $guide.Questions[0].Options) { $option.IsSelected = $option.Title -eq 'Other extension' }
    foreach($i in 1..5) { $guide.Next() }
    if($guide.Step -ne 'Sidebar' -or !$guide.Questions[0].Options[0].IsSelected -or $guide.Questions[0].Options.Count -ne 6 -or $guide.Questions[1].IsShown -or !$guide.Questions[2].IsShown -or $guide.Answers.Sidebar) { throw 'A changed sidebar must be kept by default, with only Playnite''s menu button to ask about' }
    # Only the menu button: the sidebar and StartPage's own button stay, and undo brings it back.
    Set-Setting $settings 'MoveToTopOfList' $true; $guide.Questions[2].Options[5].IsSelected = $true; $guide.Next(); Invoke-Member $guideView 'ApplySettingsOnly' @() | Out-Null; $made = Get-Setting $settings 'PlayniteChrome'
    if($made.SidebarPosition -ne 'Right' -or $made.SidebarLogoPosition -ne 'End' -or !(Get-Setting $settings 'MoveToTopOfList')) { throw 'Moving only the menu button failed' }
    Invoke-Member $guide 'UndoSettings' @() | Out-Null; if(![object]::ReferenceEquals((Get-Setting $settings 'PlayniteChrome'),$chrome) -or $chrome.SidebarLogoPosition -ne 'Start') { throw 'The menu button was not put back' }
    # Another place for the sidebar keeps a menu button the user moved before.
    $chrome.SidebarLogoPosition = 'AfterButtons'; $guide.Start(); Step-To 'Sidebar'; $guide.Questions[2].Options[0].IsSelected = $true; $guide.Questions[0].Options[1].IsSelected = $true
    if($vm.GetType().GetMethod('GuideChrome',$flags).Invoke($vm,@($guide.Answers.psobject.BaseObject)).SidebarLogoPosition -ne 'AfterButtons') { throw 'Where it is now must keep the menu button' }
    $chrome.SidebarLogoPosition = 'Start'; Set-Setting $settings 'MoveToTopOfList' $false
    $guide.Questions[0].Options[1].IsSelected = $true; if(!$guide.Questions[1].IsShown -or $guide.Answers.Sidebar.Placement -ne 'Playnite') { throw 'Another place must ask how it looks' }
    # A layout applies the sidebar too, and "Always" wins over a fullscreen layout's own auto-hide.
    $guide.Next(); $browser = @($starters::CreateLaunchers($settings,$plugin.Id) | Where-Object { @($_.Profile.Snapshot.Pages | Where-Object AutoHideSidebar).Count })[0]
    if(!$browser) { throw 'No layout with an auto-hidden sidebar left to test' }
    $task = Invoke-Member $guideView 'ApplyAsync' @($browser.psobject.BaseObject,$false); Wait-Until { $task.IsCompleted } 'a layout with the sidebar'
    if(!$guide.IsFinished -or (Get-Setting $settings 'PlayniteChrome').SidebarPosition -ne 'Playnite' -or @($vm.Pages | Where-Object AutoHideSidebar).Count -or !$guide.CanUndoSettings) { throw "The layout did not bring the sidebar: $($guide.Status)" }
    # Widgets that exist only once are not added twice.
    $made = $starters::CreateFromAnswers($guide.Answers,$settings,$plugin.Id)[0]
    foreach($i in 1..2) { $task = Invoke-Member $guideView 'ApplyAsync' @($made.psobject.BaseObject,$true); Wait-Until { $task.IsCompleted } 'adding extension pages'; if(!$guide.IsFinished) { throw "Adding failed: $($guide.Status)" } }
    if(@($vm.Pages | ForEach-Object { $_.Layout.Enumerate() } | Where-Object { $_.ViewProperties -and $_.ViewProperties.ViewId -eq 'One' }).Count -ne 1) { throw 'A widget that can exist only once was added twice' }
    if(@($vm.Pages | Where-Object { $_.StarterKey -like 'guide-*' -and $_.UseGlobalBackground }).Count) { throw 'Added pages must not take over the shared background' }

    # ---- the extension settings ----
    # An existing dashboard with nothing answered differently changes nothing. A preset the user saved is one of the page changes.
    $mine = [LandingPage.Models.DashboardTransitionPreset]::new(); $mine.Name = 'My swoosh'; $mine.DurationMs = 310; (Get-Setting $settings 'DashboardTransitionPresets').Add($mine)
    $introBefore = Get-Setting $settings 'StartupIntro'
    $view.ShowWelcomeGuide($false); Wait-Until { (Get-Guide).IsWelcome } 'the guide for the settings'
    $guide = Get-Guide; $guide.Start(); Step-To 'Results'; if(!$guide.IsResults -or $guide.ChangesSettings) { throw "Everything kept must change no setting ($($guide.Step))" }
    foreach($i in 1..2) { $guide.Back() }; if($guide.Step -ne 'Settings') { throw 'Back from the results' }
    $asked = $guide.Questions; $asked[0].Options[1].IsSelected = $true; foreach($option in $asked[1].Options) { $option.IsSelected = $true }
    $guide.Back(); $motion = $guide.Questions
    foreach($pair in @(0,'The StartPage logo'),@(1,'Cascade'),@(2,'Slide and fade')) { $motion[$pair[0]].Options | Where-Object Title -eq $pair[1] | ForEach-Object { $_.IsSelected = $true } }
    $guide.Back(); $image = Join-Path $tempRoot 'guide background.png'; [IO.File]::WriteAllBytes($image,[Convert]::FromBase64String('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg=='))
    $asked = $guide.Questions; @($asked[0].Options | Where-Object { $_.Value -eq 'Artwork' })[0].IsSelected = $true; $script:picked = $image; $asked[1].Options[3].IsSelected = $true
    if($asked[1].Options[3].Text -notlike 'guide background.png*') { throw 'The chosen file is not shown' }
    Save-Shot '12-look-file'
    Step-To 'Motion'
    $names = 'BlurAmount','BackgroundImagePath','EnableGlobalBackground','EnableStartupOverride','StartPage','MoveToTopOfList','ShowBackgroundOutsideStartPage','DashboardTransition','EnableNotifications','DashboardRespectWindowsAnimations'
    $before = @{}; foreach($name in $names) { $before[$name] = Get-Setting $settings $name }; $flagsBefore = @($vm.Pages | ForEach-Object UseGlobalBackground) -join ','; $own = $vm.SelectedPage.Background
    $pagesBefore = @($vm.Pages | ForEach-Object Id) -join ','
    Invoke-Member $guideView 'ApplySettingsOnly' @() | Out-Null
    if(!$guide.IsFinished -or (@($vm.Pages | ForEach-Object Id) -join ',') -ne $pagesBefore) { throw "Changing only the settings failed: $($guide.Status)" }
    $shared = Get-Setting $settings 'GlobalDashboardBackground'
    if(!(Get-Setting $settings 'EnableGlobalBackground') -or (Get-Setting $settings 'BackgroundImagePath') -ne $image -or $shared.ImagePath -ne $image -or $shared.Blur -ne 4 -or @($vm.Pages | Where-Object { !$_.UseGlobalBackground }).Count) { throw 'The background answer is not the shared background of the extension settings' }
    if(!(Get-Setting $settings 'EnableStartupOverride') -or (Get-Setting $settings 'StartPage') -ne 'Start Page' -or !(Get-Setting $settings 'ShowBackgroundOutsideStartPage') -or !(Get-Setting $settings 'EnableNotifications')) { throw 'Startup, notifications and background switches do not follow the answers' }
    if(![Windows.SystemParameters]::ClientAreaAnimation -and (Get-Setting $settings 'DashboardRespectWindowsAnimations')) { throw 'Animate anyway did not reach the extension settings' }
    if((Get-Setting $settings 'DashboardTransition') -ne 'SlideFade' -or (Get-Setting $settings 'StartupAnimation').Effect -ne 'Cascade' -or (Get-Setting $settings 'GameFollow').Mode -ne 'Selected') { throw 'Animations and followed game do not follow the answers' }
    $made = Get-Setting $settings 'StartupIntro'; if(!$made.Enabled -or $made.MediaPath -notlike '*startpage-intro.mp4' -or $made.Length -ne 'UntilDashboardLoaded' -or $made.MinimumMs -ne 4200 -or $made.AfterEnd -ne 'RepeatEnd') { throw 'The logo intro is not set up like in the extension settings' }
    Invoke-Member $guide 'UndoSettings' @() | Out-Null
    if(![object]::ReferenceEquals((Get-Setting $settings 'StartupIntro'),$introBefore) -or (Get-Setting $settings 'StartupAnimation').Effect -ne 'None') { throw 'The intro or startup animation was not put back' }
    foreach($name in $names) { if((Get-Setting $settings $name) -ne $before[$name]) { throw "$name was not put back: $(Get-Setting $settings $name) instead of $($before[$name])" } }
    if((@($vm.Pages | ForEach-Object UseGlobalBackground) -join ',') -ne $flagsBefore -or (Get-Setting $settings 'GameFollow').Mode -ne 'HoveredOrSelected') { throw 'The pages or followed game were not put back' }
    # A generated dashboard brings the background as the shared one, and its pages use the chosen page change.
    $guide.Start(); Step-To 'Results'; $task = Invoke-Member $guideView 'ApplyAsync' @($guide.Suggestions[0].psobject.BaseObject,$false); Wait-Until { $task.IsCompleted } 'a dashboard with settings'
    if(!$guide.IsFinished -or (Get-Setting $settings 'GlobalDashboardBackground').ImagePath -ne $image -or !(Get-Setting $settings 'EnableGlobalBackground') -or @($vm.Pages | Where-Object { !$_.UseGlobalBackground -or $_.UseOwnTransition }).Count -or (Get-Setting $settings 'DashboardTransition') -ne 'SlideFade' -or !(Get-Setting $settings 'ShowBackgroundOutsideStartPage')) { throw "The dashboard did not bring its settings: $($guide.Status)" }
    # Own files and saved presets, and what is already tuned stays.
    $answers = [LandingPage.Models.GuideSettings]::new(); $answers.Follow = (Get-Setting $settings 'GameFollow').Mode; $answers.Toggles = [LandingPage.Models.GuideSettings]::CurrentToggles($settings)
    if($answers.Changes($settings)) { throw 'Keeping everything must change nothing' }
    $answers.Intro = 'File'; $answers.IntroFile = $image; $clip = [LandingPage.Models.GuideClip]::new(); $clip.File = $image; $answers.Clip = $clip
    $restore = $answers.Apply($settings); $made = Get-Setting $settings 'StartupIntro'; $media = Get-Setting $settings 'DashboardTransitionMedia'
    if(!$made.Enabled -or $made.MediaPath -ne $image -or $made.Length -ne 'UntilMediaEnds' -or $made.AfterEnd -ne 'HoldLastFrame' -or !$media.Enabled -or $media.MediaPath -ne $image) { throw 'The own intro and transition files were not set' }
    if($answers.Changes($settings)) { throw 'The same answers twice must change nothing' }
    $made.FadeInMs = 900; $media.FadeMs = 700; if($answers.CreateIntro($settings).FadeInMs -ne 900 -or $answers.CreateTransition($settings).Media.FadeMs -ne 700) { throw 'A file that is already set up must keep its options' }
    $change = [LandingPage.Models.GuideTransition]::new(); $change.Preset = $mine; $answers.Transition = $change; $answers.Clip = [LandingPage.Models.GuideClip]::new(); $next = $answers.CreateTransition($settings)
    if($next.Transition -ne 'Custom' -or $next.Custom.Name -ne 'My swoosh' -or [object]::ReferenceEquals($next.Custom,$mine) -or $next.Media.Enabled) { throw 'A saved transition was not used as a copy' }
    $answers.Intro = 'None'; if($answers.CreateIntro($settings).Enabled) { throw 'Nothing must turn the intro off' }
    $restore.Invoke(); if((Get-Setting $settings 'DashboardTransitionMedia').Enabled) { throw 'The transition file was not put back' }
    $view.ShowWelcomeGuide($false); Wait-Until { (Get-Guide).IsWelcome } 'the guide with a saved transition'; $guide = Get-Guide; $guide.Start(); Step-To 'Motion'
    if($guide.Step -ne 'Motion' -or !@($guide.Questions[2].Options | Where-Object Title -eq 'My swoosh').Count) { throw 'Saved transitions must be offered' }
    $script:picked = $image; $own = $guide.Questions[3].Options | Select-Object -Last 1; $own.IsSelected = $true; if($own.Text -notlike 'guide background.png*' -or $guide.Answers.Settings.Clip.File -ne $image) { throw 'The own transition file is not used' }
    Pump-For 300; Save-Shot '13-own-transition'
    $sample = [LandingPage.Models.GuideTransition]::GentleSlide(); $shipped = [LandingPage.Models.TransitionPresets]::Import([IO.File]::ReadAllText((Join-Path $root 'docs/transition-presets/gentle-slide.json')))
    if([LandingPage.Models.TransitionPresets]::Export($sample) -ne [LandingPage.Models.TransitionPresets]::Export($shipped)) { throw 'Gentle slide differs from the shared example' }
    'PASS: background, intro, animations, page change, followed game, startup and notifications become the extension settings, alone or with a dashboard, start from the current values and can be undone.'

    # ---- the button in the extension settings ----
    $settingsType = [LandingPage.LandingPageSettingsView]; $ask = $settingsType.GetField('AskBeforeGuide',[Reflection.BindingFlags]'NonPublic,Static')
    $script:asked = 0; $script:answer = [Windows.MessageBoxResult]::Cancel
    $ask.SetValue($null,[Func[string,Windows.MessageBoxButton,Windows.MessageBoxResult]]{ param($text,$buttons) $script:asked++; $script:answer })
    foreach($type in @([Windows.Controls.TabControl],[Windows.Controls.TabItem],[Windows.Controls.RadioButton],[Windows.Controls.Slider])) { if(!$app.Resources.Contains($type)) { $app.Resources.Add($type,[Windows.Style]::new($type)) } }
    # What BeginEdit does; the fixture's serializer cannot clone.
    $settingsModel.GetType().GetProperty('editingClone',$flags).SetValue($settingsModel,[LandingPage.LandingPageSettings]::new()); $settingsModel.GetType().GetField('editingSnapshot',$flags).SetValue($settingsModel,[Newtonsoft.Json.JsonConvert]::SerializeObject($settings))
    $editor = [LandingPage.LandingPageSettingsView]::new(); $editor.DataContext = $settingsModel
    $editorWindow = [Windows.Window]::new(); $editorWindow.Width = 900; $editorWindow.Height = 600; $editorWindow.ShowInTaskbar = $false; $editorWindow.Content = $editor; $editorWindow.Show(); Pump-For 150
    $run = $editor.FindName('RunGuideButton'); if(!$run.IsVisible) { throw 'Run the welcome guide must be visible on every settings page' }
    $click = [Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent)
    $snap = Get-Setting $settings 'EditModeSnap'; Set-Setting $settings 'EditModeSnap' ([double]33); $run.RaiseEvent($click); if($script:asked -ne 1 -or !$editorWindow.IsVisible) { throw 'Unsaved settings must be asked about, and Cancel must stay' }
    Set-Setting $settings 'EditModeSnap' ([double]$snap)
    $run.RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent)); Pump-For 50
    if($script:asked -ne 1 -or $editorWindow.IsVisible) { throw 'Without unsaved settings the guide must open right away' }
    $settingsModel.CancelEdit()
    'PASS: the settings window has a guide button on every page that asks only when settings are not saved.'
    # And a reset brings the default sidebar back.
    $view.ShowWelcomeGuide($true); Wait-Until { (Get-Guide).IsReset } 'the last reset'; $task = Invoke-Member $guideView 'ResetAsync' @(); Wait-Until { $task.IsCompleted } 'the last reset to finish'
    if($vm.GetType().GetProperty('HasCustomSidebar',$flags).GetValue($vm) -or (Get-Setting $settings 'PlayniteChrome').HideTopBar) { throw 'The reset must restore the sidebar and top bar' }
    $plugin.AllAvailableViews = $oldViews; $catalog::RegisteredElements = $oldElements
    'PASS: the sidebar question keeps a changed sidebar by default, applies place, look and extras with a layout or alone, leaves the buttons and top bar alone and can be undone.'
'@
Invoke-Expression ($prefix + "`n" + $body + "`n" + $cleanup)
