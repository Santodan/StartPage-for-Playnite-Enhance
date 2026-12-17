using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace LandingPage
{
    public partial class LandingPageSettingsView : UserControl
    {
        // Cover shape presets on the Covers and shelves page.
        private void CoverPreset_Click(object sender, RoutedEventArgs e)
        {
            var settings = (DataContext as LandingPageSettingsViewModel)?.Settings;
            if (settings != null && (sender as FrameworkElement)?.Tag is string text && double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ratio))
                settings.CoverAspectRatio = ratio;
        }

        // Step 25.10: every widget following the hovered or selected game uses the dashboard default.
        private void UseGameFollowEverywhere_Click(object sender, RoutedEventArgs e)
        {
            var settings = (DataContext as LandingPageSettingsViewModel)?.Settings; if (settings == null) return;
            var count = Models.GameFollowApply.UseDashboardDefaultEverywhere(settings);
            LandingPage.Settings.GameFollowDefaults.Raise();
            GameFollowStatus.Text = count == 0 ? "Every game widget already uses the dashboard default (or a source that does not follow a game)." : count + " game widget(s) now use the dashboard default. Save to keep it; Cancel undoes it.";
        }

        // Step 25.11: Sidebar and top bar page.
        private Settings.PlayniteChromeSettings Chrome => (DataContext as LandingPageSettingsViewModel)?.Settings?.PlayniteChrome;
        private void SyncSidebarButtons() { Chrome?.SyncButtons(Utils.PlayniteChrome.CurrentButtonTitles()); Chrome?.SyncParts(Utils.PlayniteChrome.CurrentParts().Select(part => Tuple.Create(part.Name, part.Label)).ToList()); }
        private void SidebarButtonUp_Click(object sender, RoutedEventArgs e) { if ((sender as FrameworkElement)?.DataContext is Settings.SidebarButtonRule rule) Chrome?.MoveButton(rule, -1); }
        private void SidebarButtonDown_Click(object sender, RoutedEventArgs e) { if ((sender as FrameworkElement)?.DataContext is Settings.SidebarButtonRule rule) Chrome?.MoveButton(rule, 1); }
        private void SidebarButtonsRefresh_Click(object sender, RoutedEventArgs e) => SyncSidebarButtons();
        // Back to Playnite's own order with every button shown, then lists the buttons again in that order.
        private void SidebarButtonsReset_Click(object sender, RoutedEventArgs e) { Chrome?.SidebarButtons.Clear(); SyncSidebarButtons(); }
        private void PlayniteChromeReset_Click(object sender, RoutedEventArgs e) { Chrome?.Reset(); SyncSidebarButtons(); }

        private void ResetShortcuts_Click(object sender, RoutedEventArgs e)
        {
            ((DataContext as LandingPageSettingsViewModel)?.Settings?.Shortcuts)?.Reset();
        }

        private void ImportOriginalSettings_Click(object sender, RoutedEventArgs e)
        {
            (DataContext as LandingPageSettingsViewModel)?.ImportOriginalSettings();
        }

        private async void CheckUpdates_Click(object sender,RoutedEventArgs e)
        {
            CheckUpdatesButton.IsEnabled = false;
            UpdateCheckStatus.Text = "Checking GitHub...";
            try { UpdateCheckStatus.Text = await LandingPageExtension.Instance.CheckForUpdatesAsync(true); }
            finally { CheckUpdatesButton.IsEnabled = true; }
        }

        private void DebugLogging_Click(object sender, RoutedEventArgs e)
        {
            LandingPageExtension.logger.Info("StartPage debug logging preference changed.");
        }
        private void OpenDebugLogFolder_Click(object sender, RoutedEventArgs e)
        {
            if (!(DataContext is LandingPageSettingsViewModel model)) return;
            try
            {
                var folder = System.IO.Path.GetDirectoryName(model.DebugLogPath);
                System.IO.Directory.CreateDirectory(folder);
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(folder) { UseShellExecute = true });
            }
            catch (Exception ex) { LandingPageExtension.logger.Error(ex, "Unable to open StartPage debug log folder."); }
        }

        public LandingPageSettingsView()
        {
            InitializeComponent();
            SizeChanged += (sender, args) => UpdateNavigationLayout();
            Loaded += (sender, args) =>
            {
                UpdateNavigationLayout();
                if (lastPage != null && SettingsTabs.Items.OfType<TabItem>().FirstOrDefault(item => item.Name == lastPage) is TabItem page) SettingsTabs.SelectedItem = page;
            };
        }

        // Below this width the page list moves from the left column to a wrapped row above the content.
        public const double NarrowWidth = 720;
        // The page shown when the settings are opened again in the same Playnite session.
        private static string lastPage;

        internal void UpdateNavigationLayout()
        {
            var narrow = ActualWidth > 0 && ActualWidth < NarrowWidth;
            var value = narrow ? "Narrow" : null;
            if (!Equals(SettingsTabs.Tag, value)) SettingsTabs.Tag = value;
        }

        private void SettingsTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.OriginalSource == SettingsTabs && SettingsTabs.SelectedItem is TabItem page) lastPage = page.Name;
            if (e.OriginalSource == SettingsTabs && SettingsTabs.SelectedItem == PlayniteChromeTab) SyncSidebarButtons();
        }

        // Words shown on a settings page: headings, labels, check box texts, hints and tooltips.
        internal static string PageText(TabItem page)
        {
            var text = new StringBuilder();
            text.Append(page.Header as string).Append(' ');
            var visited = new HashSet<object>();
            void Walk(object node, int depth)
            {
                if (node == null || depth > 80 || !visited.Add(node)) return;
                if (node is string value) { text.Append(value).Append(' '); return; }
                if (!(node is DependencyObject element)) return;
                foreach (var name in new[] { "Text", "Label", "Header", "Content", "ToolTip" })
                {
                    var property = element.GetType().GetProperty(name);
                    if (property?.GetIndexParameters().Length == 0 && property.GetValue(element) is string found) text.Append(found).Append(' ');
                }
                foreach (var child in LogicalTreeHelper.GetChildren(element)) Walk(child, depth + 1);
            }
            Walk(page.Content, 0);
            return text.ToString();
        }

        // Shows only the pages whose words contain every word typed in the search box.
        internal void ApplySearch(string query)
        {
            var words = (query ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var pages = SettingsTabs.Items.OfType<TabItem>().ToList();
            var matches = 0;
            foreach (var page in pages)
            {
                var visible = words.Length == 0 || words.All(word => PageText(page).IndexOf(word, StringComparison.CurrentCultureIgnoreCase) >= 0);
                page.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
                if (visible) matches++;
            }
            SearchStatus.Text = words.Length == 0 ? string.Empty : matches == 0 ? "No matching settings" : matches + " of " + pages.Count + " pages";
            if (SettingsTabs.SelectedItem is TabItem selected && selected.Visibility != Visibility.Visible)
            {
                var first = pages.FirstOrDefault(page => page.Visibility == Visibility.Visible);
                if (first != null) SettingsTabs.SelectedItem = first;
            }
        }

        private void SettingsSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplySearch(SettingsSearch.Text);

        private void SettingsSearch_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && !string.IsNullOrEmpty(SettingsSearch.Text)) { SettingsSearch.Clear(); e.Handled = true; }
        }
    }
}