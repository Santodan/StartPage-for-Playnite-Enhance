using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;
using LandingPage.Controls;
using LandingPage.Models;
using LandingPage.Settings;
using LandingPage.Utils;
using Playnite.SDK.Models;

namespace LandingPage.Views
{
    // Step 25.3: artwork types (icon, logo, trailer, slideshow), artwork effects and motion, overlay styles, transitions when the
    // game changes, rotation, artwork clicks, styled buttons, link icons and similar games.
    public partial class FeaturedGameView
    {
        internal static Func<bool> SystemAnimationsEnabled = () => SystemParameters.ClientAreaAnimation;
        private readonly Grid artworkFrame = new Grid { IsHitTestVisible = false, ClipToBounds = true };
        private readonly Grid artworkLayer = new Grid { RenderTransformOrigin = new Point(0.5,0.5) };
        private readonly Image slideImage = new Image { Opacity = 0, IsHitTestVisible = false };
        private BackgroundMediaArtwork trailer;
        private DispatcherTimer rotateTimer, slideTimer, trailerTimer;
        private List<string> slides = new List<string>();
        private int slideIndex;
        private Guid? renderedGameId;
        private int similarGeneration;
        private string artworkKey, motionKey;
        private Uri trailerUri;
        private WebsiteIconCache linkIcons;
        private CancellationTokenSource linkIconCancellation;
        private bool AnimationsAllowed => Utils.PerformancePolicy.ShortAnimationsAllowed && (Settings.PlayAnimationsAnyway || SystemAnimationsEnabled());
        private void PerformanceChanged(object sender,EventArgs args) { if (visible && !closed && game != null) UpdateMotion(); }

        private void InitializeLook()
        {
            artworkLayer.Children.Add(artwork); artworkLayer.Children.Add(slideImage);
            artworkFrame.Children.Add(artworkLayer); artworkFrame.Children.Add(shade);
            surface.Children.Add(artworkFrame);
            Controls.WidgetPalette.SetSurface(detailsViewport,TextSurface);
            artworkFrame.SizeChanged += (sender,args) => { UpdateArtworkClip(); motionKey = null; if (visible && game != null) UpdateMotion(); };
            surface.AddHandler(UIElement.MouseLeftButtonDownEvent,new MouseButtonEventHandler(SurfaceClicked),true);
            surface.Loaded += (sender,args) => { Utils.PerformancePolicy.Changed -= PerformanceChanged; Utils.PerformancePolicy.Changed += PerformanceChanged; PerformanceChanged(sender,args); };
            surface.Unloaded += (sender,args) => Utils.PerformancePolicy.Changed -= PerformanceChanged;
        }

