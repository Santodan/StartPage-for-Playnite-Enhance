using LandingPage.ViewModels.Layout;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace LandingPage.Views
{
    /// <summary>
    /// Interaktionslogik für GridNodeView.xaml
    /// </summary>
    public partial class GridNodeView : UserControl
    {
        public GridNodeView()
        {
            InitializeComponent();
            SetBinding(EditingProperty, new Binding(nameof(GridNodeViewModel.EditModeEnabled)) { FallbackValue = false });
            PreviewMouseWheel += (sender,args) => {
                if(DataContext is GridNodeViewModel model && model.EditModeEnabled && model.GridNode.ViewProperties?.ViewId == "LibraryChart" && editLayer?.EditPanel.IsHitTestVisible == true)
                    foreach(var child in model.View.Children.OfType<LibraryStatisticsView>()) { child.ChartMouseWheel(sender,args); if(args.Handled) break; }
            };
        }

        private static readonly DependencyProperty EditingProperty = DependencyProperty.Register("Editing", typeof(bool), typeof(GridNodeView),
            new PropertyMetadata(false, (sender, args) => { if ((bool)args.NewValue) ((GridNodeView)sender).BuildEditLayer(); }));
        private GridNodeEditLayer editLayer;
        // The menus, drop targets and buttons of Edit Mode are most of a panel's cost, so they exist only once Edit Mode was opened.
        private void BuildEditLayer()
        {
            if (editLayer != null) return;
            editLayer = new GridNodeEditLayer();
            NodeGrid.Children.Add(editLayer);
            // Its parts stay reachable by name from the panel.
            editLayer.CopyNamesTo(this);
        }

        internal void RefreshContentLayout()
        {
            ViewContentControl.GetBindingExpression(ContentControl.ContentProperty)?.UpdateTarget();
            ViewContentControl.InvalidateMeasure();
            ViewContentControl.InvalidateArrange();
            InvalidateMeasure();
            InvalidateArrange();
            InvalidateVisual();
        }

        private void UserControl_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (ViewContentControl.Content is FrameworkElement ele)
            {
                ele.RaiseEvent(e);
                if (ele is Panel panel)
                {
                    foreach(FrameworkElement child in panel.Children)
                    {
                        child?.RaiseEvent(e);
                    }
                }
            }
        }
    }
}
