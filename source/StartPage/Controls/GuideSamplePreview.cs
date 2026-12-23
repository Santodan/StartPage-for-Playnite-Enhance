using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LandingPage.Models;
using LandingPage.Settings;
using LandingPage.Utils;

namespace LandingPage.Controls
{
    public enum GuideSampleKind { Page, Sidebar, News, Screenshots, Trailer, Times, Wrapped, Music }

    // Step 25.18 (owner request): what a still preview of the welcome guide shows.
    public sealed class GuideSample
    {
        public GuideSampleKind Kind { get; set; }
        public DashboardTheme Theme { get; set; }
        public GuideBackground Background { get; set; }
        // An own picture; otherwise a drawn landscape stands in for a game's artwork.
        public ImageSource Picture { get; set; }
        public GuideWidgetLooks Looks { get; set; }
        public PlayniteChromeSettings Chrome { get; set; }
        public Dock Dock { get; set; }
    }

    // A drawn sample: a page in the chosen look, a widget, or Playnite's window with its sidebar. It uses the settings the
    // answers would give. The live preview of the extension settings cannot be used here: the guide is inside that window.
    public sealed class GuideSamplePreview : FrameworkElement
    {
        public static readonly DependencyProperty SampleProperty = DependencyProperty.Register(nameof(Sample), typeof(GuideSample), typeof(GuideSamplePreview), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
        public GuideSample Sample { get => (GuideSample)GetValue(SampleProperty); set => SetValue(SampleProperty, value); }
        private DrawingContext d;
        private Brush panel, text, accent, page;
        private Pen border;
        private double corner, coverCorner;
        // Where the sidebar was drawn (tests).
        internal Rect SidebarArea { get; private set; }
        internal Rect MenuButtonArea { get; private set; }

        public GuideSamplePreview() { Width = 320; Height = 180; ClipToBounds = true; IsHitTestVisible = false; }

        private static Brush Solid(string color, double opacity = 1) => Solid(AdaptiveColors.Parse(color, Colors.Gray), opacity);
        private static Brush Solid(Color color, double opacity = 1) { var brush = new SolidColorBrush(color) { Opacity = opacity }; brush.Freeze(); return brush; }

        protected override void OnRender(DrawingContext drawing)
        {
            var sample = Sample; SidebarArea = MenuButtonArea = Rect.Empty;
            if (sample == null || ActualWidth < 40 || ActualHeight < 40) return;
            d = drawing;
            var theme = sample.Theme;
            page = theme?.PreviewPage ?? Solid("#1B212C"); panel = theme?.PreviewSurface ?? Solid("#2B3443", .92); text = theme?.PreviewText ?? Solid("#E8EAEE"); accent = theme?.PreviewAccent ?? Solid("#4FA8FF");
            border = new Pen(theme?.PreviewBorder ?? Solid("#FFFFFF", .12), 1); corner = theme?.PreviewCorner.TopLeft ?? 5; coverCorner = theme?.PreviewCoverCorner.TopLeft ?? 3;
            var all = new Rect(0, 0, ActualWidth, ActualHeight);
            d.PushClip(new RectangleGeometry(all, 6, 6));
            if (sample.Kind == GuideSampleKind.Sidebar) DrawWindow(all, sample);
            else
            {
                DrawBackground(all, sample);
                if (sample.Kind == GuideSampleKind.Page) DrawPage(Inset(all, 10));
                else { var area = Inset(all, 12); Panel(area); DrawWidget(Inset(area, 10), sample); }
            }
            d.Pop(); d = null;
        }

        private static Rect Inset(Rect rect, double by) => new Rect(rect.X + by, rect.Y + by, Math.Max(1, rect.Width - 2 * by), Math.Max(1, rect.Height - 2 * by));
        private void Panel(Rect rect) => d.DrawRoundedRectangle(panel, border, rect, corner, corner);
        private void Line(double x, double y, double width, double height = 4, double opacity = .75)
        {
            d.PushOpacity(opacity); d.DrawRoundedRectangle(text, null, new Rect(x, y, Math.Max(1, width), height), height / 2, height / 2); d.Pop();
        }
        private void Words(string value, double x, double y, double size, Brush brush = null, bool bold = false)
            => d.DrawText(new FormattedText(value, System.Globalization.CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, bold ? FontWeights.SemiBold : FontWeights.Normal, FontStretches.Normal), size, brush ?? text, VisualTreeHelper.GetDpi(this).PixelsPerDip), new Point(x, y));

