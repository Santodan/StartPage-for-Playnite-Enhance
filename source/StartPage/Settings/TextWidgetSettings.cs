using System;
using System.Windows;
using System.Windows.Media;

namespace LandingPage.Settings
{
    public class TextWidgetSettings : ObservableObjectExt
    {
        private string text = "Your text";
        public string Text { get => text; set => SetValue(ref text, value ?? string.Empty); }
        private double fontSize = 24;
        public double FontSize { get => fontSize; set => SetValue(ref fontSize,
            double.IsNaN(value) || double.IsInfinity(value) ? 24 : Math.Max(8, Math.Min(200, value))); }
        private bool bold;
        public bool Bold { get => bold; set => SetValue(ref bold, value); }
        private bool italic;
        public bool Italic { get => italic; set => SetValue(ref italic, value); }
        private bool wrap = true;
        public bool Wrap { get => wrap; set => SetValue(ref wrap, value); }
        private TextAlignment alignment = TextAlignment.Left;
        public TextAlignment Alignment { get => alignment; set => SetValue(ref alignment, value); }
        private VerticalAlignment verticalAlignment = VerticalAlignment.Top;
        public VerticalAlignment VerticalAlignment { get => verticalAlignment; set => SetValue(ref verticalAlignment, value); }
        // Step 25.17: only read from older layouts; the text color is in Appearance now (ViewProperties.MoveTextLook).
        public bool ShouldSerializeUseCustomColor() => UseCustomColor;
        public bool ShouldSerializeColor() => UseCustomColor;
        private bool useCustomColor;
        public bool UseCustomColor { get => useCustomColor; set => SetValue(ref useCustomColor, value); }
        private string color = "#FFFFFF";
        public string Color
        {
            get => color;
            set
            {
                try { ColorConverter.ConvertFromString(value ?? string.Empty); }
                catch (Exception) { throw new ArgumentException("Enter a valid color."); }
                SetValue(ref color, value);
            }
        }
        // Step 25.6: font, case, spacing, fit, shadow, live placeholders and an optional link. Old layouts load with
        // the earlier look (theme font, as typed, no shadow, placeholders off so braces in old notes are kept).
        // Step 25.17: only read from older layouts; the font is in Appearance now (ViewProperties.MoveTextLook).
        public bool ShouldSerializeFontFamily() => FontFamily.Length > 0;
        private string fontFamily = string.Empty;
        public string FontFamily { get => fontFamily; set => SetValue(ref fontFamily, (value ?? string.Empty).Trim()); }
        private LandingPage.Models.TextCase textCase;
        public LandingPage.Models.TextCase TextCase { get => textCase; set => SetValue(ref textCase, value); }
        private bool underline;
        public bool Underline { get => underline; set => SetValue(ref underline, value); }
        private double lineHeight;
        public double LineHeight { get => lineHeight; set => SetValue(ref lineHeight, Limit(value, 0, 0, 400)); }
        private double padding;
        public double Padding { get => padding; set => SetValue(ref padding, Limit(value, 0, 0, 200)); }
        private double textOpacity = 1;
        public double TextOpacity { get => textOpacity; set => SetValue(ref textOpacity, Limit(value, 1, 0, 1)); }
        private bool shrinkToFit;
        public bool ShrinkToFit { get => shrinkToFit; set => SetValue(ref shrinkToFit, value); }
        private bool usePlaceholders;
        public bool UsePlaceholders { get => usePlaceholders; set => SetValue(ref usePlaceholders, value); }
        private bool shadowEnabled;
        public bool ShadowEnabled { get => shadowEnabled; set => SetValue(ref shadowEnabled, value); }
        private string shadowColor = "#000000";
        public string ShadowColor { get => shadowColor; set { Validate(value); SetValue(ref shadowColor, value); } }
        private double shadowBlur = 6, shadowDepth = 2, shadowOpacity = .6;
        public double ShadowBlur { get => shadowBlur; set => SetValue(ref shadowBlur, Limit(value, 6, 0, 60)); }
        public double ShadowDepth { get => shadowDepth; set => SetValue(ref shadowDepth, Limit(value, 2, 0, 40)); }
        public double ShadowOpacity { get => shadowOpacity; set => SetValue(ref shadowOpacity, Limit(value, .6, 0, 1)); }
        private string link = string.Empty;
        public string Link
        {
            get => link;
            set
            {
                var candidate = (value ?? string.Empty).Trim();
                if (candidate.Length > 0 && (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri)
                    || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)))
                    throw new ArgumentException("Enter a website address starting with https:// or http://.");
                SetValue(ref link, candidate);
            }
        }
        private static double Limit(double value, double fallback, double min, double max) => double.IsNaN(value) || double.IsInfinity(value) ? fallback : Math.Max(min, Math.Min(max, value));
        private static void Validate(string value)
        {
            try { ColorConverter.ConvertFromString(value ?? string.Empty); }
            catch (Exception) { throw new ArgumentException("Enter a valid color."); }
        }
    }
}
