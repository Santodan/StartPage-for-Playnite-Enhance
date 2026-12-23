using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LandingPage.Controls
{
    // Step 25.17: in a widget editor, where a font, color or padding used to be: opens the Appearance tab, the one place for them.
    public sealed class AppearanceLink : Button
    {
        // The page of the Appearance tab: Colors, Frame, Title or Effects.
        public string Page { get; set; } = "Colors";
        public AppearanceLink()
        {
            Content = "Font and text color..."; ToolTip = "These are in the Appearance tab, for every widget";
            HorizontalAlignment = HorizontalAlignment.Left; Padding = new Thickness(10,4,10,4); Margin = new Thickness(0,8,0,4);
            SetResourceReference(StyleProperty,typeof(Button));
        }
        protected override void OnClick()
        {
            base.OnClick();
            DependencyObject parent = this;
            while (parent != null && !(parent is Views.PanelAppearanceView)) parent = VisualTreeHelper.GetParent(parent);
            (parent as Views.PanelAppearanceView)?.ShowAppearance(Page);
        }
    }
}
