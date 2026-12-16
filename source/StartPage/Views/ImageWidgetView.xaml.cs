using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LandingPage.Controls;
using LandingPage.Models;
using LandingPage.Settings;
using LandingPage.Utils;
using LandingPage.ViewModels.Layout;

namespace LandingPage.Views
{
    public partial class ImageWidgetView : UserControl
    {
        public static readonly DependencyProperty SettingsProperty = DependencyProperty.Register(
            nameof(Settings), typeof(ImageWidgetSettings), typeof(ImageWidgetView),
            new PropertyMetadata(null, (sender, args) => ((ImageWidgetView)sender).SettingsChanged(args.OldValue as ImageWidgetSettings)));
        public ImageWidgetSettings Settings
        {
            get => (ImageWidgetSettings)GetValue(SettingsProperty);
            set => SetValue(SettingsProperty, value);
        }
        public static readonly DependencyProperty ImageSourceProperty = DependencyProperty.Register(
            nameof(ImageSource), typeof(ImageSource), typeof(ImageWidgetView));
        public ImageSource ImageSource { get => (ImageSource)GetValue(ImageSourceProperty); private set => SetValue(ImageSourceProperty, value); }
        public static readonly DependencyProperty StatusProperty = DependencyProperty.Register(
            nameof(Status), typeof(string), typeof(ImageWidgetView), new PropertyMetadata(string.Empty));
        public string Status { get => (string)GetValue(StatusProperty); private set => SetValue(StatusProperty, value); }
        public static readonly DependencyProperty HasLinkProperty = DependencyProperty.Register(
            nameof(HasLink), typeof(bool), typeof(ImageWidgetView), new PropertyMetadata(false));
        public bool HasLink { get => (bool)GetValue(HasLinkProperty); private set => SetValue(HasLinkProperty, value); }
        public static readonly DependencyProperty IsClickableProperty = DependencyProperty.Register(
            nameof(IsClickable), typeof(bool), typeof(ImageWidgetView), new PropertyMetadata(false));
        public bool IsClickable { get => (bool)GetValue(IsClickableProperty); private set => SetValue(IsClickableProperty, value); }
        public static readonly DependencyProperty ClickTipProperty = DependencyProperty.Register(
            nameof(ClickTip), typeof(string), typeof(ImageWidgetView), new PropertyMetadata(null));
        public string ClickTip { get => (string)GetValue(ClickTipProperty); private set => SetValue(ClickTipProperty, value); }

