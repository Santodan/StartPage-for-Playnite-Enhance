using System;
using System.Collections.Generic;
using System.Linq;
using LandingPage.Models.Layout;
using LandingPage.Settings;

namespace LandingPage.Models
{
    // Step 25.16 (owner request): StartPage widgets that show another extension's data, offered by the welcome guide when
    // that extension is installed. The order is the order on the generated pages.
    [Flags]
    public enum GuideExtensions { None = 0, Trailers = 1, Screenshots = 2, HowLongToBeat = 4, News = 8, Activity = 16, Wrapped = 32, Music = 64 }

    // An extension that brings its own StartPage widgets.
    public sealed class GuideProvider
    {
        private const int PageViews = 6, MaxPages = 2;
        // Known good pages of PlayniteAchievements; any other extension shows its widgets in its own order. Its picture and
        // text widgets are empty until they are set up, so they are left out.
        private static readonly (string Name, string[] Views)[] achievementPages =
        {
            (null, new[] { "PlayniteAchievements_GameSummariesGrid", "PlayniteAchievements_RecentUnlocksGrid", "PlayniteAchievements_Showcase_Statistics", "PlayniteAchievements_Showcase_ActivityCalendar" }),
            ("Achievement showcase", new[] { "PlayniteAchievements_Showcase_Profile", "PlayniteAchievements_Showcase_DualScores", "PlayniteAchievements_CompletedGamesPie", "PlayniteAchievements_Showcase_Timeline",
                "PlayniteAchievements_Showcase_IconMosaic", "PlayniteAchievements_Showcase_NativePoints", "PlayniteAchievements_Showcase_ScreenshotSlideshow" }),
            ("Achievement friends", new[] { "PlayniteAchievements_Showcase_FriendUnlocks", "PlayniteAchievements_Showcase_FriendLeaderboard", "PlayniteAchievements_Showcase_FriendGames" })
        };
        private static readonly string[] achievementViews = achievementPages.SelectMany(page => page.Views).ToArray();

        public string Name { get; set; }
        public IReadOnlyList<StartPageViewArgs> Views { get; set; } = new StartPageViewArgs[0];
        public bool IsPlayniteAchievements => Views.Any(view => achievementViews.Contains(view.ViewId));

        public static IReadOnlyList<StartPageViewArgs> Choose(IEnumerable<StartPageViewArgs> views)
        {
            var all = views.Where(view => !string.IsNullOrEmpty(view?.ViewId)).ToList();
            var known = achievementViews.Select(id => all.FirstOrDefault(view => view.ViewId == id)).Where(view => view != null).ToList();
            return known.Count > 0 ? known : all.Take(PageViews * MaxPages).ToList();
        }

        public IReadOnlyList<(string Name, IReadOnlyList<StartPageViewArgs> Views)> Pages()
        {
            var pages = IsPlayniteAchievements
                ? achievementPages.Select(page => (page.Name ?? Name, (IReadOnlyList<StartPageViewArgs>)Views.Where(view => page.Views.Contains(view.ViewId)).ToList()))
                : Enumerable.Range(0, MaxPages).Select(index => (index == 0 ? Name : Name + " " + (index + 1), (IReadOnlyList<StartPageViewArgs>)Views.Skip(index * PageViews).Take(PageViews).ToList()));
            return pages.Where(page => page.Item2.Count > 0).ToList();
        }
    }

    // Step 25.18 (owner request): how the widgets of the picked extensions look. Null keeps what the page suggests.
    public sealed class GuideWidgetLooks
    {
        public SteamNewsLayout News { get; set; } = SteamNewsLayout.Hub;
        public bool FullArticle { get; set; }
        public SteamNewsOpen NewsOpens { get; set; } = SteamNewsOpen.PlayniteWindow;
        public ScreenshotLayout? Screenshots { get; set; }
        public bool TrailerSound { get; set; }
        public HltbLayout Times { get; set; } = HltbLayout.Rows;
        public WrappedPeriod Wrapped { get; set; } = WrappedPeriod.Year;
        public NowPlayingLayout Music { get; set; } = NowPlayingLayout.Row;

        public void Apply(DashboardPage page)
        {
            var views = page.Layout.Enumerate().Select(node => node.ViewProperties).Where(view => view != null).ToList();
            var periods = views.Count(view => view.ViewId == "PlayniteWrapped") > 1;
            foreach (var view in views)
                switch (view.ViewId)
                {
                    case "SteamNews":
                        view.SteamNewsSettings.Layout = News; view.SteamNewsSettings.ShowFullArticle = FullArticle; view.SteamNewsSettings.OpenWith = NewsOpens;
                        if (News == SteamNewsLayout.List) view.SteamNewsSettings.ShowSummary = false;
                        break;
                    case "GameScreenshots": if (Screenshots.HasValue) view.ScreenshotsSettings.Layout = Screenshots.Value; break;
                    case "GameTrailer": view.TrailerSettings.Muted = !TrailerSound; break;
                    case "HowLongToBeatTimes": view.HowLongToBeatSettings.Layout = Times; break;
                    // Their own pages show every period, and the song as a large card.
                    case "PlayniteWrapped": if (!periods) view.WrappedSettings.Period = Wrapped; break;
                    case "MusicNowPlaying": if (view.NowPlayingSettings.CoverSize != 260) view.NowPlayingSettings.Layout = Music; break;
                }
        }
    }

