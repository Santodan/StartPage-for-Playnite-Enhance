using Playnite.SDK;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;

namespace LandingPage.Settings
{
    // Step 25.1: dashboard keyboard shortcuts. Each one is a gesture such as "Ctrl+PageDown" or "F6"; empty turns it off.
    public class ShortcutSettings : ObservableObject
    {
        private string previousPage = "Ctrl+PageUp";
        public string PreviousPage { get => previousPage; set => SetValue(ref previousPage, Clean(value)); }
        private string nextPage = "Ctrl+PageDown";
        public string NextPage { get => nextPage; set => SetValue(ref nextPage, Clean(value)); }
        private string firstPage = "Ctrl+Home";
        public string FirstPage { get => firstPage; set => SetValue(ref firstPage, Clean(value)); }
        private string lastPage = "Ctrl+End";
        public string LastPage { get => lastPage; set => SetValue(ref lastPage, Clean(value)); }
        private string toggleEditMode = "Ctrl+E";
        public string ToggleEditMode { get => toggleEditMode; set => SetValue(ref toggleEditMode, Clean(value)); }
        private string undo = "Ctrl+Z";
        public string Undo { get => undo; set => SetValue(ref undo, Clean(value)); }
        private string redo = "Ctrl+Y";
        public string Redo { get => redo; set => SetValue(ref redo, Clean(value)); }
        private string redoAlternative = "Ctrl+Shift+Z";
        public string RedoAlternative { get => redoAlternative; set => SetValue(ref redoAlternative, Clean(value)); }
        private string copyWidget = "Ctrl+C";
        public string CopyWidget { get => copyWidget; set => SetValue(ref copyWidget, Clean(value)); }
        private string cutWidget = "Ctrl+X";
        public string CutWidget { get => cutWidget; set => SetValue(ref cutWidget, Clean(value)); }
        private string pasteWidget = "Ctrl+V";
        public string PasteWidget { get => pasteWidget; set => SetValue(ref pasteWidget, Clean(value)); }
        private string duplicateWidget = "Ctrl+D";
        public string DuplicateWidget { get => duplicateWidget; set => SetValue(ref duplicateWidget, Clean(value)); }
        // Step 25.11: shows or hides Playnite's sidebar when it is set to auto-hide or hidden (works in every view).
        private string toggleSidebar = "Ctrl+B";
        public string ToggleSidebar { get => toggleSidebar; set => SetValue(ref toggleSidebar, Clean(value)); }
        private string pageNumberModifier = "Ctrl";
        // Modifier held with 1-9 to open the page at that position ("Off" turns it off).
        public string PageNumberModifier { get => pageNumberModifier; set => SetValue(ref pageNumberModifier, string.IsNullOrWhiteSpace(value) ? "Off" : value.Trim()); }

        public static IReadOnlyList<string> PageNumberModifiers { get; } = new[] { "Ctrl", "Alt", "Ctrl+Shift", "Ctrl+Alt", "None", "Off" };

        public ShortcutSettings()
        {
            PropertyChanged += (sender, args) => { if (args.PropertyName != nameof(Conflicts)) OnPropertyChanged(nameof(Conflicts)); };
        }

        // Shortcuts used by more than one action, as text for the settings window (empty when none). Copy, cut, paste,
        // duplicate, undo and redo only act in Edit Mode, so they may share keys with page navigation.
        [Newtonsoft.Json.JsonIgnore, Playnite.SDK.Data.DontSerialize]
        public string Conflicts
        {
            get
            {
                var always = new Dictionary<string, string> { ["Previous page"] = PreviousPage, ["Next page"] = NextPage, ["First page"] = FirstPage, ["Last page"] = LastPage, ["Edit Mode"] = ToggleEditMode, ["Playnite sidebar"] = ToggleSidebar };
                var editing = new Dictionary<string, string> { ["Edit Mode"] = ToggleEditMode, ["Undo"] = Undo, ["Redo"] = Redo, ["Redo (second key)"] = RedoAlternative,
                    ["Copy widget"] = CopyWidget, ["Cut widget"] = CutWidget, ["Paste widget"] = PasteWidget, ["Duplicate widget"] = DuplicateWidget };
                var clashes = new[] { always, editing }.SelectMany(group => group.Where(pair => !string.IsNullOrEmpty(pair.Value)).GroupBy(pair => pair.Value, StringComparer.OrdinalIgnoreCase)
                    .Where(same => same.Count() > 1).Select(same => same.Key + ": " + string.Join(", ", same.Select(pair => pair.Key)))).Distinct().ToList();
                return clashes.Count == 0 ? string.Empty : "Used twice - " + string.Join("; ", clashes) + ". Only the first action runs.";
            }
        }

