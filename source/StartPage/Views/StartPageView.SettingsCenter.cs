using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LandingPage.Models;
using LandingPage.Models.Layout;
using LandingPage.ViewModels;

namespace LandingPage.Views
{
    // One entry of the "One window" dashboard settings list: the page manager, the profiles, or one widget of one page.
    public sealed class SettingsCenterEntry
    {
        public const string PagesKind = "pages", ProfilesKind = "profiles", WidgetKind = "widget";
        public string Kind { get; set; }
        public DashboardPage Page { get; set; }
        public Guid InstanceId { get; set; }
        public string Title { get; set; }
        public string Detail { get; set; }
        public static SettingsCenterEntry Widget(DashboardPage page, ViewProperties properties)
            => new SettingsCenterEntry { Kind = WidgetKind, Page = page, InstanceId = properties.InstanceId, Title = WidgetTitle(properties), Detail = WidgetType(properties) };
        public bool Same(SettingsCenterEntry other)
            => other != null && other.Kind == Kind && (Kind != WidgetKind || other.InstanceId == InstanceId && other.Page?.Id == Page?.Id);

        internal static string WidgetType(ViewProperties properties)
            => string.IsNullOrWhiteSpace(properties?.StartPageViewArgs?.Name) ? properties?.ViewId ?? "Widget" : properties.StartPageViewArgs.Name;
        internal static string WidgetTitle(ViewProperties properties)
        {
            var title = properties?.Appearance?.Title;
            return string.IsNullOrWhiteSpace(title) ? WidgetType(properties) : title.Trim();
        }
    }

    // Step 25.13 (owner request: an easier way through the settings of every widget and the dashboard): with
    // Extension settings > Dashboard > Dashboard settings set to "One window", Manage dashboard pages, Dashboard profiles
    // and a widget's gear open one settings window: Pages, Profiles and every widget of every page listed on the left
    // (with a search box), the chosen item's usual editor on the right. It is one floating panel (owner report: two panels,
    // the editor could be resized under the list): the editor's content is moved into SettingsCenterEditorHost while it
    // is open (its own panel stays hidden and its dimmed overlay lets clicks through) and put back when it closes. Picking another item keeps the page manager's
    // changes (like Done) and opens the next editor; closing any editor closes the window. "All dashboard settings"
    // (right-click menu, toolbar button) opens it in either mode.
    public partial class StartPageView
    {
        private bool settingsCenterOpen, settingsCenterSwitching, settingsCenterListing, settingsCenterForced;
        private SettingsCenterEntry settingsCenterCurrent;
        private readonly List<SettingsCenterEntry> settingsCenterEntries = new List<SettingsCenterEntry>();
        private sealed class EmbeddedEditor { public FrameworkElement Content; public DependencyObject Parent; public int Index; public Grid Overlay; public Border Panel; public System.Windows.Media.Brush Background; }
        private EmbeddedEditor embeddedEditor;

        internal bool UseSettingsCenter
            => settingsCenterForced || (DataContext as StartPageViewModel)?.Settings?.Settings?.DashboardSettingsWindow == DashboardSettingsWindowStyle.OneWindow;
        public bool IsSettingsCenterOpen => settingsCenterOpen;
        public SettingsCenterEntry CurrentSettingsCenterEntry => settingsCenterCurrent;
        public IReadOnlyList<SettingsCenterEntry> SettingsCenterEntries => settingsCenterEntries;

        // Opens the window (also in the separate panels mode), at the page manager.
        public void ShowSettingsCenter() { settingsCenterForced = true; ShowSettingsCenter(SettingsCenterEntry.PagesKind); }
        private void ShowSettingsCenter(string kind) => ShowSettingsCenter(new SettingsCenterEntry { Kind = kind });
        private async void ShowSettingsCenter(SettingsCenterEntry target)
        {
            try { await OpenSettingsCenterAsync(target); }
            catch (Exception ex) { LandingPageExtension.logger?.Error(ex, "Unable to open the dashboard settings window."); }
        }

        public async Task OpenSettingsCenterAsync(SettingsCenterEntry target)
        {
            if (!(DataContext is StartPageViewModel)) return;
            if (!settingsCenterOpen)
            {
                settingsCenterOpen = true;
                SettingsCenterSearch.Text = string.Empty;
                SettingsCenterOverlay.Visibility = Visibility.Visible;
            }
            await OpenSettingsCenterEntryAsync(target ?? new SettingsCenterEntry { Kind = SettingsCenterEntry.PagesKind });
        }

