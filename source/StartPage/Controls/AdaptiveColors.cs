using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using LandingPage.Models.Layout;

namespace LandingPage.Controls
{
    // Dashboard-wide widget colors (extension settings > Background > Widget colors).
    public enum DashboardColorMode { Theme, Readable, MaterialYou }
    // A panel's own choice: follow the dashboard, keep the theme (or its own custom) colors, readable, or Material You.
    public enum PanelColorMode { Dashboard, Theme, Readable, MaterialYou }
    public enum MaterialTone { Automatic, Dark, Light }

    // Colors of one palette: surfaces, text on them, the accent (icons, charts), a highlight container and outlines.
    public sealed class AdaptivePalette
    {
        public Color Surface, OnSurface, Primary, PrimaryContainer, Outline;
        public bool Dark;
        public string Key => string.Join("|", Surface, OnSurface, Primary, PrimaryContainer, Dark);
    }

    // Step 25.7: colors that adapt to the dashboard background so widget text stays readable on any background, and the
    // Material You palette (a tonal palette from one seed color: the background's most vibrant color or a chosen color).
    // What is behind a widget is read from the small background snapshots of GlassFrost. A shared watcher notices when the
    // background's seed or brightness changes (playlist, schedule, random backgrounds) and raises Changed.
    public static class AdaptiveColors
    {
        public static readonly Color FallbackSeed = Color.FromRgb(0x67, 0x50, 0xA4);
        public static readonly Color DarkText = Color.FromRgb(0x14, 0x14, 0x16), LightText = Color.FromRgb(0xF4, 0xF4, 0xF6);
        // Raised when the dashboard color settings change or the background's palette changes.
        public static event EventHandler Changed;
        public static void NotifyChanged() { lastKeys.Clear(); Changed?.Invoke(null, EventArgs.Empty); }

        private static LandingPageSettings Settings => LandingPageExtension.Instance?.SettingsViewModel?.Settings;

        public static DashboardColorMode EffectiveMode(PanelAppearance appearance)
        {
            switch (appearance?.ColorMode ?? PanelColorMode.Dashboard)
            {
                case PanelColorMode.Theme: return DashboardColorMode.Theme;
                case PanelColorMode.Readable: return DashboardColorMode.Readable;
                case PanelColorMode.MaterialYou: return DashboardColorMode.MaterialYou;
                default: return Settings?.WidgetColorMode ?? DashboardColorMode.Theme;
            }
        }

        // ---- color math ----
        private static double Channel(byte value) { var c = value / 255.0; return c <= .03928 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4); }
        // WCAG relative luminance (0 = black, 1 = white).
        public static double Luminance(Color color) => .2126 * Channel(color.R) + .7152 * Channel(color.G) + .0722 * Channel(color.B);
        public static double Contrast(Color a, Color b) { var la = Luminance(a) + .05; var lb = Luminance(b) + .05; return Math.Max(la, lb) / Math.Min(la, lb); }
        public static bool IsDark(Color color) => Contrast(color, LightText) >= Contrast(color, DarkText);
        // Text with the best contrast on this color.
        public static Color ReadableText(Color behind) => IsDark(behind) ? LightText : DarkText;
        // `top` at `opacity` over `under`.
        public static Color Over(Color top, double opacity, Color under)
        {
            var a = Math.Max(0, Math.Min(1, opacity * top.A / 255.0));
            return Color.FromRgb((byte)Math.Round(top.R * a + under.R * (1 - a)), (byte)Math.Round(top.G * a + under.G * (1 - a)), (byte)Math.Round(top.B * a + under.B * (1 - a)));
        }
        public static void ToHsl(Color color, out double h, out double s, out double l)
        {
            double r = color.R / 255.0, g = color.G / 255.0, b = color.B / 255.0, max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
            l = (max + min) / 2; h = s = 0;
            if (max - min < 1e-6) return;
            var d = max - min; s = l > .5 ? d / (2 - max - min) : d / (max + min);
            h = max == r ? (g - b) / d + (g < b ? 6 : 0) : max == g ? (b - r) / d + 2 : (r - g) / d + 4; h *= 60;
        }
        public static Color FromHsl(double h, double s, double l, byte alpha = 255)
        {
            s = Math.Max(0, Math.Min(1, s)); l = Math.Max(0, Math.Min(1, l)); h = ((h % 360) + 360) % 360 / 360;
            double Hue(double p, double q, double t) { if (t < 0) t += 1; if (t > 1) t -= 1; if (t < 1 / 6.0) return p + (q - p) * 6 * t; if (t < .5) return q; if (t < 2 / 3.0) return p + (q - p) * (2 / 3.0 - t) * 6; return p; }
            double r, g, b;
            if (s < 1e-6) r = g = b = l;
            else { var q = l < .5 ? l * (1 + s) : l + s - l * s; var p = 2 * l - q; r = Hue(p, q, h + 1 / 3.0); g = Hue(p, q, h); b = Hue(p, q, h - 1 / 3.0); }
            return Color.FromArgb(alpha, (byte)Math.Round(r * 255), (byte)Math.Round(g * 255), (byte)Math.Round(b * 255));
        }

