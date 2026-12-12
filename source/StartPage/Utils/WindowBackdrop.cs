using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace LandingPage.Utils
{
    public enum WindowBackdropKind { Off, Mica, Acrylic, MicaAlt }

    // Step 25.7: a see-through Windows 11 backdrop (Mica, Acrylic or Mica Alt) for Playnite's main window, switched on and
    // off without a restart. Playnite's window is not a layered window (AllowsTransparency cannot change after it is
    // shown), so this uses the DWM system backdrop instead: the frame is extended over the whole client area, WPF clears
    // to transparent, and the theme's window background brush is made partly transparent. Restore() puts everything back.
    public static class WindowBackdrop
    {
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20, DWMWA_SYSTEMBACKDROP_TYPE = 38;
        // Brushes Playnite themes paint the main window with.
        internal static readonly string[] ThemeBrushKeys = { "WindowBackgourndBrush" };
        [StructLayout(LayoutKind.Sequential)] private struct Margins { public int Left, Right, Top, Bottom; }
        [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
        [DllImport("dwmapi.dll")] private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins margins);

        private sealed class State
        {
            public Color CompositionColor;
            public readonly Dictionary<string, object> Resources = new Dictionary<string, object>();
            public WindowBackdropKind Kind;
        }
        private static readonly ConditionalWeakTable<Window, State> states = new ConditionalWeakTable<Window, State>();
        private static readonly object Missing = new object();

        private static int? build;
        // Windows build number (Environment.OSVersion is capped at 6.2 for apps without a manifest).
        public static int WindowsBuild
        {
            get
            {
                if (build.HasValue) return build.Value;
                try
                {
                    using (var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                        build = int.TryParse(key?.GetValue("CurrentBuildNumber") as string, out var number) ? number : 0;
                }
                catch (Exception ex) when (ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is System.IO.IOException) { build = 0; }
                return build.Value;
            }
        }
        // DWMWA_SYSTEMBACKDROP_TYPE needs Windows 11 22H2 (build 22621).
        public static bool IsSupported => WindowsBuild >= 22621;
        public static bool IsApplied(Window window) => window != null && states.TryGetValue(window, out _);

        // Applies (or with Off removes) the backdrop and returns a short status for the settings.
        public static string Apply(Window window, WindowBackdropKind kind, double themeOpacity, bool dark)
        {
            if (window == null) return "Playnite's main window was not found.";
            if (kind == WindowBackdropKind.Off) { Restore(window); return "Off."; }
            if (!IsSupported) { Restore(window); return "Not available: needs Windows 11 version 22H2 or later."; }
            var handle = new WindowInteropHelper(window).Handle;
            var source = handle == IntPtr.Zero ? null : HwndSource.FromHwnd(handle);
            if (source?.CompositionTarget == null) return "Waiting for Playnite's window.";
            try
            {
                if (!states.TryGetValue(window, out var state))
                {
                    state = new State { CompositionColor = source.CompositionTarget.BackgroundColor };
                    foreach (var key in ThemeBrushKeys) state.Resources[key] = window.Resources.Contains(key) ? window.Resources[key] : Missing;
                    states.Add(window, state);
                }
                state.Kind = kind;
                source.CompositionTarget.BackgroundColor = Colors.Transparent;
                var margins = new Margins { Left = -1, Right = -1, Top = -1, Bottom = -1 };
                DwmExtendFrameIntoClientArea(handle, ref margins);
                var darkMode = dark ? 1 : 0; DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));
                var type = kind == WindowBackdropKind.Mica ? 2 : kind == WindowBackdropKind.Acrylic ? 3 : 4;
                var result = DwmSetWindowAttribute(handle, DWMWA_SYSTEMBACKDROP_TYPE, ref type, sizeof(int));
                // Theme brushes: the same color, partly transparent.
                foreach (var key in ThemeBrushKeys)
                {
                    var original = state.Resources[key] != Missing ? state.Resources[key] as Brush : null;
                    if (original == null) { window.Resources.Remove(key); original = window.TryFindResource(key) as Brush; }
                    window.Resources[key] = Translucent(original, themeOpacity);
                }
                window.SetCurrentValue(Control.BackgroundProperty, Translucent(window.Background, themeOpacity));
                return result == 0 ? "On: " + Name(kind) + "." : "Windows refused the backdrop (error 0x" + result.ToString("X8") + ").";
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is InvalidOperationException)
            {
                LandingPageExtension.logger?.Warn(ex, "Window backdrop could not be applied.");
                Restore(window);
                return "Not available on this system.";
            }
        }

        public static void Restore(Window window)
        {
            if (window == null || !states.TryGetValue(window, out var state)) return;
            states.Remove(window);
            try
            {
                var handle = new WindowInteropHelper(window).Handle;
                var source = handle == IntPtr.Zero ? null : HwndSource.FromHwnd(handle);
                if (source?.CompositionTarget != null) source.CompositionTarget.BackgroundColor = state.CompositionColor;
                if (handle != IntPtr.Zero && IsSupported)
                {
                    var type = 0; DwmSetWindowAttribute(handle, DWMWA_SYSTEMBACKDROP_TYPE, ref type, sizeof(int));
                    var margins = new Margins(); DwmExtendFrameIntoClientArea(handle, ref margins);
                }
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException || ex is InvalidOperationException) { LandingPageExtension.logger?.Warn(ex, "Window backdrop could not be removed."); }
            foreach (var pair in state.Resources) { if (pair.Value == Missing) window.Resources.Remove(pair.Key); else window.Resources[pair.Key] = pair.Value; }
            window.InvalidateProperty(Control.BackgroundProperty);
        }

        public static Brush Translucent(Brush brush, double opacity)
        {
            opacity = double.IsNaN(opacity) ? .35 : Math.Max(0, Math.Min(1, opacity));
            if (brush is SolidColorBrush solid) { var color = solid.Color; color.A = (byte)Math.Round(color.A * opacity); var result = new SolidColorBrush(color); result.Freeze(); return result; }
            if (brush == null) { var empty = new SolidColorBrush(Color.FromArgb((byte)Math.Round(255 * opacity), 0x20, 0x20, 0x20)); empty.Freeze(); return empty; }
            var copy = brush.CloneCurrentValue(); copy.Opacity = brush.Opacity * opacity; copy.Freeze(); return copy;
        }

        private static string Name(WindowBackdropKind kind) => kind == WindowBackdropKind.MicaAlt ? "Mica Alt" : kind.ToString();
    }
}
