using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using LandingPage.ViewModels.Layout;

namespace LandingPage.Views
{
    public partial class PanelAppearanceView : UserControl
    {
        private void ResetTabButtons(object sender, RoutedEventArgs args)
        {
            if (!((sender as FrameworkElement)?.DataContext is LandingPage.Settings.PageTabsSettings tabs)) return;
            tabs.ResetButtons();
            tabs.UseStateTextColors = false;
            tabs.ButtonWidth = 0;
            tabs.Bold = tabs.Italic = false;
            tabs.FocusColor = "#FF439BE8";
        }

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
            foreach (var preset in Models.Layout.PanelAppearance.PresetNames)
            {
                var button = new Button { Content = preset, Tag = preset, Padding = new Thickness(10,3,10,3), Margin = new Thickness(0,0,6,6) };
                button.Click += Preset_Click; AppearancePresets.Children.Add(button);
            }
            Loaded += (sender,args) => { LoadProviderSettings(); SetDefaultExpansion(); };
            DataContextChanged += (sender,args) => { providerModel = null; ProviderSettingsHost.Content = null; LoadProviderSettings(); SetDefaultExpansion(); };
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
            WidgetTabButton.Visibility = hasWidgetSettings ? Visibility.Visible : Visibility.Collapsed;
            GeneralAppearanceSection.IsExpanded = !hasWidgetSettings;
            SyncTabs();
        }

        internal bool HasWidgetSettings => WidgetPage.Children.OfType<FrameworkElement>().Any(section => section.Visibility == Visibility.Visible);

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

        private void ResetLibraryStatistics_Click(object sender, RoutedEventArgs e)
        {
            if(DataContext is GridNodeViewModel model && model.GridNode.ViewProperties != null) model.GridNode.ViewProperties.LibraryStatisticsSettings = model.GridNode.ViewProperties.ViewId == "LibraryChart" ? LandingPage.Settings.LibraryStatisticsSettings.CreateChartSettings() : new LandingPage.Settings.LibraryStatisticsSettings();
        }

        private void ResetGameDetail_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is GridNodeViewModel model && model.GridNode.ViewProperties != null)
                model.GridNode.ViewProperties.GameDetailSettings = Models.GameDetailWidgets.CreateSettings(model.GridNode.ViewProperties.ViewId);
        }
        private void ResetFeaturedGame_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is GridNodeViewModel model && model.GridNode.ViewProperties != null)
                model.GridNode.ViewProperties.FeaturedGameSettings = new LandingPage.Settings.FeaturedGameSettings();
        }

        private void ResetToolbar_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is GridNodeViewModel model && model.GridNode.ViewProperties != null)
                model.GridNode.ViewProperties.ToolbarSettings = new LandingPage.Settings.ToolbarWidgetSettings();
        }

        private void ResetDivider_Click(object sender,RoutedEventArgs e)
        {
            if(DataContext is GridNodeViewModel model && model.GridNode.ViewProperties != null)
                model.GridNode.ViewProperties.DividerSettings = new LandingPage.Settings.DividerWidgetSettings();
        }

        private void ResetShortcuts_Click(object sender,RoutedEventArgs e)
        {
            if(DataContext is GridNodeViewModel model && model.GridNode.ViewProperties != null)
                model.GridNode.ViewProperties.ShortcutSettings = new LandingPage.Settings.ShortcutWidgetSettings();
        }

        private void ResetImage_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is GridNodeViewModel model && model.GridNode.ViewProperties != null)
                model.GridNode.ViewProperties.ImageSettings = new LandingPage.Settings.ImageWidgetSettings();
        }

        private void ResetText_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is GridNodeViewModel model && model.GridNode.ViewProperties != null)
                model.GridNode.ViewProperties.TextSettings = new LandingPage.Settings.TextWidgetSettings();
        }

        private void ResetClock_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is GridNodeViewModel model && model.GridNode.ViewProperties != null)
                model.GridNode.ViewProperties.ClockSettings = new LandingPage.Settings.ClockSettings();
        }

        private void Preset_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is GridNodeViewModel model && model.GridNode.ViewProperties != null && (sender as Button)?.Tag is string name)
                model.GridNode.ViewProperties.Appearance.ApplyPreset(name);
        }

        private void ResetAppearance_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is GridNodeViewModel model && model.GridNode.ViewProperties != null)
            {
                model.GridNode.ViewProperties.Appearance = new Models.Layout.PanelAppearance();
            }
        }
    }
}