        // A Material You style tonal palette from one seed color (light and dark schemes).
        public static AdaptivePalette Material(Color seed, bool dark)
        {
            ToHsl(seed, out var h, out var s, out _);
            var accent = Math.Max(.35, Math.Min(.85, s < .08 ? .2 : s));
            var neutral = Math.Min(.16, accent * .3);
            return dark
                ? new AdaptivePalette { Dark = true, Surface = FromHsl(h, neutral, .12), OnSurface = FromHsl(h, .12, .92), Primary = FromHsl(h, accent, .76), PrimaryContainer = FromHsl(h, accent * .8, .30), Outline = FromHsl(h, neutral, .45) }
                : new AdaptivePalette { Dark = false, Surface = FromHsl(h, neutral + .1, .95), OnSurface = FromHsl(h, .2, .11), Primary = FromHsl(h, accent, .38), PrimaryContainer = FromHsl(h, accent * .7, .87), Outline = FromHsl(h, neutral, .55) };
        }

        public static Color Parse(string value, Color fallback) { try { return (Color)ColorConverter.ConvertFromString(value ?? string.Empty); } catch (Exception) { return fallback; } }

        // ---- the background behind an element ----
        // The area of the background that lies behind this element, in the background viewport's coordinates.
        private static Rect AreaBehind(FrameworkElement element, FrameworkElement viewport)
        {
            try
            {
                if (element == null || viewport == null || PresentationSource.FromVisual(element) == null || PresentationSource.FromVisual(viewport) == null) return Rect.Empty;
                return element.TransformToVisual(viewport).TransformBounds(new Rect(element.RenderSize));
            }
            catch (InvalidOperationException) { return Rect.Empty; }
        }

        // Average background color behind the element (null when it cannot be read, e.g. a video background).
        public static Color? BackgroundBehind(FrameworkElement element)
        {
            var source = GlassFrost.SourceFor(GlassFrost.FindBackground(element));
            if (source == null) return null;
            var area = AreaBehind(element, source.Viewport);
            return area.IsEmpty ? source.Average(Rect.Empty) : source.Average(area);
        }

        // The Material You palette for the dashboard shown with this element.
        public static AdaptivePalette PaletteFor(FrameworkElement element)
        {
            var settings = Settings;
            var source = GlassFrost.SourceFor(GlassFrost.FindBackground(element));
            var seed = settings != null && !settings.MaterialSeedFromBackground ? Parse(settings.MaterialSeedColor, FallbackSeed) : source?.Seed() ?? Parse(settings?.MaterialSeedColor, FallbackSeed);
            var tone = settings?.MaterialTone ?? MaterialTone.Automatic;
            var dark = tone == MaterialTone.Dark || (tone == MaterialTone.Automatic && IsDark(source?.Average(Rect.Empty) ?? Color.FromRgb(0x20, 0x20, 0x20)));
            return Material(seed, dark);
        }

        // Text, icon, chart and highlight colors for a widget in an adaptive mode (null text = leave the theme alone).
        // Surface: the color the widget's text sits on (its fill over the background), the base for inner overlays.
        public sealed class WidgetColors { public Color Text, Icon, Chart, Highlight, Surface; public string Key => string.Join("|", Text, Icon, Chart, Highlight); }

