using System;
using System.Collections.Generic;
using System.Windows;
using System.Linq;
using Playnite.SDK;
using Playnite.SDK.Models;

namespace LandingPage
{
    // A view model whose games come from a widget of its own (the view passes the widget's choice on).
    internal interface IGlobalFilterOwner { bool IgnoreGlobalGameFilter { get; set; } }

    // Which games the widgets of the dashboard may show: the filter widgets of the page, and the global filter of the extension
    // settings, which each widget can ignore. Only visible filter controls participate. Published sets are immutable for worker queries.
    internal static class DashboardGameFilter
    {
        // ---- Step 25.17 (owner request): the global game filter ----
        // A copy that nobody changes, so worker queries can read it; null when nothing is filtered.
        private static volatile Settings.GameListFilter global;
        private static string globalSignature;
        public static event Action GlobalChanged;
        // Test hook.
        public static Func<Guid, Game> FindGame = id => LandingPageExtension.Instance?.PlayniteApi?.Database?.Games?.Get(id);
        public static Settings.GameListFilter Global(bool ignore) => ignore ? null : global;
        // Part of the key of cached results.
        public static string GlobalKey(bool ignore) => ignore || global == null ? string.Empty : globalSignature;
        public static bool GlobalMatches(Game game) => game == null || (global?.Matches(game) ?? true);

        public static void SetGlobal(Settings.GameListFilter filter)
        {
            var next = filter == null || filter.IsEmpty ? null : filter.Copy();
            var signature = next?.Signature;
            if (signature == globalSignature) return;
            globalSignature = signature; global = next;
            RaiseGlobal();
        }

        // A game that starts or stops matching (it got the excluded tag) disappears or comes back at once.
        public static bool ChangesGlobal(IEnumerable<ItemUpdateEvent<Game>> updates)
        {
            var filter = global;
            return filter != null && updates.Any(item => item.OldData != null && item.NewData != null && filter.Matches(item.OldData) != filter.Matches(item.NewData));
        }
        public static void RaiseGlobal() { Revision = new object(); GlobalChanged?.Invoke(); Changed?.Invoke(); }

        // Set on a widget's view from its own option; everything inside the view inherits it.
        public static readonly DependencyProperty IgnoreGlobalProperty = DependencyProperty.RegisterAttached("IgnoreGlobal", typeof(bool), typeof(DashboardGameFilter),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits, IgnoreGlobalChanged));
        private static readonly DependencyProperty RefreshProperty = DependencyProperty.RegisterAttached("Refresh", typeof(Action), typeof(DashboardGameFilter));
        public static bool Ignores(DependencyObject view) => view != null && (bool)view.GetValue(IgnoreGlobalProperty);
        public static void Attach(FrameworkElement view, Models.Layout.ViewProperties properties)
            => view?.SetBinding(IgnoreGlobalProperty, new System.Windows.Data.Binding(nameof(properties.IgnoreGlobalGameFilter)) { Source = properties, Mode = System.Windows.Data.BindingMode.OneWay });
        public static void OnIgnoreChanged(FrameworkElement view, Action refresh) => view.SetValue(RefreshProperty, refresh);
        private static void IgnoreGlobalChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            if (!(sender is FrameworkElement view)) return;
            if (view.DataContext is IGlobalFilterOwner owner) owner.IgnoreGlobalGameFilter = (bool)args.NewValue;
            if (view.IsLoaded) (view.GetValue(RefreshProperty) as Action)?.Invoke();
        }

        // ---- the filter widgets ----
        private static readonly Dictionary<FrameworkElement, HashSet<Guid>> filters = new Dictionary<FrameworkElement, HashSet<Guid>>();
        private static readonly Dictionary<FrameworkElement, int> limits = new Dictionary<FrameworkElement, int>();
        private static volatile int limit;
        public static int Limit => limit;
        public static int CountOr(int fallback) => limit > 0 ? limit : fallback;
        // A limit-only change must also invalidate cached and random shelves.
        public static object Revision { get; private set; }
        private static volatile HashSet<Guid> current;
        public static HashSet<Guid> Current => current;
        public static bool Includes(Guid id, bool ignoreGlobal = false)
        {
            if (current?.Contains(id) == false) return false;
            var filter = Global(ignoreGlobal);
            return filter == null || !(FindGame?.Invoke(id) is Game game) || filter.Matches(game);
        }
        public static bool Matches(Game game, bool ignoreGlobal)
        {
            if (game == null || current?.Contains(game.Id) == false) return false;
            return Global(ignoreGlobal)?.Matches(game) ?? true;
        }
        public static bool Matches(Game game) => Matches(game, false);
        // The last played game a widget may show.
        public static Game LastPlayed(DependencyObject view)
        {
            var ignore = Ignores(view);
            return Models.SharedLibrary.Current?.Query("Last played game", Tuple.Create(Revision, GlobalKey(ignore)), null,
                games => games.Where(game => game.LastActivity.HasValue && Matches(game, ignore)).OrderByDescending(game => game.LastActivity).Take(1).ToList()).FirstOrDefault();
        }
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
            OnIgnoreChanged(view, refresh);
            view.Loaded += (s, e) => { Changed -= refresh; Changed += refresh; };
            view.Unloaded += (s, e) => Changed -= refresh;
        }
    }
}