        public void Reset()
        {
            var defaults = new ShortcutSettings();
            PreviousPage = defaults.PreviousPage; NextPage = defaults.NextPage; FirstPage = defaults.FirstPage; LastPage = defaults.LastPage;
            ToggleEditMode = defaults.ToggleEditMode; Undo = defaults.Undo; Redo = defaults.Redo; RedoAlternative = defaults.RedoAlternative;
            CopyWidget = defaults.CopyWidget; CutWidget = defaults.CutWidget; PasteWidget = defaults.PasteWidget; DuplicateWidget = defaults.DuplicateWidget; ToggleSidebar = defaults.ToggleSidebar;
            PageNumberModifier = defaults.PageNumberModifier;
        }

        private static string Clean(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            return TryParse(value, out var key, out var modifiers) ? Format(key, modifiers) : value.Trim();
        }

        private static readonly Dictionary<string, Key> aliases = new Dictionary<string, Key>(StringComparer.OrdinalIgnoreCase)
        {
            ["PgUp"] = Key.PageUp, ["PgDn"] = Key.PageDown, ["PageUp"] = Key.PageUp, ["PageDown"] = Key.PageDown, ["Esc"] = Key.Escape,
            ["Del"] = Key.Delete, ["Ins"] = Key.Insert, ["Plus"] = Key.OemPlus, ["Minus"] = Key.OemMinus, ["Comma"] = Key.OemComma, ["Period"] = Key.OemPeriod
        };

        public static bool TryParse(string text, out Key key, out ModifierKeys modifiers)
        {
            key = Key.None; modifiers = ModifierKeys.None;
            if (string.IsNullOrWhiteSpace(text)) return false;
            var parts = text.Split('+').Select(part => part.Trim()).Where(part => part.Length > 0).ToList();
            if (parts.Count == 0) return false;
            foreach (var part in parts.Take(parts.Count - 1))
            {
                switch (part.ToLowerInvariant())
                {
                    case "ctrl": case "control": modifiers |= ModifierKeys.Control; break;
                    case "alt": modifiers |= ModifierKeys.Alt; break;
                    case "shift": modifiers |= ModifierKeys.Shift; break;
                    case "win": case "windows": modifiers |= ModifierKeys.Windows; break;
                    default: return false;
                }
            }
            var last = parts[parts.Count - 1];
            if (aliases.TryGetValue(last, out key)) return true;
            if (last.Length == 1 && char.IsDigit(last[0])) { key = Key.D0 + (last[0] - '0'); return true; }
            return Enum.TryParse(last, true, out key) && key != Key.None;
        }

        public static string Format(Key key, ModifierKeys modifiers)
        {
            var parts = new List<string>();
            if ((modifiers & ModifierKeys.Control) != 0) parts.Add("Ctrl");
            if ((modifiers & ModifierKeys.Alt) != 0) parts.Add("Alt");
            if ((modifiers & ModifierKeys.Shift) != 0) parts.Add("Shift");
            if ((modifiers & ModifierKeys.Windows) != 0) parts.Add("Win");
            string name;
            if (key >= Key.D0 && key <= Key.D9) name = ((int)(key - Key.D0)).ToString();
            else if (key == Key.PageUp) name = "PageUp";
            else if (key == Key.PageDown) name = "PageDown";
            else name = key.ToString();
            parts.Add(name);
            return string.Join("+", parts);
        }

        public static bool IsModifierKey(Key key) => key == Key.LeftCtrl || key == Key.RightCtrl || key == Key.LeftAlt || key == Key.RightAlt
            || key == Key.LeftShift || key == Key.RightShift || key == Key.LWin || key == Key.RWin || key == Key.System;

        public static bool Matches(string gesture, Key key, ModifierKeys modifiers)
        {
            if (!TryParse(gesture, out var expectedKey, out var expectedModifiers)) return false;
            // Page keys arrive as Prior/Next on some keyboards; they are the same Key values in WPF.
            return expectedKey == key && expectedModifiers == modifiers;
        }

        // 1-9 with the page-number modifier: the page position, or 0.
        public int PageNumber(Key key, ModifierKeys modifiers)
        {
            if (PageNumberModifier == "Off") return 0;
            var expected = ModifierKeys.None;
            if (PageNumberModifier != "None" && !TryParse(PageNumberModifier + "+A", out _, out expected)) return 0;
            if (modifiers != expected) return 0;
            if (key >= Key.D1 && key <= Key.D9) return key - Key.D1 + 1;
            if (key >= Key.NumPad1 && key <= Key.NumPad9) return key - Key.NumPad1 + 1;
            return 0;
        }
    }
}
