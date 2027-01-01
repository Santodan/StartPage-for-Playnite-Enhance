using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using LandingPage.Models.Layout;
using LandingPage.Views;

namespace LandingPage.Controls
{
    // Step 25.7 (Glass look): frosted glass for widget panels and Featured/detail sections. WPF cannot blur what is behind
    // an element, so each visible dashboard background keeps a small blurred snapshot of itself (a quarter of its size,
    // one per blur strength in use), and a frosted panel paints the part of that snapshot that lies behind it, under its own
    // fill. Snapshots refresh every 2 seconds for still backgrounds and about 5 times a second while a GIF plays, the
    // background moves or crossfades, and only while frosted panels are shown. Video backgrounds are not captured by WPF
    // snapshots, so panels over a video show their fill only.
    public static class GlassFrost
    {
        public const double Scale = .25;
        private static readonly List<WeakReference<BackgroundView>> views = new List<WeakReference<BackgroundView>>();
        private static readonly ConditionalWeakTable<BackgroundView, Source> sources = new ConditionalWeakTable<BackgroundView, Source>();
        // Snapshots taken so far (tests and diagnostics).
        public static int SnapshotCount { get; private set; }

        internal static void Register(BackgroundView view)
        {
            views.RemoveAll(item => !item.TryGetTarget(out var alive) || ReferenceEquals(alive, view));
            views.Add(new WeakReference<BackgroundView>(view));
        }

        internal static void Unregister(BackgroundView view) => views.RemoveAll(item => !item.TryGetTarget(out var alive) || ReferenceEquals(alive, view));

        // The dashboard background shown behind this element: a visible background in the same window (StartPage's own,
        // or the shared one over the whole window; only one of them is visible at a time).
        public static BackgroundView FindBackground(FrameworkElement element)
        {
            var window = element == null ? null : Window.GetWindow(element);
            if (window == null) return null;
            BackgroundView found = null;
            foreach (var item in views.ToList())
            {
                if (!item.TryGetTarget(out var view)) continue;
                if (!view.IsLoaded || !view.IsVisible || view.Viewport == null || view.Viewport.ActualWidth < 1 || view.Viewport.Visibility != Visibility.Visible) continue;
                if (!ReferenceEquals(Window.GetWindow(view), window)) continue;
                if (found == null || (found.IsGlobalBackground && !view.IsGlobalBackground)) found = view;
            }
            return found;
        }

        public static Source SourceFor(BackgroundView view) => view == null ? null : sources.GetValue(view, item => new Source(item));

        // Renders a blurred snapshot of the background viewport at a quarter of its size. Edges are mirrored before
        // blurring so the frost does not darken toward the window edges. Null when there is nothing to capture.
        public static BitmapSource Render(FrameworkElement viewport, double blur)
        {
            if (viewport == null || viewport.ActualWidth < 1 || viewport.ActualHeight < 1) return null;
            var width = Math.Max(1, (int)Math.Round(viewport.ActualWidth * Scale)); var height = Math.Max(1, (int)Math.Round(viewport.ActualHeight * Scale));
            var radius = Math.Max(0, blur * Scale); var pad = Math.Ceiling(radius * 2);
            var mirror = new VisualBrush(viewport)
            {
                Stretch = Stretch.Fill, TileMode = TileMode.FlipXY,
                ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, viewport.ActualWidth, viewport.ActualHeight),
                ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(pad, pad, width, height)
            };
            var surface = new Rectangle { Width = width + 2 * pad, Height = height + 2 * pad, Fill = mirror };
            if (radius > 0) surface.Effect = new BlurEffect { Radius = radius, KernelType = KernelType.Gaussian, RenderingBias = RenderingBias.Performance };
            var canvas = new Canvas { Width = width, Height = height, ClipToBounds = true };
            Canvas.SetLeft(surface, -pad); Canvas.SetTop(surface, -pad); canvas.Children.Add(surface);
            canvas.Measure(new Size(width, height)); canvas.Arrange(new Rect(0, 0, width, height));
            var target = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            target.Render(canvas); target.Freeze();
            SnapshotCount++;
            return target;
        }

        // One background's snapshots, shared by every frosted panel over it.
        public sealed class Source
        {
            private readonly BackgroundView view;
            private readonly Dictionary<int, BitmapSource> snapshots = new Dictionary<int, BitmapSource>();
            // Blur values asked for since the last refresh: only those are drawn again (a changed blur left its old one behind).
            private readonly HashSet<int> used = new HashSet<int>();
            private readonly DispatcherTimer timer;
            private int clients;
            private DateTime rendered = DateTime.MinValue;
            private Size size;
            public event EventHandler Updated;

