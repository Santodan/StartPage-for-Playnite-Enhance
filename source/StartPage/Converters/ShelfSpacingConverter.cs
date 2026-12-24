using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace LandingPage.Converters
{
    // Step 25.2: space between the shelves of one widget, split above and below each shelf.
    public class ShelfSpacingConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var spacing = value is double number && !double.IsNaN(number) && !double.IsInfinity(number) ? Math.Max(0, number) : 0;
            return new Thickness(0, spacing / 2, 0, spacing / 2);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
    }

    // Step 25.2 second pass: the line under a Most Played heading (shown unless turned off).
    public class MostPlayedLineConverter : IValueConverter
    {
        public static readonly MostPlayedLineConverter Instance = new MostPlayedLineConverter();
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is bool show && !show ? new Thickness(0) : new Thickness(0, 0, 0, 1);
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
    }

    // Step 25.19: true for text that is not empty (a game with a background picture).
    public class HasTextConverter : IValueConverter
    {
        public static readonly HasTextConverter Instance = new HasTextConverter();
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is string text && !string.IsNullOrWhiteSpace(text);
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;
    }
}
