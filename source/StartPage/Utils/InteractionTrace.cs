using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace LandingPage.Utils
{
    // Step 26.2 (owner report: menus and hovering feel sluggish): measures them for the debug log, only while it is on with the
    // topic Menus and hovering. Lines start with "Menu timing", "Mouse timing" or "Memory".
    internal static class InteractionTrace
    {
        private const int LateMs = 50, SummarySeconds = 10, MemorySeconds = 60;
        private static readonly Stopwatch clock = Stopwatch.StartNew();
        private static bool registered;
        private static Window window;
        private static DispatcherTimer timer;
        private static long rightClickAt = -1, movesSince, lastMemory;
        private static int moves, lateMoves, itemsEntered;
        private static double moveSum, moveMax, itemSum, itemMax;
        private static long menuOpenedAt;

        private static Settings.DebugLogSettings Topics => ExtensionDiagnostics.Enabled(LandingPageExtension.Instance) ? LandingPageExtension.Instance.SettingsViewModel.Settings.DebugLog : null;
        private static bool On => Topics?.Menus == true;
        private static void Write(string message) => ExtensionDiagnostics.Record(LandingPageExtension.Instance, message);

        internal static void Hook(Window mainWindow)
        {
            if (!registered)
            {
                registered = true;
                EventManager.RegisterClassHandler(typeof(ContextMenu), ContextMenu.OpenedEvent, new RoutedEventHandler(MenuOpened), true);
                EventManager.RegisterClassHandler(typeof(ContextMenu), ContextMenu.ClosedEvent, new RoutedEventHandler(MenuClosed), true);
                EventManager.RegisterClassHandler(typeof(MenuItem), MenuItem.SubmenuOpenedEvent, new RoutedEventHandler(SubmenuOpened), true);
                EventManager.RegisterClassHandler(typeof(MenuItem), UIElement.MouseEnterEvent, new MouseEventHandler(ItemEntered), true);
            }
            if (ReferenceEquals(window, mainWindow)) return;
            Unhook();
            window = mainWindow;
            if (window == null) return;
            window.PreviewMouseMove += MouseMoved;
            window.AddHandler(UIElement.PreviewMouseRightButtonUpEvent, new MouseButtonEventHandler(RightClicked), true);
            timer = new DispatcherTimer(DispatcherPriority.Background, window.Dispatcher) { Interval = TimeSpan.FromSeconds(SummarySeconds) };
            timer.Tick += (s, e) => { WriteMoves(); if (clock.ElapsedMilliseconds - lastMemory >= MemorySeconds * 1000L) Memory("once a minute"); };
            timer.Start();
        }

        internal static void Unhook()
        {
            timer?.Stop(); timer = null;
            if (window == null) return;
            window.PreviewMouseMove -= MouseMoved;
            window.RemoveHandler(UIElement.PreviewMouseRightButtonUpEvent, new MouseButtonEventHandler(RightClicked));
            window = null;
        }

        // How long ago Windows reported this input: the time it waited for the interface thread (steps of about 16 ms).
        private static double Waited(InputEventArgs e) => Math.Max(0, unchecked(Environment.TickCount - e.Timestamp));

        // Runs once what changed now has been laid out and drawn.
        private static void WhenDrawn(DispatcherObject element, Action<long> done)
        {
            var from = clock.ElapsedMilliseconds;
            element.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => done(clock.ElapsedMilliseconds - from)));
        }

        private static void MouseMoved(object sender, MouseEventArgs e)
        {
            if (!On) return;
            StartupTrace.WatchInput(window?.Dispatcher);
            var waited = Waited(e);
            if (moves++ == 0) movesSince = clock.ElapsedMilliseconds;
            moveSum += waited; moveMax = Math.Max(moveMax, waited); if (waited >= LateMs) lateMoves++;
        }

        private static void WriteMoves()
        {
            if (moves > 0 && On)
                Write($"Mouse timing: {moves} moves in {(clock.ElapsedMilliseconds - movesSince) / 1000.0:0.0} s, waited {moveSum / moves:0} ms on average, {moveMax:0} ms at most, {lateMoves} for {LateMs} ms or more.");
            moves = lateMoves = 0; moveSum = moveMax = 0;
        }

        private static void RightClicked(object sender, MouseButtonEventArgs e)
        {
            if (!On) return;
            StartupTrace.WatchInput(window?.Dispatcher);
            rightClickAt = clock.ElapsedMilliseconds - (long)Waited(e);
        }

        private static void MenuOpened(object sender, RoutedEventArgs e)
        {
            if (!On || !(sender is ContextMenu menu) || !ReferenceEquals(e.OriginalSource, menu)) return;
            StartupTrace.WatchInput(menu.Dispatcher);
            var clicked = rightClickAt; rightClickAt = -1;
            menuOpenedAt = clock.ElapsedMilliseconds; itemsEntered = 0; itemSum = itemMax = 0;
            var opened = menuOpenedAt;
            // An older right-click did not open this menu (a button did).
            var wait = clicked >= 0 && opened - clicked < 5000 ? $"{opened - clicked} ms after the right-click" : "without a right-click";
            WhenDrawn(menu, took => Write($"Menu timing: {menu.GetType().Name} on {menu.PlacementTarget?.GetType().Name ?? "nothing"}, {menu.Items.Count} items, opened {wait}, drawn {took} ms later."));
        }

        private static void MenuClosed(object sender, RoutedEventArgs e)
        {
            if (!On || !(sender is ContextMenu menu) || !ReferenceEquals(e.OriginalSource, menu) || itemsEntered == 0) return;
            Write($"Menu timing: {menu.GetType().Name} closed after {(clock.ElapsedMilliseconds - menuOpenedAt) / 1000.0:0.0} s, {itemsEntered} items pointed at, each shown after {itemSum / itemsEntered:0} ms on average, {itemMax:0} ms at most.");
            itemsEntered = 0; itemSum = itemMax = 0;
        }

        private static void SubmenuOpened(object sender, RoutedEventArgs e)
        {
            if (!On || !(sender is MenuItem item) || !ReferenceEquals(e.OriginalSource, item)) return;
            WhenDrawn(item, took => Write($"Menu timing: submenu '{item.Header as string ?? item.Header?.GetType().Name}', {item.Items.Count} items, drawn {took} ms after it opened."));
        }

        private static void ItemEntered(object sender, MouseEventArgs e)
        {
            if (!On || !(sender is MenuItem item)) return;
            StartupTrace.WatchInput(item.Dispatcher);
            var waited = Waited(e);
            WhenDrawn(item, took => { itemsEntered++; itemSum += waited + took; itemMax = Math.Max(itemMax, waited + took); });
        }

        // Interface thread; the numbers are read on a worker.
        internal static void Memory(string reason)
        {
            if (Topics?.Memory != true) return;
            lastMemory = clock.ElapsedMilliseconds;
            var hidden = PageLife.HiddenPages; var kept = PerformancePolicy.KeepPages;
            Task.Run(() =>
            {
                try
                {
                    using (var process = Process.GetCurrentProcess())
                        Write($"Memory: {reason}; working set {Mb(process.WorkingSet64)} MB, private {Mb(process.PrivateMemorySize64)} MB, .NET objects {Mb(GC.GetTotalMemory(false))} MB, covers {Mb(ImageCache.Covers.Bytes)} of {Mb(ImageCache.Covers.Limit)} MB ({ImageCache.Covers.Count} pictures); hidden pages {hidden}, keep visited pages {(kept ? "on" : "off")}.");
                }
                catch (Exception ex) { Debug.WriteLine("StartPage memory line failed: " + ex.Message); }
            });
        }
        private static long Mb(long bytes) => bytes / (1024 * 1024);
    }
}
