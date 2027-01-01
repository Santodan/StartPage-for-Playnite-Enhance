using LandingPage.Models;
using LandingPage.ViewModels;
using PlayniteCommon.UI;
using System;
using System.Collections.Generic;
using System.ComponentModel;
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
using System.Windows.Threading;

namespace LandingPage.Views
{
    /// <summary>
    /// Interaktionslogik für ShelveView.xaml
    /// </summary>
    public partial class ShelveView : UserControl
    {
        public ShelveView()
        {
            InitializeComponent();
            Utils.PageLife.Watch(this, () => ObserveShelf(),
                () => { CloseShelfSettings(); StopObservingShelf(); });
            DataContextChanged += (sender, args) => { StopObservingShelf(); if (IsLoaded) ObserveShelf(); };
        }

        private ShelveProperties observedShelf;

        private void CloseShelfSettings()
        {
            if (Template?.FindName("ShelveDockPanel", this) is DockPanel dock
                && dock.Tag is System.Windows.Controls.Primitives.ToggleButton toggle)
                toggle.SetCurrentValue(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty, false);
            if (Template?.FindName("SettingsPopup", this) is System.Windows.Controls.Primitives.Popup popup)
                popup.SetCurrentValue(System.Windows.Controls.Primitives.Popup.IsOpenProperty, false);
        }

        private Window settingsOwner;

        private void ShelfSettings_Opened(object sender, EventArgs e)
        {
            ShelfSettings_Closed(sender, e);
            if (Template?.FindName("ShelfEditorHost", this) is ContentControl host && host.Content == null) host.Content = new Settings.ShelfEditorView();
            settingsOwner = Window.GetWindow(this);
            settingsOwner?.AddHandler(Mouse.PreviewMouseDownEvent,
                new MouseButtonEventHandler(SettingsOwner_PreviewMouseDown), true);
        }

        private void ShelfSettings_Closed(object sender, EventArgs e)
        {
            settingsOwner?.RemoveHandler(Mouse.PreviewMouseDownEvent,
                new MouseButtonEventHandler(SettingsOwner_PreviewMouseDown));
            settingsOwner = null;
        }

        private void SettingsOwner_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (!(Template?.FindName("SettingsPopup", this) is System.Windows.Controls.Primitives.Popup popup)
                || !popup.IsOpen) return;
            // Popup content has its own presentation source; only dismiss clicks in the owner.
            if (e.OriginalSource is Visual visual
                && PresentationSource.FromVisual(visual) == PresentationSource.FromVisual(settingsOwner)
                && !(popup.PlacementTarget?.IsMouseOver ?? false))
                CloseShelfSettings();
        }

        private void CloseShelfSettings_Click(object sender, RoutedEventArgs e) => CloseShelfSettings();

