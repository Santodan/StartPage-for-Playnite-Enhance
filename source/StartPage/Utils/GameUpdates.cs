using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Playnite.SDK;
using Playnite.SDK.Models;

namespace LandingPage.Utils
{
    // Step 25.18: starting, installing or stopping a game updates it several times without changing anything a list of
    // games is made of. Those updates must not search the whole library again.
    // Step 26.2: a widget names the fields it uses and ignores every other change.
    public static class GameUpdates
    {
        private static readonly HashSet<GameField> stateFields = new HashSet<GameField>
        { GameField.IsRunning, GameField.IsLaunching, GameField.IsInstalling, GameField.IsUninstalling };

        // What a game belongs to: the choices of the game filter widget.
        public static readonly IReadOnlyList<GameField> GroupFields = new[]
        {
            GameField.PlatformIds, GameField.Platforms, GameField.SourceId, GameField.Source, GameField.GenreIds, GameField.Genres, GameField.CategoryIds, GameField.Categories,
            GameField.TagIds, GameField.Tags, GameField.FeatureIds, GameField.Features, GameField.CompletionStatusId, GameField.CompletionStatus
        };
        public static readonly IReadOnlyList<GameField> FilterWidgetFields = GroupFields.Concat(new[]
        { GameField.Name, GameField.IsInstalled, GameField.InstallationStatus, GameField.Favorite, GameField.PlayCount }).ToArray();
        public static readonly IReadOnlyList<GameField> LibraryListFields = new[]
        {
            GameField.Name, GameField.SortingName, GameField.Favorite, GameField.Hidden, GameField.IsInstalled, GameField.InstallationStatus, GameField.LastActivity,
            GameField.Playtime, GameField.Added, GameField.SourceId, GameField.Source, GameField.PlatformIds, GameField.Platforms, GameField.Icon
        };
        public static readonly IReadOnlyList<GameField> StatisticsFields = GroupFields.Concat(new[]
        {
            GameField.Name, GameField.PluginId, GameField.Favorite, GameField.PlayCount, GameField.CoverImage, GameField.BackgroundImage, GameField.Icon,
            GameField.Description, GameField.ReleaseDate, GameField.ReleaseYear, GameField.Added, GameField.DeveloperIds, GameField.Developers, GameField.PublisherIds,
            GameField.Publishers, GameField.Hidden, GameField.IsInstalled, GameField.InstallationStatus, GameField.Playtime, GameField.LastActivity
        }).ToArray();

        // Everything a shelf can filter, sort or group by.
        public static readonly IReadOnlyList<GameField> ShelfFields = System.Enum.GetValues(typeof(GameField)).Cast<GameField>().Except(stateFields).Except(new[]
        {
            GameField.Description, GameField.Notes, GameField.Links, GameField.Manual, GameField.PreScript, GameField.PostScript, GameField.GameStartedScript,
            GameField.UseGlobalPreScript, GameField.UseGlobalPostScript, GameField.UseGlobalGameStartedScript, GameField.LastSizeScanDate, GameField.EnableSystemHdr
        }).ToArray();

        // Every widget hears about the same update; the games are compared once.
        private sealed class Changes { public HashSet<GameField> Fields; }
        private static readonly ConditionalWeakTable<ItemUpdatedEventArgs<Game>, Changes> compared = new ConditionalWeakTable<ItemUpdatedEventArgs<Game>, Changes>();

        // The changed fields, or null when they cannot be known (then everything may have changed).
        public static IEnumerable<GameField> Fields(ItemUpdatedEventArgs<Game> args) => args == null ? null : compared.GetValue(args, Compare).Fields;
        private static Changes Compare(ItemUpdatedEventArgs<Game> args)
        {
            var result = new Changes();
            if (args.UpdatedItems == null) return result;
            var fields = new HashSet<GameField>();
            foreach (var update in args.UpdatedItems)
            {
                var changed = Differences(update);
                if (changed == null) return result;
                fields.UnionWith(changed);
            }
            result.Fields = fields;
            return result;
        }
        private static ICollection<GameField> Differences(ItemUpdateEvent<Game> update)
        {
            if (update?.OldData == null || update.NewData == null || ReferenceEquals(update.OldData, update.NewData)) return null;
            var changed = update.OldData.GetDifferences(update.NewData);
            return changed == null || changed.Count == 0 ? null : changed;
        }

        public static bool ChangesLists(ItemUpdateEvent<Game> update) => Differences(update)?.Any(field => !stateFields.Contains(field)) ?? true;
        public static bool ChangesLists(ItemUpdatedEventArgs<Game> args) => Fields(args)?.Any(field => !stateFields.Contains(field)) ?? true;
        public static bool Affects(ItemUpdatedEventArgs<Game> args, IEnumerable<GameField> fields) => Fields(args)?.Any(fields.Contains) ?? true;
        public static bool Contains(ItemUpdatedEventArgs<Game> args, Game game) => game != null && args?.UpdatedItems?.Any(item => item.NewData?.Id == game.Id) == true;
    }
}
