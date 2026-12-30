using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LandingPage.Converters;

namespace LandingPage.Controls
{
    // Step 25.19 (owner report: the first change to a page with many covers was slow): reads the covers of the grid and the
    // compact list on worker threads. Reading them while the page was laid out froze Playnite until all of them were ready.
    // A cover that was read before is shown at once.
    public sealed class CoverRequest : IEquatable<CoverRequest>
    {
        public string File; public double Width, Height;
        public bool Equals(CoverRequest other) => other != null && other.File == File && other.Width == Width && other.Height == Height;
        public override bool Equals(object other) => Equals(other as CoverRequest);
        public override int GetHashCode() => (File ?? "").GetHashCode();
    }

    public static class CoverLoader
    {
        private static readonly SemaphoreSlim readers = new SemaphoreSlim(3);
        // Downloads have their own places, so a slow website does not hold up the covers on disk.
        private static readonly SemaphoreSlim downloads = new SemaphoreSlim(4);
        private const int MaxWebFiles = 2000;
        private static readonly Dictionary<string, Task<string>> webFiles = new Dictionary<string, Task<string>>(); // interface thread only

        // The downloaded file of a web address, asked for once however many cards show it. A failed download is tried again later.
        private static async Task<string> WebFile(string address)
        {
            if (!webFiles.TryGetValue(address, out var download))
            {
                if (webFiles.Count >= MaxWebFiles) webFiles.Clear();
                webFiles[address] = download = Download(address);
            }
            var file = await download;
            if (file == null && webFiles.TryGetValue(address, out var known) && known == download) webFiles.Remove(address);
            return file;
        }

        private static async Task<string> Download(string address)
        {
            await downloads.WaitAsync();
            try
            {
                return await Task.Run(() =>
                {
                    try { var file = ShelfArtworkConverter.WebDownload(address); return !string.IsNullOrEmpty(file) && File.Exists(file) ? file : null; }
                    catch (Exception ex) { LandingPageExtension.logger?.Debug(ex, "Unable to download a picture."); return null; }
                });
            }
            finally { downloads.Release(); }
        }

        public static readonly DependencyProperty RequestProperty = DependencyProperty.RegisterAttached("Request", typeof(CoverRequest), typeof(CoverLoader), new PropertyMetadata(null, RequestChanged));
        public static CoverRequest GetRequest(DependencyObject image) => (CoverRequest)image.GetValue(RequestProperty);
        public static void SetRequest(DependencyObject image, CoverRequest value) => image.SetValue(RequestProperty, value);

        private static async void RequestChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            if (!(sender is Image image)) return;
            var request = args.NewValue as CoverRequest;
            // Only another size of the same picture: the current one stays until the new one is read.
            var keep = request != null && (args.OldValue as CoverRequest)?.File == request.File;
            try
            {
                if (string.IsNullOrWhiteSpace(request?.File))
                {
                    // Back to the picture of the style when it has one.
                    image.ClearValue(Image.SourceProperty);
                    if (image.Source == null) Show(image, null);
                    return;
                }
                string path;
                if (ShelfArtworkConverter.WebDownload != null && ShelfArtworkConverter.IsWeb(request.File))
                {
                    if (webFiles.TryGetValue(request.File, out var known) && known.Status == TaskStatus.RanToCompletion && known.Result != null && File.Exists(known.Result)) path = known.Result;
                    else
                    {
                        if (known != null && known.IsCompleted) webFiles.Remove(request.File); // failed, or Playnite's cache was emptied
                        if (!keep) image.Source = null;
                        path = await WebFile(request.File);
                        if (!Equals(GetRequest(image), request)) return;
                        // Playnite's converter would try the same download again, on the interface thread.
                        if (path == null) { Show(image, null); return; }
                    }
                }
                else path = ShelfArtworkConverter.PathOf(request.File);
                if (path != null)
                {
                    if (ShelfArtworkConverter.TryGetLoaded(path, request.Width, request.Height, out var ready)) { image.Source = ready; return; }
                    if (!keep) image.Source = null;
                    ImageSource read = null;
                    await readers.WaitAsync();
                    try
                    {
                        // Scrolled past or changed while waiting: do not read it.
                        if (!Equals(GetRequest(image), request)) return;
                        read = await Task.Run(() => { try { return ShelfArtworkConverter.Load(path, request.Width, request.Height); } catch (Exception ex) when (ShelfArtworkConverter.CannotRead(ex)) { return null; } });
                    }
                    finally { readers.Release(); }
                    if (!Equals(GetRequest(image), request)) return;
                    if (read != null) { image.Source = read; return; }
                }
                Show(image, ShelfArtworkConverter.PlayniteImage(request.File));
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex, "Unable to show a cover."); }
        }

        private static void Show(Image image, ImageSource source)
        {
            if (source != null) image.Source = source; else image.SetResourceReference(Image.SourceProperty, "DefaultGameCover");
        }
    }
}