        // Framing/playback handed to the media player for GIF and video files.
        private readonly BackgroundAppearanceSettings media = new BackgroundAppearanceSettings();
        // Step 25.6: folder slideshow.
        private readonly DispatcherTimer slideTimer = new DispatcherTimer();
        private readonly Random random = new Random();
        private List<string> slides = new List<string>();
        private int slideIndex = -1;
        public string CurrentPath { get; private set; } = string.Empty;
        public IReadOnlyList<string> Slides => slides;
        // True while a still image or an animated file is shown (the link only opens on content).
        public bool HasDisplayedMedia => ImageSource != null || WidgetMedia?.MediaUri != null;
        // Step 25.10: Game artwork follows a game like the game widgets (dashboard default by default).
        public GameFollower Follower { get; }
        // Test hook: web pictures.
        public Func<string, System.Threading.Tasks.Task<BitmapSource>> WebPictures { get; set; } = address => HtmlImageLoader.LoadAsync(address, null);
        public Func<string, string> ResolvePath { get; set; } = path => { try { return string.IsNullOrEmpty(path) ? null : path.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? path : LandingPageExtension.Instance?.PlayniteApi?.Database?.GetFullFilePath(path) ?? path; } catch (Exception) { return null; } };
        private bool quietFollow;
        private bool IsSlideshow => Settings?.Source == ImageWidgetSource.Folder || Settings?.Source == ImageWidgetSource.GameArtwork;
        public ImageWidgetView()
        {
            Settings = new ImageWidgetSettings();
            InitializeComponent();
            WidgetMedia.Appearance = media;
            SetBinding(SettingsProperty, new Binding("DataContext.GridNode.ViewProperties.ImageSettings")
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(GridNodeView), 1),
                FallbackValue = Settings, TargetNullValue = Settings
            });
            slideTimer.Tick += (s, e) => Advance(1);
            Follower = new GameFollower(this, () => Settings?.GameSource ?? ExtensionGameSource.DashboardDefault, game => { if (!quietFollow && Settings?.Source == ImageWidgetSource.GameArtwork) ReloadImage(); });
            Loaded += (sender, args) => { Subscribe(); Follower.Start(); quietFollow = true; try { Follower.Update(false); } finally { quietFollow = false; } ReloadImage(); };
            Unloaded += (sender, args) => { slideTimer.Stop(); Follower.Stop(); Unsubscribe(Settings); };
        }

        private void Subscribe()
        {
            if (Settings == null) return;
            Settings.PropertyChanged -= SettingChanged;
            Settings.PropertyChanged += SettingChanged;
        }

        private void Unsubscribe(ImageWidgetSettings settings)
        {
            if (settings != null) settings.PropertyChanged -= SettingChanged;
        }

        private void SettingsChanged(ImageWidgetSettings previous)
        {
            Unsubscribe(previous);
            if (IsLoaded) Subscribe();
            ReloadImage();
        }

        private void SettingChanged(object sender, PropertyChangedEventArgs args)
        {
            switch (args.PropertyName)
            {
                case nameof(ImageWidgetSettings.ImagePath): case nameof(ImageWidgetSettings.Source): case nameof(ImageWidgetSettings.FolderPath):
                case nameof(ImageWidgetSettings.IncludeSubfolders): case nameof(ImageWidgetSettings.Shuffle): case nameof(ImageWidgetSettings.OnePerLoad):
                case nameof(ImageWidgetSettings.Artwork): case nameof(ImageWidgetSettings.ArtworkFallback): ReloadImage(); break;
                case nameof(ImageWidgetSettings.GameSource): quietFollow = true; try { Follower.Update(false); } finally { quietFollow = false; } ReloadImage(); break;
                case nameof(ImageWidgetSettings.SlideSeconds): ScheduleSlide(); break;
                case nameof(ImageWidgetSettings.NextImage): Advance(1); break;
                case nameof(ImageWidgetSettings.RestartMedia): media.RestartMedia(); break;
                default: Settings?.ApplyTo(media); ApplyLook(); break;
            }
        }

        // Corners, flips, blur, caption and click state.
        private void ApplyLook()
        {
            var options = Settings; if (options == null || ImageFrame == null) return;
            RoundedClip.SetRadius(ImageFrame, options.CornerRadius);
            ImageFrame.RenderTransform = options.FlipHorizontal || options.FlipVertical ? new ScaleTransform(options.FlipHorizontal ? -1 : 1, options.FlipVertical ? -1 : 1) : null;
            ImageFrame.Effect = options.Blur > 0 ? new BlurEffect { Radius = options.Blur, RenderingBias = RenderingBias.Performance } : null;
            HasLink = !string.IsNullOrEmpty(options.Link);
            IsClickable = options.ClickAction == ImageClickAction.OpenLink ? HasLink : options.ClickAction == ImageClickAction.NextImage ? IsSlideshow : options.ClickAction == ImageClickAction.OpenFile;
            ClickTip = options.ClickAction == ImageClickAction.OpenLink ? options.Link : options.ClickAction == ImageClickAction.NextImage ? "Next image" : options.ClickAction == ImageClickAction.OpenFile ? "Open " + Path.GetFileName(CurrentPath) : null;
            var caption = options.ShowCaption && HasDisplayedMedia ? CaptionFor(options) : string.Empty;
            CaptionBar.Visibility = string.IsNullOrWhiteSpace(caption) ? Visibility.Collapsed : Visibility.Visible;
            CaptionBar.VerticalAlignment = options.CaptionPosition == VerticalAlignment.Top ? VerticalAlignment.Top : options.CaptionPosition == VerticalAlignment.Center ? VerticalAlignment.Center : VerticalAlignment.Bottom;
            CaptionBar.Background = new BrushConverter().ConvertFromString(options.CaptionBackground) as Brush;
            CaptionText.Text = caption; CaptionText.FontSize = options.CaptionSize; CaptionText.FontWeight = options.CaptionBold ? FontWeights.Bold : FontWeights.Normal; CaptionText.FontStyle = options.CaptionItalic ? FontStyles.Italic : FontStyles.Normal;
            if (options.CaptionCustomColor) CaptionText.Foreground = new BrushConverter().ConvertFromString(options.CaptionColor) as Brush; else CaptionText.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
        }

        private string CaptionFor(ImageWidgetSettings options)
        {
            string name = string.Empty, folder = string.Empty;
            try { name = string.IsNullOrEmpty(CurrentPath) ? string.Empty : Path.GetFileNameWithoutExtension(CurrentPath); folder = Path.GetFileName(Path.GetDirectoryName(CurrentPath ?? string.Empty) ?? string.Empty); }
            catch (ArgumentException) { }
            var text = (options.CaptionText ?? string.Empty).Replace("{game}", Follower?.Game?.Name ?? string.Empty).Replace("{file}", name).Replace("{folder}", folder)
                .Replace("{index}", (slideIndex + 1).ToString()).Replace("{count}", Math.Max(1, slides.Count).ToString());
            return TextPlaceholders.Expand(text, DateTime.Now);
        }

        private void ReloadImage()
        {
            slideTimer.Stop();
            var options = Settings;
            slides = new List<string>(); slideIndex = -1;
            if (options?.Source == ImageWidgetSource.Folder)
            {
                Status = string.Empty;
                if (string.IsNullOrWhiteSpace(options.FolderPath)) { Show(string.Empty, "Choose a folder of images, GIFs or videos in Appearance > Image settings."); return; }
                try
                {
                    var folder = Environment.ExpandEnvironmentVariables(options.FolderPath);
                    if (!Directory.Exists(folder)) { Show(string.Empty, "Folder not found."); return; }
                    slides = Directory.EnumerateFiles(folder, "*", options.IncludeSubfolders ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly)
                        .Where(BackgroundMediaFiles.IsSupportedFile).OrderBy(path => path, StringComparer.CurrentCultureIgnoreCase).Take(5000).ToList();
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is System.Security.SecurityException) { slides = new List<string>(); }
                if (slides.Count == 0) { Show(string.Empty, "This folder has no supported images, GIFs or videos."); return; }
                if (options.OnePerLoad)
                {
                    // One random file per load (a different one than last time when possible), no slideshow.
                    var pick = Utils.MediaFolder.PickRandom(Environment.ExpandEnvironmentVariables(options.FolderPath), options.IncludeSubfolders) ?? slides[0];
                    slideIndex = Math.Max(0, slides.FindIndex(path => string.Equals(path, pick, StringComparison.OrdinalIgnoreCase)));
                    Show(slides[slideIndex], null); return;
                }
                if (options.Shuffle) slides = slides.OrderBy(path => random.Next()).ToList();
                slideIndex = 0; Show(slides[0], null); ScheduleSlide(); return;
            }
            if (options?.Source == ImageWidgetSource.GameArtwork)
            {
                var game = Follower.Game;
                if (game == null) { Show(string.Empty, Follower.Effective == ExtensionGameSource.LastPlayed ? "No game has been played yet." : "Select or hover a game."); return; }
                slides = GameArtworkSlides(game, options, ResolvePath);
                if (slides.Count == 0) { Show(string.Empty, "No " + ArtworkName(options.Artwork) + " for " + game.Name + "."); return; }
                if (options.OnePerLoad) { slideIndex = random.Next(slides.Count); Show(slides[slideIndex], null); return; }
                if (options.Shuffle) slides = slides.OrderBy(path => random.Next()).ToList();
                slideIndex = 0; Show(slides[0], null); ScheduleSlide(); return;
            }
            Show(options?.ImagePath ?? string.Empty, null);
        }

        // Step 25.10: the game's pictures for the chosen artwork (files or Steam store addresses), with the Playnite
        // background (else cover) as the fallback when that is on.
        public static List<string> GameArtworkSlides(Playnite.SDK.Models.Game game, ImageWidgetSettings options, Func<string, string> resolve)
        {
            var result = new List<string>();
            if (game == null || options == null) return result;
            try
            {
                switch (options.Artwork)
                {
                    case ImageGameArtwork.ImageRotaterBackgrounds: result.AddRange(ExtensionData.ImageRotater(game.Id, ImageRotaterKind.Backgrounds)); break;
                    case ImageGameArtwork.ImageRotaterCovers: result.AddRange(ExtensionData.ImageRotater(game.Id, ImageRotaterKind.Covers)); break;
                    case ImageGameArtwork.ImageRotaterLogos: result.AddRange(ExtensionData.ImageRotater(game.Id, ImageRotaterKind.Logos)); break;
                    case ImageGameArtwork.ScreenshotUtilities: result.AddRange(ExtensionData.ScreenshotUtilities(game.Id).Select(item => item.Full)); break;
                    case ImageGameArtwork.SteamStoreScreenshots: result.AddRange(ExtensionData.SteamStore(game).Select(item => item.Full)); break;
                    case ImageGameArtwork.Screenshots:
                        var own = ExtensionData.ScreenshotUtilities(game.Id);
                        result.AddRange((own.Count > 0 ? own : ExtensionData.SteamStore(game)).Select(item => item.Full)); break;
                    case ImageGameArtwork.Background: result.Add(resolve?.Invoke(game.BackgroundImage)); break;
                    case ImageGameArtwork.Cover: result.Add(resolve?.Invoke(game.CoverImage)); break;
                    case ImageGameArtwork.Logo: result.Add(ExtensionData.Logo(game.Id)); break;
                }
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex, "Reading game artwork for the Image widget failed."); }
            result = result.Where(path => !string.IsNullOrWhiteSpace(path)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (result.Count == 0 && options.ArtworkFallback && options.Artwork != ImageGameArtwork.Background)
            {
                var fallback = resolve?.Invoke(game.BackgroundImage) ?? resolve?.Invoke(game.CoverImage);
                if (!string.IsNullOrWhiteSpace(fallback)) result.Add(fallback);
            }
            return result;
        }

        private static string ArtworkName(ImageGameArtwork artwork)
        {
            switch (artwork)
            {
                case ImageGameArtwork.ImageRotaterBackgrounds: return "ImageRotater backgrounds";
                case ImageGameArtwork.ImageRotaterCovers: return "ImageRotater covers";
                case ImageGameArtwork.ImageRotaterLogos: return "ImageRotater logos";
                case ImageGameArtwork.ScreenshotUtilities: return "Screenshot Utilities screenshots";
                case ImageGameArtwork.SteamStoreScreenshots: return "Steam store screenshots";
                case ImageGameArtwork.Screenshots: return "screenshots";
                case ImageGameArtwork.Background: return "background";
                case ImageGameArtwork.Cover: return "cover";
                default: return "logo";
            }
        }

        private void ScheduleSlide()
        {
            slideTimer.Stop();
            if (!IsSlideshow || Settings.OnePerLoad || slides.Count < 2 || !IsLoaded) return;
            slideTimer.Interval = TimeSpan.FromSeconds(Settings.SlideSeconds); slideTimer.Start();
        }

        // Moves the slideshow by one image (with a fade when on).
        internal void Advance(int step)
        {
            if (!IsSlideshow || slides.Count == 0) return;
            slideIndex = ((slideIndex + step) % slides.Count + slides.Count) % slides.Count;
            var next = slides[slideIndex];
            var fade = Settings.FadeSlides && Settings.FadeMs > 0 && IsLoaded && SystemParameters.ClientAreaAnimation;
            if (!fade) { Show(next, null); ScheduleSlide(); return; }
            var half = TimeSpan.FromMilliseconds(Settings.FadeMs / 2);
            var fadeOut = new DoubleAnimation(0, half);
            fadeOut.Completed += (s, e) => { Show(next, null); ImageFrame.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, half)); };
            ImageFrame.BeginAnimation(OpacityProperty, fadeOut);
            ScheduleSlide();
        }

        private void Show(string path, string emptyStatus)
        {
            ImageSource = null; CurrentPath = path ?? string.Empty;
            if (WidgetMedia != null) { WidgetMedia.MediaUri = null; WidgetMedia.Visibility = Visibility.Collapsed; }
            Status = emptyStatus ?? "Choose a local image, GIF or video in Appearance > Image settings.";
            try
            {
                if (string.IsNullOrWhiteSpace(path)) return;
                // Step 25.10: Steam store screenshots are web addresses: downloaded through StartPage's HTTP client and cached
                // (WPF's own download of web pictures failed inside Playnite for Steam news pictures).
                if (Uri.TryCreate(path, UriKind.Absolute, out var web) && (web.Scheme == Uri.UriSchemeHttp || web.Scheme == Uri.UriSchemeHttps))
                {
                    Status = string.Empty;
                    var wanted = path;
                    WebPictures(path).ContinueWith(task => Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (!string.Equals(CurrentPath, wanted, StringComparison.Ordinal)) return;
                        var picture = task.Status == System.Threading.Tasks.TaskStatus.RanToCompletion ? task.Result : null;
                        if (picture != null) ImageSource = picture; else Status = "This picture could not be downloaded.";
                        ApplyLook();
                    })));
                    return;
                }
                if (!File.Exists(path)) { Status = "Image file not found."; return; }
                // GIFs and videos play through the shared media player (same engine as animated backgrounds).
                if (Uri.TryCreate(Path.GetFullPath(path), UriKind.Absolute, out var mediaUri) && BackgroundMediaFiles.IsAnimated(mediaUri) && WidgetMedia != null)
                {
                    Settings.ApplyTo(media);
                    WidgetMedia.MediaUri = mediaUri; WidgetMedia.Visibility = Visibility.Visible;
                    Status = string.Empty;
                    return;
                }
                // Decode fully before closing the stream, so the widget does not lock the image file.
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.StreamSource = stream;
                    bitmap.EndInit();
                    bitmap.Freeze();
                    ImageSource = bitmap;
                }
                Status = string.Empty;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException
                || ex is ArgumentException || ex is System.IO.FileFormatException || ex is InvalidOperationException
                || ex is System.Runtime.InteropServices.COMException || ex is System.Security.SecurityException)
            {
                Status = "This image could not be loaded. Choose a supported image file.";
            }
            finally { ApplyLook(); }
        }

        private void OpenLink_Click(object sender, RoutedEventArgs e)
        {
            DependencyObject parent = this;
            while (parent != null && !(parent is GridNodeView)) parent = VisualTreeHelper.GetParent(parent);
            if ((parent as FrameworkElement)?.DataContext is GridNodeViewModel model && model.EditModeEnabled) return;
            var options = Settings; if (options == null || !HasDisplayedMedia) return;
            if (options.ClickAction == ImageClickAction.NextImage) { Advance(1); e.Handled = true; return; }
            if (options.ClickAction == ImageClickAction.Nothing) return;
            string target = null;
            if (options.ClickAction == ImageClickAction.OpenFile) target = CurrentPath;
            else if (Uri.TryCreate(options.Link, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)) target = uri.AbsoluteUri;
            if (string.IsNullOrEmpty(target)) return;
            try { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }); }
            catch (Exception ex)
            {
                LandingPageExtension.logger.Error(ex, "Unable to open image widget link.");
                LandingPageExtension.Instance.PlayniteApi.Dialogs.ShowErrorMessage("Unable to open this link.", "Image widget");
            }
            e.Handled = true;
        }
    }
}