        // ---- What the text sits on (step 25.19: dark text of a light theme was unreadable over the artwork) ----
        private ImageSource measuredArtwork;
        private Color? measuredColor;
        private Color? TextSurface(Color? under)
        {
            if (Settings == null) return under;
            var result = under;
            // Only artwork that fills the widget is known to be behind the text.
            if (artwork.Source != null && artwork.Opacity > 0 && (artwork.Stretch == Stretch.UniformToFill || artwork.Stretch == Stretch.Fill))
            {
                if (!ReferenceEquals(measuredArtwork,artwork.Source) || measuredColor == null) { measuredArtwork = artwork.Source; measuredColor = AverageColor(artwork.Source as BitmapSource); }
                if (measuredColor is Color average)
                    result = Controls.AdaptiveColors.Over(Color.FromRgb(average.R,average.G,average.B),average.A / 255.0 * artwork.Opacity,under ?? Color.FromRgb(average.R,average.G,average.B));
            }
            if (result == null || shade.Opacity <= 0) return result;
            // The fading styles cover about half of the widget.
            var overlay = Controls.AdaptiveColors.Parse(Settings.OverlayColor,Colors.Black);
            var strength = overlay.A / 255.0 * shade.Opacity * (Settings.OverlayStyle == FeaturedOverlayStyle.Solid ? 1 : .5);
            return Controls.AdaptiveColors.Over(Color.FromRgb(overlay.R,overlay.G,overlay.B),strength,result.Value);
        }
        // The average color of a picture (alpha: how much of it is opaque), or null while it is not there yet.
        internal static Color? AverageColor(BitmapSource source)
        {
            try
            {
                if (source == null || source is BitmapImage loading && loading.IsDownloading || source.PixelWidth < 1 || source.PixelHeight < 1) return null;
                var scale = Math.Min(1,32.0 / Math.Max(source.PixelWidth,source.PixelHeight));
                var small = new FormatConvertedBitmap(scale < 1 ? new TransformedBitmap(source,new ScaleTransform(Math.Max(scale,1.0 / source.PixelWidth),Math.Max(scale,1.0 / source.PixelHeight))) : source,PixelFormats.Bgra32,null,0);
                var pixels = new byte[small.PixelWidth * small.PixelHeight * 4]; small.CopyPixels(pixels,small.PixelWidth * 4,0);
                double r = 0, g = 0, b = 0, a = 0;
                for (var i = 0; i < pixels.Length; i += 4) { var weight = pixels[i + 3]; b += pixels[i] * weight; g += pixels[i + 1] * weight; r += pixels[i + 2] * weight; a += weight; }
                return a <= 0 ? Color.FromArgb(0,0,0,0) : Color.FromArgb((byte)(a / (pixels.Length / 4)),(byte)(r / a),(byte)(g / a),(byte)(b / a));
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Unable to measure the artwork color."); return Color.FromArgb(0,0,0,0); }
        }

        // ---- Artwork look ----
        private static double Position(HorizontalAlignment value) => value == HorizontalAlignment.Left ? 0 : value == HorizontalAlignment.Right ? 1 : 0.5;
        private static double Position(VerticalAlignment value) => value == VerticalAlignment.Top ? 0 : value == VerticalAlignment.Bottom ? 1 : 0.5;
        private bool artworkShown;
        private void UpdateArtworkBlur() => artworkLayer.Effect = artworkShown && Utils.PerformancePolicy.EffectsAllowed && Settings.ArtworkBlur > 0 ? new System.Windows.Media.Effects.BlurEffect { Radius = Settings.ArtworkBlur, RenderingBias = System.Windows.Media.Effects.RenderingBias.Performance } : null;
        private void ApplyArtworkLook(bool showArtwork)
        {
            foreach (var image in new[] { artwork, slideImage })
            {
                image.Stretch = Settings.ArtworkStretch;
                image.StretchDirection = Settings.ArtworkShrinkOnly ? StretchDirection.DownOnly : StretchDirection.Both;
                image.HorizontalAlignment = Settings.ArtworkHorizontalAlignment; image.VerticalAlignment = Settings.ArtworkVerticalAlignment;
            }
            artwork.Opacity = showArtwork && !(trailerShowing && !Settings.TrailerShowArtworkBehind) ? Settings.ArtworkOpacity : 0;
            slideImage.Visibility = trailerShowing && !Settings.TrailerShowArtworkBehind ? Visibility.Collapsed : Visibility.Visible;
            artworkShown = showArtwork; UpdateArtworkBlur();
            var overlayVisible = !IsStandalone || standalone.IsArtwork;
            shade.Background = OverlayBrush(); shade.Opacity = overlayVisible ? Settings.OverlayOpacity : 0;
            surface.Background = showArtwork && (Settings.ArtworkClickAction != GameClickAction.Nothing || Settings.ArtworkDoubleClickAction != GameClickAction.Nothing || (Settings.TrailerShowControls && Settings.ArtworkType == FeaturedArtworkType.Trailer)) ? Brushes.Transparent : null;
            UpdateTrailerControls();
            UpdateArtworkClip();
            if (trailer != null) trailer.Appearance = TrailerAppearance();
            motionKey = null;
        }
        private Brush OverlayBrush()
        {
            var color = (Color)ColorConverter.ConvertFromString(Settings.OverlayColor);
            var clear = Color.FromArgb(0,color.R,color.G,color.B);
            switch (Settings.OverlayStyle)
            {
                case FeaturedOverlayStyle.FadeFromBottom: return new LinearGradientBrush(clear,color,90);
                case FeaturedOverlayStyle.FadeFromTop: return new LinearGradientBrush(color,clear,90);
                case FeaturedOverlayStyle.FadeFromLeft: return new LinearGradientBrush(color,clear,0);
                case FeaturedOverlayStyle.FadeFromRight: return new LinearGradientBrush(clear,color,0);
                case FeaturedOverlayStyle.Vignette:
                    var brush = new RadialGradientBrush { RadiusX = 0.75, RadiusY = 0.75 };
                    brush.GradientStops.Add(new GradientStop(clear,0.45)); brush.GradientStops.Add(new GradientStop(color,1));
                    return brush;
                default: return new SolidColorBrush(color);
            }
        }
        private void UpdateArtworkClip()
        {
            var radius = Settings?.ArtworkCornerRadius ?? 0;
            artworkFrame.Clip = radius > 0 && artworkFrame.ActualWidth > 0
                ? new RectangleGeometry(new Rect(0,0,artworkFrame.ActualWidth,artworkFrame.ActualHeight),radius,radius) : null;
        }
        private BackgroundAppearanceSettings TrailerAppearance()
        {
            var sizing = Settings.ArtworkSizing;
            return new BackgroundAppearanceSettings {
                Fit = sizing == FeaturedArtworkSizing.Stretch ? BackgroundFit.Stretch : sizing == FeaturedArtworkSizing.OriginalSize ? BackgroundFit.OriginalSize
                    : sizing == FeaturedArtworkSizing.Fill ? BackgroundFit.Fill : BackgroundFit.Fit,
                PositionX = Position(Settings.ArtworkHorizontalAlignment), PositionY = Position(Settings.ArtworkVerticalAlignment),
                ImageOpacity = Settings.ArtworkOpacity, PlayMedia = true, LoopMedia = Settings.TrailerLoop, VideoMuted = Settings.TrailerMuted,
                VideoVolume = Settings.TrailerVolume, PauseMediaWhenInactive = true, TintEnabled = false, Fade = BackgroundFade.None, Vignette = 0
            };
        }

        // ---- Loading artwork ----
        internal static string ExtraMetadataFile(Game game, string name)
        {
            try
            {
                var path = Path.Combine(LandingPageExtension.Instance.PlayniteApi.Paths.ConfigurationPath,"ExtraMetadata","games",game.Id.ToString(),name);
                return File.Exists(path) ? path : null;
            }
            catch (Exception) { return null; }
        }
        internal static Uri TrailerFile(Game game, bool preferMicro)
        {
            var names = preferMicro ? new[] { "VideoMicrotrailer.mp4","VideoTrailer.mp4" } : new[] { "VideoTrailer.mp4","VideoMicrotrailer.mp4" };
            var path = names.Select(name => ExtraMetadataFile(game,name)).FirstOrDefault(item => item != null);
            return path == null ? null : new Uri(path);
        }
        internal static ImageSource LoadLocalImage(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit(); bitmap.UriSource = new Uri(path); bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.CreateOptions = BitmapCreateOptions.IgnoreColorProfile; bitmap.EndInit(); bitmap.Freeze();
                return bitmap;
            }
            catch (Exception ex) { LandingPageExtension.logger.Debug(ex,"Unable to load a game image."); return null; }
        }
        // Database paths, full file paths and web addresses (description images).
        private ImageSource LoadArtworkImage(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            ImageSource image = null;
            if (Uri.TryCreate(path,UriKind.Absolute,out var web) && (web.Scheme == Uri.UriSchemeHttp || web.Scheme == Uri.UriSchemeHttps))
            {
                try { var bitmap = new BitmapImage(); bitmap.BeginInit(); bitmap.UriSource = web; bitmap.CreateOptions = BitmapCreateOptions.IgnoreColorProfile; bitmap.EndInit(); image = bitmap; }
                catch (Exception ex) { LandingPageExtension.logger.Debug(ex,"Unable to load a slideshow image."); }
            }
            else
            {
                var fullPath = Path.IsPathRooted(path) ? path : Api.Database.GetFullFilePath(path);
                if (Uri.TryCreate(fullPath,UriKind.Absolute,out var uri) && Converters.DashboardBackgroundCache.Load(uri) is ImageSource cached) image = cached;
                else image = new Converters.UriToBitmapImageConverter().Convert(path,typeof(ImageSource),null,System.Globalization.CultureInfo.CurrentCulture) as ImageSource;
            }
            if (image != null && Settings.ArtworkGrayscale && image is BitmapSource source && !(source is BitmapImage pending && pending.IsDownloading))
            {
                try { var gray = new FormatConvertedBitmap(source,PixelFormats.Gray32Float,null,0); gray.Freeze(); image = gray; }
                catch (Exception ex) { LandingPageExtension.logger.Debug(ex,"Unable to convert artwork to grayscale."); }
            }
            return image;
        }
        private string StillArtworkPath()
        {
            switch (Settings.ArtworkType)
            {
                case FeaturedArtworkType.Cover: return game.CoverImage;
                case FeaturedArtworkType.Icon: return string.IsNullOrWhiteSpace(game.Icon) ? game.CoverImage : game.Icon;
                case FeaturedArtworkType.Logo: return ExtraMetadataFile(game,"Logo.png") ?? game.CoverImage;
                // Step 25.10: ImageRotater's pictures of the game, else Playnite's own.
                case FeaturedArtworkType.ImageRotaterBackground: case FeaturedArtworkType.ImageRotaterSlideshow:
                    return ExtensionData.ImageRotaterPick(game.Id,ImageRotaterKind.Backgrounds,Settings.ArtworkType == FeaturedArtworkType.ImageRotaterBackground) ?? (string.IsNullOrWhiteSpace(game.BackgroundImage) ? game.CoverImage : game.BackgroundImage);
                case FeaturedArtworkType.ImageRotaterCover: return ExtensionData.ImageRotaterPick(game.Id,ImageRotaterKind.Covers,true) ?? game.CoverImage;
                case FeaturedArtworkType.ImageRotaterLogo: return ExtensionData.ImageRotaterPick(game.Id,ImageRotaterKind.Logos,false) ?? ExtraMetadataFile(game,"Logo.png") ?? game.CoverImage;
                default: return string.IsNullOrWhiteSpace(game.BackgroundImage) ? game.CoverImage : game.BackgroundImage;
            }
        }
        private void ClearArtwork()
        {
            artwork.Source = null; slideImage.Source = null; artworkPath = null; artworkKey = null; slides.Clear(); trailerUri = null; trailerSearching = false; UpdateTrailerNotice();
            StopTrailer(); StopMotion();
        }
        private void LoadArtwork(bool showArtwork)
        {
            if (!showArtwork) { ClearArtwork(); return; }
            var type = Settings.ArtworkType;
            var key = game.Id + "|" + type + "|" + Settings.ArtworkGrayscale + "|" + Settings.SlideshowIncludeCover + "|" + Settings.PreferMicroTrailer + "|" + Settings.ShowDescriptionImages + "|" + Settings.TrailerFromSteam + "|" + Settings.TrailerDownloadFromSteam + "|" + Settings.TrailerSteamHighQuality;
            // ImageRotater pictures move on only when the game or the choice changes, not on every refresh.
            if (key == artworkKey && (type == FeaturedArtworkType.ImageRotaterBackground || type == FeaturedArtworkType.ImageRotaterCover)) return;
            var path = StillArtworkPath();
            if (key == artworkKey && path == artworkPath) return;
            artworkKey = key; artworkPath = path; slideImage.BeginAnimation(UIElement.OpacityProperty,null); slideImage.Opacity = 0; slideImage.Source = null;
            artwork.Source = LoadArtworkImage(path);
            slides.Clear(); slideIndex = 0;
            if (type == FeaturedArtworkType.Slideshow)
            {
                // Background, cover and the images in the description, each once.
                if (!string.IsNullOrWhiteSpace(game.BackgroundImage)) slides.Add(game.BackgroundImage);
                if (Settings.SlideshowIncludeCover && !string.IsNullOrWhiteSpace(game.CoverImage)) slides.Add(game.CoverImage);
                foreach (var part in FeaturedDescription.Parse(game.Description,0,true).Where(part => part.ImageUri != null))
                    slides.Add(part.ImageUri.AbsoluteUri);
                slides = slides.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                if (slides.Count > 0 && slides[0] != path) { slides.Remove(path); slides.Insert(0,path); }
            }
            else if (type == FeaturedArtworkType.ImageRotaterSlideshow)
            {
                slides = ExtensionData.ImageRotater(game.Id,ImageRotaterKind.Backgrounds);
                if (slides.Count > 0 && slides[0] != path) { slides.Remove(path); slides.Insert(0,path); }
            }
            StopTrailer();
            trailerUri = type == FeaturedArtworkType.Trailer ? TrailerFile(game,Settings.PreferMicroTrailer) : null;
            trailerSearching = false;
            if (type == FeaturedArtworkType.Trailer && trailerUri == null && Settings.TrailerFromSteam && StoreSimilarGames.StoreFor(game) == "Steam")
            { trailerSearching = true; _ = FindSteamTrailer(game,key); }
            UpdateTrailerNotice();
        }

