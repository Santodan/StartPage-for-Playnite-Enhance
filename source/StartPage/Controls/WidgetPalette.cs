using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using LandingPage.Models.Layout;

namespace LandingPage.Controls
{
    // Applied only to the hosted widget, never the layout editor or other panels.
    public static class WidgetPalette
    {
        public static readonly DependencyProperty PreserveTextColorProperty = DependencyProperty.RegisterAttached(
            "PreserveTextColor", typeof(bool), typeof(WidgetPalette), new PropertyMetadata(false));
        public static bool GetPreserveTextColor(DependencyObject target) => (bool)target.GetValue(PreserveTextColorProperty);
        public static void SetPreserveTextColor(DependencyObject target, bool value) => target.SetValue(PreserveTextColorProperty, value);
        // Step 25.10 (owner report: Wrapped's covers turned into solid shapes with Readable / Material You colors): small,
        // square-ish images are taken for icons and tinted in the text color. Inside an element marked KeepImageColors
        // (widgets whose images are covers and pictures) images keep their own colors; text still follows the color mode.
        public static readonly DependencyProperty KeepImageColorsProperty = DependencyProperty.RegisterAttached(
            "KeepImageColors", typeof(bool), typeof(WidgetPalette), new PropertyMetadata(false));
        public static bool GetKeepImageColors(DependencyObject target) => (bool)target.GetValue(KeepImageColorsProperty);
        public static void SetKeepImageColors(DependencyObject target, bool value) => target.SetValue(KeepImageColorsProperty, value);
        public static readonly DependencyProperty AppearanceProperty = DependencyProperty.RegisterAttached(
            "Appearance", typeof(PanelAppearance), typeof(WidgetPalette), new PropertyMetadata(null, Changed));
        private static readonly DependencyProperty ControllerProperty = DependencyProperty.RegisterAttached(
            "Controller", typeof(Controller), typeof(WidgetPalette));
        // Step 25.7: the panel title. It keeps the panel's own title color; adaptive colors (readable, Material You) repaint it
        // when the panel has no custom look or chose its own adaptive mode.
        public static readonly DependencyProperty IsTitleProperty = DependencyProperty.RegisterAttached(
            "IsTitle", typeof(bool), typeof(WidgetPalette), new PropertyMetadata(false));
        public static bool GetIsTitle(DependencyObject target) => (bool)target.GetValue(IsTitleProperty);
        public static void SetIsTitle(DependencyObject target, bool value) => target.SetValue(IsTitleProperty, value);
        // Current text color painted by an adaptive mode (tests and diagnostics), or null.
        internal static Color? AdaptiveText(DependencyObject target) => ((Controller)target.GetValue(ControllerProperty))?.AdaptiveTextColor;
        public static PanelAppearance GetAppearance(DependencyObject target) => (PanelAppearance)target.GetValue(AppearanceProperty);
        public static void SetAppearance(DependencyObject target, PanelAppearance value) => target.SetValue(AppearanceProperty, value);

        private static void Changed(DependencyObject target, DependencyPropertyChangedEventArgs args)
        {
            if (!(target is FrameworkElement host)) return;
            var controller = (Controller)host.GetValue(ControllerProperty);
            if (controller == null)
            {
                controller = new Controller(host);
                host.SetValue(ControllerProperty, controller);
            }
            controller.SetAppearance(args.NewValue as PanelAppearance);
        }

        private sealed class SavedValue
        {
            public object Value;
            public bool HadLocalValue;
        }

        private sealed class IconTint
        {
            public ImageSource Tinted;
            public ImageSource Original;
        }

