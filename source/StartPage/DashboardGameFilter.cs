using System;
using System.Collections.Generic;
using System.Windows;
using System.Linq;
using Playnite.SDK.Models;

namespace LandingPage
{
    // Only visible filter controls participate. Published sets are immutable for worker queries.
    internal static class DashboardGameFilter
    {
        private static readonly Dictionary<FrameworkElement, HashSet<Guid>> filters = new Dictionary<FrameworkElement, HashSet<Guid>>();
        private static readonly Dictionary<FrameworkElement, int> limits = new Dictionary<FrameworkElement, int>();
        private static volatile int limit;
        public static int Limit => limit;
        public static int CountOr(int fallback) => limit > 0 ? limit : fallback;
        // A limit-only change must also invalidate cached and random shelves.
        public static object Revision { get; private set; }
        private static volatile HashSet<Guid> current;
        public static HashSet<Guid> Current => current;
        public static bool Includes(Guid id) => current?.Contains(id) ?? true;
        public static bool Matches(Game game) => game != null && Includes(game.Id);
        public static event Action Changed;

        public static void Set(FrameworkElement owner, HashSet<Guid> ids, int count = 0)
        {
            if (count > 0) limits[owner] = count;
            else limits.Remove(owner);
            var nextLimit = limits.Values.DefaultIfEmpty().Min();
            if (ids == null) filters.Remove(owner);
            else filters[owner] = ids;

            HashSet<Guid> next = null;
            foreach (var set in filters.Values)
            {
                if (next == null) next = new HashSet<Guid>(set);
                else next.IntersectWith(set);
            }
            if (limit == nextLimit && (next == null ? current == null : current?.SetEquals(next) == true)) return;
            current = next;
            limit = nextLimit;
            Revision = new object();
            Changed?.Invoke();
        }

        public static void Watch(FrameworkElement view, Action refresh)
        {
            view.Loaded += (s, e) => { Changed -= refresh; Changed += refresh; };
            view.Unloaded += (s, e) => Changed -= refresh;
        }
    }
}