        // ---- Trailer from Steam and the Edit Mode notice ----
        private bool trailerSearching;
        private TextBlock trailerNotice;
        private async Task FindSteamTrailer(Game target, string key)
        {
            Uri found = null;
            try { found = await SteamTrailers.GetAsync(target,new SteamTrailerOptions { AllowDownload = Settings.TrailerDownloadFromSteam, PreferMicro = Settings.PreferMicroTrailer, HighQuality = Settings.TrailerSteamHighQuality }); }
            catch (Exception ex) { LandingPageExtension.logger.Warn(ex,"Steam trailer lookup failed for " + target.Name + "."); }
            if (closed || key != artworkKey || !ReferenceEquals(target,game)) return;
            trailerSearching = false; trailerUri = found;
            StoreSimilarGames.StoreId(target,out var steamApp);
            LandingPageExtension.logger.Debug($"Steam trailer: game={target.Name}, app={steamApp}, found={found?.ToString() ?? "none"}.");
            UpdateTrailerNotice(); UpdateLookTimers();
        }
        // In Edit Mode, say why a Trailer artwork shows only the still image.
        internal void UpdateTrailerNotice()
        {
            if (Settings == null) return;
            var text = null as string;
            if (DashboardEditMode && game != null && Settings.ShowArtwork && (!IsStandalone || standalone.IsArtwork) && Settings.ArtworkType == FeaturedArtworkType.Trailer && trailerUri == null)
                text = trailerSearching ? (Settings.TrailerDownloadFromSteam ? "Getting the Steam trailer (newer trailers are downloaded once, without sound)..." : "Looking for a Steam trailer...")
                    : StoreSimilarGames.StoreFor(game) == "Steam" && Settings.TrailerFromSteam ? (Settings.TrailerDownloadFromSteam ? "No trailer found for this game (none downloaded, and Steam has none). Showing the still image."
                        : "No trailer found for this game on Steam. Showing the still image.")
                    : "No trailer for this game. Extra Metadata Loader can download trailers (its video options)" + (StoreSimilarGames.StoreFor(game) == "Steam" ? ", or turn on the Steam trailer option." : "; Steam games can also use Steam's trailer.") + " Showing the still image.";
            if (text == null) { if (trailerNotice != null) trailerNotice.Visibility = Visibility.Collapsed; return; }
            if (trailerNotice == null)
            {
                trailerNotice = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.White, FontSize = 12, Padding = new Thickness(8,4,8,4), Margin = new Thickness(8),
                    Background = new SolidColorBrush(Color.FromArgb(0xCC,0x20,0x20,0x20)), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
                    MaxWidth = 420, IsHitTestVisible = false };
                Panel.SetZIndex(trailerNotice,50); surface.Children.Add(trailerNotice);
            }
            trailerNotice.Text = text; trailerNotice.Visibility = Visibility.Visible;
        }

