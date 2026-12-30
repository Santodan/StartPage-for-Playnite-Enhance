using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Media.Imaging;

namespace LandingPage.Utils
{
    // Step 25.18: pictures decoded no larger than needed. A picture takes width x height x 4 bytes in memory whatever its
    // file size (a 4K screenshot 33 MB), and DecodePixelWidth alone also enlarges small ones.
    public static class BoundedImage
    {
        // Throws what WPF throws for unreadable pictures. The stream can be closed afterwards.
        public static BitmapSource Decode(Stream stream, int maxWidth)
        {
            var start = stream.Position; int width;
            width = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0].PixelWidth;
            stream.Position = start;
            var image = new BitmapImage(); image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad; image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            if (maxWidth > 0 && width > maxWidth) image.DecodePixelWidth = maxWidth;
            image.StreamSource = stream; image.EndInit(); image.Freeze();
            return image;
        }

        // Null when there is no readable picture.
        public static BitmapSource LoadFile(string path, int maxWidth)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) return Decode(stream, maxWidth);
            }
            catch (Exception) { return null; }
        }
    }

    // Step 25.18: frozen pictures by key, the least recently used ones dropped first when they take more than the limit. Covers
    // were read and decoded again on the interface thread each time a shelf was filled, scrolled or shown on another page.
    public sealed class ImageCache
    {
        public static readonly ImageCache Covers = new ImageCache(128L * 1024 * 1024); // the performance preset sets the limit
        private sealed class Entry { public string Key; public BitmapSource Image; public long Bytes; }
        private readonly Dictionary<string, LinkedListNode<Entry>> entries = new Dictionary<string, LinkedListNode<Entry>>(StringComparer.OrdinalIgnoreCase);
        private readonly LinkedList<Entry> order = new LinkedList<Entry>();
        private long limit;
        // A lower limit drops the least recently used pictures at once. Pictures on screen stay, as their widgets hold them.
        public long Limit { get { lock (entries) return limit; } set { lock (entries) { limit = value; Trim(); } } }
        private void Trim() { while (Bytes > limit && order.Last != null) Drop(order.Last); }
        public long Bytes { get; private set; }
        public int Count { get { lock (entries) return entries.Count; } }

        public ImageCache(long limit) { this.limit = limit; }

        public bool TryGet(string key, out BitmapSource image)
        {
            lock (entries)
            {
                image = null;
                if (!entries.TryGetValue(key, out var node)) return false;
                order.Remove(node); order.AddFirst(node); image = node.Value.Image; return true;
            }
        }

        public void Add(string key, BitmapSource image)
        {
            if (key == null || image == null || !image.IsFrozen) return;
            var bytes = (long)image.PixelWidth * image.PixelHeight * 4;
            lock (entries)
            {
                if (entries.TryGetValue(key, out var old)) Drop(old);
                if (bytes > limit) return;
                entries[key] = order.AddFirst(new Entry { Key = key, Image = image, Bytes = bytes }); Bytes += bytes;
                Trim();
            }
        }
        private void Drop(LinkedListNode<Entry> node) { order.Remove(node); entries.Remove(node.Value.Key); Bytes -= node.Value.Bytes; }
        public void Clear() { lock (entries) { entries.Clear(); order.Clear(); Bytes = 0; } }

        private static string FileKey(string path, string size) => path + "|" + System.IO.File.GetLastWriteTimeUtc(path).Ticks + "|" + size;
        public bool TryGetFile(string path, string size, out BitmapSource image) => TryGet(FileKey(path, size), out image);

        // A picture file in one decoded size; a replaced file gives a new key.
        public BitmapSource File(string path, string size, Func<BitmapSource> load)
        {
            var key = FileKey(path, size);
            if (TryGet(key, out var image)) return image;
            image = load(); Add(key, image); return image;
        }
    }
}
