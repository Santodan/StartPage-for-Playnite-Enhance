using LandingPage.Controls;
using LandingPage.Models.Layout;
using LandingPage.Views;
using Playnite.SDK;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;

namespace LandingPage.ViewModels.Layout
{
    // Layered groups: the look of the background and the widgets on top (LayerLook), and ready-made arrangements.
    public partial class GridNodeViewModel
    {
        public ICommand ArrangeLayersCommand { get; private set; }
        public ICommand ResetLayerLookCommand { get; private set; }

        private LayerLook watchedLook;
        private Border layerShade;
        // Children only carry layer styling after they were in a layered group; plain groups are never touched.
        private bool layerStyled;

        private void InitializeLayerCommands()
        {
            ArrangeLayersCommand = new RelayCommand<object>(value => Edit(() => ArrangeLayers(value as string)), value => CanArrangeLayers(value as string));
            ResetLayerLookCommand = new RelayCommand(() => Edit(() => GridNode.LayerLook = new LayerLook()), () => EditModeEnabled && !IsLocked && IsLayerGroup);
            Utils.PerformancePolicy.FollowEffects(View, ApplyLayerLook);
            View.MouseEnter += (sender, args) => UpdateTopVisibility(true);
            View.MouseLeave += (sender, args) => UpdateTopVisibility(true);
            View.IsKeyboardFocusWithinChanged += (sender, args) => UpdateTopVisibility(true);
        }

        private void WatchLook(LayerLook look)
        {
            if (watchedLook == look) return;
            if (watchedLook != null) watchedLook.PropertyChanged -= LookChanged;
            watchedLook = look;
            if (look != null) look.PropertyChanged += LookChanged;
        }

        private void LookChanged(object sender, PropertyChangedEventArgs args) => ApplyLayerLook();

        internal void ApplyLayerLook()
        {
            WatchLook(IsLayerGroup ? GridNode.LayerLook : null);
            var elements = View.Children.OfType<GridNodeView>().ToList();
            if (!IsLayerGroup)
            {
                if (!layerStyled) return;
                layerStyled = false;
                if (layerShade != null) View.Children.Remove(layerShade);
                foreach (var element in elements)
                {
                    element.BeginAnimation(UIElement.OpacityProperty, null);
                    element.Opacity = 1; element.Effect = null; element.Clip = null; element.Margin = new Thickness();
                    element.SizeChanged -= BackgroundSizeChanged;
                }
                return;
            }
            layerStyled = true;
            var look = GridNode.LayerLook;
            var background = elements.FirstOrDefault(element => (element.DataContext as GridNodeViewModel)?.IsBackgroundLayer == true);
            if (background == null) return;

            var top = elements.Where(element => element != background).ToList();
            var horizontal = GridNode.Orientation == Orientation.Horizontal;
            for (var i = 0; i < top.Count; i++)
            {
                var first = i == 0; var last = i == top.Count - 1;
                var space = look.TopMargin;
                top[i].Margin = horizontal ? new Thickness(first ? space : 0, space, last ? space : 0, space) : new Thickness(space, first ? space : 0, space, last ? space : 0);
                top[i].Effect = null; top[i].Clip = null;
            }

            background.Margin = new Thickness();
            // The editing controls belong to the panel: keep them sharp while the background itself is edited.
            var blurred = look.Blur > 0 && Utils.PerformancePolicy.EffectsAllowed && (!EditModeEnabled || (IsStackedGroup && !IsEditingBackground));
            background.Effect = blurred ? new BlurEffect { Radius = look.Blur, RenderingBias = RenderingBias.Performance } : null;
            background.SizeChanged -= BackgroundSizeChanged;
            background.SizeChanged += BackgroundSizeChanged;
            ClipBackground(background);

            if (look.Shade > 0)
            {
                // Without a data context of its own the shade would look like a panel to code walking the children.
                if (layerShade == null) layerShade = new Border { IsHitTestVisible = false, DataContext = null };
                layerShade.Background = CreateShade(look);
                layerShade.CornerRadius = new CornerRadius(look.CornerRadius);
                Grid.SetRow(layerShade, Grid.GetRow(background)); Grid.SetRowSpan(layerShade, Grid.GetRowSpan(background));
                Grid.SetColumn(layerShade, Grid.GetColumn(background)); Grid.SetColumnSpan(layerShade, Grid.GetColumnSpan(background));
                // Same level as the background, but later in the grid: over it and under everything else.
                Panel.SetZIndex(layerShade, Panel.GetZIndex(background));
                if (!View.Children.Contains(layerShade)) View.Children.Add(layerShade);
            }
            else if (layerShade != null) View.Children.Remove(layerShade);
            UpdateTopVisibility(false);
        }

        private void BackgroundSizeChanged(object sender, SizeChangedEventArgs args) => ClipBackground((FrameworkElement)sender);

        private void ClipBackground(FrameworkElement background)
        {
            var radius = GridNode.LayerLook.CornerRadius; var blurred = background.Effect != null;
            background.Clip = (radius > 0 || blurred) && background.ActualWidth > 0 && background.ActualHeight > 0
                ? new RectangleGeometry(new Rect(0, 0, background.ActualWidth, background.ActualHeight), radius, radius) : null;
        }

