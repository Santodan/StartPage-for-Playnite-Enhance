using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Input;
using LandingPage.Controls;
using LandingPage.Models;
using LandingPage.Models.Layout;
using Playnite.SDK;

namespace LandingPage.ViewModels
{
    // Step 25.13: the dashboard theme menu (Manage dashboard pages > Dashboard theme). A theme restyles, on the page shown
    // or on every page: widget panels (and Featured / game detail sections with their own look), toolbar buttons, shelves
    // and their game details popup, the page transition, the background tint and the page accent. Each part can be left
    // out. Before applying, a full dashboard profile is saved; every option the theme changed is remembered (by page and
    // widget, not by object, so it survives page switches and the settings window) so "Reset to the previous look" puts
    // back exactly those values until Playnite restarts.
    public partial class StartPageViewModel
    {
        private sealed class ThemeChange { public string Key; public string Property; public object Value; }
        private List<ThemeChange> themeUndo;

        private ObservableCollection<DashboardTheme> themes;
        public ObservableCollection<DashboardTheme> Themes => themes ?? (themes = new ObservableCollection<DashboardTheme>(BuildThemes()));
        public IReadOnlyList<ThemePalette> ThemePalettes => DashboardThemes.Palettes;
        private DashboardTheme selectedTheme;
        public DashboardTheme SelectedTheme
        {
            get => selectedTheme;
            set
            {
                SetValue(ref selectedTheme, value); ConfirmDeleteTheme = false;
                foreach (var name in new[] { nameof(IsPaletteThemeSelected), nameof(IsMaterialThemeSelected), nameof(IsCustomThemeSelected), nameof(IsBuiltInThemeSelected), nameof(IsSavedLookSelected) }) OnPropertyChanged(name);
            }
        }
        public bool IsPaletteThemeSelected => SelectedTheme?.Key == DashboardThemes.PaletteKey;
        public bool IsMaterialThemeSelected => SelectedTheme?.Key == DashboardThemes.MaterialKey;
        public bool IsCustomThemeSelected => SelectedTheme?.IsCustom == true;
        public bool IsBuiltInThemeSelected => SelectedTheme != null && !SelectedTheme.IsCustom;
        public bool IsSavedLookSelected => SelectedTheme?.IsSavedLook == true;

        // My themes (step 25.13 follow-up): the saved themes shown in the menu (copies; the saved ones are in the settings).
        private ObservableCollection<DashboardTheme> myThemes;
        public ObservableCollection<DashboardTheme> MyThemes { get { if (themes == null) { var _ = Themes; } return myThemes; } }
        private string newLookName = string.Empty;
        public string NewLookName { get => newLookName; set => SetValue(ref newLookName, value ?? string.Empty); }
        private string newThemeName = string.Empty;
        public string NewThemeName { get => newThemeName; set => SetValue(ref newThemeName, value ?? string.Empty); }
        private string themeStatus = string.Empty;
        public string ThemeStatus { get => themeStatus; set => SetValue(ref themeStatus, value ?? string.Empty); }
        private bool confirmDeleteTheme;
        public bool ConfirmDeleteTheme { get => confirmDeleteTheme; set => SetValue(ref confirmDeleteTheme, value); }
        // Choices for the theme editor.
        public static Settings.ToolbarButtonStyle[] ToolbarStyleChoices => (Settings.ToolbarButtonStyle[])Enum.GetValues(typeof(Settings.ToolbarButtonStyle));
        public static Settings.ToolbarButtonHover[] ToolbarHoverChoices => (Settings.ToolbarButtonHover[])Enum.GetValues(typeof(Settings.ToolbarButtonHover));
        public static ShelfHoverEffect[] ShelfHoverChoices => ((ShelfHoverEffect[])Enum.GetValues(typeof(ShelfHoverEffect))).Where(effect => effect != ShelfHoverEffect.Custom).ToArray();
        public static DashboardTransition[] TransitionChoices => ((DashboardTransition[])Enum.GetValues(typeof(DashboardTransition))).Where(effect => effect != DashboardTransition.Custom).ToArray();

        // Color palette theme: base color, accent and light/dark (not saved; the theme's colors are saved in the widgets).
        private string paletteBase = DashboardThemes.Palettes[0].Base, paletteAccent = DashboardThemes.Palettes[0].Accent;
        private bool paletteLight;
        public string PaletteBase { get => paletteBase; set { if (!IsColor(value)) return; SetValue(ref paletteBase, value); RebuildTheme(DashboardThemes.PaletteKey); } }
        public string PaletteAccent { get => paletteAccent; set { if (!IsColor(value)) return; SetValue(ref paletteAccent, value); RebuildTheme(DashboardThemes.PaletteKey); } }
        public bool PaletteLight { get => paletteLight; set { SetValue(ref paletteLight, value); RebuildTheme(DashboardThemes.PaletteKey); } }

        // Material You theme: colors from the background (follow it) or from a seed color; dark or light.
        private bool? materialFromBackground; private string materialSeed; private bool? materialLight;
        public bool ThemeMaterialFromBackground { get => materialFromBackground ?? Settings?.Settings?.MaterialSeedFromBackground ?? true; set { materialFromBackground = value; OnPropertyChanged(); } }
        public string ThemeMaterialSeed { get => materialSeed ?? Settings?.Settings?.MaterialSeedColor ?? "#6750A4"; set { if (!IsColor(value)) return; materialSeed = value; OnPropertyChanged(); RebuildTheme(DashboardThemes.MaterialKey); } }
        public bool ThemeMaterialLight { get => materialLight ?? Settings?.Settings?.MaterialTone == MaterialTone.Light; set { materialLight = value; OnPropertyChanged(); RebuildTheme(DashboardThemes.MaterialKey); } }

