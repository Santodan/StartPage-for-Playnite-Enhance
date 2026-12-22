# Run -STA. Step 25.11: Playnite's sidebar and caption strip (Utils.PlayniteChrome + Settings.PlayniteChromeSettings).
# A window shaped like Playnite's (DockPanel with PART_Sidebar and PART_ContentView, caption buttons, a view model with
# SidebarItems) is changed and every value must come back exactly as the theme had it.
# Runner only (run-tests.ps1): keep this test's windows behind your work, see tests/TestWindows.ps1.
if ($env:STARTPAGE_TEST_WINDOWS) { . $env:STARTPAGE_TEST_WINDOWS }
$ErrorActionPreference = 'Stop'
$build = Join-Path (Split-Path $PSScriptRoot -Parent) 'source/StartPage/bin/Release'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
foreach ($name in @('Newtonsoft.Json','Playnite.SDK','StartPage.SDK','StartPage.SDK.Async','felixkmh.PlayniteCommon','Gu.Wpf.NumericInput','StartPagePlugin')) { [void][Reflection.Assembly]::LoadFrom((Join-Path $build ($name + '.dll'))) }
Add-Type -ReferencedAssemblies (Join-Path $build 'Playnite.SDK.dll'),'System.dll' -TypeDefinition @'
using System.Collections.ObjectModel;
public class ChromeTestWrapper { public string Title { get; set; } public bool Selected { get; set; } public Playnite.SDK.Plugins.SidebarItem SideItem { get; set; } }
public class ChromeExitModel { public int Exits; public System.Windows.Input.ICommand ShutdownCommand { get { return new ChromeExitCommand(this); } } }
public class ChromeExitCommand : System.Windows.Input.ICommand { private readonly ChromeExitModel model; public ChromeExitCommand(ChromeExitModel model) { this.model = model; } public event System.EventHandler CanExecuteChanged { add { } remove { } } public bool CanExecute(object parameter) { return true; } public void Execute(object parameter) { model.Exits++; } }
public class ChromeTestModel { private readonly ObservableCollection<object> items = new ObservableCollection<object>(); public ObservableCollection<object> SidebarItems { get { return items; } } }
'@
function Pump($milliseconds = 30) {
    $until = [datetime]::UtcNow.AddMilliseconds($milliseconds)
    do { $frame = [Windows.Threading.DispatcherFrame]::new(); [void][Windows.Threading.Dispatcher]::CurrentDispatcher.BeginInvoke([Windows.Threading.DispatcherPriority]::Background,[Action]{ $frame.Continue = $false }); [Windows.Threading.Dispatcher]::PushFrame($frame); Start-Sleep -Milliseconds 5 } while ([datetime]::UtcNow -lt $until)
}
$C = [LandingPage.Utils.PlayniteChrome]
$unset = [Windows.DependencyProperty]::UnsetValue
$window = [Windows.Window]::new(); $window.Width = 800; $window.Height = 500; $window.Left = -3000; $window.ShowActivated = $false
try {
    # ---------------------------------------------------------------- settings: defaults, older configs, round-trip
    $json = [Newtonsoft.Json.JsonConvert]; $settingsType = [LandingPage.LandingPageSettings]
    $loaded = $json::DeserializeObject('{}',$settingsType)
    $old = @{ PlayniteChrome = $settingsType.GetProperty('PlayniteChrome').GetValue($loaded); Shortcuts = $settingsType.GetProperty('Shortcuts').GetValue($loaded) }
    if ($null -eq $old.PlayniteChrome -or $old.PlayniteChrome.SidebarMode -ne 'Visible' -or $old.PlayniteChrome.CaptionButtons -ne 'Visible' -or $old.PlayniteChrome.SidebarButtons.Count -ne 0 -or $old.PlayniteChrome.ApplyEverywhere) { throw 'Older settings should load with the sidebar and top bar unchanged' }
    if ($old.Shortcuts.ToggleSidebar -ne 'Ctrl+B') { throw "The Playnite sidebar shortcut should default to Ctrl+B ($($old.Shortcuts.ToggleSidebar))" }
    $chrome = [LandingPage.Settings.PlayniteChromeSettings]::new()
    $chrome.SidebarMode = 'AutoHide'; $chrome.SidebarScale = 1.25; $chrome.CaptionButtons = 'Faded'; $chrome.HideWindowTitle = $true; $chrome.UseSidebarColor = $true; $chrome.SidebarColor = '#336699'
    $rule = [LandingPage.Settings.SidebarButtonRule]::new(); $rule.Title = 'Library'; $rule.Hidden = $true; $chrome.SidebarButtons.Add($rule)
    $text = $json::SerializeObject($chrome); $back = $json::DeserializeObject($text,[LandingPage.Settings.PlayniteChromeSettings])
    if ($back.SidebarMode -ne 'AutoHide' -or $back.SidebarScale -ne 1.25 -or $back.CaptionButtons -ne 'Faded' -or !$back.HideWindowTitle -or $back.SidebarColor -ne '#336699' -or $back.SidebarButtons.Count -ne 1 -or !$back.SidebarButtons[0].Hidden) { throw "The settings did not round-trip: $text" }
    if ($text -match '"Status"|"Missing"|"CanHide"') { throw "Runtime-only members were saved: $text" }
    $changes = 0; $back.add_Changed({ $script:changes++ }); $back.SidebarButtons[0].Hidden = $false; $back.MoveButton($back.SidebarButtons[0],1); $back.SidebarOpacity = .5
    if ($changes -lt 2) { throw "Changes of a button rule or a property were not reported ($changes)" }
    $back.Reset(); if ($back.SidebarMode -ne 'Visible' -or $back.SidebarButtons.Count -ne 0 -or $back.SidebarOpacity -ne 1) { throw 'Reset did not go back to the defaults' }
    'PASS: sidebar and top bar settings load unchanged from older configs, round-trip without runtime members, report changes and reset; the sidebar shortcut defaults to Ctrl+B.'

    # ---------------------------------------------------------------- a window shaped like Playnite's
    $root = [Windows.Controls.Grid]::new()
    $dock = [Windows.Controls.DockPanel]::new()
    $template = [Windows.Markup.XamlReader]::Parse('<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="Control"><Border x:Name="BorderContentHolder" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" Background="Navy" Margin="{TemplateBinding Padding}"><DockPanel><Border x:Name="PART_ElemMainMenu" Width="60" Height="44" DockPanel.Dock="Top" Background="Gray"/><ScrollViewer x:Name="ScrollSidebarItems" VerticalScrollBarVisibility="Hidden" HorizontalScrollBarVisibility="Auto" CanContentScroll="True"><StackPanel x:Name="PART_PanelSideBarItems"/></ScrollViewer></DockPanel></Border></ControlTemplate>')
    $sidebar = [Windows.Controls.Control]::new(); $sidebar.Name = 'PART_Sidebar'; $sidebar.Template = $template
    [Windows.Controls.DockPanel]::SetDock($sidebar,'Left')
    $content = [Windows.Controls.ContentControl]::new(); $content.Name = 'PART_ContentView'
    [void]$dock.Children.Add($sidebar); [void]$dock.Children.Add($content); [void]$root.Children.Add($dock)
    # The caption strip as the themes build it: a DockPanel with the title on the left and the button row on the right.
    $bar = [Windows.Controls.DockPanel]::new(); $bar.LastChildFill = $false; $bar.VerticalAlignment = 'Top'
    $caption = [Windows.Controls.StackPanel]::new(); $caption.Orientation = 'Horizontal'; [Windows.Controls.DockPanel]::SetDock($caption,'Right')
    # The theme: sidebar buttons get an implicit style, window buttons a {DynamicResource} style (as Playnite's themes do).
    $window.Resources.Add([Windows.Controls.Button],[Windows.Markup.XamlReader]::Parse('<Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="Button"><Setter Property="Foreground" Value="Navy"/></Style>'))
    $window.Resources.Add('CaptionStyle',[Windows.Markup.XamlReader]::Parse('<Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="Button"><Setter Property="Foreground" Value="Green"/></Style>'))
    $captionButtons = foreach ($name in 'PART_ButtonMinimize','PART_ButtonMaximize','PART_ButtonClose') { $b = [Windows.Controls.Button]::new(); $b.Name = $name; $b.Width = 30; $b.Height = 24; $b.SetResourceReference([Windows.FrameworkElement]::StyleProperty,'CaptionStyle'); [void]$caption.Children.Add($b); $b }
    $title = [Windows.Controls.TextBlock]::new(); $title.Name = 'PART_TextTitle'; $title.Text = 'Playnite'; [Windows.Controls.DockPanel]::SetDock($title,'Left')
    [void]$bar.Children.Add($title); [void]$bar.Children.Add($caption); [void]$root.Children.Add($bar)
    $model = [ChromeTestModel]::new()
    $items = @{}
    foreach ($name in 'Library','Start Page','Achievements') { $sdk = [Runtime.Serialization.FormatterServices]::GetUninitializedObject([Playnite.SDK.Plugins.SidebarItem]); # its constructor needs a running Playnite
         $sdk.Title = $name; $sdk.Visible = $true; $wrapper = [ChromeTestWrapper]::new(); $wrapper.Title = $name; $wrapper.SideItem = $sdk; $model.SidebarItems.Add($wrapper); $items[$name] = $wrapper }
    $window.DataContext = $model; $window.Content = $root; $window.Show(); Pump 80
    $fullWidth = $dock.ActualWidth; $contentWidth = $content.ActualWidth
    if ([Math]::Abs($contentWidth - ($fullWidth - 60)) -gt 1) { throw "Test setup: the sidebar does not take its 60 px ($contentWidth of $fullWidth)" }

    $settings = [LandingPage.Settings.PlayniteChromeSettings]::new()
    $C::Apply($window,$settings,$true); Pump 20
    if ($C::ChangedValueCount -ne 0 -or $C::HiddenButtonCount -ne 0) { throw "The defaults changed $($C::ChangedValueCount) values" }
    if ($settings.Status -notmatch 'docked Left' -or $settings.Status -notmatch 'Window buttons: 3' -or $settings.Status -notmatch 'Sidebar buttons: 3') { throw "Unexpected status: $($settings.Status)" }

    $page = [LandingPage.Models.DashboardPage]::new()
    $page.HideCaption = $page.AutoHideSidebar = $true
    $C::ApplyPage($window,$settings,$true,$page); Pump 60
    if (!$C::TopBarHidden -or $sidebar.IsEnabled -or $settings.HideTopBar -or $settings.SidebarMode -ne 'Visible') { throw 'Page chrome override leaked or failed' }
    $C::ApplyPage($window,$settings,$false,$page); Pump 60
    if ($C::TopBarHidden -or !$sidebar.IsEnabled) { throw 'Leaving the dashboard failed to restore page chrome' }

    # ---------------------------------------------------------------- auto-hide and hidden
    $settings.SidebarMode = 'AutoHide'; $C::Apply($window,$settings,$true); Pump 60
    if ([Math]::Abs($content.ActualWidth - $fullWidth) -gt 1) { throw "Auto-hide should give the content the whole width ($($content.ActualWidth) of $fullWidth)" }
    if ($sidebar.RenderTransform.X -gt -59 -or $sidebar.IsHitTestVisible -or $C::IsSidebarRevealed) { throw "The sidebar should start hidden past the edge (X = $($sidebar.RenderTransform.X))" }
    $border = [Windows.Media.VisualTreeHelper]::GetChild($sidebar,0)
    if ($sidebar.IsEnabled) { throw 'The hidden sidebar can still receive keyboard focus' }
    if (!$C::ToggleSidebar() -or !$C::IsSidebarRevealed -or !$sidebar.IsHitTestVisible -or !$sidebar.IsEnabled) { throw 'The shortcut did not restore sidebar input' }
    Pump 300; if ([Math]::Abs($sidebar.RenderTransform.X) -gt 1) { throw "The shown sidebar did not slide in (X = $($sidebar.RenderTransform.X))" }
    if ([Math]::Abs($content.ActualWidth - $fullWidth) -gt 1) { throw 'The shown sidebar pushed the content instead of sliding over it' }
    [void]$C::ToggleSidebar(); Pump 300; if ($C::IsSidebarRevealed -or $sidebar.RenderTransform.X -gt -59 -or $sidebar.IsEnabled) { throw 'The shortcut did not hide the sidebar and suppress keyboard focus again' }
    # Step 25.12 (owner report): in the dashboard's Edit Mode the window edge does not bring the auto-hidden sidebar in.
    $edgeAllowed = $C.GetMethod('EdgeRevealAllowed',[Reflection.BindingFlags]'Static,NonPublic')
    $C::EditModeActive = [Func[bool]]{ $true }; if ($edgeAllowed.Invoke($null,@())) { throw 'The window edge brings the sidebar in during Edit Mode' }
    $C::EditModeActive = [Func[bool]]{ $false }; if (!$edgeAllowed.Invoke($null,@())) { throw 'The window edge no longer brings the auto-hidden sidebar in' }
    'PASS: the auto-hidden sidebar does not slide in from the window edge in Edit Mode, and does again afterwards.'
    $settings.SidebarMode = 'Visible'; Pump 20; $C::Apply($window,$settings,$true); Pump 60
    if ($sidebar.ReadLocalValue([Windows.FrameworkElement]::MarginProperty) -ne $unset -or $sidebar.ReadLocalValue([Windows.UIElement]::RenderTransformProperty) -ne $unset -or $sidebar.ReadLocalValue([Windows.UIElement]::IsHitTestVisibleProperty) -ne $unset -or $C::ChangedValueCount -ne 0) { throw 'Visible did not give the sidebar back without values of its own' }
    if ([Math]::Abs($content.ActualWidth - ($fullWidth - 60)) -gt 1) { throw 'The sidebar did not take its place again' }
    $settings.SidebarMode = 'Hidden'; $C::Apply($window,$settings,$true); Pump 40
    if (!$C::IsSidebarSliding) { throw 'Hidden should take the sidebar out like auto-hide' }
    'PASS: auto-hide and hidden give the content the whole width, the sidebar slides in over it and out again with the shortcut, and Visible gives it back without values of its own.'

    # ---------------------------------------------------------------- look: color, opacity (a binding), size; only while open
    $settings.SidebarMode = 'Visible'
    $source = [Windows.Controls.Slider]::new(); $source.Minimum = 0; $source.Maximum = 1; $source.Value = 1
    $binding = [Windows.Data.Binding]::new('Value'); $binding.Source = $source; [void]$sidebar.SetBinding([Windows.UIElement]::OpacityProperty,$binding)
    $settings.UseSidebarColor = $true; $settings.SidebarColor = '#FF0000'; $settings.SidebarColorOpacity = .5; $settings.SidebarOpacity = .4; $settings.SidebarScale = 1.5
    $C::Apply($window,$settings,$true); Pump 40
    $color = $border.Background.Color
    if ($color.R -ne 255 -or $color.G -ne 0 -or [Math]::Abs($color.A - 128) -gt 1) { throw "The own background color was not applied ($color)" }
    if ($sidebar.Opacity -ne .4 -or $sidebar.LayoutTransform.ScaleX -ne 1.5) { throw 'Sidebar opacity or size was not applied' }
    if ([Math]::Abs($content.ActualWidth - ($fullWidth - 90)) -gt 1) { throw "The bigger sidebar should take 90 px ($($content.ActualWidth))" }
    $C::Apply($window,$settings,$false); Pump 40
    if ($border.Background -ne [Windows.Media.Brushes]::Navy -or !([Windows.Data.BindingOperations]::IsDataBound($sidebar,[Windows.UIElement]::OpacityProperty)) -or $sidebar.Opacity -ne 1 -or $sidebar.ReadLocalValue([Windows.FrameworkElement]::LayoutTransformProperty) -ne $unset) { throw 'Leaving StartPage did not give the theme color, the bound opacity and the size back' }
    $settings.ApplyEverywhere = $true; $C::Apply($window,$settings,$false); Pump 20
    if ($sidebar.Opacity -ne .4) { throw 'Everywhere should apply the look outside StartPage too' }
    $settings.ApplyEverywhere = $false; $settings.UseSidebarColor = $false; $settings.SidebarOpacity = 1; $settings.SidebarScale = 1; $C::Apply($window,$settings,$true); Pump 20
    if ($C::ChangedValueCount -ne 0 -or !([Windows.Data.BindingOperations]::IsDataBound($sidebar,[Windows.UIElement]::OpacityProperty))) { throw 'Turning the look off left values behind' }
    # Icon colors: a style on top of the theme's (implicit for sidebar buttons, so rebuilt buttons get it too).
    $panel = $sidebar.Template.FindName('PART_PanelSideBarItems',$sidebar)
    $iconButtons = foreach ($wrapper in $model.SidebarItems) { $b = [Windows.Controls.Button]::new(); $b.DataContext = $wrapper; $b.Content = $wrapper.Title.Substring(0,1); $b.Width = 36; $b.Height = 36; [void]$panel.Children.Add($b); $b }
    $items['Library'].Selected = $true; Pump 20
    if ($iconButtons[0].Foreground.Color -ne [Windows.Media.Colors]::Navy) { throw 'Test setup: the theme color does not reach the sidebar buttons' }
    $settings.UseSidebarIconColors = $true; $settings.SidebarIconColor = '#102030'; $settings.SidebarIconSelectedColor = '#FF8000'; $C::Apply($window,$settings,$true); Pump 30
    if ($iconButtons[1].Foreground.Color.ToString() -ne '#FF102030' -or $iconButtons[0].Foreground.Color.ToString() -ne '#FFFF8000') { throw "Sidebar icon colors were not applied ($($iconButtons[1].Foreground) / selected $($iconButtons[0].Foreground))" }
    $late = [Windows.Controls.Button]::new(); $late.Width = 36; $late.DataContext = $items['Achievements']; [void]$panel.Children.Add($late); Pump 20
    if ($late.Foreground.Color.ToString() -ne '#FF102030') { throw 'A sidebar button built again by Playnite did not get the icon color' }
    $settings.UseSidebarIconColors = $false; $C::Apply($window,$settings,$true); Pump 30
    if ($iconButtons[1].Foreground.Color -ne [Windows.Media.Colors]::Navy -or $late.Foreground.Color -ne [Windows.Media.Colors]::Navy -or $sidebar.Resources.Count) { throw 'The theme icon colors did not come back' }
    # Step 25.11 (owner request): the background fades from the window edge toward the dashboard, like the shelves' info background.
    $settings.SidebarFade = $true; $settings.SidebarFadeLength = 0.3; $C::Apply($window,$settings,$true); Pump 30
    $fade = $border.Background
    if (!($fade -is [Windows.Media.LinearGradientBrush]) -or $fade.StartPoint.X -ne 0 -or $fade.EndPoint.X -ne 1 -or $fade.GradientStops[0].Color.ToString() -ne [Windows.Media.Colors]::Navy.ToString() -or [Math]::Abs($fade.GradientStops[1].Offset - 0.7) -gt .001 -or $fade.GradientStops[2].Color.A -ne 0) { throw "The theme's background was not faded toward the dashboard ($fade)" }
    $settings.UseSidebarColor = $true; $settings.SidebarColor = '#00FF00'; $settings.SidebarColorOpacity = 1; $C::Apply($window,$settings,$true); Pump 20
    if ($border.Background.GradientStops[0].Color.ToString() -ne '#FF00FF00') { throw 'The own color was not faded' }
    $settings.SidebarStyle = 'GlassDock'; $C::Apply($window,$settings,$true); Pump 30
    if (!($border.Background -is [Windows.Media.LinearGradientBrush]) -or $border.Background.GradientStops[2].Color.A -ne 0 -or $border.Background.StartPoint.X -ne 0) { throw 'The glass dock tint was not faded' }
    $settings.SidebarStyle = 'Theme'; $settings.UseSidebarColor = $false; $settings.SidebarFade = $false; $C::Apply($window,$settings,$true); Pump 30
    if ($border.Background -ne [Windows.Media.Brushes]::Navy) { throw "The theme's background did not come back after the fade" }
    'PASS: the sidebar color, opacity and size apply while StartPage is open (or everywhere) and the theme color, a bound opacity and the size come back exactly.'

    # ---------------------------------------------------------------- caption strip
    $settings.CaptionButtons = 'Faded'; $settings.CaptionButtonsOpacity = .3; $settings.HideWindowTitle = $true; $C::Apply($window,$settings,$true); Pump 20
    if (@($captionButtons | Where-Object { [Math]::Abs($_.Opacity - .3) -gt .001 }).Count -or $title.Visibility -ne 'Hidden') { throw 'Faded window buttons or the hidden title were not applied' }
    $settings.CaptionButtons = 'OnHover'; $C::Apply($window,$settings,$true); Pump 20
    if (@($captionButtons | Where-Object { $_.Opacity -ne 0 }).Count -or !$captionButtons[2].IsHitTestVisible) { throw 'Show-on-hover buttons should be invisible but still clickable' }
    $settings.CaptionButtons = 'Visible'; $settings.HideWindowTitle = $false; $C::Apply($window,$settings,$true); Pump 20
    if (@($captionButtons | Where-Object { $_.ReadLocalValue([Windows.UIElement]::OpacityProperty) -ne $unset }).Count -or $title.ReadLocalValue([Windows.UIElement]::VisibilityProperty) -ne $unset) { throw 'The window buttons or the title were not given back' }
    $settings.UseCaptionButtonColors = $true; $settings.CaptionButtonColor = '#AA0000'; $C::Apply($window,$settings,$true); Pump 20
    if ($captionButtons[2].Foreground.Color.ToString() -ne '#FFAA0000') { throw "Window button colors were not applied ($($captionButtons[2].Foreground))" }
    $settings.UseCaptionButtonColors = $false; $C::Apply($window,$settings,$true); Pump 20
    if ($captionButtons[2].Foreground.Color -ne [Windows.Media.Colors]::Green) { throw 'The theme window button color did not come back' }
    $window.Resources['CaptionStyle'] = [Windows.Markup.XamlReader]::Parse('<Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="Button"><Setter Property="Foreground" Value="Purple"/></Style>'); Pump 20
    if ($captionButtons[2].Foreground.Color -ne [Windows.Media.Colors]::Purple) { throw "The window buttons lost the theme's resource reference to their style" }
    'PASS: window buttons fade or show on hover (still clickable), the title hides, and both are given back; sidebar icon colors (normal, open view, buttons built again) and window button colors apply over the theme style and give it back, with its resource reference.'

    # ---------------------------------------------------------------- position, layout and button effects
    $logo = $sidebar.Template.FindName('PART_ElemMainMenu',$sidebar); $panel = $sidebar.Template.FindName('PART_PanelSideBarItems',$sidebar)
    $settings.SidebarPosition = 'Right'; $C::Apply($window,$settings,$true); Pump 60
    $right = $sidebar.TransformToAncestor($dock).TransformBounds([Windows.Rect]::new($sidebar.RenderSize))
    if ([Windows.Controls.DockPanel]::GetDock($sidebar) -ne 'Right' -or [Math]::Abs($right.Right - $dock.ActualWidth) -gt 1 -or [Math]::Abs($content.ActualWidth - ($fullWidth - 60)) -gt 1) { throw "The sidebar did not move to the right ($right)" }
    if ($sidebar.Padding.Top -lt 20) { throw 'A sidebar moved under the window buttons should leave room for them' }
    if ($settings.Status -notmatch 'docked Right \(moved from Left\)') { throw "The status does not say the sidebar moved: $($settings.Status)" }
    $settings.SidebarPosition = 'Top'; $C::Apply($window,$settings,$true); Pump 60
    if ($panel.Orientation -ne 'Horizontal' -or [Windows.Controls.DockPanel]::GetDock($logo) -ne 'Left' -or [Math]::Abs($content.ActualHeight - ($dock.ActualHeight - $sidebar.ActualHeight)) -gt 1 -or $sidebar.Padding.Right -lt 80) { throw "Top should turn the buttons into a row under the window buttons (orientation $($panel.Orientation), padding $($sidebar.Padding))" }
    $settings.SidebarLogoPosition = 'End'; $settings.SidebarButtonsAlignment = 'Center'; $C::Apply($window,$settings,$true); Pump 40
    if ([Windows.Controls.DockPanel]::GetDock($logo) -ne 'Right' -or $panel.HorizontalAlignment -ne 'Center') { throw 'Logo at the end or centered buttons were not applied' }
    $settings.SidebarButtonScale = 1.5; $settings.SidebarHoverZoom = 1.2; $settings.SidebarIconGlow = 'Always'; $settings.SidebarButtonSpacing = 10; $settings.SidebarIconOpacity = .6; $C::Apply($window,$settings,$true); Pump 40
    if ($iconButtons[1].LayoutTransform.ScaleX -ne 1.5 -or !$iconButtons[1].Effect -or $iconButtons[1].Margin.Left -ne 5 -or [Math]::Abs($iconButtons[1].Opacity - .6) -gt .001 -or $iconButtons[1].Foreground.Color -ne [Windows.Media.Colors]::Navy) { throw 'Button size, spacing (along the row), opacity or glow were not applied, or the theme icon color was lost' }
    $settings.CaptionButtonsLeft = $true; $settings.CaptionCloseFirst = $true; $settings.UseTitleColor = $true; $settings.TitleColor = '#00FF00'; $settings.TitleSize = 20; $settings.CaptionButtonScale = 1.2; $C::Apply($window,$settings,$true); Pump 40
    if ([Windows.Controls.DockPanel]::GetDock($caption) -ne 'Left' -or [Windows.Controls.DockPanel]::GetDock($title) -ne 'Right' -or $caption.FlowDirection -ne 'RightToLeft' -or $title.Foreground.Color.ToString() -ne '#FF00FF00' -or $title.FontSize -ne 20 -or $captionButtons[0].LayoutTransform.ScaleX -ne 1.2) { throw 'Window buttons on the left, close first, button size or the title look were not applied' }
    if ($sidebar.Padding.Left -lt 80) { throw 'A top sidebar should leave room for window buttons on the left' }
    $settings.Reset(); $C::Apply($window,$settings,$true); Pump 60
    if ($C::ChangedValueCount -ne 0 -or $sidebar.Resources.Count -or $sidebar.ReadLocalValue([Windows.Controls.DockPanel]::DockProperty) -ne [Windows.Controls.Dock]::Left -or $panel.ReadLocalValue([Windows.Controls.StackPanel]::OrientationProperty) -ne $unset -or $logo.ReadLocalValue([Windows.Controls.DockPanel]::DockProperty) -ne $unset -or $title.ReadLocalValue([Windows.Controls.TextBlock]::FontSizeProperty) -ne $unset -or $caption.FlowDirection -ne 'LeftToRight' -or [Windows.Controls.DockPanel]::GetDock($caption) -ne 'Right') { throw "Reset did not give the theme's layout back ($($C::ChangedValueCount) values left)" }
    if ([Math]::Abs($content.ActualWidth - ($fullWidth - 60)) -gt 1 -or [Windows.Controls.DockPanel]::GetDock($sidebar) -ne 'Left') { throw 'The sidebar did not come back to its side' }
    'PASS: the sidebar moves to any side (buttons turn into a row on top or bottom, room left for the window buttons), logo and buttons can be placed, buttons get size, spacing, opacity, zoom and glow over the theme style, window buttons move left and close first, the title gets its own color and size, and Reset gives the theme layout back.'

    # ---------------------------------------------------------------- sidebar buttons
    $hide = [LandingPage.Settings.SidebarButtonRule]::new(); $hide.Title = 'Achievements'; $hide.Hidden = $true
    $own = [LandingPage.Settings.SidebarButtonRule]::new(); $own.Title = 'Start Page'; $own.Hidden = $true
    $settings.SidebarButtons.Add($own); $settings.SidebarButtons.Add($hide)
    $C::Apply($window,$settings,$false); Pump 20
    $order = ($model.SidebarItems | ForEach-Object Title) -join ','
    if ($order -ne 'Start Page,Achievements,Library') { throw "The buttons were not put in the list order: $order" }
    if ($items['Achievements'].SideItem.Visible -or !$items['Start Page'].SideItem.Visible -or !$items['Library'].SideItem.Visible) { throw 'Only Achievements should be hidden (Start Page can never be hidden), also outside StartPage' }
    if ($own.CanHide) { throw "StartPage's own button should not offer Hide" }
    $settings.SyncButtons([Collections.Generic.List[string]]@('Start Page','New extension'))
    if ((($settings.SidebarButtons | ForEach-Object Title) -join ',') -ne 'Start Page,Achievements,New extension' -or !$settings.SidebarButtons[1].Missing -or $settings.SidebarButtons[2].Missing) { throw 'Syncing should add the unknown buttons at the end and mark missing ones' }
    $C::Restore(); Pump 20
    $order = ($model.SidebarItems | ForEach-Object Title) -join ','
    if ($order -ne 'Library,Start Page,Achievements' -or !$items['Achievements'].SideItem.Visible -or $C::ChangedValueCount -ne 0 -or $C::HiddenButtonCount -ne 0) { throw "Restore did not give Playnite's order and buttons back: $order" }
    'PASS: sidebar buttons follow the list order and can be hidden (never StartPage''s own), new buttons are listed at the end, and Restore gives Playnite''s order and buttons back.'

    # ---------------------------------------------------------------- hover animation (the shelves' effects)
    $settings.SidebarButtons.Clear(); $settings.SidebarHoverEffect = 'Dock'; $settings.SidebarHoverZoom = 1.3; $settings.SidebarHoverDuration = 80; $C::Apply($window,$settings,$true); Pump 40
    $target = $iconButtons[1]; $point = $target.TranslatePoint([Windows.Point]::new($target.ActualWidth / 2,$target.ActualHeight / 2),$window)
    $C::HoverAt($point); Pump 400
    $scaleOf = { param($button) if ($button.RenderTransform -is [Windows.Media.TransformGroup]) { $button.RenderTransform.Children[0].ScaleX } else { 1 } }
    $hoveredScale = & $scaleOf $target; $neighborScale = & $scaleOf $iconButtons[0]
    if ($hoveredScale -lt 1.25 -or $neighborScale -le 1.01 -or $neighborScale -ge $hoveredScale) { throw "Dock should grow the hovered button most and its neighbor a little ($hoveredScale / $neighborScale)" }
    if ($target.RenderTransform.Children[2].X -le 0) { throw 'The hovered button should move away from the left window edge' }
    $C::HoverAt($null); Pump 400
    if ([Math]::Abs((& $scaleOf $target) - 1) -gt .01) { throw 'The buttons did not come back when the mouse left' }
    $settings.SidebarHoverEffect = 'None'; $C::Apply($window,$settings,$true); Pump 20
    if ($target.ReadLocalValue([Windows.UIElement]::RenderTransformProperty) -ne $unset -or $C::AnimatedButtonCount) { throw 'Turning the hover effect off left a transform on the buttons' }
    'PASS: sidebar buttons animate with the shelves'' hover effects (Dock grows the hovered button most and its neighbors, away from the window edge) and come back when the mouse leaves or the effect is off.'

    # ---------------------------------------------------------------- glass dock on the Default-like sidebar
    $settings.SidebarStyle = 'GlassDock'; $settings.DockCornerRadius = 20; $settings.DockGap = 10; $C::Apply($window,$settings,$true); Pump 60
    if ($border.CornerRadius.TopLeft -ne 20 -or $border.Margin.Left -ne 10 -or $sidebar.VerticalAlignment -ne 'Center' -or !$border.Effect) { throw "The glass dock frame was not applied ($($border.CornerRadius), $($border.Margin), $($sidebar.VerticalAlignment))" }
    $items['Library'].Selected = $true
    if ($iconButtons[0].Template.FindName('GlassDockHighlight',$iconButtons[0]) -eq $null) { [void]$iconButtons[0].ApplyTemplate() }
    if (!$iconButtons[0].Template -or !$iconButtons[0].Template.FindName('GlassDockHighlight',$iconButtons[0])) { throw 'The glass dock buttons did not get their rounded template' }
    $settings.SidebarStyle = 'Theme'; $C::Apply($window,$settings,$true); Pump 40
    if ($border.ReadLocalValue([Windows.Controls.Border]::CornerRadiusProperty) -ne $unset -or $sidebar.ReadLocalValue([Windows.FrameworkElement]::VerticalAlignmentProperty) -ne $unset -or $sidebar.Resources.Count -or $border.Background -ne [Windows.Media.Brushes]::Navy) { throw 'The theme frame did not come back after the glass dock' }
    # One background for both styles: the dock uses the sidebar's background color; a color older versions kept for the dock is carried over.
    $settings.SidebarStyle = 'GlassDock'; $settings.UseSidebarColor = $true; $settings.SidebarColor = '#FF0000'; $settings.SidebarColorOpacity = .5; $C::Apply($window,$settings,$true); Pump 40
    if ($border.Background.GradientStops[1].Color.ToString() -ne '#80FF0000') { throw "The glass dock ignores the background color ($($border.Background.GradientStops[1].Color))" }
    $settings.UseSidebarColor = $false; $C::Apply($window,$settings,$true); Pump 40; if ($border.Background.GradientStops[1].Color.R -ne 18) { throw 'Without an own color the dock is dark glass' }
    $chromeType = [LandingPage.Settings.PlayniteChromeSettings]
    $older = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"UseSidebarColor":true,"SidebarColor":"#E53935","SidebarColorOpacity":0.55,"SidebarStyle":1,"DockTint":"#000000","DockTintOpacity":0.54}',$chromeType)
    if (!$older.UseSidebarColor -or $older.SidebarColor -ne '#000000' -or $older.SidebarColorOpacity -ne .54) { throw 'The saved glass color was lost' }
    $older.SidebarColor = '#123456'; $json = [Newtonsoft.Json.JsonConvert]::SerializeObject($older); $again = [Newtonsoft.Json.JsonConvert]::DeserializeObject($json,$chromeType)
    if ($json -like '*DockTint*' -or $again.SidebarColor -ne '#123456' -or $again.SidebarColorOpacity -ne .54) { throw 'A new background color did not survive saving' }
    $plainGlass = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"UseSidebarColor":true,"SidebarColor":"#E53935","SidebarStyle":1,"DockTint":"#121212","DockTintOpacity":0.78}',$chromeType); if ($plainGlass.UseSidebarColor) { throw 'An untouched glass dock changed its color' }
    $themed = [Newtonsoft.Json.JsonConvert]::DeserializeObject('{"UseSidebarColor":true,"SidebarColor":"#E53935","SidebarStyle":0,"DockTint":"#000000","DockTintOpacity":0.54}',$chromeType); if ($themed.SidebarColor -ne '#E53935') { throw "The theme style's color was replaced by the unused glass color" }

    # Buttons in a scroll viewer, as every theme has them, may grow past the frame; with too many buttons it still scrolls.
    $scroll = $sidebar.Template.FindName('ScrollSidebarItems',$sidebar)
    function Is-Cut { $node = [Windows.Media.VisualTreeHelper]::GetParent($panel); while($node -and $node -ne $border) { if ([Windows.Controls.Primitives.LayoutInformation]::GetLayoutClip($node)) { return $true }; $node = [Windows.Media.VisualTreeHelper]::GetParent($node) }; $false }
    if (!(Is-Cut)) { throw 'Test setup: the scroll viewer should cut its content' }
    foreach ($side in 'Bottom','Left','Right') { $settings.SidebarPosition = $side; $settings.SidebarHoverEffect = 'Dock'; $C::Apply($window,$settings,$true); Pump 60; if (Is-Cut) { throw "Growing buttons are still cut on the $side" } }
    $extra = foreach ($i in 1..40) { $b = [Windows.Controls.Button]::new(); $b.Width = $b.Height = 44; [void]$panel.Children.Add($b); $b }; Pump 80
    if (!(Is-Cut) -or $scroll.ScrollableHeight -le 0) { throw 'Too many buttons can no longer be scrolled' }
    foreach ($b in $extra) { $panel.Children.Remove($b) }; Pump 80; if (Is-Cut) { throw 'The buttons are cut again although they fit' }
    $settings.SidebarHoverEffect = 'None'; $settings.SidebarPosition = 'Playnite'; $C::Apply($window,$settings,$true); Pump 40
    if (!(Is-Cut) -or $scroll.ReadLocalValue([Windows.Controls.Control]::TemplateProperty) -ne $unset) { throw 'The theme scroll viewer was not given back' }
    $settings.SidebarStyle = 'Theme'; $C::Apply($window,$settings,$true); Pump 40
    'PASS: the background color applies to the theme style and the glass dock, an older glass color is carried over, and growing buttons are not cut while they fit.'
    'PASS: the glass dock rounds, tints and shadows the sidebar frame with a gap, fits it to its buttons and gives the buttons a rounded highlight; the theme frame comes back.'

    # ---------------------------------------------------------------- toolbar window buttons
    $catalog = [LandingPage.Controls.NativeToolbarCatalog]::Discover($null,$null)
    foreach ($id in 'window.minimize','window.maximize','window.close','app.exit') { if (!($catalog | Where-Object Id -eq $id)) { throw "The toolbar does not offer $id" } }
    $W = [LandingPage.Utils.PlayniteWindowCommands]
    $W::Run('window.maximize',$window); Pump 40; if ($window.WindowState -ne 'Maximized') { throw 'Maximize did not maximize the window' }
    $W::Run('window.maximize',$window); Pump 40; if ($window.WindowState -ne 'Normal') { throw 'Maximize again did not restore the window' }
    $W::Run('window.minimize',$window); Pump 40; if ($window.WindowState -ne 'Minimized') { throw 'Minimize did not minimize the window' }
    $window.WindowState = 'Normal'; Pump 20
    $exitModel = [ChromeExitModel]::new(); $oldContext = $window.DataContext; $window.DataContext = $exitModel
    $W::Run('app.exit',$window); $window.DataContext = $oldContext
    if ($exitModel.Exits -ne 1) { throw "Exit did not use Playnite's own Exit command" }
    'PASS: the toolbar offers minimize, maximize/restore, close and Exit; they act on the window and Exit uses Playnite''s own Exit command.'

    # ---------------------------------------------------------------- hidden top bar (the dashboard uses the whole window)
    $chromeStyle = [Windows.Markup.XamlReader]::Parse('<Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:shell="clr-namespace:System.Windows.Shell;assembly=PresentationFramework" TargetType="Window"><Setter Property="shell:WindowChrome.WindowChrome"><Setter.Value><shell:WindowChrome CaptionHeight="66" ResizeBorderThickness="4"/></Setter.Value></Setter></Style>')
    $window.Style = $chromeStyle; Pump 40
    $settings.HideTopBar = $true; $settings.DragStripHeight = 6; $C::Apply($window,$settings,$true); Pump 40
    $chromeNow = [Windows.Shell.WindowChrome]::GetWindowChrome($window)
    if ($chromeNow.CaptionHeight -ne 6 -or $chromeNow.ResizeBorderThickness.Left -ne 4 -or @($captionButtons | Where-Object { $_.Visibility -ne 'Collapsed' }).Count -or $title.Visibility -ne 'Collapsed' -or !$C::TopBarHidden) { throw "Hide the top bar did not shrink the drag area or hide the title and buttons (caption $($chromeNow.CaptionHeight))" }
    $C::Apply($window,$settings,$false); Pump 40
    if ([Windows.Shell.WindowChrome]::GetWindowChrome($window).CaptionHeight -ne 66 -or $C::TopBarHidden -or $captionButtons[0].Visibility -ne 'Visible') { throw 'Leaving StartPage did not give the top bar back' }
    $settings.HideTopBar = $false; $C::Apply($window,$settings,$true); Pump 40
    if ($window.ReadLocalValue([Windows.Shell.WindowChrome]::WindowChromeProperty) -ne $unset -or [Windows.Shell.WindowChrome]::GetWindowChrome($window).CaptionHeight -ne 66) { throw "The theme's window chrome did not come back" }
    'PASS: hiding the top bar hides the title and window buttons and shrinks the drag area to a thin strip (keeping the resize border), only while StartPage is open, and the theme''s window chrome comes back.'

    # ---------------------------------------------------------------- a theme with parts in rows (Glassnite Desktop's layout)
    $C::Restore()
    $window2 = [Windows.Window]::new(); $window2.Width = 800; $window2.Height = 500; $window2.Left = -3000; $window2.ShowActivated = $false
    try {
        $glassnite = [Windows.Markup.XamlReader]::Parse(@'
<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Control">
 <Grid>
  <Border x:Name="GdSidebarPill" Margin="8,8,0,8" CornerRadius="12" Background="#202020"/>
  <Border x:Name="BorderContentHolder" Margin="{TemplateBinding Padding}" Padding="4,0,2,0">
   <DockPanel x:Name="DockContentHolder">
    <Grid x:Name="MenuHost" DockPanel.Dock="Top" Height="56" Margin="0,0,0,6"><Border x:Name="PART_ElemMainMenu" Width="40" Height="40" Background="Gray"/></Grid>
    <DockPanel x:Name="GdSidebarItemsHost">
     <Grid x:Name="GdOptionsHost" DockPanel.Dock="Bottom" Height="56"><Button Width="40" Height="40" Content="O"/></Grid>
     <ScrollViewer x:Name="ScrollSidebarItems" VerticalScrollBarVisibility="Hidden" HorizontalScrollBarVisibility="Auto"><StackPanel x:Name="PART_PanelSideBarItems"/></ScrollViewer>
    </DockPanel>
   </DockPanel>
  </Border>
 </Grid>
</ControlTemplate>
'@)
        $dock2 = [Windows.Controls.DockPanel]::new(); $sidebar2 = [Windows.Controls.Control]::new(); $sidebar2.Name = 'PART_Sidebar'; $sidebar2.Template = $glassnite
        $content2 = [Windows.Controls.ContentControl]::new(); $content2.Name = 'PART_ContentView'
        [void]$dock2.Children.Add($sidebar2); [void]$dock2.Children.Add($content2); $window2.Content = $dock2; $window2.Show(); Pump 60
        $panel2 = $sidebar2.Template.FindName('PART_PanelSideBarItems',$sidebar2); foreach ($n in 1..3) { $b = [Windows.Controls.Button]::new(); $b.Width = 40; $b.Height = 40; [void]$panel2.Children.Add($b) }
        # A button sized by the theme's style only, with a large icon (owner report: the glass dock buttons filled the window).
        $bigIcon = [Windows.Controls.Border]::new(); $bigIcon.Width = 900; $bigIcon.Height = 900; $bigIcon.Background = [Windows.Media.Brushes]::White
        $window2.Resources.Add([Windows.Controls.Button],[Windows.Markup.XamlReader]::Parse('<Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="Button"><Setter Property="Width" Value="40"/><Setter Property="Height" Value="40"/></Style>'))
        $styled = [Windows.Controls.Button]::new(); $styled.Content = $bigIcon; [void]$panel2.Children.Add($styled); Pump 40
        $parts = [LandingPage.Utils.PlayniteChrome]::Sections($sidebar2)
        if ((@($parts | ForEach-Object Name) -join ',') -ne 'GdOptionsHost,logo' -or ($parts | Where-Object Name -eq 'GdOptionsHost').Label -ne 'Options') { throw "The theme parts were not found: $(@($parts | ForEach-Object { $_.Name + '=' + $_.Label }) -join ', ')" }
        $menuHost = $sidebar2.Template.FindName('MenuHost',$sidebar2); $options = $sidebar2.Template.FindName('GdOptionsHost',$sidebar2); $pill = $sidebar2.Template.FindName('GdSidebarPill',$sidebar2)
        $s2 = [LandingPage.Settings.PlayniteChromeSettings]::new(); $s2.SidebarPosition = 'Bottom'
        $C::Apply($window2,$s2,$true); Pump 80
        if ([Windows.Controls.DockPanel]::GetDock($menuHost) -ne 'Left' -or [Windows.Controls.DockPanel]::GetDock($options) -ne 'Right' -or !([double]::IsNaN($menuHost.Height)) -or $sidebar2.ActualHeight -gt 80) { throw "Bottom should put the theme's rows into one row (height $($sidebar2.ActualHeight), menu $([Windows.Controls.DockPanel]::GetDock($menuHost)), options $([Windows.Controls.DockPanel]::GetDock($options)))" }
        if ($pill.Margin.ToString() -ne '8,0,8,8') { throw "The theme's pill margin was not turned to the bottom ($($pill.Margin))" }
        # Owner report: the end buttons sat under the pill's rounded ends. The 56 px row height becomes the part's width, so
        # the 40 px logo keeps 8 px from the end of the row, and the margin below it is now beside it.
        $logo2 = $sidebar2.Template.FindName('PART_ElemMainMenu',$sidebar2)
        $logoLeft = $logo2.TranslatePoint([Windows.Point]::new(0,0),$sidebar2).X; $holderLeft = $sidebar2.Template.FindName('BorderContentHolder',$sidebar2).TranslatePoint([Windows.Point]::new(0,0),$sidebar2).X
        if ($menuHost.Width -ne 56 -or $options.Width -ne 56 -or $menuHost.Margin.ToString() -ne '0,0,6,0' -or ($logoLeft - $holderLeft) -lt 7) { throw "The parts did not keep their size and spacing in the row (width $($menuHost.Width), margin $($menuHost.Margin), logo inset $($logoLeft - $holderLeft))" }
        $rule = [LandingPage.Settings.SidebarPartRule]::new(); $rule.Name = 'GdOptionsHost'; $rule.Placement = 'Before'; $s2.SidebarParts.Add($rule); $C::Apply($window2,$s2,$true); Pump 40
        if ([Windows.Controls.DockPanel]::GetDock($options) -ne 'Left') { throw 'Before the buttons was not applied to the theme part' }
        $rule.Placement = 'Hidden'; $C::Apply($window2,$s2,$true); Pump 40
        if ($options.Visibility -ne 'Collapsed') { throw 'Hidden was not applied to the theme part' }
        $s2.SidebarStyle = 'GlassDock'; $s2.DockButtonSize = 44; $C::Apply($window2,$s2,$true); Pump 60
        $holder = $sidebar2.Template.FindName('BorderContentHolder',$sidebar2)
        if ([Math]::Abs($styled.ActualWidth - 44) -gt .5 -or $sidebar2.ActualHeight -gt 120) { throw "The glass dock buttons should keep their own size ($($styled.ActualWidth), sidebar $($sidebar2.ActualHeight))" }
        $sidebar2.MinHeight = 400; Pump 40
        if (!$C::CheckSidebarSize() -or $s2.SidebarStyle -ne 'Theme' -or $s2.Status -notmatch 'glass dock was turned off') { throw 'A sidebar taking over the window should turn the glass dock off' }
        $sidebar2.ClearValue([Windows.FrameworkElement]::MinHeightProperty); $s2.SidebarStyle = 'GlassDock'; $C::Apply($window2,$s2,$true); Pump 40
        if ($holder.CornerRadius.TopLeft -ne 22 -or $pill.Visibility -ne 'Hidden') { throw 'The glass dock should use the inner frame and hide the theme pill' }
        $s2.SidebarStyle = 'Theme'; $s2.SidebarPosition = 'Playnite'; $rule.Placement = 'Theme'; $C::Apply($window2,$s2,$true); Pump 60
        if ($C::ChangedValueCount -ne 0 -or [Windows.Controls.DockPanel]::GetDock($menuHost) -ne 'Top' -or $menuHost.Height -ne 56 -or !([double]::IsNaN($menuHost.Width)) -or $menuHost.Margin.ToString() -ne '0,0,0,6' -or $options.Visibility -ne 'Visible' -or $pill.Margin.ToString() -ne '8,8,0,8' -or $holder.Padding.ToString() -ne '4,0,2,0' -or $holder.ReadLocalValue([Windows.Controls.Border]::BackgroundProperty) -ne $unset) { throw "The theme's rows, pill and frame did not come back ($($C::ChangedValueCount) values left)" }
        'PASS: a theme''s parts beside the buttons (Glassnite Desktop''s logo row and Options row) are found by name, put in one row on the bottom (Options before, after or hidden), its pill margin turned to the new side, the glass dock uses its inner frame and hides the pill, and everything comes back.'
    } finally { [LandingPage.Utils.PlayniteChrome]::Restore(); $window2.Close() }

    # ---------------------------------------------------------------- owner report: auto-hide made the sidebar fill the window
    # A sidebar holding something that grows to its room (a Viewbox, like a theme icon without a size): the negative margin
    # gave it more room on every layout pass. It is now measured once and held to that size (at most 40 % of the window).
    $window3 = [Windows.Window]::new(); $window3.Width = 900; $window3.Height = 500; $window3.Left = -3000; $window3.ShowActivated = $false
    try {
        $growTemplate = [Windows.Markup.XamlReader]::Parse('<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Control"><Border Background="Navy"><StackPanel x:Name="PART_PanelSideBarItems"><Button Width="40" Height="40"/><Viewbox><Border Width="10" Height="10" Background="Gray"/></Viewbox></StackPanel></Border></ControlTemplate>')
        $dock3 = [Windows.Controls.DockPanel]::new(); $sidebar3 = [Windows.Controls.Control]::new(); $sidebar3.Name = 'PART_Sidebar'; $sidebar3.Template = $growTemplate
        $content3 = [Windows.Controls.ContentControl]::new(); $content3.Name = 'PART_ContentView'
        [void]$dock3.Children.Add($sidebar3); [void]$dock3.Children.Add($content3); $window3.Content = $dock3; $window3.Show(); Pump 60
        $before = $sidebar3.ActualWidth
        $s3 = [LandingPage.Settings.PlayniteChromeSettings]::new(); $s3.SidebarMode = 'AutoHide'
        $C::Apply($window3,$s3,$true); Pump 300
        if ($sidebar3.ActualWidth -gt $before + 1 -or $sidebar3.ActualWidth -gt $window3.ActualWidth * .4 + 1 -or [Math]::Abs($content3.ActualWidth - $dock3.ActualWidth) -gt 1) { throw "The auto-hidden sidebar grew ($before -> $($sidebar3.ActualWidth) of $($dock3.ActualWidth)) or did not give the content the whole width" }
        [void]$C::ToggleSidebar(); Pump 300
        if ($sidebar3.ActualWidth -gt $before + 1 -or [Math]::Abs($sidebar3.RenderTransform.X) -gt 1) { throw "The shown sidebar grew or did not slide in ($($sidebar3.ActualWidth))" }
        $s3.SidebarMode = 'Visible'; $C::Apply($window3,$s3,$true); Pump 60
        if ($sidebar3.ReadLocalValue([Windows.FrameworkElement]::MaxWidthProperty) -ne $unset -or $C::ChangedValueCount -ne 0) { throw 'Visible did not give the sidebar its own size back' }
        'PASS: an auto-hidden sidebar keeps its own size (never more than 40 % of the window) even with content that grows to its room, and gets it back when visible.'
    } finally { $C::Restore(); $window3.Close() }

    # ---------------------------------------------------------------- owner report (FusionZ): the hidden glass dock stayed in sight
    # The theme keeps space between the sidebar's area and the window edge; hidden, the dock must go past the window's edge.
    $window4 = [Windows.Window]::new(); $window4.Width = 900; $window4.Height = 500; $window4.Left = -3000; $window4.ShowActivated = $false
    try {
        $plainTemplate = [Windows.Markup.XamlReader]::Parse('<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Control"><Border x:Name="BorderContentHolder" Background="Navy" Margin="{TemplateBinding Padding}"><DockPanel><Border x:Name="PART_ElemMainMenu" Width="40" Height="40" DockPanel.Dock="Top"/><ScrollViewer x:Name="ScrollSidebarItems" VerticalScrollBarVisibility="Hidden"><StackPanel x:Name="PART_PanelSideBarItems"><Button Width="40" Height="40"/><Button Width="40" Height="40"/></StackPanel></ScrollViewer></DockPanel></Border></ControlTemplate>')
        $frame4 = [Windows.Controls.Border]::new(); $frame4.Margin = [Windows.Thickness]::new(16,16,16,60)
        $dock4 = [Windows.Controls.DockPanel]::new(); $sidebar4 = [Windows.Controls.Control]::new(); $sidebar4.Name = 'PART_Sidebar'; $sidebar4.Template = $plainTemplate
        $content4 = [Windows.Controls.ContentControl]::new(); $content4.Name = 'PART_ContentView'
        [void]$dock4.Children.Add($sidebar4); [void]$dock4.Children.Add($content4); $frame4.Child = $dock4; $window4.Content = $frame4; $window4.Show(); Pump 60
        $s4 = [LandingPage.Settings.PlayniteChromeSettings]::new(); $s4.SidebarPosition = 'Bottom'; $s4.SidebarStyle = 'GlassDock'; $s4.SidebarMode = 'AutoHide'
        $C::Apply($window4,$s4,$true); Pump 400
        $top4 = $sidebar4.TranslatePoint([Windows.Point]::new(0,0),$window4).Y
        if ($top4 -lt $window4.ActualHeight) { throw "The hidden glass dock stayed in the window (top $top4 of $($window4.ActualHeight))" }
        [void]$C::ToggleSidebar(); Pump 400
        $shown4 = $sidebar4.TranslatePoint([Windows.Point]::new(0,$sidebar4.ActualHeight),$frame4).Y
        if ([Math]::Abs($shown4 - $dock4.ActualHeight) -gt 1) { throw "The shown dock is not back in its place ($shown4 of $($dock4.ActualHeight))" }
        'PASS: a hidden sidebar goes past the window''s real edge even when the theme keeps space around its area (FusionZ), and comes back in its place.'
    } finally { $C::Restore(); $window4.Close() }

    # ---------------------------------------------------------------- the logo (Playnite's menu) beside or among the buttons
    $window5 = [Windows.Window]::new(); $window5.Width = 900; $window5.Height = 500; $window5.Left = -3000; $window5.ShowActivated = $false
    try {
        $logoTemplate = [Windows.Markup.XamlReader]::Parse('<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Control"><Border x:Name="BorderContentHolder" Background="Navy" Margin="{TemplateBinding Padding}"><DockPanel><Border x:Name="PART_ElemMainMenu" Width="40" Height="40" Background="Gray" DockPanel.Dock="Top"/><ScrollViewer x:Name="ScrollSidebarItems" VerticalScrollBarVisibility="Hidden"><StackPanel x:Name="PART_PanelSideBarItems"/></ScrollViewer></DockPanel></Border></ControlTemplate>')
        $dock5 = [Windows.Controls.DockPanel]::new(); $sidebar5 = [Windows.Controls.Control]::new(); $sidebar5.Name = 'PART_Sidebar'; $sidebar5.Template = $logoTemplate
        $content5 = [Windows.Controls.ContentControl]::new(); $content5.Name = 'PART_ContentView'
        [void]$dock5.Children.Add($sidebar5); [void]$dock5.Children.Add($content5); $window5.Content = $dock5; $window5.Show(); Pump 60
        $panel5 = $sidebar5.Template.FindName('PART_PanelSideBarItems',$sidebar5); $logo5 = $sidebar5.Template.FindName('PART_ElemMainMenu',$sidebar5)
        $buttons5 = foreach ($n in 1..4) { $b = [Windows.Controls.Button]::new(); $b.Width = 40; $b.Height = 40; [void]$panel5.Children.Add($b); $b }
        $s5 = [LandingPage.Settings.PlayniteChromeSettings]::new(); $s5.SidebarPosition = 'Bottom'; $s5.SidebarButtonsAlignment = 'Center'
        $leftOf = { param($e) $e.TranslatePoint([Windows.Point]::new(0,0),$sidebar5).X }
        foreach ($mode in 'BeforeButtons','AfterButtons','Center') {
            $s5.SidebarLogoPosition = $mode; $C::Apply($window5,$s5,$true); Pump 120
            $logoLeft = & $leftOf $logo5; $first = & $leftOf $buttons5[0]; $last = (& $leftOf $buttons5[3]) + 40
            switch ($mode) {
                'BeforeButtons' { if ([Math]::Abs(($logoLeft + 40 + 6) - $first) -gt 1) { throw "The logo is not just before the buttons ($logoLeft, first button $first)" } }
                'AfterButtons' { if ([Math]::Abs($logoLeft - ($last + 6)) -gt 1) { throw "The logo is not just after the buttons ($logoLeft, last button ends $last)" } }
                'Center' {
                    $gapStart = (& $leftOf $buttons5[1]) + 40; $gapEnd = & $leftOf $buttons5[2]
                    if ($logoLeft -lt $gapStart + 5 -or $logoLeft + 40 -gt $gapEnd - 5 -or ($gapEnd - $gapStart) -lt 50) { throw "The logo is not in a gap in the middle of the buttons (gap $gapStart-$gapEnd, logo $logoLeft)" }
                    if ($C::LogoGapButton -ne $buttons5[2]) { throw 'The middle button should hold the gap' }
                }
            }
            $hit = $null; [Windows.Media.VisualTreeHelper]::HitTest($sidebar5,$null,[Windows.Media.HitTestResultCallback]{ param($r) $script:hit = $r.VisualHit; [Windows.Media.HitTestResultBehavior]::Stop },[Windows.Media.PointHitTestParameters]::new([Windows.Point]::new($logoLeft + 20,$logo5.TranslatePoint([Windows.Point]::new(0,20),$sidebar5).Y)))
            if (!($hit -eq $logo5 -or $logo5.IsAncestorOf($hit))) { throw "The logo cannot be clicked where it is shown ($mode)" }
        }
        # Owner report: applied from scratch with the logo in the middle (the sidebar still a column when the gap was made),
        # the middle button dropped below the row.
        $C::Restore(); Pump 60; $s5.SidebarLogoPosition = 'Center'; $C::Apply($window5,$s5,$true); Pump 200
        $tops = @($buttons5 | ForEach-Object { [Math]::Round($_.TranslatePoint([Windows.Point]::new(0,0),$sidebar5).Y) } | Sort-Object -Unique)
        if ($tops.Count -ne 1 -or ((& $leftOf $buttons5[2]) - ((& $leftOf $buttons5[1]) + 40)) -lt 50) { throw "From scratch, the middle gap is not beside the button in the row (tops $($tops -join ','))" }
        $s5.SidebarLogoPosition = 'Start'; $C::Apply($window5,$s5,$true); Pump 120
        if ($logo5.ReadLocalValue([Windows.FrameworkElement]::MarginProperty) -ne $unset -or $buttons5[2].ReadLocalValue([Windows.FrameworkElement]::MarginProperty) -ne $unset -or $C::LogoGapButton) { throw 'The logo or the middle button kept a margin after going back to the start edge' }
        'PASS: the logo sits just before or after the buttons, or in a gap in their middle like a home button, can be clicked there, and goes back to the theme''s place.'
    } finally { $C::Restore(); $window5.Close() }
    # ---------------------------------------------------------------- owner report (Harmony, also Mythos): the sidebar stayed on the left
    # These themes float the sidebar over the page: its alignment and width place it and a margin around the page leaves the room.
    foreach ($theme in 'Harmony','Mythos') {
        $window6 = [Windows.Window]::new(); $window6.Width = 900; $window6.Height = 600; $window6.Left = -3000; $window6.ShowActivated = $false
        try {
            $width6 = if ($theme -eq 'Harmony') { '<Setter Property="Width" Value="67"/>' } else { '' }; $holder6 = if ($theme -eq 'Harmony') { 'HorizontalAlignment="Center"' } else { 'Width="50" Margin="8"' }; $room6 = if ($theme -eq 'Harmony') { 67 } else { 75 }
            $grid6 = [Windows.Markup.XamlReader]::Parse(@"
<Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
 <Border><Border.Style><Style TargetType="Border"><Setter Property="Margin" Value="$room6,0,0,0"/></Style></Border.Style><ContentControl Name="PART_ContentView"/></Border>
 <DockPanel><Control Name="PART_Sidebar" DockPanel.Dock="Left"><Control.Style><Style TargetType="Control"><Setter Property="HorizontalAlignment" Value="Left"/>$width6<Setter Property="Template"><Setter.Value><ControlTemplate TargetType="Control">
  <Border x:Name="BorderContentHolder" Background="Navy" Margin="{TemplateBinding Padding}"><DockPanel x:Name="DockContentHolder" $holder6>
   <Border x:Name="PART_ElemMainMenu" Width="40" Height="40" Background="Gray" DockPanel.Dock="Top"/>
   <ScrollViewer HorizontalScrollBarVisibility="Auto" VerticalScrollBarVisibility="Hidden" DockPanel.Dock="Top"><StackPanel x:Name="PART_PanelSideBarItems"/></ScrollViewer></DockPanel></Border>
 </ControlTemplate></Setter.Value></Setter></Style></Control.Style></Control></DockPanel>
</Grid>
"@)
            $window6.Content = $grid6; $window6.Show(); Pump 60
            $page6 = $grid6.Children[0].Child; $frame6 = $grid6.Children[0]; $sidebar6 = $grid6.Children[1].Children[0]; $panel6 = $sidebar6.Template.FindName('PART_PanelSideBarItems',$sidebar6)
            foreach ($n in 1..4) { $b = [Windows.Controls.Button]::new(); $b.Style = [Windows.Markup.XamlReader]::Parse('<Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="Button"><Setter Property="Width" Value="44"/><Setter Property="Height" Value="44"/><Setter Property="Margin" Value="0,15,0,0"/></Style>'); [void]$panel6.Children.Add($b) }
            Pump 60; $theme6 = $sidebar6.ActualWidth
            $box = { param($e) $e.TransformToAncestor($grid6).TransformBounds([Windows.Rect]::new($e.RenderSize)) }
            $s6 = [LandingPage.Settings.PlayniteChromeSettings]::new(); $C::Apply($window6,$s6,$true); Pump 60
            if ($C::ChangedValueCount -ne 0) { throw "${theme}: the defaults changed $($C::ChangedValueCount) values" }
            foreach ($style in 'Theme','GlassDock') { foreach ($place in 'Right','Top','Bottom','Left','Playnite') {
                $s6.SidebarStyle = $style; $s6.SidebarPosition = $place; $s6.SidebarButtonsAlignment = 'Center'; $C::Apply($window6,$s6,$true); Pump 120
                $bar6 = & $box $sidebar6; $area = & $box $page6; $what = "$theme/$style/${place}: sidebar $bar6, page $area"
                if ($s6.SidebarStyle -ne $style) { throw "$what - the glass dock was turned off" }
                $ok = switch ($place) {
                    'Right' { [Math]::Abs($bar6.Right - $grid6.ActualWidth) -lt 1 -and $area.Left -eq 0 -and $area.Right -le $bar6.Left + 1 }
                    'Top' { $bar6.Top -lt 1 -and $area.Left -eq 0 -and $area.Top -ge $bar6.Bottom - 1 -and $bar6.Height -lt 110 }
                    'Bottom' { [Math]::Abs($bar6.Bottom - $grid6.ActualHeight) -lt 1 -and $area.Left -eq 0 -and $area.Bottom -le $bar6.Top + 1 -and $bar6.Height -lt 110 }
                    default { $bar6.Left -lt 1 -and $area.Left -ge $bar6.Right - 1 -and [Math]::Abs($area.Right - $grid6.ActualWidth) -lt 1 -and $area.Top -eq 0 }
                }
                if (!$ok) { throw $what }
                foreach ($b in $panel6.Children) { $r = & $box $b; if (!$bar6.Contains([Windows.Rect]::new($r.X + 1,$r.Y + 1,$r.Width - 2,$r.Height - 2))) { throw "$what - a button is outside the sidebar ($r)" } }
                if ($place -in 'Top','Bottom' -and @($panel6.Children | ForEach-Object { [Math]::Round((& $box $_).Y) } | Sort-Object -Unique).Count -ne 1) { throw "$what - the buttons are not in a row" }
            } }
            # Hidden at the edge: the page gets the whole window, and the sidebar comes back on its side.
            $s6.SidebarPosition = 'Bottom'; $s6.SidebarMode = 'AutoHide'; $C::Apply($window6,$s6,$true); Pump 300; $area = & $box $page6
            if ([Math]::Abs($area.Width - $grid6.ActualWidth) -gt 1 -or [Math]::Abs($area.Height - $grid6.ActualHeight) -gt 1 -or (& $box $sidebar6).Top -lt $grid6.ActualHeight) { throw "${theme}: the hidden sidebar still takes room ($area) or stays in sight" }
            [void]$C::ToggleSidebar(); Pump 300; if ([Math]::Abs((& $box $sidebar6).Bottom - $grid6.ActualHeight) -gt 1) { throw "${theme}: the sidebar did not slide in at the bottom" }
            # A view that leaves the room itself (Harmony's library), opened while the sidebar is moved everywhere.
            $s6.SidebarMode = 'Visible'; $s6.SidebarStyle = 'Theme'; $C::Apply($window6,$s6,$true); Pump 60; $C::Restore(); Pump 60
            if ($C::ChangedValueCount -ne 0 -or $sidebar6.ActualWidth -ne $theme6 -or $frame6.ReadLocalValue([Windows.FrameworkElement]::MarginProperty) -ne $unset -or $sidebar6.ReadLocalValue([Windows.FrameworkElement]::HorizontalAlignmentProperty) -ne $unset -or $sidebar6.ReadLocalValue([Windows.FrameworkElement]::WidthProperty) -ne $unset) { throw "${theme}: the theme's sidebar did not come back ($($C::ChangedValueCount) values, width $($sidebar6.ActualWidth) instead of $theme6)" }
            if ($theme -eq 'Harmony') {
                $frame6.Margin = [Windows.Thickness]::new(0); $s6.SidebarPosition = 'Right'; $C::Apply($window6,$s6,$true); Pump 60
                $library = [Windows.Markup.XamlReader]::Parse('<Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"><DockPanel><DockPanel.Style><Style TargetType="DockPanel"><Setter Property="Margin" Value="67,0,0,0"/></Style></DockPanel.Style><Border/></DockPanel></Grid>')
                $page6.Content = $library; Pump 120; $inner = $library.Children[0].Margin
                if ($inner.Left -ne 0 -or [Math]::Abs($inner.Right - 67) -gt 1) { throw "The library kept its room on the old side ($inner)" }
                $C::Restore(); if ($library.Children[0].Margin.Left -ne 67) { throw 'The library did not get its own margin back' }
            }
        } finally { $C::Restore(); $window6.Close() }
    }
    # ---------------------------------------------------------------- the live preview in the settings (owner request)
    $window7 = [Windows.Window]::new(); $window7.Width = 900; $window7.Height = 600; $window7.Left = -3000; $window7.ShowActivated = $false
    $settings7 = [Windows.Window]::new(); $settings7.Width = 760; $settings7.Height = 400; $settings7.Left = -3000; $settings7.ShowActivated = $false
    $find = [LandingPage.Controls.PlayniteWindowPreview].GetField('FindWindow',[Reflection.BindingFlags]'NonPublic,Static'); $oldFind = $find.GetValue($null)
    try {
        $dock7 = [Windows.Controls.DockPanel]::new(); $dock7.Background = 'Purple'; $sidebar7 = [Windows.Controls.Control]::new(); $sidebar7.Name = 'PART_Sidebar'
        $sidebar7.Template = [Windows.Markup.XamlReader]::Parse('<ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Control"><Border x:Name="BorderContentHolder" Background="Lime"><DockPanel><Border x:Name="PART_ElemMainMenu" Width="40" Height="40" DockPanel.Dock="Top"/><StackPanel x:Name="PART_PanelSideBarItems"><Button Width="40" Height="40"/><Button Width="40" Height="40"/></StackPanel></DockPanel></Border></ControlTemplate>')
        $content7 = [Windows.Controls.ContentControl]::new(); $content7.Name = 'PART_ContentView'; [void]$dock7.Children.Add($sidebar7); [void]$dock7.Children.Add($content7); $window7.Content = $dock7; $window7.Show(); Pump 60
        $find.SetValue($null,[Func[Windows.Window]]{ $window7 })
        $s7 = [LandingPage.Settings.PlayniteChromeSettings]::new(); $s7.SidebarPosition = 'Bottom'; $s7.SidebarMode = 'AutoHide'; $C::Apply($window7,$s7,$true); Pump 100
        $live = [LandingPage.Controls.PlayniteWindowPreview]::new(); $settings7.Background = 'Black'; $settings7.Content = $live; $settings7.Show(); Pump 700
        if (!$C::PreviewReveal -or !$C::IsSidebarRevealed) { throw 'The preview must keep a sidebar that hides itself in view' }
        # The picture really shows the window: the sidebar (any color with green in it, unlike the purple page) is at the bottom, and at the top after moving it.
        function Get-Pixel($share) { $picture = $live.Children[0].Children[0]; $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new([int]$live.ActualWidth,[int]$live.ActualHeight,96,96,[Windows.Media.PixelFormats]::Pbgra32); $bitmap.Render($live)
            if ($env:SP_SHOT) { $e = [Windows.Media.Imaging.PngBitmapEncoder]::new(); $e.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap)); $f = [IO.File]::Create($env:SP_SHOT); $e.Save($f); $f.Dispose() }
            $data = [byte[]]::new(4); $bitmap.CopyPixels([Windows.Int32Rect]::new([int]($picture.ActualWidth * .9),[int]($picture.ActualHeight * $share),1,1),$data,4,0); $data[3] -gt 200 -and $data[1] -gt 10 }
        if (!(Get-Pixel .97) -or (Get-Pixel .03)) { throw 'The preview does not show the sidebar at the bottom' }
        $s7.SidebarPosition = 'Top'; $C::Apply($window7,$s7,$true); Pump 600
        if ((Get-Pixel .97) -or !(Get-Pixel .03)) { throw 'The preview did not follow the new position' }
        # Moving a sidebar that hides itself: on every side it is inside the window while shown, and the page has the whole window.
        foreach ($side in 'Left','Bottom','Right','Top','Left','Top','Bottom','Playnite','Right') {
            $s7.SidebarPosition = $side; $C::Apply($window7,$s7,$true); Pump 350
            $r7 = $sidebar7.TransformToAncestor($dock7).TransformBounds([Windows.Rect]::new($sidebar7.RenderSize)); $w7 = $dock7.ActualWidth; $h7 = $dock7.ActualHeight
            $at = switch ($side) { 'Right' { $w7 - $r7.Right } 'Top' { $r7.Top } 'Bottom' { $h7 - $r7.Bottom } default { $r7.Left } }
            if ([Math]::Abs($at) -gt 1 -or $r7.Left -lt -1 -or $r7.Top -lt -1 -or $r7.Right -gt $w7 + 1 -or $r7.Bottom -gt $h7 + 1) { throw "Moved to ${side}, the hidden-by-itself sidebar is at $r7 in a window of $w7 x $h7" }
            if ([Math]::Abs($content7.ActualWidth - $w7) -gt 1 -or [Math]::Abs($content7.ActualHeight - $h7) -gt 1) { throw "Moved to ${side}, the page does not have the whole window ($($content7.RenderSize))" }
        }
        $settings7.Close(); Pump 300; if ($C::PreviewReveal -or $C::IsSidebarRevealed) { throw 'Closing the settings must let the sidebar hide again' }
        'PASS: the settings preview shows Playnite''s own window live, follows a new position, keeps a hidden sidebar in view and lets it hide afterwards.'
    } finally { $find.SetValue($null,$oldFind); $C::Restore(); $settings7.Close(); $window7.Close() }
    'PASS: sidebars that float over the page (Harmony, Mythos) move to every side with their buttons inside, the page leaves the room there, and everything comes back.'
} finally { [LandingPage.Utils.PlayniteChrome]::Restore(); $window.Close() }
