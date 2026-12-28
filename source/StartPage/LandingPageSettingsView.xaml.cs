using System;
using System.Collections.Generic;
using Playnite.SDK.Events;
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
        private static LandingPageSettingsView controllerCaptureView;
        private Key controllerCaptureAction;

        private void ControllerCapture_Click(object sender, RoutedEventArgs e)
        {
            if (controllerCaptureView == this) { EndControllerCapture(); return; }
            if (!(ControllerCaptureAction.SelectedValue is Key action) || !ControllerCaptureButton.Focus()) return;
            controllerCaptureView?.EndControllerCapture();
            controllerCaptureView = this;
            controllerCaptureAction = action;
            ControllerCaptureButton.Content = "Cancel binding";
            ControllerCaptureStatus.Text = $"Press a controller button for {Settings.ControllerBinding.Actions[action]}.";
        }

        private void ControllerCapture_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) => EndControllerCapture();

        private void ControllerCapture_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (!(bool)e.NewValue) EndControllerCapture();
        }

        private void ControllerCapture_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Escape || controllerCaptureView != this) return;
            EndControllerCapture();
            e.Handled = true;
        }

        private void EndControllerCapture(string status = "")
        {
            if (controllerCaptureView != this) return;
            controllerCaptureView = null;
            ControllerCaptureButton.Content = "Bind with controller";
            ControllerCaptureStatus.Text = status;
        }

        internal static bool TryCaptureControllerInput(ControllerInput button)
        {
            var view = controllerCaptureView;
            if (view == null) return false;
            if (!view.ControllerCaptureButton.IsKeyboardFocused || Window.GetWindow(view)?.IsActive != true)
            {
                view.EndControllerCapture();
                return false;
            }
            var shortcuts = (view.DataContext as LandingPageSettingsViewModel)?.Settings?.Shortcuts;
            var binding = shortcuts?.BindControllerInput(button, view.controllerCaptureAction);
            if (binding == null)
            {
                view.ControllerCaptureStatus.Text = "That input cannot be assigned. Press another controller button.";
                return true;
            }
            view.EndControllerCapture($"{binding.Label} assigned to {Settings.ControllerBinding.Actions[binding.Action]}.");
            return true;
        }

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

        // Step 25.17: how many games the global game filter leaves out, counted while the user picks.
        private Settings.GameListFilter countedFilter;
        private void WatchGlobalFilter()
        {
            var filter = IsLoaded ? (DataContext as LandingPageSettingsViewModel)?.Settings?.GlobalGameFilter : null;
            if (!ReferenceEquals(filter, countedFilter))
            {
                if (countedFilter != null) countedFilter.PropertyChanged -= CountGlobalFilter;
                countedFilter = filter;
                if (countedFilter != null) countedFilter.PropertyChanged += CountGlobalFilter;
            }
            CountGlobalFilter(null, null);
        }
        private void CountGlobalFilter(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            var games = LandingPageExtension.Instance?.PlayniteApi?.Database?.Games;
            if (countedFilter == null || games == null) { GlobalGameFilterCount.Text = string.Empty; return; }
            var left = countedFilter.IsEmpty ? 0 : games.Count(game => !countedFilter.Matches(game));
            GlobalGameFilterCount.Text = countedFilter.IsEmpty ? "No filter: every game can appear." : left + " of " + games.Count() + " games are left out.";
        }

        // Choose your widgets: what the Add widget menu offers.
        private void FillWidgetChoices()
        {
            var settings = (DataContext as LandingPageSettingsViewModel)?.Settings; var plugin = LandingPageExtension.Instance;
            WidgetChoiceList.ItemsSource = settings == null || plugin?.AllAvailableViews == null ? null : LandingPage.Settings.WidgetChoices.Groups(settings, plugin.AllAvailableViews, plugin.Id);
        }
        private void HideUnusedWidgets_Click(object sender, RoutedEventArgs e)
        {
            if ((DataContext as LandingPageSettingsViewModel)?.Settings is LandingPageSettings settings && WidgetChoiceList.ItemsSource is List<Settings.WidgetChoiceGroup> groups) LandingPage.Settings.WidgetChoices.HideUnused(settings, groups);
        }
        private void ShowAllWidgets_Click(object sender, RoutedEventArgs e) { if (WidgetChoiceList.ItemsSource is List<Settings.WidgetChoiceGroup> groups) LandingPage.Settings.WidgetChoices.ShowAll(groups); }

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

        private void ResetControllerKeymap_Click(object sender, RoutedEventArgs e)
        {
            ((DataContext as LandingPageSettingsViewModel)?.Settings?.Shortcuts)?.ResetControllerBindings();
        }

        private void ImportOriginalSettings_Click(object sender, RoutedEventArgs e)
        {
            (DataContext as LandingPageSettingsViewModel)?.ImportOriginalSettings();
        }

        // Step 25.16: closes the settings, then opens the guide on StartPage, so these settings are saved or cancelled first.
        internal static Func<string, MessageBoxButton, MessageBoxResult> AskBeforeGuide = (text, buttons) => Playnite.SDK.API.Instance.Dialogs.ShowMessage(text, "StartPage", buttons);
        private GuideRequest guideRequest;
        private void OpenGuide_Click(object sender, RoutedEventArgs e) => RequestGuide(GuideRequest.Guide);
        private void ResetStartPage_Click(object sender, RoutedEventArgs e) => RequestGuide(GuideRequest.Reset);
        private void RequestGuide(GuideRequest request)
        {
            var window = Window.GetWindow(this); if (window == null) return;
            var model = DataContext as LandingPageSettingsViewModel;
            // Playnite's Add-ons window also holds the settings of other extensions.
            var others = window.GetType().Name == "AddonsWindow" ? "The Add-ons window closes, so save changes to other extensions first." : null;
            if (model?.HasUnsavedChanges == true)
            {
                var answer = AskBeforeGuide("Save your changes to the StartPage settings before the guide opens?" + (others == null ? "" : "\n\n" + others), MessageBoxButton.YesNoCancel);
                if (answer == MessageBoxResult.Yes) model.EndEdit(); else if (answer != MessageBoxResult.No) return;
            }
            else if (others != null && AskBeforeGuide(others + "\n\nContinue to the guide?", MessageBoxButton.OKCancel) != MessageBoxResult.OK) return;
            guideRequest = request;
            window.Closed += GuideWindow_Closed;
            window.Close();
        }
        private void GuideWindow_Closed(object sender, EventArgs e)
        {
            ((Window)sender).Closed -= GuideWindow_Closed;
            var reset = guideRequest == GuideRequest.Reset;
            guideRequest = GuideRequest.None;
            Application.Current?.Dispatcher.BeginInvoke(new Action(() => LandingPageExtension.Instance?.OpenWelcomeGuide(reset)), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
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
            Unloaded += (sender, args) => { SaveWindowSize(); ReleaseWindowWidth(); WatchGlobalFilter(); };
            DataContextChanged += (sender, args) => { WatchGlobalFilter(); FillWidgetChoices(); };
            Loaded += (sender, args) =>
            {
                Dispatcher.BeginInvoke(new Action(KeepWindowWideEnough), System.Windows.Threading.DispatcherPriority.Loaded);
                UpdateNavigationLayout();
                WatchGlobalFilter();
                if (lastPage != null && SettingsTabs.Items.OfType<TabItem>().FirstOrDefault(item => item.Name == lastPage) is TabItem page) SettingsTabs.SelectedItem = page;
            };
        }

        // Below this width the page list moves from the left column to a wrapped row above the content.
        public const double NarrowWidth = 720;
        // The page shown when the settings are opened again in the same Playnite session.
        private static string lastPage;

        // Step 25.11 (owner request): the window Playnite shows these settings in opens (and stays) wide enough for the page
        // list on the left. Its own minimum width is given back when the StartPage settings close, so Playnite's other
        // settings pages are not affected. Playnite's main window, a maximized window and a page placed in a fixed width
        // (tests, embedding) are left alone.
        private Window widenedWindow;
        private double windowMinWidth;
        internal void KeepWindowWideEnough()
        {
            try
            {
                var window = Window.GetWindow(this);
                if (window == null || window.Name == "WindowMain" || ActualWidth <= 0) return;
                for (DependencyObject node = this; node != null && !ReferenceEquals(node, window); node = VisualTreeHelper.GetParent(node))
                    if (node is FrameworkElement element && !ReferenceEquals(element, this) && !double.IsNaN(element.Width)) return;
                var firstTime = !ReferenceEquals(sizedWindow, window);
                sizedWindow = window;
                if (firstTime) RestoreWindowSize(window);
                var around = Math.Max(0, window.ActualWidth - ActualWidth);
                var area = SystemParameters.WorkArea;
                var needed = Math.Min(NarrowWidth + around + 1, area.Width);
                if (!ReferenceEquals(widenedWindow, window)) { ReleaseWindowWidth(); widenedWindow = window; windowMinWidth = window.MinWidth; }
                window.MinWidth = Math.Max(windowMinWidth, needed);
                if (window.WindowState == WindowState.Normal && window.ActualWidth < needed)
                {
                    window.Width = needed;
                    if (window.Left + needed > area.Right) window.Left = Math.Max(area.Left, area.Right - needed);
                }
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex, "The settings window could not be widened."); }
        }

        // Step 25.11 (owner request): the size the settings window had when StartPage's settings were last closed (also after
        // Cancel and a Playnite restart), in settings-window.json beside StartPage's settings. Never smaller than the width
        // the page list needs, never larger than the screen.
        private Window sizedWindow;
        public static string WindowSizeFileOverride { get; set; } // tests
        internal static string WindowSizeFile
        {
            get
            {
                if (!string.IsNullOrEmpty(WindowSizeFileOverride)) return WindowSizeFileOverride;
                var plugin = LandingPageExtension.Instance;
                try { return plugin == null ? null : System.IO.Path.Combine(plugin.GetPluginUserDataPath(), "settings-window.json"); } catch (Exception) { return null; }
            }
        }
        private sealed class SavedWindowSize { public double Width { get; set; } public double Height { get; set; } public bool Maximized { get; set; } }

        private void RestoreWindowSize(Window window)
        {
            try
            {
                var file = WindowSizeFile; if (string.IsNullOrEmpty(file) || !System.IO.File.Exists(file)) return;
                var size = Newtonsoft.Json.JsonConvert.DeserializeObject<SavedWindowSize>(System.IO.File.ReadAllText(file));
                if (size == null || !(size.Width > 0) || !(size.Height > 0)) return;
                if (window.WindowState == WindowState.Normal)
                {
                    var area = SystemParameters.WorkArea;
                    window.Width = Math.Min(size.Width, area.Width); window.Height = Math.Min(size.Height, area.Height);
                    if (window.Left + window.Width > area.Right) window.Left = Math.Max(area.Left, area.Right - window.Width);
                    if (window.Top + window.Height > area.Bottom) window.Top = Math.Max(area.Top, area.Bottom - window.Height);
                }
                if (size.Maximized && window.ResizeMode != ResizeMode.NoResize) window.WindowState = WindowState.Maximized;
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex, "The settings window size could not be restored."); }
        }

        private void SaveWindowSize()
        {
            var window = sizedWindow; sizedWindow = null;
            if (window == null) return;
            try
            {
                var file = WindowSizeFile; if (string.IsNullOrEmpty(file)) return;
                var maximized = window.WindowState == WindowState.Maximized;
                var bounds = maximized ? window.RestoreBounds : new Rect(window.Left, window.Top, window.ActualWidth, window.ActualHeight);
                if (!(bounds.Width > 0) || !(bounds.Height > 0)) return;
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file));
                System.IO.File.WriteAllText(file, Newtonsoft.Json.JsonConvert.SerializeObject(new SavedWindowSize { Width = Math.Round(bounds.Width), Height = Math.Round(bounds.Height), Maximized = maximized }));
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex, "The settings window size could not be saved."); }
        }

        private void ReleaseWindowWidth()
        {
            if (widenedWindow == null) return;
            try { widenedWindow.MinWidth = windowMinWidth; } catch (Exception) { }
            widenedWindow = null;
        }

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
            if (e.OriginalSource == SettingsTabs && !string.IsNullOrWhiteSpace(SettingsSearch?.Text)) OpenMatchingTab(Controls.SettingsSearch.Words(SettingsSearch.Text));
        }

        // Words shown on a settings page: headings, labels, check box texts, hints and tooltips.
        internal static string PageText(TabItem page) => Controls.SettingsSearch.PageText(page, page.Header as string);
        // Shows only the pages whose words contain every word typed in the search box.
        internal void ApplySearch(string query)
        {
            var words = Controls.SettingsSearch.Words(query);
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
            OpenMatchingTab(words);
        }

        // The match can be on a sub tab that is not in front: brings the first sub tab with every word forward.
        private void OpenMatchingTab(string[] words)
        {
            if (!(SettingsTabs.SelectedItem is TabItem selected) || selected.Visibility != Visibility.Visible) return;
            Controls.SettingsSearch.OpenMatch(selected, words);
        }

        private void SettingsSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplySearch(SettingsSearch.Text);

        private void SettingsSearch_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && !string.IsNullOrEmpty(SettingsSearch.Text)) { SettingsSearch.Clear(); e.Handled = true; }
        }
    }
}