        // Parts of the dashboard a theme changes.
        private bool themePanels = true, themeToolbars = true, themeShelves = true, themeTransitions = true, themeBackground = true, themeAccent = true;
        public bool ThemePanels { get => themePanels; set => SetValue(ref themePanels, value); }
        public bool ThemeToolbars { get => themeToolbars; set => SetValue(ref themeToolbars, value); }
        public bool ThemeShelves { get => themeShelves; set => SetValue(ref themeShelves, value); }
        public bool ThemeTransitions { get => themeTransitions; set => SetValue(ref themeTransitions, value); }
        public bool ThemeBackground { get => themeBackground; set => SetValue(ref themeBackground, value); }
        public bool ThemePageAccent { get => themeAccent; set => SetValue(ref themeAccent, value); }

        public string CurrentPageThemeName => ThemeName(SelectedPage?.ThemeKey);
        public ICommand ApplyThemeToPageCommand { get; private set; }
        public ICommand ApplyThemeToAllCommand { get; private set; }
        public ICommand UsePaletteCommand { get; private set; }
        public ICommand SaveThemeAsCommand { get; private set; }
        public ICommand SaveThemeChangesCommand { get; private set; }
        public ICommand RestoreThemeCommand { get; private set; }
        public ICommand RequestDeleteThemeCommand { get; private set; }
        public ICommand CancelDeleteThemeCommand { get; private set; }
        public ICommand DeleteThemeCommand { get; private set; }
        public ICommand ExportThemeCommand { get; private set; }
        public ICommand ExportMyThemesCommand { get; private set; }
        public ICommand ImportThemesCommand { get; private set; }
        public ICommand SaveCurrentLookCommand { get; private set; }
        public ICommand AddLayoutPagesCommand { get; private set; }
        public ICommand UseDashboardLayoutCommand { get; private set; }

        private static bool IsCompleteDashboard(DashboardStarterTemplate template)
            => template.Key == "beginner" || template.Key == "expert" || template.Key == "library" || template.Key == DashboardStarterTemplates.ExtensionsKey;

        public IEnumerable<DashboardStarterTemplate> CompleteDashboards => StarterProfiles.Where(IsCompleteDashboard);
        public IEnumerable<DashboardStarterTemplate> IndividualLayouts => StarterProfiles.Where(template => !IsCompleteDashboard(template));

        // Offer every page here, including pages normally grouped under the other two tabs.
        private IEnumerable<(DashboardStarterTemplate Layout, DashboardPage Page)> IndividualPages =>
            LauncherDashboards.Concat(CompleteDashboards).Concat(IndividualLayouts)
                .SelectMany(layout => layout.Profile.Snapshot.Pages.Select(page => (layout, page)));

        public IEnumerable<string> IndividualPageChoices => new[] { "Browse individual layouts" }.Concat(
            IndividualPages.Select(item => item.Page.Name == item.Layout.Name ? item.Page.Name : item.Page.Name + " (" + item.Layout.Name + ")"));

        private int individualPageIndex;
        public int IndividualPageIndex
        {
            get => individualPageIndex;
            set
            {
                if (value >= 0) SetValue(ref individualPageIndex, value, nameof(IndividualPageIndex), nameof(DisplayedIndividualLayouts));
            }
        }

        public IEnumerable<DashboardStarterTemplate> DisplayedIndividualLayouts
        {
            get
            {
                if (individualPageIndex == 0) return IndividualLayouts;
                var item = IndividualPages.ElementAtOrDefault(individualPageIndex - 1);
                if (item.Layout == null) return IndividualLayouts;
                return new[] { item.Layout.HasPageChoices ? item.Layout.ForPage(item.Page) : item.Layout };
            }
        }

        private IReadOnlyList<DashboardStarterTemplate> launcherDashboards;
        public IReadOnlyList<DashboardStarterTemplate> LauncherDashboards
            => launcherDashboards ?? (launcherDashboards = DashboardStarterTemplates.CreateLaunchers(Settings.Settings, plugin.Id));

        // Adds pages from the layout or uses it as the whole dashboard.
        public async Task<bool> ApplyDashboardLayoutAsync(DashboardStarterTemplate template, bool append)
        {
            if (template == null || !CanChangePages) return false;
            var existing = new HashSet<Guid>(Pages.Select(page => page.Id));
            var applied = await ApplyDashboardProfileAsync(AddStarterProfile(template), append);
            if (applied && append)
            {
                // Open the first of the added pages.
                var first = Pages.FirstOrDefault(page => !existing.Contains(page.Id));
                if (first != null && !ReferenceEquals(first, SelectedPage)) await SwitchPageAsync(first);
            }

            OnPropertyChanged(nameof(CurrentPageThemeName));
            return applied;
        }

