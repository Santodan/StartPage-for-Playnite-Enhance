using Playnite.SDK;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;

namespace LandingPage.Settings
{
    // Step 25.11: how StartPage changes Playnite's own sidebar and the window's caption strip (the top bar of the library
    // only exists in the library view, see the roadmap findings). Nothing here writes Playnite's settings: every change is
    // made on the live window and given back exactly when turned off, when another view opens (unless "everywhere"), when
    // Playnite closes, and never in Fullscreen mode. Applied by Utils.PlayniteChrome. Not carried by dashboard profiles
    // (it is about Playnite's window, like the window backdrop).
    public enum SidebarDisplayMode { Visible, AutoHide, Hidden }
    public enum CaptionButtonsMode { Visible, OnHover, Faded }
    // Where the sidebar sits while StartPage changes it (Playnite = the side chosen in Playnite settings).
    public enum SidebarPlacement { Playnite, Left, Right, Top, Bottom }
    // Where the buttons gather along the sidebar (Theme = as the theme places them).
    public enum ButtonsAlignment { Theme, Start, Center, End }
    // Where the logo (Playnite's main menu) sits: before or after the buttons.
    // Step 25.11 (owner request): also next to the buttons, or in their middle like a home button (Start/End keep their
    // saved values).
    public enum LogoPlacement { Start, End, BeforeButtons, AfterButtons, Center }
    public enum IconGlowMode { Off, OnHover, Always }
    // The sidebar's frame: the theme's, or a floating rounded glass dock.
    public enum SidebarStyleKind { Theme, GlassDock }
    // Where one of the theme's parts beside the buttons goes (Theme = where the theme puts it, in one row on Top/Bottom).
    public enum PartPlacement { Theme, Before, After, Hidden }

    // A theme part beside the sidebar buttons (Glassnite Desktop's Options), by its name in the theme.
    public class SidebarPartRule : ObservableObject
    {
        private string name = string.Empty;
        public string Name { get => name; set => SetValue(ref name, value ?? string.Empty); }
        private string label = string.Empty;
        public string Label { get => label; set => SetValue(ref label, value ?? string.Empty); }
        private PartPlacement placement = PartPlacement.Theme;
        public PartPlacement Placement { get => placement; set => SetValue(ref placement, Enum.IsDefined(typeof(PartPlacement), value) ? value : PartPlacement.Theme); }
        private bool missing;
        [Newtonsoft.Json.JsonIgnore, Playnite.SDK.Data.DontSerialize]
        public bool Missing { get => missing; set => SetValue(ref missing, value); }
    }

    // One of Playnite's sidebar buttons, by its title. The list order is the order of the buttons.
    public class SidebarButtonRule : ObservableObject
    {
        private string title = string.Empty;
        public string Title { get => title; set => SetValue(ref title, value ?? string.Empty); }
        private bool hidden;
        public bool Hidden { get => hidden; set => SetValue(ref hidden, value); }
        // StartPage's own button: never hidden (the way back to StartPage).
        [Newtonsoft.Json.JsonIgnore, Playnite.SDK.Data.DontSerialize]
        public bool CanHide => !string.Equals(Title, Utils.PlayniteChrome.OwnTitle, StringComparison.Ordinal);
        // Shown in the editor when the button is not in Playnite's sidebar right now (an extension that is not loaded).
        private bool missing;
        [Newtonsoft.Json.JsonIgnore, Playnite.SDK.Data.DontSerialize]
        public bool Missing { get => missing; set => SetValue(ref missing, value); }
    }

    public class PlayniteChromeSettings : ObservableObject
    {
        private SidebarDisplayMode sidebarMode = SidebarDisplayMode.Visible;
        public SidebarDisplayMode SidebarMode { get => sidebarMode; set => SetValue(ref sidebarMode, Enum.IsDefined(typeof(SidebarDisplayMode), value) ? value : SidebarDisplayMode.Visible); }

