using System;
using System.Linq;
using System.Windows.Controls;
using LandingPage.Models;

namespace LandingPage.Views.Settings
{
    public partial class ClockSettingsView : UserControl
    {
        public sealed class ZoneChoice { public string Id { get; set; } public string Name { get; set; } }
        public ClockSettingsView()
        {
            InitializeComponent();
            GreetingHelp.Text = "Live values: " + TextPlaceholders.Help + ".";
            ZoneSelector.ItemsSource = new[] { new ZoneChoice { Id = string.Empty, Name = "This computer's time zone" } }
                .Concat(TimeZoneInfo.GetSystemTimeZones().Select(zone => new ZoneChoice { Id = zone.Id, Name = zone.DisplayName })).ToList();
        }
    }
}
