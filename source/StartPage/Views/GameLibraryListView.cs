using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LandingPage.Models;
using LandingPage.Settings;
using Playnite.SDK.Models;

namespace LandingPage.Views
{
    // One line of the Game library list: a section heading or a game.
    public class GameListRow
    {
        public bool IsHeader { get; set; }
        public Game Game { get; set; }
        public string Text { get; set; }
        public string Detail { get; set; }
        public double Height { get; set; }
        public double TextSize { get; set; }
        public double IconSize { get; set; }
        public double TextOpacity { get; set; } = 1;
        public Visibility HeaderVisibility => IsHeader ? Visibility.Visible : Visibility.Collapsed;
        public Visibility GameVisibility => IsHeader ? Visibility.Collapsed : Visibility.Visible;
        public Visibility IconVisibility { get; set; } = Visibility.Visible;
        internal Func<Game, string> IconPath;
        private ImageSource icon; private bool iconLoaded;
        // Loaded when the row is first shown (the list is virtualized), decoded at the size drawn.
        public ImageSource Icon
        {
            get
            {
                if (iconLoaded || IsHeader || Game == null || IconVisibility != Visibility.Visible) return icon;
                iconLoaded = true;
                try
                {
                    var path = IconPath?.Invoke(Game);
                    if (string.IsNullOrEmpty(path)) return null;
                    var image = new BitmapImage();
                    image.BeginInit(); image.CacheOption = BitmapCacheOption.OnLoad; image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                    image.DecodePixelWidth = (int)Math.Ceiling(IconSize * 2); image.UriSource = new Uri(path, UriKind.RelativeOrAbsolute); image.EndInit();
                    if (image.CanFreeze) image.Freeze();
                    icon = image;
                }
                catch (Exception) { icon = null; }
                return icon;
            }
        }
    }

    // Step 25.13 (launcher dashboards): Game library list widget, a searchable list of the library like the left column of
    // the Steam, Xbox or GOG Galaxy library: Favorites and Recent sections, then every game (optionally grouped), with
    // icons. A click shows the game on the dashboard (game widgets that follow the selection show it); a double-click plays.
    // The list is virtualized, so large libraries stay fast; it follows library changes and the dashboard selection.
    public sealed class GameLibraryListView : UserControl
    {
        public static readonly DependencyProperty SettingsProperty = DependencyProperty.Register(nameof(Settings), typeof(GameLibraryListSettings), typeof(GameLibraryListView),
            new PropertyMetadata(null, (s, e) => ((GameLibraryListView)s).SettingsReplaced()));
        public GameLibraryListSettings Settings { get => (GameLibraryListSettings)GetValue(SettingsProperty); set => SetValue(SettingsProperty, value); }

        // Test hooks: the games and their icon files.
        public Func<IEnumerable<Game>> GamesSource { get; set; } = () => LandingPageExtension.Instance?.PlayniteApi?.Database?.Games?.ToList() ?? new List<Game>();
        public Func<Game, string> IconPath { get; set; } = game =>
        {
            if (string.IsNullOrEmpty(game?.Icon)) return null;
            if (game.Icon.StartsWith("http", StringComparison.OrdinalIgnoreCase) || System.IO.Path.IsPathRooted(game.Icon)) return game.Icon;
            return LandingPageExtension.Instance?.PlayniteApi?.Database?.GetFullFilePath(game.Icon);
        };
        // Test hook: what a click or double-click does (default: the action itself).
        public Action<Game, GameClickAction> RunAction { get; set; } = Run;

        private readonly ObservableCollection<GameListRow> rows = new ObservableCollection<GameListRow>();
        public IReadOnlyList<GameListRow> Rows => rows;
        public TextBox SearchBox { get; }
        public ListBox List { get; }
        private readonly TextBlock searchHint;
        private readonly Grid searchHost;
        private readonly DispatcherTimer rebuildTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        private GameLibraryListSettings observed;
        private bool syncing, subscribed;

