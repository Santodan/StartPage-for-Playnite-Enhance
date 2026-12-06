using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

namespace LandingPage.Controls
{
    // Owner report (step 25.3): when a StartPage drop-down list or context menu reached past the Playnite window, the part outside
    // could not be clicked (its scroll bar included) and the list then stayed stuck until another field was focused.
    // StartPage's own drop-downs and menus are therefore kept inside the Playnite window: a drop-down opens above its box when there
    // is more room there and is never taller than the room on that side; a context menu is moved back inside the window.
    // Only controls that belong to StartPage are changed (an ancestor from this assembly), never Playnite's or other extensions'.
    public static class PopupFit
    {
        private const double Margin = 6, MinimumHeight = 90;
        private static bool registered;
        private static readonly DependencyProperty OriginalMaxProperty = DependencyProperty.RegisterAttached("OriginalMax", typeof(double), typeof(PopupFit), new PropertyMetadata(double.NaN));
        private static readonly DependencyProperty MenuShiftProperty = DependencyProperty.RegisterAttached("MenuShift", typeof(Vector?), typeof(PopupFit), new PropertyMetadata(null));
        // Undo the move and height limit when the menu closes, so the next opening starts from the menu's own values.
        private static void RestoreMenu(ContextMenu menu)
        {
            if (menu?.GetValue(MenuShiftProperty) is Vector shift)
            {
                menu.HorizontalOffset -= shift.X; menu.VerticalOffset -= shift.Y;
                menu.ClearValue(FrameworkElement.MaxHeightProperty); menu.ClearValue(MenuShiftProperty);
            }
        }
        private static readonly DependencyProperty OriginalPlacementProperty = DependencyProperty.RegisterAttached("OriginalPlacement", typeof(PlacementMode?), typeof(PopupFit), new PropertyMetadata(null));

        public static void Register()
        {
            if (registered) return;
            registered = true;
            EventManager.RegisterClassHandler(typeof(ComboBox), UIElement.PreviewMouseLeftButtonDownEvent, new RoutedEventHandler((sender, args) => Prepare(sender as ComboBox)), true);
            EventManager.RegisterClassHandler(typeof(ComboBox), UIElement.PreviewKeyDownEvent, new RoutedEventHandler((sender, args) => Prepare(sender as ComboBox)), true);
            EventManager.RegisterClassHandler(typeof(ContextMenu), ContextMenu.OpenedEvent, new RoutedEventHandler((sender, args) => FitMenu(sender as ContextMenu)), true);
            EventManager.RegisterClassHandler(typeof(ContextMenu), ContextMenu.ClosedEvent, new RoutedEventHandler((sender, args) => RestoreMenu(sender as ContextMenu)), true);
        }

        // True for elements inside StartPage's own views and editors.
        public static bool BelongsToStartPage(DependencyObject element)
        {
            var assembly = typeof(PopupFit).Assembly;
            for (var current = element; current != null; current = current is Visual || current is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(current) ?? LogicalTreeHelper.GetParent(current) : LogicalTreeHelper.GetParent(current))
                if (current.GetType().Assembly == assembly) return true;
            return false;
        }

        // Runs before a drop-down opens (click or keyboard), so its height and side are set before it appears.
        private static void Prepare(ComboBox box)
        {
            if (box == null || box.IsDropDownOpen || !BelongsToStartPage(box)) return;
            try { Fit(box); }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex, "Unable to fit a drop-down inside the window."); }
        }

        public static void Fit(ComboBox box)
        {
            var window = Window.GetWindow(box);
            if (window == null || !box.IsLoaded || window.ActualHeight <= 0) return;
            if (double.IsNaN((double)box.GetValue(OriginalMaxProperty))) box.SetValue(OriginalMaxProperty, box.MaxDropDownHeight);
            var original = (double)box.GetValue(OriginalMaxProperty);
            var content = window.Content as Visual ?? window;
            var bounds = box.TransformToAncestor(content).TransformBounds(new Rect(0, 0, box.ActualWidth, box.ActualHeight));
            var height = (content as FrameworkElement)?.ActualHeight ?? window.ActualHeight;
            var below = height - bounds.Bottom - Margin; var above = bounds.Top - Margin;
            var popup = box.Template?.FindName("PART_Popup", box) as Popup;
            var wanted = double.IsInfinity(original) || double.IsNaN(original) ? SystemParameters.PrimaryScreenHeight / 3 : original;
            var openAbove = below < Math.Min(wanted, 200) && above > below;
            if (popup != null)
            {
                if (popup.GetValue(OriginalPlacementProperty) == null) popup.SetValue(OriginalPlacementProperty, (PlacementMode?)popup.Placement);
                popup.Placement = openAbove ? PlacementMode.Top : (PlacementMode)popup.GetValue(OriginalPlacementProperty);
            }
            var room = openAbove && popup != null ? above : below;
            box.MaxDropDownHeight = Math.Max(MinimumHeight, Math.Min(wanted, room));
        }

        // Context menus open at the pointer: after they open, move them back inside the window (and limit their height).
        private static void FitMenu(ContextMenu menu)
        {
            if (menu == null || !BelongsToStartPage(menu.PlacementTarget ?? menu)) return;
            menu.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
            {
                try
                {
                    var target = menu.PlacementTarget as Visual;
                    var window = target == null ? null : Window.GetWindow(target);
                    if (window == null || !menu.IsOpen || menu.ActualHeight <= 0 || !(window.Content is FrameworkElement content) || PresentationSource.FromVisual(menu) == null || PresentationSource.FromVisual(content) == null) return;
                    var limit = Math.Max(MinimumHeight, content.ActualHeight - 2 * Margin);
                    if (menu.ActualHeight > limit) { menu.MaxHeight = limit; menu.SetValue(MenuShiftProperty, new Vector()); }
                    // Screen positions, converted to device-independent units of the window.
                    var windowTop = content.PointToScreen(new Point(0, 0)); var windowBottom = content.PointToScreen(new Point(content.ActualWidth, content.ActualHeight));
                    var menuTop = menu.PointToScreen(new Point(0, 0)); var menuBottom = menu.PointToScreen(new Point(menu.ActualWidth, Math.Min(menu.ActualHeight, limit)));
                    var scale = PresentationSource.FromVisual(content).CompositionTarget.TransformToDevice;
                    double dx = 0, dy = 0;
                    if (menuBottom.Y > windowBottom.Y) dy = (windowBottom.Y - menuBottom.Y) / scale.M22 - Margin;
                    if (menuTop.Y + dy * scale.M22 < windowTop.Y) dy = (windowTop.Y - menuTop.Y) / scale.M22 + Margin;
                    if (menuBottom.X > windowBottom.X) dx = (windowBottom.X - menuBottom.X) / scale.M11 - Margin;
                    if (menuTop.X + dx * scale.M11 < windowTop.X) dx = (windowTop.X - menuTop.X) / scale.M11 + Margin;
                    if (dx != 0 || dy != 0)
                    {
                        menu.HorizontalOffset += dx; menu.VerticalOffset += dy;
                        menu.SetValue(MenuShiftProperty, new Vector(dx, dy));
                    }
                }
                catch (Exception ex) { LandingPageExtension.logger?.Debug(ex, "Unable to fit a context menu inside the window."); }
            }));
        }
    }
}
