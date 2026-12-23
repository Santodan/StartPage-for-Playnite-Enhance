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
    // The Edit Mode controls of a panel: menus, drag and drop, quick buttons and the bar of layered areas.
    public partial class GridNodeEditLayer : UserControl
    {
        public GridNodeEditLayer()
        {
            InitializeComponent();
        }

        internal void CopyNamesTo(FrameworkElement owner)
        {
            if (!(NameScope.GetNameScope(this) is IEnumerable<KeyValuePair<string, object>> names)) return;
            foreach (var item in names.ToList()) if (owner.FindName(item.Key) == null) owner.RegisterName(item.Key, item.Value);
        }

        private void OpenAppearance_Click(object sender, RoutedEventArgs e) => OpenAppearance((sender as FrameworkElement)?.DataContext as GridNodeViewModel, e);

        private void OpenBackgroundSettings_Click(object sender, RoutedEventArgs e) => OpenAppearance((DataContext as GridNodeViewModel)?.BackgroundModel, e);

        private void ArrangeLayers_Click(object sender, RoutedEventArgs e)
        {
            var button = (Button)sender;
            button.ContextMenu.DataContext = DataContext;
            button.ContextMenu.PlacementTarget = button;
            button.ContextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
            button.ContextMenu.IsOpen = true;
            e.Handled = true;
        }

        private void OpenAppearance(GridNodeViewModel model, RoutedEventArgs e)
        {
            if (model?.GridNode.ViewProperties == null) return;
            DependencyObject parent = this;
            while (parent != null && !(parent is StartPageView))
                parent = VisualTreeHelper.GetParent(parent);
            (parent as StartPageView)?.ShowAppearance(model);
            e.Handled = true;
        }

        private void EditCharts_Click(object sender,RoutedEventArgs args)
        {
            DependencyObject parent = this;
            while(parent != null && !(parent is StartPageView)) parent = VisualTreeHelper.GetParent(parent);
            if(parent is StartPageView page) { page.BeginChartEditing(); if(DataContext is GridNodeViewModel model && model.GridNode.ViewProperties?.LibraryStatisticsSettings.EditCharts == false && page.DataContext is ViewModels.StartPageViewModel dashboard) dashboard.SaveCurrentPage(); }
        }
        private void EditFeaturedSections_Click(object sender, RoutedEventArgs args)
        {
            if (!(DataContext is GridNodeViewModel model) || !model.EditModeEnabled || model.GridNode.ViewProperties?.FeaturedGameSettings?.UseCustomSectionLayout != true) return;
            if ((sender as System.Windows.Controls.Primitives.ToggleButton)?.IsChecked == true)
            {
                DependencyObject parent = this;
                while (parent != null && !(parent is StartPageView)) parent = VisualTreeHelper.GetParent(parent);
                (parent as StartPageView)?.BeginFeaturedSectionEditing(model.GridNode.ViewProperties.FeaturedGameSettings);
            }
            args.Handled = true;
        }
        // Step 25.1 drag and drop: dragging a widget shows a drop target; the middle of a panel swaps the widgets,
        // its outer quarter on each side inserts the widget in a new panel there. Hold Ctrl to copy instead of move.
        private Point? dragStart;

        private void EditPanel_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            dragStart = e.OriginalSource == sender ? e.GetPosition((IInputElement)sender) : (Point?)null;
        }

        private void Border_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed) { dragStart = null; return; }
            if (dragStart == null || e.OriginalSource != sender || !(DataContext is GridNodeViewModel model)) return;
            var position = e.GetPosition((IInputElement)sender);
            if (Math.Abs(position.X - dragStart.Value.X) < SystemParameters.MinimumHorizontalDragDistance
                && Math.Abs(position.Y - dragStart.Value.Y) < SystemParameters.MinimumVerticalDragDistance) return;
            dragStart = null;
            if (model.GridNode.ViewProperties == null) return;
            var data = new DataObject();
            data.SetData("DragSource", model);
            try { DragDrop.DoDragDrop((DependencyObject)sender, data, model.IsLocked ? DragDropEffects.Copy : DragDropEffects.Copy | DragDropEffects.Move); }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Dashboard widget drag failed."); }
            finally { model.DropZone = string.Empty; }
        }

        private static bool IsCopy(DragEventArgs e) => (e.KeyStates & DragDropKeyStates.ControlKey) != 0;

        private void EditPanel_DragOver(object sender, DragEventArgs e)
        {
            if (!(DataContext is GridNodeViewModel model)) return;
            var source = e.Data.GetData("DragSource") as GridNodeViewModel;
            var element = (FrameworkElement)sender;
            var zone = GridNodeViewModel.ZoneAt(e.GetPosition(element), new Size(element.ActualWidth, element.ActualHeight));
            var copy = IsCopy(e) || source?.IsLocked == true;
            var allowed = model.CanDrop(source, copy, zone);
            model.DropZone = allowed ? zone : string.Empty;
            e.Effects = !allowed ? DragDropEffects.None : copy ? DragDropEffects.Copy : DragDropEffects.Move;
            e.Handled = true;
        }

        private void EditPanel_DragLeave(object sender, DragEventArgs e)
        {
            if (!(DataContext is GridNodeViewModel model)) return;
            var element = (FrameworkElement)sender;
            var point = e.GetPosition(element);
            if (point.X <= 0 || point.Y <= 0 || point.X >= element.ActualWidth || point.Y >= element.ActualHeight) model.DropZone = string.Empty;
        }

        private void EditPanel_Drop(object sender, DragEventArgs e)
        {
            if (!(DataContext is GridNodeViewModel model)) return;
            var zone = model.DropZone;
            model.DropZone = string.Empty;
            var source = e.Data.GetData("DragSource") as GridNodeViewModel;
            if (string.IsNullOrEmpty(zone)) return;
            try { model.Drop(source, IsCopy(e) || source?.IsLocked == true, zone); }
            catch (Exception ex) { LandingPageExtension.logger?.Error(ex, "Dashboard widget drop failed."); }
            e.Handled = true;
        }

        private void PanelMenu_Opening(object sender, ContextMenuEventArgs e)
        {
            (DataContext as GridNodeViewModel)?.RefreshMenus();
        }
    }
}
