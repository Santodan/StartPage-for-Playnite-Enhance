using System;
using System.Windows;
using System.Windows.Controls;
using LandingPage.Models.Layout;
using LandingPage.Settings;

namespace LandingPage.Models
{
    // The one test dashboard, rebuilt for every roadmap step (now 25.17: settings and editors).
    public static partial class DashboardStarterTemplates
    {
        public const string TestStarterKey = "test-step";

        private static void BuildTest(LandingPageSettings settings, Guid pluginId, DashboardStarterTemplate result)
        {
            result.Name = "Test: step 25.17 settings and editors";
            result.Description = "Two pages for the shared Appearance tab: moved font and text colors, gradients, accent and hover colors, search and reset.";
            result.Notes = "Turn on Edit Mode, open a widget's settings and follow the checklist.";
            result.RetiredKeys = new[] { "test-utility", "test-backgrounds" };
            result.RetiredPages = new[] { "Step 25.6 widgets", "Step 25.6 new widgets", "Step 25.6 trailer",
                "Step 25.7 playlist and motion", "Step 25.7 schedule and window", "Step 25.7 Material You and toolbar",
                "Step 25.8 random transition", "Step 25.8 sequence intro", "Step 25.9 game launch", "Step 25.10 extensions",
                "Step 25.11 sidebar and top bar", "Step 25.12 game details popup", "Step 25.14 shelf and checklist", "Step 25.14 list and grid" };

            GridNode panel(string id, string title) { var node = Widget(id, pluginId); Decorate(node, title); return node; }
            var notes = panel("NotesWidget", "Settings checklist");
            foreach (var step in new[] {
                "Text, Clock, Shortcuts, Divider: the font and text color are only in Appearance > Colors; the button in the widget's tab opens it.",
                "Appearance > Colors: change the text, accent and highlight colors with Custom panel off and on.",
                "Appearance > Frame: background and border as a gradient; add, move and remove colors, try radial.",
                "Appearance > Title: a gradient title. Appearance > Effects: a hover color.",
                "Type in the search box above the tabs (radius, font, hover): the right tab opens.",
                "Reset widget settings keeps the text, notes and shortcuts. Undo (Ctrl+Z) brings the options back.",
                "Featured game > Sections > Appearance: the same look editor for one section.",
                "One window settings in Edit Mode: pick a widget of the other page; Edit Mode stays on and no valid number is framed red.",
                "Extension settings > General > Global game filter: exclude a tag and save. Its games leave the list on the looks page.",
                "Game library list settings: Ignore the global game filter brings those games back in that widget only." }) notes.ViewProperties.NotesSettings.Add(step);

            var text = panel("TextWidget", "Font from Appearance");
            text.ViewProperties.TextSettings.Text = "Georgia, in gold"; text.ViewProperties.TextSettings.FontSize = 30;
            text.ViewProperties.Appearance.FontFamily = "Georgia"; text.ViewProperties.Appearance.CustomizeText = true; text.ViewProperties.Appearance.TextColor = "#FFD166";
            var clock = panel("DigitalClock", "");
            clock.ViewProperties.Appearance.FontFamily = "Consolas";
            var shortcuts = panel("ShortcutWidget", "Shortcuts");
            shortcuts.ViewProperties.ShortcutSettings.Items.Add(new ShortcutEntry { Kind = ShortcutKind.Website, Label = "Playnite", Target = "https://playnite.link" });
            shortcuts.ViewProperties.Appearance.CustomizeText = true; shortcuts.ViewProperties.Appearance.TextColor = "#9BE7FF";
            var divider = Widget("DividerWidget", pluginId); divider.ViewProperties.DividerSettings.LabelText = "Divider label";
            divider.ViewProperties.Appearance.FontFamily = "Georgia";
            AddPage(settings, "Step 25.17 moved settings", Stack(Orientation.Vertical, Toolbar(pluginId),
                Split(Orientation.Horizontal, 1, Weight(notes, 1.2), Weight(Stack(Orientation.Vertical, Weight(text, 1), Weight(clock, 1), Height(divider, 50), Weight(shortcuts, 1)), 1))));

            // After the theme below, which sets every panel's look.
            var gradient = panel("LibraryStatistics", "Three-color gradient");
            var radial = panel("GameLibraryList", "Radial fill and border");
            var hover = panel("RandomGame", "Hover color");
            var featured = GameWidget(pluginId, "FeaturedGame", "Featured game", FeaturedGameSource.SelectedGame);
            AddPage(settings, "Step 25.17 looks", Stack(Orientation.Vertical, Toolbar(pluginId),
                Split(Orientation.Horizontal, 1, Weight(Stack(Orientation.Vertical, Weight(gradient, 1), Weight(hover, 1)), 1), Weight(radial, 1), Weight(featured, 1.4))));
            ApplyStarterTheme(settings, DashboardThemes.Glass());

            var look = gradient.ViewProperties.Appearance;
            look.BackgroundFill = PanelFill.LinearGradient; look.Background = "#3A1C71"; look.BackgroundStops = "#D76D77@0.5"; look.BackgroundColor2 = "#FFAF7B"; look.BackgroundOpacity = .6; look.GradientEndOpacity = .6;
            look.TitleFill = PanelFill.LinearGradient; look.TitleColor = "#FFFFFF"; look.TitleColor2 = "#FFD166"; look.TitleBold = true;
            look = radial.ViewProperties.Appearance;
            look.BackgroundFill = PanelFill.RadialGradient; look.Background = "#1F4037"; look.BackgroundColor2 = "#101418"; look.BackgroundOpacity = .7; look.GradientEndOpacity = .7;
            look.BorderWidth = 3; look.BorderFill = PanelFill.RadialGradient; look.BorderColor = "#99F2C8"; look.BorderStops = "#FFFFFF@0.6"; look.BorderColor2 = "#1F4037";
            look.CustomizeAccent = true; look.AccentColor = "#99F2C8";
            look = hover.ViewProperties.Appearance;
            look.HoverFill = true; look.HoverFillColor = "#2F80ED"; look.HoverDuration = 250;
        }
    }
}
