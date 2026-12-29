using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using LandingPage.Controls;
using LandingPage.Settings;

namespace LandingPage.Views
{
    // Step 25.7: slow pan/zoom (Ken Burns) and mouse parallax of the background image layer, and the playlist's
    // "clip ended" signal. Effects, tint and the border lines stay still; only the image layer moves. Motion runs
    // while the background is visible and Playnite is not minimized, and stops when Windows animations are off
    // (with Follow Windows animation preference on).
    public partial class BackgroundView
    {
        public static readonly DependencyProperty MotionAppearanceProperty = DependencyProperty.Register("MotionAppearance", typeof(BackgroundAppearanceSettings), typeof(BackgroundView),
            new PropertyMetadata(null, (s, e) => ((BackgroundView)s).ObserveMotion()));
        private BackgroundAppearanceSettings motionSettings;
        private readonly ScaleTransform motionScale = new ScaleTransform();
        private readonly TranslateTransform motionMove = new TranslateTransform(), parallaxMove = new TranslateTransform();
        private Window motionWindow;
        private DateTime lastParallax;
        private Size motionSize;
        // True while a pan/zoom animation runs (tests read it).
        public bool IsMotionRunning { get; private set; }
        public bool IsParallaxActive { get; private set; }

        private void InitializeMotion()
        {
            var group = new TransformGroup();
            group.Children.Add(motionScale); group.Children.Add(motionMove); group.Children.Add(parallaxMove);
            BackgroundImageLayer.RenderTransform = group; BackgroundImageLayer.RenderTransformOrigin = new Point(.5, .5);
            SetBinding(MotionAppearanceProperty, new Binding("Settings.Settings.BackgroundAppearance"));
            AddHandler(BackgroundMediaArtwork.ClipEndedEvent, new RoutedEventHandler((s, e) =>
            {
                if (DataContext is ViewModels.BackgroundViewModel model && e.OriginalSource is BackgroundMediaArtwork art) model.OnClipEnded(art.MediaUri);
            }));
            Loaded += (s, e) => { BackgroundMediaArtwork.GameRunningChanged -= MotionGameChanged; BackgroundMediaArtwork.GameRunningChanged += MotionGameChanged; Utils.PerformancePolicy.Changed -= MotionPolicyChanged; Utils.PerformancePolicy.Changed += MotionPolicyChanged; HookMotionWindow(); UpdateMotion(); GlassFrost.Register(this); };
            Unloaded += (s, e) => { BackgroundMediaArtwork.GameRunningChanged -= MotionGameChanged; Utils.PerformancePolicy.Changed -= MotionPolicyChanged; GlassFrost.Unregister(this); UnhookMotionWindow(); StopMotion(); if (motionSettings != null) PropertyChangedEventManager.RemoveHandler(motionSettings, MotionSettingsChanged, string.Empty); motionSettings = null; };
            IsVisibleChanged += (s, e) => UpdateMotion();
            BackgroundImageLayer.SizeChanged += (s, e) => { if (Math.Abs(e.NewSize.Width - motionSize.Width) > 1 || Math.Abs(e.NewSize.Height - motionSize.Height) > 1) UpdateMotion(); };
        }

        private void ObserveMotion()
        {
            if (motionSettings != null) PropertyChangedEventManager.RemoveHandler(motionSettings, MotionSettingsChanged, string.Empty);
            motionSettings = GetValue(MotionAppearanceProperty) as BackgroundAppearanceSettings;
            if (motionSettings != null && IsLoaded) PropertyChangedEventManager.AddHandler(motionSettings, MotionSettingsChanged, string.Empty);
            UpdateMotion();
        }

        private void MotionSettingsChanged(object sender, PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(BackgroundAppearanceSettings.Motion): case nameof(BackgroundAppearanceSettings.MotionSeconds): case nameof(BackgroundAppearanceSettings.MotionStrength):
                case nameof(BackgroundAppearanceSettings.Parallax): case nameof(BackgroundAppearanceSettings.ParallaxStrength): case null: case "":
                    UpdateMotion(); break;
            }
        }

        private void HookMotionWindow()
        {
            UnhookMotionWindow();
            motionWindow = Window.GetWindow(this);
            if (motionWindow == null) return;
            motionWindow.AddHandler(UIElement.PreviewMouseMoveEvent, new MouseEventHandler(WindowMouseMoved), true);
            motionWindow.StateChanged += MotionWindowStateChanged;
            if (motionSettings == null) ObserveMotion();
            else { PropertyChangedEventManager.RemoveHandler(motionSettings, MotionSettingsChanged, string.Empty); PropertyChangedEventManager.AddHandler(motionSettings, MotionSettingsChanged, string.Empty); }
        }

        private void UnhookMotionWindow()
        {
            if (motionWindow == null) return;
            motionWindow.RemoveHandler(UIElement.PreviewMouseMoveEvent, new MouseEventHandler(WindowMouseMoved));
            motionWindow.StateChanged -= MotionWindowStateChanged;
            motionWindow = null;
        }

        private void MotionWindowStateChanged(object sender, EventArgs e) => UpdateMotion();
        private void MotionGameChanged(object sender, EventArgs e) => UpdateMotion();
        // Step 26.1: held back by the performance settings, the picture stops where it is and goes on from there, without a jump.
        private readonly System.Collections.Generic.List<AnimationClock> motionClocks = new System.Collections.Generic.List<AnimationClock>();
        public bool IsMotionHeld { get; private set; }
        private void MotionPolicyChanged(object sender, EventArgs e)
        {
            var hold = !Utils.PerformancePolicy.LoopsAllowed;
            if (motionClocks.Count == 0) { if (hold != IsMotionHeld || IsParallaxActive == hold) UpdateMotion(); return; }
            if (hold == IsMotionHeld) return;
            IsMotionHeld = hold; IsParallaxActive = !hold && motionSettings?.Parallax == true;
            foreach (var clock in motionClocks) { if (hold) clock.Controller.Pause(); else clock.Controller.Resume(); }
        }
        private void StartMotion(Animatable target, DependencyProperty property, DoubleAnimation animation) { var clock = animation.CreateClock(); motionClocks.Add(clock); target.ApplyAnimationClock(property, clock); }

