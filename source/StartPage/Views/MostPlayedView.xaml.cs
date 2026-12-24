using LandingPage.Models;
using LandingPage.ViewModels;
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
using PlayniteCommon.UI;
using System.Windows.Threading;

namespace LandingPage.Views
{
    /// <summary>
    /// Interaktionslogik für MostPlayedView.xaml
    /// </summary>
    public partial class MostPlayedView : UserControl
    {
        public MostPlayedView()
        {
            InitializeComponent();
            Loaded += (sender, args) => { Observe(); ownerWindow = Application.Current?.MainWindow; if (ownerWindow != null) ownerWindow.Deactivated += Owner_Deactivated; };
            Unloaded += (sender, args) =>
            {
                if (ownerWindow != null) ownerWindow.Deactivated -= Owner_Deactivated;
                ownerWindow = null; StopObserving(); ClosePopup(); LandingPageExtension.Instance?.ClearFeaturedHoveredGame(this);
            };
            IsVisibleChanged += (sender, args) => { if (!IsVisible) ClosePopup(); };
            DataContextChanged += (sender, args) => { StopObserving(); Observe(); };
            // The popup stays open while the pointer is over it (to scroll long details).
            DetailsPopup.PointerEntered += (sender, args) => hideTimer?.Stop();
            DetailsPopup.PointerLeft += (sender, args) => RequestHide();
        }

        // ---- Cover sizes. Step 25.19: the cover row fits every game into the widget, as before (up to the maximum cover width),
        // unless the look has a fixed cover width; the grid and wide cards use the card width, like shelves.
        public static readonly DependencyProperty CoverWidthProperty = DependencyProperty.Register(nameof(CoverWidth), typeof(double), typeof(MostPlayedView), new PropertyMetadata(140d));
        public double CoverWidth { get => (double)GetValue(CoverWidthProperty); private set => SetValue(CoverWidthProperty, value); }
        public static readonly DependencyProperty CoverHeightProperty = DependencyProperty.Register(nameof(CoverHeight), typeof(double), typeof(MostPlayedView), new PropertyMetadata(195d));
        public double CoverHeight { get => (double)GetValue(CoverHeightProperty); private set => SetValue(CoverHeightProperty, value); }
        public static readonly DependencyProperty CoverRadiusProperty = DependencyProperty.Register(nameof(CoverRadius), typeof(double), typeof(MostPlayedView), new PropertyMetadata(10d));
        public double CoverRadius { get => (double)GetValue(CoverRadiusProperty); private set => SetValue(CoverRadiusProperty, value); }

        private const double SmallestCover = 20;
        // Height of everything but the covers (headings, spacing, info below), measured in the last pass.
        private double otherHeight;

        protected override Size MeasureOverride(Size constraint)
        {
            ApplySizes(constraint);
            var size = base.MeasureOverride(constraint);
            var content = UiHelper.FindVisualChildren<ItemsPresenter>(GameGroups).FirstOrDefault();
            if (FitsWidget && content != null && content.DesiredSize.Height > 0)
            {
                var other = Math.Max(0, content.DesiredSize.Height - CoverHeight);
                if (Math.Abs(other - otherHeight) > 0.5) { otherHeight = other; ApplySizes(constraint); }
            }
            // The banner stack: the room left for it, without the headings around it.
            if (content != null && Look?.Shelf?.DisplayStyle == ShelfDisplayStyle.CardStack && UiHelper.FindVisualChildren<Controls.CardStackPanel>(GameGroups).FirstOrDefault() is Controls.CardStackPanel stack)
            {
                var other = Math.Max(0, content.DesiredSize.Height - stack.DesiredSize.Height);
                if (Math.Abs(other - otherHeight) > 0.5) { otherHeight = other; ApplySizes(constraint); }
            }
            return size;
        }

        private bool FitsWidget => Look?.Shelf is ShelveProperties shelf && shelf.DisplayStyle == ShelfDisplayStyle.CoverRow && !shelf.UseCustomCoverWidth;