            internal Source(BackgroundView view)
            {
                this.view = view;
                timer = new DispatcherTimer(DispatcherPriority.Background, view.Dispatcher) { Interval = TimeSpan.FromMilliseconds(200) };
                timer.Tick += (s, e) => Tick();
            }

            public FrameworkElement Viewport => view.Viewport;
            public BackgroundView View => view;

            public void AddClient() { clients++; if (!timer.IsEnabled) timer.Start(); }
            public void RemoveClient() { clients = Math.Max(0, clients - 1); if (clients == 0) { timer.Stop(); snapshots.Clear(); pixels = null; seed = null; seedRead = false; } }

            // Video frames are not captured by WPF snapshots: frosted panels then show their fill only.
            private bool ShowsVideo => view.DataContext is ViewModels.BackgroundViewModel model && Utils.BackgroundMediaFiles.IsVideo(model.BackgroundImagePath);

            private bool Changing => IsAnimated || (view.DataContext is ViewModels.BackgroundViewModel model && model.BackgroundImageQueue.Count > 1);
            // Keeps changing by itself (motion, parallax or a playing GIF), unlike a fade to another picture.
            internal bool IsAnimated => view.IsMotionRunning || view.IsParallaxActive
                || (view.DataContext is ViewModels.BackgroundViewModel model && ((Utils.BackgroundMediaFiles.IsGif(model.BackgroundImagePath) && model.Settings?.Settings?.BackgroundAppearance?.PlayMedia != false)));

            public BitmapSource Get(double blur)
            {
                if (ShowsVideo) return null;
                var key = (int)Math.Round(blur); used.Add(key);
                if (!snapshots.TryGetValue(key, out var snapshot)) { snapshot = Render(view.Viewport, key); snapshots[key] = snapshot; rendered = DateTime.UtcNow; }
                return snapshot;
            }

            // ---- Step 25.7: reading colors for adaptive widget colors and Material You ----
            public const int SampleBlur = 8;
            private byte[] pixels; private int pixelWidth, pixelHeight; private Color? seed; private bool seedRead;

            private bool EnsurePixels()
            {
                if (pixels != null) return true;
                var snapshot = Get(SampleBlur); if (snapshot == null) return false;
                pixelWidth = snapshot.PixelWidth; pixelHeight = snapshot.PixelHeight;
                var buffer = new byte[pixelWidth * pixelHeight * 4]; snapshot.CopyPixels(buffer, pixelWidth * 4, 0); pixels = buffer;
                return true;
            }

            // Average color of an area of the background (viewport coordinates; empty = the whole background), over black.
            public Color? Average(Rect area)
            {
                if (!EnsurePixels()) return null;
                int x0 = 0, y0 = 0, x1 = pixelWidth, y1 = pixelHeight;
                if (!area.IsEmpty)
                {
                    x0 = Math.Max(0, Math.Min(pixelWidth - 1, (int)Math.Floor(area.X * GlassFrost.Scale))); y0 = Math.Max(0, Math.Min(pixelHeight - 1, (int)Math.Floor(area.Y * GlassFrost.Scale)));
                    x1 = Math.Max(x0 + 1, Math.Min(pixelWidth, (int)Math.Ceiling(area.Right * GlassFrost.Scale))); y1 = Math.Max(y0 + 1, Math.Min(pixelHeight, (int)Math.Ceiling(area.Bottom * GlassFrost.Scale)));
                }
                var step = Math.Max(1, (int)Math.Sqrt((x1 - x0) * (double)(y1 - y0) / 600));
                long r = 0, g = 0, b = 0, count = 0;
                for (var y = y0; y < y1; y += step) for (var x = x0; x < x1; x += step)
                { var i = (y * pixelWidth + x) * 4; b += pixels[i]; g += pixels[i + 1]; r += pixels[i + 2]; count++; }
                if (count == 0) return null;
                return Color.FromRgb((byte)(r / count), (byte)(g / count), (byte)(b / count));
            }

