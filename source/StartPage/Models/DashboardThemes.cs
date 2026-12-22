using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using LandingPage.Controls;
using LandingPage.Models.Layout;
using LandingPage.Settings;

namespace LandingPage.Models
{
    public enum DashboardThemeKind { Launcher, Glass, MaterialYou, Palette }

    // Step 25.13: one-click dashboard themes. A theme is a set of colors and shapes that restyles widget panels (and Featured /
    // game detail sections with their own look), toolbar buttons, shelves and their game details popup, page transitions,
    // the background tint and the page accent at once. Everything it sets is an ordinary option, so it can be adjusted
    // afterwards in each widget. Launcher-style themes only borrow the colors and shapes of other launchers: no logos,
    // artwork or fonts.
    // Step 25.13: one-click dashboard themes. A theme is a set of colors and shapes that restyles widget panels (and Featured /
    // game detail sections with their own look), toolbar buttons, shelves and their game details popup, page transitions,
    // the background tint and the page accent at once. Everything it sets is an ordinary option, so it can be adjusted
    // afterwards in each widget. Launcher-style themes only borrow the colors and shapes of other launchers: no logos,
    // artwork or fonts. Themes can be edited (previews follow), saved as "My themes" (LandingPageSettings.CustomDashboardThemes),
    // exported and imported; values are checked on every set, so a hand-edited file cannot break a theme.
    public sealed class DashboardTheme : ObservableObjectExt
    {
        private string key, name = "Theme", group = "My themes", description = string.Empty;
        public string Key { get => key; set => Set(ref key, value); }
        public string Name { get => name; set => Set(ref name, string.IsNullOrWhiteSpace(value) ? name : value.Trim()); }
        public string Group { get => group; set => Set(ref group, value ?? string.Empty); }
        public string Description { get => description; set => Set(ref description, value ?? string.Empty); }
        private DashboardThemeKind kind = DashboardThemeKind.Launcher;
        public DashboardThemeKind Kind { get => kind; set => Set(ref kind, Enum.IsDefined(typeof(DashboardThemeKind), value) ? value : kind); }
        private bool light = false;
        public bool Light { get => light; set => Set(ref light, value); }
        // Colors (#RRGGBB or #AARRGGBB): the page behind the widgets (tint and preview), panel surfaces, accent, text, titles and borders.
        private string page = "#101010";
        public string Page { get => page; set => Set(ref page, ColorOr(value, page)); }
        private string page2 = "#202020";
        public string Page2 { get => page2; set => Set(ref page2, ColorOr(value, page2)); }
        private string surface = "#202020";
        public string Surface { get => surface; set => Set(ref surface, ColorOr(value, surface)); }
        private string surface2 = "#2A2A2A";
        public string Surface2 { get => surface2; set => Set(ref surface2, ColorOr(value, surface2)); }
        private string accent = "#2196F3";
        public string Accent { get => accent; set => Set(ref accent, ColorOr(value, accent)); }
        private string text = "#E0E0E0";
        public string Text { get => text; set => Set(ref text, ColorOr(value, text)); }
        private string title = "#FFFFFF";
        public string Title { get => title; set => Set(ref title, ColorOr(value, title)); }
        private string border = "#404040";
        public string Border { get => border; set => Set(ref border, ColorOr(value, border)); }
        // Shapes and effects.
        private double surfaceOpacity = .88;
        public double SurfaceOpacity { get => surfaceOpacity; set => Set(ref surfaceOpacity, Limit(value, 0, 1, surfaceOpacity)); }
        private bool surfaceGradient = false;
        public bool SurfaceGradient { get => surfaceGradient; set => Set(ref surfaceGradient, value); }
        private double cornerRadius = 8;
        public double CornerRadius { get => cornerRadius; set => Set(ref cornerRadius, Limit(value, 0, 40, cornerRadius)); }
        private double borderWidth = 0;
        public double BorderWidth { get => borderWidth; set => Set(ref borderWidth, Limit(value, 0, 6, borderWidth)); }
        private double borderOpacity = 1;
        public double BorderOpacity { get => borderOpacity; set => Set(ref borderOpacity, Limit(value, 0, 1, borderOpacity)); }
        private bool shadow = true;
        public bool Shadow { get => shadow; set => Set(ref shadow, value); }
        private bool titleBold = false;
        public bool TitleBold { get => titleBold; set => Set(ref titleBold, value); }
        private double panelHoverScale = 1;
        public double PanelHoverScale { get => panelHoverScale; set => Set(ref panelHoverScale, Limit(value, 1, 1.1, panelHoverScale)); }
        private double panelHoverLift = 0;
        public double PanelHoverLift { get => panelHoverLift; set => Set(ref panelHoverLift, Limit(value, 0, 20, panelHoverLift)); }
        private double tintOpacity = .3;
        public double TintOpacity { get => tintOpacity; set => Set(ref tintOpacity, Limit(value, 0, 1, tintOpacity)); }
        private ToolbarButtonStyle toolbarStyle = ToolbarButtonStyle.Filled;
        public ToolbarButtonStyle ToolbarStyle { get => toolbarStyle; set => Set(ref toolbarStyle, Enum.IsDefined(typeof(ToolbarButtonStyle), value) ? value : toolbarStyle); }
        private ToolbarButtonHover toolbarHover = ToolbarButtonHover.None;
        public ToolbarButtonHover ToolbarHover { get => toolbarHover; set => Set(ref toolbarHover, Enum.IsDefined(typeof(ToolbarButtonHover), value) ? value : toolbarHover); }
        private bool useSurfaceForToolbarHighlight;
        public bool UseSurfaceForToolbarHighlight { get => useSurfaceForToolbarHighlight; set => Set(ref useSurfaceForToolbarHighlight, value); }
        private bool useSolidPopup;
        public bool UseSolidPopup { get => useSolidPopup; set => Set(ref useSolidPopup, value); }
        private double buttonCornerRadius = 6;
        public double ButtonCornerRadius { get => buttonCornerRadius; set => Set(ref buttonCornerRadius, Limit(value, 0, 40, buttonCornerRadius)); }
        private ShelfHoverEffect shelfHover = ShelfHoverEffect.Lift;
        public ShelfHoverEffect ShelfHover { get => shelfHover; set => Set(ref shelfHover, Enum.IsDefined(typeof(ShelfHoverEffect), value) ? value : shelfHover); }
        private bool shelfGlow = false;
        public bool ShelfGlow { get => shelfGlow; set => Set(ref shelfGlow, value); }
        private double coverCornerRadius = 6;
        public double CoverCornerRadius { get => coverCornerRadius; set => Set(ref coverCornerRadius, Limit(value, 0, 40, coverCornerRadius)); }
        private DashboardTransition transition = DashboardTransition.Fade;
        public DashboardTransition Transition { get => transition; set => Set(ref transition, Enum.IsDefined(typeof(DashboardTransition), value) ? value : transition); }
        private int transitionMs = 250;
        public int TransitionMs { get => transitionMs; set => Set(ref transitionMs, Math.Max(0, Math.Min(3000, value))); }

