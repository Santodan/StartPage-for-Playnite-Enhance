using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace LandingPage.Settings
{
    // Step 25.9: game launch hand-over (Splash Plus and other splash screen add-ons).
    // When the launch options apply: only while a splash screen window is shown, on every game start, or never.
    public enum LaunchOptionsApply { WhenSplashShows, EveryLaunch, Never }
    // What StartPage's GIFs and videos (backgrounds, Image and Divider widgets, trailers, intros) do during a launch.
    public enum LaunchMediaAction { KeepPlaying, Pause, Mute, LowerVolume }
    // When paused/muted media comes back: when the splash screen closes (or the game has started, without a splash), or
    // only when the game closes.
    public enum LaunchMediaResume { WhenLaunchEnds, WhenGameCloses }
    // A StartPage effect played when a game is started from the dashboard, before the splash screen takes over.
    public enum LaunchEffect { None, Fade, Blur, Zoom, Artwork }
    // How long the launch effect covers the screen.
    public enum LaunchEffectEnd { WhenLaunchEnds, WhenGameCloses }

    public sealed class GameLaunchSettings : ObservableObjectExt
    {
        public const string SplashPlusWindowTitle = "SplashAddonPlusSplashScreen";
        private static int Limit(int value,int min,int max) => Math.Max(min,Math.Min(max,value));
        private static double Limit(double value,double min,double max) => double.IsNaN(value) ? min : Math.Max(min,Math.Min(max,value));

        // ---- splash screens
        private LaunchOptionsApply apply = LaunchOptionsApply.WhenSplashShows;
        public LaunchOptionsApply Apply { get => apply; set => SetValue(ref apply,Enum.IsDefined(typeof(LaunchOptionsApply),value) ? value : LaunchOptionsApply.WhenSplashShows,nameof(Apply),nameof(IsActive)); }
        [JsonIgnore] public bool IsActive => apply != LaunchOptionsApply.Never;
        // Window titles of splash screen windows (one per line). Splash Plus is found by its window title.
        private string splashWindowTitles = SplashPlusWindowTitle;
        public string SplashWindowTitles { get => splashWindowTitles; set => SetValue(ref splashWindowTitles,value == null ? SplashPlusWindowTitle : value); }
        [JsonIgnore] public IReadOnlyList<string> SplashTitles => (splashWindowTitles ?? string.Empty).Split(new[] { '\r','\n',';' },StringSplitOptions.RemoveEmptyEntries)
            .Select(title => title.Trim()).Where(title => title.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        public bool IsSplashTitle(string title) => !string.IsNullOrWhiteSpace(title) && SplashTitles.Any(item => string.Equals(item,title.Trim(),StringComparison.OrdinalIgnoreCase));

        // ---- StartPage media and motion during a launch
        private LaunchMediaAction mediaAction = LaunchMediaAction.Pause;
        public LaunchMediaAction MediaAction { get => mediaAction; set => SetValue(ref mediaAction,Enum.IsDefined(typeof(LaunchMediaAction),value) ? value : LaunchMediaAction.Pause,nameof(MediaAction),nameof(UsesLowerVolume),nameof(ChangesMedia)); }
        [JsonIgnore] public bool UsesLowerVolume => mediaAction == LaunchMediaAction.LowerVolume;
        [JsonIgnore] public bool ChangesMedia => mediaAction != LaunchMediaAction.KeepPlaying;
        private double lowerVolume = .15;
        public double LowerVolume { get => lowerVolume; set => SetValue(ref lowerVolume,Limit(value,0,1)); }
        // The sound fades over this time before the media pauses or mutes, and fades back in when it resumes.
        private int mediaFadeMs = 400;
        public int MediaFadeMs { get => mediaFadeMs; set => SetValue(ref mediaFadeMs,Limit(value,0,5000)); }
        private LaunchMediaResume mediaResume = LaunchMediaResume.WhenLaunchEnds;
        public LaunchMediaResume MediaResume { get => mediaResume; set => SetValue(ref mediaResume,Enum.IsDefined(typeof(LaunchMediaResume),value) ? value : LaunchMediaResume.WhenLaunchEnds); }
        // Ends a startup intro, page intro, page transition or dashboard reveal still playing when a game starts.
        private bool stopIntrosAndTransitions = true;
        public bool StopIntrosAndTransitions { get => stopIntrosAndTransitions; set => SetValue(ref stopIntrosAndTransitions,value); }
        // With "show the running game's background" on, switch to it as the game starts (under the splash screen),
        // not only once the game is running.
        private bool runningBackgroundFromLaunch = true;
        public bool RunningBackgroundFromLaunch { get => runningBackgroundFromLaunch; set => SetValue(ref runningBackgroundFromLaunch,value); }

        // ---- launch effect (games started from StartPage)
        private LaunchEffect effect = LaunchEffect.None;
        public LaunchEffect Effect { get => effect; set => SetValue(ref effect,Enum.IsDefined(typeof(LaunchEffect),value) ? value : LaunchEffect.None,nameof(Effect),nameof(HasEffect)); }
        [JsonIgnore] public bool HasEffect => effect != LaunchEffect.None;
        private int effectMs = 450;
        public int EffectMs { get => effectMs; set => SetValue(ref effectMs,Limit(value,0,5000)); }
        private string effectColor = "#FF000000";
        public string EffectColor { get => effectColor; set => SetValue(ref effectColor,string.IsNullOrWhiteSpace(value) ? "#FF000000" : value.Trim()); }
        // How strongly the color covers the dashboard at the end of the effect (0 = no color layer, 1 = solid).
        private double effectOpacity = 1;
        public double EffectOpacity { get => effectOpacity; set => SetValue(ref effectOpacity,Limit(value,0,1)); }
        private int blurRadius = 24;
        public int BlurRadius { get => blurRadius; set => SetValue(ref blurRadius,Limit(value,0,80)); }
        private double zoomScale = 1.12;
        public double ZoomScale { get => zoomScale; set => SetValue(ref zoomScale,Limit(value,1,2)); }
        private IntroCoverage effectCoverage = IntroCoverage.PlayniteWindow;
        public IntroCoverage EffectCoverage { get => effectCoverage; set => SetValue(ref effectCoverage,Enum.IsDefined(typeof(IntroCoverage),value) ? value : IntroCoverage.PlayniteWindow); }
        // The game is started once the effect has finished, so the splash screen fades in over a finished effect.
        private bool waitForEffect = true;
        public bool WaitForEffect { get => waitForEffect; set => SetValue(ref waitForEffect,value); }
        // Only play the effect when Splash Plus is installed (otherwise every launch from StartPage).
        private bool effectOnlyWithSplash;
        public bool EffectOnlyWithSplash { get => effectOnlyWithSplash; set => SetValue(ref effectOnlyWithSplash,value); }
        private bool showLaunchText = true;
        public bool ShowLaunchText { get => showLaunchText; set => SetValue(ref showLaunchText,value); }
        // {name} = the game's name, {platform}, {source} = the StartPage widget it was started from.
        private string launchText = "Starting {name}\u2026";
        public string LaunchText { get => launchText; set => SetValue(ref launchText,string.IsNullOrWhiteSpace(value) ? "Starting {name}\u2026" : value); }
        private bool showLaunchCover;
        public bool ShowLaunchCover { get => showLaunchCover; set => SetValue(ref showLaunchCover,value); }
        private LaunchEffectEnd effectEnd = LaunchEffectEnd.WhenLaunchEnds;
        public LaunchEffectEnd EffectEnd { get => effectEnd; set => SetValue(ref effectEnd,Enum.IsDefined(typeof(LaunchEffectEnd),value) ? value : LaunchEffectEnd.WhenLaunchEnds); }
        private int effectExitMs = 400;
        public int EffectExitMs { get => effectExitMs; set => SetValue(ref effectExitMs,Limit(value,0,5000)); }

        // ---- after the game
        private bool returnToStartPage;
        public bool ReturnToStartPage { get => returnToStartPage; set => SetValue(ref returnToStartPage,value); }
        private bool returnToLaunchPage;
        public bool ReturnToLaunchPage { get => returnToLaunchPage; set => SetValue(ref returnToLaunchPage,value); }
        private bool replayRevealAfterGame;
        public bool ReplayRevealAfterGame { get => replayRevealAfterGame; set => SetValue(ref replayRevealAfterGame,value); }

        // ---- safety
        // A launch that never reports the game running (an error, a launcher that stays open) stops holding StartPage after this.
        private int maximumLaunchSeconds = 120;
        public int MaximumLaunchSeconds { get => maximumLaunchSeconds; set => SetValue(ref maximumLaunchSeconds,Limit(value,10,900)); }

        // Fills {name}, {platform} and {source}.
        public string FormatLaunchText(string name,string platform,string source)
            => (launchText ?? string.Empty).Replace("{name}",name ?? string.Empty).Replace("{platform}",platform ?? string.Empty).Replace("{source}",source ?? string.Empty).Trim();

        public void ResetOptions()
        {
            Apply = LaunchOptionsApply.WhenSplashShows; SplashWindowTitles = SplashPlusWindowTitle;
            MediaAction = LaunchMediaAction.Pause; LowerVolume = .15; MediaFadeMs = 400; MediaResume = LaunchMediaResume.WhenLaunchEnds; StopIntrosAndTransitions = true; RunningBackgroundFromLaunch = true;
            Effect = LaunchEffect.None; EffectMs = 450; EffectColor = "#FF000000"; EffectOpacity = 1; BlurRadius = 24; ZoomScale = 1.12; EffectCoverage = IntroCoverage.PlayniteWindow; WaitForEffect = true;
            EffectOnlyWithSplash = false; ShowLaunchText = true; LaunchText = "Starting {name}\u2026"; ShowLaunchCover = false; EffectEnd = LaunchEffectEnd.WhenLaunchEnds; EffectExitMs = 400;
            ReturnToStartPage = false; ReturnToLaunchPage = false; ReplayRevealAfterGame = false; MaximumLaunchSeconds = 120;
        }
    }
}
