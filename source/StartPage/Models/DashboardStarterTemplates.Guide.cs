using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Controls;
using LandingPage.Models.Layout;
using LandingPage.Settings;

namespace LandingPage.Models
{
    [Flags]
    public enum GuideInterests { None = 0, Continue = 1, Library = 2, Discover = 4, Achievements = 8, Statistics = 16 }
    public enum GuideStyle { Desktop, Launcher, Couch }
    public enum GuideArrangement { SinglePage, PagePerTopic }
    public enum GuideBackground { Artwork, SoftArtwork, Plain, Keep }
    public enum GuidePicture { LastPlayed, Pointed, Random, File }

    // Step 25.16: what the user picked in the welcome guide.
    public sealed class GuideAnswers
    {
        public GuideInterests Interests { get; set; } = GuideInterests.Continue;
        public GuideStyle Style { get; set; }
        public GuideArrangement Arrangement { get; set; }
        public GuideBackground Background { get; set; } = GuideBackground.SoftArtwork;
        public GuidePicture Picture { get; set; }
        public string PictureFile { get; set; }
        // The background in use now, for GuideBackground.Keep.
        public DashboardBackground CurrentBackground { get; set; }
        // The extension settings; null leaves them alone.
        public GuideSettings Settings { get; set; }
        // Null keeps the look of the Playnite theme.
        public DashboardTheme Theme { get; set; }
        public AchievementsProvider AchievementsProvider { get; set; }
        public GuideExtensions Extensions { get; set; }
        public IReadOnlyList<GuideProvider> Providers { get; set; } = new GuideProvider[0];
        // Null leaves Playnite's sidebar alone. Not part of the generated dashboards: profiles do not carry the sidebar.
        public GuideSidebar Sidebar { get; set; }
        public bool Wants(GuideInterests interest) => (Interests & interest) == interest;
    }

    // Step 25.16: dashboards generated from the welcome guide answers. They are ordinary starter templates built from the
    // same widgets and helpers as the other starters, so they are previewed, applied and exported the same way.
    public static partial class DashboardStarterTemplates
    {
        // Marks generated pages, so "Update my pages" of another starter never takes them over by name.
        public const string GuidePrefix = "guide-";

        // The preferred arrangement comes first, then the alternatives.
        public static IReadOnlyList<DashboardStarterTemplate> CreateFromAnswers(GuideAnswers answers, LandingPageSettings context, Guid pluginId)
        {
            var single = BuildGuide("single", "Everything on one page", "All your topics side by side on a single page." + (MorePages(answers) ? " Extension widgets that need more room get their own page." : ""), answers, context, pluginId, GuideSinglePage);
            var spotlight = BuildGuide("spotlight", "Big game artwork", "A large featured game over a row of covers. Your other topics get their own pages.", answers, context, pluginId, GuideSpotlight);
            var layers = BuildGuide("layers", "Fullscreen artwork", "The artwork of the game you point at fills the page, with your games on top of it. Your other topics get their own pages.", answers, context, pluginId, GuideLayers);
            // From the couch, the layout that looks like Playnite's fullscreen mode comes first.
            IReadOnlyList<DashboardStarterTemplate> Order(params DashboardStarterTemplate[] others)
                => answers.Style == GuideStyle.Couch ? new[] { layers }.Concat(others).ToList() : others.Concat(new[] { layers }).ToList();
            // With one topic and no extensions there is nothing to spread over several pages.
            if (GuideTopics(answers).Count < 2 && answers.Extensions == GuideExtensions.None && answers.Providers.Count == 0) return Order(single, spotlight);
            var pages = BuildGuide("pages", "A page for each topic", "A home page, and one page for every topic and extension you picked.", answers, context, pluginId, GuidePages);
            return answers.Arrangement == GuideArrangement.PagePerTopic ? Order(pages, single, spotlight) : Order(single, pages, spotlight);
        }

        private static List<GuideInterests> GuideTopics(GuideAnswers answers)
        {
            var topics = new[] { GuideInterests.Continue, GuideInterests.Library, GuideInterests.Discover, GuideInterests.Achievements, GuideInterests.Statistics }
                .Where(answers.Wants).ToList();
            if (topics.Count == 0) topics.Add(GuideInterests.Continue);
            return topics;
        }

