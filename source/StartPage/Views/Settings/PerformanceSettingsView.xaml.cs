using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using LandingPage.Settings;
using LandingPage.Utils;

namespace LandingPage.Views.Settings
{
    // Step 26.1: extension settings > Performance.
    public partial class PerformanceSettingsView : UserControl
    {
        private PerformanceSettings observed;

        public PerformanceSettingsView()
        {
            InitializeComponent();
            DataContextChanged += (sender,args) => Observe(IsLoaded);
            Loaded += (sender,args) => { PerformancePolicy.Changed -= PolicyChanged; PerformancePolicy.Changed += PolicyChanged; Observe(true); };
            Unloaded += (sender,args) => { PerformancePolicy.Changed -= PolicyChanged; Observe(false); };
        }

        private void Observe(bool on)
        {
            if (observed != null) observed.PropertyChanged -= OptionsChanged;
            observed = on ? DataContext as PerformanceSettings : null;
            if (observed != null) observed.PropertyChanged += OptionsChanged;
            Refresh();
        }
        private void OptionsChanged(object sender,PropertyChangedEventArgs e) => Refresh();
        private void PolicyChanged(object sender,EventArgs e) => Refresh();

        private void Refresh()
        {
            if (!(DataContext is PerformanceSettings options)) return;
            // The values of a preset are shown, but only Custom can be changed.
            AlwaysOptions.IsEnabled = SituationOptions.IsEnabled = options.IsCustom;
            CustomizeButton.Visibility = options.IsCustom ? Visibility.Collapsed : Visibility.Visible;
            PresetText.Text = Explain(options.Preset); StatusText.Text = "Right now: " + PerformancePolicy.Describe();
        }

        private static string Explain(PerformancePreset preset)
        {
            switch (preset)
            {
                case PerformancePreset.UltraLight: return "For slow PCs and laptops on battery: GIFs and videos stand still, nothing is animated and pages switch at once. A trailer plays when you press its play button. Blur, frost and shadows are hidden and widgets update less often. Pages are built again on every visit, which saves memory.";
                case PerformancePreset.Balanced: return "Everything works while you use Playnite: videos play while it is in front, GIFs use fewer pictures per second and page transitions stay short. StartPage rests while Playnite is minimized or a game runs, and holds back on battery and in the background. Blur, frost and shadows are hidden while a game runs.";
                case PerformancePreset.Custom: return "Your own values, set below.";
                default: return "Everything plays as each widget and background is set, with no extra limits.";
            }
        }

        private void Customize_Click(object sender,RoutedEventArgs e) => (DataContext as PerformanceSettings)?.Customize();
    }
}