        private void InitializeThemes()
        {
            ApplyThemeToPageCommand = new RelayCommand(() => ApplyTheme(SelectedTheme, false), () => CanChangePages && SelectedTheme != null);
            ApplyThemeToAllCommand = new RelayCommand(() => ApplyTheme(SelectedTheme, true), () => CanChangePages && SelectedTheme != null);
            UsePaletteCommand = new RelayCommand<ThemePalette>(palette =>
            {
                if (palette == null) return;
                paletteBase = palette.Base; paletteAccent = palette.Accent; paletteLight = palette.Light;
                OnPropertyChanged(nameof(PaletteBase)); OnPropertyChanged(nameof(PaletteAccent)); OnPropertyChanged(nameof(PaletteLight));
                RebuildTheme(DashboardThemes.PaletteKey);
            });
            PropertyChanged += (sender, args) => { if (args.PropertyName == nameof(SelectedPage)) OnPropertyChanged(nameof(CurrentPageThemeName)); };
            AddLayoutPagesCommand = new RelayCommand<DashboardStarterTemplate>(async template =>
            {
                try { await ApplyDashboardLayoutAsync(template, true); }
                catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Unable to add dashboard layout pages."); ProfileStatus = "Could not add the pages: " + ex.Message; }
            }, template => CanChangePages && template != null);
            UseDashboardLayoutCommand = new RelayCommand<DashboardStarterTemplate>(async template =>
            {
                try { await ApplyDashboardLayoutAsync(template, false); }
                catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Unable to apply a dashboard layout."); ProfileStatus = "Could not apply it: " + ex.Message; }
            }, template => CanChangePages && template != null);
            SaveCurrentLookCommand = new RelayCommand(() => ThemeAction(() => SaveCurrentLook(NewLookName)), () => CanChangePages);
            SaveThemeAsCommand = new RelayCommand(() => ThemeAction(() => SaveThemeAs(NewThemeName)), () => SelectedTheme != null);
            SaveThemeChangesCommand = new RelayCommand(() => ThemeAction(() => SaveThemeChanges()), () => IsCustomThemeSelected);
            RestoreThemeCommand = new RelayCommand(() => ThemeAction(() => RestoreTheme()), () => SelectedTheme != null);
            RequestDeleteThemeCommand = new RelayCommand(() => ConfirmDeleteTheme = true, () => IsCustomThemeSelected);
            CancelDeleteThemeCommand = new RelayCommand(() => ConfirmDeleteTheme = false);
            DeleteThemeCommand = new RelayCommand(() => ThemeAction(() => DeleteTheme(SelectedTheme)), () => IsCustomThemeSelected && ConfirmDeleteTheme);
            ExportThemeCommand = new RelayCommand(() => ThemeAction(() => ExportToFile(new[] { SelectedTheme })), () => SelectedTheme != null);
            ExportMyThemesCommand = new RelayCommand(() => ThemeAction(() => ExportToFile(MyThemes.ToList())), () => MyThemes.Count > 0);
            ImportThemesCommand = new RelayCommand(() => ThemeAction(() =>
            {
                var path = playniteAPI?.Dialogs.SelectFile("Dashboard themes|*.json");
                if (!string.IsNullOrWhiteSpace(path)) ImportThemes(System.IO.File.ReadAllText(path));
            }));
        }

        private static bool IsColor(string value) { try { System.Windows.Media.ColorConverter.ConvertFromString(value ?? string.Empty); return true; } catch (Exception) { return false; } }

        private System.Windows.Media.Color MaterialSeedColor
            => AdaptiveColors.Parse(ThemeMaterialSeed, AdaptiveColors.FallbackSeed);

        private IEnumerable<DashboardTheme> BuildThemes()
        {
            var mine = (Settings?.Settings?.CustomDashboardThemes ?? new ObservableCollection<DashboardTheme>()).Where(theme => theme != null).Select(theme => theme.Copy()).ToList();
            myThemes = new ObservableCollection<DashboardTheme>(mine);
            return DashboardThemes.All(MaterialSeedColor, !ThemeMaterialLight, new ThemePalette { Base = paletteBase, Accent = paletteAccent, Light = paletteLight }).Concat(mine);
        }

        // Replaces one theme of the menu (its preview follows the chosen colors) and keeps it selected.
        private void RebuildTheme(string key)
        {
            if (themes == null) return;
            var index = themes.ToList().FindIndex(theme => theme.Key == key);
            if (index < 0) return;
            var wasSelected = ReferenceEquals(SelectedTheme, themes[index]);
            themes[index] = key == DashboardThemes.MaterialKey ? DashboardThemes.Material(MaterialSeedColor, !ThemeMaterialLight) : DashboardThemes.FromPalette(paletteBase, paletteAccent, paletteLight);
            if (wasSelected) SelectedTheme = themes[index];
        }

        public string ThemeName(string key)
        {
            var mine = string.IsNullOrEmpty(key) ? null : Settings?.Settings?.CustomDashboardThemes?.FirstOrDefault(theme => theme?.Key == key);
            return mine != null ? mine.Name + " (my theme)" : key != null && key.StartsWith(DashboardThemes.CustomPrefix, StringComparison.Ordinal) ? "A deleted theme of mine" : DashboardThemeName(key);
        }

        public static string DashboardThemeName(string key)
        {
            if (string.IsNullOrEmpty(key)) return "None (each widget keeps its own look)";
            switch (key)
            {
                case DashboardThemes.GlassKey: return "Glass";
                case DashboardThemes.HighContrastKey: return "High Contrast";
                case DashboardThemes.RetroArcadeKey: return "Retro Arcade";
                case DashboardThemes.MaterialKey: return "Material You";
                case DashboardThemes.PaletteKey: return "Color palette";
            }
            return DashboardThemes.Launchers.FirstOrDefault(theme => theme.Key == key)?.Name ?? key;
        }

        // ---- my themes: save, update, delete, export, import ----

        private void ThemeAction(Action action)
        {
            try { action(); }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Dashboard theme operation failed."); ThemeStatus = ex is ArgumentException ? ex.Message : "That did not work: " + ex.Message; }
        }