        private static DashboardStarterTemplate BuildGuide(string key, string name, string description, GuideAnswers answers, LandingPageSettings context, Guid pluginId,
            Action<LandingPageSettings, Guid, GuideAnswers> build)
        {
            var settings = new LandingPageSettings
            {
                Padding = 12, FixGridSize = false, SelectedAchievementsProvider = answers.AchievementsProvider,
                IgnoreTagId = context.IgnoreTagId, IgnoreMostPlayedTagId = context.IgnoreMostPlayedTagId,
                EnableGlobalBackground = context.EnableGlobalBackground, GlobalBackgroundOpacity = context.GlobalBackgroundOpacity,
                EnableNotifications = context.EnableNotifications, EnableGlobalProgressBar = context.EnableGlobalProgressBar,
                ShelveInstanceSettings = new Dictionary<Guid, ShelvesSettings>()
            };
            GuideBackdrop(settings, answers);
            build(settings, pluginId, answers);
            if (answers.Theme != null) ApplyStarterTheme(settings, answers.Theme);
            foreach (var page in settings.DashboardPages)
            {
                page.StarterKey = GuidePrefix + key;
                // The look brings its own page transition; an answered question about the page change wins.
                if (answers.Settings?.ChangesTransition == true) page.UseOwnTransition = false;
            }
            // One background for every page: the shared background of Extension settings > Background, so it is changed there.
            // Pages that are added to an existing dashboard use their own copy (StartPageViewModel.ApplyGuideTemplateAsync).
            var background = answers.Background == GuideBackground.Keep && answers.CurrentBackground != null ? answers.CurrentBackground : settings.DashboardPages[0].Background;
            foreach (var page in settings.DashboardPages) { page.Background = background.Copy(); page.UseGlobalBackground = true; }
            background.Apply(settings);
            settings.EnableGlobalBackground = true; settings.GlobalDashboardBackground = background.Copy();
            settings.ActiveDashboardPageId = settings.DashboardPages[0].Id;
            settings.GridLayout = settings.DashboardPages[0].Layout;
            return new DashboardStarterTemplate
            {
                Key = GuidePrefix + key, Name = name, Description = description,
                Profile = DashboardProfiles.Capture(settings, "My dashboard: " + name)
            };
        }

        // The answered background on its own, for a dashboard that stays.
        public static DashboardBackground CreateBackground(GuideAnswers answers, LandingPageSettings context)
        {
            if (answers.Background == GuideBackground.Keep) return answers.CurrentBackground;
            var settings = new LandingPageSettings { ShowCurrentlyPlayedBackground = context.ShowCurrentlyPlayedBackground, DisableBlurForCurrentlyPlayed = context.DisableBlurForCurrentlyPlayed };
            GuideBackdrop(settings, answers);
            var background = DashboardBackground.Capture(settings);
            answers.Theme?.ApplyToBackground(background.Appearance);
            return background;
        }

        private static void GuideBackdrop(LandingPageSettings settings, GuideAnswers answers)
        {
            var theme = answers.Theme;
            if (answers.Background == GuideBackground.Plain)
            {
                LauncherBackground(settings, BackgroundImageSource.LastPlayed, 0, 0, theme?.Page ?? "#14171D", 0);
                // Without a dashboard theme, plain means the Playnite theme's own window background.
                settings.BackgroundAppearance.UseBaseColor = theme != null;
                return;
            }
            var soft = answers.Background == GuideBackground.SoftArtwork;
            var overlay = theme?.Light == true ? .05 : soft ? .4 : .25;
            var source = answers.Picture == GuidePicture.Random ? BackgroundImageSource.Random : answers.Picture == GuidePicture.Pointed ? BackgroundImageSource.LastHovered : BackgroundImageSource.LastPlayed;
            LauncherBackground(settings, source, soft ? 36 : 4, overlay, theme?.Page ?? "#14171D");
            if (answers.Picture == GuidePicture.File && !string.IsNullOrEmpty(answers.PictureFile))
            {
                settings.BackgroundImagePath = answers.PictureFile;
                settings.BackgroundImageUri = new Uri(answers.PictureFile);
            }
        }

        // ---- building blocks ----

