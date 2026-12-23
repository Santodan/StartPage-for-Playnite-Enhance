using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using LandingPage.Models;

namespace LandingPage.Views.Settings
{
    public partial class ProgressLookEditor : UserControl, Controls.ISearchableSettingsPages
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
        // Step 25.10 (owner review: "why would the music progress have trophy and text options"): a progress that is not an
        // achievement count (a song, playtime against HowLongToBeat, Wrapped's top games) has no text, trophy, bar position
        // or hide rules here: only graphics without text, the bar and the ring. AllowComplete false also drops the
        // completed color (a song is never "completed").
        public static readonly DependencyProperty PlainProgressProperty = DependencyProperty.Register(nameof(PlainProgress), typeof(bool), typeof(ProgressLookEditor), new PropertyMetadata(false, (d, e) => ((ProgressLookEditor)d).UpdatePlain()));
        public bool PlainProgress { get => (bool)GetValue(PlainProgressProperty); set => SetValue(PlainProgressProperty, value); }
        public static readonly DependencyProperty AllowCompleteProperty = DependencyProperty.Register(nameof(AllowComplete), typeof(bool), typeof(ProgressLookEditor), new PropertyMetadata(true, (d, e) => ((ProgressLookEditor)d).UpdatePlain()));
        public bool AllowComplete { get => (bool)GetValue(AllowCompleteProperty); set => SetValue(AllowCompleteProperty, value); }
        public static readonly ShelfAchievementStyle[] PlainGraphics = { ShelfAchievementStyle.BarOnly, ShelfAchievementStyle.Ring, ShelfAchievementStyle.RingAndBar, ShelfAchievementStyle.Gauge,
            ShelfAchievementStyle.GaugeAndBar, ShelfAchievementStyle.Stars, ShelfAchievementStyle.StarsAndBar };
        private void UpdatePlain()
        {
            if (StyleBox == null) return;
            var plain = PlainProgress;
            StyleBox.ItemsSource = plain ? PlainGraphics : ProgressStyles.Graphics;
            var hidden = plain ? Visibility.Collapsed : Visibility.Visible;
            TextTab.Visibility = hidden; TextTab.IsEnabled = !plain;
            if (BarPositionBox.Parent is FrameworkElement position) position.Visibility = hidden;
            if (BarGapSlider != null) BarGapSlider.Visibility = hidden;
            TrophyOptions.Visibility = hidden;
            CompleteOptions.Visibility = plain && !AllowComplete ? Visibility.Collapsed : Visibility.Visible;
            if (plain && CurrentPage == "TextPage") ShowPage("GraphicPage");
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
            UpdateHint(); UpdateForTarget(); UpdateSections(); ShowPage(LastPage); UpdatePlain();
        }

        private void UpdateForTarget()
        {
            // Only a stand-alone look has its own Windows animation option; shelves and game widgets have theirs elsewhere.
            WindowsAnimationsBox.Visibility = DataContext is ProgressLook ? Visibility.Visible : Visibility.Collapsed;
            AnimationHint.Text = DataContext is ProgressLook ? "Pulse and shimmer keep redrawing while shown, which costs a little CPU."
                : "Pulse and shimmer keep redrawing while shown, which costs a little CPU. Animations follow the widget's own animation option.";
            RingSizeSlider.Maximum = DataContext is ShelveProperties ? 96 : DataContext is ProgressLook ? 200 : 120;
        }

