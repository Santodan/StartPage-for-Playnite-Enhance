using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using LandingPage.Controls;
using LandingPage.Models;
using LandingPage.Settings;

namespace LandingPage.Utils
{
    // Step 26.1: the one place that decides what may play and move right now, from the performance preset and the situations
    // (minimized, not in front, a game runs, battery, energy saver, idle). Every situation that applies counts and the strictest
    // wins, so what one situation held back only returns when none holds it back any more. It never starts anything: widgets ask
    // it on top of their own options, and Changed tells them to ask again.
    // One per repeating check: the timer keeps its interval, and Due says whether this tick does the work.
    internal sealed class RefreshGate
    {
        internal const int Slower = 4;
        private int skipped; private bool missed;
        // whilePaused: a check the look depends on; it goes on, slowly, because StartPage can still be visible during a pause.
        internal bool Due(bool whilePaused = false)
        {
            if (PerformancePolicy.Paused && !whilePaused) { missed = true; return false; }
            if (PerformancePolicy.Updates == PerformanceUpdates.LessOften && !missed && ++skipped < Slower) return false;
            skipped = 0; missed = false; return true;
        }
    }

    public static class PerformancePolicy
    {
        // Raised on the interface thread, only when an answer below changed.
        public static event EventHandler Changed;

        private static PerformanceSettings settings;
        private static readonly PerformanceLimits free = new PerformanceLimits();
        private static PerformanceLimits Limits => settings?.Limits ?? free;
        private static Window window;
        private static bool hooked;
        private static DispatcherTimer timer;

        // ---- Situations (replaced by tests)
        internal static Func<bool> IsMinimized = () => window?.WindowState == WindowState.Minimized;
        internal static Func<bool> IsUnfocused = () => unfocused;
        internal static Func<bool> IsOnBattery = () => GetSystemPowerStatus(out var power) && power.ACLineStatus == 0;
        internal static Func<bool> IsEnergySaverOn = () => GetSystemPowerStatus(out var power) && power.SystemStatusFlag == 1;
        internal static Func<TimeSpan> IdleTime = () =>
        {
            var info = new LastInput { Size = (uint)Marshal.SizeOf(typeof(LastInput)) };
            return GetLastInputInfo(ref info) ? TimeSpan.FromMilliseconds(unchecked((uint)Environment.TickCount - info.Time)) : TimeSpan.Zero;
        };
        private static bool unfocused;

        // ---- Answers
        // A situation set to Pause applies.
        public static bool Paused { get; private set; }
        public static PerformanceVideo Video { get; private set; }
        public static PerformanceGif Gif { get; private set; }
        public static PerformanceAnimation Animations { get; private set; }
        public static PerformanceTransition Transitions { get; private set; }
        // The most pictures per second for GIFs; 0 = no limit.
        public static int GifFrameLimit { get; private set; }
        // Repeating checks of widgets run less often (RefreshGate); a pause stops them.
        public static PerformanceUpdates Updates { get; private set; }
        // Blur, frosted glass and soft shadows are drawn. Elements that use them follow it through FollowEffects.
        public static bool EffectsAllowed { get; private set; } = true;
        // Visited pages stay in memory (StartPageView.Pages.cs).
        public static bool KeepPages { get; private set; } = true;
        // Hover effects, fades and other animations that end by themselves.
        public static bool ShortAnimationsAllowed => Animations != PerformanceAnimation.Off;
        // Animations that keep going (background motion, breathing panels, shimmer, a pulsing cover).
        public static bool LoopsAllowed => Animations == PerformanceAnimation.All;
        // Whether a GIF or video may play. `started`: the user pressed play on this video, which counts more than the preset, not
        // more than a situation.
        public static bool MediaAllowed(bool gif,bool started) => !Paused && (gif ? Gif != PerformanceGif.Still : Video != PerformanceVideo.Still || started);
        // The preset itself keeps this kind of media still (a playlist must not wait for its end).
        public static bool KeepsStill(bool gif) => gif ? Limits.Gif == PerformanceGif.Still : Limits.Video == PerformanceVideo.Still;

