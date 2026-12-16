using System;
using System.ComponentModel;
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
            if (a.BackgroundFill == PanelFill.RadialGradient)
                return new RadialGradientBrush(first, second) { RadiusX = .75, RadiusY = .75, Opacity = a.BackgroundOpacity };
            var linear = new LinearGradientBrush(first, second, 0) { Opacity = a.BackgroundOpacity };
            SetGradientDirection(linear, a.GradientAngle); return linear;
        }

        public static Brush CreateBorderBrush(PanelAppearance a)
        {
            var first = ParseColor(a.BorderColor, Colors.Gray);
            if (!a.BorderGradient) return new SolidColorBrush(first) { Opacity = a.BorderOpacity };
            var linear = new LinearGradientBrush(first, ParseColor(a.BorderColor2, Colors.Gray), 0) { Opacity = a.BorderOpacity };
            SetGradientDirection(linear, a.GradientAngle); return linear;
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
                border.Loaded += (sender, args) => { Subscribe(); AdaptiveColors.Changed -= PaletteChanged; AdaptiveColors.Changed += PaletteChanged; Apply(); };
                border.Unloaded += (sender, args) => { Unsubscribe(); StopIdle(); Frost.Stop(); RemovePlate(); AdaptiveColors.Changed -= PaletteChanged; AdaptiveColors.Unwatch(border); };
                border.IsVisibleChanged += (sender, args) => { if (border.IsVisible) StartIdle(); else StopIdle(); };
                border.MouseEnter += (sender, args) => SetHover(true);
                border.MouseLeave += (sender, args) => SetHover(false);
            }

            internal void SetAppearance(PanelAppearance value)
            {
                Unsubscribe(); appearance = value;
                if (border.IsLoaded) Subscribe();
                Apply();
            }

            private void Subscribe() { if (subscribed || appearance == null) return; appearance.PropertyChanged += Changed; subscribed = true; }
            private void Unsubscribe() { if (subscribed && appearance != null) appearance.PropertyChanged -= Changed; subscribed = false; }
            private void Changed(object sender, PropertyChangedEventArgs args) => Apply();
            // Step 25.7: Material You surfaces follow the palette (background seed, tone).
            // Settings changes can turn the palette on or off, so plain panels re-check too.
            private void PaletteChanged(object sender, EventArgs args) { if (border.IsLoaded && (UsesPalette || MaterialSurface || PlainMaterialSurface)) Apply(); }
            private bool usesPalette;
            private bool UsesPalette => usesPalette;
            internal bool MaterialSurface { get; private set; }
            private static LandingPageSettings GlobalSettings => LandingPageExtension.Instance?.SettingsViewModel?.Settings;
            // Plain panels get a tonal surface when the dashboard uses Material You with surfaces on.
            private bool PlainMaterialSurface => appearance != null && !appearance.Enabled && appearance.ColorMode != PanelColorMode.Theme && appearance.ColorMode != PanelColorMode.Readable
                && AdaptiveColors.EffectiveMode(appearance) == DashboardColorMode.MaterialYou && GlobalSettings?.MaterialSurfaces != false;

            private bool Active => appearance?.Enabled == true;
            private bool AnimationsAllowed => appearance != null && (!appearance.RespectWindowsAnimations || SystemAnimationsEnabled());

            private void Apply()
            {
                StopIdle();
                MaterialSurface = false;
                usesPalette = appearance != null && (PlainMaterialSurface || (appearance.Enabled && appearance.ColorMode == PanelColorMode.MaterialYou));
                if (usesPalette) AdaptiveColors.Watch(border); else AdaptiveColors.Unwatch(border);
                if (!Active)
                {
                    Frost.Stop(); RemovePlate(); ApplyFont(null);
                    foreach (var property in new DependencyProperty[] { Border.BackgroundProperty, Border.BorderBrushProperty, Border.BorderThicknessProperty, Border.CornerRadiusProperty,
                        Border.PaddingProperty, FrameworkElement.MarginProperty, UIElement.EffectProperty, UIElement.RenderTransformProperty, UIElement.RenderTransformOriginProperty })
                        border.ClearValue(property);
                    background = borderBrush = null; effect = null;
                    if (PlainMaterialSurface && border.IsLoaded)
                    {
                        var palette = AdaptiveColors.PaletteFor(border);
                        border.Background = new SolidColorBrush(palette.Surface) { Opacity = GlobalSettings?.MaterialSurfaceOpacity ?? .78 };
                        border.CornerRadius = new CornerRadius(18); MaterialSurface = true;
                    }
                    return;
                }
                var a = appearance; ApplyFont(a.FontFamily);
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
                border.BorderThickness = new Thickness(a.BorderWidth);
                border.CornerRadius = new CornerRadius(a.CornerRadius);
                border.Padding = new Thickness(a.Padding);
                border.Margin = new Thickness(a.Margin);
                if (plate != null)
                {
                    border.Background = Brushes.Transparent; // still takes the mouse for hover effects
                    border.ClearValue(UIElement.EffectProperty);
                    plate.CornerRadius = new CornerRadius(a.CornerRadius);
                    plateHost.Margin = new Thickness(a.Margin);
                    plate.Effect = effect = CreateShadow(a);
                }
                else border.Effect = effect = CreateShadow(a);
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
            private Border plate, plateHost;
            internal Border PlateElement => plate;

            // The plate in the panel's layout cell, just under the panel; null when the panel is not in a layout panel.
            private Border Plate()
            {
                if (!(border.Parent is Panel parent)) { RemovePlate(); return null; }
                if (plateHost != null && ReferenceEquals(plateHost.Parent, parent)) return plate;
                RemovePlate();
                plate = new Border { SnapsToDevicePixels = true };
                plateHost = new Border { Child = plate, IsHitTestVisible = false, Focusable = false };
                double scale = 1; try { scale = Math.Max(1, VisualTreeHelper.GetDpi(border).DpiScaleX); } catch (Exception) { }
                plateHost.CacheMode = new BitmapCache { RenderAtScale = scale, SnapsToDevicePixels = true };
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
            // so overriding it for this panel changes its text; the inherited font covers text without a style. Widgets that
            // set their own font keep it.
            private void ApplyFont(string name)
            {
                var font = Models.TextPlaceholders.Font(name);
                if (font == null) { border.Resources.Remove("FontFamily"); border.ClearValue(System.Windows.Documents.TextElement.FontFamilyProperty); return; }
                border.Resources["FontFamily"] = font; border.SetValue(System.Windows.Documents.TextElement.FontFamilyProperty, font);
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
                if (a.HoverBrighten > 0 && background != null)
                    background.BeginAnimation(Brush.OpacityProperty, To(on ? Math.Min(1, a.BackgroundOpacity + a.HoverBrighten) : a.BackgroundOpacity));
                if (a.HoverHighlightBorder && borderBrush != null)
                {
                    var hover = ParseColor(a.HoverBorderColor, Colors.White);
                    if (borderBrush is SolidColorBrush solid) solid.BeginAnimation(SolidColorBrush.ColorProperty, ToColor(on ? hover : ParseColor(a.BorderColor, Colors.Gray)));
                    else if (borderBrush is GradientBrush gradient)
                        for (var i = 0; i < gradient.GradientStops.Count; i++)
                            gradient.GradientStops[i].BeginAnimation(GradientStop.ColorProperty, ToColor(on ? hover : ParseColor(i == 0 ? a.BorderColor : a.BorderColor2, Colors.Gray)));
                    borderBrush.BeginAnimation(Brush.OpacityProperty, To(on ? 1 : a.BorderOpacity));
                }
                // Hover took over properties the idle animation drives: resume it once the hover-out has finished.
                var interrupted = (a.IdleAnimation == PanelIdleAnimation.GlowPulse && a.HoverGlow) || (a.IdleAnimation == PanelIdleAnimation.ColorShift && a.HoverHighlightBorder);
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
                if (IdleRunning || !Active || !border.IsLoaded || !border.IsVisible || !AnimationsAllowed) return;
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
