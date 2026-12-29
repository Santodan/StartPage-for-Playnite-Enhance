using LandingPage.Controls;
using LandingPage.Models;
using LandingPage.Settings;
using Playnite.SDK.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace LandingPage.Views
{
    /// <summary>
    /// The game details popup of a shelves widget. Step 25.12: everything follows <see cref="ShelfPopupSettings"/>
    /// (the hovered shelf's own settings or the widget's): parts and their order, size and placement, delays and
    /// animation, what is behind the details (trailer, image, Glass or a color) and the text. StartPage plays the
    /// trailer itself (Extra Metadata Loader's files), only once the pointer rests on a game.
    /// </summary>
    public partial class GameDetailsPopup : Popup
    {
        private static readonly ShelfPopupSettings Defaults = new ShelfPopupSettings();

        public static readonly DependencyProperty SettingsProperty = DependencyProperty.Register(nameof(Settings), typeof(ShelfPopupSettings), typeof(GameDetailsPopup),
            new PropertyMetadata(null, (s, e) => ((GameDetailsPopup)s).SettingsChanged((ShelfPopupSettings)e.OldValue)));
        public ShelfPopupSettings Settings { get => (ShelfPopupSettings)GetValue(SettingsProperty); set => SetValue(SettingsProperty, value); }
        public static readonly DependencyProperty ShelfProperty = DependencyProperty.Register(nameof(Shelf), typeof(ShelveProperties), typeof(GameDetailsPopup), new PropertyMetadata(null));
        public ShelveProperties Shelf { get => (ShelveProperties)GetValue(ShelfProperty); set => SetValue(ShelfProperty, value); }
        public ShelfPopupSettings Effective => Settings ?? Defaults;
        // Step 25.12: the pointer moved onto the popup (to scroll it) or left it; the shelves keep it open meanwhile.
        public event EventHandler PointerEntered, PointerLeft;

        // True when the trailer is what shows behind the details (tests; the player is still only created once a game has one).
        public bool ShowTrailer => Effective.Media == ShelfPopupMedia.Trailer;

        // Test hooks and counters (performance checks).
        public static Func<Game, bool, Uri> TrailerSource = (game, micro) => game == null ? null : FeaturedGameView.TrailerFile(game, micro);
        public int TrailerSwitches { get; private set; }
        public int ContentBuilds { get; private set; }
        public double LastBuildMs { get; private set; }
        public Uri TrailerUri => trailer?.MediaUri;
        internal BackgroundMediaArtwork Trailer => trailer;
        public FrameworkElement Details => DetailsHost.Content as FrameworkElement;

        private BackgroundMediaArtwork trailer;
        private DispatcherTimer trailerTimer;
        private ShelfPopupSettings observed;

        public GameDetailsPopup()
        {
            InitializeComponent();
            Root.MouseEnter += (sender, args) => PointerEntered?.Invoke(this, EventArgs.Empty);
            Root.MouseLeave += (sender, args) => PointerLeft?.Invoke(this, EventArgs.Empty);
            DataContextChanged += (s, e) => GameChanged();
            Surface.SizeChanged += (s, e) => { UpdateClip(); if (Effective.HeightMode == ShelfPopupHeight.FitContent) UpdatePlacement(); };
        }

        private GameModel Model => DataContext as GameModel;
        private Game Game => Model?.Game;

        private void SettingsChanged(ShelfPopupSettings old)
        {
            if (IsOpen) { Observe(true); Refresh(); }
        }

        private void Observe(bool on)
        {
            if (observed != null) observed.PropertyChanged -= SettingChanged;
            observed = on ? Settings : null;
            if (observed != null) observed.PropertyChanged += SettingChanged;
        }

        private void SettingChanged(object sender, PropertyChangedEventArgs e)
        {
            if (!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(new Action(() => SettingChanged(sender, e))); return; }
            if (IsOpen) Refresh();
        }

        // Builds the look and details before the popup window shows, so it never flashes the previous game.
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            if (e.Property == IsOpenProperty && e.NewValue is bool open && open)
            {
                try { Observe(true); Refresh(); }
                catch (Exception ex) { LandingPageExtension.logger?.Error(ex, "Unable to prepare the game details popup."); }
            }
            if (e.Property == IsOpenProperty && e.NewValue is bool shut && !shut) StopTrailer();
            base.OnPropertyChanged(e);
            // The popup moves with the hovered game while it stays open (WPF only places it again when an offset changes).
            if (e.Property == PlacementTargetProperty && IsOpen)
            {
                UpdatePlacement();
                var offset = HorizontalOffset;
                HorizontalOffset = offset + 0.01; HorizontalOffset = offset;
                Dispatcher.BeginInvoke(new Action(UpdateGlass), DispatcherPriority.Loaded);
            }
        }

        private void GameChanged()
        {
            if (!IsOpen) return;
            try
            {
                BuildDetails(fade: true); ApplyImage();
                ScheduleTrailer();
            }
            catch (Exception ex) { LandingPageExtension.logger?.Error(ex, "Unable to show a game in the details popup."); }
        }

        /// <summary>Applies every setting and the current game (tests call it directly).</summary>
        public void Refresh()
        {
            ApplyLook(); BuildDetails(fade: false); ApplyImage(); UpdatePlacement();
            // A setting or the popup opening starts the trailer again (its source or options may have changed).
            StopTrailer(); if (IsOpen) ScheduleTrailer();
        }

        // ---- Look: size, corners, border, shadow, fill, animation ----
        // Room around the visible popup for its shadow and glow (the popup window cannot draw outside itself).
        private double ShadowMargin => Math.Max(Effective.Shadow ? Effective.ShadowSize + Effective.ShadowDepth : 0, Effective.Glow ? Effective.GlowSize : 0);

        // Step 25.12: the fill and border built like a widget panel's (solid or gradient fill, gradient border with opacity).
        private static Models.Layout.PanelAppearance PanelLook(ShelfPopupSettings s, bool border) => new Models.Layout.PanelAppearance
        {
            Background = s.BackgroundColor, BackgroundOpacity = s.BackgroundOpacity, BackgroundFill = s.FillStyle, BackgroundColor2 = s.BackgroundColor2,
            GradientEndOpacity = s.GradientEndOpacity, GradientAngle = border ? s.BorderAngle : s.GradientAngle,
            BorderColor = s.BorderColor, BorderColor2 = s.BorderColor2, BorderGradient = s.BorderGradient, BorderOpacity = s.BorderOpacity
        };
        public static Brush FillBrush(ShelfPopupSettings s) { var brush = PanelAppearanceFrame.CreateBackground(PanelLook(s, false)); brush.Freeze(); return brush; }
        public static Brush BorderBrushFor(ShelfPopupSettings s) { var brush = PanelAppearanceFrame.CreateBorderBrush(PanelLook(s, true)); brush.Freeze(); return brush; }

        private void ApplyLook()
        {
            var s = Effective; var margin = ShadowMargin;
            var animationsAllowed = Utils.PerformancePolicy.ShortAnimationsAllowed && (!s.FollowWindowsAnimations || SystemParameters.ClientAreaAnimation);
            PopupAnimation = !animationsAllowed ? PopupAnimation.None : s.Animation == ShelfPopupAnimation.Slide ? PopupAnimation.Slide
                : s.Animation == ShelfPopupAnimation.Scroll ? PopupAnimation.Scroll : s.Animation == ShelfPopupAnimation.None ? PopupAnimation.None : PopupAnimation.Fade;
            Width = s.Width + 2 * margin;
            Surface.Margin = new Thickness(margin); ShadowPlate.Margin = Surface.Margin; GlowPlate.Margin = Surface.Margin; Outline.Margin = Surface.Margin;
            var radius = new CornerRadius(s.CornerRadius);
            ShadowPlate.CornerRadius = radius; GlowPlate.CornerRadius = radius; Outline.CornerRadius = radius;
            Outline.BorderThickness = new Thickness(s.BorderWidth);
            Outline.BorderBrush = s.BorderWidth > 0 ? BorderBrushFor(s) : null;
            ShadowPlate.Visibility = s.Shadow ? Visibility.Visible : Visibility.Collapsed;
            ShadowPlate.Effect = s.Shadow ? new DropShadowEffect { BlurRadius = s.ShadowSize, ShadowDepth = s.ShadowDepth, Direction = s.ShadowDirection, Opacity = s.ShadowOpacity, Color = Brush(s.ShadowColor, 1).Color, RenderingBias = RenderingBias.Performance } : null;
            GlowPlate.Visibility = s.Glow ? Visibility.Visible : Visibility.Collapsed;
            GlowPlate.Effect = s.Glow ? new DropShadowEffect { BlurRadius = s.GlowSize, ShadowDepth = 0, Opacity = s.GlowOpacity, Color = Brush(s.GlowColor, 1).Color, RenderingBias = RenderingBias.Performance } : null;
            // Fill: the theme's dark fill and item background (as before) or the chosen color; Glass paints the blurred
            // dashboard under it; Color shows the fill only.
            if (s.ThemeBackground) { BaseFill.Background = Brush("#303030", 1); ThemeFill.Visibility = Visibility.Visible; }
            else { BaseFill.Background = FillBrush(s); ThemeFill.Visibility = Visibility.Collapsed; }
            var glass = s.Media == ShelfPopupMedia.Glass;
            // Step 25.12 (owner report: Glass unreadable): a lighter blur under a stronger tint (Glass tint), the fill color or the theme's dark fill.
            if (glass) { BaseFill.Background = Brush(s.ThemeBackground ? "#202020" : s.BackgroundColor, s.GlassTint); ThemeFill.Visibility = Visibility.Collapsed; }
            // The shadow and glow plates sit under the surface with the same fill (an opaque plate would show through a see-through fill).
            ShadowPlate.Background = GlowPlate.Background = BaseFill.Background ?? Brush("#303030", 1);
            GlassFill.Visibility = glass ? Visibility.Visible : Visibility.Collapsed;
            if (glass) StartGlass(); else StopGlass();
            var showImage = s.Media == ShelfPopupMedia.Trailer || s.Media == ShelfPopupMedia.BackgroundImage;
            ArtImage.Visibility = showImage ? Visibility.Visible : Visibility.Collapsed;
            ArtImage.Opacity = s.ImageOpacity;
            ArtImage.OpacityMask = s.ImageFade ? (Brush)new LinearGradientBrush(Colors.Transparent, Colors.Black, new Point(1, 0), new Point(0, 1)) : null;
            VideoHost.Visibility = s.Media == ShelfPopupMedia.Trailer ? Visibility.Visible : Visibility.Collapsed;
            // Overlay over the image / trailer / Glass, behind the text: the whole popup here, or a card around the details.
            OverlayFill.Visibility = s.Overlay && s.OverlayArea == ShelfPopupOverlayArea.Whole ? Visibility.Visible : Visibility.Collapsed;
            OverlayFill.Background = OverlayFill.Visibility == Visibility.Visible ? OverlayBrush(s) : null;
            Root.Effect = null;
            // Scrollable content: the pointer can move onto the popup (it stays open while the pointer is over it).
            Root.IsHitTestVisible = s.Overflow == ShelfPopupOverflow.Scroll;
            UpdateClip();
        }

        /// <summary>Step 25.12: the overlay color at its opacity, evenly or fading in from a clear edge (like the shelf's info background).</summary>
        public static Brush OverlayBrush(ShelfPopupSettings s)
        {
            var solid = Brush(s.OverlayColor, s.OverlayOpacity);
            if (s.OverlayFade == ShelfPopupFadeEdge.None) return solid;
            var color = solid.Color; color.A = (byte)Math.Round(color.A * s.OverlayOpacity);
            var clear = color; clear.A = 0;
            Point start, end;
            switch (s.OverlayFade)
            {
                case ShelfPopupFadeEdge.Bottom: start = new Point(0, 1); end = new Point(0, 0); break;
                case ShelfPopupFadeEdge.Left: start = new Point(0, 0); end = new Point(1, 0); break;
                case ShelfPopupFadeEdge.Right: start = new Point(1, 0); end = new Point(0, 0); break;
                default: start = new Point(0, 0); end = new Point(0, 1); break;
            }
            var gradient = new LinearGradientBrush { StartPoint = start, EndPoint = end };
            gradient.GradientStops.Add(new GradientStop(clear, 0));
            gradient.GradientStops.Add(new GradientStop(color, s.OverlayFadeLength));
            gradient.GradientStops.Add(new GradientStop(color, 1));
            gradient.Freeze();
            return gradient;
        }

        internal static SolidColorBrush Brush(string color, double opacity)
        {
            Color value;
            try { value = (Color)ColorConverter.ConvertFromString(color ?? "#303030"); } catch (Exception) { value = Color.FromRgb(0x30, 0x30, 0x30); }
            var brush = new SolidColorBrush(value) { Opacity = Math.Max(0, Math.Min(1, opacity)) };
            brush.Freeze();
            return brush;
        }

        private void UpdateClip()
        {
            var r = Effective.CornerRadius;
            Surface.Clip = Surface.ActualWidth > 0 && Surface.ActualHeight > 0
                ? new RectangleGeometry(new Rect(0, 0, Surface.ActualWidth, Surface.ActualHeight), r, r) : null;
        }

        // ---- Size and placement ----
        /// <summary>Height of the visible popup (without the shadow margin) for a game cover of this height.</summary>
        public static double PopupHeight(ShelfPopupSettings s, double coverHeight, double contentHeight)
        {
            switch (s.HeightMode)
            {
                case ShelfPopupHeight.Fixed: return s.Height;
                case ShelfPopupHeight.FitContent: return Math.Max(60, Math.Min(s.Height, contentHeight));
                default: return Math.Max(204.75, coverHeight * 1.05);
            }
        }

        private void UpdatePlacement()
        {
            var s = Effective; var margin = ShadowMargin;
            var target = PlacementTarget as FrameworkElement;
            double w = target?.ActualWidth ?? 0, h = target?.ActualHeight ?? 0;
            double contentHeight = 0;
            if (s.HeightMode == ShelfPopupHeight.FitContent && DetailsHost.Content is FrameworkElement details)
            {
                details.Measure(new Size(s.Width, double.PositiveInfinity));
                contentHeight = details.DesiredSize.Height;
            }
            var popupHeight = PopupHeight(s, h, contentHeight);
            Height = popupHeight + 2 * margin;
            if (target == null) return;
            var outerWidth = s.Width + 2 * margin;
            switch (s.Placement)
            {
                case ShelfPopupPlacement.Above:
                case ShelfPopupPlacement.Below:
                {
                    Placement = s.Placement == ShelfPopupPlacement.Above ? PlacementMode.Top : PlacementMode.Bottom;
                    var space = Math.Max(0, 1.05 * h + 2 * s.Gap - 2 * margin);
                    PlacementRectangle = new Rect((w - outerWidth) / 2, (h - space) / 2, outerWidth, space);
                    break;
                }
                default:
                {
                    // Beside the game: past the grown (hovered) cover, centered on it, as before.
                    Placement = s.Placement == ShelfPopupPlacement.Left ? PlacementMode.Left : PlacementMode.Right;
                    var space = Math.Max(0, 1.05 * w + 1.5 * 7 + 2 * s.Gap - 2 * margin);
                    PlacementRectangle = new Rect((w - space) / 2, (h - popupHeight) / 2 - margin, space, popupHeight + 2 * margin);
                    break;
                }
            }
        }

        // ---- Image behind the details ----
        private void ApplyImage()
        {
            var s = Effective;
            if (s.Media != ShelfPopupMedia.Trailer && s.Media != ShelfPopupMedia.BackgroundImage) { ArtImage.Source = null; return; }
            var game = Game; string path = null;
            if (game != null)
            {
                var file = s.Image == ShelfPopupImage.Cover ? game.CoverImage : game.BackgroundImage;
                try { path = string.IsNullOrWhiteSpace(file) ? null : LandingPageExtension.Instance?.PlayniteApi?.Database?.GetFullFilePath(file); } catch (Exception) { path = null; }
            }
            var decodeWidth = (int)Math.Ceiling(s.Width * DpiScale());
            ArtImage.Source = PopupImages.Load(path, decodeWidth, 0) ?? (game == null ? null : TryFindResource("DefaultGameCover") as ImageSource);
        }

        private double DpiScale()
        {
            try { return VisualTreeHelper.GetDpi(PlacementTarget ?? (Visual)Root).DpiScaleX; } catch (Exception) { return 1; }
        }

        // ---- Trailer ----
        // Step 25.12 (owner report: no trailer played): the game's trailer file (Extra Metadata Loader), else its Steam trailer,
        // streamed (or downloaded once, as an option), as the Featured game widget does.
        public static Func<Game, ShelfPopupSettings, System.Threading.Tasks.Task<Uri>> SteamTrailerSource = (game, s) =>
            game == null ? System.Threading.Tasks.Task.FromResult<Uri>(null)
            : SteamTrailers.GetAsync(game, new SteamTrailerOptions { AllowDownload = s.TrailerDownloadFromSteam, PreferMicro = s.PreferMicroTrailer, HighQuality = s.TrailerSteamHighQuality });
        private Game trailerGame;

        private void ScheduleTrailer()
        {
            var s = Effective; var game = Game;
            if (s.Media != ShelfPopupMedia.Trailer || game == null) { StopTrailer(); return; }
            if (trailer != null && ReferenceEquals(trailerGame, game) && trailer.MediaUri != null) { trailer.Appearance = TrailerAppearance(s); return; }
            if (trailerTimer == null)
            {
                trailerTimer = new DispatcherTimer();
                trailerTimer.Tick += (sender, args) => { trailerTimer.Stop(); _ = StartTrailerAsync(); };
            }
            // Sweeping along a shelf loads no video: the trailer follows the game only once the pointer rests on it.
            StopTrailer();
            if (s.TrailerDelayMs <= 0) _ = StartTrailerAsync();
            else { trailerTimer.Interval = TimeSpan.FromMilliseconds(s.TrailerDelayMs); trailerTimer.Start(); }
        }

        private async System.Threading.Tasks.Task StartTrailerAsync()
        {
            try
            {
                if (!IsOpen) return;
                var s = Effective; var game = Game;
                if (s.Media != ShelfPopupMedia.Trailer || game == null) { StopTrailer(); return; }
                var uri = TrailerSource(game, s.PreferMicroTrailer);
                if (uri == null && s.TrailerFromSteam)
                {
                    uri = await SteamTrailerSource(game, s);
                    LandingPageExtension.logger?.Debug($"Shelf popup trailer: game={game.Name}, steam={uri?.ToString() ?? "none"}.");
                }
                // The pointer may have moved on, or the popup closed, while Steam answered.
                if (!IsOpen || !ReferenceEquals(Game, game) || Effective.Media != ShelfPopupMedia.Trailer) return;
                if (uri == null) { StopTrailer(); return; }
                if (trailer == null)
                {
                    trailer = new BackgroundMediaArtwork { IsHitTestVisible = false };
                    VideoHost.Children.Add(trailer);
                }
                trailer.Appearance = TrailerAppearance(Effective);
                trailer.Visibility = Visibility.Visible;
                trailerGame = game;
                if (trailer.MediaUri != uri) { trailer.MediaUri = uri; ++TrailerSwitches; }
            }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Unable to start the popup trailer."); }
        }

        internal static BackgroundAppearanceSettings TrailerAppearance(ShelfPopupSettings s) => new BackgroundAppearanceSettings
        {
            Fit = BackgroundFit.Fill, ImageOpacity = s.TrailerOpacity, PlayMedia = true, LoopMedia = s.LoopTrailer,
            // The step 25.7 popup played at volume squared (a gentler slider); kept so the same setting sounds the same.
            VideoMuted = s.Volume <= 0, VideoVolume = Math.Pow(s.Volume, 2), PauseMediaWhenInactive = false,
            TintEnabled = false, Fade = BackgroundFade.None, Vignette = 0
        };

        private void StopTrailer()
        {
            trailerTimer?.Stop(); trailerGame = null;
            if (trailer != null) { trailer.MediaUri = null; trailer.Visibility = Visibility.Collapsed; }
        }

        // ---- Glass: the dashboard background behind the popup, blurred (StartPage's frosted panels' snapshots) ----
        private GlassFrost.Source glassSource;

        private void StartGlass()
        {
            var source = GlassFrost.SourceFor(GlassFrost.FindBackground(PlacementTarget as FrameworkElement));
            if (!ReferenceEquals(source, glassSource))
            {
                StopGlass();
                glassSource = source;
                if (glassSource != null) { glassSource.AddClient(); glassSource.Updated += GlassUpdated; }
            }
            Dispatcher.BeginInvoke(new Action(UpdateGlass), DispatcherPriority.Loaded);
        }

        private void StopGlass()
        {
            if (glassSource != null) { glassSource.Updated -= GlassUpdated; glassSource.RemoveClient(); glassSource = null; }
            GlassFill.Background = null;
        }

        private void GlassUpdated(object sender, EventArgs e) => UpdateGlass();

        private void UpdateGlass()
        {
            if (glassSource == null || !IsOpen || Effective.Media != ShelfPopupMedia.Glass) return;
            try
            {
                var viewport = glassSource.Viewport;
                if (viewport == null || PresentationSource.FromVisual(Surface) == null || PresentationSource.FromVisual(viewport) == null) return;
                var snapshot = glassSource.Get(Effective.GlassBlur);
                if (snapshot == null) { GlassFill.Background = null; return; }
                var at = viewport.PointFromScreen(Surface.PointToScreen(new Point(0, 0)));
                var brush = new ImageBrush(snapshot)
                {
                    Stretch = Stretch.Fill, ViewportUnits = BrushMappingMode.Absolute, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top,
                    Viewport = new Rect(-at.X, -at.Y, viewport.ActualWidth, viewport.ActualHeight)
                };
                brush.Freeze();
                GlassFill.Background = brush;
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex, "Unable to draw the popup's glass background."); }
        }

        // ---- Open and close ----
        private void Description_Closed(object sender, EventArgs e)
        {
            // Closing stops the trailer (no sound left playing) and the glass snapshots; no forced garbage collection
            // (step 25.11: it froze Playnite on a quarter of the closes).
            StopTrailer(); StopGlass(); Observe(false);
        }

        private void Popup_Opened(object sender, EventArgs e)
        {
            if (Effective.Media == ShelfPopupMedia.Glass) StartGlass();
        }
    }

    // Step 25.12: images decoded at the size shown, kept for the last few games so moving back and forth along a
    // shelf does not decode them again.
    internal static class PopupImages
    {
        private const int Capacity = 24;
        private static readonly Dictionary<string, ImageSource> cache = new Dictionary<string, ImageSource>(StringComparer.OrdinalIgnoreCase);
        private static readonly LinkedList<string> order = new LinkedList<string>();
        public static int Decodes { get; private set; }

        public static ImageSource Load(string path, int decodeWidth, int decodeHeight)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            var key = path + "|" + decodeWidth + "|" + decodeHeight;
            if (cache.TryGetValue(key, out var hit)) { order.Remove(key); order.AddFirst(key); return hit; }
            ImageSource image = null;
            try
            {
                if (System.IO.File.Exists(path))
                {
                    var bitmap = new System.Windows.Media.Imaging.BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                    bitmap.CreateOptions = System.Windows.Media.Imaging.BitmapCreateOptions.IgnoreColorProfile;
                    if (decodeWidth > 0) bitmap.DecodePixelWidth = decodeWidth; else if (decodeHeight > 0) bitmap.DecodePixelHeight = decodeHeight;
                    bitmap.UriSource = new Uri(path);
                    bitmap.EndInit(); bitmap.Freeze();
                    image = bitmap; Decodes++;
                }
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex, "Unable to load a popup image."); image = null; }
            if (image == null) return null;
            cache[key] = image; order.AddFirst(key);
            while (order.Count > Capacity) { cache.Remove(order.Last.Value); order.RemoveLast(); }
            return image;
        }

        public static void Clear() { cache.Clear(); order.Clear(); }
    }
}
