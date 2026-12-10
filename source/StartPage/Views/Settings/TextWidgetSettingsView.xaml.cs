using System.Windows.Controls;
using LandingPage.Models;

namespace LandingPage.Views.Settings
{
    public partial class TextWidgetSettingsView : UserControl
    {
        public TextWidgetSettingsView()
        {
            InitializeComponent();
            PlaceholderHelp.Text = "Values: " + TextPlaceholders.Help + ". They refresh every half minute; {time:HH:mm} and {date:dddd} take your own format.";
        }
    }
}
