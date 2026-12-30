using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Threading;

namespace LandingPage.Utils
{
    // Step 25.8 (owner report: Playnite showed the library, frozen, for seconds after the launch intro, then StartPage still
    // loading): a startup timeline in the StartPage debug log (only with "Dashboard diagnostics" on). Steps are recorded with
    // their time since StartPage was loaded, and a watcher thread pings Playnite's UI thread for the first 90 s and records
    // every stretch it was blocked for more than 500 ms, with the last step reached, so the cause can be found.
    internal static class StartupTrace
    {
        private static readonly Stopwatch clock = new Stopwatch();
        private static volatile string lastStep = "StartPage loaded";
        private static int started;
        internal const int WatchSeconds = 90, StallMs = 500;
        // Step 26.2: after a page switch the interface thread is watched for a few seconds too, for shorter waits.
        internal const int SwitchSeconds = 10, SwitchStallMs = 30;
        private static bool watching; private static long watchUntil, switchUntil, inputUntil; // interface thread only

        public static void WatchSwitch(Dispatcher dispatcher)
        {
            if (started == 0 || dispatcher?.CheckAccess() != true || LandingPageExtension.Instance?.SettingsViewModel?.Settings?.EnableDashboardDiagnostics != true) return;
            switchUntil = clock.ElapsedMilliseconds + SwitchSeconds * 1000L;
            watchUntil = Math.Max(watchUntil,switchUntil);
            WatchOperations(dispatcher);
        }

        // While the mouse moves or a menu is used, and shortly after (InteractionTrace).
        internal static void WatchInput(Dispatcher dispatcher)
        {
            if (started == 0 || dispatcher?.CheckAccess() != true) return;
            inputUntil = clock.ElapsedMilliseconds + 1500;
            watchUntil = Math.Max(watchUntil,inputUntil);
            WatchOperations(dispatcher);
        }

        public static long ElapsedMs => clock.ElapsedMilliseconds;
        public static string LastStep => lastStep;

        public static void Start(Dispatcher dispatcher)
        {
            if (dispatcher == null || Interlocked.Exchange(ref started,1) == 1) return;
            clock.Start();
            if (LandingPageExtension.Instance?.SettingsViewModel?.Settings?.EnableDashboardDiagnostics != true) return;
            Record("StartPage loaded");
            watchUntil = WatchSeconds * 1000L;
            WatchOperations(dispatcher);
            var watcher = new Thread(() => Watch(dispatcher)) { IsBackground = true, Name = "StartPage startup trace", Priority = ThreadPriority.BelowNormal };
            watcher.Start();
        }

        // Records a step of the startup (first view open, dashboard initialized...).
        public static void Step(string name)
        {
            if (started == 0 || clock.ElapsedMilliseconds > WatchSeconds * 1000L) return;
            lastStep = name;
            Record(name);
        }

        private static void Record(string message, string about = "Startup timing")
        {
            try { ExtensionDiagnostics.Record(LandingPageExtension.Instance,$"{about}: {message} at {clock.ElapsedMilliseconds} ms."); }
            catch (Exception) { }
        }

        // Names every piece of work that held the UI thread for StallMs or more (also other extensions' and Playnite's own).
        // Nested work (a dialog, a synchronous wait) is reported on its own, before the work that contains it.
        private static void WatchOperations(Dispatcher dispatcher)
        {
            if (watching) return;
            watching = true;
            var name = typeof(DispatcherOperation).GetProperty("Name",System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var running = new System.Collections.Generic.Stack<System.Collections.Generic.KeyValuePair<DispatcherOperation,long>>();
            var hooks = dispatcher.Hooks;
            DispatcherHookEventHandler begin = (s,e) => running.Push(new System.Collections.Generic.KeyValuePair<DispatcherOperation,long>(e.Operation,clock.ElapsedMilliseconds));
            DispatcherHookEventHandler end = null;
            end = (s,e) =>
            {
                while (running.Count > 0)
                {
                    var item = running.Pop();
                    if (!ReferenceEquals(item.Key,e.Operation)) continue;
                    var took = clock.ElapsedMilliseconds - item.Value;
                    var inSwitch = item.Value <= switchUntil && switchUntil > 0;
                    var inInput = !inSwitch && item.Value <= inputUntil && inputUntil > 0;
                    if (took >= (inSwitch || inInput ? SwitchStallMs : StallMs))
                    {
                        string text; try { text = TimerName(e.Operation) ?? name?.GetValue(e.Operation) as string; } catch (Exception) { text = null; }
                        Record($"UI work '{text ?? "unknown"}' ({e.Operation.Priority}) took {took} ms from {item.Value} ms",inSwitch ? "Page switch timing" : inInput ? "Mouse timing" : "Startup timing");
                    }
                    break;
                }
                if (clock.ElapsedMilliseconds <= watchUntil || running.Count > 0) return;
                watching = false;
                hooks.OperationStarted -= begin; hooks.OperationCompleted -= end;
            };
            hooks.OperationStarted += begin; hooks.OperationCompleted += end;
        }

        // Which timer it was: WPF only calls it DispatcherTimer.FireTick.
        internal static string TimerName(DispatcherOperation operation)
        {
            const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var timer = (typeof(DispatcherOperation).GetField("_method",hidden)?.GetValue(operation) as Delegate)?.Target as DispatcherTimer;
            var tick = timer == null ? null : (typeof(DispatcherTimer).GetField("Tick",hidden)?.GetValue(timer) as Delegate)?.Method;
            return tick == null ? null : $"timer {tick.DeclaringType?.FullName}.{tick.Name}";
        }

        private static void Watch(Dispatcher dispatcher)
        {
            try
            {
                while (clock.ElapsedMilliseconds < WatchSeconds * 1000L && !dispatcher.HasShutdownStarted)
                {
                    var before = lastStep; var sent = clock.ElapsedMilliseconds;
                    var ping = dispatcher.BeginInvoke(DispatcherPriority.Send,new Action(() => { }));
                    ping.Wait(TimeSpan.FromSeconds(60));
                    var blocked = clock.ElapsedMilliseconds - sent;
                    if (blocked >= StallMs)
                        Record($"Playnite's UI thread was busy for {blocked} ms from {sent} ms (step before: {before}; after: {lastStep})");
                    Thread.Sleep(100);
                }
            }
            catch (Exception) { }
        }
    }
}