        // A saved look ("Save my current look"): every look option of every widget, page and dashboard setting as it was, by
        // page and widget key (see StartPageViewModel.ThemeTargets). Applying it puts those values back exactly; widgets
        // added later get the colors above. Null for ordinary themes.
        private Dictionary<string, Dictionary<string, object>> look;
        public Dictionary<string, Dictionary<string, object>> Look { get => look; set => Set(ref look, value); }
        [Newtonsoft.Json.JsonIgnore, Playnite.SDK.Data.DontSerialize]
        public bool IsSavedLook => Look != null;
        [Newtonsoft.Json.JsonIgnore, Playnite.SDK.Data.DontSerialize]
        public bool IsCustom => Key != null && Key.StartsWith(DashboardThemes.CustomPrefix, StringComparison.Ordinal);
        private static readonly string[] previews = { nameof(PreviewPage), nameof(PreviewSurface), nameof(PreviewSurface2), nameof(PreviewAccent), nameof(PreviewText), nameof(PreviewTitle), nameof(PreviewBorder), nameof(PreviewBorderThickness), nameof(PreviewCorner), nameof(PreviewCoverCorner), nameof(PreviewButtonCorner) };
        private void Set<T>(ref T field, T value, [System.Runtime.CompilerServices.CallerMemberName] string property = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return;
            var old = field; field = value; NotifyPropertyChanged(property, old, value);
            foreach (var preview in previews) NotifyPropertyChanged(preview, null, null);
            if (property == nameof(Key)) NotifyPropertyChanged(nameof(IsCustom), null, null);
            if (property == nameof(Look)) NotifyPropertyChanged(nameof(IsSavedLook), null, null);
        }
        private static string ColorOr(string value, string fallback) { try { System.Windows.Media.ColorConverter.ConvertFromString(value ?? string.Empty); return value.Trim(); } catch (Exception) { return fallback; } }
        private static double Limit(double value, double min, double max, double fallback) => double.IsNaN(value) || double.IsInfinity(value) ? fallback : Math.Max(min, Math.Min(max, value));

