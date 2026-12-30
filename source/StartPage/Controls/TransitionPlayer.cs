using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using LandingPage.Models;
using LandingPage.Settings;

namespace LandingPage.Controls
{
    // Plays one page transition between two elements that cover the same area: `outgoing` (removed; the dashboard uses
    // a snapshot of the old page) and `incoming` (revealed; the new page), plus the optional GIF/video in `media`.
    // Used by the dashboard (StartPageView) and by the preview box in the transition editor, so both play the same thing.
    // The media layer is loaded paused by Configure and played in one of three ways around the effect:
    //   Instead:          outgoing -> fade into media -> media plays -> fade into the incoming page (the effect is not used).
    //   RevealedByEffect: the effect removes `outgoing` and brings in the media, the media plays, then the same effect
    //                     removes the media and brings in `incoming` (e.g. the media arrives along the wipe line).
    //   OverEffect:       the media fades in on top while the effect runs underneath, then fades out.
    public sealed class TransitionPlayer
    {
        public const int OutgoingZ = 900, MediaBelowOutgoingZ = 899, MediaAboveOutgoingZ = 905;
        private readonly FrameworkElement outgoing, incoming;
        private readonly TransitionMediaLayer media;
        private DashboardTransitionPreset activePreset;
        private DashboardSlideDirection activeDirection;
        private int milliseconds;
        private bool forward;
        private TransitionMediaSettings activeMedia;

        public TransitionPlayer(FrameworkElement outgoing, FrameworkElement incoming, TransitionMediaLayer media)
        {
            this.outgoing = outgoing ?? throw new ArgumentNullException(nameof(outgoing));
            this.incoming = incoming ?? throw new ArgumentNullException(nameof(incoming));
            this.media = media ?? throw new ArgumentNullException(nameof(media));
        }

        public DashboardTransition ActiveTransition { get; private set; }
        public TransitionMediaPlacement ActiveMediaPlacement { get; private set; }
        public bool HasMedia => activeMedia != null;
        public TransitionMediaLayer MediaLayer => media;

        // Step 25.8: the built-in effects "Random" picks from, never the same one twice in a row.
        internal static readonly DashboardTransition[] RandomEffects = { DashboardTransition.Fade, DashboardTransition.Slide, DashboardTransition.SlideFade,
            DashboardTransition.ZoomIn, DashboardTransition.ZoomOut, DashboardTransition.Wipe };
        private static readonly Random randomEffects = new Random();
        internal static DashboardTransition LastRandomEffect { get; private set; } = DashboardTransition.None;
        internal static DashboardTransition PickRandomEffect(Random random = null)
        {
            random = random ?? randomEffects;
            var pick = RandomEffects[random.Next(RandomEffects.Length)];
            if (pick == LastRandomEffect) pick = RandomEffects[(Array.IndexOf(RandomEffects,pick) + 1 + random.Next(RandomEffects.Length - 1)) % RandomEffects.Length];
            return LastRandomEffect = pick;
        }

        // Takes a copy of the transition options and, when `mediaFile` is given, loads the media paused.
        public void Configure(PageTransitionSettings transition, bool forward, string mediaFile)
        {
            ActiveTransition = transition.Transition == DashboardTransition.Random ? PickRandomEffect() : transition.Transition;
            activePreset = ActiveTransition == DashboardTransition.Custom ? TransitionPresets.Clone(transition.Custom) : null;
            activeDirection = transition.Direction;
            milliseconds = transition.DurationMs;
            this.forward = forward;
            PrepareMedia(transition.Media, mediaFile);
        }