        private sealed class Controller
        {
            private readonly FrameworkElement host;
            private readonly DispatcherTimer timer;
            private PanelAppearance appearance;
            private bool subscribed;
            private Brush text, chart, highlight, icon;
            // Step 25.7 (owner report: a shelf name stayed black over a black background): with theme colors, text whose
            // theme color is unreadable over what is behind the widget switches to readable light or dark text.
            private Brush guardText; private Color guardUnder;
            // The color the widget's text sits on (adaptive surface or the guard's color); inner overlays are layered on it.
            private Color? baseSurface;
            internal bool GuardActive => guardText != null;
            private readonly Dictionary<Image, IconTint> iconTints = new Dictionary<Image, IconTint>();
            private readonly Dictionary<Tuple<DependencyObject, DependencyProperty>, SavedValue> saved =
                new Dictionary<Tuple<DependencyObject, DependencyProperty>, SavedValue>();
            private readonly HashSet<Tuple<DependencyObject, DependencyProperty>> touched =
                new HashSet<Tuple<DependencyObject, DependencyProperty>>();

            public Controller(FrameworkElement host)
            {
                this.host = host;
                timer = new DispatcherTimer(DispatcherPriority.Background, host.Dispatcher) { Interval = TimeSpan.FromMilliseconds(200) };
                // Changed adaptive colors: put the originals back first, so recolored icons are tinted from their own images.
                timer.Tick += (sender, args) => Safely(() => { if (mode != DashboardColorMode.Theme && UpdateAdaptive()) RestoreAll(); Apply(); });
                host.Loaded += (sender, args) => { AdaptiveColors.Changed -= AdaptiveChanged; AdaptiveColors.Changed += AdaptiveChanged; Safely(Refresh); };
                host.Unloaded += (sender, args) => { timer.Stop(); Unsubscribe(); RestoreAll(); AdaptiveColors.Changed -= AdaptiveChanged; AdaptiveColors.Unwatch(host); };
                // A widget given its look after it loaded (the Loaded handler above has already run) must follow color changes too.
                if (host.IsLoaded) { AdaptiveColors.Changed -= AdaptiveChanged; AdaptiveColors.Changed += AdaptiveChanged; }
            }

            public void SetAppearance(PanelAppearance value)
            {
                Unsubscribe();
                RestoreAll();
                appearance = value;
                Safely(Refresh);
            }

            private void Unsubscribe()
            {
                if (subscribed && appearance != null) appearance.PropertyChanged -= AppearanceChanged;
                subscribed = false;
            }

            private void AppearanceChanged(object sender, PropertyChangedEventArgs args) => Safely(Refresh);
            private void AdaptiveChanged(object sender, EventArgs args) { if (host.IsLoaded) Safely(Refresh); }
            // Owner report (step 25.7): an error while recoloring a widget crashed Playnite (it runs from timers and change
            // events). Recoloring is cosmetic: log it, stop this widget's timer and leave its colors as they are.
            private void Safely(Action action)
            {
                try { action(); }
                catch (Exception ex) { timer.Stop(); LandingPageExtension.logger?.Warn(ex, "Widget colors could not be applied."); }
            }
            private DashboardColorMode mode;
            private string adaptiveKey;
            internal Color? AdaptiveTextColor { get; private set; }
            // Recomputes the adaptive colors (what is behind the widget may have changed); true when they changed.
            private bool UpdateAdaptive()
            {
                var colors = AdaptiveColors.ColorsFor(host, appearance, mode);
                if (colors == null) { AdaptiveTextColor = null; return false; }
                var custom = appearance.Enabled;
                var titleCustom = GetIsTitle(host) && custom && appearance.ColorMode == PanelColorMode.Dashboard;
                text = titleCustom ? null : custom && appearance.CustomizeText ? MakeBrush(appearance.TextColor) : Freeze(colors.Text);
                icon = custom && appearance.CustomizeIcons ? MakeBrush(appearance.IconColor) : Freeze(colors.Icon);
                chart = custom && appearance.CustomizeCharts ? MakeBrush(appearance.ChartColor) : mode == DashboardColorMode.MaterialYou ? Freeze(colors.Chart) : null;
                highlight = custom && appearance.CustomizeHighlights ? MakeBrush(appearance.HighlightColor) : mode == DashboardColorMode.MaterialYou ? Freeze(colors.Highlight) : null;
                AdaptiveTextColor = (text as SolidColorBrush)?.Color; baseSurface = colors.Surface;
                var key = colors.Key + "|" + titleCustom;
                if (key == adaptiveKey) return false;
                adaptiveKey = key; return true;
            }
            private static Brush Freeze(Color color) { var brush = new SolidColorBrush(color); brush.Freeze(); return brush; }

