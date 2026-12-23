using System;
using System.Linq;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using LandingPage.Models.Layout;
using LandingPage.Settings;

namespace LandingPage.Models
{
    // An example of layered areas ("Fullscreen layers"): the first page puts every widget over the artwork of the current
    // game, the second one shows a different layer setting in each of its four areas.
    public static partial class DashboardStarterTemplates
    {
        internal const string LayersKey = "layers";

        private static void BuildLayers(LandingPageSettings settings, Guid pluginId, DashboardStarterTemplate result)
        {
            result.Name = "Layers";
            result.Description = "Widgets on top of game artwork. One page fills the whole dashboard with the current game; the other shows four layered areas, each with different settings.";
            result.Notes = "Point at a game in the shelf to change the artwork. In Edit Mode, the bar at the top of each layered area switches between its background and the widgets on top, and opens Arrange and Layer settings. " +
                "Point at the first area of the examples page to show its hidden widgets.";
            LauncherBackground(settings, BackgroundImageSource.LastPlayed, 40, .7, "#101216");
            AddPage(settings, "Layers: Game", LayersGamePage(settings, pluginId));
            settings.DashboardPages.Last().EdgeToEdge = true;
            AddPage(settings, "Layers: Examples", LayersExamplesPage(settings, pluginId));
        }

        private static GridNode LayersGamePage(LandingPageSettings settings, Guid pluginId)
        {
            const FeaturedGameSource current = FeaturedGameSource.HoveredOrSelectedGame;
            var artwork = LayerArtwork(pluginId, current);
            var motion = artwork.ViewProperties.GameDetailSettings;
            motion.ArtworkMotion = FeaturedArtworkMotion.PanAndZoom; motion.ArtworkMotionSeconds = 40; motion.ArtworkMotionAmount = .06;

            var description = LayerGame(pluginId, "GameDetailDescription", current);
            description.ViewProperties.GameDetailSettings.DescriptionLength = 320;
            description.ViewProperties.GameDetailSettings.ShowDescriptionImages = false;
            var game = Stack(Orientation.Vertical, Gap(.6), Height(LayerTitle(pluginId, current, 44), 110), Weight(description, 1),
                Height(LayerGame(pluginId, "GameDetailActivity", current), 120), Height(LayerGame(pluginId, "GameDetailActions", current), 84));

            var clock = LayerClock(pluginId, 52);
            clock.ViewProperties.ClockSettings.ShowGreeting = true;

            // A layered area inside the top layer.
            var again = Layers("Last played", new LayerLook { Shade = .6, ShadeFrom = LayerShade.Edges, Blur = 6, CornerRadius = 18, TopMargin = 12 },
                LayerArtwork(pluginId, FeaturedGameSource.LastPlayed),
                Stack(Orientation.Vertical, Height(LayerText(pluginId, "Jump back in", 15), 32), Weight(LayerTitle(pluginId, FeaturedGameSource.LastPlayed, 24), 1),
                    Height(LayerGame(pluginId, "GameDetailActions", FeaturedGameSource.LastPlayed), 84)));

            var recent = LauncherRule("Recently played", SortingField.LastActivity, 16, ShelfDisplayStyle.CoverRow);
            recent.ShowShelfName = false; recent.TitleDisplay = ShelfTitleDisplay.Hide;
            recent.HoverEffect = ShelfHoverEffect.Lift;
            var shelf = LauncherShelves(settings, pluginId, "", recent);
            shelf.ViewProperties.Appearance.Enabled = false;

            return Layers("Current game", new LayerLook { Shade = .85, ShadeFrom = LayerShade.Bottom, TopMargin = 16 }, artwork,
                Stack(Orientation.Vertical, Toolbar(pluginId),
                    Split(Orientation.Horizontal, 1, Weight(game, 1.3), Gap(1), Width(Stack(Orientation.Vertical, Height(clock, 150), Weight(again, 1)), 320)),
                    Height(shelf, 210)));
        }

