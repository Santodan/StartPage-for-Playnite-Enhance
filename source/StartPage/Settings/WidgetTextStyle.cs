using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LandingPage.Settings
{
    // Step 25.10 (owner request: the text options other widgets have): the look of one line of text in a widget. Off
    // (Custom false) keeps the widget's own look; on, it sets the size, bold, italic and (optionally) a color.
    public sealed class WidgetTextStyle : ObservableObjectExt
    {
        private bool custom, bold, italic, useColor;
        private double size;
        private string color = "#FFFFFFFF";
        public WidgetTextStyle() : this(14,false) { }
        public WidgetTextStyle(double size,bool bold) { this.size = size; this.bold = bold; }
        public bool Custom { get => custom; set => SetValue(ref custom,value); }
        public double Size { get => size; set => SetValue(ref size,double.IsNaN(value) || double.IsInfinity(value) ? 14 : Math.Max(6,Math.Min(120,value))); }
        public bool Bold { get => bold; set => SetValue(ref bold,value); }
        public bool Italic { get => italic; set => SetValue(ref italic,value); }
        public bool UseColor { get => useColor; set => SetValue(ref useColor,value); }
        public string Color { get => color; set { try { SetValue(ref color,((Color)ColorConverter.ConvertFromString(value)).ToString()); } catch (Exception) { } } }

        // Applies the style (when on) over what the widget set; a color only when asked, else the theme's text color.
        public void ApplyTo(TextBlock text,double size,FontWeight weight,FontFamily family)
        {
            if (text == null) return;
            if (family != null) text.FontFamily = family; else text.ClearValue(TextBlock.FontFamilyProperty);
            text.FontSize = Custom ? Size : size;
            text.FontWeight = Custom ? (Bold ? FontWeights.Bold : FontWeights.Normal) : weight;
            text.FontStyle = Custom && Italic ? FontStyles.Italic : FontStyles.Normal;
            if (Custom && UseColor) { try { text.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(Color)); return; } catch (Exception) { } }
            text.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");
        }

        // A font family name, or null for the theme's (empty or unknown names).
        public static FontFamily Family(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            try { return new FontFamily(name.Trim()); } catch (Exception) { return null; }
        }
    }
}
