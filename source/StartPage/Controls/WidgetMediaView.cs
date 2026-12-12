using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LandingPage.Settings;
using LandingPage.Utils;

namespace LandingPage.Controls
{
    // Step 25.6: one image, GIF or video inside a widget (the divider's ornament and background). Still images are
    // decoded once without locking the file; GIFs and videos use the shared media player, which pauses while hidden
    // and releases the file when unloaded.
    public sealed class WidgetMediaView : Grid
    {
        private readonly Image still = new Image { Stretch = Stretch.Uniform };
        private readonly BackgroundMediaArtwork animated = new BackgroundMediaArtwork { Visibility = Visibility.Collapsed };
        private readonly BackgroundAppearanceSettings media = new BackgroundAppearanceSettings();
        private string loadedPath;
        public WidgetMediaView() { IsHitTestVisible = false; ClipToBounds = true; animated.Appearance = media; Children.Add(still); Children.Add(animated); }
        public string Status { get; private set; } = string.Empty;
        // Step 25.7: boomerang and pause while a game runs (set before Show).
        public bool Boomerang { get => media.Boomerang; set => media.Boomerang = value; }
        public bool PauseDuringGames { get => media.WhileGameRuns == BackgroundWhileGameRuns.Pause; set => media.WhileGameRuns = value ? BackgroundWhileGameRuns.Pause : BackgroundWhileGameRuns.KeepPlaying; }
        public bool HasMedia => still.Source != null || animated.MediaUri != null;
        public bool IsAnimated => animated.MediaUri != null;
        public ImageSource StillSource => still.Source;

        // Shows the file (blank clears it) with the given framing and playback.
        public void Show(string path, Stretch stretch, double opacity, bool play, bool loop, double speed, bool muted, double volume)
        {
            still.Stretch = stretch; still.Opacity = opacity;
            media.Fit = ImageWidgetSettings.FitFor(stretch); media.ImageOpacity = opacity; media.PlayMedia = play; media.LoopMedia = loop;
            media.PlaybackSpeed = speed; media.VideoMuted = muted; media.VideoVolume = volume; media.PauseMediaWhenInactive = true;
            path = (path ?? string.Empty).Trim();
            if (string.Equals(path, loadedPath, StringComparison.OrdinalIgnoreCase)) return;
            loadedPath = path; still.Source = null; animated.MediaUri = null; animated.Visibility = Visibility.Collapsed; Status = string.Empty;
            if (path.Length == 0) return;
            if (!File.Exists(path)) { Status = "Media file not found."; return; }
            try
            {
                if (Uri.TryCreate(Path.GetFullPath(path), UriKind.Absolute, out var uri) && BackgroundMediaFiles.IsAnimated(uri))
                { animated.MediaUri = uri; animated.Visibility = Visibility.Visible; return; }
                still.Source = LoadStill(path);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is ArgumentException
                || ex is FileFormatException || ex is InvalidOperationException || ex is System.Runtime.InteropServices.COMException)
            { Status = "This file could not be loaded."; }
        }

        // First frame of an image or GIF, decoded and frozen (also used for repeated divider images).
        public static BitmapSource LoadStill(string path, int decodeWidth = 0)
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit(); bitmap.CacheOption = BitmapCacheOption.OnLoad; bitmap.StreamSource = stream;
                if (decodeWidth > 0) bitmap.DecodePixelWidth = decodeWidth;
                bitmap.EndInit(); bitmap.Freeze(); return bitmap;
            }
        }
    }
}
