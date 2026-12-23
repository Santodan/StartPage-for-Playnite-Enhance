using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Controls;
using LandingPage.Models.Layout;
using LandingPage.Settings;

namespace LandingPage.Models
{
    // Step 25.13 (owner request: dashboard themes that rebuild a launcher's layout, not only its colors): launcher
    // dashboards. Each one lays out existing widgets (and the new Game library list) where that launcher puts them, with
    // its dashboard theme (colors, shapes, toolbar, shelves, popup, transition, tint) already applied. They are starters
    // with the key "launcher-<theme key>", applied like any starter (add the pages, or replace the dashboard, with a backup
    // profile first) and refreshed by Update my pages. Only colors and placements are borrowed: no logos or artwork.
    public static partial class DashboardStarterTemplates
    {
        public const string LauncherPrefix = "launcher-";
        private const int LauncherLibraryGameLimit = 200;
        private static readonly string[] launcherKeys = { "steam", "epic", "gog", "xbox", "playstation", "switch", "big-picture" };

        private static readonly (string Key, string Name, LauncherLayout Layout, string Theme, string Description)[] fullscreenPresets =
        {
            ("console-home", "Console home", LauncherLayout.Top, "playstation", "Square tiles above game artwork, logo and launch controls."),
            ("cinema", "Cinema", LauncherLayout.Bottom, "big-picture", "Portrait covers below a spotlight with muted local trailer previews."),
            ("vertical", "Vertical library", LauncherLayout.Left, "gog", "A vertical rail alongside the selected game's details and actions."),
            ("gallery", "Cover gallery", LauncherLayout.Grid, "steam", "A searchable wall of portrait covers with a separate details screen.")
        };

        private static void AddBrowserPage(LandingPageSettings settings, Guid pluginId,
            (string Key, string Name, LauncherLayout Layout, string Theme, string Description) preset)
        {
            var options = new LauncherSettings();
            options.Layout = preset.Layout;
            options.TileSize = preset.Layout == LauncherLayout.Grid ? 138 : 110;
            options.Portrait = preset.Layout == LauncherLayout.Bottom || preset.Layout == LauncherLayout.Grid;
            options.PreviewTrailer = preset.Layout == LauncherLayout.Bottom;
            options.ShowFilters = false;
            options.Shade = preset.Layout == LauncherLayout.Grid ? .68 : .27;
            options.Accent = DashboardThemes.Launchers.First(theme => theme.Key == preset.Theme).Accent;
            var browser = FullscreenLayers(settings, pluginId, preset.Layout == LauncherLayout.Top ? null : options);
            if (preset.Layout == LauncherLayout.Top)
            {
                var shelf = settings.ShelveInstanceSettings[browser.Children[0].ViewProperties.InstanceId].ShelveProperties[0];
                shelf.UseCustomAspectRatio = true;
                shelf.CoverAspectRatio = 1;
                shelf.UseCustomCoverWidth = true;
                shelf.CoverWidth = 120;
                shelf.ShowShelfName = false;
                browser.Children[1].ViewProperties.LauncherSettings.Shade = options.Shade;
            }
            var layout = Stack(Orientation.Vertical, PageTabs(pluginId), GameFilters(pluginId), Weight(browser, 1));
            AddPage(settings, HomeName(preset.Name), layout);
            var page = settings.DashboardPages.Last();
            page.HideCaption = page.AutoHideSidebar = page.EdgeToEdge = true;
            page.ShowInputHints = page.CenterFocusedGame = true;
            page.LauncherBarOpacity = .45;
        }

        internal static string OriginalLauncherName(string key)
            => fullscreenPresets.FirstOrDefault(preset => LauncherPrefix + preset.Key == key).Name;

        private static string HomeName(string name) => "Home - " + (name == "Console home" ? "Console" : name);

