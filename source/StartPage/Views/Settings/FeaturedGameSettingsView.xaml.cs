using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using LandingPage.Settings;
using Playnite.SDK;

namespace LandingPage.Views.Settings
{
    public partial class FeaturedGameSettingsView : UserControl, Controls.ISearchableSettingsPages
    {
        // Step 25.3: the editor reopens on the last page used.
        internal static string LastPage = "GamePage";
        public FeaturedGameSettingsView()
        {
            InitializeComponent();
            UpdateSectionAppearancePicker();
            ShowPage(LastPage);
        }

        private void UpdateSectionAppearancePicker()
        {
            var choices = new System.Windows.Data.CompositeCollection { new { Name = "Shared appearance" } };
            var sections = new System.Windows.Data.CollectionContainer();
            System.Windows.Data.BindingOperations.SetBinding(sections, System.Windows.Data.CollectionContainer.CollectionProperty,
                new System.Windows.Data.Binding("DataContext.SectionLayouts") { Source = this });
            choices.Add(sections);
            SectionAppearancePicker.ItemsSource = choices;
            SectionAppearancePicker.SelectedIndex = 0;
        }

        private void SectionAppearancePicker_SelectionChanged(object sender, SelectionChangedEventArgs args)
        {
            if (SharedSectionStyle == null || IndividualSectionStyle == null || !ReferenceEquals(sender, args.Source)) return;
            var shared = SectionAppearancePicker.SelectedIndex <= 0;
            SharedSectionStyle.Visibility = shared ? Visibility.Visible : Visibility.Collapsed;
            IndividualSectionStyle.Visibility = shared ? Visibility.Collapsed : Visibility.Visible;
        }
        public string CurrentPage { get; private set; }
        System.Collections.Generic.IEnumerable<FrameworkElement> Controls.ISearchableSettingsPages.SearchPages => Pages.Children.OfType<FrameworkElement>();
        public void ShowPage(string page)
        {
            if (Pages.Children.OfType<FrameworkElement>().All(item => (item.Tag as string) != page)) page = "GamePage";
            CurrentPage = page; LastPage = page;
            foreach (FrameworkElement item in Pages.Children) item.Visibility = (item.Tag as string) == page ? Visibility.Visible : Visibility.Collapsed;
            foreach (var tab in new[] { GameTab, ContentTab, TextTab, ArtworkTab, SectionsTab, ScrollingTab })
                if ((tab.Tag as string) == page && tab.IsChecked != true) tab.IsChecked = true;
        }
        private void Page_Checked(object sender, RoutedEventArgs args)
        {
            if (sender is RadioButton button && button.Tag is string page && page != CurrentPage && Pages != null) ShowPage(page);
        }
        private void BeginSectionEditing_Click(object sender, RoutedEventArgs args)
        {
            if (!(DataContext is FeaturedGameSettings settings) || !settings.UseCustomSectionLayout) return;
            DependencyObject parent = this;
            while (parent != null && !(parent is StartPageView)) parent = System.Windows.Media.VisualTreeHelper.GetParent(parent);
            if (parent is StartPageView page) page.BeginFeaturedSectionEditing(settings);
            else settings.EditSectionLayout = true;
            args.Handled = true;
        }
        private void ResetSectionLayout_Click(object sender, RoutedEventArgs args) { (DataContext as FeaturedGameSettings)?.ResetSectionLayout(); }
        private sealed class GameChoice : GenericItemOption { public Guid GameId { get; set; } }
        private void ChooseGame_Click(object sender, RoutedEventArgs e)
        {
            if (!(DataContext is FeaturedGameSettings settings)) return;
            var api = LandingPageExtension.Instance.PlayniteApi;
            Func<string,List<GenericItemOption>> search = text => api.Database.Games
                .Where(game => string.IsNullOrWhiteSpace(text) || (game.Name ?? string.Empty).IndexOf(text,StringComparison.CurrentCultureIgnoreCase) >= 0)
                .OrderBy(game => game.Name).Take(100).Select(game => (GenericItemOption)new GameChoice
                { GameId = game.Id, Name = game.Name, Description = game.IsInstalled ? "Installed" : "Not installed" }).ToList();
            var selected = api.Dialogs.ChooseItemWithSearch(search(string.Empty),search,"Choose featured game","Search your library");
            if (selected is GameChoice choice)
            { settings.PinnedGameId = choice.GameId; settings.PinnedGameName = choice.Name; settings.Source = FeaturedGameSource.Pinned; }
        }
    }
}
