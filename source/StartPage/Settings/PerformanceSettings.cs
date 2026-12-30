using System;
using System.ComponentModel;
using Newtonsoft.Json;

namespace LandingPage.Settings
{
    // Step 26.1: how much StartPage may move and play. The limits come on top of the design: they can hold a video, GIF or
    // animation back, but never start one that is turned off, and they never change the widgets' own options.
    public enum PerformancePreset { UltraLight, Balanced, Quality, Custom }
    // The values of these enums go from free to strict; the strictest one wins when several apply.
    public enum PerformanceVideo { Play, WhileInFront, Still }
    public enum PerformanceGif { Play, Limited, Still }
    public enum PerformanceAnimation { All, NoLoops, Off }
    public enum PerformanceTransition { Full, Simple, Off }
    public enum PerformanceEffects { Show, HideWhileGameRuns, Hide }
    public enum PerformanceUpdates { AsSet, LessOften }
    public enum PerformanceAction { Nothing, Reduce, Pause }

    public sealed class PerformanceLimits : ObservableObjectExt
    {
        private static T Known<T>(T value,T fallback) => Enum.IsDefined(typeof(T),value) ? value : fallback;
        private static int Limit(int value,int min,int max) => Math.Max(min,Math.Min(max,value));

        // ---- always
        private PerformanceVideo video = PerformanceVideo.Play;
        public PerformanceVideo Video { get => video; set => SetValue(ref video,Known(value,PerformanceVideo.Play)); }
        private PerformanceGif gif = PerformanceGif.Play;
        public PerformanceGif Gif { get => gif; set => SetValue(ref gif,Known(value,PerformanceGif.Play)); }
        // The most pictures per second of a GIF with Gif = Limited, or while a situation reduces. A slower GIF keeps its own rate.
        private int gifFrameRate = 12;
        public int GifFrameRate { get => gifFrameRate; set => SetValue(ref gifFrameRate,Limit(value,1,60)); }
        private PerformanceAnimation animations = PerformanceAnimation.All;
        public PerformanceAnimation Animations { get => animations; set => SetValue(ref animations,Known(value,PerformanceAnimation.All)); }
        private PerformanceTransition transitions = PerformanceTransition.Full;
        public PerformanceTransition Transitions { get => transitions; set => SetValue(ref transitions,Known(value,PerformanceTransition.Full)); }

        // How often widgets look for changes by themselves. What Playnite reports is shown at once either way.
        private PerformanceUpdates updates = PerformanceUpdates.AsSet;
        public PerformanceUpdates Updates { get => updates; set => SetValue(ref updates,Known(value,PerformanceUpdates.AsSet)); }
        // Blur, frosted glass and soft shadows: the graphics card draws them again whenever something behind or in them moves.
        private PerformanceEffects effects = PerformanceEffects.Show;
        public PerformanceEffects Effects { get => effects; set => SetValue(ref effects,Known(value,PerformanceEffects.Show)); }

        // Visited pages stay in memory and are only hidden: returning is quicker, but uses more memory.
        private bool keepPages = true;
        public bool KeepPages { get => keepPages; set => SetValue(ref keepPages,value); }
        // The most memory for covers that were read before (Utils/BoundedImage.cs). A cover that is no longer kept is read again
        // when it comes back into view: 400 covers of a common size take about 90 MB.
        public const int LeastCoverMemory = 32, MostCoverMemory = 512;
        private int coverMemory = 128;
        public int CoverMemory { get => coverMemory; set => SetValue(ref coverMemory,Limit(value,LeastCoverMemory,MostCoverMemory)); }

        // ---- situations
        private PerformanceAction minimized;
        public PerformanceAction Minimized { get => minimized; set => SetValue(ref minimized,Known(value,PerformanceAction.Nothing)); }
        private PerformanceAction unfocused;
        public PerformanceAction Unfocused { get => unfocused; set => SetValue(ref unfocused,Known(value,PerformanceAction.Nothing)); }
        private PerformanceAction gameRunning;
        public PerformanceAction GameRunning { get => gameRunning; set => SetValue(ref gameRunning,Known(value,PerformanceAction.Nothing)); }
        private PerformanceAction battery;
        public PerformanceAction Battery { get => battery; set => SetValue(ref battery,Known(value,PerformanceAction.Nothing)); }
        private PerformanceAction energySaver;
        public PerformanceAction EnergySaver { get => energySaver; set => SetValue(ref energySaver,Known(value,PerformanceAction.Nothing)); }
        private PerformanceAction idle;
        public PerformanceAction Idle { get => idle; set => SetValue(ref idle,Known(value,PerformanceAction.Nothing)); }
        private int idleMinutes = 5;
        public int IdleMinutes { get => idleMinutes; set => SetValue(ref idleMinutes,Limit(value,1,240)); }

