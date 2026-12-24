using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Controls;
using LandingPage.Models.Layout;
using LandingPage.Settings;

namespace LandingPage.Models
{
    // Step 25.18 (owner request): one thing the user can put on a page of their own in the welcome guide.
    public sealed class GuideContent
    {
        public string Key { get; set; }
        public string Title { get; set; }
        public string Text { get; set; }
        // Page name for several things of the same kind.
        public string Group { get; set; }
        // Offered with this topic, extension or provider; always when it has none of them.
        public GuideInterests Interest { get; set; }
        public GuideExtensions Extension { get; set; }
        public GuideProvider Provider { get; set; }
        // Its extension allows it only once, so it can be on one page only.
        public bool Once { get; set; }

        // Everything the installed extensions and StartPage can offer, in the order of the cards.
        public static IReadOnlyList<GuideContent> All(IEnumerable<GuideProvider> providers, IReadOnlyList<StartPageViewArgs> howLongToBeat, ISet<string> parts)
        {
            var all = new List<GuideContent>();
            GuideContent Add(string key, string title, string text, string group, GuideInterests interest = GuideInterests.None, GuideExtensions extension = GuideExtensions.None)
            {
                var item = new GuideContent { Key = key, Title = title, Text = text, Group = group, Interest = interest, Extension = extension }; all.Add(item);
                return item;
            }
            bool Part(Guid extension, params string[] names) => names.Any(name => parts.Contains(GuideParts.Key(extension, name)));

            Add("hero", "Featured game", "Large artwork with a play button", "Games");
            Add("recent", "Continue playing", "A row of the games you played last", "Games");
            Add("library", "Library list", "Searchable, on the left; choose a game for the rest of the page", "Games");
            Add("details", "Game details", "Artwork, description and facts of one game", "Games");
            Add("covers", "Library", "All your games as covers, with filters", "Games", GuideInterests.Library);
            Add("unplayed", "Not played yet", "Games you never started", "Discover", GuideInterests.Discover);
            Add("random", "Pick a game for me", "A random pick", "Discover", GuideInterests.Discover);
            Add("added", "Recently added", "The newest games in your library", "Discover", GuideInterests.Discover);
            Add("unlocks", "Recent unlocks", "Your latest achievements", "Achievements", GuideInterests.Achievements);
            Add("progress", "Achievement progress", "How far you are in your games", "Achievements", GuideInterests.Achievements);
            Add("finish", "Finish next", "Games that are almost complete", "Achievements", GuideInterests.Achievements);
            Add("statistics", "Library statistics", "Totals of games and playtime", "Statistics", GuideInterests.Statistics);
            Add("chart", "Playtime chart", "Playtime by source", "Statistics", GuideInterests.Statistics);
            Add("insights", "Library charts", "Playtime or new games per month, most played games, genres, completion", "Statistics", GuideInterests.Statistics);
            Add("trailer", "Trailer", "The game's video", "Media", GuideInterests.None, GuideExtensions.Trailers);
            Add("screenshots", "Screenshots", "The game's pictures", "Media", GuideInterests.None, GuideExtensions.Screenshots);
            Add("times", "How long to beat", "The game's times against your playtime", "Activity", GuideInterests.None, GuideExtensions.HowLongToBeat);
            if (howLongToBeat.Count > 0) Add("timesown", "HowLongToBeat's own widgets", string.Join(", ", howLongToBeat.Take(2).Select(view => view.Name)), "Activity", GuideInterests.None, GuideExtensions.HowLongToBeat).Once = howLongToBeat.Take(2).Any(view => !view.AllowMultipleInstances);
            Add("news", "Steam news", "The game's latest news", "News", GuideInterests.None, GuideExtensions.News);
            if (Part(Utils.ExtensionCatalog.NewsViewerId, "PlayersInGameViewerControl")) Add("players", "Playing now on Steam", "How many people are playing the game", "News", GuideInterests.None, GuideExtensions.News);
            Add("week", "Your week", "What you played in the last days", "Activity", GuideInterests.None, GuideExtensions.Activity);
            Add("lately", "Your playtime", "Totals, streaks, playtime per day, most played and genres", "Activity", GuideInterests.None, GuideExtensions.Activity);
            if (Part(GuideParts.GameActivityId, "PluginChartTime", "PluginChartLog")) Add("charts", "Charts of the game", "Its playtime and performance, from GameActivity", "Activity", GuideInterests.None, GuideExtensions.Activity);
            Add("wrapped", "Playnite Wrapped", "Alone on a page it shows your year, month and week", "Activity", GuideInterests.None, GuideExtensions.Wrapped);
            Add("song", "Now playing", "The song that is playing", "Music", GuideInterests.None, GuideExtensions.Music);
            if (Part(Utils.ExtensionCatalog.UniPlaySongId, "SpectrumVisualizer", "GameRecentTracks")) Add("tracks", "Visualizer and tracks", "From UniPlaySong", "Music", GuideInterests.None, GuideExtensions.Music);
            foreach (var provider in providers)
            {
                foreach (var page in provider.Pages())
                {
                    var item = Add(ProviderKey(provider, page.Name), page.Name, string.Join(", ", page.Views.Take(3).Select(view => view.Name)) + (page.Views.Count > 3 ? "..." : ""), provider.Name);
                    item.Provider = provider; item.Once = page.Views.Any(view => !view.AllowMultipleInstances);
                }
                if (provider.IsPlayniteAchievements && Part(provider.Views[0].PluginId, "AchievementDataGrid"))
                    Add(ProviderKey(provider, "/game"), "Game achievements", "The list and charts of one game", provider.Name).Provider = provider;
            }
            foreach (var item in all.Where(item => item.Once)) item.Text += ". On one page only";
            return all;
        }
        internal static string ProviderKey(GuideProvider provider, string page) => "provider/" + provider.Name + "/" + page;

