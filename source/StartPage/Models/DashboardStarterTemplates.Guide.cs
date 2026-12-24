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
    public enum GuideArrangement { SinglePage, PagePerTopic, Own }
    // Step 25.19: the shelf under the featured game: covers side by side, or banners behind each other.
    public enum GuideShelfLook { Row, Stack }
    public enum GuideBackground { Artwork, SoftArtwork, Plain, Keep }
    public enum GuidePicture { LastPlayed, Pointed, Random, File }

    // Step 25.16: what the user picked in the welcome guide.
    public sealed class GuideAnswers
    {
        public GuideInterests Interests { get; set; } = GuideInterests.Continue;
        public GuideStyle Style { get; set; }
        public GuideArrangement Arrangement { get; set; }
        public GuideShelfLook Shelf { get; set; }
        // The pages the user filled, for GuideArrangement.Own.
        public IReadOnlyList<GuidePagePlan> Pages { get; set; } = new GuidePagePlan[0];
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
        // HowLongToBeat's own StartPage widgets, used next to StartPage's one when HowLongToBeat was picked.
        public IReadOnlyList<StartPageViewArgs> HowLongToBeatViews { get; set; } = new StartPageViewArgs[0];
        // The parts the installed extensions offer to themes ("extension id/part"); only these are placed.
        public ISet<string> Elements { get; set; } = new HashSet<string>();
        // How the widgets of those extensions look; null keeps what each page suggests.
        public GuideWidgetLooks Looks { get; set; }
        // Null leaves Playnite's sidebar alone. Not part of the generated dashboards: profiles do not carry the sidebar.
        public GuideSidebar Sidebar { get; set; }
        // Where Playnite's menu button (the sidebar's logo) goes; null = where it is now.
        public LogoPlacement? MenuButton { get; set; }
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
            var made = GuideArrangements(answers, context, pluginId);
            // Pages the user filled come first, also from the couch.
            if (answers.Arrangement != GuideArrangement.Own || !answers.Pages.Any(page => page.Keys.Count > 0)) return made;
            return new[] { BuildGuide("own", "My own pages", "The pages with what you put on them.", answers, context, pluginId, GuideOwnPages) }.Concat(made).ToList();
        }

        private static IReadOnlyList<DashboardStarterTemplate> GuideArrangements(GuideAnswers answers, LandingPageSettings context, Guid pluginId)
        {
            var single = BuildGuide("single", "Everything on one page", "All your topics side by side on a single page." + (answers.Wants(GuideInterests.Statistics) ? " The charts of your library get a page of their own." : "") + (answers.Extensions != GuideExtensions.None || answers.Providers.Count > 0 ? " Your extensions also get pages of their own." : ""), answers, context, pluginId, GuideSinglePage);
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
                page.StarterKey = GuidePrefix + key; answers.Looks?.Apply(page);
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
            rule.GroupBy = RuleGrouping(rule.SortBy, rule.DisplayStyle); // the setup can choose another style
            return LauncherShelves(settings, pluginId, "", rule);
        }

        private static GridNode GuideRecent(LandingPageSettings settings, Guid pluginId, GuideAnswers answers)
            => GuideShelf(settings, pluginId, answers, "Continue playing", SortingField.LastActivity, 12, rule => { rule.ShowLastPlayed = true; GuideStack(rule, answers); });
        private static GridNode GuideUnplayed(LandingPageSettings settings, Guid pluginId, GuideAnswers answers)
            => GuideShelf(settings, pluginId, answers, "Not played yet", SortingField.DateAdded, 16, rule => { rule.NeverPlayedOnly = true; GuideStack(rule, answers); });

        // The banner stack, with the short info line of the "Continue playing" shelf preset.
        private static void GuideStack(ShelveProperties rule, GuideAnswers answers)
        {
            if (answers.Shelf != GuideShelfLook.Stack) return;
            rule.DisplayStyle = ShelfDisplayStyle.CardStack; rule.GroupBy = GroupingField.None; rule.TitleDisplay = ShelfTitleDisplay.Default;
            rule.StackWidth = answers.Style == GuideStyle.Couch ? 700 : 460;
            rule.ShowPlaytime = !rule.NeverPlayedOnly; rule.ShowInfoLabels = false; rule.InfoOrder = "LastPlayed,Playtime"; rule.InfoLayout = ShelfInfoLayout.Row;
            rule.InfoDateFormat = ShelfInfoDateFormat.Relative; rule.PlaytimeFormat = ShelfPlaytimeFormat.HoursMinutes;
        }

        private static GridNode GuideWidget(Guid pluginId, string id, string title)
        {
            var node = Widget(id, pluginId); Decorate(node, title);
            return node;
        }

        // The first shelf under the featured game: recent games, or unplayed ones when only discovering was picked.
        private static GridNode GuideMainShelf(LandingPageSettings settings, Guid pluginId, GuideAnswers answers)
            => !answers.Wants(GuideInterests.Continue) && answers.Wants(GuideInterests.Discover) ? GuideUnplayed(settings, pluginId, answers) : GuideRecent(settings, pluginId, answers);

        private static GridNode GuideRandomGame(Guid pluginId) => GuideWidget(pluginId, "RandomGame", "Pick a game for me");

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

        // One to three columns, the first ones taking the odd widgets.
        private static GridNode GuideColumns(IReadOnlyList<GridNode> nodes)
        {
            foreach (var node in nodes) Weight(node, 1);
            if (nodes.Count == 1) return nodes[0];
            var count = nodes.Count > 4 ? 3 : 2; var columns = new List<GridNode>(); var used = 0;
            for (var left = count; left > 0; left--)
            {
                var part = nodes.Skip(used).Take((nodes.Count - used + left - 1) / left).ToArray(); used += part.Length;
                columns.Add(part.Length == 1 ? part[0] : Split(Orientation.Vertical, 1, part));
            }
            return Split(Orientation.Horizontal, 1, columns.ToArray());
        }

        // Step 25.18 (owner request): the pages of the picked extensions. Every page is named after what it shows and holds
        // more than the small widgets on the home page, also the parts the extensions offer to themes.
        private static bool Has(GuideAnswers answers, GuideExtensions extension) => (answers.Extensions & extension) != 0;

        // Null when the installed version does not offer the part.
        private static GridNode GuideElement(Guid pluginId, GuideAnswers answers, Guid extension, string element, string title)
        {
            if (!answers.Elements.Contains(GuideParts.Key(extension, element))) return null;
            var node = GuideWidget(pluginId, "ExtensionElement", title); var options = node.ViewProperties.ExtensionElementSettings;
            options.ExtensionId = extension; options.ElementName = element;
            return node;
        }

        // On a page with the library list, everything is about the game chosen there, not about one pointed at on another page.
        private static GridNode OfChosenGame(GridNode node)
        {
            var view = node?.ViewProperties;
            switch (view?.ViewId)
            {
                case "GameTrailer": view.TrailerSettings.Source = ExtensionGameSource.Selected; break;
                case "GameScreenshots": view.ScreenshotsSettings.Source = ExtensionGameSource.Selected; break;
                case "HowLongToBeatTimes": view.HowLongToBeatSettings.Source = ExtensionGameSource.Selected; break;
                case "SteamNews": view.SteamNewsSettings.Source = ExtensionGameSource.Selected; break;
                case "ExtensionElement": view.ExtensionElementSettings.Source = ExtensionGameSource.Selected; break;
            }
            return node;
        }

        private static GridNode BesideLibrary(Guid pluginId, GridNode content)
            => Split(Orientation.Horizontal, 1, Width(LibraryList(pluginId, "My library"), 300), Weight(content, 1));
        private static GridNode[] Found(params GridNode[] nodes) => nodes.Where(node => node != null).ToArray();

        // onHome: the widgets the home page already has, so a page never repeats only those.
        private static void GuideExtensionPages(LandingPageSettings settings, Guid pluginId, GuideAnswers answers, ISet<string> onHome)
        {
            void Page(string name, GridNode content) => AddPage(settings, name, Stack(Orientation.Vertical, GuideHeader(pluginId, answers), Weight(content, 1)));

            bool trailers = Has(answers, GuideExtensions.Trailers), screenshots = Has(answers, GuideExtensions.Screenshots);
            if (trailers || screenshots)
            {
                var media = new List<GridNode>();
                if (trailers)
                {
                    var trailer = OfChosenGame(GuideWidget(pluginId, "GameTrailer", "Trailer"));
                    trailer.ViewProperties.TrailerSettings.PreferMicro = false; trailer.ViewProperties.TrailerSettings.ShowControls = true;
                    media.Add(Weight(trailer, 1.5));
                }
                if (screenshots)
                {
                    var pictures = OfChosenGame(GuideWidget(pluginId, "GameScreenshots", "Screenshots"));
                    pictures.ViewProperties.ScreenshotsSettings.Layout = trailers ? ScreenshotLayout.Strip : ScreenshotLayout.Grid;
                    media.Add(Weight(pictures, 1));
                }
                Page(trailers && screenshots ? "Trailers and screenshots" : trailers ? "Trailers" : "Screenshots", BesideLibrary(pluginId, media.Count == 1 ? media[0] : Stack(Orientation.Vertical, media.ToArray())));
            }
            if (Has(answers, GuideExtensions.News))
            {
                var news = Weight(OfChosenGame(GuideWidget(pluginId, "SteamNews", "Steam news")), 1);
                var players = OfChosenGame(GuideElement(pluginId, answers, Utils.ExtensionCatalog.NewsViewerId, "PlayersInGameViewerControl", "Playing now on Steam"));
                Page("News", BesideLibrary(pluginId, players == null ? news : Stack(Orientation.Vertical, Height(players, 130), news)));
            }

            var own = Has(answers, GuideExtensions.HowLongToBeat) ? answers.HowLongToBeatViews.Take(2).Select(view => GuideWidget(view.PluginId, view.ViewId, view.Name)).ToList() : new List<GridNode>();
            if (Has(answers, GuideExtensions.Activity))
            {
                Page("Activity", ActivityOverview(pluginId, new[] { GuideWidget(pluginId, "WeeklyActivity", "Your week") }.Concat(own).ToList()));
                var charts = Found(OfChosenGame(GuideElement(pluginId, answers, GuideParts.GameActivityId, "PluginChartTime", "Playtime of the game")),
                    OfChosenGame(GuideElement(pluginId, answers, GuideParts.GameActivityId, "PluginChartLog", "Performance of the game")));
                if (charts.Length > 0) Page("Game activity", GameActivityPage(pluginId, charts));
            }
            else if (own.Any(node => !onHome.Contains(node.ViewProperties.ViewId))) Page("Activity", GuideColumns(own));

            if (Has(answers, GuideExtensions.Wrapped))
            {
                Page("Wrapped", GuideWrapped(pluginId));
            }
            if (Has(answers, GuideExtensions.Music))
            {
                var parts = Found(GuideElement(pluginId, answers, Utils.ExtensionCatalog.UniPlaySongId, "SpectrumVisualizer", "Visualizer"),
                    GuideElement(pluginId, answers, Utils.ExtensionCatalog.UniPlaySongId, "GameRecentTracks", "Recent tracks of the game"));
                if (parts.Length > 0 || !onHome.Contains("MusicNowPlaying"))
                {
                    var song = GuideWidget(pluginId, "MusicNowPlaying", "Now playing");
                    song.ViewProperties.NowPlayingSettings.Layout = NowPlayingLayout.Card; song.ViewProperties.NowPlayingSettings.CoverSize = 260;
                    Page("Music", parts.Length == 0 ? Weight(song, 1) : Split(Orientation.Horizontal, 1, Weight(song, 1), Weight(parts.Length == 1 ? parts[0] : Split(Orientation.Vertical, 1, parts), 1)));
                }
            }
            foreach (var provider in answers.Providers)
            {
                foreach (var page in provider.Pages()) Page(page.Name, GuideColumns(page.Views.Select(view => GuideWidget(view.PluginId, view.ViewId, view.Name)).ToList()));
                if (!provider.IsPlayniteAchievements) continue;
                var game = GuideGameAchievements(pluginId, answers, provider.Views[0].PluginId, true);
                if (game != null) Page("Game achievements", BesideLibrary(pluginId, game));
            }
        }

        private static GridNode GuideWrapped(Guid pluginId)
        {
            GridNode Period(WrappedPeriod period, string title) { var node = GuideWidget(pluginId, "PlayniteWrapped", title); node.ViewProperties.WrappedSettings.Period = period; return node; }
            return Split(Orientation.Horizontal, 1, Weight(Period(WrappedPeriod.Year, "Your year"), 1.3), Weight(Period(WrappedPeriod.Month, "This month"), 1), Weight(Period(WrappedPeriod.Week, "This week"), 1));
        }

        // Null when the installed version does not offer the list.
        private static GridNode GuideGameAchievements(Guid pluginId, GuideAnswers answers, Guid owner, bool chosen)
        {
            GridNode Part(string element, string title) { var node = GuideElement(pluginId, answers, owner, element, title); return chosen ? OfChosenGame(node) : node; }
            var list = Part("AchievementDataGrid", "Achievements of the game"); var side = Found(Part("AchievementPieChart", "Rarity"), Part("AchievementBarChart", "Unlocked over time"));
            return list == null || side.Length == 0 ? list : Split(Orientation.Horizontal, 1, Weight(list, 1.8), Weight(side.Length == 1 ? side[0] : Split(Orientation.Vertical, 1, side), 1));
        }

        // Not made from the answers: a ready-made dashboard of everything the installed extensions offer.
        public const string ExtensionsKey = "extensions";
        public static DashboardStarterTemplate CreateForExtensions(GuideAnswers installed, LandingPageSettings context, Guid pluginId)
        {
            if (installed.Extensions == GuideExtensions.None && installed.Providers.Count == 0) return null;
            var template = BuildGuide(ExtensionsKey, "Your extensions", "Made from the extensions you have installed: a home page with their widgets, and a page for each of them.", installed, context, pluginId, GuideSinglePage);
            template.Key = ExtensionsKey; template.Profile.Name = template.Name;
            foreach (var page in template.Profile.Snapshot.Pages) page.StarterKey = ExtensionsKey;
            return template;
        }

        // Everything about the game chosen in the list: StartPage's own details and what the extensions add.
        private static void GuideDetailsPage(LandingPageSettings settings, Guid pluginId, GuideAnswers answers, IReadOnlyList<(GuideExtensions Extension, string ViewId, string Title, bool PerGame)> items)
        {
            GridNode Detail(string id, string title) => GameWidget(pluginId, id, title, FeaturedGameSource.SelectedGame);
            GridNode[] Row(params GuideExtensions[] wanted) => items.Where(item => wanted.Contains(item.Extension)).Select(item => Weight(OfChosenGame(GuideWidget(pluginId, item.ViewId, item.Title)), 1)).ToArray();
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
            var perGame = extras.Where(item => item.PerGame).ToList();
            if (perGame.Count > 0) GuideDetailsPage(settings, pluginId, answers, perGame);
            // The home page has room for the totals only.
            if (answers.Wants(GuideInterests.Statistics)) AddPage(settings, "Statistics", Stack(Orientation.Vertical, GuideHeader(pluginId, answers), StatisticsPage(pluginId, Has(answers, GuideExtensions.Activity))));
            GuideExtensionPages(settings, pluginId, answers, new HashSet<string>(extras.Take(GuideRowWidgets).Select(item => item.ViewId)));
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
                rule.ShowLastPlayed = answers.Shelf == GuideShelfLook.Stack && !rule.NeverPlayedOnly; GuideStack(rule, answers); rule.GroupBy = RuleGrouping(rule.SortBy, rule.DisplayStyle);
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
                        Page("Statistics", StatisticsPage(pluginId, Has(answers, GuideExtensions.Activity)));
                        break;
                }
            GuideExtensionPages(settings, pluginId, answers, new HashSet<string> { "MusicNowPlaying" });
        }
    }
}