        // ---- the background and a page ----
        private void DrawBackground(Rect rect, GuideSample sample)
        {
            d.DrawRectangle(page, null, rect);
            if (sample.Background == GuideBackground.Plain) return;
            if (sample.Picture != null) d.DrawRectangle(new ImageBrush(sample.Picture) { Stretch = Stretch.UniformToFill }, null, rect);
            else Art(rect, 0, sample.Background != GuideBackground.Artwork);
        }

        private static readonly string[][] skies = { new[] { "#234E78", "#D98A5B" }, new[] { "#3B2A66", "#C2557F" }, new[] { "#14524F", "#8FC27A" }, new[] { "#4A2A2A", "#D9A441" } };
        private void Art(Rect rect, int variant, bool soft = false)
        {
            var colors = skies[variant % skies.Length].Select(color => AdaptiveColors.Parse(color, Colors.Gray)).ToArray();
            if (soft)
            {
                // Blurred: the same colors without shapes.
                var glow = new RadialGradientBrush { Center = new Point(.72, .4), GradientOrigin = new Point(.72, .4), RadiusX = .8, RadiusY = .9 };
                glow.GradientStops.Add(new GradientStop(colors[1], 0)); glow.GradientStops.Add(new GradientStop(colors[0], .6)); glow.GradientStops.Add(new GradientStop(Color.FromRgb(16, 24, 38), 1));
                d.DrawRectangle(glow, null, rect); return;
            }
            d.PushClip(new RectangleGeometry(rect, coverCorner, coverCorner));
            d.DrawRectangle(new LinearGradientBrush(colors[0], colors[1], 90), null, rect);
            d.DrawEllipse(Solid(Colors.White, .85), null, new Point(rect.X + rect.Width * .72, rect.Y + rect.Height * .36), rect.Height * .1, rect.Height * .1);
            Hill(rect, .62, .3, .85, Solid(colors[0], .75)); Hill(rect, .8, .75, .7, Solid(Color.FromRgb(16, 24, 38), .9));
            d.Pop();
        }
        private void Hill(Rect r, double low, double peak, double end, Brush brush)
            => Shape(brush, r.BottomLeft, new Point(r.X, r.Y + r.Height * low), new Point(r.X + r.Width * peak, r.Y + r.Height * (low - .2)), new Point(r.Right, r.Y + r.Height * end), r.BottomRight);
        private void Shape(Brush brush, params Point[] points)
        {
            var shape = new StreamGeometry();
            using (var context = shape.Open()) { context.BeginFigure(points[0], true, true); context.PolyLineTo(points.Skip(1).ToList(), false, false); }
            shape.Freeze(); d.DrawGeometry(brush, null, shape);
        }

        private void DrawPage(Rect rect)
        {
            const double gap = 6; var side = rect.Width * .3; var top = rect.Height * .54;
            var hero = new Rect(rect.X, rect.Y, rect.Width - side - gap, top); Panel(hero);
            Art(new Rect(hero.X + 6, hero.Y + 6, hero.Width * .46, hero.Height - 12), 1);
            var x = hero.X + 14 + hero.Width * .46; var width = hero.Right - x - 8;
            Line(x, hero.Y + 12, width * .9, 6, .95); Line(x, hero.Y + 25, width, 3, .5); Line(x, hero.Y + 32, width * .7, 3, .5);
            d.DrawRoundedRectangle(accent, null, new Rect(x, hero.Bottom - 22, Math.Min(46, width), 13), 5, 5);
            var list = new Rect(hero.Right + gap, rect.Y, side, top); Panel(list);
            for (var row = 0; row < 5 && list.Y + 14 + row * 15 < list.Bottom - 8; ++row)
            {
                d.DrawRoundedRectangle(row == 1 ? accent : text, null, new Rect(list.X + 8, list.Y + 10 + row * 15, 8, 8), 2, 2);
                Line(list.X + 21, list.Y + 12 + row * 15, (list.Width - 30) * (row % 2 == 0 ? .9 : .65), 3, .65);
            }
            var shelf = new Rect(rect.X, rect.Y + top + gap, rect.Width, rect.Height - top - gap); Panel(shelf); Line(shelf.X + 8, shelf.Y + 7, 60, 4, .85);
            var height = shelf.Height - 24; var cover = height * .68;
            for (var index = 0; shelf.X + 8 + index * (cover + 6) + cover < shelf.Right - 6; ++index) Art(new Rect(shelf.X + 8 + index * (cover + 6), shelf.Y + 17, cover, height), index);
        }