            private void Refresh()
            {
                timer.Stop();
                RestoreAll();
                if (!host.IsLoaded || appearance == null) return;
                if (!subscribed) { appearance.PropertyChanged += AppearanceChanged; subscribed = true; }
                // Step 25.7: adaptive colors (readable text, Material You) for widgets without their own colors.
                mode = AdaptiveColors.EffectiveMode(appearance); adaptiveKey = null; AdaptiveTextColor = null; guardText = null; baseSurface = null;
                if (mode != DashboardColorMode.Theme)
                {
                    AdaptiveColors.Watch(host);
                    UpdateAdaptive();
                    Apply();
                    timer.Interval = TimeSpan.FromMilliseconds(400); timer.Start();
                    return;
                }
                guardText = null;
                var guard = LandingPageExtension.Instance?.SettingsViewModel?.Settings?.KeepThemeTextReadable != false && !(appearance.Enabled && appearance.CustomizeText);
                if (guard) { AdaptiveColors.Watch(host); UpdateGuard(); } else AdaptiveColors.Unwatch(host);
                var custom = !GetIsTitle(host) && appearance.Enabled && (appearance.CustomizeText || appearance.CustomizeCharts || appearance.CustomizeHighlights || appearance.CustomizeIcons);
                if (!custom && guardText == null) return;
                text = custom && appearance.CustomizeText ? MakeBrush(appearance.TextColor) : null;
                chart = custom && appearance.CustomizeCharts ? MakeBrush(appearance.ChartColor) : null;
                highlight = custom && appearance.CustomizeHighlights ? MakeBrush(appearance.HighlightColor) : null;
                icon = custom && appearance.CustomizeIcons ? MakeBrush(appearance.IconColor) : null;
                // The theme safeguard re-checks once a second (new covers, rows); custom colors keep 200 ms.
                timer.Interval = TimeSpan.FromMilliseconds(custom ? 200 : 1000);
                Apply();
                // Refresh realized/virtualized items and hover/selection states without touching widget data.
                timer.Start();
            }

            // What is behind the widget (its own fill over the background); readable text for it.
            private void UpdateGuard()
            {
                var behind = AdaptiveColors.BackgroundBehind(host);
                if (behind == null) { guardText = null; return; }
                guardUnder = appearance.Enabled ? AdaptiveColors.Over(AdaptiveColors.Parse(appearance.Background, Colors.Black), appearance.BackgroundOpacity, behind.Value) : behind.Value;
                guardText = Freeze(AdaptiveColors.ReadableText(guardUnder)); baseSurface = guardUnder;
            }


            private static Brush MakeBrush(string color)
            {
                var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
                brush.Freeze();
                return brush;
            }

            private void Paint(DependencyObject element, DependencyProperty property, object value)
            {
                var key = Tuple.Create(element, property);
                touched.Add(key);
                if (!saved.ContainsKey(key)) saved[key] = new SavedValue
                {
                    Value = element.GetValue(property),
                    HadLocalValue = element.ReadLocalValue(property) != DependencyProperty.UnsetValue
                };
                // WPF ignores SetCurrentValue on a value that is only inherited or the default (owner report, step 25.7: text that
                // inherits its color was never recolored). Those get a local value, which Restore clears again.
                var source = DependencyPropertyHelper.GetValueSource(element, property).BaseValueSource;
                if (!saved[key].HadLocalValue && (source == BaseValueSource.Inherited || source == BaseValueSource.Default || source == BaseValueSource.Local)) element.SetValue(property, value);
                else element.SetCurrentValue(property, value);
            }

            private void Restore(Tuple<DependencyObject, DependencyProperty> key)
            {
                var value = saved[key];
                if (value.HadLocalValue)
                {
                    key.Item1.SetCurrentValue(key.Item2, value.Value);
                    // Re-evaluate a live binding rather than restoring an outdated snapshot.
                    BindingOperations.GetBindingExpression(key.Item1, key.Item2)?.UpdateTarget();
                    BindingOperations.GetMultiBindingExpression(key.Item1, key.Item2)?.UpdateTarget();
                    BindingOperations.GetPriorityBindingExpression(key.Item1, key.Item2)?.UpdateTarget();
                }
                else key.Item1.ClearValue(key.Item2);
                saved.Remove(key);
                if (key.Item1 is Image image && key.Item2 == Image.SourceProperty) iconTints.Remove(image);
            }

