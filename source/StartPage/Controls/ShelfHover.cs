using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using System.Windows.Shapes;
using LandingPage.Models;

namespace LandingPage.Controls
{
    public struct ShelfHoverState
    {
        public double Scale, Lift, Angle, Opacity, OffsetX, Skew;
    }
    public static class ShelfHoverMath
    {
        // distanceInCards is signed: negative when the card is to the right of the pointer (Spread pushes it right).
        public static ShelfHoverState Evaluate(ShelveProperties settings, bool active, bool focused, double distanceInCards, double pointerX)
        {
            var state = new ShelfHoverState { Scale = 1, Opacity = 1 };
            if (!active) return state;
            var effect = settings.HoverEffect;
            var influence = focused ? 1d : 0;
            var pointer = Math.Max(-1, Math.Min(1, pointerX));
            if (effect == ShelfHoverEffect.Custom)
            {
                var near = Falloff(settings, Math.Max(0, 1 - Math.Abs(distanceInCards) / settings.HoverRadius));
                influence = focused ? 1 : settings.HoverCustomNeighbors ? near * settings.HoverCustomNeighborStrength : 0;
                state.Scale = 1 + (settings.HoverCustomScale - 1) * influence;
                state.Lift = -settings.HoverCustomMoveY * influence;
                state.OffsetX = settings.HoverCustomMoveX * influence + (focused ? pointer * settings.HoverCustomPointerShift : -Math.Sign(distanceInCards) * settings.HoverCustomPush * near);
                state.Angle = settings.HoverCustomRotate * influence + (focused ? pointer * settings.HoverCustomPointerTilt : 0);
                state.Skew = settings.HoverCustomSkew * influence + (focused ? pointer * settings.HoverCustomPointerSkew : 0);
                if (focused) state.Opacity = settings.HoverCustomOpacity;
            }
            else if (effect == ShelfHoverEffect.Dock || effect == ShelfHoverEffect.Wave || effect == ShelfHoverEffect.Spread)
            {
                influence = Falloff(settings, Math.Max(0, 1 - Math.Abs(distanceInCards) / settings.HoverRadius));
                if (effect == ShelfHoverEffect.Spread && !focused)
                {
                    state.OffsetX = -Math.Sign(distanceInCards) * settings.HoverSpread * influence;
                    influence = 0;
                }
            }
            var amount = effect == ShelfHoverEffect.Classic ? 0.05 : settings.HoverScale - 1;
            if (effect == ShelfHoverEffect.Custom) { }
            else if (effect == ShelfHoverEffect.Press) state.Scale -= Math.Max(0.03, amount * 0.5) * influence;
            else if (effect != ShelfHoverEffect.None && effect != ShelfHoverEffect.Wave) state.Scale += amount * influence;
            if (effect == ShelfHoverEffect.Dock || effect == ShelfHoverEffect.Lift || effect == ShelfHoverEffect.Bounce
                || effect == ShelfHoverEffect.Wave || effect == ShelfHoverEffect.Float)
                state.Lift = (settings.HoverDirection == ShelfHoverDirection.Down ? 1 : -1) * settings.HoverLift * influence;
            if (effect == ShelfHoverEffect.Tilt && focused) state.Angle = pointer * settings.HoverTilt;
            if (effect == ShelfHoverEffect.Lean && focused) state.Angle = settings.HoverTilt;
            if (effect == ShelfHoverEffect.Perspective && focused) state.Skew = pointer * settings.HoverTilt;
            if (focused && effect != ShelfHoverEffect.None) state.Angle += settings.HoverRotate;
            if (settings.HoverShrinkOthers || effect == ShelfHoverEffect.Spotlight)
                state.Scale *= settings.HoverOtherScale + (1 - settings.HoverOtherScale) * (focused ? 1 : influence);
            if (settings.HoverDimOthers || effect == ShelfHoverEffect.Spotlight)
                state.Opacity *= settings.HoverOtherOpacity + (1 - settings.HoverOtherOpacity) * (focused ? 1 : influence);
            return state;
        }

        private static double Falloff(ShelveProperties settings, double proximity)
            => settings.HoverFalloff == ShelfHoverFalloff.Linear ? proximity
            : settings.HoverFalloff == ShelfHoverFalloff.Sharp ? proximity * proximity * proximity : proximity * proximity;

        public static bool IsLooping(ShelfHoverEffect effect) => effect == ShelfHoverEffect.Pulse || effect == ShelfHoverEffect.Float || effect == ShelfHoverEffect.Wiggle;

        public static bool IsLooping(ShelveProperties settings) => settings != null
            && (IsLooping(settings.HoverEffect) || settings.HoverEffect == ShelfHoverEffect.Custom && settings.HoverCustomLoop != ShelfHoverLoop.None);

        // The repeating motion used by an effect (Custom chooses its own).
        public static ShelfHoverLoop LoopOf(ShelveProperties settings)
        {
            switch (settings.HoverEffect)
            {
                case ShelfHoverEffect.Pulse: return ShelfHoverLoop.Pulse;
                case ShelfHoverEffect.Float: return ShelfHoverLoop.Float;
                case ShelfHoverEffect.Wiggle: return ShelfHoverLoop.Wiggle;
                case ShelfHoverEffect.Custom: return settings.HoverCustomLoop;
                default: return ShelfHoverLoop.None;
            }
        }

        public static Point Origin(ShelfHoverDirection direction) => new Point(0.5, direction == ShelfHoverDirection.Down ? 0 : direction == ShelfHoverDirection.Center ? 0.5 : 1);
    }