        // ---- previews (a small mock dashboard in the theme menu) ----
        private static Color C(string value) => AdaptiveColors.Parse(value, Colors.Gray);
        private static Brush Solid(string value, double opacity = 1) { var brush = new SolidColorBrush(C(value)) { Opacity = opacity }; brush.Freeze(); return brush; }
        [Newtonsoft.Json.JsonIgnore, Playnite.SDK.Data.DontSerialize]
        public Brush PreviewPage { get { var brush = new LinearGradientBrush(C(Page), C(Page2), 45); brush.Freeze(); return brush; } }
        [Newtonsoft.Json.JsonIgnore, Playnite.SDK.Data.DontSerialize]
        public Brush PreviewSurface => Kind == DashboardThemeKind.Glass ? Solid("#FFFFFF", Math.Max(.12, SurfaceOpacity + .04)) : Solid(Surface, Math.Max(.55, SurfaceOpacity));
        [Newtonsoft.Json.JsonIgnore, Playnite.SDK.Data.DontSerialize]
        public Brush PreviewSurface2 => Kind == DashboardThemeKind.Glass ? Solid("#FFFFFF", .28) : Solid(Surface2);
        [Newtonsoft.Json.JsonIgnore, Playnite.SDK.Data.DontSerialize]
        public Brush PreviewAccent => Solid(Accent);
        [Newtonsoft.Json.JsonIgnore, Playnite.SDK.Data.DontSerialize]
        public Brush PreviewText => Solid(Text);
        [Newtonsoft.Json.JsonIgnore, Playnite.SDK.Data.DontSerialize]
        public Brush PreviewTitle => Solid(Title);
        [Newtonsoft.Json.JsonIgnore, Playnite.SDK.Data.DontSerialize]
        public Brush PreviewBorder => Solid(Border, BorderOpacity);
        [Newtonsoft.Json.JsonIgnore, Playnite.SDK.Data.DontSerialize]
        public Thickness PreviewBorderThickness => new Thickness(BorderWidth > 0 ? 1 : 0);
        [Newtonsoft.Json.JsonIgnore, Playnite.SDK.Data.DontSerialize]
        public System.Windows.CornerRadius PreviewCorner => new System.Windows.CornerRadius(Math.Min(10, CornerRadius / 2));
        [Newtonsoft.Json.JsonIgnore, Playnite.SDK.Data.DontSerialize]
        public System.Windows.CornerRadius PreviewCoverCorner => new System.Windows.CornerRadius(Math.Min(6, CoverCornerRadius / 2));
        [Newtonsoft.Json.JsonIgnore, Playnite.SDK.Data.DontSerialize]
        public System.Windows.CornerRadius PreviewButtonCorner => new System.Windows.CornerRadius(ToolbarStyle == ToolbarButtonStyle.Pill ? 6 : Math.Min(6, ButtonCornerRadius / 2));

        // An independent copy (same key).
        public DashboardTheme Copy() => Newtonsoft.Json.JsonConvert.DeserializeObject<DashboardTheme>(Newtonsoft.Json.JsonConvert.SerializeObject(this));

        // ---- applying the theme to one option set (each returns without touching anything when given null) ----

        public void ApplyToPanel(PanelAppearance appearance)
        {
            if (appearance == null) return;
            switch (Kind)
            {
                case DashboardThemeKind.Glass:
                    appearance.ApplyPreset("Glass");
                    appearance.ColorMode = PanelColorMode.Readable;
                    appearance.CornerRadius = CornerRadius; appearance.BackgroundOpacity = SurfaceOpacity; appearance.BorderOpacity = BorderOpacity; appearance.Shadow = Shadow;
                    appearance.CustomizeText = appearance.CustomizeIcons = appearance.CustomizeCharts = appearance.CustomizeHighlights = false;
                    return;
                case DashboardThemeKind.MaterialYou:
                    appearance.ApplyPreset("Material You");
                    appearance.CornerRadius = CornerRadius; appearance.BackgroundOpacity = SurfaceOpacity; appearance.Shadow = Shadow;
                    appearance.CustomizeText = appearance.CustomizeIcons = appearance.CustomizeCharts = appearance.CustomizeHighlights = false;
                    return;
            }
            appearance.ApplyPreset("Card");
            appearance.ColorMode = PanelColorMode.Theme;
            appearance.Background = Surface; appearance.BackgroundOpacity = SurfaceOpacity;
            appearance.BackgroundFill = SurfaceGradient ? PanelFill.LinearGradient : PanelFill.Solid; appearance.BackgroundColor2 = Surface2; appearance.GradientAngle = 90; appearance.GradientEndOpacity = SurfaceOpacity;
            appearance.BorderColor = Border; appearance.BorderWidth = BorderWidth; appearance.BorderOpacity = BorderOpacity;
            appearance.CornerRadius = CornerRadius; appearance.Shadow = Shadow; appearance.ShadowOpacity = Light ? .18 : .4;
            appearance.TitleColor = Title; appearance.TitleBold = TitleBold;
            appearance.CustomizeText = true; appearance.TextColor = Text;
            appearance.CustomizeIcons = true; appearance.IconColor = Accent;
            appearance.CustomizeCharts = true; appearance.ChartColor = Accent;
            appearance.CustomizeHighlights = true; appearance.HighlightColor = Surface2;
            appearance.HoverScale = PanelHoverScale; appearance.HoverLift = PanelHoverLift;
            appearance.HoverHighlightBorder = true; appearance.HoverBorderColor = Accent;
        }

