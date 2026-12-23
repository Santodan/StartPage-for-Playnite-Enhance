using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LandingPage.Models;
using LandingPage.Settings;
using Playnite.SDK.Models;

namespace LandingPage.Views
{
    // Step 25.10: the game's screenshots from Screenshot Utilities (any provider) and Steam Store Screenshots Viewer, as a
    // slideshow, a strip or a grid; a click opens them large.
    public sealed class ScreenshotsWidgetView : ExtensionGameWidgetView<ScreenshotsWidgetSettings>
    {
        // Test hook: the screenshots of a game.
        public Func<Game,ScreenshotSources,List<ScreenshotItem>> ShotsSource { get; set; } = Load;
        public List<ScreenshotItem> Shots { get; private set; } = new List<ScreenshotItem>();
        public int Index { get; private set; }
        public Image Current { get; } = new Image { Stretch = Stretch.UniformToFill };
        public TextBlock Counter { get; } = new TextBlock { Foreground = Brushes.White, FontSize = 12, Margin = new Thickness(8,4,8,4) };
        public int ImagesShown { get; private set; }
        public static Func<string,ImageSource> ImageLoader { get; set; } = LoadImage;
        private static readonly Func<string,ImageSource> defaultLoader = ImageLoader;
        private readonly DispatcherTimer slideTimer = new DispatcherTimer();
        private bool hovering;
        private readonly Random random = new Random();

        public ScreenshotsWidgetView() : base(nameof(Models.Layout.ViewProperties.ScreenshotsSettings))
        {
            slideTimer.Tick += (s,e) => { if (!(hovering && Settings?.PauseOnHover == true)) Next(); };
            MouseEnter += (s,e) => hovering = true; MouseLeave += (s,e) => hovering = false;
        }

        public static List<ScreenshotItem> Load(Game game,ScreenshotSources sources)
        {
            var list = new List<ScreenshotItem>(); if (game == null) return list;
            if (sources != ScreenshotSources.SteamStore) list.AddRange(ExtensionData.ScreenshotUtilities(game.Id));
            if (sources != ScreenshotSources.ScreenshotUtilities)
            {
                var steam = ExtensionData.SteamStore(game);
                // The Steam provider of Screenshot Utilities lists the same images: skip duplicates by file name.
                var seen = new HashSet<string>(list.Select(item => FileKey(item.Full)),StringComparer.OrdinalIgnoreCase);
                list.AddRange(steam.Where(item => seen.Add(FileKey(item.Full))));
            }
            return list;
        }

        private static string FileKey(string path) { try { return System.IO.Path.GetFileName(new Uri(path).AbsolutePath); } catch (Exception) { return path; } }

        protected override void Render(Game game)
        {
            slideTimer.Stop(); Body.Children.Clear(); Shots = new List<ScreenshotItem>(); Index = 0; ImagesShown = 0; PreviousButton = NextButton = null;
            // The image and counter are reused: take them out of the previous frames, or every later render (another game,
            // a changed setting) fails when it puts them in new ones.
            if (Current.Parent is Border oldFrame) oldFrame.Child = null;
            if (Counter.Parent is Border oldBadge) oldBadge.Child = null;
            var options = Settings; if (options == null) return;
            if (game == null) { ShowMessage(NoGameMessage); return; }
            var all = ShotsSource?.Invoke(game,options.Sources) ?? new List<ScreenshotItem>();
            if (options.Shuffle) all = all.OrderBy(item => random.Next()).ToList();
            Shots = all.Take(options.MaxImages).ToList();
            if (Shots.Count == 0) { ShowMessage(options.EmptyText); return; }
            HideMessage();
            switch (options.Layout)
            {
                case ScreenshotLayout.Strip: Body.Children.Add(Thumbnails(false,options)); break;
                case ScreenshotLayout.Grid: Body.Children.Add(Thumbnails(true,options)); break;
                default:
                    Current.Stretch = options.Fill ? Stretch.UniformToFill : Stretch.Uniform;
                    var frame = new Border { CornerRadius = new CornerRadius(options.CornerRadius), ClipToBounds = true, Child = Current, Background = Brushes.Transparent, Cursor = options.ClickAction == ScreenshotClick.None ? null : Cursors.Hand };
                    frame.SizeChanged += (s,e) => frame.Clip = new RectangleGeometry(new Rect(e.NewSize),options.CornerRadius,options.CornerRadius);
                    frame.MouseLeftButtonUp += (s,e) => Clicked(Index);
                    var grid = new Grid(); grid.Children.Add(frame);
                    var badge = new Border { Child = Counter, Background = new SolidColorBrush(Color.FromArgb(140,0,0,0)), CornerRadius = new CornerRadius(4), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(8), IsHitTestVisible = false,
                        Visibility = options.ShowCounter && Shots.Count > 1 ? Visibility.Visible : Visibility.Collapsed };
                    grid.Children.Add(badge);
                    if (Shots.Count > 1 && options.Arrows != ScreenshotArrows.Hidden)
                    {
                        PreviousButton = Arrow(false, () => { if (!InEditMode()) { Previous(); RestartTimer(); } });
                        NextButton = Arrow(true, () => { if (!InEditMode()) { Next(); RestartTimer(); } });
                        grid.Children.Add(PreviousButton); grid.Children.Add(NextButton);
                        if (options.Arrows == ScreenshotArrows.OnHover)
                        {
                            PreviousButton.Opacity = NextButton.Opacity = 0;
                            grid.MouseEnter += (s,e) => FadeArrows(1); grid.MouseLeave += (s,e) => FadeArrows(0);
                        }
                    }
                    Body.Children.Add(grid);
                    Show(0,false);
                    if (options.SlideSeconds > 0 && Shots.Count > 1) { slideTimer.Interval = TimeSpan.FromSeconds(options.SlideSeconds); slideTimer.Start(); }
                    break;
            }
        }

