using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using LandingPage.Settings;

namespace LandingPage.Views.Settings
{
    // The include/exclude lists of a GameListFilter (its DataContext), shared by the similar games and the global game filter.
    public partial class GameListFilterEditor : UserControl
    {
        private GameListFilter shown;

        public GameListFilterEditor()
        {
            InitializeComponent();
            DataContextChanged += (s, e) => { Observe(); Refill(); };
            Loaded += (s, e) => { Observe(); Refill(); };
            Unloaded += (s, e) => { if (shown != null) shown.PropertyChanged -= FilterChanged; shown = null; };
        }

        // The category shown first, for example Tags.
        public string Category { get => (FilterCategory.SelectedItem as ComboBoxItem)?.Tag as string; set => FilterCategory.SelectedValue = value; }

        private void Observe()
        {
            if (ReferenceEquals(shown, DataContext)) return;
            if (shown != null) shown.PropertyChanged -= FilterChanged;
            shown = DataContext as GameListFilter;
            if (shown != null) shown.PropertyChanged += FilterChanged;
        }
        private void FilterChanged(object sender, System.ComponentModel.PropertyChangedEventArgs args) => ShowSummary();

        private void Category_SelectionChanged(object sender, SelectionChangedEventArgs args)
        {
            if (IncludeBox == null || ExcludeBox == null || Category == null) return;
            IncludeBox.Tag = Category + "|Include"; ExcludeBox.Tag = Category + "|Exclude";
            IncludeBox.Text = ExcludeBox.Text = string.Empty;
            Refill();
        }
        private void Refill() { FillItems(IncludeBox); FillItems(ExcludeBox); ShowSummary(); }

        public sealed class FilterItem : System.ComponentModel.INotifyPropertyChanged
        {
            private readonly GameListFilter filter; private readonly string list; private readonly bool excluded; private bool isChecked;
            public Guid Id { get; }
            public string Name { get; }
            public bool IsChecked { get => isChecked; set { if (isChecked == value) return; isChecked = value; filter.Set(list,excluded,Id,value); PropertyChanged?.Invoke(this,new System.ComponentModel.PropertyChangedEventArgs(nameof(IsChecked))); } }
            public FilterItem(GameListFilter filter, string list, bool excluded, Guid id, string name)
            { this.filter = filter; this.list = list; this.excluded = excluded; Id = id; Name = name; isChecked = filter.Get(list,excluded).Contains(id); }
            public override string ToString() => Name;
            public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;
        }
        // Names of every item in a list from the Playnite database (and "(None)" for games without a value).
        public const string NoSourceName = "Playnite (no source, for example added manually)";
        internal static IEnumerable<KeyValuePair<Guid,string>> ListItems(string list)
        {
            var database = LandingPageExtension.Instance?.PlayniteApi?.Database;
            IEnumerable<Playnite.SDK.Models.DatabaseObject> items = null;
            if (database != null)
                switch (list)
                {
                    case "Platforms": items = database.Platforms; break;
                    case "Genres": items = database.Genres; break;
                    case "Categories": items = database.Categories; break;
                    case "Tags": items = database.Tags; break;
                    case "Features": items = database.Features; break;
                    case "CompletionStatus": items = database.CompletionStatuses; break;
                    case "Sources": items = database.Sources; break;
                }
            // Games without a source are shown as "Playnite" in the similar games groups (and in Playnite's own source filter).
            yield return new KeyValuePair<Guid,string>(Guid.Empty,list == "Sources" ? NoSourceName : "(None)");
            foreach (var item in (items ?? Enumerable.Empty<Playnite.SDK.Models.DatabaseObject>()).Where(item => item != null && !string.IsNullOrWhiteSpace(item.Name)).OrderBy(item => item.Name,StringComparer.CurrentCultureIgnoreCase))
                yield return new KeyValuePair<Guid,string>(item.Id,item.Name);
        }
        private void FillItems(ComboBox box)
        {
            if (box == null || Category == null) return;
            if (!(DataContext is GameListFilter filter)) { box.ItemsSource = null; return; }
            var list = Category; var excluded = ReferenceEquals(box, ExcludeBox);
            // Ticked items first, then (None), then by name (like the shelf filters).
            box.ItemsSource = ListItems(list).Select(pair => new FilterItem(filter,list,excluded,pair.Key,pair.Value))
                .OrderByDescending(item => item.IsChecked).ThenBy(item => item.Id == Guid.Empty ? 0 : 1).ToList();
        }

        public static string Describe(GameListFilter filter)
        {
            var lines = new List<string>();
            foreach (var list in filter == null ? new string[0] : GameListFilter.Lists)
            {
                if (filter.Get(list,false).Count == 0 && filter.Get(list,true).Count == 0) continue;
                var names = ListItems(list).ToDictionary(pair => pair.Key,pair => pair.Value);
                string Names(bool excluded) => string.Join(", ",filter.Get(list,excluded).Select(id => names.TryGetValue(id,out var name) ? name : "(removed item)"));
                var included = Names(false); var excludedNames = Names(true);
                lines.Add((list == "CompletionStatus" ? "Completion status" : list) + ": " + (included.Length > 0 ? "only " + included : string.Empty)
                    + (included.Length > 0 && excludedNames.Length > 0 ? "; " : string.Empty) + (excludedNames.Length > 0 ? "without " + excludedNames : string.Empty));
            }
            return string.Join(Environment.NewLine,lines);
        }
        private void ShowSummary()
        {
            Summary.Text = Describe(DataContext as GameListFilter);
            Summary.Visibility = Summary.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Filter_Loaded(object sender, RoutedEventArgs args)
        {
            if (!(sender is ComboBox box)) return;
            // DropDownOpened is a plain event: attach it once here.
            box.DropDownOpened -= Filter_DropDownOpened; box.DropDownOpened += Filter_DropDownOpened;
        }
        private void Filter_DropDownOpened(object sender, EventArgs args) { if (sender is ComboBox box) FillItems(box); }
        // Clicking beside a check box selects the row: keep the typed text instead.
        private void Filter_SelectionChanged(object sender, SelectionChangedEventArgs args)
        {
            if (!(sender is ComboBox box) || box.SelectedIndex < 0) return;
            box.SelectedIndex = -1; box.Text = string.Empty;
        }
        // Enter adds (or removes) the typed item, Ctrl+Delete removes it, like the shelf filters.
        private void Filter_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs args)
        {
            var remove = args.Key == System.Windows.Input.Key.Delete && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control;
            if ((args.Key != System.Windows.Input.Key.Enter && !remove) || !(sender is ComboBox box)) return;
            args.Handled = true;
            if (ApplyTypedFilter(box,remove)) { box.Text = string.Empty; ShowSummary(); }
        }
        public static bool ApplyTypedFilter(ComboBox box, bool remove)
        {
            var text = box?.Text?.Trim();
            if (string.IsNullOrEmpty(text)) return false;
            var items = box.Items.OfType<FilterItem>().ToArray();
            var matches = items.Where(item => string.Equals(item.Name,text,StringComparison.CurrentCultureIgnoreCase)).ToArray();
            if (matches.Length == 0) matches = items.Where(item => item.Name?.StartsWith(text,StringComparison.CurrentCultureIgnoreCase) == true).ToArray();
            if (matches.Length != 1) return false;
            matches[0].IsChecked = !remove && !matches[0].IsChecked;
            return true;
        }
        private void Clear_Click(object sender, RoutedEventArgs args) { (DataContext as GameListFilter)?.Clear(); Refill(); }
    }
}
