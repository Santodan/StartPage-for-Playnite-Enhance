using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace LandingPage.Utils
{
    // Step 26.2: visited pages stay in the window and are only hidden, so returning to one does not build it again. WPF raises no
    // Unloaded for a hidden page, so what a widget starts on Loaded and stops on Unloaded goes through Watch: it also stops
    // while its page is hidden. Not tied to IsVisible: a widget that hides itself while it is empty has to keep looking.
    internal static class PageLife
    {
        private sealed class Entry { public FrameworkElement Element; public Action Start, Stop, Pause; public bool Paused; }

        private static readonly HashSet<Entry> loaded = new HashSet<Entry>();
        private static readonly HashSet<DependencyObject> hiddenPages = new HashSet<DependencyObject>();

        // Elements that are loaded on a hidden page, and all loaded ones (tests).
        internal static int PausedCount => loaded.Count(entry => entry.Paused);
        internal static int LoadedCount => loaded.Count;
        internal static int HiddenPages => hiddenPages.Count;

        // pause: what to do instead of stop while the page is only hidden, for work that is worth keeping.
        internal static void Watch(FrameworkElement element, Action start, Action stop, Action pause = null)
        {
            var entry = new Entry { Element = element, Start = start, Stop = stop, Pause = pause };
            element.Loaded += (s, e) =>
            {
                loaded.Add(entry);
                entry.Paused = OnHiddenPage(element);
                if (!entry.Paused) start();
            };
            element.Unloaded += (s, e) =>
            {
                loaded.Remove(entry);
                var stopped = entry.Paused && pause == null;
                entry.Paused = false;
                if (!stopped) stop();
            };
        }

        internal static bool OnHiddenPage(DependencyObject element)
        {
            if (hiddenPages.Count == 0) return false;
            for (var node = element; node != null; node = node is Visual ? VisualTreeHelper.GetParent(node) ?? LogicalTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node))
                if (hiddenPages.Contains(node)) return true;
            return false;
        }

        internal static void SetShown(FrameworkElement page, bool shown)
        {
            if (shown ? !hiddenPages.Remove(page) : !hiddenPages.Add(page)) return;
            foreach (var entry in loaded.Where(item => item.Paused == shown && item.Element.IsDescendantOf(page)).ToList())
            {
                // An earlier one can have removed or changed this one.
                if (!loaded.Contains(entry) || entry.Paused != shown) continue;
                entry.Paused = !shown;
                try { if (shown) entry.Start(); else (entry.Pause ?? entry.Stop)(); }
                catch (Exception ex) { LandingPageExtension.logger?.Error(ex, "A widget failed while its page was shown or hidden."); }
            }
        }

        // A page that left the window for good.
        internal static void Forget(FrameworkElement page) => hiddenPages.Remove(page);
    }
}
