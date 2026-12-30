using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using LandingPage.Settings;

namespace LandingPage.Controls
{
    // Step 25.7 (owner request: customize the toolbar buttons): toolbar buttons drawn in a chosen style instead of the theme's:
    // Flat (transparent until hovered), Filled, Outlined or Pill, with colors (per button too), hover and pressed-in colors,
    // text/icon color, corner radius, border, padding, height and a hover effect. Theme keeps Playnite's own buttons.
    public static class ToolbarButtonLook
    {
        internal static Color Parse(string value, Color fallback) { try { return (Color)ColorConverter.ConvertFromString(value ?? string.Empty); } catch (Exception) { return fallback; } }
        private static Brush Solid(Color color, double opacity = 1) { var brush = new SolidColorBrush(color) { Opacity = Math.Max(0, Math.Min(1, opacity)) }; brush.Freeze(); return brush; }

        public static void Apply(ButtonBase button, ToolbarEntry entry, ToolbarButtonSettings settings)
        {
            if (button == null || settings == null) return;
            button.Padding = new Thickness(settings.ButtonPaddingX, settings.ButtonPaddingY, settings.ButtonPaddingX, settings.ButtonPaddingY);
            if (settings.ButtonHeight > 0) button.Height = settings.ButtonHeight;
            if (settings.UseButtonTextColor)
            {
                // Labels inherit the foreground; icons and glyphs look up TextBrush, so both follow the chosen color.
                var text = Solid(Parse(settings.ButtonTextColor, Colors.White));
                button.Foreground = text; button.Resources["TextBrush"] = text;
            }
            if (settings.ButtonStyle != ToolbarButtonStyle.Theme)
            {
                var color = entry != null && entry.UseColor ? Parse(entry.Color, Colors.SteelBlue) : Parse(settings.ButtonColor, Colors.DimGray);
                var filled = settings.ButtonStyle == ToolbarButtonStyle.Filled || settings.ButtonStyle == ToolbarButtonStyle.Pill || (entry?.UseColor == true && settings.ButtonStyle != ToolbarButtonStyle.Outlined);
                button.Background = filled ? Solid(color, settings.ButtonOpacity) : Brushes.Transparent;
                button.BorderBrush = settings.ButtonStyle == ToolbarButtonStyle.Outlined ? (entry?.UseColor == true ? Solid(color) : Solid(Parse(settings.ButtonBorderColor, Colors.Gray))) : Brushes.Transparent;
                button.BorderThickness = new Thickness(settings.ButtonStyle == ToolbarButtonStyle.Outlined ? Math.Max(1, settings.ButtonBorderWidth) : 0);
                var radius = settings.ButtonStyle == ToolbarButtonStyle.Pill ? 999 : settings.ButtonCornerRadius;
                button.Template = Template(button is ToggleButton, radius, Solid(Parse(settings.HoverColor, Colors.Gray), Math.Max(.35, settings.ButtonOpacity)), Solid(Parse(settings.ActiveColor, Colors.SteelBlue), Math.Max(.5, settings.ButtonOpacity)));
                if (!settings.UseButtonTextColor && button.ReadLocalValue(Control.ForegroundProperty) == DependencyProperty.UnsetValue) button.SetResourceReference(Control.ForegroundProperty, "TextBrush");
            }
            AttachHover(button, settings);
        }

        // Border + content with hover, pressed and (for toggles) checked states.
        private static ControlTemplate Template(bool toggle, double radius, Brush hover, Brush active)
        {
            var template = new ControlTemplate(toggle ? typeof(ToggleButton) : typeof(Button));
            var chrome = new FrameworkElementFactory(typeof(Border), "Chrome");
            chrome.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
            chrome.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            chrome.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
            chrome.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
            chrome.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
            chrome.SetValue(FrameworkElement.SnapsToDevicePixelsProperty, true);
            var content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            chrome.AppendChild(content);
            template.VisualTree = chrome;
            var over = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true }; over.Setters.Add(new Setter(Border.BackgroundProperty, hover, "Chrome")); template.Triggers.Add(over);
            if (toggle) { var on = new Trigger { Property = ToggleButton.IsCheckedProperty, Value = true }; on.Setters.Add(new Setter(Border.BackgroundProperty, active, "Chrome")); template.Triggers.Add(on); }
            var pressed = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true }; pressed.Setters.Add(new Setter(UIElement.OpacityProperty, .8, "Chrome")); template.Triggers.Add(pressed);
            var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false }; disabled.Setters.Add(new Setter(UIElement.OpacityProperty, .45, "Chrome")); template.Triggers.Add(disabled);
            return template;
        }

        private static void AttachHover(ButtonBase button, ToolbarButtonSettings settings)
        {
            if (settings.ButtonHover == ToolbarButtonHover.None) return;
            var scale = new ScaleTransform(1, 1); var move = new TranslateTransform();
            var group = new TransformGroup(); group.Children.Add(scale); group.Children.Add(move);
            button.RenderTransformOrigin = new Point(.5, .5); button.RenderTransform = group;
            DropShadowEffect glow = null;
            if (settings.ButtonHover == ToolbarButtonHover.Glow) { glow = new DropShadowEffect { Color = Parse(settings.ActiveColor, Colors.SteelBlue), ShadowDepth = 0, BlurRadius = 14, Opacity = 0 }; }
            var hover = settings.ButtonHover;
            void Animate(bool on)
            {
                var duration = new Duration(TimeSpan.FromMilliseconds(140)); var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                if (hover == ToolbarButtonHover.Grow) { scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(on ? 1.08 : 1, duration) { EasingFunction = ease }); scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(on ? 1.08 : 1, duration) { EasingFunction = ease }); }
                else if (hover == ToolbarButtonHover.Lift) move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(on ? -3 : 0, duration) { EasingFunction = ease });
                else if (glow != null)
                {
                    // Step 26.2: WPF draws an effect in every frame, also an invisible one, so the glow is only there while it shows.
                    var fade = new DoubleAnimation(on ? .8 : 0, duration);
                    if (on) button.Effect = glow;
                    else fade.Completed += (s, e) => { if (!button.IsMouseOver && ReferenceEquals(button.Effect, glow)) button.ClearValue(UIElement.EffectProperty); };
                    glow.BeginAnimation(DropShadowEffect.OpacityProperty, fade);
                }
            }
            button.MouseEnter += (s, e) => Animate(true);
            button.MouseLeave += (s, e) => Animate(false);
        }
    }
}
