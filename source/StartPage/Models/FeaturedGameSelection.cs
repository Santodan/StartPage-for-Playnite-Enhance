using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using LandingPage.Settings;
using Playnite.SDK.Models;

namespace LandingPage.Models
{
    public static class FeaturedGameSelection
    {
        private static readonly Random random = new Random();
        public static Game Select(IEnumerable<Game> library, FeaturedGameSettings settings, Guid? currentId = null, bool shuffle = false, Guid? selectedId = null, Guid? hoveredId = null)
        {
            if (settings.Source == FeaturedGameSource.Pinned) return library.FirstOrDefault(game => game.Id == settings.PinnedGameId);
            var candidates = library.Where(game => (settings.IncludeHidden || !game.Hidden) && (!settings.InstalledOnly || game.IsInstalled));
            var source = settings.EffectiveSource;
            if (source == FeaturedGameSource.HoveredGame) return candidates.FirstOrDefault(game => game.Id == hoveredId);
            if (source == FeaturedGameSource.HoveredOrSelectedGame) return candidates.FirstOrDefault(game => game.Id == hoveredId) ?? candidates.FirstOrDefault(game => game.Id == selectedId);
            if (source == FeaturedGameSource.SelectedGame) return candidates.FirstOrDefault(game => game.Id == selectedId);
            if (settings.FavoritesOnly) candidates = candidates.Where(game => game.Favorite);
            if (settings.IsSortedSource)
            {
                // Step 25.3: pick among the first N games; Another game / rotation moves to the next one.
                var top = Sorted(candidates, settings).Take(Math.Max(1, settings.CandidateCount)).ToList();
                if (top.Count == 0) return null;
                var index = currentId.HasValue ? top.FindIndex(game => game.Id == currentId) : -1;
                if (shuffle) return top[(index + 1) % top.Count];
                return index >= 0 ? top[index] : top[0];
            }
            if (settings.Source == FeaturedGameSource.RandomFavorite) candidates = candidates.Where(game => game.Favorite);
            if (settings.Source == FeaturedGameSource.RandomUnplayed) candidates = candidates.Where(game => game.Playtime == 0 && !game.LastActivity.HasValue);
            var games = candidates.ToList();
            if (!shuffle && currentId.HasValue && games.FirstOrDefault(game => game.Id == currentId) is Game existing) return existing;
            if (shuffle && games.Count > 1) games.RemoveAll(game => game.Id == currentId);
            lock (random) return games.Count == 0 ? null : games[random.Next(games.Count)];
        }
        public static IEnumerable<Game> Sorted(IEnumerable<Game> candidates, FeaturedGameSettings settings)
        {
            switch (settings.Source)
            {
                case FeaturedGameSource.LastPlayed: return candidates.Where(game => game.LastActivity.HasValue).OrderByDescending(game => game.LastActivity).ThenBy(game => game.Name);
                case FeaturedGameSource.LastAdded: return candidates.OrderByDescending(game => game.Added).ThenBy(game => game.Name);
                case FeaturedGameSource.MostPlayed: return candidates.Where(game => game.Playtime > 0).OrderByDescending(game => game.Playtime).ThenBy(game => game.Name);
                case FeaturedGameSource.RecentlyUpdated: return candidates.Where(game => game.Modified.HasValue).OrderByDescending(game => game.Modified).ThenBy(game => game.Name);
                case FeaturedGameSource.TopRated:
                    Func<Game,int?> score = settings.TopRatedScore == ShelfScoreField.Critic ? (Func<Game,int?>)(game => game.CriticScore)
                        : settings.TopRatedScore == ShelfScoreField.Community ? (Func<Game,int?>)(game => game.CommunityScore) : game => game.UserScore;
                    return candidates.Where(game => score(game).HasValue).OrderByDescending(game => score(game)).ThenBy(game => game.Name);
                default: return Enumerable.Empty<Game>();
            }
        }
        public static string Description(string html, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(html)) return string.Empty;
            var text = Regex.Replace(html, "<[^>]*>", " ", RegexOptions.Singleline, TimeSpan.FromMilliseconds(100));
            text = Regex.Replace(WebUtility.HtmlDecode(text), @"\s+", " ").Trim();
            return maxLength <= 0 || text.Length <= maxLength ? text : text.Substring(0, maxLength).TrimEnd() + "\u2026";
        }
    }
}
