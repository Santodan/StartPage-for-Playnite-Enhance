﻿using System;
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
            Unloaded += (sender, args) => CloseShelfEditor();
            // The window can show the same editor again after its tabs were switched.
            Loaded += (sender, args) => ShowPage(CurrentPage);
            DataContextChanged += (sender, args) => ShowPage(CurrentPage);
        }

        // Timeframes and Display belong to this widget; the other pages are the shelf editor's.
        public string CurrentPage { get; private set; } = "TimeframesPage";

        public void ShowPage(string page)
        {
            TimeframesPage.Visibility = page == "TimeframesPage" ? Visibility.Visible : Visibility.Collapsed;
            DisplayPage.Visibility = page == "DisplayPage" ? Visibility.Visible : Visibility.Collapsed;
            CurrentPage = page;
            foreach (var child in PageButtons.Children)
                if (child is RadioButton button && button.Tag as string == page && button.IsChecked != true) button.IsChecked = true;
            PopupOffHint.Visibility = page == "PopupPage" && (DataContext as LandingPageSettingsViewModel)?.Settings?.ShowDetails == false ? Visibility.Visible : Visibility.Collapsed;
            if (page == "TimeframesPage" || page == "DisplayPage") CloseShelfEditor(); else OpenShelfEditor(page);
        }

        private void Page_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton button && button.Tag is string page && page != CurrentPage && ShelfEditorHost != null) ShowPage(page);
        }

        private LandingPage.Models.GameActivity.MostPlayedLookSettings Look => (DataContext as LandingPageSettingsViewModel)?.Settings?.MostPlayedLook;

        private void ResetDisplay_Click(object sender, RoutedEventArgs e) => Look?.ResetDisplay();

        // The shelf editor edits the Most Played shelf settings through a light shelf model without games.
        private LandingPage.ViewModels.ShelveViewModel shelfModel;

        private void OpenShelfEditor(string page)
        {
            var shelf = Look?.Shelf;
            if (shelf == null) { CloseShelfEditor(); return; }
            ShelfEditorHost.Visibility = Visibility.Visible;
            if (shelfModel != null && ReferenceEquals(shelfModel.ShelveProperties, shelf) && ShelfEditorHost.Content is ShelfEditorView open) { open.EmbeddedPage = page; return; }
            CloseShelfEditor();
            if (shelf.PopupOverride == null) shelf.PopupOverride = new LandingPage.Settings.ShelfPopupSettings();
            shelfModel = new LandingPage.ViewModels.ShelveViewModel(shelf, null, LandingPageExtension.Instance?.PlayniteApi, null, new System.Collections.ObjectModel.ObservableCollection<LandingPage.Models.GameModel>()) { EditorOnly = true };
            ShelfEditorHost.Content = new ShelfEditorView { EmbeddedPage = page, DataContext = shelfModel };
            ShelfEditorHost.Visibility = Visibility.Visible;
        }

        private void CloseShelfEditor()
        {
            ShelfEditorHost.Content = null; ShelfEditorHost.Visibility = Visibility.Collapsed;
            shelfModel?.OnViewClosed();
            shelfModel = null;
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