        public void ApplyToToolbar(ToolbarButtonSettings toolbar)
        {
            if (toolbar == null) return;
            if (toolbar is PageTabsSettings tabs)
            {
                tabs.UseStateTextColors = false;
                tabs.FocusColor = Accent;
            }
            toolbar.ButtonStyle = ToolbarStyle; toolbar.ButtonHover = ToolbarHover; toolbar.ButtonCornerRadius = ToolbarStyle == ToolbarButtonStyle.Pill ? 40 : ButtonCornerRadius;
            if (Kind == DashboardThemeKind.Glass)
            {
                toolbar.ButtonColor = "#FFFFFF"; toolbar.HoverColor = "#FFFFFF"; toolbar.ActiveColor = "#FFFFFF"; toolbar.ButtonBorderColor = "#FFFFFF";
                toolbar.ButtonOpacity = .22; toolbar.ButtonBorderWidth = 1; toolbar.UseButtonTextColor = false;
                return;
            }
            toolbar.ButtonColor = Surface; toolbar.HoverColor = Accent; toolbar.ActiveColor = Accent; toolbar.ButtonBorderColor = ToolbarStyle == ToolbarButtonStyle.Outlined ? Accent : Border;
            if (Key == "switch" || UseSurfaceForToolbarHighlight)
                toolbar.HoverColor = toolbar.ActiveColor = Surface2;
            toolbar.ButtonOpacity = .92; toolbar.ButtonBorderWidth = ToolbarStyle == ToolbarButtonStyle.Outlined ? 1.5 : BorderWidth > 0 ? 1 : 0;
            toolbar.UseButtonTextColor = true; toolbar.ButtonTextColor = Text;
        }

        public void ApplyToShelf(ShelveProperties shelf)
        {
            if (shelf == null) return;
            shelf.HoverEffect = ShelfHover; shelf.CoverCornerRadius = CoverCornerRadius; shelf.CardCornerRadius = CoverCornerRadius;
            shelf.HoverGlow = ShelfGlow; shelf.HoverGlowColor = Kind == DashboardThemeKind.Glass ? "#FFFFFF" : Accent;
            shelf.InfoChipColor = Surface2;
            if (Kind == DashboardThemeKind.Glass) { shelf.CustomizeShelfName = false; shelf.ShelfNameBold = true; return; }
            shelf.CustomizeShelfName = true; shelf.ShelfNameColor = Title; shelf.ShelfNameBold = TitleBold;
        }

        public void ApplyToPopup(ShelfPopupSettings popup)
        {
            if (popup == null) return;
            popup.CornerRadius = Math.Min(40, CornerRadius); popup.Shadow = true;
            if (Kind == DashboardThemeKind.Glass)
            {
                popup.Media = ShelfPopupMedia.Glass; popup.ThemeBackground = false; popup.BorderWidth = 1; popup.BorderColor = "#FFFFFF"; popup.BorderOpacity = .45;
                popup.TitleUseColor = popup.LabelUseColor = popup.TextUseColor = popup.DescriptionUseColor = false;
                return;
            }
            if (UseSolidPopup) popup.Media = ShelfPopupMedia.Color;
            popup.ThemeBackground = false; popup.BackgroundColor = Surface; popup.BackgroundOpacity = Math.Max(.9, SurfaceOpacity);
            popup.BorderWidth = BorderWidth > 0 ? 1 : 0; popup.BorderColor = Border; popup.BorderOpacity = BorderOpacity;
            popup.TitleUseColor = true; popup.TitleColor = Title;
            popup.LabelUseColor = true; popup.LabelColor = Accent;
            popup.TextUseColor = true; popup.TextColor = Text;
            popup.DescriptionUseColor = true; popup.DescriptionColor = Text;
        }

        public void ApplyToTransition(PageTransitionSettings transition)
        {
            if (transition == null) return;
            transition.Transition = Transition; transition.DurationMs = TransitionMs;
        }

        public void ApplyToBackground(BackgroundAppearanceSettings background)
        {
            if (background == null) return;
            if (Kind == DashboardThemeKind.Glass || TintOpacity <= 0) { background.TintEnabled = false; return; }
            background.TintEnabled = true; background.TintColor = Page; background.TintOpacity = TintOpacity;
        }
    }

    public sealed class ThemePalette
    {
        public string Name { get; set; }
        public string Base { get; set; }
        public string Accent { get; set; }
        public bool Light { get; set; }
        public Brush BaseBrush { get { var brush = new SolidColorBrush(AdaptiveColors.Parse(Base, Colors.Gray)); brush.Freeze(); return brush; } }
        public Brush AccentBrush { get { var brush = new SolidColorBrush(AdaptiveColors.Parse(Accent, Colors.Gray)); brush.Freeze(); return brush; } }
    }