    // Parts of other extensions (their theme elements) the generated pages place.
    public static class GuideParts
    {
        public static readonly Guid GameActivityId = Guid.Parse("afbb1a0d-04a1-4d0c-9afa-c6e42ca855b4");
        public static string Key(Guid extension, string element) => extension + "/" + element;

        public static ISet<string> Installed()
        {
            // Without Playnite's own list, the known parts of the installed extensions.
            var registered = Utils.ExtensionCatalog.RegisteredElements?.Invoke();
            return new HashSet<string>(registered != null ? registered.SelectMany(item => item.Value.Select(name => Key(item.Key, name)))
                : Utils.ExtensionCatalog.Known.Where(item => Utils.ExtensionCatalog.IsInstalled(item.Id)).SelectMany(item => item.Elements.Select(element => Key(item.Id, element.Name))));
        }
    }

    // Step 25.16 (owner request): what the guide does to Playnite's sidebar. It only fills in the options of Extension
    // settings > Sidebar and top bar.
    public enum GuideSidebarStyle { Theme, GlassDock, Fade }
    [Flags]
    public enum GuideSidebarExtras { None = 0, Animate = 1, Glow = 4, Larger = 8, Everywhere = 16 }

    public sealed class GuideSidebar
    {
        public ButtonsAlignment Alignment { get; set; } = ButtonsAlignment.Theme;
        public SidebarPlacement Placement { get; set; } = SidebarPlacement.Playnite;
        public GuideSidebarStyle Style { get; set; }
        public SidebarDisplayMode Display { get; set; } = SidebarDisplayMode.Visible;
        public GuideSidebarExtras Extras { get; set; }
        private bool Has(GuideSidebarExtras extra) => (Extras & extra) == extra;

        // The options the guide answers. The hidden and ordered buttons, the theme's parts and the window's top bar are not
        // among them, so those stay as they are.
        private static readonly System.Reflection.PropertyInfo[] options = typeof(PlayniteChromeSettings).GetProperties()
            .Where(property => property.CanWrite && property.Name != nameof(PlayniteChromeSettings.SidebarButtons) && property.Name != nameof(PlayniteChromeSettings.SidebarParts)
                && (property.Name.StartsWith("Sidebar", StringComparison.Ordinal) || property.Name.StartsWith("UseSidebar", StringComparison.Ordinal) || property.Name.StartsWith("Dock", StringComparison.Ordinal)
                    || property.Name == nameof(PlayniteChromeSettings.ApplyEverywhere) || property.Name == nameof(PlayniteChromeSettings.RevealEdge) || property.Name == nameof(PlayniteChromeSettings.HideDelay))).ToArray();

        public static bool Same(PlayniteChromeSettings first, PlayniteChromeSettings second) => options.All(property => Equals(property.GetValue(first), property.GetValue(second)));
        public static bool IsCustomized(PlayniteChromeSettings settings) => !Same(settings, new PlayniteChromeSettings());

        // A changed copy; the given settings stay as they are, so they can be put back.
        public PlayniteChromeSettings Create(PlayniteChromeSettings current, DashboardTheme theme)
        {
            var result = DashboardProfiles.Clone(current); var defaults = new PlayniteChromeSettings();
            foreach (var property in options) property.SetValue(result, property.GetValue(defaults));
            result.SidebarPosition = Placement; result.SidebarMode = Display;
            if (Style == GuideSidebarStyle.GlassDock)
            {
                result.SidebarStyle = SidebarStyleKind.GlassDock;
                // Step 25.18 (owner request): black see-through glass with every look (the Glass look's white surface gave a milky bar).
                result.UseSidebarColor = true; result.SidebarColor = "#000000"; result.SidebarColorOpacity = .4;
                result.DockBorderColor = result.DockHighlightColor = theme?.Accent ?? "#FFFFFF";
                if (theme == null) { result.DockBorderOpacity = .2; result.DockHighlightOpacity = .18; }
            }
            else if (Style == GuideSidebarStyle.Fade)
            {
                result.SidebarFade = true;
                if (theme != null) { result.UseSidebarColor = true; result.SidebarColor = theme.Page; }
            }
            // On a background of the chosen look, the icons need that look's text color (a light look would hide light icons).
            if (theme != null && Style != GuideSidebarStyle.Theme)
            {
                result.UseSidebarIconColors = true;
                // The glass dock is dark with every look, so a light look's dark text color cannot be used on it.
                var darkBar = Style == GuideSidebarStyle.GlassDock && theme.Light;
                result.SidebarIconColor = result.SidebarIconHoverColor = darkBar ? "#FFFFFF" : theme.Text; result.SidebarIconSelectedColor = darkBar ? "#FFFFFF" : theme.Accent;
            }
            if (Has(GuideSidebarExtras.Animate)) result.SidebarHoverEffect = ShelfHoverEffect.Dock;
            result.SidebarButtonsAlignment = Alignment;
            if (Has(GuideSidebarExtras.Glow)) { result.SidebarIconGlow = IconGlowMode.OnHover; if (theme != null) result.SidebarGlowColor = theme.Accent; }
            if (Has(GuideSidebarExtras.Larger)) { if (Style == GuideSidebarStyle.GlassDock) result.DockButtonSize = 56; else result.SidebarButtonScale = 1.25; }
            result.ApplyEverywhere = Has(GuideSidebarExtras.Everywhere);
            return result;
        }
    }
}
