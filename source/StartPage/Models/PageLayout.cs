using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using LandingPage.Models.Layout;
using LandingPage.ViewModels.Layout;

namespace LandingPage.Models
{
    public enum LayoutShape { Any, Landscape, Portrait }
    public enum LayoutWindow { Any, Maximized, NotMaximized }

    // Where the dashboard is shown: the size of its area in WPF units (already corrected for display scaling), the window state,
    // the monitor's device name and its scaling in percent.
    public sealed class LayoutEnvironment
    {
        public double Width { get; set; }
        public double Height { get; set; }
        public bool Maximized { get; set; }
        public string Monitor { get; set; }
        public double Scale { get; set; } = 100;
        public bool SameAs(LayoutEnvironment other) => other != null && other.Width == Width && other.Height == Height
            && other.Maximized == Maximized && other.Monitor == Monitor && other.Scale == Scale;
    }

    // Step 26.3: another arrangement of a page's own widgets, used while its conditions match. It holds no widgets, only their
    // ids, so there is one copy of every widget's settings and everything that lists a page's widgets keeps reading Layout.
    public class PageLayout : ObservableObjectExt
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        private string name = "Layout";
        public string Name { get => name; set => SetValue(ref name, string.IsNullOrWhiteSpace(value) ? "Layout" : value.Trim()); }
        private bool enabled = true;
        public bool Enabled { get => enabled; set => SetValue(ref enabled, value); }
        private double minWidth, maxWidth, minAspect, maxAspect, minScale, maxScale;
        // From MinWidth up to, but not including, MaxWidth. 0 = no limit, for every limit here.
        public double MinWidth { get => minWidth; set => SetValue(ref minWidth, Clean(value, 20000)); }
        public double MaxWidth { get => maxWidth; set => SetValue(ref maxWidth, Clean(value, 20000)); }
        // Width divided by height: 16:9 is 1.78, 21:9 is 2.33.
        public double MinAspect { get => minAspect; set => SetValue(ref minAspect, Clean(value, 20)); }
        public double MaxAspect { get => maxAspect; set => SetValue(ref maxAspect, Clean(value, 20)); }
        // Display scaling in percent, both limits included.
        public double MinScale { get => minScale; set => SetValue(ref minScale, Clean(value, 1000)); }
        public double MaxScale { get => maxScale; set => SetValue(ref maxScale, Clean(value, 1000)); }
        private LayoutShape shape;
        public LayoutShape Shape { get => shape; set => SetValue(ref shape, value); }
        private LayoutWindow window;
        public LayoutWindow Window { get => window; set => SetValue(ref window, value); }
        private string monitor;
        public string Monitor { get => monitor; set => SetValue(ref monitor, string.IsNullOrWhiteSpace(value) ? null : value); }
        private double pageHeight;
        // 0 = the page fills the window; otherwise it is at least this high and scrolls.
        public double PageHeight { get => pageHeight; set => SetValue(ref pageHeight, Clean(value, 20000)); }
        private double contentScale = 100;
        public double ContentScale { get => contentScale; set => SetValue(ref contentScale, Clean(value, 200) < 50 ? (Clean(value, 200) == 0 ? 100 : 50) : Clean(value, 200)); }
        // What single widgets do differently in this layout, by widget id. Only widgets with a difference are in it.
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public Dictionary<Guid, WidgetOverride> Widgets { get; set; } = new Dictionary<Guid, WidgetOverride>();
        public bool ShouldSerializeWidgets() => Widgets?.Count > 0;
        internal WidgetOverride LookOf(Guid? widget) => widget != null && Widgets != null && Widgets.TryGetValue(widget.Value, out var look) && look?.IsEmpty == false ? look : null;