        private void PrepareMedia(TransitionMediaSettings options, string file)
        {
            activeMedia = null;
            if (options == null || string.IsNullOrEmpty(file)) return;
            var copy = DashboardProfiles.Clone(options);
            // Without an effect there is nothing to reveal the media with or to play over: play it directly.
            var placement = ActiveTransition == DashboardTransition.None ? TransitionMediaPlacement.Instead : copy.Placement;
            if (!media.Prepare(copy, file, placement != TransitionMediaPlacement.OverEffect)) return;
            Panel.SetZIndex(media, placement == TransitionMediaPlacement.RevealedByEffect ? MediaBelowOutgoingZ : MediaAboveOutgoingZ);
            // Over the whole window, Revealed by the effect brings the media in with the effect itself (RunEnter): start hidden.
            if (placement != TransitionMediaPlacement.RevealedByEffect || media.IsOverWindow) media.Opacity = 0;
            activeMedia = copy; ActiveMediaPlacement = placement;
        }

        // Plays the configured transition. Returns when it has finished, or early once `aborted` completes;
        // `stale` stops it between phases (a newer transition took over).
        public Task PlayAsync(Task aborted, Func<bool> stale) => PlayAsync(aborted, stale, null);

        // `loaded` completes when the new page is ready (null in previews, which play the whole length).
        public async Task PlayAsync(Task aborted, Func<bool> stale, Task loaded)
        {
            // Step 26.2: nothing to bridge when the page is already there, so only the effect plays.
            if (activeMedia?.EndWhenLoaded == true && loaded?.IsCompleted == true) { media.Clear(); activeMedia = null; }
            if (activeMedia == null) { await Task.WhenAny(RunEffect(outgoing, incoming), aborted); return; }
            Func<bool> stop = () => aborted.IsCompleted || (stale?.Invoke() ?? false);
            var options = activeMedia; var watch = System.Diagnostics.Stopwatch.StartNew();
            media.Start();
            switch (ActiveMediaPlacement)
            {
                case TransitionMediaPlacement.Instead:
                    await Task.WhenAny(FadeTo(media, 0, 1, options.FadeMs), aborted); if (stop()) return;
                    outgoing.Visibility = Visibility.Collapsed;
                    await media.WaitAsync(aborted, loaded); if (stop()) return;
                    FadeOutSound(options, options.FadeMs);
                    await Task.WhenAny(FadeTo(media, 1, 0, options.FadeMs), aborted);
                    break;
                case TransitionMediaPlacement.RevealedByEffect:
                    // The new page stays hidden behind the media until the second half.
                    incoming.Opacity = 0;
                    // Step 25.6: over the whole window the page cannot uncover the media (it is only in StartPage), so the
                    // effect brings the media in over the window along the same line or direction instead.
                    await Task.WhenAny(media.IsOverWindow ? RunEnter(media) : RunEffect(outgoing, media), aborted); if (stop()) return;
                    outgoing.Visibility = Visibility.Collapsed;
                    await media.WaitAsync(aborted, loaded); if (stop()) return;
                    media.BeginAnimation(UIElement.OpacityProperty, null); media.Opacity = 1; media.RenderTransform = Transform.Identity; media.Clip = null;
                    incoming.Opacity = 1;
                    FadeOutSound(options, milliseconds);
                    await Task.WhenAny(RunEffect(media, incoming), aborted);
                    break;
                default:
                    _ = FadeTo(media, 0, 1, options.FadeMs); // fade the media in alongside the effect, not before it
                    var length = media.WaitAsync(aborted, loaded);
                    await Task.WhenAny(Task.WhenAll(RunEffect(outgoing, incoming), length), aborted); if (stop()) return;
                    outgoing.Visibility = Visibility.Collapsed;
                    FadeOutSound(options, options.FadeMs);
                    await Task.WhenAny(FadeTo(media, 1, 0, options.FadeMs), aborted);
                    break;
            }
            ExtensionDiagnostics.Record(LandingPageExtension.Instance,
                $"Transition media: placement={ActiveMediaPlacement}; effect={ActiveTransition}; media={System.IO.Path.GetFileName(media.PreparedMedia)}; skipped={media.WasSkipped}; {watch.ElapsedMilliseconds} ms.");
        }

        // Step 25.8: fade the media's sound out with its picture (or cut it with the picture when off).
        private void FadeOutSound(TransitionMediaSettings options, int milliseconds) { if (options.FadeOutSound) media.Artwork.FadeOutSound(milliseconds); }