        // A layered panel uses ordinary widgets, so their settings, lifetime and
        // profile ownership are exactly the same as for a split dashboard.
        internal static GridNode FullscreenLayers(LandingPageSettings settings, Guid pluginId, LauncherSettings browser)
        {
            var backdrop = Widget("LauncherSpotlight", pluginId);
            backdrop.Padding = 0;
            backdrop.ViewProperties.ShowLabel = false;
            GridNode foreground;
            if (browser == null)
            {
                var rule = LauncherRule("Games", SortingField.LastActivity, 20, ShelfDisplayStyle.CoverRow);
                rule.TitleDisplay = ShelfTitleDisplay.Hide;
                foreground = LauncherShelves(settings, pluginId, "", rule);
                foreground.ViewProperties.Appearance.Enabled = false;
                backdrop.ViewProperties.LauncherSettings.FollowShelf = true;
            }
            else
            {
                foreground = Widget("LauncherRail", pluginId);
                foreground.ViewProperties.ShowLabel = false;
                foreground.ViewProperties.LauncherSettings = DashboardProfiles.Clone(browser);
                backdrop.ViewProperties.LauncherSettings = DashboardProfiles.Clone(browser);
            }
            GridNode layers;
            switch (browser?.Layout ?? LauncherLayout.Top)
            {
                case LauncherLayout.Bottom:
                    layers = Stack(Orientation.Vertical, Weight(backdrop, 1), Height(foreground, browser.TileSize * (browser.Portrait ? 1.45 : 1) + 60));
                    layers.BackgroundLayer = BackgroundPanel.First;
                    return layers;
                case LauncherLayout.Left:
                    layers = Stack(Orientation.Horizontal, Width(foreground, browser.TileSize + 70), Weight(backdrop, 1));
                    break;
                case LauncherLayout.Grid:
                    layers = Stack(Orientation.Horizontal, Weight(foreground, 3), Weight(backdrop, 2));
                    break;
                default:
                    layers = Stack(Orientation.Vertical, Weight(foreground, 1), Weight(backdrop, 2));
                    break;
            }
            layers.BackgroundLayer = BackgroundPanel.Last;
            return layers;
        }

        private static GridNode GameFilters(Guid pluginId)
        {
            var node = Widget("GameFilters", pluginId);
            node.ViewProperties.ShowLabel = false;
            node.Size = System.Windows.GridLength.Auto;
            return node;
        }

        private static GridNode PageTabs(Guid pluginId)
        {
            var tabs = Widget("PageTabs", pluginId);
            tabs.ViewProperties.ShowLabel = false;
            return Height(tabs, 64);
        }

        public static IReadOnlyList<DashboardStarterTemplate> CreateLaunchers(LandingPageSettings context, Guid builtinPluginId)
            => launcherKeys.Concat(fullscreenPresets.Select(preset => preset.Key))
                .Select(key => Build(LauncherPrefix + key, context, builtinPluginId)).ToList();

        // A shelf rule for launcher pages: a click shows the game on the dashboard (the game widgets follow it), a double-click plays.
        private static ShelveProperties LauncherRule(string name, SortingField sorting, int count, ShelfDisplayStyle style)
        {
            var rule = Rule(name, sorting, count, style);
            rule.ClickAction = GameClickAction.ShowOnDashboard; rule.DoubleClickAction = GameClickAction.Play;
            return rule;
        }

        private static GridNode LibraryList(Guid pluginId, string title, Action<GameLibraryListSettings> setup = null)
        {
            var node = Widget("GameLibraryList", pluginId); Decorate(node, title);
            setup?.Invoke(node.ViewProperties.GameLibraryListSettings);
            return node;
        }

        // A game widget (Featured game or Game: ...) showing the game picked on the dashboard.
        private static GridNode GameWidget(Guid pluginId, string id, string title, FeaturedGameSource source)
        {
            var node = Widget(id, pluginId); Decorate(node, title);
            var options = id == "FeaturedGame" ? node.ViewProperties.FeaturedGameSettings : node.ViewProperties.GameDetailSettings;
            options.Source = source;
            if (source == FeaturedGameSource.HoveredGame || source == FeaturedGameSource.HoveredOrSelectedGame)
                options.HoverDelayMilliseconds = 250;
            return node;
        }

        private static GridNode Width(GridNode node, double value) => Height(node, value);

        private static GridNode LauncherToolbar(Guid pluginId)
            => Height(Toolbar(pluginId), 72);