        // The transition to play instead of the chosen one, or null for none.
        public static PageTransitionSettings Limit(PageTransitionSettings transition)
        {
            if (transition == null || Transitions == PerformanceTransition.Full) return transition;
            if (Transitions == PerformanceTransition.Off) return null;
            // Simple: the built-in effect that was chosen, at most 300 ms; a fade instead of an own effect; no GIF or video.
            return new PageTransitionSettings { Transition = transition.Transition == DashboardTransition.Custom ? DashboardTransition.Fade : transition.Transition,
                DurationMs = Math.Min(300,transition.DurationMs), Direction = transition.Direction };
        }

        // The settings to follow (after loading, saving, cancelling or resetting them).
        internal static void Use(PerformanceSettings value)
        {
            if (!ReferenceEquals(settings,value))
            {
                if (settings != null) settings.Changed -= SettingsChanged;
                settings = value;
                if (settings != null) settings.Changed += SettingsChanged;
            }
            Refresh();
        }
        private static void SettingsChanged(object sender,EventArgs e) => Refresh();

        internal static void Hook(Window mainWindow)
        {
            if (!hooked && Application.Current != null)
            {
                hooked = true;
                Application.Current.Activated += AppActivated; Application.Current.Deactivated += AppDeactivated;
                BackgroundMediaArtwork.GameRunningChanged += SituationChanged;
                unfocused = !Application.Current.Windows.OfType<Window>().Any(item => item.IsActive);
            }
            if (!ReferenceEquals(window,mainWindow))
            {
                if (window != null) window.StateChanged -= SituationChanged;
                window = mainWindow;
                if (window != null) window.StateChanged += SituationChanged;
            }
            Refresh();
        }
        internal static void Unhook()
        {
            if (hooked && Application.Current != null) { Application.Current.Activated -= AppActivated; Application.Current.Deactivated -= AppDeactivated; }
            BackgroundMediaArtwork.GameRunningChanged -= SituationChanged; hooked = false; unfocused = false;
            if (window != null) window.StateChanged -= SituationChanged; window = null;
            timer?.Stop(); timer = null; Use(null);
        }
        private static void AppActivated(object sender,EventArgs e) { unfocused = false; Refresh(); }
        private static void AppDeactivated(object sender,EventArgs e) { unfocused = true; Refresh(); }
        private static void SituationChanged(object sender,EventArgs e) => Refresh();

        private static IEnumerable<KeyValuePair<string,PerformanceAction>> ActiveSituations()
        {
            var limits = Limits;
            KeyValuePair<string,PerformanceAction> Item(string name,PerformanceAction action) => new KeyValuePair<string,PerformanceAction>(name,action);
            if (limits.Minimized != PerformanceAction.Nothing && IsMinimized()) yield return Item("Playnite is minimized",limits.Minimized);
            if (limits.Unfocused != PerformanceAction.Nothing && IsUnfocused()) yield return Item("another window is in front",limits.Unfocused);
            if (limits.GameRunning != PerformanceAction.Nothing && BackgroundMediaArtwork.GameRunning) yield return Item("a game is running",limits.GameRunning);
            if (limits.Battery != PerformanceAction.Nothing && IsOnBattery()) yield return Item("the PC runs on battery",limits.Battery);
            if (limits.EnergySaver != PerformanceAction.Nothing && IsEnergySaverOn()) yield return Item("Windows' energy saver is on",limits.EnergySaver);
            if (limits.Idle != PerformanceAction.Nothing && IdleTime() >= TimeSpan.FromMinutes(limits.IdleMinutes)) yield return Item("the PC is not being used",limits.Idle);
        }

