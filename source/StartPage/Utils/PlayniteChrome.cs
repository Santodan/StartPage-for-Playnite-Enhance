using LandingPage.Settings;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace LandingPage.Utils
{
    // Step 25.11: applies PlayniteChromeSettings to Playnite's live main window (see the roadmap findings for what is and is
    // not possible). Every value it changes is remembered as the element had it (its own local value, a binding, or none, so
    // the theme's styles and triggers rule again) and given back exactly by Restore/RestoreLook. Playnite's settings are
    // never written: the sidebar is hidden by sliding it out of the layout (negative margin + translate), not through
    // ShowSidebar, and buttons are hidden through the extensions' own SidebarItem.Visible (in memory only).
    public static class PlayniteChrome
    {
        // StartPage's own sidebar button title (LandingPageExtension.GetSidebarItems); never hidden.
        public const string OwnTitle = "Start Page";

        private static Window window;
        private static FrameworkElement sidebar;
        private static PlayniteChromeSettings current;
        private static bool lookActive;
        // The shortcut that shows/hides a hidden sidebar, read when a key is pressed ("" or null = none).
        public static Func<string> ToggleGesture;
        private static string Gesture => ToggleGesture?.Invoke() ?? string.Empty;

        private static readonly Dictionary<Tuple<DependencyObject,DependencyProperty>,object> saved = new Dictionary<Tuple<DependencyObject,DependencyProperty>,object>();
        private static readonly Dictionary<Playnite.SDK.Plugins.SidebarItem,bool> hiddenItems = new Dictionary<Playnite.SDK.Plugins.SidebarItem,bool>();
        private static List<object> originalOrder;
        private static Thickness baseMargin;
        private static TranslateTransform slide;
        private static bool sliding, revealed, revealedByEdge, mouseWasOver;
        private static DispatcherTimer hideTimer;
        private static FrameworkElement[] captionButtons;

        public static bool IsSidebarSliding => sliding;
        public static bool IsSidebarRevealed => revealed;
        public static int ChangedValueCount => saved.Count;
        public static int HiddenButtonCount => hiddenItems.Count;

        // startPageOpen: StartPage is the open view.
        private static bool pageHidesCaption;
        private static bool pageAutoHidesSidebar;
        private static bool HideCaption => pageHidesCaption || current.HideTopBar;
        private static SidebarDisplayMode SidebarMode => pageAutoHidesSidebar ? SidebarDisplayMode.AutoHide : current.SidebarMode;

        public static void Apply(Window target,PlayniteChromeSettings settings,bool startPageOpen)
            => ApplyPage(target, settings, startPageOpen, null);

        public static void ApplyPage(Window target, PlayniteChromeSettings settings, bool startPageOpen, Models.DashboardPage page)
        {
            if (target == null || settings == null) { Restore(); if (settings != null) settings.Status = "Not applied: Playnite's main window is not open."; return; }
            if (!ReferenceEquals(window,target)) { Restore(); Attach(target); }
            pageHidesCaption = startPageOpen && page?.HideCaption == true;
            pageAutoHidesSidebar = startPageOpen && page?.AutoHideSidebar == true;
            current = settings;
            lookActive = startPageOpen || settings.ApplyEverywhere;
            FindSidebar();
            if (lookActive) { ApplySidebar(); ApplyCaption(); } else RestoreLook();
            var buttons = ApplyButtons();
            settings.Status = StatusText(buttons);
        }

        // Shows or hides a sidebar that is set to auto-hide or hidden. False when there is nothing to toggle.
        public static bool ToggleSidebar()
        {
            if (!sliding || sidebar == null) return false;
            if (revealed) Slide(false); else { revealedByEdge = false; mouseWasOver = false; Slide(true); }
            return true;
        }

        // Titles of Playnite's sidebar buttons, in their current order (for the settings page).
        public static List<string> CurrentButtonTitles()
        {
            var items = Items(PlayniteWindowArea.MainWindow());
            return items == null ? new List<string>() : items.Cast<object>().Select(Title).Where(title => !string.IsNullOrEmpty(title)).ToList();
        }

        public static void Restore()
        {
            RestoreLook();
            foreach (var pair in hiddenItems.ToList()) { try { pair.Key.Visible = pair.Value; } catch (Exception) { } }
            hiddenItems.Clear();
            RestoreOrder(Items(window));
            if (window != null)
            {
                window.PreviewMouseMove -= OnMouseMove; window.MouseLeave -= OnMouseLeave; window.PreviewKeyDown -= OnKeyDown;
            }
            if (sidebar != null) sidebar.SizeChanged -= OnSidebarSizeChanged;
            hideTimer?.Stop();
            window = null; sidebar = null; captionButtons = null; current = null; lookActive = false;
        }

        // Gives back the sidebar's and caption strip's look (not the buttons, which apply in every view).
        public static void RestoreLook()
        {
            hiddenChrome = null; naturalSignature = null;
            hideTimer?.Stop();
            if (slide != null) { slide.BeginAnimation(TranslateTransform.XProperty,null); slide.BeginAnimation(TranslateTransform.YProperty,null); }
            sliding = revealed = revealedByEdge = mouseWasOver = false;
            foreach (var key in saved.Keys.ToList()) Give(key.Item1,key.Item2);
            slide = null;
            RemoveIconStyle();
            StopHover(); hoverModel = null;
            StopOverflow();
            StopLogoPlacement();
            StopFloating();
        }

        // ------------------------------------------------------------------ sidebar mode and look

        private static void FindSidebar()
        {
            if (sidebar != null && sidebar.IsLoaded && ReferenceEquals(Window.GetWindow(sidebar),window)) return;
            if (sidebar != null) { sidebar.SizeChanged -= OnSidebarSizeChanged; RestoreLook(); }
            sidebar = null;
            try { sidebar = PlayniteWindowArea.Part(window,"PART_Sidebar"); } catch (InvalidOperationException) { }
            if (sidebar != null) sidebar.SizeChanged += OnSidebarSizeChanged;
            captionButtons = null;
        }

        private static void ApplySidebar()
        {
            var settings = current;
            if (sidebar == null) return;
            if (settings.SidebarScale != 1) Set(sidebar,FrameworkElement.LayoutTransformProperty,new ScaleTransform(settings.SidebarScale,settings.SidebarScale)); else Give(sidebar,FrameworkElement.LayoutTransformProperty);
            if (settings.SidebarOpacity < 1) Set(sidebar,UIElement.OpacityProperty,settings.SidebarOpacity); else Give(sidebar,UIElement.OpacityProperty);

            DetectFloating();
            ApplyLogoPlacement(settings); // first: the placement below sets the logo part's own spacing, which it builds on
            ApplyPlacement(settings);
            ApplyIconStyle(settings);
            var surface = Surface(sidebar);
            var slides = SidebarMode != SidebarDisplayMode.Visible;
            Brush brush = null;
            if (settings.UseSidebarColor) brush = ColorBrush(settings.SidebarColor,settings.SidebarColorOpacity);
            else if (slides) brush = (sidebar.TryFindResource("PopupBackgroundBrush") ?? sidebar.TryFindResource("WindowBackgourndBrush")) as Brush ?? new SolidColorBrush(Color.FromRgb(0x18,0x1C,0x22));
            if (surface != null && !saved.ContainsKey(Tuple.Create(surface.Item1,surface.Item2))) themeSurfaceBrush = surface.Item1.GetValue(surface.Item2) as Brush;
            if (settings.SidebarFade) brush = FadeBrush(brush ?? themeSurfaceBrush,DockPanel.GetDock(sidebar),settings.SidebarFadeLength) ?? brush;
            // A frame inside the template (Glassnite Desktop) holds the glass: no second background behind it.
            var frame = settings.SidebarStyle == SidebarStyleKind.GlassDock ? GlassFrame(out _) : null;
            if (frame != null && surface != null && !ReferenceEquals(surface.Item1,frame)) brush = null;
            if (surface != null) { if (brush != null) Set(surface.Item1,surface.Item2,brush); else Give(surface.Item1,surface.Item2); }
            ApplyGlassFrame(settings,captionRoom);
            PlaceFloating(settings);
            ApplyHoverModel(settings);
            ApplyOverflow(settings);
            if (settings.SidebarStyle == SidebarStyleKind.GlassDock) sidebar.Dispatcher.BeginInvoke(new Action(() => CheckSidebarSize()),System.Windows.Threading.DispatcherPriority.Loaded);

            if (!slides)
            {
                if (sliding) { slide?.BeginAnimation(TranslateTransform.XProperty,null); slide?.BeginAnimation(TranslateTransform.YProperty,null); }
                sliding = revealed = false; hideTimer?.Stop();
                Give(sidebar,FrameworkElement.MarginProperty); Give(sidebar,UIElement.RenderTransformProperty); Give(sidebar,UIElement.IsHitTestVisibleProperty); Give(sidebar,Panel.ZIndexProperty);
                Give(sidebar,UIElement.IsEnabledProperty);
                Give(sidebar,FrameworkElement.MaxWidthProperty); Give(sidebar,FrameworkElement.MaxHeightProperty); naturalSignature = null;
                slide = null;
                UpdateFloatingInsets();
                return;
            }
            var key = Tuple.Create((DependencyObject)sidebar,FrameworkElement.MarginProperty);
            if (!saved.ContainsKey(key)) baseMargin = sidebar.Margin;
            if (slide == null) { slide = new TranslateTransform(); Set(sidebar,UIElement.RenderTransformProperty,slide); }
            Set(sidebar,Panel.ZIndexProperty,1000);
            var wasSliding = sliding; sliding = true;
            var signature = string.Join("|",DockPanel.GetDock(sidebar),settings.SidebarScale,settings.SidebarStyle,settings.DockButtonSize,settings.DockPadding,settings.DockGap,settings.DockFitButtons,
                settings.SidebarButtonScale,settings.SidebarButtonSpacing,settings.SidebarLogoPosition,string.Join(",",settings.SidebarParts.Select(part => part.Name + part.Placement)),settings.CaptionButtonsLeft,HideCaption);
            if (!wasSliding || signature != naturalSignature) MeasureNatural(signature);
            Position(!wasSliding);
            UpdateFloatingInsets();
            if (previewReveal && !revealed) { revealedByEdge = mouseWasOver = false; Slide(true); }
        }

        // Owner report (auto-hide with the glass dock at the bottom: the sidebar filled the window): the negative margin that
        // takes the sidebar out of the layout also gives it that much more room in every layout pass, so anything inside that
        // stretches to its room grew the sidebar again and again. Its size is measured once in its normal place, and it is
        // held to that size (never more than 40 % of the window) while it slides.
        private static Size natural;
        private static string naturalSignature;
        private static bool measuring;
        private static void MeasureNatural(string signature)
        {
            Give(sidebar,FrameworkElement.MarginProperty); Give(sidebar,FrameworkElement.MaxWidthProperty); Give(sidebar,FrameworkElement.MaxHeightProperty);
            // Its size changes here: the handler must not put the hiding margin back, or it would be taken for the theme's own.
            measuring = true;
            try { sidebar.UpdateLayout(); } catch (InvalidOperationException) { } finally { measuring = false; }
            baseMargin = sidebar.Margin;
            var vertical = DockPanel.GetDock(sidebar) == Dock.Left || DockPanel.GetDock(sidebar) == Dock.Right;
            var room = vertical ? window?.ActualWidth ?? 0 : window?.ActualHeight ?? 0;
            var across = vertical ? sidebar.ActualWidth : sidebar.ActualHeight;
            if (room > 0) across = Math.Min(across,room * .4 / Math.Max(.1,current?.SidebarScale ?? 1));
            natural = vertical ? new Size(across,sidebar.ActualHeight) : new Size(sidebar.ActualWidth,across);
            Set(sidebar,vertical ? FrameworkElement.MaxWidthProperty : FrameworkElement.MaxHeightProperty,across);
            naturalSignature = signature;
        }

        // Takes the sidebar out of the layout (the content gets the whole width) and places it hidden or shown.
        private static void Position(bool jump)
        {
            if (!sliding || sidebar == null) return;
            var dock = DockPanel.GetDock(sidebar);
            var scale = current?.SidebarScale ?? 1;
            var horizontal = dock == Dock.Left || dock == Dock.Right;
            var extent = horizontal ? baseMargin.Left + baseMargin.Right + natural.Width * scale : baseMargin.Top + baseMargin.Bottom + natural.Height * scale;
            var margin = baseMargin;
            switch (dock)
            {
                case Dock.Left: margin.Right = baseMargin.Right - extent; break;
                case Dock.Right: margin.Left = baseMargin.Left - extent; break;
                case Dock.Top: margin.Bottom = baseMargin.Bottom - extent; break;
                default: margin.Top = baseMargin.Top - extent; break;
            }
            Set(sidebar,FrameworkElement.MarginProperty,margin);
            if (jump) { SetOffset(revealed ? 0 : 1,false); UpdateSidebarInput(); }
            else if (!revealed) SetOffset(1,false);
        }

        private static void OnSidebarSizeChanged(object sender,SizeChangedEventArgs e) { if (measuring) return; Position(false); if (lookActive) UpdateFloatingInsets(); }

        // 0 = shown, 1 = hidden past the window edge.
        private static void SetOffset(double hiddenFraction,bool animate)
        {
            if (slide == null || sidebar == null) return;
            var dock = DockPanel.GetDock(sidebar); var scale = current?.SidebarScale ?? 1;
            var width = natural.Width * scale + baseMargin.Left + baseMargin.Right; var height = natural.Height * scale + baseMargin.Top + baseMargin.Bottom;
            var x = dock == Dock.Left ? -width : dock == Dock.Right ? width : 0; var y = dock == Dock.Top ? -height : dock == Dock.Bottom ? height : 0;
            // Owner report (FusionZ, glass dock at the bottom: it only moved a little down): themes keep space between the
            // area the sidebar sits in and the window's edge (rounded corners, resize border), so moving it by its own size
            // left it in sight. Hidden, it goes past the window's real edge, with room for the glass dock's shadow.
            try
            {
                if (window != null && window.ActualWidth > 0 && sidebar.IsVisible)
                {
                    var bounds = sidebar.TransformToAncestor(window).TransformBounds(new Rect(sidebar.RenderSize));
                    bounds.Offset(-slide.X,-slide.Y); // where it sits without the slide
                    const double shadow = 32;
                    switch (dock)
                    {
                        case Dock.Left: x = Math.Min(x,-(bounds.Right + shadow)); break;
                        case Dock.Right: x = Math.Max(x,window.ActualWidth - bounds.Left + shadow); break;
                        case Dock.Top: y = Math.Min(y,-(bounds.Bottom + shadow)); break;
                        default: y = Math.Max(y,window.ActualHeight - bounds.Top + shadow); break;
                    }
                }
            }
            catch (InvalidOperationException) { }
            Animate(TranslateTransform.XProperty,x * hiddenFraction,animate); Animate(TranslateTransform.YProperty,y * hiddenFraction,animate);
        }

        private static void Animate(DependencyProperty property,double to,bool animate)
        {
            if (!animate) { slide.BeginAnimation(property,null); slide.SetValue(property,to); return; }
            slide.BeginAnimation(property,new DoubleAnimation(to,TimeSpan.FromMilliseconds(180)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        }

        private static void Slide(bool show)
        {
            if (!sliding) return;
            revealed = show; hideTimer?.Stop();
            UpdateSidebarInput();
            SetOffset(show ? 0 : 1,true);
        }

        private static void UpdateSidebarInput()
        {
            Set(sidebar,UIElement.IsHitTestVisibleProperty,revealed);
            if (revealed) Give(sidebar,UIElement.IsEnabledProperty);
            else Set(sidebar,UIElement.IsEnabledProperty,false);
        }

        private static Brush themeSurfaceBrush;

        // A background that is its full color at the window edge and clear toward the dashboard, fading over `length` of
        // the sidebar (null when the brush has no color to fade: an image).
        public static Brush FadeBrush(Brush source,Dock dock,double length)
        {
            Color color;
            if (source is SolidColorBrush solid) color = solid.Color;
            else if (source is GradientBrush gradient && gradient.GradientStops.Count > 0) color = gradient.GradientStops[gradient.GradientStops.Count - 1].Color;
            else return null;
            color.A = (byte)Math.Round(color.A * Math.Max(0,Math.Min(1,source.Opacity)));
            length = Math.Max(.1,Math.Min(1,length));
            var clear = Color.FromArgb(0,color.R,color.G,color.B);
            var start = dock == Dock.Left ? new Point(0,.5) : dock == Dock.Right ? new Point(1,.5) : dock == Dock.Top ? new Point(.5,0) : new Point(.5,1);
            var end = new Point(1 - start.X,1 - start.Y);
            var brush = new LinearGradientBrush { StartPoint = start,EndPoint = end };
            brush.GradientStops.Add(new GradientStop(color,0));
            brush.GradientStops.Add(new GradientStop(color,1 - length));
            brush.GradientStops.Add(new GradientStop(clear,1));
            brush.Freeze();
            return brush;
        }

        // The element that paints the sidebar's background: the root of its template (Border or Panel in every theme
        // checked), else the control itself.
        private static Tuple<DependencyObject,DependencyProperty> Surface(FrameworkElement element)
        {
            var root = VisualTreeHelper.GetChildrenCount(element) > 0 ? VisualTreeHelper.GetChild(element,0) : null;
            if (root is Border) return Tuple.Create(root,Border.BackgroundProperty);
            if (root is Panel) return Tuple.Create(root,Panel.BackgroundProperty);
            if (element is Control) return Tuple.Create((DependencyObject)element,Control.BackgroundProperty);
            return null;
        }

        private static Brush ColorBrush(string text,double opacity)
        {
            Color color;
            try { color = (Color)ColorConverter.ConvertFromString(text); } catch (Exception) { color = Color.FromRgb(0x10,0x14,0x18); }
            color.A = (byte)Math.Round(255 * Math.Max(0,Math.Min(1,opacity)) * color.A / 255d);
            var brush = new SolidColorBrush(color); brush.Freeze(); return brush;
        }

        // ------------------------------------------------------------------ caption strip (window title and buttons)

        private static FrameworkElement[] CaptionButtons()
        {
            if (captionButtons == null || captionButtons.Any(button => button != null && !button.IsLoaded))
                captionButtons = new[] { "PART_ButtonMinimize","PART_ButtonMaximize","PART_ButtonClose" }.Select(name => PlayniteWindowArea.Part(window,name)).Where(button => button != null).ToArray();
            return captionButtons;
        }

        private static void ApplyCaption()
        {
            var title = PlayniteWindowArea.Part(window,"PART_TextTitle");
            if (title != null) { if (HideCaption) Set(title,UIElement.VisibilityProperty,Visibility.Collapsed); else if (current.HideWindowTitle) Set(title,UIElement.VisibilityProperty,Visibility.Hidden); else Give(title,UIElement.VisibilityProperty); }
            ApplyDragStrip();
            if (title is TextBlock text)
            {
                if (current.UseTitleColor) Set(text,TextBlock.ForegroundProperty,ColorBrush(current.TitleColor,1)); else Give(text,TextBlock.ForegroundProperty);
                if (current.TitleSize > 0) Set(text,TextBlock.FontSizeProperty,current.TitleSize); else Give(text,TextBlock.FontSizeProperty);
            }
            var look = new IconLook { Horizontal = true, Scale = current.CaptionButtonScale, Spacing = current.CaptionButtonSpacing, Zoom = current.CaptionHoverZoom, Glow = current.CaptionGlow, GlowColor = current.CaptionGlowColor, GlowSize = 12 };
            if (current.UseCaptionButtonColors) { look.Normal = current.CaptionButtonColor; look.Hover = current.CaptionButtonHoverColor; }
            var buttons = CaptionButtons();
            foreach (var button in buttons) { if (HideCaption) Set(button,UIElement.VisibilityProperty,Visibility.Collapsed); else Give(button,UIElement.VisibilityProperty); }
            foreach (var button in buttons)
            {
                if (!look.Changes) { Give(button,FrameworkElement.StyleProperty); continue; }
                var key = Tuple.Create((DependencyObject)button,FrameworkElement.StyleProperty);
                if (!captionBaseStyles.ContainsKey(button) || !saved.ContainsKey(key)) captionBaseStyles[button] = button.Style;
                Set(button,FrameworkElement.StyleProperty,IconStyle(button.GetType(),captionBaseStyles[button],look));
            }
            // Their row: on the left (the title moves to the right) and/or close first (the row reads right to left).
            var row = buttons.Length == 0 ? null : VisualTreeHelper.GetParent(buttons[0]) as FrameworkElement;
            if (row != null)
            {
                if (current.CaptionButtonsLeft && VisualTreeHelper.GetParent(row) is DockPanel) { Set(row,DockPanel.DockProperty,Dock.Left); if (title != null && VisualTreeHelper.GetParent(title) is DockPanel) Set(title,DockPanel.DockProperty,Dock.Right); }
                else { Give(row,DockPanel.DockProperty); if (title != null) Give(title,DockPanel.DockProperty); }
                if (current.CaptionCloseFirst) Set(row,FrameworkElement.FlowDirectionProperty,FlowDirection.RightToLeft); else Give(row,FrameworkElement.FlowDirectionProperty);
            }
            UpdateCaption(false);
        }

        // Hidden top bar: the window's drag area (WindowChrome.CaptionHeight, 25-66 px in the themes) shrinks to a thin strip,
        // so the dashboard below it gets the clicks. The theme's chrome comes back with the option off.
        public static bool TopBarHidden => lookActive && current != null && HideCaption && window != null;
        private static System.Windows.Shell.WindowChrome hiddenChrome;
        private static void ApplyDragStrip()
        {
            var key = Tuple.Create((DependencyObject)window,System.Windows.Shell.WindowChrome.WindowChromeProperty);
            if (!HideCaption) { Give(window,System.Windows.Shell.WindowChrome.WindowChromeProperty); hiddenChrome = null; return; }
            var theme = saved.ContainsKey(key) ? themeChrome : System.Windows.Shell.WindowChrome.GetWindowChrome(window);
            if (!saved.ContainsKey(key)) themeChrome = theme;
            if (theme == null) return;
            if (hiddenChrome == null || hiddenChrome.CaptionHeight != current.DragStripHeight)
                hiddenChrome = new System.Windows.Shell.WindowChrome { CaptionHeight = current.DragStripHeight,CornerRadius = theme.CornerRadius,GlassFrameThickness = theme.GlassFrameThickness,
                    ResizeBorderThickness = theme.ResizeBorderThickness,UseAeroCaptionButtons = theme.UseAeroCaptionButtons,NonClientFrameEdges = theme.NonClientFrameEdges };
            Set(window,System.Windows.Shell.WindowChrome.WindowChromeProperty,hiddenChrome);
        }
        private static System.Windows.Shell.WindowChrome themeChrome;

        private static void UpdateCaption(bool near)
        {
            var buttons = CaptionButtons();
            foreach (var button in buttons)
            {
                if (current == null || current.CaptionButtons == CaptionButtonsMode.Visible) { Give(button,UIElement.OpacityProperty); continue; }
                Set(button,UIElement.OpacityProperty,near ? 1d : current.CaptionButtons == CaptionButtonsMode.OnHover ? 0d : current.CaptionButtonsOpacity);
            }
        }

        private static bool NearCaption(Point point)
        {
            var buttons = CaptionButtons(); if (buttons.Length == 0) return false;
            var area = Rect.Empty;
            foreach (var button in buttons) { try { area.Union(button.TransformToAncestor(window).TransformBounds(new Rect(button.RenderSize))); } catch (InvalidOperationException) { } }
            if (area.IsEmpty) return false;
            area.Inflate(40,20);
            return area.Contains(point);
        }

        // ------------------------------------------------------------------ icon colors

        // What StartPage changes on a bar's buttons. Null colors keep the theme's.
        private sealed class IconLook
        {
            public string Normal, Hover, Selected, GlowColor;
            public double Scale = 1, Spacing = -1, Opacity = 1, Zoom = 1, GlowSize = 14;
            public bool Horizontal;
            public IconGlowMode Glow;
            // Glass dock: StartPage's own rounded button (the theme's icon inside) with a highlight behind the open view.
            public ControlTemplate Template; public Brush SelectedBackground, HoverBackground; public double Size;
            public bool Changes => Normal != null || Scale != 1 || Spacing >= 0 || Opacity < 1 || Zoom > 1 || Glow != IconGlowMode.Off || Template != null;
        }

        // A style on top of the theme's: the theme's look stays; StartPage only adds what is set (icon colors with hover and
        // selected colors, size, spacing, opacity, zoom and glow under the mouse). Later triggers win over the theme's.
        private static Style IconStyle(Type type,Style theme,IconLook look)
        {
            var style = new Style(type,theme != null && theme.TargetType.IsAssignableFrom(type) ? theme : null);
            var over = new Trigger { Property = UIElement.IsMouseOverProperty,Value = true };
            var selected = new DataTrigger { Binding = new Binding("Selected"),Value = true };
            if (look.Normal != null)
            {
                style.Setters.Add(new Setter(Control.ForegroundProperty,ColorBrush(look.Normal,1)));
                if (look.Selected != null) selected.Setters.Add(new Setter(Control.ForegroundProperty,ColorBrush(look.Selected,1)));
                over.Setters.Add(new Setter(Control.ForegroundProperty,ColorBrush(look.Hover ?? look.Normal,1)));
            }
            if (look.Scale != 1) style.Setters.Add(new Setter(FrameworkElement.LayoutTransformProperty,new ScaleTransform(look.Scale,look.Scale)));
            if (look.Spacing >= 0) style.Setters.Add(new Setter(FrameworkElement.MarginProperty,look.Horizontal ? new Thickness(look.Spacing / 2,0,look.Spacing / 2,0) : new Thickness(0,look.Spacing / 2,0,look.Spacing / 2)));
            if (look.Opacity < 1) { style.Setters.Add(new Setter(UIElement.OpacityProperty,look.Opacity)); over.Setters.Add(new Setter(UIElement.OpacityProperty,1d)); selected.Setters.Add(new Setter(UIElement.OpacityProperty,1d)); }
            if (look.Zoom > 1)
            {
                style.Setters.Add(new Setter(UIElement.RenderTransformOriginProperty,new Point(.5,.5)));
                over.Setters.Add(new Setter(UIElement.RenderTransformProperty,new ScaleTransform(look.Zoom,look.Zoom)));
            }
            if (look.Glow != IconGlowMode.Off)
            {
                Color color; try { color = (Color)ColorConverter.ConvertFromString(look.GlowColor); } catch (Exception) { color = Colors.White; }
                var glow = new System.Windows.Media.Effects.DropShadowEffect { ShadowDepth = 0,BlurRadius = look.GlowSize,Color = color,Opacity = .9 }; glow.Freeze();
                if (look.Glow == IconGlowMode.Always) style.Setters.Add(new Setter(UIElement.EffectProperty,glow)); else over.Setters.Add(new Setter(UIElement.EffectProperty,glow));
            }
            if (look.Template != null)
            {
                style.Setters.Add(new Setter(Control.TemplateProperty,look.Template));
                style.Setters.Add(new Setter(Control.BackgroundProperty,Brushes.Transparent));
                style.Setters.Add(new Setter(Control.BorderThicknessProperty,new Thickness(0)));
                // Owner report (Glassnite Desktop): without a size of its own each button filled the window.
                if (look.Size > 0) { style.Setters.Add(new Setter(FrameworkElement.WidthProperty,look.Size)); style.Setters.Add(new Setter(FrameworkElement.HeightProperty,look.Size)); }
                if (look.SelectedBackground != null) selected.Setters.Add(new Setter(Control.BackgroundProperty,look.SelectedBackground));
                if (look.HoverBackground != null) over.Setters.Add(new Setter(Control.BackgroundProperty,look.HoverBackground));
            }
            if (look.Selected != null && selected.Setters.Count > 0) style.Triggers.Add(selected);
            if (over.Setters.Count > 0) style.Triggers.Add(over);
            style.Seal();
            return style;
        }

        private static IconLook SidebarLook(PlayniteChromeSettings settings)
        {
            var dock = sidebar == null ? Dock.Left : DockPanel.GetDock(sidebar);
            var look = new IconLook { Horizontal = dock == Dock.Top || dock == Dock.Bottom, Scale = settings.SidebarButtonScale, Spacing = settings.SidebarButtonSpacing, Opacity = settings.SidebarIconOpacity,
                Glow = settings.SidebarIconGlow, GlowColor = settings.SidebarGlowColor, GlowSize = settings.SidebarGlowSize, Selected = string.Empty };
            // Floating sidebars keep the theme's distance between the buttons when the column becomes a row.
            if (look.Spacing < 0 && floating && IsTurned(dock) && floatingSpacing > 0) look.Spacing = floatingSpacing;
            if (settings.UseSidebarIconColors) { look.Normal = settings.SidebarIconColor; look.Hover = settings.SidebarIconHoverColor; look.Selected = settings.SidebarIconSelectedColor; }
            if (settings.SidebarStyle == SidebarStyleKind.GlassDock)
            {
                look.Template = GlassButtonTemplate(settings.DockButtonRadius); look.Size = settings.DockButtonSize;
                look.SelectedBackground = ColorBrush(settings.DockHighlightColor,settings.DockHighlightOpacity);
                look.HoverBackground = ColorBrush(settings.DockHighlightColor,settings.DockHighlightOpacity * .5);
            }
            return look;
        }

        // The glass dock's button: a rounded highlight with the theme's icon (the button's content, set by Playnite) and the
        // progress bar Playnite looks for (PART_ProgressStatus).
        private static ControlTemplate GlassButtonTemplate(double radius)
        {
            var xaml = "<ControlTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" TargetType=\"ContentControl\">"
                + "<Grid Background=\"Transparent\"><Border x:Name=\"GlassDockHighlight\" Background=\"{TemplateBinding Background}\" CornerRadius=\"" + radius.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\" Margin=\"2\"/>"
                + "<ProgressBar x:Name=\"PART_ProgressStatus\" Background=\"Transparent\" BorderThickness=\"0\" Opacity=\".35\" Margin=\"4\"/>"
                + "<Viewbox Margin=\"9\"><ContentPresenter/></Viewbox></Grid></ControlTemplate>";
            return (ControlTemplate)System.Windows.Markup.XamlReader.Parse(xaml);
        }

        // The glass dock's frame on the sidebar's template root (a Border in every theme checked): rounded, tinted, with a
        // border, a soft shadow and a gap from the window edge; optionally only as long as its buttons.
        private static Border GlassFrame(out bool inner)
        {
            var root = VisualTreeHelper.GetChildrenCount(sidebar) > 0 ? VisualTreeHelper.GetChild(sidebar,0) as Border : null;
            inner = root == null; // the frame is a Border inside the template (Glassnite Desktop: BorderContentHolder in a Grid)
            return root ?? PlayniteWindowArea.Part(sidebar,"BorderContentHolder") as Border;
        }

        private static void ApplyGlassFrame(PlayniteChromeSettings settings,Thickness captionRoom)
        {
            var root = GlassFrame(out var inner);
            var glass = settings.SidebarStyle == SidebarStyleKind.GlassDock && root != null;
            var horizontal = DockPanel.GetDock(sidebar) == Dock.Top || DockPanel.GetDock(sidebar) == Dock.Bottom;
            if (!glass)
            {
                // An inner frame's padding may be turned to the sidebar's side (ApplyDecorations); its background is the glass's only.
                if (root != null) foreach (var property in inner ? new[] { Border.CornerRadiusProperty,Border.BorderBrushProperty,Border.BorderThicknessProperty,UIElement.EffectProperty,FrameworkElement.MarginProperty,Border.BackgroundProperty }
                    : new[] { Border.CornerRadiusProperty,Border.BorderBrushProperty,Border.BorderThicknessProperty,UIElement.EffectProperty,FrameworkElement.MarginProperty,Border.PaddingProperty }) Give(root,property);
                Give(sidebar,FrameworkElement.VerticalAlignmentProperty); Give(sidebar,FrameworkElement.HorizontalAlignmentProperty);
                glassStatus = settings.SidebarStyle == SidebarStyleKind.GlassDock ? " Glass dock: this theme's sidebar has no frame to round." : string.Empty;
                return;
            }
            glassStatus = " Glass dock applied.";
            var gap = settings.DockGap;
            Set(root,Border.CornerRadiusProperty,new CornerRadius(settings.DockCornerRadius));
            var tint = ((SolidColorBrush)(settings.UseSidebarColor ? ColorBrush(settings.SidebarColor,settings.SidebarColorOpacity) : ColorBrush(PlayniteChromeSettings.GlassColor,PlayniteChromeSettings.GlassOpacity))).Color;
            var top = Color.FromArgb(tint.A,(byte)Math.Min(255,tint.R + 18),(byte)Math.Min(255,tint.G + 18),(byte)Math.Min(255,tint.B + 18));
            Brush fill;
            if (settings.SidebarFade) fill = FadeBrush(new SolidColorBrush(tint),DockPanel.GetDock(sidebar),settings.SidebarFadeLength);
            else { var gradient = new LinearGradientBrush(top,tint,90); gradient.Freeze(); fill = gradient; }
            Set(root,Border.BackgroundProperty,fill);
            Set(root,Border.BorderBrushProperty,ColorBrush(settings.DockBorderColor,settings.DockBorderOpacity));
            Set(root,Border.BorderThicknessProperty,new Thickness(settings.DockBorderThickness));
            if (settings.DockShadow) { var shadow = new System.Windows.Media.Effects.DropShadowEffect { ShadowDepth = 3,BlurRadius = 18,Opacity = .55,Color = Colors.Black,Direction = 270 }; shadow.Freeze(); Set(root,UIElement.EffectProperty,shadow); }
            else Give(root,UIElement.EffectProperty);
            Set(root,FrameworkElement.MarginProperty,new Thickness(gap + captionRoom.Left,gap + captionRoom.Top,gap + captionRoom.Right,gap + captionRoom.Bottom));
            Set(root,Border.PaddingProperty,new Thickness(settings.DockPadding));
            Give(sidebar,Control.PaddingProperty); // the room for the window buttons is in the frame's margin
            if (settings.DockFitButtons)
            {
                if (horizontal) { Set(sidebar,FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center); Give(sidebar,FrameworkElement.VerticalAlignmentProperty); }
                else { Set(sidebar,FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center); Give(sidebar,FrameworkElement.HorizontalAlignmentProperty); }
            }
            else { Give(sidebar,FrameworkElement.VerticalAlignmentProperty); Give(sidebar,FrameworkElement.HorizontalAlignmentProperty); }
        }
        private static string glassStatus = string.Empty;

        // A safety net: a theme whose buttons the glass dock cannot size would make the sidebar cover the window and Playnite
        // unusable (owner report). If the sidebar takes more than half the window, the glass dock is turned off again.
        public static bool CheckSidebarSize()
        {
            var settings = current; if (sidebar == null || window == null || settings == null || settings.SidebarStyle != SidebarStyleKind.GlassDock) return false;
            var dock = DockPanel.GetDock(sidebar); var horizontal = dock == Dock.Top || dock == Dock.Bottom;
            var extent = horizontal ? sidebar.ActualHeight : sidebar.ActualWidth; var room = horizontal ? window.ActualHeight : window.ActualWidth;
            if (room <= 0 || extent <= room * .5) return false;
            LandingPageExtension.logger?.Warn($"Glass dock turned off: the sidebar took {extent:0} of {room:0} px.");
            settings.SidebarStyle = SidebarStyleKind.Theme;
            settings.Status = "The glass dock was turned off: with this theme the sidebar took over the window. " + settings.Status;
            return true;
        }
        private static Thickness captionRoom;

        // ------------------------------------------------------------------ the logo beside or among the buttons

        // Step 25.11 (owner request): Playnite's menu button (the logo) at either edge, just before or after the buttons, or
        // in their middle like a home button. Playnite builds the buttons again on every change, so the logo is not moved
        // into their row: it keeps its place in the theme but takes no room there (a margin of minus its size), and its
        // margin puts it where it belongs, measured from the buttons after every layout pass; for the middle, the button
        // there gets a gap the size of the logo.
        private static FrameworkElement logoSection, logoGapItem;
        private static string logoGapKey;
        private static LogoPlacement logoMode;
        private static bool logoHooked;
        private const double LogoGap = 6;

        private static void ApplyLogoPlacement(PlayniteChromeSettings settings)
        {
            logoMode = settings.SidebarLogoPosition;
            var moves = logoMode == LogoPlacement.BeforeButtons || logoMode == LogoPlacement.AfterButtons || logoMode == LogoPlacement.Center;
            var section = Sections().FirstOrDefault(part => part.IsLogo)?.Element;
            if (!moves || section == null) { StopLogoPlacement(); return; }
            if (!ReferenceEquals(logoSection,section)) { StopLogoPlacement(); logoSection = section; }
            Set(section,Panel.ZIndexProperty,10); // above the buttons' scroll area, so it is drawn and clicked
            if (!logoHooked) { sidebar.LayoutUpdated += PlaceLogo; logoHooked = true; }
            PlaceLogo(null,EventArgs.Empty);
        }

        private static void StopLogoPlacement()
        {
            if (logoHooked && sidebar != null) sidebar.LayoutUpdated -= PlaceLogo;
            logoHooked = false;
            if (logoSection != null) { Give(logoSection,Panel.ZIndexProperty); Give(logoSection,FrameworkElement.MarginProperty); }
            if (logoGapItem != null) Give(logoGapItem,FrameworkElement.MarginProperty);
            logoSection = logoGapItem = null; logoGapKey = null;
        }

        public static FrameworkElement LogoGapButton => logoGapItem;

        private static bool placingLogo;
        private static void PlaceLogo(object sender,EventArgs e)
        {
            if (placingLogo || logoSection == null || sidebar == null || !logoSection.IsLoaded) return;
            placingLogo = true;
            try
            {
                var panel = ButtonsPanel(); var parent = VisualTreeHelper.GetParent(logoSection) as FrameworkElement;
                if (panel == null || parent == null) return;
                var dock = DockPanel.GetDock(sidebar); var horizontal = dock == Dock.Top || dock == Dock.Bottom;
                var items = panel.Children.OfType<FrameworkElement>().Where(item => item.Visibility == Visibility.Visible).ToList();
                var size = horizontal ? logoSection.ActualWidth : logoSection.ActualHeight;
                if (items.Count == 0 || size <= 0) return;
                // The gap in the middle (home button): the first button of the second half gets room for the logo.
                var middle = logoMode == LogoPlacement.Center ? items[items.Count / 2] : null;
                // Owner report: the gap was made while the sidebar was still a column (before it moved to the bottom), so the
                // middle button dropped below the row. The gap follows the sidebar's direction (and the logo's size) now.
                var gapKey = horizontal + "|" + Math.Round(size);
                if (!ReferenceEquals(middle,logoGapItem) || gapKey != logoGapKey) { if (logoGapItem != null) Give(logoGapItem,FrameworkElement.MarginProperty); logoGapItem = null; }
                if (middle != null && logoGapItem == null)
                {
                    var key = Tuple.Create((DependencyObject)middle,FrameworkElement.MarginProperty);
                    var own = saved.ContainsKey(key) ? middle.Margin : middle.Margin;
                    var room = size + LogoGap * 2;
                    Set(middle,FrameworkElement.MarginProperty,horizontal ? new Thickness(own.Left + room,own.Top,own.Right,own.Bottom) : new Thickness(own.Left,own.Top + room,own.Right,own.Bottom));
                    logoGapItem = middle; logoGapKey = gapKey;
                    return; // placed on the next layout pass, with the gap in place
                }
                // Button edges in the logo's parent (layout positions: hover animations do not move them).
                Func<FrameworkElement,Point> origin = item => panel.TranslatePoint(new Point(),parent) + (Vector)VisualTreeHelper.GetOffset(item);
                double target;
                if (logoMode == LogoPlacement.BeforeButtons) { var first = origin(items[0]); target = (horizontal ? first.X : first.Y) - LogoGap - size; }
                else if (logoMode == LogoPlacement.AfterButtons) { var last = items[items.Count - 1]; var end = origin(last); target = (horizontal ? end.X + last.ActualWidth + last.Margin.Right : end.Y + last.ActualHeight + last.Margin.Bottom) + LogoGap; }
                else { var start = origin(middle); target = (horizontal ? start.X - middle.Margin.Left : start.Y - middle.Margin.Top) + LogoGap; }
                // Where its slot starts: its place now, less the margin StartPage gave it.
                var now = (Vector)VisualTreeHelper.GetOffset(logoSection); var margin = logoSection.Margin;
                var slot = horizontal ? now.X - margin.Left : now.Y - margin.Top;
                var offset = target - slot;
                var wanted = horizontal ? new Thickness(offset,margin.Top,-(offset + size),margin.Bottom) : new Thickness(margin.Left,offset,margin.Right,-(offset + size));
                if (Math.Abs(wanted.Left - margin.Left) > .5 || Math.Abs(wanted.Top - margin.Top) > .5 || Math.Abs(wanted.Right - margin.Right) > .5 || Math.Abs(wanted.Bottom - margin.Bottom) > .5)
                    Set(logoSection,FrameworkElement.MarginProperty,wanted);
            }
            catch (InvalidOperationException) { }
            finally { placingLogo = false; }
        }

        // ------------------------------------------------------------------ buttons that grow past the sidebar

        // Step 25.16 (owner report: buttons cut at the dock's edge): the themes put the buttons in a scroll viewer, which cuts
        // everything outside its area, so also a growing or glowing button. While every button fits there is nothing to
        // scroll and the scroll viewer shows them without that area; with too many buttons it scrolls as before.
        private static ControlTemplate openTemplate;
        private static bool overflowHooked;
        private static ScrollViewer ButtonsScroll()
        {
            for (DependencyObject parent = ButtonsPanel(); parent != null && !ReferenceEquals(parent,sidebar); parent = VisualTreeHelper.GetParent(parent)) if (parent is ScrollViewer viewer) return viewer;
            return null;
        }

        private static void ApplyOverflow(PlayniteChromeSettings settings)
        {
            if (settings.SidebarHoverEffect == Models.ShelfHoverEffect.None && settings.SidebarIconGlow == IconGlowMode.Off)
            {
                StopOverflow();
                if (ButtonsScroll() is ScrollViewer scroll) Give(scroll,Control.TemplateProperty);
                return;
            }
            if (!overflowHooked) { sidebar.LayoutUpdated += CheckOverflow; overflowHooked = true; }
            CheckOverflow(null,EventArgs.Empty);
        }

        private static void StopOverflow()
        {
            if (overflowHooked && sidebar != null) sidebar.LayoutUpdated -= CheckOverflow;
            overflowHooked = false;
        }

        private static void CheckOverflow(object sender,EventArgs e)
        {
            var scroll = sidebar == null ? null : ButtonsScroll(); var panel = ButtonsPanel();
            if (scroll == null || panel == null || !scroll.IsArrangeValid || scroll.ActualWidth <= 0 || scroll.ActualHeight <= 0) return;
            var horizontal = !IsVertical(DockPanel.GetDock(sidebar));
            var needed = panel.Children.OfType<UIElement>().Sum(item => horizontal ? item.DesiredSize.Width : item.DesiredSize.Height);
            var fits = needed <= (horizontal ? scroll.ActualWidth : scroll.ActualHeight) + .5;
            var open = openTemplate != null && ReferenceEquals(scroll.Template,openTemplate);
            if (fits == open) return;
            if (!fits) { Give(scroll,Control.TemplateProperty); return; }
            if (openTemplate == null) openTemplate = (ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" TargetType=\"ScrollViewer\"><ContentPresenter Margin=\"{TemplateBinding Padding}\"/></ControlTemplate>");
            Set(scroll,Control.TemplateProperty,openTemplate);
        }

        // ------------------------------------------------------------------ hover animation (the shelves' hover effects)

        private sealed class HoverParts { public ScaleTransform Scale = new ScaleTransform(); public RotateTransform Rotate = new RotateTransform(); public TranslateTransform Move = new TranslateTransform(); public TransformGroup Group; public double[] Target = { 1,0,0,0,1 }; }
        private static readonly Dictionary<FrameworkElement,HoverParts> hoverItems = new Dictionary<FrameworkElement,HoverParts>();
        private static Models.ShelveProperties hoverModel;
        private static bool hoverDisplaced;

        public static int AnimatedButtonCount => hoverItems.Count;
        // The mouse at a point of the window (null = it left), as the window's mouse events report it (tests).
        // ---- the live preview in the extension settings (PlayniteWindowPreview) ----
        private static bool previewReveal;
        // While it is on, a sidebar that hides itself stays shown so its look can be judged.
        public static bool PreviewReveal
        {
            get => previewReveal;
            set
            {
                if (previewReveal == value) return;
                previewReveal = value;
                if (!sliding || sidebar == null) return;
                if (value && !revealed) { revealedByEdge = mouseWasOver = false; Slide(true); } else if (!value && revealed) Slide(false);
            }
        }
        // The mouse over the preview, as a point in Playnite's window (null: it left).
        public static void PreviewMouse(Point? point) { if (point.HasValue) MouseAt(point.Value); else MouseLeft(); }
        // The part of the window with the sidebar's buttons, for a close-up; empty when there is none.
        public static Rect ButtonsArea()
        {
            var panel = ButtonsPanel(); if (panel == null || window == null || !panel.IsVisible || panel.ActualWidth <= 0 || panel.ActualHeight <= 0) return Rect.Empty;
            try
            {
                var area = panel.TransformToAncestor(window).TransformBounds(new Rect(panel.RenderSize));
                foreach (var part in Sections().Where(part => part.IsLogo && part.Element.IsVisible)) area.Union(part.Element.TransformToAncestor(window).TransformBounds(new Rect(part.Element.RenderSize)));
                return area;
            }
            catch (InvalidOperationException) { return Rect.Empty; }
        }
        public static void HoverAt(Point? point) { if (hoverModel != null && lookActive) UpdateHover(point); }

        // Asked for on every layout pass and mouse move: the sidebar is searched only when its template was replaced.
        private static Panel buttonsPanel; private static FrameworkElement buttonsPanelOwner;
        private static Panel ButtonsPanel()
        {
            if (sidebar == null) { buttonsPanel = null; buttonsPanelOwner = null; return null; }
            if (ReferenceEquals(buttonsPanelOwner,sidebar) && buttonsPanel?.IsLoaded == true && sidebar.IsAncestorOf(buttonsPanel)) return buttonsPanel;
            buttonsPanelOwner = sidebar; return buttonsPanel = PlayniteWindowArea.Part(sidebar,"PART_PanelSideBarItems") as Panel;
        }

        private static void ApplyHoverModel(PlayniteChromeSettings settings)
        {
            if (settings.SidebarHoverEffect == Models.ShelfHoverEffect.None) { StopHover(); hoverModel = null; return; }
            hoverModel = new Models.ShelveProperties { HoverEffect = settings.SidebarHoverEffect,HoverScale = settings.SidebarHoverZoom,HoverLift = settings.SidebarHoverLift,
                HoverRadius = settings.SidebarHoverReach,HoverTilt = settings.SidebarHoverTilt,HoverDirection = Models.ShelfHoverDirection.Up };
        }

        // Moves every button the way the shelves move their covers: the hovered one by the effect, its neighbors by the reach
        // (Dock, Wave, Spread, Spotlight). "Up" is away from the window edge the sidebar sits on.
        private static void UpdateHover(Point? point)
        {
            var panel = ButtonsPanel();
            if (hoverModel == null || panel == null || current == null) return;
            var dock = DockPanel.GetDock(sidebar); var horizontal = dock == Dock.Top || dock == Dock.Bottom;
            Point? local = null;
            try { if (point.HasValue) local = window.TranslatePoint(point.Value,panel); } catch (InvalidOperationException) { }
            var area = new Rect(panel.RenderSize); area.Inflate(horizontal ? 8 : 24,horizontal ? 24 : 8);
            var inside = local.HasValue && area.Contains(local.Value) && (!sliding || revealed);
            if (!inside && !hoverDisplaced) return;
            hoverDisplaced = inside;
            foreach (var item in panel.Children.OfType<FrameworkElement>())
            {
                if (!item.IsVisible) continue;
                var offset = VisualTreeHelper.GetOffset(item);
                var size = Math.Max(1,horizontal ? item.ActualWidth : item.ActualHeight);
                var center = (horizontal ? offset.X + item.ActualWidth / 2 : offset.Y + item.ActualHeight / 2);
                var distance = inside ? ((horizontal ? local.Value.X : local.Value.Y) - center) / size : 99;
                var focused = inside && Math.Abs(distance) <= .5;
                var state = Controls.ShelfHoverMath.Evaluate(hoverModel,inside,focused,distance,Math.Max(-1,Math.Min(1,distance * 2)));
                var outward = -state.Lift;
                var x = horizontal ? state.OffsetX : (dock == Dock.Right ? -outward : outward);
                var y = horizontal ? (dock == Dock.Bottom ? -outward : outward) : state.OffsetX;
                AnimateItem(item,state.Scale,state.Angle,x,y,state.Opacity,dock);
            }
            foreach (var gone in hoverItems.Keys.Where(item => !item.IsLoaded).ToList()) hoverItems.Remove(gone);
        }

        private static void AnimateItem(FrameworkElement item,double scale,double angle,double x,double y,double opacity,Dock dock)
        {
            if (!hoverItems.TryGetValue(item,out var parts))
            {
                if (scale == 1 && angle == 0 && x == 0 && y == 0 && opacity >= 1) return;
                parts = new HoverParts(); parts.Group = new TransformGroup(); parts.Group.Children.Add(parts.Scale); parts.Group.Children.Add(parts.Rotate); parts.Group.Children.Add(parts.Move);
                hoverItems[item] = parts;
            }
            if (!ReferenceEquals(item.RenderTransform,parts.Group))
            {
                item.RenderTransform = parts.Group;
                item.RenderTransformOrigin = dock == Dock.Left ? new Point(0,.5) : dock == Dock.Right ? new Point(1,.5) : dock == Dock.Top ? new Point(.5,0) : new Point(.5,1);
            }
            var target = new[] { scale,angle,x,y,opacity };
            if (target.Zip(parts.Target,(a,b) => Math.Abs(a - b)).All(delta => delta < .002)) return;
            parts.Target = target;
            var duration = TimeSpan.FromMilliseconds(current?.SidebarHoverDuration ?? 160);
            IEasingFunction ease = hoverModel != null && (hoverModel.HoverEffect == Models.ShelfHoverEffect.Bounce || hoverModel.HoverEffect == Models.ShelfHoverEffect.Pop)
                ? (IEasingFunction)new BackEase { EasingMode = EasingMode.EaseOut,Amplitude = .6 } : new CubicEase { EasingMode = EasingMode.EaseOut };
            Func<double,DoubleAnimation> to = value => new DoubleAnimation(value,duration) { EasingFunction = ease };
            parts.Scale.BeginAnimation(ScaleTransform.ScaleXProperty,to(scale)); parts.Scale.BeginAnimation(ScaleTransform.ScaleYProperty,to(scale));
            parts.Rotate.BeginAnimation(RotateTransform.AngleProperty,to(angle));
            parts.Move.BeginAnimation(TranslateTransform.XProperty,to(x)); parts.Move.BeginAnimation(TranslateTransform.YProperty,to(y));
            if (opacity < 1) item.BeginAnimation(UIElement.OpacityProperty,to(opacity * Math.Max(.05,(double)item.GetAnimationBaseValue(UIElement.OpacityProperty))));
            else item.BeginAnimation(UIElement.OpacityProperty,null);
        }

        // Takes every button back at once (option off, look given back, window changed).
        private static void StopHover()
        {
            foreach (var pair in hoverItems.ToList())
            {
                var item = pair.Key;
                try
                {
                    item.BeginAnimation(UIElement.OpacityProperty,null);
                    if (ReferenceEquals(item.RenderTransform,pair.Value.Group)) { item.ClearValue(UIElement.RenderTransformProperty); item.ClearValue(UIElement.RenderTransformOriginProperty); }
                }
                catch (Exception) { }
            }
            hoverItems.Clear(); hoverDisplaced = false;
        }

        // ------------------------------------------------------------------ sidebar position and layout

        private static Dock themeDock;
        // The side Playnite's own settings (or the theme) use.
        public static Dock ThemeDock => themeDock;

        // Moves the sidebar to another side by its own DockPanel.Dock (Playnite's SidebarPosition setting stays as it is) and
        // turns its button row the way the theme does for that side. Gives everything back when it is the theme's side again.
        private static void ApplyPlacement(PlayniteChromeSettings settings)
        {
            if (!saved.ContainsKey(Tuple.Create((DependencyObject)sidebar,DockPanel.DockProperty))) themeDock = DockPanel.GetDock(sidebar);
            var dock = settings.SidebarPosition == SidebarPlacement.Playnite ? themeDock : (Dock)Enum.Parse(typeof(Dock),settings.SidebarPosition.ToString());
            if (dock == themeDock) Give(sidebar,DockPanel.DockProperty); else Set(sidebar,DockPanel.DockProperty,dock);
            var horizontal = dock == Dock.Top || dock == Dock.Bottom;
            var turned = horizontal != (themeDock == Dock.Top || themeDock == Dock.Bottom);
            var panel = PlayniteWindowArea.Part(sidebar,"PART_PanelSideBarItems");
            ScrollViewer scroll = null;
            for (var parent = panel == null ? null : VisualTreeHelper.GetParent(panel); parent != null && !ReferenceEquals(parent,sidebar); parent = VisualTreeHelper.GetParent(parent)) if (parent is ScrollViewer viewer) { scroll = viewer; break; }
            if (panel is StackPanel stack) { if (turned) Set(stack,StackPanel.OrientationProperty,horizontal ? Orientation.Horizontal : Orientation.Vertical); else Give(stack,StackPanel.OrientationProperty); }
            if (panel is WrapPanel wrap) { if (turned) Set(wrap,WrapPanel.OrientationProperty,horizontal ? Orientation.Horizontal : Orientation.Vertical); else Give(wrap,WrapPanel.OrientationProperty); }
            if (scroll != null)
            {
                if (turned)
                {
                    Set(scroll,DockPanel.DockProperty,horizontal ? Dock.Left : Dock.Top);
                    Set(scroll,ScrollViewer.HorizontalScrollBarVisibilityProperty,horizontal ? ScrollBarVisibility.Hidden : ScrollBarVisibility.Disabled);
                    Set(scroll,ScrollViewer.VerticalScrollBarVisibilityProperty,horizontal ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Hidden);
                }
                else { Give(scroll,DockPanel.DockProperty); Give(scroll,ScrollViewer.HorizontalScrollBarVisibilityProperty); Give(scroll,ScrollViewer.VerticalScrollBarVisibilityProperty); }
            }
            ApplySections(settings,horizontal,turned);
            ApplyDecorations(dock,settings.SidebarStyle == SidebarStyleKind.GlassDock);
            if (panel != null)
            {
                var along = horizontal ? FrameworkElement.HorizontalAlignmentProperty : FrameworkElement.VerticalAlignmentProperty;
                var across = horizontal ? FrameworkElement.VerticalAlignmentProperty : FrameworkElement.HorizontalAlignmentProperty;
                Give(panel,across);
                switch (settings.SidebarButtonsAlignment)
                {
                    case ButtonsAlignment.Start: Set(panel,along,horizontal ? (object)HorizontalAlignment.Left : VerticalAlignment.Top); break;
                    case ButtonsAlignment.Center: Set(panel,along,horizontal ? (object)HorizontalAlignment.Center : VerticalAlignment.Center); break;
                    case ButtonsAlignment.End: Set(panel,along,horizontal ? (object)HorizontalAlignment.Right : VerticalAlignment.Bottom); break;
                    default: Give(panel,along); break;
                }
            }
            // Room for the window buttons where the sidebar now sits under them (the theme only does this for its own side).
            var captionLeft = settings.CaptionButtonsLeft;
            var buttons = CaptionButtons();
            var height = buttons.Length == 0 ? 30 : buttons.Max(button => button.ActualHeight) * settings.CaptionButtonScale + 4;
            var width = buttons.Length == 0 ? 120 : buttons.Sum(button => button.ActualWidth + button.Margin.Left + button.Margin.Right) * settings.CaptionButtonScale + 16;
            Thickness? padding = null;
            if ((dock == Dock.Right && !captionLeft && themeDock != Dock.Right) || (dock == Dock.Left && captionLeft)) padding = new Thickness(0,height,0,0);
            else if (dock == Dock.Top && (themeDock != Dock.Top || captionLeft)) padding = captionLeft ? new Thickness(width,0,0,0) : new Thickness(0,0,width,0);
            captionRoom = padding ?? new Thickness();
            if (padding.HasValue) Set(sidebar,Control.PaddingProperty,padding.Value); else Give(sidebar,Control.PaddingProperty);
        }

        // ------------------------------------------------------------------ sidebars that float over the page

        // Owner report (Harmony; Mythos is built the same way): the sidebar is not docked beside the page but floats over it in
        // a panel of its own. Its alignment and width keep it on the theme's side whatever its dock is, and the page leaves
        // room for it with a fixed margin. There the alignment and size are changed too, and the page's margin is moved along.
        private static bool floating;
        private static double floatingExtent, floatingSpacing;
        private static ContentControl floatingContent;
        private static readonly Dictionary<FrameworkElement,double> floatingSizes = new Dictionary<FrameworkElement,double>();
        private static readonly System.ComponentModel.DependencyPropertyDescriptor contentChanges = System.ComponentModel.DependencyPropertyDescriptor.FromProperty(ContentControl.ContentProperty,typeof(ContentControl));

        private static bool IsVertical(Dock dock) => dock == Dock.Left || dock == Dock.Right;
        private static bool IsTurned(Dock dock) => IsVertical(dock) != IsVertical(themeDock);
        private static bool IsSaved(DependencyObject element,DependencyProperty property) => saved.ContainsKey(Tuple.Create(element,property));

        private static void DetectFloating()
        {
            if (floating) return; // until the theme's values are given back (RestoreLook)
            var content = PlayniteWindowArea.Part(window,"PART_ContentView") as ContentControl;
            if (content == null || !(VisualTreeHelper.GetParent(sidebar) is Panel parent) || parent.IsAncestorOf(content) || sidebar.ActualWidth <= 0 || sidebar.ActualHeight <= 0) return;
            floating = true; floatingContent = content;
            floatingExtent = IsVertical(DockPanel.GetDock(sidebar)) ? sidebar.ActualWidth : sidebar.ActualHeight;
            floatingSpacing = 0;
            if (ButtonsPanel()?.Children.OfType<FrameworkElement>().FirstOrDefault() is FrameworkElement button)
                floatingSpacing = IsVertical(DockPanel.GetDock(sidebar)) ? button.Margin.Top + button.Margin.Bottom : button.Margin.Left + button.Margin.Right;
            contentChanges.AddValueChanged(content,OnFloatingContentChanged);
        }

        // After the theme's values were given back.
        private static void StopFloating()
        {
            if (floatingContent != null) contentChanges.RemoveValueChanged(floatingContent,OnFloatingContentChanged);
            floating = false; floatingContent = null; floatingSizes.Clear();
        }

        // After the glass dock, which sets the alignment of a docked sidebar.
        private static void PlaceFloating(PlayniteChromeSettings settings)
        {
            if (!floating) return;
            var dock = DockPanel.GetDock(sidebar); var vertical = IsVertical(dock); var turned = IsTurned(dock);
            var glass = settings.SidebarStyle == SidebarStyleKind.GlassDock;
            var moved = dock != themeDock || glass;
            var across = IsVertical(themeDock) ? FrameworkElement.WidthProperty : FrameworkElement.HeightProperty;
            var along = IsVertical(themeDock) ? FrameworkElement.HeightProperty : FrameworkElement.WidthProperty;
            if (moved)
            {
                var fit = glass && settings.DockFitButtons;
                Set(sidebar,FrameworkElement.HorizontalAlignmentProperty,vertical ? (dock == Dock.Left ? HorizontalAlignment.Left : HorizontalAlignment.Right) : fit ? HorizontalAlignment.Center : HorizontalAlignment.Stretch);
                Set(sidebar,FrameworkElement.VerticalAlignmentProperty,vertical ? (fit ? VerticalAlignment.Center : VerticalAlignment.Stretch) : dock == Dock.Top ? VerticalAlignment.Top : VerticalAlignment.Bottom);
                // The theme's fixed width fits its own column; a row and the glass dock take the size of their buttons.
                if (turned || glass) Set(sidebar,across,double.NaN); else Give(sidebar,across);
            }
            else { Give(sidebar,FrameworkElement.HorizontalAlignmentProperty); Give(sidebar,FrameworkElement.VerticalAlignmentProperty); Give(sidebar,across); }

            // The frames around the buttons: a fixed size follows the turn, and chosen button places need the whole length.
            var panel = ButtonsPanel(); var stretch = settings.SidebarButtonsAlignment != ButtonsAlignment.Theme && moved;
            for (var frame = panel == null ? null : VisualTreeHelper.GetParent(panel) as FrameworkElement; frame != null && !ReferenceEquals(frame,sidebar); frame = VisualTreeHelper.GetParent(frame) as FrameworkElement)
            {
                if (!IsSaved(frame,across)) floatingSizes[frame] = (double)frame.GetValue(across);
                if (turned && floatingSizes.TryGetValue(frame,out var size) && !double.IsNaN(size)) { Set(frame,across,double.NaN); Set(frame,along,size); }
                else { Give(frame,across); Give(frame,along); }
                // Not the scroll area: its place beside the logo is set by ApplyPlacement.
                if (!(frame is DockPanel)) continue;
                if (stretch && !vertical) Set(frame,FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Stretch); else Give(frame,FrameworkElement.HorizontalAlignmentProperty);
                if (stretch && vertical) Set(frame,FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Stretch); else Give(frame,FrameworkElement.VerticalAlignmentProperty);
            }
        }

        private static readonly List<FrameworkElement> insets = new List<FrameworkElement>();
        // The room the page leaves for the sidebar, on the sidebar's side and as wide as it is now; none while it slides away.
        private static void UpdateFloatingInsets()
        {
            if (!floating || sidebar == null || current == null || floatingContent == null) return;
            foreach (var element in insets) Give(element,FrameworkElement.MarginProperty);
            insets.Clear();
            var dock = DockPanel.GetDock(sidebar);
            try { sidebar.UpdateLayout(); } catch (InvalidOperationException) { }
            var extent = (IsVertical(dock) ? sidebar.ActualWidth : sidebar.ActualHeight) * current.SidebarScale;
            if (dock == themeDock && !sliding && Math.Abs(extent - floatingExtent) < 1) return;
            foreach (var element in FloatingInsets().ToList())
            {
                var margin = element.Margin; var room = SideOf(margin,themeDock);
                // What the theme leaves free beyond its sidebar stays free.
                var wanted = sliding ? 0 : extent + Math.Max(0,room - floatingExtent);
                Set(element,FrameworkElement.MarginProperty,new Thickness(dock == Dock.Left ? wanted : 0,dock == Dock.Top ? wanted : 0,dock == Dock.Right ? wanted : 0,dock == Dock.Bottom ? wanted : 0));
                insets.Add(element);
            }
        }

        // The frames around the page, or inside it: Harmony's library leaves the room itself so its background fills the window.
        private static IEnumerable<FrameworkElement> FloatingInsets()
        {
            bool Leaves(FrameworkElement element,double less,double more)
            {
                var margin = element.Margin; var room = SideOf(margin,themeDock);
                return room > 0 && room >= floatingExtent - less && room <= floatingExtent + more && Math.Abs(margin.Left + margin.Top + margin.Right + margin.Bottom - room) < .5;
            }
            var found = false;
            for (DependencyObject parent = VisualTreeHelper.GetParent(floatingContent); parent is FrameworkElement element && !element.IsAncestorOf(sidebar); parent = VisualTreeHelper.GetParent(parent))
                if (Leaves(element,floatingExtent * .5,40)) { found = true; yield return element; }
            if (found) yield break;
            // Only the outermost match, near the top of the view: deeper down the same margin means something else.
            var level = new List<DependencyObject> { floatingContent };
            for (var depth = 0; depth < 14 && level.Count > 0; ++depth)
            {
                var next = new List<DependencyObject>();
                foreach (var parent in level)
                    for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); ++index)
                    {
                        var child = VisualTreeHelper.GetChild(parent,index);
                        if (child is Views.StartPageView) yield break;
                        if (child is FrameworkElement element && Leaves(element,1,1)) { yield return element; yield break; }
                        next.Add(child);
                    }
                level = next;
            }
        }

        // Another view may leave the room in another place; wait until it is laid out.
        private static void OnFloatingContentChanged(object sender,EventArgs e)
            => (sender as DispatcherObject)?.Dispatcher.BeginInvoke(new Action(() => { if (lookActive) UpdateFloatingInsets(); }),DispatcherPriority.Loaded);

        // ------------------------------------------------------------------ the theme's parts around the buttons

        // A block the theme docks beside the buttons: the logo (Playnite's main menu) or a theme extra such as Glassnite
        // Desktop's Options button. Themes stack them in rows for a left/right sidebar and only lay them in one row when
        // Playnite's own setting is Top or Bottom, so a sidebar moved by StartPage would keep them in rows.
        public sealed class SidebarSection { public FrameworkElement Element; public string Name; public string Label; public bool IsLogo; }

        // Every DockPanel between the buttons and the sidebar: its other children are the theme's parts.
        public static List<SidebarSection> Sections(FrameworkElement host = null)
        {
            host = host ?? sidebar;
            var list = new List<SidebarSection>();
            var panel = host == null ? null : PlayniteWindowArea.Part(host,"PART_PanelSideBarItems");
            if (panel == null) return list;
            DependencyObject child = panel;
            for (var parent = VisualTreeHelper.GetParent(panel); parent != null && !ReferenceEquals(parent,host); child = parent,parent = VisualTreeHelper.GetParent(parent))
            {
                if (!(parent is DockPanel dock)) continue;
                foreach (var element in dock.Children.OfType<FrameworkElement>())
                {
                    if (ReferenceEquals(element,child)) continue;
                    var logo = element.Name == "PART_ElemMainMenu" || PlayniteWindowArea.Part(element,"PART_ElemMainMenu") != null;
                    var name = logo ? "logo" : SectionKey(element,list.Count);
                    list.Add(new SidebarSection { Element = element,IsLogo = logo,Name = name,Label = logo ? "Logo (Playnite's main menu)" : Friendly(name) });
                }
            }
            return list;
        }

        // The theme's parts StartPage can place (not the logo, which has its own option), for the settings page.
        public static List<SidebarSection> CurrentParts()
        {
            var host = sidebar;
            if (host == null) { var main = PlayniteWindowArea.MainWindow(); try { host = main == null ? null : PlayniteWindowArea.Part(main,"PART_Sidebar"); } catch (InvalidOperationException) { } }
            return Sections(host).Where(section => !section.IsLogo).ToList();
        }

        private static string SectionKey(FrameworkElement element,int index)
        {
            if (!string.IsNullOrEmpty(element.Name)) return element.Name;
            var named = Descendants(element).OfType<FrameworkElement>().FirstOrDefault(item => !string.IsNullOrEmpty(item.Name));
            return named?.Name ?? element.GetType().Name + index;
        }

        private static IEnumerable<DependencyObject> Descendants(DependencyObject parent)
        {
            for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
            {
                var child = VisualTreeHelper.GetChild(parent,index); yield return child;
                foreach (var nested in Descendants(child)) yield return nested;
            }
        }

        // "GdOptionsHost" -> "Options", "PART_ElemUpdates" -> "Updates".
        private static string Friendly(string name)
        {
            var text = name;
            foreach (var prefix in new[] { "PART_Elem","PART_","Gd","Elem" }) if (text.StartsWith(prefix,StringComparison.Ordinal) && text.Length > prefix.Length) { text = text.Substring(prefix.Length); break; }
            foreach (var suffix in new[] { "Host","Holder","Panel","Container" }) if (text.EndsWith(suffix,StringComparison.Ordinal) && text.Length > suffix.Length) { text = text.Substring(0,text.Length - suffix.Length); break; }
            return System.Text.RegularExpressions.Regex.Replace(text,"(?<=[a-z])(?=[A-Z])"," ");
        }

        private static readonly Dictionary<FrameworkElement,Dock> sectionThemeDock = new Dictionary<FrameworkElement,Dock>();
        private static readonly Dictionary<FrameworkElement,Size> sectionThemeSize = new Dictionary<FrameworkElement,Size>();

        // Puts each part in the button row (Top/Bottom) or column (Left/Right): before or after the buttons, as the theme has
        // it, or hidden (not the logo: it is the way to Playnite's main menu). A part keeps the theme's size across the row.
        private static void ApplySections(PlayniteChromeSettings settings,bool horizontal,bool turned)
        {
            foreach (var section in Sections())
            {
                var element = section.Element;
                if (!saved.ContainsKey(Tuple.Create((DependencyObject)element,DockPanel.DockProperty))) sectionThemeDock[element] = DockPanel.GetDock(element);
                var sizeKey = Tuple.Create((DependencyObject)element,FrameworkElement.HeightProperty);
                if (!saved.ContainsKey(sizeKey) && !saved.ContainsKey(Tuple.Create((DependencyObject)element,FrameworkElement.WidthProperty))) sectionThemeSize[element] = new Size(element.Width,element.Height);
                if (!saved.ContainsKey(Tuple.Create((DependencyObject)element,FrameworkElement.MarginProperty))) themeMargins[element] = element.Margin;
                var theme = sectionThemeDock.TryGetValue(element,out var known) ? known : DockPanel.GetDock(element);
                var placement = section.IsLogo ? (settings.SidebarLogoPosition == LogoPlacement.End ? PartPlacement.After : PartPlacement.Theme)
                    : settings.SidebarParts.FirstOrDefault(rule => rule.Name == section.Name)?.Placement ?? PartPlacement.Theme;
                if (placement == PartPlacement.Hidden && !section.IsLogo) Set(element,UIElement.VisibilityProperty,Visibility.Collapsed); else Give(element,UIElement.VisibilityProperty);
                Dock? target = null;
                if (placement == PartPlacement.Before) target = horizontal ? Dock.Left : Dock.Top;
                else if (placement == PartPlacement.After) target = horizontal ? Dock.Right : Dock.Bottom;
                else if (turned) target = theme == Dock.Top ? Dock.Left : theme == Dock.Bottom ? Dock.Right : theme == Dock.Left ? Dock.Top : Dock.Bottom;
                if (target.HasValue && target.Value != theme) Set(element,DockPanel.DockProperty,target.Value); else Give(element,DockPanel.DockProperty);
                // A part's size and spacing turn with the sidebar: its fixed row height (Glassnite Desktop: 66 px around a 40 px
                // button) becomes its width in the row, so the end buttons keep the same distance from the ends of the row as
                // they had from the ends of the column (owner report: they sat under the pill's rounded ends), and its margins
                // follow (what was below it is now beside it).
                var themeSize = sectionThemeSize.TryGetValue(element,out var size) ? size : new Size(double.NaN,double.NaN);
                if (turned)
                {
                    var along = horizontal ? themeSize.Height : themeSize.Width;
                    Set(element,horizontal ? FrameworkElement.HeightProperty : FrameworkElement.WidthProperty,double.NaN);
                    if (double.IsNaN(along)) Give(element,horizontal ? FrameworkElement.WidthProperty : FrameworkElement.HeightProperty);
                    else Set(element,horizontal ? FrameworkElement.WidthProperty : FrameworkElement.HeightProperty,along);
                    if (themeMargins.TryGetValue(element,out var margin)) Set(element,FrameworkElement.MarginProperty,Turn(margin,themeDock,DockPanel.GetDock(sidebar)));
                }
                else { Give(element,FrameworkElement.HeightProperty); Give(element,FrameworkElement.WidthProperty); Give(element,FrameworkElement.MarginProperty); }
            }
            partCount = Sections().Count;
        }
        private static int partCount;

        // The theme's decorations around the sidebar (Glassnite Desktop's pill: a margin on three sides, none on the content
        // side) and the frame's padding are turned to the new side; under the glass dock the decorations are hidden.
        private static readonly Dictionary<FrameworkElement,Thickness> themeMargins = new Dictionary<FrameworkElement,Thickness>();
        private static void ApplyDecorations(Dock dock,bool glass)
        {
            var root = VisualTreeHelper.GetChildrenCount(sidebar) > 0 ? VisualTreeHelper.GetChild(sidebar,0) as Panel : null;
            var panel = ButtonsPanel();
            if (root != null)
                foreach (var decoration in root.Children.OfType<FrameworkElement>().Where(element => panel == null || !element.IsAncestorOf(panel)))
                {
                    var key = Tuple.Create((DependencyObject)decoration,FrameworkElement.MarginProperty);
                    if (!saved.ContainsKey(key)) themeMargins[decoration] = decoration.Margin;
                    if (dock != themeDock && themeMargins.TryGetValue(decoration,out var margin)) Set(decoration,FrameworkElement.MarginProperty,Turn(margin,themeDock,dock)); else Give(decoration,FrameworkElement.MarginProperty);
                    if (glass) Set(decoration,UIElement.VisibilityProperty,Visibility.Hidden); else Give(decoration,UIElement.VisibilityProperty);
                }
            if (PlayniteWindowArea.Part(sidebar,"BorderContentHolder") is Border holder && !ReferenceEquals(holder,root))
            {
                var key = Tuple.Create((DependencyObject)holder,Border.PaddingProperty);
                if (!saved.ContainsKey(key)) themeMargins[holder] = holder.Padding;
                if (dock != themeDock && !glass && themeMargins.TryGetValue(holder,out var padding)) Set(holder,Border.PaddingProperty,Turn(padding,themeDock,dock)); else if (!glass) Give(holder,Border.PaddingProperty);
            }
        }

        private static double SideOf(Thickness value,Dock side) => side == Dock.Left ? value.Left : side == Dock.Right ? value.Right : side == Dock.Top ? value.Top : value.Bottom;
        private static Dock Opposite(Dock side) => side == Dock.Left ? Dock.Right : side == Dock.Right ? Dock.Left : side == Dock.Top ? Dock.Bottom : Dock.Top;

        // The same thickness for a sidebar on another side: what was at the window edge stays at the edge, what faced the
        // content keeps facing it, and the two other sides follow.
        public static Thickness Turn(Thickness value,Dock from,Dock to)
        {
            var edge = SideOf(value,from); var inner = SideOf(value,Opposite(from));
            var vertical = from == Dock.Left || from == Dock.Right;
            var first = vertical ? value.Top : value.Left; var second = vertical ? value.Bottom : value.Right;
            var result = to == Dock.Left || to == Dock.Right ? new Thickness(0,first,0,second) : new Thickness(first,0,second,0);
            switch (to)
            {
                case Dock.Left: result.Left = edge; result.Right = inner; break;
                case Dock.Right: result.Right = edge; result.Left = inner; break;
                case Dock.Top: result.Top = edge; result.Bottom = inner; break;
                default: result.Bottom = edge; result.Top = inner; break;
            }
            return result;
        }

        private static readonly Dictionary<FrameworkElement,Style> captionBaseStyles = new Dictionary<FrameworkElement,Style>();
        private static FrameworkElement iconStyleHost; private static object iconStyleKey; private static object iconStylePrevious; private static Style iconStyleTheme;

        // Playnite builds the sidebar buttons again on every change, so the style goes in the sidebar's resources as the
        // buttons' implicit style (it reaches new buttons too) and is removed to give the theme's style back.
        private static void ApplyIconStyle(PlayniteChromeSettings settings)
        {
            var look = SidebarLook(settings);
            if (!look.Changes) { RemoveIconStyle(); return; }
            var type = SidebarItemType(); if (type == null) return;
            if (!ReferenceEquals(iconStyleHost,sidebar) || !Equals(iconStyleKey,type))
            {
                RemoveIconStyle();
                iconStyleHost = sidebar; iconStyleKey = type;
                iconStylePrevious = sidebar.Resources.Contains(type) ? sidebar.Resources[type] : null;
                iconStyleTheme = sidebar.TryFindResource(type) as Style;
            }
            sidebar.Resources[type] = IconStyle(type,iconStyleTheme,look);
        }

        private static void RemoveIconStyle()
        {
            if (iconStyleHost == null) return;
            try { if (iconStylePrevious != null) iconStyleHost.Resources[iconStyleKey] = iconStylePrevious; else iconStyleHost.Resources.Remove(iconStyleKey); }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"The sidebar icon colors could not be given back."); }
            iconStyleHost = null; iconStyleKey = null; iconStylePrevious = null; iconStyleTheme = null;
        }

        private static Type sidebarItemType;
        // Playnite's sidebar button control (Playnite.DesktopApp.Controls.SidebarItem), else the type of the buttons shown.
        private static Type SidebarItemType()
        {
            if (sidebarItemType != null) return sidebarItemType;
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (!assembly.GetName().Name.StartsWith("Playnite.DesktopApp",StringComparison.OrdinalIgnoreCase)) continue;
                try { sidebarItemType = assembly.GetType("Playnite.DesktopApp.Controls.SidebarItem"); } catch (Exception) { }
                if (sidebarItemType != null) return sidebarItemType;
            }
            var panel = sidebar == null ? null : PlayniteWindowArea.Part(sidebar,"PART_PanelSideBarItems") as Panel;
            return panel != null && panel.Children.Count > 0 && panel.Children[0] is Control control ? control.GetType() : null;
        }

        // ------------------------------------------------------------------ sidebar buttons (every Desktop view)

        private static IList Items(Window target)
        {
            if (target == null) return null;
            return Controls.NativeToolbarCatalog.ReadMember(target.DataContext,"SidebarItems") as IList;
        }

        private static string Title(object wrapper) => Controls.NativeToolbarCatalog.ReadMember(wrapper,"Title") as string ?? (Controls.NativeToolbarCatalog.ReadMember(wrapper,"SideItem") as Playnite.SDK.Plugins.SidebarItem)?.Title;

        // Returns how many buttons Playnite has (-1 when the list was not found).
        private static int ApplyButtons()
        {
            var items = Items(window); if (items == null) return -1;
            var rules = current.SidebarButtons.ToList();
            foreach (var wrapper in items.Cast<object>().ToList())
            {
                var item = Controls.NativeToolbarCatalog.ReadMember(wrapper,"SideItem") as Playnite.SDK.Plugins.SidebarItem; if (item == null) continue;
                var title = Title(wrapper);
                var hide = title != OwnTitle && rules.Any(rule => rule.Title == title && rule.Hidden);
                try
                {
                    if (hide) { if (!hiddenItems.ContainsKey(item)) hiddenItems[item] = item.Visible; item.Visible = false; }
                    else if (hiddenItems.TryGetValue(item,out var was)) { item.Visible = was; hiddenItems.Remove(item); }
                }
                catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"A sidebar button could not be shown or hidden."); }
            }
            if (rules.Count == 0) { RestoreOrder(items); return items.Count; }
            if (originalOrder == null) originalOrder = items.Cast<object>().ToList();
            var titles = rules.Select(rule => rule.Title).ToList();
            var start = items.Cast<object>().ToList();
            var desired = start.Select((wrapper,index) => new { wrapper,index,rank = titles.IndexOf(Title(wrapper)) })
                .OrderBy(entry => entry.rank < 0 ? titles.Count + entry.index : entry.rank).Select(entry => entry.wrapper).ToList();
            Reorder(items,desired);
            return items.Count;
        }

        private static void RestoreOrder(IList items)
        {
            if (originalOrder == null) return;
            if (items != null)
            {
                var order = originalOrder;
                var desired = items.Cast<object>().Select((wrapper,index) => new { wrapper,index,rank = order.IndexOf(wrapper) })
                    .OrderBy(entry => entry.rank < 0 ? order.Count + entry.index : entry.rank).Select(entry => entry.wrapper).ToList();
                Reorder(items,desired);
            }
            originalOrder = null;
        }

        // Playnite's Sidebar rebuilds its buttons from the collection on every change (Sidebar.LoadSidebarItems), so
        // moving the view-model items moves the buttons.
        private static void Reorder(IList items,List<object> desired)
        {
            var move = items.GetType().GetMethod("Move",new[] { typeof(int),typeof(int) });
            for (var index = 0; index < desired.Count; index++)
            {
                var at = items.IndexOf(desired[index]); if (at < 0 || at == index) continue;
                try { if (move != null) move.Invoke(items,new object[] { at,index }); else { items.RemoveAt(at); items.Insert(index,desired[index]); } }
                catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Sidebar buttons could not be reordered."); return; }
            }
        }

        // ------------------------------------------------------------------ input

        private static void Attach(Window target)
        {
            window = target;
            window.PreviewMouseMove += OnMouseMove; window.MouseLeave += OnMouseLeave; window.PreviewKeyDown += OnKeyDown;
            if (hideTimer == null) { hideTimer = new DispatcherTimer(); hideTimer.Tick += OnHideTimer; }
        }

        private static void OnMouseMove(object sender,MouseEventArgs e)
        {
            if (window != null) MouseAt(e.GetPosition(window));
        }
        private static void MouseAt(Point point)
        {
            if (!lookActive || window == null || current == null) return;
            if (hoverModel != null) UpdateHover(point);
            if (current.CaptionButtons != CaptionButtonsMode.Visible) UpdateCaption(NearCaption(point));
            if (!sliding || sidebar == null) return;
            if (!revealed)
            {
                if (EdgeRevealAllowed() && AtEdge(point)) { revealedByEdge = true; mouseWasOver = false; Slide(true); }
                return;
            }
            Rect bounds;
            try { bounds = sidebar.TransformToAncestor(window).TransformBounds(new Rect(sidebar.RenderSize)); } catch (InvalidOperationException) { return; }
            bounds.Inflate(16,16);
            if (bounds.Contains(point) || AtEdge(point)) { mouseWasOver = true; hideTimer.Stop(); }
            else if (revealedByEdge || mouseWasOver) StartHide();
        }

        private static void OnMouseLeave(object sender,MouseEventArgs e) => MouseLeft();
        private static void MouseLeft()
        {
            if (!lookActive || current == null) return;
            if (hoverModel != null) UpdateHover(null);
            if (current.CaptionButtons != CaptionButtonsMode.Visible) UpdateCaption(false);
            if (sliding && revealed && (revealedByEdge || mouseWasOver)) StartHide();
        }

        private static void OnKeyDown(object sender,KeyEventArgs e)
        {
            if (!lookActive || !sliding || string.IsNullOrEmpty(Gesture) || e.OriginalSource is TextBoxBase || e.OriginalSource is PasswordBox) return;
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (ShortcutSettings.Matches(Gesture,key,Keyboard.Modifiers) && ToggleSidebar()) e.Handled = true;
        }

        // Hidden mode reveals only with the shortcut; without one it behaves as auto-hide, so the sidebar is never lost.
        // Step 25.12 (owner report): in the dashboard's Edit Mode the window edge is where panels are dragged and resized, so
        // the edge does not bring the sidebar in then (the shortcut still does). Replaceable in tests.
        public static Func<bool> EditModeActive = () => LandingPageExtension.Instance?.startPageViewModel?.IsEditMode == true;
        private static bool EdgeRevealAllowed() => (SidebarMode == SidebarDisplayMode.AutoHide || string.IsNullOrEmpty(Gesture)) && !EditModeActive();

        private static bool AtEdge(Point point)
        {
            var edge = current.RevealEdge;
            var width = window.ActualWidth; var height = window.ActualHeight;
            switch (DockPanel.GetDock(sidebar))
            {
                case Dock.Left: return point.X <= edge && point.Y >= 0 && point.Y <= height;
                case Dock.Right: return point.X >= width - edge - 16 && point.Y >= 0 && point.Y <= height; // window resize border
                case Dock.Top: return point.Y <= edge && point.X >= 0 && point.X <= width;
                default: return point.Y >= height - edge - 16 && point.X >= 0 && point.X <= width;
            }
        }

        private static void StartHide()
        {
            if (hideTimer.IsEnabled || previewReveal) return;
            hideTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(1,current?.HideDelay ?? 500));
            hideTimer.Start();
        }

        private static void OnHideTimer(object sender,EventArgs e)
        {
            hideTimer.Stop();
            // Playnite's main menu (opened from the sidebar's logo) keeps it shown while open.
            var menu = sidebar == null ? null : PlayniteWindowArea.Part(sidebar,"PART_ElemMainMenu");
            if (menu?.ContextMenu?.IsOpen == true || (sidebar != null && sidebar.IsMouseOver)) { StartHide(); return; }
            Slide(false);
        }

        // ------------------------------------------------------------------ remembered values

        private static void Set(DependencyObject element,DependencyProperty property,object value)
        {
            var key = Tuple.Create(element,property);
            if (!saved.ContainsKey(key)) saved[key] = LocalValue(element,property);
            if (!Equals(element.GetValue(property),value)) element.SetValue(property,value);
        }

        private static void Give(DependencyObject element,DependencyProperty property)
        {
            var key = Tuple.Create(element,property);
            if (!saved.TryGetValue(key,out var local)) return;
            saved.Remove(key);
            try
            {
                if (local == DependencyProperty.UnsetValue) element.ClearValue(property);
                else if (local is BindingBase binding) BindingOperations.SetBinding(element,property,binding);
                else if (local is ResourceRef reference && element is FrameworkElement framework) framework.SetResourceReference(property,reference.Key);
                else element.SetValue(property,local);
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"A Playnite window value could not be given back."); }
        }

        // A theme's {DynamicResource ...} (the window buttons' Style): remembered by its key and set again the same way.
        private sealed class ResourceRef { public object Key; }
        private static object LocalValue(DependencyObject element,DependencyProperty property)
        {
            var local = element.ReadLocalValue(property);
            if (local is BindingExpressionBase expression) return expression.ParentBindingBase;
            if (local is Expression && local.GetType().Name == "ResourceReferenceExpression")
            {
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
                var resourceKey = local.GetType().GetProperty("ResourceKey",flags)?.GetValue(local) ?? local.GetType().GetField("_resourceKey",flags)?.GetValue(local);
                if (resourceKey != null) return new ResourceRef { Key = resourceKey };
            }
            return local;
        }

        private static string StatusText(int buttons)
        {
            var parts = new List<string>();
            parts.Add(sidebar == null ? "Sidebar: not found in this theme." : $"Sidebar: found, docked {DockPanel.GetDock(sidebar)}" + (saved.ContainsKey(Tuple.Create((DependencyObject)sidebar,DockPanel.DockProperty)) ? $" (moved from {themeDock})." : ".") + (floating ? " It floats over the page in this theme." : string.Empty));
            if (glassStatus.Length > 0 && lookActive) parts[parts.Count - 1] += glassStatus;
            if (sidebar != null && partCount > 0) parts[parts.Count - 1] += $" Theme parts beside the buttons: {partCount} (logo included).";
            parts.Add($"Window buttons: {CaptionButtons().Length} found.");
            parts.Add(buttons < 0 ? "Sidebar buttons: Playnite's list was not found." : $"Sidebar buttons: {buttons}, {hiddenItems.Count} hidden.");
            parts.Add(lookActive ? "Sidebar look and window buttons applied now." : "Sidebar look and window buttons apply while StartPage is open.");
            return string.Join(" ",parts);
        }
    }
}