        // ---- a widget of the "how should it look" questions ----
        private void DrawWidget(Rect r, GuideSample sample)
        {
            var looks = sample.Looks ?? new GuideWidgetLooks();
            switch (sample.Kind)
            {
                case GuideSampleKind.News: DrawNews(r, looks); break;
                case GuideSampleKind.Trailer: DrawTrailer(r, looks.TrailerSound); break;
                case GuideSampleKind.Times: DrawTimes(r, looks.Times); break;
                case GuideSampleKind.Screenshots:
                    if (looks.Screenshots == null)
                    {
                        // The home page's slideshow and the pictures' own page.
                        var half = (r.Width - 14) / 2; Words("Home", r.X, r.Y - 4, 10); Words("Screenshots", r.X + half + 14, r.Y - 4, 10);
                        Slides(new Rect(r.X, r.Y + 14, half, r.Height - 14)); Pictures(new Rect(r.X + half + 14, r.Y + 14, half, r.Height - 14), 2, 3);
                    }
                    else if (looks.Screenshots == ScreenshotLayout.Grid) Pictures(r, 3, 3);
                    else if (looks.Screenshots == ScreenshotLayout.Strip) { Art(new Rect(r.X, r.Y, r.Width, r.Height - 38), 0); Pictures(new Rect(r.X, r.Bottom - 32, r.Width, 32), 5, 1); }
                    else Slides(r);
                    break;
                case GuideSampleKind.Wrapped:
                    var year = looks.Wrapped == WrappedPeriod.Year; var month = looks.Wrapped == WrappedPeriod.Month;
                    Words(year ? "This year" : month ? "This month" : "This week", r.X, r.Y, 15, null, true);
                    Words(year ? "412 h" : month ? "38 h" : "9 h", r.X, r.Y + 24, 34, accent, true); Line(r.X, r.Y + 76, 90, 4, .6);
                    for (var index = 0; index < 3; ++index)
                    {
                        var left = r.X + r.Width * .48; var y = r.Y + index * 46;
                        Art(new Rect(left, y, 30, 40), index); Line(left + 38, y + 10, r.Width * .34, 5, .9); Line(left + 38, y + 22, 40, 3, .5);
                    }
                    break;
                case GuideSampleKind.Music:
                    if (looks.Music == NowPlayingLayout.Card)
                    {
                        var size = r.Height - 44; Art(new Rect(r.X + (r.Width - size) / 2, r.Y, size, size), 3);
                        Line(r.X + r.Width * .3, r.Y + size + 9, r.Width * .4, 7, .95); Line(r.X + r.Width * .37, r.Y + size + 21, r.Width * .26, 4, .5); Bar(r.X + r.Width * .25, r.Bottom - 8, r.Width * .5, .4);
                    }
                    else
                    {
                        var y = r.Y + r.Height / 2 - 28; Art(new Rect(r.X, y, 56, 56), 3);
                        Line(r.X + 68, y + 8, r.Width * .5, 7, .95); Line(r.X + 68, y + 22, r.Width * .3, 4, .5); Bar(r.X + 68, y + 42, r.Width - 68, .4);
                    }
                    break;
            }
        }