        // Auto-hide: how close to the window edge the mouse must come (px), and how long the sidebar stays after it left (ms).
        private double revealEdge = 8;
        public double RevealEdge { get => revealEdge; set => SetValue(ref revealEdge, Clamp(value, 2, 60, 8)); }
        private double hideDelay = 500;
        public double HideDelay { get => hideDelay; set => SetValue(ref hideDelay, Clamp(value, 0, 3000, 500)); }

        // Off: sidebar mode, look and caption buttons only while StartPage is open. On: in every Desktop view.
        private bool applyEverywhere;
        public bool ApplyEverywhere { get => applyEverywhere; set => SetValue(ref applyEverywhere, value); }

        private bool useSidebarColor;
        public bool UseSidebarColor { get => useSidebarColor; set => SetValue(ref useSidebarColor, value); }
        private string sidebarColor = "#101418";
        public string SidebarColor { get => sidebarColor; set => SetValue(ref sidebarColor, string.IsNullOrWhiteSpace(value) ? "#101418" : value.Trim()); }
        private double sidebarColorOpacity = .75;
        public double SidebarColorOpacity { get => sidebarColorOpacity; set => SetValue(ref sidebarColorOpacity, Clamp(value, 0, 1, .75)); }
        private double sidebarOpacity = 1;
        public double SidebarOpacity { get => sidebarOpacity; set => SetValue(ref sidebarOpacity, Clamp(value, .1, 1, 1)); }
        // Step 25.11 (owner request, like the shelves' info background): the sidebar's background (own color, the theme's,
        // or the glass dock's tint) fades from its full color at the window edge to clear toward the dashboard, over this
        // share of its width (or height on the top or bottom).
        private bool sidebarFade;
        public bool SidebarFade { get => sidebarFade; set => SetValue(ref sidebarFade, value); }
        private double sidebarFadeLength = 0.6;
        public double SidebarFadeLength { get => sidebarFadeLength; set => SetValue(ref sidebarFadeLength, Clamp(value, 0.1, 1, 0.6)); }
        private double sidebarScale = 1;
        public double SidebarScale { get => sidebarScale; set => SetValue(ref sidebarScale, Clamp(value, .5, 2, 1)); }

        private SidebarPlacement sidebarPosition = SidebarPlacement.Playnite;
        public SidebarPlacement SidebarPosition { get => sidebarPosition; set => SetValue(ref sidebarPosition, Enum.IsDefined(typeof(SidebarPlacement), value) ? value : SidebarPlacement.Playnite); }