    public static class ShelfHover
    {
        internal static ButtonBase FindCoverButton(DependencyObject source, DependencyObject container)
        {
            for (var current = source; current != null && current != container;
                current = current is Visual ? VisualTreeHelper.GetParent(current) : LogicalTreeHelper.GetParent(current))
            {
                if (current is ButtonBase button) return button;
            }
            return null;
        }

        public static readonly DependencyProperty SettingsProperty = DependencyProperty.RegisterAttached("Settings", typeof(ShelveProperties), typeof(ShelfHover), new PropertyMetadata(null, Changed));
        public static void SetSettings(DependencyObject target, ShelveProperties value) => target.SetValue(SettingsProperty,value);
        public static ShelveProperties GetSettings(DependencyObject target) => (ShelveProperties)target.GetValue(SettingsProperty);
        // True on a game container while its hover effect is active (also while the pointer is over its enlarged
        // artwork outside the shelf), so templates can keep the play/info buttons visible.
        public static readonly DependencyProperty IsHoveredProperty = DependencyProperty.RegisterAttached("IsHovered", typeof(bool), typeof(ShelfHover), new PropertyMetadata(false));
        public static bool GetIsHovered(DependencyObject target) => (bool)target.GetValue(IsHoveredProperty);
        public static void SetIsHovered(DependencyObject target, bool value) => target.SetValue(IsHoveredProperty, value);

        internal static void SetNavigationHover(ListBoxItem item, bool active)
        {
            (item?.GetValue(ControllerProperty) as Controller)?.SetNavigationItem(item, active);
        }
        private static readonly ConditionalWeakTable<ListBox, Controller> controllers = new ConditionalWeakTable<ListBox, Controller>();
        private static readonly DependencyProperty ControllerProperty = DependencyProperty.RegisterAttached("Controller",typeof(Controller),typeof(ShelfHover));
        private static void Changed(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            if (!(sender is ListBoxItem item)) return;
            item.Loaded -= Loaded; item.Unloaded -= Unloaded;
            if (args.NewValue == null)
            { (item.GetValue(ControllerProperty) as Controller)?.Remove(item); item.ClearValue(ControllerProperty); return; }
            item.Loaded += Loaded; item.Unloaded += Unloaded;
            if (item.IsLoaded) Attach(item);
        }
        private static void Loaded(object sender, RoutedEventArgs args) => Attach((ListBoxItem)sender);
        private static void Unloaded(object sender, RoutedEventArgs args)
        {
            var item = (ListBoxItem)sender;
            (item.GetValue(ControllerProperty) as Controller)?.Remove(item); item.ClearValue(ControllerProperty);
        }
        private static void Attach(ListBoxItem item)
        {
            DependencyObject parent = VisualTreeHelper.GetParent(item);
            while (parent != null && !(parent is ListBox)) parent = VisualTreeHelper.GetParent(parent);
            if (!(parent is ListBox list) || !(item.DataContext is GameModel model) || string.IsNullOrWhiteSpace(model.Game?.Name)) return;
            // The banner stack moves its banners itself.
            if (GetSettings(item)?.DisplayStyle == ShelfDisplayStyle.CardStack) return;
            var controller = controllers.GetValue(list,key => new Controller(key));
            item.SetValue(ControllerProperty,controller); controller.Add(item,GetSettings(item));
        }
        private sealed class Saved
        {
            public DependencyProperty Property; public object Local, Value; public BindingBase Binding;
            public static Saved Capture(DependencyObject item, DependencyProperty property) => new Saved
            { Property = property, Local = item.ReadLocalValue(property), Value = item.GetValue(property), Binding = BindingOperations.GetBindingBase(item,property) };
            public void Restore(DependencyObject item)
            {
                if (Binding != null) BindingOperations.SetBinding(item,Property,Binding);
                else if (Local == DependencyProperty.UnsetValue) item.ClearValue(Property);
                else item.SetCurrentValue(Property,Value);
            }
        }
        private sealed class Item
        {
            public ListBoxItem Element;
            public ScaleTransform Scale = new ScaleTransform();
            public RotateTransform Rotate = new RotateTransform();
            public SkewTransform Skew = new SkewTransform();
            public BlurEffect Blur;
            public TranslateTransform Move = new TranslateTransform();
            public TransformGroup LocalTransform;
            public Rectangle Floating;
            public Canvas Layer;
            public FrameworkElement Source;
            public DispatcherTimer ReturnTimer;
            public DropShadowEffect Glow;
            public Saved[] Original;
            public ShelfHoverState Target = new ShelfHoverState { Scale = 1, Opacity = 1 };
            public bool Focused;
            public void RemoveFloating()
            {
                ReturnTimer?.Stop();
                if (Floating == null) return;
                Layer.Children.Remove(Floating); Floating.Fill = null; Floating = null; Source = null; Layer = null;
                Element.SetCurrentValue(UIElement.RenderTransformProperty,LocalTransform);
                Element.SetCurrentValue(UIElement.OpacityProperty,(double)Original[2].Value * Target.Opacity);
            }
            public void Restore()
            {
                RemoveFloating(); Element.BeginAnimation(UIElement.OpacityProperty,null); Element.ClearValue(IsHoveredProperty);
                foreach (var saved in Original) saved.Restore(Element);
            }
        }
        private sealed class Controller
        {
            private readonly ListBox list;
            private readonly Dictionary<ListBoxItem, Item> items = new Dictionary<ListBoxItem, Item>();
            private ShelveProperties settings;
            private bool scheduled;
            private double? queuedAt;
            private TimeSpan lastAppliedRenderTime = TimeSpan.MinValue;
            private TimeSpan lastDiagnosticRenderTime = TimeSpan.MinValue;
            // Collect in memory during motion; write one summary after leaving.
            private System.Diagnostics.Stopwatch hoverWatch;
            private double lastFrame, maxFrameGap, maxApply, maxQueueDelay;
            private int frames, slowFrames, applyCount, focusChanges, overlaysCreated, overlaysRemoved;
            private ListBoxItem previousFocus;
            private ListBoxItem navigationItem;

