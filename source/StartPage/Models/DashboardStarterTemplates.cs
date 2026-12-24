using LandingPage.Utils;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using LandingPage.Models.Layout;
using LandingPage.Settings;

namespace LandingPage.Models
{
    public class DashboardStarterTemplate : ObservableObjectExt
    {
        public string Key { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Notes { get; set; }
        public DashboardProfile Profile { get; set; }
        // Layout cards share the same source templates. Keep the gallery snapshot
        // intact when narrowing the preview and commands to one of its pages.
        private int pageChoice;
        private DashboardStarterTemplate singlePage;
        public bool HasPageChoices => Profile?.Snapshot?.Pages?.Count > 1;
        public IEnumerable<string> PageChoices => new[] { "All pages" }.Concat(Profile.Snapshot.Pages.Select(page => page.Name));
        public int PageChoice
        {
            get => pageChoice;
            set
            {
                if (value == pageChoice || value < 0 || value > Profile.Snapshot.Pages.Count) return;
                singlePage = value == 0 ? null : ForPage(Profile.Snapshot.Pages[value - 1]);
                SetValue(ref pageChoice, value, nameof(PageChoice), nameof(SelectedLayout), nameof(AddCaption), nameof(UpdateCaption));
                PreviewIndex = Math.Max(0, value - 1);
            }
        }

        // The page in a card's picture. Its arrows only look around; the pages to use stay as chosen.
        private int previewIndex;
        public int PreviewIndex
        {
            get => previewIndex;
            set
            {
                var count = Profile.Snapshot.Pages.Count;
                if (count > 0) SetValue(ref previewIndex, ((value % count) + count) % count, nameof(PreviewIndex), nameof(PreviewPage), nameof(PreviewText));
            }
        }
        [Newtonsoft.Json.JsonIgnore, Playnite.SDK.Data.DontSerialize]
        public DashboardPage PreviewPage => Profile.Snapshot.Pages.ElementAtOrDefault(previewIndex);
        public string PreviewText => PreviewPage?.Name + (HasPageChoices ? " (" + (previewIndex + 1) + " of " + Profile.Snapshot.Pages.Count + ")" : "");

        [Newtonsoft.Json.JsonIgnore, Playnite.SDK.Data.DontSerialize]
        public DashboardStarterTemplate SelectedLayout => singlePage ?? this;
        public string AddCaption => SelectedLayout.Profile.Snapshot.Pages.Count == 1 ? "Add this page" : "Add these pages";
        public string UpdateCaption => singlePage == null ? "Update my pages" : "Update this page";
        internal bool IsSingleSelection { get; private set; }

        internal Guid? TargetPageId { get; private set; }

        internal DashboardStarterTemplate ForPage(DashboardPage source, Guid? targetPageId = null)
        {
            var snapshot = SnapshotOf(new[] { source }); var page = snapshot.Pages[0];
            page.StarterPageName = source.Name;
            return new DashboardStarterTemplate
            {
                Key = Key, Name = Name + " - " + page.Name, Description = Description, Notes = Notes,
                IsSingleSelection = true, TargetPageId = targetPageId, Profile = new DashboardProfile { Name = page.Name, Snapshot = snapshot }
            };
        }

        // The pages picked in the welcome guide, in their order.
        internal DashboardStarterTemplate ForPages(IReadOnlyList<DashboardPage> pages)
            => new DashboardStarterTemplate { Key = Key, Name = Name, Description = Description, Notes = Notes, Profile = new DashboardProfile { Name = Profile.Name, Snapshot = SnapshotOf(pages) } };

        private DashboardSnapshot SnapshotOf(IReadOnlyList<DashboardPage> sources)
        {
            var pages = sources.Select(source => DashboardProfiles.Clone(source)).ToList();
            var ids = new HashSet<Guid>(pages.SelectMany(page => page.Layout.Enumerate()).Where(n => n.ViewProperties != null).Select(n => n.ViewProperties.InstanceId));
            var original = Profile.Snapshot;
            var snapshot = new DashboardSnapshot
            {
                Pages = new ObservableCollection<DashboardPage>(pages),
                ActivePageId = pages[0].Id,
                SharedSettings = DashboardProfiles.Clone(original.SharedSettings),
                Shelves = DashboardProfiles.Clone(original.Shelves.Where(pair => ids.Contains(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value))
            };
            if (snapshot.SharedSettings.TryGetValue(nameof(LandingPageSettings.SharedToolbarId), out var token)
                && Guid.TryParse(token?.ToString(), out var toolbarId) && !ids.Contains(toolbarId))
            {
                snapshot.SharedSettings[nameof(LandingPageSettings.UseSharedToolbar)] = false;
                snapshot.SharedSettings[nameof(LandingPageSettings.SharedToolbarId)] = Newtonsoft.Json.Linq.JToken.FromObject(Guid.Empty);
            }
            return snapshot;
        }

        // Page names an earlier version of this starter had; "Update my pages" removes them.
        public string[] RetiredPages { get; set; } = new string[0];
        // Step 25.7: starters this one replaces. Pages added from them are removed by Update my pages (the old test dashboards).
        public string[] RetiredKeys { get; set; } = new string[0];
    }

    public static partial class DashboardStarterTemplates
    {
        public static IReadOnlyList<DashboardStarterTemplate> Create(LandingPageSettings context, Guid builtinPluginId)
            => new[] { Build("beginner", context, builtinPluginId), Build("expert", context, builtinPluginId), Build("retro-arcade", context, builtinPluginId), Build("minimal", context, builtinPluginId), Build("achievements", context, builtinPluginId), Build("library", context, builtinPluginId),
                Build("spotlight", context, builtinPluginId), Build("inspector", context, builtinPluginId), Build("insights", context, builtinPluginId),
                Build("achievement-cards", context, builtinPluginId), Build(LayersKey, context, builtinPluginId), Build(TestStarterKey, context, builtinPluginId) };

        // Use only views advertised by one enabled provider; no dependency on its assemblies or private settings.
        public static IReadOnlyList<DashboardStarterTemplate> Create(LandingPageSettings context, Guid builtinPluginId,
            IEnumerable<StartPageViewArgs> availableViews)
        {
            var templates = Create(context, builtinPluginId).ToList();
            var required = new[] { "PlayniteAchievements_GameSummariesGrid", "PlayniteAchievements_RecentUnlocksGrid",
                "PlayniteAchievements_Showcase_Statistics", "PlayniteAchievements_Showcase_ActivityCalendar" };
            var provider = (availableViews ?? Enumerable.Empty<StartPageViewArgs>())
                .Where(view => view != null && view.PluginId != Guid.Empty && view.PluginId != builtinPluginId)
                .GroupBy(view => view.PluginId)
                .FirstOrDefault(group => required.All(id => group.Any(view => view.ViewId == id && view.AllowMultipleInstances)));
            if (provider == null) return templates;

            var template = Build("minimal", context, builtinPluginId);
            template.Key = "provider-achievements";
            template.Name = "PlayniteAchievements dashboard";
            template.Description = "PlayniteAchievements game summaries, recent unlocks, statistics and activity calendar.";
            template.Notes = "Requires the enabled PlayniteAchievements provider. Configure each external widget through its Settings menu. " +
                "Choose Finish next or completed games in Game summaries; use game/achievement collections for pinned goals. " +
                "Profiles save placement and panel appearance, not the provider's private widget settings.";
            var snapshot = template.Profile.Snapshot;
            snapshot.Shelves.Clear();
            Func<string, string, GridNode> external = (id, title) =>
            {
                var node = Widget(id, provider.Key);
                Decorate(node, title);
                return node;
            };
            snapshot.Pages[0].Name = "Achievements";
            snapshot.Pages[0].Layout = Stack(Orientation.Vertical, Toolbar(builtinPluginId),
                Split(Orientation.Horizontal, 1,
                    Weight(external(required[0], "Game progress"), 1.6),
                    Weight(Stack(Orientation.Vertical, external(required[1], "Recent unlocks"),
                        external(required[2], "Achievement statistics"), external(required[3], "Activity calendar")), 1)));
            template.Profile.Name = template.Name;
            templates.Add(template);
            return templates;
        }

        private static DashboardStarterTemplate Build(string key, LandingPageSettings context, Guid pluginId)
        {
            var settings = new LandingPageSettings
            {
                Padding = 12, FixGridSize = false, SelectedAchievementsProvider = context.SelectedAchievementsProvider,
                IgnoreTagId = context.IgnoreTagId, IgnoreMostPlayedTagId = context.IgnoreMostPlayedTagId,
                EnableGlobalBackground = context.EnableGlobalBackground, GlobalBackgroundOpacity = context.GlobalBackgroundOpacity,
                EnableNotifications = context.EnableNotifications, EnableGlobalProgressBar = context.EnableGlobalProgressBar,
                BlurAmount = 24, OverlayOpacity = 0.28, NoiseOpacity = 0.04,
                ShelveInstanceSettings = new Dictionary<Guid, ShelvesSettings>()
            };
            var result = new DashboardStarterTemplate { Key = key };
            Func<string, GridNode> widget = id => Widget(id, pluginId);
            if (key.StartsWith(LauncherPrefix, StringComparison.Ordinal)) BuildLauncher(key, settings, pluginId, result);
            else if (key == LayersKey) BuildLayers(settings, pluginId, result);
            else if (key == TestStarterKey) BuildTest(settings, pluginId, result);
            else if (key == "beginner")
            {
                result.Name = "Beginner";
                result.Description = "One page with a searchable game list, a featured game and a row of recently played covers.";
                result.Notes = "Search or select a game to see it on the dashboard. Use Play on the featured game or double-click a title to launch it.";
                var list = LibraryList(pluginId, "Find a game");
                var feature = GameWidget(pluginId, "FeaturedGame", "", FeaturedGameSource.SelectedGame);
                feature.ViewProperties.FeaturedGameSettings.DescriptionLength = 180;
                var recent = LauncherRule("Recently played", SortingField.LastActivity, 10, ShelfDisplayStyle.CoverRow);
                AddPage(settings, "Beginner: Home", Stack(Orientation.Vertical, Toolbar(pluginId),
                    Split(Orientation.Horizontal, 1, Weight(list, 1), Weight(Stack(Orientation.Vertical,
                        Weight(feature, 1.8), Weight(LauncherShelves(settings, pluginId, "", recent), 1)), 2.5))));
            }
            else if (key == "expert")
            {
                result.Name = "Expert";
                result.Description = "Three pages for inspecting games, planning your backlog and reviewing library and achievement progress.";
                result.Notes = "Select a game in Library to update its details. Insights uses your achievement provider for progress cards. The backlog checklist can be edited directly.";
                var list = LibraryList(pluginId, "Game library", options => options.Grouping = LibraryListGrouping.Source);
                var title = GameWidget(pluginId, "GameDetailTitle", "", FeaturedGameSource.SelectedGame);
                var artwork = GameWidget(pluginId, "GameDetailArtwork", "", FeaturedGameSource.SelectedGame);
                var details = GameWidget(pluginId, "GameDetailDetails", "Game details", FeaturedGameSource.SelectedGame);
                var activity = GameWidget(pluginId, "GameDetailActivity", "Play activity", FeaturedGameSource.SelectedGame);
                var actions = GameWidget(pluginId, "GameDetailActions", "", FeaturedGameSource.SelectedGame);
                AddPage(settings, "Expert: Library", Stack(Orientation.Vertical, Toolbar(pluginId),
                    Split(Orientation.Horizontal, 1, Weight(list, 1), Weight(Stack(Orientation.Vertical,
                        Height(title, 76), Weight(artwork, 1.3),
                        Split(Orientation.Horizontal, 1, Weight(details, 1), Weight(activity, 1)),
                        Height(actions, 66)), 2.6))));

                var backlog = Rule("Unplayed games", SortingField.DateAdded, 30, ShelfDisplayStyle.CoverGrid);
                backlog.NeverPlayedOnly = true;
                backlog.ShowInstallationStatus = true;
                var random = widget("RandomGame"); Decorate(random, "Pick an installed game");
                random.ViewProperties.RandomGameSettings.InstalledOnly = true;
                var notes = widget("NotesWidget"); Decorate(notes, "Backlog notes");
                AddPage(settings, "Expert: Backlog", Stack(Orientation.Vertical, Toolbar(pluginId),
                    Split(Orientation.Horizontal, 1, Weight(Shelves(settings, pluginId, "", backlog), 2),
                        Weight(Stack(Orientation.Vertical, Weight(random, 1.3), Weight(notes, 1)), 1))));

                var chart = widget("LibraryChart"); Decorate(chart, "Playtime by source");
                chart.ViewProperties.LibraryStatisticsSettings = Chart(StatisticsBreakdown.Sources, StatisticsMetric.Playtime, StatisticsChartStyle.Bars);
                var progress = widget("AchievementProgress"); Decorate(progress, "Achievement progress");
                AddPage(settings, "Expert: Insights", Stack(Orientation.Vertical, Toolbar(pluginId),
                    Height(Statistics(pluginId, false), 142),
                    Split(Orientation.Horizontal, 1, Weight(chart, 1), Weight(progress, 1))));
            }
            else if (key == "retro-arcade")
            {
                result.Name = "Retro Arcade";
                result.Description = "An arcade dashboard with a platform browser, a favorites shelf and a random game picker.";
                result.Notes = "The platform list groups games using your Playnite metadata. Adjust the list and shelves if you want to focus on specific platforms.";
                var theme = DashboardThemes.RetroArcade();
                LauncherBackground(settings, BackgroundImageSource.LastPlayed, 24, .55, theme.Page);
                var platforms = LibraryList(pluginId, "Browse by platform", options =>
                {
                    options.Grouping = LibraryListGrouping.Platform;
                    options.ShowFavorites = false;
                    options.RecentCount = 0;
                });
                var feature = GameWidget(pluginId, "FeaturedGame", "", FeaturedGameSource.SelectedGame);
                feature.ViewProperties.FeaturedGameSettings.ShowDescription = false;
                var random = widget("RandomGame"); Decorate(random, "Random game");
                var favorites = LauncherRule("Favorites", SortingField.Name, 16, ShelfDisplayStyle.CoverRow);
                favorites.FavoritesOnly = true;
                AddPage(settings, "Retro Arcade", Stack(Orientation.Vertical, Toolbar(pluginId),
                    Split(Orientation.Horizontal, 1, Weight(platforms, 1), Weight(Stack(Orientation.Vertical,
                        Split(Orientation.Horizontal, 1.5, Weight(feature, 2), Weight(random, 1)),
                        Weight(LauncherShelves(settings, pluginId, "", favorites), 1)), 3.2))));
                settings.DashboardPages[0].UseGlobalBackground = false;
                ApplyStarterTheme(settings, theme);
            }
            else if (key == "minimal")
            {
                result.Name = "Minimal";
                result.Description = "A clean home page with page navigation, a clock, and a recently played shelf.";
                result.Notes = "Uses StartPage widgets only. Colors follow your theme; the background uses game artwork.";
                var clock = widget("DigitalClock"); clock.ViewProperties.ClockSettings.TimeSize = 100;
                var welcome = Heading("Welcome back", "Pick a game and enjoy your next session.", pluginId);
                var recentRule = Rule("Recently played", SortingField.LastActivity, 12, ShelfDisplayStyle.CoverRow);
                recentRule.HoverEffect = ShelfHoverEffect.Dock; recentRule.HoverScale = 1.15; recentRule.ShowSourceIcon = true;
                var shelf = Shelves(settings, pluginId, "Recently played", recentRule);
                AddPage(settings, "Home", Stack(Orientation.Vertical, Toolbar(pluginId), Split(Orientation.Horizontal, 1.2, clock, welcome), Weight(shelf, 3.2)));
            }
            else if (key == "achievements")
            {
                result.Name = "Achievements";
                result.Description = "Recent unlocks beside game cards with achievement progress and trophy badges.";
                result.Notes = "Uses your selected achievement provider. Progress and recent unlocks can be empty until achievement data is available. No provider settings or caches are changed.";
                var recent = widget("RecentAchivements"); Decorate(recent, "Recent unlocks");
                var games = Rule("Continue your progress", SortingField.LastActivity, 12, ShelfDisplayStyle.CoverGrid);
                games.ShowAchievementProgress = true; games.ShowAchievementTrophy = true; games.ShowPlaytime = true;
                games.HoverEffect = ShelfHoverEffect.Lift;
                games.ShowSourceIcon = true; games.MetadataPosition = ShelfMetadataPosition.OverArtwork;
                var shelf = Shelves(settings, pluginId, "Achievement progress", games);
                AddPage(settings, "Achievements", Stack(Orientation.Vertical, Toolbar(pluginId), Height(Heading("Achievements", "Your recent unlocks and games to return to.", pluginId), 76),
                    Split(Orientation.Horizontal, 4, Weight(recent, 1.2), Weight(shelf, 2.8))));
            }
            else if (key == "achievement-cards")
            {
                result.Name = "Achievement dashboard";
                result.Description = "StartPage progress cards and finish-next games with customizable rings, bars, text and card styling.";
                result.Notes = "Reads your selected achievement provider. Add the separate Achievement goals widget to track pinned games and percentage targets. Customize every instance in Appearance > Achievement widget settings.";
                var progress = widget("AchievementProgress"); Decorate(progress,"Achievement progress");
                var next = widget("AchievementFinishNext"); Decorate(next,"Finish next");
                AddPage(settings,"Achievement dashboard",Stack(Orientation.Vertical,Toolbar(pluginId),
                    Split(Orientation.Horizontal,1,Weight(progress,1.7),Weight(next,1))));
            }
            else if (key == "library")
            {
                result.Name = "Library";
                result.Description = "Two pages: recent and favorite games in Library, plus an unplayed grid and installed list in Backlog.";
                result.Notes = "Uses built-in shelves and portable filters, with no library-specific tags or file paths. Both pages include toolbar navigation.";
                var recent = Rule("Continue playing", SortingField.LastActivity, 12, ShelfDisplayStyle.CoverRow); recent.ShowLastPlayed = true; recent.ShowPlaytime = true; recent.ShowSourceIcon = true;
                var added = Rule("Recently added", SortingField.DateAdded, 10, ShelfDisplayStyle.WideCards); added.CardWidth = 260; added.ShowSourceIcon = true; added.ShowInstallationStatus = true;
                var favorites = Rule("Favorites", SortingField.Name, 14, ShelfDisplayStyle.CompactList); favorites.FavoritesOnly = true; favorites.ShowFavoriteBadge = true;
                var summary = Statistics(pluginId, false); summary.ViewProperties.LibraryStatisticsSettings.ShowPlaytime = false;
                AddPage(settings, "Library", Stack(Orientation.Vertical, Toolbar(pluginId), Height(summary, 110),
                    Split(Orientation.Horizontal, 4, Weight(Shelves(settings, pluginId, "Your games", recent, added), 3), Weight(Shelves(settings, pluginId, "Favorites", favorites), 1.4))));
                var unplayed = Rule("Never played", SortingField.DateAdded, 30, ShelfDisplayStyle.CoverGrid); unplayed.NeverPlayedOnly = true; unplayed.ShowSourceIcon = true; unplayed.ShowInstallationStatus = true;
                var installed = Rule("Ready to play", SortingField.Name, 20, ShelfDisplayStyle.CompactList); installed.InstalledOnly = true; installed.ShowPlaytime = true;
                AddPage(settings, "Backlog", Stack(Orientation.Vertical, Toolbar(pluginId), Height(Heading("Find your next game", "Unplayed games and installed titles, ready when you are.", pluginId), 76),
                    Split(Orientation.Horizontal, 4, Weight(Shelves(settings, pluginId, "Backlog", unplayed), 3), Weight(Shelves(settings, pluginId, "Installed", installed), 1.4))));
            }
            else if (key == "spotlight")
            {
                result.Name = "Game spotlight";
                result.Description = "A large featured game follows the hovered or selected game, with a dock-style recent-games shelf below.";
                result.Notes = "Uses built-in widgets. Without a selection, the featured game starts with the first shelf game. Artwork follows the available game background.";
                var feature = widget("FeaturedGame"); Decorate(feature, "Game spotlight");
                feature.ViewProperties.FeaturedGameSettings.Source = FeaturedGameSource.HoveredOrSelectedGame;
                feature.ViewProperties.FeaturedGameSettings.ArtworkSizing = FeaturedArtworkSizing.Fit;
                feature.ViewProperties.FeaturedGameSettings.DescriptionLength = 600;
                var recent = Rule("Explore your games", SortingField.LastActivity, 16, ShelfDisplayStyle.CoverRow);
                recent.HoverEffect = ShelfHoverEffect.Dock; recent.HoverScale = 1.2; recent.ShowSourceIcon = true; recent.ShowPlaytime = true;
                AddPage(settings, "Spotlight", Stack(Orientation.Vertical, Toolbar(pluginId), Weight(feature, 3),
                    Weight(Shelves(settings, pluginId, "Explore", recent), 1.2)));
            }
            else if (key == "inspector")
            {
                result.Name = "Game inspector";
                result.Description = "Independent artwork, title, HTML description, activity and action widgets follow the same hovered or selected game.";
                result.Notes = "Hover a game in the top shelf to update every game section. The description shows the complete text and images, with scrolling. Achievement activity needs your selected provider.";
                var recent = Rule("Choose a game", SortingField.LastActivity, 12, ShelfDisplayStyle.CoverRow);
                recent.HoverEffect = ShelfHoverEffect.Lift; recent.HoverDirection = ShelfHoverDirection.Down; recent.ShowSourceIcon = true;
                var artwork = widget("GameDetailArtwork"); Decorate(artwork, "Artwork");
                var description = widget("GameDetailDescription"); Decorate(description, "Description");
                description.ViewProperties.GameDetailSettings.DescriptionLength = 0;
                description.ViewProperties.GameDetailSettings.ShowDescriptionImages = true;
                var title = widget("GameDetailTitle");
                var activity = widget("GameDetailActivity"); Decorate(activity, "Activity");
                var actions = widget("GameDetailActions");
                AddPage(settings, "Game inspector", Stack(Orientation.Vertical, Toolbar(pluginId),
                    Weight(Shelves(settings, pluginId, "Choose a game", recent), 1.1),
                    Split(Orientation.Horizontal, 3, Weight(artwork, 1), Weight(Stack(Orientation.Vertical,
                        Height(title, 70), Weight(description, 3), Weight(activity, 1.2), Height(actions, 54)), 2.3))));
            }
            else if (key == "insights")
            {
                result.Name = "Library insights";
                result.Description = "Library totals over six charts: activity per month, most played games, playtime by source, genres, completion status and how long you played your games.";
                result.Notes = "Groups are detected from your library. With GameActivity the page shows recorded playtime per month; without it, the games you added per month. Other playtime uses Playnite lifetime totals. Charts start with animations disabled.";
                AddPage(settings, "Library insights", Stack(Orientation.Vertical, Toolbar(pluginId), StatisticsPage(pluginId, ExtensionCatalog.IsInstalled(GuideParts.GameActivityId))));
            }
            foreach (var page in settings.DashboardPages) page.StarterKey = key;
            settings.ActiveDashboardPageId = settings.DashboardPages[0].Id;
            settings.GridLayout = settings.DashboardPages[0].Layout;
            result.Profile = DashboardProfiles.Capture(settings, result.Name);
            return result;
        }

        private static GridNode Statistics(Guid pluginId, bool periods)
        {
            var node = Widget("LibraryStatistics", pluginId); Decorate(node, "Library overview");
            var options = node.ViewProperties.LibraryStatisticsSettings;
            options.ShowChart = false; options.UseCounterGrid = true; options.CounterColumns = 3;
            options.ShowTotal = true; options.ShowInstalled = true; options.ShowUnplayed = true;
            options.ShowCompleted = periods; options.ShowPlaytime = true; options.ShowAveragePlaytime = periods;
            options.ShowTodayPlaytime = periods; options.ShowWeekPlaytime = periods;
            options.ShowMonthPlaytime = periods; options.ShowYearPlaytime = periods;
            return node;
        }
        private static LibraryStatisticsSettings Chart(StatisticsBreakdown breakdown, StatisticsMetric metric, StatisticsChartStyle style)
        {
            var options = LibraryStatisticsSettings.CreateChartSettings();
            options.Breakdown = breakdown; options.Metric = metric; options.ChartStyle = style;
            options.ChartHeight = 240; options.ChartAnimations = false; options.GlossySeries = false;
            return options;
        }
        private static void AddPage(LandingPageSettings settings, string name, GridNode layout)
            => settings.DashboardPages.Add(new DashboardPage { Name = name, Layout = layout, Background = DashboardBackground.Capture(settings) });
        private static GridNode Widget(string id, Guid pluginId) => new GridNode { Padding = 4,
            ViewProperties = new ViewProperties { ViewId = id, PluginId = pluginId } };
        private static void Decorate(GridNode node, string title)
        {
            var properties = node.ViewProperties;
            properties.ShowLabel = !string.IsNullOrEmpty(title);
            properties.Appearance = new PanelAppearance { Enabled = true, Title = title, Background = "#16191F", BackgroundOpacity = 0.48,
                CornerRadius = 12, Padding = 10, Margin = 4 };
        }
        private static GridNode Toolbar(Guid pluginId)
        {
            var node = Widget("ToolbarWidget", pluginId); node.Size = GridLength.Auto;
            node.ViewProperties.ToolbarSettings.ShowLabels = false;
            return node;
        }
        private static GridNode Heading(string title, string subtitle, Guid pluginId)
        {
            var node = Widget("TextWidget", pluginId);
            node.ViewProperties.TextSettings.Text = title + "\n" + subtitle;
            node.ViewProperties.TextSettings.FontSize = 22; node.ViewProperties.TextSettings.VerticalAlignment = VerticalAlignment.Center;
            return node;
        }
        // Step 25.19: a new shelf groups by the last played date. That only fits a row of recent games: elsewhere it breaks the
        // order, splits a banner stack, and makes a grid build every cover (a grouped grid cannot skip the ones out of sight).
        private static GroupingField RuleGrouping(SortingField sorting, ShelfDisplayStyle style)
            => sorting == SortingField.LastActivity && style == ShelfDisplayStyle.CoverRow ? GroupingField.LastActivity : GroupingField.None;
        private static ShelveProperties Rule(string name, SortingField sorting, int count, ShelfDisplayStyle style)
            => new ShelveProperties { GroupBy = RuleGrouping(sorting, style), Name = name, SortBy = sorting, Order = sorting == SortingField.Name ? Order.Ascending : Order.Descending,
                NumberOfGames = count, DisplayStyle = style, TitleDisplay = ShelfTitleDisplay.Show, CardWidth = 150 };
        private static GridNode Shelves(LandingPageSettings settings, Guid pluginId, string title, params ShelveProperties[] rules)
        {
            var node = Widget("GameShelves", pluginId); Decorate(node, title);
            settings.ShelveInstanceSettings[node.ViewProperties.InstanceId] = new ShelvesSettings(settings)
                { ShelveProperties = new ObservableCollection<ShelveProperties>(rules), ShowDetails = false };
            return node;
        }
        private static GridNode Stack(Orientation orientation, params GridNode[] children) => new GridNode { Orientation = orientation, Children = new ObservableCollection<GridNode>(children) };
        private static GridNode Split(Orientation orientation, double weight, params GridNode[] children) => Weight(Stack(orientation, children), weight);
        private static GridNode Weight(GridNode node, double value) { node.Size = new GridLength(value, GridUnitType.Star); return node; }
        private static GridNode Height(GridNode node, double value) { node.Size = new GridLength(value); return node; }
    }
}