        // ---- glass dock: a floating, rounded, tinted frame with a highlight behind the open view's button
        private SidebarStyleKind sidebarStyle = SidebarStyleKind.Theme;
        public SidebarStyleKind SidebarStyle { get => sidebarStyle; set => SetValue(ref sidebarStyle, Enum.IsDefined(typeof(SidebarStyleKind), value) ? value : SidebarStyleKind.Theme); }
        private bool dockFitButtons = true;
        public bool DockFitButtons { get => dockFitButtons; set => SetValue(ref dockFitButtons, value); }
        private double dockCornerRadius = 22;
        public double DockCornerRadius { get => dockCornerRadius; set => SetValue(ref dockCornerRadius, Clamp(value, 0, 60, 22)); }
        private double dockGap = 10;
        public double DockGap { get => dockGap; set => SetValue(ref dockGap, Clamp(value, 0, 60, 10)); }
        private double dockPadding = 6;
        public double DockPadding { get => dockPadding; set => SetValue(ref dockPadding, Clamp(value, 0, 40, 6)); }
        // The glass without an own background color. Until step 25.16 the dock had a color of its own beside the sidebar's
        // background color, which it ignored; a color saved for the dock becomes the background color when it is loaded
        // (older files hold the style before the tint, and the tint before its opacity).
        public const string GlassColor = "#121212";
        public const double GlassOpacity = .78;
        private string savedTint;
        public string DockTint { get => null; set => savedTint = value; }
        public bool ShouldSerializeDockTint() => false;
        public double DockTintOpacity
        {
            get => GlassOpacity;
            set
            {
                if (savedTint == null) return;
                var tint = Color(savedTint, GlassColor); savedTint = null;
                if (SidebarStyle != SidebarStyleKind.GlassDock) return;
                var opacity = Clamp(value, 0, 1, GlassOpacity);
                UseSidebarColor = !string.Equals(tint, GlassColor, StringComparison.OrdinalIgnoreCase) || opacity != GlassOpacity;
                if (UseSidebarColor) { SidebarColor = tint; SidebarColorOpacity = opacity; }
            }
        }
        public bool ShouldSerializeDockTintOpacity() => false;
        private string dockBorderColor = "#E04848";
        public string DockBorderColor { get => dockBorderColor; set => SetValue(ref dockBorderColor, Color(value, "#E04848")); }
        private double dockBorderOpacity = .45;
        public double DockBorderOpacity { get => dockBorderOpacity; set => SetValue(ref dockBorderOpacity, Clamp(value, 0, 1, .45)); }
        private double dockBorderThickness = 1;
        public double DockBorderThickness { get => dockBorderThickness; set => SetValue(ref dockBorderThickness, Clamp(value, 0, 6, 1)); }
        private bool dockShadow = true;
        public bool DockShadow { get => dockShadow; set => SetValue(ref dockShadow, value); }
        private string dockHighlightColor = "#E04848";
        public string DockHighlightColor { get => dockHighlightColor; set => SetValue(ref dockHighlightColor, Color(value, "#E04848")); }
        private double dockHighlightOpacity = .3;
        public double DockHighlightOpacity { get => dockHighlightOpacity; set => SetValue(ref dockHighlightOpacity, Clamp(value, 0, 1, .3)); }
        private double dockButtonSize = 44;
        public double DockButtonSize { get => dockButtonSize; set => SetValue(ref dockButtonSize, Clamp(value, 24, 80, 44)); }
        private double dockButtonRadius = 16;
        public double DockButtonRadius { get => dockButtonRadius; set => SetValue(ref dockButtonRadius, Clamp(value, 0, 40, 16)); }

        // ---- hover animation of the sidebar buttons (the shelves' hover effects)
        private Models.ShelfHoverEffect sidebarHoverEffect = Models.ShelfHoverEffect.None;
        public Models.ShelfHoverEffect SidebarHoverEffect { get => sidebarHoverEffect; set => SetValue(ref sidebarHoverEffect, Enum.IsDefined(typeof(Models.ShelfHoverEffect), value) ? value : Models.ShelfHoverEffect.None); }
        private double sidebarHoverLift = 6;
        public double SidebarHoverLift { get => sidebarHoverLift; set => SetValue(ref sidebarHoverLift, Clamp(value, 0, 30, 6)); }
        // How many neighbors the Dock, Wave, Spread and Spotlight effects reach (in buttons).
        private double sidebarHoverReach = 1.6;
        public double SidebarHoverReach { get => sidebarHoverReach; set => SetValue(ref sidebarHoverReach, Clamp(value, .5, 4, 1.6)); }
        private double sidebarHoverDuration = 160;
        public double SidebarHoverDuration { get => sidebarHoverDuration; set => SetValue(ref sidebarHoverDuration, Clamp(value, 50, 600, 160)); }
        private double sidebarHoverTilt = 8;
        public double SidebarHoverTilt { get => sidebarHoverTilt; set => SetValue(ref sidebarHoverTilt, Clamp(value, 0, 15, 8)); }

