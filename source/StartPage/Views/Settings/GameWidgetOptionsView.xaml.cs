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
            Loaded += (sender,args) => UpdateNotice();
        }

        private static readonly string[] groupNames = { "Source","Sync","Title","Description","Activity","Details","Library","Scores","Links","Actions","Similar","Fields","Headings","TextExtras","Artwork","Spacing" };
        // A group is built from its template the first time it is asked for: an editor uses many of these views, one or two groups each.
        private void UpdateParts()
        {
            if (Groups == null) return;
            var parts = new HashSet<string>((Parts ?? string.Empty).Split(',').Select(part => part.Trim()).Where(part => part.Length > 0),StringComparer.OrdinalIgnoreCase);
            var position = 0;
            foreach (var name in groupNames)
            {
                var group = position < Groups.Children.Count ? Groups.Children[position] as FrameworkElement : null;
                var built = group != null && (group.Tag as string) == name;
                if (!built)
                {
                    if (!parts.Contains(name)) continue;
                    group = (FrameworkElement)((DataTemplate)Resources[name]).LoadContent();
                    if (NameScope.GetNameScope(group) is IEnumerable<KeyValuePair<string,object>> names)
                        foreach (var item in names.ToList()) if (FindName(item.Key) == null) RegisterName(item.Key,item.Value);
                    Groups.Children.Insert(position,group);
                }
                group.Visibility = parts.Contains(name) ? Visibility.Visible : Visibility.Collapsed;
                ++position;
            }
            UpdateNotice();
        }
        private void UpdateNotice()
        {
            if (FindName("AnimationsOffNotice") is FrameworkElement notice) notice.Visibility = WindowsAnimationsEnabled() ? Visibility.Collapsed : Visibility.Visible;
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
            if (FindName("SyncStatus") is TextBlock status) status.Text = targets.Count == 0 ? "There are no other game widgets on this page." : $"Copied the {what} to {targets.Count} game widget{(targets.Count == 1 ? "" : "s")}.";
        }
        private void CopySource_Click(object sender, RoutedEventArgs args) => Copy((source,target) => source.CopySourceTo(target),"game source");
        private void CopyLook_Click(object sender, RoutedEventArgs args) => Copy((source,target) => source.CopyTextLookTo(target),"text look");
    }
}
