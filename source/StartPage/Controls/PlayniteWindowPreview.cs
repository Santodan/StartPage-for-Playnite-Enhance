using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using LandingPage.Utils;

namespace LandingPage.Controls
{
    // Step 25.16 (owner request): Playnite's own window, live, on the Sidebar and top bar page. The settings already change that
    // window right away, but it is behind the settings window. Shows the whole window and a close-up of the sidebar's buttons;
    // the mouse over either one acts like the mouse in Playnite (hover animation, auto-hide).
    // With Dashboard it shows the window only, for the Background and Covers and shelves pages: those need StartPage to be open.
    public sealed class PlayniteWindowPreview : StackPanel
    {
        private const double Gap = 12;
        public bool Dashboard { get; set; }
        private double PictureHeight => Dashboard ? 200 : 170;
        private readonly Button open = new Button { Content = "Show StartPage in Playnite", Padding = new Thickness(10,4,10,4), Margin = new Thickness(0,6,0,0), HorizontalAlignment = HorizontalAlignment.Left, Visibility = Visibility.Collapsed };
        private readonly VisualBrush windowBrush = new VisualBrush { ViewboxUnits = BrushMappingMode.Absolute, Stretch = Stretch.Uniform };
        private readonly VisualBrush closeBrush = new VisualBrush { ViewboxUnits = BrushMappingMode.Absolute, Stretch = Stretch.Uniform };
        private readonly Rectangle whole = new Rectangle(), close = new Rectangle { Margin = new Thickness(Gap,0,0,0), VerticalAlignment = VerticalAlignment.Top };
        private readonly CheckBox reveal = new CheckBox { Content = "Keep the sidebar in view when it hides itself", IsChecked = true, Margin = new Thickness(0,8,0,0), HorizontalAlignment = HorizontalAlignment.Left };
        private readonly SettingsHint message = new SettingsHint();
        // The close-up follows the sidebar while it moves or changes size.
        private readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        private Window window;
        // What the window draws: smaller than the window itself where Windows draws its frame.
        private FrameworkElement root;
        private Rect WindowArea => new Rect(root.RenderSize);
        // Replaceable in tests.
        internal static Func<Window> FindWindow = PlayniteWindowArea.MainWindow;

        public PlayniteWindowPreview()
        {
            whole.Fill = windowBrush; close.Fill = closeBrush; whole.VerticalAlignment = VerticalAlignment.Top;
            var pictures = new StackPanel { Orientation = Orientation.Horizontal }; pictures.Children.Add(whole); pictures.Children.Add(close);
            reveal.SetResourceReference(Control.ForegroundProperty,"TextBrush");
            Children.Add(pictures); Children.Add(reveal); Children.Add(message); Children.Add(open);
            open.Click += (sender,args) => { OpenDashboard(); Refresh(); };
            reveal.Checked += (sender,args) => { if (window != null && !Dashboard) PlayniteChrome.PreviewReveal = true; };
            reveal.Unchecked += (sender,args) => PlayniteChrome.PreviewReveal = false;
            foreach (var picture in new[] { whole,close })
            {
                picture.MouseMove += (sender,args) => { if (!Dashboard) PlayniteChrome.PreviewMouse(ToWindow((Rectangle)sender,args.GetPosition((Rectangle)sender))); };
                picture.MouseLeave += (sender,args) => { if (!Dashboard) PlayniteChrome.PreviewMouse(null); };
            }
            timer.Tick += (sender,args) => Refresh();
            SizeChanged += (sender,args) => Refresh();
            IsVisibleChanged += (sender,args) => { if (IsVisible) Start(); else Stop(); };
            Unloaded += (sender,args) => Stop();
        }

        // Whether the window shows StartPage now, and whether it can be shown without changing the settings being edited (a view
        // that was open before keeps its page). Replaceable in tests.
        internal static Func<bool> IsDashboardOpen = () => LandingPageExtension.Instance?.startPageView?.IsVisible == true;
        internal static Func<bool> CanOpenDashboard = () => LandingPageExtension.Instance?.startPageView != null;
        internal static Action OpenDashboard = () => LandingPageExtension.Instance?.OpenStartPageView();
        internal bool OffersDashboard => open.Visibility == Visibility.Visible;
        internal string Message => message.Text;
        internal Rect CloseUp => closeBrush.Viewbox;
        internal bool IsLive => window != null;

