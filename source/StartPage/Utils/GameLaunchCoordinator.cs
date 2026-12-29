using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using LandingPage.Controls;
using LandingPage.Settings;
using Playnite.SDK.Models;

namespace LandingPage.Utils
{
    public enum LaunchPhase { Idle, Launching, Splash, Running }

    // One game start that StartPage follows (from the dashboard or from anywhere in Playnite).
    public sealed class LaunchRecord
    {
        public Guid GameId { get; internal set; }
        public Game Game { get; internal set; }
        public string GameName { get; internal set; }
        public bool FromStartPage { get; internal set; }
        public string Source { get; internal set; }
        public Guid PageId { get; internal set; }
        public DateTime StartedAt { get; internal set; } = DateTime.UtcNow;
        public bool SplashSeen { get; internal set; }
        public bool GameStarted { get; internal set; }
        public bool SawLaunching { get; internal set; }
        public bool Cancelled { get; internal set; }
        // Shown by a splash screen without a game start (Splash Plus' preview).
        public bool SplashOnly { get; internal set; }
    }

    // Step 25.9: starting a game from StartPage together with Splash Plus (or another splash screen add-on).
    // Follows each launch (OnGameStarting -> splash window shown/closed -> OnGameStarted -> OnGameStopped, or a cancelled
    // start) and, while it lasts, pauses or turns down StartPage's media, ends intros and transitions, shows the running
    // game's background early and plays the StartPage launch effect. Splash Plus is recognised by its window title
    // (SplashAddonPlusSplashScreen), so nothing here depends on it being installed; nothing runs between launches.
    public static class GameLaunchCoordinator
    {
        public static readonly Guid SplashPlusId = Guid.Parse("586357a7-11fe-488d-999e-ad9cb2070621");

        // ---- hooks (the plugin's defaults; tests replace them)
        public static Func<GameLaunchSettings> OptionsSource = () => LandingPageExtension.Instance?.Settings?.GameLaunch;
        public static Func<bool> SplashPlusInstalled = DetectSplashPlus;
        public static Action<Game> StartGameAction = game => LandingPageExtension.Instance?.PlayniteApi?.StartGame(game.Id);
        public static Action StopDashboardMotion = () => LandingPageExtension.Instance?.StopDashboardMotionForLaunch();
        public static Action<Game> EngageRunningBackground = game => LandingPageExtension.Instance?.ShowRunningGameBackground(game);
        public static Action CancelRunningBackground = () => LandingPageExtension.Instance?.RestoreRunningGameBackground();
        public static Action<LaunchRecord> AfterGame = record => LandingPageExtension.Instance?.AfterGameClosed(record);
        public static Func<FrameworkElement> StartPageView = () => LandingPageExtension.Instance?.startPageView;
        public static Func<Guid> CurrentPageId = () => (LandingPageExtension.Instance?.startPageViewModel)?.SelectedPageId ?? Guid.Empty;
        public static Func<string,string> ResolveFile = path => { try { var api = LandingPageExtension.Instance?.PlayniteApi; return string.IsNullOrEmpty(path) ? null : api == null ? path : api.Database.GetFullFilePath(path); } catch (Exception) { return null; } };
        public static Func<bool> AnimationsAllowed = () => PerformancePolicy.ShortAnimationsAllowed && !(LandingPageExtension.Instance?.Settings?.DashboardRespectWindowsAnimations == true && !SystemParameters.ClientAreaAnimation);

        // ---- state
        public static LaunchPhase Phase { get; private set; }
        public static LaunchRecord Current { get; private set; }
        public static LaunchRecord Last { get; private set; }
        public static bool Engaged { get; private set; }
        public static bool MediaHeld { get; private set; }
        public static LaunchEffectOverlay Effect { get; private set; }
        public static int SplashesSeen { get; private set; }
        public static bool SplashVisible => splashWindows.Any(window => window.IsVisible);
        // The last lines of what happened, newest last (the settings page and tests).
        public static IReadOnlyList<string> History => history.ToList();
        public static event EventHandler Changed;

