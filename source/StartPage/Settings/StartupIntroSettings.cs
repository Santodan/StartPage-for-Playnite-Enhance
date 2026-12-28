using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace LandingPage.Settings
{
    // Step 25.7: RandomFromList = a random file from a chosen list (never the same twice in a row).
    // Step 25.8: Sequence = every file of the list, one after another, in the list's order (intros only).
    public enum IntroMediaSource { File, RandomFromFolder, RandomFromList, Sequence }
    // Whole Playnite window (sidebar and top bar included) or only the StartPage area.
    public enum IntroCoverage { PlayniteWindow, StartPageArea }
    public enum IntroLength { UntilMediaEnds, FixedTime, UntilDashboardLoaded }
    // Step 25.8: slides (the intro moves out to one side), Wipe (uncovers from left to right) and Blur (blurs while fading).
    public enum IntroExit { Fade, ZoomIn, ZoomOut, Spotlight, Curtain, Cut, SlideUp, SlideDown, SlideLeft, SlideRight, Wipe, Blur }
    // Global intro: once = when Playnite starts, every = every time StartPage opens.
    // Page intro: once = first switch to the page each session, every = every switch to the page.
    public enum IntroRepeat { OncePerSession, EveryTime }
    // What a non-looping GIF/video shows once it has reached its end while the intro or transition is still up
    // (still loading, minimum/fixed time, waiting for Playnite): its last frame, or a repeating part of it.
    // Step 25.7: Boomerang = keep playing it backwards and forwards.
    public enum MediaEndBehavior { HoldLastFrame, RepeatStart, RepeatEnd, Boomerang }

    // A startup intro: an image, GIF or video shown over Playnite or StartPage before the dashboard appears.
    // Used globally (LandingPageSettings.StartupIntro) and per dashboard page (DashboardPage.Intro).
    public sealed class StartupIntroSettings : ObservableObjectExt
    {
        private static int Limit(int value,int min,int max) => Math.Max(min,Math.Min(max,value));

        private bool enabled;
        public bool Enabled { get => enabled; set => SetValue(ref enabled,value); }
        private IntroMediaSource source = IntroMediaSource.File;
        public IntroMediaSource Source { get => source; set => SetValue(ref source,Enum.IsDefined(typeof(IntroMediaSource),value) ? value : IntroMediaSource.File,nameof(Source),nameof(UsesFolder),nameof(UsesList),nameof(UsesFile),nameof(UsesSequence)); }
        // Step 25.8: in a sequence, how long each still image stays before the next file.
        private int sequenceImageMs = 2500;
        public int SequenceImageMs { get => sequenceImageMs; set => SetValue(ref sequenceImageMs,Limit(value,300,30000)); }
        private System.Collections.ObjectModel.ObservableCollection<string> mediaFiles;
        public System.Collections.ObjectModel.ObservableCollection<string> MediaFiles { get => mediaFiles ?? (mediaFiles = new System.Collections.ObjectModel.ObservableCollection<string>()); set => SetValue(ref mediaFiles,value ?? new System.Collections.ObjectModel.ObservableCollection<string>()); }
        private string mediaPath;
        public string MediaPath { get => mediaPath; set => SetValue(ref mediaPath,string.IsNullOrWhiteSpace(value) ? null : value.Trim()); }
        private string folderPath;
        public string FolderPath { get => folderPath; set => SetValue(ref folderPath,string.IsNullOrWhiteSpace(value) ? null : value.Trim()); }
        private IntroCoverage coverage = IntroCoverage.PlayniteWindow;
        public IntroCoverage Coverage { get => coverage; set => SetValue(ref coverage,value); }
        // Step 25.6: Whole Playnite window can leave Playnite's sidebar and/or top bar visible.
        private bool coverSidebar = true, coverTopBar = true;
        public bool CoverSidebar { get => coverSidebar; set => SetValue(ref coverSidebar,value); }
        public bool CoverTopBar { get => coverTopBar; set => SetValue(ref coverTopBar,value); }
        private IntroRepeat repeat = IntroRepeat.OncePerSession;
        public IntroRepeat Repeat { get => repeat; set => SetValue(ref repeat,value); }
        // Page intros only: also play when StartPage opens on this page (the global intro, when enabled, plays first).
        private bool playWhenStartPageOpens;
        public bool PlayWhenStartPageOpens { get => playWhenStartPageOpens; set => SetValue(ref playWhenStartPageOpens,value); }
        // Global whole-window intro played when Playnite starts: open it while Playnite is still loading, in its own
        // window over Playnite's saved window position (or the whole monitor), instead of after the window appears.
        private bool playWhileLoading = true;
        public bool PlayWhileLoading { get => playWhileLoading; set => SetValue(ref playWhileLoading,value); }
        private bool launchFullScreen;
        public bool LaunchFullScreen { get => launchFullScreen; set => SetValue(ref launchFullScreen,value); }
        // The launch intro window normally stays above Playnite's own windows only, so other apps can be used while
        // Playnite loads. On: it stays above every app until it ends (the original behavior).
        // Step 25.8: when Playnite starts minimized or closed to the tray, no launch window opens; on, the intro plays when
        // Playnite's window is first shown, off it is skipped for that session.
        private bool playWhenWindowOpens = true;
        public bool PlayWhenWindowOpens { get => playWhenWindowOpens; set => SetValue(ref playWhenWindowOpens,value); }
        private bool launchAboveOtherApps;
        public bool LaunchAboveOtherApps { get => launchAboveOtherApps; set => SetValue(ref launchAboveOtherApps,value); }
        private IntroLength length = IntroLength.UntilMediaEnds;
        public IntroLength Length { get => length; set => SetValue(ref length,value,nameof(Length),nameof(UsesFixedTime)); }
        private int fixedMs = 3000;
        public int FixedMs { get => fixedMs; set => SetValue(ref fixedMs,Limit(value,500,30000)); }
        private int minimumMs = 1000;
        public int MinimumMs { get => minimumMs; set => SetValue(ref minimumMs,Limit(value,0,30000)); }
        private int maximumMs = 12000;
        public int MaximumMs { get => maximumMs; set => SetValue(ref maximumMs,Limit(value,1000,60000)); }
        // After a non-looping GIF/video ends while the intro is still shown: hold the last frame or repeat its first/last part.
        private MediaEndBehavior afterEnd = MediaEndBehavior.HoldLastFrame;
        public MediaEndBehavior AfterEnd { get => afterEnd; set => SetValue(ref afterEnd,Enum.IsDefined(typeof(MediaEndBehavior),value) ? value : MediaEndBehavior.HoldLastFrame,nameof(AfterEnd),nameof(RepeatsAfterEnd),nameof(UsesRepeatPart)); }
        private int afterEndRepeatMs = 1000;
        public int AfterEndRepeatMs { get => afterEndRepeatMs; set => SetValue(ref afterEndRepeatMs,Limit(value,1,10000)); }
        [JsonIgnore] public bool RepeatsAfterEnd => AfterEnd != MediaEndBehavior.HoldLastFrame;
        // The repeated part length only matters for Repeat its first/last part (not for Boomerang).
        [JsonIgnore] public bool UsesRepeatPart => AfterEnd == MediaEndBehavior.RepeatStart || AfterEnd == MediaEndBehavior.RepeatEnd;
        // Preview and status wording for what happens after the clip ends.
        [JsonIgnore] public string AfterEndDescription => AfterEnd == MediaEndBehavior.Boomerang ? "played backwards and forwards" : "its " + (AfterEnd == MediaEndBehavior.RepeatStart ? "first" : "last") + " " + AfterEndRepeatMs + " ms";
        private int fadeInMs = 300;
        public int FadeInMs { get => fadeInMs; set => SetValue(ref fadeInMs,Limit(value,0,3000)); }
        private IntroExit exit = IntroExit.Fade;
        public IntroExit Exit { get => exit; set => SetValue(ref exit,value); }
        private int exitMs = 600;
        public int ExitMs { get => exitMs; set => SetValue(ref exitMs,Limit(value,0,3000)); }
        private string backgroundColor = "#FF000000";
        public string BackgroundColor { get => backgroundColor; set => SetValue(ref backgroundColor,string.IsNullOrWhiteSpace(value) ? "#FF000000" : value.Trim()); }
        // Step 25.8: lower the video's sound to silence during the exit instead of cutting it.
        private bool fadeOutSound = true;
        public bool FadeOutSound { get => fadeOutSound; set => SetValue(ref fadeOutSound,value); }
        private bool skipOnInput = true;
        public bool SkipOnInput { get => skipOnInput; set => SetValue(ref skipOnInput,value); }
        private bool showSkipHint = true;
        public bool ShowSkipHint { get => showSkipHint; set => SetValue(ref showSkipHint,value); }
        // Framing (fit, zoom, position, flips, opacity) and playback (loop, speed, mute, volume, GIF limits)
        // reuse the background media options. Intros default to fitting the whole image, with sound, no loop.
        private BackgroundAppearanceSettings media;
        public BackgroundAppearanceSettings Media { get => media ?? (media = DefaultMedia()); set => SetValue(ref media,value ?? DefaultMedia()); }

        public static BackgroundAppearanceSettings DefaultMedia() => new BackgroundAppearanceSettings
            { Fit = BackgroundFit.Fit, LoopMedia = false, PlayMedia = true, PauseMediaWhenInactive = false, VideoMuted = false, VideoVolume = .6 };

        [JsonIgnore] public bool UsesFolder => Source == IntroMediaSource.RandomFromFolder;
        // The file list is used by Random file from a list and by Sequence.
        [JsonIgnore] public bool UsesList => Source == IntroMediaSource.RandomFromList || Source == IntroMediaSource.Sequence;
        [JsonIgnore] public bool UsesSequence => Source == IntroMediaSource.Sequence;
        [JsonIgnore] public bool UsesFile => Source == IntroMediaSource.File;
        [JsonIgnore] public bool UsesFixedTime => Length == IntroLength.FixedTime;

        // The media file to play now: the chosen file, or a random supported file from the folder. Null when nothing usable exists.
        public string ResolveMedia(Random random = null) => ResolveMedia(Source,MediaPath,FolderPath,random,MediaFiles);

        // Step 25.8: the files a sequence plays, in order (missing or unsupported files are skipped).
        public System.Collections.Generic.List<string> SequenceFiles() => SequenceFiles(MediaFiles);
        public static System.Collections.Generic.List<string> SequenceFiles(System.Collections.Generic.IEnumerable<string> files)
        {
            var result = new System.Collections.Generic.List<string>();
            if (files == null) return result;
            foreach (var file in files.Select(ExampleMedia.Resolve))
                try { if (!string.IsNullOrWhiteSpace(file) && File.Exists(file) && Utils.BackgroundMediaFiles.IsSupportedFile(file)) result.Add(file); }
                catch (Exception) { }
            return result;
        }

        // Length of the bundled logo intro and of its seamless breathing loop at the end (Resources/Intro/make_intro.py).
        public const int BundledLogoIntroMs = 4200, BundledLogoLoopMs = 2000;
        // The bundled StartPage Enhanced logo intro, or null when it is missing.
        public static string BundledLogoIntro
        {
            get
            {
                try
                {
                    var path = Path.Combine(Path.GetDirectoryName(typeof(StartupIntroSettings).Assembly.Location) ?? string.Empty,"Resources","Intro","startpage-intro.mp4");
                    return File.Exists(path) ? path : null;
                }
                catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException) { return null; }
            }
        }

        // The clip is a 2.2 s intro followed by a seamless 2 s breathing loop (make_intro.py): play it once in full, then repeat
        // the loop until Playnite and the dashboard are ready (at most 30 s). Used by the editor and the welcome guide.
        public void UseBundledLogo(string path)
        {
            Source = IntroMediaSource.File; MediaPath = path;
            Length = IntroLength.UntilDashboardLoaded; MinimumMs = BundledLogoIntroMs; MaximumMs = 30000;
            AfterEnd = MediaEndBehavior.RepeatEnd; AfterEndRepeatMs = BundledLogoLoopMs;
            Enabled = true;
        }

        // Shared with transition media: the chosen file, or a random supported file from the folder.
        public static string ResolveMedia(IntroMediaSource source,string mediaPath,string folderPath,Random random = null,System.Collections.Generic.IEnumerable<string> files = null)
        {
            try
            {
                if (source == IntroMediaSource.RandomFromList) return Utils.MediaFolder.PickRandomFrom(files?.Select(ExampleMedia.Resolve),random);
                if (source == IntroMediaSource.Sequence) return SequenceFiles(files).FirstOrDefault();
                if (source == IntroMediaSource.File) mediaPath = ExampleMedia.Resolve(mediaPath);
                if (source == IntroMediaSource.File) return !string.IsNullOrEmpty(mediaPath) && File.Exists(mediaPath) && Utils.BackgroundMediaFiles.IsSupportedFile(mediaPath) ? mediaPath : null;
                if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath)) return null;
                // Step 25.6: shared picker, which also avoids the same file twice in a row.
                return Utils.MediaFolder.PickRandom(folderPath,false,random);
            }
            catch (Exception) { return null; }
        }

        public void ResetOptions()
        {
            Coverage = IntroCoverage.PlayniteWindow; CoverSidebar = true; CoverTopBar = true; Repeat = IntroRepeat.OncePerSession; PlayWhenStartPageOpens = false; PlayWhileLoading = true; LaunchFullScreen = false; LaunchAboveOtherApps = false; PlayWhenWindowOpens = true; Length = IntroLength.UntilMediaEnds;
            FixedMs = 3000; MinimumMs = 1000; MaximumMs = 12000; FadeInMs = 300; Exit = IntroExit.Fade; ExitMs = 600; BackgroundColor = "#FF000000";
            SkipOnInput = true; ShowSkipHint = true; FadeOutSound = true; SequenceImageMs = 2500; Media = DefaultMedia(); AfterEnd = MediaEndBehavior.HoldLastFrame; AfterEndRepeatMs = 1000;
        }
    }
}
