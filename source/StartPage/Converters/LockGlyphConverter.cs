using System;
using System.Globalization;
using System.Windows.Data;

namespace LandingPage.Converters
{
    // Edit Mode panel label: appends a lock symbol to locked panels.
    public class LockGlyphConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value is bool locked && locked ? "  \U0001F512" : string.Empty;
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