        private static readonly List<Window> splashWindows = new List<Window>();
        private static readonly Queue<string> history = new Queue<string>();
        private static LaunchRecord pending;
        private static bool hooked, backgroundEngaged;
        private static DispatcherTimer safetyTimer, mediaTimer;
        private static LaunchMediaAction heldAction; private static double heldLower;

        private static GameLaunchSettings Options => SafeOptions();
        private static GameLaunchSettings SafeOptions() { try { return OptionsSource?.Invoke(); } catch (Exception) { return null; } }

        // Registered once: every WPF window shown in Playnite is checked against the splash window titles when it is first
        // laid out (a string compare; no timers or polling). Window does not pass its Loaded event to class handlers,
        // SizeChanged it does.
        public static void Hook()
        {
            if (hooked) return; hooked = true;
            EventManager.RegisterClassHandler(typeof(Window),FrameworkElement.SizeChangedEvent,new SizeChangedEventHandler(WindowSized),true);
        }

        private static void WindowSized(object sender,SizeChangedEventArgs args) { if (sender is Window window && ReferenceEquals(args.OriginalSource,window) && window.IsVisible) WindowAppeared(window); }

        public static bool DetectSplashPlus()
        {
            try { return LandingPageExtension.Instance?.PlayniteApi?.Addons?.Plugins?.Any(plugin => plugin.Id == SplashPlusId) == true; }
            catch (Exception) { return false; }
        }

        // Settings page status line.
        public static string SplashPlusStatus()
        {
            try
            {
                var plugin = LandingPageExtension.Instance?.PlayniteApi?.Addons?.Plugins?.FirstOrDefault(item => item.Id == SplashPlusId);
                if (plugin == null) return "Splash Plus is not installed (or is turned off). StartPage works the same without it; with When a splash screen is shown, nothing below changes until a splash screen appears.";
                var version = plugin.GetType().Assembly.GetName().Version;
                return "Splash Plus " + version.Major + "." + version.Minor + " is installed. StartPage recognises its splash screen and hands over to it.";
            }
            catch (Exception) { return "Could not read the installed extensions."; }
        }

        // ---------------------------------------------------------------- starting a game from StartPage

        // Every StartPage widget starts games through here: notes where it came from, plays the launch effect, then
        // asks Playnite to start the game.
        public static void StartFromStartPage(Game game,string source)
        {
            if (game == null) return;
            try
            {
                pending = new LaunchRecord { GameId = game.Id, Game = game, GameName = game.Name, FromStartPage = true, Source = source, PageId = SafePageId() };
                var options = Options; var waitMs = 0;
                if (options != null && options.IsActive && options.HasEffect && (!options.EffectOnlyWithSplash || SafeSplashPlusInstalled()) && Current == null)
                {
                    var length = AnimationsAllowed() ? options.EffectMs : 0;
                    if (ShowEffect(game,source,options,length) && options.WaitForEffect) waitMs = length;
                }
                AfterDelay(waitMs,() =>
                {
                    Log($"Starting \"{game.Name}\" from {source ?? "StartPage"}" + (Effect != null ? $" after the {Effect.Kind} launch effect" : string.Empty) + ".");
                    UiDispatcher().BeginInvoke(DispatcherPriority.Background,new Action(() => SafeStart(game)));
                    // Playnite may refuse the start (the game is already running, an error dialog): drop the effect then.
                    if (Effect != null) AfterDelay(8000,() =>
                    {
                        if ((Current == null || Current.GameId != game.Id) && Effect != null) { Log("The game did not start; the launch effect was removed."); CloseEffect(Options?.EffectExitMs ?? 0); }
                    });
                });
            }
            catch (Exception ex) { LandingPageExtension.logger?.Error(ex,"Starting a game from StartPage failed."); CloseEffect(0); }
        }

        private static void SafeStart(Game game)
        {
            try { StartGameAction?.Invoke(game); }
            catch (Exception ex) { LandingPageExtension.logger?.Error(ex,$"Could not start {game?.Name}."); CloseEffect(0); }
        }

