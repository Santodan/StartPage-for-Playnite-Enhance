using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using LandingPage.Utils;
using Playnite.SDK;
using Playnite.SDK.Models;

namespace LandingPage.Models
{
    // Step 26.2 (owner request): one library for every widget. The list of games is copied once per change and filter
    // results are shared, so widgets that ask for the same games get the same answer without searching again.
    // Everything handed out is read-only: never change a returned list. Safe to call from any thread.
    public sealed class SharedLibrary : IDisposable
    {
        private sealed class Entry { public Lazy<List<Game>> Result; public long Revision, Used; }

        // Results only hold references to games: at most about 3 MB.
        internal const int MaxResults = 64, MaxResultGames = 400000;

        private readonly IPlayniteAPI api;
        private readonly object gate = new object();
        private readonly Dictionary<object, Entry> results = new Dictionary<object, Entry>();
        private readonly Dictionary<GameField, long> changedAt = new Dictionary<GameField, long>();
        private readonly List<Action> unsubscribe = new List<Action>();
        private Lazy<List<Game>> snapshot;
        private long revision, everythingChangedAt, clock;
        private int copies, queries, hits;

        // How often the library was copied, searched, and answered from memory.
        public int Copies => copies;
        public int Queries => queries;
        public int Hits => hits;
        public int ResultCount { get { lock (gate) return results.Count; } }

        public SharedLibrary(IPlayniteAPI api)
        {
            this.api = api;
            snapshot = NewSnapshot();
            var database = api.Database;
            database.Games.ItemUpdated += Updated;
            database.Games.ItemCollectionChanged += CollectionChanged;
            unsubscribe.Add(() => { database.Games.ItemUpdated -= Updated; database.Games.ItemCollectionChanged -= CollectionChanged; });
            // Shelves sort and filter by these names.
            Watch(database.Platforms); Watch(database.Sources); Watch(database.Genres); Watch(database.Categories); Watch(database.Tags);
            Watch(database.Features); Watch(database.Companies); Watch(database.CompletionStatuses); Watch(database.Series);
            Watch(database.AgeRatings); Watch(database.Regions);
        }

        // The library of the running plugin; null before Playnite's database is available.
        public static SharedLibrary Current => LandingPageExtension.Instance?.SharedLibrary;
        // The games the widgets of the dashboard may show: the game filter widgets and the global game filter are applied.
        public static IReadOnlyList<Game> Shown(bool ignoreGlobal) => Current?.ShownGames(ignoreGlobal) ?? new List<Game>();
        public static long CurrentRevision(IEnumerable<GameField> fields = null) => Current?.RevisionOf(fields) ?? 0;

        // Up to this many games a widget searches at once: handing the work to a worker would take longer than the search.
        internal const int SmallLibrary = 300;
        internal static IReadOnlyList<Game> AsList(IEnumerable<Game> games) => games as IReadOnlyList<Game> ?? games?.ToList() ?? new List<Game>();

        public IReadOnlyList<Game> Games
        {
            get
            {
                Lazy<List<Game>> current;
                lock (gate) current = snapshot;
                try { return current.Value; }
                catch
                {
                    // A failed copy is tried again by the next widget.
                    lock (gate) if (ReferenceEquals(snapshot, current)) snapshot = NewSnapshot();
                    throw;
                }
            }
        }

        public IReadOnlyList<Game> ShownGames(bool ignoreGlobal)
        {
            // The revision is read before the filters: a filter that changes meanwhile gives a result nobody asks for again.
            var filterRevision = DashboardGameFilter.Revision;
            if (DashboardGameFilter.Current == null && DashboardGameFilter.Global(ignoreGlobal) == null) return Games;
            return Query("Shown games", Tuple.Create(filterRevision, DashboardGameFilter.GlobalKey(ignoreGlobal)), null,
                games => games.Where(game => DashboardGameFilter.Matches(game, ignoreGlobal)).ToList());
        }

        // When one of these fields last changed (null: any field). Added and removed games and renamed platforms, tags and so on
        // always count.
        public long RevisionOf(IEnumerable<GameField> fields = null)
        {
            lock (gate)
            {
                if (fields == null) return revision;
                var latest = everythingChangedAt;
                foreach (var field in fields) if (changedAt.TryGetValue(field, out var at) && at > latest) latest = at;
                return latest;
            }
        }