        public PerformanceLimits Copy() => (PerformanceLimits)Clone(this);
        private static object Clone(PerformanceLimits source) => new PerformanceLimits
        {
            Video = source.Video, Gif = source.Gif, GifFrameRate = source.GifFrameRate, Animations = source.Animations, Transitions = source.Transitions, Updates = source.Updates, Effects = source.Effects, KeepPages = source.KeepPages, CoverMemory = source.CoverMemory,
            Minimized = source.Minimized, Unfocused = source.Unfocused, GameRunning = source.GameRunning, Battery = source.Battery, EnergySaver = source.EnergySaver, Idle = source.Idle, IdleMinutes = source.IdleMinutes
        };

        public static PerformanceLimits For(PerformancePreset preset)
        {
            switch (preset)
            {
                case PerformancePreset.UltraLight: return new PerformanceLimits
                {
                    Video = PerformanceVideo.Still, Gif = PerformanceGif.Still, Animations = PerformanceAnimation.Off, Transitions = PerformanceTransition.Off, Updates = PerformanceUpdates.LessOften, Effects = PerformanceEffects.Hide, KeepPages = false, CoverMemory = 32,
                    Minimized = PerformanceAction.Pause, Unfocused = PerformanceAction.Pause, GameRunning = PerformanceAction.Pause,
                    Battery = PerformanceAction.Pause, EnergySaver = PerformanceAction.Pause, Idle = PerformanceAction.Pause
                };
                case PerformancePreset.Balanced: return new PerformanceLimits
                {
                    Video = PerformanceVideo.WhileInFront, Gif = PerformanceGif.Limited, Transitions = PerformanceTransition.Simple, Effects = PerformanceEffects.HideWhileGameRuns, CoverMemory = 64,
                    Minimized = PerformanceAction.Pause, Unfocused = PerformanceAction.Reduce, GameRunning = PerformanceAction.Pause,
                    Battery = PerformanceAction.Reduce, EnergySaver = PerformanceAction.Pause, Idle = PerformanceAction.Reduce
                };
                default: return new PerformanceLimits();
            }
        }
    }

    public sealed class PerformanceSettings : ObservableObjectExt
    {
        // Settings saved before step 26.1 have no preset: Quality, which changes nothing. New installations start with Balanced.
        private PerformancePreset preset = PerformancePreset.Quality;
        private PerformanceLimits custom, limits = PerformanceLimits.For(PerformancePreset.Quality);
        // Raised for every change that can change what is allowed.
        public event EventHandler Changed;

        public PerformancePreset Preset
        {
            get => preset;
            set
            {
                if (!Enum.IsDefined(typeof(PerformancePreset),value)) value = PerformancePreset.Quality;
                if (preset == value) return;
                // The first time, Custom starts with the values of the preset it comes from.
                if (value == PerformancePreset.Custom && custom == null) SetCustom(limits.Copy());
                preset = value; Update();
            }
        }
        // The user's own values; null until Custom was chosen once. Kept while another preset is used.
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public PerformanceLimits Custom { get => custom; set { SetCustom(value); Update(); } }

        // What the chosen preset allows (Custom: the user's own values).
        [JsonIgnore, Playnite.SDK.Data.DontSerialize] public PerformanceLimits Limits => limits;
        [JsonIgnore, Playnite.SDK.Data.DontSerialize] public bool IsCustom => preset == PerformancePreset.Custom;

        // Takes the values of the preset in use as the user's own.
        public void Customize()
        {
            if (IsCustom) return;
            SetCustom(limits.Copy()); Preset = PerformancePreset.Custom;
        }

        private void SetCustom(PerformanceLimits value)
        {
            if (custom != null) custom.PropertyChanged -= CustomChanged;
            custom = value;
            if (custom != null) custom.PropertyChanged += CustomChanged;
        }
        private void CustomChanged(object sender,PropertyChangedEventArgs e) { if (IsCustom) Changed?.Invoke(this,EventArgs.Empty); }
        private void Update()
        {
            limits = IsCustom ? custom ?? new PerformanceLimits() : PerformanceLimits.For(preset);
            foreach (var name in new[] { nameof(Preset),nameof(Custom),nameof(Limits),nameof(IsCustom) }) NotifyPropertyChanged(name,null,null);
            Changed?.Invoke(this,EventArgs.Empty);
        }
    }
}
