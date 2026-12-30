using System;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using LandingPage.Models.Layout;

namespace LandingPage.Controls
{
    // Draws a widget panel from its PanelAppearance: solid or gradient fill and border, shadow/glow, hover effects and a
    // looping idle animation. Attached to the panel border in GridNodeView; the brush/shadow helpers are shared with
    // featured/detail sections (SectionAppearanceBorder).
    public static class PanelAppearanceFrame
    {
        public static readonly DependencyProperty AppearanceProperty = DependencyProperty.RegisterAttached(
            "Appearance", typeof(PanelAppearance), typeof(PanelAppearanceFrame), new PropertyMetadata(null, AppearanceChanged));
        public static PanelAppearance GetAppearance(DependencyObject target) => (PanelAppearance)target.GetValue(AppearanceProperty);
        public static void SetAppearance(DependencyObject target, PanelAppearance value) => target.SetValue(AppearanceProperty, value);

        private static readonly DependencyProperty ControllerProperty = DependencyProperty.RegisterAttached(
            "Controller", typeof(Controller), typeof(PanelAppearanceFrame), new PropertyMetadata(null));

        private static void AppearanceChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
        {
            if (!(target is Border border)) return;
            var controller = (Controller)border.GetValue(ControllerProperty);
            if (controller == null) { controller = new Controller(border); border.SetValue(ControllerProperty, controller); }
            controller.SetAppearance(args.NewValue as PanelAppearance);
        }

        // For tests and diagnostics: whether the idle animation is currently running on this border.
        internal static bool IsIdleRunning(Border border) => ((Controller)border.GetValue(ControllerProperty))?.IdleRunning == true;
        internal static bool IsHovered(Border border) => ((Controller)border.GetValue(ControllerProperty))?.Hovered == true;
        internal static bool HasMaterialSurface(Border border) => ((Controller)border.GetValue(ControllerProperty))?.MaterialSurface == true;
        internal static bool IsFrosted(Border border) => ((Controller)border.GetValue(ControllerProperty))?.Frost.HasFrost == true;
        // Step 25.10: the plate behind the panel (fill, frost and shadow), or null when the panel draws them itself.
        internal static Border Plate(Border border) => ((Controller)border.GetValue(ControllerProperty))?.PlateElement;
        internal static void SimulateHover(Border border, bool hovered) => ((Controller)border.GetValue(ControllerProperty))?.SetHover(hovered);
        internal static Func<bool> SystemAnimationsEnabled = () => SystemParameters.ClientAreaAnimation;

        internal static Color ParseColor(string value, Color fallback)
        {
            try { return (Color)ColorConverter.ConvertFromString(value ?? string.Empty); } catch (Exception) { return fallback; }
        }

        private static Color WithAlpha(Color color, double factor) => Color.FromArgb((byte)Math.Round(color.A * Math.Max(0, Math.Min(1, factor))), color.R, color.G, color.B);

        private static void SetGradientDirection(LinearGradientBrush brush, double angle)
        {
            var radians = angle * Math.PI / 180; var dx = Math.Cos(radians) / 2; var dy = Math.Sin(radians) / 2;
            brush.StartPoint = new Point(.5 - dx, .5 - dy); brush.EndPoint = new Point(.5 + dx, .5 + dy);
        }

        public static Brush CreateBackground(PanelAppearance a)
        {
            var first = ParseColor(a.Background, Colors.Black);
            if (a.BackgroundFill == PanelFill.Solid) return new SolidColorBrush(first) { Opacity = a.BackgroundOpacity };
            var second = WithAlpha(ParseColor(a.BackgroundColor2, Colors.Black), a.GradientEndOpacity);
            return CreateGradient(a.BackgroundFill, first, second, a.BackgroundStops, a.GradientAngle, a.BackgroundOpacity);
        }

        // Step 25.17: the first (0) and end (1) color come first in the list, extra colors follow (WPF orders them by position).
        private static GradientBrush CreateGradient(PanelFill fill, Color first, Color end, string stops, double angle, double opacity)
        {
            GradientBrush brush;
            if (fill == PanelFill.RadialGradient) brush = new RadialGradientBrush(first, end) { RadiusX = .75, RadiusY = .75, Opacity = opacity };
            else { var linear = new LinearGradientBrush(first, end, 0) { Opacity = opacity }; SetGradientDirection(linear, angle); brush = linear; }
            foreach (var stop in PanelGradientStops.Parse(stops)) brush.GradientStops.Add(new GradientStop(stop.Key, stop.Value));
            return brush;
        }