            private void PaintIcon(Image image)
            {
                // Small, square-ish images are icons; leave covers, banners, and backgrounds alone.
                if (image.Source == null || image.ActualWidth <= 0 || image.ActualHeight <= 0
                    || image.ActualWidth > 64 || image.ActualHeight > 64
                    || image.ActualWidth / image.ActualHeight < 0.5 || image.ActualWidth / image.ActualHeight > 2) return;
                // Step 25.10 (owner report: covers, achievement icons and game icons turned into solid shapes in shelves in
                // list mode, the achievement widgets and Wrapped): size alone cannot tell an icon from a small picture. Only
                // glyphs (one-color symbols on a transparent background, and drawn vector icons) take the text color.
                var shown = iconTints.TryGetValue(image, out var known) && image.Source == known.Tinted ? known.Original : image.Source;
                if (!IsGlyph(shown)) return;
                if (!iconTints.TryGetValue(image, out var tint) || image.Source != tint.Tinted)
                {
                    var source = image.Source;
                    var width = source.Width > 0 && !double.IsInfinity(source.Width) ? source.Width : image.ActualWidth;
                    var height = source.Height > 0 && !double.IsInfinity(source.Height) ? source.Height : image.ActualHeight;
                    var drawing = new DrawingGroup { OpacityMask = new ImageBrush(source) { Stretch = Stretch.Fill } };
                    drawing.Children.Add(new GeometryDrawing(icon, null, new RectangleGeometry(new Rect(0, 0, width, height))));
                    // Owner report (step 25.7): some icons use an image that cannot be frozen (still loading, animated); leave them.
                    if (!drawing.CanFreeze) return;
                    drawing.Freeze();
                    tint = new IconTint { Tinted = new DrawingImage(drawing), Original = source };
                    tint.Tinted.Freeze();
                    iconTints[image] = tint;
                    // A recycled image may have received a new source binding since the last scan.
                    if (saved.TryGetValue(Tuple.Create((DependencyObject)image, Image.SourceProperty), out var previous)) previous.Value = source;
                }
                Paint(image, Image.SourceProperty, tint.Tinted);
            }

            // Step 25.10: a glyph is a drawn (vector) icon, or a bitmap with a transparent background whose visible pixels are
            // close to one color (little saturation, even brightness). Pictures (covers, achievement icons, game icons) are
            // colorful or opaque. Measured once per bitmap on a small copy.
            private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<BitmapSource, object> glyphs = new System.Runtime.CompilerServices.ConditionalWeakTable<BitmapSource, object>();
            internal static bool IsGlyph(ImageSource source)
            {
                if (source is DrawingImage) return true;
                if (!(source is BitmapSource bitmap)) return false;
                if (bitmap is BitmapImage loading && loading.IsDownloading) return false;
                if (glyphs.TryGetValue(bitmap, out var known)) return (bool)known;
                var result = MeasureGlyph(bitmap);
                try { glyphs.Add(bitmap, result); } catch (ArgumentException) { }
                return result;
            }

