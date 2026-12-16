using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;

namespace LandingPage.Utils
{
    // Step 25.10 (owner report: the Steam news element showed no images): extension elements that show HTML use Playnite's
    // HtmlRenderer (HtmlPanel). Its own image download fails here: Steam news images point to a localized address that
    // answers 404 (the working one is in data-fallback-src, which browsers switch to and HtmlRenderer does not), and its file
    // loader then fails even on a downloaded image. Its ImageLoad routed event bubbles, so StartPage handles it on the element's
    // host: the image is downloaded here (address, then data-fallback-src), cached, and handed back. Found by reflection:
    // StartPage does not reference HtmlRenderer, and nothing happens when no element uses it.
    public static class HtmlImageLoader
    {
        private static RoutedEvent imageLoadEvent; private static Type handlerType;
        private static readonly Dictionary<string,BitmapSource> cache = new Dictionary<string,BitmapSource>(StringComparer.OrdinalIgnoreCase);
        private static HttpClient client;
        // Test hook: downloads an address (null when it fails).
        public static Func<string,Task<byte[]>> Download = DownloadAsync;
        public static int Requests { get; private set; }
        public static int Loaded { get; private set; }

        // Handles the images of every HtmlRenderer panel inside `host`. Call before the element is shown.
        public static bool Attach(UIElement host)
        {
            if (host == null || !Find()) return false;
            var handler = Delegate.CreateDelegate(handlerType,typeof(HtmlImageLoader).GetMethod(nameof(OnImageLoad),BindingFlags.NonPublic | BindingFlags.Static),false);
            if (handler == null) return false;
            host.RemoveHandler(imageLoadEvent,handler); host.AddHandler(imageLoadEvent,handler,true);
            return true;
        }

        // The renderer is loaded by the extensions that use it: look for it until it is there (only when an element is built).
        private static bool Find()
        {
            if (imageLoadEvent != null) return true;
            try
            {
                var assembly = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(item => item.GetName().Name == "HtmlRenderer.WPF");
                var control = assembly?.GetType("TheArtOfDev.HtmlRenderer.WPF.HtmlControl"); if (control == null) return false;
                var routed = control.GetField("ImageLoadEvent",BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as RoutedEvent;
                if (routed?.HandlerType == null) return false;
                handlerType = routed.HandlerType; imageLoadEvent = routed;
                return true;
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"HtmlRenderer was not found."); return false; }
        }

        // Signature (object, RoutedEventArgs) binds to HtmlRenderer's RoutedEventHandler<HtmlImageLoadEventArgs> (its args derive
        // from RoutedEventArgs).
        private static void OnImageLoad(object sender,RoutedEventArgs args)
        {
            try
            {
                var data = args.GetType().GetProperty("Data")?.GetValue(args); if (data == null) return;
                var type = data.GetType();
                if ((bool)(type.GetProperty("Handled")?.GetValue(data) ?? false)) return;
                var src = type.GetProperty("Src")?.GetValue(data) as string;
                var attributes = type.GetProperty("Attributes")?.GetValue(data) as IDictionary<string,string>;
                string fallback = null; attributes?.TryGetValue("data-fallback-src",out fallback);
                if (!IsWeb(src) && !IsWeb(fallback)) return; // local files and data: addresses stay with HtmlRenderer
                type.GetProperty("Handled")?.SetValue(data,true);
                var callbackImage = type.GetMethod("Callback",new[] { typeof(object) });
                var callbackNone = type.GetMethod("Callback",Type.EmptyTypes);
                var dispatcher = (sender as DependencyObject)?.Dispatcher ?? Application.Current?.Dispatcher;
                Requests++;
                Task.Run(async () =>
                {
                    var image = await LoadAsync(src,fallback).ConfigureAwait(false);
                    dispatcher?.BeginInvoke(new Action(() =>
                    {
                        try { if (image != null) { callbackImage?.Invoke(data,new object[] { image }); Loaded++; } else callbackNone?.Invoke(data,null); }
                        catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Showing an extension image failed."); }
                    }));
                });
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Loading an extension image failed."); }
        }

        private static bool IsWeb(string address) => Uri.TryCreate(address ?? string.Empty,UriKind.Absolute,out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

        public static async Task<BitmapSource> LoadAsync(string src,string fallback)
        {
            foreach (var address in new[] { src,fallback }.Where(IsWeb).Distinct())
            {
                lock (cache) if (cache.TryGetValue(address,out var cached)) return cached;
                byte[] bytes = null;
                try { bytes = await (Download?.Invoke(address) ?? Task.FromResult<byte[]>(null)).ConfigureAwait(false); } catch (Exception) { }
                var image = Decode(bytes); if (image == null) continue;
                lock (cache) { if (cache.Count > 200) cache.Clear(); cache[address] = image; if (address != src && IsWeb(src)) cache[src] = image; }
                return image;
            }
            return null;
        }

        private static BitmapSource Decode(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) return null;
            try
            {
                var image = new BitmapImage(); image.BeginInit(); image.StreamSource = new MemoryStream(bytes); image.CacheOption = BitmapCacheOption.OnLoad;
                image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile; image.EndInit(); image.Freeze();
                return image;
            }
            catch (Exception) { return null; }
        }

        private static async Task<byte[]> DownloadAsync(string address)
        {
            if (client == null)
            {
                try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch (Exception) { }
                client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
                client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) StartPage-Enhanced/" + typeof(HtmlImageLoader).Assembly.GetName().Version.ToString(3));
            }
            using (var response = await client.GetAsync(address).ConfigureAwait(false))
                return response.IsSuccessStatusCode ? await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false) : null;
        }
    }
}
