using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using LandingPage.Settings;
using LandingPage.Utils;

namespace LandingPage.Controls
{
    // Full-cover intro layer: background color, the chosen image/GIF/video and an optional skip hint.
    // PlayAsync fades in, waits for the configured length (media end, fixed time or dashboard loaded,
    // bounded by minimum/maximum), then reveals what is underneath with the exit effect.
    public sealed class IntroPresenter : Grid
    {
        public Rectangle Backdrop { get; } = new Rectangle();
        public BackgroundMediaArtwork Artwork { get; } = new BackgroundMediaArtwork { IgnoresPerformance = true };
        public TextBlock Hint { get; } = new TextBlock { Text = "Click or press any key to skip", Foreground = Brushes.White, FontSize = 13,
            HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0,0,24,20), Opacity = 0 };
        public bool IsPlaying { get; private set; }
        public bool IsExiting { get; private set; }
        public bool WasSkipped { get; private set; }
        public string PlayedMedia { get; private set; }
        // How often the first/last part of the clip had repeated when the intro began to exit (the artwork resets its
        // own count when the intro ends).
        public int RepeatsPlayed { get; private set; }
        // Polled every 50 ms in "until loaded"; also how many ms have passed (tests read it).
        public TimeSpan Elapsed => watch.Elapsed;
        private readonly Stopwatch watch = new Stopwatch();
        private TaskCompletionSource<bool> skip;
        private StartupIntroSettings options;

