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
            Unloaded += (sender,args) => LandingPageExtension.Instance?.ClearFeaturedHoveredGame(this);
        }

        static readonly Random rng = new Random();

        public void UserControl_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateWidth(sender, e);
        }

        private void UpdateWidth(object sender, SizeChangedEventArgs e)
        {
            if (e.HeightChanged || e.WidthChanged)
            {
                _ = Dispatcher.BeginInvoke(new Action(() =>
                {
                    var newWidth = ActualWidth;
                    var listBoxes = GameGroups.ItemContainerGenerator.Items;
                    var items = listBoxes.Select(item => GameGroups.ItemContainerGenerator.ContainerFromItem(item));
                    var presenters = items.OfType<ListBoxItem>().ToList();
                    var lists = presenters.Select(ele => UiHelper.FindVisualChildren<ListBox>(ele, "GroupList").FirstOrDefault()).ToList();
                    foreach (var listBox in lists)
                    {
                        if (listBox == null) continue;
                        var itemCount = listBox.ItemsSource?.Cast<object>().Count() ?? 0;
                        if (listBox.IsVisible && itemCount > 0)
                        {
                            FrameworkElement container = null;
                            for (int i = 0; i < itemCount; ++i)
                            {
                                if (listBox.ItemContainerGenerator.ContainerFromIndex(i) is FrameworkElement element)
                                {
                                    container = element;
                                    break;
                                }
                            }
                            // Not generated yet or not hosted in a dashboard panel: try again on the next size change.
                            if (container == null) continue;
                            var desiredWidth = listBox.DesiredSize.Width;
                            var itemWidth = container.ActualWidth + container.Margin.Left + container.Margin.Right;
                            var scrollViewer = UiHelper.FindVisualChildren<ScrollViewer>(listBox).FirstOrDefault();
                            // itemWidth = desiredWidth / itemCount;
                            int gameCount = lists.Sum(lb => lb?.Items.Count ?? 0);
                            var availableWidth = newWidth / gameCount;
                            FrameworkElement panel = VisualTreeHelper.GetParent(this) as FrameworkElement;
                            while (panel != null && !(panel is GridNodeView))
                            {
                                panel = VisualTreeHelper.GetParent(panel) as FrameworkElement;
                            }
                            if (panel == null) continue;
                            var spacing = (DataContext as LandingPage.ViewModels.GameActivity.MostPlayedViewModel)?.Look?.GameSpacing ?? 7;
                            availableWidth = (panel.ActualWidth - 2 * spacing * gameCount) / gameCount;
                            var newListWidth = availableWidth;

                            for(int i = 0; i < presenters.Count(); ++i)
                            {
                                var presenter = presenters[i];
                                presenter.MaxWidth = panel.ActualWidth / gameCount * (lists[i]?.Items.Count ?? 0);
                            }

                            foreach (var gameItem in listBox.Items.OfType<object>().Select(item => listBox.ItemContainerGenerator.ContainerFromItem(item)).OfType<FrameworkElement>())
                            {
                                double newHeight = newListWidth / LandingPageExtension.Instance.Settings.CoverAspectRatio;
                                if (newHeight != gameItem.MaxHeight)
                                {
                                    gameItem.MaxHeight = newHeight;
                                }
                            }
                        }
                        
                    }
                }), DispatcherPriority.Background);
            }
        }

        private void Description_Closed(object sender, EventArgs e)
        {
            if (rng.NextDouble() <= 0.25)
            {
                GC.Collect();
            }
        }

        private static DispatcherTimer dispatcherTimer = null;

        private static GameModel clickedModel = null;

        private void ListBoxItem_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (Controls.ShelfHover.FindCoverButton(e.OriginalSource as DependencyObject, sender as DependencyObject) != null) return;
            if (sender is ListBoxItem item && !(e.OriginalSource is TextBlock))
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

        private void DispatcherTimer_Tick(object sender, EventArgs e)
        {
            dispatcherTimer.Stop();
            clickedModel?.Execute(clickedAction);
        }

        private void ListBoxItem_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (Controls.ShelfHover.FindCoverButton(e.OriginalSource as DependencyObject, sender as DependencyObject) != null) return;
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
                if (DataContext is LandingPageViewModel viewModel)
                {
                    viewModel.CurrentlyHoveredGame = null;
                }
            }
        }
    }
}
