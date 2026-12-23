using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LandingPage.Models.Layout;

namespace LandingPage.Controls
{
    // Step 25.17: the extra colors of a gradient (PanelGradientStops text): color, position and remove per row, and Add.
    public sealed class GradientStopsEditor : StackPanel
    {
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value),typeof(string),typeof(GradientStopsEditor),
            new FrameworkPropertyMetadata(string.Empty,FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,(d,e) => ((GradientStopsEditor)d).Load()));
        public string Value { get => (string)GetValue(ValueProperty); set => SetValue(ValueProperty,value); }
        private readonly StackPanel rows = new StackPanel();
        private readonly List<KeyValuePair<PopupColorPicker,SettingsSlider>> stops = new List<KeyValuePair<PopupColorPicker,SettingsSlider>>();
        private bool loading;
        public Button AddButton { get; } = new Button { Content = "Add a color", HorizontalAlignment = HorizontalAlignment.Left, Padding = new Thickness(10,4,10,4), Margin = new Thickness(0,4,0,0), ToolTip = "Adds a color between the first and the end color of the gradient" };
        public int Count => stops.Count;

        public GradientStopsEditor()
        {
            Children.Add(rows); Children.Add(AddButton);
            AddButton.Click += (s,e) => Add();
        }

        // In the middle of the widest gap, so every new color is visible.
        public void Add()
        {
            var positions = new[] { 0d,1d }.Concat(stops.Select(stop => stop.Value.Value)).OrderBy(position => position).ToList();
            var gap = Enumerable.Range(0,positions.Count - 1).OrderByDescending(index => positions[index + 1] - positions[index]).First();
            var list = Read(); list.Add(new KeyValuePair<Color,double>(Colors.White,(positions[gap] + positions[gap + 1]) / 2)); Write(list);
        }

        private List<KeyValuePair<Color,double>> Read() => stops.Select(stop => new KeyValuePair<Color,double>((Color)ColorConverter.ConvertFromString(stop.Key.SelectedColor),stop.Value.Value)).ToList();
        private void Write(List<KeyValuePair<Color,double>> list) => SetCurrentValue(ValueProperty,PanelGradientStops.Format(list));
        private void Changed() { if (!loading) Write(Read()); }

        private void Load()
        {
            var wanted = PanelGradientStops.Normalize(Value);
            if (PanelGradientStops.Format(Read()) == wanted) return; // written by these rows: keep them (and an open color picker)
            loading = true;
            try
            {
                rows.Children.Clear(); stops.Clear();
                foreach (var stop in PanelGradientStops.Parse(wanted))
                {
                    var number = stops.Count + 1;
                    var color = new PopupColorPicker { Label = "Color " + (number + 1), ShowCustomColorOption = false, SelectedColor = stop.Key.ToString(System.Globalization.CultureInfo.InvariantCulture), Margin = new Thickness(0,4,8,4) };
                    var position = new SettingsSlider { Label = "Position (0 = first color, 1 = end color)", Minimum = 0, Maximum = 1, Step = .01, Precision = 2, Value = stop.Value };
                    var remove = new Button { Content = "\u2715", ToolTip = "Remove this color", Margin = new Thickness(6,0,0,0), Padding = new Thickness(8,2,8,2), VerticalAlignment = VerticalAlignment.Bottom };
                    System.Windows.Automation.AutomationProperties.SetName(remove,"Remove color " + (number + 1));
                    var pair = new KeyValuePair<PopupColorPicker,SettingsSlider>(color,position); stops.Add(pair);
                    System.ComponentModel.DependencyPropertyDescriptor.FromProperty(PopupColorPicker.SelectedColorProperty,typeof(PopupColorPicker)).AddValueChanged(color,(s,e) => Changed());
                    System.ComponentModel.DependencyPropertyDescriptor.FromProperty(SettingsSlider.ValueProperty,typeof(SettingsSlider)).AddValueChanged(position,(s,e) => Changed());
                    remove.Click += (s,e) => { var list = Read(); list.RemoveAt(stops.IndexOf(pair)); Write(list); };
                    var row = new DockPanel(); DockPanel.SetDock(remove,Dock.Right); row.Children.Add(remove);
                    row.Children.Add(new SettingsColumns { Children = { color,position } }); rows.Children.Add(row);
                }
                AddButton.IsEnabled = stops.Count < PanelGradientStops.Maximum;
            }
            finally { loading = false; }
        }
    }
}