        private static GridNode GuideHeader(Guid pluginId, GuideAnswers answers)
        {
            var toolbar = Toolbar(pluginId);
            if (answers.Style == GuideStyle.Couch)
            {
                var options = toolbar.ViewProperties.ToolbarSettings;
                options.ShowLabels = true; options.FontSize = 16; options.IconSize = 22; options.ButtonHeight = 42;
            }
            return Height(Stack(Orientation.Horizontal, Weight(toolbar, 1), LauncherClock(pluginId)), 72);
        }

        private static GridNode GuideHero(Guid pluginId, GuideAnswers answers)
        {
            var node = GameWidget(pluginId, "FeaturedGame", "", FeaturedGameSource.DashboardDefault);
            var options = node.ViewProperties.FeaturedGameSettings;
            options.ShowLogo = options.ShowPlayButton = options.ShowPlaytime = options.ShowLastPlayed = true;
            options.ShowAchievements = answers.Wants(GuideInterests.Achievements);
            options.ArtworkSizing = FeaturedArtworkSizing.Fill;
            options.DescriptionLength = 180;
            if (answers.Style == GuideStyle.Couch) { options.ShowDescription = false; options.TitleSize = 44; options.ButtonFontSize = 24; }
            return node;
        }

        private static GridNode GuideShelf(LandingPageSettings settings, Guid pluginId, GuideAnswers answers, string name, SortingField sorting, int count, Action<ShelveProperties> setup = null)
        {
            var couch = answers.Style == GuideStyle.Couch;
            var rule = LauncherRule(name, sorting, count, couch ? ShelfDisplayStyle.WideCards : ShelfDisplayStyle.CoverRow);
            if (couch) { rule.CardWidth = 245; rule.MetadataTitleSize = 18; }
            if (answers.Wants(GuideInterests.Achievements)) rule.ShowAchievementProgress = true;
            setup?.Invoke(rule);
            return LauncherShelves(settings, pluginId, "", rule);
        }

        private static GridNode GuideRecent(LandingPageSettings settings, Guid pluginId, GuideAnswers answers)
            => GuideShelf(settings, pluginId, answers, "Continue playing", SortingField.LastActivity, 12, rule => rule.ShowLastPlayed = true);
        private static GridNode GuideUnplayed(LandingPageSettings settings, Guid pluginId, GuideAnswers answers)
            => GuideShelf(settings, pluginId, answers, "Not played yet", SortingField.DateAdded, 16, rule => rule.NeverPlayedOnly = true);

        private static GridNode GuideWidget(Guid pluginId, string id, string title)
        {
            var node = Widget(id, pluginId); Decorate(node, title);
            return node;
        }

        // The first shelf under the featured game: recent games, or unplayed ones when only discovering was picked.
        private static GridNode GuideMainShelf(LandingPageSettings settings, Guid pluginId, GuideAnswers answers)
            => !answers.Wants(GuideInterests.Continue) && answers.Wants(GuideInterests.Discover) ? GuideUnplayed(settings, pluginId, answers) : GuideRecent(settings, pluginId, answers);

        private static GridNode GuideRandomGame(Guid pluginId) => GuideWidget(pluginId, "RandomGame", "Pick a game for me");

        private static GridNode GuideChart(Guid pluginId)
        {
            var node = GuideWidget(pluginId, "LibraryChart", "Playtime by source");
            node.ViewProperties.LibraryStatisticsSettings = Chart(StatisticsBreakdown.Sources, StatisticsMetric.Playtime, StatisticsChartStyle.Bars);
            return node;
        }

        // ---- widgets built on other extensions ----

