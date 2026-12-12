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

        public static long ElapsedMs => clock.ElapsedMilliseconds;
        public static string LastStep => lastStep;

        public static void Start(Dispatcher dispatcher)
        {
            if (dispatcher == null || Interlocked.Exchange(ref started,1) == 1) return;
            clock.Start();
            if (LandingPageExtension.Instance?.SettingsViewModel?.Settings?.EnableDashboardDiagnostics != true) return;
            Record("StartPage loaded");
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

        private static void Record(string message)
        {
            try { ExtensionDiagnostics.Record(LandingPageExtension.Instance,$"Startup timing: {message} at {clock.ElapsedMilliseconds} ms."); }
            catch (Exception) { }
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
