using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace LandingPage.Converters
{
    // Step 25.16 (owner report: crashes with many games): shelf pictures at the size they are shown. The cover grid, wide
    // cards and compact list kept every picture at its full size in memory (a 600x900 cover takes 2 MB, a background 8 MB).
    // Values: the picture and the card width. Parameter: "width factor|height factor" of the card width, or "fixed".
    public sealed class ShelfArtworkConverter : IMultiValueConverter
    {
        // Room for the hover effects, which enlarge covers.
        private const double Sharpness = 1.3;
        private static double dpi;
        private static double Dpi => dpi > 0 ? dpi : dpi = Math.Max(1, (typeof(SystemParameters).GetProperty("DpiX", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) as int? ?? 96) / 96.0);

        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length < 2 || !(values[0] is string file) || string.IsNullOrWhiteSpace(file)) return DependencyProperty.UnsetValue;
            var card = values[1] is double width && width > 0 ? width : 150;
            var factors = (parameter as string ?? "1|1.5").Split('|');
            if (factors[0] == "fixed") { card = 1; factors = new[] { "32", "44" }; } // the compact list's own size
            double Factor(int index) => index < factors.Length && double.TryParse(factors[index], NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : 1;
            try
            {
                var path = File.Exists(file) ? file : LandingPageExtension.Instance?.PlayniteApi?.Database?.GetFullFilePath(file);
                if (!string.IsNullOrEmpty(path) && File.Exists(path)) return Load(path, card * Factor(0), card * Factor(1));
            }
            catch (Exception ex) when (ex is IOException || ex is NotSupportedException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is InvalidOperationException || ex is System.Runtime.InteropServices.COMException || ex is OverflowException) { }
            // Web addresses and formats Windows cannot read: Playnite's own way.
            return (Application.Current?.TryFindResource("ImageStringToImageConverter") as IValueConverter)?.Convert(file, targetType, null, culture) ?? DependencyProperty.UnsetValue;
        }

        // Fills the box like the shelf does (cropped), never larger than the file.
        internal static BitmapSource Load(string path, double boxWidth, double boxHeight)
            => Utils.ImageCache.Covers.File(path, "box" + Math.Ceiling(boxWidth) + "x" + Math.Ceiling(boxHeight), () => Read(path, boxWidth, boxHeight));
        private static BitmapSource Read(string path, double boxWidth, double boxHeight)
        {
            var uri = new Uri(path);
            int width, height;
            using (var stream = File.OpenRead(path))
            {
                var frame = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0];
                width = frame.PixelWidth; height = frame.PixelHeight;
            }
            var scale = Math.Max(boxWidth / width, boxHeight / height) * Sharpness * Dpi;
            var image = new BitmapImage(); image.BeginInit();
            image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile | BitmapCreateOptions.IgnoreImageCache; image.CacheOption = BitmapCacheOption.OnLoad;
            if (scale < .9) image.DecodePixelWidth = Math.Max(1, (int)Math.Ceiling(width * scale));
            image.UriSource = uri; image.EndInit(); image.Freeze();
            return image;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
