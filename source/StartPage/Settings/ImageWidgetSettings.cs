using System;
using System.Windows.Media;

namespace LandingPage.Settings
{
    public enum ImageWidgetSource { File, Folder, GameArtwork }
    // Step 25.10 (owner request: ImageRotater and screenshots in the Image widget): pictures of the followed game.
    public enum ImageGameArtwork { ImageRotaterBackgrounds, ImageRotaterCovers, ImageRotaterLogos, Screenshots, ScreenshotUtilities, SteamStoreScreenshots, Background, Cover, Logo }
    public enum ImageClickAction { OpenLink, NextImage, OpenFile, Nothing }
    public class ImageWidgetSettings : ObservableObjectExt
    {
        private string imagePath = string.Empty;
        public string ImagePath { get => imagePath; set => SetValue(ref imagePath, value ?? string.Empty); }
        private Stretch stretch = Stretch.Uniform;
        public Stretch Stretch { get => stretch; set => SetValue(ref stretch, value); }
        private double opacity = 1;
        public double Opacity { get => opacity; set => SetValue(ref opacity,
            double.IsNaN(value) || double.IsInfinity(value) ? 1 : Math.Max(0, Math.Min(1, value))); }
        // Playback for GIF and video files (still images ignore these). Widgets start muted so a dashboard
        // never starts making sound on its own; older layouts load with these defaults.
        private bool playMedia = true;
        public bool PlayMedia { get => playMedia; set => SetValue(ref playMedia, value); }
        private bool loopMedia = true;
        public bool LoopMedia { get => loopMedia; set => SetValue(ref loopMedia, value); }
        // Step 25.7: forwards, then backwards (boomerang).
        private bool boomerang;
        public bool Boomerang { get => boomerang; set => SetValue(ref boomerang, value); }
        // Step 25.7 (review: backgrounds had it): pause GIFs and videos while a game runs.
        private bool pauseDuringGames;
        public bool PauseDuringGames { get => pauseDuringGames; set => SetValue(ref pauseDuringGames, value); }
        private double playbackSpeed = 1;
        public double PlaybackSpeed { get => playbackSpeed; set => SetValue(ref playbackSpeed, double.IsNaN(value) || double.IsInfinity(value) ? 1 : Math.Max(.25, Math.Min(2, value))); }
        private bool videoMuted = true;
        public bool VideoMuted { get => videoMuted; set => SetValue(ref videoMuted, value); }
        private double videoVolume = .5;
        public double VideoVolume { get => videoVolume; set => SetValue(ref videoVolume, double.IsNaN(value) || double.IsInfinity(value) ? .5 : Math.Max(0, Math.Min(1, value))); }
        private bool pauseWhenInactive = true;
        public bool PauseWhenInactive { get => pauseWhenInactive; set => SetValue(ref pauseWhenInactive, value); }
        private int gifFrameRate = 24;
        public int GifFrameRate { get => gifFrameRate; set => SetValue(ref gifFrameRate, Math.Max(1, Math.Min(60, value))); }
        // Longest decoded GIF side in pixels (0 = original size). Lower values save memory in small panels.
        private int gifMaxDimension = 1280;
        public int GifMaxDimension { get => gifMaxDimension; set => SetValue(ref gifMaxDimension, Math.Max(0, Math.Min(3840, value))); }
        public static BackgroundFit FitFor(Stretch stretch) => stretch == Stretch.UniformToFill ? BackgroundFit.Fill
            : stretch == Stretch.Fill ? BackgroundFit.Stretch : stretch == Stretch.None ? BackgroundFit.OriginalSize : BackgroundFit.Fit;
        // Framing/playback options for the shared media player, mirroring this widget's settings.
        public void ApplyTo(BackgroundAppearanceSettings media)
        {
            media.Fit = FitFor(Stretch); media.ImageOpacity = Opacity; media.PlayMedia = PlayMedia; media.LoopMedia = LoopMedia; media.Boomerang = Boomerang; media.WhileGameRuns = PauseDuringGames ? BackgroundWhileGameRuns.Pause : BackgroundWhileGameRuns.KeepPlaying;
            media.PlaybackSpeed = PlaybackSpeed; media.VideoMuted = VideoMuted; media.VideoVolume = VideoVolume;
            media.PauseMediaWhenInactive = PauseWhenInactive; media.GifFrameRate = GifFrameRate; media.GifMaxDimension = GifMaxDimension;
        }
        // Asks the widget to play its GIF/video from the beginning (editor "Restart" button).
        public void RestartMedia() => NotifyPropertyChanged(nameof(RestartMedia), null, null);
        private string link = string.Empty;
        public string Link
        {
            get => link;
            set
            {
                var candidate = (value ?? string.Empty).Trim();
                if (candidate.Length > 0 && (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri)
                    || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)))
                    throw new ArgumentException("Enter a website address starting with https:// or http://.");
                SetValue(ref link, candidate);
            }
        }
        // Step 25.6: folder slideshow, framing, effects, caption and click action. Old layouts load as one file with the
        // earlier look (centered, square corners, no caption, the link opens on click).
        private ImageWidgetSource source;
        public ImageWidgetSource Source { get => source; set => SetValue(ref source, value); }
        // Step 25.10: Game artwork: which pictures of which game. Every picture of the game becomes a slide (the folder
        // slideshow options apply); with no picture, the game's Playnite background (or cover) when that is on.
        private ImageGameArtwork artwork = ImageGameArtwork.ImageRotaterBackgrounds;
        public ImageGameArtwork Artwork { get => artwork; set => SetValue(ref artwork, Enum.IsDefined(typeof(ImageGameArtwork), value) ? value : ImageGameArtwork.ImageRotaterBackgrounds); }
        private ExtensionGameSource gameSource = ExtensionGameSource.DashboardDefault;
        public ExtensionGameSource GameSource { get => gameSource; set => SetValue(ref gameSource, Enum.IsDefined(typeof(ExtensionGameSource), value) ? value : ExtensionGameSource.DashboardDefault); }
        private bool artworkFallback = true;
        public bool ArtworkFallback { get => artworkFallback; set => SetValue(ref artworkFallback, value); }
        private string folderPath = string.Empty;
        public string FolderPath { get => folderPath; set => SetValue(ref folderPath, (value ?? string.Empty).Trim()); }
        private bool includeSubfolders, shuffle, fadeSlides = true;
        public bool IncludeSubfolders { get => includeSubfolders; set => SetValue(ref includeSubfolders, value); }
        public bool Shuffle { get => shuffle; set => SetValue(ref shuffle, value); }
        public bool FadeSlides { get => fadeSlides; set => SetValue(ref fadeSlides, value); }
        private bool onePerLoad;
        // Folder: show one random file each time the dashboard loads instead of a slideshow.
        public bool OnePerLoad { get => onePerLoad; set => SetValue(ref onePerLoad, value); }
        private double slideSeconds = 10, fadeMs = 400, cornerRadius, blur;
        public double SlideSeconds { get => slideSeconds; set => SetValue(ref slideSeconds, Limit(value, 10, 2, 3600)); }
        public double FadeMs { get => fadeMs; set => SetValue(ref fadeMs, Limit(value, 400, 0, 3000)); }
        public double CornerRadius { get => cornerRadius; set => SetValue(ref cornerRadius, Limit(value, 0, 0, 500)); }
        public double Blur { get => blur; set => SetValue(ref blur, Limit(value, 0, 0, 50)); }
        private System.Windows.HorizontalAlignment horizontalAlignment = System.Windows.HorizontalAlignment.Center;
        public System.Windows.HorizontalAlignment HorizontalAlignment { get => horizontalAlignment; set => SetValue(ref horizontalAlignment, value); }
        private System.Windows.VerticalAlignment verticalAlignment = System.Windows.VerticalAlignment.Center;
        public System.Windows.VerticalAlignment VerticalAlignment { get => verticalAlignment; set => SetValue(ref verticalAlignment, value); }
        private bool flipHorizontal, flipVertical;
        public bool FlipHorizontal { get => flipHorizontal; set => SetValue(ref flipHorizontal, value); }
        public bool FlipVertical { get => flipVertical; set => SetValue(ref flipVertical, value); }
        private ImageClickAction clickAction;
        public ImageClickAction ClickAction { get => clickAction; set => SetValue(ref clickAction, value); }
        private bool showCaption;
        public bool ShowCaption { get => showCaption; set => SetValue(ref showCaption, value); }
        private string captionText = "{file}";
        public string CaptionText { get => captionText; set => SetValue(ref captionText, value ?? string.Empty); }
        private double captionSize = 14;
        public double CaptionSize { get => captionSize; set => SetValue(ref captionSize, Limit(value, 14, 6, 120)); }
        private System.Windows.VerticalAlignment captionPosition = System.Windows.VerticalAlignment.Bottom;
        public System.Windows.VerticalAlignment CaptionPosition { get => captionPosition; set => SetValue(ref captionPosition, value); }
        private bool captionBold, captionItalic, captionCustomColor;
        public bool CaptionBold { get => captionBold; set => SetValue(ref captionBold, value); }
        public bool CaptionItalic { get => captionItalic; set => SetValue(ref captionItalic, value); }
        public bool CaptionCustomColor { get => captionCustomColor; set => SetValue(ref captionCustomColor, value); }
        private string captionColor = "#FFFFFF", captionBackground = "#99000000";
        public string CaptionColor { get => captionColor; set { ValidateColor(value); SetValue(ref captionColor, value); } }
        public string CaptionBackground { get => captionBackground; set { ValidateColor(value); SetValue(ref captionBackground, value); } }
        // Moves a folder slideshow to its next image (editor button and click action).
        public void NextImage() => NotifyPropertyChanged(nameof(NextImage), null, null);
        private static double Limit(double value, double fallback, double min, double max) => double.IsNaN(value) || double.IsInfinity(value) ? fallback : Math.Max(min, Math.Min(max, value));
        private static void ValidateColor(string value)
        {
            try { ColorConverter.ConvertFromString(value ?? string.Empty); }
            catch (Exception) { throw new ArgumentException("Enter a valid color."); }
        }
    }
}