        private void DrawNews(Rect r, GuideWidgetLooks looks)
        {
            if (looks.News == SteamNewsLayout.List)
                for (var row = 0; row < 5; ++row) { Line(r.X, r.Y + 6 + row * 27, r.Width * (row % 2 == 0 ? .85 : .65), 6, .9); Line(r.X, r.Y + 17 + row * 27, 48, 3, .45); }
            else if (looks.FullArticle)
            {
                Line(r.X, r.Y + 2, r.Width * .75, 7, .95); Paragraph(r.X, r.Y + 16, r.Width, 3); Art(new Rect(r.X, r.Y + 42, r.Width, 58), 2); Paragraph(r.X, r.Y + 107, r.Width, 3);
            }
            else if (looks.News == SteamNewsLayout.Card)
            {
                var height = r.Height * .58; Art(new Rect(r.X, r.Y, r.Width, height), 2); Line(r.X, r.Y + height + 9, r.Width * .8, 7, .95); Paragraph(r.X, r.Y + height + 23, r.Width, 3);
            }
            else
            {
                var x = r.X + r.Width * .52; Art(new Rect(r.X, r.Y, r.Width * .48, r.Height), 2);
                Line(x, r.Y + 8, r.Width * .44, 7, .95); Line(x, r.Y + 20, 48, 3, .45); Paragraph(x, r.Y + 34, r.Width * .48, 7);
            }
        }

        private void DrawTrailer(Rect r, bool sound)
        {
            Art(r, 1); var middle = new Point(r.X + r.Width / 2, r.Y + r.Height / 2); var shade = Solid(Colors.Black, .55);
            d.DrawEllipse(shade, null, middle, 24, 24); Shape(Brushes.White, new Point(middle.X - 7, middle.Y - 11), new Point(middle.X + 12, middle.Y), new Point(middle.X - 7, middle.Y + 11));
            // A speaker, with sound waves or crossed out.
            var x = r.Right - 34; var y = r.Bottom - 20; d.DrawRoundedRectangle(shade, null, new Rect(x - 10, y - 12, 38, 24), 6, 6);
            Shape(Brushes.White, new Point(x - 5, y - 3), new Point(x, y - 3), new Point(x + 6, y - 8), new Point(x + 6, y + 8), new Point(x, y + 3), new Point(x - 5, y + 3));
            var line = new Pen(Brushes.White, 2);
            if (sound) { d.DrawLine(line, new Point(x + 11, y - 4), new Point(x + 11, y + 4)); d.DrawLine(line, new Point(x + 16, y - 7), new Point(x + 16, y + 7)); }
            else { d.DrawLine(line, new Point(x + 11, y - 5), new Point(x + 21, y + 5)); d.DrawLine(line, new Point(x + 21, y - 5), new Point(x + 11, y + 5)); }
        }

        private void DrawTimes(Rect r, HltbLayout layout)
        {
            var names = new[] { "Main story", "Main + extra", "Completionist" }; var hours = new[] { "12 h", "21 h", "40 h" }; var played = new[] { .8, .46, .24 };
            for (var index = 0; index < 3; ++index)
                if (layout == HltbLayout.Tiles)
                {
                    var width = (r.Width - 16) / 3; var box = new Rect(r.X + index * (width + 8), r.Y + 22, width, r.Height - 44);
                    d.PushOpacity(.14); d.DrawRoundedRectangle(text, null, box, 5, 5); d.Pop();
                    Words(hours[index], box.X + 8, box.Y + 14, 20, null, true); Words(names[index], box.X + 8, box.Y + 42, 10); Bar(box.X + 8, box.Bottom - 16, box.Width - 16, played[index]);
                }
                else if (layout == HltbLayout.Compact) { Words(names[index], r.X, r.Y + 34 + index * 22, 11); Words(hours[index], r.X + 110, r.Y + 34 + index * 22, 11, null, true); }
                else { var y = r.Y + 6 + index * 45; Words(names[index], r.X, y, 12); Words(hours[index], r.Right - 32, y, 12, null, true); Bar(r.X, y + 21, r.Width, played[index]); }
        }

