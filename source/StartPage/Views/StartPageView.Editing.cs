using LandingPage.ViewModels;
using LandingPage.ViewModels.Layout;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace LandingPage.Views
{
    // Step 25.1: keyboard and mouse shortcuts, auto-rotation hover pause, page order drag and drop,
    // and the layout outline.
    public partial class StartPageView
    {
        private Window shortcutWindow;

        private void HookEditing()
        {
            Loaded += (sender, args) => { AttachShortcuts(true); GridNodeViewModel.PanelPropertiesRequested -= ShowPanelProperties; GridNodeViewModel.PanelPropertiesRequested += ShowPanelProperties; };
            Unloaded += (sender, args) => { AttachShortcuts(false); CloseOutline(); ClosePanelProperties(); GridNodeViewModel.PanelPropertiesRequested -= ShowPanelProperties; };
            Loaded += (sender, args) => AttachHorizontalWheel(true);
            Unloaded += (sender, args) => AttachHorizontalWheel(false);
            PreviewTouchDown += (sender, args) => { swipeStart = args.GetTouchPoint(this).Position; swipeTime = DateTime.UtcNow; swipeSource = args.OriginalSource as DependencyObject; };
            PreviewTouchUp += (sender, args) => { try { HandleSwipe(args.GetTouchPoint(this).Position); } catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Swipe navigation failed."); } };
            MouseEnter += (sender, args) => { if (DataContext is StartPageViewModel model) model.IsPointerOverDashboard = true; };
            MouseLeave += (sender, args) => { if (DataContext is StartPageViewModel model) model.IsPointerOverDashboard = false; };
        }

        private void AttachShortcuts(bool attach)
        {
            if (shortcutWindow != null)
            {
                shortcutWindow.PreviewKeyDown -= Window_PreviewKeyDown;
                shortcutWindow.PreviewMouseDown -= Window_PreviewMouseDown;
                shortcutWindow = null;
            }
            if (!attach) return;
            shortcutWindow = Window.GetWindow(this);
            if (shortcutWindow == null) return;
            shortcutWindow.PreviewKeyDown += Window_PreviewKeyDown;
            shortcutWindow.PreviewMouseDown += Window_PreviewMouseDown;
        }

        private bool AnyOverlayOpen => PanelPropertiesOverlay.Visibility == Visibility.Visible || PagesOverlay.Visibility == Visibility.Visible || ProfilesOverlay.Visibility == Visibility.Visible
            || AppearanceOverlay.Visibility == Visibility.Visible || QuickDeletePageOverlay.Visibility == Visibility.Visible || IsWelcomeGuideOpen;

        private static bool IsTyping(object focused)
            => focused is TextBoxBase || focused is PasswordBox || (focused is ComboBox combo && combo.IsEditable);

        // Panel under the mouse in Edit Mode, for Ctrl+C/X/V/D.
        private GridNodeViewModel HoveredPanel()
        {
            for (DependencyObject node = Mouse.DirectlyOver as DependencyObject; node != null; node = node is Visual || node is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node))
                if (node is GridNodeView view && view.DataContext is GridNodeViewModel model && model.IsLeaf) return model;
            return null;
        }

        internal bool HandleShortcut(Key key, ModifierKeys modifiers, object focused)
        {
            if (!(DataContext is StartPageViewModel model) || !IsVisible || !model.Settings.Settings.EnablePageKeyboardShortcuts) return false;
            if (IsTyping(focused) || LandingPage.Settings.ShortcutSettings.IsModifierKey(key)) return false;
            var shortcuts = model.Settings.Settings.Shortcuts ?? new LandingPage.Settings.ShortcutSettings();
            Func<string, bool> pressed = gesture => LandingPage.Settings.ShortcutSettings.Matches(gesture, key, modifiers);
            if (model.IsEditMode)
            {
                if (pressed(shortcuts.Undo)) return Execute(model.UndoLayoutCommand);
                if (pressed(shortcuts.Redo) || pressed(shortcuts.RedoAlternative)) return Execute(model.RedoLayoutCommand);
                var widget = pressed(shortcuts.CopyWidget) ? 1 : pressed(shortcuts.CutWidget) ? 2 : pressed(shortcuts.PasteWidget) ? 3 : pressed(shortcuts.DuplicateWidget) ? 4 : 0;
                if (widget > 0)
                {
                    var panel = HoveredPanel();
                    if (panel == null) return false;
                    if (widget == 1) return Execute(panel.CopyWidgetCommand);
                    if (widget == 2) return Execute(panel.CutWidgetCommand);
                    if (widget == 3) return Execute(panel.PasteWidgetCommand);
                    return Execute(panel.DuplicateWidgetCommand, "right");
                }
            }
            if (AnyOverlayOpen) return false;
            if (pressed(shortcuts.ToggleEditMode)) return Execute(model.ToggleEditModeCommand);
            if (model.IsEditMode) return false;
            if (pressed(shortcuts.PreviousPage)) return Execute(model.PreviousPageCommand);
            if (pressed(shortcuts.NextPage)) return Execute(model.NextPageCommand);
            if (pressed(shortcuts.FirstPage)) return Execute(model.FirstPageCommand);
            if (pressed(shortcuts.LastPage)) return Execute(model.LastPageCommand);
            var number = shortcuts.PageNumber(key, modifiers);
            if (number > 0)
            {
                if (number > model.NavigationPages.Count || !model.CanChangePages) return false;
                _ = model.GoToPageNumberAsync(number);
                return true;
            }
            return false;
        }

        private static bool Execute(ICommand command, object parameter = null)
        {
            if (command == null || !command.CanExecute(parameter)) return false;
            command.Execute(parameter);
            return true;
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            try
            {
                var key = e.Key == Key.System ? e.SystemKey : e.Key;
                if (HandleShortcut(key, Keyboard.Modifiers, Keyboard.FocusedElement)) e.Handled = true;
            }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Dashboard shortcut failed."); }
        }

        internal bool HandleMouseButton(MouseButton button)
        {
            if (!(DataContext is StartPageViewModel model) || !IsVisible || !IsMouseOver || !model.Settings.Settings.EnableMouseButtonPageNavigation) return false;
            if (model.IsEditMode || AnyOverlayOpen) return false;
            if (button == MouseButton.XButton1) return Execute(model.PreviousPageCommand);
            if (button == MouseButton.XButton2) return Execute(model.NextPageCommand);
            return false;
        }

        private void Window_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.XButton1 && e.ChangedButton != MouseButton.XButton2) return;
            try { if (HandleMouseButton(e.ChangedButton)) e.Handled = true; }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Dashboard mouse navigation failed."); }
        }

        // ----- Swipe and touchpad page switching -----

        private Point? swipeStart;
        private DateTime swipeTime;
        private DependencyObject swipeSource;
        private System.Windows.Interop.HwndSource wheelSource;
        private double horizontalWheel;
        private DateTime lastWheelSwitch;
        public const double SwipeDistance = 120;
        public const int WheelThreshold = 360;

        // The nearest horizontally scrollable area (a shelf row, for example) under a point, if any.
        internal static ScrollViewer HorizontalScroller(DependencyObject source)
        {
            for (var node = source; node != null; node = node is Visual || node is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node))
                if (node is ScrollViewer scroller && scroller.ScrollableWidth > 0 && scroller.HorizontalScrollBarVisibility != ScrollBarVisibility.Disabled) return scroller;
            return null;
        }

        private bool CanSwipePages(StartPageViewModel model)
            => model != null && IsVisible && model.Settings.Settings.EnableSwipePageNavigation && !model.IsEditMode && !AnyOverlayOpen;

        // A quick, mostly horizontal swipe of at least SwipeDistance switches pages (left = next), unless it started on
        // something that scrolls sideways.
        internal bool HandleSwipe(Point end)
        {
            var start = swipeStart; swipeStart = null;
            if (start == null || !(DataContext is StartPageViewModel model) || !CanSwipePages(model)) return false;
            if ((DateTime.UtcNow - swipeTime).TotalMilliseconds > 1000 || HorizontalScroller(swipeSource) != null) return false;
            var dx = end.X - start.Value.X; var dy = end.Y - start.Value.Y;
            if (Math.Abs(dx) < SwipeDistance || Math.Abs(dx) < 2 * Math.Abs(dy)) return false;
            return Execute(dx < 0 ? model.NextPageCommand : model.PreviousPageCommand);
        }

        // Test hook: a swipe from start to end that began on source.
        internal bool Swipe(Point start, Point end, DependencyObject source)
        {
            swipeStart = start; swipeTime = DateTime.UtcNow; swipeSource = source;
            return HandleSwipe(end);
        }

        private void AttachHorizontalWheel(bool attach)
        {
            wheelSource?.RemoveHook(HorizontalWheelHook);
            wheelSource = null;
            if (!attach) return;
            wheelSource = PresentationSource.FromVisual(this) as System.Windows.Interop.HwndSource;
            wheelSource?.AddHook(HorizontalWheelHook);
        }

        private IntPtr HorizontalWheelHook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_MOUSEHWHEEL = 0x020E;
            if (message != WM_MOUSEHWHEEL) return IntPtr.Zero;
            try
            {
                var delta = (short)((wParam.ToInt64() >> 16) & 0xFFFF);
                if (IsMouseOver && HandleHorizontalWheel(delta, Mouse.DirectlyOver as DependencyObject)) handled = true;
            }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Horizontal scrolling failed."); }
            return IntPtr.Zero;
        }

        // Touchpad sideways scrolling (or a tilting wheel): scrolls a sideways-scrolling area under the mouse, otherwise
        // switches pages once enough movement has added up (positive = right = next page).
        internal bool HandleHorizontalWheel(int delta, DependencyObject over)
        {
            if (!(DataContext is StartPageViewModel model) || !IsVisible) return false;
            var scroller = HorizontalScroller(over);
            if (scroller != null) { scroller.ScrollToHorizontalOffset(scroller.HorizontalOffset + delta / 2.0); return true; }
            if (!CanSwipePages(model)) return false;
            if ((DateTime.UtcNow - lastWheelSwitch).TotalMilliseconds < 700) { horizontalWheel = 0; return true; }
            if (Math.Sign(delta) != Math.Sign(horizontalWheel)) horizontalWheel = 0;
            horizontalWheel += delta;
            if (Math.Abs(horizontalWheel) < WheelThreshold) return true;
            var forward = horizontalWheel > 0;
            horizontalWheel = 0; lastWheelSwitch = DateTime.UtcNow;
            Execute(forward ? model.NextPageCommand : model.PreviousPageCommand);
            return true;
        }

        private void SnapPicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            (DataContext as StartPageViewModel)?.RootNodeViewModel?.ApplyAllConstraints();
        }

        // ----- Page order drag and drop -----

        private Point? pageDragStart;
        private ListBoxItem pageDragItem;

        private void PageOrderList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            pageDragItem = (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Shift)) == 0
                ? ItemAt(e.OriginalSource as DependencyObject) : null;
            pageDragStart = pageDragItem != null ? e.GetPosition(PageOrderList) : (Point?)null;
        }

        private static ListBoxItem ItemAt(DependencyObject source)
        {
            for (var node = source; node != null; node = node is Visual ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node))
                if (node is ListBoxItem item) return item;
            return null;
        }

        private void PageOrderList_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (pageDragStart == null || e.LeftButton != MouseButtonState.Pressed) { if (e.LeftButton != MouseButtonState.Pressed) pageDragStart = null; return; }
            var position = e.GetPosition(PageOrderList);
            if (Math.Abs(position.X - pageDragStart.Value.X) < SystemParameters.MinimumHorizontalDragDistance
                && Math.Abs(position.Y - pageDragStart.Value.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            var item = pageDragItem;
            pageDragStart = null;
            if (PageOrderList.SelectedItems.Count != 1 || item?.IsSelected != true || !(item.DataContext is Models.DashboardPage page)) return;
            try { DragDrop.DoDragDrop(item, new DataObject("StartPage.DashboardPage", page), DragDropEffects.Move); }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Page order drag failed."); }
        }

        private void PageOrderList_DragOver(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent("StartPage.DashboardPage") ? DragDropEffects.Move : DragDropEffects.None;
            e.Handled = true;
        }

        private void PageOrderList_Drop(object sender, DragEventArgs e)
        {
            if (!(DataContext is StartPageViewModel model) || !(e.Data.GetData("StartPage.DashboardPage") is Models.DashboardPage page)) return;
            var target = ItemAt(e.OriginalSource as DependencyObject)?.DataContext as Models.DashboardPage;
            var destination = target == null ? model.Pages.Count - 1 : model.Pages.IndexOf(target);
            model.MovePageTo(page, destination);
            e.Handled = true;
        }

        // ----- Layout outline -----

        public sealed class OutlineItem
        {
            public string Text { get; set; }
            public List<OutlineItem> Children { get; } = new List<OutlineItem>();
            internal GridNodeViewModel Model { get; set; }
        }

        private GridNodeViewModel outlineSelection;

        internal static OutlineItem BuildOutline(GridNodeViewModel model, int depth = 0)
        {
            var node = model.GridNode;
            string text;
            if (model.IsLeaf) text = model.PanelLabel;
            else text = (string.IsNullOrEmpty(node.Name) ? (model.IsLayerGroup ? "Layers" : node.Orientation == Orientation.Horizontal ? "Columns" : "Rows") : node.Name) + " (" + node.Children.Count + ")";
            if (model.Parent != null) text += "  —  " + model.SizeDescription;
            var item = new OutlineItem { Text = text, Model = model };
            foreach (var child in model.ChildModels) item.Children.Add(BuildOutline(child, depth + 1));
            return item;
        }

        private void RefreshOutline()
        {
            if (!(DataContext is StartPageViewModel model) || model.RootNodeViewModel == null) return;
            OutlineTree.ItemsSource = new[] { BuildOutline(model.RootNodeViewModel) };
            foreach (var item in OutlineTree.Items) if (OutlineTree.ItemContainerGenerator.ContainerFromItem(item) is TreeViewItem container) container.IsExpanded = true;
            OutlineTree.UpdateLayout();
            ExpandAll(OutlineTree);
        }

        private static void ExpandAll(ItemsControl control)
        {
            foreach (var item in control.Items)
                if (control.ItemContainerGenerator.ContainerFromItem(item) is TreeViewItem container) { container.IsExpanded = true; container.UpdateLayout(); ExpandAll(container); }
        }

        private void ShowOutline_Click(object sender, RoutedEventArgs e)
        {
            CloseLayouts();
            OutlineCard.Visibility = Visibility.Visible;
            RefreshOutline();
        }

        private void CloseOutline()
        {
            if (outlineSelection != null) outlineSelection.IsHighlighted = false;
            outlineSelection = null;
            OutlineCard.Visibility = Visibility.Collapsed;
        }

        private void CloseOutline_Click(object sender, RoutedEventArgs e) => CloseOutline();

        private void OutlineTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            if (outlineSelection != null) outlineSelection.IsHighlighted = false;
            outlineSelection = (e.NewValue as OutlineItem)?.Model;
            if (outlineSelection != null) outlineSelection.IsHighlighted = true;
        }

        private void RunOnOutlineSelection(Func<GridNodeViewModel, ICommand> command)
        {
            var selected = outlineSelection;
            if (selected == null) return;
            Execute(command(selected));
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => { if (OutlineCard.Visibility == Visibility.Visible) { outlineSelection = null; RefreshOutline(); } }));
        }

        private void OutlineProperties_Click(object sender, RoutedEventArgs e) { if (outlineSelection != null) ShowPanelProperties(outlineSelection); }
        private void OutlineLock_Click(object sender, RoutedEventArgs e) => RunOnOutlineSelection(model => model.ToggleLockCommand);
        private void OutlineRemove_Click(object sender, RoutedEventArgs e) => RunOnOutlineSelection(model => model.RemovePanelCommand);

        // ----- Editors as single undo steps -----

        private LayoutHistory.State editorMark;

        // While an editor is open, automatic checkpoints wait; closing records its changes as one undo step.
        private void BeginEditorSession()
        {
            var history = (DataContext as StartPageViewModel)?.LayoutHistory;
            if (history?.Root == null) { editorMark = null; return; }
            history.Checkpoint(true);
            history.Paused = true;
            editorMark = history.Mark();
        }

        private void EndEditorSession()
        {
            var history = (DataContext as StartPageViewModel)?.LayoutHistory;
            editorMark = null;
            if (history == null) return;
            history.Paused = false;
            history.Checkpoint(true);
        }

        private void RevertEditor()
        {
            var history = (DataContext as StartPageViewModel)?.LayoutHistory;
            if (history?.Root != null && editorMark != null) history.RevertTo(editorMark);
        }

        private GridNodeViewModel panelPropertiesModel;

        internal void ShowPanelProperties(GridNodeViewModel model)
        {
            if (model == null) return;
            if (PanelPropertiesOverlay.Visibility == Visibility.Visible) ClosePanelProperties();
            if (AppearanceOverlay.Visibility == Visibility.Visible) CloseAppearance();
            BeginEditorSession();
            panelPropertiesModel = model;
            PanelPropertiesEditor.DataContext = model;
            model.RefreshMenus();
            PanelPropertiesOverlay.Visibility = Visibility.Visible;
            PanelPropertiesOverlay.Focus();
        }

        internal void ClosePanelProperties()
        {
            if (PanelPropertiesOverlay.Visibility != Visibility.Visible) return;
            // Move focus first so the last edited field commits its binding.
            PanelPropertiesOverlay.Focus();
            PanelPropertiesOverlay.Visibility = Visibility.Collapsed;
            PanelPropertiesEditor.DataContext = null;
            panelPropertiesModel = null;
            EndEditorSession();
            if (OutlineCard.Visibility == Visibility.Visible) { outlineSelection = null; RefreshOutline(); }
        }

        private void ClosePanelProperties_Click(object sender, RoutedEventArgs e) => ClosePanelProperties();

        private void RevertPanelProperties_Click(object sender, RoutedEventArgs e)
        {
            // Reverting rebuilds the page's panels, so the editor closes.
            PanelPropertiesOverlay.Focus();
            PanelPropertiesOverlay.Visibility = Visibility.Collapsed;
            PanelPropertiesEditor.DataContext = null;
            panelPropertiesModel = null;
            var history = (DataContext as StartPageViewModel)?.LayoutHistory;
            if (history != null) history.Paused = false;
            RevertEditor();
            editorMark = null;
        }

        private void PanelPropertiesOverlay_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) { ClosePanelProperties(); e.Handled = true; }
        }

        private void PanelPropertiesOverlay_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource == PanelPropertiesOverlay) { ClosePanelProperties(); e.Handled = true; }
        }

        private void PanelSizeBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            (sender as TextBox)?.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
            e.Handled = true;
        }

        private void RevertAppearance_Click(object sender, RoutedEventArgs e)
        {
            var mark = editorMark;
            AppearanceOverlay.Focus();
            AppearanceOverlay.Visibility = Visibility.Collapsed;
            if (appearanceEditor != null) appearanceEditor.DataContext = null;
            var history = (DataContext as StartPageViewModel)?.LayoutHistory;
            if (history != null) history.Paused = false;
            if (history?.Root != null && mark != null) history.RevertTo(mark);
            editorMark = null;
        }
    }
}