        // Restores opacity, transforms and clips of both elements and unloads the media. Visibility is left to the owner.
        public void Reset()
        {
            incoming.BeginAnimation(UIElement.OpacityProperty, null); incoming.Opacity = 1; incoming.RenderTransform = Transform.Identity;
            outgoing.Clip = null; outgoing.BeginAnimation(UIElement.OpacityProperty, null); outgoing.RenderTransform = Transform.Identity; outgoing.Opacity = 1;
            media.Clear(); activeMedia = null;
        }

        private double Width => incoming.ActualWidth;
        private double Height => incoming.ActualHeight;
        // Each element moves or clips by its own size (the media can cover the whole window, the pages only StartPage).
        private double WidthOf(FrameworkElement element) => element != null && element.ActualWidth > 0 ? element.ActualWidth : Width;
        private double HeightOf(FrameworkElement element) => element != null && element.ActualHeight > 0 ? element.ActualHeight : Height;

        // Brings `element` in with the effect: the wipe uncovers it along the same line, Fade fades it in, slides move it
        // in from the same side, motion presets play their incoming motion.
        internal Task RunEnter(FrameworkElement element)
        {
            var done = new TaskCompletionSource<bool>();
            EventHandler finish = (sender, args) => done.TrySetResult(true);
            var duration = TimeSpan.FromMilliseconds(milliseconds);
            double w = WidthOf(element), h = HeightOf(element);
            element.BeginAnimation(UIElement.OpacityProperty, null); element.Opacity = 1; element.RenderTransform = Transform.Identity; element.Clip = null;
            if (ActiveTransition == DashboardTransition.None) done.TrySetResult(true);
            else if (ActiveTransition == DashboardTransition.Wipe)
            {
                var direction = ResolveDirection();
                var start = direction == DashboardSlideDirection.Left ? new Rect(w,0,0,h)
                    : direction == DashboardSlideDirection.Right ? new Rect(0,0,0,h)
                    : direction == DashboardSlideDirection.Up ? new Rect(0,h,w,0) : new Rect(0,0,w,0);
                var clip = new RectangleGeometry(start); element.Clip = clip;
                var wipe = new RectAnimation(start, new Rect(0,0,w,h), duration) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut } };
                wipe.Completed += finish;
                clip.BeginAnimation(RectangleGeometry.RectProperty, wipe);
            }
            else if (ActiveTransition == DashboardTransition.Fade)
            {
                var fade = new DoubleAnimation(0, 1, duration) { FillBehavior = FillBehavior.HoldEnd };
                fade.Completed += finish;
                element.BeginAnimation(UIElement.OpacityProperty, fade);
            }
            else if (ActiveTransition == DashboardTransition.Custom || ActiveTransition == DashboardTransition.SlideFade
                || ActiveTransition == DashboardTransition.ZoomIn || ActiveTransition == DashboardTransition.ZoomOut)
            {
                var preset = activePreset ?? BuiltInMotionPreset();
                TransitionPresets.Validate(preset);
                AnimateMotion(preset, element, preset.Incoming, true, finish, ActiveEasing(preset));
            }
            else
            {
                var direction = ResolveDirection();
                var vertical = direction == DashboardSlideDirection.Up || direction == DashboardSlideDirection.Down;
                var offset = (vertical ? h : w) * (direction == DashboardSlideDirection.Right || direction == DashboardSlideDirection.Down ? 1 : -1);
                var entering = new TranslateTransform(); element.RenderTransform = entering;
                var enter = new DoubleAnimation(-offset, 0, duration) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }, FillBehavior = FillBehavior.HoldEnd };
                enter.Completed += finish;
                entering.BeginAnimation(vertical ? TranslateTransform.YProperty : TranslateTransform.XProperty, enter);
            }
            return done.Task;
        }

        // Runs the effect once from `from` (removed) to `to` (revealed). Completes when the effect ends;
        // final values are held until Reset or TransitionMediaLayer.Clear restores the elements.
        private Task RunEffect(FrameworkElement from, FrameworkElement to)
        {
            var done = new TaskCompletionSource<bool>();
            EventHandler finish = (sender, args) => done.TrySetResult(true);
            var duration = TimeSpan.FromMilliseconds(milliseconds);
            if (ActiveTransition == DashboardTransition.None) done.TrySetResult(true);
            else if (ActiveTransition == DashboardTransition.Wipe)
            {
                var direction = ResolveDirection();
                double w = WidthOf(from), h = HeightOf(from);
                var end = direction == DashboardSlideDirection.Left ? new Rect(0,0,0,h)
                    : direction == DashboardSlideDirection.Right ? new Rect(w,0,0,h)
                    : direction == DashboardSlideDirection.Up ? new Rect(0,0,w,0) : new Rect(0,h,w,0);
                var clip = new RectangleGeometry(new Rect(0,0,w,h));
                from.Clip = clip;
                var wipe = new RectAnimation(clip.Rect, end, duration) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut } };
                wipe.Completed += finish;
                clip.BeginAnimation(RectangleGeometry.RectProperty, wipe);
            }
            else if (ActiveTransition == DashboardTransition.Custom || ActiveTransition == DashboardTransition.SlideFade
                || ActiveTransition == DashboardTransition.ZoomIn || ActiveTransition == DashboardTransition.ZoomOut)
            {
                AnimateMotionPreset(activePreset ?? BuiltInMotionPreset(), from, to, finish);
            }
            else if (ActiveTransition == DashboardTransition.Fade)
            {
                var fade = new DoubleAnimation(1, 0, duration) { FillBehavior = FillBehavior.HoldEnd };
                fade.Completed += finish;
                from.BeginAnimation(UIElement.OpacityProperty, fade);
            }
            else
            {
                var direction = ResolveDirection();
                var vertical = direction == DashboardSlideDirection.Up || direction == DashboardSlideDirection.Down;
                var sign = direction == DashboardSlideDirection.Right || direction == DashboardSlideDirection.Down ? 1 : -1;
                var offset = (vertical ? HeightOf(from) : WidthOf(from)) * sign; var enterOffset = (vertical ? HeightOf(to) : WidthOf(to)) * sign;
                var leaving = new TranslateTransform(); var entering = new TranslateTransform();
                from.RenderTransform = leaving; to.RenderTransform = entering;
                var property = vertical ? TranslateTransform.YProperty : TranslateTransform.XProperty;
                var easing = new QuadraticEase { EasingMode = EasingMode.EaseInOut };
                var leave = new DoubleAnimation(0, offset, duration) { EasingFunction = easing, FillBehavior = FillBehavior.HoldEnd };
                var enter = new DoubleAnimation(-enterOffset, 0, duration) { EasingFunction = easing, FillBehavior = FillBehavior.HoldEnd };
                enter.Completed += finish;
                leaving.BeginAnimation(property, leave); entering.BeginAnimation(property, enter);
            }
            return done.Task;
        }

        private DashboardSlideDirection ResolveDirection() => activeDirection == DashboardSlideDirection.Automatic
            ? (forward ? DashboardSlideDirection.Left : DashboardSlideDirection.Right) : activeDirection;

        private DashboardTransitionPreset BuiltInMotionPreset()
        {
            var preset = new DashboardTransitionPreset { DurationMs = milliseconds, ReverseOnPrevious = false,
                Incoming = new TransitionMotion(), Outgoing = new TransitionMotion { EndOpacity = 0 } };
            if (ActiveTransition == DashboardTransition.ZoomIn) preset.Incoming.StartScale = 0.90;
            else if (ActiveTransition == DashboardTransition.ZoomOut) preset.Outgoing.EndScale = 1.10;
            else
            {
                var direction = ResolveDirection();
                var offset = direction == DashboardSlideDirection.Left || direction == DashboardSlideDirection.Up ? -15 : 15;
                if (direction == DashboardSlideDirection.Up || direction == DashboardSlideDirection.Down)
                { preset.Outgoing.EndY = offset; preset.Incoming.StartY = -offset; }
                else { preset.Outgoing.EndX = offset; preset.Incoming.StartX = -offset; }
                preset.Incoming.StartOpacity = 0;
            }
            return preset;
        }

        private void AnimateMotionPreset(DashboardTransitionPreset preset, FrameworkElement from, FrameworkElement to, EventHandler finish)
        {
            TransitionPresets.Validate(preset);
            var easing = ActiveEasing(preset);
            var outgoingLast = preset.Outgoing.DelayMs > preset.Incoming.DelayMs;
            AnimateMotion(preset,from,preset.Outgoing,outgoingLast,finish,easing);
            AnimateMotion(preset,to,preset.Incoming,!outgoingLast,finish,easing);
        }

        private static IEasingFunction ActiveEasing(DashboardTransitionPreset preset)
        {
            if (preset.Easing == TransitionEasing.Quadratic) return new QuadraticEase { EasingMode = EasingMode.EaseInOut };
            if (preset.Easing == TransitionEasing.Cubic) return new CubicEase { EasingMode = EasingMode.EaseInOut };
            if (preset.Easing == TransitionEasing.Sine) return new SineEase { EasingMode = EasingMode.EaseInOut };
            return null;
        }

        // One element's motion; offsets are a percentage of that element's own size.
        private void AnimateMotion(DashboardTransitionPreset preset, FrameworkElement element, TransitionMotion motion, bool completes, EventHandler finish, IEasingFunction easing)
        {
            var sign = preset.ReverseOnPrevious && !forward ? -1 : 1;
            {
                var scale = new ScaleTransform(); var translation = new TranslateTransform();
                var transforms = new TransformGroup(); transforms.Children.Add(scale); transforms.Children.Add(translation);
                element.RenderTransformOrigin = new Point(0.5,0.5); element.RenderTransform = transforms;
                Func<double,double,DoubleAnimation> make = (start,end) => new DoubleAnimation(start,end,TimeSpan.FromMilliseconds(preset.DurationMs))
                    { BeginTime = TimeSpan.FromMilliseconds(motion.DelayMs), EasingFunction = easing, FillBehavior = FillBehavior.HoldEnd };
                var opacity = make(motion.StartOpacity,motion.EndOpacity);
                // Explicit start values also cover the delay before an animation starts.
                element.Opacity = motion.StartOpacity;
                scale.ScaleX = scale.ScaleY = motion.StartScale;
                translation.X = sign * motion.StartX * WidthOf(element) / 100;
                translation.Y = sign * motion.StartY * HeightOf(element) / 100;
                if (completes) opacity.Completed += finish;
                scale.BeginAnimation(ScaleTransform.ScaleXProperty,make(motion.StartScale,motion.EndScale));
                scale.BeginAnimation(ScaleTransform.ScaleYProperty,make(motion.StartScale,motion.EndScale));
                translation.BeginAnimation(TranslateTransform.XProperty,make(translation.X,sign * motion.EndX * WidthOf(element) / 100));
                translation.BeginAnimation(TranslateTransform.YProperty,make(translation.Y,sign * motion.EndY * HeightOf(element) / 100));
                element.BeginAnimation(UIElement.OpacityProperty,opacity);
            }
        }

        public static Task FadeTo(UIElement element, double from, double to, int milliseconds)
        {
            var done = new TaskCompletionSource<bool>();
            if (milliseconds <= 0) { element.BeginAnimation(UIElement.OpacityProperty, null); element.Opacity = to; done.TrySetResult(true); return done.Task; }
            var fade = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(milliseconds))
                { FillBehavior = FillBehavior.HoldEnd, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } };
            fade.Completed += (sender, args) => done.TrySetResult(true);
            element.BeginAnimation(UIElement.OpacityProperty, fade);
            return done.Task;
        }
    }
}
