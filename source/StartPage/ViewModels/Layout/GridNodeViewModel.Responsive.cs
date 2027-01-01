using System.Linq;
using System.Windows.Media;
using LandingPage.Models;
using LandingPage.Models.Layout;

namespace LandingPage.ViewModels.Layout
{
    // Step 26.3: what an extra page layout changes on the page's root besides the arrangement, and the size rules of its panels.
    public partial class GridNodeViewModel
    {
        private double pageHeight;
        // Height of a page that scrolls; 0 = the page fills the window.
        public double PageHeight { get => pageHeight; private set { if (value == pageHeight) return; SetValue(ref pageHeight, value); OnPropertyChanged(nameof(HasPageHeight)); } }
        public bool HasPageHeight => PageHeight > 0;
        private PageLayout layoutOptions;
        private double areaHeight;
        private string hiddenPanels = string.Empty;

        internal void UseLayoutOptions(PageLayout layout)
        {
            PageHeight = layout?.PageHeight ?? 0;
            layoutOptions = layout;
            foreach (var node in AllNodes.ToList()) node.ApplyContentScale();
        }

        private void ApplyContentScale()
        {
            var scale = 1d;
            if (GridNode.IsLeaf)
            {
                var options = Root.layoutOptions; var look = options?.LookOf(GridNode.ViewProperties?.InstanceId);
                scale = (options?.ContentScale ?? 100) / 100 * (look?.Size ?? 100) / 100;
                var view = GridNode.ViewProperties?.view;
                if (view is Views.ToolbarWidgetView toolbar) toolbar.UseLayoutLook(look);
                else if ((view as System.Windows.FrameworkElement)?.DataContext is ShelvesViewModel shelves) shelves.UseLayoutLook(look);
            }
            if (scale == 1) { if (View.LayoutTransform is ScaleTransform) View.LayoutTransform = Transform.Identity; }
            else if (!(View.LayoutTransform is ScaleTransform current) || current.ScaleX != scale) View.LayoutTransform = new ScaleTransform(scale, scale);
        }

        // The visible height: a page that scrolls is higher than the window, which would never trigger "hide when shorter than".
        private double RuleHeight => HasPageHeight && areaHeight > 0 ? areaHeight : View.ActualHeight;
        internal void SetAreaHeight(double height) { areaHeight = height; if (HasPageHeight) RefreshHiddenPanels(); }

        private static bool IsTooSmallFor(GridNode node, double width, double height)
            => (node.HideBelowWidth > 0 && width > 0 && width < node.HideBelowWidth) || (node.HideBelowHeight > 0 && height > 0 && height < node.HideBelowHeight);

        // Dragging the window edge raises a size change per pixel: only a panel that hides or returns is worth a new layout.
        private void RefreshHiddenPanels()
        {
            var hidden = HiddenPanels();
            if (hidden != hiddenPanels) ApplyAllConstraints();
        }

        private string HiddenPanels()
        {
            var width = View.ActualWidth; var height = RuleHeight;
            return string.Concat(GridNode.Enumerate().Where(node => node.HideBelowWidth > 0 || node.HideBelowHeight > 0).Select(node => IsTooSmallFor(node, width, height) ? '1' : '0'));
        }
    }
}