        private void ApplySizes(Size available)
        {
            var shelf = Look?.Shelf; var settings = (DataContext as LandingPage.ViewModels.GameActivity.MostPlayedViewModel)?.Settings?.Settings;
            if (shelf == null || settings == null) return;
            var row = shelf.DisplayStyle == ShelfDisplayStyle.CoverRow; var wide = shelf.DisplayStyle == ShelfDisplayStyle.WideCards;
            var ratio = shelf.UseCustomAspectRatio ? shelf.CoverAspectRatio : row ? settings.CoverAspectRatio : 1 / 1.4;
            if (!(ratio > 0) || double.IsInfinity(ratio)) ratio = 1 / 1.4;
            double width, height;
            var stacked = shelf.DisplayStyle == ShelfDisplayStyle.CardStack;
            if (wide) { width = shelf.CardWidth * 1.6; height = shelf.CardWidth * 0.9; }
            // The most a banner stack may take; it works out its own size.
            else if (stacked) { width = Math.Max(SmallestCover, available.Width); height = Math.Max(SmallestCover, available.Height - otherHeight); }
            else
            {
                width = !row ? shelf.CardWidth : shelf.UseCustomCoverWidth ? shelf.CoverWidth : FittedWidth(available, shelf.GameSpacing, ratio, settings.MaxCoverWidth);
                height = width / ratio;
            }
            if (width != CoverWidth && !(Math.Abs(width - CoverWidth) <= 0.1)) CoverWidth = width;
            if (height != CoverHeight && !(Math.Abs(height - CoverHeight) <= 0.1)) CoverHeight = height;
            CoverRadius = row ? shelf.CoverCornerRadius : shelf.CardCornerRadius;

            // Headings never make a fitted timeframe wider than its games.
            var games = GameTotal;
            foreach (var group in GameGroups.Items.OfType<GameGroup>())
                if (GameGroups.ItemContainerGenerator.ContainerFromItem(group) is FrameworkElement container)
                    container.MaxWidth = FitsWidget && games > 0 && !double.IsInfinity(available.Width) ? available.Width / games * group.Games.Count : double.PositiveInfinity;
            var bars = settings.HideScrollbarInShelves ? ScrollBarVisibility.Hidden : ScrollBarVisibility.Auto;
            var sideways = wide || stacked || row && shelf.UseCustomCoverWidth;
            ScrollViewer.SetHorizontalScrollBarVisibility(GameGroups, sideways ? bars : ScrollBarVisibility.Disabled);
            ScrollViewer.SetVerticalScrollBarVisibility(GameGroups, sideways || FitsWidget ? ScrollBarVisibility.Hidden : bars);
        }

        private int GameTotal => GameGroups.Items.OfType<GameGroup>().Sum(group => group.Games.Count);

        private double FittedWidth(Size available, double spacing, double ratio, double maximum)
        {
            var width = maximum > 0 ? maximum : 140; var games = GameTotal;
            if (games > 0 && !double.IsInfinity(available.Width)) width = Math.Min(width, available.Width / games - 2 * spacing);
            if (!double.IsInfinity(available.Height)) width = Math.Min(width, (available.Height - otherHeight) * ratio);
            return Math.Max(SmallestCover, width);
        }

        private void Part_SizeChanged(object sender, SizeChangedEventArgs e) { if (e.HeightChanged) InvalidateMeasure(); }

        // The wheel moves the whole widget: the lists inside it do not scroll on their own.
        private void GameGroups_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            var viewer = UiHelper.FindVisualChildren<ScrollViewer>(GameGroups).FirstOrDefault();
            if (viewer == null || FitsWidget || Controls.CardStackPanel.TakesWheelAt(e.OriginalSource as DependencyObject)) return;
            if (viewer.ComputedHorizontalScrollBarVisibility == Visibility.Visible || viewer.ScrollableWidth > 0) viewer.ScrollToHorizontalOffset(viewer.HorizontalOffset - e.Delta);
            else if (viewer.ScrollableHeight > 0) viewer.ScrollToVerticalOffset(viewer.VerticalOffset - e.Delta);
            else return;
            e.Handled = true;
        }

        // ---- What the sizes depend on
        private System.ComponentModel.INotifyPropertyChanged observedModel, observedSettings, observedLook, observedShelf;
        private System.Collections.Specialized.INotifyCollectionChanged observedGroups;
        private readonly List<GameGroup> observedGames = new List<GameGroup>();