        private static bool ShowEffect(Game game,string source,GameLaunchSettings options,int length)
        {
            CloseEffect(0);
            var view = SafeView();
            var target = IntroHost.Target(options.EffectCoverage,view) ?? IntroHost.Target(IntroCoverage.PlayniteWindow,view);
            if (target == null) return false;
            var overlay = new LaunchEffectOverlay();
            var platform = game.Platforms?.FirstOrDefault()?.Name;
            overlay.Configure(options,target,SafeResolve(game.BackgroundImage),SafeResolve(game.CoverImage),options.FormatLaunchText(game.Name,platform,source));
            if (!overlay.Show(target)) return false;
            overlay.Dismissed += (sender,args) => { Log("Launch effect closed by a click."); CloseEffect(0); };
            Effect = overlay;
            _ = overlay.PlayInAsync(options,length);
            RaiseChanged();
            return true;
        }

        // Fades the launch effect out (0 = at once).
        public static void CloseEffect(int milliseconds)
        {
            var overlay = Effect; Effect = null;
            if (overlay != null) { _ = overlay.CloseAsync(AnimationsAllowed() ? milliseconds : 0); RaiseChanged(); }
        }

        // ---------------------------------------------------------------- Playnite game events

        public static void GameStarting(Game game)
        {
            if (game == null) return;
            var options = Options;
            // Step 25.10 (owner report: set to Never, yet StartPage still followed a launch): Never ignores game starts
            // completely; a launch already followed (the option changed mid-launch) is ended and everything put back.
            if (options != null && !options.IsActive) { pending = null; if (Current != null) Finish("launch options are off"); return; }
            var record = Current;
            // A splash screen that appeared just before this event belongs to this launch.
            if (record != null && record.GameId == Guid.Empty && (DateTime.UtcNow - record.StartedAt).TotalSeconds < 10) { record.GameId = game.Id; record.Game = game; record.GameName = game.Name; record.SplashOnly = false; }
            else
            {
                if (record != null) Finish("another game started");
                record = Current = new LaunchRecord { GameId = game.Id, Game = game, GameName = game.Name };
            }
            var from = pending; pending = null;
            if (from != null && from.GameId == game.Id && (DateTime.UtcNow - from.StartedAt).TotalSeconds < 30) { record.FromStartPage = true; record.Source = from.Source; record.PageId = from.PageId; }
            Phase = record.SplashSeen && SplashVisible ? LaunchPhase.Splash : LaunchPhase.Launching;
            Log($"\"{game.Name}\" is starting" + (record.FromStartPage ? $" (from {record.Source ?? "StartPage"})" : string.Empty) + ".");
            StartSafetyTimer(options);
            if (options != null && options.Apply == LaunchOptionsApply.EveryLaunch) Engage(game);
            else if (record.SplashSeen) Engage(game);
            // A splash window shown before StartPage was told about the launch.
            var app = Application.Current;
            if (app != null) foreach (Window window in app.Windows) if (window.IsVisible) WindowAppeared(window);
            RaiseChanged();
        }

        public static void GameStarted(Game game)
        {
            var record = Current;
            if (game == null || record == null || record.GameId != game.Id) return;
            record.GameStarted = true;
            if (!SplashVisible) { Phase = LaunchPhase.Running; EndLaunchPhase("the game is running"); }
            RaiseChanged();
        }

        public static void GameStopped(Game game,bool anyRunning)
        {
            var record = Current;
            if (record != null && (game == null || record.GameId == game.Id || !anyRunning)) Finish("the game closed");
            if (anyRunning) return;
            if (record == null || game == null || record.GameId != game.Id) record = new LaunchRecord { GameId = game?.Id ?? Guid.Empty, GameName = game?.Name, GameStarted = true };
            try { AfterGame?.Invoke(record); } catch (Exception ex) { LandingPageExtension.logger?.Warn(ex,"Returning to StartPage after the game failed."); }
        }

        // Playnite clears IsLaunching without setting IsRunning when a start is cancelled (or fails); the SDK StartPage
        // builds against has no OnGameStartupCancelled event.
        public static void GameUpdated(Game game)
        {
            var record = Current;
            if (game == null || record == null || record.GameId != game.Id || record.GameStarted) return;
            if (game.IsLaunching || game.IsRunning) { record.SawLaunching = record.SawLaunching || game.IsLaunching; if (game.IsRunning) GameStarted(game); return; }
            if (!record.SawLaunching) return;
            record.Cancelled = true;
            Finish("the start was cancelled");
        }

