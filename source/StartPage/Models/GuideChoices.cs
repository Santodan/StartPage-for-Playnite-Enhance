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
        public const int MaxViews = 4;
        // Known good combinations; any other extension shows its first widgets.
        private static readonly string[] preferred = { "PlayniteAchievements_GameSummariesGrid", "PlayniteAchievements_RecentUnlocksGrid", "PlayniteAchievements_Showcase_Statistics", "PlayniteAchievements_Showcase_ActivityCalendar" };

        public string Name { get; set; }
        public IReadOnlyList<StartPageViewArgs> Views { get; set; } = new StartPageViewArgs[0];
        public bool IsPlayniteAchievements => Views.Any(view => preferred.Contains(view.ViewId));

        public static IReadOnlyList<StartPageViewArgs> Choose(IEnumerable<StartPageViewArgs> views)
        {
            var all = views.Where(view => !string.IsNullOrEmpty(view?.ViewId)).ToList();
            var known = preferred.Select(id => all.FirstOrDefault(view => view.ViewId == id)).Where(view => view != null).ToList();
            return known.Count > 0 ? known : all.Take(MaxViews).ToList();
        }
    }

    // Step 25.16 (owner request): what the guide does to Playnite's sidebar. It only fills in the options of Extension
    // settings > Sidebar and top bar.
    public enum GuideSidebarStyle { Theme, GlassDock, Fade }
    [Flags]
    public enum GuideSidebarExtras { None = 0, Animate = 1, Center = 2, Glow = 4, Larger = 8, Everywhere = 16 }

    public sealed class GuideSidebar
    {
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
                // Without a dashboard theme: neutral glass instead of the dock's red default.
                if (theme != null) { result.UseSidebarColor = true; result.SidebarColor = theme.Surface; result.SidebarColorOpacity = PlayniteChromeSettings.GlassOpacity; }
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
                result.SidebarIconColor = result.SidebarIconHoverColor = theme.Text; result.SidebarIconSelectedColor = theme.Accent;
            }
            if (Has(GuideSidebarExtras.Animate)) result.SidebarHoverEffect = ShelfHoverEffect.Dock;
            if (Has(GuideSidebarExtras.Center)) result.SidebarButtonsAlignment = ButtonsAlignment.Center;
            if (Has(GuideSidebarExtras.Glow)) { result.SidebarIconGlow = IconGlowMode.OnHover; if (theme != null) result.SidebarGlowColor = theme.Accent; }
            if (Has(GuideSidebarExtras.Larger)) { if (Style == GuideSidebarStyle.GlassDock) result.DockButtonSize = 56; else result.SidebarButtonScale = 1.25; }
            result.ApplyEverywhere = Has(GuideSidebarExtras.Everywhere);
            return result;
        }
    }
}
