using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using LandingPage.Models;
using LandingPage.Settings;
using LandingPage.Utils;

namespace LandingPage.Controls
{
    // Step 25.16: the small sample dashboard of the welcome guide. It plays an intro, a startup animation or a page change with
    // the same players the dashboard uses. A new preview replaces the one that is still running.
    public sealed class GuideMotionPreview : Grid
    {
        private readonly TransitionPreviewBox pages = new TransitionPreviewBox { Height = double.NaN };
        private readonly Border sample = TransitionPreviewBox.SamplePage("Dashboard", Color.FromRgb(0x2B, 0x4C, 0x7E), Color.FromRgb(0x14, 0x1E, 0x30));
        private readonly Grid stage = new Grid { ClipToBounds = true };
        private readonly StartupAnimator animator = new StartupAnimator();
        private const string Idle = "Choose a card to see it here.";
        private int generation;
        private bool playingIntro;

        public static readonly DependencyProperty MessageProperty = DependencyProperty.Register(nameof(Message), typeof(string), typeof(GuideMotionPreview), new PropertyMetadata(Idle));
        public string Message { get => (string)GetValue(MessageProperty); private set => SetValue(MessageProperty, value); }
        public bool IsPlaying { get; private set; }
        // How many previews ran to their end (tests).
        internal int Played { get; private set; }

        public GuideMotionPreview()
        {
            ClipToBounds = true; pages.Visibility = Visibility.Collapsed;
            stage.Children.Add(sample); stage.Children.Add(pages);
            // Intros are drawn in an adorner layer; an own one keeps them inside the preview.
            Children.Add(new AdornerDecorator { Child = stage });
            IsVisibleChanged += (sender, args) => { if (!IsVisible) Clear(); };
            Unloaded += (sender, args) => Clear();
        }

        public void Clear() { ++generation; Stop(); Message = Idle; }

        private void Stop()
        {
            pages.Stop(); animator.Finish();
            if (playingIntro) IntroHost.SkipCurrent();
        }

        // `settings`: StartupIntroSettings, StartupAnimationSettings or PageTransitionSettings.
        public async Task PlayAsync(object settings)
        {
            var mine = ++generation;
            Stop();
            // The ready-made clips are downloaded when they are first chosen.
            var file = settings is StartupIntroSettings opening && opening.Enabled && opening.UsesFile ? opening.MediaPath
                : settings is PageTransitionSettings page && page.Media.Enabled && page.Media.UsesFile ? page.Media.MediaPath : null;
            if (ExampleMedia.NeedsDownload(file))
            {
                Message = "Downloading the clip...";
                var downloaded = await ExampleMedia.DownloadAsync(file);
                if (mine != generation) return;
                if (!downloaded) { Message = "The clip could not be downloaded. Check the internet connection and choose it again; StartPage also tries again when it is needed."; return; }
            }
            while (IsPlaying) { await Task.Delay(20); if (mine != generation) return; }
            IsPlaying = true;
            try
            {
                pages.Visibility = settings is PageTransitionSettings ? Visibility.Visible : Visibility.Collapsed;
                sample.Visibility = settings is PageTransitionSettings ? Visibility.Collapsed : Visibility.Visible;
                UpdateLayout();
                var text = settings is StartupIntroSettings intro ? await PlayIntroAsync(intro)
                    : settings is StartupAnimationSettings start ? await PlayStartAsync(start)
                    : settings is PageTransitionSettings change ? await PlayChangeAsync(change) : Idle;
                if (mine == generation) { Message = text; ++Played; }
            }
            finally { IsPlaying = false; }
        }

        private async Task<string> PlayIntroAsync(StartupIntroSettings intro)
        {
            if (!intro.Enabled) return "No intro: Playnite opens right away.";
            if (IntroHost.Current != null) return "An intro is already playing.";
            var media = intro.ResolveMedia();
            if (media == null) return "The intro's file was not found.";
            var copy = DashboardProfiles.Clone(intro);
            // There is nothing to wait for here: a clip plays once, a picture stays for its time. Keys keep working in the guide.
            copy.Coverage = IntroCoverage.StartPageArea; copy.SkipOnInput = false; copy.AfterEnd = MediaEndBehavior.HoldLastFrame;
            if (copy.Length == IntroLength.UntilDashboardLoaded) { copy.Length = IntroLength.UntilMediaEnds; copy.MinimumMs = 0; }
            copy.MaximumMs = Math.Min(copy.MaximumMs, 15000);
            Message = "Playing the intro...";
            var focused = Keyboard.FocusedElement;
            playingIntro = true;
            try
            {
                var playing = IntroHost.PlayAsync(stage, copy, () => true);
                // The intro takes the keyboard focus; the guide needs it back.
                focused?.Focus();
                return await playing ? "This is the intro. In Playnite it fills the window until the dashboard is ready." : "The intro could not be shown.";
            }
            finally { playingIntro = false; }
        }

        private async Task<string> PlayStartAsync(StartupAnimationSettings start)
        {
            if (!start.IsEnabled) return "No animation: the dashboard is there at once.";
            var copy = DashboardProfiles.Clone(start);
            copy.DelayMs = 0; copy.Distance *= .35; // the sample is much smaller than a dashboard
            var content = (Grid)sample.Child;
            var panels = content.Children.OfType<FrameworkElement>().Where(element => !(element is UniformGrid) && !(element is TextBlock))
                .Concat(content.Children.OfType<UniformGrid>().SelectMany(grid => grid.Children.OfType<FrameworkElement>()))
                .Select(element => new KeyValuePair<FrameworkElement, Rect>(element, new Rect(element.TranslatePoint(new Point(), content), element.RenderSize))).ToList();
            Message = "The dashboard appears...";
            var done = new TaskCompletionSource<bool>();
            animator.Play(content, null, panels, copy, () => done.TrySetResult(true));
            await done.Task;
            return "This is how the dashboard appears.";
        }

        private async Task<string> PlayChangeAsync(PageTransitionSettings change)
        {
            if (change.Media.Enabled && change.Media.ResolveMedia() == null) return "The file of the page change was not found.";
            Message = "Changing the page...";
            await pages.PlayAsync(change);
            return change.Transition == DashboardTransition.None && !change.Media.Enabled ? "No animation: the other page is there at once." : "This is how pages change.";
        }
    }
}