        // ---- sidebar buttons: layout and effects (on top of the theme's style)
        private ButtonsAlignment sidebarButtonsAlignment = ButtonsAlignment.Theme;
        public ButtonsAlignment SidebarButtonsAlignment { get => sidebarButtonsAlignment; set => SetValue(ref sidebarButtonsAlignment, Enum.IsDefined(typeof(ButtonsAlignment), value) ? value : ButtonsAlignment.Theme); }
        private LogoPlacement sidebarLogoPosition = LogoPlacement.Start;
        public LogoPlacement SidebarLogoPosition { get => sidebarLogoPosition; set => SetValue(ref sidebarLogoPosition, Enum.IsDefined(typeof(LogoPlacement), value) ? value : LogoPlacement.Start); }
        private double sidebarButtonScale = 1;
        public double SidebarButtonScale { get => sidebarButtonScale; set => SetValue(ref sidebarButtonScale, Clamp(value, .5, 2, 1)); }
        // Space between buttons in px; -1 = the theme's.
        private double sidebarButtonSpacing = -1;
        public double SidebarButtonSpacing { get => sidebarButtonSpacing; set => SetValue(ref sidebarButtonSpacing, Clamp(value, -1, 40, -1)); }
        private double sidebarIconOpacity = 1;
        public double SidebarIconOpacity { get => sidebarIconOpacity; set => SetValue(ref sidebarIconOpacity, Clamp(value, .1, 1, 1)); }
        // Size of the hovered button for the hover effects (Zoom, Dock, Pop...).
        private double sidebarHoverZoom = 1.25;
        public double SidebarHoverZoom { get => sidebarHoverZoom; set => SetValue(ref sidebarHoverZoom, Clamp(value, 1, 1.6, 1.25)); }
        private IconGlowMode sidebarIconGlow = IconGlowMode.Off;
        public IconGlowMode SidebarIconGlow { get => sidebarIconGlow; set => SetValue(ref sidebarIconGlow, Enum.IsDefined(typeof(IconGlowMode), value) ? value : IconGlowMode.Off); }
        private string sidebarGlowColor = "#4FA8FF";
        public string SidebarGlowColor { get => sidebarGlowColor; set => SetValue(ref sidebarGlowColor, Color(value, "#4FA8FF")); }
        private double sidebarGlowSize = 14;
        public double SidebarGlowSize { get => sidebarGlowSize; set => SetValue(ref sidebarGlowSize, Clamp(value, 2, 40, 14)); }

        // Icon colors of the sidebar buttons (icons drawn from an icon font; picture icons keep their own colors).
        private bool useSidebarIconColors;
        public bool UseSidebarIconColors { get => useSidebarIconColors; set => SetValue(ref useSidebarIconColors, value); }
        private string sidebarIconColor = "#C8CDD4";
        public string SidebarIconColor { get => sidebarIconColor; set => SetValue(ref sidebarIconColor, Color(value, "#C8CDD4")); }
        private string sidebarIconHoverColor = "#FFFFFF";
        public string SidebarIconHoverColor { get => sidebarIconHoverColor; set => SetValue(ref sidebarIconHoverColor, Color(value, "#FFFFFF")); }
        private string sidebarIconSelectedColor = "#4FA8FF";
        public string SidebarIconSelectedColor { get => sidebarIconSelectedColor; set => SetValue(ref sidebarIconSelectedColor, Color(value, "#4FA8FF")); }

        // Order and visibility of Playnite's sidebar buttons. Applied in every Desktop view (moving buttons only while
        // StartPage is open would shift them under the mouse); empty = Playnite's own order, nothing hidden.
        private ObservableCollection<SidebarButtonRule> sidebarButtons = new ObservableCollection<SidebarButtonRule>();
        public ObservableCollection<SidebarButtonRule> SidebarButtons
        {
            get => sidebarButtons;
            set { Unhook(sidebarButtons); sidebarButtons = value ?? new ObservableCollection<SidebarButtonRule>(); Hook(sidebarButtons); OnPropertyChanged(); RaiseChanged(); }
        }

        // The theme's parts beside the buttons (one rule per part seen; the logo has SidebarLogoPosition).
        private ObservableCollection<SidebarPartRule> sidebarParts = new ObservableCollection<SidebarPartRule>();
        public ObservableCollection<SidebarPartRule> SidebarParts
        {
            get => sidebarParts;
            set { UnhookParts(sidebarParts); sidebarParts = value ?? new ObservableCollection<SidebarPartRule>(); HookParts(sidebarParts); OnPropertyChanged(); RaiseChanged(); }
        }

