using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;
using LandingPage.Settings;
using LandingPage.Controls;

namespace LandingPage.Views
{
    public sealed class DividerWidgetView : UserControl
    {
        public static readonly DependencyProperty SettingsProperty = DependencyProperty.Register(nameof(Settings),typeof(DividerWidgetSettings),typeof(DividerWidgetView),new PropertyMetadata(null,(s,e) => ((DividerWidgetView)s).Attach()));
        public DividerWidgetSettings Settings { get => (DividerWidgetSettings)GetValue(SettingsProperty); set => SetValue(SettingsProperty,value); }
        private DividerWidgetSettings observed;
        private readonly DividerDrawing drawing = new DividerDrawing();
        internal DividerDrawing Drawing => drawing;
        internal event EventHandler GeometryChanged;
        private Controls.DividerConnectionLayer connectionLayer;
        // Step 25.6: image/GIF/video behind the divider (or filling a spacer), repeated along the line, or with the label on the line.
        private readonly Grid root = new Grid();
        private readonly WidgetMediaView behind = new WidgetMediaView { Visibility = Visibility.Collapsed };
        private readonly System.Windows.Shapes.Rectangle repeat = new System.Windows.Shapes.Rectangle { IsHitTestVisible = false,HorizontalAlignment = HorizontalAlignment.Left,VerticalAlignment = VerticalAlignment.Top,Visibility = Visibility.Collapsed };
        private readonly StackPanel ornament = new StackPanel { IsHitTestVisible = false,HorizontalAlignment = HorizontalAlignment.Left,VerticalAlignment = VerticalAlignment.Top };
        private readonly WidgetMediaView ornamentMedia = new WidgetMediaView { Visibility = Visibility.Collapsed };
        private readonly TextBlock label = new TextBlock { VerticalAlignment = VerticalAlignment.Center,HorizontalAlignment = HorizontalAlignment.Center,TextAlignment = TextAlignment.Center,Visibility = Visibility.Collapsed };
        private string repeatPath; private double repeatSize = -1,repeatSpacing = -1; private Orientation repeatOrientation;
        internal FrameworkElement Ornament => ornament;
        internal TextBlock Label => label;
        internal WidgetMediaView BehindMedia => behind;
        internal WidgetMediaView OrnamentMedia => ornamentMedia;
        internal System.Windows.Shapes.Rectangle RepeatedMedia => repeat;
        // Step 25.6: the image on the line can run along it (for example a galloping horse GIF), with an optional hop.
        private readonly WidgetMediaView runner = new WidgetMediaView { Visibility = Visibility.Collapsed,HorizontalAlignment = HorizontalAlignment.Left,VerticalAlignment = VerticalAlignment.Top };
        private readonly ScaleTransform runnerFlip = new ScaleTransform(1,1);
        private readonly TranslateTransform runnerMove = new TranslateTransform();
        private string runnerKey;
        internal WidgetMediaView Runner => runner;
        internal TranslateTransform RunnerMove => runnerMove;
        internal ScaleTransform RunnerFlip => runnerFlip;
        internal static Func<bool> SystemAnimationsEnabled = () => SystemParameters.ClientAreaAnimation;
        public DividerWidgetView()
        {
            root.Children.Add(behind); root.Children.Add(repeat); root.Children.Add(drawing); root.Children.Add(ornament); root.Children.Add(runner);
            runner.RenderTransform = new TransformGroup { Children = { runnerFlip,runnerMove } };
            IsVisibleChanged += (s,e) => { if(IsVisible) PlaceOrnament(); else StopRunner(); };
            Content = root; Focusable = false; SnapsToDevicePixels = true; UseLayoutRounding = true;
            label.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");
            Settings = new DividerWidgetSettings();
            SetBinding(SettingsProperty,new Binding("DataContext.GridNode.ViewProperties.DividerSettings") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor,typeof(GridNodeView),1),FallbackValue = Settings,TargetNullValue = Settings });
            Loaded += (s,e) => {
                Utils.PerformancePolicy.Changed -= PerformanceChanged; Utils.PerformancePolicy.Changed += PerformanceChanged;
                Attach();
                DependencyObject parent = this;
                while(parent != null && !(parent is StartPageView)) parent = VisualTreeHelper.GetParent(parent);
                connectionLayer = (parent as StartPageView)?.FindName("DividerConnections") as Controls.DividerConnectionLayer;
                connectionLayer?.Register(this);
            };
            Unloaded += (s,e) => { Utils.PerformancePolicy.Changed -= PerformanceChanged; connectionLayer?.Unregister(this); connectionLayer = null; Detach(); StopRunner(); folderPick = null; };
            SizeChanged += (s,e) => { PlaceOrnament(); GeometryChanged?.Invoke(this,EventArgs.Empty); };
        }
        private void PerformanceChanged(object sender,EventArgs e) { if(IsVisible) PlaceOrnament(); }
        private void Detach() { if(observed != null) observed.PropertyChanged -= Changed; observed = null; }
        private void Attach() { Detach(); drawing.Settings = Settings; if(IsLoaded && Settings != null) { observed = Settings; observed.PropertyChanged += Changed; } ApplyExtras(); drawing.InvalidateMeasure(); drawing.InvalidateVisual(); GeometryChanged?.Invoke(this,EventArgs.Empty); }
        private void Changed(object sender,PropertyChangedEventArgs e)
        {
            if(e.PropertyName == nameof(DividerWidgetSettings.SpaceSize) || e.PropertyName == nameof(DividerWidgetSettings.Orientation) || e.PropertyName == nameof(DividerWidgetSettings.Decoration) || e.PropertyName == nameof(DividerWidgetSettings.PatternSize) || e.PropertyName == nameof(DividerWidgetSettings.LineThickness)) drawing.InvalidateMeasure();
            ApplyExtras();
            drawing.InvalidateVisual();
            GeometryChanged?.Invoke(this,EventArgs.Empty);
        }
        // Media, label and their placement.
        internal void ApplyExtras()
        {
            var options = Settings; if(options == null) return;
            var horizontal = options.Orientation == Orientation.Horizontal;
            var path = options.HasMedia ? (options.UsesMediaFolder ? FolderPick(options) : Environment.ExpandEnvironmentVariables(options.MediaPath)) : "";
            behind.Visibility = options.HasMedia && options.MediaPlacement == DividerMediaPlacement.Behind ? Visibility.Visible : Visibility.Collapsed;
            behind.Boomerang = options.MediaBoomerang; behind.PauseDuringGames = options.MediaPauseDuringGames;
            behind.Show(behind.Visibility == Visibility.Visible ? path : "",options.MediaStretch,options.MediaOpacity,options.MediaPlay,options.MediaLoop,options.MediaSpeed,options.MediaMuted,options.MediaVolume);
            var running = options.HasMedia && options.MediaPlacement == DividerMediaPlacement.Ornament && options.MediaMotion != DividerMediaMotion.Still;
            runner.Visibility = running ? Visibility.Visible : Visibility.Collapsed;
            runner.Width = runner.Height = options.MediaSize;
            runner.Boomerang = options.MediaBoomerang; runner.PauseDuringGames = options.MediaPauseDuringGames;
            runner.Show(running ? path : "",Stretch.Uniform,options.MediaOpacity,options.MediaPlay,options.MediaLoop,options.MediaSpeed,options.MediaMuted,options.MediaVolume);
            if(!running) StopRunner();
            ornamentMedia.Visibility = options.HasMedia && options.MediaPlacement == DividerMediaPlacement.Ornament && !running ? Visibility.Visible : Visibility.Collapsed;
            ornamentMedia.Width = ornamentMedia.Height = options.MediaSize;
            ornamentMedia.Boomerang = options.MediaBoomerang; ornamentMedia.PauseDuringGames = options.MediaPauseDuringGames;
            ornamentMedia.Show(ornamentMedia.Visibility == Visibility.Visible ? path : "",Stretch.Uniform,options.MediaOpacity,options.MediaPlay,options.MediaLoop,options.MediaSpeed,options.MediaMuted,options.MediaVolume);
            var repeated = options.HasMedia && options.MediaPlacement == DividerMediaPlacement.Repeat;
            if(!repeated) { repeat.Fill = null; repeatPath = null; }
            else if(repeatPath != path || repeatSize != options.MediaSize || repeatSpacing != options.MediaSpacing || repeatOrientation != options.Orientation) {
                repeatPath = path; repeatSize = options.MediaSize; repeatSpacing = options.MediaSpacing; repeatOrientation = options.Orientation; repeat.Fill = null;
                try {
                    if(System.IO.File.Exists(path)) {
                        var image = WidgetMediaView.LoadStill(path,(int)Math.Min(1024,Math.Max(16,options.MediaSize*2)));
                        var size = options.MediaSize; var tile = size+options.MediaSpacing;
                        var group = new DrawingGroup();
                        group.Children.Add(new GeometryDrawing(Brushes.Transparent,null,new RectangleGeometry(horizontal ? new Rect(0,0,tile,size) : new Rect(0,0,size,tile))));
                        group.Children.Add(new ImageDrawing(image,new Rect(0,0,size,size)));
                        var brush = new DrawingBrush(group) { TileMode = TileMode.Tile,Stretch = Stretch.None,ViewportUnits = BrushMappingMode.Absolute,Viewport = horizontal ? new Rect(0,0,tile,size) : new Rect(0,0,size,tile),AlignmentX = AlignmentX.Left,AlignmentY = AlignmentY.Top };
                        brush.Freeze(); repeat.Fill = brush;
                    }
                } catch(Exception ex) when(ex is System.IO.IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is ArgumentException || ex is System.IO.FileFormatException || ex is InvalidOperationException || ex is System.Runtime.InteropServices.COMException) { repeat.Fill = null; }
            }
            repeat.Opacity = options.MediaOpacity; repeat.Visibility = repeated && repeat.Fill != null ? Visibility.Visible : Visibility.Collapsed;
            label.Text = LandingPage.Models.TextPlaceholders.ApplyCase(options.LabelText,options.LabelCase);
            label.Visibility = string.IsNullOrWhiteSpace(options.LabelText) ? Visibility.Collapsed : Visibility.Visible;
            label.FontSize = options.LabelSize; label.FontWeight = options.LabelBold ? FontWeights.Bold : FontWeights.Normal; label.FontStyle = options.LabelItalic ? FontStyles.Italic : FontStyles.Normal;
            Controls.WidgetPalette.SetPreserveTextColor(label,options.LabelCustomColor);
            if(options.LabelCustomColor) label.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(options.LabelColor)); else label.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");
            ornament.Orientation = horizontal ? Orientation.Horizontal : Orientation.Vertical;
            ornament.Children.Clear();
            var spacing = ornamentMedia.Visibility == Visibility.Visible && label.Visibility == Visibility.Visible ? Math.Max(2,options.OrnamentGap/2) : 0;
            ornamentMedia.Margin = new Thickness(0);
            label.Margin = horizontal ? new Thickness(options.MediaAfterLabel ? 0 : spacing,0,options.MediaAfterLabel ? spacing : 0,0) : new Thickness(0,options.MediaAfterLabel ? 0 : spacing,0,options.MediaAfterLabel ? spacing : 0);
            if(options.MediaAfterLabel) { ornament.Children.Add(label); ornament.Children.Add(ornamentMedia); } else { ornament.Children.Add(ornamentMedia); ornament.Children.Add(label); }
            ornament.Visibility = ornamentMedia.Visibility == Visibility.Visible || label.Visibility == Visibility.Visible ? Visibility.Visible : Visibility.Collapsed;
            PlaceOrnament();
        }
        // Folder: one random file per load (kept while the dashboard stays open, a new one after a reload).
        private string folderPick, folderPickSource;
        internal string CurrentMediaPath => folderPick;
        private string FolderPick(DividerWidgetSettings options)
        {
            if (folderPick == null || !string.Equals(folderPickSource,options.MediaFolder,StringComparison.OrdinalIgnoreCase))
            { folderPickSource = options.MediaFolder; folderPick = Utils.MediaFolder.PickRandom(options.MediaFolder) ?? ""; }
            return folderPick;
        }
        private static double At(DividerPlacement placement) => placement == DividerPlacement.Start ? 0 : placement == DividerPlacement.End ? 1 : .5;
        // Puts the ornament on the line (or the spacer's track) and cuts the line around it.
        internal void PlaceOrnament()
        {
            var options = Settings; var size = root.RenderSize; if(options == null) return;
            var horizontal = options.Orientation == Orientation.Horizontal;
            var line = DividerDrawing.LineBounds(size,options);
            var main = horizontal ? size.Width : size.Height; var cross = horizontal ? size.Height : size.Width;
            var inset = Math.Min(options.Inset,main/2);
            double trackStart, trackLength, center;
            if(!line.IsEmpty) { trackStart = horizontal ? line.Left : line.Top; trackLength = horizontal ? line.Width : line.Height; center = horizontal ? line.Top+line.Height/2 : line.Left+line.Width/2; }
            else { trackStart = inset; trackLength = Math.Max(0,main-2*inset); center = cross*At(options.Position); }
            if(repeat.Visibility == Visibility.Visible) {
                var thickness = options.MediaSize; var offset = Math.Max(0,Math.Min(cross-thickness,center-thickness/2));
                repeat.Width = horizontal ? trackLength : thickness; repeat.Height = horizontal ? thickness : trackLength;
                repeat.Margin = horizontal ? new Thickness(trackStart,offset,0,0) : new Thickness(offset,trackStart,0,0);
            }
            var gap = Rect.Empty;
            if(ornament.Visibility == Visibility.Visible && main > 0) {
                ornament.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
                // DesiredSize includes the margin set by the previous placement.
                var margin = ornament.Margin; var desired = new Size(Math.Max(0,ornament.DesiredSize.Width-margin.Left-margin.Right),Math.Max(0,ornament.DesiredSize.Height-margin.Top-margin.Bottom));
                var along = horizontal ? desired.Width : desired.Height; var across = horizontal ? desired.Height : desired.Width;
                var position = trackStart+(trackLength-along)*At(options.OrnamentPosition);
                position = Math.Max(0,Math.Min(Math.Max(0,main-along),position));
                var crossOffset = Math.Max(0,Math.Min(Math.Max(0,cross-across),center-across/2));
                ornament.Margin = horizontal ? new Thickness(position,crossOffset,0,0) : new Thickness(crossOffset,position,0,0);
                if(options.CutLine) gap = horizontal ? new Rect(position-options.OrnamentGap,0,along+2*options.OrnamentGap,Math.Max(cross,0)) : new Rect(0,position-options.OrnamentGap,Math.Max(cross,0),along+2*options.OrnamentGap);
            }
            if(drawing.Gap != gap) { drawing.Gap = gap; drawing.InvalidateVisual(); GeometryChanged?.Invoke(this,EventArgs.Empty); }
            PlaceRunner(horizontal,trackStart,trackLength,center,cross);
        }
        // Starts (or restarts when something changed) the run along the line; the GIF itself animates the legs.
        private void PlaceRunner(bool horizontal,double trackStart,double trackLength,double center,double cross)
        {
            var options = Settings;
            if(options == null || runner.Visibility != Visibility.Visible || !IsLoaded || !IsVisible || trackLength <= 0) { StopRunner(); return; }
            var size = options.MediaSize; var hop = options.MediaHopHeight;
            var from = trackStart; var to = Math.Max(from,trackStart+trackLength-size);
            var crossOffset = options.MediaStandOnLine ? center-size : center-size/2;
            crossOffset = Math.Max(-size,Math.Min(cross,crossOffset));
            var animate = Utils.PerformancePolicy.LoopsAllowed && (!options.MediaMotionFollowsWindows || SystemAnimationsEnabled());
            var key = string.Join("|",horizontal,from,to,crossOffset,options.MediaMotion,options.MediaMotionFollowsWindows,options.MediaRunSeconds,hop,options.MediaHopSeconds,options.MediaTurnAround,options.MediaFacesLeft,animate);
            if(key == runnerKey) return;
            runnerKey = key;
            runner.Margin = horizontal ? new Thickness(0,crossOffset,0,0) : new Thickness(crossOffset,0,0,0);
            runnerFlip.CenterX = runnerFlip.CenterY = size/2;
            var forward = options.MediaFacesLeft ? -1d : 1d;
            var along = horizontal ? TranslateTransform.XProperty : TranslateTransform.YProperty;
            var across = horizontal ? TranslateTransform.YProperty : TranslateTransform.XProperty;
            runnerMove.BeginAnimation(TranslateTransform.XProperty,null); runnerMove.BeginAnimation(TranslateTransform.YProperty,null); runnerFlip.BeginAnimation(ScaleTransform.ScaleXProperty,null);
            runnerMove.X = runnerMove.Y = 0; runnerMove.SetValue(along,from); runnerFlip.ScaleX = horizontal ? forward : 1;
            if(!animate) return;
            var travel = TimeSpan.FromSeconds(options.MediaRunSeconds);
            if(options.MediaMotion == DividerMediaMotion.BackAndForth) {
                var path = new DoubleAnimationUsingKeyFrames { Duration = travel+travel,RepeatBehavior = RepeatBehavior.Forever };
                path.KeyFrames.Add(new LinearDoubleKeyFrame(from,KeyTime.FromTimeSpan(TimeSpan.Zero)));
                path.KeyFrames.Add(new LinearDoubleKeyFrame(to,KeyTime.FromTimeSpan(travel)));
                path.KeyFrames.Add(new LinearDoubleKeyFrame(from,KeyTime.FromTimeSpan(travel+travel)));
                runnerMove.BeginAnimation(along,path);
                if(horizontal && options.MediaTurnAround) {
                    var turn = new DoubleAnimationUsingKeyFrames { Duration = travel+travel,RepeatBehavior = RepeatBehavior.Forever };
                    turn.KeyFrames.Add(new DiscreteDoubleKeyFrame(forward,KeyTime.FromTimeSpan(TimeSpan.Zero)));
                    turn.KeyFrames.Add(new DiscreteDoubleKeyFrame(-forward,KeyTime.FromTimeSpan(travel)));
                    runnerFlip.BeginAnimation(ScaleTransform.ScaleXProperty,turn);
                }
            }
            else runnerMove.BeginAnimation(along,new DoubleAnimation(from,to,travel) { RepeatBehavior = RepeatBehavior.Forever });
            if(hop > 0) runnerMove.BeginAnimation(across,new DoubleAnimation(0,-hop,TimeSpan.FromSeconds(options.MediaHopSeconds/2)) { AutoReverse = true,RepeatBehavior = RepeatBehavior.Forever,EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } });
        }
        // Stops the run animations (hidden, unloaded or turned off) so nothing ticks in the background.
        private void StopRunner()
        {
            runnerKey = null;
            runnerMove.BeginAnimation(TranslateTransform.XProperty,null); runnerMove.BeginAnimation(TranslateTransform.YProperty,null); runnerFlip.BeginAnimation(ScaleTransform.ScaleXProperty,null);
        }
    }
    public sealed class DividerDrawing : FrameworkElement
    {
        public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(nameof(Stroke),typeof(Brush),typeof(DividerDrawing),new FrameworkPropertyMetadata(null,FrameworkPropertyMetadataOptions.AffectsRender));
        public Brush Stroke { get => (Brush)GetValue(StrokeProperty); set => SetValue(StrokeProperty,value); }
        internal DividerWidgetSettings Settings { get; set; }
        // Part of the line left out around the divider's image or label (Rect.Empty = none).
        internal Rect Gap { get; set; } = Rect.Empty;
        private bool renderExternally;
        internal bool RenderExternally { get => renderExternally; set { if(renderExternally == value) return; renderExternally = value; InvalidateVisual(); } }
        public DividerDrawing() { ClipToBounds = true; IsHitTestVisible = false; SetResourceReference(StrokeProperty,"TextBrush"); }
        protected override Size MeasureOverride(Size available)
        {
            var options = Settings ?? new DividerWidgetSettings();
            var width = options.Orientation == Orientation.Vertical ? Math.Max(options.SpaceSize,DividerRenderer.Extent(options)) : 100;
            var height = options.Orientation == Orientation.Horizontal ? Math.Max(options.SpaceSize,DividerRenderer.Extent(options)) : 100;
            return new Size(Math.Min(width,available.Width),Math.Min(height,available.Height));
        }
        private static double Position(DividerPlacement placement) => placement == DividerPlacement.Start ? 0 : placement == DividerPlacement.End ? 1 : .5;
        public static Rect LineBounds(Size size,DividerWidgetSettings settings)
        {
            if(settings == null || settings.Mode == DividerMode.Spacer || size.Width <= 0 || size.Height <= 0 || double.IsInfinity(size.Width) || double.IsInfinity(size.Height)) return Rect.Empty;
            var horizontal = settings.Orientation == Orientation.Horizontal;
            var main = horizontal ? size.Width : size.Height; var cross = horizontal ? size.Height : size.Width;
            var inset = Math.Min(settings.Inset,main/2);
            var available = Math.Max(0,main-2*inset); var length = available*settings.Length/100;
            if(length <= 0) return Rect.Empty;
            var thickness = Math.Min(DividerRenderer.Extent(settings),cross);
            var offset = inset+(available-length)*Position(settings.LengthAlignment);
            var position = Math.Max(0,cross-thickness)*Position(settings.Position);
            return horizontal ? new Rect(offset,position,length,thickness) : new Rect(position,offset,thickness,length);
        }
        protected override void OnRender(DrawingContext context)
        {
            base.OnRender(context); if(RenderExternally) return; var options = Settings; var bounds = LineBounds(RenderSize,options);
            if(bounds.IsEmpty || options.LineOpacity <= 0) return;
            var brush = options.CustomColor ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(options.Color)) : Stroke ?? SystemColors.ControlTextBrush;
            var horizontal = options.Orientation == Orientation.Horizontal;
            var thickness = Math.Min(options.LineThickness,horizontal ? RenderSize.Height : RenderSize.Width);
            var size = DividerRenderer.PatternSize(horizontal ? bounds.Height : bounds.Width,thickness,options);
            var clipped = !Gap.IsEmpty;
            if(clipped) context.PushClip(new CombinedGeometry(GeometryCombineMode.Exclude,new RectangleGeometry(new Rect(-10,-10,RenderSize.Width+20,RenderSize.Height+20)),new RectangleGeometry(Gap)));
            context.PushOpacity(options.LineOpacity);
            DividerRenderer.Draw(context,horizontal ? new Point(bounds.Left,bounds.Top+bounds.Height/2) : new Point(bounds.Left+bounds.Width/2,bounds.Top),horizontal ? new Point(bounds.Right,bounds.Top+bounds.Height/2) : new Point(bounds.Left+bounds.Width/2,bounds.Bottom),brush,thickness,size,1,options);
            context.Pop();
            if(clipped) context.Pop();
        }
    }
}
