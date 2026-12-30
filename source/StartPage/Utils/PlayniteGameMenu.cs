using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using LandingPage.Views;
using Playnite.SDK.Models;

namespace LandingPage.Utils
{
    // A widget that shows one game.
    internal interface IShowsGame { Game Game { get; } }

    // Step 25.18 (owner request): right-clicking a game in a widget opens the menu Playnite's library shows for it, with the items
    // other extensions add. The SDK has no call for it, so Playnite's own GameMenu control is created by reflection; when a
    // Playnite version has no such control, the caller keeps StartPage's menu.
    internal static class PlayniteGameMenu
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private static bool warned;

        // Test hook: creates the (closed) menu of a game, or null when it is not available.
        public static Func<Game, ContextMenu> Factory = Create;

        public static bool Enabled => LandingPageExtension.Instance?.Settings?.UsePlayniteGameMenu == true;

        // The opened menu, or null when Playnite's menu is not available.
        public static ContextMenu Open(Game game, FrameworkElement target, PlacementMode placement)
        {
            if (game == null) return null;
            try
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                var menu = Factory?.Invoke(game); var created = watch.ElapsedMilliseconds;
                if (menu == null) return null;
                menu.PlacementTarget = target; menu.Placement = placement;
                menu.IsOpen = true;
                // Opening it lets Playnite and the other extensions add their entries.
                ExtensionDiagnostics.Record(LandingPageExtension.Instance, $"Menu timing: Playnite's game menu created in {created} ms, opened in {watch.ElapsedMilliseconds - created} ms.");
                return menu;
            }
            catch (Exception ex)
            {
                if (!warned) LandingPageExtension.logger?.Warn(ex, "Playnite's game menu could not be opened; StartPage's menu is used.");
                warned = true;
                return null;
            }
        }

        private static ContextMenu Create(Game game)
        {
            var desktop = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(assembly => assembly.GetName().Name == "Playnite.DesktopApp");
            var type = desktop?.GetType("Playnite.DesktopApp.Controls.GameMenu");
            var application = desktop?.GetType("Playnite.DesktopApp.DesktopApplication")?.GetProperty("Current", Members | BindingFlags.DeclaredOnly)?.GetValue(null);
            var model = Value(application, "MainModel");
            if (type == null || model == null) return null;
            var entry = Entry(model, game);
            if (entry == null || !(Activator.CreateInstance(type) is ContextMenu menu)) return null;
            menu.DataContext = entry;
            type.GetProperty("ShowStartSection")?.SetValue(menu, true);
            return menu;
        }

        // The library's own item of the game; a new one when the library's filter hides it.
        private static object Entry(object model, Game game)
        {
            if (Value(Value(model, "GamesView"), "Items") is IEnumerable items)
            {
                PropertyInfo property = null;
                foreach (var item in items)
                {
                    if (item == null) continue;
                    property = property ?? item.GetType().GetProperty("Game");
                    if ((property?.GetValue(item) as Game)?.Id == game.Id) return item;
                }
            }
            var type = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(assembly => assembly.GetName().Name == "Playnite")?.GetType("Playnite.GamesCollectionViewEntry");
            var constructor = type?.GetConstructors().FirstOrDefault(item => item.GetParameters().Length >= 3);
            if (constructor == null) return null;
            var settings = Value(model, "AppSettings");
            return constructor.Invoke(constructor.GetParameters().Select((parameter, index) => index == 0 ? game
                : parameter.ParameterType.IsInstanceOfType(settings) ? settings
                : parameter.ParameterType.IsValueType ? Activator.CreateInstance(parameter.ParameterType) : null).ToArray());
        }

        private static object Value(object source, string property) => source?.GetType().GetProperty(property, Members)?.GetValue(source);

        // The game shown where the mouse is: a cover, a list row, an achievement of a game, or a widget that shows one game.
        public static Game GameAt(DependencyObject source, DependencyObject root)
        {
            object last = null;
            for (var node = source; node != null && node != root; node = Parent(node))
            {
                if (node is GridNodeView) return null;
                if (!(node is FrameworkElement element)) continue;
                if (Library(Shown(element, source)) is Game shown) return shown;
                var data = element.DataContext;
                if (data == null || ReferenceEquals(data, last)) continue;
                last = data;
                if (Library(FromData(data)) is Game game) return game;
            }
            return null;
        }

        private static Game Shown(FrameworkElement element, DependencyObject source)
        {
            switch (element)
            {
                case FeaturedGameView featured: return featured.FeaturedGame;
                case RandomGameView random: return random.Current;
                case IShowsGame widget: return widget.Game;
                case ExtensionElementView extension: return extension.Game;
                // Only the text and buttons: the artwork can fill the whole page, which needs its own menu.
                case LauncherView launcher: return launcher.IsGameText(source) ? launcher.CurrentGame : null;
                default: return null;
            }
        }

        private static object FromData(object data)
        {
            if (data is CollectionViewGroup group) data = group.Name;
            if (data == null || data is string) return null;
            if (data is Game) return data;
            foreach (var name in new[] { "Game", "GameId", "GameInfo" })
            {
                var type = data.GetType();
                var value = type.GetProperty(name)?.GetValue(data) ?? type.GetField(name)?.GetValue(data);
                if (value is Game || (value is Guid id && id != Guid.Empty)) return value;
                if (name == "GameInfo" && value?.GetType().GetProperty("GameId")?.GetValue(value) is Guid parent && parent != Guid.Empty) return parent;
            }
            return null;
        }

        // Only games of the library: not the empty places of a shelf.
        private static Game Library(object value)
        {
            var id = (value as Game)?.Id ?? (value is Guid guid ? guid : Guid.Empty);
            return id == Guid.Empty ? null : LandingPageExtension.Instance?.PlayniteApi?.Database?.Games?.Get(id);
        }

        private static DependencyObject Parent(DependencyObject node)
            => (node is Visual || node is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(node) : null) ?? LogicalTreeHelper.GetParent(node);
    }
}