        // What the pages start with: a home page and a page for every kind of thing that was picked.
        public static IReadOnlyList<IReadOnlyList<string>> Suggest(IReadOnlyList<GuideContent> offered, GuideAnswers answers)
        {
            var keys = new HashSet<string>(offered.Select(item => item.Key)); var pages = new List<IReadOnlyList<string>>();
            void Page(params string[] wanted) { var page = wanted.Where(keys.Contains).ToList(); if (page.Count > 0) pages.Add(page); }
            Page(answers.Style == GuideStyle.Launcher ? "library" : "", "hero", !answers.Wants(GuideInterests.Continue) && answers.Wants(GuideInterests.Discover) ? "unplayed" : "recent", "song");
            Page("covers");
            if (new[] { "covers", "trailer", "screenshots", "times", "news" }.Any(keys.Contains)) Page("library", "details", "trailer", "screenshots", "times", "news");
            Page("unplayed", "random", "added"); Page("unlocks", "progress", "finish"); Page("statistics", "chart", "insights");
            // The charts of one game and its news need the list to choose it.
            Page("lately", "week", "timesown"); if (keys.Contains("charts")) Page("library", "charts");
            if (keys.Contains("news")) Page("library", "news", "players");
            Page("wrapped");
            if (keys.Contains("tracks")) Page("song", "tracks");
            foreach (var item in offered.Where(item => item.Provider != null)) Page(item.Key);
            return pages;
        }

        public static string PageName(int index, IReadOnlyList<GuideContent> items)
        {
            if (index == 0) return "Home";
            if (items.Count == 1) return items[0].Title;
            // The list only chooses the game, so the page is named after the rest.
            var rest = items.Where(item => item.Key != "library").ToList();
            if (rest.Count == 1 && rest[0].Key == "charts") return "Game activity";
            if (rest.Count == 1 && rest[0].Key != "details") return rest[0].Title;
            var groups = rest.Select(item => item.Group).Distinct().ToList();
            // The list on the left and the details are what such a page is about; the rest belongs to that game.
            return items.Any(item => item.Key == "details") ? "Game details" : groups.Count == 1 ? groups[0] : groups.Count == 2 ? groups[0] + " and " + groups[1].ToLowerInvariant() : "Page " + (index + 1);
        }
    }

    public sealed class GuidePagePlan
    {
        public string Name { get; set; }
        public IReadOnlyList<string> Keys { get; set; } = new string[0];
    }

    public static partial class DashboardStarterTemplates
    {
        private static void GuideOwnPages(LandingPageSettings settings, Guid pluginId, GuideAnswers answers)
        {
            foreach (var plan in answers.Pages)
            {
                var content = GuideOwnPage(settings, pluginId, answers, plan);
                if (content != null) AddPage(settings, plan.Name, Stack(Orientation.Vertical, GuideHeader(pluginId, answers), Weight(content, 1)));
            }
        }

        private static GridNode InColumn(IReadOnlyList<GridNode> nodes) => nodes.Count == 1 ? nodes[0] : Stack(Orientation.Vertical, nodes.ToArray());
        private static GridNode InRow(IReadOnlyList<GridNode> nodes) => nodes.Count == 1 ? nodes[0] : Split(Orientation.Horizontal, 1, nodes.Select(node => Weight(node, 1)).ToArray());

