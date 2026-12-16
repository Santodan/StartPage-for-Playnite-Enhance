using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using LandingPage.Settings;

namespace LandingPage.Controls
{
    // Step 25.9: the StartPage launch effect. When a game is started from the dashboard it covers StartPage (or the
    // whole Playnite window) with a fade, blur, zoom or the game's artwork, so the splash screen (Splash Plus) takes
    // over from a finished effect. Removed when the launch ends or the game closes (GameLaunchCoordinator).
    public sealed class LaunchEffectOverlay : Grid
    {
        public Image Snapshot { get; } = new Image { Stretch = Stretch.Fill, IsHitTestVisible = false };
        public Image Artwork { get; } = new Image { Stretch = Stretch.UniformToFill, IsHitTestVisible = false, Opacity = 0 };
        public System.Windows.Shapes.Rectangle Color { get; } = new System.Windows.Shapes.Rectangle { IsHitTestVisible = false, Opacity = 0 };
        public Image Cover { get; } = new Image { Stretch = Stretch.Uniform, MaxHeight = 260, MaxWidth = 260, Margin = new Thickness(0,0,0,16), IsHitTestVisible = false };
        public TextBlock Caption { get; } = new TextBlock { Foreground = Brushes.White, FontSize = 26, FontWeight = FontWeights.SemiBold, TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(24,0,24,0), IsHitTestVisible = false };
        private readonly StackPanel label = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Opacity = 0, IsHitTestVisible = false };
        public LaunchEffect Kind { get; private set; }
        public bool IsClosing { get; private set; }
        public bool IsShown => host != null || adorner != null;
        // The element the overlay was drawn in (tests).
        public FrameworkElement Host => (FrameworkElement)host ?? target;
        private Grid host; private AdornerLayer layer; private OverlayAdorner adorner; private FrameworkElement target;
        private DateTime shownAt;
        public event EventHandler Dismissed;

        public LaunchEffectOverlay()
        {
            Background = Brushes.Transparent; // catches clicks: the click-through to the dashboard would start other games
            label.Children.Add(Cover); label.Children.Add(Caption);
            Children.Add(Snapshot); Children.Add(Artwork); Children.Add(Color); Children.Add(label);
            Caption.Effect = new DropShadowEffect { BlurRadius = 12, ShadowDepth = 0, Opacity = .8 };
            // A click after the first second closes the overlay (a launch that stalls behind a launcher or a dialog).
            MouseLeftButtonUp += (sender,args) => { if ((DateTime.UtcNow - shownAt).TotalSeconds >= 1) { args.Handled = true; Dismissed?.Invoke(this,EventArgs.Empty); } };
        }

        // Builds the layers for the chosen effect. `snapshotOf` is drawn once before the overlay is shown (Blur and Zoom).
        public void Configure(GameLaunchSettings options,FrameworkElement snapshotOf,string artworkPath,string coverPath,string text)
        {
            Kind = options.Effect;
            Color.Fill = IntroPresenter.ParseBrush(options.EffectColor);
            if ((Kind == LaunchEffect.Blur || Kind == LaunchEffect.Zoom) && snapshotOf != null) Snapshot.Source = Capture(snapshotOf);
            if (Kind == LaunchEffect.Artwork) Artwork.Source = Load(artworkPath) ?? Load(coverPath);
            Cover.Source = options.ShowLaunchCover ? Load(coverPath) : null;
            Cover.Visibility = Cover.Source == null ? Visibility.Collapsed : Visibility.Visible;
            Caption.Text = options.ShowLaunchText ? text : null;
            Caption.Visibility = string.IsNullOrWhiteSpace(Caption.Text) ? Visibility.Collapsed : Visibility.Visible;
        }

        // Shows the overlay over `target`: the Playnite window root when it is the window's content (sidebar and top bar
        // covered), otherwise as an adorner over the StartPage view. Returns false when there is nothing to draw on.
        public bool Show(FrameworkElement target)
        {
            if (target == null || IsShown) return false;
            this.target = target;
            var window = Window.GetWindow(target);
            if (window != null && ReferenceEquals(target,window.Content))
            {
                var root = Utils.PlayniteWindowArea.RootGrid(window);
                if (root != null)
                {
                    host = new Grid(); host.Children.Add(this);
                    if (!Utils.PlayniteWindowArea.Mount(window,host)) { host.Children.Clear(); host = null; }
                }
            }
            if (host == null)
            {
                layer = AdornerLayer.GetAdornerLayer(target);
                if (layer == null) return false;
                adorner = new OverlayAdorner(target,this); layer.Add(adorner);
            }
            shownAt = DateTime.UtcNow;
            return true;
        }