        private void Paragraph(double x, double y, double width, int lines) { for (var line = 0; line < lines; ++line) Line(x, y + line * 9, width * (line == lines - 1 ? .6 : .97), 3, .5); }
        private void Bar(double x, double y, double width, double share) { Line(x, y, width, 6, .18); d.DrawRoundedRectangle(accent, null, new Rect(x, y, width * share, 6), 3, 3); }
        private void Pictures(Rect r, int columns, int rows)
        {
            const double gap = 5; var width = (r.Width - gap * (columns - 1)) / columns; var height = (r.Height - gap * (rows - 1)) / rows;
            for (var index = 0; index < columns * rows; ++index) Art(new Rect(r.X + index % columns * (width + gap), r.Y + index / columns * (height + gap), width, height), index);
        }
        private void Slides(Rect r)
        {
            Art(r, 0);
            foreach (var turn in new[] { 1, -1 })
            {
                var x = turn > 0 ? r.X + 12 : r.Right - 12; var y = r.Y + r.Height / 2; d.DrawEllipse(Solid(Colors.Black, .5), null, new Point(x, y), 9, 9);
                Shape(Brushes.White, new Point(x + 3 * turn, y - 5), new Point(x - 4 * turn, y), new Point(x + 3 * turn, y + 5));
            }
        }

