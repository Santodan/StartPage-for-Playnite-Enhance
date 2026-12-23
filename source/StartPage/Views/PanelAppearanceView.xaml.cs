using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using LandingPage.ViewModels.Layout;

namespace LandingPage.Views
{
    public partial class PanelAppearanceView : UserControl
    {
        private void TabPagesChanged(object sender, DependencyPropertyChangedEventArgs args)
        {
            if (((ComboBox)sender).IsLoaded) LoadTabPages(sender, null);
        }

        private void LoadTabPages(object sender, RoutedEventArgs args)
        {
            var picker = (ComboBox)sender;
            var pages = LandingPageExtension.Instance?.SettingsViewModel?.Settings?.DashboardPages;
            if (!(picker.DataContext is LandingPage.Settings.PageTabsSettings tabs) || pages == null) return;
            picker.ItemsSource = pages.Select(page => new { page.Name, Entry = tabs.EditButton(page.Id) }).ToList();
            picker.SelectedIndex = 0;
        }

        public PanelAppearanceView()
        {
            InitializeComponent();
            Loaded += (sender,args) => { LoadProviderSettings(); UpdateSpacingOptions(); SetDefaultExpansion(); };
            DataContextChanged += (sender,args) => { providerModel = null; ProviderSettingsHost.Content = null; SettingsSearchBox.Clear(); LoadProviderSettings(); UpdateSpacingOptions(); SetDefaultExpansion(); };
        }

        private GridNodeViewModel providerModel;
        private void LoadProviderSettings()
        {
            var model = DataContext as GridNodeViewModel;
            PanelLayoutSection.Visibility = model != null && (model.IndependentColumnHeightsCommand?.CanExecute(null) == true || model.IndependentRowWidthsCommand?.CanExecute(null) == true)
                ? Visibility.Visible : Visibility.Collapsed;
            if (model != null && ReferenceEquals(providerModel,model)) return;
            ProviderSettingsHost.Content = null;
            ProviderSettingsSection.Visibility = Visibility.Collapsed;
            providerModel = model;
            if (model?.GridNode.ViewProperties?.StartPageViewArgs?.HasSettings != true) return;
            try {
                var settings = model.ViewSettings;
                if (settings == null) return;
                ProviderSettingsHost.Content = settings;
                ProviderSettingsSection.Visibility = Visibility.Visible;
            } catch (Exception ex) {
                LandingPageExtension.logger?.Warn(ex,"Unable to open widget-specific settings in the unified editor.");
                var message = new TextBlock { Text = "The widget provider could not open its settings. See the Playnite log for details.", TextWrapping = TextWrapping.Wrap };
                message.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");
                ProviderSettingsHost.Content = message; ProviderSettingsSection.Visibility = Visibility.Visible;
            }
        }

        private void IndependentLayout_Click(object sender,RoutedEventArgs e)
        {
            // Let the button command finish reparenting before dismissing the editor.
            Dispatcher.BeginInvoke(new Action(() => Done?.Invoke(this,new RoutedEventArgs())),System.Windows.Threading.DispatcherPriority.Loaded);
        }

        // Opens the Widget tab when the widget has its own settings, otherwise the Appearance tab (the only one shown).
        private void SetDefaultExpansion()
        {
            ChooseDefaultTab();
            // Again once style triggers and provider settings have settled.
            Dispatcher.BeginInvoke(new Action(ChooseDefaultTab),System.Windows.Threading.DispatcherPriority.Loaded);
        }

        private void ChooseDefaultTab()
        {
            var hasWidgetSettings = HasWidgetSettings;
            ResetWidgetButton.Visibility = BuiltInWidgetSettings.Visibility;
            WidgetTabButton.Visibility = hasWidgetSettings ? Visibility.Visible : Visibility.Collapsed;
            GeneralAppearanceSection.IsExpanded = !hasWidgetSettings;
            SyncTabs();
        }

        internal bool HasWidgetSettings => WidgetPage.Children.OfType<FrameworkElement>().Any(section => section != ResetWidgetButton && section.Visibility == Visibility.Visible);

