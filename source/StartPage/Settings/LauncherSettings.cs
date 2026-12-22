using System;
using LandingPage.Models;
using System.Collections.Generic;

namespace LandingPage.Settings
{

    public sealed class PageTabsSettings : ToolbarButtonSettings
    {
        protected override double MaxHeight => 200;
        protected override double MaxRadius => 100;
        protected override double MaxBorder => 12;
        protected override double MaxPaddingX => 80;
        protected override double MaxPaddingY => 60;
        protected override double MaxSpacing => 60;

        public PageTabsSettings()
        {
            FontSize = IconSize = 16;
            ButtonStyle = ToolbarButtonStyle.Filled;
            ButtonColor = "#B3141C29";
            HoverColor = "#FF344964";
            ActiveColor = "#FFF2F6FC";
            ButtonBorderColor = "#00000000";
            UseButtonTextColor = true;
            ButtonOpacity = 1;
            ButtonPaddingX = 12;
            ButtonCornerRadius = 7;
            ButtonBorderWidth = 2;
        }

        private bool vertical, bold, italic, stateColors = true;
        private int buttonWidth;
        private string hoverTextColor = "#FFFFFF", selectedTextColor = "#FF142035", focusColor = "#FF439BE8";
        public bool Vertical { get => vertical; set => SetValue(ref vertical, value); }
        public bool Bold { get => bold; set => SetValue(ref bold, value); }
        public bool Italic { get => italic; set => SetValue(ref italic, value); }
        public int ButtonWidth { get => buttonWidth; set => SetValue(ref buttonWidth, Math.Max(0, Math.Min(600, value))); }
        public bool UseStateTextColors { get => stateColors; set => SetValue(ref stateColors, value); }
        public string HoverTextColor { get => hoverTextColor; set => SetValue(ref hoverTextColor, value); }
        public string SelectedTextColor { get => selectedTextColor; set => SetValue(ref selectedTextColor, value); }
        public string FocusColor { get => focusColor; set => SetValue(ref focusColor, value); }
        public Dictionary<Guid, ToolbarEntry> Overrides { get; set; } = new Dictionary<Guid, ToolbarEntry>();

        internal ToolbarEntry EditButton(Guid id)
        {
            if (Overrides == null) Overrides = new Dictionary<Guid, ToolbarEntry>();
            Overrides.TryGetValue(id, out var saved);
            var entry = new ToolbarEntry { Label = saved?.Label, Color = saved?.Color ?? ButtonColor, UseColor = saved?.UseColor == true };
            entry.PropertyChanged += (sender, args) =>
            {
                if (entry.UseColor || !string.IsNullOrWhiteSpace(entry.Label))
                    Overrides[id] = new ToolbarEntry { Label = entry.Label, Color = entry.Color, UseColor = entry.UseColor };
                else Overrides.Remove(id);
                NotifyPropertyChanged(nameof(Overrides), null, null);
            };
            return entry;
        }

        // Accept profiles saved before tabs shared the toolbar button settings.
        public int TextSize { get => (int)FontSize; set => FontSize = value; }
        public string Background { get => ButtonColor; set => ButtonColor = value; }
        public string TextColor { get => ButtonTextColor; set => ButtonTextColor = value; }
        public string HoverBackground { get => HoverColor; set => HoverColor = value; }
        public string SelectedBackground { get => ActiveColor; set => ActiveColor = value; }
        public string BorderColor { get => ButtonBorderColor; set => ButtonBorderColor = value; }
        public int HorizontalPadding { get => (int)ButtonPaddingX; set => ButtonPaddingX = value; }
        public int VerticalPadding { get => (int)ButtonPaddingY; set => ButtonPaddingY = value; }
        public int BorderWidth { get => (int)ButtonBorderWidth; set => ButtonBorderWidth = value; }
        public int CornerRadius { get => (int)ButtonCornerRadius; set => ButtonCornerRadius = value; }
        public bool ShouldSerializeTextSize() => false;
        public bool ShouldSerializeBackground() => false;
        public bool ShouldSerializeTextColor() => false;
        public bool ShouldSerializeHoverBackground() => false;
        public bool ShouldSerializeSelectedBackground() => false;
        public bool ShouldSerializeBorderColor() => false;
        public bool ShouldSerializeHorizontalPadding() => false;
        public bool ShouldSerializeVerticalPadding() => false;
        public bool ShouldSerializeBorderWidth() => false;
        public bool ShouldSerializeCornerRadius() => false;
    }

}
