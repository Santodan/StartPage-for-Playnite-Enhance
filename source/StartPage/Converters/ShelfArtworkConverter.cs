using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LandingPage.Converters
{
    // Step 26.2: the covers of cover rows (shelves and Most played), read on worker threads by CoverLoader. They were read on the
    // interface thread while the page was laid out. Values: the picture and the width and height it is shown at.
    // Without "Load cover images at a lower resolution" the size has no limit, so the file keeps its full size.
    public sealed class RowCoverConverter : IMultiValueConverter
    {
        public static readonly RowCoverConverter Instance = new RowCoverConverter();
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length < 3 || !(values[0] is string file) || string.IsNullOrWhiteSpace(file)) return DependencyProperty.UnsetValue;
            // Not sized yet: wait, or the cover would be read twice.
            if (!(values[1] is double width) || !(values[2] is double height) || !(width > 0) || !(height > 0)) return DependencyProperty.UnsetValue;
            return LandingPageExtension.Instance?.Settings?.DownScaleCovers == false
                ? new Controls.CoverRequest { File = file, Width = double.PositiveInfinity, Height = double.PositiveInfinity }
                : new Controls.CoverRequest { File = file, Width = width, Height = height };
        }
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }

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
            Box(values[1], parameter, out var boxWidth, out var boxHeight);
            if (typeof(Controls.CoverRequest).IsAssignableFrom(targetType)) return new Controls.CoverRequest { File = file, Width = boxWidth, Height = boxHeight };
            try
            {
                var path = PathOf(file);
                if (path != null) return Load(path, boxWidth, boxHeight);
            }
            catch (Exception ex) when (CannotRead(ex)) { }
            return PlayniteImage(file) ?? DependencyProperty.UnsetValue;
        }

        private static void Box(object cardWidth, object parameter, out double boxWidth, out double boxHeight)
        {
            var card = cardWidth is double width && width > 0 ? width : 150;
            var factors = (parameter as string ?? "1|1.5").Split('|');
            if (factors[0] == "fixed") { card = 1; factors = new[] { "32", "44" }; } // the compact list's own size
            double Factor(int index) => index < factors.Length && double.TryParse(factors[index], NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : 1;
            boxWidth = card * Factor(0); boxHeight = card * Factor(1);
        }

        internal static bool CannotRead(Exception ex) => ex is IOException || ex is NotSupportedException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is InvalidOperationException || ex is System.Runtime.InteropServices.COMException || ex is OverflowException;

        // The file on disk, or null for web addresses and missing files.
        internal static string PathOf(string file)
        {
            var path = File.Exists(file) ? file : LandingPageExtension.Instance?.PlayniteApi?.Database?.GetFullFilePath(file);
            return !string.IsNullOrEmpty(path) && File.Exists(path) ? path : null;
        }

        // Web addresses and formats Windows cannot read: Playnite's own way.
        internal static ImageSource PlayniteImage(string file)
            => (Application.Current?.TryFindResource("ImageStringToImageConverter") as IValueConverter)?.Convert(file, typeof(ImageSource), null, CultureInfo.CurrentCulture) as ImageSource;

        // Step 26.2 (the Library page froze for 4 seconds): Playnite keeps many backgrounds as web addresses and its own converter
        // downloads them on the interface thread, one after another. This uses the same download folder, but on a worker thread.
        internal static bool IsWeb(string file) => file != null && (file.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || file.StartsWith("https://", StringComparison.OrdinalIgnoreCase));
        // Playnite's own download cache: returns the local file, empty when the download failed. Null when this Playnite has none.
        internal static Func<string, string> WebDownload = FindWebDownload();
        private static Func<string, string> FindWebDownload()
        {
            try
            {
                var method = Type.GetType("Playnite.HttpFileCache, Playnite")?.GetMethod("GetWebFile", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(string) }, null);
                return method?.ReturnType == typeof(string) ? (Func<string, string>)Delegate.CreateDelegate(typeof(Func<string, string>), method) : null;
            }
            catch (Exception) { return null; }
        }

        // Fills the box like the shelf does (cropped), never larger than the file.
        internal static BitmapSource Load(string path, double boxWidth, double boxHeight)
            => Utils.ImageCache.Covers.File(path, SizeKey(boxWidth, boxHeight), () => Read(path, boxWidth, boxHeight));
        private static string SizeKey(double boxWidth, double boxHeight) => "box" + Math.Ceiling(boxWidth) + "x" + Math.Ceiling(boxHeight);
        internal static bool TryGetLoaded(string path, double boxWidth, double boxHeight, out BitmapSource image) => Utils.ImageCache.Covers.TryGetFile(path, SizeKey(boxWidth, boxHeight), out image);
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