        // ---------------------------------------------------------------- splash screen windows

        public static void WindowAppeared(Window window)
        {
            try
            {
                var options = Options;
                if (window == null || options == null || !options.IsActive || splashWindows.Contains(window) || !options.IsSplashTitle(window.Title)) return;
                splashWindows.Add(window); SplashesSeen++;
                window.Closed += SplashClosed;
                var record = Current;
                if (record == null) record = Current = new LaunchRecord { SplashOnly = true };
                record.SplashSeen = true;
                Phase = LaunchPhase.Splash;
                Log("Splash screen shown" + (record.GameName != null ? $" for \"{record.GameName}\"" : string.Empty) + ".");
                if (options.IsActive) Engage(record.Game);
                RaiseChanged();
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Checking a new window for a splash screen failed."); }
        }

        private static void SplashClosed(object sender,EventArgs args)
        {
            try
            {
                if (sender is Window window) { window.Closed -= SplashClosed; splashWindows.Remove(window); }
                if (SplashVisible) return;
                var record = Current;
                Log("Splash screen closed.");
                if (record == null) return;
                if (record.SplashOnly && record.GameId == Guid.Empty) { Finish("the splash preview closed"); return; }
                Phase = record.GameStarted ? LaunchPhase.Running : LaunchPhase.Launching;
                EndLaunchPhase("the splash screen closed");
                RaiseChanged();
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Handling the closed splash screen failed."); }
        }

        // ---------------------------------------------------------------- what StartPage does during a launch

        private static void Engage(Game game)
        {
            var options = Options; if (options == null || !options.IsActive) return;
            if (!Engaged)
            {
                Engaged = true;
                if (options.StopIntrosAndTransitions) { try { StopDashboardMotion?.Invoke(); } catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Stopping intros for a launch failed."); } }
                HoldMedia(true,options);
            }
            if (game != null && options.RunningBackgroundFromLaunch && !backgroundEngaged)
            {
                backgroundEngaged = true;
                try { EngageRunningBackground?.Invoke(game); } catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Showing the running game's background at launch failed."); }
            }
        }

        // The splash screen closed (or the game runs without one): media resumes unless it waits for the game to close.
        private static void EndLaunchPhase(string reason)
        {
            var options = Options;
            Log("Launch finished: " + reason + ".");
            if (options == null || options.MediaResume == LaunchMediaResume.WhenLaunchEnds) HoldMedia(false,options);
            if (options == null || options.EffectEnd == LaunchEffectEnd.WhenLaunchEnds) CloseEffect(options?.EffectExitMs ?? 0);
            if (Current?.GameStarted == true) safetyTimer?.Stop();
        }

        // The game closed, the start was cancelled or timed out: everything StartPage changed is put back.
        private static void Finish(string reason)
        {
            var record = Current; var options = Options;
            safetyTimer?.Stop();
            if (record != null && !record.GameStarted && backgroundEngaged) { try { CancelRunningBackground?.Invoke(); } catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Restoring the background failed."); } }
            backgroundEngaged = false; Engaged = false;
            HoldMedia(false,options);
            CloseEffect(options?.EffectExitMs ?? 0);
            if (record != null) Last = record;
            Current = null; Phase = LaunchPhase.Idle;
            Log("Launch ended: " + reason + ".");
            RaiseChanged();
        }

        private static void StartSafetyTimer(GameLaunchSettings options)
        {
            safetyTimer?.Stop();
            var dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
            safetyTimer = new DispatcherTimer(DispatcherPriority.Background,dispatcher) { Interval = TimeSpan.FromSeconds(options?.MaximumLaunchSeconds ?? 120) };
            safetyTimer.Tick += (sender,args) =>
            {
                ((DispatcherTimer)sender).Stop();
                var record = Current; if (record == null || record.GameStarted || SplashVisible) return;
                Finish("no game window after the maximum launch time");
            };
            safetyTimer.Start();
        }

        // Fades StartPage's media sound out (then pauses or mutes it), or back in.
        private static void HoldMedia(bool hold,GameLaunchSettings options)
        {
            if (hold && (options == null || !options.ChangesMedia)) return;
            if (hold == MediaHeld && (hold || BackgroundMediaArtwork.LaunchProgress <= 0)) return;
            MediaHeld = hold;
            if (hold) { heldAction = options.MediaAction; heldLower = options.LowerVolume; }
            var fadeMs = options?.MediaFadeMs ?? 0;
            mediaTimer?.Stop(); mediaTimer = null;
            var start = BackgroundMediaArtwork.LaunchProgress; var target = hold ? 1.0 : 0.0;
            var length = fadeMs * Math.Abs(target - start);
            if (length < 1) { BackgroundMediaArtwork.SetLaunchMedia(heldAction,heldLower,target); return; }
            var watch = Stopwatch.StartNew();
            var dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
            var timer = new DispatcherTimer(DispatcherPriority.Render,dispatcher) { Interval = TimeSpan.FromMilliseconds(30) };
            timer.Tick += (sender,args) =>
            {
                var progress = Math.Min(1,watch.ElapsedMilliseconds / length);
                BackgroundMediaArtwork.SetLaunchMedia(heldAction,heldLower,start + (target - start) * progress);
                if (progress >= 1) { ((DispatcherTimer)sender).Stop(); if (ReferenceEquals(mediaTimer,sender)) mediaTimer = null; }
            };
            mediaTimer = timer; timer.Start();
        }

        // ---------------------------------------------------------------- helpers

        // Tests and a Playnite restart of the session: forget everything.
        public static void Reset()
        {
            safetyTimer?.Stop(); mediaTimer?.Stop(); mediaTimer = null;
            foreach (var window in splashWindows) window.Closed -= SplashClosed;
            splashWindows.Clear(); pending = null; Current = null; Last = null; Engaged = false; MediaHeld = false; backgroundEngaged = false; SplashesSeen = 0;
            Phase = LaunchPhase.Idle; history.Clear();
            CloseEffect(0);
            BackgroundMediaArtwork.SetLaunchMedia(LaunchMediaAction.KeepPlaying,.15,0);
        }

        private static void Log(string message)
        {
            history.Enqueue(DateTime.Now.ToString("HH:mm:ss") + "  " + message); while (history.Count > 20) history.Dequeue();
            LandingPageExtension.logger?.Debug("Game launch: " + message);
            ExtensionDiagnostics.Record(LandingPageExtension.Instance,"Game launch: " + message);
        }

        private static Dispatcher UiDispatcher() => Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;

        // Runs `action` on the UI thread after `milliseconds` (a dispatcher timer; at once for 0).
        internal static void AfterDelay(int milliseconds,Action action)
        {
            Action safe = () => { try { action(); } catch (Exception ex) { LandingPageExtension.logger?.Error(ex,"Game launch step failed."); } };
            if (milliseconds <= 0) { safe(); return; }
            var timer = new DispatcherTimer(DispatcherPriority.Normal,UiDispatcher()) { Interval = TimeSpan.FromMilliseconds(milliseconds) };
            timer.Tick += (sender,args) => { ((DispatcherTimer)sender).Stop(); safe(); };
            timer.Start();
        }

        // A task completed on the UI thread after `milliseconds` (callers on the UI thread resume there).
        internal static Task UiDelay(int milliseconds)
        {
            var done = new TaskCompletionSource<bool>();
            AfterDelay(milliseconds,() => done.TrySetResult(true));
            return done.Task;
        }

        private static void RaiseChanged() { try { Changed?.Invoke(null,EventArgs.Empty); } catch (Exception) { } }
        private static Guid SafePageId() { try { return CurrentPageId?.Invoke() ?? Guid.Empty; } catch (Exception) { return Guid.Empty; } }
        private static FrameworkElement SafeView() { try { return StartPageView?.Invoke(); } catch (Exception) { return null; } }
        private static bool SafeSplashPlusInstalled() { try { return SplashPlusInstalled?.Invoke() == true; } catch (Exception) { return false; } }
        private static string SafeResolve(string path) { try { return ResolveFile?.Invoke(path); } catch (Exception) { return null; } }
    }
}
