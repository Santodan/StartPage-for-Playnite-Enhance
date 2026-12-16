using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LandingPage.Controls;
using LandingPage.Models;
using LandingPage.Settings;
using Playnite.SDK.Models;

namespace LandingPage.Views
{
    // Step 25.10: the game's trailer from Extra Metadata Loader (micro trailer or full trailer), with StartPage's video
    // controls; without a trailer, the game's background, cover or an ImageRotater background.
    public sealed class TrailerWidgetView : ExtensionGameWidgetView<TrailerWidgetSettings>
    {
        public Func<Game,bool,string> TrailerSource { get; set; } = (game,micro) => ExtraMetadataTrailer(game,micro);
        // Owner report: Extra Metadata Loader set to stream Steam trailers keeps no file; the Steam trailer then (test hook).
        public Func<Game,SteamTrailerOptions,System.Threading.Tasks.Task<Uri>> SteamTrailerSource { get; set; } = (game,options) => SteamTrailers.GetAsync(game,options);
        public Func<Game,bool> IsSteamGame { get; set; } = game => StoreSimilarGames.StoreFor(game) == "Steam" || !string.IsNullOrEmpty(ExtensionData.SteamId(game));
        public bool SearchingSteam { get; private set; }
        private int steamRequest;
        public BackgroundMediaArtwork Player { get; } = new BackgroundMediaArtwork { IsHitTestVisible = false };
        public Image Still { get; } = new Image { Stretch = Stretch.UniformToFill };
        public string PlayingFile { get; private set; }
        public string StillFile { get; private set; }
        private readonly Border frame = new Border { ClipToBounds = true, Background = Brushes.Transparent };
        private readonly Grid surface = new Grid { Background = Brushes.Transparent };
        private VideoControls controls;
        private readonly DispatcherTimer startTimer = new DispatcherTimer();
        private Uri pending;

        public TrailerWidgetView() : base(nameof(Models.Layout.ViewProperties.TrailerSettings))
        {
            surface.Children.Add(Still); surface.Children.Add(Player); frame.Child = surface; Body.Children.Add(frame);
            frame.SizeChanged += (s,e) => ClipFrame();
            startTimer.Tick += (s,e) => { startTimer.Stop(); if (pending != null) { Player.MediaUri = pending; pending = null; } };
        }

        private static string ExtraMetadataTrailer(Game game,bool micro) => game == null ? null : ExtensionData.Trailer(game.Id,micro);

        private BackgroundAppearanceSettings Appearance(TrailerWidgetSettings options) => new BackgroundAppearanceSettings
        {
            Fit = options.Fill ? BackgroundFit.Fill : BackgroundFit.Fit, ImageOpacity = options.Opacity, PlayMedia = true, LoopMedia = options.Loop,
            VideoMuted = options.Muted, VideoVolume = options.Volume, PauseMediaWhenInactive = true, TintEnabled = false, Fade = BackgroundFade.None, Vignette = 0
        };

        protected override void Render(Game game)
        {
            var options = Settings; if (options == null) return;
            startTimer.Stop(); pending = null;
            Still.Stretch = options.Fill ? Stretch.UniformToFill : Stretch.Uniform; Still.Opacity = options.Opacity;
            ClipFrame();
            if (game == null) { Player.MediaUri = null; Still.Source = null; PlayingFile = StillFile = null; ShowMessage(NoGameMessage); return; }
            var file = TrailerSource?.Invoke(game,options.PreferMicro);
            Player.Appearance = Appearance(options);
            if (file != null)
            {
                HideMessage();
                PlayingFile = file; StillFile = null; Still.Source = null;
                var uri = new Uri(file);
                if (Player.MediaUri != null && Player.MediaUri == uri) { }
                else if (options.StartDelayMs > 0 && IsLoaded) { Player.MediaUri = null; pending = uri; startTimer.Interval = TimeSpan.FromMilliseconds(options.StartDelayMs); startTimer.Start(); }
                else Player.MediaUri = uri;
                Player.Visibility = Visibility.Visible;
                UpdateControls(options,true);
                return;
            }
            Player.MediaUri = null; PlayingFile = null; UpdateControls(options,false);
            var ticket = ++steamRequest; SearchingSteam = false;
            if (options.FromSteam && (IsSteamGame?.Invoke(game) ?? false))
            {
                SearchingSteam = true;
                System.Threading.Tasks.Task<Uri> search;
                try { search = SteamTrailerSource?.Invoke(game,new SteamTrailerOptions { AllowDownload = options.DownloadFromSteam, PreferMicro = options.PreferMicro, HighQuality = options.SteamHighQuality }) ?? System.Threading.Tasks.Task.FromResult<Uri>(null); }
                catch (Exception) { search = System.Threading.Tasks.Task.FromResult<Uri>(null); }
                search.ContinueWith(task => Dispatcher.BeginInvoke(new Action(() =>
                {
                    if (ticket != steamRequest || !ReferenceEquals(Game,game)) return;
                    SearchingSteam = false;
                    var found = task.Status == System.Threading.Tasks.TaskStatus.RanToCompletion ? task.Result : null;
                    if (found == null) return;
                    HideMessage(); PlayingFile = found.ToString(); StillFile = null; Still.Source = null;
                    Player.Appearance = Appearance(Settings ?? options); Player.MediaUri = found; Player.Visibility = Visibility.Visible;
                    UpdateControls(Settings ?? options,true);
                })));
            }
            StillFile = FallbackFile(game,options.Fallback);
            Still.Source = Load(StillFile);
            if (Still.Source == null) ShowMessage(options.Fallback == TrailerFallback.Nothing || SearchingSteam ? string.Empty : "No trailer for this game. Download one with Extra Metadata Loader (its game menu), or turn on Steam trailers.");
            else HideMessage();
        }