    public static class DashboardThemes
    {
        public const string HighContrastKey = "high-contrast", RetroArcadeKey = "retro-arcade";
        public const string GlassKey = "glass", MaterialKey = "material-you", PaletteKey = "palette", CustomPrefix = "custom-";

        // Ready-made palettes for the Color palette theme (base color, accent, light or dark).
        public static readonly IReadOnlyList<ThemePalette> Palettes = new[]
        {
            new ThemePalette { Name = "Ocean", Base = "#0F2A44", Accent = "#3FA9F5" },
            new ThemePalette { Name = "Sunset", Base = "#2B1622", Accent = "#FF7A45" },
            new ThemePalette { Name = "Forest", Base = "#14261C", Accent = "#5CCB7A" },
            new ThemePalette { Name = "Retro", Base = "#211A2E", Accent = "#FFC857" },
            new ThemePalette { Name = "Crimson", Base = "#1E1012", Accent = "#E53950" },
            new ThemePalette { Name = "Graphite", Base = "#1A1A1A", Accent = "#E0E0E0" },
            new ThemePalette { Name = "Sakura", Base = "#FBEFF3", Accent = "#D63C72", Light = true },
            new ThemePalette { Name = "Arctic", Base = "#EEF4F8", Accent = "#2F6FD6", Light = true },
        };

        private static readonly DashboardTheme[] launchers =
        {
            new DashboardTheme { Key = "steam", Name = "Steam style", Group = "Launcher style",
                Description = "Inspired by Steam's library: deep navy panels with a soft gradient, light blue accents, small corners and a calm fade.",
                Page = "#171A21", Page2 = "#1B2838", Surface = "#1E2B3A", Surface2 = "#2A475E", Accent = "#66C0F4", Text = "#C7D5E0", Title = "#FFFFFF", Border = "#2A475E",
                SurfaceOpacity = .9, SurfaceGradient = true, CornerRadius = 4, Shadow = true, TintOpacity = .35,
                ToolbarStyle = ToolbarButtonStyle.Filled, ToolbarHover = ToolbarButtonHover.Glow, ButtonCornerRadius = 2,
                ShelfHover = ShelfHoverEffect.Zoom, ShelfGlow = true, CoverCornerRadius = 2, Transition = DashboardTransition.Fade, TransitionMs = 220 },
            new DashboardTheme { Key = "xbox", Name = "Xbox style", Group = "Launcher style",
                Description = "Inspired by the Xbox dashboard: charcoal tiles, a green accent and focus border, square-ish corners and a quick slide.",
                Page = "#0E0E0E", Page2 = "#0F2410", Surface = "#1F1F1F", Surface2 = "#2D2D2D", Accent = "#3BB33B", Text = "#E6E6E6", Title = "#FFFFFF", Border = "#3A3A3A",
                SurfaceOpacity = .92, CornerRadius = 6, TitleBold = true, PanelHoverScale = 1.015, TintOpacity = .4,
                ToolbarStyle = ToolbarButtonStyle.Filled, ToolbarHover = ToolbarButtonHover.Grow, ButtonCornerRadius = 4,
                ShelfHover = ShelfHoverEffect.Pop, CoverCornerRadius = 4, Transition = DashboardTransition.SlideFade, TransitionMs = 260 },
            new DashboardTheme { Key = "playstation", Name = "PlayStation style", Group = "Launcher style",
                Description = "Inspired by the PlayStation home screen: translucent deep blue panels, white highlights, rounded cards that lift with a glow.",
                Page = "#00163A", Page2 = "#0B4C9C", Surface = "#0B1E3F", Surface2 = "#163E78", Accent = "#4DA3FF", Text = "#E8EEF7", Title = "#FFFFFF", Border = "#FFFFFF",
                SurfaceOpacity = .7, SurfaceGradient = true, CornerRadius = 14, BorderWidth = 1, BorderOpacity = .22, PanelHoverLift = 3, TintOpacity = .45,
                ToolbarStyle = ToolbarButtonStyle.Pill, ToolbarHover = ToolbarButtonHover.Glow,
                ShelfHover = ShelfHoverEffect.Lift, ShelfGlow = true, CoverCornerRadius = 10, Transition = DashboardTransition.ZoomIn, TransitionMs = 320 },
            new DashboardTheme { Key = "epic", Name = "Epic Games style", Group = "Launcher style",
                Description = "Inspired by the Epic Games launcher: near-black flat panels, a bright blue accent, medium corners and minimal effects.",
                Page = "#121212", Page2 = "#18181C", Surface = "#202024", Surface2 = "#2F2F35", Accent = "#2A8CFF", Text = "#CCCCCC", Title = "#FFFFFF", Border = "#303034",
                SurfaceOpacity = .95, CornerRadius = 8, Shadow = false, TintOpacity = .5,
                ToolbarStyle = ToolbarButtonStyle.Flat, ToolbarHover = ToolbarButtonHover.Lift, ButtonCornerRadius = 6,
                ShelfHover = ShelfHoverEffect.Lift, CoverCornerRadius = 8, Transition = DashboardTransition.Fade, TransitionMs = 180 },
            new DashboardTheme { Key = "gog", Name = "GOG Galaxy style", Group = "Launcher style",
                Description = "Inspired by GOG Galaxy: dark gray panels with thin borders, a violet accent, outlined buttons and gentle motion.",
                Page = "#1A1A1F", Page2 = "#2A1F38", Surface = "#26262B", Surface2 = "#36303F", Accent = "#B07CF0", Text = "#D6D6D6", Title = "#FFFFFF", Border = "#3E3A46",
                SurfaceOpacity = .93, CornerRadius = 6, BorderWidth = 1, TintOpacity = .4,
                ToolbarStyle = ToolbarButtonStyle.Outlined, ToolbarHover = ToolbarButtonHover.Lift, ButtonCornerRadius = 4,
                ShelfHover = ShelfHoverEffect.Lift, CoverCornerRadius = 4, Transition = DashboardTransition.Fade, TransitionMs = 220 },
            new DashboardTheme { Key = "big-picture", Name = "Big Picture style", Group = "Launcher style",
                Description = "Inspired by Steam Big Picture: dark slate, blue highlights and bold white titles for viewing at a distance.",
                Page = "#101725", Page2 = "#1A2940", Surface = "#1C2A3E", Surface2 = "#293E59", Accent = "#79C8FF", Text = "#F1F6FF", Title = "#FFFFFF", Border = "#546E90",
                SurfaceOpacity = 1, CornerRadius = 12, BorderWidth = 1, TitleBold = true, TintOpacity = .35,
                ToolbarStyle = ToolbarButtonStyle.Outlined, UseSurfaceForToolbarHighlight = true, ButtonCornerRadius = 8, CoverCornerRadius = 10, ShelfGlow = true, Transition = DashboardTransition.Fade, TransitionMs = 180 },
            new DashboardTheme { Key = "switch", Name = "Nintendo Switch style", Group = "Launcher style",
                Description = "Inspired by the Switch home menu: graphite surfaces, bright text, cyan highlights and a playful pop.",
                Page = "#24282E", Page2 = "#30353D", Surface = "#353B44", Surface2 = "#46515D", Accent = "#62D6E8", Text = "#F1F4F7", Title = "#FFFFFF", Border = "#59636E",
                SurfaceOpacity = .85, CornerRadius = 14, BorderWidth = 1, TitleBold = true, Shadow = false, TintOpacity = .35,
                ToolbarStyle = ToolbarButtonStyle.Pill, ToolbarHover = ToolbarButtonHover.Grow,
                ShelfHover = ShelfHoverEffect.Bounce, ShelfGlow = true, CoverCornerRadius = 12, Transition = DashboardTransition.ZoomIn, TransitionMs = 220 },
        };

