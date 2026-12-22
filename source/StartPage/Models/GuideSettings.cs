using System;
using LandingPage.Settings;
using Newtonsoft.Json;

namespace LandingPage.Models
{
    // Step 25.16 (owner request): the answers of the welcome guide that are extension settings (intro, startup animation, page
    // change, the game the widgets follow, startup, notifications). They fill in the same options as the settings window.
    public enum GuideIntro { Keep, None, Logo, File }
    [Flags]
    public enum GuideToggles { None = 0, OpenAtStartup = 1, ButtonFirst = 2, Notifications = 4, BackgroundEverywhere = 8, AlwaysAnimate = 16 }

    // The effect pages change with: a built-in one or a preset (saved by the user or the example below).
    public sealed class GuideTransition
    {
        public DashboardTransition Effect { get; set; }
        public int DurationMs { get; set; } = 200;
        public DashboardTransitionPreset Preset { get; set; }

        // The same as docs/transition-presets/gentle-slide.json.
        public static DashboardTransitionPreset GentleSlide() => new DashboardTransitionPreset
        {
            Name = "Gentle slide", DurationMs = 220, Easing = TransitionEasing.Cubic,
            Incoming = new TransitionMotion { StartOpacity = 0, StartScale = .98, StartX = 8 }, Outgoing = new TransitionMotion { EndOpacity = 0, EndX = -8 }
        };

        // The user's own preset stays in the settings when the answer does not use one.
        public PageTransitionSettings Create(PageTransitionSettings current)
        {
            var result = current.Copy();
            result.Transition = Preset != null ? DashboardTransition.Custom : Effect;
            if (Preset != null) result.Custom = TransitionPresets.Clone(Preset);
            else { result.DurationMs = DurationMs; result.Direction = DashboardSlideDirection.Automatic; }
            return result;
        }
    }

    // The picture, GIF or video shown while pages change; without a file: none.
    public sealed class GuideClip
    {
        public string File { get; set; }
        // Null: the default of the transition settings (own files).
        public TransitionMediaPlacement? Placement { get; set; }

        public void ApplyTo(PageTransitionSettings result)
        {
            var media = result.Media;
            if (File == null) { media.Enabled = false; return; }
            // The file that is already set up keeps its options.
            if (!media.UsesFile || media.MediaPath != File)
            {
                media.ResetOptions(); media.Source = IntroMediaSource.File; media.MediaPath = File;
                if (Placement != null) media.Placement = Placement.Value;
            }
            // Without an effect to play over, a see-through clip would be shown on black instead of on the pages.
            if (media.Placement == TransitionMediaPlacement.OverEffect && result.Transition == DashboardTransition.None) { result.Transition = DashboardTransition.Fade; result.DurationMs = 200; }
            media.Enabled = true;
        }
    }

    public sealed class GuideSettings
    {
        public GuideIntro Intro { get; set; }
        public string IntroFile { get; set; }
        // Null keeps what is set now.
        public StartupAnimationEffect? Start { get; set; }
        public GuideTransition Transition { get; set; }
        public GuideClip Clip { get; set; }
        // The pages' own transitions give way to these answers.
        public bool ChangesTransition => Transition != null || Clip != null;
        public GameFollowMode Follow { get; set; }
        public GuideToggles Toggles { get; set; }

        public static GuideToggles CurrentToggles(LandingPageSettings settings)
            => (settings.EnableStartupOverride && settings.StartPage == Utils.PlayniteChrome.OwnTitle ? GuideToggles.OpenAtStartup : 0)
             | (settings.MoveToTopOfList ? GuideToggles.ButtonFirst : 0)
             | (settings.EnableNotifications ? GuideToggles.Notifications : 0)
             | (settings.EnableGlobalBackground && settings.ShowBackgroundOutsideStartPage ? GuideToggles.BackgroundEverywhere : 0)
             | (settings.DashboardRespectWindowsAnimations ? 0 : GuideToggles.AlwaysAnimate);