        private string FallbackFile(Game game,TrailerFallback fallback)
        {
            switch (fallback)
            {
                case TrailerFallback.Background: return ResolvePath?.Invoke(game.BackgroundImage) ?? ResolvePath?.Invoke(game.CoverImage);
                case TrailerFallback.Cover: return ResolvePath?.Invoke(game.CoverImage);
                case TrailerFallback.ImageRotaterBackground: return ExtensionData.ImageRotaterPick(game.Id,ImageRotaterKind.Backgrounds,true) ?? ResolvePath?.Invoke(game.BackgroundImage);
                default: return null;
            }
        }

        private void UpdateControls(TrailerWidgetSettings options,bool video)
        {
            if (!options.ShowControls || !video) { controls?.Hide(); if (controls != null) controls.IsActive = false; return; }
            if (controls == null) { controls = new VideoControls { VerticalAlignment = VerticalAlignment.Bottom }; surface.Children.Add(controls); }
            if (controls.Target != Player) controls.Attach(surface,Player);
            controls.IsActive = !InEditMode(); controls.ShowVolume = options.ControlsVolume;
        }

        private void ClipFrame()
        {
            var radius = Settings?.CornerRadius ?? 0;
            frame.Clip = radius <= 0 || frame.ActualWidth <= 0 ? null : new RectangleGeometry(new Rect(0,0,frame.ActualWidth,frame.ActualHeight),radius,radius);
        }

        protected override void Closed() { startTimer.Stop(); pending = null; }

        internal static ImageSource Load(string path)
        {
            try
            {
                if (string.IsNullOrEmpty(path) || !System.IO.File.Exists(path)) return null;
                var image = new BitmapImage(); image.BeginInit(); image.UriSource = new Uri(path); image.CacheOption = BitmapCacheOption.OnLoad; image.DecodePixelWidth = 1920; image.EndInit(); image.Freeze();
                return image;
            }
            catch (Exception) { return null; }
        }
    }

    // Step 25.10: the game's logo: ImageRotater's logos (optional, can rotate), else Extra Metadata Loader's Logo.png, else
    // the game's name or cover.
    public sealed class LogoWidgetView : ExtensionGameWidgetView<LogoWidgetSettings>
    {
        public Func<Game,string> LogoSource { get; set; } = game => game == null ? null : ExtensionData.Logo(game.Id);
        public Image Logo { get; } = new Image { Stretch = Stretch.Uniform };
        public TextBlock NameText { get; } = new TextBlock { TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, FontWeight = FontWeights.Bold };
        public string LogoFile { get; private set; }
        private readonly Grid holder = new Grid();

        public LogoWidgetView() : base(nameof(Models.Layout.ViewProperties.LogoSettings))
        {
            NameText.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");
            holder.Children.Add(Logo); holder.Children.Add(NameText); Body.Children.Add(holder);
            holder.SizeChanged += (s,e) => Size();
        }

        protected override void Render(Game game)
        {
            var options = Settings; if (options == null) return;
            Logo.HorizontalAlignment = NameText.HorizontalAlignment = options.Horizontal; Logo.VerticalAlignment = NameText.VerticalAlignment = options.Vertical;
            Logo.Opacity = NameText.Opacity = options.Opacity;
            Logo.Effect = options.DropShadow ? new DropShadowEffect { BlurRadius = options.ShadowBlur, ShadowDepth = 0, Opacity = .8 } : null;
            NameText.Effect = Logo.Effect; NameText.FontSize = options.TextSize * 2;
            if (game == null) { Logo.Source = null; LogoFile = null; NameText.Text = string.Empty; ShowMessage(NoGameMessage); return; }
            LogoFile = (options.UseImageRotater ? ExtensionData.ImageRotaterPick(game.Id,ImageRotaterKind.Logos,options.RotateImageRotater) : null) ?? LogoSource?.Invoke(game);
            if (LogoFile == null && options.Fallback == LogoFallback.Cover) LogoFile = ResolvePath?.Invoke(game.CoverImage);
            Logo.Source = TrailerWidgetView.Load(LogoFile);
            NameText.Text = Logo.Source == null && options.Fallback == LogoFallback.GameName ? game.Name : string.Empty;
            NameText.Visibility = string.IsNullOrEmpty(NameText.Text) ? Visibility.Collapsed : Visibility.Visible;
            if (Logo.Source == null && NameText.Visibility != Visibility.Visible) { ShowMessage(string.Empty); return; }
            HideMessage(); Size();
            if (options.FadeMs > 0) holder.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(options.FadeMs)));
        }

        private void Size()
        {
            var scale = Settings?.MaxScale ?? 1;
            Logo.MaxWidth = Math.Max(1,holder.ActualWidth * scale); Logo.MaxHeight = Math.Max(1,holder.ActualHeight * scale);
        }
    }
}
