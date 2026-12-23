using System;
using System.Windows;
using System.Windows.Controls;
using LandingPage.Models.Layout;
using LandingPage.Settings;

namespace LandingPage.Models
{
    // The one test dashboard, rebuilt for every roadmap step (now 25.18: performance and stability).
    public static partial class DashboardStarterTemplates
    {
        public const string TestStarterKey = "test-step";

        private static void BuildTest(LandingPageSettings settings, Guid pluginId, DashboardStarterTemplate result)
        {
            result.Name = "Test: step 25.18 performance and stability";
            result.Description = "Two full pages to judge speed: opening the dashboard, switching pages, Edit Mode, editors and the use of the processor at rest.";
            result.Notes = "Follow the checklist, best with your own library and Task Manager open.";
            result.RetiredKeys = new[] { "test-utility", "test-backgrounds" };
            result.RetiredPages = new[] { "Step 25.6 widgets", "Step 25.6 new widgets", "Step 25.6 trailer",
                "Step 25.7 playlist and motion", "Step 25.7 schedule and window", "Step 25.7 Material You and toolbar",
                "Step 25.8 random transition", "Step 25.8 sequence intro", "Step 25.9 game launch", "Step 25.10 extensions",
                "Step 25.11 sidebar and top bar", "Step 25.12 game details popup", "Step 25.14 shelf and checklist", "Step 25.14 list and grid",
                "Step 25.17 moved settings", "Step 25.17 looks" };

            GridNode panel(string id, string title) { var node = Widget(id, pluginId); Decorate(node, title); return node; }
            var notes = panel("NotesWidget", "Performance checklist");
            foreach (var step in new[] {
                "Restart Playnite: the widgets appear one after another and Playnite reacts to the mouse in between.",
                "Switch between the two pages ten times (Ctrl+Page Up/Down): the second visit is faster and nothing is missing.",
                "Turn on Edit Mode: every panel has its menu, buttons and drop zones. Move a widget, undo, leave Edit Mode.",
                "Open the settings of Featured game and of Game: Details: they open at once, with every tab filled.",
                "Start and stop a game: the shelf does not flicker, and the background and blur are the same afterwards.",
                "Edit a game (favorite, tag, cover) in the library: the shelf, list and statistics follow within a second.",
                "Leave the dashboard open without touching it for a minute: Task Manager shows Playnite near 0 %.",
                "Right-click a game in the shelf and in the library list: Playnite's own game menu opens. With Shift: StartPage's menu.",
                "Click a game in the library list, point at one in the shelf, then move to Game: Details: it stays on the shelf's game until you click another.",
                "Minimize Playnite for a minute and bring it back: colors, music, background and clock are right.",
                "Close Playnite and open the StartPage data folder: config.json is much smaller and has a config.json.bak beside it." }) notes.ViewProperties.NotesSettings.Add(step);

            AddPage(settings, "Step 25.18 full page", Stack(Orientation.Vertical, Toolbar(pluginId),
                Split(Orientation.Horizontal, 1,
                    Weight(notes, 1.2),
                    Weight(Stack(Orientation.Vertical, Weight(GameWidget(pluginId, "FeaturedGame", "Featured game", FeaturedGameSource.HoveredOrSelectedGame), 1.4), Weight(LauncherShelves(settings, pluginId, "", LauncherRule("Recently played", SortingField.LastActivity, 16, ShelfDisplayStyle.CoverRow)), 1)), 1.6),
                    Weight(Stack(Orientation.Vertical, Weight(panel("DigitalClock", ""), .6), Weight(panel("LibraryStatistics", "Statistics"), 1), Weight(panel("MusicNowPlaying", "Music"), .7)), 1))));
            AddPage(settings, "Step 25.18 second page", Stack(Orientation.Vertical, Toolbar(pluginId),
                Split(Orientation.Horizontal, 1,
                    Weight(panel("GameLibraryList", "Library"), 1),
                    Weight(Stack(Orientation.Vertical, Weight(panel("LibraryChart", "Chart"), 1), Weight(panel("RandomGame", "Random game"), 1)), 1),
                    Weight(Stack(Orientation.Vertical, Weight(GameWidget(pluginId, "GameDetailDetails", "Game: Details", FeaturedGameSource.HoveredOrSelectedGame), 1.4), Weight(LauncherShelves(settings, pluginId, "", LauncherRule("Recently played", SortingField.LastActivity, 16, ShelfDisplayStyle.CoverRow)), 1)), 1))));
            ApplyStarterTheme(settings, DashboardThemes.Glass());
        }
    }
}