        private ObservableCollection<DashboardTheme> SavedThemes => Settings.Settings.CustomDashboardThemes;

        private string UniqueThemeName(string name, DashboardTheme except = null)
        {
            name = string.IsNullOrWhiteSpace(name) ? "My theme" : name.Trim();
            var taken = new HashSet<string>(Themes.Where(theme => !ReferenceEquals(theme, except)).Select(theme => theme.Name), StringComparer.OrdinalIgnoreCase);
            var result = name;
            for (var suffix = 2; taken.Contains(result); ++suffix) result = name + " (" + suffix + ")";
            return result;
        }

        private void PersistThemes() { SaveCurrentPage(); OnPropertyChanged(nameof(CurrentPageThemeName)); CommandManager.InvalidateRequerySuggested(); }

        // Saves the selected theme, with its current colors and shapes, as a new theme of mine.
        public DashboardTheme SaveThemeAs(string name)
        {
            if (SelectedTheme == null) return null;
            var saved = DashboardThemes.MakeCustom(SelectedTheme, UniqueThemeName(string.IsNullOrWhiteSpace(name) ? SelectedTheme.Name + " (mine)" : name));
            if (SelectedTheme.IsCustom) saved.Description = SelectedTheme.Description;
            SavedThemes.Add(saved.Copy());
            var shown = saved.Copy(); Themes.Add(shown); MyThemes.Add(shown);
            SelectedTheme = shown; NewThemeName = string.Empty;
            PersistThemes();
            ThemeStatus = "Saved " + saved.Name + " in My themes.";
            return shown;
        }

        // Writes the edits of a theme of mine (name, colors, shapes) to the saved theme.
        public bool SaveThemeChanges()
        {
            var theme = SelectedTheme;
            if (theme == null || !theme.IsCustom) return false;
            theme.Name = UniqueThemeName(theme.Name, theme);
            var index = SavedThemes.ToList().FindIndex(item => item?.Key == theme.Key);
            if (index < 0) SavedThemes.Add(theme.Copy()); else SavedThemes[index] = theme.Copy();
            PersistThemes();
            ThemeStatus = "Saved the changes to " + theme.Name + ". Apply it again to restyle the pages.";
            return true;
        }

        // Puts back the selected theme's own colors and shapes (a built-in theme as it comes, a theme of mine as saved).
        public void RestoreTheme()
        {
            var theme = SelectedTheme;
            if (theme == null) return;
            DashboardTheme fresh;
            if (theme.IsCustom) fresh = SavedThemes.FirstOrDefault(item => item?.Key == theme.Key)?.Copy();
            else if (theme.Key == DashboardThemes.PaletteKey) fresh = DashboardThemes.FromPalette(paletteBase, paletteAccent, paletteLight);
            else if (theme.Key == DashboardThemes.MaterialKey) fresh = DashboardThemes.Material(MaterialSeedColor, !ThemeMaterialLight);
            else if (theme.Key == DashboardThemes.GlassKey) fresh = DashboardThemes.Glass();
            else if (theme.Key == DashboardThemes.HighContrastKey) fresh = DashboardThemes.HighContrast();
            else if (theme.Key == DashboardThemes.RetroArcadeKey) fresh = DashboardThemes.RetroArcade();
            else fresh = DashboardThemes.Launchers.FirstOrDefault(item => item.Key == theme.Key)?.Copy();
            if (fresh == null) return;
            ReplaceShown(theme, fresh);
            ThemeStatus = "Restored the colors and shapes of " + fresh.Name + ".";
        }

        private void ReplaceShown(DashboardTheme old, DashboardTheme fresh)
        {
            var index = Themes.IndexOf(old); if (index >= 0) Themes[index] = fresh;
            var mine = MyThemes.IndexOf(old); if (mine >= 0) MyThemes[mine] = fresh;
            SelectedTheme = fresh;
        }

        // Deletes a theme of mine. Pages keep their look (it is made of ordinary options).
        public bool DeleteTheme(DashboardTheme theme)
        {
            if (theme == null || !theme.IsCustom) return false;
            foreach (var saved in SavedThemes.Where(item => item?.Key == theme.Key).ToList()) SavedThemes.Remove(saved);
            Themes.Remove(theme); MyThemes.Remove(theme);
            ConfirmDeleteTheme = false;
            if (ReferenceEquals(SelectedTheme, theme)) SelectedTheme = MyThemes.FirstOrDefault() ?? Themes.FirstOrDefault();
            PersistThemes();
            ThemeStatus = "Deleted " + theme.Name + ". Pages that use it keep their look.";
            return true;
        }

        public string ExportThemes(IEnumerable<DashboardTheme> themesToExport) => DashboardThemes.Export(themesToExport);

        private void ExportToFile(IList<DashboardTheme> themesToExport)
        {
            var json = ExportThemes(themesToExport);
            var path = playniteAPI?.Dialogs.SaveFile("Dashboard themes|*.json");
            if (string.IsNullOrWhiteSpace(path)) return;
            System.IO.File.WriteAllText(path, json);
            ThemeStatus = "Exported " + (themesToExport.Count == 1 ? themesToExport[0].Name : themesToExport.Count + " themes") + ".";
        }

        // Adds the themes of a theme file to My themes. Returns how many were added.
        public int ImportThemes(string json)
        {
            var imported = DashboardThemes.Import(json);
            DashboardTheme last = null;
            foreach (var theme in imported)
            {
                theme.Name = UniqueThemeName(theme.Name);
                SavedThemes.Add(theme.Copy());
                last = theme.Copy(); Themes.Add(last); MyThemes.Add(last);
            }
            SelectedTheme = last;
            PersistThemes();
            ThemeStatus = "Imported " + imported.Count + " theme(s) into My themes.";
            return imported.Count;
        }