        public static void Refresh()
        {
            var limits = Limits; UpdateTimer(limits);
            ImageCache.Covers.Limit = limits.CoverMemory * 1024L * 1024; // nothing on screen changes, so no event
            var action = ActiveSituations().Select(item => item.Value).DefaultIfEmpty(PerformanceAction.Nothing).Max();
            var reduce = action != PerformanceAction.Nothing; var pause = action == PerformanceAction.Pause;
            var video = limits.Video == PerformanceVideo.WhileInFront && IsUnfocused() ? PerformanceVideo.Still : limits.Video;
            var gif = reduce && limits.Gif == PerformanceGif.Play ? PerformanceGif.Limited : limits.Gif;
            var animations = pause ? PerformanceAnimation.Off : reduce && limits.Animations == PerformanceAnimation.All ? PerformanceAnimation.NoLoops : limits.Animations;
            var transitions = pause ? PerformanceTransition.Off : reduce && limits.Transitions == PerformanceTransition.Full ? PerformanceTransition.Simple : limits.Transitions;
            var frames = gif == PerformanceGif.Limited ? limits.GifFrameRate : 0;
            var effects = limits.Effects == PerformanceEffects.Show || limits.Effects == PerformanceEffects.HideWhileGameRuns && !BackgroundMediaArtwork.GameRunning;
            var updates = reduce ? PerformanceUpdates.LessOften : limits.Updates;
            if (updates == Updates && effects == EffectsAllowed && pause == Paused && video == Video && gif == Gif && animations == Animations && transitions == Transitions && frames == GifFrameLimit && limits.KeepPages == KeepPages) return;
            Paused = pause; Video = video; Gif = gif; Animations = animations; Transitions = transitions; GifFrameLimit = frames; KeepPages = limits.KeepPages; EffectsAllowed = effects; Updates = updates;
            LandingPageExtension.logger?.Debug("Performance: " + Describe());
            Changed?.Invoke(null,EventArgs.Empty);
        }

        // Battery, energy saver and idle send no event StartPage listens to; they are checked only when one of them is used.
        internal static bool IsChecking => timer?.IsEnabled == true;
        private static void UpdateTimer(PerformanceLimits limits)
        {
            var needed = hooked && (limits.Battery != PerformanceAction.Nothing || limits.EnergySaver != PerformanceAction.Nothing || limits.Idle != PerformanceAction.Nothing);
            if (!needed) { timer?.Stop(); return; }
            if (timer == null)
            {
                timer = new DispatcherTimer(DispatcherPriority.Background,Application.Current.Dispatcher) { Interval = TimeSpan.FromSeconds(2) };
                timer.Tick += (sender,args) => Refresh();
            }
            if (!timer.IsEnabled) timer.Start();
        }

        // One sentence for the settings page and the debug log.
        public static string Describe()
        {
            var active = ActiveSituations().ToList();
            if (active.Count == 0) return "No situation holds anything back.";
            var reasons = string.Join(" and ",active.Select(item => item.Key));
            return (Paused ? "Paused" : "Reduced") + " because " + reasons + ".";
        }

        // Runs a repeating animation of an element only while such animations are allowed and the element is on screen.
        internal static void Loop(FrameworkElement element,Action start,Action stop)
        {
            var running = false;
            void Update(bool wanted) { if (wanted == running) return; running = wanted; if (wanted) start(); else stop(); }
            EventHandler changed = (sender,args) => Update(LoopsAllowed);
            PageLife.Watch(element,() => { Changed -= changed; Changed += changed; Update(LoopsAllowed); },() => { Changed -= changed; Update(false); });
            Update(LoopsAllowed);
        }

        // Calls update when blur and shadows appear or disappear; an element on a hidden page catches up when it is shown.
        internal static void FollowEffects(FrameworkElement element,Action update)
        {
            var shown = EffectsAllowed;
            EventHandler changed = (sender,args) => { if (shown == EffectsAllowed) return; shown = EffectsAllowed; update(); };
            PageLife.Watch(element,() => { Changed -= changed; Changed += changed; changed(null,EventArgs.Empty); },() => Changed -= changed);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PowerStatus { public byte ACLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag; public int BatteryLifeTime, BatteryFullLifeTime; }
        [StructLayout(LayoutKind.Sequential)]
        private struct LastInput { public uint Size, Time; }
        [DllImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetSystemPowerStatus(out PowerStatus status);
        [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool GetLastInputInfo(ref LastInput info);
    }
}