        // Adds the parts the current theme has and marks the remembered ones it does not have.
        public void SyncParts(IList<Tuple<string, string>> current)
        {
            if (current == null) return;
            foreach (var part in current)
            {
                var rule = SidebarParts.FirstOrDefault(item => item.Name == part.Item1);
                if (rule == null) SidebarParts.Add(new SidebarPartRule { Name = part.Item1, Label = part.Item2 });
                else rule.Label = part.Item2;
            }
            foreach (var rule in SidebarParts) rule.Missing = !current.Any(part => part.Item1 == rule.Name);
        }

        private CaptionButtonsMode captionButtons = CaptionButtonsMode.Visible;
        public CaptionButtonsMode CaptionButtons { get => captionButtons; set => SetValue(ref captionButtons, Enum.IsDefined(typeof(CaptionButtonsMode), value) ? value : CaptionButtonsMode.Visible); }
        private double captionButtonsOpacity = .35;
        public double CaptionButtonsOpacity { get => captionButtonsOpacity; set => SetValue(ref captionButtonsOpacity, Clamp(value, 0, 1, .35)); }
        // Hides the whole caption strip (title and window buttons) and shrinks the window's drag area to a thin strip at the
        // top, so the dashboard uses the whole window (use the Toolbar widget's window buttons instead).
        private bool hideTopBar;
        public bool HideTopBar { get => hideTopBar; set => SetValue(ref hideTopBar, value); }
        private double dragStripHeight = 6;
        public double DragStripHeight { get => dragStripHeight; set => SetValue(ref dragStripHeight, Clamp(value, 0, 40, 6)); }
        private bool hideWindowTitle;
        public bool HideWindowTitle { get => hideWindowTitle; set => SetValue(ref hideWindowTitle, value); }
        // Window buttons on the left (title moves right) and in close-maximize-minimize order.
        private bool captionButtonsLeft;
        public bool CaptionButtonsLeft { get => captionButtonsLeft; set => SetValue(ref captionButtonsLeft, value); }
        private bool captionCloseFirst;
        public bool CaptionCloseFirst { get => captionCloseFirst; set => SetValue(ref captionCloseFirst, value); }
        private double captionButtonScale = 1;
        public double CaptionButtonScale { get => captionButtonScale; set => SetValue(ref captionButtonScale, Clamp(value, .5, 2, 1)); }
        private double captionButtonSpacing = -1;
        public double CaptionButtonSpacing { get => captionButtonSpacing; set => SetValue(ref captionButtonSpacing, Clamp(value, -1, 40, -1)); }
        private double captionHoverZoom = 1;
        public double CaptionHoverZoom { get => captionHoverZoom; set => SetValue(ref captionHoverZoom, Clamp(value, 1, 1.6, 1)); }
        private IconGlowMode captionGlow = IconGlowMode.Off;
        public IconGlowMode CaptionGlow { get => captionGlow; set => SetValue(ref captionGlow, Enum.IsDefined(typeof(IconGlowMode), value) ? value : IconGlowMode.Off); }
        private string captionGlowColor = "#FF5050";
        public string CaptionGlowColor { get => captionGlowColor; set => SetValue(ref captionGlowColor, Color(value, "#FF5050")); }
        // The window title's own color and size (0 = the theme's size).
        private bool useTitleColor;
        public bool UseTitleColor { get => useTitleColor; set => SetValue(ref useTitleColor, value); }
        private string titleColor = "#FFFFFF";
        public string TitleColor { get => titleColor; set => SetValue(ref titleColor, Color(value, "#FFFFFF")); }
        private double titleSize = 0;
        public double TitleSize { get => titleSize; set => SetValue(ref titleSize, Clamp(value, 0, 40, 0)); }