            // The background's most vibrant color (the Material You seed): the hue with the most saturated, bright pixels.
            // Grey backgrounds give their average color.
            public Color? Seed()
            {
                if (seedRead) return seed;
                if (!EnsurePixels()) return null;
                var weights = new double[36]; var sums = new double[36, 3];
                var step = Math.Max(1, (int)Math.Sqrt(pixelWidth * (double)pixelHeight / 2500));
                for (var y = 0; y < pixelHeight; y += step) for (var x = 0; x < pixelWidth; x += step)
                {
                    var i = (y * pixelWidth + x) * 4; var color = Color.FromRgb(pixels[i + 2], pixels[i + 1], pixels[i]);
                    AdaptiveColors.ToHsl(color, out var h, out var s, out var l);
                    if (s < .18 || l < .12 || l > .92) continue;
                    var weight = s * (1 - Math.Abs(l - .5) * 1.4); var bucket = (int)(h / 10) % 36;
                    weights[bucket] += weight; sums[bucket, 0] += color.R * weight; sums[bucket, 1] += color.G * weight; sums[bucket, 2] += color.B * weight;
                }
                var best = 0; for (var index = 1; index < 36; index++) if (weights[index] > weights[best]) best = index;
                seed = weights[best] > 0 ? Color.FromRgb((byte)(sums[best, 0] / weights[best]), (byte)(sums[best, 1] / weights[best]), (byte)(sums[best, 2] / weights[best])) : Average(Rect.Empty);
                seedRead = true;
                return seed;
            }

            // Owner report (step 25.16, slow client): a snapshot is drawn on the interface thread. One that takes long is taken
            // less often (about a tenth of the time at most), and a still background that stays the same less and less.
            private double cost; private TimeSpan rest = StillInterval; private string look; private byte[] previous;
            private static readonly TimeSpan StillInterval = TimeSpan.FromSeconds(2), LongestInterval = TimeSpan.FromSeconds(16);
            internal TimeSpan NextStillRefresh => rest;
            private string Look => view.DataContext is ViewModels.BackgroundViewModel model
                ? string.Join("|", model.BackgroundImagePath, model.BackgroundImageQueue.Count, model.Settings?.Settings?.BlurAmount, model.Settings?.Settings?.OverlayOpacity, model.Settings?.Settings?.NoiseOpacity, model.LayoutFraming?.GetHashCode()) : null;

            private void Rest(string current)
            {
                var small = snapshots.Values.FirstOrDefault(item => item != null); byte[] now = null;
                if (small != null) { now = new byte[small.PixelWidth * small.PixelHeight * 4]; small.CopyPixels(now, small.PixelWidth * 4, 0); }
                var same = now != null && previous != null && now.Length == previous.Length && current == look && now.SequenceEqual(previous);
                rest = same ? TimeSpan.FromTicks(Math.Min(LongestInterval.Ticks, rest.Ticks * 2)) : StillInterval;
                previous = now; look = current;
            }

            public void Refresh()
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                pixels = null; seed = null; seedRead = false;
                var keys = snapshots.Keys.Where(used.Contains).ToList(); snapshots.Clear(); used.Clear();
                if (!ShowsVideo) foreach (var key in keys) snapshots[key] = Render(view.Viewport, key);
                Rest(Look); cost = watch.Elapsed.TotalMilliseconds;
                rendered = DateTime.UtcNow; size = new Size(view.Viewport?.ActualWidth ?? 0, view.Viewport?.ActualHeight ?? 0);
                Updated?.Invoke(this, EventArgs.Empty);
            }

            // A fade between two pictures is over in a moment, so panels follow it in a few steps instead of five times a second.
            private DateTime fadeSince = DateTime.MinValue; private bool fading;

