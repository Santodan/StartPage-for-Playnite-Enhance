using System.Collections.Generic;
using System.Linq;
using LandingPage.Models.Layout;
using LandingPage.Settings;

namespace LandingPage.Models
{
    // Step 25.10 (owner request): switch every game widget that follows the hovered or selected game to the dashboard
    // default, on every dashboard page, so the default is then changed in one place. Pinned, last played, random and other
    // sources are left alone.
    public static class GameFollowApply
    {
        public static int UseDashboardDefaultEverywhere(LandingPageSettings settings)
        {
            if (settings == null) return 0;
            var seen = new HashSet<object>(); var changed = 0;
            var layouts = (settings.DashboardPages?.Select(page => page.Layout) ?? Enumerable.Empty<GridNode>()).Concat(new[] { settings.GridLayout });
            foreach (var node in layouts.Where(layout => layout != null).SelectMany(layout => layout.Enumerate()))
            {
                var view = node.ViewProperties; if (view == null || !seen.Add(view)) continue;
                var id = view.ViewId ?? string.Empty;
                if (id == "FeaturedGame" || id.StartsWith("GameDetail",System.StringComparison.Ordinal))
                {
                    var options = id == "FeaturedGame" ? view.FeaturedGameSettings : view.GameDetailSettings;
                    if (options != null && (options.Source == FeaturedGameSource.SelectedGame || options.Source == FeaturedGameSource.HoveredGame || options.Source == FeaturedGameSource.HoveredOrSelectedGame))
                    { options.Source = FeaturedGameSource.DashboardDefault; changed++; }
                }
                else if (AchievementWidgetSettings.IsWidget(id) && view.AchievementSettings != null)
                {
                    var options = view.AchievementSettings;
                    if (options.GameSource == AchievementGoalSource.SelectedGame || options.GameSource == AchievementGoalSource.HoveredGame || options.GameSource == AchievementGoalSource.HoveredOrSelectedGame)
                    { options.GameSource = AchievementGoalSource.DashboardDefault; changed++; }
                }
                else
                {
                    ExtensionGameWidgetSettings extension = null;
                    switch (id)
                    {
                        case "HowLongToBeatTimes": extension = view.HowLongToBeatSettings; break;
                        case "GameScreenshots": extension = view.ScreenshotsSettings; break;
                        case "GameTrailer": extension = view.TrailerSettings; break;
                        case "GameLogo": extension = view.LogoSettings; break;
                        case "SteamNews": extension = view.SteamNewsSettings; break;
                        case "ExtensionElement":
                            var element = view.ExtensionElementSettings;
                            if (Follows(element.Source)) { element.Source = ExtensionGameSource.DashboardDefault; changed++; }
                            break;
                    }
                    if (extension != null && Follows(extension.Source)) { extension.Source = ExtensionGameSource.DashboardDefault; changed++; }
                    // The Image widget showing a game's pictures.
                    var image = view.ImageSettings;
                    if (id == "ImageWidget" && image != null && image.Source == ImageWidgetSource.GameArtwork && Follows(image.GameSource)) { image.GameSource = ExtensionGameSource.DashboardDefault; changed++; }
                }
            }
            return changed;
        }

        private static bool Follows(ExtensionGameSource source) => source == ExtensionGameSource.HoveredOrSelected || source == ExtensionGameSource.Selected || source == ExtensionGameSource.Hovered;
    }
}