        // Shows the editor of one entry on the right (switching to the widget's page first).
        public async Task OpenSettingsCenterEntryAsync(SettingsCenterEntry entry)
        {
            if (!(DataContext is StartPageViewModel model) || entry == null) return;
            settingsCenterSwitching = true;
            try
            {
                if (PagesOverlay.Visibility == Visibility.Visible) await ClosePagesAsync(true);
                if (ProfilesOverlay.Visibility == Visibility.Visible) CloseProfiles();
                if (AppearanceOverlay.Visibility == Visibility.Visible) CloseAppearance();
                switch (entry.Kind)
                {
                    case SettingsCenterEntry.ProfilesKind: ShowProfilesCore(); EmbedEditor(ProfilesOverlay, ProfilesPanel, ProfilesContent); break;
                    case SettingsCenterEntry.WidgetKind:
                        if (entry.Page != null && !ReferenceEquals(entry.Page, model.SelectedPage) && model.Pages.Contains(entry.Page))
                        {
                            while (model.IsSwitchingPage) await Task.Delay(16);
                            await model.SwitchPageAsync(entry.Page, null, true);
                        }
                        var node = model.RootNodeViewModel?.AllNodes.FirstOrDefault(item => item.GridNode?.ViewProperties?.InstanceId == entry.InstanceId);
                        if (node != null) { ShowAppearanceCore(node); EmbedEditor(AppearanceOverlay, AppearancePanel, AppearanceEditorHost); }
                        else { entry = new SettingsCenterEntry { Kind = SettingsCenterEntry.PagesKind }; ShowPagesCore(); EmbedEditor(PagesOverlay, PagesPanel, PagesContent); }
                        break;
                    default: ShowPagesCore(); EmbedEditor(PagesOverlay, PagesPanel, PagesContent); break;
                }
                settingsCenterCurrent = entry;
                RebuildSettingsCenterList();
            }
            finally { settingsCenterSwitching = false; }
            SettingsCenterOverlay.Visibility = Visibility.Visible;
            SettingsCenterOverlay.Focus();
        }

        // An editor was closed by its Close/Done button, Escape or a click beside it: the whole window closes.
        private void EditorClosedBySettingsUser()
        {
            ReleaseEmbeddedEditor();
            if (settingsCenterOpen && !settingsCenterSwitching) CloseSettingsCenterNav();
        }

        // Shows an open editor inside the window: its content moves into the window, its own panel hides, and its overlay
        // (still "open", so its Close/Done/Escape logic keeps working) neither dims nor catches clicks.
        private void EmbedEditor(Grid overlay, Border panel, FrameworkElement content)
        {
            ReleaseEmbeddedEditor();
            if (overlay.Visibility != Visibility.Visible || content == null) return;
            var parent = LogicalTreeHelper.GetParent(content) ?? System.Windows.Media.VisualTreeHelper.GetParent(content);
            var index = -1;
            if (parent is Panel host) { index = host.Children.IndexOf(content); host.Children.Remove(content); }
            else if (parent is Decorator decorator) decorator.Child = null;
            else if (parent is ContentControl control) control.Content = null;
            else return;
            embeddedEditor = new EmbeddedEditor { Content = content, Parent = parent, Index = index, Overlay = overlay, Panel = panel, Background = overlay.Background };
            overlay.Background = null; overlay.IsHitTestVisible = false; panel.Visibility = Visibility.Collapsed;
            SettingsCenterEditorHost.Child = content;
        }

        private void ReleaseEmbeddedEditor()
        {
            var embedded = embeddedEditor;
            if (embedded == null) return;
            embeddedEditor = null;
            if (ReferenceEquals(SettingsCenterEditorHost.Child, embedded.Content)) SettingsCenterEditorHost.Child = null;
            if (embedded.Parent is Panel host) host.Children.Insert(Math.Max(0, Math.Min(embedded.Index, host.Children.Count)), embedded.Content);
            else if (embedded.Parent is Decorator decorator) decorator.Child = embedded.Content;
            else if (embedded.Parent is ContentControl control) control.Content = embedded.Content;
            embedded.Overlay.Background = embedded.Background; embedded.Overlay.IsHitTestVisible = true; embedded.Panel.Visibility = Visibility.Visible;
        }

        private void CloseSettingsCenterNav()
        {
            ReleaseEmbeddedEditor();
            settingsCenterOpen = false; settingsCenterForced = false; settingsCenterCurrent = null;
            SettingsCenterOverlay.Visibility = Visibility.Collapsed;
        }

        public async Task CloseSettingsCenterAsync()
        {
            if (!settingsCenterOpen) return;
            settingsCenterSwitching = true;
            try
            {
                if (PagesOverlay.Visibility == Visibility.Visible) await ClosePagesAsync(true);
                if (ProfilesOverlay.Visibility == Visibility.Visible) CloseProfiles();
                if (AppearanceOverlay.Visibility == Visibility.Visible) CloseAppearance();
            }
            finally { settingsCenterSwitching = false; }
            CloseSettingsCenterNav();
        }