        // Shows the page for the checked tab; the Appearance tab is the expanded state of GeneralAppearanceSection.
        private void SyncTabs()
        {
            var appearance = GeneralAppearanceSection.IsExpanded;
            WidgetPage.Visibility = appearance ? Visibility.Collapsed : Visibility.Visible;
            if (AppearanceTabButton.IsChecked != appearance) AppearanceTabButton.IsChecked = appearance;
            if (WidgetTabButton.IsChecked != !appearance) WidgetTabButton.IsChecked = !appearance;
        }

        private void EditorTab_Checked(object sender, RoutedEventArgs e)
        {
            var appearance = sender == AppearanceTabButton;
            if (GeneralAppearanceSection.IsExpanded != appearance) GeneralAppearanceSection.IsExpanded = appearance;
            SyncTabs();
        }

        private void GeneralAppearance_Toggled(object sender, RoutedEventArgs e)
        {
            if (e.OriginalSource == GeneralAppearanceSection) SyncTabs();
        }
        public event RoutedEventHandler Done;

        private void Done_Click(object sender, RoutedEventArgs e) => Done?.Invoke(this, e);

        private void ResetWidget_Click(object sender, RoutedEventArgs e) => (DataContext as GridNodeViewModel)?.GridNode.ViewProperties?.ResetWidgetSettings();

        // Opens the Appearance tab on one page (Colors, Frame, Title or Effects), for the links in the widget editors.
        internal void ShowAppearance(string page)
        {
            GeneralAppearanceSection.IsExpanded = true; SyncTabs();
            LookEditor.AppearanceTabs.ShowPage(page);
        }

        // ---- Step 25.17: search ----
        private void SettingsSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplySearch(SettingsSearchBox.Text);
        private void SettingsSearch_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Escape && SettingsSearchBox.Text.Length > 0) { SettingsSearchBox.Clear(); e.Handled = true; }
        }

        internal void ApplySearch(string query)
        {
            var words = Controls.SettingsSearch.Words(query);
            bool widget = words.Length > 0 && HasWidgetSettings && Controls.SettingsSearch.Matches(WidgetPage, null, words), look = words.Length > 0 && Controls.SettingsSearch.Matches(AppearancePage, null, words);
            WidgetTabButton.Opacity = words.Length == 0 || widget ? 1 : .4; AppearanceTabButton.Opacity = words.Length == 0 || look ? 1 : .4;
            SearchStatus.Text = words.Length > 0 && !widget && !look ? "No match" : string.Empty;
            if (words.Length > 0)
            {
                // Stay on the tab shown when it has the words.
                var appearance = GeneralAppearanceSection.IsExpanded ? look || !widget : look && !widget;
                if ((widget || look) && GeneralAppearanceSection.IsExpanded != appearance) { GeneralAppearanceSection.IsExpanded = appearance; SyncTabs(); }
            }
            Controls.SettingsSearch.OpenMatch(WidgetPage, words); Controls.SettingsSearch.OpenMatch(AppearancePage, words);
        }

        // The space around the text of Text and Notes widgets is the widget's own value, shown with the other spacing options.
        private void UpdateSpacingOptions()
        {
            var properties = (DataContext as GridNodeViewModel)?.GridNode.ViewProperties;
            var path = properties?.ViewId == "TextWidget" ? "GridNode.ViewProperties.TextSettings.Padding" : properties?.ViewId == "NotesWidget" ? "GridNode.ViewProperties.NotesSettings.Padding" : null;
            if (path == null) { LookEditor.SpacingOptions = null; return; }
            var slider = new Controls.SettingsSlider { Label = "Space around the text", Minimum = 0, Maximum = properties.ViewId == "TextWidget" ? 200 : 60, Step = 1, Precision = 0 };
            slider.SetBinding(Controls.SettingsSlider.ValueProperty, new System.Windows.Data.Binding(path) { Source = DataContext });
            LookEditor.SpacingOptions = slider;
        }
    }
}