            private static bool MeasureGlyph(BitmapSource bitmap)
            {
                try
                {
                    if (bitmap.PixelWidth <= 0 || bitmap.PixelHeight <= 0) return false;
                    var scale = Math.Min(1, 32.0 / Math.Max(bitmap.PixelWidth, bitmap.PixelHeight));
                    BitmapSource small = scale < 1 ? new TransformedBitmap(bitmap, new ScaleTransform(scale, scale)) : bitmap;
                    var converted = new FormatConvertedBitmap(small, PixelFormats.Bgra32, null, 0);
                    int width = converted.PixelWidth, height = converted.PixelHeight; var pixels = new byte[width * height * 4];
                    converted.CopyPixels(pixels, width * 4, 0);
                    int total = width * height, visible = 0, clear = 0; double chroma = 0, sum = 0, squares = 0;
                    for (var i = 0; i < pixels.Length; i += 4)
                    {
                        var alpha = pixels[i + 3];
                        if (alpha < 32) { clear++; continue; }
                        if (alpha < 160) continue; // soft edges say little about the color
                        int b = pixels[i], g = pixels[i + 1], r = pixels[i + 2];
                        var max = Math.Max(r, Math.Max(g, b)); var min = Math.Min(r, Math.Min(g, b));
                        var light = .299 * r + .587 * g + .114 * b;
                        chroma += max - min; sum += light; squares += light * light; visible++;
                    }
                    if (visible == 0) return clear > 0;
                    var mean = sum / visible; var spread = Math.Sqrt(Math.Max(0, squares / visible - mean * mean));
                    return clear >= total * .1 && chroma / visible < 30 && spread < 45;
                }
                catch (Exception) { return false; }
            }

            private void PaintThemeHighlight(FrameworkElement element)
            {
                // FusionZ paints these separately from ListViewItem.Background.
                // Keep their visibility triggers, so selection/hover behavior stays intact.
                var name = element.Name;
                if (element is Shape && (name == "HoverBg" || name == "SelectedBg"
                    || name == "SelectionBackground" || name == "MouseOverBackground"))
                    Paint(element, Shape.FillProperty, highlight);
                if (element is Border border && border.Style != null
                    && ReferenceEquals(border.Style, border.TryFindResource("HighlightBg")))
                    Paint(border, Border.BackgroundProperty, highlight);
            }

            private void RestoreAll()
            {
                foreach (var key in saved.Keys.ToArray()) Restore(key);
            }

            private void Apply()
            {
                if (!host.IsVisible) return;
                touched.Clear();
                Visit(host, false, false, false, baseSurface);
                foreach (var key in saved.Keys.Where(key => !touched.Contains(key)).ToArray()) Restore(key);
            }

            // Step 25.7 (owner report: black text on a black overlay with Material You): the solid backdrop behind this element
            // inside the widget (an info card, an overlay bar, a row), layered on what is behind it.
            private Color? LocalSurface(DependencyObject element, Color? under)
            {
                // Step 25.10 (owner report: Library statistics column headers stayed dark under Glassnite): a control's own
                // Background is only what its template may draw; Glassnite's header template ignores the Windows default (an
                // almost white gradient). The template's Border or Panel that really draws it is visited and counted instead.
                var property = element is Panel ? Panel.BackgroundProperty : element is Border ? Border.BackgroundProperty : null;
                if (property == null) return under;
                var brush = (saved.TryGetValue(Tuple.Create(element, property), out var previous) ? previous.Value : element.GetValue(property)) as Brush;
                if (brush == null) return under;
                Color color; double alpha;
                if (brush is SolidColorBrush solid) { color = solid.Color; alpha = solid.Color.A / 255.0 * brush.Opacity; }
                else if (brush is GradientBrush gradient && gradient.GradientStops.Count > 0)
                {
                    double r = 0, g = 0, b = 0, a = 0; foreach (var stop in gradient.GradientStops) { r += stop.Color.R; g += stop.Color.G; b += stop.Color.B; a += stop.Color.A; }
                    var count = gradient.GradientStops.Count; color = Color.FromRgb((byte)(r / count), (byte)(g / count), (byte)(b / count)); alpha = a / count / 255.0 * brush.Opacity;
                }
                else return under;
                alpha *= (element as UIElement)?.Opacity ?? 1;
                if (alpha < .25) return under;
                return AdaptiveColors.Over(Color.FromRgb(color.R, color.G, color.B), alpha, under ?? Color.FromRgb(color.R, color.G, color.B));
            }

            private static readonly Brush ReadableLight = Freeze(AdaptiveColors.LightText), ReadableDark = Freeze(AdaptiveColors.DarkText);
            // The text brush to use over this surface: the chosen one when readable there, otherwise light or dark text.
            private static Brush ReadableOn(Brush chosen, Color? surface)
            {
                if (surface == null || !(chosen is SolidColorBrush solid)) return chosen;
                if (AdaptiveColors.Contrast(AdaptiveColors.Over(solid.Color, solid.Opacity, surface.Value), surface.Value) >= 3) return chosen;
                return AdaptiveColors.IsDark(surface.Value) ? ReadableLight : ReadableDark;
            }