        private void ShelfSettings_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) { CloseShelfSettings(); e.Handled = true; }
        }

        public static bool ApplyTypedFilter(ComboBox box, bool remove)
        {
            var text = box?.Text?.Trim();
            if (string.IsNullOrEmpty(text)) return false;
            var items = box.Items.OfType<ShelveViewModel.ToggleFilter>().ToArray();
            var matches = items.Where(item => string.Equals(item.Name, text, StringComparison.CurrentCultureIgnoreCase)).ToArray();
            if (matches.Length == 0)
                matches = items.Where(item => item.Name?.StartsWith(text, StringComparison.CurrentCultureIgnoreCase) == true).ToArray();
            if (matches.Length != 1) return false;
            var filter = matches[0];
            // The authoritative set also covers a checkbox changed through another generated item.
            filter.IsChecked = !remove && !filter.Source.Contains(filter.Id);
            return true;
        }

        private ItemsPanelTemplate originalPanel;
        private ItemsPanelTemplate originalGroupPanel;
        private DataTemplate originalItemTemplate;

        private void ObserveShelf()
        {
            StopObservingShelf();
            observedShelf = (DataContext as ShelveViewModel)?.ShelveProperties;
            if (observedShelf != null) observedShelf.PropertyChanged += ShelfLayoutChanged;
            observedModel = DataContext as ShelveViewModel;
            if (observedModel != null) { observedModel.PropertyChanged += ModelChanged; observedModel.SetListWidth(GameListBox?.ActualWidth ?? 0); }
            ApplyDisplayStyle();
        }

        private void StopObservingShelf()
        {
            if (observedShelf != null) observedShelf.PropertyChanged -= ShelfLayoutChanged;
            observedShelf = null;
            if (observedModel != null) observedModel.PropertyChanged -= ModelChanged;
            observedModel = null;
        }

        private void ShelfLayoutChanged(object sender, PropertyChangedEventArgs args)
        {
            if (args.PropertyName == nameof(ShelveProperties.DisplayStyle) || args.PropertyName == nameof(ShelveProperties.GroupBy)) ApplyDisplayStyle();
            if (args.PropertyName == nameof(ShelveProperties.HoverShowDetails) && observedShelf?.HoverShowDetails == false
                && DataContext is ShelveViewModel shelf && shelf.ParentViewModel is ShelvesViewModel)
                shelf.ParentViewModel.ShowDetails = false;
        }

        private ShelveViewModel observedModel;
        private void ModelChanged(object sender, PropertyChangedEventArgs args)
        {
            if (args.PropertyName == nameof(ShelveViewModel.IsLargeShelf) || args.PropertyName == nameof(ShelveViewModel.Look)) ApplyDisplayStyle();
        }

        private ListBox styledList;
        private ShelfDisplayStyle? appliedStyle;
        private bool appliedLarge, appliedGrouped;

        private void ApplyDisplayStyle()
        {
            if (GameListBox == null || !(DataContext is ShelveViewModel model)) return;
            var style = model.Look.DisplayStyle;
            // Step 25.2 second pass: large cover rows and compact lists only build the games on screen.
            // Step 25.16: cover grids too; step 26.2: also when they are grouped.
            var large = model.IsLargeShelf && style != ShelfDisplayStyle.CardStack;
            var grouped = style == ShelfDisplayStyle.CoverGrid && model.ShelveProperties.GroupBy != GroupingField.None;
            if (ReferenceEquals(styledList, GameListBox) && appliedStyle == style && appliedLarge == large && appliedGrouped == grouped && style != ShelfDisplayStyle.CardStack) return;
            styledList = GameListBox; appliedStyle = style; appliedLarge = large; appliedGrouped = grouped;
            var original = style == ShelfDisplayStyle.CoverRow;
            if (Template.FindName("ShelveDockPanel", this) is DockPanel dock)
            {
                dock.LastChildFill = true;
                dock.HorizontalAlignment = HorizontalAlignment.Stretch;
                dock.VerticalAlignment = original ? VerticalAlignment.Bottom : VerticalAlignment.Top;
            }
            GameListBox.VerticalAlignment = original ? VerticalAlignment.Bottom : VerticalAlignment.Stretch;
            GameListBox.HorizontalAlignment = HorizontalAlignment.Stretch;
            GameListBox.ClearValue(MaxWidthProperty);
            if (original)
            {
                GameListBox.ItemsPanel = originalPanel;
                GameListBox.ItemTemplate = originalItemTemplate;
                if (GameListBox.GroupStyle.Count > 0) GameListBox.GroupStyle[0].Panel = originalGroupPanel;
                GameListBox.ClearValue(ScrollViewer.HorizontalScrollBarVisibilityProperty);
                GameListBox.ClearValue(ScrollViewer.VerticalScrollBarVisibilityProperty);
                GameListBox.ClearValue(ScrollViewerHelper.UseHorizontalScrollingProperty);
            }
            else if (style == ShelfDisplayStyle.CardStack)
            {
                // Step 25.19: one stack per group, the groups below each other.
                var stack = new FrameworkElementFactory(typeof(Controls.CardStackPanel));
                stack.SetBinding(Controls.CardStackPanel.SettingsProperty, new Binding("DataContext.Look") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(ListBox), 1) });
                stack.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Left);
                stack.SetValue(VerticalAlignmentProperty, VerticalAlignment.Top);
                GameListBox.ItemsPanel = new ItemsPanelTemplate(stack);
                if (GameListBox.GroupStyle.Count > 0) GameListBox.GroupStyle[0].Panel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(StackPanel)));
                GameListBox.ItemTemplate = (DataTemplate)Resources["ShelfStackTemplate"];
                ScrollViewer.SetHorizontalScrollBarVisibility(GameListBox, ScrollBarVisibility.Disabled);
                ScrollViewer.SetVerticalScrollBarVisibility(GameListBox, model.ShelveProperties.GroupBy == GroupingField.None ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto);
                GameListBox.SetValue(ScrollViewerHelper.UseHorizontalScrollingProperty, false);
            }
            else
            {
                var grid = style == ShelfDisplayStyle.CoverGrid;
                var compact = style == ShelfDisplayStyle.CompactList;
                var panel = new FrameworkElementFactory(grid ? typeof(WrapPanel) : typeof(StackPanel));
                panel.SetValue(grid ? WrapPanel.OrientationProperty : StackPanel.OrientationProperty,
                    compact ? Orientation.Vertical : Orientation.Horizontal);
                var itemsPanel = new ItemsPanelTemplate(panel);
                GameListBox.ItemsPanel = itemsPanel;
                if (GameListBox.GroupStyle.Count > 0) GameListBox.GroupStyle[0].Panel = itemsPanel;
                GameListBox.ItemTemplate = (DataTemplate)Resources[compact ? "ShelfCompactTemplate" : grid ? "ShelfGridTemplate" : "ShelfWideTemplate"];
                GameListBox.MaxWidth = double.PositiveInfinity;
                ScrollViewer.SetHorizontalScrollBarVisibility(GameListBox, grid || compact ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto);
                ScrollViewer.SetVerticalScrollBarVisibility(GameListBox, grid || compact ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled);
                GameListBox.SetValue(ScrollViewerHelper.UseHorizontalScrollingProperty, !grid && !compact);
            }
            if (large && grouped)
            {
                // The list scrolls the groups, and every group builds its own rows near the visible part (WPF: the group style's panel holds the groups, ItemsPanel the games in a group).
                ApplyVirtualization(false, Orientation.Vertical, true);
                GameListBox.ItemsPanel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(Controls.VirtualizingWrapPanel)));
            }
            else ApplyVirtualization(large, style == ShelfDisplayStyle.CompactList ? Orientation.Vertical : Orientation.Horizontal, style == ShelfDisplayStyle.CoverGrid);
            InvalidateMeasure();
        }

        private void ApplyVirtualization(bool on, Orientation orientation, bool grid)
        {
            if (!on)
            {
                foreach (var property in new[] { VirtualizingPanel.IsVirtualizingProperty, VirtualizingPanel.IsVirtualizingWhenGroupingProperty,
                    VirtualizingPanel.ScrollUnitProperty, VirtualizingPanel.VirtualizationModeProperty, ScrollViewer.CanContentScrollProperty })
                    GameListBox.ClearValue(property);
                return;
            }
            var panel = new FrameworkElementFactory(grid ? typeof(Controls.VirtualizingWrapPanel) : typeof(VirtualizingStackPanel));
            if (!grid) panel.SetValue(VirtualizingStackPanel.OrientationProperty, orientation);
            var itemsPanel = new ItemsPanelTemplate(panel);
            GameListBox.ItemsPanel = itemsPanel;
            if (!grid && GameListBox.GroupStyle.Count > 0) GameListBox.GroupStyle[0].Panel = itemsPanel;
            VirtualizingPanel.SetIsVirtualizing(GameListBox, true);
            VirtualizingPanel.SetIsVirtualizingWhenGrouping(GameListBox, true);
            VirtualizingPanel.SetScrollUnit(GameListBox, ScrollUnit.Pixel);
            // Standard mode: hover state stays with its game instead of moving to a recycled container.
            VirtualizingPanel.SetVirtualizationMode(GameListBox, VirtualizationMode.Standard);
            ScrollViewer.SetCanContentScroll(GameListBox, true);
        }

        private static DispatcherTimer dispatcherTimer = null;
        private static GameModel clickedModel = null;

        public FrameworkElement HoveredElement
        {
            get { return (FrameworkElement)GetValue(HoveredElementProperty); }
            set 
            { 
                SetValue(HoveredElementProperty, value);
                HoveredElementChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HoveredElementChanged)));
            }
        }

        public ListBox GameListBox { get; private set; }

        // Using a DependencyProperty as the backing store for HoveredElement.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty HoveredElementProperty =
            DependencyProperty.Register(nameof(HoveredElement), typeof(FrameworkElement), typeof(ShelveView), new PropertyMetadata(default(FrameworkElement)));

        public event EventHandler<PropertyChangedEventArgs> HoveredElementChanged;

        private static GameClickAction clickedAction = GameClickAction.OpenInLibrary;
        private ShelveProperties ClickSettings => (DataContext as ShelveViewModel)?.ShelveProperties;

        // Static like its timer: an instance handler kept the first view of the session in memory.
        private static void DispatcherTimer_Tick(object sender, EventArgs e)
        {
            dispatcherTimer.Stop();
            var model = clickedModel; clickedModel = null;
            model?.Execute(clickedAction);
        }

        // Step 25.2 second pass: click and double-click actions chosen per shelf (defaults: select in library, play).
        private GameClickAction ClickAction => ClickSettings?.ClickAction ?? GameClickAction.OpenInLibrary;
        internal GameClickAction DoubleClickAction => ClickSettings?.DoubleClickAction ?? GameClickAction.Play;

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            GameListBox = Template?.FindName("PART_GamesListBox", this) as ListBox;
            if (GameListBox != null)
            {
                GameListBox.SizeChanged += (sender, args) => (DataContext as ShelveViewModel)?.SetListWidth(args.NewSize.Width);
                originalPanel = GameListBox.ItemsPanel;
                originalItemTemplate = GameListBox.ItemTemplate;
                originalGroupPanel = GameListBox.GroupStyle.FirstOrDefault()?.Panel;
                ApplyDisplayStyle();
            }
        }

        private void StackPanel_MouseEnter(object sender, MouseEventArgs e)
        {
            var diagnostics = LandingPageExtension.Instance?.SettingsViewModel?.Settings?.EnableDashboardDiagnostics == true;
            var watch = diagnostics ? System.Diagnostics.Stopwatch.StartNew() : null;
            if (sender is FrameworkElement element && element.DataContext is GameModel model && model.Game != ShelveViewModel.DummyGame)
            {
                if (DataContext is ShelveViewModel viewModel && viewModel.ParentViewModel is ShelvesViewModel)
                {
                    var showDetails = viewModel.ShelveSettings.ShowDetails && viewModel.ShelveProperties.HoverShowDetails;
                    // A hidden details panel should not rebuild its target or game model.
                    if (showDetails)
                    {
                        viewModel.ParentViewModel.CancelHideDetails(); // the popup stays open and moves to this game
                        // Step 25.12: the hovered shelf's popup settings (its own or the widget's) before the target moves.
                        viewModel.ParentViewModel.PopupShelf = viewModel.ShelveProperties;
                        viewModel.ParentViewModel.PopupSettings = viewModel.EffectivePopup;
                        viewModel.ParentViewModel.PopupTarget = element;
                        viewModel.ParentViewModel.CurrentlyHoveredGameModel = model;
                    }
                    viewModel.ParentViewModel.CurrentlyHoveredGame = model.Game;
                    LandingPageExtension.Instance?.SetFeaturedHoveredGame(model.Game,element,viewModel.ParentViewModel);
                    if (showDetails) viewModel.ParentViewModel.RequestShowDetails(viewModel.EffectivePopup?.OpenDelayMs ?? 0);
                    else viewModel.ParentViewModel.ShowDetails = false;
                }
            }
            if (watch != null)
            {
                var details = (DataContext as ShelveViewModel)?.ParentViewModel?.ShowDetails;
                var message = $"Shelf hover enter: details={details}, updateMs={watch.Elapsed.TotalMilliseconds:F2}.";
                var plugin = LandingPageExtension.Instance;
                ExtensionDiagnostics.RecordAsync(plugin,message);
            }
        }

        private void StackPanel_MouseLeave(object sender, MouseEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is GameModel model)
            {
                if (UiHelper.FindVisualChildren<Grid>(element, "ImageGrid").FirstOrDefault() is Grid imageGrid)
                {
                    Dispatcher.Invoke(() => {
                        HoveredElement = null;
                    }, System.Windows.Threading.DispatcherPriority.Normal);
                }

                if (DataContext is ShelveViewModel viewModel && viewModel.ParentViewModel is ShelvesViewModel)
                {
                    viewModel.ParentViewModel.RequestHideDetails();
                    viewModel.ParentViewModel.CurrentlyHoveredGame = null;
                    LandingPageExtension.Instance?.SetFeaturedHoveredGame(null,element,viewModel.ParentViewModel);
                }
            }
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
                    if (model.Execute(DoubleClickAction)) e.Handled = true;
                }
            }
        }

        private void ListBoxItem_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (Controls.ShelfHover.FindCoverButton(e.OriginalSource as DependencyObject, sender as DependencyObject) != null) return;
            if (Controls.CardStackPanel.BlocksClick(sender as DependencyObject)) return;
            if (sender is ListBoxItem item && (!(e.OriginalSource is TextBlock)
                || (DataContext as ShelveViewModel)?.Look.DisplayStyle != ShelfDisplayStyle.CoverRow))
            {
                if (ClickAction == GameClickAction.Nothing) return;
                if (dispatcherTimer == null)
                {
                    dispatcherTimer = new DispatcherTimer(DispatcherPriority.Background, Application.Current.Dispatcher);
                    dispatcherTimer.Interval = TimeSpan.FromMilliseconds(250);
                    dispatcherTimer.Tick += DispatcherTimer_Tick;
                }
                dispatcherTimer.Stop();
                dispatcherTimer.Start();
                clickedAction = ClickAction;

                if (item.DataContext is GameModel model)
                {
                    clickedModel = model;
                    //model.OpenCommand?.Execute(null);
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
    }
}