        private static GridNode LauncherNavigation(Guid pluginId, GridNode toolbar)
            => Height(Stack(Orientation.Horizontal, Weight(PageTabs(pluginId), 1), Weight(toolbar, 1)), 72);

        private static GridNode LauncherClock(Guid pluginId)
        {
            var node = Widget("DigitalClock", pluginId);
            var clock = node.ViewProperties.ClockSettings;
            clock.TimeSize = 32;
            clock.ShowDate = false;
            return Width(node, 200);
        }

        private static GridNode LauncherShelves(LandingPageSettings settings, Guid pluginId, string title, params ShelveProperties[] rules)
        {
            var node = Shelves(settings, pluginId, title, rules);
            var shelves = settings.ShelveInstanceSettings[node.ViewProperties.InstanceId];
            shelves.ShelfAlignment = System.Windows.VerticalAlignment.Stretch;
            shelves.MaxCoverWidth = 120;
            return node;
        }

        private static void LauncherBackground(LandingPageSettings settings, BackgroundImageSource source, double blur, double overlay, string baseColor, double imageOpacity = 1)
        {
            settings.BackgroundImageSource = source; settings.BlurAmount = blur; settings.OverlayOpacity = overlay; settings.NoiseOpacity = 0;
            settings.BackgroundAppearance = new BackgroundAppearanceSettings { Fit = BackgroundFit.Fill, UseBaseColor = true, BaseColor = baseColor, ImageOpacity = imageOpacity };
        }