        // ---- Timers: rotation, slideshow, trailer delay ----
        private DispatcherTimer Timer(EventHandler tick)
        {
            var timer = new DispatcherTimer(DispatcherPriority.Background,Dispatcher); timer.Tick += tick; return timer;
        }
        private void UpdateLookTimers()
        {
            UpdateTrailerNotice();
            var active = visible && !closed;
            var rotate = active && game != null && Settings.RotateMinutes > 0 && (Settings.IsRandomSource || (Settings.IsSortedSource && Settings.CandidateCount > 1));
            if (rotate)
            {
                if (rotateTimer == null) rotateTimer = Timer((sender,args) => { if (visible && !closed && !ActionsBlocked()) { shuffle = true; dirty = true; QueueRefresh(); } });
                var interval = TimeSpan.FromMinutes(Settings.RotateMinutes);
                if (!rotateTimer.IsEnabled || rotateTimer.Interval != interval) { rotateTimer.Stop(); rotateTimer.Interval = interval; rotateTimer.Start(); }
            }
            else rotateTimer?.Stop();
            var slideshow = active && slides.Count > 1 && Settings.ShowArtwork;
            if (slideshow)
            {
                if (slideTimer == null) slideTimer = Timer((sender,args) => NextSlide());
                var interval = TimeSpan.FromSeconds(Settings.SlideshowSeconds);
                if (!slideTimer.IsEnabled || slideTimer.Interval != interval) { slideTimer.Stop(); slideTimer.Interval = interval; slideTimer.Start(); }
            }
            else slideTimer?.Stop();
            if (active && trailerUri != null && Settings.ShowArtwork)
            {
                if (trailer == null || trailer.MediaUri != trailerUri)
                {
                    if (trailerTimer == null) trailerTimer = Timer((sender,args) => { trailerTimer.Stop(); ShowTrailer(); });
                    trailerTimer.Stop();
                    if (Settings.TrailerDelaySeconds <= 0) ShowTrailer();
                    else { trailerTimer.Interval = TimeSpan.FromSeconds(Settings.TrailerDelaySeconds); trailerTimer.Start(); }
                }
                else trailer.Appearance = TrailerAppearance();
            }
            else StopTrailer();
            UpdateMotion();
        }
        private void StopLook()
        {
            rotateTimer?.Stop(); slideTimer?.Stop(); trailerTimer?.Stop(); StopTrailer(); StopMotion();
            linkIconCancellation?.Cancel(); linkIconCancellation?.Dispose(); linkIconCancellation = null; linkIcons?.Dispose(); linkIcons = null;
        }
        private void NextSlide()
        {
            if (!visible || closed || slides.Count < 2) { slideTimer?.Stop(); return; }
            slideIndex = (slideIndex + 1) % slides.Count;
            var next = LoadArtworkImage(slides[slideIndex]);
            if (next == null) return;
            slideImage.Source = next;
            var duration = AnimationsAllowed ? TimeSpan.FromMilliseconds(700) : TimeSpan.Zero;
            var fade = new DoubleAnimation(0,Settings.ArtworkOpacity,duration) { FillBehavior = FillBehavior.Stop };
            fade.Completed += (sender,args) => { artwork.Source = next; slideImage.Opacity = 0; slideImage.Source = null; };
            slideImage.BeginAnimation(UIElement.OpacityProperty,fade);
        }
        private void ShowTrailer()
        {
            if (!visible || closed || trailerUri == null) return;
            if (trailer == null)
            {
                trailer = new BackgroundMediaArtwork { IsHitTestVisible = false };
                // Hide the still artwork once the trailer draws (unless it should stay behind), and bring it back on failure.
                trailer.MediaReady += (sender,args) => { trailerShowing = true; if (!Settings.TrailerShowArtworkBehind) { artwork.Opacity = 0; slideImage.Visibility = Visibility.Collapsed; } };
                trailer.MediaFinished += (sender,args) =>
                {
                    if (trailer == null) return;
                    if (trailer.MediaError != null) { RestoreArtworkUnderTrailer(); return; }
                    // Ended without repeating: back to the artwork (it stays until the game changes) instead of the last frame.
                    if (!Settings.TrailerLoop && Settings.TrailerEndShowArtwork) EndTrailerToArtwork();
                };
                artworkLayer.Children.Add(trailer);
            }
            UpdateTrailerControls();
            trailer.Appearance = TrailerAppearance(); trailer.Visibility = Visibility.Visible; trailer.MediaUri = trailerUri;
        }
        private bool trailerShowing;
        // Step 25.6: on-screen controls for the trailer (shown on mouse movement, hidden after a few seconds).
        private VideoControls trailerControls;
        internal VideoControls TrailerControls => trailerControls;
        private void UpdateTrailerControls()
        {
            if (Settings == null) return;
            var wanted = Settings.TrailerShowControls && Settings.ArtworkType == FeaturedArtworkType.Trailer && trailer != null;
            if (!wanted) { trailerControls?.Hide(); if (trailerControls != null) trailerControls.IsActive = false; return; }
            if (trailerControls == null)
            {
                trailerControls = new VideoControls();
                Panel.SetZIndex(trailerControls,45); surface.Children.Add(trailerControls);
            }
            if (trailerControls.Target != trailer) trailerControls.Attach(surface,trailer);
            trailerControls.IsActive = !DashboardEditMode;
            trailerControls.HideSeconds = Settings.TrailerControlsHideSeconds;
            trailerControls.ShowVolume = Settings.TrailerControlsVolume;
            trailerControls.VerticalAlignment = Settings.TrailerControlsAtTop ? VerticalAlignment.Top : VerticalAlignment.Bottom;
            trailerControls.Background = Settings.TrailerControlsAtTop ? new LinearGradientBrush(Color.FromArgb(190,0,0,0),Color.FromArgb(0,0,0,0),90) : new LinearGradientBrush(Color.FromArgb(0,0,0,0),Color.FromArgb(190,0,0,0),90);
            trailerControls.Padding = Settings.TrailerControlsAtTop ? new Thickness(10,6,10,18) : new Thickness(10,18,10,6);
            trailerControls.LayoutTransform = Settings.TrailerControlsScale == 1 ? Transform.Identity : new ScaleTransform(Settings.TrailerControlsScale,Settings.TrailerControlsScale);
            if (DashboardEditMode) trailerControls.Hide();
        }
        private void EndTrailerToArtwork()
        {
            var wasShowing = trailerShowing;
            trailer.Visibility = Visibility.Collapsed;
            RestoreArtworkUnderTrailer();
            if (!wasShowing || !AnimationsAllowed || Settings.TrailerShowArtworkBehind) return;
            artwork.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,artwork.Opacity,TimeSpan.FromMilliseconds(500)) { FillBehavior = FillBehavior.Stop });
        }
        private void RestoreArtworkUnderTrailer()
        {
            if (!trailerShowing) return;
            trailerShowing = false; slideImage.Visibility = Visibility.Visible;
            if (Settings != null) artwork.Opacity = Settings.ShowArtwork && (!IsStandalone || standalone.IsArtwork) ? Settings.ArtworkOpacity : 0;
        }
        private void StopTrailer()
        {
            trailerTimer?.Stop(); RestoreArtworkUnderTrailer();
            trailerControls?.Hide();
            if (trailer == null) return;
            trailer.Visibility = Visibility.Collapsed; trailer.MediaUri = null;
        }

        // ---- Slow pan and zoom ----
        private void StopMotion()
        {
            motionKey = null;
            if (artworkLayer.RenderTransform is TransformGroup group)
                foreach (var transform in group.Children) { transform.BeginAnimation(ScaleTransform.ScaleXProperty,null); transform.BeginAnimation(ScaleTransform.ScaleYProperty,null); transform.BeginAnimation(TranslateTransform.XProperty,null); }
            ApplyStaticTransform();
        }
        private void ApplyStaticTransform()
        {
            var zoom = Settings?.ArtworkZoom ?? 1; var flip = Settings?.ArtworkFlip == true;
            var group = new TransformGroup();
            group.Children.Add(new ScaleTransform(flip ? -zoom : zoom,zoom)); group.Children.Add(new TranslateTransform());
            artworkLayer.RenderTransform = zoom == 1 && !flip ? Transform.Identity : (Transform)group;
        }
        private void UpdateMotion()
        {
            var motion = Settings.ArtworkMotion;
            var run = visible && !closed && game != null && Settings.ShowArtwork && motion != FeaturedArtworkMotion.None && AnimationsAllowed && Utils.PerformancePolicy.LoopsAllowed;
            var key = run ? motion + "|" + Settings.ArtworkMotionSeconds + "|" + Settings.ArtworkMotionAmount + "|" + Settings.ArtworkZoom + "|" + Settings.ArtworkFlip + "|" + Math.Round(artworkFrame.ActualWidth) : "off";
            if (key == motionKey) return;
            motionKey = key;
            if (!run) { ApplyStaticTransform(); motionKey = "off"; return; }
            var zoom = Settings.ArtworkZoom; var amount = Settings.ArtworkMotionAmount; var sign = Settings.ArtworkFlip ? -1 : 1;
            var half = new Duration(TimeSpan.FromSeconds(Settings.ArtworkMotionSeconds/2));
            var scale = new ScaleTransform(sign*zoom,zoom); var move = new TranslateTransform();
            var group = new TransformGroup(); group.Children.Add(scale); group.Children.Add(move);
            artworkLayer.RenderTransform = group;
            var ease = new SineEase { EasingMode = EasingMode.EaseInOut };
            if (motion == FeaturedArtworkMotion.SlowZoom || motion == FeaturedArtworkMotion.PanAndZoom)
            {
                var grow = new DoubleAnimation(zoom,zoom*(1+amount),half) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = ease };
                scale.BeginAnimation(ScaleTransform.ScaleYProperty,grow);
                scale.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(sign*zoom,sign*zoom*(1+amount),half) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = ease });
            }
            else { scale.ScaleX = sign*zoom*(1+amount); scale.ScaleY = zoom*(1+amount); }
            if (motion == FeaturedArtworkMotion.Pan || motion == FeaturedArtworkMotion.PanAndZoom)
            {
                // Stay inside the enlarged artwork so the edges never show.
                var distance = Math.Max(4,(artworkFrame.ActualWidth > 0 ? artworkFrame.ActualWidth : 400)*amount*zoom/2);
                move.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(-distance,distance,half) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = ease });
            }
        }

        // ---- Transition when the game changes ----
        private void PlayGameTransition()
        {
            var kind = Settings.GameTransition;
            if (kind == FeaturedGameTransition.None || !AnimationsAllowed || !visible) return;
            var duration = new Duration(TimeSpan.FromMilliseconds(Settings.TransitionMilliseconds));
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            surface.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(0,1,duration) { EasingFunction = ease, FillBehavior = FillBehavior.Stop });
            if (kind == FeaturedGameTransition.Fade) { surface.RenderTransform = Transform.Identity; return; }
            if (kind == FeaturedGameTransition.Zoom)
            {
                var scale = new ScaleTransform(); surface.RenderTransformOrigin = new Point(0.5,0.5); surface.RenderTransform = scale;
                var grow = new DoubleAnimation(0.94,1,duration) { EasingFunction = ease, FillBehavior = FillBehavior.Stop };
                scale.BeginAnimation(ScaleTransform.ScaleXProperty,grow); scale.BeginAnimation(ScaleTransform.ScaleYProperty,grow);
                return;
            }
            var move = new TranslateTransform(); surface.RenderTransform = move;
            move.BeginAnimation(kind == FeaturedGameTransition.SlideUp ? TranslateTransform.YProperty : TranslateTransform.XProperty,
                new DoubleAnimation(kind == FeaturedGameTransition.SlideUp ? 28 : 48,0,duration) { EasingFunction = ease, FillBehavior = FillBehavior.Stop });
        }

        // ---- Artwork clicks ----
        private static bool IsInteractive(DependencyObject source, DependencyObject stop)
        {
            for (var current = source; current != null && current != stop;
                current = current is Visual || current is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(current) : LogicalTreeHelper.GetParent(current))
                if (current is ButtonBase || current is System.Windows.Documents.Hyperlink || current is ScrollBar || current is TextBoxBase || current is Thumb) return true;
            return false;
        }
        private bool IsInside(DependencyObject source, DependencyObject container)
        {
            for (var current = source; current != null; current = current is Visual ? VisualTreeHelper.GetParent(current) : LogicalTreeHelper.GetParent(current))
                if (current == container) return true;
            return false;
        }
        private void SurfaceClicked(object sender, MouseButtonEventArgs args)
        {
            if (game == null || (IsStandalone && !standalone.IsArtwork) || !Settings.ShowArtwork) return;
            var source = args.OriginalSource as DependencyObject;
            // Only the artwork itself: never buttons, links, scroll bars or the text sections over it.
            if (IsInteractive(source,surface) || IsInside(source,details) || IsInside(source,sectionCanvas)) return;
            var action = args.ClickCount >= 2 ? Settings.ArtworkDoubleClickAction : Settings.ArtworkClickAction;
            if (action == GameClickAction.Nothing || ActionsBlocked()) return;
            RunGameAction(game,action);
        }
        private void RunGameAction(Game target, GameClickAction action)
        {
            if (target == null) return;
            if (action == GameClickAction.Play) Run(() => { if (target.IsInstalled) Utils.GameLaunchCoordinator.StartFromStartPage(target,"Featured game"); else Api.InstallGame(target.Id); },"Play");
            else if (action == GameClickAction.OpenInLibrary) Run(() => { Api.MainView.SwitchToLibraryView(); Api.MainView.SelectGame(target.Id); },"Open in library");
            else if (action == GameClickAction.ShowOnDashboard) Run(() => LandingPageExtension.Instance?.ShowGameOnDashboard(target),"Show on the dashboard");
        }

        // ---- Buttons and link icons ----
        private void StyleButton(Button button)
        {
            var pill = Settings.ButtonStyle == FeaturedButtonStyle.Pill;
            var border = new FrameworkElementFactory(typeof(Border),"Back");
            border.SetValue(Border.BackgroundProperty,pill ? Brush(Settings.ButtonColor) : Brushes.Transparent);
            border.SetValue(Border.CornerRadiusProperty,new CornerRadius(pill ? Settings.ButtonCornerRadius : 4));
            border.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Control.PaddingProperty));
            var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
            presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Center);
            presenter.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);
            border.AppendChild(presenter);
            var template = new ControlTemplate(typeof(Button)) { VisualTree = border };
            var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
            hover.Setters.Add(new Setter(UIElement.OpacityProperty,0.82));
            if (!pill) hover.Setters.Add(new Setter(Border.BackgroundProperty,new SolidColorBrush(Color.FromArgb(0x26,0x80,0x80,0x80)),"Back"));
            var pressed = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
            pressed.Setters.Add(new Setter(UIElement.OpacityProperty,0.65));
            var focus = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
            focus.Setters.Add(new Setter(Border.BorderThicknessProperty,new Thickness(1),"Back"));
            focus.Setters.Add(new Setter(Border.BorderBrushProperty,Brushes.White,"Back"));
            template.Triggers.Add(hover); template.Triggers.Add(pressed); template.Triggers.Add(focus);
            button.Template = template; button.Cursor = Cursors.Hand;
            if (pill) button.Foreground = Brush(Settings.ButtonTextColor);
            else if (MetadataBrush is Brush brush && !IsStandalone) button.Foreground = brush;
            else if (!IsStandalone || !Settings.UseCustomTextColor) button.SetResourceReference(Control.ForegroundProperty,"TextBrush");
        }
        private FrameworkElement LinkIcon(string url)
        {
            if (!Settings.ShowLinkIcons) return null;
            var size = Settings.MatchMetadataIconSize ? MetadataSize : Settings.MetadataIconSize;
            var image = new Image { Source = ShortcutIcons.Website, Width = size, Height = size, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center };
            _ = LoadLinkIcon(image,url);
            return image;
        }
        private async Task LoadLinkIcon(Image image, string url)
        {
            try
            {
                if (linkIcons == null)
                {
                    var plugin = LandingPageExtension.Instance;
                    var folder = plugin == null ? null : Path.Combine(plugin.PlayniteApi.Paths.ExtensionsDataPath,plugin.Id.ToString(),"cache","shortcut-icons");
                    linkIcons = new WebsiteIconCache(folder); linkIconCancellation = new CancellationTokenSource();
                }
                var token = linkIconCancellation.Token;
                var icon = await linkIcons.GetAsync(url,token);
                if (icon != null && !token.IsCancellationRequested && !closed) image.Source = icon;
            }
            catch (OperationCanceledException) { }
            catch (Exception error) { LandingPageExtension.logger.Debug("Link icon unavailable: "+error.GetType().Name); }
        }

        // ---- Similar games (library, store suggestions, groups) ----
        private sealed class SimilarItem { public Game Game; public StoreSuggestion Store; }
        private sealed class SimilarResult { public List<SimilarItem> Items = new List<SimilarItem>(); public string Note; }
        private readonly Dictionary<string,SimilarResult> similarResults = new Dictionary<string,SimilarResult>();
        private string SimilarKey(Game target) => string.Join("|",target.Id,Settings.SimilarCount,Settings.SimilarByGenres,Settings.SimilarByTags,Settings.SimilarByDevelopers,
            Settings.SimilarBySeries,Settings.SimilarByPublishers,Settings.SimilarByCategories,Settings.SimilarByFeatures,Settings.SimilarByPlatforms,
            Settings.SimilarInstalledOnly,Settings.IncludeHidden,Settings.SimilarRandomOrder,Settings.SimilarSource,Settings.SimilarHideOwnedStoreGames,Settings.SimilarFilter.Signature,Settings.SimilarLimitPerGroup);
        private void RenderSimilarGames()
        {
            StartSection(FeaturedGameSection.SimilarGames); AddHeading(Settings.SimilarHeading);
            var host = new StackPanel(); ContentPanel.Children.Add(host);
            var target = game; var key = SimilarKey(target);
            if (similarResults.TryGetValue(key,out var cached)) { FillSimilar(host,cached); return; }
            if (Settings.SimilarSource != SimilarGamesSource.Library && StoreSimilarGames.StoreFor(target) != null)
            { var loading = MetadataBlock("Asking " + StoreSimilarGames.StoreFor(target) + " for similar games..."); loading.Opacity = 0.7; host.Children.Add(loading); }
            _ = LoadSimilarAsync(host,target,key,similarGeneration,DashboardProfiles.Clone(Settings));
        }
        // Runs on the dispatcher; the library comparison and the store request run on workers.
        private async Task LoadSimilarAsync(Panel host, Game target, string key, int generation, FeaturedGameSettings options)
        {
            var limit = DashboardGameFilter.Limit; var ignoreGlobal = DashboardGameFilter.Ignores(this);
            var result = new SimilarResult(); var keep = true;
            try
            {
                var library = await Task.Run(() => SharedLibrary.Shown(ignoreGlobal).ToList());
                if (options.SimilarSource != SimilarGamesSource.Stores)
                    result.Items.AddRange((await Task.Run(() => SimilarGames.Find(target,library,options,options.SimilarLimitPerGroup ? 500 : limit > 0 ? limit : (int?)null))).Select(item => new SimilarItem { Game = item }));
                if (options.SimilarSource != SimilarGamesSource.Library)
                {
                    var store = StoreSimilarGames.StoreFor(target);
                    if (store == null) result.Note = "Store suggestions are available for games from Playnite's Steam and GOG libraries.";
                    else
                    {
                        try
                        {
                            var suggestions = await StoreSimilarGames.GetAsync(target);
                            var owned = await Task.Run(() => StoreSimilarGames.OwnedIndex(library));
                            var added = 0;
                            foreach (var suggestion in suggestions)
                            {
                                if (!options.SimilarLimitPerGroup && added >= (limit > 0 ? limit : options.SimilarCount)) break;
                                if (owned.TryGetValue(suggestion.Store + ":" + suggestion.Id,out var mine))
                                {
                                    // Already in the library: show it as your game (or leave it out).
                                    if (options.SimilarHideOwnedStoreGames || (!options.IncludeHidden && mine.Hidden) || (options.SimilarInstalledOnly && !mine.IsInstalled) || (!options.SimilarFilter.IsEmpty && !options.SimilarFilter.Matches(mine)) || result.Items.Any(item => item.Game?.Id == mine.Id)) continue;
                                    result.Items.Add(new SimilarItem { Game = mine });
                                }
                                else result.Items.Add(new SimilarItem { Store = suggestion });
                                added++;
                            }
                            if (suggestions.Count == 0) result.Note = store + " has no similar games for this game.";
                        }
                        catch (Exception ex)
                        {
                            keep = false; result.Note = "Could not get similar games from " + store + ". Check the internet connection.";
                            LandingPageExtension.logger.Warn(ex,"Store similar games failed for " + store + " " + target.GameId + ".");
                        }
                    }
                }
            }
            catch (Exception ex) { keep = false; LandingPageExtension.logger.Warn(ex,"Unable to find similar games."); result.Note = "Unable to find similar games."; }
            if (closed) return;
            if (keep) { if (similarResults.Count > 64) similarResults.Clear(); similarResults[key] = result; }
            if (generation == similarGeneration && ReferenceEquals(target,game)) FillSimilar(host,result);
        }
        private string SimilarGroup(SimilarItem item)
        {
            if (Settings.SimilarGroupBy == SimilarGamesGrouping.Source)
                return item.Store != null ? item.Store.Store + " store" : (item.Game.Source?.Name ?? "Playnite");
            if (Settings.SimilarGroupBy == SimilarGamesGrouping.Platform)
                return item.Store != null ? item.Store.Store + " store" : (item.Game.Platforms?.FirstOrDefault(platform => !string.IsNullOrWhiteSpace(platform?.Name))?.Name ?? "Other");
            return null;
        }
        private void FillSimilar(Panel host, SimilarResult result)
        {
            host.Children.Clear();
            if (!string.IsNullOrEmpty(result.Note)) { var note = MetadataBlock(result.Note); note.Opacity = 0.7; note.Margin = new Thickness(0,0,0,6); host.Children.Add(note); }
            if (result.Items.Count == 0) { if (string.IsNullOrEmpty(result.Note)) { var none = MetadataBlock("No similar games found."); none.Opacity = 0.7; host.Children.Add(none); } return; }
            foreach (var whole in result.Items.Take(DashboardGameFilter.CountOr(int.MaxValue)).GroupBy(SimilarGroup))
            {
                // With a per-group limit, each group shows its best matches up to the limit.
                var group = (Settings.SimilarLimitPerGroup ? whole.Take(Settings.SimilarPerGroup) : whole).ToList();
                var groupKey = whole.Key;
                if (groupKey != null)
                {
                    var header = MetadataBlock(groupKey + " (" + group.Count + (group.Count < whole.Count() ? " of " + whole.Count() : string.Empty) + ")"); header.FontWeight = FontWeights.SemiBold; header.Opacity = 0.9; header.Margin = new Thickness(0,4,0,4);
                    host.Children.Add(header);
                }
                var row = new WrapPanel { HorizontalAlignment = Settings.TextAlignment == TextAlignment.Center ? HorizontalAlignment.Center : Settings.TextAlignment == TextAlignment.Right ? HorizontalAlignment.Right : HorizontalAlignment.Left };
                foreach (var item in group) row.Children.Add(item.Store != null ? StoreCard(item.Store) : GameCard(item.Game));
                host.Children.Add(row);
            }
            // Say where store suggestions came from (Steam's is read from its web page, as Steam has no API for this).
            var stores = result.Items.Where(item => item.Store != null).Select(item => item.Store.Store).Distinct().ToList();
            if (Settings.SimilarShowSourceNote && stores.Count > 0)
            {
                var parts = stores.Select(store => store == "Steam" ? "Steam's “More like this” store page" : store == "GOG" ? "GOG's recommendations" : store);
                var source = MetadataBlock("Store suggestions from " + string.Join(" and ",parts) + ".");
                source.FontSize = Math.Max(8,MetadataSize*0.8); source.Opacity = 0.65; source.Margin = new Thickness(0,2,0,0);
                if (stores.Contains("Steam")) source.ToolTip = "Steam has no public API for similar games, so this list is read from the Steam store page and can stop working if Steam changes it.";
                host.Children.Add(source);
            }
        }
        private StackPanel Card(string name, object tooltip, Border cover, Action click)
        {
            var width = Settings.SimilarCoverWidth;
            var card = new StackPanel { Width = width, Margin = new Thickness(0,0,8,8), Cursor = Cursors.Hand, ToolTip = tooltip, Background = Brushes.Transparent };
            cover.Height = width*1.4; cover.CornerRadius = new CornerRadius(Settings.SimilarCornerRadius); cover.ClipToBounds = true;
            card.Children.Add(cover);
            if (Settings.SimilarShowNames)
            {
                var label = MetadataBlock(name); label.FontSize = Math.Max(8,MetadataSize*0.9); label.TextTrimming = TextTrimming.CharacterEllipsis;
                label.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; label.LineHeight = Math.Ceiling(label.FontSize*1.25); label.MaxHeight = label.LineHeight*2;
                label.Margin = new Thickness(0,4,0,0); label.TextAlignment = TextAlignment.Left; card.Children.Add(label);
            }
            WindowChrome.SetIsHitTestVisibleInChrome(card,true);
            card.MouseLeftButtonUp += (sender,args) => { if (ActionsBlocked()) return; args.Handled = true; click(); };
            return card;
        }
        private void Placeholder(Border cover, string name)
        {
            cover.SetResourceReference(Border.BackgroundProperty,"NormalBrush");
            var initials = MetadataBlock(name); initials.TextAlignment = TextAlignment.Center; initials.VerticalAlignment = VerticalAlignment.Center; initials.Margin = new Thickness(4);
            cover.Child = initials;
        }
        private FrameworkElement GameCard(Game item)
        {
            var cover = new Border();
            var path = string.IsNullOrWhiteSpace(item.CoverImage) ? null : Api.Database.GetFullFilePath(item.CoverImage);
            ImageSource source = null;
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
            {
                try
                {
                    var bitmap = new BitmapImage(); bitmap.BeginInit(); bitmap.UriSource = new Uri(path); bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.DecodePixelWidth = (int)Math.Ceiling(Settings.SimilarCoverWidth*1.5); bitmap.CreateOptions = BitmapCreateOptions.IgnoreColorProfile; bitmap.EndInit(); bitmap.Freeze(); source = bitmap;
                }
                catch (Exception ex) { LandingPageExtension.logger.Debug(ex,"Unable to load a similar game cover."); }
            }
            if (source != null) cover.Background = new ImageBrush(source) { Stretch = Stretch.UniformToFill };
            else Placeholder(cover,item.Name);
            var chosen = item;
            return Card(item.Name,item.Name,cover,() => ChooseSimilar(chosen));
        }
        private void SetRemoteCover(Border cover, string url, string fallback, string name)
        {
            if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url,UriKind.Absolute,out var uri)) { if (fallback != null) SetRemoteCover(cover,fallback,null,name); else Placeholder(cover,name); return; }
            try
            {
                var bitmap = new BitmapImage(); bitmap.BeginInit(); bitmap.UriSource = uri; bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.DecodePixelWidth = (int)Math.Ceiling(Settings.SimilarCoverWidth*1.5); bitmap.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                bitmap.DownloadFailed += (sender,args) => { if (fallback != null) SetRemoteCover(cover,fallback,null,name); else Placeholder(cover,name); };
                bitmap.EndInit();
                cover.Background = new ImageBrush(bitmap) { Stretch = Stretch.UniformToFill };
            }
            catch (Exception ex) { LandingPageExtension.logger.Debug(ex,"Unable to load a store cover."); Placeholder(cover,name); }
        }
        private FrameworkElement StoreCard(StoreSuggestion suggestion)
        {
            var cover = new Border();
            SetRemoteCover(cover,suggestion.ImageUrl,suggestion.FallbackImageUrl,suggestion.Name);
            // A small store label marks games that are not in the library.
            var badge = new Border { Background = new SolidColorBrush(Color.FromArgb(0xCC,0x10,0x10,0x10)), CornerRadius = new CornerRadius(3), Padding = new Thickness(4,1,4,1),
                Margin = new Thickness(4), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
                Child = new TextBlock { Text = suggestion.Store, FontSize = 10, Foreground = Brushes.White } };
            if (cover.Child == null) cover.Child = badge;
            var url = suggestion.StoreUrl;
            return Card(suggestion.Name,suggestion.Name + " - not in your library. Suggested by " + (suggestion.Store == "Steam" ? "the Steam store page (More like this)" : "GOG's recommendations") + ". Click to open it on " + suggestion.Store + ".",cover,() => Run(() => OpenUrl(url),"Open store page"));
        }
        private void ChooseSimilar(Game chosen)
        {
            switch (Settings.SimilarClickAction)
            {
                case SimilarGameClickAction.ShowInGameWidgets: LandingPageExtension.Instance?.SetFeaturedHoveredGame(chosen,this,this); break;
                case SimilarGameClickAction.OpenInLibrary: RunGameAction(chosen,GameClickAction.OpenInLibrary); break;
                case SimilarGameClickAction.Play: RunGameAction(chosen,GameClickAction.Play); break;
            }
        }
    }
}
