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

namespace LandingPage.Views.Settings
{
    /// <summary>
    /// Interaktionslogik für MostPlayedSettingsView.xaml
    /// </summary>
    public partial class MostPlayedSettingsView : UserControl
    {
        public MostPlayedSettingsView()
        {
            InitializeComponent();
            Unloaded += (sender, args) => CloseHoverEditor();
            DataContextChanged += (sender, args) => { if (CurrentPage == "HoverPage") OpenHoverEditor(); else CloseHoverEditor(); };
        }

        // Step 25.2 second pass: Timeframes, Look and Hover pages.
        public string CurrentPage { get; private set; } = "TimeframesPage";

        public void ShowPage(string page)
        {
            foreach (var name in new[] { "TimeframesPage", "LookPage", "HoverPage" })
                if (FindName(name) is FrameworkElement element) element.Visibility = name == page ? Visibility.Visible : Visibility.Collapsed;
            foreach (var child in PageButtons.Children)
                if (child is RadioButton button && button.Tag as string == page && button.IsChecked != true) button.IsChecked = true;
            CurrentPage = page;
            if (page == "HoverPage") OpenHoverEditor(); else CloseHoverEditor();
        }

        private void Page_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton button && button.Tag is string page && page != CurrentPage && PageButtons != null) ShowPage(page);
        }

        private LandingPage.Models.GameActivity.MostPlayedLookSettings Look => (DataContext as LandingPageSettingsViewModel)?.Settings?.MostPlayedLook;

        private void ResetLook_Click(object sender, RoutedEventArgs e) => Look?.ResetLook();

        // The shelf editor's Hover page edits the Most Played hover options through a light shelf model without games.
        private LandingPage.ViewModels.ShelveViewModel hoverModel;

        private void OpenHoverEditor()
        {
            var look = Look;
            if (look == null) { CloseHoverEditor(); return; }
            if (hoverModel != null && ReferenceEquals(hoverModel.ShelveProperties, look.Hover)) return;
            CloseHoverEditor();
            hoverModel = new LandingPage.ViewModels.ShelveViewModel(look.Hover, null, LandingPageExtension.Instance?.PlayniteApi, null, new System.Collections.ObjectModel.ObservableCollection<LandingPage.Models.GameModel>());
            HoverEditorHost.Content = new ShelfEditorView { HoverOnly = true, DataContext = hoverModel };
        }

        private void CloseHoverEditor()
        {
            HoverEditorHost.Content = null;
            hoverModel?.OnViewClosed();
            hoverModel = null;
        }

        // Step 25.2: explicit add/remove/move for timeframe rows.
        private System.Collections.ObjectModel.ObservableCollection<LandingPage.Models.GameActivity.MostPlayedOptions> Rows
            => (DataContext as LandingPageSettingsViewModel)?.Settings?.MostPlayedOptions;

        private void AddTimeframe_Click(object sender, RoutedEventArgs e)
        {
            var rows = Rows; if (rows == null) return;
            var used = new HashSet<LandingPage.Models.GameActivity.Timeframe>(rows.Where(row => row != null).Select(row => row.Timeframe));
            var next = new[] { LandingPage.Models.GameActivity.Timeframe.Last14Days, LandingPage.Models.GameActivity.Timeframe.ThisMonth,
                LandingPage.Models.GameActivity.Timeframe.Last3Month, LandingPage.Models.GameActivity.Timeframe.ThisYear, LandingPage.Models.GameActivity.Timeframe.AllTime }
                .FirstOrDefault(timeframe => !used.Contains(timeframe));
            rows.Add(new LandingPage.Models.GameActivity.MostPlayedOptions { Timeframe = next == LandingPage.Models.GameActivity.Timeframe.None ? LandingPage.Models.GameActivity.Timeframe.Last7Days : next });
        }

        private void RemoveTimeframe_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is LandingPage.Models.GameActivity.MostPlayedOptions row) Rows?.Remove(row);
        }

        private void MoveTimeframeUp_Click(object sender, RoutedEventArgs e) => Move(sender, -1);
        private void MoveTimeframeDown_Click(object sender, RoutedEventArgs e) => Move(sender, 1);

        private void Move(object sender, int delta)
        {
            var rows = Rows;
            if (rows == null || !((sender as FrameworkElement)?.DataContext is LandingPage.Models.GameActivity.MostPlayedOptions row)) return;
            var index = rows.IndexOf(row); var target = index + delta;
            if (index >= 0 && target >= 0 && target < rows.Count) rows.Move(index, target);
        }
    }
}
