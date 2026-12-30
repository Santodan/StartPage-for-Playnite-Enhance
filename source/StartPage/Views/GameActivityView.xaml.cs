using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace LandingPage.Views
{
    /// <summary>
    /// Interaktionslogik für GameActivityView.xaml
    /// </summary>
    public partial class GameActivityView : UserControl
    {
        public GameActivityView()
        {
            InitializeComponent();
            DashboardGameFilter.Watch(this, Refresh);
            Utils.PageLife.Watch(this, () => { Utils.DisplayCulture.Changed -= LanguageChanged; Utils.DisplayCulture.Changed += LanguageChanged; Refresh(); },
                () => Utils.DisplayCulture.Changed -= LanguageChanged);
        }

        // The day names follow the date language of the settings.
        private void LanguageChanged(object sender, EventArgs args) => Dispatcher.BeginInvoke(new Action(Refresh));

        private void Refresh()
        {
            if (DataContext is ViewModels.GameActivity.GameActivityViewModel activity) { activity.IgnoreGlobalGameFilter = DashboardGameFilter.Ignores(this); _ = activity.UpdatePlaytimeLastWeekAsync(); }
        }
    }
}