        // ---- saved looks: keep the dashboard's own look and bring it back later ----

        // Dashboard settings that belong to the look (widget colors).
        private static readonly string[] LookSettingNames =
        {
            nameof(LandingPageSettings.WidgetColorMode), nameof(LandingPageSettings.MaterialSeedFromBackground), nameof(LandingPageSettings.MaterialSeedColor),
            nameof(LandingPageSettings.MaterialTone), nameof(LandingPageSettings.MaterialSurfaces), nameof(LandingPageSettings.MaterialSurfaceOpacity), nameof(LandingPageSettings.KeepThemeTextReadable)
        };
        // What a shelf shows (games, sorting, filters, clicks) and a panel's title text are content, not look: never saved or restored.
        private static readonly HashSet<string> shelfContent = new HashSet<string>(StringComparer.Ordinal)
        {
            "Name", "UnlimitedGames", "NumberOfGames", "SkippedGames", "Order", "SortBy", "GroupBy", "IgnoreHidden", "InstalledOnly", "FavoritesOnly",
            "UseSecondarySort", "ThenBy", "ThenOrder", "ClickAction", "DoubleClickAction", "EmptyShelfBehavior", "EmptyShelfMessage"
        };
        private static bool IsLookProperty(Type type, string name)
        {
            if (type == typeof(ShelveProperties))
                return !shelfContent.Contains(name) && !new[] { "Pattern", "Filter", "Rule", "Match", "Include", "Exclude", "Advanced" }.Any(part => name.IndexOf(part, StringComparison.Ordinal) >= 0);
            if (type == typeof(PanelAppearance)) return name != nameof(PanelAppearance.Title);
            if (type == typeof(Settings.ToolbarWidgetSettings)) return name != nameof(global::LandingPage.Settings.ToolbarWidgetSettings.KeepOwnToolbar);
            if (type == typeof(DashboardPage)) return name != nameof(DashboardPage.ThemeKey);
            return true;
        }

        private static object ConvertValue(object value, Type type)
        {
            if (value == null || type.IsInstanceOfType(value)) return value;
            if (type.IsEnum) return value is string text ? Enum.Parse(type, text) : Enum.ToObject(type, Convert.ToInt64(value, System.Globalization.CultureInfo.InvariantCulture));
            return Convert.ChangeType(value, type, System.Globalization.CultureInfo.InvariantCulture);
        }

        private static void RestoreValues(ThemeTarget target, Dictionary<string, object> values)
        {
            var type = target.Target.GetType();
            foreach (var property in SimpleProperties(type))
            {
                if (!values.TryGetValue(property.Name, out var value) || !IsLookProperty(type, property.Name) || target.Only != null && !target.Only.Contains(property.Name)) continue;
                try { property.SetValue(target.Target, ConvertValue(value, property.PropertyType)); }
                catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Could not restore " + target.Key + " " + property.Name + " from a saved look."); }
            }
            // Step 25.17: a look saved before the colors and font worked without the custom panel.
            if (target.Target is PanelAppearance appearance && !values.ContainsKey(nameof(PanelAppearance.ContentVersion)))
            {
                var title = appearance.Title; appearance.UpgradeContent(); appearance.Title = title;
            }
        }