        public static WidgetColors ColorsFor(FrameworkElement element, PanelAppearance appearance, DashboardColorMode mode)
        {
            if (mode == DashboardColorMode.Theme) return null;
            var settings = Settings;
            var behind = BackgroundBehind(element) ?? Color.FromRgb(0x20, 0x20, 0x20);
            if (mode == DashboardColorMode.MaterialYou)
            {
                var palette = PaletteFor(element);
                // The panel's surface decides the text: the palette surface (Material You panels and plain panels with
                // tonal surfaces), or the panel's own fill.
                Color surface;
                if (appearance?.Enabled == true && appearance.ColorMode != PanelColorMode.MaterialYou) surface = Over(Parse(appearance.Background, Colors.Black), appearance.BackgroundOpacity, behind);
                else if (appearance?.Enabled == true || settings?.MaterialSurfaces != false) surface = Over(palette.Surface, appearance?.Enabled == true ? appearance.BackgroundOpacity : settings?.MaterialSurfaceOpacity ?? .78, behind);
                else surface = behind;
                var text = palette.Dark == IsDark(surface) ? palette.OnSurface : ReadableText(surface);
                var accent = palette.Dark == IsDark(surface) ? palette.Primary : text;
                var container = palette.PrimaryContainer; container.A = 170;
                return new WidgetColors { Text = text, Icon = accent, Chart = accent, Highlight = container, Surface = surface };
            }
            var under = appearance?.Enabled == true ? Over(Parse(appearance.Background, Colors.Black), appearance.BackgroundOpacity, behind) : behind;
            var readable = ReadableText(under);
            var hover = readable; hover.A = 40;
            return new WidgetColors { Text = readable, Icon = readable, Chart = readable, Highlight = hover, Surface = under };
        }

        // ---- watcher: notices palette changes of the backgrounds in use ----
        private static readonly List<WeakReference<FrameworkElement>> watched = new List<WeakReference<FrameworkElement>>();
        private static readonly Dictionary<GlassFrost.Source, string> lastKeys = new Dictionary<GlassFrost.Source, string>();
        private static readonly HashSet<GlassFrost.Source> clients = new HashSet<GlassFrost.Source>();
        private static DispatcherTimer watcher;
        // Watched elements (tests).
        public static int WatchedCount { get { watched.RemoveAll(item => !item.TryGetTarget(out _)); return watched.Count; } }

        public static void Watch(FrameworkElement element)
        {
            watched.RemoveAll(item => !item.TryGetTarget(out var alive) || ReferenceEquals(alive, element));
            watched.Add(new WeakReference<FrameworkElement>(element));
            if (watcher == null) { watcher = new DispatcherTimer(DispatcherPriority.Background, element.Dispatcher) { Interval = TimeSpan.FromSeconds(1) }; watcher.Tick += (s, e) => Check(); }
            if (!watcher.IsEnabled) watcher.Start();
        }

        public static void Unwatch(FrameworkElement element)
        {
            watched.RemoveAll(item => !item.TryGetTarget(out var alive) || ReferenceEquals(alive, element));
            if (watched.Count == 0) { watcher?.Stop(); foreach (var source in clients) source.RemoveClient(); clients.Clear(); lastKeys.Clear(); }
        }

        // Keeps the snapshots of the backgrounds in use fresh and raises Changed when a palette changes.
        public static void Check()
        {
            var sources = new HashSet<GlassFrost.Source>();
            foreach (var item in watched.ToList())
            {
                if (!item.TryGetTarget(out var element) || !element.IsLoaded) continue;
                var source = GlassFrost.SourceFor(GlassFrost.FindBackground(element));
                if (source != null) sources.Add(source);
            }
            foreach (var source in clients.Where(source => !sources.Contains(source)).ToList()) { source.RemoveClient(); clients.Remove(source); lastKeys.Remove(source); }
            var changed = false;
            foreach (var source in sources)
            {
                if (clients.Add(source)) source.AddClient();
                var average = source.Average(Rect.Empty); var seed = source.Seed();
                // Coarse steps, so small changes of an animated background do not repaint every widget each second.
                string Coarse(Color? color) => color == null ? "-" : (color.Value.R / 24) + "." + (color.Value.G / 24) + "." + (color.Value.B / 24);
                var key = Coarse(average) + "|" + Coarse(seed);
                if (!lastKeys.TryGetValue(source, out var last) || last != key) { lastKeys[source] = key; changed = true; }
            }
            if (changed) Changed?.Invoke(null, EventArgs.Empty);
        }
    }
}
