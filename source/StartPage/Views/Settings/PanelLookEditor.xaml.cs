using System.Windows;
using System.Windows.Controls;
using LandingPage.Models.Layout;

namespace LandingPage.Views.Settings
{
    // Step 25.17: the one editor of a PanelAppearance (DataContext), for a widget panel (the Appearance tab) and, with Section on,
    // for the sections of the Featured game and Game detail widgets (no title, font, hover or looping animation there).
    public partial class PanelLookEditor : UserControl
    {
        public static readonly DependencyProperty SectionProperty = DependencyProperty.Register(nameof(Section), typeof(bool), typeof(PanelLookEditor), new PropertyMetadata(false, (d, e) => ((PanelLookEditor)d).UpdateSection()));
        public bool Section { get => (bool)GetValue(SectionProperty); set => SetValue(SectionProperty, value); }
        // An option of the widget itself that belongs with these (the space around the text of Text and Notes widgets).
        public static readonly DependencyProperty SpacingOptionsProperty = DependencyProperty.Register(nameof(SpacingOptions), typeof(object), typeof(PanelLookEditor), new PropertyMetadata(null));
        public object SpacingOptions { get => GetValue(SpacingOptionsProperty); set => SetValue(SpacingOptionsProperty, value); }

        public PanelLookEditor()
        {
            InitializeComponent();
            foreach (var preset in PanelAppearance.PresetNames)
            {
                var button = new Button { Content = preset, Tag = preset, Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(0, 0, 6, 6) };
                button.Click += Preset_Click; AppearancePresets.Children.Add(button);
            }
            UpdateSection();
        }

        private void UpdateSection()
        {
            var panel = Section ? Visibility.Collapsed : Visibility.Visible;
            foreach (var part in new FrameworkElement[] { FontOptions, HoverOptions, AnimationOptions }) part.Visibility = panel;
            foreach (var tab in AppearanceTabs.Tabs) if (ReferenceEquals(tab.Tag, TitleSection)) tab.Visibility = panel;
            TitleSection.IsEnabled = !Section;
            if (Section && AppearanceTabs.CurrentPage == TitleSection.Header) AppearanceTabs.ShowPage("Colors");
            UseCustomBox.Content = Section ? "Custom section panel (background, border and effects)" : "Custom panel (background, border, title style and effects)";
            OuterSpacingSlider.Label = Section ? "Outer spacing (automatic layout)" : "Outer spacing";
            ResetButton.Content = Section ? "Reset section appearance" : "Reset appearance";
        }

        private void Preset_Click(object sender, RoutedEventArgs e) => (DataContext as PanelAppearance)?.ApplyPreset((string)((Button)sender).Tag);
        private void Reset_Click(object sender, RoutedEventArgs e) => (DataContext as PanelAppearance)?.Reset();
    }
}