        // The result for this key, searched at most once until one of the fields changes. Everything that decides the result has
        // to be in the key. Requests that arrive while it is being searched wait for the same result.
        public IReadOnlyList<Game> Query(string name, object key, IEnumerable<GameField> fields, Func<IReadOnlyList<Game>, List<Game>> query)
        {
            object id = Tuple.Create(name, key);
            Entry entry; bool hit;
            lock (gate)
            {
                var current = RevisionOf(fields);
                hit = results.TryGetValue(id, out entry) && entry.Revision == current;
                if (!hit) results[id] = entry = new Entry { Revision = current, Result = new Lazy<List<Game>>(() => Search(name, query)) };
                entry.Used = ++clock;
            }
            try
            {
                var found = entry.Result.Value;
                if (hit) Interlocked.Increment(ref hits); else Trim(entry);
                return found;
            }
            catch
            {
                lock (gate) if (results.TryGetValue(id, out var stored) && ReferenceEquals(stored, entry)) results.Remove(id);
                throw;
            }
        }

        // The settings that decide a result, as text; null when they cannot be read (then the result is not shared).
        internal static string Signature(object settings, Func<string, bool> uses = null)
        {
            if (settings == null) return null;
            try
            {
                var text = new System.Text.StringBuilder();
                foreach (var property in settings.GetType().GetProperties())
                {
                    if (!property.CanRead || !property.CanWrite || property.GetIndexParameters().Length > 0 || uses?.Invoke(property.Name) == false) continue;
                    var value = property.GetValue(settings);
                    text.Append(property.Name).Append('=');
                    if (value is DateTime date) text.Append(date.Ticks);
                    else if (value is string || value is ValueType) text.Append(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture));
                    else if (value != null) text.Append(Playnite.SDK.Data.Serialization.ToJson(value));
                    text.Append('\n');
                }
                return text.ToString();
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex, "Shared library: settings could not be compared."); return null; }
        }

        // Forgets everything (also used by tests, whose games change without events).
        public void Invalidate()
        {
            lock (gate) { everythingChangedAt = ++revision; changedAt.Clear(); results.Clear(); snapshot = NewSnapshot(); }
        }

        private List<Game> Search(string name, Func<IReadOnlyList<Game>, List<Game>> query)
        {
            var games = Games;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var found = query(games);
            Interlocked.Increment(ref queries);
            Log($"Shared library search: {name}, {found.Count} of {games.Count} games, {watch.Elapsed.TotalMilliseconds:F1} ms");
            return found;
        }

        private Lazy<List<Game>> NewSnapshot() => new Lazy<List<Game>>(() =>
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var games = api.Database.Games.Select(game => game).ToList(); // enumerates a copy; ToList would read the live count
            Interlocked.Increment(ref copies);
            Log($"Shared library copied: {games.Count} games, {watch.Elapsed.TotalMilliseconds:F1} ms");
            return games;
        });

        private void Log(string message)
        {
            if (!ExtensionDiagnostics.Enabled(LandingPageExtension.Instance)) return;
            var ui = Application.Current?.Dispatcher?.CheckAccess() == true;
            ExtensionDiagnostics.Record(LandingPageExtension.Instance, $"{message}, {(ui ? "interface thread" : "worker")} (copies={copies}, searches={queries}, reused={hits}).");
        }

        private void Trim(Entry keep)
        {
            lock (gate)
            {
                var games = results.Values.Sum(Weight);
                if (results.Count <= MaxResults && games <= MaxResultGames) return;
                foreach (var pair in results.OrderBy(item => item.Value.Used).ToList())
                {
                    if (results.Count <= MaxResults && games <= MaxResultGames) return;
                    if (ReferenceEquals(pair.Value, keep) || !pair.Value.Result.IsValueCreated) continue;
                    games -= Weight(pair.Value); results.Remove(pair.Key);
                }
            }
        }
        private static int Weight(Entry entry) => entry.Result.IsValueCreated ? entry.Result.Value.Count : 0;

        private void Updated(object sender, ItemUpdatedEventArgs<Game> args)
        {
            if (!GameUpdates.ChangesLists(args)) return;
            var fields = GameUpdates.Fields(args);
            lock (gate)
            {
                ++revision;
                if (fields == null) everythingChangedAt = revision; else foreach (var field in fields) changedAt[field] = revision;
                snapshot = NewSnapshot();
            }
        }
        private void CollectionChanged(object sender, ItemCollectionChangedEventArgs<Game> args)
        {
            if (args.AddedItems.Count + args.RemovedItems.Count > 0) Invalidate();
        }

        private void Watch<T>(IItemCollection<T> names) where T : DatabaseObject
        {
            if (names == null) return;
            EventHandler<ItemUpdatedEventArgs<T>> updated = (sender, args) => NamesChanged();
            EventHandler<ItemCollectionChangedEventArgs<T>> changed = (sender, args) => NamesChanged();
            names.ItemUpdated += updated; names.ItemCollectionChanged += changed;
            unsubscribe.Add(() => { names.ItemUpdated -= updated; names.ItemCollectionChanged -= changed; });
        }
        private void NamesChanged() { lock (gate) everythingChangedAt = ++revision; }

        public void Dispose()
        {
            foreach (var action in unsubscribe) action();
            unsubscribe.Clear();
            Invalidate();
        }
    }
}
