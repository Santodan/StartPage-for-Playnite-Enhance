using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LandingPage.Settings;
using LandingPage.ViewModels.Layout;

namespace LandingPage.Views.Settings
{
    // Step 25.3: the new Featured game / Game: widget options, shown in groups by the two editors.
    public partial class GameWidgetOptionsView : UserControl
    {
        public static readonly DependencyProperty PartsProperty = DependencyProperty.Register(nameof(Parts),typeof(string),typeof(GameWidgetOptionsView),
            new PropertyMetadata(string.Empty,(sender,args) => ((GameWidgetOptionsView)sender).UpdateParts()));
        // Comma-separated group names (the Tag of each group); empty shows nothing.
        public string Parts { get => (string)GetValue(PartsProperty); set => SetValue(PartsProperty,value); }
        internal static Func<bool> WindowsAnimationsEnabled = () => SystemParameters.ClientAreaAnimation;

        public GameWidgetOptionsView()
        {
            InitializeComponent();
            UpdateParts();
            Loaded += (sender,args) => AnimationsOffNotice.Visibility = WindowsAnimationsEnabled() ? Visibility.Collapsed : Visibility.Visible;
        }

        private void UpdateParts()
        {
            if (Groups == null) return;
            var parts = new HashSet<string>((Parts ?? string.Empty).Split(',').Select(part => part.Trim()).Where(part => part.Length > 0),StringComparer.OrdinalIgnoreCase);
            foreach (FrameworkElement group in Groups.Children)
                group.Visibility = group.Tag is string name && parts.Contains(name) ? Visibility.Visible : Visibility.Collapsed;
        }

        // The Featured game and Game: widgets on the same dashboard page as this editor's widget.
        internal static IEnumerable<FeaturedGameSettings> PageGameWidgets(GridNodeViewModel node)
        {
            var root = node?.Root;
            if (root == null) yield break;
            foreach (var item in root.AllNodes)
            {
                var properties = item.GridNode?.ViewProperties;
                if (properties == null) continue;
                if (properties.ViewId == "FeaturedGame") yield return properties.FeaturedGameSettings;
                else if (properties.IsGameDetailWidget) yield return properties.GameDetailSettings;
            }
        }
        private GridNodeViewModel OwnerNode()
        {
            DependencyObject parent = this;
            while (parent != null && !(parent is PanelAppearanceView)) parent = parent is Visual ? VisualTreeHelper.GetParent(parent) : LogicalTreeHelper.GetParent(parent);
            return (parent as FrameworkElement)?.DataContext as GridNodeViewModel;
        }
        private void Copy(Action<FeaturedGameSettings,FeaturedGameSettings> copy, string what)
        {
            if (!(DataContext is FeaturedGameSettings settings)) return;
            var targets = PageGameWidgets(OwnerNode()).Where(target => target != null && !ReferenceEquals(target,settings)).Distinct().ToList();
            foreach (var target in targets) copy(settings,target);
            SyncStatus.Text = targets.Count == 0 ? "There are no other game widgets on this page." : $"Copied the {what} to {targets.Count} game widget{(targets.Count == 1 ? "" : "s")}.";
        }
        // ---- Similar games filters ----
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
        private static bool ParseTag(object tag, out string list, out bool excluded)
        {
            var parts = (tag as string ?? string.Empty).Split('|'); list = parts[0]; excluded = parts.Length > 1 && parts[1] == "Exclude";
            return GameListFilter.Lists.Contains(list);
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
            if (!(DataContext is FeaturedGameSettings settings) || !ParseTag(box.Tag,out var list,out var excluded)) return;
            var filter = settings.SimilarFilter;
            // Ticked items first, then (None), then by name (like the shelf filters).
            box.ItemsSource = ListItems(list).Select(pair => new FilterItem(filter,list,excluded,pair.Key,pair.Value))
                .OrderByDescending(item => item.IsChecked).ThenBy(item => item.Id == Guid.Empty ? 0 : 1).ToList();
        }
        // The line under each list: what is included and excluded.
        private void ShowSummary(ComboBox box)
        {
            if (!(DataContext is FeaturedGameSettings settings) || !ParseTag(box.Tag,out var list,out var _)) return;
            var summary = FindByTag(SimilarFilters,list + "|Summary") as TextBlock;
            if (summary == null) return;
            var names = ListItems(list).ToDictionary(pair => pair.Key,pair => pair.Value);
            string Names(bool excluded) => string.Join(", ",settings.SimilarFilter.Get(list,excluded).Select(id => names.TryGetValue(id,out var name) ? name : "(removed item)"));
            var included = Names(false); var excludedNames = Names(true);
            summary.Text = (included.Length > 0 ? "Included: " + included : string.Empty) + (included.Length > 0 && excludedNames.Length > 0 ? "   " : string.Empty) + (excludedNames.Length > 0 ? "Excluded: " + excludedNames : string.Empty);
            summary.Visibility = summary.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        private static DependencyObject FindByTag(DependencyObject root, string tag)
        {
            if (root == null) return null;
            foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
            {
                if (child is FrameworkElement element && element.Tag as string == tag) return child;
                var found = FindByTag(child,tag); if (found != null) return found;
            }
            return null;
        }
        private void Filter_Loaded(object sender, RoutedEventArgs args)
        {
            if (!(sender is ComboBox box)) return;
            // DropDownOpened/Closed are plain events: attach them once here.
            box.DropDownOpened -= Filter_DropDownOpened; box.DropDownOpened += Filter_DropDownOpened;
            box.DropDownClosed -= Filter_DropDownClosed; box.DropDownClosed += Filter_DropDownClosed;
            FillItems(box); ShowSummary(box);
        }
        private void Filter_DropDownOpened(object sender, EventArgs args) { if (sender is ComboBox box) FillItems(box); }
        private void Filter_DropDownClosed(object sender, EventArgs args) { if (sender is ComboBox box) ShowSummary(box); }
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
            if (ApplyTypedFilter(box,remove)) { box.Text = string.Empty; ShowSummary(box); }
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
        private void ClearSimilarFilters_Click(object sender, RoutedEventArgs args)
        {
            if (!(DataContext is FeaturedGameSettings settings)) return;
            settings.SimilarFilter.Clear();
            foreach (var box in FindFilterBoxes(SimilarFilters)) { FillItems(box); ShowSummary(box); }
        }
        private static IEnumerable<ComboBox> FindFilterBoxes(DependencyObject root)
        {
            foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
            {
                if (child is ComboBox box && box.Tag is string) yield return box;
                foreach (var inner in FindFilterBoxes(child)) yield return inner;
            }
        }
        private void CopySource_Click(object sender, RoutedEventArgs args) => Copy((source,target) => source.CopySourceTo(target),"game source");
        private void CopyLook_Click(object sender, RoutedEventArgs args) => Copy((source,target) => source.CopyTextLookTo(target),"text look");
    }
}