        private const int GuideRowWidgets = 4;
        private static readonly (GuideExtensions Extension, string ViewId, string Title, bool PerGame)[] extensionWidgets =
        {
            (GuideExtensions.Trailers, "GameTrailer", "Trailer", true),
            (GuideExtensions.Screenshots, "GameScreenshots", "Screenshots", true),
            (GuideExtensions.HowLongToBeat, "HowLongToBeatTimes", "How long to beat", true),
            (GuideExtensions.News, "SteamNews", "Steam news", true),
            (GuideExtensions.Activity, "WeeklyActivity", "Your week", false),
            (GuideExtensions.Wrapped, "PlayniteWrapped", "Playnite Wrapped", false),
            (GuideExtensions.Music, "MusicNowPlaying", "Now playing", false)
        };
        // The song belongs to no game and no period: with several pages it is a strip under the home page.
        private static GridNode WithMusic(Guid pluginId, GuideAnswers answers, GridNode content)
            => (answers.Extensions & GuideExtensions.Music) == 0 ? content
                : Stack(Orientation.Vertical, Weight(content, 1), Height(GuideWidget(pluginId, "MusicNowPlaying", "Now playing"), 118));
        private static List<(GuideExtensions Extension, string ViewId, string Title, bool PerGame)> Picked(GuideAnswers answers)
            => extensionWidgets.Where(item => (answers.Extensions & item.Extension) != 0).ToList();
        private static bool MorePages(GuideAnswers answers) => answers.Providers.Count > 0 || Picked(answers).Count > GuideRowWidgets;

        // One or two columns, the first one taking the odd widget.
        private static GridNode GuideColumns(IReadOnlyList<GridNode> nodes)
        {
            foreach (var node in nodes) Weight(node, 1);
            if (nodes.Count == 1) return nodes[0];
            var first = (nodes.Count + 1) / 2;
            GridNode Column(IEnumerable<GridNode> part) { var list = part.ToArray(); return list.Length == 1 ? list[0] : Split(Orientation.Vertical, 1, list); }
            return Split(Orientation.Horizontal, 1, Column(nodes.Take(first)), Column(nodes.Skip(first)));
        }

        // Widgets about one game get the library list beside them to choose it.
        private static void GuideExtensionPage(LandingPageSettings settings, Guid pluginId, GuideAnswers answers, string name, IReadOnlyList<(GuideExtensions Extension, string ViewId, string Title, bool PerGame)> items)
        {
            if (items.Count == 0) return;
            var widgets = GuideColumns(items.Select(item => GuideWidget(pluginId, item.ViewId, item.Title)).ToList());
            AddPage(settings, name, Stack(Orientation.Vertical, GuideHeader(pluginId, answers), items.Any(item => item.PerGame)
                ? Split(Orientation.Horizontal, 1, Width(LibraryList(pluginId, "My library"), 300), widgets) : widgets));
        }

        private static void GuideProviderPages(LandingPageSettings settings, Guid pluginId, GuideAnswers answers)
        {
            foreach (var provider in answers.Providers.Where(item => item.Views.Count > 0))
                AddPage(settings, provider.Name, Stack(Orientation.Vertical, GuideHeader(pluginId, answers),
                    GuideColumns(provider.Views.Select(view => GuideWidget(view.PluginId, view.ViewId, view.Name)).ToList())));
        }

        // Everything about the game chosen in the list: StartPage's own details and what the extensions add.
        private static void GuideDetailsPage(LandingPageSettings settings, Guid pluginId, GuideAnswers answers, IReadOnlyList<(GuideExtensions Extension, string ViewId, string Title, bool PerGame)> items)
        {
            GridNode Detail(string id, string title) => GameWidget(pluginId, id, title, FeaturedGameSource.SelectedGame);
            GridNode[] Row(params GuideExtensions[] wanted) => items.Where(item => wanted.Contains(item.Extension)).Select(item => Weight(GuideWidget(pluginId, item.ViewId, item.Title), 1)).ToArray();
            void Add(List<GridNode> column, GridNode[] row, double weight)
            {
                if (row.Length > 0) column.Add(Weight(row.Length == 1 ? row[0] : Split(Orientation.Horizontal, 1, row), weight));
            }
            var pictures = new List<GridNode> { Weight(Detail("GameDetailArtwork", ""), 1.2) };
            Add(pictures, Row(GuideExtensions.Trailers, GuideExtensions.Screenshots), 1);
            var facts = new List<GridNode> { Weight(Detail("GameDetailDescription", "About this game"), 1), Weight(Detail("GameDetailDetails", "Details"), 1) };
            Add(facts, Row(GuideExtensions.HowLongToBeat, GuideExtensions.News), 1);
            AddPage(settings, "Game details", Stack(Orientation.Vertical, GuideHeader(pluginId, answers), Split(Orientation.Horizontal, 1, Width(LibraryList(pluginId, "My library"), 300),
                Weight(Stack(Orientation.Vertical, Height(Detail("GameDetailTitle", ""), 112),
                    Split(Orientation.Horizontal, 1, Weight(pictures.Count == 1 ? pictures[0] : Stack(Orientation.Vertical, pictures.ToArray()), 1.3), Weight(Stack(Orientation.Vertical, facts.ToArray()), 1)),
                    Height(Detail("GameDetailActions", ""), 112)), 1))));
        }

