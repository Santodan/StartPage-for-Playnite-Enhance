using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace LandingPage.Controls
{
    // Step 25.2 second pass: rounds an element's corners by clipping it to a rounded rectangle that follows its size.
    // A radius of 0 removes the clip, so elements keep their earlier square look by default.
    public static class RoundedClip
    {
        public static readonly DependencyProperty RadiusProperty = DependencyProperty.RegisterAttached(
            "Radius", typeof(double), typeof(RoundedClip), new PropertyMetadata(0d, RadiusChanged));
        public static double GetRadius(DependencyObject element) => (double)element.GetValue(RadiusProperty);
        public static void SetRadius(DependencyObject element, double value) => element.SetValue(RadiusProperty, value);

        private static void RadiusChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            if (!(sender is FrameworkElement element)) return;
            element.SizeChanged -= Element_SizeChanged;
            if (GetRadius(element) > 0) element.SizeChanged += Element_SizeChanged;
            Apply(element);
        }

        private static void Element_SizeChanged(object sender, SizeChangedEventArgs args) => Apply((FrameworkElement)sender);

        internal static void Apply(FrameworkElement element)
        {
            var radius = GetRadius(element);
            if (!(radius > 0) || double.IsInfinity(radius)) { element.ClearValue(UIElement.ClipProperty); return; }
            var geometry = new RectangleGeometry(new Rect(0, 0, element.ActualWidth, element.ActualHeight), radius, radius);
            geometry.Freeze();
            element.Clip = geometry;
        }
    }

    // Height of shelf artwork: [width, use own aspect ratio, own ratio, optional shared ratio]. Without its own ratio the
    // shared ratio is used when given, otherwise width x the multiplier in the parameter (the grid style's fixed 1.4).
    public class ShelfArtworkHeightConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values == null || values.Length < 3 || !(values[0] is double width)) return 0d;
            if (values[1] is bool own && own && values[2] is double ownRatio && ownRatio > 0) return width / ownRatio;
            if (values.Length > 3 && values[3] is double sharedRatio && sharedRatio > 0) return width / sharedRatio;
            var multiplier = double.TryParse(parameter as string, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : 1.4;
            return width * multiplier;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    // Info card background over the artwork: [color, opacity, gradient, vertical position]. Without the gradient it is the earlier
    // flat color; with it the color fades in from transparent on the side facing the middle of the artwork.
    public class MetadataBackgroundConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            Color color;
            try { color = (Color)ColorConverter.ConvertFromString(values?.Length > 0 ? values[0] as string : null); } catch (Exception) { color = Colors.Black; }
            var opacity = values?.Length > 1 && values[1] is double value ? Math.Max(0, Math.Min(1, value)) : 0.7;
            var gradient = values?.Length > 2 && values[2] is bool on && on;
            if (!gradient) { var solid = new SolidColorBrush(color) { Opacity = opacity }; solid.Freeze(); return solid; }
            var top = values?.Length > 3 && values[3] is VerticalAlignment alignment && alignment == VerticalAlignment.Top;
            // Step 25.11: how much of the area the fade takes (from the open side), 0.6 by default.
            var length = values?.Length > 4 && values[4] is double fade ? Math.Max(0.1, Math.Min(1, fade)) : 0.6;
            var clear = Color.FromArgb(0, color.R, color.G, color.B);
            var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1), Opacity = opacity };
            brush.GradientStops.Add(new GradientStop(top ? color : clear, 0));
            brush.GradientStops.Add(new GradientStop(color, top ? 1 - length : length));
            brush.GradientStops.Add(new GradientStop(top ? clear : color, 1));
            brush.Freeze();
            return brush;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