        internal static bool AnimationsAllowed()
        {
            var settings = LandingPageExtension.Instance?.SettingsViewModel?.Settings;
            return settings == null || !settings.DashboardRespectWindowsAnimations || SystemParameters.ClientAreaAnimation;
        }

        private void StopMotion()
        {
            motionScale.BeginAnimation(ScaleTransform.ScaleXProperty, null); motionScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            motionMove.BeginAnimation(TranslateTransform.XProperty, null); motionMove.BeginAnimation(TranslateTransform.YProperty, null);
            parallaxMove.BeginAnimation(TranslateTransform.XProperty, null); parallaxMove.BeginAnimation(TranslateTransform.YProperty, null);
            motionScale.ScaleX = motionScale.ScaleY = 1; motionMove.X = motionMove.Y = parallaxMove.X = parallaxMove.Y = 0;
            motionClocks.Clear(); IsMotionRunning = IsParallaxActive = IsMotionHeld = false;
        }

        // (Re)starts the pan/zoom animation for the current options, or stops everything.
        public void UpdateMotion()
        {
            StopMotion();
            var options = motionSettings;
            var size = new Size(BackgroundImageLayer.ActualWidth, BackgroundImageLayer.ActualHeight); motionSize = size;
            if (options == null || !IsLoaded || !IsVisible || (motionWindow?.WindowState == WindowState.Minimized) || !AnimationsAllowed()) return;
            if (BackgroundMediaArtwork.GameRunning) return; // the game needs the graphics card
            if (options.Motion == BackgroundMotion.None && !options.Parallax) return;
            if (!Utils.PerformancePolicy.LoopsAllowed) { IsMotionHeld = true; return; }
            var strength = options.MotionStrength;
            var pans = options.Motion == BackgroundMotion.SlowPan || options.Motion == BackgroundMotion.PanAndZoom;
            // Scale up enough that panning and parallax never uncover the edges.
            var baseScale = 1 + (pans ? strength : 0) + (options.Parallax ? 2 * options.ParallaxStrength : 0);
            motionScale.ScaleX = motionScale.ScaleY = baseScale;
            IsParallaxActive = options.Parallax;
            if (options.Motion == BackgroundMotion.None) return;
            var duration = new Duration(TimeSpan.FromSeconds(options.MotionSeconds));
            var ease = new SineEase { EasingMode = EasingMode.EaseInOut };
            DoubleAnimation Loop(double from, double to) => new DoubleAnimation(from, to, duration) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = ease };
            if (options.Motion == BackgroundMotion.SlowZoom || options.Motion == BackgroundMotion.PanAndZoom)
            {
                var zoom = options.Motion == BackgroundMotion.PanAndZoom ? strength / 2 : strength;
                StartMotion(motionScale, ScaleTransform.ScaleXProperty, Loop(baseScale, baseScale + zoom));
                StartMotion(motionScale, ScaleTransform.ScaleYProperty, Loop(baseScale, baseScale + zoom));
            }
            if (pans && size.Width > 0 && size.Height > 0)
            {
                // Within the extra margin of the scaled image: mostly sideways, a little vertically.
                var x = size.Width * strength / 2 * .85; var y = size.Height * strength / 2 * .4;
                StartMotion(motionMove, TranslateTransform.XProperty, Loop(-x, x));
                StartMotion(motionMove, TranslateTransform.YProperty, Loop(y, -y));
            }
            IsMotionRunning = true;
        }

        private void WindowMouseMoved(object sender, MouseEventArgs e)
        {
            var options = motionSettings;
            if (!IsParallaxActive || options == null || !IsVisible || motionWindow == null) return;
            var now = DateTime.UtcNow; if ((now - lastParallax).TotalMilliseconds < 33) return; lastParallax = now;
            var point = e.GetPosition(motionWindow); var width = Math.Max(1, motionWindow.ActualWidth); var height = Math.Max(1, motionWindow.ActualHeight);
            MoveParallax((point.X / width - .5) * 2, (point.Y / height - .5) * 2);
        }

        // Shifts the image against the mouse: x and y from -1 (left/top) to 1 (right/bottom).
        public void MoveParallax(double x, double y)
        {
            var options = motionSettings; if (options == null || !IsParallaxActive) return;
            x = Math.Max(-1, Math.Min(1, x)); y = Math.Max(-1, Math.Min(1, y));
            var duration = new Duration(TimeSpan.FromMilliseconds(400)); var ease = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            parallaxMove.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-x * options.ParallaxStrength * BackgroundImageLayer.ActualWidth, duration) { EasingFunction = ease }, HandoffBehavior.SnapshotAndReplace);
            parallaxMove.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-y * options.ParallaxStrength * BackgroundImageLayer.ActualHeight, duration) { EasingFunction = ease }, HandoffBehavior.SnapshotAndReplace);
        }

        // The background area (frosted glass panels capture it).
        public FrameworkElement Viewport => BackgroundViewport;
        // Current transform values (tests).
        public Point ParallaxOffset => new Point(parallaxMove.X, parallaxMove.Y);
        public double MotionScale => motionScale.ScaleX;
    }
}
