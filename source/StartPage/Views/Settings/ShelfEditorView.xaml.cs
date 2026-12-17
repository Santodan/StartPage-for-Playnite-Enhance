using LandingPage.ViewModels;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace LandingPage.Views.Settings
{
    // Step 25.2: tabbed shelf editor (Games, Filters, Rules, Look, Hover). The last page used is reopened
    // for the next shelf until Playnite restarts.
    public partial class ShelfEditorView : UserControl
    {
        private static string lastPage = "GamesPage";

        public ShelfEditorView()
        {
            InitializeComponent();
            GamesTab.IsChecked = true;
            Loaded += (sender, args) => { ShowPage(lastPage); ObserveShelf(); };
            Unloaded += (sender, args) => StopObservingShelf();
            DataContextChanged += (sender, args) => { if (IsLoaded) ObserveShelf(); };
        }

        // Same check the hover controller uses; replaceable in tests.
        internal static System.Func<bool> WindowsAnimationsEnabled = () => SystemParameters.ClientAreaAnimation;
        private Models.ShelveProperties observedShelf;

        private void ObserveShelf()
        {
            StopObservingShelf();
            observedShelf = (DataContext as ShelveViewModel)?.ShelveProperties;
            if (observedShelf != null) observedShelf.PropertyChanged += ShelfChanged;
            UpdateAnimationsNotice();
            RefreshInfoOrder();
        }

        private void StopObservingShelf()
        {
            if (observedShelf != null) observedShelf.PropertyChanged -= ShelfChanged;
            observedShelf = null;
        }

        private void ShelfChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Models.ShelveProperties.HoverRespectWindowsAnimations)) UpdateAnimationsNotice();
            if (e.PropertyName == nameof(Models.ShelveProperties.InfoOrder)) RefreshInfoOrder();
        }

        public void UpdateAnimationsNotice()
        {
            var shelf = (DataContext as ShelveViewModel)?.ShelveProperties;
            AnimationsOffNotice.Visibility = shelf != null && shelf.HoverRespectWindowsAnimations && !WindowsAnimationsEnabled() ? Visibility.Visible : Visibility.Collapsed;
        }

        private void PlayAnimationsAnyway_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is ShelveViewModel model) model.ShelveProperties.HoverRespectWindowsAnimations = false;
            UpdateAnimationsNotice();
        }

        public string CurrentPage { get; private set; } = "GamesPage";

        // Step 25.2 second pass: only the Hover tab, without the shelf actions and tabs (used by the Most Played editor,
        // whose hover options live in a ShelveProperties). Set before the editor is shown.
        private bool hoverOnly;
        public bool HoverOnly
        {
            get => hoverOnly;
            set
            {
                hoverOnly = value;
                var hidden = value ? Visibility.Collapsed : Visibility.Visible;
                ShelfActions.Visibility = PageTabs.Visibility = HoverToAllShelvesButton.Visibility = HoverScopeBox.Visibility = HoverCopyStatus.Visibility = HoverDetailsBox.Visibility = hidden;
                if (value) ShowPage("HoverPage");
            }
        }

        public void ShowPage(string page)
        {
            if (HoverOnly) page = "HoverPage";
            if (!(FindName(page) is FrameworkElement target)) page = "GamesPage";
            foreach (var name in new[] { "GamesPage", "FiltersPage", "RulesPage", "LookPage", "HoverPage" })
                if (FindName(name) is FrameworkElement element) element.Visibility = name == page ? Visibility.Visible : Visibility.Collapsed;
            foreach (var child in PageButtons.Children)
                if (child is RadioButton button && button.Tag as string == page && button.IsChecked != true) button.IsChecked = true;
            CurrentPage = page;
            if (!HoverOnly) lastPage = page;
        }

        private void Page_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton button && button.Tag is string page && page != CurrentPage) ShowPage(page);
        }

        private void ResetShelfHover_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is ShelveViewModel model) model.ShelveProperties.ResetHoverAppearance();
        }

        private void CustomizeHover_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is ShelveViewModel model) model.ShelveProperties.CustomizeHoverEffect();
        }

        // Copies every hover option (properties named Hover*) to the widget's other shelves.
        private void HoverToAllShelves_Click(object sender, RoutedEventArgs e) => CopyToShelves(HoverScopeBox, HoverCopyStatus, Models.ShelveProperties.CopyHover);

        // Step 25.11 (owner report: nothing seemed to happen with one shelf in the widget): copies to the chosen shelves (this
        // widget, this dashboard page or every page) and says how many, next to the button.
        private void CopyToShelves(ComboBox scopeBox, TextBlock status, System.Action<Models.ShelveProperties, Models.ShelveProperties> copy)
        {
            if (!(DataContext is ShelveViewModel model) || model.ShelveProperties == null) return;
            var scope = (scopeBox?.SelectedItem as ComboBoxItem)?.Tag is Models.ShelfCopyScope chosen ? chosen : Models.ShelfCopyScope.ThisPage;
            var targets = Models.ShelveProperties.CopyTargets(LandingPageExtension.Instance?.Settings, model.ParentViewModel?.Shelves, model.ShelveProperties, scope);
            foreach (var target in targets) copy(model.ShelveProperties, target);
            if (status != null) status.Text = targets.Count == 0 ? "There is no other shelf there." : targets.Count == 1 ? "Copied to 1 other shelf." : $"Copied to {targets.Count} other shelves.";
        }

        // Step 25.2 second pass: copies the Look tab (and clicks and the empty-shelf choice) to the widget's other shelves.
        private void LookToAllShelves_Click(object sender, RoutedEventArgs e) => CopyToShelves(LookScopeBox, LookCopyStatus, Models.ShelveProperties.CopyLook);

        private void ResetLook_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is ShelveViewModel model) Models.ShelveProperties.CopyLook(new Models.ShelveProperties(), model.ShelveProperties);
        }

        // Step 25.2 follow-up: achievement progress text presets and reset.
        private void AchievementPreset_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is ShelveViewModel model && (sender as FrameworkElement)?.Tag is string template) model.ShelveProperties.AchievementTextTemplate = template;
        }

        private void ResetAchievement_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is ShelveViewModel model) model.ShelveProperties.ResetAchievementLook();
        }

        // Step 25.2 follow-up: info line order list with move buttons, and reset of the info layout.
        private static readonly System.Collections.Generic.Dictionary<string, string> infoNames = new System.Collections.Generic.Dictionary<string, string>
        {
            ["Playtime"] = "Playtime", ["LastPlayed"] = "Last played", ["PlayCount"] = "Play count", ["DateAdded"] = "Date added", ["ReleaseYear"] = "Release year",
            ["CompletionStatus"] = "Completion status", ["UserScore"] = "User score", ["CriticScore"] = "Critic score", ["CommunityScore"] = "Community score",
            ["Genres"] = "Genres", ["Developers"] = "Developers", ["Publishers"] = "Publishers", ["Source"] = "Source/library", ["Platforms"] = "Platforms",
            ["Favorite"] = "Favorite", ["Installation"] = "Installation status", ["Achievements"] = "Achievement progress"
        };

        internal sealed class InfoEntry { public string Key { get; set; } public string Name { get; set; } public override string ToString() => Name; }

        public void RefreshInfoOrder()
        {
            var shelf = (DataContext as ShelveViewModel)?.ShelveProperties;
            var selected = (InfoOrderList.SelectedItem as InfoEntry)?.Key;
            var entries = shelf == null ? null : Models.ShelveProperties.NormalizeInfoOrder(shelf.InfoOrder)
                .Select(key => new InfoEntry { Key = key, Name = infoNames.TryGetValue(key, out var name) ? name : key }).ToList();
            InfoOrderList.ItemsSource = entries;
            if (selected != null && entries != null) InfoOrderList.SelectedItem = entries.FirstOrDefault(entry => entry.Key == selected);
        }

        private void MoveInfo(int delta)
        {
            if (DataContext is ShelveViewModel model && InfoOrderList.SelectedItem is InfoEntry entry) model.ShelveProperties.MoveInfoItem(entry.Key, delta);
        }

        private void InfoUp_Click(object sender, RoutedEventArgs e) => MoveInfo(-1);
        private void InfoDown_Click(object sender, RoutedEventArgs e) => MoveInfo(1);

        private void ResetInfoLayout_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is ShelveViewModel model) model.ShelveProperties.ResetInfoLayout();
        }

        private void Filter_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            var remove = e.Key == Key.Delete && Keyboard.Modifiers == ModifierKeys.Control;
            if (e.Key != Key.Enter && !remove) return;
            if (sender is ComboBox box)
            {
                // Consume Enter even when ambiguous so the floating settings panel cannot submit it.
                ShelveView.ApplyTypedFilter(box, remove);
                e.Handled = true;
            }
        }
    }
}
