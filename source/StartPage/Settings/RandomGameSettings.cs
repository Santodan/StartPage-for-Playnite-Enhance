using System;
using System.Collections.Generic;
using System.Linq;
using LandingPage.Models;
using Playnite.SDK.Models;

namespace LandingPage.Settings
{
    // Step 25.6: Random game picker ("What should I play?"). Rolls through game art and lands on a random game from the
    // library that matches the filters; Roll again and Play buttons. Settings live with the panel (ViewProperties).
    public enum RandomGameArtwork { Cover, Background, Icon }

    public sealed class RandomGameSettings : ObservableObjectExt
    {
        private bool installedOnly, neverPlayedOnly, favoritesOnly, includeHidden;
        public bool InstalledOnly { get => installedOnly; set => SetValue(ref installedOnly, value); }
        public bool NeverPlayedOnly { get => neverPlayedOnly; set => SetValue(ref neverPlayedOnly, value); }
        public bool FavoritesOnly { get => favoritesOnly; set => SetValue(ref favoritesOnly, value); }
        public bool IncludeHidden { get => includeHidden; set => SetValue(ref includeHidden, value); }
        private double maxPlaytimeHours;
        // 0 = any playtime; otherwise only games played at most this long (short games, nearly untouched ones).
        public double MaxPlaytimeHours { get => maxPlaytimeHours; set => SetValue(ref maxPlaytimeHours, Limit(value, 0, 0, 10000)); }
        private RandomGameArtwork artwork;
        public RandomGameArtwork Artwork { get => artwork; set => SetValue(ref artwork, value); }
        private bool showName = true, showDetails = true, showRollButton = true, showPlayButton = true, rollOnLoad = true, avoidRecent = true;
        public bool ShowName { get => showName; set => SetValue(ref showName, value); }
        public bool ShowDetails { get => showDetails; set => SetValue(ref showDetails, value); }
        public bool ShowRollButton { get => showRollButton; set => SetValue(ref showRollButton, value); }
        public bool ShowPlayButton { get => showPlayButton; set => SetValue(ref showPlayButton, value); }
        // A new pick each time the dashboard loads; off keeps the last pick until Roll again.
        public bool RollOnLoad { get => rollOnLoad; set => SetValue(ref rollOnLoad, value); }
        // Skip the last ten picks when the filters leave enough games.
        public bool AvoidRecent { get => avoidRecent; set => SetValue(ref avoidRecent, value); }
        private double rollSeconds = 1.2, nameSize = 22, cornerRadius = 8;
        // Length of the roll through game art (0 = straight to the pick).
        public double RollSeconds { get => rollSeconds; set => SetValue(ref rollSeconds, Limit(value, 1.2, 0, 5)); }
        public double NameSize { get => nameSize; set => SetValue(ref nameSize, Limit(value, 22, 8, 72)); }
        public double CornerRadius { get => cornerRadius; set => SetValue(ref cornerRadius, Limit(value, 8, 0, 100)); }
        private string rollText = "Roll again", playText = "Play";
        public string RollText { get => rollText; set => SetValue(ref rollText, string.IsNullOrWhiteSpace(value) ? "Roll again" : value); }
        public string PlayText { get => playText; set => SetValue(ref playText, string.IsNullOrWhiteSpace(value) ? "Play" : value); }
        private GameClickAction artworkClick = GameClickAction.OpenInLibrary;
        public GameClickAction ArtworkClick { get => artworkClick; set => SetValue(ref artworkClick, value); }
        private Guid lastGameId;
        public Guid LastGameId { get => lastGameId; set => SetValue(ref lastGameId, value); }
        private List<Guid> recent = new List<Guid>();
        public List<Guid> Recent { get => recent; set => SetValue(ref recent, value ?? new List<Guid>()); }

        // The games the picker may land on.
        public IEnumerable<Game> Candidates(IEnumerable<Game> games)
        {
            foreach (var game in games ?? Enumerable.Empty<Game>())
            {
                if (game == null || (!IncludeHidden && game.Hidden)) continue;
                if (InstalledOnly && !game.IsInstalled) continue;
                if (NeverPlayedOnly && game.Playtime > 0) continue;
                if (FavoritesOnly && !game.Favorite) continue;
                if (MaxPlaytimeHours > 0 && game.Playtime > MaxPlaytimeHours * 3600) continue;
                yield return game;
            }
        }

        // A random candidate, skipping recent picks (and the current one) while others remain; remembers it.
        public Game Pick(IEnumerable<Game> games, Random random)
        {
            var list = Candidates(games).ToList();
            if (list.Count == 0) return null;
            var pool = AvoidRecent ? list.Where(game => !Recent.Contains(game.Id) && game.Id != LastGameId).ToList() : list.Where(game => game.Id != LastGameId).ToList();
            if (pool.Count == 0) pool = list.Where(game => game.Id != LastGameId).ToList();
            if (pool.Count == 0) pool = list;
            var pick = pool[(random ?? new Random()).Next(pool.Count)];
            LastGameId = pick.Id;
            var history = Recent.Where(id => id != pick.Id).ToList(); history.Insert(0, pick.Id);
            Recent = history.Take(10).ToList();
            return pick;
        }

        private static double Limit(double value, double fallback, double min, double max) => double.IsNaN(value) || double.IsInfinity(value) ? fallback : Math.Max(min, Math.Min(max, value));
    }
}
