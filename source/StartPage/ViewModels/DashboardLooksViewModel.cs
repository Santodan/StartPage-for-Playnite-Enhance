using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using LandingPage.Models;
using LandingPage.Models.Layout;
using Playnite.SDK;

namespace LandingPage.ViewModels
{
    // Step 25.7: one-click looks for every widget panel of a page (or of every page), starting with the Glass look
    // (frosted, translucent panels with a soft light border). Titles, text/icon colors and spacing stay. The previous
    // look of every changed panel is kept for Undo until Playnite restarts, and a full dashboard profile is saved first.
    public partial class StartPageViewModel
    {
        private Dictionary<string, string> lookUndo;
        private string lookStatus = string.Empty;
        public string LookStatus { get => lookStatus; set => SetValue(ref lookStatus, value ?? string.Empty); }
        public bool CanUndoLook => lookUndo != null && lookUndo.Count > 0 || themeUndo != null && themeUndo.Count > 0;
        public ICommand ApplyGlassLookToPageCommand { get; private set; }
        public ICommand ApplyGlassLookToAllCommand { get; private set; }
        public ICommand ApplyMaterialLookToPageCommand { get; private set; }
        public ICommand ApplyMaterialLookToAllCommand { get; private set; }
        public ICommand UndoLookCommand { get; private set; }

        private void InitializeLooks()
        {
            ApplyGlassLookToPageCommand = new RelayCommand(() => ApplyLook("Glass", false), () => CanChangePages);
            ApplyGlassLookToAllCommand = new RelayCommand(() => ApplyLook("Glass", true), () => CanChangePages);
            ApplyMaterialLookToPageCommand = new RelayCommand(() => ApplyLook("Material You", false), () => CanChangePages);
            ApplyMaterialLookToAllCommand = new RelayCommand(() => ApplyLook("Material You", true), () => CanChangePages);
            UndoLookCommand = new RelayCommand(() => UndoLook(), () => CanUndoLook);
            InitializeThemes();
        }

        // Every panel look a page owns: widget panels, and Featured game / game detail sections that already have a look.
        private static IEnumerable<KeyValuePair<string, PanelAppearance>> Looks(DashboardPage page)
        {
            foreach (var node in page?.Layout?.Enumerate() ?? Enumerable.Empty<GridNode>())
            {
                var properties = node.ViewProperties;
                if (properties == null || string.IsNullOrEmpty(properties.ViewId)) continue;
                var id = page.Id + "/" + properties.InstanceId;
                yield return new KeyValuePair<string, PanelAppearance>(id, properties.Appearance);
                if (properties.ViewId == "FeaturedGame" && properties.FeaturedGameSettings?.SectionAppearance?.Enabled == true)
                    yield return new KeyValuePair<string, PanelAppearance>(id + "/featured", properties.FeaturedGameSettings.SectionAppearance);
                if (properties.ViewId.StartsWith("GameDetail", StringComparison.Ordinal) && properties.GameDetailSettings?.SectionAppearance?.Enabled == true)
                    yield return new KeyValuePair<string, PanelAppearance>(id + "/detail", properties.GameDetailSettings.SectionAppearance);
            }
        }

        // Applies a panel preset to the widgets of the page shown (or every page). Returns the number of looks changed.
        public int ApplyLook(string preset, bool allPages)
        {
            if (!PanelAppearance.PresetNames.Contains(preset)) return 0;
            var pages = allPages ? Pages.ToList() : new List<DashboardPage> { SelectedPage };
            var looks = pages.Where(page => page != null).SelectMany(Looks).Where(item => item.Value != null).ToList();
            if (looks.Count == 0) { LookStatus = "No widgets to restyle."; return 0; }
            var backup = SafeBackup("Before the " + preset + " look");
            themeUndo = null;
            lookUndo = looks.ToDictionary(item => item.Key, item => Newtonsoft.Json.JsonConvert.SerializeObject(item.Value));
            foreach (var item in looks) item.Value.ApplyPreset(preset);
            SaveCurrentPage();
            OnPropertyChanged(nameof(CanUndoLook)); CommandManager.InvalidateRequerySuggested();
            LookStatus = "The " + preset + " look is on " + looks.Count + " panel(s) of " + (allPages ? "every page" : "this page") + "." + (backup != null ? " The previous dashboard is saved as the profile " + backup + "." : "")
                + (preset == "Glass" ? " Frosted glass shows best over a colorful background with little blur." : preset == "Material You" ? " Colors follow the background; choose a seed color or tone in the extension settings (Background, Widget colors)." : "");
            return looks.Count;
        }

        // Puts back the looks changed by the last Apply.
        public int UndoLook()
        {
            if (!CanUndoLook) return 0;
            if (themeUndo != null && themeUndo.Count > 0) return UndoTheme(); // Step 25.13: the last change was a dashboard theme.
            var restored = 0;
            foreach (var page in Pages.ToList())
                foreach (var item in Looks(page).ToList())
                    if (item.Value != null && lookUndo.TryGetValue(item.Key, out var json))
                    {
                        Newtonsoft.Json.JsonConvert.PopulateObject(json, item.Value); restored++;
                    }
            lookUndo = null; SaveCurrentPage();
            OnPropertyChanged(nameof(CanUndoLook)); CommandManager.InvalidateRequerySuggested();
            LookStatus = "Restored the previous look of " + restored + " panel(s).";
            return restored;
        }

        private string SafeBackup(string name)
        {
            try { return SaveDashboardProfile(name, true)?.Name; }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Could not save a backup before changing the look."); return null; }
        }
    }
}
