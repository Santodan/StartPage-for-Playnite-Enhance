using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using LandingPage.Models;

namespace LandingPage.Controls
{
    // Step 25.19 (owner request): the "Banner stack" shelf style. One game in front, the next ones peeking out behind it;
    // flipping sends the front banner to the back. Only the banners on screen are built, so long shelves stay light.
    public class CardStackPanel : Panel
    {
        private const double Smallest = 60;
        private const int FlipMilliseconds = 350;

        public static readonly DependencyProperty SettingsProperty = DependencyProperty.Register(nameof(Settings), typeof(ShelveProperties), typeof(CardStackPanel),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsMeasure, SettingsChanged));
        public ShelveProperties Settings { get => (ShelveProperties)GetValue(SettingsProperty); set => SetValue(SettingsProperty, value); }

        // The banner in front as a running number (the item is this modulo the number of games), in between while flipping.
        public static readonly DependencyProperty PositionProperty = DependencyProperty.Register("Position", typeof(double), typeof(CardStackPanel),
            new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsArrange));
        private double Position => (double)GetValue(PositionProperty);

        // On the game containers, for the banner template.
        public static readonly DependencyProperty IsFrontProperty = DependencyProperty.RegisterAttached("IsFront", typeof(bool), typeof(CardStackPanel), new PropertyMetadata(false));
        public static bool GetIsFront(DependencyObject item) => (bool)item.GetValue(IsFrontProperty);
        public static readonly DependencyProperty CanFlipProperty = DependencyProperty.RegisterAttached("CanFlip", typeof(bool), typeof(CardStackPanel), new PropertyMetadata(false));
        public static bool GetCanFlip(DependencyObject item) => (bool)item.GetValue(CanFlipProperty);
        public static readonly DependencyProperty ShadeProperty = DependencyProperty.RegisterAttached("Shade", typeof(double), typeof(CardStackPanel), new PropertyMetadata(0d));
        public static double GetShade(DependencyObject item) => (double)item.GetValue(ShadeProperty);
        // On a button inside a banner: how many banners a click flips.
        public static readonly DependencyProperty StepProperty = DependencyProperty.RegisterAttached("Step", typeof(int), typeof(CardStackPanel), new PropertyMetadata(0));
        public static int GetStep(DependencyObject button) => (int)button.GetValue(StepProperty);
        public static void SetStep(DependencyObject button, int value) => button.SetValue(StepProperty, value);

        internal static Func<bool> AnimationsEnabled = () => SystemParameters.ClientAreaAnimation;

        private long target;
        private object frontKey;
        private Size card;
        private DateTime lastFlip = DateTime.MinValue;
        private DispatcherTimer autoTimer;

        public CardStackPanel()
        {
            AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(StepClicked));
            Loaded += (sender, args) => UpdateAutoTimer();
            Unloaded += (sender, args) => autoTimer?.Stop();
            IsVisibleChanged += (sender, args) => UpdateAutoTimer();
        }

        private static void SettingsChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            var panel = (CardStackPanel)sender;
            if (args.OldValue is ShelveProperties old) PropertyChangedEventManager.RemoveHandler(old, panel.OptionChanged, string.Empty);
            if (args.NewValue is ShelveProperties added) PropertyChangedEventManager.AddHandler(added, panel.OptionChanged, string.Empty);
            panel.UpdateAutoTimer();
        }

        private void OptionChanged(object sender, PropertyChangedEventArgs args)
        {
            if (args.PropertyName?.StartsWith("Stack", StringComparison.Ordinal) != true) return;
            InvalidateMeasure(); InvalidateArrange();
            if (args.PropertyName == nameof(ShelveProperties.StackAutoSeconds)) UpdateAutoTimer();
        }

        // ---- Which banner is in front
        private int Count => InternalChildren.Count;
        private static int Wrap(long value, int count) => count == 0 ? 0 : (int)((value % count + count) % count);
        public int FrontIndex => Wrap(target, Count);
        public UIElement Front => Count == 0 ? null : InternalChildren[FrontIndex];

        public void Flip(int steps)
        {
            if (Count < 2 || steps == 0) return;
            var focused = Front?.IsKeyboardFocusWithin == true;
            target += steps;
            lastFlip = DateTime.UtcNow;
            frontKey = KeyOf(Front);
            UpdateCards(true);
            if (focused) (Front as FrameworkElement)?.Focus();
            if (IsLoaded && Utils.PerformancePolicy.ShortAnimationsAllowed && AnimationsEnabled())
            {
                var animation = new DoubleAnimation(target, TimeSpan.FromMilliseconds(FlipMilliseconds)) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
                var wanted = target;
                animation.Completed += (sender, args) => { if (wanted == target) Settle(); };
                BeginAnimation(PositionProperty, animation, HandoffBehavior.SnapshotAndReplace);
            }
            else Settle();
            UpdateAutoTimer();
        }

        private void Settle()
        {
            BeginAnimation(PositionProperty, null);
            SetValue(PositionProperty, (double)target);
            UpdateCards(false);
            InvalidateArrange();
        }

        // Left and right with the keyboard or a controller: false at either end, so the focus can leave the stack.
        public FrameworkElement MoveFront(int step)
        {
            var next = FrontIndex + step;
            if (next < 0 || next >= Count) return null;
            Flip(step);
            return Front as FrameworkElement;
        }

        private static object KeyOf(UIElement child)
        {
            var data = (child as FrameworkElement)?.DataContext;
            return (data as GameModel)?.Game?.Id ?? data;
        }

        // Keeps the chosen game in front when the shelf changes; a stack nobody flipped keeps showing its first game.
        private void FollowFront()
        {
            var count = Count;
            if (count == 0) return;
            var index = FrontIndex;
            if (target == 0 || frontKey == null) index = 0;
            else if (target < 0 || target >= count || !Equals(KeyOf(InternalChildren[index]), frontKey))
            {
                index = 0;
                for (var i = 0; i < count; ++i) if (Equals(KeyOf(InternalChildren[i]), frontKey)) { index = i; break; }
            }
            if (HasAnimatedProperties && Equals(KeyOf(InternalChildren[FrontIndex]), frontKey)) return;
            frontKey = KeyOf(InternalChildren[index]);
            if (index == target && !HasAnimatedProperties) return;
            target = index;
            BeginAnimation(PositionProperty, null);
            SetValue(PositionProperty, (double)target);
        }

        private int Behind => Math.Min(Settings?.StackCards ?? 3, Math.Max(0, Count - 1));

        // Shows the banners that are (or are about to be) visible and hides the rest, which are then never built.
        private void UpdateCards(bool moving)
        {
            var count = Count; var behind = Behind; var front = FrontIndex;
            var first = moving ? (long)Math.Floor(Math.Min(Position, target)) : target;
            var last = moving ? (long)Math.Ceiling(Math.Max(Position, target)) : target;
            var range = Math.Min(count, last - first + behind + 1);
            var start = Wrap(first, count);
            for (var i = 0; i < count; ++i)
            {
                var child = InternalChildren[i];
                var shown = Wrap(i - start, count) < range ? Visibility.Visible : Visibility.Collapsed;
                if (child.Visibility != shown) child.Visibility = shown;
                if (GetIsFront(child) != (i == front)) child.SetValue(IsFrontProperty, i == front);
                if (GetCanFlip(child) != count > 1) child.SetValue(CanFlipProperty, count > 1);
                if (child.Focusable != (i == front)) child.Focusable = i == front;
            }
        }

        // ---- Layout
        protected override Size MeasureOverride(Size available)
        {
            FollowFront();
            UpdateCards(HasAnimatedProperties);
            var settings = Settings;
            if (Count == 0 || settings == null) return new Size();
            var extra = Behind * settings.StackOffset;
            var sideways = Sideways(settings);
            var width = Math.Min(settings.StackWidth, available.Width - (sideways ? extra : 0));
            var height = width / settings.StackAspectRatio;
            var room = available.Height - (sideways ? 0 : extra);
            if (height > room) { height = room; width = height * settings.StackAspectRatio; }
            width = Math.Max(Smallest, width); height = Math.Max(Smallest / settings.StackAspectRatio, height);
            card = new Size(width, height);
            foreach (UIElement child in InternalChildren) child.Measure(card);
            return new Size(width + (sideways ? extra : 0), height + (sideways ? 0 : extra));
        }

        private static bool Sideways(ShelveProperties settings) => settings.StackSide == ShelfStackSide.Right || settings.StackSide == ShelfStackSide.Left;

        protected override Size ArrangeOverride(Size final)
        {
            var settings = Settings; var count = Count;
            if (settings == null || count == 0) return final;
            var behind = Behind; var extra = behind * settings.StackOffset;
            for (var i = 0; i < count; ++i)
            {
                var child = InternalChildren[i];
                if (child.Visibility != Visibility.Visible) continue;
                // 0 = in front, 1 = right behind it, ... and below 0 for the banner on its way out.
                var depth = ((i - Position) % count + count) % count;
                if (count > 1 && depth > count - 1 + 0.0001) depth -= count;
                var opacity = 1d; var away = 0d;
                if (depth < 0)
                {
                    // The first half slides it away, the second half brings it back as the last banner.
                    if (depth > -0.5) { away = -depth; opacity = 1 - 2 * away; depth = 0; }
                    else { opacity = -2 * depth - 1; depth = count - 1; }
                }
                if (depth > behind) opacity *= Math.Max(0, behind + 1 - depth);
                var place = Place(settings, depth, extra, away);
                child.RenderTransformOrigin = new Point();
                child.RenderTransform = new MatrixTransform(place);
                child.Opacity = opacity;
                child.IsHitTestVisible = opacity > 0.5 && away == 0;
                child.SetValue(ShadeProperty, Math.Min(0.9, settings.StackShade * depth));
                SetZIndex(child, away > 0 ? 1000 : 999 - (int)Math.Round(depth * 10));
                child.Arrange(new Rect(card));
            }
            return final;
        }

        private Matrix Place(ShelveProperties settings, double depth, double extra, double away)
        {
            var scale = Math.Max(0.2, 1 - settings.StackShrink * depth);
            var shift = depth * settings.StackOffset;
            double x = card.Width * (1 - scale) / 2, y = card.Height * (1 - scale) / 2;
            switch (settings.StackSide)
            {
                case ShelfStackSide.Left: x = extra - shift + away * card.Width; break;
                case ShelfStackSide.Above: y = extra - shift + away * card.Height; break;
                case ShelfStackSide.Below: y = card.Height * (1 - scale) + shift - away * card.Height; break;
                default: x = card.Width * (1 - scale) + shift - away * card.Width; break;
            }
            return new Matrix(scale, 0, 0, scale, x, y);
        }

        // ---- Mouse
        private UIElement CardOf(DependencyObject source)
        {
            for (var node = source; node != null; node = node is Visual ? VisualTreeHelper.GetParent(node) : LogicalTreeHelper.GetParent(node))
                if (node is UIElement element && ReferenceEquals(VisualTreeHelper.GetParent(element), this)) return element;
            return null;
        }

        private bool Flipping => (DateTime.UtcNow - lastFlip).TotalMilliseconds < FlipMilliseconds + 150;

        // True while a click on this game belongs to the stack: a banner behind the front one, or the rest of a double-click
        // that brought it to the front (it must not start the game).
        public static bool BlocksClick(DependencyObject item)
            => item is UIElement element && VisualTreeHelper.GetParent(element) is CardStackPanel panel && (panel.Flipping || !ReferenceEquals(panel.Front, element));

        protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs args)
        {
            base.OnPreviewMouseLeftButtonDown(args);
            var clicked = CardOf(args.OriginalSource as DependencyObject);
            if (clicked == null || ShelfHover.FindCoverButton(args.OriginalSource as DependencyObject, clicked) != null) return;
            if (!ReferenceEquals(clicked, Front)) { Flip(Wrap(InternalChildren.IndexOf(clicked) - FrontIndex, Count)); args.Handled = true; }
            else if (Flipping) args.Handled = true;
        }

        private void StepClicked(object sender, RoutedEventArgs args)
        {
            if (!(args.OriginalSource is ButtonBase button) || GetStep(button) == 0) return;
            Flip(GetStep(button)); args.Handled = true;
        }

        internal bool TakesWheel => Count > 1 && Settings?.StackWheel == true;
        internal static bool TakesWheelAt(DependencyObject source)
        {
            for (var node = source; node is Visual; node = VisualTreeHelper.GetParent(node)) if (node is CardStackPanel panel) return panel.TakesWheel;
            return false;
        }

        private int wheel;
        protected override void OnPreviewMouseWheel(MouseWheelEventArgs args)
        {
            base.OnPreviewMouseWheel(args);
            if (!TakesWheel) return;
            args.Handled = true;
            if (Math.Sign(wheel) != Math.Sign(args.Delta)) wheel = 0;
            wheel += args.Delta;
            if (Math.Abs(wheel) < Mouse.MouseWheelDeltaForOneLine) return;
            Flip(wheel < 0 ? 1 : -1); wheel = 0;
        }

        // ---- Flipping by itself: not while the pointer or the keyboard is on it, or Playnite is in the background.
        private void UpdateAutoTimer()
        {
            autoTimer?.Stop();
            var seconds = Settings?.StackAutoSeconds ?? 0;
            if (seconds <= 0 || !IsLoaded || !IsVisible) return;
            if (autoTimer == null) { autoTimer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher); autoTimer.Tick += (sender, args) => AutoFlip(); }
            autoTimer.Interval = TimeSpan.FromSeconds(seconds); autoTimer.Start();
        }

        private void AutoFlip()
        {
            if (!IsMouseOver && !IsKeyboardFocusWithin && Window.GetWindow(this)?.IsActive == true) Flip(1);
        }
    }
}