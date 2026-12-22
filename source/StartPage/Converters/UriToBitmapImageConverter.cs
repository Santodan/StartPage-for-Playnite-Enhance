using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace LandingPage.Converters
{
    public class UriToBitmapImageConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            Uri uri = null;

            if (value is Uri imageUri)
            {
                uri = imageUri;
            }
            else if (value is string uriString 
                && uriString.StartsWith("http", StringComparison.InvariantCultureIgnoreCase)
                && Uri.TryCreate(uriString, UriKind.RelativeOrAbsolute, out var imageUri2))
            {
                uri = imageUri2;
            } else if (value is string databasePath)
            {
                if (File.Exists(databasePath))
                {
                    uri = new Uri(databasePath);
                } else
                {
                    var localPath = LandingPageExtension.Instance.PlayniteApi.Database.GetFullFilePath(databasePath);
                    if (File.Exists(localPath))
                    {
                        uri = new Uri(localPath);
                    }
                }
            }

            if (uri is Uri)
            {
                try
                {
                    BitmapImage bmp = new BitmapImage();
                    bmp.BeginInit();
                    if (parameter is bool resize && resize)
                    {
                        if (LandingPageExtension.Instance.Settings.DownScaleCovers)
                        {
                            bmp.DecodePixelWidth = (int)Math.Round(LandingPageExtension.Instance.Settings.MaxCoverWidth * 1.15);
                        }
                    }
                    bmp.CreateOptions = BitmapCreateOptions.IgnoreColorProfile | BitmapCreateOptions.DelayCreation;
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    if (parameter is string maxHeightString && int.TryParse(maxHeightString, out var maxHeight))
                    {
                        bmp.DecodePixelHeight = maxHeight;
                    }
                    bmp.UriSource = uri;
                    bmp.EndInit();
                    bmp.Freeze();
                    return bmp;
                }
                catch (Exception ex)
                {
                    LandingPageExtension.logger.Error(ex, $"Failed to load image at {uri.OriginalString}");
                }
            }
            
            return DependencyProperty.UnsetValue;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    public class UriToBitmapImageMultiConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length < 0)
            {
                return DependencyProperty.UnsetValue;
            }

            Uri uri = null;

            if (values[0] is Uri imageUri)
            {
                uri = imageUri;
            }
            else if (values[0] is string uriString
                && uriString.StartsWith("http", StringComparison.InvariantCultureIgnoreCase)
                && Uri.TryCreate(uriString, UriKind.RelativeOrAbsolute, out var imageUri2))
            {
                uri = imageUri2;
            }
            else if (values[0] is string databasePath)
            {
                if (File.Exists(databasePath))
                {
                    uri = new Uri(databasePath);
                }
                else
                {
                    var localPath = LandingPageExtension.Instance.PlayniteApi.Database.GetFullFilePath(databasePath);
                    if (File.Exists(localPath))
                    {
                        uri = new Uri(localPath);
                    }
                }
            }

            if (uri is Uri)
            {
                try
                {
                    BitmapImage bmp = new BitmapImage();
                    bmp.BeginInit();
                    if (LandingPageExtension.Instance.Settings.DownScaleCovers)
                    {
                        if (values[1] is Settings.ShelvesSettings shelveSettings)
                        {
                            bmp.DecodePixelWidth = (int)Math.Round(shelveSettings.MaxCoverWidth * 1.15);
                        }
                    }
                    bmp.CreateOptions = BitmapCreateOptions.IgnoreColorProfile | BitmapCreateOptions.DelayCreation;
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    if (parameter is string maxHeightString && int.TryParse(maxHeightString, out var maxHeight))
                    {
                        bmp.DecodePixelHeight = maxHeight;
                    }
                    bmp.UriSource = uri;
                    bmp.EndInit();
                    bmp.Freeze();
                    return bmp;
                }
                catch (Exception ex)
                {
                    LandingPageExtension.logger.Error(ex, $"Failed to load image at {uri.OriginalString}");
                }
            }

            return DependencyProperty.UnsetValue;
        }

        public object[] ConvertBack(object value, Type[] targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}

namespace LandingPage.Converters
{
    // Called by an asynchronous image binding. Keep a small, bounded set of frozen
    // local backgrounds so revisiting a page does not repeat image decoding.
    internal static class DashboardBackgroundCache
    {
        private sealed class Entry
        {
            public string Key;
            public BitmapImage Image;
            public long Bytes;
        }
        private static readonly object gate = new object();
        private static readonly LinkedList<Entry> images = new LinkedList<Entry>();
        private const long MaxBytes = 64L * 1024 * 1024;
        private static long bytes;
        private static readonly Dictionary<string, Task<object>> loading = new Dictionary<string, Task<object>>(StringComparer.OrdinalIgnoreCase);