        public IntroPresenter()
        {
            ClipToBounds = true; Focusable = true; Background = Brushes.Transparent;
            Hint.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 6, ShadowDepth = 0, Opacity = .9 };
            Children.Add(Backdrop); Children.Add(Artwork); Children.Add(Hint);
            MouseDown += (sender,args) => { if (options?.SkipOnInput != false) { Skip(); args.Handled = true; } };
        }

        public void Skip() { if (IsPlaying && !IsExiting) { WasSkipped = true; skip?.TrySetResult(true); } }

        public static Brush ParseBrush(string color)
        {
            try { var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)); brush.Freeze(); return brush; }
            catch (Exception) { return Brushes.Black; }
        }

        // Returns false when there is nothing to show (no usable media and the length depends on the media).
        // `holdUntil` (optional) keeps the intro up after its length until it returns true, bounded by the maximum:
        // the launch intro uses it so Playnite's window is ready before it is revealed.
        // `holdLimitMs` (optional) lets `holdUntil` keep the intro up longer than its maximum (the launch intro waiting for
        // Playnite to respond).
        public async Task<bool> PlayAsync(StartupIntroSettings settings,Func<bool> dashboardReady,Func<bool> holdUntil = null,int holdLimitMs = 0)
        {
            options = settings ?? throw new ArgumentNullException(nameof(settings));
            // Step 25.8: a sequence plays every file of the list in order; the intro's media "ends" after the last one.
            var sequence = settings.Source == IntroMediaSource.Sequence ? settings.SequenceFiles() : null;
            var media = sequence != null ? sequence.FirstOrDefault() : settings.ResolveMedia();
            if (media == null && settings.Length == IntroLength.UntilMediaEnds) return false;
            IsPlaying = true; IsExiting = false; WasSkipped = false; PlayedMedia = media; RepeatsPlayed = 0; SequenceIndex = 0;
            skip = new TaskCompletionSource<bool>();
            var finished = new TaskCompletionSource<bool>();
            EventHandler onFinished = (sender,args) => finished.TrySetResult(true);
            try
            {
                Backdrop.Fill = ParseBrush(settings.BackgroundColor);
                // Sequence items must end on their own; Loop then repeats the whole sequence.
                Artwork.Appearance = sequence != null && settings.Media.LoopMedia ? WithoutLoop(settings.Media) : settings.Media;
                // While the intro stays up after the clip ended (still loading, minimum time): hold or repeat a part.
                Artwork.EndBehavior = settings.AfterEnd; Artwork.EndRepeatMs = settings.AfterEndRepeatMs;
                var animated = false;
                if (sequence != null && sequence.Count > 0)
                {
                    animated = true; // the sequence has an end even when it holds only still images
                    _ = PlaySequenceAsync(sequence,settings,finished);
                }
                else
                {
                    Artwork.MediaFinished += onFinished;
                    if (media != null)
                    {
                        var uri = new Uri(media,UriKind.Absolute);
                        animated = BackgroundMediaFiles.IsAnimated(uri);
                        if (animated) Artwork.MediaUri = uri;
                        else Artwork.Source = LoadImage(uri);
                    }
                }
                Hint.Visibility = settings.SkipOnInput && settings.ShowSkipHint ? Visibility.Visible : Visibility.Collapsed;
                watch.Restart();
                Fade(this,0,1,settings.FadeInMs);
                if (Hint.Visibility == Visibility.Visible) Fade(Hint,0,.75,400,1000);
                Focus();
                await WaitForLength(settings,animated && !settings.Media.LoopMedia,finished.Task,dashboardReady);
                var holdLimit = Math.Max(Math.Max(settings.MaximumMs,settings.Length == IntroLength.FixedTime ? settings.FixedMs : 0),holdLimitMs);
                while (holdUntil != null && !skip.Task.IsCompleted && !SafeCall(holdUntil) && watch.ElapsedMilliseconds < holdLimit) await Task.WhenAny(skip.Task,Task.Delay(50));
                RepeatsPlayed = Artwork.RepeatCount;
                IsExiting = true;
                await ExitAsync(settings);
                return true;
            }
            finally
            {
                Artwork.MediaFinished -= onFinished;
                Artwork.MediaUri = null; Artwork.Source = null; Artwork.BeginAnimation(OpacityProperty,null); Artwork.Opacity = 1;
                IsPlaying = false; IsExiting = false; watch.Stop();
            }
        }

        // Index of the sequence item on screen (tests and diagnostics).
        public int SequenceIndex { get; private set; }
        private const double SwapOpacity = .01; // the artwork stops loading media at opacity 0

        private static BackgroundAppearanceSettings WithoutLoop(BackgroundAppearanceSettings media)
        {
            var copy = media.Copy(); copy.LoopMedia = false; return copy;
        }

        // Shows each file in turn: GIFs and videos until they end, still images for SequenceImageMs, with a short fade
        // between items. After the last item: start again when Loop is on, otherwise report the end and keep the last item
        // (which then holds or repeats as chosen).
        private async Task PlaySequenceAsync(System.Collections.Generic.List<string> items,StartupIntroSettings settings,TaskCompletionSource<bool> finished)
        {
            try
            {
                var token = skip; var first = true;
                for (var index = 0; IsPlaying && !IsExiting && ReferenceEquals(token,skip) && !token.Task.IsCompleted; index++)
                {
                    if (index >= items.Count) { if (!settings.Media.LoopMedia) break; index = 0; }
                    var uri = new Uri(items[index],UriKind.Absolute); var animated = BackgroundMediaFiles.IsAnimated(uri);
                    if (!first) { await FadeArtwork(1,SwapOpacity,150); if (!IsPlaying || IsExiting || token.Task.IsCompleted) return; }
                    var ended = new TaskCompletionSource<bool>();
                    EventHandler done = (sender,args) => ended.TrySetResult(true);
                    Artwork.MediaFinished += done;
                    try
                    {
                        SequenceIndex = index; PlayedMedia = items[index];
                        if (animated) { Artwork.Source = null; Artwork.MediaUri = uri; }
                        else { Artwork.MediaUri = null; Artwork.Source = LoadImage(uri); }
                        Artwork.BeginAnimation(OpacityProperty,null); Artwork.Opacity = SwapOpacity;
                        _ = FadeArtwork(SwapOpacity,1,first ? 1 : 150); first = false;
                        var last = index == items.Count - 1 && !settings.Media.LoopMedia;
                        // An unplayable clip must not hold the sequence: bounded by the intro's maximum anyway.
                        await Task.WhenAny(skip.Task,animated ? ended.Task : Task.Delay(settings.SequenceImageMs));
                        if (last) { finished.TrySetResult(true); return; }
                    }
                    finally { Artwork.MediaFinished -= done; }
                }
            }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex,"Startup intro sequence failed."); }
            finally { finished.TrySetResult(true); }
        }

        private Task FadeArtwork(double from,double to,int milliseconds)
        {
            var done = new TaskCompletionSource<bool>();
            var fade = new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(Math.Max(1,milliseconds))) { FillBehavior = FillBehavior.HoldEnd };
            fade.Completed += (sender,args) => done.TrySetResult(true);
            Artwork.BeginAnimation(OpacityProperty,fade);
            return done.Task;
        }

        private async Task WaitForLength(StartupIntroSettings settings,bool mediaEnds,Task finished,Func<bool> dashboardReady)
        {
            var minimum = settings.MinimumMs; var maximum = Math.Max(settings.MaximumMs,minimum);
            if (settings.Length == IntroLength.FixedTime) { minimum = maximum = settings.FixedMs; }
            // Media without a natural end (still images, looping media) falls back to the fixed time.
            var untilMedia = settings.Length == IntroLength.UntilMediaEnds;
            if (untilMedia && !mediaEnds) { minimum = maximum = Math.Min(maximum,settings.FixedMs); untilMedia = false; }
            while (true)
            {
                if (skip.Task.IsCompleted) return;
                var elapsed = watch.ElapsedMilliseconds;
                if (elapsed >= maximum) return;
                if (elapsed >= minimum)
                {
                    if (untilMedia && finished.IsCompleted) return;
                    if (settings.Length == IntroLength.UntilDashboardLoaded && (dashboardReady == null || dashboardReady())) return;
                    if (settings.Length == IntroLength.FixedTime) return;
                }
                // Once the media has finished, waiting on it again would return at once and spin the UI thread
                // until the length is reached (the intro would freeze); wait on the delay instead.
                await (finished.IsCompleted ? Task.WhenAny(skip.Task,Task.Delay(50)) : Task.WhenAny(skip.Task,finished,Task.Delay(50)));
            }
        }

        private async Task ExitAsync(StartupIntroSettings settings)
        {
            var duration = settings.Exit == IntroExit.Cut ? 0 : settings.ExitMs;
            // Step 25.8: the sound fades out with the picture.
            if (settings.FadeOutSound && duration > 0) Artwork.FadeOutSound(duration);
            if (duration <= 0) return;
            var size = new Size(Math.Max(1,ActualWidth),Math.Max(1,ActualHeight));
            var easing = new CubicEase { EasingMode = EasingMode.EaseInOut }; easing.Freeze();
            var span = TimeSpan.FromMilliseconds(duration);
            switch (settings.Exit)
            {
                case IntroExit.ZoomIn:
                case IntroExit.ZoomOut:
                    var scale = new ScaleTransform(1,1); RenderTransformOrigin = new Point(.5,.5); RenderTransform = scale;
                    var to = settings.Exit == IntroExit.ZoomIn ? 1.15 : .85;
                    scale.BeginAnimation(ScaleTransform.ScaleXProperty,new DoubleAnimation(1,to,span) { EasingFunction = easing });
                    scale.BeginAnimation(ScaleTransform.ScaleYProperty,new DoubleAnimation(1,to,span) { EasingFunction = easing });
                    Fade(this,1,0,duration);
                    break;
                case IntroExit.Spotlight:
                    // A growing hole reveals Playnite/StartPage from the center outward.
                    var center = new Point(size.Width/2,size.Height/2); var radius = Math.Sqrt(center.X*center.X + center.Y*center.Y) + 2;
                    var hole = new EllipseGeometry(center,0,0);
                    Clip = new CombinedGeometry(GeometryCombineMode.Exclude,new RectangleGeometry(new Rect(size)),hole);
                    hole.BeginAnimation(EllipseGeometry.RadiusXProperty,new DoubleAnimation(0,radius,span) { EasingFunction = easing });
                    hole.BeginAnimation(EllipseGeometry.RadiusYProperty,new DoubleAnimation(0,radius,span) { EasingFunction = easing });
                    break;
                case IntroExit.Curtain:
                    // The intro splits from the middle and slides apart.
                    var gap = new RectangleGeometry(new Rect(size.Width/2,0,0,size.Height));
                    Clip = new CombinedGeometry(GeometryCombineMode.Exclude,new RectangleGeometry(new Rect(size)),gap);
                    gap.BeginAnimation(RectangleGeometry.RectProperty,new RectAnimation(gap.Rect,new Rect(0,0,size.Width,size.Height),span) { EasingFunction = easing });
                    break;
                case IntroExit.SlideUp:
                case IntroExit.SlideDown:
                case IntroExit.SlideLeft:
                case IntroExit.SlideRight:
                    // The whole intro moves out of the window to that side.
                    var move = new TranslateTransform(); RenderTransform = move;
                    var vertical = settings.Exit == IntroExit.SlideUp || settings.Exit == IntroExit.SlideDown;
                    var distance = (vertical ? size.Height : size.Width) * (settings.Exit == IntroExit.SlideUp || settings.Exit == IntroExit.SlideLeft ? -1 : 1);
                    move.BeginAnimation(vertical ? TranslateTransform.YProperty : TranslateTransform.XProperty,new DoubleAnimation(0,distance,span) { EasingFunction = easing });
                    break;
                case IntroExit.Wipe:
                    // Uncovers what is underneath from left to right.
                    var wipe = new RectangleGeometry(new Rect(size)); Clip = wipe;
                    wipe.BeginAnimation(RectangleGeometry.RectProperty,new RectAnimation(new Rect(size),new Rect(size.Width,0,0,size.Height),span) { EasingFunction = easing });
                    break;
                case IntroExit.Blur:
                    var blur = new System.Windows.Media.Effects.BlurEffect { Radius = 0, KernelType = System.Windows.Media.Effects.KernelType.Gaussian, RenderingBias = System.Windows.Media.Effects.RenderingBias.Performance };
                    Effect = blur;
                    blur.BeginAnimation(System.Windows.Media.Effects.BlurEffect.RadiusProperty,new DoubleAnimation(0,40,span) { EasingFunction = easing });
                    Fade(this,1,0,duration);
                    break;
                default:
                    Fade(this,1,0,duration);
                    break;
            }
            await Task.Delay(duration + 20);
        }

        private static bool SafeCall(Func<bool> check) { try { return check(); } catch (Exception) { return true; } }

        private static void Fade(UIElement element,double from,double to,int milliseconds,int delay = 0)
        {
            var fade = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.HoldEnd };
            fade.KeyFrames.Add(new DiscreteDoubleKeyFrame(from,KeyTime.FromTimeSpan(TimeSpan.Zero)));
            if (delay > 0) fade.KeyFrames.Add(new DiscreteDoubleKeyFrame(from,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(delay))));
            fade.KeyFrames.Add(new EasingDoubleKeyFrame(to,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(delay + Math.Max(1,milliseconds))),new SineEase { EasingMode = EasingMode.EaseOut }));
            element.BeginAnimation(OpacityProperty,fade);
        }

        private static ImageSource LoadImage(Uri uri)
        {
            try
            {
                var image = new BitmapImage(); image.BeginInit(); image.CacheOption = BitmapCacheOption.OnLoad; image.UriSource = uri; image.EndInit(); image.Freeze();
                return image;
            }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex,"Startup intro image could not be loaded."); return null; }
        }
    }
}
