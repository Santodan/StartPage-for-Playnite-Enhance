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
            Loaded += (s, e) => Refresh();
        }

        private void Refresh()
        {
            if (DataContext is ViewModels.GameActivity.GameActivityViewModel activity) { activity.IgnoreGlobalGameFilter = DashboardGameFilter.Ignores(this); _ = activity.UpdatePlaytimeLastWeekAsync(); }
        }
    }
}