        public static Brush CreateTitleBrush(PanelAppearance a)
        {
            var first = ParseColor(a.TitleColor, Colors.White);
            Brush brush = a.TitleFill == PanelFill.Solid ? (Brush)new SolidColorBrush(first)
                : CreateGradient(a.TitleFill, first, ParseColor(a.TitleColor2, Colors.White), a.TitleStops, a.TitleGradientAngle, 1);
            brush.Freeze(); return brush;
        }

        // Step 25.17: the accent color of theme-styled parts inside a panel or section.
        internal static void ApplyAccent(FrameworkElement host, PanelAppearance a)
        {
            if (a?.CustomizeAccent != true) { host.Resources.Remove("GlyphBrush"); return; }
            var brush = new SolidColorBrush(ParseColor(a.AccentColor, Colors.DodgerBlue)); brush.Freeze(); host.Resources["GlyphBrush"] = brush;
        }

        // The font chosen for the panel (null = the theme's), for widgets that draw their own text.
        internal static readonly DependencyProperty PanelFontProperty = DependencyProperty.RegisterAttached(
            "PanelFont", typeof(FontFamily), typeof(PanelAppearanceFrame), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));
        internal static FontFamily GetPanelFont(DependencyObject target) => (FontFamily)target.GetValue(PanelFontProperty);

        public static Brush CreateBorderBrush(PanelAppearance a)
        {
            var first = ParseColor(a.BorderColor, Colors.Gray);
            if (!a.BorderGradient) return new SolidColorBrush(first) { Opacity = a.BorderOpacity };
            return CreateGradient(a.BorderFill, first, ParseColor(a.BorderColor2, Colors.Gray), a.BorderStops, a.BorderGradientAngle, a.BorderOpacity);
        }

        // Glow pulse turns the shadow into a centered glow; otherwise the configured drop shadow.
        public static DropShadowEffect CreateShadow(PanelAppearance a)
        {
            if (a.IdleAnimation == PanelIdleAnimation.GlowPulse)
                return new DropShadowEffect { Color = ParseColor(a.GlowColor, Colors.DodgerBlue), ShadowDepth = 0, BlurRadius = Math.Max(a.ShadowBlur, 20), Opacity = .15 };
            if (a.Shadow)
                return new DropShadowEffect { Color = ParseColor(a.ShadowColor, Colors.Black), BlurRadius = a.ShadowBlur, ShadowDepth = a.ShadowDepth, Direction = a.ShadowDirection, Opacity = a.ShadowOpacity };
            if (a.HoverGlow)
                return new DropShadowEffect { Color = ParseColor(a.GlowColor, Colors.DodgerBlue), ShadowDepth = 0, BlurRadius = 24, Opacity = 0 };
            return null;
        }

