using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using LandingPage.Models;
using LandingPage.Settings;
using Playnite.SDK.Models;

namespace LandingPage.Views
{
    public sealed class LauncherTile : GameListRow
    {
        public double Width { get; set; }
        public Thickness Gap { get; set; }
    }

    public partial class LauncherView : UserControl
    {
        private readonly bool railOnly, spotlightOnly;
        private readonly DispatcherTimer refresh = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(160) };
        private readonly DispatcherTimer artwork = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(160) };
        private readonly DispatcherTimer preview = new DispatcherTimer();
        private readonly DispatcherTimer hover = new DispatcherTimer();
        // The game of the shelf the pointer was on last; it stays until another game is pointed at or selected.
        private Game hovered;
        private string shownArtwork;
        private LandingPageExtension plugin;
        private Game current;
        private bool updating;
        private GridNodeView layerHost;
        private ViewModels.Layout.GridNodeViewModel layerGroup;
        private LauncherView returnRail;

        public static readonly DependencyProperty OptionsProperty = DependencyProperty.Register(nameof(Options),
            typeof(LauncherSettings), typeof(LauncherView), new PropertyMetadata(null, OptionsChanged));
        public LauncherSettings Options { get => (LauncherSettings)GetValue(OptionsProperty); set => SetValue(OptionsProperty, value); }

        public Func<IEnumerable<Game>> GamesSource { get; set; } = () => SharedLibrary.Current?.Games;
        public Game CurrentGame => current;
        internal bool IsGameText(DependencyObject source) => source is Visual visual && ((Hero.IsVisible && Hero.IsAncestorOf(visual)) || (Details.IsVisible && Details.IsAncestorOf(visual)));

        public LauncherView(string id)
        {
            InitializeComponent();
            railOnly = id == "LauncherRail";
            spotlightOnly = id == "LauncherSpotlight";
            SetBinding(OptionsProperty, new Binding("DataContext.GridNode.ViewProperties.LauncherSettings")
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(GridNodeView), 1),
                FallbackValue = new LauncherSettings()
            });
            SetBinding(IsEnabledProperty, new Binding("DataContext.EditModeEnabled")
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(GridNodeView), 1),
                Converter = new InvertEditMode(), FallbackValue = true
            });
            DashboardGameFilter.Watch(this, Rebuild);
            refresh.Tick += (s, e) => { refresh.Stop(); Rebuild(); };
            artwork.Tick += (s, e) => { artwork.Stop(); LoadArtwork(); };
            hover.Tick += (s, e) =>
            {
                hover.Stop();
                var game = plugin?.FeaturedHoveredGame;
                if (game == null || !FollowsHover || ShelfGame(game) == null) return;
                hovered = game;
                if (game.Id != current?.Id) Show(game);
            };
            preview.Tick += (s, e) =>
            {
                preview.Stop();
                if (!IsVisible || !IsEnabled || current == null || plugin?.RunningGames.Count > 0) return;
                var file = FeaturedGameView.TrailerFile(current, true);
                if (file == null) return;
                Trailer.Source = file;
                Trailer.Play();
            };
            Utils.PageLife.Watch(this, () => Attach(this, null), () => Detach(this, null));
            IsVisibleChanged += (s, e) => { if (!IsVisible) StopPreview(); else if (IsLoaded) ScheduleArtwork(); };
        }

        private sealed class InvertEditMode : IValueConverter
        {
            public object Convert(object value, Type type, object parameter, System.Globalization.CultureInfo culture) => !Equals(value, true);
            public object ConvertBack(object value, Type type, object parameter, System.Globalization.CultureInfo culture) => Binding.DoNothing;
        }

        private static void OptionsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            var view = (LauncherView)sender;
            if (args.OldValue is LauncherSettings old) old.PropertyChanged -= view.RefreshOptions;
            if (args.NewValue is LauncherSettings options)
            {
                if (view.IsLoaded)
                {
                    options.PropertyChanged += view.RefreshOptions;
                    view.QueueRefresh();
                }
            }
        }

        private void RefreshOptions(object sender, PropertyChangedEventArgs args)
        {
            QueueRefresh();
        }

        private void Attach(object sender, RoutedEventArgs args)
        {
            plugin = LandingPageExtension.Instance;
            DependencyObject ancestor = this;
            while (ancestor != null && !(ancestor is GridNodeView)) ancestor = VisualTreeHelper.GetParent(ancestor);
            layerHost = ancestor as GridNodeView;
            layerGroup = (layerHost?.DataContext as ViewModels.Layout.GridNodeViewModel)?.Parent;
            while (layerGroup != null && layerGroup.GridNode.BackgroundLayer == Models.Layout.BackgroundPanel.None)
                layerGroup = layerGroup.Parent;
            if (spotlightOnly && layerGroup != null) LayoutUpdated += UpdateLayerBounds;
            if (Options != null)
            {
                Options.PropertyChanged -= RefreshOptions;
                Options.PropertyChanged += RefreshOptions;
            }
            if (plugin != null) plugin.FeaturedSelectionChanged += SelectionChangedElsewhere;
            if (plugin != null && spotlightOnly)
            {
                plugin.FeaturedFallbackChanged += ShelvesChanged;
                plugin.FeaturedHoverChanged += HoverChangedElsewhere;
            }
            Controls.BackgroundMediaArtwork.GameRunningChanged += GameStateChanged;
            var games = plugin?.PlayniteApi?.Database?.Games;
            if (games != null)
            {
                games.ItemCollectionChanged += GamesChanged;
                games.ItemUpdated += GamesUpdated;
            }
            Rebuild();
        }

        private void Detach(object sender, RoutedEventArgs args)
        {
            LayoutUpdated -= UpdateLayerBounds;
            layerGroup = null;
            layerHost = null;
            returnRail = null;
            if (Options != null) Options.PropertyChanged -= RefreshOptions;
            if (plugin != null) plugin.FeaturedSelectionChanged -= SelectionChangedElsewhere;
            if (plugin != null && spotlightOnly)
            {
                plugin.FeaturedFallbackChanged -= ShelvesChanged;
                plugin.FeaturedHoverChanged -= HoverChangedElsewhere;
            }
            Controls.BackgroundMediaArtwork.GameRunningChanged -= GameStateChanged;
            var games = plugin?.PlayniteApi?.Database?.Games;
            if (games != null)
            {
                games.ItemCollectionChanged -= GamesChanged;
                games.ItemUpdated -= GamesUpdated;
            }
            refresh.Stop();
            artwork.Stop();
            hover.Stop();
            StopPreview();
            Backdrop.Source = Logo.Source = null;
            shownArtwork = null;
            plugin = null;
        }

        // Artwork fills the group. Keep the text and actions in the original
        // background slot even as the user resizes or hides the foreground.
        private void UpdateLayerBounds(object sender, EventArgs args)
        {
            if (layerGroup == null || layerHost == null) return;
            var grid = layerGroup.View;
            var inset = new Thickness(16, 8, 16, 8);
            if (Grid.GetRowSpan(layerHost) > 1 || Grid.GetColumnSpan(layerHost) > 1)
            {
                // A Full background has no space of its own, so its text uses the whole area.
                bool full = layerGroup.GridNode.BackgroundLayer == Models.Layout.BackgroundPanel.Full;
                bool first = layerGroup.GridNode.BackgroundLayer == Models.Layout.BackgroundPanel.First;
                if (full) { }
                else if (Grid.GetColumnSpan(layerHost) > 1 && grid.ColumnDefinitions.Count > 0)
                {
                    var column = grid.ColumnDefinitions[first ? 0 : grid.ColumnDefinitions.Count - 1];
                    if (first) inset.Right += Math.Max(0, grid.ActualWidth - column.ActualWidth);
                    else inset.Left += column.Offset;
                }
                else if (grid.RowDefinitions.Count > 0)
                {
                    var row = grid.RowDefinitions[first ? 0 : grid.RowDefinitions.Count - 1];
                    if (first) inset.Bottom += Math.Max(0, grid.ActualHeight - row.ActualHeight);
                    else inset.Top += row.Offset;
                }
                int z = Details.Visibility == Visibility.Visible ? 1 : -1;
                if (Panel.GetZIndex(layerHost) != z) Panel.SetZIndex(layerHost, z);
            }
            if (Hero.Margin != inset) Hero.Margin = inset;
        }

        private void GameStateChanged(object sender, EventArgs args)
        {
            if (Controls.BackgroundMediaArtwork.GameRunning) StopPreview();
            else ScheduleArtwork();
        }

        private void GamesChanged(object sender, Playnite.SDK.ItemCollectionChangedEventArgs<Game> args) => Dispatcher.BeginInvoke(new Action(QueueRefresh));
        private void GamesUpdated(object sender, Playnite.SDK.ItemUpdatedEventArgs<Game> args) { if (Utils.GameUpdates.ChangesLists(args) || Utils.GameUpdates.Contains(args, current)) Dispatcher.BeginInvoke(new Action(QueueRefresh)); }
        private void QueueRefresh()
        {
            refresh.Stop();
            if (IsLoaded) refresh.Start();
        }

        private void ShelvesChanged(object sender, EventArgs args)
        {
            if (Options?.FollowShelf == true) QueueRefresh();
        }

        // Step 25.16 (owner report: always the first game of the shelf): the text and the buttons follow the game pointed at,
        // unless game widgets should follow only the selected game.
        private bool FollowsHover => Options?.FollowShelf == true && GameFollowDefaults.Current.Mode != GameFollowMode.Selected;

        private void HoverChangedElsewhere(object sender, EventArgs args)
        {
            if (!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(new Action(() => HoverChangedElsewhere(sender, args))); return; }
            hover.Stop();
            // Keep the last game while the pointer moves from the shelf to the buttons.
            if (plugin?.FeaturedHoveredGame == null || !FollowsHover || Details.IsVisible) return;
            hover.Interval = TimeSpan.FromMilliseconds(Math.Max(1, GameFollowDefaults.Current.HoverDelayMs));
            hover.Start();
        }

        // This game when the shelf beside the spotlight has it.
        private Game ShelfGame(Game game)
        {
            var found = ShelfSelection(game);
            return found != null && found.Id == game?.Id ? found : null;
        }

        private Game ShelfSelection(Game requested)
        {
            if (Options?.FollowShelf != true || plugin?.shelvesViewModels == null) return requested;
            DependencyObject parent = this;
            while (parent != null && !(parent is GridNodeView)) parent = VisualTreeHelper.GetParent(parent);
            var group = ((parent as GridNodeView)?.DataContext as ViewModels.Layout.GridNodeViewModel)?.Parent;
            if (group == null) return requested;
            Game first = null;
            bool foundShelf = false;
            foreach (var child in group.AllNodes)
            {
                var props = child.GridNode.ViewProperties;
                if (props?.ViewId != "GameShelves" || !plugin.shelvesViewModels.TryGetValue(props.InstanceId, out var shelves)) continue;
                foundShelf = true;
                foreach (var shelf in shelves.ShelveViewModels)
                {
                    var games = shelf.CollectionViewSource?.View?.Cast<object>().OfType<GameModel>() ?? shelf.Games;
                    foreach (var model in games)
                    {
                        if (model.Game == ViewModels.ShelveViewModel.DummyGame || !DashboardGameFilter.Matches(model.Game, DashboardGameFilter.Ignores(this))) continue;
                        if (model.Game.Id == requested?.Id) return model.Game;
                        if (first == null) first = model.Game;
                    }
                }
            }
            return foundShelf ? first : requested;
        }

        private void SelectionChangedElsewhere(object sender, EventArgs args)
        {
            if (!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(new Action(() => SelectionChangedElsewhere(sender, args))); return; }
            var selected = plugin?.FeaturedSelectedGame;
            if (selected == null || selected.Id == current?.Id) return;
            if (spotlightOnly)
            {
                // A selection elsewhere that is not in this shelf leaves the shown game alone.
                var shown = ShelfGame(selected);
                if (shown == null && Options?.FollowShelf == true && current != null) return;
                hovered = null;
                Show(shown ?? ShelfSelection(selected));
            }
            else
            {
                var tile = Games.Items.OfType<LauncherTile>().FirstOrDefault(t => t.Game.Id == selected.Id);
                if (tile != null)
                {
                    Games.SelectedItem = tile;
                    Games.ScrollIntoView(tile);
                }
            }
        }

        private static Visibility Visible(bool show) => show ? Visibility.Visible : Visibility.Collapsed;

        private static Brush ColorBrush(string value, Brush fallback)
        {
            try { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(value)); }
            catch (Exception) { return fallback; }
        }

        public void Rebuild()
        {
            var options = Options; var turn = ++request;
            if (options == null) return;
            Resources["TileAccent"] = ColorBrush(options.Accent, Brushes.White);
            Resources["SpotlightText"] = ColorBrush(options.TextColor, Brushes.White);
            var grid = options.Layout == LauncherLayout.Grid;
            var left = options.Layout == LauncherLayout.Left;
            var hero = !railOnly && (!grid || spotlightOnly);
            Filters.Visibility = Visible(!spotlightOnly && options.ShowFilters);
            Games.Visibility = Visible(!spotlightOnly);
            Hero.Visibility = Visible(hero);
            Shade.Opacity = options.Shade;
            Shade.Visibility = Scrim.Visibility = Visible(!railOnly && options.ShowBackdrop);
            Title.FontSize = options.TitleSize;
            if (spotlightOnly)
            {
                var library = plugin?.PlayniteApi?.Database?.Games;
                Game next = null;
                foreach (var candidate in new[] { FollowsHover ? hovered : null, plugin?.FeaturedSelectedGame, current })
                {
                    if (candidate == null || next != null) continue;
                    next = library != null ? library.Get(candidate.Id) : candidate;
                    if (next != null && Options.FollowShelf) next = ShelfGame(next);
                }
                Show(next ?? ShelfSelection(null));
                return;
            }
            Games.ItemsPanel = (ItemsPanelTemplate)Resources[grid ? "Gallery" : left ? "Down" : "Across"];
            DockPanel.SetDock(Games, left ? Dock.Left : options.Layout == LauncherLayout.Bottom ? Dock.Bottom : Dock.Top);
            Games.SetValue(ScrollViewerHelper.UseHorizontalScrollingProperty, !left && !grid);
            ScrollViewer.SetHorizontalScrollBarVisibility(Games, left || grid ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Hidden);
            ScrollViewer.SetVerticalScrollBarVisibility(Games, left || grid ? ScrollBarVisibility.Hidden : ScrollBarVisibility.Disabled);
            var query = options.ShowFilters ? Search.Text.Trim() : "";
            var ignore = DashboardGameFilter.Ignores(this); var filter = options.Filter; var sort = options.Sort; var limit = DashboardGameFilter.CountOr(options.GameLimit);
            var games = SharedLibrary.AsList(GamesSource?.Invoke());
            // Step 26.2: a large library is searched and sorted on a worker; the tiles that are there stay until then.
            if (games.Count <= SharedLibrary.SmallLibrary) { Fill(Pick(games, query, ignore, filter, sort, limit), options); return; }
            Task.Run(() => Pick(games, query, ignore, filter, sort, limit)).ContinueWith(task => Dispatcher.BeginInvoke(new Action(() =>
            {
                if (task.Status != TaskStatus.RanToCompletion) { LandingPageExtension.logger?.Warn(task.Exception, "Launcher: the games could not be sorted."); return; }
                if (turn == request && IsLoaded && ReferenceEquals(options, Options)) Fill(task.Result, options);
            })), TaskScheduler.Default);
        }
        private int request;

        // Runs on a worker: no controls in here.
        private static List<Game> Pick(IEnumerable<Game> games, string query, bool ignore, LibraryListFilter filter, LibraryListSort sort, int limit)
        {
            games = games.Where(g => DashboardGameFilter.Matches(g, ignore) && !g.Hidden && (query.Length == 0 || g.Name?.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0));
            switch (filter)
            {
                case LibraryListFilter.Favorites: games = games.Where(g => g.Favorite); break;
                case LibraryListFilter.Installed: games = games.Where(g => g.IsInstalled); break;
                case LibraryListFilter.NotInstalled: games = games.Where(g => !g.IsInstalled); break;
            }
            return GameLibraryListView.Sorted(games, sort).Take(limit).ToList();
        }

        private void Fill(List<Game> games, LauncherSettings options)
        {
            var tiles = games.Select(g => new LauncherTile
            {
                Game = g, Text = g.Name, IconPath = CoverPath, IconSize = options.TileSize,
                Width = options.TileSize, Height = options.TileSize * (options.Portrait ? 1.45 : 1),
                Gap = new Thickness(options.Spacing)
            }).ToList();
            Count.Text = tiles.Count + (tiles.Count == 1 ? " game" : " games");
            var id = current?.Id ?? plugin?.FeaturedSelectedGame?.Id;
            var hadFocus = Games.IsKeyboardFocusWithin;
            updating = true;
            try
            {
                Games.ItemsSource = tiles;
                Games.SelectedItem = tiles.FirstOrDefault(t => t.Game.Id == id) ?? tiles.FirstOrDefault();
            }
            finally { updating = false; }
            if (Games.SelectedItem != null)
            {
                Games.ScrollIntoView(Games.SelectedItem);
                if (hadFocus)
                {
                    Games.UpdateLayout();
                    (Games.ItemContainerGenerator.ContainerFromItem(Games.SelectedItem) as ListBoxItem)?.Focus();
                }
            }
            Show((Games.SelectedItem as LauncherTile)?.Game);
            if (IsVisible && (!DashboardGameFilter.Matches(plugin?.FeaturedSelectedGame, DashboardGameFilter.Ignores(this)) || Search.Text.Length > 0 || hadFocus || railOnly)) Publish();
        }

        private string Resolve(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            return Path.IsPathRooted(path) ? path : plugin?.PlayniteApi?.Database?.GetFullFilePath(path);
        }
        private string CoverPath(Game game) => Resolve(game.CoverImage ?? game.Icon ?? game.BackgroundImage);

        private void SearchChanged(object sender, TextChangedEventArgs args) => QueueRefresh();

        private void HoverGame(object sender, MouseEventArgs args)
        {
            if (Options?.SelectOnHover == true && sender is ListBoxItem item && item.IsMouseOver) item.IsSelected = true;
        }
        private void FocusGame(object sender, KeyboardFocusChangedEventArgs args) => ((ListBoxItem)sender).IsSelected = true;
        private void SelectionChangedInList(object sender, SelectionChangedEventArgs args)
        {
            if (updating || !(Games.SelectedItem is LauncherTile tile)) return;
            Show(tile.Game);
            Publish();
            if (Games.IsKeyboardFocusWithin) AlignTile(tile);
        }
        internal bool MoveTile(ListBoxItem item, FocusNavigationDirection direction)
        {
            var vertical = Options.Layout == LauncherLayout.Left;
            if (Options.Layout == LauncherLayout.Grid) return false;
            if (vertical && direction != FocusNavigationDirection.Up && direction != FocusNavigationDirection.Down) return false;
            if (!vertical && direction != FocusNavigationDirection.Left && direction != FocusNavigationDirection.Right) return false;
            var step = direction == FocusNavigationDirection.Left || direction == FocusNavigationDirection.Up ? -1 : 1;
            var index = Games.ItemContainerGenerator.IndexFromContainer(item) + step;
            if (index < 0 || index >= Games.Items.Count) return false;
            Games.ScrollIntoView(Games.Items[index]);
            Games.UpdateLayout();
            return Games.ItemContainerGenerator.ContainerFromIndex(index) is ListBoxItem next && next.Focus();
        }

        private void AlignTile(LauncherTile tile)
        {
            if (!Options.CenterSelection || Options.Layout == LauncherLayout.Grid) return;
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (!IsVisible || Games.SelectedItem != tile || !Games.IsKeyboardFocusWithin) return;
                if (!(Games.ItemContainerGenerator.ContainerFromItem(tile) is ListBoxItem item)) return;
                for (DependencyObject node = item; node != null && node != Games; node = VisualTreeHelper.GetParent(node))
                {
                    if (!(node is ScrollViewer scroll)) continue;
                    var point = item.TranslatePoint(new Point(item.ActualWidth / 2, item.ActualHeight / 2), scroll);
                    if (Options.Layout == LauncherLayout.Left)
                        scroll.ScrollToVerticalOffset(scroll.VerticalOffset + point.Y - scroll.ViewportHeight / 2);
                    else scroll.ScrollToHorizontalOffset(scroll.HorizontalOffset + point.X - scroll.ViewportWidth / 2);
                    break;
                }
            }), DispatcherPriority.Loaded);
        }

        private void Publish()
        {
            if (current != null && plugin?.FeaturedSelectedGame?.Id != current.Id) plugin?.ShowGameOnDashboard(current);
        }

        private void Show(Game game)
        {
            if (!DashboardGameFilter.Matches(game, DashboardGameFilter.Ignores(this))) game = null;
            current = game;
            StopPreview();
            Empty.Visibility = Visible(game == null);
            Empty.Text = spotlightOnly ? "Select a game" : "No matching games";
            Hero.IsEnabled = game != null;
            Title.Text = game?.Name ?? "";
            Title.Visibility = Visibility.Visible;
            Logo.Visibility = Visibility.Collapsed;
            Metadata.Text = game == null ? "" : string.Join("    /    ", new[]
            {
                game.Source?.Name, game.Platforms?.FirstOrDefault()?.Name, game.ReleaseDate?.Year.ToString(),
                game.Playtime > 0 ? Math.Round(game.Playtime / 3600d, 1) + " h played" : "Unplayed",
                game.Favorite ? "Favorite" : null
            }.Where(v => !string.IsNullOrEmpty(v)));
            Metadata.Visibility = Visible(Options.ShowMetadata && game != null);
            Description.Visibility = Visible(Options.ShowDescription && game != null);
            Description.Text = game == null || !Options.ShowDescription || Hero.Visibility != Visibility.Visible ? "" : PlainDescription(game, 280);
            Actions.Visibility = Visible(Options.ShowActions && game != null);
            Play.Content = game?.IsInstalled == true ? "Play" : "Install";
            Play.IsEnabled = game != null && !game.IsLaunching;
            if (game == null)
            {
                Details.Visibility = Visibility.Collapsed;
                BrowseSurface.Visibility = Visibility.Visible;
                Backdrop.Source = null; shownArtwork = null;
            }
            else if (Details.IsVisible) UpdateDetails();
            ScheduleArtwork();
        }

        private static string PlainDescription(Game game, int length)
        {
            try { return string.Join(" ", FeaturedDescription.Parse(game.Description ?? "", length, false).Select(p => p.Text)); }
            catch (System.Text.RegularExpressions.RegexMatchTimeoutException) { return ""; }
        }

        private void ScheduleArtwork()
        {
            artwork.Stop();
            if (!railOnly && IsVisible && current != null) artwork.Start();
        }

        private async void LoadArtwork()
        {
            if (current == null || !IsVisible || Options == null || Details.IsVisible) return;
            var game = current;
            try
            {
                // Pictures are read on a worker thread; the old one stays until the new one is ready.
                var path = Options.ShowBackdrop ? Resolve(game.BackgroundImage ?? game.CoverImage) : null;
                var picture = Uri.TryCreate(path, UriKind.Absolute, out var uri) ? Converters.DashboardBackgroundCache.LoadAsync(uri) : null;
                var showLogo = Options.ShowLogo;
                var logoFile = showLogo ? FeaturedGameView.ExtraMetadataFile(game, "Logo.png") : null;
                var logo = logoFile == null ? null : await Task.Run(() => FeaturedGameView.LoadLocalImage(logoFile));
                var backdrop = picture == null ? null : await picture as ImageSource;
                if (plugin == null || current != game || !IsVisible || Options == null || Details.IsVisible) return;
                var changed = backdrop == null || path != shownArtwork || Backdrop.Source == null;
                shownArtwork = backdrop == null ? null : path;
                if (changed) Backdrop.Source = backdrop;
                if (changed && backdrop != null && SystemParameters.ClientAreaAnimation)
                    Backdrop.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)));
                Logo.Source = logo;
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex, "Launcher artwork unavailable."); return; }
            Logo.Visibility = Visible(Logo.Source != null);
            Title.Visibility = Visible(Logo.Source == null);
            if (Options.PreviewTrailer && !Details.IsVisible && !Controls.BackgroundMediaArtwork.GameRunning)
            {
                preview.Interval = TimeSpan.FromMilliseconds(Options.TrailerDelay);
                preview.Start();
            }
        }

        private void EndTrailer(object sender, RoutedEventArgs args) => StopPreview();
        private void StopPreview()
        {
            preview.Stop();
            if (Trailer.Source != null) { Trailer.Close(); Trailer.Source = null; }
        }

        private void DoubleClickGame(object sender, MouseButtonEventArgs args)
        {
            if (ItemsControl.ContainerFromElement(Games, args.OriginalSource as DependencyObject) is ListBoxItem) OpenDetails();
        }
        private void PlayClick(object sender, RoutedEventArgs args)
        {
            if (current == null || current.IsLaunching || !IsEnabled) return;
            StopPreview();
            GameLibraryListView.Run(current, GameClickAction.Play);
        }
        private void LibraryClick(object sender, RoutedEventArgs args) => GameLibraryListView.Run(current, GameClickAction.OpenInLibrary);
        private void DetailsClick(object sender, RoutedEventArgs args) => OpenDetails();
        private void UpdateDetails() => FullDescription.Text = Metadata.Text + Environment.NewLine + Environment.NewLine + PlainDescription(current, 12000);
        internal void OpenDetails()
        {
            if (current == null || !IsEnabled) return;
            if (railOnly && layerGroup != null)
            {
                var spotlight = layerGroup.AllNodes.Select(n => n.GridNode.ViewProperties?.view).OfType<LauncherView>()
                    .FirstOrDefault(v => v.spotlightOnly && v.IsVisible && v.layerHost != null
                        && (Grid.GetRowSpan(v.layerHost) > 1 || Grid.GetColumnSpan(v.layerHost) > 1));
                if (spotlight != null)
                {
                    spotlight.Show(current);
                    spotlight.returnRail = this;
                    spotlight.OpenDetails();
                    return;
                }
            }
            StopPreview();
            UpdateDetails();
            BrowseSurface.Visibility = Visibility.Collapsed;
            DetailActions.Visibility = Visible(Options.ShowActions || railOnly);
            Details.Visibility = Visibility.Visible;
            UpdateLayerBounds(this, EventArgs.Empty);
            DetailsScroll.ScrollToTop();
            Back.Focus();
        }
        private void BackClick(object sender, RoutedEventArgs args) => CloseDetails();
        internal bool CloseDetails()
        {
            if (!Details.IsVisible) return false;
            Details.Visibility = Visibility.Collapsed;
            BrowseSurface.Visibility = Visibility.Visible;
            BrowseSurface.UpdateLayout();
            UpdateLayerBounds(this, EventArgs.Empty);
            var list = returnRail?.Games ?? Games;
            returnRail = null;
            if (list.SelectedItem != null && list.ItemContainerGenerator.ContainerFromItem(list.SelectedItem) is ListBoxItem tile) tile.Focus();
            else Play.Focus();
            ScheduleArtwork();
            return true;
        }
    }
}
