using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using LandingPage.Models;

namespace LandingPage.Views.Settings
{
    public partial class ProgressLookEditor : UserControl
    {
        /// <summary>Text presets as "label|template" pairs; the buttons fill the Text box.</summary>
        public static readonly DependencyProperty PresetsProperty = DependencyProperty.Register(nameof(Presets), typeof(string[]), typeof(ProgressLookEditor), new PropertyMetadata(null, (d, e) => ((ProgressLookEditor)d).BuildPresets()));
        public string[] Presets { get => (string[])GetValue(PresetsProperty); set => SetValue(PresetsProperty, value); }
        public static readonly DependencyProperty PlaceholdersProperty = DependencyProperty.Register(nameof(Placeholders), typeof(string), typeof(ProgressLookEditor), new PropertyMetadata(null, (d, e) => ((ProgressLookEditor)d).UpdateHint()));
        /// <summary>Hint about the placeholders this place supports.</summary>
        public string Placeholders { get => (string)GetValue(PlaceholdersProperty); set => SetValue(PlaceholdersProperty, value); }
        // Step 25.5: Left side / Right side bar positions only where a whole card has sides (achievement cards).
        public static readonly DependencyProperty AllowSideBarsProperty = DependencyProperty.Register(nameof(AllowSideBars), typeof(bool), typeof(ProgressLookEditor), new PropertyMetadata(false, (d, e) => ((ProgressLookEditor)d).UpdateBarPositions()));
        public bool AllowSideBars { get => (bool)GetValue(AllowSideBarsProperty); set => SetValue(AllowSideBarsProperty, value); }
        public static readonly ShelfAchievementBarPosition[] BarPositions = { ShelfAchievementBarPosition.BelowText, ShelfAchievementBarPosition.AboveText, ShelfAchievementBarPosition.BesideText };
        public static readonly ShelfAchievementBarPosition[] CardBarPositions = { ShelfAchievementBarPosition.BelowText, ShelfAchievementBarPosition.AboveText, ShelfAchievementBarPosition.BesideText,
            ShelfAchievementBarPosition.LeftSide, ShelfAchievementBarPosition.RightSide };
        private void UpdateBarPositions()
        {
            if (BarPositionBox != null) BarPositionBox.ItemsSource = AllowSideBars ? CardBarPositions : BarPositions;
            if (SideOptions != null) SideOptions.Visibility = AllowSideBars ? Visibility.Visible : Visibility.Collapsed;
        }
        /// <summary>Creates the default look for Reset; null = a new object of the edited type.</summary>
        public Func<object> Defaults { get; set; }

        public static readonly string[] AchievementPresets = { "Achievements: 12/40 (30%)|Achievements: {unlocked}/{total} ({percent}%)", "12/40|{unlocked}/{total}", "30%|{percent}%", "12/40 \u00B7 30%|{unlocked}/{total} \u00B7 {percent}%", "28 left|{remaining} left", "12 of 40 unlocked|{unlocked} of {total} unlocked" };
        public static readonly string[] GoalPresets = { "6.5 h of 10 h (65%)|{value} of {goal} ({percent}%)", "65%|{percent}%", "6.5 h / 10 h|{value} / {goal}", "3.5 h to go|{remaining} to go", "Goal: 10 h|Goal: {goal}" };
        public const string AchievementPlaceholders = "Use {unlocked}, {total}, {percent} and {remaining} anywhere in the text, for example \"Completed! ({total})\".";
        public const string GoalPlaceholders = "Use {value}, {goal}, {percent} and {remaining} anywhere in the text. Playtime uses the widget's playtime format.";

        public ProgressLookEditor()
        {
            InitializeComponent();
            // Readable names ("Bar only", "Below the text") instead of the enum names.
            foreach (var box in new[] { StyleBox, BarTypeBox, BarPositionBox, FillBox, AnimationBox, RingFillBox, RingAnimationBox, SideArrangementBox, SideAlignmentBox }) box.ItemTemplate = Converters.EnumDisplayConverter.Template;
            // Step 25.5: the graphic (bar, ring, gauge, stars and their combinations) and the bar type are separate dropdowns.
            StyleBox.ItemsSource = ProgressStyles.Graphics;
            UpdateBarPositions();
            if (Presets == null) Presets = AchievementPresets; else BuildPresets();
            DataContextChanged += (s, e) => { Watch(e.OldValue, e.NewValue); UpdateForTarget(); };
            Loaded += (s, e) => Watch(null, DataContext); Unloaded += (s, e) => Watch(DataContext, null);
            UpdateHint(); UpdateForTarget(); UpdateSections(); ShowPage(LastPage);
        }

        private void UpdateForTarget()
        {
            // Only a stand-alone look has its own Windows animation option; shelves and game widgets have theirs elsewhere.
            WindowsAnimationsBox.Visibility = DataContext is ProgressLook ? Visibility.Visible : Visibility.Collapsed;
            AnimationHint.Text = DataContext is ProgressLook ? "Pulse and shimmer keep redrawing while shown, which costs a little CPU."
                : "Pulse and shimmer keep redrawing while shown, which costs a little CPU. Animations follow the widget's own animation option.";
            RingSizeSlider.Maximum = DataContext is ShelveProperties ? 96 : DataContext is ProgressLook ? 200 : 120;
        }

        private void UpdateHint() { if (PlaceholderHint != null) PlaceholderHint.Text = Placeholders ?? AchievementPlaceholders; }

        private void BuildPresets()
        {
            var panel = PresetButtons; if (Presets == null || panel == null) return;
            panel.Children.Clear();
            foreach (var preset in Presets)
            {
                var parts = (preset ?? string.Empty).Split(new[] { '|' }, 2);
                if (parts.Length < 2) continue;
                var button = new Button { Content = parts[0], Tag = parts[1], Margin = new Thickness(0, 0, 4, 4), Padding = new Thickness(6, 2, 6, 2) };
                button.Click += (s, e) => { if (DataContext != null) DataContext.GetType().GetProperty(nameof(IProgressLook.AchievementTextTemplate))?.SetValue(DataContext, (string)((Button)s).Tag); };
                panel.Children.Add(button);
            }
        }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            var target = DataContext; if (target == null) return;
            if (target is ShelveProperties shelf) { shelf.ResetAchievementLook(); return; }
            object fresh = null;
            try { fresh = Defaults?.Invoke() ?? Activator.CreateInstance(target.GetType()); } catch { }
            if (fresh == null) return;
            var look = new ProgressLook(); look.CopyFrom(fresh); look.CopyTo(target);
        }
    }
}