        private void RebuildSettingsCenterList()
        {
            if (!(DataContext is StartPageViewModel model)) return;
            var filter = (SettingsCenterSearch.Text ?? string.Empty).Trim();
            bool Matches(SettingsCenterEntry entry) => filter.Length == 0
                || entry.Title?.IndexOf(filter, StringComparison.CurrentCultureIgnoreCase) >= 0 || entry.Detail?.IndexOf(filter, StringComparison.CurrentCultureIgnoreCase) >= 0
                || entry.Page?.Name?.IndexOf(filter, StringComparison.CurrentCultureIgnoreCase) >= 0;
            settingsCenterListing = true;
            try
            {
                settingsCenterEntries.Clear();
                SettingsCenterList.Items.Clear();
                var dashboard = new[]
                {
                    new SettingsCenterEntry { Kind = SettingsCenterEntry.PagesKind, Title = "Pages", Detail = "Dashboard layouts, themes, backgrounds, motion and page order" },
                    new SettingsCenterEntry { Kind = SettingsCenterEntry.ProfilesKind, Title = "Profiles", Detail = "Saved dashboards, import and export" }
                }.Where(Matches).ToList();
                if (dashboard.Count > 0) AddSettingsCenterHeader("Dashboard");
                foreach (var entry in dashboard) AddSettingsCenterEntry(entry);
                foreach (var page in model.Pages.ToList())
                {
                    var widgets = (page.Layout?.Enumerate() ?? Enumerable.Empty<GridNode>())
                        .Select(node => node.ViewProperties).Where(properties => properties != null && !string.IsNullOrEmpty(properties.ViewId))
                        .Select(properties => SettingsCenterEntry.Widget(page, properties)).Where(Matches).ToList();
                    if (widgets.Count == 0) continue;
                    AddSettingsCenterHeader(page.DisplayName + (ReferenceEquals(page, model.SelectedPage) ? "  (shown)" : string.Empty));
                    foreach (var entry in widgets) AddSettingsCenterEntry(entry);
                }
                var current = SettingsCenterList.Items.OfType<ListBoxItem>().FirstOrDefault(item => (item.Tag as SettingsCenterEntry)?.Same(settingsCenterCurrent) == true);
                SettingsCenterList.SelectedItem = current;
                current?.BringIntoView();
            }
            finally { settingsCenterListing = false; }
        }

        private void AddSettingsCenterHeader(string text)
        {
            var label = new TextBlock { Text = text, FontWeight = FontWeights.SemiBold, Opacity = .75, Margin = new Thickness(2, 8, 0, 2), TextTrimming = TextTrimming.CharacterEllipsis };
            label.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            SettingsCenterList.Items.Add(new ListBoxItem { Content = label, IsEnabled = false, Focusable = false, IsHitTestVisible = false });
        }

        private void AddSettingsCenterEntry(SettingsCenterEntry entry)
        {
            settingsCenterEntries.Add(entry);
            var title = new TextBlock { Text = entry.Title, TextTrimming = TextTrimming.CharacterEllipsis };
            title.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            var detail = new TextBlock { Text = entry.Detail, FontSize = 11, Opacity = .65, TextTrimming = TextTrimming.CharacterEllipsis };
            detail.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            var stack = new StackPanel { Margin = new Thickness(8, 3, 4, 3) };
            stack.Children.Add(title);
            if (!string.IsNullOrEmpty(entry.Detail) && entry.Detail != entry.Title) stack.Children.Add(detail);
            SettingsCenterList.Items.Add(new ListBoxItem { Content = stack, Tag = entry, ToolTip = entry.Detail });
        }

        private async void SettingsCenterList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (settingsCenterListing || settingsCenterSwitching || !((SettingsCenterList.SelectedItem as ListBoxItem)?.Tag is SettingsCenterEntry entry) || entry.Same(settingsCenterCurrent)) return;
            try { await OpenSettingsCenterEntryAsync(entry); }
            catch (Exception ex) { LandingPageExtension.logger?.Error(ex, "Unable to open a dashboard settings section."); }
        }

        private void SettingsCenterOverlay_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource != SettingsCenterOverlay) return;
            e.Handled = true;
            SettingsCenterClose_Click(sender, e);
        }

        private void SettingsCenterSearch_TextChanged(object sender, TextChangedEventArgs e) { if (settingsCenterOpen) RebuildSettingsCenterList(); }

        private async void SettingsCenterClose_Click(object sender, RoutedEventArgs e)
        {
            try { await CloseSettingsCenterAsync(); }
            catch (Exception ex) { LandingPageExtension.logger?.Error(ex, "Unable to close the dashboard settings window."); }
        }

        private void SettingsCenterNav_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Escape || CreatePagePopup.IsOpen) return;
            e.Handled = true;
            SettingsCenterClose_Click(sender, e);
        }

        private async void SettingsCenterExtension_Click(object sender, RoutedEventArgs e)
        {
            try { await CloseSettingsCenterAsync(); (DataContext as StartPageViewModel)?.OpenSettingsCommand.Execute(null); }
            catch (Exception ex) { LandingPageExtension.logger?.Error(ex, "Unable to open the extension settings."); }
        }

        private void AllSettings_Click(object sender, RoutedEventArgs e) => ShowSettingsCenter();
    }
}
