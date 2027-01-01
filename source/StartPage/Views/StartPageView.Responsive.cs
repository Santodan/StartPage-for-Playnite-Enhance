using LandingPage.Models;
using LandingPage.ViewModels;
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace LandingPage.Views
{
    // Step 26.3: tells the view model how large the dashboard is and where, so it can choose the page's layout, and the Layouts card.
    public partial class StartPageView
    {
        private Window layoutWindow;
        private StartPageViewModel layoutModel;

        private void HookResponsive()
        {
            // The area around the scroll bar: showing or hiding the bar never changes this size, so a layout cannot switch itself back.
            StartPageScrollViewer.SizeChanged += (sender, args) => { UpdateLayoutArea(); UpdateLayoutPreview(); };
            Loaded += (sender, args) => { AttachLayoutWindow(true); UpdateLayoutArea(); };
            Unloaded += (sender, args) => { AttachLayoutWindow(false); CloseLayouts(); };
        }

        private void AttachLayoutWindow(bool attach)
        {
            if (layoutWindow != null)
            {
                layoutWindow.StateChanged -= LayoutWindowChanged;
                layoutWindow.LocationChanged -= LayoutWindowMoved;
                layoutWindow.DpiChanged -= LayoutWindowScaled;
            }
            layoutWindow = attach ? Window.GetWindow(this) : null;
            if (layoutWindow == null) return;
            layoutWindow.StateChanged += LayoutWindowChanged;
            layoutWindow.LocationChanged += LayoutWindowMoved;
            layoutWindow.DpiChanged += LayoutWindowScaled;
        }

        private void LayoutWindowChanged(object sender, EventArgs e) => UpdateLayoutArea();
        // Raised for every pixel the window moves: only the monitor can have changed.
        private void LayoutWindowMoved(object sender, EventArgs e) { if (layoutModel?.SelectedPage?.Layouts.Count > 0) UpdateLayoutArea(); }
        private void LayoutWindowScaled(object sender, DpiChangedEventArgs e) => UpdateLayoutArea();

        private void UpdateLayoutArea()
        {
            if (layoutModel == null || !IsLoaded || layoutWindow == null || layoutWindow.WindowState == WindowState.Minimized) return;
            layoutModel.UpdateLayoutArea(new LayoutEnvironment
            {
                Width = Math.Round(StartPageScrollViewer.ActualWidth), Height = Math.Round(StartPageScrollViewer.ActualHeight),
                Maximized = layoutWindow.WindowState == WindowState.Maximized, Monitor = MonitorOf(layoutWindow),
                Scale = Math.Round(VisualTreeHelper.GetDpi(this).DpiScaleX * 100)
            });
        }

        private void WatchLayouts(StartPageViewModel model)
        {
            if (layoutModel != null) layoutModel.PropertyChanged -= LayoutModelChanged;
            layoutModel = model;
            if (layoutModel == null) return;
            layoutModel.PropertyChanged += LayoutModelChanged;
            UpdateLayoutArea();
        }

        private void LayoutModelChanged(object sender, PropertyChangedEventArgs args)
        {
            if (args.PropertyName == nameof(StartPageViewModel.IsEditMode) && !layoutModel.IsEditMode) CloseLayouts();
            if (args.PropertyName == nameof(StartPageViewModel.ShownLayout) || args.PropertyName == nameof(StartPageViewModel.LayoutStatus)) UpdateLayoutPreview();
        }

        // ----- Layouts card -----

        private void ShowLayouts_Click(object sender, RoutedEventArgs e)
        {
            CloseOutline();
            UpdateLayoutArea();
            LayoutsCard.Visibility = Visibility.Visible;
        }

        private void CloseLayouts_Click(object sender, RoutedEventArgs e) => CloseLayouts();
        internal void CloseLayouts()
        {
            LayoutsCard.Visibility = Visibility.Collapsed;
            LayoutPreviewToggle.IsChecked = false;
            UpdateLayoutPreview();
        }

        private void LayoutPreview_Changed(object sender, RoutedEventArgs e) => UpdateLayoutPreview();

        // Narrows the page (not the window) to the widest size the edited layout is used at.
        private void UpdateLayoutPreview()
        {
            var layout = layoutModel?.ShownLayout;
            var width = LayoutPreviewToggle.IsChecked == true && layout != null ? (layout.MaxWidth > 0 ? layout.MaxWidth - 1 : layout.MinWidth) : 0;
            if (width > 0) PagesHost.MaxWidth = Math.Max(200, width);
            else PagesHost.ClearValue(MaxWidthProperty);
        }

        private void LayoutUseWidth_Click(object sender, RoutedEventArgs e)
        {
            if (layoutModel?.ShownLayout is PageLayout layout) layout.MaxWidth = Math.Round(StartPageScrollViewer.ActualWidth) + 1;
        }

        // Starts from how the background is placed now.
        private void LayoutFraming_Click(object sender, RoutedEventArgs e)
        {
            if (layoutModel?.ShownLayout is PageLayout layout && layout.OwnFraming) layout.TakeFraming(layoutModel.Settings?.Settings?.BackgroundAppearance);
        }

        private void LayoutUseMonitor_Click(object sender, RoutedEventArgs e)
        {
            if (!(layoutModel?.ShownLayout is PageLayout layout)) return;
            layout.Monitor = layout.Monitor == null && layoutWindow != null ? MonitorOf(layoutWindow) : null;
        }

        // ----- Monitor -----

        private static string MonitorOf(Window window)
        {
            var handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero) return null;
            var info = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
            return GetMonitorInfo(MonitorFromWindow(handle, 2), ref info) ? info.Device : null; // 2 = nearest
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct MonitorInfo
        {
            public int Size;
            public int Left, Top, Right, Bottom, WorkLeft, WorkTop, WorkRight, WorkBottom;
            public uint Flags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Device;
        }
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr handle, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetMonitorInfoW")] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    }
}