            private void Tick()
            {
                if (clients == 0) { timer.Stop(); return; }
                if (BackgroundMediaArtwork.GameRunning) return; // the first tick after the game catches up
                if (!view.IsLoaded || !view.IsVisible || Window.GetWindow(view)?.WindowState == WindowState.Minimized) return;
                var current = new Size(view.Viewport?.ActualWidth ?? 0, view.Viewport?.ActualHeight ?? 0);
                var fades = Changing && !IsAnimated;
                if (fades && !fading) fadeSince = DateTime.UtcNow;
                fading = fades;
                var waited = DateTime.UtcNow - rendered;
                if (fades && current == size)
                {
                    var inFade = DateTime.UtcNow - fadeSince;
                    if ((inFade < waited ? inFade : waited).TotalMilliseconds >= Math.Max(350, cost * 15)) Refresh();
                    return;
                }
                if (current != size || (Changing && waited.TotalMilliseconds >= Math.Max(cost * 10, Utils.PerformancePolicy.Updates == Settings.PerformanceUpdates.LessOften ? 800 : 0)) || Look != look && waited.TotalMilliseconds >= cost * 10 || waited > rest) Refresh();
            }
        }
    }

    // Keeps one border's frosted background lined up with the dashboard background behind it.
    internal sealed class FrostLayer
    {
        private readonly Border border;
        private GlassFrost.Source source;
        private Brush tint;
        private double blur;
        private bool active;
        private Point offset = new Point(double.NaN, double.NaN);
        private Size size;
        private BitmapSource snapshot;

        internal FrostLayer(Border border) { this.border = border; }
        // Step 25.10: where the fill and frost are painted: the panel's plate behind its content (PanelAppearanceFrame), or
        // the border itself. Positions are always measured on the border (the plate sits in the same place).
        internal Border Target { get; set; }
        private Border Painted => Target ?? border;

        // True while the border paints a frosted snapshot (tests).
        public bool HasFrost => snapshot != null && active;

        // Sets the border's background: the tint alone, or the frost under the tint.
        public void Apply(PanelAppearance appearance, Brush tintBrush)
        {
            tint = tintBrush;
            var wanted = appearance?.Enabled == true && appearance.Frosted && border.IsLoaded && Utils.PerformancePolicy.EffectsAllowed;
            blur = appearance?.FrostBlur ?? 24;
            if (!wanted) { Stop(); Painted.Background = tint; return; }
            if (!active) { active = true; border.LayoutUpdated += LayoutChanged; }
            Attach(GlassFrost.SourceFor(GlassFrost.FindBackground(border)));
            Rebuild(true);
        }

        public void Stop()
        {
            if (active) { active = false; border.LayoutUpdated -= LayoutChanged; }
            Attach(null); snapshot = null;
        }

        // Step 26.2: on a hidden page the painted frost stays; showing the page only paints it again when the background changed.
        public void Pause()
        {
            if (!active) return;
            active = false; border.LayoutUpdated -= LayoutChanged;
            Attach(null);
        }

        public void Resume(PanelAppearance appearance)
        {
            if (active || appearance?.Enabled != true || !appearance.Frosted || !border.IsLoaded || !Utils.PerformancePolicy.EffectsAllowed) return;
            active = true; border.LayoutUpdated += LayoutChanged;
            Attach(GlassFrost.SourceFor(GlassFrost.FindBackground(border)));
            Rebuild(snapshot == null || source?.Viewport == null || !ReferenceEquals(source.Get(blur), snapshot));
        }

        private void Attach(GlassFrost.Source next)
        {
            if (ReferenceEquals(next, source)) return;
            if (source != null) { source.Updated -= SourceUpdated; source.RemoveClient(); }
            source = next;
            if (source != null) { source.Updated += SourceUpdated; source.AddClient(); }
        }

        private void SourceUpdated(object sender, EventArgs e) => Rebuild(true);

        private void LayoutChanged(object sender, EventArgs e)
        {
            if (!active) return;
            // The visible background can change (shared background turned on or off, StartPage hidden).
            if (source == null || !source.View.IsVisible) { Attach(GlassFrost.SourceFor(GlassFrost.FindBackground(border))); Rebuild(true); return; }
            Rebuild(false);
        }

        private void Rebuild(bool force)
        {
            if (!active) return;
            var viewport = source?.Viewport;
            if (source == null || viewport == null || !border.IsVisible || border.ActualWidth <= 0 || !viewport.IsLoaded)
            { if (force) { snapshot = null; Painted.Background = tint; } return; }
            Point at; Size area = new Size(viewport.ActualWidth, viewport.ActualHeight);
            try
            {
                if (PresentationSource.FromVisual(border) == null || PresentationSource.FromVisual(viewport) == null) return;
                at = border.TransformToVisual(viewport).Transform(new Point(0, 0));
            }
            catch (InvalidOperationException) { return; }
            if (!force && Math.Abs(at.X - offset.X) < .5 && Math.Abs(at.Y - offset.Y) < .5 && area == size && border.RenderSize == lastBorderSize) return;
            offset = at; size = area; lastBorderSize = border.RenderSize;
            snapshot = source.Get(blur);
            if (snapshot == null) { Painted.Background = tint; return; }
            // The snapshot covers the whole background; place it so the part behind this border shows here.
            var frost = new ImageBrush(snapshot) { Stretch = Stretch.Fill, ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(-at.X, -at.Y, area.Width, area.Height), AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top };
            frost.Freeze();
            var bounds = new RectangleGeometry(new Rect(0, 0, Math.Max(1, border.ActualWidth), Math.Max(1, border.ActualHeight)));
            var group = new DrawingGroup();
            group.Children.Add(new GeometryDrawing(frost, null, bounds));
            if (tint != null) group.Children.Add(new GeometryDrawing(tint, null, bounds));
            Painted.Background = new DrawingBrush(group) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = bounds.Rect, ViewportUnits = BrushMappingMode.Absolute, Viewport = bounds.Rect };
        }
        private Size lastBorderSize;
    }
}