        // Saves the look of the whole dashboard (every page, widget, toolbar, shelf, popup, transition, background tint and
        // the widget color settings) as a theme of mine that puts it back exactly.
        public DashboardTheme SaveCurrentLook(string name)
        {
            CaptureCurrentPage();
            var look = new Dictionary<string, Dictionary<string, object>>(StringComparer.Ordinal);
            foreach (var target in ThemeTargetsForUndo())
            {
                if (look.ContainsKey(target.Key)) continue;
                var values = Snapshot(target).Where(pair => IsLookProperty(target.Target.GetType(), pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value);
                if (values.Count > 0) look[target.Key] = values;
            }
            var theme = DeriveCurrentTheme();
            theme.Look = look;
            theme.Key = DashboardThemes.CustomPrefix + Guid.NewGuid().ToString("N");
            theme.Group = "Saved look";
            theme.Name = UniqueThemeName(string.IsNullOrWhiteSpace(name) ? "My look " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") : name);
            theme.Description = "Your dashboard as it was on " + DateTime.Now.ToString("g") + ": applying it puts back every widget's own look exactly "
                + "(panels, toolbars, shelves, popups, transitions, background tint, widget colors). Widgets added later get its main colors.";
            SavedThemes.Add(theme.Copy());
            var shown = theme.Copy(); Themes.Add(shown); MyThemes.Add(shown);
            SelectedTheme = shown; NewLookName = string.Empty;
            PersistThemes();
            ThemeStatus = "Saved your current look as " + theme.Name + " (" + look.Count + " parts). Apply it to every page to bring it back.";
            return shown;
        }

        // The main colors and shapes of the dashboard as it is (the most used panel look, the first toolbar and shelf, the
        // global transition and the background tint), for the preview and for widgets a saved look does not know.
        private DashboardTheme DeriveCurrentTheme()
        {
            var settings = Settings.Settings;
            var theme = new DashboardTheme { Name = "My look", Group = "Saved look" };
            IEnumerable<PanelAppearance> PanelsOf(IEnumerable<DashboardPage> pages) => pages.Where(page => page != null).SelectMany(Looks).Select(item => item.Value).Where(item => item?.Enabled == true);
            var panels = PanelsOf(new[] { SelectedPage }).ToList();
            if (panels.Count == 0) panels = PanelsOf(Pages).ToList();
            var main = panels.GroupBy(item => item.Background + "|" + item.CornerRadius + "|" + item.ColorMode + "|" + item.Frosted).OrderByDescending(group => group.Count()).FirstOrDefault()?.First();
            if (main != null)
            {
                theme.Kind = main.Frosted ? DashboardThemeKind.Glass : main.ColorMode == PanelColorMode.MaterialYou ? DashboardThemeKind.MaterialYou : DashboardThemeKind.Launcher;
                theme.Surface = main.Background; theme.SurfaceOpacity = main.BackgroundOpacity; theme.SurfaceGradient = main.BackgroundFill != PanelFill.Solid;
                theme.Surface2 = main.BackgroundFill != PanelFill.Solid ? main.BackgroundColor2 : main.HighlightColor;
                theme.CornerRadius = main.CornerRadius; theme.BorderWidth = main.BorderWidth; theme.Border = main.BorderColor; theme.BorderOpacity = main.BorderOpacity;
                theme.Shadow = main.Shadow; theme.TitleBold = main.TitleBold; theme.Title = main.TitleColor;
                theme.Text = main.CustomizeText ? main.TextColor : main.TitleColor;
                theme.Accent = main.CustomizeIcons ? main.IconColor : main.CustomizeCharts ? main.ChartColor : main.HoverHighlightBorder ? main.HoverBorderColor : main.TitleColor;
                theme.PanelHoverScale = main.HoverScale; theme.PanelHoverLift = main.HoverLift;
                theme.Light = !AdaptiveColors.IsDark(AdaptiveColors.Parse(main.Background, System.Windows.Media.Colors.Black));
            }
            var nodes = Pages.SelectMany(page => page.Layout?.Enumerate() ?? Enumerable.Empty<GridNode>()).Select(node => node.ViewProperties).Where(item => item != null).ToList();
            var toolbar = (Settings.ToolbarButtonSettings)nodes.FirstOrDefault(item => item.ViewId == "ToolbarWidget")?.ToolbarSettings
                ?? nodes.FirstOrDefault(item => item.ViewId == "PageTabs")?.PageTabsSettings;
            if (toolbar != null) { theme.ToolbarStyle = toolbar.ButtonStyle; theme.ToolbarHover = toolbar.ButtonHover; theme.ButtonCornerRadius = toolbar.ButtonCornerRadius; }
            var shelfWidget = nodes.FirstOrDefault(item => item.ViewId == "GameShelves" && settings.ShelveInstanceSettings != null && settings.ShelveInstanceSettings.ContainsKey(item.InstanceId));
            var shelf = shelfWidget == null ? null : settings.ShelveInstanceSettings[shelfWidget.InstanceId]?.ShelveProperties?.FirstOrDefault();
            if (shelf != null) { theme.ShelfHover = shelf.HoverEffect; theme.ShelfGlow = shelf.HoverGlow; theme.CoverCornerRadius = shelf.CoverCornerRadius; }
            var transition = settings.GlobalTransition;
            theme.Transition = transition.Transition == DashboardTransition.Custom ? DashboardTransition.Fade : transition.Transition; theme.TransitionMs = transition.DurationMs;
            var background = settings.BackgroundAppearance;
            if (background != null && background.TintEnabled) { theme.Page = background.TintColor; theme.TintOpacity = background.TintOpacity; } else { theme.Page = "#101010"; theme.TintOpacity = 0; }
            theme.Page2 = theme.Surface2;
            if (!string.IsNullOrEmpty(SelectedPage?.AccentColor)) theme.Accent = SelectedPage.AccentColor;
            return theme;
        }

        // ---- what a theme changes, by stable key ----

        private static readonly Guid OwnPluginId = Guid.Parse("a6a3dcf6-9bfe-426c-afb0-9f49409ae0c5");
        private sealed class ThemeTarget { public string Key; public object Target; public string[] Only; }
        private static ThemeTarget Target(string key, object target, params string[] only) => new ThemeTarget { Key = key, Target = target, Only = only.Length == 0 ? null : only };

        // The live background appearance belongs to the page shown (or to the shared background while that page uses it).
        private Settings.BackgroundAppearanceSettings BackgroundOf(DashboardPage page)
        {
            var settings = Settings.Settings;
            var shared = DashboardPages.UsesGlobalBackground(settings, page);
            var live = SelectedPage != null && (ReferenceEquals(page, SelectedPage) || shared && DashboardPages.UsesGlobalBackground(settings, SelectedPage));
            if (live) return settings.BackgroundAppearance;
            return shared ? settings.GlobalDashboardBackground?.Appearance ?? page.Background?.Appearance : page.Background?.Appearance;
        }

        private IEnumerable<ThemeTarget> ThemeTargets(IEnumerable<DashboardPage> pages, bool allPages, DashboardTheme theme)
        {
            var settings = Settings.Settings;
            var pageList = pages.Where(page => page != null).ToList();
            var toolbarIds = new HashSet<Guid>();
            foreach (var page in pageList)
            {
                if (ThemePanels) foreach (var look in Looks(page)) if (look.Value != null) yield return Target("panel:" + look.Key, look.Value);
                foreach (var node in page.Layout?.Enumerate() ?? Enumerable.Empty<GridNode>())
                {
                    var properties = node.ViewProperties;
                    if (properties == null || properties.PluginId != Guid.Empty && properties.PluginId != OwnPluginId) continue;
                    if (ThemeToolbars && properties.ViewId == "PageTabs")
                        yield return Target("tabs:" + properties.InstanceId, properties.PageTabsSettings);
                    if (ThemeToolbars && properties.ViewId == "ToolbarWidget" && toolbarIds.Add(properties.InstanceId))
                        yield return Target("toolbar:" + properties.InstanceId, properties.ToolbarSettings);
                    if (ThemeShelves && properties.ViewId == "GameShelves" && settings.ShelveInstanceSettings != null
                        && settings.ShelveInstanceSettings.TryGetValue(properties.InstanceId, out var shelves) && shelves != null)
                    {
                        yield return Target("popup:" + properties.InstanceId, shelves.Popup);
                        var index = 0;
                        foreach (var shelf in shelves.ShelveProperties?.ToList() ?? new List<ShelveProperties>())
                        {
                            yield return Target("shelf:" + properties.InstanceId + "/" + index, shelf);
                            if (shelf?.PopupOverride != null) yield return Target("shelfpopup:" + properties.InstanceId + "/" + index, shelf.PopupOverride);
                            ++index;
                        }
                    }
                }
                var pageNames = new List<string> { nameof(DashboardPage.ThemeKey) };
                if (ThemePageAccent) pageNames.Add(nameof(DashboardPage.AccentColor));
                // A saved look also puts back each page's own transition.
                var pageTransitions = ThemeTransitions && (!allPages || theme?.Look != null);
                if (pageTransitions) pageNames.Add(nameof(DashboardPage.UseOwnTransition));
                yield return Target("page:" + page.Id, page, pageNames.ToArray());
                if (pageTransitions && page.Transition != null) yield return Target("transition:" + page.Id, page.Transition);
                if (ThemeBackground) yield return Target("background:" + (DashboardPages.UsesGlobalBackground(settings, page) ? "shared" : page.Id.ToString()), BackgroundOf(page));
            }
            // A shared toolbar on another page drives the toolbars of these pages.
            if (ThemeToolbars && settings.UseSharedToolbar && settings.SharedToolbarId != Guid.Empty && !toolbarIds.Contains(settings.SharedToolbarId))
            {
                var shared = Pages.SelectMany(page => page.Layout?.Enumerate() ?? Enumerable.Empty<GridNode>()).FirstOrDefault(node => node.ViewProperties?.InstanceId == settings.SharedToolbarId)?.ViewProperties;
                if (shared != null) yield return Target("toolbar:" + shared.InstanceId, shared.ToolbarSettings);
            }
            if (ThemeTransitions && allPages) yield return Target("transition:global", settings.GlobalTransition);
            if (theme?.Look != null && ThemePanels) yield return Target("settings", settings, LookSettingNames);
            else if (theme?.Kind == DashboardThemeKind.MaterialYou)
                yield return Target("settings", settings, nameof(LandingPageSettings.MaterialSeedFromBackground), nameof(LandingPageSettings.MaterialSeedColor), nameof(LandingPageSettings.MaterialTone));
        }

        private static readonly Dictionary<Type, PropertyInfo[]> simpleProperties = new Dictionary<Type, PropertyInfo[]>();
        // Plain saved values (numbers, text, switches, choices); collections and nested settings are left alone.
        private static PropertyInfo[] SimpleProperties(Type type)
        {
            if (simpleProperties.TryGetValue(type, out var found)) return found;
            found = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.CanWrite && p.GetIndexParameters().Length == 0 && p.GetSetMethod() != null
                    && (p.PropertyType.IsPrimitive || p.PropertyType.IsEnum || p.PropertyType == typeof(string) || p.PropertyType == typeof(double) || p.PropertyType == typeof(decimal)))
                .Where(p => type != typeof(Settings.PageTabsSettings) || type.GetMethod("ShouldSerialize" + p.Name) == null)
                .Where(p => !Attribute.IsDefined(p, typeof(Newtonsoft.Json.JsonIgnoreAttribute)) && !Attribute.IsDefined(p, typeof(Playnite.SDK.Data.DontSerializeAttribute)))
                .ToArray();
            simpleProperties[type] = found;
            return found;
        }
        private static Dictionary<string, object> Snapshot(ThemeTarget target)
            => SimpleProperties(target.Target.GetType()).Where(p => target.Only == null || target.Only.Contains(p.Name)).ToDictionary(p => p.Name, p => p.GetValue(target.Target));

        // ---- apply and reset ----

        // Applies the theme to the page shown (or every page). Returns the number of options it changed.
        public int ApplyTheme(DashboardTheme theme, bool allPages)
        {
            if (theme == null) return 0;
            var settings = Settings.Settings;
            var pages = (allPages ? Pages.ToList() : new List<DashboardPage> { SelectedPage }).Where(page => page != null).ToList();
            if (pages.Count == 0) { LookStatus = "No page to restyle."; return 0; }
            CaptureCurrentPage();
            var backup = SafeBackup("Before the " + theme.Name + " theme");
            var targets = ThemeTargets(pages, allPages, theme).Where(target => target.Target != null).ToList();
            var before = targets.Select(Snapshot).ToList();

            foreach (var target in targets)
            {
                try { ApplyThemeTo(theme, target, allPages); }
                catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Could not apply the " + theme.Name + " theme to " + target.Key + "."); }
            }

            var changes = new List<ThemeChange>();
            for (var i = 0; i < targets.Count; ++i)
            {
                var after = Snapshot(targets[i]);
                foreach (var pair in before[i])
                    if (!Equals(pair.Value, after.TryGetValue(pair.Key, out var now) ? now : null))
                        changes.Add(new ThemeChange { Key = targets[i].Key, Property = pair.Key, Value = pair.Value });
            }
            themeUndo = changes; lookUndo = null;
            AfterThemeChange();
            var panels = targets.Count(target => target.Key.StartsWith("panel:", StringComparison.Ordinal));
            LookStatus = "The " + theme.Name + " theme is on " + (allPages ? "every page" : "this page") + " (" + panels + " panel(s), " + changes.Count + " option(s) changed)."
                + (backup != null ? " The previous dashboard is saved as the profile " + backup + "." : "")
                + " Adjust any widget afterwards in Edit Mode; Reset to the previous look puts back what the theme changed.";
            return changes.Count;
        }

        private void ApplyThemeTo(DashboardTheme theme, ThemeTarget target, bool allPages)
        {
            if (theme.Look != null)
            {
                // A saved look: put back exactly what was saved; widgets added since then get the look's main colors below.
                if (theme.Look.TryGetValue(target.Key, out var saved) && saved != null)
                {
                    RestoreValues(target, saved);
                    if (target.Target is DashboardPage restoredPage) restoredPage.ThemeKey = theme.Key;
                    return;
                }
                if (target.Target is LandingPageSettings) return;
                if (target.Target is DashboardPage newPage)
                {
                    newPage.ThemeKey = theme.Key;
                    if (target.Only.Contains(nameof(DashboardPage.AccentColor))) newPage.AccentColor = theme.Accent;
                    return;
                }
            }
            switch (target.Target)
            {
                case PanelAppearance appearance: theme.ApplyToPanel(appearance); break;
                case Settings.ToolbarButtonSettings toolbar: theme.ApplyToToolbar(toolbar); break;
                case ShelveProperties shelf: theme.ApplyToShelf(shelf); break;
                case Settings.ShelfPopupSettings popup: theme.ApplyToPopup(popup); break;
                case Settings.PageTransitionSettings transition: theme.ApplyToTransition(transition); break;
                case Settings.BackgroundAppearanceSettings background: theme.ApplyToBackground(background); break;
                case DashboardPage page:
                    page.ThemeKey = theme.Key;
                    if (target.Only.Contains(nameof(DashboardPage.AccentColor))) page.AccentColor = theme.Accent;
                    if (target.Only.Contains(nameof(DashboardPage.UseOwnTransition)))
                    {
                        // Its own transition starts as a copy of the global one, like the page editor does.
                        if (page.Transition == null) page.Transition = Settings.Settings.GlobalTransition.Copy();
                        page.UseOwnTransition = true; theme.ApplyToTransition(page.Transition);
                    }
                    break;
                case LandingPageSettings settings:
                    settings.MaterialSeedFromBackground = ThemeMaterialFromBackground;
                    if (!ThemeMaterialFromBackground) settings.MaterialSeedColor = ThemeMaterialSeed;
                    settings.MaterialTone = ThemeMaterialLight ? MaterialTone.Light : MaterialTone.Dark;
                    break;
            }
        }

        // Puts back every option the last theme changed. Returns the number of options restored.
        public int UndoTheme()
        {
            if (themeUndo == null || themeUndo.Count == 0) { themeUndo = null; return 0; }
            var everything = ThemeTargetsForUndo().GroupBy(target => target.Key).ToDictionary(group => group.Key, group => group.First().Target);
            var restored = 0;
            foreach (var change in themeUndo.OrderBy(change => change.Key.StartsWith("page:", StringComparison.Ordinal) ? 1 : 0))
            {
                if (!everything.TryGetValue(change.Key, out var target) || target == null) continue;
                var property = SimpleProperties(target.GetType()).FirstOrDefault(p => p.Name == change.Property);
                if (property == null) continue;
                try { property.SetValue(target, change.Value); restored++; }
                catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Could not restore " + change.Key + " " + change.Property + "."); }
            }
            themeUndo = null;
            AfterThemeChange();
            LookStatus = "Restored " + restored + " option(s) the theme had changed.";
            return restored;
        }

        // Every target on every page, with every part included (also what a saved look keeps).
        private IEnumerable<ThemeTarget> ThemeTargetsForUndo()
        {
            bool panels = ThemePanels, toolbars = ThemeToolbars, shelves = ThemeShelves, transitions = ThemeTransitions, background = ThemeBackground, accent = ThemePageAccent;
            themePanels = themeToolbars = themeShelves = themeTransitions = themeBackground = themeAccent = true;
            try
            {
                var targets = ThemeTargets(Pages, false, new DashboardTheme { Look = new Dictionary<string, Dictionary<string, object>>() }).ToList();
                targets.Add(Target("transition:global", Settings.Settings.GlobalTransition));
                return targets.Where(target => target.Target != null).ToList();
            }
            finally { themePanels = panels; themeToolbars = toolbars; themeShelves = shelves; themeTransitions = transitions; themeBackground = background; themeAccent = accent; }
        }

        private void AfterThemeChange()
        {
            try { BackgroundViewModel?.RefreshPageBackground(); } catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Could not refresh the background after a theme change."); }
            AdaptiveColors.NotifyChanged();
            SaveCurrentPage();
            OnPropertyChanged(nameof(CanUndoLook)); OnPropertyChanged(nameof(CurrentPageThemeName));
            CommandManager.InvalidateRequerySuggested();
        }
    }
}