        internal static IEasingFunction CreateEasing(PanelEasing easing)
        {
            switch (easing)
            {
                case PanelEasing.Linear: return null;
                case PanelEasing.Spring: return new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = .35 };
                case PanelEasing.Snappy: return new ExponentialEase { EasingMode = EasingMode.EaseOut, Exponent = 6 };
                case PanelEasing.Bounce: return new BounceEase { EasingMode = EasingMode.EaseOut, Bounces = 2, Bounciness = 3 };
                case PanelEasing.Elastic: return new ElasticEase { EasingMode = EasingMode.EaseOut, Oscillations = 2, Springiness = 5 };
                default: return new CubicEase { EasingMode = EasingMode.EaseOut };
            }
        }

        private sealed class Controller
        {
            private readonly Border border;
            private PanelAppearance appearance;
            private bool subscribed;
            private Brush background, borderBrush;
            // Their colors at rest, by gradient stop: hover and idle animations return to them.
            private Color[] backgroundRest = new Color[0], borderRest = new Color[0];
            private DropShadowEffect effect;
            private readonly ScaleTransform hoverScale = new ScaleTransform(1, 1), idleScale = new ScaleTransform(1, 1);
            private readonly TranslateTransform hoverMove = new TranslateTransform(), idleMove = new TranslateTransform();
            private readonly RotateTransform idleRotate = new RotateTransform();
            private DispatcherTimer idleResume;
            // Step 25.7: frosted glass under the panel fill.
            internal readonly FrostLayer Frost;
            internal bool Hovered { get; private set; }
            internal bool IdleRunning { get; private set; }

            internal Controller(Border border)
            {
                this.border = border; Frost = new FrostLayer(border);
                // A hidden page keeps its plates: building them again is what makes returning slow.
                Utils.PageLife.Watch(border, Begin,
                    () => { resting = false; stale = true; Utils.PerformancePolicy.Changed -= PerformanceChanged; Unsubscribe(); StopIdle(); Frost.Stop(); AdaptiveColors.Changed -= PaletteChanged; AdaptiveColors.Unwatch(border); RemovePlate(); },
                    () => { resting = true; Utils.PerformancePolicy.Changed -= PerformanceChanged; StopIdle(); Frost.Pause(); AdaptiveColors.Unwatch(border); });
                Utils.PerformancePolicy.FollowEffects(border, Apply);
                border.IsVisibleChanged += (sender, args) => { if (border.IsVisible) StartIdle(); else StopIdle(); };
                border.MouseEnter += (sender, args) => SetHover(true);
                border.MouseLeave += (sender, args) => SetHover(false);
            }

            // While its page is hidden a panel only notes that its look changed.
            private bool resting, stale = true;

            private void Begin()
            {
                resting = false; Subscribe();
                AdaptiveColors.Changed -= PaletteChanged; AdaptiveColors.Changed += PaletteChanged;
                Utils.PerformancePolicy.Changed -= PerformanceChanged; Utils.PerformancePolicy.Changed += PerformanceChanged;
                if (stale || usesPalette || PlainMaterialSurface) { stale = false; Apply(); }
                else Frost.Resume(appearance); // idle animations start again through IsVisibleChanged
            }

            internal void SetAppearance(PanelAppearance value)
            {
                Unsubscribe(); appearance = value;
                if (border.IsLoaded) Subscribe();
                if (resting) stale = true; else Apply();
            }

            private void Subscribe() { if (subscribed || appearance == null) return; appearance.PropertyChanged += Changed; subscribed = true; }
            private void Unsubscribe() { if (subscribed && appearance != null) appearance.PropertyChanged -= Changed; subscribed = false; }
            private void Changed(object sender, PropertyChangedEventArgs args) { if (resting) stale = true; else Apply(); }
            // Step 25.7: Material You surfaces follow the palette (background seed, tone).
            // Settings changes can turn the palette on or off, so plain panels re-check too.
            private void PaletteChanged(object sender, EventArgs args) { if (resting) stale |= args != AdaptiveColors.BackgroundChanged; else if (border.IsLoaded && (UsesPalette || MaterialSurface || PlainMaterialSurface)) Apply(); }
            private bool usesPalette;
            private bool UsesPalette => usesPalette;
            internal bool MaterialSurface { get; private set; }
            private static LandingPageSettings GlobalSettings => LandingPageExtension.Instance?.SettingsViewModel?.Settings;
            // Plain panels get a tonal surface when the dashboard uses Material You with surfaces on.
            private bool PlainMaterialSurface => appearance != null && !appearance.Enabled && appearance.ColorMode != PanelColorMode.Theme && appearance.ColorMode != PanelColorMode.Readable
                && AdaptiveColors.EffectiveMode(appearance) == DashboardColorMode.MaterialYou && GlobalSettings?.MaterialSurfaces != false;

            private bool Active => appearance?.Enabled == true;
            private void PerformanceChanged(object sender, EventArgs args) { if (!Utils.PerformancePolicy.LoopsAllowed) StopIdle(); else if (!Hovered) StartIdle(); }
            private bool AnimationsAllowed => Utils.PerformancePolicy.ShortAnimationsAllowed && appearance != null && (!appearance.RespectWindowsAnimations || SystemAnimationsEnabled());

            private void Apply()
            {
                StopIdle();
                MaterialSurface = false;
                usesPalette = appearance != null && (PlainMaterialSurface || (appearance.Enabled && appearance.ColorMode == PanelColorMode.MaterialYou));
                if (usesPalette) AdaptiveColors.Watch(border); else AdaptiveColors.Unwatch(border);
                // Step 25.17: the font and accent color have their own switches and work without the custom panel too.
                ApplyFont(appearance); ApplyAccent(border, appearance);
                if (!Active)
                {
                    Frost.Stop(); RemovePlate();
                    foreach (var property in new DependencyProperty[] { Border.BackgroundProperty, Border.BorderBrushProperty, Border.BorderThicknessProperty, Border.CornerRadiusProperty,
                        Border.PaddingProperty, FrameworkElement.MarginProperty, UIElement.EffectProperty, UIElement.RenderTransformProperty, UIElement.RenderTransformOriginProperty })
                        border.ClearValue(property);
                    background = borderBrush = hoverLight = null; effect = null;
                    if (PlainMaterialSurface && border.IsLoaded)
                    {
                        var palette = AdaptiveColors.PaletteFor(border);
                        border.Background = new SolidColorBrush(palette.Surface) { Opacity = GlobalSettings?.MaterialSurfaceOpacity ?? .78 };
                        border.CornerRadius = new CornerRadius(18); MaterialSurface = true;
                    }
                    return;
                }
                var a = appearance;
                background = CreateBackground(a);
                if (a.ColorMode == PanelColorMode.MaterialYou && border.IsLoaded)
                {
                    // Material You panels: the palette surface instead of the fill color (same opacity and gradient end).
                    var palette = AdaptiveColors.PaletteFor(border);
                    background = a.BackgroundFill == PanelFill.Solid ? (Brush)new SolidColorBrush(palette.Surface) { Opacity = a.BackgroundOpacity }
                        : new LinearGradientBrush(palette.Surface, AdaptiveColors.Over(palette.PrimaryContainer, .35, palette.Surface), 90) { Opacity = a.BackgroundOpacity };
                    MaterialSurface = true;
                }
                // Step 25.10 (owner report: a slow dashboard with a video background and soft, blurry text): the shadow used to
                // sit on the panel border, so the widget's whole content was drawn through the effect (text without
                // ClearType) and, as WPF does not cache effects, drawn again with its shadow on every frame of the video
                // behind it. The fill, frost and shadow now sit on a plate behind the content, cached as a bitmap; the
                // content is drawn directly. Panels outside a layout panel keep drawing everything on the border.
                var plate = Plate();
                Frost.Target = plate;
                Frost.Apply(a, background);
                border.BorderBrush = borderBrush = CreateBorderBrush(a);
                backgroundRest = ColorsOf(background); borderRest = ColorsOf(borderBrush);
                border.BorderThickness = new Thickness(a.BorderWidth);
                border.CornerRadius = new CornerRadius(a.CornerRadius);
                border.Padding = new Thickness(a.Padding);
                border.Margin = new Thickness(a.Margin);
                if (plate != null)
                {
                    // Owner report (step 26.2, Glass: sluggish hovering and menus): brightening the fill on the plate drew its frost and
                    // shadow again for every frame. The same fill lies over the plate instead, invisible until the mouse is on the panel.
                    hoverLight = null;
                    if (a.HoverBrighten > 0 && !a.HoverFill && background != null) { hoverLight = background.CloneCurrentValue(); hoverLight.Opacity = 0; }
                    border.Background = hoverLight ?? Brushes.Transparent; // still takes the mouse for hover effects
                    border.ClearValue(UIElement.EffectProperty);
                    plate.CornerRadius = new CornerRadius(a.CornerRadius);
                    plateHost.Margin = new Thickness(a.Margin);
                    plate.Effect = effect = Utils.PerformancePolicy.EffectsAllowed ? CreateShadow(a) : null;
                }
                else { hoverLight = null; border.Effect = effect = Utils.PerformancePolicy.EffectsAllowed ? CreateShadow(a) : null; }
                var animated = a.HasHoverEffect || a.IdleAnimation != PanelIdleAnimation.None;
                if (animated)
                {
                    foreach (var transform in new Transform[] { hoverScale, idleScale, hoverMove, idleMove, idleRotate }) StopAll(transform);
                    var group = new TransformGroup();
                    foreach (var transform in new Transform[] { idleScale, hoverScale, idleRotate, idleMove, hoverMove }) group.Children.Add(transform);
                    border.RenderTransformOrigin = new Point(.5, .5); border.RenderTransform = group;
                    if (plateHost != null) { plateHost.RenderTransformOrigin = new Point(.5, .5); plateHost.RenderTransform = group; }
                }
                else
                {
                    border.ClearValue(UIElement.RenderTransformProperty); border.ClearValue(UIElement.RenderTransformOriginProperty);
                    plateHost?.ClearValue(UIElement.RenderTransformProperty);
                }
                if (Hovered && a.HasHoverEffect) AnimateHover(true, TimeSpan.Zero);
                StartIdle();
            }

            // ---- Step 25.10: the plate behind the panel ----
            private Border plate; private PanelPlateHost plateHost; private Brush hoverLight;
            internal Border PlateElement => plate;

            // The plate in the panel's layout cell, just under the panel; null when the panel is not in a layout panel.
            private Border Plate()
            {
                if (!(border.Parent is Panel parent)) { RemovePlate(); return null; }
                if (plateHost != null && ReferenceEquals(plateHost.Parent, parent)) return plate;
                RemovePlate();
                plate = new Border { SnapsToDevicePixels = true };
                plateHost = new PanelPlateHost { Child = plate, IsHitTestVisible = false, Focusable = false };
                double scale = 1; try { scale = Math.Max(1, VisualTreeHelper.GetDpi(border).DpiScaleX); } catch (Exception) { }
                plateHost.Cache = new BitmapCache { RenderAtScale = scale, SnapsToDevicePixels = true };
                Grid.SetRow(plateHost, Grid.GetRow(border)); Grid.SetColumn(plateHost, Grid.GetColumn(border));
                Grid.SetRowSpan(plateHost, Grid.GetRowSpan(border)); Grid.SetColumnSpan(plateHost, Grid.GetColumnSpan(border));
                Panel.SetZIndex(plateHost, Panel.GetZIndex(border));
                plateHost.HorizontalAlignment = border.HorizontalAlignment; plateHost.VerticalAlignment = border.VerticalAlignment;
                plateHost.SetBinding(UIElement.VisibilityProperty, new System.Windows.Data.Binding(nameof(UIElement.Visibility)) { Source = border });
                plateHost.SetBinding(UIElement.OpacityProperty, new System.Windows.Data.Binding(nameof(UIElement.Opacity)) { Source = border });
                parent.Children.Insert(parent.Children.IndexOf(border), plateHost);
                return plate;
            }

            private void RemovePlate()
            {
                if (plateHost?.Parent is Panel parent) parent.Children.Remove(plateHost);
                plateHost = null; plate = null; Frost.Target = null;
            }

            // Step 25.7 (review: only six widgets could choose a font): themes style text through the "FontFamily" resource,
            // so overriding it for this panel changes its text; the inherited font covers text without a style. Text with a font of
            // its own (statistics values and labels) keeps it.
            private void ApplyFont(PanelAppearance a)
            {
                var font = Models.TextPlaceholders.Font(a?.FontFamily);
                var title = (border.Child as Panel)?.Children.OfType<TextBlock>().FirstOrDefault(WidgetPalette.GetIsTitle);
                if (font == null)
                {
                    border.Resources.Remove("FontFamily"); border.ClearValue(System.Windows.Documents.TextElement.FontFamilyProperty); border.ClearValue(PanelFontProperty);
                    title?.ClearValue(TextBlock.FontFamilyProperty); return;
                }
                border.Resources["FontFamily"] = font; border.SetValue(System.Windows.Documents.TextElement.FontFamilyProperty, font); border.SetValue(PanelFontProperty, font);
                if (title == null) return;
                // The title keeps the theme's font when asked to.
                if (a.TitleUsesFont || !(border.Parent is FrameworkElement outside)) title.ClearValue(TextBlock.FontFamilyProperty);
                else title.FontFamily = outside.TryFindResource("FontFamily") as FontFamily ?? System.Windows.Documents.TextElement.GetFontFamily(outside);
            }

            private static Color[] ColorsOf(Brush brush) => brush is SolidColorBrush solid ? new[] { solid.Color }
                : brush is GradientBrush gradient ? gradient.GradientStops.Select(stop => stop.Color).ToArray() : new Color[0];
            // Animates every color of a brush to one color, or back to its colors at rest.
            private static void AnimateColors(Brush brush, Color[] rest, Color? target, Func<Color, ColorAnimation> to)
            {
                if (brush is SolidColorBrush solid && rest.Length == 1) solid.BeginAnimation(SolidColorBrush.ColorProperty, to(target ?? rest[0]));
                else if (brush is GradientBrush gradient)
                    for (var i = 0; i < gradient.GradientStops.Count && i < rest.Length; i++) gradient.GradientStops[i].BeginAnimation(GradientStop.ColorProperty, to(target ?? rest[i]));
            }

            private static void StopAll(Transform transform)
            {
                if (transform is ScaleTransform scale) { scale.BeginAnimation(ScaleTransform.ScaleXProperty, null); scale.BeginAnimation(ScaleTransform.ScaleYProperty, null); scale.ScaleX = scale.ScaleY = 1; }
                else if (transform is TranslateTransform move) { move.BeginAnimation(TranslateTransform.XProperty, null); move.BeginAnimation(TranslateTransform.YProperty, null); move.X = move.Y = 0; }
                else if (transform is RotateTransform rotate) { rotate.BeginAnimation(RotateTransform.AngleProperty, null); rotate.Angle = 0; }
            }

            internal void SetHover(bool value)
            {
                if (Hovered == value) return;
                Hovered = value;
                if (!Active || !appearance.HasHoverEffect) return;
                AnimateHover(value, AnimationsAllowed ? TimeSpan.FromMilliseconds(appearance.HoverDuration) : TimeSpan.Zero);
            }

            private void AnimateHover(bool on, TimeSpan duration)
            {
                var a = appearance; var easing = CreateEasing(a.HoverEasing);
                DoubleAnimation To(double value) => new DoubleAnimation(value, new Duration(duration)) { EasingFunction = easing };
                ColorAnimation ToColor(Color value) => new ColorAnimation(value, new Duration(duration)) { EasingFunction = easing };
                var scale = on ? a.HoverScale : 1;
                hoverScale.BeginAnimation(ScaleTransform.ScaleXProperty, To(scale)); hoverScale.BeginAnimation(ScaleTransform.ScaleYProperty, To(scale));
                hoverMove.BeginAnimation(TranslateTransform.YProperty, To(on ? -a.HoverLift : 0));
                if (a.HoverGlow && effect != null)
                {
                    var rest = CreateShadow(a);
                    effect.BeginAnimation(DropShadowEffect.ColorProperty, ToColor(on ? ParseColor(a.GlowColor, Colors.DodgerBlue) : rest.Color));
                    effect.BeginAnimation(DropShadowEffect.ShadowDepthProperty, To(on ? 0 : rest.ShadowDepth));
                    effect.BeginAnimation(DropShadowEffect.BlurRadiusProperty, To(on ? Math.Max(a.ShadowBlur, 24) : rest.BlurRadius));
                    effect.BeginAnimation(DropShadowEffect.OpacityProperty, To(on ? .85 : rest.Opacity));
                }
                if (hoverLight != null)
                {
                    // As much of the fill on top as makes both together as opaque as the brightened fill.
                    var light = a.BackgroundOpacity >= 1 ? 0 : (Math.Min(1, a.BackgroundOpacity + a.HoverBrighten) - a.BackgroundOpacity) / (1 - a.BackgroundOpacity);
                    hoverLight.BeginAnimation(Brush.OpacityProperty, To(on ? light : 0));
                }
                else if (a.HoverBrighten > 0 && background != null)
                    background.BeginAnimation(Brush.OpacityProperty, To(on ? Math.Min(1, a.BackgroundOpacity + a.HoverBrighten) : a.BackgroundOpacity));
                if (a.HoverHighlightBorder && borderBrush != null)
                {
                    AnimateColors(borderBrush, borderRest, on ? ParseColor(a.HoverBorderColor, Colors.White) : (Color?)null, ToColor);
                    borderBrush.BeginAnimation(Brush.OpacityProperty, To(on ? 1 : a.BorderOpacity));
                }
                if (a.HoverFill) AnimateColors(background, backgroundRest, on ? ParseColor(a.HoverFillColor, Colors.DodgerBlue) : (Color?)null, ToColor);
                // Hover took over properties the idle animation drives: resume it once the hover-out has finished.
                var interrupted = (a.IdleAnimation == PanelIdleAnimation.GlowPulse && a.HoverGlow) || (a.IdleAnimation == PanelIdleAnimation.ColorShift && (a.HoverHighlightBorder || a.HoverFill));
                if (!on && interrupted)
                {
                    idleResume?.Stop();
                    idleResume = new DispatcherTimer(DispatcherPriority.Background, border.Dispatcher) { Interval = duration + TimeSpan.FromMilliseconds(20) };
                    idleResume.Tick += (sender, args) => { idleResume.Stop(); idleResume = null; if (!Hovered) { StopIdle(); StartIdle(); } };
                    idleResume.Start();
                }
            }

            private void StartIdle()
            {
                if (IdleRunning || !Active || !border.IsLoaded || !border.IsVisible || !AnimationsAllowed || !Utils.PerformancePolicy.LoopsAllowed) return;
                var a = appearance; if (a.IdleAnimation == PanelIdleAnimation.None) return;
                var half = new Duration(TimeSpan.FromSeconds(a.IdleDuration / 2)); var full = new Duration(TimeSpan.FromSeconds(a.IdleDuration));
                var wave = new SineEase { EasingMode = EasingMode.EaseInOut };
                DoubleAnimation Wave(double from, double to) => new DoubleAnimation(from, to, half) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = wave };
                ColorAnimation Shift(Color from, Color to) => new ColorAnimation(from, to, half) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = wave };
                var intensity = a.IdleIntensity;
                switch (a.IdleAnimation)
                {
                    case PanelIdleAnimation.Breathe: border.BeginAnimation(UIElement.OpacityProperty, Wave(1, 1 - .5 * intensity)); break;
                    case PanelIdleAnimation.Float: idleMove.BeginAnimation(TranslateTransform.YProperty, Wave(0, -(2 + 10 * intensity))); break;
                    case PanelIdleAnimation.Pulse:
                        var grow = 1 + .05 * intensity;
                        idleScale.BeginAnimation(ScaleTransform.ScaleXProperty, Wave(1, grow)); idleScale.BeginAnimation(ScaleTransform.ScaleYProperty, Wave(1, grow)); break;
                    case PanelIdleAnimation.Sway:
                        var angle = .5 + 2.5 * intensity; idleRotate.BeginAnimation(RotateTransform.AngleProperty, Wave(-angle, angle)); break;
                    case PanelIdleAnimation.GlowPulse:
                        effect?.BeginAnimation(DropShadowEffect.OpacityProperty, Wave(.15, .15 + .75 * intensity)); break;
                    case PanelIdleAnimation.RotateGradient:
                        foreach (var brush in new[] { background, borderBrush })
                            if (brush is GradientBrush)
                            {
                                var spin = new RotateTransform(0, .5, .5); brush.RelativeTransform = spin;
                                spin.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 360, full) { RepeatBehavior = RepeatBehavior.Forever });
                            }
                        break;
                    case PanelIdleAnimation.ColorShift:
                        ShiftBrush(background, ParseColor(a.Background, Colors.Black), WithAlpha(ParseColor(a.BackgroundColor2, Colors.Black), a.BackgroundFill == PanelFill.Solid ? 1 : a.GradientEndOpacity), Shift);
                        ShiftBrush(borderBrush, ParseColor(a.BorderColor, Colors.Gray), ParseColor(a.BorderColor2, Colors.Gray), Shift);
                        break;
                }
                IdleRunning = true;
            }

            private static void ShiftBrush(Brush brush, Color first, Color second, Func<Color, Color, ColorAnimation> shift)
            {
                if (brush is SolidColorBrush solid) solid.BeginAnimation(SolidColorBrush.ColorProperty, shift(first, second));
                else if (brush is GradientBrush gradient && gradient.GradientStops.Count >= 2)
                {
                    gradient.GradientStops[0].BeginAnimation(GradientStop.ColorProperty, shift(first, second));
                    gradient.GradientStops[1].BeginAnimation(GradientStop.ColorProperty, shift(second, first));
                    // Extra colors move to the color of the next one (the last to the first color).
                    var colors = ColorsOf(gradient);
                    for (var i = 2; i < colors.Length; i++) gradient.GradientStops[i].BeginAnimation(GradientStop.ColorProperty, shift(colors[i], i + 1 < colors.Length ? colors[i + 1] : first));
                }
            }

            private void StopIdle()
            {
                idleResume?.Stop(); idleResume = null;
                if (!IdleRunning) return;
                IdleRunning = false;
                border.BeginAnimation(UIElement.OpacityProperty, null);
                foreach (var transform in new Transform[] { idleScale, idleMove, idleRotate }) StopAll(transform);
                effect?.BeginAnimation(DropShadowEffect.OpacityProperty, null);
                foreach (var brush in new[] { background, borderBrush })
                {
                    if (brush == null) continue;
                    (brush.RelativeTransform as RotateTransform)?.BeginAnimation(RotateTransform.AngleProperty, null);
                    if (brush is SolidColorBrush solid) solid.BeginAnimation(SolidColorBrush.ColorProperty, null);
                    else if (brush is GradientBrush gradient) foreach (var stop in gradient.GradientStops) stop.BeginAnimation(GradientStop.ColorProperty, null);
                }
            }
        }
    }
}