        private void Start()
        {
            if (window != null) return;
            var target = FindWindow();
            var fullscreen = LandingPageExtension.Instance?.PlayniteApi?.ApplicationInfo?.Mode == Playnite.SDK.ApplicationMode.Fullscreen;
            root = target == null || fullscreen || VisualTreeHelper.GetChildrenCount(target) == 0 ? null : VisualTreeHelper.GetChild(target,0) as FrameworkElement;
            // A window cannot show itself.
            if (root == null || ReferenceEquals(Window.GetWindow(this),target)) { Show(false,"The preview needs Playnite's desktop window."); return; }
            window = target; windowBrush.Visual = closeBrush.Visual = root;
            if (!Dashboard)
            {
                if (LandingPageExtension.Instance is LandingPageExtension plugin) plugin.PreviewChrome = true;
                PlayniteChrome.PreviewReveal = reveal.IsChecked == true;
            }
            timer.Start(); Refresh();
        }

        private void Stop()
        {
            if (window == null) return;
            timer.Stop(); window = null; windowBrush.Visual = closeBrush.Visual = null;
            if (Dashboard) return;
            PlayniteChrome.PreviewMouse(null); PlayniteChrome.PreviewReveal = false;
            if (LandingPageExtension.Instance is LandingPageExtension plugin) plugin.PreviewChrome = false;
        }

        private void Show(bool live,string text)
        {
            whole.Visibility = live ? Visibility.Visible : Visibility.Collapsed;
            if (!live) close.Visibility = Visibility.Collapsed;
            reveal.Visibility = live && !Dashboard && PlayniteChrome.IsSidebarSliding ? Visibility.Visible : Visibility.Collapsed;
            if (message.Text != text) message.Text = text;
            open.Visibility = live && Dashboard && !IsDashboardOpen() && CanOpenDashboard() ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Refresh()
        {
            if (window == null || ActualWidth <= 0) return;
            if (window.WindowState == WindowState.Minimized || WindowArea.Width <= 0 || WindowArea.Height <= 0) { Show(false,"Playnite's window is minimized. Restore it to see the preview."); return; }
            if (Dashboard)
            {
                Show(true,IsDashboardOpen() ? "Playnite's window, live. Changes show here right away and are kept only when you save."
                    : CanOpenDashboard() ? "Playnite shows another page now, so most changes are not visible here." : "Playnite shows another page now. Open StartPage first, then these settings, to see the changes here.");
                close.Visibility = Visibility.Collapsed; Place(whole,windowBrush,WindowArea,ActualWidth); return;
            }
            Show(true,"Playnite's window, live. Move the mouse over it to try the hover animation. Changes are kept only when you save.");
            Place(whole,windowBrush,WindowArea,ActualWidth * .45);
            var area = PlayniteChrome.ButtonsArea();
            if (area.IsEmpty) { close.Visibility = Visibility.Collapsed; return; }
            // A long column would become tiny: show its start, and enough of the page beside it to judge the look.
            area.Inflate(28,28);
            var height = Math.Min(area.Height,260); var width = Math.Max(area.Width,height * 1.8);
            var x = area.Width >= width ? area.X : area.X + area.Width / 2 < WindowArea.Width / 2 ? area.X : area.Right - width;
            var part = new Rect(x,area.Y,width,height); part.Intersect(WindowArea);
            if (part.IsEmpty || part.Width < 1 || part.Height < 1) { close.Visibility = Visibility.Collapsed; return; }
            close.Visibility = Visibility.Visible;
            Place(close,closeBrush,part,ActualWidth - whole.Width - Gap);
        }

        private void Place(Rectangle picture,VisualBrush brush,Rect part,double maximumWidth)
        {
            var scale = Math.Min(PictureHeight / part.Height,Math.Max(1,maximumWidth) / part.Width);
            if (brush.Viewbox != part) brush.Viewbox = part;
            var width = part.Width * scale; var height = part.Height * scale;
            if (double.IsNaN(picture.Width) || Math.Abs(picture.Width - width) > .5) picture.Width = width;
            if (double.IsNaN(picture.Height) || Math.Abs(picture.Height - height) > .5) picture.Height = height;
        }

        private Point? ToWindow(Rectangle picture,Point point)
        {
            if (window == null || picture.ActualWidth <= 0 || picture.ActualHeight <= 0) return null;
            var part = ((VisualBrush)picture.Fill).Viewbox;
            return new Point(part.X + point.X / picture.ActualWidth * part.Width,part.Y + point.Y / picture.ActualHeight * part.Height);
        }
    }
}