        private bool ownFraming;
        // How the page's background picture fills the area in this layout, instead of the framing set with the background.
        public bool OwnFraming { get => ownFraming; set => SetValue(ref ownFraming, value); }
        private Settings.BackgroundFit backgroundFit;
        // Without "Original size": pictures are read at screen size, so their own size is only known when the background asks for it.
        public Settings.BackgroundFit BackgroundFit { get => backgroundFit; set => SetValue(ref backgroundFit, value == Settings.BackgroundFit.OriginalSize ? Settings.BackgroundFit.Fill : value); }
        private double backgroundX = .5, backgroundY = .5, backgroundZoom = 1;
        public double BackgroundX { get => backgroundX; set => SetValue(ref backgroundX, Clean(value, 1)); }
        public double BackgroundY { get => backgroundY; set => SetValue(ref backgroundY, Clean(value, 1)); }
        public double BackgroundZoom { get => backgroundZoom; set => SetValue(ref backgroundZoom, Math.Max(1, Clean(value, 4))); }
        internal Settings.BackgroundAppearanceSettings Framing() => OwnFraming
            ? new Settings.BackgroundAppearanceSettings { Fit = BackgroundFit, PositionX = BackgroundX, PositionY = BackgroundY, Zoom = BackgroundZoom } : null;
        internal void TakeFraming(Settings.BackgroundAppearanceSettings from)
        {
            if (from == null) return;
            BackgroundFit = from.Fit; BackgroundX = from.PositionX; BackgroundY = from.PositionY; BackgroundZoom = from.Zoom;
        }
        // For a layout made from another one.
        internal void TakeLook(PageLayout from)
        {
            if (from == null) return;
            PageHeight = from.PageHeight; ContentScale = from.ContentScale;
            Widgets = DashboardProfiles.Clone(from.Widgets) ?? new Dictionary<Guid, WidgetOverride>();
            BackgroundFit = from.BackgroundFit; BackgroundX = from.BackgroundX; BackgroundY = from.BackgroundY; BackgroundZoom = from.BackgroundZoom; OwnFraming = from.OwnFraming;
        }
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public GridNode Arrangement { get; set; }

        private static double Clean(double value, double maximum) => double.IsNaN(value) || double.IsInfinity(value) ? 0 : Math.Max(0, Math.Min(maximum, value));

        // `margin` loosens the limits for the layout already shown, so a window resized right at a limit does not flip back and forth.
        internal bool Matches(LayoutEnvironment area, double margin = 0)
        {
            if (area == null || area.Width <= 0 || area.Height <= 0) return false;
            var ratioMargin = margin > 0 ? 0.03 : 0;
            var ratio = area.Width / area.Height;
            if (MinWidth > 0 && area.Width < MinWidth - margin) return false;
            if (MaxWidth > 0 && area.Width >= MaxWidth + margin) return false;
            if (MinAspect > 0 && ratio < MinAspect - ratioMargin) return false;
            if (MaxAspect > 0 && ratio >= MaxAspect + ratioMargin) return false;
            if (Shape == LayoutShape.Landscape && ratio < 1 - ratioMargin) return false;
            if (Shape == LayoutShape.Portrait && ratio >= 1 + ratioMargin) return false;
            if (Window == LayoutWindow.Maximized && !area.Maximized || Window == LayoutWindow.NotMaximized && area.Maximized) return false;
            if (Monitor != null && !string.Equals(Monitor, area.Monitor, StringComparison.OrdinalIgnoreCase)) return false;
            if (MinScale > 0 && area.Scale < MinScale - 0.5 || MaxScale > 0 && area.Scale > MaxScale + 0.5) return false;
            return true;
        }

