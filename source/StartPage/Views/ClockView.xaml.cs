using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using LandingPage.Models;
using LandingPage.Settings;

namespace LandingPage.Views
{
    public partial class ClockView : UserControl
    {
        public Clock Clock { get; } = new Clock(false);
        public static readonly DependencyProperty SettingsProperty = DependencyProperty.Register(
            nameof(Settings), typeof(ClockSettings), typeof(ClockView),
            new PropertyMetadata(null, (sender, args) => ((ClockView)sender).Attach(args.OldValue as ClockSettings)));
        public ClockSettings Settings
        {
            get => (ClockSettings)GetValue(SettingsProperty);
            set => SetValue(SettingsProperty, value);
        }

        public ClockView()
        {
            InitializeComponent();
            Settings = new ClockSettings();
            SetBinding(SettingsProperty, new Binding("DataContext.GridNode.ViewProperties.ClockSettings")
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(GridNodeView), 1),
                FallbackValue = Settings, TargetNullValue = Settings
            });
            Clock.TimeChanged += (s, e) => AnalogFace.Time = Clock.Time;
            Loaded += (sender, args) => { Attach(null); Clock.Start(); };
            Unloaded += (sender, args) => { Clock.Stop(); if (Settings != null) Settings.PropertyChanged -= Changed; };
        }

        private void Attach(ClockSettings previous)
        {
            if (previous != null) previous.PropertyChanged -= Changed;
            Clock.Settings = Settings;
            if (Settings == null) return;
            Settings.PropertyChanged -= Changed;
            if (IsLoaded) Settings.PropertyChanged += Changed;
            Apply();
        }

        private void Changed(object sender, PropertyChangedEventArgs e) => Apply();

        private static Brush Color(string value) { try { return new SolidColorBrush((System.Windows.Media.Color)ColorConverter.ConvertFromString(value)); } catch (FormatException) { return null; } }
        private static void StylePart(TextBlock block, double size, bool bold, bool italic, FontFamily font, string color, bool custom)
        {
            block.FontSize = size; block.FontWeight = bold ? FontWeights.Bold : FontWeights.Normal; block.FontStyle = italic ? FontStyles.Italic : FontStyles.Normal;
            if (font != null) block.FontFamily = font; else block.ClearValue(TextBlock.FontFamilyProperty);
            var brush = custom ? Color(color) : null;
            if (brush != null) block.Foreground = brush; else block.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
        }

        private readonly StackPanel digitalPart = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        private void ArrangeTimePart(ClockSettings options)
        {
            var both = options.Style == ClockStyle.AnalogAndDigital;
            var position = both ? options.DigitalPosition : ClockDigitalPosition.Below;
            var beside = position == ClockDigitalPosition.Left || position == ClockDigitalPosition.Right;
            var digitalFirst = position == ClockDigitalPosition.Above || position == ClockDigitalPosition.Left;
            TimePart.Children.Clear(); digitalPart.Children.Clear();
            digitalPart.Children.Add(ClockTextBlock); digitalPart.Children.Add(ZoneTextBlock);
            TimePart.Orientation = beside ? Orientation.Horizontal : Orientation.Vertical;
            AnalogFace.VerticalAlignment = VerticalAlignment.Center;
            var gap = both ? options.TextSpacing : 0;
            ClockTextBlock.Margin = new Thickness(0);
            digitalPart.Margin = beside ? new Thickness(digitalFirst ? 0 : gap, 0, digitalFirst ? gap : 0, 0) : new Thickness(0, digitalFirst ? 0 : gap, 0, digitalFirst ? gap : 0);
            if (digitalFirst) { TimePart.Children.Add(digitalPart); TimePart.Children.Add(AnalogFace); } else { TimePart.Children.Add(AnalogFace); TimePart.Children.Add(digitalPart); }
        }
        public ClockDigitalPosition ShownDigitalPosition => TimePart.Orientation == Orientation.Horizontal
            ? (TimePart.Children.IndexOf(digitalPart) == 0 ? ClockDigitalPosition.Left : ClockDigitalPosition.Right)
            : (TimePart.Children.IndexOf(digitalPart) == 0 ? ClockDigitalPosition.Above : ClockDigitalPosition.Below);

        // Shows, styles and arranges the parts from the clock settings.
        internal void Apply()
        {
            var options = Settings; if (options == null || ClockLayout == null) return;
            ClockBox.HorizontalAlignment = options.HorizontalAlignment; ClockBox.VerticalAlignment = options.VerticalAlignment;
            var font = TextPlaceholders.Font(options.FontFamily);
            StylePart(ClockTextBlock, options.TimeSize, options.TimeBold, options.TimeItalic, font, options.TimeColor, options.UseCustomColors);
            DesignatorRun.FontSize = options.DesignatorSize;
            StylePart(DateStringTextBlock, options.DateSize, options.DateBold, options.DateItalic, font, options.DateColor, options.UseCustomColors);
            StylePart(ZoneTextBlock, options.DateSize, false, false, font, options.DateColor, options.UseCustomColors);
            StylePart(GreetingTextBlock, options.GreetingSize, options.GreetingBold, options.GreetingItalic, font, options.GreetingColor, options.UseCustomColors);
            ZoneTextBlock.Text = options.ZoneLabel;
            AnalogFace.Settings = options; AnalogFace.Time = Clock.Time;
            AnalogFace.Visibility = options.ShowTime && options.Style != ClockStyle.Digital ? Visibility.Visible : Visibility.Collapsed;
            ClockTextBlock.Visibility = options.ShowTime && options.Style != ClockStyle.Analog ? Visibility.Visible : Visibility.Collapsed;
            ZoneTextBlock.Visibility = options.ShowTime && !string.IsNullOrWhiteSpace(options.ZoneLabel) ? Visibility.Visible : Visibility.Collapsed;
            TimePart.Visibility = options.ShowTime ? Visibility.Visible : Visibility.Collapsed;
            DateStringTextBlock.Visibility = options.ShowDate ? Visibility.Visible : Visibility.Collapsed;
            GreetingTextBlock.Visibility = options.ShowGreeting && !string.IsNullOrWhiteSpace(options.GreetingText) ? Visibility.Visible : Visibility.Collapsed;
            // Step 25.7 (owner request): the digital time (and its zone label) below, above, left or right of the analog face.
            ArrangeTimePart(options);
            ClockLayout.Effect = TextPlaceholders.Shadow(options.ShadowEnabled, options.ShadowColor, options.ShadowBlur, options.ShadowDepth, options.ShadowOpacity);

            // Order: greeting above or below everything; the date above, below, left or right of the time.
            ClockLayout.Children.Clear();
            var beside = options.DatePosition == ClockDatePosition.Left || options.DatePosition == ClockDatePosition.Right;
            var core = new StackPanel { Orientation = beside ? Orientation.Horizontal : Orientation.Vertical, HorizontalAlignment = HorizontalAlignment.Center };
            if (TimePart.Parent is Panel oldTime) oldTime.Children.Remove(TimePart);
            if (DateStringTextBlock.Parent is Panel oldDate) oldDate.Children.Remove(DateStringTextBlock);
            var dateFirst = options.DatePosition == ClockDatePosition.Above || options.DatePosition == ClockDatePosition.Left;
            var gap = options.ShowTime && options.ShowDate ? options.TextSpacing : 0;
            DateStringTextBlock.Margin = beside ? new Thickness(dateFirst ? 0 : gap, 0, dateFirst ? gap : 0, 0) : new Thickness(0, dateFirst ? 0 : gap, 0, dateFirst ? gap : 0);
            DateStringTextBlock.VerticalAlignment = VerticalAlignment.Center;
            TimePart.VerticalAlignment = VerticalAlignment.Center;
            if (dateFirst) { core.Children.Add(DateStringTextBlock); core.Children.Add(TimePart); } else { core.Children.Add(TimePart); core.Children.Add(DateStringTextBlock); }
            var greetingGap = GreetingTextBlock.Visibility == Visibility.Visible ? options.TextSpacing : 0;
            // Step 25.7: the greeting above, below, left or right of the clock.
            var greetingBeside = options.GreetingPosition == ClockGreetingPosition.Left || options.GreetingPosition == ClockGreetingPosition.Right;
            var greetingFirst = options.GreetingPosition == ClockGreetingPosition.Above || options.GreetingPosition == ClockGreetingPosition.Left;
            ClockLayout.Orientation = greetingBeside ? Orientation.Horizontal : Orientation.Vertical;
            GreetingTextBlock.VerticalAlignment = VerticalAlignment.Center; core.VerticalAlignment = VerticalAlignment.Center;
            GreetingTextBlock.Margin = greetingBeside ? new Thickness(greetingFirst ? 0 : greetingGap, 0, greetingFirst ? greetingGap : 0, 0) : new Thickness(0, greetingFirst ? 0 : greetingGap, 0, greetingFirst ? greetingGap : 0);
            if (greetingFirst) { ClockLayout.Children.Add(GreetingTextBlock); ClockLayout.Children.Add(core); }
            else { ClockLayout.Children.Add(core); ClockLayout.Children.Add(GreetingTextBlock); }
        }
    }
}
