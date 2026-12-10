using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using LandingPage.Models;
using LandingPage.Settings;
using LandingPage.ViewModels.Layout;

namespace LandingPage.Views
{
    public partial class TextWidgetView : UserControl
    {
        public static readonly DependencyProperty SettingsProperty = DependencyProperty.Register(
            nameof(Settings), typeof(TextWidgetSettings), typeof(TextWidgetView), new PropertyMetadata(null, (s, e) => ((TextWidgetView)s).Attach(e.OldValue as TextWidgetSettings)));
        public TextWidgetSettings Settings
        {
            get => (TextWidgetSettings)GetValue(SettingsProperty);
            set => SetValue(SettingsProperty, value);
        }
        // Placeholders such as {time} refresh every minute while the widget is shown.
        private readonly DispatcherTimer refresh = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        private bool fitting;
        internal Func<DateTime> Now = () => DateTime.Now;
        public string DisplayText => WidgetText.Text;

        public TextWidgetView()
        {
            InitializeComponent();
            Settings = new TextWidgetSettings();
            SetBinding(SettingsProperty, new Binding("DataContext.GridNode.ViewProperties.TextSettings")
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(GridNodeView), 1),
                FallbackValue = Settings, TargetNullValue = Settings
            });
            refresh.Tick += (s, e) => UpdateText();
            Loaded += (s, e) => { Attach(null); Apply(); };
            Unloaded += (s, e) => { refresh.Stop(); if (Settings != null) Settings.PropertyChanged -= Changed; };
            SizeChanged += (s, e) => Fit();
            MouseLeftButtonUp += OpenLink;
        }

        private void Attach(TextWidgetSettings previous)
        {
            if (previous != null) previous.PropertyChanged -= Changed;
            if (Settings == null) return;
            Settings.PropertyChanged -= Changed;
            if (IsLoaded) Settings.PropertyChanged += Changed;
            Apply();
        }

        private void Changed(object sender, PropertyChangedEventArgs e) => Apply();

        internal void Apply()
        {
            var options = Settings; if (options == null || WidgetText == null) return;
            WidgetText.TextAlignment = options.Alignment;
            WidgetText.TextWrapping = options.Wrap ? TextWrapping.Wrap : TextWrapping.NoWrap;
            TextScroller.HorizontalScrollBarVisibility = options.Wrap || options.ShrinkToFit ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto;
            TextScroller.VerticalScrollBarVisibility = options.ShrinkToFit ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto;
            TextScroller.VerticalContentAlignment = options.VerticalAlignment;
            WidgetText.VerticalAlignment = options.VerticalAlignment;
            WidgetText.FontWeight = options.Bold ? FontWeights.Bold : FontWeights.Normal;
            WidgetText.FontStyle = options.Italic ? FontStyles.Italic : FontStyles.Normal;
            WidgetText.TextDecorations = options.Underline ? TextDecorations.Underline : null;
            var font = TextPlaceholders.Font(options.FontFamily);
            if (font != null) WidgetText.FontFamily = font; else WidgetText.ClearValue(TextBlock.FontFamilyProperty);
            if (options.UseCustomColor) WidgetText.Foreground = new BrushConverter().ConvertFromString(options.Color) as Brush;
            else WidgetText.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            WidgetText.Opacity = options.TextOpacity;
            WidgetText.Margin = new Thickness(options.Padding);
            if (options.LineHeight > 0) { WidgetText.LineHeight = options.LineHeight; WidgetText.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; }
            else { WidgetText.ClearValue(TextBlock.LineHeightProperty); WidgetText.ClearValue(TextBlock.LineStackingStrategyProperty); }
            WidgetText.Effect = TextPlaceholders.Shadow(options.ShadowEnabled, options.ShadowColor, options.ShadowBlur, options.ShadowDepth, options.ShadowOpacity);
            Cursor = string.IsNullOrEmpty(options.Link) ? null : Cursors.Hand;
            ToolTip = string.IsNullOrEmpty(options.Link) ? null : options.Link;
            UpdateText();
        }

        private void UpdateText()
        {
            var options = Settings; if (options == null) return;
            var text = options.UsePlaceholders ? TextPlaceholders.Expand(options.Text, Now()) : options.Text;
            WidgetText.Text = TextPlaceholders.ApplyCase(text, options.TextCase);
            if (options.UsePlaceholders && TextPlaceholders.HasTokens(options.Text) && IsLoaded) refresh.Start(); else refresh.Stop();
            Fit();
        }

        // Shrink long text to fit: lowers the font size (down to 8) until the text fits the panel.
        internal void Fit()
        {
            var options = Settings; if (options == null || WidgetText == null || fitting) return;
            fitting = true;
            try
            {
                WidgetText.FontSize = options.FontSize;
                if (!options.ShrinkToFit || ActualWidth <= 0 || ActualHeight <= 0) return;
                var width = Math.Max(1, ActualWidth - 2 * options.Padding); var height = Math.Max(1, ActualHeight - 2 * options.Padding);
                double low = 8, high = options.FontSize;
                if (Fits(high, width, height)) return;
                for (var step = 0; step < 12 && high - low > .5; step++) { var middle = (low + high) / 2; if (Fits(middle, width, height)) low = middle; else high = middle; }
                WidgetText.FontSize = low;
            }
            finally { fitting = false; }
        }

        private bool Fits(double size, double width, double height)
        {
            WidgetText.FontSize = size;
            WidgetText.Measure(new Size(Settings.Wrap ? width : double.PositiveInfinity, double.PositiveInfinity));
            var desired = WidgetText.DesiredSize;
            return desired.Height - 2 * Settings.Padding <= height + .5 && desired.Width - 2 * Settings.Padding <= width + .5;
        }

        private void OpenLink(object sender, MouseButtonEventArgs e)
        {
            var link = Settings?.Link; if (string.IsNullOrEmpty(link)) return;
            DependencyObject parent = this;
            while (parent != null && !(parent is GridNodeView)) parent = VisualTreeHelper.GetParent(parent);
            if ((parent as FrameworkElement)?.DataContext is GridNodeViewModel model && model.EditModeEnabled) return;
            try { Process.Start(new ProcessStartInfo(link) { UseShellExecute = true }); e.Handled = true; }
            catch (Exception ex) { LandingPageExtension.logger.Error(ex, "Unable to open text widget link."); }
        }
    }
}
