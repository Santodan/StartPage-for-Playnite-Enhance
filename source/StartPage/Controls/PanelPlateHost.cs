using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

namespace LandingPage.Controls
{
    // Holds the plate of a panel (fill, frost and shadow, see PanelAppearanceFrame). Step 26.2 (every page switch waited about
    // 300 ms): the picture of the old page is drawn without the graphics card, where the soft shadows took most of the time.
    // For that picture the plate is drawn at half size and enlarged. It has no text, and the border line is not part of it.
    internal sealed class PanelPlateHost : Border
    {
        internal const double SmallBlur = 8, SmallScale = .5;
        private static readonly HashSet<PanelPlateHost> loaded = new HashSet<PanelPlateHost>();
        private readonly DrawingVisual standIn = new DrawingVisual();

        public PanelPlateHost()
        {
            AddVisualChild(standIn);
            Loaded += (s, e) => loaded.Add(this);
            Unloaded += (s, e) => loaded.Remove(this);
            IsVisibleChanged += (s, e) => UpdateCache();
        }

        // The plate kept as a bitmap, only while it is visible: the picture of the old page draws every cache in the window
        // again, also those of hidden pages (about 300 ms for each visited page), and the bitmaps use video memory.
        private CacheMode cache;
        internal CacheMode Cache { get => cache; set { cache = value; UpdateCache(); } }
        private void UpdateCache() => CacheMode = IsVisible ? cache : null;

        protected override int VisualChildrenCount => base.VisualChildrenCount + 1;
        protected override Visual GetVisualChild(int index) => index < base.VisualChildrenCount ? base.GetVisualChild(index) : standIn;

        // Replaces the plates with a soft shadow in this part of the page by small pictures. Call Restore on each afterwards.
        internal static List<PanelPlateHost> DrawSmall(Visual scene)
        {
            var drawn = new List<PanelPlateHost>();
            foreach (var host in loaded)
                try { if (host.IsVisible && host.IsDescendantOf(scene) && host.DrawSmall()) drawn.Add(host); }
                catch (Exception ex) { host.Restore(); LandingPageExtension.logger?.Debug(ex, "Unable to draw a panel small."); }
            return drawn;
        }

        private bool DrawSmall()
        {
            if (!(Child is Border plate) || !(plate.Effect is DropShadowEffect shadow) || shadow.Opacity <= 0 || shadow.BlurRadius < SmallBlur || plate.ActualWidth < 1 || plate.ActualHeight < 1) return false;
            var area = new Rect(0, 0, plate.ActualWidth, plate.ActualHeight);
            var room = Math.Ceiling(shadow.BlurRadius + Math.Abs(shadow.ShadowDepth)) + 2;
            area.Inflate(room, room);
            int width = (int)Math.Ceiling(area.Width * SmallScale), height = (int)Math.Ceiling(area.Height * SmallScale);
            area = new Rect(area.X, area.Y, width / SmallScale, height / SmallScale);
            var small = new DrawingVisual();
            using (var context = small.RenderOpen())
                context.DrawRectangle(new VisualBrush(plate) { ViewboxUnits = BrushMappingMode.Absolute, Viewbox = area, Stretch = Stretch.Fill }, null, new Rect(area.Size));
            var bitmap = new RenderTargetBitmap(width, height, 96 * SmallScale, 96 * SmallScale, PixelFormats.Pbgra32);
            bitmap.Render(small); bitmap.Freeze();
            using (var context = standIn.RenderOpen()) context.DrawImage(bitmap, area);
            plate.Opacity = 0;
            return true;
        }

        internal void Restore()
        {
            using (standIn.RenderOpen()) { }
            Child?.ClearValue(OpacityProperty);
        }
    }
}