        public static DashboardTheme HighContrast() => new DashboardTheme
        {
            Key = HighContrastKey, Name = "High Contrast", Group = "Look",
            Description = "Opaque black panels, white text and borders, yellow highlights and stationary effects.",
            Page = "#000000", Page2 = "#141414", Surface = "#000000", Surface2 = "#292929", Accent = "#FFDC58", Text = "#FFFFFF", Title = "#FFFFFF", Border = "#FFFFFF",
            SurfaceOpacity = 1, CornerRadius = 2, BorderWidth = 2, BorderOpacity = 1, TitleBold = true, TintOpacity = 1,
            ToolbarStyle = ToolbarButtonStyle.Outlined, ToolbarHover = ToolbarButtonHover.None, UseSurfaceForToolbarHighlight = true, UseSolidPopup = true, ButtonCornerRadius = 2,
            ShelfHover = ShelfHoverEffect.None, ShelfGlow = true, CoverCornerRadius = 2, Transition = DashboardTransition.None
        };

        public static DashboardTheme RetroArcade() => new DashboardTheme
        {
            Key = RetroArcadeKey, Name = "Retro Arcade", Group = "Look",
            Description = "Deep plum panels with bright amber highlights and square-edged cabinets.",
            Page = "#170F23", Page2 = "#2D1836", Surface = "#251931", Surface2 = "#3D284D", Accent = "#FFC86A", Text = "#F6EFFB", Title = "#FFFFFF", Border = "#81618F",
            SurfaceOpacity = .96, CornerRadius = 4, BorderWidth = 1, TitleBold = true, TintOpacity = .50,
            ToolbarStyle = ToolbarButtonStyle.Outlined, ToolbarHover = ToolbarButtonHover.Glow, UseSurfaceForToolbarHighlight = true, ButtonCornerRadius = 4,
            ShelfHover = ShelfHoverEffect.None, ShelfGlow = true, CoverCornerRadius = 4, Transition = DashboardTransition.Fade, TransitionMs = 180
        };