        // Icon colors of the window buttons (minimize, maximize, close).
        private bool useCaptionButtonColors;
        public bool UseCaptionButtonColors { get => useCaptionButtonColors; set => SetValue(ref useCaptionButtonColors, value); }
        private string captionButtonColor = "#C8CDD4";
        public string CaptionButtonColor { get => captionButtonColor; set => SetValue(ref captionButtonColor, Color(value, "#C8CDD4")); }
        private string captionButtonHoverColor = "#FFFFFF";
        public string CaptionButtonHoverColor { get => captionButtonHoverColor; set => SetValue(ref captionButtonHoverColor, Color(value, "#FFFFFF")); }

        // What was found and applied, for the settings page.
        private string status = string.Empty;
        [Newtonsoft.Json.JsonIgnore, Playnite.SDK.Data.DontSerialize]
        public string Status { get => status; set => SetValue(ref status, value ?? string.Empty); }

        // Raised for any change that must be applied again (a property, a button rule, the list itself).
        public event EventHandler Changed;

        public PlayniteChromeSettings()
        {
            Hook(sidebarButtons);
            HookParts(sidebarParts);
            PropertyChanged += (s, e) => { if (e.PropertyName != nameof(Status) && e.PropertyName != nameof(SidebarButtons)) RaiseChanged(); };
        }

        // Adds the buttons Playnite shows now and the list does not know yet, after the known ones, and marks the
        // remembered ones that are not there now.
        public void SyncButtons(IList<string> current)
        {
            if (current == null) return;
            foreach (var title in current)
                if (!string.IsNullOrEmpty(title) && !SidebarButtons.Any(rule => rule.Title == title)) SidebarButtons.Add(new SidebarButtonRule { Title = title });
            foreach (var rule in SidebarButtons) rule.Missing = !current.Contains(rule.Title);
        }

        public void MoveButton(SidebarButtonRule rule, int offset)
        {
            var index = SidebarButtons.IndexOf(rule); var target = index + offset;
            if (index < 0 || target < 0 || target >= SidebarButtons.Count) return;
            SidebarButtons.Move(index, target);
        }

        public void Reset()
        {
            var defaults = new PlayniteChromeSettings();
            SidebarMode = defaults.SidebarMode; RevealEdge = defaults.RevealEdge; HideDelay = defaults.HideDelay; ApplyEverywhere = defaults.ApplyEverywhere;
            UseSidebarColor = defaults.UseSidebarColor; SidebarColor = defaults.SidebarColor; SidebarColorOpacity = defaults.SidebarColorOpacity;
            SidebarOpacity = defaults.SidebarOpacity; SidebarScale = defaults.SidebarScale; SidebarFade = defaults.SidebarFade; SidebarFadeLength = defaults.SidebarFadeLength;
            UseSidebarIconColors = defaults.UseSidebarIconColors; SidebarIconColor = defaults.SidebarIconColor; SidebarIconHoverColor = defaults.SidebarIconHoverColor; SidebarIconSelectedColor = defaults.SidebarIconSelectedColor;
            SidebarStyle = defaults.SidebarStyle; DockFitButtons = defaults.DockFitButtons; DockCornerRadius = defaults.DockCornerRadius; DockGap = defaults.DockGap; DockPadding = defaults.DockPadding;
            DockBorderColor = defaults.DockBorderColor; DockBorderOpacity = defaults.DockBorderOpacity; DockBorderThickness = defaults.DockBorderThickness;
            DockShadow = defaults.DockShadow; DockHighlightColor = defaults.DockHighlightColor; DockHighlightOpacity = defaults.DockHighlightOpacity; DockButtonRadius = defaults.DockButtonRadius; DockButtonSize = defaults.DockButtonSize; HideTopBar = defaults.HideTopBar; DragStripHeight = defaults.DragStripHeight;
            SidebarHoverEffect = defaults.SidebarHoverEffect; SidebarHoverLift = defaults.SidebarHoverLift; SidebarHoverReach = defaults.SidebarHoverReach; SidebarHoverDuration = defaults.SidebarHoverDuration; SidebarHoverTilt = defaults.SidebarHoverTilt;
            SidebarPosition = defaults.SidebarPosition; SidebarButtonsAlignment = defaults.SidebarButtonsAlignment; SidebarLogoPosition = defaults.SidebarLogoPosition;
            SidebarButtonScale = defaults.SidebarButtonScale; SidebarButtonSpacing = defaults.SidebarButtonSpacing; SidebarIconOpacity = defaults.SidebarIconOpacity; SidebarHoverZoom = defaults.SidebarHoverZoom;
            SidebarIconGlow = defaults.SidebarIconGlow; SidebarGlowColor = defaults.SidebarGlowColor; SidebarGlowSize = defaults.SidebarGlowSize;
            CaptionButtonsLeft = defaults.CaptionButtonsLeft; CaptionCloseFirst = defaults.CaptionCloseFirst; CaptionButtonScale = defaults.CaptionButtonScale; CaptionButtonSpacing = defaults.CaptionButtonSpacing;
            CaptionHoverZoom = defaults.CaptionHoverZoom; CaptionGlow = defaults.CaptionGlow; CaptionGlowColor = defaults.CaptionGlowColor; UseTitleColor = defaults.UseTitleColor; TitleColor = defaults.TitleColor; TitleSize = defaults.TitleSize;
            UseCaptionButtonColors = defaults.UseCaptionButtonColors; CaptionButtonColor = defaults.CaptionButtonColor; CaptionButtonHoverColor = defaults.CaptionButtonHoverColor;
            CaptionButtons = defaults.CaptionButtons; CaptionButtonsOpacity = defaults.CaptionButtonsOpacity; HideWindowTitle = defaults.HideWindowTitle;
            SidebarButtons.Clear();
            foreach (var part in SidebarParts) part.Placement = PartPlacement.Theme;
        }

