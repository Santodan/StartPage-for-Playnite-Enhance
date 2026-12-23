using System;
using System.Collections.Generic;
using System.Linq;
using Playnite.SDK.Models;

namespace LandingPage.Settings
{
    // Step 25.3 follow-up: include/exclude lists like a shelf's Filters page, for the Similar games list and the global game filter.
    // A game must match every list that has entries (any entry within a list); exclusions always win.
    // Guid.Empty stands for "no value" (for example games without a source).
    public sealed class GameListFilter : ObservableObjectExt
    {
        public static readonly string[] Lists = { "Platforms", "Genres", "Categories", "Tags", "Features", "CompletionStatus", "Sources" };
        private Dictionary<string, HashSet<Guid>> include = NewLists(), exclude = NewLists();
        private static Dictionary<string, HashSet<Guid>> NewLists() => Lists.ToDictionary(name => name, name => new HashSet<Guid>());
        private static Dictionary<string, HashSet<Guid>> Normalize(Dictionary<string, HashSet<Guid>> value)
        {
            var lists = NewLists();
            if (value != null) foreach (var pair in value) if (pair.Value != null && lists.ContainsKey(pair.Key)) lists[pair.Key] = new HashSet<Guid>(pair.Value);
            return lists;
        }
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public Dictionary<string, HashSet<Guid>> Include { get => include; set { include = Normalize(value); Changed(); } }
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public Dictionary<string, HashSet<Guid>> Exclude { get => exclude; set { exclude = Normalize(value); Changed(); } }
        private bool favoritesOnly;
        public bool FavoritesOnly { get => favoritesOnly; set { favoritesOnly = value; Changed(); } }

        public HashSet<Guid> Get(string list, bool excluded) => (excluded ? exclude : include).TryGetValue(list, out var set) ? set : new HashSet<Guid>();
        public void Set(string list, bool excluded, Guid id, bool on)
        {
            var lists = excluded ? exclude : include;
            if (!lists.TryGetValue(list, out var set)) return;
            if (on ? set.Add(id) : set.Remove(id)) Changed();
        }
        public GameListFilter Copy() => new GameListFilter { Include = include, Exclude = exclude, FavoritesOnly = favoritesOnly };
        public void Clear() { include = NewLists(); exclude = NewLists(); favoritesOnly = false; Changed(); }
        [Newtonsoft.Json.JsonIgnore]
        public bool IsEmpty => !favoritesOnly && include.Values.All(set => set.Count == 0) && exclude.Values.All(set => set.Count == 0);
        // Changes whenever a list changes; part of the cache key of the similar games.
        [Newtonsoft.Json.JsonIgnore]
        public string Signature => favoritesOnly + ";" + string.Join(";", Lists.Select(name => name + "+" + string.Join(",", include[name].OrderBy(id => id)) + "-" + string.Join(",", exclude[name].OrderBy(id => id))));
        private void Changed() => NotifyPropertyChanged(nameof(Signature), null, null);

        private static IEnumerable<Guid> Values(Game game, string list)
        {
            List<Guid> ids;
            switch (list)
            {
                case "Platforms": ids = game.PlatformIds; break;
                case "Genres": ids = game.GenreIds; break;
                case "Categories": ids = game.CategoryIds; break;
                case "Tags": ids = game.TagIds; break;
                case "Features": ids = game.FeatureIds; break;
                case "CompletionStatus": return game.CompletionStatusId == Guid.Empty ? new[] { Guid.Empty } : new[] { game.CompletionStatusId };
                case "Sources": return game.SourceId == Guid.Empty ? new[] { Guid.Empty } : new[] { game.SourceId };
                default: return Enumerable.Empty<Guid>();
            }
            return ids == null || ids.Count == 0 ? new[] { Guid.Empty } : (IEnumerable<Guid>)ids;
        }
        public bool Matches(Game game)
        {
            if (game == null) return false;
            if (favoritesOnly && !game.Favorite) return false;
            foreach (var list in Lists)
            {
                if (exclude[list].Count == 0 && include[list].Count == 0) continue;
                var values = Values(game, list).ToList();
                if (exclude[list].Count > 0 && values.Any(exclude[list].Contains)) return false;
                if (include[list].Count > 0 && !values.Any(include[list].Contains)) return false;
            }
            return true;
        }
    }
}