        internal string Describe()
        {
            var parts = new List<string>();
            if (MinWidth > 0 && MaxWidth > 0) parts.Add(MinWidth.ToString("0") + " to " + MaxWidth.ToString("0") + " px wide");
            else if (MinWidth > 0) parts.Add(MinWidth.ToString("0") + " px wide or more");
            else if (MaxWidth > 0) parts.Add("narrower than " + MaxWidth.ToString("0") + " px");
            if (Shape != LayoutShape.Any) parts.Add(Shape == LayoutShape.Landscape ? "landscape" : "portrait");
            if (MinAspect > 0) parts.Add("aspect ratio from " + MinAspect.ToString("0.##"));
            if (MaxAspect > 0) parts.Add("aspect ratio below " + MaxAspect.ToString("0.##"));
            if (Window != LayoutWindow.Any) parts.Add(Window == LayoutWindow.Maximized ? "window maximized" : "window not maximized");
            if (Monitor != null) parts.Add("on " + PageLayouts.MonitorName(Monitor));
            if (MinScale > 0) parts.Add("scaling from " + MinScale.ToString("0") + "%");
            if (MaxScale > 0) parts.Add("scaling up to " + MaxScale.ToString("0") + "%");
            return parts.Count == 0 ? "always" : string.Join(", ", parts);
        }
    }

    public static class PageLayouts
    {
        // How far past a width limit the window goes before the layout that is shown gives way.
        public const double Margin = 24;

        internal static string MonitorName(string device) => string.IsNullOrEmpty(device) ? "any monitor" : "display " + device.Replace("\\\\.\\DISPLAY", "");

        // The first enabled layout in the list that matches; null = the page's normal layout.
        internal static PageLayout Choose(DashboardPage page, LayoutEnvironment area, Guid? shown)
            => page?.Layouts.FirstOrDefault(layout => layout.Enabled && layout.Arrangement != null && layout.Matches(area, layout.Id == shown ? Margin : 0));

        internal static string Explain(DashboardPage page, LayoutEnvironment area, Guid? shown)
        {
            if (page == null || area == null) return string.Empty;
            var text = "Now: " + area.Width.ToString("0") + " x " + area.Height.ToString("0") + " px, " + (area.Maximized ? "maximized" : "not maximized")
                + ", " + MonitorName(area.Monitor) + ", " + area.Scale.ToString("0") + "% scaling. ";
            var chosen = Choose(page, area, shown);
            if (chosen == null) return text + "No extra layout matches, so the normal layout is used.";
            text += "\"" + chosen.Name + "\" is used (" + chosen.Describe() + ").";
            var others = page.Layouts.Where(layout => layout != chosen && layout.Enabled && layout.Matches(area)).Select(layout => "\"" + layout.Name + "\"").ToList();
            if (others.Count > 0) text += " Also matching, but not first in the list: " + string.Join(", ", others) + ".";
            return text;
        }

        internal static IEnumerable<ViewProperties> Widgets(GridNode root) => root?.Enumerate().Select(node => node.ViewProperties).Where(view => view != null) ?? Enumerable.Empty<ViewProperties>();

        private static GridNode Panel(GridNode source)
        {
            var copy = new GridNode
            {
                Size = source.Size, BackgroundLayer = source.BackgroundLayer, Orientation = source.Orientation, HorizontalAlignment = source.HorizontalAlignment,
                VerticalAlignment = source.VerticalAlignment, Padding = source.Padding, Locked = source.Locked, MinSize = source.MinSize, MaxSize = source.MaxSize,
                HideBelowWidth = source.HideBelowWidth, HideBelowHeight = source.HideBelowHeight, Name = source.Name, PanelGap = source.PanelGap
            };
            if (source.BackgroundChild != null) copy.LayerLook = DashboardProfiles.Clone(source.LayerLook);
            return copy;
        }

        // The same panels with the same widget objects.
        internal static GridNode Share(GridNode source)
        {
            var copy = Panel(source);
            copy.ViewProperties = source.ViewProperties;
            foreach (var child in source.Children) copy.Children.Add(Share(child));
            return copy;
        }

        // The same panels with only the ids of their widgets.
        internal static GridNode Store(GridNode source)
        {
            var copy = Panel(source);
            copy.WidgetId = source.ViewProperties?.InstanceId;
            foreach (var child in source.Children) copy.Children.Add(Store(child));
            return copy;
        }

        // Panels for an arrangement with the page's widgets in them. A panel whose widget was deleted is left out.
        internal static GridNode Build(GridNode arrangement, IEnumerable<ViewProperties> widgets)
        {
            var available = new Dictionary<Guid, ViewProperties>();
            foreach (var view in widgets) available[view.InstanceId] = view;
            var result = (arrangement == null ? null : Build(arrangement, available)) ?? new GridNode();
            if (arrangement != null) result.PanelGap = arrangement.PanelGap;
            return result;
        }

        private static GridNode Build(GridNode source, Dictionary<Guid, ViewProperties> available)
        {
            var copy = Panel(source);
            if (source.IsLeaf)
            {
                if (source.WidgetId == null) return copy;
                if (!available.TryGetValue(source.WidgetId.Value, out var view)) return null;
                available.Remove(source.WidgetId.Value);
                copy.ViewProperties = view;
                return copy;
            }
            var background = source.BackgroundChild;
            foreach (var child in source.Children)
            {
                var built = Build(child, available);
                if (built != null) copy.Children.Add(built);
                else if (child == background) copy.BackgroundLayer = BackgroundPanel.None;
            }
            if (copy.Children.Count == 0) return null;
            if (copy.Children.Count > 1) return copy;
            var only = copy.Children[0];
            only.Size = source.Size; only.MinSize = source.MinSize; only.MaxSize = source.MaxSize;
            return only;
        }

        // ----- Ready-made arrangements -----

        // Widgets in reading order. A layered area stays together. Item2: the height it asks for (toolbars), or null to share the space.
        private static IEnumerable<Tuple<GridNode, GridLength?>> Blocks(GridNode node, GridNode parent)
        {
            if (node.IsLeaf || node.BackgroundChild != null)
            {
                if (node.IsLeaf && node.ViewProperties == null) yield break;
                var fixedHeight = parent?.Orientation == Orientation.Vertical && !node.Size.IsStar;
                yield return Tuple.Create(node, fixedHeight ? node.Size : (GridLength?)null);
                yield break;
            }
            foreach (var child in node.Children) foreach (var block in Blocks(child, node)) yield return block;
        }

        private static GridNode Block(GridNode source, GridLength? height)
        {
            var copy = Store(source);
            // Limits belonged to the old place, where the panel may have been sized the other way.
            foreach (var node in copy.Enumerate()) { node.HideBelowWidth = 0; node.HideBelowHeight = 0; }
            copy.MinSize = 0; copy.MaxSize = 0; copy.Locked = false; copy.PanelGap = -1;
            copy.Size = height ?? new GridLength(1, GridUnitType.Star);
            return copy;
        }

        private const double RowHeight = 320;

        internal static PageLayout SingleColumn(GridNode normal)
        {
            var root = new GridNode { Orientation = Orientation.Vertical, PanelGap = normal.PanelGap };
            var rows = 0;
            foreach (var block in Blocks(normal, null)) { root.Children.Add(Block(block.Item1, block.Item2)); if (block.Item2 == null) rows++; }
            return new PageLayout { Name = "Compact", MaxWidth = 900, Arrangement = root, PageHeight = rows > 1 ? rows * RowHeight : 0 };
        }

        internal static PageLayout TwoColumns(GridNode normal)
        {
            var root = new GridNode { Orientation = Orientation.Vertical, PanelGap = normal.PanelGap };
            var columns = new GridNode { Orientation = Orientation.Horizontal };
            var left = new GridNode { Orientation = Orientation.Vertical };
            var right = new GridNode { Orientation = Orientation.Vertical };
            var count = 0;
            foreach (var block in Blocks(normal, null))
            {
                if (block.Item2 != null) { root.Children.Add(Block(block.Item1, block.Item2)); continue; }
                (count++ % 2 == 0 ? left : right).Children.Add(Block(block.Item1, null));
            }
            foreach (var column in new[] { left, right }.Where(column => column.Children.Count > 0))
                columns.Children.Add(column.Children.Count == 1 ? column.Children[0] : column);
            if (columns.Children.Count == 1) root.Children.Add(columns.Children[0]);
            else if (columns.Children.Count > 1) root.Children.Add(columns);
            var rows = (count + 1) / 2;
            return new PageLayout { Name = "Two columns", MinWidth = 900, MaxWidth = 1400, Arrangement = root, PageHeight = rows > 2 ? rows * RowHeight : 0 };
        }

        // ----- Keeping ids right -----

        // Follows widgets that got new ids (copied pages, applied profiles).
        internal static void Remap(DashboardPage page, IDictionary<Guid, Guid> ids)
        {
            foreach (var node in page.Layouts.Where(layout => layout.Arrangement != null).SelectMany(layout => layout.Arrangement.Enumerate()))
                if (node.WidgetId != null && ids.TryGetValue(node.WidgetId.Value, out var replacement)) node.WidgetId = replacement;
            foreach (var layout in page.Layouts.Where(layout => layout.Widgets?.Count > 0))
            {
                var moved = new Dictionary<Guid, WidgetOverride>();
                foreach (var look in layout.Widgets) moved[ids.TryGetValue(look.Key, out var id) ? id : look.Key] = look.Value;
                layout.Widgets = moved;
            }
        }

        // A page refreshed from its starter has new widgets: its extra layouts continue with the widget of the same kind.
        internal static void Transfer(DashboardPage from, DashboardPage to)
        {
            if (from.Layouts.Count == 0) return;
            var fresh = Widgets(to.Layout).GroupBy(view => view.PluginId + ":" + view.ViewId).ToDictionary(group => group.Key, group => new Queue<Guid>(group.Select(view => view.InstanceId)));
            var ids = new Dictionary<Guid, Guid>();
            foreach (var view in Widgets(from.Layout))
                if (fresh.TryGetValue(view.PluginId + ":" + view.ViewId, out var queue) && queue.Count > 0) ids[view.InstanceId] = queue.Dequeue();
            to.Layouts = from.Layouts;
            Remap(to, ids);
        }

        // Drops entries a damaged or hand-edited file could contain.
        internal static void Clean(DashboardPage page)
        {
            var ids = new HashSet<Guid>();
            foreach (var layout in page.Layouts.ToList())
            {
                if (layout?.Arrangement == null || layout.Arrangement.Enumerate().Any(node => node == null || double.IsNaN(node.Padding) || double.IsInfinity(node.Padding) || node.Padding < 0))
                { page.Layouts.Remove(layout); continue; }
                if (layout.Id == Guid.Empty || !ids.Add(layout.Id)) { layout.Id = Guid.NewGuid(); ids.Add(layout.Id); }
                foreach (var node in layout.Arrangement.Enumerate()) node.ViewProperties = null;
                // Also those of widgets that were deleted from the page.
                var present = new HashSet<Guid>(Widgets(page.Layout).Select(view => view.InstanceId));
                layout.Widgets = (layout.Widgets ?? new Dictionary<Guid, WidgetOverride>()).Where(look => look.Value?.IsEmpty == false && present.Contains(look.Key))
                    .ToDictionary(look => look.Key, look => look.Value);
            }
        }
    }
}
