using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using LandingPage.Models;
using LandingPage.Views;

namespace LandingPage.Controls
{
    /// <summary>
    /// Step 25.4: draws a progress graphic in any IProgressLook (moved from the shelf info card so every progress bar in
    /// StartPage has the same styles, fills, animations, colors, text and trophy). Returns the parts in the order they go
    /// into a vertical panel: an optional bar above, the line (trophy, ring/gauge/stars, text) and the bar below.
    /// </summary>
    public static class ProgressGraphic
    {
        private const string TrophyData = "M4,2 L16,2 16,7 C16,11 13,14 10,14 C7,14 4,11 4,7 Z M4,4 L1,4 1,7 C1,10 3,11 6,11 L6,9 C4,9 3,8 3,6 L4,6 Z M16,4 L19,4 19,7 C19,10 17,11 14,11 L14,9 C16,9 17,8 17,6 L16,6 Z M9,14 L11,14 11,17 15,17 15,19 5,19 5,17 9,17 Z";

        /// <summary>Nothing to show: no total, or hidden at 0% / when complete.</summary>
        public static bool Shows(IProgressLook look, double value, double total)
            => look != null && total > 0 && !(look.AchievementHideWhenNone && value <= 0) && !(look.AchievementHideWhenComplete && value >= total);

        /// <summary>Picks the template (complete text when complete) and fills it.</summary>
        public static string Text(IProgressLook look, bool complete, string defaultTemplate, Func<string, string> format)
        {
            var template = complete && !string.IsNullOrWhiteSpace(look.AchievementCompleteTemplate) ? look.AchievementCompleteTemplate
                : string.IsNullOrWhiteSpace(look.AchievementTextTemplate) ? defaultTemplate : look.AchievementTextTemplate;
            return format == null ? template : format(template ?? string.Empty);
        }