        // ---- arrangements ----

        private static void GuideSinglePage(LandingPageSettings settings, Guid pluginId, GuideAnswers answers)
        {
            var center = new List<GridNode> { Weight(GuideHero(pluginId, answers), 1.6), Weight(GuideMainShelf(settings, pluginId, answers), 1) };
            if (answers.Wants(GuideInterests.Continue) && answers.Wants(GuideInterests.Discover)) center.Add(Weight(GuideUnplayed(settings, pluginId, answers), 1));
            var extras = Picked(answers);
            if (extras.Count > 0) center.Add(Split(Orientation.Horizontal, 1.1, extras.Take(GuideRowWidgets).Select(item => Weight(GuideWidget(pluginId, item.ViewId, item.Title), 1)).ToArray()));
            var columns = new List<GridNode>();
            if (answers.Wants(GuideInterests.Library) || answers.Style == GuideStyle.Launcher) columns.Add(Width(LibraryList(pluginId, "My library"), 300));
            columns.Add(Weight(Stack(Orientation.Vertical, center.ToArray()), 3));
            var side = new List<GridNode>();
            if (answers.Wants(GuideInterests.Statistics)) side.Add(Weight(Statistics(pluginId, false), 1));
            if (answers.Wants(GuideInterests.Achievements)) side.Add(Weight(GuideWidget(pluginId, "RecentAchivements", "Recent unlocks"), 1.6));
            if (side.Count > 0) columns.Add(Weight(Stack(Orientation.Vertical, side.ToArray()), 1));
            AddPage(settings, "Home", Stack(Orientation.Vertical, GuideHeader(pluginId, answers), Split(Orientation.Horizontal, 1, columns.ToArray())));
            GuideExtensionPage(settings, pluginId, answers, "More", extras.Skip(GuideRowWidgets).ToList());
            GuideProviderPages(settings, pluginId, answers);
        }

        private static void GuidePages(LandingPageSettings settings, Guid pluginId, GuideAnswers answers)
        {
            var home = Stack(Orientation.Vertical, Weight(GuideHero(pluginId, answers), 1.6), Weight(GuideMainShelf(settings, pluginId, answers), 1));
            AddPage(settings, "Home", Stack(Orientation.Vertical, GuideHeader(pluginId, answers), answers.Style == GuideStyle.Launcher
                ? Split(Orientation.Horizontal, 1, Width(LibraryList(pluginId, "My library"), 300), Weight(WithMusic(pluginId, answers, home), 1)) : Weight(WithMusic(pluginId, answers, home), 1)));
            GuideTopicPages(settings, pluginId, answers);
        }

        private static void GuideSpotlight(LandingPageSettings settings, Guid pluginId, GuideAnswers answers)
        {
            AddPage(settings, "Home", Stack(Orientation.Vertical, GuideHeader(pluginId, answers),
                Weight(WithMusic(pluginId, answers, Stack(Orientation.Vertical, Weight(GuideHero(pluginId, answers), 3), Weight(GuideMainShelf(settings, pluginId, answers), 1.3))), 1)));
            GuideTopicPages(settings, pluginId, answers);
        }