        private static void BuildLauncher(string key, LandingPageSettings settings, Guid pluginId, DashboardStarterTemplate result)
        {
            var themeKey = key.Substring(LauncherPrefix.Length);
            var preset = fullscreenPresets.FirstOrDefault(candidate => candidate.Key == themeKey);
            if (preset.Key != null)
            {
                result.Name = HomeName(preset.Name);

                result.Description = preset.Description;
                result.Notes = "Choose a game count in Game filters. Edit the game selector and spotlight separately in Edit Mode.";
                AddBrowserPage(settings, pluginId, preset);
                ApplyStarterTheme(settings, DashboardThemes.Launchers.First(item => item.Key == preset.Theme));
                return;
            }
            var theme = DashboardThemes.Launchers.FirstOrDefault(item => item.Key == themeKey) ?? DashboardThemes.Launchers[0];
            result.Notes = "Launcher dashboards adapt to the dashboard area. Library grids start with up to 200 games; change the number in the shelf's Games settings. Click a game to show it on the dashboard, double-click to play. Everything can be changed afterwards like any page.";
            switch (themeKey)
            {
                case "steam":
                {
                    result.Name = "Steam style library";
                    result.Description = "Two pages like the Steam library: the game list on the left with the selected game's header, Steam news, recent games and favorites; and a game page with its artwork, Play, activity and details.";
                    LauncherBackground(settings, BackgroundImageSource.LastSelected, 48, .72, "#1B2838");
                    var list = LibraryList(pluginId, "", options => { options.RecentCount = 0; options.RowHeight = 26; options.IconSize = 18; });
                    var hero = GameWidget(pluginId, "FeaturedGame", "", FeaturedGameSource.SelectedGame);
                    var heroOptions = hero.ViewProperties.FeaturedGameSettings;
                    heroOptions.ShowLogo = true; heroOptions.ShowPlayButton = true; heroOptions.ShowLastPlayed = true; heroOptions.ShowPlaytime = true; heroOptions.ShowAchievements = true;
                    heroOptions.ShowDescription = false; heroOptions.ArtworkSizing = FeaturedArtworkSizing.Fill;
                    var news = Widget("SteamNews", pluginId);
                    Decorate(news, "What's New");
                    news.ViewProperties.SteamNewsSettings.Source = ExtensionGameSource.Selected;
                    news.ViewProperties.SteamNewsSettings.Layout = SteamNewsLayout.List;
                    news.ViewProperties.SteamNewsSettings.ShowSummary = false;
                    var recent = LauncherRule("Recent games", SortingField.LastActivity, 14, ShelfDisplayStyle.CoverRow); recent.ShowLastPlayed = true;
                    var favorites = LauncherRule("Favorites", SortingField.Name, 24, ShelfDisplayStyle.CoverRow); favorites.FavoritesOnly = true;
                    AddPage(settings, "Steam: Library", Stack(Orientation.Vertical, LauncherNavigation(pluginId, LauncherToolbar(pluginId)),
                        Split(Orientation.Horizontal, 1, Width(list, 300),
                            Weight(Stack(Orientation.Vertical, Split(Orientation.Horizontal, 1.6, Weight(hero, 2), Weight(news, 1)),
                                Weight(LauncherShelves(settings, pluginId, "", recent), 1),
                                Weight(LauncherShelves(settings, pluginId, "", favorites), 1)), 1))));
                    var pageList = LibraryList(pluginId, "", options => { options.RecentCount = 0; options.RowHeight = 26; options.IconSize = 18; });
                    var artwork = GameWidget(pluginId, "GameDetailArtwork", "", FeaturedGameSource.SelectedGame);
                    var actions = GameWidget(pluginId, "GameDetailActions", "", FeaturedGameSource.SelectedGame);
                    var activity = GameWidget(pluginId, "GameDetailActivity", "Activity", FeaturedGameSource.SelectedGame);
                    var description = GameWidget(pluginId, "GameDetailDescription", "About this game", FeaturedGameSource.SelectedGame);
                    description.ViewProperties.GameDetailSettings.DescriptionLength = 0;
                    var details = GameWidget(pluginId, "GameDetailDetails", "Details", FeaturedGameSource.SelectedGame);
                    AddPage(settings, "Steam: Game", Stack(Orientation.Vertical, LauncherNavigation(pluginId, LauncherToolbar(pluginId)),
                        Split(Orientation.Horizontal, 1, Width(pageList, 300),
                            Weight(Stack(Orientation.Vertical, Weight(artwork, 1.25), Height(actions, 112), Height(activity, 160),
                                Split(Orientation.Horizontal, 1.5, Weight(description, 2), Weight(details, 1))), 1))));
                    break;
                }
                case "epic":
                {
                    result.Name = "Epic Games style";
                    result.Description = "Quick Launch beside a rotating Discover feature and recent games, with a separate cover grid for your library.";
                    LauncherBackground(settings, BackgroundImageSource.LastPlayed, 60, .88, "#121212");
                    GridNode EpicPage(GridNode content)
                    {
                        var quick = LibraryList(pluginId, "Quick Launch", options =>
                        {
                            options.Filter = LibraryListFilter.Installed;
                            options.Sort = LibraryListSort.LastPlayed;
                            options.ShowFavorites = false;
                            options.RecentCount = 0;
                            options.RowHeight = 48;
                            options.IconSize = 36;
                            options.ClickAction = GameClickAction.Play;
                        });
                        var tabs = PageTabs(pluginId);
                        tabs.ViewProperties.PageTabsSettings.Vertical = true;
                        return Stack(Orientation.Vertical, LauncherToolbar(pluginId),
                            Split(Orientation.Horizontal, 1,
                                Width(Stack(Orientation.Vertical, Height(tabs, 160), Weight(quick, 1)), 250),
                                Weight(content, 1)));
                    }
                    var featured = GameWidget(pluginId, "FeaturedGame", "", FeaturedGameSource.Random);
                    var featuredOptions = featured.ViewProperties.FeaturedGameSettings;
                    featuredOptions.RotateMinutes = .25; featuredOptions.ShowLogo = true; featuredOptions.ShowPlayButton = true; featuredOptions.DescriptionLength = 220; featuredOptions.ArtworkSizing = FeaturedArtworkSizing.Fill;
                    var side = LauncherRule("Discover", SortingField.DateAdded, 6, ShelfDisplayStyle.CompactList); side.ShowSourceIcon = true;
                    var recent = LauncherRule("Recently played", SortingField.LastActivity, 12, ShelfDisplayStyle.CoverRow);
                    var added = LauncherRule("New in your library", SortingField.DateAdded, 12, ShelfDisplayStyle.CoverRow);
                    AddPage(settings, "Epic: Home", EpicPage(Stack(Orientation.Vertical,
                        Split(Orientation.Horizontal, 1.8, Weight(featured, 3), Width(LauncherShelves(settings, pluginId, "", side), 320)),
                        Weight(LauncherShelves(settings, pluginId, "", recent), 1),
                        Weight(LauncherShelves(settings, pluginId, "", added), 1))));
                    var grid = LauncherRule("Library", SortingField.Name, LauncherLibraryGameLimit, ShelfDisplayStyle.CoverGrid);
                    grid.UseCustomCoverWidth = true; grid.CoverWidth = 170; grid.ShowInstallationStatus = true; grid.ClickAction = GameClickAction.Play;
                    AddPage(settings, "Epic: Library", EpicPage(LauncherShelves(settings, pluginId, "", grid)));
                    break;
                }
                case "gog":
                {
                    result.Name = "GOG Galaxy style";
                    result.Description = "Like GOG Galaxy: your libraries (sources) on the left, library totals and the owned games grid in the middle, and the selected game's summary and ratings on the right.";
                    LauncherBackground(settings, BackgroundImageSource.LastSelected, 60, .85, "#1A1A1F");
                    var list = LibraryList(pluginId, "", options => { options.Grouping = LibraryListGrouping.Source; options.RecentCount = 0; options.ShowFavorites = true; });
                    var stats = Statistics(pluginId, false);
                    var grid = LauncherRule("Owned games", SortingField.Name, LauncherLibraryGameLimit, ShelfDisplayStyle.CoverGrid);
                    grid.ShowInstallationStatus = true; grid.ShowSourceIcon = true;
                    var summary = GameWidget(pluginId, "FeaturedGame", "", FeaturedGameSource.SelectedGame);
                    var summaryOptions = summary.ViewProperties.FeaturedGameSettings;
                    summaryOptions.ShowLogo = true; summaryOptions.ShowPlayButton = true; summaryOptions.ShowPlaytime = true; summaryOptions.ShowLastPlayed = true; summaryOptions.ShowAchievements = true; summaryOptions.DescriptionLength = 400;
                    AddPage(settings, "GOG: Owned games", Stack(Orientation.Vertical, LauncherToolbar(pluginId),
                        Split(Orientation.Horizontal, 1, Width(list, 260),
                            Weight(Stack(Orientation.Vertical, Height(stats, 200), Weight(LauncherShelves(settings, pluginId, "", grid), 1)), 2.4),
                            Split(Orientation.Vertical, 1, Weight(summary, 1),
                                Height(GameWidget(pluginId, "GameDetailScores", "Ratings", FeaturedGameSource.SelectedGame), 180)))));
                    break;
                }
                case "xbox":
                {
                    result.Name = "Xbox style";
                    result.Description = "Like the Xbox app: My library (installed games) on the left, a preview with similar games, then Jump back in and Recently added.";
                    LauncherBackground(settings, BackgroundImageSource.LastPlayed, 36, .8, "#0E0E0E");
                    var list = LibraryList(pluginId, "My library", options => { options.Filter = LibraryListFilter.Installed; options.ShowFavorites = false; options.RecentCount = 0; options.RowHeight = 40; options.IconSize = 28; });
                    var hero = GameWidget(pluginId, "FeaturedGame", "", FeaturedGameSource.HoveredOrSelectedGame);
                    var heroOptions = hero.ViewProperties.FeaturedGameSettings;
                    heroOptions.ShowLogo = true; heroOptions.ShowPlayButton = true; heroOptions.ShowPlaytime = true; heroOptions.DescriptionLength = 180; heroOptions.ArtworkSizing = FeaturedArtworkSizing.Fill;
                    var jump = LauncherRule("Jump back in", SortingField.LastActivity, 10, ShelfDisplayStyle.WideCards); jump.CardWidth = 210; jump.ShowLastPlayed = true;
                    var added = LauncherRule("Recently added", SortingField.DateAdded, 12, ShelfDisplayStyle.CoverRow);
                    AddPage(settings, "Xbox: Home", Stack(Orientation.Vertical, LauncherToolbar(pluginId),
                        Split(Orientation.Horizontal, 1, Width(list, 260), Weight(Stack(Orientation.Vertical, Split(Orientation.Horizontal, 1.6, Weight(hero, 2),
                                Weight(GameWidget(pluginId, "GameDetailSimilar", "More like this", FeaturedGameSource.HoveredOrSelectedGame), 1)),
                            Weight(LauncherShelves(settings, pluginId, "", jump), 1.2),
                            Weight(LauncherShelves(settings, pluginId, "", added), 1)), 1))));
                    break;
                }
                case "playstation":
                {
                    result.Name = "PlayStation style";
                    result.Description = "Like the PlayStation home screen: a row of game tiles across the top with the time, the hovered game's artwork filling the background, and its logo, Play button, activity and description below.";
                    LauncherBackground(settings, BackgroundImageSource.LastHovered, 0, .45, "#00163A");
                    var clock = LauncherClock(pluginId);
                    var tiles = LauncherRule("Games", SortingField.LastActivity, 14, ShelfDisplayStyle.CoverRow);
                    tiles.UseCustomAspectRatio = true; tiles.CoverAspectRatio = 1; tiles.UseCustomCoverWidth = true; tiles.CoverWidth = 130; tiles.ShowShelfName = false; tiles.TitleDisplay = ShelfTitleDisplay.Hide;
                    var logo = Widget("GameLogo", pluginId);
                    logo.ViewProperties.ShowLabel = false;
                    logo.ViewProperties.LogoSettings.Source = ExtensionGameSource.Hovered;
                    logo.ViewProperties.LogoSettings.Horizontal = System.Windows.HorizontalAlignment.Left;
                    logo.ViewProperties.LogoSettings.TextSize = 32;
                    var actions = GameWidget(pluginId, "GameDetailActions", "", FeaturedGameSource.HoveredGame);
                    var activity = GameWidget(pluginId, "GameDetailActivity", "Your progress", FeaturedGameSource.HoveredGame);
                    var description = GameWidget(pluginId, "GameDetailDescription", "", FeaturedGameSource.HoveredGame);
                    AddPage(settings, "PlayStation: Games", Stack(Orientation.Vertical,
                        Height(Stack(Orientation.Horizontal, Weight(Toolbar(pluginId), 1), clock), 72),
                        Weight(LauncherShelves(settings, pluginId, "", tiles), 1),
                        Height(logo, 150), Height(actions, 112),
                        Split(Orientation.Horizontal, 1.3, Weight(activity, 1), Weight(description, 1.4))));
                    var gamesPage = settings.DashboardPages.Last();
                    gamesPage.UseGlobalBackground = false;
                    gamesPage.CenterFocusedGame = gamesPage.ShowInputHints = true;
                    gamesPage.EdgeToEdge = true;
                    gamesPage.LauncherBarOpacity = .4;
                    break;
                }
                case "big-picture":
                {
                    result.Name = "Big Picture style";
                    result.Description = "Like a couch launcher, with large game titles, a prominent Play button and wide rows for recent, installed and favorite games.";
                    result.Notes = "Designed for reading from farther away. Select a recent game to show it above. The Library page launches games directly from its cards.";
                    LauncherBackground(settings, BackgroundImageSource.LastPlayed, 24, .6, theme.Page);

                    GridNode WideToolbar()
                    {
                        var toolbar = LauncherToolbar(pluginId);
                        var toolbarOptions = toolbar.ViewProperties.ToolbarSettings;
                        toolbarOptions.KeepOwnToolbar = true;
                        toolbarOptions.ShowLabels = true;
                        toolbarOptions.FontSize = 16;
                        toolbarOptions.IconSize = 22;
                        toolbarOptions.ButtonHeight = 42;
                        return LauncherNavigation(pluginId, toolbar);
                    }

                    var hero = GameWidget(pluginId, "FeaturedGame", "", FeaturedGameSource.SelectedGame);
                    var options = hero.ViewProperties.FeaturedGameSettings;
                    options.TitleSize = 44;
                    options.ButtonFontSize = 24;
                    options.ShowLogo = false;
                    options.ShowPlayButton = true;
                    options.ShowDescription = false;
                    options.ShowLastPlayed = true;
                    options.ArtworkSizing = FeaturedArtworkSizing.Fill;

                    var recent = LauncherRule("Continue playing", SortingField.LastActivity, 10, ShelfDisplayStyle.WideCards);
                    var installed = LauncherRule("Installed", SortingField.Name, 60, ShelfDisplayStyle.WideCards);
                    installed.InstalledOnly = true;
                    installed.ClickAction = GameClickAction.Play;
                    var favorites = LauncherRule("Favorites", SortingField.Name, 14, ShelfDisplayStyle.WideCards);
                    favorites.FavoritesOnly = true;
                    favorites.ClickAction = GameClickAction.Play;
                    foreach (var shelf in new[] { recent, installed, favorites })
                    {
                        shelf.CardWidth = 245;
                        shelf.MetadataTitleSize = 18;
                        shelf.TitleDisplay = ShelfTitleDisplay.Show;
                    }

                    AddPage(settings, "Big Picture: Home", Stack(Orientation.Vertical, WideToolbar(),
                        Weight(hero, 1.4), Weight(LauncherShelves(settings, pluginId, "", recent), 1)));
                    AddPage(settings, "Big Picture: Library", Stack(Orientation.Vertical, WideToolbar(),
                        Weight(LauncherShelves(settings, pluginId, "", installed), 1),
                        Weight(LauncherShelves(settings, pluginId, "", favorites), 1)));
                    foreach (var page in settings.DashboardPages)
                    {
                        page.UseGlobalBackground = false;
                        page.CenterFocusedGame = page.ShowInputHints = page.EdgeToEdge = true;
                    }
                    break;
                }
                case "switch":
                {
                    result.Name = "Nintendo Switch style";
                    result.Description = "Like the Switch HOME menu: a dark backdrop with subdued game artwork, a row of large square game tiles, the hovered game's name, and centered controls below.";
                    LauncherBackground(settings, BackgroundImageSource.LastHovered, 24, .3, theme.Page, .30);
                    var clock = LauncherClock(pluginId);
                    clock.ViewProperties.ClockSettings.UseCustomColors = true;
                    clock.ViewProperties.ClockSettings.TimeColor = theme.Text;
                    var header = Toolbar(pluginId);
                    var headerOptions = header.ViewProperties.ToolbarSettings;
                    headerOptions.KeepOwnToolbar = true;
                    headerOptions.Items.Clear();
                    headerOptions.Items.Add(new ToolbarEntry { Id = "page.select" });
                    var tiles = LauncherRule("Games", SortingField.LastActivity, 12, ShelfDisplayStyle.CoverRow);
                    tiles.UseCustomAspectRatio = true; tiles.CoverAspectRatio = 1; tiles.UseCustomCoverWidth = true; tiles.CoverWidth = 240; tiles.ShowShelfName = false; tiles.TitleDisplay = ShelfTitleDisplay.Hide;
                    tiles.GroupBy = GroupingField.None; tiles.ShowGroupHeaders = false;
                    tiles.ClickAction = GameClickAction.ShowOnDashboard;
                    var title = GameWidget(pluginId, "GameDetailTitle", "", FeaturedGameSource.HoveredGame);
                    var titleOptions = title.ViewProperties.GameDetailSettings;
                    titleOptions.TitleAlignment = System.Windows.TextAlignment.Center;
                    titleOptions.VerticalAlignment = System.Windows.VerticalAlignment.Center;
                    titleOptions.UseCustomTextColor = true; titleOptions.TitleColor = theme.Title; titleOptions.TextColor = theme.Text;
                    var buttons = Toolbar(pluginId);
                    var buttonOptions = buttons.ViewProperties.ToolbarSettings;
                    buttonOptions.KeepOwnToolbar = true;
                    buttonOptions.ShowLabels = true; buttonOptions.IconAboveLabel = true;
                    buttonOptions.IconSize = 32; buttonOptions.FontSize = 14; buttonOptions.Spacing = 16;
                    buttonOptions.ButtonHeight = 80; buttonOptions.ButtonPaddingX = 18; buttonOptions.ButtonPaddingY = 8;
                    buttonOptions.Groups[0].Alignment = System.Windows.HorizontalAlignment.Center;
                    buttonOptions.Items.Clear();
                    buttonOptions.Items.Add(new ToolbarEntry { Id = "page.manage", Label = "Pages" });
                    buttonOptions.Items.Add(new ToolbarEntry { Id = "profile.manage", Label = "Profiles" });
                    buttonOptions.Items.Add(new ToolbarEntry { Id = "dashboard.settings", Label = "Settings" });
                    buttonOptions.Items.Add(new ToolbarEntry { Id = "page.edit", Label = "Edit" });
                    buttonOptions.Items.Add(new ToolbarEntry { Id = "window.size", Label = "Display" });
                    AddPage(settings, "Switch: HOME", Stack(Orientation.Vertical,
                        Height(Stack(Orientation.Horizontal, Weight(header, 1), clock), 72),
                        Weight(LauncherShelves(settings, pluginId, "", tiles), 1), Height(title, 112), Height(buttons, 144)));
                    var home = settings.DashboardPages.Last();
                    home.UseGlobalBackground = false;
                    home.CenterFocusedGame = home.ShowInputHints = home.EdgeToEdge = true;
                    break;
                }
            }
            foreach (var page in settings.DashboardPages)
            {
                if (page.Layout.Enumerate().Any(node => node.ViewProperties?.ViewId == "GameShelves" || node.ViewProperties?.ViewId == "GameLibraryList"))
                    page.Layout.Children.Insert(1, GameFilters(pluginId));
            }
            ApplyStarterTheme(settings, theme);
        }

