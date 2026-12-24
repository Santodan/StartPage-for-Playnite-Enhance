using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PlayniteCommon.UI;

namespace LandingPage
{
    // based on https://stackoverflow.com/a/26143987
    public static class ScrollViewerHelper
    {
        public static readonly DependencyProperty UseHorizontalScrollingProperty = DependencyProperty.RegisterAttached(
            "UseHorizontalScrolling", typeof(bool), typeof(ScrollViewerHelper), new PropertyMetadata(default(bool), UseHorizontalScrollingChangedCallback));

        private static void UseHorizontalScrollingChangedCallback(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs dependencyPropertyChangedEventArgs)
        {
            ItemsControl itemsControl = dependencyObject as ItemsControl;

            if (itemsControl == null) throw new ArgumentException("Element is not an ItemsControl");

            itemsControl.PreviewMouseWheel -= HandleHorizontalMouseWheel;
            if ((bool)dependencyPropertyChangedEventArgs.NewValue)
                itemsControl.PreviewMouseWheel += HandleHorizontalMouseWheel;
        }

        private static void HandleHorizontalMouseWheel(object sender, MouseWheelEventArgs args)
        {
            if (!(sender is ItemsControl itemsControl) || !GetUseHorizontalScrolling(itemsControl)) return;
                ScrollViewer scrollViewer = itemsControl.FindVisualChildren<ScrollViewer>().FirstOrDefault();

                if (scrollViewer == null) return;

                // Let a card's metadata scroll vertically before handling the outer shelf wheel.
                var target = args.OriginalSource as DependencyObject;
                while (target != null && target != itemsControl)
                {
                    if (target is ScrollViewer nested && nested != scrollViewer && nested.ScrollableHeight > 0) return;
                    target = target is FrameworkContentElement content ? content.Parent
                        : target is System.Windows.Media.Visual ? System.Windows.Media.VisualTreeHelper.GetParent(target) : null;
                }

                double? scrollWidth = null;

                var itemCount = itemsControl.ItemsSource?.Cast<object>().Count() ?? 0;
                FrameworkElement container = null;
                for (int i = 0; i < itemCount; ++i)
                {
                    if (itemsControl.ItemContainerGenerator.ContainerFromIndex(i) is FrameworkElement element)
                    {
                        container = element;
                        break;
                    }
                }

                if (container is FrameworkElement)
                {
                    scrollWidth = container.ActualWidth + container.Margin.Left + container.Margin.Right;
                }

                var prev = scrollViewer.HorizontalOffset;

                if (scrollWidth is double delta)
                {
                    scrollViewer.ScrollToHorizontalOffset(Math.Round(Math.Max(0, scrollViewer.HorizontalOffset - delta * Math.Sign(args.Delta))));
                } else
                {
                    if (args.Delta < 0)
                    {
                        scrollViewer.LineLeft();
                    }
                    else
                    {
                        scrollViewer.LineRight();
                    }
                }

                args.Handled = true;

                bool begin = args.Delta > 0 && scrollViewer.HorizontalOffset == 0;
                bool end = args.Delta <= 0 && scrollViewer.HorizontalOffset >= scrollViewer.ExtentWidth - scrollViewer.ViewportWidth;

                if ((begin || end) && itemsControl.Parent is FrameworkElement parent)
                {
                    var e2 = new MouseWheelEventArgs(args.MouseDevice, args.Timestamp, args.Delta) { RoutedEvent = UIElement.MouseWheelEvent };
                    parent.RaiseEvent(e2);
                }

        }


        // A scroll viewer takes the wheel even when all of its content fits. This one then leaves it to the list around it.
        public static readonly DependencyProperty PassUnusedWheelProperty = DependencyProperty.RegisterAttached(
            "PassUnusedWheel", typeof(bool), typeof(ScrollViewerHelper), new PropertyMetadata(false, (sender, args) =>
            {
                if (!(sender is ScrollViewer viewer)) return;
                viewer.PreviewMouseWheel -= PassUnusedMouseWheel;
                if ((bool)args.NewValue) viewer.PreviewMouseWheel += PassUnusedMouseWheel;
            }));
        public static void SetPassUnusedWheel(ScrollViewer element, bool value) => element.SetValue(PassUnusedWheelProperty, value);
        public static bool GetPassUnusedWheel(ScrollViewer element) => (bool)element.GetValue(PassUnusedWheelProperty);

        private static void PassUnusedMouseWheel(object sender, MouseWheelEventArgs args)
        {
            var viewer = (ScrollViewer)sender;
            if (args.Handled || viewer.ScrollableHeight > 0 || !(System.Windows.Media.VisualTreeHelper.GetParent(viewer) is UIElement parent)) return;
            args.Handled = true;
            parent.RaiseEvent(new MouseWheelEventArgs(args.MouseDevice, args.Timestamp, args.Delta) { RoutedEvent = UIElement.MouseWheelEvent });
        }

        public static void SetUseHorizontalScrolling(ItemsControl element, bool value)
        {
            element.SetValue(UseHorizontalScrollingProperty, value);
        }

        public static bool GetUseHorizontalScrolling(ItemsControl element)
        {
            return (bool)element.GetValue(UseHorizontalScrollingProperty);
        }
    }
}
