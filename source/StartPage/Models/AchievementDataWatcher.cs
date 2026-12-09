using System;
using System.IO;
using System.Threading;

namespace LandingPage.Models
{
    /// <summary>
    /// Step 25.5: one watcher for the achievement extensions' data, shared by every widget. It watches the Playnite Achievements
    /// cache (achievement_cache.db and its -wal/-shm files: the cache runs in WAL mode, so most writes only touch the -wal file)
    /// and SuccessStory's per-game JSON folder. Changes are debounced, the StartPage achievement caches are cleared and
    /// <see cref="Changed"/> is raised on a worker thread, so widgets refresh as soon as the extension writes instead of polling.
    /// </summary>
    /// <summary>Why the widgets are told to refresh: the extension wrote its data, or a game was closed.</summary>
    internal sealed class AchievementDataChangedEventArgs : EventArgs
    {
        internal AchievementDataChangedEventArgs(bool gameClosed) { GameClosed = gameClosed; }
        public bool GameClosed { get; }
    }

    internal static class AchievementDataWatcher
    {
        /// <summary>After a game closes: refresh soon, and once more later for extensions that save after a delay.</summary>
        internal static int[] GameClosedDelaysMs = { 3000, 20000 };
        private const string SuccessStoryFolder = "cebe6d32-8c46-4459-b993-5a5189d60788";
        private static readonly object gate = new object();
        private static FileSystemWatcher databaseWatcher, successStoryWatcher;
        private static Timer debounce;
        private static string watchedRoot;
        private static EventHandler changed;
        internal static int DebounceMs = 1500;
        /// <summary>How many times subscribers were told about a change (diagnostics and tests).</summary>
        internal static int RaisedCount;

        /// <summary>Raised (on a worker thread) after the achievement data changed and the caches were cleared.</summary>
        internal static event EventHandler Changed
        {
            add { lock (gate) { changed += value; Start(); } }
            remove { lock (gate) { changed -= value; } }
        }

        /// <summary>True when at least one source is being watched, so polling can be infrequent.</summary>
        internal static bool IsWatching { get { lock (gate) return databaseWatcher != null || successStoryWatcher != null; } }

        private static void Start()
        {
            try {
                var root = LandingPageExtension.Instance?.PlayniteApi?.Paths?.ExtensionsDataPath;
                if (string.IsNullOrEmpty(root) || root == watchedRoot && (databaseWatcher != null || successStoryWatcher != null)) return;
                Stop(); watchedRoot = root;
                debounce = debounce ?? new Timer(_ => Raise(), null, Timeout.Infinite, Timeout.Infinite);
                var database = PlayniteAchievementsProvider.FindAchievementCachePath(root);
                var databaseFolder = string.IsNullOrEmpty(database) ? null : Path.GetDirectoryName(database);
                if (!string.IsNullOrEmpty(databaseFolder) && Directory.Exists(databaseFolder))
                    databaseWatcher = Watch(databaseFolder, Path.GetFileName(database) + "*");
                var successStory = Path.Combine(root, SuccessStoryFolder, "SuccessStory");
                if (Directory.Exists(successStory)) successStoryWatcher = Watch(successStory, "*.json");
            } catch (Exception ex) { LandingPageExtension.logger?.Debug(ex, "Unable to watch achievement data; widgets keep polling."); }
        }

        private static FileSystemWatcher Watch(string folder, string filter)
        {
            var watcher = new FileSystemWatcher(folder, filter) { NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName };
            watcher.Changed += OnFileEvent; watcher.Created += OnFileEvent; watcher.Renamed += OnFileEvent; watcher.Deleted += OnFileEvent;
            watcher.EnableRaisingEvents = true;
            return watcher;
        }

        private static void OnFileEvent(object sender, FileSystemEventArgs e) => Signal();

        /// <summary>Restarts the debounce: the change is reported once the files have been quiet for <see cref="DebounceMs"/>.</summary>
        internal static void Signal() { lock (gate) debounce?.Change(DebounceMs, Timeout.Infinite); }

        /// <summary>A game was closed: the widgets refresh after each of <see cref="GameClosedDelaysMs"/>.</summary>
        internal static void NotifyGameStopped()
        {
            foreach (var delay in GameClosedDelaysMs) {
                Timer timer = null;
                timer = new Timer(_ => { try { Raise(true); } finally { timer?.Dispose(); } }, null, Math.Max(0, delay), Timeout.Infinite);
            }
        }

        private static void Raise() => Raise(false);
        private static void Raise(bool gameClosed)
        {
            EventHandler handlers;
            lock (gate) handlers = changed;
            ShelfAchievements.Invalidate();
            GameAchievementList.Invalidate();
            Interlocked.Increment(ref RaisedCount);
            if (handlers == null) return;
            foreach (EventHandler handler in handlers.GetInvocationList()) {
                try { handler(null, new AchievementDataChangedEventArgs(gameClosed)); }
                catch (Exception ex) { LandingPageExtension.logger?.Debug(ex, "Achievement data change handler failed."); }
            }
        }

        private static void Stop()
        {
            foreach (var watcher in new[] { databaseWatcher, successStoryWatcher }) {
                if (watcher == null) continue;
                watcher.EnableRaisingEvents = false; watcher.Changed -= OnFileEvent; watcher.Created -= OnFileEvent; watcher.Renamed -= OnFileEvent; watcher.Deleted -= OnFileEvent;
                watcher.Dispose();
            }
            databaseWatcher = successStoryWatcher = null;
        }

        /// <summary>For tests: report a change now (clears the caches and notifies the widgets).</summary>
        internal static void RaiseNow() => Raise();
    }
}