        // The starter's dashboard theme on every panel, toolbar, shelf, popup, page transition, tint and page accent.
        private static void ApplyStarterTheme(LandingPageSettings settings, DashboardTheme theme)
        {
            foreach (var page in settings.DashboardPages)
            {
                foreach (var node in page.Layout.Enumerate())
                {
                    var properties = node.ViewProperties;
                    if (properties == null) continue;
                    if (properties.Appearance?.Enabled == true)
                    {
                        theme.ApplyToPanel(properties.Appearance);
                        properties.Appearance.Padding = 6;
                        properties.Appearance.Margin = 2;
                        // Keep the panel hit area fixed while its border highlights.
                        properties.Appearance.HoverScale = 1;
                        properties.Appearance.HoverLift = 0;
                    }
                    if (properties.ViewId == "PageTabs")
                    {
                        theme.ApplyToToolbar(properties.PageTabsSettings);
                        properties.PageTabsSettings.ButtonHover = ToolbarButtonHover.None;
                    }
                    if (properties.ViewId == "ToolbarWidget")
                    {
                        theme.ApplyToToolbar(properties.ToolbarSettings);
                        properties.ToolbarSettings.ButtonHover = ToolbarButtonHover.None;
                    }
                    if (theme.Key == "switch" || theme.Key == "playstation")
                    {
                        if (properties.Appearance?.Enabled == true)
                        {
                            properties.Appearance.BackgroundOpacity = 0;
                            properties.Appearance.BorderWidth = 0;
                            properties.Appearance.Shadow = false;
                        }
                    }
                    if (properties.ViewId == "GameShelves" && settings.ShelveInstanceSettings.TryGetValue(properties.InstanceId, out var shelves))
                    {
                        foreach (var shelf in shelves.ShelveProperties)
                        {
                            theme.ApplyToShelf(shelf);
                            // Stationary covers avoid hit-test changes and copies of artwork on the overlay canvas.
                            shelf.HoverEffect = ShelfHoverEffect.None;
                            shelf.HoverGlow = true;
                            shelf.HoverReserveSpace = false;
                        }
                        theme.ApplyToPopup(shelves.Popup);
                    }
                }
                page.ThemeKey = theme.Key; page.AccentColor = theme.Accent;
                page.UseOwnTransition = true; page.Transition = new PageTransitionSettings(); theme.ApplyToTransition(page.Transition);
                theme.ApplyToBackground(page.Background.Appearance);
            }
        }
    }
}