        // Step 25.5: the Bar and Ring sections (and the segment options) show only when the chosen graphic and bar type use them.
        private void Watch(object oldLook, object newLook)
        {
            if (oldLook is System.ComponentModel.INotifyPropertyChanged oldNotify) oldNotify.PropertyChanged -= LookChanged;
            if (newLook is System.ComponentModel.INotifyPropertyChanged newNotify) { newNotify.PropertyChanged -= LookChanged; newNotify.PropertyChanged += LookChanged; }
            UpdateSections();
            if (CurrentPage != LastPage) ShowPage(LastPage);
        }
        private void LookChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(IProgressLook.AchievementStyle) || e.PropertyName == nameof(IProgressLook.AchievementBarType) || string.IsNullOrEmpty(e.PropertyName))
            { if (Dispatcher.CheckAccess()) UpdateSections(); else Dispatcher.BeginInvoke(new Action(UpdateSections)); }
        }
        internal void UpdateSections()
        {
            if (BarSection == null) return;
            var look = DataContext as IProgressLook;
            var style = look?.AchievementStyle ?? ShelfAchievementStyle.TextAndBar; var barType = look?.AchievementBarType ?? ProgressBarType.Solid;
            if (ProgressStyles.SplitLegacy(ref style, out var legacy)) barType = legacy;
            var bar = ProgressStyles.HasBar(style); var ring = ProgressStyles.HasRing(style);
            // The Bar and Ring sub-tabs stay in place and are greyed out (never hidden) when the graphic does not draw them.
            BarSection.Visibility = bar ? Visibility.Visible : Visibility.Collapsed;
            RingSection.Visibility = ring ? Visibility.Visible : Visibility.Collapsed;
            BarTab.IsEnabled = bar; RingTab.IsEnabled = ring;
            ToolTipService.SetShowOnDisabled(BarTab, true); ToolTipService.SetShowOnDisabled(RingTab, true);
            BarTab.ToolTip = bar ? "Size, segments, colors, fill effect and animation of the bar" : "The chosen graphic has no bar. Pick Text and bar, Bar only, Ring and bar, Gauge and bar or Stars and bar on the Graphic tab.";
            RingTab.ToolTip = ring ? "Size, colors, fill effect and animation of the ring, gauge or stars" : "The chosen graphic has no ring, gauge or stars. Pick one on the Graphic tab.";
            UsesHint.Text = bar && ring ? "This graphic draws a bar and a ring, gauge or stars: their options are on the Bar and Ring, gauge, stars tabs."
                : bar ? "This graphic draws a bar: its options are on the Bar tab." : ring ? "This graphic draws a ring, gauge or stars: their options are on the Ring, gauge, stars tab."
                : "This graphic draws only the text: its options are on the Text tab.";
            if ((CurrentPage == "BarPage" && !bar) || (CurrentPage == "RingPage" && !ring)) ShowPage("GraphicPage");
            SegmentOptions.Visibility = barType == ProgressBarType.Segments || barType == ProgressBarType.Dots || barType == ProgressBarType.Blocks ? Visibility.Visible : Visibility.Collapsed;
            CopyBarToRingButton.Visibility = CopyRingToBarButton.Visibility = bar && ring ? Visibility.Visible : Visibility.Collapsed;
        }
        // Step 25.5: sub-tabs; the editor reopens on the sub-tab used last.
        internal static string LastPage = "GraphicPage";
        public string CurrentPage { get; private set; }
        System.Collections.Generic.IEnumerable<FrameworkElement> Controls.ISearchableSettingsPages.SearchPages => Pages.Children.OfType<FrameworkElement>();
        public void ShowPage(string page)
        {
            if (Pages == null) return;
            var tab = SubTabs.Children.OfType<RadioButton>().FirstOrDefault(item => (string)item.Tag == page);
            var fallback = tab == null || !tab.IsEnabled;
            if (fallback) { page = "GraphicPage"; tab = GraphicTab; }
            CurrentPage = page; if (!fallback) LastPage = page;
            foreach (FrameworkElement item in Pages.Children) item.Visibility = (item.Tag as string) == page ? Visibility.Visible : Visibility.Collapsed;
            if (tab.IsChecked != true) tab.IsChecked = true;
        }
        private void SubTab_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton tab && tab.Tag is string page && page != CurrentPage && Pages != null) ShowPage(page);
        }
        private void CopyBarToRing_Click(object sender, RoutedEventArgs e) => ProgressStyles.CopyBarToRing(DataContext);
        private void CopyRingToBar_Click(object sender, RoutedEventArgs e) => ProgressStyles.CopyRingToBar(DataContext);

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
