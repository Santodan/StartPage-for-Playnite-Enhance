using System;

namespace LandingPage.Models.Layout
{
    public enum LayerShade { Even, Bottom, Top, Left, Right, Edges }

    // Look of a layered group: how its background is toned down and how the widgets on top are placed over it.
    // The defaults change nothing, so layouts saved before these options look the same.
    public class LayerLook : ObservableObjectExt
    {
        private double shade;
        // Strength of the color drawn between the background and the widgets on top (0 = off).
        public double Shade { get => shade; set => SetValue(ref shade, Clamp(value, 1)); }
        private string shadeColor = "#000000";
        public string ShadeColor { get => shadeColor; set => SetValue(ref shadeColor, string.IsNullOrWhiteSpace(value) ? "#000000" : value); }
        private LayerShade shadeFrom = LayerShade.Even;
        // Even covers everything; a side fades out towards the opposite one; Edges keeps the middle clear.
        public LayerShade ShadeFrom { get => shadeFrom; set => SetValue(ref shadeFrom, value); }
        private double blur;
        public double Blur { get => blur; set => SetValue(ref blur, Clamp(value, 60)); }
        private double cornerRadius;
        public double CornerRadius { get => cornerRadius; set => SetValue(ref cornerRadius, Clamp(value, 100)); }
        private double topMargin;
        // Space between the edges of the area and the widgets on top.
        public double TopMargin { get => topMargin; set => SetValue(ref topMargin, Clamp(value, 200)); }
        private bool showTopOnHover;
        public bool ShowTopOnHover { get => showTopOnHover; set => SetValue(ref showTopOnHover, value); }

        internal bool IsDefault => HistoryKey() == new LayerLook().HistoryKey();
        internal string HistoryKey() => string.Join("|", shade, shadeColor, shadeFrom, blur, cornerRadius, topMargin, showTopOnHover);
        private static double Clamp(double value, double maximum) => double.IsNaN(value) ? 0 : Math.Max(0, Math.Min(maximum, value));
    }
}