        public GameLibraryListView()
        {
            DashboardGameFilter.Watch(this, Rebuild);
            SetResourceReference(ForegroundProperty, "TextBrush");
            Settings = new GameLibraryListSettings();
            SetBinding(SettingsProperty, new Binding("DataContext.GridNode.ViewProperties.GameLibraryListSettings") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(GridNodeView), 1) });
            SearchBox = new TextBox { Margin = new Thickness(0, 0, 0, 6), VerticalContentAlignment = VerticalAlignment.Center, MinHeight = 28 };
            AutomationProperties.SetName(SearchBox, "Search games");
            searchHint = new TextBlock { Text = "Search", Opacity = .5, Margin = new Thickness(8, 0, 0, 6), VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
            searchHint.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            searchHost = new Grid(); searchHost.Children.Add(SearchBox); searchHost.Children.Add(searchHint);
            DockPanel.SetDock(searchHost, Dock.Top);
            SearchBox.TextChanged += (s, e) => { searchHint.Visibility = string.IsNullOrEmpty(SearchBox.Text) ? Visibility.Visible : Visibility.Collapsed; rebuildTimer.Stop(); rebuildTimer.Start(); };
            SearchBox.PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape && SearchBox.Text.Length > 0) { SearchBox.Text = string.Empty; e.Handled = true; } };

            List = new ListBox { ItemsSource = rows, Background = Brushes.Transparent, BorderThickness = new Thickness(0), HorizontalContentAlignment = HorizontalAlignment.Stretch };
            AutomationProperties.SetName(List, "Games");
            ScrollViewer.SetHorizontalScrollBarVisibility(List, ScrollBarVisibility.Disabled);
            ScrollViewer.SetCanContentScroll(List, true);
            VirtualizingPanel.SetIsVirtualizing(List, true);
            VirtualizingPanel.SetVirtualizationMode(List, VirtualizationMode.Recycling);
            List.ItemTemplate = (DataTemplate)XamlReader.Parse(
                "<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>" +
                "<Grid MinHeight='{Binding Height}' Background='Transparent'>" +
                "<TextBlock Text='{Binding Text}' FontWeight='SemiBold' Opacity='.7' FontSize='{Binding TextSize}' Visibility='{Binding HeaderVisibility}' VerticalAlignment='Bottom' Margin='2,8,0,2' TextTrimming='CharacterEllipsis'/>" +
                "<DockPanel Visibility='{Binding GameVisibility}' Opacity='{Binding TextOpacity}'>" +
                "<Image DockPanel.Dock='Left' Width='{Binding IconSize}' Height='{Binding IconSize}' Source='{Binding Icon}' Visibility='{Binding IconVisibility}' Margin='2,0,8,0' VerticalAlignment='Center' RenderOptions.BitmapScalingMode='HighQuality'/>" +
                "<TextBlock DockPanel.Dock='Right' Text='{Binding Detail}' Opacity='.6' Margin='6,0,4,0' VerticalAlignment='Center' FontSize='{Binding TextSize}'/>" +
                "<TextBlock Text='{Binding Text}' TextTrimming='CharacterEllipsis' VerticalAlignment='Center' FontSize='{Binding TextSize}'/>" +
                "</DockPanel></Grid></DataTemplate>");
            List.SelectionChanged += List_SelectionChanged;
            List.PreviewMouseLeftButtonUp += List_MouseUp;
            List.MouseDoubleClick += List_DoubleClick;
            List.PreviewKeyDown += (s, e) => { if (e.Key == Key.Enter && (List.SelectedItem as GameListRow)?.Game is Game game) { RunAction(game, Settings?.DoubleClickAction ?? GameClickAction.Play); e.Handled = true; } };

            var root = new DockPanel(); root.Children.Add(searchHost); root.Children.Add(List);
            Content = root;
            rebuildTimer.Tick += (s, e) => { rebuildTimer.Stop(); Rebuild(); };
            Loaded += (s, e) => { ApplyContainerStyle(); Subscribe(true); Rebuild(); };
            Unloaded += (s, e) => { Subscribe(false); rebuildTimer.Stop(); };
        }

        // Headings are not selectable; game rows fill the width.
        private void ApplyContainerStyle()
        {
            if (List.ItemContainerStyle != null) return;
            var style = new Style(typeof(ListBoxItem), TryFindResource(typeof(ListBoxItem)) as Style);
            style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Stretch));
            var header = new DataTrigger { Binding = new Binding(nameof(GameListRow.IsHeader)), Value = true };
            header.Setters.Add(new Setter(UIElement.IsEnabledProperty, false));
            header.Setters.Add(new Setter(UIElement.FocusableProperty, false));
            style.Triggers.Add(header);
            List.ItemContainerStyle = style;
        }

        private void SettingsReplaced()
        {
            if (observed != null) observed.PropertyChanged -= SettingChanged;
            observed = Settings;
            if (observed != null && IsLoaded) observed.PropertyChanged += SettingChanged;
            if (IsLoaded) Rebuild();
        }
        private void SettingChanged(object sender, PropertyChangedEventArgs e) { rebuildTimer.Stop(); rebuildTimer.Start(); }

        private void Subscribe(bool on)
        {
            var plugin = LandingPageExtension.Instance;
            var games = plugin?.PlayniteApi?.Database?.Games;
            if (on == subscribed) return;
            subscribed = on;
            if (on)
            {
                if (observed != null) { observed.PropertyChanged -= SettingChanged; observed.PropertyChanged += SettingChanged; }
                if (games != null) { games.ItemCollectionChanged += GamesChanged; games.ItemUpdated += GamesUpdated; }
                if (plugin != null) plugin.FeaturedSelectionChanged += SelectionChanged;
            }
            else
            {
                if (observed != null) observed.PropertyChanged -= SettingChanged;
                if (games != null) { games.ItemCollectionChanged -= GamesChanged; games.ItemUpdated -= GamesUpdated; }
                if (plugin != null) plugin.FeaturedSelectionChanged -= SelectionChanged;
            }
        }
        private void GamesChanged(object sender, Playnite.SDK.ItemCollectionChangedEventArgs<Game> e) => Dispatcher.BeginInvoke(new Action(() => { rebuildTimer.Stop(); rebuildTimer.Start(); }));
        private void GamesUpdated(object sender, Playnite.SDK.ItemUpdatedEventArgs<Game> e) { if (Utils.GameUpdates.ChangesLists(e)) Dispatcher.BeginInvoke(new Action(() => { rebuildTimer.Stop(); rebuildTimer.Start(); })); }
        private void SelectionChanged(object sender, EventArgs e) => Dispatcher.BeginInvoke(new Action(() => MarkSelected(LandingPageExtension.Instance?.FeaturedSelectedGame)));

        // Shows the game chosen elsewhere (a shelf, Playnite's library) as selected, without running the click action.
        public void MarkSelected(Game game)
        {
            if (game == null || (List.SelectedItem as GameListRow)?.Game?.Id == game.Id) return;
            var row = rows.FirstOrDefault(item => item.Game?.Id == game.Id);
            syncing = true;
            try { List.SelectedItem = row; if (row != null && !List.IsKeyboardFocusWithin) List.ScrollIntoView(row); }
            finally { syncing = false; }
        }

        public void Rebuild()
        {
            var options = Settings ?? new GameLibraryListSettings();
            searchHost.Visibility = options.ShowSearch ? Visibility.Visible : Visibility.Collapsed;
            var query = options.ShowSearch ? (SearchBox.Text ?? string.Empty).Trim() : string.Empty;
            IEnumerable<Game> games;
            try { games = (GamesSource?.Invoke() ?? Enumerable.Empty<Game>()).Where(game => game != null).ToList(); }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Game library list: could not read the library."); games = new List<Game>(); }
            games = games.Where(game => DashboardGameFilter.Matches(game, DashboardGameFilter.Ignores(this)) && (options.IncludeHidden || !game.Hidden));
            switch (options.Filter)
            {
                case LibraryListFilter.Installed: games = games.Where(game => game.IsInstalled); break;
                case LibraryListFilter.NotInstalled: games = games.Where(game => !game.IsInstalled); break;
                case LibraryListFilter.Favorites: games = games.Where(game => game.Favorite); break;
            }
            if (query.Length > 0) games = games.Where(game => game.Name?.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0);
            var limited = DashboardGameFilter.Limit > 0;
            if (limited) games = Sorted(games, options.Sort).Take(DashboardGameFilter.Limit);
            var all = games.ToList();
            var list = new List<GameListRow>();
            void Header(string text, int count) => list.Add(new GameListRow { IsHeader = true, Text = options.ShowCounts ? text + " (" + count + ")" : text, Height = options.RowHeight, TextSize = Math.Max(9, options.TextSize - 1) });
            void Add(IEnumerable<Game> section) { foreach (var game in section) list.Add(Row(game, options)); }
            if (query.Length > 0)
            {
                var found = Sorted(all, options.Sort).ToList();
                Header("Results", found.Count); Add(found);
            }
            else
            {
                var favorites = options.ShowFavorites && options.Filter != LibraryListFilter.Favorites ? Sorted(all.Where(game => game.Favorite), options.Sort).ToList() : new List<Game>();
                if (favorites.Count > 0) { Header("Favorites", favorites.Count); Add(favorites); }
                // Each game gets one row when a dashboard count is requested.
                if (limited) all = all.Except(favorites).ToList();
                var recent = options.RecentCount > 0 ? all.Where(game => game.LastActivity != null).OrderByDescending(game => game.LastActivity).Take(options.RecentCount).ToList() : new List<Game>();
                if (recent.Count > 0) { Header("Recent", recent.Count); Add(recent); }
                if (limited) all = all.Except(recent).ToList();
                if (options.Grouping == LibraryListGrouping.None)
                {
                    if ((!limited || all.Count > 0) && (favorites.Count > 0 || recent.Count > 0 || options.ShowCounts)) Header(options.Filter == LibraryListFilter.Installed ? "Installed" : options.Filter == LibraryListFilter.Favorites ? "Favorites" : "All games", all.Count);
                    Add(Sorted(all, options.Sort));
                }
                else
                    foreach (var group in all.GroupBy(game => GroupName(game, options.Grouping)).OrderBy(group => group.Key == "#" ? "" : group.Key, StringComparer.CurrentCultureIgnoreCase))
                    {
                        Header(group.Key, group.Count()); Add(Sorted(group, options.Sort));
                    }
            }
            var selected = (List.SelectedItem as GameListRow)?.Game?.Id ?? LandingPageExtension.Instance?.FeaturedSelectedGame?.Id;
            syncing = true;
            try
            {
                rows.Clear();
                foreach (var row in list) rows.Add(row);
                List.SelectedItem = selected == null ? null : rows.FirstOrDefault(row => row.Game?.Id == selected);
            }
            finally { syncing = false; }
        }

        private GameListRow Row(Game game, GameLibraryListSettings options) => new GameListRow
        {
            Game = game, Text = game.Name ?? string.Empty, Height = options.RowHeight, TextSize = options.TextSize, IconSize = options.IconSize, IconPath = IconPath,
            IconVisibility = options.ShowIcons ? Visibility.Visible : Visibility.Collapsed,
            TextOpacity = options.DimNotInstalled && !game.IsInstalled ? .55 : 1,
            Detail = options.ShowPlaytime && game.Playtime > 0 ? Playtime(game.Playtime) : string.Empty
        };

        private static string Playtime(ulong seconds) => seconds >= 3600 ? Math.Round(seconds / 3600d, seconds >= 36000 ? 0 : 1) + " h" : Math.Max(1, (int)(seconds / 60)) + " min";

        internal static IEnumerable<Game> Sorted(IEnumerable<Game> games, LibraryListSort sort)
        {
            switch (sort)
            {
                case LibraryListSort.LastPlayed: return games.OrderByDescending(game => game.LastActivity ?? DateTime.MinValue).ThenBy(game => game.SortingName ?? game.Name, StringComparer.CurrentCultureIgnoreCase);
                case LibraryListSort.Playtime: return games.OrderByDescending(game => game.Playtime).ThenBy(game => game.SortingName ?? game.Name, StringComparer.CurrentCultureIgnoreCase);
                case LibraryListSort.DateAdded: return games.OrderByDescending(game => game.Added ?? DateTime.MinValue);
                default: return games.OrderBy(game => string.IsNullOrEmpty(game.SortingName) ? game.Name : game.SortingName, StringComparer.CurrentCultureIgnoreCase);
            }
        }

        private static string GroupName(Game game, LibraryListGrouping grouping)
        {
            try
            {
                switch (grouping)
                {
                    case LibraryListGrouping.FirstLetter:
                        var name = string.IsNullOrEmpty(game.SortingName) ? game.Name : game.SortingName;
                        var first = string.IsNullOrEmpty(name) ? '#' : char.ToUpperInvariant(name[0]);
                        return char.IsLetter(first) ? first.ToString() : "#";
                    case LibraryListGrouping.Source: return game.Source?.Name ?? "Playnite";
                    case LibraryListGrouping.Platform: return game.Platforms?.FirstOrDefault()?.Name ?? "Other";
                    case LibraryListGrouping.Installation: return game.IsInstalled ? "Installed" : "Not installed";
                }
            }
            catch (Exception) { }
            return "Other";
        }

        private void List_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (syncing || !((List.SelectedItem as GameListRow)?.Game is Game game)) return;
            // Selecting with the mouse or the arrow keys shows the game; Play and Open in library wait for a click.
            if ((Settings?.ClickAction ?? GameClickAction.ShowOnDashboard) == GameClickAction.ShowOnDashboard) RunAction(game, GameClickAction.ShowOnDashboard);
        }

        private void List_MouseUp(object sender, MouseButtonEventArgs e)
        {
            var action = Settings?.ClickAction ?? GameClickAction.ShowOnDashboard;
            if (action == GameClickAction.ShowOnDashboard || action == GameClickAction.Nothing) return;
            if (ItemsControl.ContainerFromElement(List, e.OriginalSource as DependencyObject) is ListBoxItem item && (item.DataContext as GameListRow)?.Game is Game game)
                RunAction(game, action);
        }

        private void List_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (ItemsControl.ContainerFromElement(List, e.OriginalSource as DependencyObject) is ListBoxItem item && (item.DataContext as GameListRow)?.Game is Game game)
            {
                RunAction(game, Settings?.DoubleClickAction ?? GameClickAction.Play);
                e.Handled = true;
            }
        }

        internal static void Run(Game game, GameClickAction action)
        {
            var plugin = LandingPageExtension.Instance; var api = plugin?.PlayniteApi;
            if (game == null || plugin == null) return;
            try
            {
                switch (action)
                {
                    case GameClickAction.ShowOnDashboard: plugin.ShowGameOnDashboard(game); break;
                    case GameClickAction.OpenInLibrary: api.MainView.SwitchToLibraryView(); api.MainView.SelectGame(game.Id); break;
                    case GameClickAction.Play: if (game.IsInstalled) Utils.GameLaunchCoordinator.StartFromStartPage(game, "Game library list"); else api.InstallGame(game.Id); break;
                }
            }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Game library list: the click action failed."); }
        }
    }
}
