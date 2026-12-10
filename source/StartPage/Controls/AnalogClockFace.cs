using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using LandingPage.Settings;

namespace LandingPage.Controls
{
    // Step 25.6: analog face for the clock widget (face, rim, ticks, optional numbers, hour/minute/second hands).
    // Theme colors by default; the clock's analog colors when "Use custom analog colors" is on.
    public sealed class AnalogClockFace : FrameworkElement
    {
        private ClockSettings settings;
        private DateTime time = DateTime.Now;
        internal ClockSettings Settings { get => settings; set { settings = value; InvalidateMeasure(); InvalidateVisual(); } }
        internal DateTime Time { get => time; set { time = value; InvalidateVisual(); } }
        public AnalogClockFace() { IsHitTestVisible = false; SnapsToDevicePixels = true; }

        protected override Size MeasureOverride(Size available)
        {
            var size = settings?.AnalogSize ?? 160;
            return new Size(size, size);
        }

        private Brush Theme(string key, Brush fallback) => TryFindResource(key) as Brush ?? fallback;
        private static Brush Custom(string color, Brush fallback)
        {
            try { var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)); brush.Freeze(); return brush; }
            catch (FormatException) { return fallback; }
        }

        private bool renderFailed;
        // An exception while drawing would crash Playnite: draw nothing instead and log it once.
        protected override void OnRender(DrawingContext context)
        {
            base.OnRender(context);
            try { Draw(context); }
            catch (Exception ex)
            {
                if (!renderFailed) LandingPageExtension.logger?.Error(ex, "Analog clock face could not be drawn.");
                renderFailed = true;
            }
        }

        // Theme brushes may be animated or bound (not freezable): copy their current value instead of freezing them.
        internal static Brush Tinted(Brush source, double opacity)
        {
            Brush tint = source is SolidColorBrush solid ? new SolidColorBrush(solid.Color) : source.CloneCurrentValue();
            tint.Opacity = opacity * (source?.Opacity ?? 1);
            if (tint.CanFreeze) tint.Freeze();
            return tint;
        }

        private void Draw(DrawingContext context)
        {
            var options = settings ?? new ClockSettings();
            var size = Math.Min(RenderSize.Width, RenderSize.Height); if (size <= 4) return;
            var center = new Point(RenderSize.Width / 2, RenderSize.Height / 2); var radius = size / 2 - 1;
            var text = Theme("TextBrush", Brushes.White);
            Brush face, rim, hands, second;
            if (options.AnalogCustomColors)
            {
                face = Custom(options.FaceColor, Brushes.Transparent); rim = Custom(options.RimColor, text);
                hands = Custom(options.HandColor, text); second = Custom(options.SecondHandColor, Brushes.IndianRed);
            }
            else
            {
                face = Tinted(text, .08); rim = text; hands = text; second = Theme("GlyphBrush", Brushes.IndianRed);
            }
            var scale = size / 160 * options.AnalogHandWidth;
            context.DrawEllipse(face, new Pen(rim, Math.Max(1, 2 * size / 160)), center, radius - size / 160, radius - size / 160);
            if (options.AnalogTicks != ClockTicks.None)
                for (var tick = 0; tick < 60; tick++)
                {
                    var hour = tick % 5 == 0;
                    if (!hour && options.AnalogTicks == ClockTicks.Hours) continue;
                    var angle = tick * Math.PI / 30; var outer = radius * .92; var inner = radius * (hour ? .80 : .87);
                    context.DrawLine(new Pen(rim, Math.Max(.75, (hour ? 3 : 1.2) * size / 160)) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round },
                        Polar(center, inner, angle), Polar(center, outer, angle));
                }
            if (options.AnalogNumbers)
            {
                var typeface = new Typeface(Models.TextPlaceholders.Font(options.FontFamily) ?? new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
                var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
                for (var hour = 1; hour <= 12; hour++)
                {
                    var label = new FormattedText(hour.ToString(CultureInfo.CurrentCulture), CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, Math.Max(6, size * .1), rim, dpi);
                    var point = Polar(center, radius * (options.AnalogTicks == ClockTicks.None ? .82 : .66), hour * Math.PI / 6);
                    context.DrawText(label, new Point(point.X - label.Width / 2, point.Y - label.Height / 2));
                }
            }
            var minutes = time.Minute + time.Second / 60.0; var hours = time.Hour % 12 + minutes / 60;
            Hand(context, center, hands, radius * .5, 6 * scale, hours * Math.PI / 6);
            Hand(context, center, hands, radius * .75, 4 * scale, minutes * Math.PI / 30);
            if (options.AnalogSecondHand) Hand(context, center, second, radius * .85, 1.5 * scale, time.Second * Math.PI / 30, radius * .15);
            context.DrawEllipse(options.AnalogSecondHand ? second : hands, null, center, 4 * scale, 4 * scale);
        }

        private static void Hand(DrawingContext context, Point center, Brush brush, double length, double width, double angle, double tail = 0)
        {
            var pen = new Pen(brush, Math.Max(.75, width)) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            context.DrawLine(pen, Polar(center, -tail, angle), Polar(center, length, angle));
        }

        // Angle 0 = 12 o'clock, clockwise.
        private static Point Polar(Point center, double distance, double angle) => new Point(center.X + distance * Math.Sin(angle), center.Y - distance * Math.Cos(angle));
    }
}
