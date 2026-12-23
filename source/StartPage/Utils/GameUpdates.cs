using System.Collections.Generic;
using System.Linq;
using Playnite.SDK;
using Playnite.SDK.Models;

namespace LandingPage.Utils
{
    // Step 25.18: starting, installing or stopping a game updates it several times without changing anything a list of
    // games is made of. Those updates must not search the whole library again.
    public static class GameUpdates
    {
        private static readonly HashSet<GameField> stateFields = new HashSet<GameField>
        { GameField.IsRunning, GameField.IsLaunching, GameField.IsInstalling, GameField.IsUninstalling };

        public static bool ChangesLists(ItemUpdateEvent<Game> update)
        {
            if (update?.OldData == null || update.NewData == null || ReferenceEquals(update.OldData, update.NewData)) return true;
            var changed = update.OldData.GetDifferences(update.NewData);
            return changed == null || changed.Count == 0 || changed.Any(field => !stateFields.Contains(field));
        }
        public static bool ChangesLists(ItemUpdatedEventArgs<Game> args) => args?.UpdatedItems == null || args.UpdatedItems.Any(ChangesLists);
        public static bool Contains(ItemUpdatedEventArgs<Game> args, Game game) => game != null && args?.UpdatedItems?.Any(item => item.NewData?.Id == game.Id) == true;
    }
}