        private static GridNode LayersExamplesPage(LandingPageSettings settings, Guid pluginId)
        {
            // Widgets that appear while the mouse is over the area.
            var hover = Layers("Show on hover", new LayerLook { Shade = .35, ShadeFrom = LayerShade.Even, CornerRadius = 20, TopMargin = 16, ShowTopOnHover = true },
                LayerArtwork(pluginId, FeaturedGameSource.LastAdded),
                Stack(Orientation.Vertical, Height(LayerText(pluginId, "Newest in your library", 15), 32), Gap(1),
                    Height(LayerTitle(pluginId, FeaturedGameSource.LastAdded, 28), 80), Height(LayerGame(pluginId, "GameDetailActions", FeaturedGameSource.LastAdded), 84)));

            // A blurred background with a widget in each corner.
            var clock = LayerClock(pluginId, 34);
            clock.ViewProperties.ClockSettings.ShowDate = false;
            var corners = Layers("Blur and corners", new LayerLook { Shade = .45, ShadeFrom = LayerShade.Edges, Blur = 24, CornerRadius = 20, TopMargin = 16 },
                LayerArtwork(pluginId, FeaturedGameSource.LastPlayed),
                Stack(Orientation.Vertical,
                    Stack(Orientation.Horizontal, LayerText(pluginId, "{greeting}", 24), Gap(.5), clock), Gap(.6),
                    Stack(Orientation.Horizontal, LayerText(pluginId, "{games} games\n{installed} installed", 17), Gap(.5), LayerText(pluginId, "{hours} hours\n{favorites} favorites", 17))));

            // A colored shade from one side behind a column of text.
            var description = LayerGame(pluginId, "GameDetailDescription", FeaturedGameSource.MostPlayed);
            description.ViewProperties.GameDetailSettings.DescriptionLength = 220;
            description.ViewProperties.GameDetailSettings.ShowDescriptionImages = false;
            var side = Layers("Colored side shade", new LayerLook { Shade = .9, ShadeFrom = LayerShade.Left, ShadeColor = "#1B1F4B", CornerRadius = 20, TopMargin = 16 },
                LayerArtwork(pluginId, FeaturedGameSource.MostPlayed),
                Stack(Orientation.Horizontal, Weight(Stack(Orientation.Vertical, Height(LayerText(pluginId, "Your most played game", 15), 32),
                    Height(LayerTitle(pluginId, FeaturedGameSource.MostPlayed, 26), 76), Weight(description, 1)), 1.4), Gap(1)));

            // A background that keeps a clear area of its own next to the shelf.
            var clear = FullscreenLayers(settings, pluginId, null);
            clear.Name = "Clear area";
            clear.LayerLook = new LayerLook { CornerRadius = 20 };

            return Stack(Orientation.Vertical, Toolbar(pluginId),
                Split(Orientation.Horizontal, 1, hover, corners),
                Split(Orientation.Horizontal, 1.2, side, clear));
        }

        private static GridNode Gap(double weight) => Weight(new GridNode(), weight);

        private static GridNode Layers(string name, LayerLook look, GridNode background, GridNode top) => new GridNode
        {
            Name = name, Orientation = Orientation.Vertical, BackgroundLayer = BackgroundPanel.Full, LayerLook = look,
            Children = new ObservableCollection<GridNode> { background, Weight(top, 1) }
        };

        // Artwork without a frame that fills its layer.
        private static GridNode LayerArtwork(Guid pluginId, FeaturedGameSource source)
        {
            var node = LayerGame(pluginId, "GameDetailArtwork", source);
            node.Padding = 0;
            var options = node.ViewProperties.GameDetailSettings;
            options.UseCoverArtwork = false; options.ArtworkSizing = FeaturedArtworkSizing.Fill;
            options.GameTransition = FeaturedGameTransition.Fade; options.TransitionMilliseconds = 500;
            return node;
        }

        // A game widget without its own panel, with light text: the shade of the layer keeps it readable.
        private static GridNode LayerGame(Guid pluginId, string id, FeaturedGameSource source)
        {
            var node = GameWidget(pluginId, id, "", source);
            node.ViewProperties.Appearance.Enabled = false;
            var options = node.ViewProperties.GameDetailSettings;
            // Buttons keep the colors of the Playnite theme, which match their own background.
            if (id == "GameDetailActions") return node;
            options.UseCustomTextColor = true; options.TitleColor = "#FFFFFF"; options.TextColor = "#E8EAF0";
            return node;
        }

        private static GridNode LayerTitle(Guid pluginId, FeaturedGameSource source, double size)
        {
            var node = LayerGame(pluginId, "GameDetailTitle", source);
            node.ViewProperties.GameDetailSettings.TitleSize = size;
            return node;
        }

        private static GridNode LayerClock(Guid pluginId, double size)
        {
            var node = Widget("DigitalClock", pluginId);
            var clock = node.ViewProperties.ClockSettings;
            clock.TimeSize = size;
            clock.UseCustomColors = true;
            clock.TimeColor = clock.DateColor = clock.GreetingColor = "#FFFFFF";
            return node;
        }

        private static GridNode LayerText(Guid pluginId, string text, double size)
        {
            var node = Widget("TextWidget", pluginId);
            var options = node.ViewProperties.TextSettings;
            options.Text = text; options.FontSize = size; options.UsePlaceholders = true; options.ShadowEnabled = true;
            node.ViewProperties.Appearance.TextColor = "#FFFFFF"; node.ViewProperties.Appearance.CustomizeText = true;
            return node;
        }
    }
}
