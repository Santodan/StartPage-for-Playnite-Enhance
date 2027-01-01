using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using System.Windows.Controls;
using StartPage.SDK;
using System.Windows;
using Playnite.SDK.Data;
using System.Collections;

namespace LandingPage.Models.Layout
{
    // First/Last: that panel keeps its own space and also fills the group behind the others.
    // Full: the first panel fills the group and takes no space, so the other panels cover the whole area.
    public enum BackgroundPanel { None, First, Last, Full }

    public class GridNode : ObservableObjectExt
    {
        private GridLength size = new GridLength(1, GridUnitType.Star);
        public GridLength Size { get => size; set => SetValue(ref size, value); }

        private BackgroundPanel backgroundPanel;
        public BackgroundPanel BackgroundLayer { get => backgroundPanel; set => SetValue(ref backgroundPanel, value); }
        public bool ShouldSerializeBackgroundLayer() => BackgroundLayer != BackgroundPanel.None && Children.Count > 1;
        // The panel drawn behind its siblings, or null when this group is not layered.
        [DontSerialize, Newtonsoft.Json.JsonIgnore]
        public GridNode BackgroundChild => Children == null || Children.Count < 2 || BackgroundLayer == BackgroundPanel.None ? null
            : BackgroundLayer == BackgroundPanel.Last ? Children[Children.Count - 1] : Children[0];
        private LayerLook layerLook;
        public LayerLook LayerLook { get => layerLook ?? (layerLook = new LayerLook()); set => SetValue(ref layerLook, value); }
        public bool ShouldSerializeLayerLook() => BackgroundChild != null && layerLook != null && !layerLook.IsDefault;
        // Children that take space along the group's direction (a Full background takes none).
        internal IEnumerable<GridNode> SizedChildren => BackgroundLayer == BackgroundPanel.Full ? Children.Where(child => child != BackgroundChild) : Children;

        private Orientation orientation;
        public Orientation Orientation { get => orientation; set => SetValue(ref orientation, value); }

        private HorizontalAlignment horizontalAlignment = HorizontalAlignment.Stretch;
        public HorizontalAlignment HorizontalAlignment { get => horizontalAlignment; set => SetValue(ref horizontalAlignment, value); }

        private VerticalAlignment verticalAlignment = VerticalAlignment.Stretch;
        public VerticalAlignment VerticalAlignment { get => verticalAlignment; set => SetValue(ref verticalAlignment, value); }

        private double padding = 0;
        public double Padding { get => padding; set => SetValue(ref padding, value); }

        private ViewProperties viewProperties = null;
        public ViewProperties ViewProperties { get => viewProperties; set => SetValue(ref viewProperties, value); }

        // Step 26.3: an extra page layout (Models.PageLayout) names its widgets instead of holding them.
        public Guid? WidgetId { get; set; }
        public bool ShouldSerializeWidgetId() => WidgetId.HasValue;

        // Step 25.1 panel options. Defaults keep layouts saved before them unchanged.
        private bool locked;
        // A locked panel cannot be moved, resized, split, merged or removed in Edit Mode.
        public bool Locked { get => locked; set => SetValue(ref locked, value); }
        private double minSize;
        // Minimum/maximum size in pixels along the parent's direction (0 = no limit).
        public double MinSize { get => minSize; set => SetValue(ref minSize, Math.Max(0, value)); }
        private double maxSize;
        public double MaxSize { get => maxSize; set => SetValue(ref maxSize, Math.Max(0, value)); }
        private double hideBelowWidth;
        // Responsive rules: hide the panel while StartPage is narrower/shorter than these sizes (0 = never).
        public double HideBelowWidth { get => hideBelowWidth; set => SetValue(ref hideBelowWidth, Math.Max(0, value)); }
        private double hideBelowHeight;
        public double HideBelowHeight { get => hideBelowHeight; set => SetValue(ref hideBelowHeight, Math.Max(0, value)); }
        private string name;
        // Optional panel name shown in Edit Mode and the layout outline.
        public string Name { get => name; set => SetValue(ref name, string.IsNullOrWhiteSpace(value) ? null : value.Trim()); }
        private double panelGap = -1;
        // Space between panels, used on a page's root node (-1 = the default 5 px).
        public double PanelGap { get => panelGap; set => SetValue(ref panelGap, value < 0 ? -1 : Math.Min(value, 100)); }
        public bool ShouldSerializePanelGap() => panelGap >= 0;
        [DontSerialize, Newtonsoft.Json.JsonIgnore]
        public double EffectivePanelGap => panelGap < 0 ? 5 : panelGap;

        private ObservableCollection<GridNode> children = new ObservableCollection<GridNode>();
        [Newtonsoft.Json.JsonProperty(ObjectCreationHandling = Newtonsoft.Json.ObjectCreationHandling.Replace)]
        public ObservableCollection<GridNode> Children { get => children; set => SetValue(ref children, value); }

        static public void Minimize(GridNode current, GridNode parent)
        {
            foreach(GridNode node in current.Children)
            {
                Minimize(node, current);
            }
            if (parent?.Children.Count == 1)
            {
                parent.Orientation = current.Orientation;
                parent.BackgroundLayer = current.BackgroundLayer;
                parent.LayerLook = current.LayerLook;
                parent.ViewProperties = current.ViewProperties;
                parent.HorizontalAlignment = current.HorizontalAlignment;
                parent.VerticalAlignment = current.VerticalAlignment;
                parent.Padding = current.Padding;
                parent.Locked = current.Locked; parent.MinSize = current.MinSize; parent.MaxSize = current.MaxSize;
                parent.HideBelowWidth = current.HideBelowWidth; parent.HideBelowHeight = current.HideBelowHeight; parent.Name = parent.Name ?? current.Name;
                var children = new ObservableCollection<GridNode>();
                foreach(var child in current.Children)
                {
                    children.Add(child);
                }
                parent.Children = children;
            }
            if (current.Children.Count > 0)
            {
                current.ViewProperties = null;
            }
            if (parent?.Children.Count > 0)
            {
                parent.ViewProperties = null;
            }
        }

        [DontSerialize]
        public bool IsLeaf => (Children?.Count ?? 0) == 0;

        [DontSerialize]
        public int LeafCount => Enumerate().Count(node => node.IsLeaf);

        [DontSerialize]
        public int ViewCount => Enumerate().Count(node => node.IsLeaf && node.ViewProperties != null);

        public IEnumerable<GridNode> Enumerate()
        {
            yield return this;
            foreach(GridNode child in Children)
            {
                foreach(var node in child.Enumerate())
                {
                    yield return node;
                }
            }
        }
    }
}
