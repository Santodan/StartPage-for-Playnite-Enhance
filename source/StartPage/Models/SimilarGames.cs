using System;
using System.Collections.Generic;
using System.Linq;
using LandingPage.Settings;
using Playnite.SDK.Models;

namespace LandingPage.Models
{
    // Step 25.3: games that share the most series, developers, genres, tags, ... with a game.
    public static class SimilarGames
    {
        private static HashSet<Guid> Ids(List<Guid> ids) => ids == null ? new HashSet<Guid>() : new HashSet<Guid>(ids);
        private static int Shared(HashSet<Guid> source, List<Guid> ids)
        {
            if (source.Count == 0 || ids == null) return 0;
            var count = 0;
            foreach (var id in ids) if (source.Contains(id)) count++;
            return count;
        }

        // limit: how many to return (default: Number of games); per-group limits ask for more and cut each group later.
        public static List<Game> Find(Game game, IEnumerable<Game> library, FeaturedGameSettings settings, int? limit = null)
        {
            if (game == null || library == null || settings == null) return new List<Game>();
            var weights = new List<Tuple<double, HashSet<Guid>, Func<Game, List<Guid>>>>();
            void Add(bool enabled, double weight, Func<Game, List<Guid>> ids) { if (enabled) weights.Add(Tuple.Create(weight, Ids(ids(game)), ids)); }
            Add(settings.SimilarBySeries, 4, item => item.SeriesIds);
            Add(settings.SimilarByDevelopers, 3, item => item.DeveloperIds);
            Add(settings.SimilarByGenres, 2, item => item.GenreIds);
            Add(settings.SimilarByPublishers, 1.5, item => item.PublisherIds);
            Add(settings.SimilarByTags, 1, item => item.TagIds);
            Add(settings.SimilarByCategories, 1, item => item.CategoryIds);
            Add(settings.SimilarByFeatures, 0.5, item => item.FeatureIds);
            Add(settings.SimilarByPlatforms, 0.5, item => item.PlatformIds);
            weights.RemoveAll(item => item.Item2.Count == 0);
            if (weights.Count == 0) return new List<Game>();
            var filter = settings.SimilarFilter;
            var scored = new List<KeyValuePair<double, Game>>();
            foreach (var candidate in library)
            {
                if (candidate == null || candidate.Id == game.Id || (!settings.IncludeHidden && candidate.Hidden) || (settings.SimilarInstalledOnly && !candidate.IsInstalled)) continue;
                if (!filter.IsEmpty && !filter.Matches(candidate)) continue;
                double score = 0;
                foreach (var weight in weights) score += weight.Item1 * Shared(weight.Item2, weight.Item3(candidate));
                if (score > 0) scored.Add(new KeyValuePair<double, Game>(score, candidate));
            }
            var count = Math.Max(1, limit ?? settings.SimilarCount);
            var best = scored.OrderByDescending(pair => pair.Key).ThenBy(pair => pair.Value.Name, StringComparer.CurrentCultureIgnoreCase).Select(pair => pair.Value);
            if (!settings.SimilarRandomOrder) return best.Take(count).ToList();
            // Shuffle among the best matches, the same way for the same game so the row does not change on every refresh.
            var pool = best.Take(count * 3).ToList();
            var random = new Random(game.Id.GetHashCode());
            return pool.OrderBy(item => random.Next()).Take(count).ToList();
        }
    }
}