        internal static Brush CreateShade(LayerLook look)
        {
            var color = PanelAppearanceFrame.ParseColor(look.ShadeColor, Colors.Black);
            color.A = 255;
            var clear = Color.FromArgb(0, color.R, color.G, color.B);
            Brush brush;
            switch (look.ShadeFrom)
            {
                case LayerShade.Bottom: brush = new LinearGradientBrush(clear, color, new Point(0, 0), new Point(0, 1)); break;
                case LayerShade.Top: brush = new LinearGradientBrush(color, clear, new Point(0, 0), new Point(0, 1)); break;
                case LayerShade.Left: brush = new LinearGradientBrush(color, clear, new Point(0, 0), new Point(1, 0)); break;
                case LayerShade.Right: brush = new LinearGradientBrush(clear, color, new Point(0, 0), new Point(1, 0)); break;
                case LayerShade.Edges: brush = new RadialGradientBrush(clear, color) { RadiusX = .75, RadiusY = .75 }; break;
                default: brush = new SolidColorBrush(color); break;
            }
            brush.Opacity = look.Shade;
            brush.Freeze();
            return brush;
        }

        // Dims the top layer while the background is edited, and fades it in and out for "only while the mouse is over".
        private void UpdateTopVisibility(bool animate)
        {
            if (!IsLayerGroup) return;
            var hides = GridNode.LayerLook.ShowTopOnHover && !EditModeEnabled;
            if (animate && !hides) return;
            // A clicked widget keeps the focus, so focus only counts while the keyboard is in use.
            var shown = !hides || View.IsMouseOver || (View.IsKeyboardFocusWithin && InputManager.Current.MostRecentInputDevice is KeyboardDevice);
            var target = !shown ? 0 : IsStackedGroup && IsEditingBackground ? 0.3 : 1;
            foreach (var element in View.Children.OfType<GridNodeView>().Where(element => (element.DataContext as GridNodeViewModel)?.IsBackgroundLayer == false))
            {
                if (animate && Utils.PerformancePolicy.ShortAnimationsAllowed && PanelAppearanceFrame.SystemAnimationsEnabled())
                    element.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(target, TimeSpan.FromMilliseconds(shown ? 180 : 400)) { BeginTime = TimeSpan.FromMilliseconds(shown ? 0 : 500) });
                else
                {
                    element.BeginAnimation(UIElement.OpacityProperty, null);
                    element.Opacity = target;
                }
            }
        }

        // ----- Ready-made arrangements of the top layer -----

        // Panels an arrangement offers for widgets; the rest of its panels stay empty and show the background.
        private static readonly Dictionary<string, int> arrangements = new Dictionary<string, int>
        {
            { "Whole", 1 }, { "Bottom", 1 }, { "Top", 1 }, { "Left", 1 }, { "Right", 1 }, { "Center", 1 }, { "TopBottom", 2 }, { "Sides", 2 }, { "Corners", 4 }
        };

        // Panels to carry over: widgets, and nested layered areas as a whole.
        private static IEnumerable<GridNode> Placed(GridNode node)
        {
            if (node.BackgroundChild != null) return new[] { node };
            if (node.IsLeaf) return node.ViewProperties != null ? new[] { node } : Enumerable.Empty<GridNode>();
            return node.Children.SelectMany(Placed);
        }

        private List<GridNode> PlacedOnTop() => GridNode.SizedChildren.SelectMany(Placed).ToList();

        internal bool CanArrangeLayers(string kind)
            => EditModeEnabled && !IsLocked && IsStackedGroup && kind != null && arrangements.TryGetValue(kind, out var slots)
                && PlacedOnTop().Count <= slots && !GridNode.SizedChildren.SelectMany(child => child.Enumerate()).Any(node => node.Locked);

        internal void ArrangeLayers(string kind)
        {
            if (!CanArrangeLayers(kind)) return;
            var widgets = new Queue<GridNode>(PlacedOnTop());
            Func<double, GridNode> slot = size =>
            {
                var node = widgets.Count > 0 ? widgets.Dequeue() : new GridNode();
                node.Size = new GridLength(size, GridUnitType.Star); node.MinSize = 0; node.MaxSize = 0;
                return node;
            };
            Func<double, GridNode> gap = size => new GridNode { Size = new GridLength(size, GridUnitType.Star) };
            Func<Orientation, double, GridNode[], GridNode> group = (orientation, size, children) => new GridNode
            {
                Orientation = orientation, Size = new GridLength(size, GridUnitType.Star), Children = new ObservableCollection<GridNode>(children)
            };
            const Orientation rows = Orientation.Vertical, columns = Orientation.Horizontal;
            var background = GridNode.BackgroundChild;
            foreach (var child in ChildModels.ToList()) child.DetachLayoutObservers();
            View.Children.Clear();
            GridNode top;
            switch (kind)
            {
                case "Bottom": top = group(rows, 1, new[] { gap(2), slot(1) }); break;
                case "Top": top = group(rows, 1, new[] { slot(1), gap(2) }); break;
                case "Left": top = group(columns, 1, new[] { slot(1), gap(2) }); break;
                case "Right": top = group(columns, 1, new[] { gap(2), slot(1) }); break;
                case "Center": top = group(rows, 1, new[] { gap(1), group(columns, 2, new[] { gap(1), slot(2), gap(1) }), gap(1) }); break;
                case "TopBottom": top = group(rows, 1, new[] { slot(1), gap(2), slot(1) }); break;
                case "Sides": top = group(columns, 1, new[] { slot(1), gap(2), slot(1) }); break;
                case "Corners":
                    top = group(rows, 1, new[] { group(columns, 1, new[] { slot(1), gap(1), slot(1) }), gap(1), group(columns, 1, new[] { slot(1), gap(1), slot(1) }) });
                    break;
                default: top = slot(1); break;
            }
            GridNode.Children = new ObservableCollection<GridNode> { background, top };
            IsEditingBackground = false;
        }
    }
}