        // Plays the effect in. Completes when it has finished.
        public Task PlayInAsync(GameLaunchSettings options,int milliseconds)
        {
            var duration = new Duration(TimeSpan.FromMilliseconds(Math.Max(0,milliseconds)));
            var easing = new CubicEase { EasingMode = EasingMode.EaseInOut };
            var done = new TaskCompletionSource<bool>();
            var colorTarget = options.EffectOpacity;
            switch (Kind)
            {
                case LaunchEffect.Blur:
                    var blur = new BlurEffect { Radius = 0, KernelType = KernelType.Gaussian, RenderingBias = RenderingBias.Performance }; Snapshot.Effect = blur;
                    blur.BeginAnimation(BlurEffect.RadiusProperty,new DoubleAnimation(0,options.BlurRadius,duration) { EasingFunction = easing });
                    colorTarget = Math.Min(colorTarget,.55);
                    break;
                case LaunchEffect.Zoom:
                    var scale = new ScaleTransform(1,1); Snapshot.RenderTransformOrigin = new Point(.5,.5); Snapshot.RenderTransform = scale;
                    scale.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(1,options.ZoomScale,duration) { EasingFunction = easing });
                    scale.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(1,options.ZoomScale,duration) { EasingFunction = easing });
                    break;
                case LaunchEffect.Artwork:
                    Artwork.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,duration) { EasingFunction = easing });
                    colorTarget = Math.Min(colorTarget,.45); // dims the artwork; a solid color would hide it
                    break;
            }
            var color = new DoubleAnimation(0,colorTarget,duration) { EasingFunction = easing };
            color.Completed += (sender,args) => done.TrySetResult(true);
            Color.BeginAnimation(OpacityProperty,color);
            label.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,duration));
            if (milliseconds <= 0) done.TrySetResult(true);
            return done.Task;
        }

        // Fades the whole overlay out and removes it.
        public async Task CloseAsync(int milliseconds)
        {
            if (IsClosing || !IsShown) { Remove(); return; }
            IsClosing = true;
            if (milliseconds > 0)
            {
                var done = new TaskCompletionSource<bool>();
                var fade = new DoubleAnimation(Opacity,0,new Duration(TimeSpan.FromMilliseconds(milliseconds)));
                fade.Completed += (sender,args) => done.TrySetResult(true);
                BeginAnimation(OpacityProperty,fade);
                await Task.WhenAny(done.Task,Utils.GameLaunchCoordinator.UiDelay(milliseconds + 500));
            }
            Remove();
        }

        public void Remove()
        {
            if (!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(new Action(Remove)); return; }
            if (adorner != null) { layer?.Remove(adorner); adorner = null; layer = null; }
            if (host != null) { host.Children.Clear(); (host.Parent as Panel)?.Children.Remove(host); host = null; }
            Snapshot.Source = null; Artwork.Source = null; Cover.Source = null; Snapshot.Effect = null;
        }

        private static ImageSource Capture(FrameworkElement element)
        {
            try
            {
                var width = element.ActualWidth; var height = element.ActualHeight; if (width < 1 || height < 1) return null;
                var scale = Math.Min(1,1920 / Math.Max(width,height));
                var bitmap = new RenderTargetBitmap(Math.Max(1,(int)(width * scale)),Math.Max(1,(int)(height * scale)),96 * scale,96 * scale,PixelFormats.Pbgra32);
                var drawing = new DrawingVisual();
                using (var context = drawing.RenderOpen()) context.DrawRectangle(new VisualBrush(element),null,new Rect(0,0,width,height));
                bitmap.Render(drawing); bitmap.Freeze(); return bitmap;
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Launch effect: the dashboard could not be captured."); return null; }
        }

        private static ImageSource Load(string path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path) || !System.IO.File.Exists(path)) return null;
                var image = new BitmapImage(); image.BeginInit(); image.CacheOption = BitmapCacheOption.OnLoad; image.DecodePixelWidth = 1920; image.UriSource = new Uri(path); image.EndInit(); image.Freeze();
                return image;
            }
            catch (Exception) { return null; }
        }

        private sealed class OverlayAdorner : Adorner
        {
            private readonly VisualCollection children; private readonly FrameworkElement child;
            public OverlayAdorner(UIElement adorned,FrameworkElement child) : base(adorned) { this.child = child; children = new VisualCollection(this) { child }; IsHitTestVisible = true; }
            protected override int VisualChildrenCount => children.Count;
            protected override Visual GetVisualChild(int index) => children[index];
            protected override Size MeasureOverride(Size constraint) { child.Measure(AdornedElement.RenderSize); return AdornedElement.RenderSize; }
            protected override Size ArrangeOverride(Size finalSize) { child.Arrange(new Rect(finalSize)); return finalSize; }
        }
    }
}