        private FrameworkElement Thumbnails(bool grid,ScreenshotsWidgetSettings options)
        {
            Panel panel = grid ? (Panel)new UniformGrid { Columns = options.GridColumns } : new StackPanel { Orientation = Orientation.Horizontal };
            // Thumbnails are decoded at the size shown: 30 full screenshots took hundreds of MB.
            var shown = options.ThumbnailHeight * 16.0 / 9; if (grid && Body.ActualWidth > 0) shown = Math.Max(shown,Body.ActualWidth / Math.Max(1,options.GridColumns)); else if (grid) shown = Math.Max(shown,480);
            var pixels = (int)Math.Ceiling(shown * VisualTreeHelper.GetDpi(this).DpiScaleX);
            for (var index = 0; index < Shots.Count; index++)
            {
                var at = index;
                var image = new Image { Source = ImageLoader == defaultLoader ? LoadImage(Shots[index].Thumbnail,pixels) : ImageLoader(Shots[index].Thumbnail), Stretch = Stretch.UniformToFill };
                var frame = new Border { Child = image, Margin = new Thickness(options.Spacing / 2), CornerRadius = new CornerRadius(options.CornerRadius), Cursor = options.ClickAction == ScreenshotClick.None ? null : Cursors.Hand };
                if (grid) frame.Height = options.ThumbnailHeight; else { frame.Height = options.ThumbnailHeight; frame.Width = options.ThumbnailHeight * 16 / 9; }
                frame.SizeChanged += (s,e) => frame.Clip = new RectangleGeometry(new Rect(e.NewSize),options.CornerRadius,options.CornerRadius);
                frame.MouseLeftButtonUp += (s,e) => Clicked(at);
                panel.Children.Add(frame); ImagesShown++;
            }
            return new ScrollViewer { Content = panel, HorizontalScrollBarVisibility = grid ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto, VerticalScrollBarVisibility = grid ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled };
        }

