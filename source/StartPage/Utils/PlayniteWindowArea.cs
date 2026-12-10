using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LandingPage.Utils
{
    // Step 25.6: where content can be shown over Playnite's whole main window (the grid that also hosts the shared
    // background), and how far to stay away from Playnite's sidebar and top bar. Used by the shared background, the
    // startup and page intros and transition media.
    public static class PlayniteWindowArea
    {
        public static Window MainWindow()
        {
            var app = Application.Current; if (app == null) return null;
            foreach (Window window in app.Windows) if (window.Name == "WindowMain") return window;
            return app.MainWindow;
        }

        // The window's outer grid: it spans the sidebar, the top bar and the content.
        // Same lookup as the shared background (LandingPageExtension.SetGlobalBackground).
        public static Grid RootGrid(Window window) => window == null ? null : PlayniteCommon.UI.UiHelper.FindVisualChildren<Grid>(window).FirstOrDefault();

        // Margins inside `host` that leave out the sidebar and/or the top bar, measured from Playnite's content view
        // (PART_ContentView). Zero margins when the theme has no such part or nothing is excluded.
        public static Thickness Exclusions(FrameworkElement host,bool excludeSidebar,bool excludeTopBar)
        {
            var margin = new Thickness();
            if (host == null || (!excludeSidebar && !excludeTopBar) || host.ActualWidth <= 0 || host.ActualHeight <= 0) return margin;
            try
            {
                var window = Window.GetWindow(host);
                var content = window == null ? null : Part(window,"PART_ContentView");
                if (content == null || content.ActualWidth <= 0 || content.ActualHeight <= 0) return margin;
                var area = new Rect(0,0,host.ActualWidth,host.ActualHeight);
                var bounds = content.TransformToVisual(host).TransformBounds(new Rect(content.RenderSize)); bounds.Intersect(area);
                if (bounds.IsEmpty) return margin;
                if (excludeSidebar) { margin.Left = bounds.Left; margin.Right = Math.Max(0,host.ActualWidth - bounds.Right); margin.Bottom = Math.Max(0,host.ActualHeight - bounds.Bottom); }
                if (excludeTopBar) margin.Top = bounds.Top;
            }
            catch (InvalidOperationException) { }
            return margin;
        }

        public static FrameworkElement Part(DependencyObject parent,string name)
        {
            for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
            {
                var child = VisualTreeHelper.GetChild(parent,index);
                if (child is FrameworkElement element && element.Name == name) return element;
                var found = Part(child,name); if (found != null) return found;
            }
            return null;
        }

        // Puts `element` on top of the whole window (spanning every row and column of the root grid). Returns false when
        // the window has no grid to host it.
        public static bool Mount(Window window,FrameworkElement element)
        {
            var grid = RootGrid(window); if (grid == null || element == null) return false;
            if (element.Parent is Panel old) old.Children.Remove(element);
            Grid.SetRow(element,0); Grid.SetColumn(element,0);
            Grid.SetRowSpan(element,Math.Max(1,grid.RowDefinitions.Count)); Grid.SetColumnSpan(element,Math.Max(1,grid.ColumnDefinitions.Count));
            Panel.SetZIndex(element,int.MaxValue); // same level as the background's separator lines; added later, so drawn above them
            grid.Children.Add(element);
            return true;
        }
    }
}
