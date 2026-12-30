using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using LandingPage.ViewModels.Layout;

namespace LandingPage.Views
{
    // Step 26.2: a visited page keeps its view in the window and is only hidden, so returning to it does not build it again.
    public partial class StartPageView
    {
        private readonly Dictionary<GridNodeViewModel, GridNodeView> pageViews = new Dictionary<GridNodeViewModel, GridNodeView>();

        internal GridNodeView CurrentPageView { get; private set; }

        private void ShowCurrentPage()
        {
            RemoveOldPageViews();
            var root = observedPageModel?.RootNodeViewModel;
            GridNodeView view = null;
            if (root != null && !pageViews.TryGetValue(root, out view))
            {
                view = new GridNodeView { DataContext = root, RenderTransform = new ScaleTransform(), Style = (Style)PagesHost.Resources["DashboardPageStyle"] };
                pageViews[root] = view;
                PagesHost.Children.Add(view);
            }
            if (ReferenceEquals(view, CurrentPageView)) return;
            var previous = CurrentPageView;
            CurrentPageView = view;
            // The new page first: the frost of the background is shared and thrown away when no panel uses it anymore.
            if (view != null)
            {
                view.Visibility = Visibility.Visible;
                Utils.PageLife.SetShown(view, true);
            }
            if (previous != null)
            {
                Utils.PageLife.SetShown(previous, false);
                previous.Visibility = Visibility.Collapsed;
            }
            if (!Utils.PerformancePolicy.KeepPages) RemoveOldPageViews();
        }

        private void KeepPagesChanged(object sender, System.EventArgs e) => RemoveOldPageViews();

        // Views of deleted pages, cancelled edits and a replaced dashboard, and all hidden ones when pages are not kept in memory. Without its DataContext a view lets go of the widgets.
        private void RemoveOldPageViews()
        {
            foreach (var pair in pageViews.Where(item => observedPageModel?.KeepsPageView(item.Key) != true
                || !Utils.PerformancePolicy.KeepPages && !ReferenceEquals(item.Value, CurrentPageView)).ToList())
            {
                pageViews.Remove(pair.Key);
                PagesHost.Children.Remove(pair.Value);
                pair.Value.DataContext = null;
                Utils.PageLife.Forget(pair.Value);
                if (ReferenceEquals(CurrentPageView, pair.Value)) CurrentPageView = null;
            }
        }
    }
}