        // The "Fullscreen layers" area: covers (or, from the couch, the large game browser) over the artwork of the current game.
        private static void GuideLayers(LandingPageSettings settings, Guid pluginId, GuideAnswers answers)
        {
            var trailers = (answers.Extensions & GuideExtensions.Trailers) != 0;
            GridNode area;
            if (answers.Style == GuideStyle.Couch)
            {
                var browser = new LauncherSettings { Layout = LauncherLayout.Bottom, TileSize = 130, Portrait = true, PreviewTrailer = trailers, ShowFilters = false, Shade = .3 };
                if (answers.Theme != null) browser.Accent = answers.Theme.Accent;
                area = FullscreenLayers(settings, pluginId, browser);
            }
            else
            {
                area = FullscreenLayers(settings, pluginId, null);
                var rule = settings.ShelveInstanceSettings[area.Children[0].ViewProperties.InstanceId].ShelveProperties[0];
                rule.Name = "Continue playing";
                if (!answers.Wants(GuideInterests.Continue) && answers.Wants(GuideInterests.Discover)) { rule.Name = "Not played yet"; rule.SortBy = SortingField.DateAdded; rule.NeverPlayedOnly = true; }
                var backdrop = area.Children[1].ViewProperties.LauncherSettings;
                backdrop.PreviewTrailer = trailers; backdrop.Shade = .3;
                if (answers.Theme != null) backdrop.Accent = answers.Theme.Accent;
            }
            AddPage(settings, "Home", Stack(Orientation.Vertical, GuideHeader(pluginId, answers), Weight(WithMusic(pluginId, answers, area), 1)));
            var page = settings.DashboardPages.Last();
            page.EdgeToEdge = true;
            if (answers.Style == GuideStyle.Couch) page.ShowInputHints = page.CenterFocusedGame = true;
            GuideTopicPages(settings, pluginId, answers);
        }

        private static void GuideTopicPages(LandingPageSettings settings, Guid pluginId, GuideAnswers answers)
        {
            void Page(string name, params GridNode[] content)
                => AddPage(settings, name, Stack(Orientation.Vertical, new[] { GuideHeader(pluginId, answers) }.Concat(content).ToArray()));

            var extras = Picked(answers);
            var periods = extras.Where(item => !item.PerGame && item.Extension != GuideExtensions.Music).ToList();
            // Browsing and reading about one game are two pages: covers with filters, and everything about the chosen game.
            if (answers.Wants(GuideInterests.Library))
                Page("Library", GameFilters(pluginId), Weight(GuideShelf(settings, pluginId, answers, "All games", SortingField.Name, LauncherLibraryGameLimit,
                    rule => { rule.DisplayStyle = ShelfDisplayStyle.CoverGrid; rule.ShowInstallationStatus = true; rule.UnlimitedGames = true; }), 1));
            var perGame = extras.Where(item => item.PerGame).ToList();
            if (perGame.Count > 0 || answers.Wants(GuideInterests.Library)) GuideDetailsPage(settings, pluginId, answers, perGame);
            foreach (var topic in GuideTopics(answers))
                switch (topic)
                {
                    case GuideInterests.Discover:
                        Page("Discover", Split(Orientation.Horizontal, 1, Weight(GuideShelf(settings, pluginId, answers, "Not played yet", SortingField.DateAdded, 40,
                                rule => { rule.NeverPlayedOnly = true; rule.DisplayStyle = ShelfDisplayStyle.CoverGrid; rule.ShowInstallationStatus = true; }), 2),
                            Weight(GuideRandomGame(pluginId), 1)),
                            Weight(GuideShelf(settings, pluginId, answers, "Recently added", SortingField.DateAdded, 14), .7));
                        break;
                    case GuideInterests.Achievements:
                        Page("Achievements", Split(Orientation.Horizontal, 1, Weight(GuideWidget(pluginId, "AchievementProgress", "Achievement progress"), 1.4),
                            Weight(Stack(Orientation.Vertical, Weight(GuideWidget(pluginId, "RecentAchivements", "Recent unlocks"), 1),
                                Weight(GuideWidget(pluginId, "AchievementFinishNext", "Finish next"), 1)), 1)));
                        break;
                    case GuideInterests.Statistics:
                        var statistics = Split(Orientation.Horizontal, 1, Weight(Statistics(pluginId, true), 1), Weight(GuideChart(pluginId), 1.4));
                        if (periods.Count == 0) Page("Statistics", statistics);
                        else Page("Statistics", statistics, GuideColumns(periods.Select(item => GuideWidget(pluginId, item.ViewId, item.Title)).ToList()));
                        break;
                }
            if (!answers.Wants(GuideInterests.Statistics)) GuideExtensionPage(settings, pluginId, answers, "Activity", periods);
            GuideProviderPages(settings, pluginId, answers);
        }
    }
}
