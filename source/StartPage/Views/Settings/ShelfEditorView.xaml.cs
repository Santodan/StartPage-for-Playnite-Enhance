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
        }

        private void StopObservingShelf()
        {
            if (observedShelf != null) observedShelf.PropertyChanged -= ShelfChanged;
            observedShelf = null;
        }

        private void ShelfChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Models.ShelveProperties.HoverRespectWindowsAnimations)) UpdateAnimationsNotice();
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

        public void ShowPage(string page)
        {
            if (!(FindName(page) is FrameworkElement target)) page = "GamesPage";
            foreach (var name in new[] { "GamesPage", "FiltersPage", "RulesPage", "LookPage", "HoverPage" })
                if (FindName(name) is FrameworkElement element) element.Visibility = name == page ? Visibility.Visible : Visibility.Collapsed;
            foreach (var child in PageButtons.Children)
                if (child is RadioButton button && button.Tag as string == page && button.IsChecked != true) button.IsChecked = true;
            CurrentPage = lastPage = page;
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
        private void HoverToAllShelves_Click(object sender, RoutedEventArgs e)
        {
            if (!(DataContext is ShelveViewModel model) || model.ParentViewModel == null) return;
            var copied = 0;
            foreach (var other in model.ParentViewModel.ShelveViewModels.ToList())
            {
                if (ReferenceEquals(other, model) || other?.ShelveProperties == null) continue;
                Models.ShelveProperties.CopyHover(model.ShelveProperties, other.ShelveProperties); ++copied;
            }
            if (sender is Button button) button.ToolTip = copied == 1 ? "Copied to 1 other shelf." : $"Copied to {copied} other shelves.";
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
