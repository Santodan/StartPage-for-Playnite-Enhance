using System;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LandingPage.Settings;

namespace LandingPage.Views.Settings
{
    public partial class NotesWidgetSettingsView : UserControl
    {
        private NotesWidgetSettings observed;
        public NotesWidgetSettingsView()
        {
            InitializeComponent();
            DataContextChanged += (s, e) => Observe();
            Loaded += (s, e) => Observe();
            Unloaded += (s, e) => Detach();
        }

        private void Detach()
        {
            if (observed == null) return;
            observed.Items.CollectionChanged -= ItemsChanged; observed.PropertyChanged -= SettingsChanged;
            foreach (var item in observed.Items) item.PropertyChanged -= ItemChanged;
            observed = null;
        }

        private void Observe()
        {
            Detach(); observed = DataContext as NotesWidgetSettings;
            if (observed == null || !IsLoaded) { ShowItems(); return; }
            observed.Items.CollectionChanged += ItemsChanged; observed.PropertyChanged += SettingsChanged;
            foreach (var item in observed.Items) item.PropertyChanged += ItemChanged;
            ShowItems();
        }

        private void SettingsChanged(object sender, PropertyChangedEventArgs e) { if (e.PropertyName == nameof(NotesWidgetSettings.Items)) Observe(); }
        private void ItemsChanged(object sender, NotifyCollectionChangedEventArgs e) => Observe();
        private void ItemChanged(object sender, PropertyChangedEventArgs e) => ShowItems();

        // Text form of the list: one item per line, "[x] " marks done items.
        public static string Format(NotesWidgetSettings settings) => settings == null ? string.Empty
            : string.Join(Environment.NewLine, settings.Items.Select(item => (item.Done ? "[x] " : string.Empty) + item.Text));

        // Applies the text form, keeping the ids and dates of items whose text did not change.
        public static void Parse(NotesWidgetSettings settings, string text)
        {
            if (settings == null) return;
            var lines = (text ?? string.Empty).Replace("\r\n", "\n").Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0).ToList();
            var previous = settings.Items.ToList(); var result = new System.Collections.ObjectModel.ObservableCollection<NoteItem>();
            foreach (var line in lines)
            {
                var done = line.StartsWith("[x]", StringComparison.OrdinalIgnoreCase);
                var value = done ? line.Substring(3).Trim() : line.StartsWith("[ ]") ? line.Substring(3).Trim() : line;
                if (value.Length == 0) continue;
                var existing = previous.FirstOrDefault(item => item.Text == value);
                if (existing != null) { previous.Remove(existing); existing.Done = done; result.Add(existing); }
                else result.Add(new NoteItem { Text = value, Done = done });
            }
            if (result.Count == settings.Items.Count && result.Zip(settings.Items, (a, b) => ReferenceEquals(a, b)).All(same => same)) return;
            settings.Items = result;
        }

        private void ShowItems()
        {
            if (ItemsText == null || ItemsText.IsKeyboardFocusWithin) return;
            ItemsText.Text = Format(DataContext as NotesWidgetSettings);
        }

        private void ItemsText_LostFocus(object sender, KeyboardFocusChangedEventArgs e) { Parse(DataContext as NotesWidgetSettings, ItemsText.Text); ShowItems(); }
        private void UncheckAll_Click(object sender, RoutedEventArgs e) => (DataContext as NotesWidgetSettings)?.UncheckAll();
        private void ClearDone_Click(object sender, RoutedEventArgs e) => (DataContext as NotesWidgetSettings)?.ClearDone();
        private void RemoveAll_Click(object sender, RoutedEventArgs e)
        {
            if (!(DataContext is NotesWidgetSettings settings) || settings.Items.Count == 0) return;
            var answer = LandingPageExtension.Instance?.PlayniteApi.Dialogs.ShowMessage("Remove all " + settings.Items.Count + " items?", "Notes / checklist", MessageBoxButton.YesNo);
            if (answer == null || answer == MessageBoxResult.Yes) settings.Items.Clear();
        }
    }
}
