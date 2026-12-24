using System;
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

        public static readonly DependencyProperty RequestProperty = DependencyProperty.RegisterAttached("Request", typeof(CoverRequest), typeof(CoverLoader), new PropertyMetadata(null, RequestChanged));
        public static CoverRequest GetRequest(DependencyObject image) => (CoverRequest)image.GetValue(RequestProperty);
        public static void SetRequest(DependencyObject image, CoverRequest value) => image.SetValue(RequestProperty, value);

        private static async void RequestChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            if (!(sender is Image image)) return;
            var request = args.NewValue as CoverRequest;
            try
            {
                if (string.IsNullOrWhiteSpace(request?.File)) { Show(image, null); return; }
                var path = ShelfArtworkConverter.PathOf(request.File);
                if (path != null)
                {
                    if (ShelfArtworkConverter.TryGetLoaded(path, request.Width, request.Height, out var ready)) { image.Source = ready; return; }
                    image.Source = null;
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