        /// <summary>Fills {value}/{unlocked}, {goal}/{total}, {percent} and {remaining} (case does not matter).</summary>
        public static string Fill(string template, string value, string total, double percent, string remaining)
        {
            var text = template ?? string.Empty;
            foreach (var pair in new[] { new[] { "{unlocked}", value }, new[] { "{value}", value }, new[] { "{total}", total }, new[] { "{goal}", total },
                new[] { "{percent}", Math.Floor(Math.Max(0, percent)).ToString("0", CultureInfo.CurrentCulture) }, new[] { "{remaining}", remaining } })
                text = System.Text.RegularExpressions.Regex.Replace(text, System.Text.RegularExpressions.Regex.Escape(pair[0]), (pair[1] ?? string.Empty).Replace("$", "$$"), System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return text;
        }

        public sealed class Request
        {
            public IProgressLook Look;
            public double Value, Total;
            /// <summary>Overrides "complete" (for example an achievement goal below 100%). Null = value reaches total.</summary>
            public bool? Complete;
            public string Text, Tooltip;
            /// <summary>Creates the text in the style of the place it is shown; null = a plain theme text.</summary>
            public Func<string, TextBlock> MakeLabel;
            /// <summary>Trophy size when the look's is 0.</summary>
            public double IconSize = 16;
            /// <summary>Used to look up theme brushes.</summary>
            public FrameworkElement Resources;
            /// <summary>Blocks: one per unit (achievements); null = one per whole value.</summary>
            public int? Units, UnitsDone;
            /// <summary>The caller places the graphic on a side and turns the bars itself (achievement cards).</summary>
            public bool SideLayout;
        }

        public static bool IsSide(ShelfAchievementBarPosition position) => position == ShelfAchievementBarPosition.LeftSide || position == ShelfAchievementBarPosition.RightSide;
        /// <summary>Step 25.5: turns a bar, segments, dots, line or blocks vertical, filling from the bottom. Length = its width (Bar width, or the given default).</summary>
        public static void MakeVertical(FrameworkElement bar, double length)
        {
            if (double.IsNaN(bar.Width) && length > 0) bar.Width = length;
            bar.HorizontalAlignment = HorizontalAlignment.Left; bar.VerticalAlignment = VerticalAlignment.Center;
            bar.LayoutTransform = new RotateTransform(-90);
        }

        public static List<FrameworkElement> Build(Request request)
        {
            var result = new List<FrameworkElement>();
            var s = request.Look; if (s == null) return result;
            var total = request.Total; var value = Math.Max(0, request.Value);
            var complete = request.Complete ?? (total > 0 && value >= total);
            var percentage = total > 0 ? Math.Min(100, 100d * value / total) : 0;
            // Step 25.5: the graphic and the bar type are separate; an older combined value becomes "Text and bar" + its bar type.
            var style = s.AchievementStyle; var barType = s.AchievementBarType;
            if (ProgressStyles.SplitLegacy(ref style, out var legacyBar)) barType = legacyBar;
            // Text only and Ring and text always show the text; Bar only and Ring never; the others unless "Hide the text" is on.
            var showText = !string.IsNullOrEmpty(request.Text) && (style == ShelfAchievementStyle.TextOnly || style == ShelfAchievementStyle.RingAndText
                || (style != ShelfAchievementStyle.BarOnly && style != ShelfAchievementStyle.Ring && !s.AchievementHideText));
            var showBar = ProgressStyles.HasBar(style);
            var showRing = style == ShelfAchievementStyle.Ring || style == ShelfAchievementStyle.RingAndText || style == ShelfAchievementStyle.RingAndBar;
            var painter = new Painter(s, request.Resources);
            var highlight = complete && s.AchievementHighlightComplete ? Painter.BrushFrom(s.AchievementCompleteColor) : null;
            var fill = highlight ?? (s.AchievementCustomColors ? Painter.BrushFrom(s.AchievementBarColor) : null);
            // Step 25.5: the ring, gauge and stars use the bar's look or their own colors, fill effect and animation.
            var ownRing = !s.AchievementRingSameAsBar;
            var ringPainter = ownRing ? new Painter(s, request.Resources, true) : painter;
            var ringFill = !ownRing ? fill : highlight ?? (s.AchievementRingCustomColors ? Painter.BrushFrom(s.AchievementRingColor) : null);

            TextBlock label = null;
            if (showText)
            {
                label = request.MakeLabel?.Invoke(request.Text) ?? PlainText(request.Text);
                label.ToolTip = request.Tooltip;
                if (s.AchievementTextSize > 0) label.FontSize = s.AchievementTextSize;
                if (s.AchievementTextBold) label.FontWeight = FontWeights.Bold;
                if (highlight != null) { label.Foreground = highlight; WidgetPalette.SetPreserveTextColor(label, true); }
                else if (s.AchievementCustomTextColor) { label.Foreground = Painter.BrushFrom(s.AchievementTextColor); WidgetPalette.SetPreserveTextColor(label, true); }
            }
            var trophy = s.ShowAchievementTrophy && (!s.AchievementTrophyOnlyComplete || complete) ? painter.Trophy(label, highlight, s.AchievementTrophySize > 0 ? s.AchievementTrophySize : request.IconSize) : null;

            FrameworkElement ring = showRing ? ringPainter.Ring(percentage, ringFill, complete)
                : style == ShelfAchievementStyle.Gauge || style == ShelfAchievementStyle.GaugeAndBar ? ringPainter.Gauge(percentage, ringFill, complete)
                : style == ShelfAchievementStyle.Stars || style == ShelfAchievementStyle.StarsAndBar ? ringPainter.Stars(percentage, ringFill) : null;
            FrameworkElement bar = !showBar ? null
                : barType == ProgressBarType.Segments ? painter.Segments(percentage, fill, false)
                : barType == ProgressBarType.Dots ? painter.Segments(percentage, fill, true)
                : barType == ProgressBarType.Line ? painter.Line(percentage, fill)
                : barType == ProgressBarType.Stars ? painter.Stars(percentage, fill, Math.Max(10, s.AchievementBarHeight * 3))
                : barType == ProgressBarType.Blocks ? painter.Blocks(request.UnitsDone ?? (int)Math.Floor(value), request.Units ?? (int)Math.Ceiling(total), fill) : painter.Bar(percentage, fill);
            if (bar != null && s.AchievementBarVertical && !request.SideLayout) MakeVertical(bar, s.AchievementBarWidth > 0 ? s.AchievementBarWidth : 60);
            if (ring != null) ringPainter.Animate(ring, false, complete);
            if (bar != null) painter.Animate(bar, true, complete);

            // Rings, gauges and stars shrink (never grow) to fit a card narrower than they are.
            if (ring != null) ring = new Viewbox { Child = ring, StretchDirection = StretchDirection.DownOnly, Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
            var barBeside = bar != null && label != null && s.AchievementBarPosition == ShelfAchievementBarPosition.BesideText;
            Panel line;
            if (barBeside)
            {
                var dock = new DockPanel { Margin = new Thickness(2, 2, 2, 0), ToolTip = request.Tooltip, LastChildFill = true };
                if (trophy != null) { DockPanel.SetDock(trophy, Dock.Left); dock.Children.Add(trophy); }
                if (ring != null) { DockPanel.SetDock(ring, Dock.Left); dock.Children.Add(ring); }
                label.Margin = new Thickness(0, 0, 6, 0); label.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(label, Dock.Left); dock.Children.Add(label);
                bar.VerticalAlignment = VerticalAlignment.Center; bar.Margin = new Thickness(0); dock.Children.Add(bar);
                line = dock;
            }
            else
            {
                // Trophy, graphic and text side by side while they fit; otherwise the text moves to the next row at full width.
                var wrap = new WrapPanel { Margin = new Thickness(2, 2, 2, 0), ToolTip = request.Tooltip };
                if (trophy != null) wrap.Children.Add(trophy);
                if (ring != null) wrap.Children.Add(ring);
                if (label != null) { label.Margin = new Thickness(0); label.VerticalAlignment = VerticalAlignment.Center; wrap.Children.Add(label); }
                line = wrap;
            }
            line.Name = "ProgressLine"; // Step 25.5: lets a card place the bar apart from the text (vertical side bars).
            var hasLine = line.Children.Count > 0;
            var barAbove = bar != null && !barBeside && s.AchievementBarPosition == ShelfAchievementBarPosition.AboveText && hasLine;
            if (barAbove) result.Add(bar);
            if (hasLine) result.Add(line);
            if (bar != null && !barBeside && !barAbove) result.Add(bar);
            // Step 25.5: the look's gaps. Between the bar and the text line, and between the whole graphic and the content above it
            // (on the card sides the card applies the outer gap itself).
            if (s.AchievementBarGap > 0 && bar != null && hasLine)
            {
                if (barBeside) AddMargin(label, 0, 0, s.AchievementBarGap, 0);
                else if (barAbove) AddMargin(bar, 0, 0, 0, s.AchievementBarGap);
                else AddMargin(bar, 0, s.AchievementBarGap, 0, 0);
            }
            if (s.AchievementGap > 0 && !request.SideLayout && result.Count > 0) AddMargin(result[0], 0, s.AchievementGap, 0, 0);
            return result;
        }

        private static void AddMargin(FrameworkElement element, double left, double top, double right, double bottom)
        {
            var margin = element.Margin;
            element.Margin = new Thickness(margin.Left + left, margin.Top + top, margin.Right + right, margin.Bottom + bottom);
        }

        /// <summary>The parts of Build in one vertical panel.</summary>
        public static FrameworkElement BuildPanel(Request request)
        {
            var panel = new StackPanel { Name = "ProgressGraphic" };
            foreach (var part in Build(request)) panel.Children.Add(part);
            return panel;
        }

        private static TextBlock PlainText(string text)
        {
            var block = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap };
            block.SetResourceReference(FrameworkElement.StyleProperty, "BaseTextBlockStyle");
            block.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            return block;
        }

        internal static Geometry RingGeometry(double size, double thickness, double percentage)
        {
            var radius = (size - thickness) / 2; var center = new Point(size / 2, size / 2);
            var fraction = Math.Max(0, Math.Min(1, percentage / 100));
            if (fraction <= 0) return Geometry.Empty;
            if (fraction >= 0.9999) return new EllipseGeometry(center, radius, radius);
            var angle = fraction * 2 * Math.PI;
            var start = new Point(center.X, center.Y - radius);
            var end = new Point(center.X + radius * Math.Sin(angle), center.Y - radius * Math.Cos(angle));
            var figure = new PathFigure { StartPoint = start, IsClosed = false };
            figure.Segments.Add(new ArcSegment(end, new Size(radius, radius), 0, fraction > 0.5, SweepDirection.Clockwise, true));
            var geometry = new PathGeometry(); geometry.Figures.Add(figure); geometry.Freeze();
            return geometry;
        }

        internal static Geometry GaugeGeometry(double size, double thickness, double percentage)
        {
            var radius = (size - thickness) / 2; var center = new Point(size / 2, size / 2);
            var fraction = Math.Max(0, Math.Min(1, percentage / 100));
            if (fraction <= 0) return Geometry.Empty;
            var angle = Math.PI + fraction * Math.PI;
            var start = new Point(center.X - radius, center.Y);
            var end = new Point(center.X + radius * Math.Cos(angle), center.Y + radius * Math.Sin(angle));
            var figure = new PathFigure { StartPoint = start, IsClosed = false };
            figure.Segments.Add(new ArcSegment(end, new Size(radius, radius), 0, false, SweepDirection.Clockwise, true));
            var geometry = new PathGeometry(); geometry.Figures.Add(figure); geometry.Freeze();
            return geometry;
        }

        private sealed class Painter
        {
            private readonly IProgressLook s;
            private readonly FrameworkElement resources;
            private readonly bool ring;
            /// <summary>ring = draw with the ring's own colors, fill effect and animation (Step 25.5).</summary>
            public Painter(IProgressLook look, FrameworkElement resources, bool ring = false) { s = look; this.resources = resources; this.ring = ring; }
            private ShelfAchievementFill FillKind => ring ? s.AchievementRingFill : s.AchievementFill;
            private string GradientColor => ring ? s.AchievementRingGradientColor : s.AchievementGradientColor;
            private bool CustomColors => ring ? s.AchievementRingCustomColors : s.AchievementCustomColors;
            private string TrackColor => ring ? s.AchievementRingTrackColor : s.AchievementTrackColor;
            private ShelfAchievementAnimation AnimationKind => ring ? s.AchievementRingAnimation : s.AchievementAnimation;
            private int AnimationMs => ring ? s.AchievementRingAnimationMs : s.AchievementAnimationMs;

            private object Resource(string key) => resources?.TryFindResource(key) ?? Application.Current?.TryFindResource(key);

            public static Brush BrushFrom(string color)
            {
                try { var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)); brush.Freeze(); return brush; }
                catch (Exception) { return null; }
            }

