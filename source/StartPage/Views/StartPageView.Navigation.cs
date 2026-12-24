using LandingPage.Models;
using LandingPage.ViewModels;
using LandingPage.ViewModels.Layout;
using Playnite.SDK.Events;
using Playnite.SDK.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace LandingPage.Views
{
    public partial class StartPageView
    {
        private readonly Dictionary<Guid, (Guid Widget, Guid Game)> navigationFocus = new Dictionary<Guid, (Guid, Guid)>();
        private AdornerLayer navigationLayer;
        private NavigationOutline navigationOutline;
        private ContextMenu navigationMenu;
        private ListBoxItem navigationHoveredItem;
        private bool restoreNavigationFocus;
        private bool navigationActive;
        private Point navigationPointer;

        private void HookDashboardNavigation()
        {
            Focusable = true;
            PreviewKeyDown += DashboardNavigationKeyDown;
            GotKeyboardFocus += (sender, args) => UpdateNavigationFocus();
            LostKeyboardFocus += (sender, args) => Dispatcher.BeginInvoke(new Action(UpdateNavigationFocus));
            PreviewMouseDown += (sender, args) => EndNavigationHover();
            PreviewMouseMove += (sender, args) =>
            {
                if (args.GetPosition(this) != navigationPointer) EndNavigationHover();
            };
            Unloaded += (sender, args) =>
            {
                if (navigationMenu != null) navigationMenu.IsOpen = false;
                navigationActive = restoreNavigationFocus = false;
                UpdateNavigationFocus();
            };
        }

        private void EndNavigationHover()
        {
            if (!navigationActive) return;
            navigationActive = false;
            UpdateNavigationFocus();
        }

        private bool CanNavigateDashboard =>
            IsLoaded && IsVisible && Window.GetWindow(this)?.IsActive == true &&
            DataContext is StartPageViewModel model && model.CanChangePages && model.IsSelectedPageInitialized &&
            !model.IsEditMode && !AnyOverlayOpen && SettingsCenterOverlay.Visibility != Visibility.Visible &&
            Utils.IntroHost.Current == null && !Utils.LaunchIntro.IsRunning &&
            Utils.GameLaunchCoordinator.Current == null &&
            (LandingPageExtension.Instance?.RunningGames.Count ?? 0) == 0;

        private bool controllerHints;

        private void ReturnToLibrary_Click(object sender, RoutedEventArgs args)
            => LandingPageExtension.Instance?.PlayniteApi.MainView.SwitchToLibraryView();

        private void LauncherHints_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs args)
            => RefreshLauncherHints();

        private void RefreshLauncherHints()
        {
            if (LauncherHints?.IsVisible != true || !(DataContext is StartPageViewModel model)) return;
            var settings = model.Settings.Settings;
            var shortcuts = settings.Shortcuts;
            var hints = new List<string>();
            void Add(Key action, string keyboard, string label)
            {
                var input = controllerHints
                    ? shortcuts.ControllerBindings.FirstOrDefault(binding => binding.Action == action)?.Label
                    : keyboard;
                if (!string.IsNullOrWhiteSpace(input)) hints.Add(input + "  " + label);
            }
            var focused = Keyboard.FocusedElement as FrameworkElement;
            var game = NavigationGame(focused);
            if (game != null || focused is Button || focused is ListBoxItem && NavigationAncestor<PageTabsView>(focused) != null) Add(Key.Enter, "Enter", "Activate");
            if (game != null) Add(Key.Apps, "Shift+F10", "Game actions");
            if ((controllerHints || settings.EnablePageKeyboardShortcuts) && model.NavigationPages.Count > 1)
            {
                Add(Key.PageUp, shortcuts.PreviousPage, "Previous page");
                Add(Key.PageDown, shortcuts.NextPage, "Next page");
            }
            Add(Key.Escape, "Esc", "Library");
            LauncherHints.Text = string.Join("      ", hints);
        }

        private void DashboardNavigationKeyDown(object sender, KeyEventArgs args)
        {
            if (controllerHints) { controllerHints = false; RefreshLauncherHints(); }
            if (args.Key == Key.Tab && (Keyboard.Modifiers == ModifierKeys.None || Keyboard.Modifiers == ModifierKeys.Shift))
            {
                navigationActive = true;
                navigationPointer = Mouse.GetPosition(this);
                return;
            }
            if (Keyboard.Modifiers != ModifierKeys.None && !(args.Key == Key.F10 && Keyboard.Modifiers == ModifierKeys.Shift)) return;
            if (args.IsRepeat && (args.Key == Key.Enter || args.Key == Key.Escape || args.Key == Key.Apps || args.Key == Key.F10))
            {
                args.Handled = CanNavigateDashboard && !IsTyping(Keyboard.FocusedElement) && Keyboard.FocusedElement is ListBoxItem;
                return;
            }
            args.Handled = NavigateDashboard(args.Key == Key.F10 && Keyboard.Modifiers == ModifierKeys.Shift ? Key.Apps : args.Key, false);
        }

        internal void NavigateWithController(ControllerInput button)
        {
            if (!controllerHints) { controllerHints = true; RefreshLauncherHints(); }
            if (!(DataContext is StartPageViewModel model)) return;
            if (IsWelcomeGuideOpen) welcomeGuide.NavigateWithController(model.Settings.Settings.Shortcuts.ControllerKey(button));
            else NavigateDashboard(model.Settings.Settings.Shortcuts.ControllerKey(button), true);
        }

        private bool NavigateDashboard(Key key, bool controller)
        {
            if (!CanNavigateDashboard || key == Key.None) return false;
            if (navigationMenu?.IsOpen == true)
            {
                if (key == Key.Escape) { navigationMenu.IsOpen = false; return true; }
                if (!controller || !(Keyboard.FocusedElement is MenuItem item)) return false;
                if (key == Key.Enter) return InvokeNavigationButton(item);
                if (key == Key.Up || key == Key.Down)
                    return item.MoveFocus(new TraversalRequest(key == Key.Up ? FocusNavigationDirection.Previous : FocusNavigationDirection.Next));
                return false;
            }

            var focused = Keyboard.FocusedElement as FrameworkElement;
            var direction = NavigationDirection(key);
            if (direction == null && key != Key.Enter && key != Key.Escape && key != Key.Apps &&
                !(controller && (key == Key.PageUp || key == Key.PageDown))) return false;
            navigationPointer = Mouse.GetPosition(this);
            if (!IsKeyboardFocusWithin)
            {
                // A direction can enter the dashboard from the Playnite shell. Leave popups and editors alone.
                if (!controller || direction == null || IsTyping(focused) || focused is MenuItem ||
                    focused == null || Window.GetWindow(focused) != Window.GetWindow(this)) return false;
                navigationActive = true;
                return RestoreDashboardFocus();
            }
            if (IsTyping(focused) || focused is ComboBox || focused is MenuItem || focused is Slider) return false;
            if (!navigationActive)
            {
                navigationActive = true;
                UpdateNavigationFocus();
            }
            if (direction.HasValue) return MoveDashboardFocus(focused, direction.Value);
            var model = (StartPageViewModel)DataContext;
            if (controller && key == Key.PageUp) return Execute(model.PreviousPageCommand);
            if (controller && key == Key.PageDown) return Execute(model.NextPageCommand);
            if (key == Key.Escape && NavigationAncestor<LauncherView>(focused)?.CloseDetails() == true) return true;
            if (key == Key.Escape && LandingPageExtension.Instance is LandingPageExtension plugin)
            {
                plugin.PlayniteApi.MainView.SwitchToLibraryView();
                return true;
            }
            if (key == Key.Enter && focused is ListBoxItem tab && ItemsControl.ItemsControlFromItemContainer(tab) is PageTabsView)
            {
                tab.SetCurrentValue(ListBoxItem.IsSelectedProperty, true);
                return true;
            }
            if (focused is ListBoxItem gameItem && NavigationGame(gameItem) is Game game)
            {
                if (key == Key.Apps) return OpenNavigationMenu(gameItem, game);
                if (key == Key.Enter) return ActivateNavigationGame(gameItem);
            }
            return controller && key == Key.Enter && focused != null && InvokeNavigationButton(focused);
        }

        private static FocusNavigationDirection? NavigationDirection(Key key)
        {
            switch (key)
            {
                case Key.Left: return FocusNavigationDirection.Left;
                case Key.Right: return FocusNavigationDirection.Right;
                case Key.Up: return FocusNavigationDirection.Up;
                case Key.Down: return FocusNavigationDirection.Down;
                default: return null;
            }
        }

        private bool MoveDashboardFocus(FrameworkElement focused, FocusNavigationDirection direction)
        {
            if (focused == null || focused == this) return RestoreDashboardFocus();
            if (focused is ListBoxItem tile && NavigationAncestor<LauncherView>(tile) is LauncherView launcher &&
                launcher.MoveTile(tile, direction)) return true;
            // Step 25.19: left and right flip the banner stack, and leave it at either end.
            if (focused is ListBoxItem && VisualTreeHelper.GetParent(focused) is Controls.CardStackPanel stack &&
                (direction == FocusNavigationDirection.Left || direction == FocusNavigationDirection.Right) &&
                stack.MoveFront(direction == FocusNavigationDirection.Right ? 1 : -1) is FrameworkElement banner && FocusNavigationTarget(banner)) return true;
            var library = NavigationAncestor<GameLibraryListView>(focused);
            if (library != null && focused is ListBoxItem item &&
                (direction == FocusNavigationDirection.Up || direction == FocusNavigationDirection.Down))
            {
                var list = library.List;
                var index = list.ItemContainerGenerator.IndexFromContainer(item) + (direction == FocusNavigationDirection.Up ? -1 : 1);
                while (index >= 0 && index < list.Items.Count)
                {
                    if (list.Items[index] is GameListRow row && row.Game != null)
                    {
                        list.ScrollIntoView(row);
                        list.UpdateLayout();
                        if (FocusNavigationTarget(list.ItemContainerGenerator.ContainerFromItem(row) as FrameworkElement)) return true;
                        break;
                    }
                    index += direction == FocusNavigationDirection.Up ? -1 : 1;
                }
            }
            if (focused.PredictFocus(direction) is FrameworkElement next && IsAncestorOf(next) && FocusNavigationTarget(next)) return true;
            if (direction == FocusNavigationDirection.Up && StartPageScrollViewer.VerticalOffset > 0)
            {
                StartPageScrollViewer.LineUp();
                return true;
            }
            if (direction == FocusNavigationDirection.Down && StartPageScrollViewer.VerticalOffset < StartPageScrollViewer.ScrollableHeight)
            {
                StartPageScrollViewer.LineDown();
                return true;
            }
            return false;
        }

        private static bool FocusNavigationTarget(FrameworkElement target)
        {
            if (target == null || !target.Focus()) return false;
            if (target is ListBoxItem item && NavigationGame(item) != null) item.SetCurrentValue(ListBoxItem.IsSelectedProperty, true);
            target.BringIntoView();
            return true;
        }

        private bool RestoreDashboardFocus()
        {
            var model = (StartPageViewModel)DataContext;
            var targets = NavigationTargets(StartPageScrollViewer).ToList();
            if (model.SelectedPage != null && navigationFocus.TryGetValue(model.SelectedPage.Id, out var saved))
            {
                var panelTargets = targets.Where(target => NavigationWidget(target) == saved.Widget).ToList();
                var library = targets.OfType<GameLibraryListView>().FirstOrDefault(view => NavigationWidget(view) == saved.Widget);
                if (library != null && saved.Game != Guid.Empty)
                {
                    var row = library.List.Items.OfType<GameListRow>().FirstOrDefault(candidate => candidate.Game?.Id == saved.Game);
                    if (row != null)
                    {
                        library.List.ScrollIntoView(row);
                        library.List.UpdateLayout();
                        if (FocusNavigationTarget(library.List.ItemContainerGenerator.ContainerFromItem(row) as FrameworkElement)) return true;
                    }
                }
                if (FocusNavigationTarget(panelTargets.FirstOrDefault(target => NavigationGame(target)?.Id == saved.Game)) ||
                    FocusNavigationTarget(panelTargets.FirstOrDefault())) return true;
            }
            return FocusNavigationTarget(targets.FirstOrDefault(target => NavigationGame(target) != null)) ||
                FocusNavigationTarget(targets.FirstOrDefault(target => target.Focusable && target.IsEnabled));
        }

        private static IEnumerable<FrameworkElement> NavigationTargets(DependencyObject root)
        {
            for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
            {
                var child = VisualTreeHelper.GetChild(root, index);
                if (child is UIElement element && !element.IsVisible) continue;
                if (child is FrameworkElement target &&
                    (target is GameLibraryListView || (target.Focusable && target.IsEnabled && (target is ListBoxItem || target is Button))))
                    yield return target;
                foreach (var descendant in NavigationTargets(child)) yield return descendant;
            }
        }

        private void DashboardNavigationPageChanged(string propertyName)
        {
            if (propertyName != nameof(StartPageViewModel.CanChangePages) || !(DataContext is StartPageViewModel model)) return;
            if (!model.CanChangePages)
            {
                if (!restoreNavigationFocus && model.IsSwitchingPage && navigationActive && IsKeyboardFocusWithin &&
                    !AnyOverlayOpen && SettingsCenterOverlay.Visibility != Visibility.Visible)
                {
                    restoreNavigationFocus = true;
                    Focus();
                }
                return;
            }
            if (!restoreNavigationFocus) return;
            restoreNavigationFocus = false;
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
            {
                if (navigationActive && CanNavigateDashboard &&
                    (IsKeyboardFocusWithin || Keyboard.FocusedElement == Window.GetWindow(this) || Keyboard.FocusedElement == null))
                    RestoreDashboardFocus();
            }));
        }

        private void UpdateNavigationFocus()
        {
            RefreshLauncherHints();
            if (navigationOutline != null) navigationLayer.Remove(navigationOutline);
            navigationLayer = null;
            navigationOutline = null;
            var target = navigationActive && IsKeyboardFocusWithin && CanNavigateDashboard
                ? Keyboard.FocusedElement as FrameworkElement : null;
            var hoveredItem = NavigationAncestor<ListBoxItem>(target);
            if (hoveredItem != navigationHoveredItem)
            {
                var previous = navigationHoveredItem;
                navigationHoveredItem = hoveredItem;
                Controls.ShelfHover.SetNavigationHover(navigationHoveredItem, true);
                Controls.ShelfHover.SetNavigationHover(previous, false);
                if (hoveredItem != null && (DataContext as StartPageViewModel)?.SelectedPage?.CenterFocusedGame == true &&
                    NavigationAncestor<ShelveView>(hoveredItem) != null)
                {
                    hoveredItem.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (!hoveredItem.IsKeyboardFocused || !hoveredItem.IsLoaded) return;
                        var scroll = NavigationAncestor<ScrollViewer>(hoveredItem);
                        if (scroll == null || scroll.ScrollableWidth <= 0 || scroll.CanContentScroll) return;
                        var center = hoveredItem.TranslatePoint(new Point(hoveredItem.ActualWidth / 2, 0), scroll);
                        scroll.ScrollToHorizontalOffset(scroll.HorizontalOffset + center.X - scroll.ViewportWidth / 2);
                    }), DispatcherPriority.Loaded);
                }
            }
            if (target == null || target == this) return;

            var page = ((StartPageViewModel)DataContext).SelectedPage;
            var widget = NavigationWidget(target);
            if (page != null && widget != Guid.Empty)
                navigationFocus[page.Id] = (widget, NavigationGame(target)?.Id ?? Guid.Empty);
            navigationLayer = AdornerLayer.GetAdornerLayer(target);
            if (navigationLayer == null) return;
            navigationOutline = new NavigationOutline(target);
            navigationLayer.Add(navigationOutline);
        }

        private static Guid NavigationWidget(FrameworkElement target) =>
            (NavigationAncestor<GridNodeView>(target)?.DataContext as GridNodeViewModel)?.GridNode?.ViewProperties?.InstanceId ?? Guid.Empty;

        private static T NavigationAncestor<T>(DependencyObject source) where T : DependencyObject
        {
            for (var node = source; node is Visual; node = VisualTreeHelper.GetParent(node))
                if (node is T result) return result;
            return null;
        }

        private static Game NavigationGame(FrameworkElement target)
        {
            if (!(target is ListBoxItem item)) return null;
            return (item.DataContext as GameModel)?.Game ?? (item.DataContext as GameListRow)?.Game;
        }

        private static bool ActivateNavigationGame(ListBoxItem item)
        {
            if (NavigationAncestor<LauncherView>(item) is LauncherView launcher)
            {
                launcher.OpenDetails();
                return true;
            }
            if (NavigationGame(item)?.IsLaunching == true) return true;
            if (item.DataContext is GameModel game)
            {
                var shelf = NavigationAncestor<ShelveView>(item);
                var mostPlayed = NavigationAncestor<MostPlayedView>(item);
                return game.Execute(shelf?.DoubleClickAction ?? mostPlayed?.Look?.DoubleClickAction ?? GameClickAction.Play);
            }
            var library = NavigationAncestor<GameLibraryListView>(item);
            if (library == null || !(item.DataContext is GameListRow row) || row.Game == null) return false;
            library.RunAction(row.Game, library.Settings?.DoubleClickAction ?? GameClickAction.Play);
            return true;
        }

        private bool OpenNavigationMenu(ListBoxItem item, Game game)
        {
            var plugin = LandingPageExtension.Instance;
            if (plugin == null) return false;
            if (Utils.PlayniteGameMenu.Enabled && Utils.PlayniteGameMenu.Open(game, item, System.Windows.Controls.Primitives.PlacementMode.Bottom) is ContextMenu native)
            {
                native.Closed += (sender, args) =>
                {
                    if (navigationMenu == native) navigationMenu = null;
                    if (CanNavigateDashboard) item.Focus();
                };
                navigationMenu = native;
                // Its items exist only once it is open.
                Dispatcher.BeginInvoke(new Action(() => { if (native.IsOpen) native.MoveFocus(new TraversalRequest(FocusNavigationDirection.First)); }), System.Windows.Threading.DispatcherPriority.Input);
                return true;
            }
            var menu = new ContextMenu { PlacementTarget = item, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
            var activate = new MenuItem { Header = game.IsInstalled ? "Play" : "Install", IsEnabled = !game.IsLaunching };
            activate.Click += (sender, args) =>
            {
                if (game.IsInstalled) Utils.GameLaunchCoordinator.StartFromStartPage(game, "Dashboard navigation");
                else plugin.PlayniteApi.InstallGame(game.Id);
            };
            var details = new MenuItem { Header = "Show on dashboard" };
            details.Click += (sender, args) => plugin.ShowGameOnDashboard(game);
            var library = new MenuItem { Header = "Open in library" };
            library.Click += (sender, args) =>
            {
                plugin.PlayniteApi.MainView.SwitchToLibraryView();
                plugin.PlayniteApi.MainView.SelectGame(game.Id);
            };
            menu.Items.Add(activate);
            menu.Items.Add(details);
            menu.Items.Add(library);
            menu.Opened += (sender, args) => activate.Focus();
            menu.Closed += (sender, args) =>
            {
                navigationMenu = null;
                if (CanNavigateDashboard) item.Focus();
            };
            navigationMenu = menu;
            menu.IsOpen = true;
            return true;
        }

        private static bool InvokeNavigationButton(FrameworkElement element)
        {
            var peer = UIElementAutomationPeer.CreatePeerForElement(element);
            if (!element.IsEnabled || !(peer?.GetPattern(PatternInterface.Invoke) is IInvokeProvider invoke)) return false;
            invoke.Invoke();
            return true;
        }

        private sealed class NavigationOutline : Adorner
        {
            public NavigationOutline(UIElement target) : base(target) { IsHitTestVisible = false; }

            protected override void OnRender(DrawingContext drawing)
            {
                var bounds = new Rect(AdornedElement.RenderSize);
                if (bounds.Width < 5 || bounds.Height < 5) return;
                bounds.Inflate(-2, -2);
                drawing.DrawRoundedRectangle(null, new Pen(Brushes.Black, 4), bounds, 3, 3);
                drawing.DrawRoundedRectangle(null, new Pen(Brushes.White, 2), bounds, 3, 3);
            }
        }
    }
}