        // Games, details and pages of other extensions take the width; everything smaller goes beside or below them.
        private static GridNode GuideOwnPage(LandingPageSettings settings, Guid pluginId, GuideAnswers answers, GuidePagePlan plan)
        {
            var keys = plan.Keys; var library = keys.Contains("library"); var alone = keys.Count == 1;
            if (keys.Count == 0) return null;
            if (library && alone) return LibraryList(pluginId, "My library");
            var history = answers.Extensions.HasFlag(GuideExtensions.Activity); GridNode totals = null;
            var wide = new List<GridNode>(); var small = new List<GridNode>(); GridNode strip = null;
            GridNode OfGame(GridNode node) => library ? OfChosenGame(node) : node;
            void Wide(GridNode node, double weight) => wide.Add(Weight(node, weight));
            void Small(params GridNode[] nodes) { nodes = Found(nodes); if (nodes.Length > 0) small.Add(nodes.Length == 1 ? nodes[0] : Split(Orientation.Vertical, 1, nodes)); }
            GridNode Part(Guid extension, string element, string title) => OfGame(GuideElement(pluginId, answers, extension, element, title));
            // A shelf without other games on the page fills it with covers.
            var grid = keys.Count(key => new[] { "hero", "recent", "unplayed", "added", "covers", "details" }.Contains(key) || key.StartsWith("provider/", StringComparison.Ordinal)) == 1;
            void Shelf(string name, SortingField sorting, int count, Action<ShelveProperties> setup)
                => Wide(GuideShelf(settings, pluginId, answers, name, sorting, grid ? 40 : count, rule => { setup(rule); if (grid) rule.DisplayStyle = ShelfDisplayStyle.CoverGrid; else if (sorting == SortingField.LastActivity || rule.NeverPlayedOnly) GuideStack(rule, answers); }), 1);

            foreach (var key in keys)
                switch (key)
                {
                    case "hero":
                        var hero = GuideHero(pluginId, answers);
                        if (library) hero.ViewProperties.FeaturedGameSettings.Source = FeaturedGameSource.DashboardDefault;
                        Wide(hero, 1.6); break;
                    case "recent": Shelf("Continue playing", SortingField.LastActivity, 12, rule => rule.ShowLastPlayed = true); break;
                    case "unplayed": Shelf("Not played yet", SortingField.DateAdded, 16, rule => rule.NeverPlayedOnly = true); break;
                    case "added": Shelf("Recently added", SortingField.DateAdded, 14, rule => { }); break;
                    case "covers":
                        Wide(Stack(Orientation.Vertical, GameFilters(pluginId), Weight(GuideShelf(settings, pluginId, answers, "All games", SortingField.Name, LauncherLibraryGameLimit,
                            rule => { rule.DisplayStyle = ShelfDisplayStyle.CoverGrid; rule.ShowInstallationStatus = true; rule.UnlimitedGames = true; }), 1)), 2); break;
                    case "details": Wide(GuideOwnDetails(pluginId, library), 2.2); break;
                    case "random": Small(GuideRandomGame(pluginId)); break;
                    case "unlocks": Small(GuideWidget(pluginId, "RecentAchivements", "Recent unlocks")); break;
                    case "progress": Small(GuideWidget(pluginId, "AchievementProgress", "Achievement progress")); break;
                    case "finish": Small(GuideWidget(pluginId, "AchievementFinishNext", "Finish next")); break;
                    // With the charts, the totals become a strip above them, and the playtime by source one of them.
                    case "statistics": if (keys.Contains("insights")) totals = StatisticsCounters(pluginId, history); else Small(Statistics(pluginId, false)); break;
                    case "chart": if (!keys.Contains("insights")) Small(PlaytimeBySource(pluginId)); break;
                    case "insights": Wide(StatisticsCharts(pluginId, history, keys.Contains("chart")), 2); break;
                    case "lately": Wide(ActivityOverview(pluginId, new GridNode[0]), 2.4); break;
                    case "trailer":
                        var trailer = OfGame(GuideWidget(pluginId, "GameTrailer", "Trailer"));
                        if (alone) { trailer.ViewProperties.TrailerSettings.PreferMicro = false; trailer.ViewProperties.TrailerSettings.ShowControls = true; }
                        Small(trailer); break;
                    case "screenshots":
                        var pictures = OfGame(GuideWidget(pluginId, "GameScreenshots", "Screenshots"));
                        if (alone) pictures.ViewProperties.ScreenshotsSettings.Layout = ScreenshotLayout.Grid;
                        Small(pictures); break;
                    case "times": Small(OfGame(GuideWidget(pluginId, "HowLongToBeatTimes", "How long to beat"))); break;
                    case "timesown": Small(answers.HowLongToBeatViews.Take(2).Select(view => GuideWidget(view.PluginId, view.ViewId, view.Name)).ToArray()); break;
                    case "news":
                        // The player count is one line, so it goes above the news.
                        var news = OfGame(GuideWidget(pluginId, "SteamNews", "Steam news")); var count = keys.Contains("players") ? Part(Utils.ExtensionCatalog.NewsViewerId, "PlayersInGameViewerControl", "Playing now on Steam") : null;
                        Small(count == null ? news : Stack(Orientation.Vertical, Height(count, 130), Weight(news, 1))); break;
                    case "players": if (!keys.Contains("news")) Small(Part(Utils.ExtensionCatalog.NewsViewerId, "PlayersInGameViewerControl", "Playing now on Steam")); break;
                    case "week": Small(GuideWidget(pluginId, "WeeklyActivity", "Your week")); break;
                    case "charts": Small(Part(GuideParts.GameActivityId, "PluginChartTime", "Playtime of the game"), Part(GuideParts.GameActivityId, "PluginChartLog", "Performance of the game")); break;
                    case "wrapped": if (alone) return GuideWrapped(pluginId); Small(GuideWidget(pluginId, "PlayniteWrapped", "Playnite Wrapped")); break;
                    case "song":
                        var song = GuideWidget(pluginId, "MusicNowPlaying", "Now playing"); var row = answers.Looks?.Music != NowPlayingLayout.Card;
                        // Alone or only with its own parts it has room for the cover.
                        if (keys.All(item => item == "song" || item == "tracks")) { song.ViewProperties.NowPlayingSettings.Layout = NowPlayingLayout.Card; song.ViewProperties.NowPlayingSettings.CoverSize = 260; Small(song); }
                        else if (row) strip = Height(song, 118); else Small(song);
                        break;
                    case "tracks": Small(Part(Utils.ExtensionCatalog.UniPlaySongId, "SpectrumVisualizer", "Visualizer"), Part(Utils.ExtensionCatalog.UniPlaySongId, "GameRecentTracks", "Recent tracks of the game")); break;
                    default:
                        foreach (var provider in answers.Providers)
                        {
                            foreach (var page in provider.Pages().Where(page => GuideContent.ProviderKey(provider, page.Name) == key)) Wide(GuideColumns(page.Views.Select(view => GuideWidget(view.PluginId, view.ViewId, view.Name)).ToList()), 1.6);
                            if (GuideContent.ProviderKey(provider, "/game") == key) { var game = GuideGameAchievements(pluginId, answers, provider.Views[0].PluginId, library); if (game != null) Wide(game, 1.6); }
                        }
                        break;
                }

            GridNode main = null;
            if (wide.Count == 0 && small.Count > 0) main = GuideColumns(small);
            else if (wide.Count > 0 && small.Count == 0) main = InColumn(wide);
            else if (wide.Count > 0 && small.Count <= 2)
                main = Split(Orientation.Horizontal, 1, Weight(InColumn(wide), 3), Weight(small.Count == 1 ? small[0] : Split(Orientation.Vertical, 1, small.ToArray()), 1.2));
            else if (wide.Count > 0)
            {
                var rows = (small.Count + 3) / 4; var used = 0; main = null; var all = wide.ToList();
                for (var left = rows; left > 0; left--) { var part = small.Skip(used).Take((small.Count - used + left - 1) / left).ToList(); used += part.Count; all.Add(Weight(InRow(part), 1)); }
                main = InColumn(all);
            }
            if (totals != null) main = Stack(Orientation.Vertical, totals, Weight(main, 1));
            if (strip != null) main = main == null ? strip : Stack(Orientation.Vertical, Weight(main, 1), strip);
            return main == null ? null : library ? BesideLibrary(pluginId, main) : main;
        }

        private static GridNode GuideOwnDetails(Guid pluginId, bool library)
        {
            GridNode Detail(string id, string title) => GameWidget(pluginId, id, title, library ? FeaturedGameSource.SelectedGame : FeaturedGameSource.DashboardDefault);
            return Stack(Orientation.Vertical, Height(Detail("GameDetailTitle", ""), 112),
                Split(Orientation.Horizontal, 1, Weight(Detail("GameDetailArtwork", ""), 1.3), Weight(Detail("GameDetailDescription", "About this game"), 1), Weight(Detail("GameDetailDetails", "Details"), 1)),
                Height(Detail("GameDetailActions", ""), 112));
        }
    }
}