            public void SetNavigationItem(ListBoxItem item, bool active)
            {
                if (active && items.ContainsKey(item)) navigationItem = item;
                else if (ReferenceEquals(item,navigationItem)) navigationItem = null;
                else return;
                EndEscape();
                Apply(false);
            }
            private System.Threading.Tasks.Task diagnosticWrite;
            private void BeginDiagnostics()
            {
                if (hoverWatch != null || LandingPageExtension.Instance?.SettingsViewModel?.Settings?.EnableDashboardDiagnostics != true) return;
                hoverWatch = System.Diagnostics.Stopwatch.StartNew();
                lastFrame = maxFrameGap = maxApply = maxQueueDelay = 0;
                lastDiagnosticRenderTime = TimeSpan.MinValue;
                frames = slowFrames = applyCount = focusChanges = overlaysCreated = overlaysRemoved = 0;
                previousFocus = null; CompositionTarget.Rendering += DiagnoseFrame;
            }
            private void DiagnoseFrame(object sender, EventArgs args)
            {
                var rendering = args as RenderingEventArgs;
                if (rendering != null && rendering.RenderingTime == lastDiagnosticRenderTime) return;
                if (rendering != null) lastDiagnosticRenderTime = rendering.RenderingTime;
                var now = hoverWatch.Elapsed.TotalMilliseconds;
                if (lastFrame > 0) { var gap = now-lastFrame; maxFrameGap = Math.Max(maxFrameGap,gap); if (gap > 34) ++slowFrames; }
                lastFrame = now; ++frames;
            }
            private void EndDiagnostics(string reason)
            {
                if (hoverWatch == null) return;
                CompositionTarget.Rendering -= DiagnoseFrame;
                var message = $"Shelf hover performance: reason={reason}, effect={settings?.HoverEffect}, direction={settings?.HoverDirection}, overflow={settings?.HoverReserveSpace}, details={settings?.HoverShowDetails}, glow={settings?.HoverGlow}, durationMs={hoverWatch.ElapsedMilliseconds}, frames={frames}, gapsOver34ms={slowFrames}, maxFrameGapMs={maxFrameGap:F1}, updates={applyCount}, maxUpdateMs={maxApply:F2}, maxInputQueueMs={maxQueueDelay:F1}, focusChanges={focusChanges}, overlaysCreated={overlaysCreated}, overlaysRemoved={overlaysRemoved}, realizedCards={items.Count}, renderTier={RenderCapability.Tier >> 16}.";
                hoverWatch = null; previousFocus = null;
                var plugin = LandingPageExtension.Instance;
                diagnosticWrite = ExtensionDiagnostics.RecordAsync(plugin,message);
            }