            public FrameworkElement Trophy(TextBlock label, Brush highlight, double size)
            {
                var trophy = new Path { Data = Geometry.Parse(TrophyData), Width = size, Height = size, Stretch = Stretch.Uniform,
                    VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 5, 0) };
                if (highlight != null) trophy.Fill = highlight;
                else if (label != null) trophy.SetBinding(Shape.FillProperty, new Binding(nameof(TextBlock.Foreground)) { Source = label });
                else trophy.SetResourceReference(Shape.FillProperty, "TextBrush");
                return trophy;
            }

            // The theme ProgressBar unless custom colors, a highlight, rounded corners or another option is chosen.
            public FrameworkElement Bar(double percentage, Brush fill)
            {
                var width = s.AchievementBarWidth > 0 ? s.AchievementBarWidth : double.NaN;
                if (fill == null && !CustomColors && s.AchievementBarCornerRadius <= 0 && FillKind == ShelfAchievementFill.Solid
                    && !s.AchievementPercentInBar && !s.AchievementTrackBorder)
                    return new ProgressBar { Minimum = 0, Maximum = 100, Value = percentage, Height = s.AchievementBarHeight, Width = width,
                        HorizontalAlignment = double.IsNaN(width) ? HorizontalAlignment.Stretch : HorizontalAlignment.Left,
                        Margin = new Thickness(2, 3, 2, 2), IsHitTestVisible = false };
                var radius = new CornerRadius(Math.Min(s.AchievementBarCornerRadius, s.AchievementBarHeight / 2));
                var track = new Border { Height = s.AchievementBarHeight, Width = width, CornerRadius = radius, Margin = new Thickness(2, 3, 2, 2),
                    HorizontalAlignment = double.IsNaN(width) ? HorizontalAlignment.Stretch : HorizontalAlignment.Left, IsHitTestVisible = false };
                if (CustomColors) track.Background = BrushFrom(TrackColor);
                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0, percentage), GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0, 100 - percentage), GridUnitType.Star) });
                grid.Children.Add(FillPart(fill, radius));
                if (s.AchievementTrackBorder) { track.BorderThickness = new Thickness(1); track.BorderBrush = TrackOutline(); }
                if (s.AchievementPercentInBar && s.AchievementBarHeight >= 8)
                {
                    var value = new TextBlock { Text = Math.Floor(percentage).ToString("0", CultureInfo.CurrentCulture) + "%", FontSize = Math.Max(7, s.AchievementBarHeight * 0.72),
                        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Foreground = Brushes.White,
                        Effect = new System.Windows.Media.Effects.DropShadowEffect { ShadowDepth = 0, BlurRadius = 3, Opacity = 0.9 } };
                    Grid.SetColumnSpan(value, 2); grid.Children.Add(value);
                }
                if (!CustomColors)
                {
                    // Theme colors: a faint track drawn from the text color behind the fill.
                    var faint = new Border { CornerRadius = radius, Opacity = 0.2 }; faint.SetResourceReference(Border.BackgroundProperty, "TextBrush");
                    Grid.SetColumnSpan(faint, 2); grid.Children.Insert(0, faint);
                }
                track.Child = grid;
                return track;
            }

            private Brush BaseFill(Brush fill) => fill ?? Resource("GlyphBrush") as Brush ?? Brushes.SteelBlue;
            private static Color ColorOf(Brush brush) => brush is SolidColorBrush solid ? solid.Color : Colors.SteelBlue;

            private Brush EffectBrush(Brush fill)
            {
                var baseBrush = BaseFill(fill);
                switch (FillKind)
                {
                    case ShelfAchievementFill.Gradient:
                        var second = BrushFrom(GradientColor) as SolidColorBrush;
                        var gradient = new LinearGradientBrush(ColorOf(baseBrush), second?.Color ?? Colors.White, 0); gradient.Freeze(); return gradient;
                    case ShelfAchievementFill.Stripes:
                        var color = ColorOf(baseBrush); var light = Color.FromArgb(color.A, (byte)Math.Min(255, color.R + 60), (byte)Math.Min(255, color.G + 60), (byte)Math.Min(255, color.B + 60));
                        var group = new DrawingGroup();
                        group.Children.Add(new GeometryDrawing(new SolidColorBrush(color), null, new RectangleGeometry(new Rect(0, 0, 8, 8))));
                        group.Children.Add(new GeometryDrawing(new SolidColorBrush(light), null, Geometry.Parse("M0,8 L8,0 L8,4 L4,8 Z M0,0 L0,4 L4,0 Z")));
                        var stripes = new DrawingBrush(group) { TileMode = TileMode.Tile, Viewport = new Rect(0, 0, 8, 8), ViewportUnits = BrushMappingMode.Absolute, Stretch = Stretch.None };
                        stripes.Freeze(); return stripes;
                    default: return baseBrush;
                }
            }

            private Border FillPart(Brush fill, CornerRadius radius)
            {
                var part = new Border { CornerRadius = radius, Background = EffectBrush(fill) };
                if (FillKind == ShelfAchievementFill.Glossy)
                {
                    var shine = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
                    shine.GradientStops.Add(new GradientStop(Color.FromArgb(120, 255, 255, 255), 0)); shine.GradientStops.Add(new GradientStop(Color.FromArgb(30, 255, 255, 255), 0.5));
                    shine.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 0.51)); shine.Freeze();
                    part.Child = new Border { CornerRadius = radius, Background = shine };
                }
                if (FillKind == ShelfAchievementFill.Glow)
                    part.Effect = new System.Windows.Media.Effects.DropShadowEffect { ShadowDepth = 0, BlurRadius = 8, Opacity = 0.9, Color = ColorOf(BaseFill(fill)) };
                return part;
            }

            private Brush TrackBrush()
            {
                if (CustomColors) return BrushFrom(TrackColor);
                var color = (Resource("TextBrush") as SolidColorBrush)?.Color ?? Colors.White;
                var brush = new SolidColorBrush(Color.FromArgb(51, color.R, color.G, color.B)); brush.Freeze(); return brush;
            }

            private Brush TrackOutline()
            {
                var color = (Resource("TextBrush") as SolidColorBrush)?.Color ?? Colors.White;
                var brush = new SolidColorBrush(Color.FromArgb(110, color.R, color.G, color.B)); brush.Freeze(); return brush;
            }

            public FrameworkElement Segments(double percentage, Brush fill, bool dots)
            {
                var count = s.AchievementSegments; var gap = s.AchievementSegmentGap;
                var height = dots ? Math.Max(6, s.AchievementBarHeight * 1.6) : s.AchievementBarHeight;
                var reached = percentage / 100 * count;
                var row = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Columns = count, Margin = new Thickness(2, 3, 2, 2), IsHitTestVisible = false,
                    Height = height, HorizontalAlignment = HorizontalAlignment.Stretch };
                if (s.AchievementBarWidth > 0) { row.Width = s.AchievementBarWidth; row.HorizontalAlignment = HorizontalAlignment.Left; }
                else if (dots) { row.Width = count * (height + gap); row.HorizontalAlignment = HorizontalAlignment.Left; }
                var radius = new CornerRadius(dots ? height / 2 : Math.Min(s.AchievementBarCornerRadius, height / 2));
                for (var i = 0; i < count; ++i)
                {
                    var amount = Math.Max(0, Math.Min(1, reached - i));
                    var cell = new Grid { Margin = new Thickness(0, 0, i < count - 1 ? gap : 0, 0) };
                    if (dots) { cell.Width = height; cell.HorizontalAlignment = HorizontalAlignment.Left; }
                    var trackCell = new Border { CornerRadius = radius, Background = TrackBrush(),
                        BorderThickness = new Thickness(s.AchievementTrackBorder ? 1 : 0), BorderBrush = s.AchievementTrackBorder ? TrackOutline() : null };
                    cell.Children.Add(trackCell);
                    if (amount > 0)
                    {
                        var part = FillPart(fill, radius);
                        if (dots || amount >= 1) { if (dots) part.Opacity = amount; cell.Children.Add(part); }
                        else
                        {
                            cell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(amount, GridUnitType.Star) });
                            cell.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - amount, GridUnitType.Star) });
                            Grid.SetColumnSpan(trackCell, 2); cell.Children.Add(part);
                        }
                    }
                    row.Children.Add(cell);
                }
                return row;
            }

            public FrameworkElement Line(double percentage, Brush fill)
            {
                var marker = Math.Max(8, s.AchievementBarHeight * 2); var thickness = Math.Max(2, s.AchievementBarHeight / 2.5);
                var grid = new Grid { Height = marker, Margin = new Thickness(2 + marker / 2, 3, 2 + marker / 2, 2), IsHitTestVisible = false };
                if (s.AchievementBarWidth > 0) { grid.Width = s.AchievementBarWidth; grid.HorizontalAlignment = HorizontalAlignment.Left; }
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0001, percentage), GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.0001, 100 - percentage), GridUnitType.Star) });
                var track = new Border { Height = thickness, CornerRadius = new CornerRadius(thickness / 2), Background = TrackBrush(), VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumnSpan(track, 2); grid.Children.Add(track);
                var line = FillPart(fill, new CornerRadius(thickness / 2)); line.Height = thickness; line.VerticalAlignment = VerticalAlignment.Center;
                grid.Children.Add(line);
                var dot = new Ellipse { Width = marker, Height = marker, Fill = EffectBrush(fill), HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 0, -marker / 2, 0), Stroke = Brushes.White, StrokeThickness = Math.Max(1, marker / 8) };
                if (FillKind == ShelfAchievementFill.Glow) dot.Effect = new System.Windows.Media.Effects.DropShadowEffect { ShadowDepth = 0, BlurRadius = 8, Color = ColorOf(BaseFill(fill)) };
                grid.Children.Add(dot);
                return grid;
            }

            // One small square per unit (grouped when there are very many), reached ones filled.
            public FrameworkElement Blocks(int done, int total, Brush fill)
            {
                total = Math.Max(1, total); done = Math.Max(0, done);
                var group = Math.Max(1, (int)Math.Ceiling(total / 120d)); var count = (int)Math.Ceiling(total / (double)group);
                var size = Math.Max(4, s.AchievementBarHeight); var gap = Math.Max(1, s.AchievementSegmentGap);
                var radius = new CornerRadius(Math.Min(s.AchievementBarCornerRadius, size / 2));
                var wrap = new WrapPanel { Margin = new Thickness(2, 3, 2, 2), IsHitTestVisible = false };
                if (s.AchievementBarWidth > 0) { wrap.Width = s.AchievementBarWidth; wrap.HorizontalAlignment = HorizontalAlignment.Left; }
                for (var i = 0; i < count; ++i)
                {
                    var filled = (i + 1) * group <= done || (i == count - 1 && done >= total);
                    Border block = filled ? FillPart(fill, radius) : new Border { CornerRadius = radius, Background = TrackBrush() };
                    block.Width = size; block.Height = size; block.Margin = new Thickness(0, 0, gap, gap);
                    if (!filled && s.AchievementTrackBorder) { block.BorderThickness = new Thickness(1); block.BorderBrush = TrackOutline(); }
                    wrap.Children.Add(block);
                }
                if (group > 1) wrap.ToolTip = "Each block is " + group;
                return wrap;
            }

            public FrameworkElement Gauge(double percentage, Brush fill, bool complete)
            {
                var size = s.AchievementRingSize * 1.4; var thickness = Math.Min(s.AchievementRingThickness, size / 4);
                var height = size / 2 + thickness / 2;
                var host = new Grid { Width = size, Height = height, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
                host.Children.Add(new Path { Data = GaugeGeometry(size, thickness, 100), Stroke = TrackBrush(), StrokeThickness = thickness,
                    StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round });
                var arc = new Path { Data = GaugeGeometry(size, thickness, percentage), Stroke = EffectBrush(fill), StrokeThickness = thickness,
                    StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
                if (FillKind == ShelfAchievementFill.Glow) arc.Effect = new System.Windows.Media.Effects.DropShadowEffect { ShadowDepth = 0, BlurRadius = 8, Color = ColorOf(BaseFill(fill)) };
                host.Children.Add(arc);
                if (s.AchievementRingPercent)
                {
                    var value = new TextBlock { Text = complete ? "\u2713" : Math.Floor(percentage).ToString("0", CultureInfo.CurrentCulture) + "%",
                        FontSize = Math.Max(7, size * 0.2), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom };
                    value.SetResourceReference(FrameworkElement.StyleProperty, "BaseTextBlockStyle"); value.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
                    host.Children.Add(value);
                }
                return host;
            }

            public FrameworkElement Stars(double percentage, Brush fill, double starSize = 0)
            {
                var size = starSize > 0 ? starSize : Math.Max(10, s.AchievementRingSize * 0.6); var gap = 2.0;
                var width = 5 * size + 4 * gap;
                var star = Geometry.Parse("M10,0 L12.9,6.9 L20,7.6 L14.6,12.3 L16.2,19.3 L10,15.6 L3.8,19.3 L5.4,12.3 L0,7.6 L7.1,6.9 Z");
                StackPanel Row(Brush brush)
                {
                    var row = new StackPanel { Orientation = Orientation.Horizontal };
                    for (var i = 0; i < 5; ++i) row.Children.Add(new Path { Data = star, Fill = brush, Width = size, Height = size, Stretch = Stretch.Uniform, Margin = new Thickness(0, 0, i < 4 ? gap : 0, 0) });
                    return row;
                }
                // Left-aligned like every other bar (a fixed-width element is centered in a wider slot otherwise).
                var host = new Grid { Width = width, Height = size, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left };
                host.Children.Add(Row(TrackBrush()));
                var filled = Row(EffectBrush(fill));
                filled.Clip = new RectangleGeometry(new Rect(0, 0, width * Math.Max(0, Math.Min(1, percentage / 100)), size));
                if (FillKind == ShelfAchievementFill.Glow) filled.Effect = new System.Windows.Media.Effects.DropShadowEffect { ShadowDepth = 0, BlurRadius = 6, Color = ColorOf(BaseFill(fill)) };
                host.Children.Add(filled);
                return host;
            }

            // Optional animations. Looping ones stop when the element leaves the screen; all follow the Windows animation preference when asked.
            public void Animate(FrameworkElement element, bool barLike, bool complete)
            {
                var kind = AnimationKind;
                if (kind == ShelfAchievementAnimation.None || !Utils.PerformancePolicy.ShortAnimationsAllowed || (s.ProgressFollowsWindowsAnimations && !ShelfGameInfo.AnimationsEnabled())) return;
                var duration = TimeSpan.FromMilliseconds(AnimationMs);
                var ease = new QuadraticEase { EasingMode = EasingMode.EaseOut };
                switch (kind)
                {
                    case ShelfAchievementAnimation.GrowIn:
                        var grow = new ScaleTransform(barLike ? 0 : 0.4, barLike ? 1 : 0.4);
                        element.RenderTransform = grow; element.RenderTransformOrigin = barLike ? new Point(0, 0.5) : new Point(0.5, 0.5);
                        grow.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(barLike ? 0 : 0.4, 1, duration) { EasingFunction = ease });
                        if (!barLike) grow.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.4, 1, duration) { EasingFunction = ease });
                        break;
                    case ShelfAchievementAnimation.FadeIn:
                        element.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, duration) { EasingFunction = ease });
                        break;
                    case ShelfAchievementAnimation.PulseComplete:
                        if (!complete) return;
                        Utils.PerformancePolicy.Loop(element, () => element.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, 0.45, duration) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever }),
                            () => element.BeginAnimation(UIElement.OpacityProperty, null));
                        break;
                    case ShelfAchievementAnimation.Shimmer:
                        var mask = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5), MappingMode = BrushMappingMode.RelativeToBoundingBox };
                        mask.GradientStops.Add(new GradientStop(Color.FromArgb(150, 0, 0, 0), 0)); mask.GradientStops.Add(new GradientStop(Color.FromArgb(150, 0, 0, 0), 0.4));
                        mask.GradientStops.Add(new GradientStop(Colors.Black, 0.5)); mask.GradientStops.Add(new GradientStop(Color.FromArgb(150, 0, 0, 0), 0.6));
                        mask.GradientStops.Add(new GradientStop(Color.FromArgb(150, 0, 0, 0), 1));
                        var shift = new TranslateTransform(); mask.RelativeTransform = shift; element.OpacityMask = mask;
                        Utils.PerformancePolicy.Loop(element, () => shift.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(-1, 1, TimeSpan.FromMilliseconds(Math.Max(600, AnimationMs * 2))) { RepeatBehavior = RepeatBehavior.Forever }),
                            () => shift.BeginAnimation(TranslateTransform.XProperty, null));
                        break;
                }
            }

            public FrameworkElement Ring(double percentage, Brush fill, bool complete)
            {
                var size = s.AchievementRingSize; var thickness = Math.Min(s.AchievementRingThickness, size / 2 - 1);
                var host = new Grid { Width = size, Height = size, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
                var track = new Ellipse { StrokeThickness = thickness };
                if (CustomColors) track.Stroke = BrushFrom(TrackColor);
                else { track.SetResourceReference(Shape.StrokeProperty, "TextBrush"); track.Opacity = 0.2; }
                host.Children.Add(track);
                var arc = new Path { StrokeThickness = thickness, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
                if (ring && (FillKind == ShelfAchievementFill.Gradient || FillKind == ShelfAchievementFill.Stripes)) arc.Stroke = EffectBrush(fill);
                else if (fill != null) arc.Stroke = fill; else arc.SetResourceReference(Shape.StrokeProperty, "GlyphBrush");
                if (ring && FillKind == ShelfAchievementFill.Glow) arc.Effect = new System.Windows.Media.Effects.DropShadowEffect { ShadowDepth = 0, BlurRadius = 8, Color = ColorOf(BaseFill(fill)) };
                arc.Data = RingGeometry(size, thickness, percentage);
                host.Children.Add(arc);
                if (s.AchievementRingPercent)
                {
                    var value = new TextBlock { Text = complete ? "\u2713" : Math.Floor(percentage).ToString("0", CultureInfo.CurrentCulture) + "%",
                        FontSize = Math.Max(7, size * (complete ? 0.42 : 0.28)), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                    value.SetResourceReference(FrameworkElement.StyleProperty, "BaseTextBlockStyle");
                    if (fill != null && complete) value.Foreground = fill; else value.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
                    host.Children.Add(value);
                }
                return host;
            }
        }
    }

    /// <summary>A progress graphic for XAML templates (Recent achievements): redraws when the look, value or total changes.</summary>
    public sealed class ProgressGraphicHost : ContentControl
    {
        public static readonly DependencyProperty LookProperty = DependencyProperty.Register(nameof(Look), typeof(IProgressLook), typeof(ProgressGraphicHost), new PropertyMetadata(null, LookChanged));
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(double), typeof(ProgressGraphicHost), new PropertyMetadata(0d, (d, e) => ((ProgressGraphicHost)d).Redraw()));
        public static readonly DependencyProperty TotalProperty = DependencyProperty.Register(nameof(Total), typeof(double), typeof(ProgressGraphicHost), new PropertyMetadata(1d, (d, e) => ((ProgressGraphicHost)d).Redraw()));
        public static readonly DependencyProperty DefaultTemplateProperty = DependencyProperty.Register(nameof(DefaultTemplate), typeof(string), typeof(ProgressGraphicHost), new PropertyMetadata("{percent}%", (d, e) => ((ProgressGraphicHost)d).Redraw()));
        public IProgressLook Look { get => (IProgressLook)GetValue(LookProperty); set => SetValue(LookProperty, value); }
        public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
        public double Total { get => (double)GetValue(TotalProperty); set => SetValue(TotalProperty, value); }
        /// <summary>Text when the look has none ({value}, {total}, {percent}, {remaining}).</summary>
        public string DefaultTemplate { get => (string)GetValue(DefaultTemplateProperty); set => SetValue(DefaultTemplateProperty, value); }
        public ProgressGraphicHost()
        {
            HorizontalContentAlignment = HorizontalAlignment.Stretch; IsTabStop = false; Focusable = false;
            Loaded += (s, e) => { Subscribe(Look); Redraw(); }; Unloaded += (s, e) => Unsubscribe(Look);
        }
        private static void LookChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var host = (ProgressGraphicHost)d; host.Unsubscribe(e.OldValue as IProgressLook);
            if (host.IsLoaded) host.Subscribe(e.NewValue as IProgressLook); host.Redraw();
        }
        private void Subscribe(IProgressLook look) { if (look is INotifyPropertyChanged notify) { notify.PropertyChanged -= LookPropertyChanged; notify.PropertyChanged += LookPropertyChanged; } }
        private void Unsubscribe(IProgressLook look) { if (look is INotifyPropertyChanged notify) notify.PropertyChanged -= LookPropertyChanged; }
        private void LookPropertyChanged(object sender, PropertyChangedEventArgs e) => Dispatcher.BeginInvoke(new Action(Redraw));
        public void Redraw()
        {
            var look = Look; var total = Total; var value = Value;
            if (look == null || !ProgressGraphic.Shows(look, value, total)) { Content = null; return; }
            var percent = total > 0 ? 100d * value / total : 0;
            Func<double, string> number = n => Math.Abs(n - Math.Round(n)) < 0.0001 ? Math.Round(n).ToString("N0", CultureInfo.CurrentCulture) : n.ToString("0.##", CultureInfo.CurrentCulture);
            var complete = value >= total;
            var text = ProgressGraphic.Text(look, complete, DefaultTemplate, template => ProgressGraphic.Fill(template, number(value), number(total), percent, number(Math.Max(0, total - value))));
            Content = ProgressGraphic.BuildPanel(new ProgressGraphic.Request { Look = look, Value = value, Total = total, Text = text,
                Tooltip = Math.Floor(percent).ToString("0", CultureInfo.CurrentCulture) + "%", Resources = this, IconSize = 14,
                MakeLabel = t => { var block = new TextBlock { Text = t, TextWrapping = TextWrapping.Wrap, FontSize = FontSize }; block.SetResourceReference(FrameworkElement.StyleProperty, "BaseTextBlockStyle"); block.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush"); return block; } });
        }
    }
}