        public static DashboardTheme Glass() => new DashboardTheme
        {
            Key = GlassKey, Name = "Glass", Group = "Look", Kind = DashboardThemeKind.Glass,
            Description = "Translucent frosted panels with soft light borders and readable text that follows the background. Shows best over a colorful background with little blur.",
            Page = "#3A2A6A", Page2 = "#1F6F8B", Surface = "#FFFFFF", Surface2 = "#FFFFFF", Accent = "#FFFFFF", Text = "#F4F4F6", Title = "#FFFFFF", Border = "#FFFFFF",
            SurfaceOpacity = .10, CornerRadius = 16, BorderWidth = 1, BorderOpacity = .45, TintOpacity = 0,
            ToolbarStyle = ToolbarButtonStyle.Pill, ToolbarHover = ToolbarButtonHover.Glow,
            ShelfHover = ShelfHoverEffect.Lift, ShelfGlow = true, CoverCornerRadius = 10, Transition = DashboardTransition.Fade, TransitionMs = 300
        };

        // Material You from one seed color: panels follow the Material You palette live (from the background or the seed);
        // toolbar buttons, shelves and the popup take the palette of the seed at the moment the theme is applied.
        public static DashboardTheme Material(Color seed, bool dark)
        {
            var palette = AdaptiveColors.Material(seed, dark);
            string Hex(Color color) => "#" + color.R.ToString("X2") + color.G.ToString("X2") + color.B.ToString("X2");
            return new DashboardTheme
            {
                Key = MaterialKey, Name = "Material You", Group = "Look", Kind = DashboardThemeKind.MaterialYou, Light = !dark,
                Description = "Rounded tonal surfaces whose colors come from one seed color or from the current background, with pill buttons and soft motion.",
                Page = Hex(AdaptiveColors.FromHsl(0, 0, dark ? .06 : .9)), Page2 = Hex(palette.PrimaryContainer), Surface = Hex(palette.Surface), Surface2 = Hex(palette.PrimaryContainer),
                Accent = Hex(palette.Primary), Text = Hex(palette.OnSurface), Title = Hex(palette.OnSurface), Border = Hex(palette.Outline),
                SurfaceOpacity = .82, CornerRadius = 22, TintOpacity = .2, PanelHoverScale = 1.01,
                ToolbarStyle = ToolbarButtonStyle.Pill, ToolbarHover = ToolbarButtonHover.Grow,
                ShelfHover = ShelfHoverEffect.Lift, CoverCornerRadius = 16, Transition = DashboardTransition.SlideFade, TransitionMs = 300
            };
        }

        // Color palette: a full, readable set of colors built from a base color and an accent.
        public static DashboardTheme FromPalette(string baseColor, string accentColor, bool light)
        {
            var baseValue = AdaptiveColors.Parse(baseColor, Color.FromRgb(0x1A, 0x1A, 0x1A));
            var accent = AdaptiveColors.Parse(accentColor, Color.FromRgb(0x21, 0x96, 0xF3));
            AdaptiveColors.ToHsl(baseValue, out var h, out var s, out _);
            var tone = Math.Min(s, .35);
            string Hex(Color color) => "#" + color.R.ToString("X2") + color.G.ToString("X2") + color.B.ToString("X2");
            var surface = light ? AdaptiveColors.FromHsl(h, tone, .97) : AdaptiveColors.FromHsl(h, tone, .14);
            var surface2 = light ? AdaptiveColors.FromHsl(h, tone, .89) : AdaptiveColors.FromHsl(h, tone, .23);
            var text = light ? AdaptiveColors.FromHsl(h, .18, .16) : AdaptiveColors.FromHsl(h, .14, .88);
            // The accent must stand out on the panels (icons, titles, chart bars): move its lightness until it reaches 3:1.
            AdaptiveColors.ToHsl(accent, out var ah, out var aSat, out var al);
            for (var step = 0; step < 20 && AdaptiveColors.Contrast(accent, surface) < 3; ++step)
                accent = AdaptiveColors.FromHsl(ah, aSat, al = light ? al - .04 : al + .04);
            var title = AdaptiveColors.Contrast(accent, surface) >= 4.5 ? accent : (light ? AdaptiveColors.FromHsl(h, .2, .1) : Colors.White);
            return new DashboardTheme
            {
                Key = PaletteKey, Name = "Color palette", Group = "Look", Kind = DashboardThemeKind.Palette, Light = light,
                Description = "A matching set of colors built from the base color and accent you pick: panels, text, titles, buttons, shelves and the popup.",
                Page = Hex(light ? AdaptiveColors.FromHsl(h, Math.Min(s, .4), .9) : AdaptiveColors.FromHsl(h, Math.Min(s, .5), .07)), Page2 = Hex(light ? surface2 : AdaptiveColors.FromHsl(h, Math.Min(s, .5), .16)),
                Surface = Hex(surface), Surface2 = Hex(surface2), Accent = Hex(accent), Text = Hex(text), Title = Hex(title), Border = Hex(AdaptiveColors.Over(accent, .35, surface)),
                SurfaceOpacity = .9, CornerRadius = 12, BorderWidth = 1, TitleBold = true, TintOpacity = .35, PanelHoverLift = 2,
                ToolbarStyle = ToolbarButtonStyle.Filled, ToolbarHover = ToolbarButtonHover.Lift, ButtonCornerRadius = 8,
                ShelfHover = ShelfHoverEffect.Lift, ShelfGlow = true, CoverCornerRadius = 8, Transition = DashboardTransition.Fade, TransitionMs = 250
            };
        }