        private void Observe()
        {
            StopObserving();
            if (!(DataContext is LandingPage.ViewModels.GameActivity.MostPlayedViewModel model)) return;
            observedModel = model; observedSettings = model.Settings?.Settings; observedLook = model.Look; observedShelf = model.Look?.Shelf; observedGroups = model.SpecialGames;
            observedModel.PropertyChanged += Model_PropertyChanged;
            if (observedSettings != null) observedSettings.PropertyChanged += Sizes_PropertyChanged;
            if (observedLook != null) observedLook.PropertyChanged += Look_PropertyChanged;
            if (observedShelf != null) observedShelf.PropertyChanged += Sizes_PropertyChanged;
            if (observedGroups != null) observedGroups.CollectionChanged += Groups_CollectionChanged;
            ObserveGames(); InvalidateMeasure();
        }

        private void StopObserving()
        {
            if (observedModel != null) observedModel.PropertyChanged -= Model_PropertyChanged;
            if (observedSettings != null) observedSettings.PropertyChanged -= Sizes_PropertyChanged;
            if (observedLook != null) observedLook.PropertyChanged -= Look_PropertyChanged;
            if (observedShelf != null) observedShelf.PropertyChanged -= Sizes_PropertyChanged;
            if (observedGroups != null) observedGroups.CollectionChanged -= Groups_CollectionChanged;
            foreach (var group in observedGames) group.Games.CollectionChanged -= Games_CollectionChanged;
            observedGames.Clear(); observedModel = observedSettings = observedLook = observedShelf = null; observedGroups = null;
        }

        private void ObserveGames()
        {
            foreach (var group in observedGames) group.Games.CollectionChanged -= Games_CollectionChanged;
            observedGames.Clear();
            foreach (var group in ((LandingPage.ViewModels.GameActivity.MostPlayedViewModel)observedModel).SpecialGames) { group.Games.CollectionChanged += Games_CollectionChanged; observedGames.Add(group); }
        }

