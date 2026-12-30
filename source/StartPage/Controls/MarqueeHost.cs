using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace LandingPage.Controls
{
    // Step 25.10 (owner request: long titles that scroll): shows its child at full width and, when it is wider than the room,
    // moves it slowly to the end, waits, and starts again. Off (Scroll false), the child gets the room like any decorator, so it
    // can trim or wrap. It scrolls even with Windows' animations off: scrolling is what the owner chose for long text
    // (owner report: it did not scroll on a PC with animations off).
    public sealed class MarqueeHost : Decorator
    {
        public static readonly DependencyProperty ScrollProperty = DependencyProperty.Register(nameof(Scroll),typeof(bool),typeof(MarqueeHost),
            new FrameworkPropertyMetadata(false,FrameworkPropertyMetadataOptions.AffectsMeasure));
        public bool Scroll { get => (bool)GetValue(ScrollProperty); set => SetValue(ScrollProperty,value); }
        public static readonly DependencyProperty SpeedProperty = DependencyProperty.Register(nameof(Speed),typeof(double),typeof(MarqueeHost),
            new FrameworkPropertyMetadata(30d,FrameworkPropertyMetadataOptions.AffectsArrange));
        // Pixels per second.
        public double Speed { get => (double)GetValue(SpeedProperty); set => SetValue(SpeedProperty,value); }
        public double Overflow { get; private set; }

        private readonly TranslateTransform shift = new TranslateTransform();
        private double running = -1, runningSpeed;

        public MarqueeHost()
        {
            ClipToBounds = true;
            Utils.PageLife.Watch(this,() => { Utils.PerformancePolicy.Changed -= PerformanceChanged; Utils.PerformancePolicy.Changed += PerformanceChanged; if (Scroll) Animate(); },
                () => { Utils.PerformancePolicy.Changed -= PerformanceChanged; Stop(); });
        }
        // Step 26.1: long text is content, so the presets let it scroll; it only rests while a situation pauses StartPage.
        private void PerformanceChanged(object sender,EventArgs e) { if (Scroll) Animate(); }

        protected override Size MeasureOverride(Size constraint)
        {
            var child = Child; if (child == null) return new Size();
            if (!Scroll) { child.Measure(constraint); return child.DesiredSize; }
            child.Measure(new Size(double.PositiveInfinity,constraint.Height));
            return new Size(double.IsInfinity(constraint.Width) ? child.DesiredSize.Width : Math.Min(child.DesiredSize.Width,constraint.Width),child.DesiredSize.Height);
        }

        protected override Size ArrangeOverride(Size size)
        {
            var child = Child; if (child == null) return size;
            if (!Scroll) { child.RenderTransform = null; Stop(); child.Arrange(new Rect(size)); Overflow = 0; return size; }
            var width = Math.Max(size.Width,child.DesiredSize.Width);
            child.Arrange(new Rect(0,0,width,size.Height));
            child.RenderTransform = shift;
            Overflow = Math.Max(0,child.DesiredSize.Width - size.Width);
            Animate();
            return size;
        }

        private void Animate()
        {
            var overflow = Overflow; var speed = Math.Max(1,Speed);
            if (overflow < 1 || Utils.PerformancePolicy.Paused) { Stop(); return; }
            if (Math.Abs(overflow - running) < .5 && speed == runningSpeed) return;
            running = overflow; runningSpeed = speed;
            var travel = TimeSpan.FromSeconds(overflow / speed); var hold = TimeSpan.FromSeconds(1.5);
            var animation = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever };
            animation.KeyFrames.Add(new DiscreteDoubleKeyFrame(0,KeyTime.FromTimeSpan(TimeSpan.Zero)));
            animation.KeyFrames.Add(new DiscreteDoubleKeyFrame(0,KeyTime.FromTimeSpan(hold)));
            animation.KeyFrames.Add(new LinearDoubleKeyFrame(-overflow,KeyTime.FromTimeSpan(hold + travel)));
            animation.KeyFrames.Add(new DiscreteDoubleKeyFrame(-overflow,KeyTime.FromTimeSpan(hold + travel + hold)));
            animation.KeyFrames.Add(new LinearDoubleKeyFrame(0,KeyTime.FromTimeSpan(hold + travel + hold + TimeSpan.FromSeconds(Math.Min(1.5,travel.TotalSeconds / 3)))));
            shift.BeginAnimation(TranslateTransform.XProperty,animation);
        }

        private void Stop() { running = -1; shift.BeginAnimation(TranslateTransform.XProperty,null); shift.X = 0; }
    }
}