            internal Func<bool> AnimationsEnabled = () => SystemParameters.ClientAreaAnimation;
            public Controller(ListBox list)
            {
                this.list = list;
                list.PreviewMouseMove += (sender,args) => Schedule();
                list.MouseLeave += (sender,args) => ListMouseLeave();
                list.IsVisibleChanged += (sender,args) => { if (!list.IsVisible) { CancelScheduled(); ClearFloating(); EndDiagnostics("hidden"); } };
                list.SizeChanged += (sender,args) => PositionFloating();
                list.AddHandler(ScrollViewer.ScrollChangedEvent,new ScrollChangedEventHandler((sender,args) => { PositionFloating(); Schedule(); }));
            }
            public void Add(ListBoxItem element, ShelveProperties value)
            {
                if (value == null) return;
                if (!ReferenceEquals(settings,value))
                {
                    if (settings != null) settings.PropertyChanged -= SettingsChanged;
                    settings = value; settings.PropertyChanged += SettingsChanged;
                }
                if (items.ContainsKey(element)) return;
                var state = new Item { Element = element, Original = new[] {
                    Saved.Capture(element,UIElement.RenderTransformProperty), Saved.Capture(element,UIElement.RenderTransformOriginProperty),
                    Saved.Capture(element,UIElement.OpacityProperty), Saved.Capture(element,UIElement.EffectProperty), Saved.Capture(element,Panel.ZIndexProperty) } };
                state.LocalTransform = new TransformGroup();
                // Hover first, then the container's own transform, so an existing offset is moved but never scaled.
                state.LocalTransform.Children.Add(state.Scale); state.LocalTransform.Children.Add(state.Skew); state.LocalTransform.Children.Add(state.Rotate); state.LocalTransform.Children.Add(state.Move);
                if (element.RenderTransform != null) state.LocalTransform.Children.Add(element.RenderTransform);
                element.SetCurrentValue(UIElement.RenderTransformProperty,state.LocalTransform);
                element.SetCurrentValue(UIElement.RenderTransformOriginProperty,ShelfHoverMath.Origin(settings.HoverDirection));
                Utils.PerformancePolicy.Changed -= PerformanceChanged; Utils.PerformancePolicy.Changed += PerformanceChanged;
                items[element] = state; element.SizeChanged += ItemSizeChanged;
            }
            public void Remove(ListBoxItem element)
            {
                if (ReferenceEquals(navigationItem,element)) navigationItem = null;
                if (items.TryGetValue(element,out var state)) { if (ReferenceEquals(escaped,state)) EndEscape(); element.SizeChanged -= ItemSizeChanged; state.Restore(); items.Remove(element); }
                if (items.Count == 0) { Utils.PerformancePolicy.Changed -= PerformanceChanged; CancelScheduled(); EndDiagnostics("unloaded"); if (settings != null) settings.PropertyChanged -= SettingsChanged; settings = null; }
            }
            private void SettingsChanged(object sender, PropertyChangedEventArgs args)
            {
                if (!args.PropertyName.StartsWith("Hover",StringComparison.Ordinal) && args.PropertyName != nameof(ShelveProperties.DisplayStyle)) return;
                if (args.PropertyName == nameof(ShelveProperties.HoverReserveSpace)) ClearFloating();
                Apply(list.IsMouseOver);
            }
            // Step 26.1: a game that keeps moving under the pointer comes to rest; pointing at it again raises it without the loop.
            private void PerformanceChanged(object sender, EventArgs args) { if (!Utils.PerformancePolicy.LoopsAllowed && settings != null && ShelfHoverMath.IsLooping(settings) && list.IsLoaded && items.Values.Any(item => item.Focused)) Apply(false); }
            private void ItemSizeChanged(object sender, SizeChangedEventArgs args) => PositionFloating();
            private void Schedule()
            {
                if (scheduled || !list.IsLoaded || !list.IsVisible) return;
                scheduled = true; queuedAt = hoverWatch?.Elapsed.TotalMilliseconds;
                CompositionTarget.Rendering += ApplyScheduled;
            }
            private void CancelScheduled()
            {
                CompositionTarget.Rendering -= ApplyScheduled;
                scheduled = false; queuedAt = null;
            }
            private void ApplyScheduled(object sender, EventArgs args)
            {
                var rendering = args as RenderingEventArgs;
                if (rendering != null && rendering.RenderingTime == lastAppliedRenderTime) return;
                if (rendering != null) lastAppliedRenderTime = rendering.RenderingTime;
                if (queuedAt.HasValue && hoverWatch != null) maxQueueDelay = Math.Max(maxQueueDelay,hoverWatch.Elapsed.TotalMilliseconds-queuedAt.Value);
                CancelScheduled(); Apply(list.IsMouseOver);
            }
            private Point Center(ListBoxItem element)
            {
                var parent = VisualTreeHelper.GetParent(element) as Visual;
                var offset = VisualTreeHelper.GetOffset(element);
                return parent == null ? new Point() : parent.TransformToAncestor(list).Transform(new Point(offset.X + element.ActualWidth / 2,offset.Y + element.ActualHeight / 2));
            }
            private static ContentPresenter FindContent(DependencyObject root)
            {
                if (root is ContentPresenter presenter) return presenter;
                for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); ++index)
                { var found = FindContent(VisualTreeHelper.GetChild(root,index)); if (found != null) return found; }
                return null;
            }
            private bool Float(Item state)
            {
                if (state.Floating != null) return true;
                DependencyObject parent = list;
                while (parent != null && !(parent is Views.StartPageView)) parent = VisualTreeHelper.GetParent(parent);
                var layer = (parent as Views.StartPageView)?.FindName("ShelfHoverLayer") as Canvas;
                var presenter = FindContent(state.Element);
                // Use the data-template root, not the presenter: the presenter may
                // have a narrow layout clip even when the artwork has a fixed width.
                var source = presenter != null && VisualTreeHelper.GetChildrenCount(presenter) > 0
                    ? VisualTreeHelper.GetChild(presenter,0) as FrameworkElement : null;
                if (layer == null || source == null || source.ActualWidth <= 0 || source.ActualHeight <= 0) return false;
                var transforms = new TransformGroup(); transforms.Children.Add(state.Scale); transforms.Children.Add(state.Skew); transforms.Children.Add(state.Rotate); transforms.Children.Add(state.Move);
                state.Element.BeginAnimation(UIElement.OpacityProperty,null);
                // The hidden original keeps the hover transform, so its play/info buttons and click area
                // stay exactly under the drawn artwork (inside the shelf; outside it the overlay takes input).
                state.Layer = layer; state.Source = source;
                state.Floating = new Rectangle { Fill = new VisualBrush(source) { AutoLayoutContent = false, Stretch = Stretch.None,
                    AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top, ViewboxUnits = BrushMappingMode.Absolute }, RenderTransform = transforms,
                    CacheMode = new BitmapCache(1.5), IsHitTestVisible = false, Opacity = (double)state.Original[2].Value * state.Target.Opacity };
                state.Element.SetCurrentValue(UIElement.OpacityProperty,0d);
                // Fix the viewport for this hover. Descendant drawing bounds change
                // when hover buttons/glows appear and must never move the pivot.
                var bounds = new Rect(source.RenderSize);
                state.Floating.Width = bounds.Width; state.Floating.Height = bounds.Height;
                ((VisualBrush)state.Floating.Fill).Viewbox = bounds;
                layer.Children.Add(state.Floating); Position(state);
                if (hoverWatch != null) ++overlaysCreated;
                return true;
            }
            private void Position(Item state)
            {
                if (state.Floating == null || !state.Source.IsLoaded) return;
                // Where the artwork sits without the hover transform (the original's own transform still applies).
                var local = state.Source.TranslatePoint(new Point(),state.Element);
                if (state.Original[0].Value is Transform original && !original.Value.IsIdentity)
                {
                    var origin = state.Original[1].Value is Point relative ? relative : new Point();
                    var pivot = new Point(origin.X * state.Element.ActualWidth,origin.Y * state.Element.ActualHeight);
                    var matrix = original.Value; var shifted = new Point(local.X - pivot.X,local.Y - pivot.Y);
                    shifted = matrix.Transform(shifted); local = new Point(shifted.X + pivot.X,shifted.Y + pivot.Y);
                }
                var parent = VisualTreeHelper.GetParent(state.Element) as UIElement;
                var offset = VisualTreeHelper.GetOffset(state.Element);
                var point = parent == null ? state.Source.TranslatePoint(new Point(),state.Layer) : parent.TranslatePoint(new Point(offset.X + local.X,offset.Y + local.Y),state.Layer);
                Canvas.SetLeft(state.Floating,point.X); Canvas.SetTop(state.Floating,point.Y);
                state.Floating.RenderTransformOrigin = ShelfHoverMath.Origin(settings?.HoverDirection ?? ShelfHoverDirection.Up);
                SyncElementOrigin(state);
            }
            // The hidden original pivots around the same point as the overlay, so both line up exactly.
            private void SyncElementOrigin(Item state)
            {
                var origin = ShelfHoverMath.Origin(settings?.HoverDirection ?? ShelfHoverDirection.Up);
                if (state.Floating == null || state.Source == null || state.Element.ActualWidth <= 0 || state.Element.ActualHeight <= 0)
                { state.Element.SetCurrentValue(UIElement.RenderTransformOriginProperty,origin); return; }
                var local = state.Source.TranslatePoint(new Point(),state.Element);
                state.Element.SetCurrentValue(UIElement.RenderTransformOriginProperty,new Point(
                    (local.X + origin.X * state.Source.ActualWidth) / state.Element.ActualWidth,
                    (local.Y + origin.Y * state.Source.ActualHeight) / state.Element.ActualHeight));
            }

