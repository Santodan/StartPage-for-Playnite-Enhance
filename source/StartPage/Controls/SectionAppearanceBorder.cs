using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using LandingPage.Models.Layout;
using LandingPage.Settings;

namespace LandingPage.Controls
{
    internal class SectionAppearanceBorder : Border
    {
        private readonly FeaturedSectionLayout layout;
        private readonly FeaturedGameSettings settings;
        private readonly FrameworkElement content;
        private readonly bool customLayout;
        private PanelAppearance observed;
        private bool subscribed;
        // Step 25.7: frosted glass under the section fill.
        private readonly FrostLayer frost;
        internal bool IsFrosted => frost.HasFrost;
        internal SectionAppearanceBorder(FeaturedSectionLayout layout, FeaturedGameSettings settings, FrameworkElement content, bool customLayout = false)
        {
            this.layout = layout; this.settings = settings; this.content = content; this.customLayout = customLayout; frost = new FrostLayer(this);
            Utils.PageLife.Watch(this,() => {
                if (!subscribed) { layout.PropertyChanged += ModelChanged; settings.PropertyChanged += ModelChanged; subscribed = true; }
                Rebind();
            },() => {
                if (subscribed) { layout.PropertyChanged -= ModelChanged; settings.PropertyChanged -= ModelChanged; subscribed = false; }
                if (observed != null) observed.PropertyChanged -= AppearanceChanged;
                frost.Stop();
            });
            Utils.PerformancePolicy.FollowEffects(this,Apply);
            Rebind();
        }
        private void ModelChanged(object sender, PropertyChangedEventArgs args)
        {
            if (args.PropertyName == nameof(FeaturedSectionLayout.OverrideAppearance) || args.PropertyName == nameof(FeaturedSectionLayout.Appearance)
                || args.PropertyName == nameof(FeaturedGameSettings.SectionAppearance)) Rebind();
        }
        private void Rebind()
        {
            if (observed != null) observed.PropertyChanged -= AppearanceChanged;
            observed = layout.OverrideAppearance ? layout.Appearance : settings.SectionAppearance;
            if (subscribed && observed != null) observed.PropertyChanged += AppearanceChanged;
            Apply();
        }
        private void AppearanceChanged(object sender, PropertyChangedEventArgs args) => Apply();
        private void Apply()
        {
            var enabled = observed?.Enabled == true;
            frost.Apply(enabled ? observed : null, enabled ? PanelAppearanceFrame.CreateBackground(observed) : Brushes.Transparent);
            BorderBrush = enabled ? PanelAppearanceFrame.CreateBorderBrush(observed) : Brushes.Transparent;
            BorderThickness = new Thickness(enabled ? observed.BorderWidth : 0);
            CornerRadius = new CornerRadius(enabled ? observed.CornerRadius : 0);
            Padding = new Thickness(enabled ? observed.Padding : 0);
            Margin = new Thickness(enabled && !customLayout ? observed.Margin : 0);
            Effect = enabled && observed.Shadow && Utils.PerformancePolicy.EffectsAllowed ? PanelAppearanceFrame.CreateShadow(observed) : null;
            // The section owns its chosen text/icon palette; outer widget colors must not overwrite it.
            WidgetPalette.SetPreserveTextColor(this,observed?.CustomizeText == true);
            PanelAppearanceFrame.ApplyAccent(this,observed);
            WidgetPalette.SetAppearance(content,observed);
        }
    }
}