        public static object Load(Uri uri)
        {
            if (!TryFind(uri, out var file, out var limit, out var key, out var result)) return result;
            Task<object> running;
            lock (gate) loading.TryGetValue(key, out running);
            return running != null ? running.GetAwaiter().GetResult() : Decode(uri, file, limit, key);
        }

        // The same picture without holding up the interface: it is read on a worker thread, once for everyone who asks for it.
        public static Task<object> LoadAsync(Uri uri)
        {
            if (!TryFind(uri, out var file, out var limit, out var key, out var result)) return Task.FromResult(result);
            lock (gate)
            {
                if (loading.TryGetValue(key, out var running)) return running;
                var task = Task.Run(() =>
                {
                    try { return Decode(uri, file, limit, key); }
                    finally { lock (gate) loading.Remove(key); }
                });
                return loading[key] = task;
            }
        }

        // False when there is nothing to decode: result is then the cached picture, or what the caller shows instead.
        private static bool TryFind(Uri uri, out FileInfo file, out Size limit, out string key, out object result)
        {
            file = null; key = null; limit = new Size(); result = uri;
            if (Utils.BackgroundMediaFiles.IsAnimated(uri)) { result = null; return false; }
            if (uri == null || !uri.IsAbsoluteUri || !uri.IsFile) return false;
            try
            {
                file = new FileInfo(uri.LocalPath);
                if (!file.Exists) return false;
                limit = Limit();
                key = file.FullName + "|" + file.LastWriteTimeUtc.Ticks + "|" + file.Length + "|" + limit;
                lock (gate)
                    for (var found = images.First; found != null; found = found.Next)
                        if (found.Value.Key == key)
                        {
                            images.Remove(found); images.AddFirst(found);
                            result = found.Value.Image; return false;
                        }
                return true;
            }
            catch (Exception ex)
            {
                LandingPageExtension.logger?.Debug(ex, "Unable to read a dashboard background.");
                return false;
            }
        }

        // Pictures much larger than the screens are read smaller: they take less memory and are quicker to draw and blur.
        // Zoom, motion and the original size need more pixels.
        private static Size Limit()
        {
            var look = LandingPageExtension.Instance?.SettingsViewModel?.Settings?.BackgroundAppearance;
            if (look?.Fit == Settings.BackgroundFit.OriginalSize) return new Size();
            var room = 1.25 * Math.Max(1, look?.Zoom ?? 1);
            return new Size(Math.Round(Math.Max(1280, GetSystemMetrics(78)) * room), Math.Round(Math.Max(720, GetSystemMetrics(79)) * room));
        }
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int index); // 78 and 79: the width and height of all screens together

        // The width to decode to, or 0 for the picture's own size.
        internal static int DecodeWidth(int width, int height, Size limit)
        {
            if (limit.Width <= 0 || limit.Height <= 0 || width <= 0 || height <= 0) return 0;
            var scale = Math.Max(limit.Width / width, limit.Height / height);
            return scale < .9 ? (int)Math.Ceiling(width * scale) : 0;
        }

        private static object Decode(Uri uri, FileInfo file, Size limit, string key)
        {
            try
            {
                var decodeWatch = System.Diagnostics.Stopwatch.StartNew();
                var decodeWidth = 0;
                using (var stream = file.OpenRead())
                {
                    var frame = BitmapFrame.Create(stream, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None);
                    decodeWidth = DecodeWidth(frame.PixelWidth, frame.PixelHeight, limit);
                }
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.CreateOptions = BitmapCreateOptions.IgnoreColorProfile | BitmapCreateOptions.IgnoreImageCache;
                if (decodeWidth > 0) bitmap.DecodePixelWidth = decodeWidth;
                bitmap.UriSource = uri;
                bitmap.EndInit();
                bitmap.Freeze();
                LandingPageExtension.logger?.Debug($"Dashboard background decoded: {bitmap.PixelWidth}x{bitmap.PixelHeight}, {decodeWatch.ElapsedMilliseconds} ms.");
                var size = (long)bitmap.PixelWidth * bitmap.PixelHeight * Math.Max(4, (bitmap.Format.BitsPerPixel + 7) / 8);
                lock (gate)
                {
                    var known = images.FirstOrDefault(entry => entry.Key == key);
                    if (known != null) return known.Image;
                    if (size <= MaxBytes)
                    {
                        while (images.Count > 0 && (images.Count >= 8 || bytes + size > MaxBytes))
                        { bytes -= images.Last.Value.Bytes; images.RemoveLast(); }
                        images.AddFirst(new Entry { Key = key, Image = bitmap, Bytes = size }); bytes += size;
                    }
                }
                return bitmap;
            }
            catch (Exception ex)
            {
                LandingPageExtension.logger?.Debug(ex, "Unable to cache dashboard background.");
                return uri;
            }
        }
    }
}