        // Step 25.10 (owner report: no buttons to change images): round previous/next buttons on the slideshow's sides.
        public Border PreviousButton { get; private set; }
        public Border NextButton { get; private set; }
        internal static Border Arrow(bool next, Action click)
        {
            var chevron = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(next ? "M 0,0 L 6,6 L 0,12" : "M 6,0 L 0,6 L 6,12"), Stroke = Brushes.White, StrokeThickness = 2,
                StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(next ? 2 : 0,0,next ? 0 : 2,0)
            };
            var button = new Border
            {
                Width = 34, Height = 34, CornerRadius = new CornerRadius(17), Background = new SolidColorBrush(Color.FromArgb(140,0,0,0)), Child = chevron,
                HorizontalAlignment = next ? HorizontalAlignment.Right : HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8), Cursor = Cursors.Hand, ToolTip = next ? "Next screenshot" : "Previous screenshot"
            };
            Controls.WidgetPalette.SetPreserveTextColor(button,true);
            button.MouseEnter += (s,e) => button.Background = new SolidColorBrush(Color.FromArgb(200,0,0,0));
            button.MouseLeave += (s,e) => button.Background = new SolidColorBrush(Color.FromArgb(140,0,0,0));
            // Handle the press too, so the image under the button does not take the click (it opens the large view).
            button.MouseLeftButtonDown += (s,e) => e.Handled = true;
            button.MouseLeftButtonUp += (s,e) => { e.Handled = true; click(); };
            return button;
        }
        private void FadeArrows(double to)
        {
            foreach (var button in new[] { PreviousButton,NextButton })
                button?.BeginAnimation(OpacityProperty,new DoubleAnimation(to,TimeSpan.FromMilliseconds(150)));
        }
        private void RestartTimer() { if (slideTimer.IsEnabled) { slideTimer.Stop(); slideTimer.Start(); } }

        public void Next() { if (Shots.Count > 1) Show((Index + 1) % Shots.Count,true); }
        public void Previous() { if (Shots.Count > 1) Show((Index - 1 + Shots.Count) % Shots.Count,true); }

        private void Show(int index,bool fade)
        {
            if (index < 0 || index >= Shots.Count) return;
            Index = index; ImagesShown++;
            Current.Source = ImageLoader(Shots[index].Full);
            Counter.Text = (index + 1) + " / " + Shots.Count;
            var ms = Settings?.FadeMs ?? 0;
            if (fade && ms > 0) Current.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(ms)));
        }

        private void Clicked(int index)
        {
            if (InEditMode()) return;
            switch (Settings?.ClickAction)
            {
                case ScreenshotClick.NextImage: if (Settings.Layout == ScreenshotLayout.Slideshow) Next(); else OpenLarge(index); break;
                case ScreenshotClick.OpenLarge: OpenLarge(index); break;
            }
        }

        // A borderless window over Playnite with the screenshot at full size; arrows and the wheel move, Esc or a click closes.
        public Window OpenLarge(int index)
        {
            if (Shots.Count == 0) return null;
            var at = Math.Max(0,Math.Min(Shots.Count - 1,index));
            var image = new Image { Stretch = Stretch.Uniform, Margin = new Thickness(24) };
            var caption = new TextBlock { Foreground = Brushes.White, FontSize = 14, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0,0,0,8) };
            var grid = new Grid { Background = new SolidColorBrush(Color.FromArgb(230,0,0,0)) }; grid.Children.Add(image); grid.Children.Add(caption);
            var owner = Window.GetWindow(this) ?? Utils.IntroHost.MainWindow();
            var window = new Window { WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = false, Content = grid, ResizeMode = ResizeMode.NoResize };
            if (owner != null && owner.IsVisible) { window.Owner = owner; window.Left = owner.Left; window.Top = owner.Top; window.Width = owner.ActualWidth; window.Height = owner.ActualHeight; if (owner.WindowState == WindowState.Maximized) window.WindowState = WindowState.Maximized; }
            else { window.WindowState = WindowState.Maximized; }
            Action show = () => { image.Source = ImageLoader(Shots[at].Full); caption.Text = (at + 1) + " / " + Shots.Count + (string.IsNullOrEmpty(Shots[at].Provider) ? string.Empty : "   ·   " + Shots[at].Provider) + "   ·   Esc or click to close"; };
            window.KeyDown += (s,e) =>
            {
                if (e.Key == Key.Escape) window.Close();
                else if (e.Key == Key.Right || e.Key == Key.Down) { at = (at + 1) % Shots.Count; show(); }
                else if (e.Key == Key.Left || e.Key == Key.Up) { at = (at - 1 + Shots.Count) % Shots.Count; show(); }
            };
            window.MouseWheel += (s,e) => { at = (at + (e.Delta < 0 ? 1 : Shots.Count - 1)) % Shots.Count; show(); };
            if (Shots.Count > 1)
            {
                var previous = Arrow(false, () => { at = (at - 1 + Shots.Count) % Shots.Count; show(); }); previous.Margin = new Thickness(24);
                var next = Arrow(true, () => { at = (at + 1) % Shots.Count; show(); }); next.Margin = new Thickness(24);
                previous.Width = previous.Height = next.Width = next.Height = 48; previous.CornerRadius = next.CornerRadius = new CornerRadius(24);
                grid.Children.Add(previous); grid.Children.Add(next);
            }
            window.MouseLeftButtonUp += (s,e) => window.Close();
            show(); window.Show(); window.Activate();
            return window;
        }

        protected override void Closed() { slideTimer.Stop(); }

        private static ImageSource LoadImage(string path) => LoadImage(path,1920);
        private static ImageSource LoadImage(string path,int width)
        {
            try
            {
                if (string.IsNullOrEmpty(path)) return null;
                if (Uri.TryCreate(path,UriKind.Absolute,out var file) && file.IsFile) return Utils.BoundedImage.LoadFile(file.LocalPath,width);
                var image = new BitmapImage(); image.BeginInit(); image.UriSource = new Uri(path,UriKind.Absolute);
                image.DecodePixelWidth = width; image.CacheOption = BitmapCacheOption.OnLoad; image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile; image.EndInit(); if (image.CanFreeze) image.Freeze();
                return image;
            }
            catch (Exception) { return null; }
        }
    }
}