        private void Groups_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e) { ObserveGames(); InvalidateMeasure(); }
        private void Games_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e) => InvalidateMeasure();
        private void Model_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e) { if (e.PropertyName == "Look") Observe(); }
        private void Look_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e) { if (e.PropertyName == "Shelf") Observe(); }
        private void Sizes_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(ShelveProperties.DisplayStyle): case nameof(ShelveProperties.UseCustomCoverWidth): case nameof(ShelveProperties.CoverWidth): case nameof(ShelveProperties.CardWidth):
                case nameof(ShelveProperties.UseCustomAspectRatio): case nameof(ShelveProperties.CoverAspectRatio): case nameof(ShelveProperties.GameSpacing):
                case nameof(ShelveProperties.CoverCornerRadius): case nameof(ShelveProperties.CardCornerRadius): case nameof(LandingPageSettings.MaxCoverWidth): case nameof(LandingPageSettings.HideScrollbarInShelves):
                    InvalidateMeasure(); break;
                case nameof(ShelveProperties.HoverShowDetails): case nameof(LandingPageSettings.ShowDetails): ClosePopup(); break;
            }
        }

        // ---- The game details popup, with the delays of its settings (as in the shelves widget)
        private DispatcherTimer showTimer, hideTimer;
        private Window ownerWindow;
        private void Owner_Deactivated(object sender, EventArgs e) => ClosePopup();

        private void ShowPopup(GameModel model, FrameworkElement target)
        {
            var shelf = Look?.Shelf;
            if (shelf?.HoverShowDetails != true || (DataContext as LandingPage.ViewModels.GameActivity.MostPlayedViewModel)?.Settings?.Settings?.ShowDetails != true
                || ReferenceEquals(model.Game, ShelveViewModel.DummyGame)) { ClosePopup(); return; }
            hideTimer?.Stop();
            DetailsPopup.Shelf = shelf; DetailsPopup.Settings = shelf.PopupOverride; DetailsPopup.PlacementTarget = target; DetailsPopup.DataContext = model;
            if (DetailsPopup.IsOpen) return;
            var delay = DetailsPopup.Effective.OpenDelayMs;
            if (delay <= 0) { DetailsPopup.IsOpen = true; return; }
            if (showTimer == null) { showTimer = new DispatcherTimer(); showTimer.Tick += (sender, args) => { showTimer.Stop(); DetailsPopup.IsOpen = true; }; }
            showTimer.Stop(); showTimer.Interval = TimeSpan.FromMilliseconds(delay); showTimer.Start();
        }

        // Moving to the next game in time keeps the popup open.
        private void RequestHide()
        {
            showTimer?.Stop();
            if (!DetailsPopup.IsOpen) return;
            if (hideTimer == null) { hideTimer = new DispatcherTimer(); hideTimer.Tick += (sender, args) => ClosePopup(); }
            hideTimer.Stop(); hideTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(1, DetailsPopup.Effective.CloseDelayMs)); hideTimer.Start();
        }

        private void ClosePopup() { showTimer?.Stop(); hideTimer?.Stop(); DetailsPopup.IsOpen = false; }

        private static DispatcherTimer dispatcherTimer = null;

        private static GameModel clickedModel = null;

        private void ListBoxItem_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (Controls.ShelfHover.FindCoverButton(e.OriginalSource as DependencyObject, sender as DependencyObject) != null) return;
            if (Controls.CardStackPanel.BlocksClick(sender as DependencyObject)) return;
            if (sender is ListBoxItem item && (!(e.OriginalSource is TextBlock) || Look?.Shelf.DisplayStyle != ShelfDisplayStyle.CoverRow))
            {
                var action = Look?.ClickAction ?? GameClickAction.OpenInLibrary;
                if (action == GameClickAction.Nothing) return;
                clickedAction = action;
                dispatcherTimer?.Stop();
                if (dispatcherTimer == null)
                {
                    dispatcherTimer = new DispatcherTimer(DispatcherPriority.Background, Application.Current.Dispatcher);
                    dispatcherTimer.Interval = TimeSpan.FromMilliseconds(250);
                    dispatcherTimer.Tick += DispatcherTimer_Tick;
                }
                dispatcherTimer.Start();

                if (item.DataContext is GameModel model)
                {
                    clickedModel = model;
                    //model.OpenCommand?.Execute(null);
                }
            }
        }

        private static GameClickAction clickedAction = GameClickAction.OpenInLibrary;
        // Step 25.2 second pass: click and double-click actions from the Most Played look settings.
        internal LandingPage.Models.GameActivity.MostPlayedLookSettings Look => (DataContext as LandingPage.ViewModels.GameActivity.MostPlayedViewModel)?.Look;

        // Static like its timer: an instance handler kept the first view of the session in memory.
        private static void DispatcherTimer_Tick(object sender, EventArgs e)
        {
            dispatcherTimer.Stop();
            var model = clickedModel; clickedModel = null;
            model?.Execute(clickedAction);
        }

        private void ListBoxItem_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (Controls.ShelfHover.FindCoverButton(e.OriginalSource as DependencyObject, sender as DependencyObject) != null) return;
            if (Controls.CardStackPanel.BlocksClick(sender as DependencyObject)) return;
            if (sender is ListBoxItem item)
            {
                if (item.DataContext is GameModel model)
                {
                    dispatcherTimer?.Stop();
                    if (model.Execute(Look?.DoubleClickAction ?? GameClickAction.Play)) e.Handled = true;
                }
            }
        }

        private void PlayButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button bt && bt.DataContext is GameModel game)
            {
                dispatcherTimer?.Stop();
                e.Handled = true;
                game.StartCommand?.Execute(null);
            }
        }

        private void InfoButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button bt && bt.DataContext is GameModel game)
            {
                dispatcherTimer?.Stop();
                e.Handled = true;
                game.OpenCommand?.Execute(null);
            }
        }

        private void StackPanel_MouseEnter(object sender, MouseEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is GameModel model)
            {
                if (model.Game != null && !string.IsNullOrWhiteSpace(model.Game.Name)) LandingPageExtension.Instance?.SetFeaturedHoveredGame(model.Game,element,this);
                ShowPopup(model, element);
                if (DataContext is LandingPageViewModel viewModel)
                {
                    viewModel.CurrentlyHoveredGame = model.Game;
                }
            }
        }

        private void StackPanel_MouseLeave(object sender, MouseEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is GameModel model)
            {
                LandingPageExtension.Instance?.SetFeaturedHoveredGame(null,element,this);
                RequestHide();
                if (DataContext is LandingPageViewModel viewModel)
                {
                    viewModel.CurrentlyHoveredGame = null;
                }
            }
        }
    }
}