            // Step 25.2: enlarged artwork can reach outside the shelf. While the pointer is over that part, the hover
            // stays on and the overlay takes the clicks (forwarded to the game's buttons or the game itself).
            private Item escaped;
            private static bool PointerInside(FrameworkElement element)
            {
                var point = Mouse.GetPosition(element);
                return point.X >= 0 && point.Y >= 0 && point.X <= element.Width && point.Y <= element.Height;
            }
            // The scrolling area that clips the games (smaller than the list when it has padding or a scrollbar).
            private FrameworkElement viewport;
            private FrameworkElement Viewport()
            {
                if (viewport != null && viewport.IsLoaded) return viewport;
                viewport = FindViewport(list) ?? list;
                return viewport;
            }
            private static FrameworkElement FindViewport(DependencyObject root)
            {
                for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); ++index)
                {
                    var child = VisualTreeHelper.GetChild(root,index);
                    if (child is ScrollContentPresenter presenter) return presenter;
                    var found = FindViewport(child); if (found != null) return found;
                }
                return null;
            }
            private bool PointerInsideList()
            {
                var area = Viewport();
                var point = Mouse.GetPosition(area);
                return point.X >= 0 && point.Y >= 0 && point.X <= area.ActualWidth && point.Y <= area.ActualHeight;
            }
            private Item EscapeCandidate() => items.Values.FirstOrDefault(state => state.Focused && state.Floating != null && PointerInside(state.Floating));
            private void ListMouseLeave()
            {
                CancelScheduled();
                if (navigationItem != null) return;
                var focused = escaped == null ? EscapeCandidate() : null;
                if (focused != null) { Escape(focused); return; }
                if (escaped != null) return;
                Apply(false); EndDiagnostics("mouse leave");
            }
            // The overlay layer never takes input, so the window follows the pointer while it is over artwork
            // outside the shelf: every move (and a short timer, for fast exits) decides whether the hover continues.
            private Window escapeWindow;
            private DispatcherTimer escapeTimer;
            private void Escape(Item state)
            {
                escaped = state;
                escapeWindow = Window.GetWindow(list);
                if (escapeWindow != null)
                {
                    escapeWindow.AddHandler(UIElement.PreviewMouseMoveEvent,new MouseEventHandler(EscapedMove),true);
                    escapeWindow.AddHandler(UIElement.PreviewMouseLeftButtonDownEvent,new MouseButtonEventHandler(EscapedClick),false);
                    escapeWindow.MouseLeave += EscapedLeave; escapeWindow.Deactivated += EscapedDeactivated;
                }
                if (escapeTimer == null)
                {
                    escapeTimer = new DispatcherTimer(DispatcherPriority.Input,list.Dispatcher) { Interval = TimeSpan.FromMilliseconds(120) };
                    escapeTimer.Tick += (sender,args) => CheckEscape();
                }
                escapeTimer.Start();
            }
            private void EndEscape()
            {
                escaped = null; escapeTimer?.Stop();
                if (escapeWindow == null) return;
                escapeWindow.RemoveHandler(UIElement.PreviewMouseMoveEvent,new MouseEventHandler(EscapedMove));
                escapeWindow.RemoveHandler(UIElement.PreviewMouseLeftButtonDownEvent,new MouseButtonEventHandler(EscapedClick));
                escapeWindow.MouseLeave -= EscapedLeave; escapeWindow.Deactivated -= EscapedDeactivated;
                escapeWindow = null;
            }
            private void EscapedMove(object sender, MouseEventArgs args) => CheckEscape();
            private void EscapedLeave(object sender, MouseEventArgs args) => EndEscapedHover();
            private void EscapedDeactivated(object sender, EventArgs args) => EndEscapedHover();
            internal void CheckEscape()
            {
                if (escaped == null) return;
                // Back over the shelf: the shelf takes over again.
                if (PointerInsideList()) { EndEscape(); Schedule(); return; }
                if (escaped.Floating != null && list.IsVisible && PointerInside(escaped.Floating)) { ApplyAt(Mouse.GetPosition(list),escaped.Element); return; }
                EndEscapedHover();
            }
            private void EndEscapedHover()
            {
                if (escaped == null) return;
                EndEscape();
                if (PointerInsideList()) Schedule();
                else { ApplyAt(Mouse.GetPosition(list),null); EndDiagnostics("mouse leave"); }
            }
            private void EscapedClick(object sender, MouseButtonEventArgs args)
            {
                var state = escaped;
                if (state?.Floating == null || state.Source == null || PointerInsideList()) return;
                if (!PointerInside(state.Floating)) { EndEscapedHover(); return; }
                args.Handled = true;
                // The overlay's own transform maps the pointer back onto the unscaled artwork.
                var point = args.GetPosition(state.Floating);
                var button = FindCoverButton(state.Source.InputHitTest(point) as DependencyObject, state.Source);
                if (button != null)
                {
                    if (button.IsEnabled) button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent,button));
                    return;
                }
                var forwarded = new MouseButtonEventArgs(args.MouseDevice,args.Timestamp,MouseButton.Left)
                    { RoutedEvent = args.ClickCount >= 2 ? Control.MouseDoubleClickEvent : UIElement.PreviewMouseLeftButtonDownEvent, Source = state.Element };
                state.Element.RaiseEvent(forwarded);
            }
            internal bool IsEscaped => escaped != null;
            private void PositionFloating() { foreach (var state in items.Values) Position(state); }
            private void ClearFloating() { EndEscape(); foreach (var state in items.Values) state.RemoveFloating(); }
            private void Apply(bool active)
            {
                if (settings == null || !list.IsLoaded) return;
                if (navigationItem?.IsVisible == true)
                {
                    ApplyAt(Center(navigationItem),navigationItem);
                    return;
                }
                var over = active && escaped == null ? items.Keys.FirstOrDefault(item => item.IsMouseOver) : null;
                // Over the list but outside its scrolling area, on enlarged artwork: let the artwork take input.
                if (active && escaped == null && over == null && !PointerInsideList() && EscapeCandidate() is Item candidate) Escape(candidate);
                ApplyAt(Mouse.GetPosition(list),escaped != null ? escaped.Element : over);
            }
            private void ApplyAt(Point pointer, ListBoxItem focused)
            {
                if (settings == null) return;
                var active = focused != null;
                if (active) BeginDiagnostics();
                var updateStart = hoverWatch?.Elapsed.TotalMilliseconds;
                if (escaped != null && (escaped.Floating == null || !ReferenceEquals(escaped.Element,focused))) EndEscape();
                if (hoverWatch != null) { ++applyCount; if (!ReferenceEquals(focused,previousFocus)) { ++focusChanges; previousFocus = focused; } }
                foreach (var pair in items.ToArray())
                {
                    var state = pair.Value; var element = pair.Key;
                    if (!element.IsVisible) continue;
                    var center = Center(element); var dx = pointer.X - center.X; var dy = pointer.Y - center.Y;
                    var row = settings.DisplayStyle == ShelfDisplayStyle.CoverRow || settings.DisplayStyle == ShelfDisplayStyle.WideCards;
                    var distance = row ? dx / Math.Max(1,element.ActualWidth)
                        : (dx < 0 ? -1 : 1) * Math.Sqrt(Math.Pow(dx / Math.Max(1,element.ActualWidth),2) + Math.Pow(dy / Math.Max(1,element.ActualHeight),2));
                    var isFocused = ReferenceEquals(element,focused);
                    var target = ShelfHoverMath.Evaluate(settings,active,isFocused,distance,dx / Math.Max(1,element.ActualWidth / 2));
                    var raised = target.Scale > 1.001 || Math.Abs(target.Lift) > 0.001 || Math.Abs(target.Angle) > 0.001 || Math.Abs(target.Skew) > 0.001
                        || (isFocused && (settings.HoverGlow || ShelfHoverMath.IsLooping(settings) || Math.Abs(target.OffsetX) > 0.001 || target.Opacity < 0.999));
                    if (settings.HoverReserveSpace && raised) Float(state);
                    var visual = (UIElement)state.Floating ?? element;
                    visual.SetCurrentValue(UIElement.RenderTransformOriginProperty,ShelfHoverMath.Origin(settings.HoverDirection));
                    if (state.Floating != null) SyncElementOrigin(state);
                    if (GetIsHovered(element) != isFocused) element.SetValue(IsHoveredProperty,isFocused);
                    var animationsOff = !Utils.PerformancePolicy.ShortAnimationsAllowed || settings.HoverRespectWindowsAnimations && !AnimationsEnabled();
                    var resting = !isFocused && Math.Abs(target.Scale-1) < 0.001 && Math.Abs(target.Lift) < 0.001 && Math.Abs(target.OffsetX) < 0.001;
                    var duration = animationsOff ? 0 : settings.HoverEffect == ShelfHoverEffect.Classic ? 100
                        : resting && settings.HoverExitDuration > 0 ? settings.HoverExitDuration : settings.HoverDuration;
                    var entering = isFocused && !state.Focused;
                    var delay = entering && !animationsOff ? settings.HoverDelay : 0;
                    var custom = settings.HoverEffect == ShelfHoverEffect.Custom;
                    var bounce = (settings.HoverEffect == ShelfHoverEffect.Bounce || custom && settings.HoverCustomEnter == ShelfHoverEnter.Bounce) && entering && duration > 0;
                    var pop = (settings.HoverEffect == ShelfHoverEffect.Pop || custom && settings.HoverCustomEnter == ShelfHoverEnter.Overshoot) && entering;
                    // Leaving a looping effect always replaces the loop, even when the resting value did not change.
                    var leavingLoop = state.Focused && !isFocused && ShelfHoverMath.IsLooping(settings);
                    Animate(state.Scale,ScaleTransform.ScaleXProperty,leavingLoop ? double.NaN : state.Target.Scale,target.Scale,duration,bounce,delay,pop);
                    Animate(state.Scale,ScaleTransform.ScaleYProperty,leavingLoop ? double.NaN : state.Target.Scale,target.Scale,duration,bounce,delay,pop);
                    Animate(state.Move,TranslateTransform.YProperty,leavingLoop ? double.NaN : state.Target.Lift,target.Lift,duration,bounce,delay,false);
                    Animate(state.Move,TranslateTransform.XProperty,state.Target.OffsetX,target.OffsetX,duration,false,0,false);
                    Animate(state.Rotate,RotateTransform.AngleProperty,leavingLoop ? double.NaN : state.Target.Angle,target.Angle,duration,false,delay,false);
                    Animate(state.Skew,SkewTransform.AngleXProperty,state.Target.Skew,target.Skew,duration,false,delay,false);
                    var opacity = (double)state.Original[2].Value;
                    Animate(visual,UIElement.OpacityProperty,state.Target.Opacity * opacity,target.Opacity * opacity,duration);
                    visual.SetCurrentValue(Panel.ZIndexProperty,raised ? (isFocused ? 100 : (int)(target.Scale * 10)) : state.Original[4].Value);
                    // The hidden original is the click target inside the shelf: keep the hovered game above its neighbours.
                    if (state.Floating != null) element.SetCurrentValue(Panel.ZIndexProperty,raised ? (isFocused ? 100 : (int)(target.Scale * 10)) : state.Original[4].Value);
                    if (settings.HoverGlow && isFocused)
                    {
                        if (state.Glow == null) state.Glow = new DropShadowEffect { ShadowDepth = 0, Opacity = 0.8 };
                        state.Glow.Color = (Color)ColorConverter.ConvertFromString(settings.HoverGlowColor); state.Glow.BlurRadius = settings.HoverGlowRadius;
                        state.Glow.Opacity = settings.HoverGlowOpacity; state.Glow.ShadowDepth = settings.HoverShadowDepth; state.Glow.Direction = settings.HoverShadowDirection;
                        visual.SetCurrentValue(UIElement.EffectProperty,state.Glow);
                    }
                    else if (settings.HoverBlurOthers && active && !isFocused && settings.HoverBlurRadius > 0)
                    {
                        if (state.Blur == null) state.Blur = new BlurEffect { KernelType = KernelType.Gaussian };
                        state.Blur.Radius = settings.HoverBlurRadius;
                        visual.SetCurrentValue(UIElement.EffectProperty,state.Blur);
                    }
                    else visual.SetCurrentValue(UIElement.EffectProperty,state.Floating != null ? null : state.Original[3].Value);
                    if (entering && duration > 0 && Utils.PerformancePolicy.LoopsAllowed) StartLoop(state,target,duration + delay);
                    state.Target = target; state.Focused = isFocused;
                    if (state.Floating != null)
                    {
                        if (raised) state.ReturnTimer?.Stop();
                        else if (duration == 0) { if (ReferenceEquals(escaped,state)) EndEscape(); state.RemoveFloating(); if (hoverWatch != null) ++overlaysRemoved; }
                        else if (state.ReturnTimer == null || !state.ReturnTimer.IsEnabled)
                        {
                            if (state.ReturnTimer == null)
                            {
                                state.ReturnTimer = new DispatcherTimer(DispatcherPriority.Render,list.Dispatcher);
                                state.ReturnTimer.Tick += (sender,args) => { state.ReturnTimer.Stop(); if (state.Target.Scale <= 1.001 && Math.Abs(state.Target.Lift) < 0.001 && Math.Abs(state.Target.Angle) < 0.001 && Math.Abs(state.Target.Skew) < 0.001 && !(state.Focused && (settings?.HoverGlow == true || ShelfHoverMath.IsLooping(settings)))) { if (ReferenceEquals(escaped,state)) EndEscape(); state.RemoveFloating(); if (hoverWatch != null) ++overlaysRemoved; } };
                            }
                            state.ReturnTimer.Interval = TimeSpan.FromMilliseconds(duration * 1.6 + 20); state.ReturnTimer.Start();
                        }
                    }
                }
                if (updateStart.HasValue && hoverWatch != null) maxApply = Math.Max(maxApply,hoverWatch.Elapsed.TotalMilliseconds-updateStart.Value);
            }
            private IEasingFunction Easing()
            {
                switch (settings.HoverEasing)
                {
                    case ShelfHoverEasing.Linear: return null;
                    case ShelfHoverEasing.Spring: return new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.25 };
                    case ShelfHoverEasing.EaseInOut: return new SineEase { EasingMode = EasingMode.EaseInOut };
                    case ShelfHoverEasing.Snappy: return new ExponentialEase { EasingMode = EasingMode.EaseOut, Exponent = 6 };
                    case ShelfHoverEasing.Bounce: return new BounceEase { EasingMode = EasingMode.EaseOut, Bounces = 2, Bounciness = 3 };
                    case ShelfHoverEasing.Elastic: return new ElasticEase { EasingMode = EasingMode.EaseOut, Oscillations = 2, Springiness = 5 };
                    default: return new QuadraticEase { EasingMode = EasingMode.EaseOut };
                }
            }
            private void Animate(Animatable target, DependencyProperty property, double previous, double value, int milliseconds, bool bounce, int delay, bool pop)
            {
                if (Math.Abs(previous-value) < 0.001) return;
                if (milliseconds == 0) { target.BeginAnimation(property,null); target.SetCurrentValue(property,value); return; }
                var begin = TimeSpan.FromMilliseconds(delay);
                if (bounce)
                {
                    var animation = new DoubleAnimationUsingKeyFrames { Duration = TimeSpan.FromMilliseconds(milliseconds * 1.6), BeginTime = begin };
                    animation.KeyFrames.Add(new EasingDoubleKeyFrame(value + (value-previous)*0.20,KeyTime.FromPercent(0.55),new QuadraticEase { EasingMode = EasingMode.EaseOut }));
                    animation.KeyFrames.Add(new EasingDoubleKeyFrame(value,KeyTime.FromPercent(1),new QuadraticEase { EasingMode = EasingMode.EaseInOut })); target.BeginAnimation(property,animation);
                }
                else target.BeginAnimation(property,new DoubleAnimation(value,TimeSpan.FromMilliseconds(milliseconds))
                    { BeginTime = begin, EasingFunction = pop ? new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.9 } : Easing() });
            }
            // Pulse, Float and Wiggle keep moving while the pointer stays on the game; leaving it animates back to rest.
            private void StartLoop(Item state, ShelfHoverState target, int startAfter)
            {
                var period = TimeSpan.FromMilliseconds(settings.HoverLoopDuration / 2d);
                var begin = TimeSpan.FromMilliseconds(startAfter);
                var smooth = new SineEase { EasingMode = EasingMode.EaseInOut };
                // Added on top of the enter animation (Compose + additive), so the game still grows in first.
                var custom = settings.HoverEffect == ShelfHoverEffect.Custom;
                switch (ShelfHoverMath.LoopOf(settings))
                {
                    case ShelfHoverLoop.Pulse:
                        var grow = custom ? settings.HoverCustomLoopAmount / 100 : Math.Max(0.03, (settings.HoverScale - 1) * 0.4);
                        foreach (var property in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty })
                            state.Scale.BeginAnimation(property,new DoubleAnimation(0,grow,period) { IsAdditive = true, BeginTime = begin, AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = smooth },HandoffBehavior.Compose);
                        break;
                    case ShelfHoverLoop.Float:
                        var bob = custom ? settings.HoverCustomLoopAmount : Math.Abs(target.Lift) > 0.5 ? -target.Lift * 0.65 : (settings.HoverDirection == ShelfHoverDirection.Down ? 6 : -6);
                        state.Move.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(0,bob,period) { IsAdditive = true, BeginTime = begin, AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = smooth },HandoffBehavior.Compose);
                        break;
                    case ShelfHoverLoop.Sway:
                        var sway = custom ? settings.HoverCustomLoopAmount : 4;
                        var swing = new DoubleAnimationUsingKeyFrames { IsAdditive = true, Duration = TimeSpan.FromMilliseconds(settings.HoverLoopDuration), BeginTime = begin, RepeatBehavior = RepeatBehavior.Forever };
                        swing.KeyFrames.Add(new DiscreteDoubleKeyFrame(0,KeyTime.FromPercent(0)));
                        swing.KeyFrames.Add(new EasingDoubleKeyFrame(sway,KeyTime.FromPercent(0.25),smooth));
                        swing.KeyFrames.Add(new EasingDoubleKeyFrame(-sway,KeyTime.FromPercent(0.75),smooth));
                        swing.KeyFrames.Add(new EasingDoubleKeyFrame(0,KeyTime.FromPercent(1),smooth));
                        state.Rotate.BeginAnimation(RotateTransform.AngleProperty,swing,HandoffBehavior.Compose);
                        break;
                    case ShelfHoverLoop.Spin:
                        state.Rotate.BeginAnimation(RotateTransform.AngleProperty,null); state.Rotate.SetCurrentValue(RotateTransform.AngleProperty,target.Angle);
                        state.Rotate.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(0,360,TimeSpan.FromMilliseconds(settings.HoverLoopDuration))
                            { IsAdditive = true, BeginTime = TimeSpan.FromMilliseconds(Math.Max(0, startAfter - settings.HoverDuration)), FillBehavior = FillBehavior.Stop, EasingFunction = smooth },HandoffBehavior.Compose);
                        break;
                    case ShelfHoverLoop.Wiggle:
                        var angle = custom ? Math.Max(1, settings.HoverCustomLoopAmount) : Math.Max(2, settings.HoverTilt);
                        state.Rotate.BeginAnimation(RotateTransform.AngleProperty,null); state.Rotate.SetCurrentValue(RotateTransform.AngleProperty,target.Angle);
                        var wiggle = new DoubleAnimationUsingKeyFrames { IsAdditive = true, Duration = TimeSpan.FromMilliseconds(settings.HoverLoopDuration), BeginTime = TimeSpan.FromMilliseconds(Math.Max(0, startAfter - settings.HoverDuration)) };
                        wiggle.KeyFrames.Add(new DiscreteDoubleKeyFrame(0,KeyTime.FromPercent(0)));
                        wiggle.KeyFrames.Add(new EasingDoubleKeyFrame(angle,KeyTime.FromPercent(0.2),smooth));
                        wiggle.KeyFrames.Add(new EasingDoubleKeyFrame(-angle,KeyTime.FromPercent(0.45),smooth));
                        wiggle.KeyFrames.Add(new EasingDoubleKeyFrame(angle / 2,KeyTime.FromPercent(0.7),smooth));
                        wiggle.KeyFrames.Add(new EasingDoubleKeyFrame(0,KeyTime.FromPercent(1),smooth));
                        state.Rotate.BeginAnimation(RotateTransform.AngleProperty,wiggle,HandoffBehavior.Compose);
                        break;
                }
            }
            private void Animate(UIElement target, DependencyProperty property, double previous, double value, int milliseconds)
            {
                if (Math.Abs(previous-value) < 0.001) return;
                if (milliseconds == 0) { target.BeginAnimation(property,null); target.SetCurrentValue(property,value); return; }
                target.BeginAnimation(property,new DoubleAnimation(value,TimeSpan.FromMilliseconds(milliseconds)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
            }
        }
    }
}