        public static IReadOnlyList<DashboardTheme> Launchers => launchers;

        // ---- my themes: save, export and import ----

        // A saved copy of a theme under a new name (a new key, in "My themes").
        public static DashboardTheme MakeCustom(DashboardTheme source, string name)
        {
            var theme = source.Copy();
            theme.Key = CustomPrefix + Guid.NewGuid().ToString("N");
            theme.Group = theme.IsSavedLook ? "Saved look" : "My themes";
            theme.Name = string.IsNullOrWhiteSpace(name) ? source.Name + " (mine)" : name.Trim();
            if (string.IsNullOrWhiteSpace(theme.Description) || !source.IsCustom) theme.Description = "My theme, based on " + source.Name + ".";
            return theme;
        }

        public const string FileFormat = "StartPage dashboard themes";
        private sealed class ThemeFile { public string Format { get; set; } = FileFormat; public int Version { get; set; } = 1; public List<DashboardTheme> Themes { get; set; } = new List<DashboardTheme>(); }
        private static Newtonsoft.Json.JsonSerializerSettings FileSettings() => new Newtonsoft.Json.JsonSerializerSettings
        {
            TypeNameHandling = Newtonsoft.Json.TypeNameHandling.None, MetadataPropertyHandling = Newtonsoft.Json.MetadataPropertyHandling.Ignore, MaxDepth = 16,
            Formatting = Newtonsoft.Json.Formatting.Indented, ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace
        };

        public static string Export(IEnumerable<DashboardTheme> themes)
        {
            var file = new ThemeFile { Themes = (themes ?? Enumerable.Empty<DashboardTheme>()).Where(theme => theme != null).Select(theme => theme.Copy()).ToList() };
            if (file.Themes.Count == 0) throw new ArgumentException("Choose a theme to export.");
            return Newtonsoft.Json.JsonConvert.SerializeObject(file, FileSettings());
        }

        // Reads a theme file (a StartPage theme file, a list of themes or one theme). Every theme gets a new key in "My themes";
        // values are checked by the theme itself (invalid colors and numbers keep their defaults).
        public static List<DashboardTheme> Import(string json)
        {
            Newtonsoft.Json.Linq.JToken token;
            try { token = Newtonsoft.Json.JsonConvert.DeserializeObject<Newtonsoft.Json.Linq.JToken>(json ?? string.Empty, FileSettings()); }
            catch (Exception ex) { throw new ArgumentException("This is not a dashboard theme file (" + ex.Message + ")."); }
            var items = token is Newtonsoft.Json.Linq.JObject obj && obj["Themes"] is Newtonsoft.Json.Linq.JArray list ? list
                : token as Newtonsoft.Json.Linq.JArray ?? (token is Newtonsoft.Json.Linq.JObject single && single["Name"] != null ? new Newtonsoft.Json.Linq.JArray(single) : null);
            if (items == null || items.Count == 0) throw new ArgumentException("This file has no dashboard themes.");
            if (items.Count > 200) throw new ArgumentException("This file has too many themes (at most 200).");
            var serializer = Newtonsoft.Json.JsonSerializer.Create(FileSettings());
            var themes = new List<DashboardTheme>();
            foreach (var item in items.OfType<Newtonsoft.Json.Linq.JObject>())
            {
                DashboardTheme theme;
                try { theme = item.ToObject<DashboardTheme>(serializer); }
                catch (Exception) { continue; }
                if (theme == null || item["Name"] == null) continue;
                theme.Key = CustomPrefix + Guid.NewGuid().ToString("N"); theme.Group = theme.IsSavedLook ? "Saved look" : "My themes";
                themes.Add(theme);
            }
            if (themes.Count == 0) throw new ArgumentException("This file has no readable dashboard themes.");
            return themes;
        }

        // Every theme for the menu (Material You and Color palette with their current colors).
        public static List<DashboardTheme> All(Color materialSeed, bool materialDark, ThemePalette palette)
        {
            var list = new List<DashboardTheme> { Glass(), HighContrast(), RetroArcade(), Material(materialSeed, materialDark), FromPalette(palette?.Base, palette?.Accent, palette?.Light == true) };
            list.AddRange(launchers.Select(theme => theme.Copy()));
            return list;
        }
    }
}