        private void Hook(ObservableCollection<SidebarButtonRule> list)
        {
            list.CollectionChanged += ButtonsChanged;
            foreach (var rule in list) rule.PropertyChanged += RuleChanged;
        }
        private void Unhook(ObservableCollection<SidebarButtonRule> list)
        {
            if (list == null) return;
            list.CollectionChanged -= ButtonsChanged;
            foreach (var rule in list) rule.PropertyChanged -= RuleChanged;
        }
        private void ButtonsChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.OldItems != null) foreach (SidebarButtonRule rule in e.OldItems) rule.PropertyChanged -= RuleChanged;
            if (e.NewItems != null) foreach (SidebarButtonRule rule in e.NewItems) rule.PropertyChanged += RuleChanged;
            if (e.Action == NotifyCollectionChangedAction.Reset) { foreach (var rule in SidebarButtons) { rule.PropertyChanged -= RuleChanged; rule.PropertyChanged += RuleChanged; } }
            RaiseChanged();
        }
        private void HookParts(ObservableCollection<SidebarPartRule> list) { list.CollectionChanged += PartsChanged; foreach (var rule in list) rule.PropertyChanged += PartChanged; }
        private void UnhookParts(ObservableCollection<SidebarPartRule> list) { if (list == null) return; list.CollectionChanged -= PartsChanged; foreach (var rule in list) rule.PropertyChanged -= PartChanged; }
        private void PartsChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.OldItems != null) foreach (SidebarPartRule rule in e.OldItems) rule.PropertyChanged -= PartChanged;
            if (e.NewItems != null) foreach (SidebarPartRule rule in e.NewItems) rule.PropertyChanged += PartChanged;
            RaiseChanged();
        }
        private void PartChanged(object sender, PropertyChangedEventArgs e) { if (e.PropertyName == nameof(SidebarPartRule.Placement)) RaiseChanged(); }
        private void RuleChanged(object sender, PropertyChangedEventArgs e) { if (e.PropertyName == nameof(SidebarButtonRule.Hidden)) RaiseChanged(); }
        private void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);

        private static string Color(string value, string fallback) => string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        private static double Clamp(double value, double min, double max, double fallback) => double.IsNaN(value) || double.IsInfinity(value) ? fallback : Math.Max(min, Math.Min(max, value));
    }
}