            private void Visit(DependencyObject element, bool inChart, bool customContentColor, bool inImageWidget, Color? local)
            {
                local = LocalSurface(element, local);
                inImageWidget |= element is Views.ImageWidgetView || GetKeepImageColors(element);
                var type = element.GetType();
                inChart |= type.Name.IndexOf("Chart", StringComparison.OrdinalIgnoreCase) >= 0
                    || type.Name == "GameActivityView" || type.Namespace?.IndexOf("LiveCharts", StringComparison.OrdinalIgnoreCase) >= 0;
                if (element is Views.ClockView clockView) customContentColor = clockView.Settings?.UseCustomColors == true;
                if (element is Views.ShelfGameInfo info) customContentColor = info.Settings?.CustomizeMetadataText == true;
                if (GetPreserveTextColor(element)) customContentColor = true;
                if (element is Views.TextWidgetView textView) customContentColor = textView.Settings?.UseCustomColor == true;
                if (text != null && !customContentColor)
                {
                    if (element is TextBlock) Paint(element, TextBlock.ForegroundProperty, ReadableOn(text, local));
                    else if (element is Control) Paint(element, Control.ForegroundProperty, ReadableOn(text, local));
                }
                else if (guardText != null && !customContentColor && (element is TextBlock || element is Control))
                {
                    // Judge the theme's own color (the saved original when this text was already switched).
                    var property = element is TextBlock ? TextBlock.ForegroundProperty : Control.ForegroundProperty;
                    var original = saved.TryGetValue(Tuple.Create(element, property), out var previous) ? previous.Value : element.GetValue(property);
                    var surface = local ?? guardUnder;
                    if (original is SolidColorBrush solid && AdaptiveColors.Contrast(AdaptiveColors.Over(solid.Color, solid.Opacity, surface), surface) < 3)
                        Paint(element, property, AdaptiveColors.IsDark(surface) ? ReadableLight : ReadableDark);
                }
                if (element is FrameworkElement fe)
                {
                    if (icon != null && !inImageWidget && element is Image image) PaintIcon(image);
                    var bar = element is Border && fe.Name.IndexOf("Bar", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (chart != null && (inChart || bar))
                    {
                        var brush = highlight != null && fe.IsMouseOver ? highlight : chart;
                        if (bar) { Paint(element, Border.BackgroundProperty, brush); Paint(element, Border.BorderBrushProperty, brush); }
                        if (element is Shape shape)
                        {
                            if (shape.Fill != null && !IsTransparent(shape.Fill)) Paint(shape, Shape.FillProperty, brush);
                            if (shape.Stroke != null && !IsTransparent(shape.Stroke)) Paint(shape, Shape.StrokeProperty, brush);
                        }
                    }
                    if (highlight != null)
                    {
                        PaintThemeHighlight(fe);
                        var selected = element is ListBoxItem item && item.IsSelected
                            || element is DataGridRow row && row.IsSelected
                            || element is DataGridCell cell && cell.IsSelected
                            || element is TreeViewItem tree && tree.IsSelected;
                        if (element is Control && (selected || fe.IsMouseOver &&
                            (element is ListBoxItem || element is DataGridRow || element is DataGridCell || element is TreeViewItem || element is DataGridColumnHeader || element is GridViewColumnHeader)))
                            Paint(element, Control.BackgroundProperty, highlight);
                        if (element is ProgressBar) Paint(element, Control.ForegroundProperty, highlight);
                    }
                }
                for (var index = 0; index < VisualTreeHelper.GetChildrenCount(element); index++)
                    Visit(VisualTreeHelper.GetChild(element, index), inChart, customContentColor, inImageWidget, local);
            }

            private static bool IsTransparent(Brush brush) => brush is SolidColorBrush solid && solid.Color.A == 0;
        }
    }
}