        // ---- Playnite's window with its sidebar ----
        private void DrawWindow(Rect all, GuideSample sample)
        {
            var chrome = sample.Chrome ?? new PlayniteChromeSettings();
            var glass = chrome.SidebarStyle == SidebarStyleKind.GlassDock; var row = sample.Dock == Dock.Top || sample.Dock == Dock.Bottom; var near = sample.Dock == Dock.Left || sample.Dock == Dock.Top;
            var size = 15 * (glass ? chrome.DockButtonSize / 44 : chrome.SidebarButtonScale) * chrome.SidebarScale;
            var gap = glass ? 5.0 : 0; var thick = size + 11; var whole = row ? all.Width : all.Height;
            DrawBackground(all, sample);
            // Only a sidebar that is always there takes space from the page.
            var room = chrome.SidebarMode == SidebarDisplayMode.Visible ? thick + gap : 0;
            DrawPage(Inset(row ? new Rect(0, near ? room : 0, all.Width, all.Height - room) : new Rect(near ? room : 0, 0, all.Width - room, all.Height), 9));

            // Playnite's menu button and five others; the one after the menu button has the mouse.
            const int count = 6; var logo = chrome.SidebarLogoPosition; var fit = glass && chrome.DockFitButtons;
            var menu = logo == LogoPlacement.Center ? count / 2 : logo == LogoPlacement.AfterButtons || logo == LogoPlacement.End ? count - 1 : 0; var hovered = (menu + 1) % count;
            // At an edge it stands apart from the group; a bar as long as its buttons has no room for that.
            var apart = !fit && (logo == LogoPlacement.Start || logo == LogoPlacement.End);
            var sizes = Enumerable.Range(0, count).Select(at => size * (chrome.SidebarHoverEffect == ShelfHoverEffect.None ? 1 : at == hovered ? 1.45 : Math.Abs(at - hovered) == 1 ? 1.18 : 1)).ToArray();
            const double between = 5; var length = sizes.Sum() + between * (count - 1) - (apart ? sizes[menu] + between : 0); var margin = gap + 7;
            var before = margin + (apart && logo == LogoPlacement.Start ? sizes[menu] + 2 * between : 0); var after = margin + (apart && logo == LogoPlacement.End ? sizes[menu] + 2 * between : 0);
            var start = chrome.SidebarButtonsAlignment == ButtonsAlignment.Center ? (whole - length) / 2 : chrome.SidebarButtonsAlignment == ButtonsAlignment.End ? whole - length - after : before;
            var from = fit ? start - 7 : gap; var extent = fit ? length + 14 : whole - 2 * gap;
            var across = near ? gap : (row ? all.Height : all.Width) - thick - gap;
            var bar = row ? new Rect(from, across, extent, thick) : new Rect(across, from, thick, extent); SidebarArea = bar;

            d.PushOpacity(chrome.SidebarMode == SidebarDisplayMode.Hidden ? .3 : chrome.SidebarOpacity);
            var color = chrome.UseSidebarColor ? AdaptiveColors.Parse(chrome.SidebarColor, Colors.Black) : glass ? AdaptiveColors.Parse(PlayniteChromeSettings.GlassColor, Colors.Black) : Color.FromRgb(14, 18, 24);
            var opacity = chrome.UseSidebarColor ? chrome.SidebarColorOpacity : glass ? PlayniteChromeSettings.GlassOpacity : 1;
            var fill = Solid(color, opacity);
            if (chrome.SidebarFade)
            {
                var clear = Color.FromArgb(0, color.R, color.G, color.B);
                fill = new LinearGradientBrush(near ? color : clear, near ? clear : color, row ? 90 : 0) { Opacity = opacity };
            }
            var round = glass ? Math.Min(thick / 2, chrome.DockCornerRadius / 2.5) : 0;
            d.DrawRoundedRectangle(fill, glass ? new Pen(Solid(chrome.DockBorderColor, chrome.DockBorderOpacity), 1) : null, bar, round, round);
            var idle = Solid(chrome.UseSidebarIconColors ? chrome.SidebarIconColor : "#C9D1DC"); var glow = AdaptiveColors.Parse(chrome.SidebarGlowColor, Colors.White);
            for (var index = 0; index < count; ++index)
            {
                var button = sizes[index]; var along = start + button / 2;
                if (apart && index == menu) along = logo == LogoPlacement.Start ? margin + button / 2 : whole - margin - button / 2; else start += button + between;
                var center = row ? new Point(along, across + thick / 2) : new Point(across + thick / 2, along);
                if (chrome.SidebarIconGlow == IconGlowMode.Always || chrome.SidebarIconGlow == IconGlowMode.OnHover && index == hovered)
                    d.DrawEllipse(new RadialGradientBrush(glow, Color.FromArgb(0, glow.R, glow.G, glow.B)), null, center, button, button);
                var place = new Rect(center.X - button / 2, center.Y - button / 2, button, button);
                if (index != menu) { d.PushOpacity(index == hovered ? 1 : .7); Glyph(idle, place, index); d.Pop(); continue; }
                MenuButtonArea = place; d.DrawRoundedRectangle(glass ? Solid(chrome.DockHighlightColor, chrome.DockHighlightOpacity) : Solid(Colors.White, .16), null, Rect.Inflate(place, 3, 3), 4, 4);
                d.DrawRoundedRectangle(accent, null, place, 4, 4); Lines(accent is SolidColorBrush full && full.Color.R * .3 + full.Color.G * .59 + full.Color.B * .11 > 150 ? Brushes.Black : Brushes.White, Inset(place, place.Width * .24));
            }
            // The mouse at the edge that brings the sidebar in.
            if (chrome.SidebarMode == SidebarDisplayMode.AutoHide)
            {
                var hand = row ? new Point(all.Width * .8, near ? 3 : all.Height - 15) : new Point(near ? 3 : all.Width - 12, all.Height * .9);
                Shape(Brushes.White, hand, new Point(hand.X, hand.Y + 12), new Point(hand.X + 3, hand.Y + 9), new Point(hand.X + 9, hand.Y + 8));
            }
            d.Pop();
        }

        private void Lines(Brush brush, Rect r)
        {
            for (var line = 0; line < 3; ++line) d.DrawRoundedRectangle(brush, null, new Rect(r.X, r.Y + r.Height * (.05 + line * .37), r.Width, r.Height * .16), 1, 1);
        }

        // Simple stand-ins for Playnite's and the extensions' icons.
        private void Glyph(Brush brush, Rect r, int index)
        {
            var part = r.Width * .42;
            if (index % 3 == 0) foreach (var at in new[] { r.TopLeft, new Point(r.Right - part, r.Y), new Point(r.X, r.Bottom - part), new Point(r.Right - part, r.Bottom - part) }) d.DrawRoundedRectangle(brush, null, new Rect(at, new Size(part, part)), 1, 1);
            else if (index % 3 == 1) for (var bar = 0; bar < 3; ++bar) { var tall = r.Height * (.45 + bar * .25); d.DrawRoundedRectangle(brush, null, new Rect(r.X + r.Width * bar * .36, r.Bottom - tall, r.Width * .26, tall), 1, 1); }
            else d.DrawEllipse(null, new Pen(brush, r.Width * .16), new Point(r.X + r.Width / 2, r.Y + r.Height / 2), r.Width * .4, r.Height * .4);
        }
    }
}
