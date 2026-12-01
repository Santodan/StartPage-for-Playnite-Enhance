using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace LandingPage.Utils
{
    // Diagnose host sizing and keep the normal window at the size the user chose. Another extension (PS5-Experience-Core)
    // fits Playnite's main window to the full monitor on every Windows display change (monitor wake/reconnect, input
    // switch), also in Desktop mode; this puts back the last size the user settled on when that happens.
    internal sealed class HostWindowDiagnostics : IDisposable
    {
        private readonly LandingPageExtension plugin;
        private readonly Window window;
        private readonly DispatcherTimer settled, remember;
        private HwndSource source;
        private bool disposed, userSizing;
        private string pendingReason;
        private DateTime displayChangeUntil;
        // The last normal-window bounds the user settled on (WPF units) and the device scale they were measured at.
        private Rect keptBounds = Rect.Empty;
        private double keptScaleX = 1,keptScaleY = 1;
        private bool restorePending,restoring;
        // True when a normal window was stretched to exactly the monitor bounds from a smaller size the user kept.
        internal static bool ShouldRestoreBounds(Rect kept,Rect current,Rect monitor,WindowState state,bool userSizing)
        {
            if(userSizing || state != WindowState.Normal || kept.IsEmpty || current.IsEmpty || monitor.IsEmpty || kept.Width <= 0 || kept.Height <= 0 || monitor.Width <= 0 || monitor.Height <= 0) return false;
            var wasSmaller = kept.Width < monitor.Width-8 || kept.Height < monitor.Height-8;
            return FillsMonitor(current,monitor) && wasSmaller;
        }
        internal static bool FillsMonitor(Rect current,Rect monitor) =>
            !current.IsEmpty && !monitor.IsEmpty && Math.Abs(current.Left-monitor.Left) <= 2 && Math.Abs(current.Top-monitor.Top) <= 2 && Math.Abs(current.Width-monitor.Width) <= 2 && Math.Abs(current.Height-monitor.Height) <= 2;
        private bool Enabled => plugin.SettingsViewModel?.Settings?.EnableDashboardDiagnostics == true;
        private bool GuardEnabled
        {
            get
            {
                if(plugin.SettingsViewModel?.Settings?.PreserveWindowedStartupSize != true) return false;
                try { return plugin.PlayniteApi?.ApplicationInfo?.Mode != Playnite.SDK.ApplicationMode.Fullscreen; } catch(Exception) { return true; }
            }
        }
        internal HostWindowDiagnostics(LandingPageExtension plugin,Window window)
        {
            this.plugin = plugin; this.window = window;
            settled = new DispatcherTimer(DispatcherPriority.Background,window.Dispatcher) { Interval = TimeSpan.FromMilliseconds(600) };
            settled.Tick += Settled;
            // Bounds are only kept once they stop changing, so the in-between steps of a resize are never kept.
            remember = new DispatcherTimer(DispatcherPriority.Background,window.Dispatcher) { Interval = TimeSpan.FromMilliseconds(700) };
            remember.Tick += RememberTick;
            window.SourceInitialized += SourceInitialized;
            window.SizeChanged += SizeChanged; window.LocationChanged += LocationChanged; window.StateChanged += StateChanged; window.Closed += Closed;
            WindowSizer.Applied += SizeApplied;
            Attach(); Snapshot("attached");
        }
        private void SizeApplied(Window target) { if(ReferenceEquals(target,window)) { remember.Stop(); Remember(true); } }
        private void SourceInitialized(object sender,EventArgs args) => Attach();
        private void Attach()
        {
            if(source != null || disposed) return;
            source = PresentationSource.FromVisual(window) as HwndSource;
            source?.AddHook(Message);
            Remember(false);
        }
        private Rect CurrentBounds() => new Rect(window.Left,window.Top,window.ActualWidth,window.ActualHeight);
        // Monitor bounds (WPF units) of the monitor showing the window.
        private Rect MonitorBounds(out Matrix scale)
        {
            scale = source?.CompositionTarget?.TransformToDevice ?? Matrix.Identity;
            if(source == null || source.IsDisposed || scale.M11 <= 0 || scale.M22 <= 0) return Rect.Empty;
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if(!GetMonitorInfo(MonitorFromWindow(source.Handle,2),ref info)) return Rect.Empty;
            return new Rect(info.Bounds.Left/scale.M11,info.Bounds.Top/scale.M22,(info.Bounds.Right-info.Bounds.Left)/scale.M11,(info.Bounds.Bottom-info.Bounds.Top)/scale.M22);
        }
        // Keeps the current normal bounds. Automatic full-monitor bounds are only kept when the user made them (drag).
        private void Remember(bool byUser)
        {
            if(disposed || restoring || source == null || window.WindowState != WindowState.Normal || window.ActualWidth <= 0 || window.ActualHeight <= 0) return;
            var current = CurrentBounds(); var monitor = MonitorBounds(out var scale);
            if(!byUser && FillsMonitor(current,monitor) && !keptBounds.IsEmpty) return;
            keptBounds = current; keptScaleX = scale.M11 <= 0 ? 1 : scale.M11; keptScaleY = scale.M22 <= 0 ? 1 : scale.M22;
        }
        private void RememberTick(object sender,EventArgs args) { remember.Stop(); if(!userSizing) Remember(false); }
        private void LocationChanged(object sender,EventArgs args) { if(!restoring && !userSizing) { remember.Stop(); remember.Start(); } }
        private IntPtr Message(IntPtr hwnd,int message,IntPtr wParam,IntPtr lParam,ref bool handled)
        {
            // Never consume the message or change the suggested rectangle.
            if(disposed) return IntPtr.Zero;
            if(message == 0x0231) userSizing = true;
            else if(message == 0x0232) { userSizing = false; remember.Stop(); Remember(true); }
            if(!Enabled) return IntPtr.Zero;
            try
            {
                switch(message)
                {
                    case 0x0231: Snapshot("user move/resize started"); break;
                    case 0x0232: Schedule("user move/resize finished"); break;
                    case 0x007E:
                        displayChangeUntil = DateTime.UtcNow.AddSeconds(4);
                        var size = unchecked((uint)lParam.ToInt64());
                        Snapshot("WM_DISPLAYCHANGE pixels="+(size & 0xffff)+"x"+(size >> 16)); Schedule("display change settled"); break;
                    case 0x02E0:
                        displayChangeUntil = DateTime.UtcNow.AddSeconds(4);
                        var dpi = unchecked((uint)wParam.ToInt64());
                        var suggested = Marshal.PtrToStructure<NativeRect>(lParam);
                        Snapshot("WM_DPICHANGED dpi="+(dpi & 0xffff)+"x"+(dpi >> 16)+", suggestedPixels="+suggested); Schedule("DPI change settled"); break;
                    case 0x0218: Snapshot("WM_POWERBROADCAST event=0x"+wParam.ToInt64().ToString("X")); Schedule("power event settled"); break;
                    case 0x001A: Schedule("system settings changed"); break;
                    case 0x0046:
                        if(!userSizing && DateTime.UtcNow < displayChangeUntil)
                        {
                            var position = Marshal.PtrToStructure<WindowPosition>(lParam);
                            if((position.Flags & 1) == 0) Snapshot("WM_WINDOWPOSCHANGING proposedPixels="+position.Width+"x"+position.Height+", flags=0x"+position.Flags.ToString("X"));
                        }
                        break;
                }
            }
            catch(Exception ex) { System.Diagnostics.Debug.WriteLine("StartPage window diagnostics: "+ex.Message); }
            return IntPtr.Zero;
        }
        private void SizeChanged(object sender,SizeChangedEventArgs args)
        {
            if(!restoring && !userSizing) { remember.Stop(); remember.Start(); }
            ScheduleRestore();
            if(!Enabled) return;
            if(!settled.IsEnabled) ExtensionDiagnostics.RecordAsync(plugin,"Host window size changed: previousDip="+args.PreviousSize+", newDip="+args.NewSize+", userSizing="+userSizing+".");
            Schedule("resize settled");
        }
        private void ScheduleRestore()
        {
            if(restoring || restorePending || disposed || keptBounds.IsEmpty) return;
            restorePending = true;
            window.Dispatcher.BeginInvoke(new Action(() => {
                restorePending = false;
                try { RestoreIfStretched(); } catch(Exception ex) { LandingPageExtension.logger?.Warn(ex,"Unable to restore the Playnite window size."); }
            }),DispatcherPriority.Loaded);
        }
        private void RestoreIfStretched()
        {
            if(disposed || restoring || source == null || source.IsDisposed || !GuardEnabled) return;
            var monitor = MonitorBounds(out var scale); var current = CurrentBounds();
            if(!ShouldRestoreBounds(keptBounds,current,monitor,window.WindowState,userSizing)) return;
            // The kept size in physical pixels, shown at the current scale; same place when it still fits, else centered.
            var wanted = new Size(keptBounds.Width*keptScaleX/scale.M11,keptBounds.Height*keptScaleY/scale.M22);
            var work = WindowSizer.WorkArea(window,new Vector(scale.M11,scale.M22));
            var anchor = Math.Abs(keptScaleX-scale.M11) < .001 && Math.Abs(keptScaleY-scale.M22) < .001 && work.IntersectsWith(keptBounds) ? keptBounds : Rect.Empty;
            var bounds = WindowSizer.Fit(anchor,wanted,work);
            remember.Stop(); restoring = true;
            try
            {
                ExtensionDiagnostics.RecordAsync(plugin,"Window size safeguard: restoring "+bounds+" after an automatic full-monitor resize to "+current+".");
                window.SetCurrentValue(Window.LeftProperty,bounds.Left); window.SetCurrentValue(Window.TopProperty,bounds.Top);
                window.SetCurrentValue(Window.WidthProperty,bounds.Width); window.SetCurrentValue(Window.HeightProperty,bounds.Height);
            }
            finally { restoring = false; }
        }
        private void StateChanged(object sender,EventArgs args)
        {
            remember.Stop();
            if(window.WindowState == WindowState.Normal) ScheduleRestore();
            if(Enabled) { Snapshot("window state changed"); Schedule("state change settled"); }
        }
        private void Schedule(string reason)
        {
            if(!Enabled || disposed) return;
            pendingReason = reason; settled.Stop(); settled.Start();
        }
        private void Settled(object sender,EventArgs args) { settled.Stop(); Snapshot(pendingReason); }
        private void Snapshot(string reason)
        {
            if(!Enabled || disposed) return;
            try
            {
                var transform = source?.CompositionTarget?.TransformToDevice ?? System.Windows.Media.Matrix.Identity;
                var handle = source?.Handle ?? IntPtr.Zero;
                GetWindowRect(handle,out var rectangle);
                var monitor = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
                GetMonitorInfo(MonitorFromWindow(handle,2),ref monitor);
                var settings = plugin.SettingsViewModel.Settings;
                ExtensionDiagnostics.RecordAsync(plugin,string.Format(CultureInfo.InvariantCulture,
                    "Host window snapshot: reason={0}; state={1}; boundsDip={2:0.##},{3:0.##} {4:0.##}x{5:0.##}; restoreDip={6}; nativePixels={7}; scale={8:0.###}x{9:0.###}; monitorPixels={10}; workPixels={11}; sizeToContent={12}; minDip={13}x{14}; maxDip={15}x{16}; desiredDip={17}; userSizing={18}; startPageLoaded={19}; fixedGrid={20}; gridHeight={21}.",
                    reason,window.WindowState,window.Left,window.Top,window.ActualWidth,window.ActualHeight,window.RestoreBounds,
                    rectangle,transform.M11,transform.M22,monitor.Bounds,monitor.Work,window.SizeToContent,window.MinWidth,window.MinHeight,
                    window.MaxWidth,window.MaxHeight,window.DesiredSize,userSizing,plugin.startPageView?.IsLoaded == true,settings.FixGridSize,settings.FixedGridHeight));
            }
            catch(Exception ex) { System.Diagnostics.Debug.WriteLine("StartPage window snapshot: "+ex.Message); }
        }
        private void Closed(object sender,EventArgs args) => Dispose();
        public void Dispose()
        {
            if(disposed) return; disposed = true; settled.Stop(); settled.Tick -= Settled; remember.Stop(); remember.Tick -= RememberTick; WindowSizer.Applied -= SizeApplied;
            window.SourceInitialized -= SourceInitialized; window.SizeChanged -= SizeChanged; window.LocationChanged -= LocationChanged; window.StateChanged -= StateChanged; window.Closed -= Closed;
            if(source != null && !source.IsDisposed) source.RemoveHook(Message); source = null;
        }
        [StructLayout(LayoutKind.Sequential)] private struct NativeRect
        {
            public int Left,Top,Right,Bottom;
            public override string ToString() => Left+","+Top+" "+(Right-Left)+"x"+(Bottom-Top);
        }
        [StructLayout(LayoutKind.Sequential)] private struct WindowPosition { public IntPtr Window,After; public int X,Y,Width,Height; public uint Flags; }
        [StructLayout(LayoutKind.Sequential)] private struct MonitorInfo { public int Size; public NativeRect Bounds,Work; public uint Flags; }
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr handle,out NativeRect rectangle);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr handle,uint flags);
        [DllImport("user32.dll",CharSet = CharSet.Auto)] private static extern bool GetMonitorInfo(IntPtr monitor,ref MonitorInfo info);
    }
}