        // What the intro, startup animation and page change become (copies, also used by the guide's preview).
        public StartupIntroSettings CreateIntro(LandingPageSettings settings)
        {
            var intro = DashboardProfiles.Clone(settings.StartupIntro);
            if (Intro == GuideIntro.None) intro.Enabled = false;
            else if (Intro == GuideIntro.Logo) intro.UseBundledLogo(StartupIntroSettings.BundledLogoIntro);
            else if (Intro == GuideIntro.File)
            {
                // The file that is already set up keeps its options.
                if (!intro.UsesFile || intro.MediaPath != IntroFile) { intro.ResetOptions(); intro.Source = IntroMediaSource.File; intro.MediaPath = IntroFile; }
                intro.Enabled = true;
            }
            return intro;
        }
        public StartupAnimationSettings CreateStart(LandingPageSettings settings)
        {
            var start = DashboardProfiles.Clone(settings.StartupAnimation);
            if (Start != null) start.Effect = Start.Value;
            return start;
        }
        public PageTransitionSettings CreateTransition(LandingPageSettings settings)
        {
            var result = Transition?.Create(settings.GlobalTransition) ?? settings.GlobalTransition.Copy();
            Clip?.ApplyTo(result);
            return result;
        }

        private static bool Same(object first, object second) => JsonConvert.SerializeObject(first) == JsonConvert.SerializeObject(second);

        public bool Changes(LandingPageSettings settings)
            => Toggles != CurrentToggles(settings) || Follow != settings.GameFollow.Mode || (Start != null && Start != settings.StartupAnimation.Effect)
            || !Same(CreateIntro(settings), settings.StartupIntro) || !Same(CreateTransition(settings), settings.GlobalTransition);

        // Only what differs is written. Returns what puts the old values back.
        public Action Apply(LandingPageSettings settings)
        {
            var intro = settings.StartupIntro; var transition = settings.GlobalTransition.Copy(); var effect = settings.StartupAnimation.Effect;
            var follow = settings.GameFollow.Mode; var startPage = settings.StartPage; var atStartup = settings.EnableStartupOverride;
            var first = settings.MoveToTopOfList; var notifications = settings.EnableNotifications; var outside = settings.ShowBackgroundOutsideStartPage; var respect = settings.DashboardRespectWindowsAnimations;

            var changed = Toggles ^ CurrentToggles(settings);
            bool Turned(GuideToggles toggle) => (changed & toggle) != 0;
            bool On(GuideToggles toggle) => (Toggles & toggle) != 0;
            if (Turned(GuideToggles.OpenAtStartup)) { settings.EnableStartupOverride = On(GuideToggles.OpenAtStartup); if (On(GuideToggles.OpenAtStartup)) settings.StartPage = Utils.PlayniteChrome.OwnTitle; }
            if (Turned(GuideToggles.ButtonFirst)) settings.MoveToTopOfList = On(GuideToggles.ButtonFirst);
            if (Turned(GuideToggles.Notifications)) settings.EnableNotifications = On(GuideToggles.Notifications);
            if (Turned(GuideToggles.BackgroundEverywhere)) settings.ShowBackgroundOutsideStartPage = On(GuideToggles.BackgroundEverywhere);
            if (Turned(GuideToggles.AlwaysAnimate)) settings.DashboardRespectWindowsAnimations = !On(GuideToggles.AlwaysAnimate);
            settings.GameFollow.Mode = Follow;
            var newIntro = CreateIntro(settings); if (!Same(newIntro, intro)) settings.StartupIntro = newIntro;
            var newTransition = CreateTransition(settings); if (!Same(newTransition, transition)) settings.GlobalTransition.CopyFrom(newTransition);
            if (Start != null) settings.StartupAnimation.Effect = Start.Value;
            return () =>
            {
                settings.StartupIntro = intro; settings.GlobalTransition.CopyFrom(transition); settings.StartupAnimation.Effect = effect;
                settings.GameFollow.Mode = follow; settings.StartPage = startPage; settings.EnableStartupOverride = atStartup;
                settings.MoveToTopOfList = first; settings.EnableNotifications = notifications; settings.ShowBackgroundOutsideStartPage = outside; settings.DashboardRespectWindowsAnimations = respect;
            };
        }
    }
}
