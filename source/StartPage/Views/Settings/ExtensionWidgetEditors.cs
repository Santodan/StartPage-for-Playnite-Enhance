using System.Windows;
using System.Windows.Controls;
using LandingPage.Settings;

namespace LandingPage.Views.Settings
{
    // Step 25.10: code-behind of the editors of the extension widgets (HowLongToBeat, Screenshots, Trailer, Logo, Now playing).
    public partial class ExtensionGameSourceEditor : UserControl { public ExtensionGameSourceEditor() { InitializeComponent(); } }

    public partial class HowLongToBeatWidgetSettingsView : UserControl
    {
        public HowLongToBeatWidgetSettingsView() { InitializeComponent(); BarPresets(LookEditor,true); }
        // The look editors of the extension widgets: plain progress (no text, trophy or bar position; the widget shows its
        // own times and percentages).
        internal static void BarPresets(ProgressLookEditor editor,bool allowComplete)
        {
            editor.PlainProgress = true; editor.AllowComplete = allowComplete;
            editor.Defaults = () => WidgetProgress.Bar("#FF4FA3E0","#33FFFFFF",null,6,3);
        }
        private void Reset_Click(object sender,RoutedEventArgs e) => (DataContext as HowLongToBeatWidgetSettings)?.ResetOptions();
    }

    public partial class ScreenshotsWidgetSettingsView : UserControl
    {
        public ScreenshotsWidgetSettingsView() { InitializeComponent(); }
        private void Reset_Click(object sender,RoutedEventArgs e) => (DataContext as ScreenshotsWidgetSettings)?.ResetOptions();
    }

    public partial class TrailerWidgetSettingsView : UserControl
    {
        public TrailerWidgetSettingsView() { InitializeComponent(); }
        private void Reset_Click(object sender,RoutedEventArgs e) => (DataContext as TrailerWidgetSettings)?.ResetOptions();
    }

    public partial class LogoWidgetSettingsView : UserControl
    {
        public LogoWidgetSettingsView() { InitializeComponent(); }
        private void Reset_Click(object sender,RoutedEventArgs e) => (DataContext as LogoWidgetSettings)?.ResetOptions();
    }

    public partial class SteamNewsWidgetSettingsView : UserControl
    {
        public SteamNewsWidgetSettingsView() { InitializeComponent(); }
        private void Reset_Click(object sender,RoutedEventArgs e) => (DataContext as SteamNewsWidgetSettings)?.ResetOptions();
    }

    public partial class WrappedWidgetSettingsView : UserControl
    {
        public WrappedWidgetSettingsView() { InitializeComponent(); HowLongToBeatWidgetSettingsView.BarPresets(LookEditor,false); }
        private void Reset_Click(object sender,RoutedEventArgs e) => (DataContext as WrappedWidgetSettings)?.ResetOptions();
    }

    public partial class NowPlayingWidgetSettingsView : UserControl
    {
        public NowPlayingWidgetSettingsView()
        {
            InitializeComponent(); HowLongToBeatWidgetSettingsView.BarPresets(LookEditor,false);
            DataContextChanged += (s,e) =>
            {
                if (e.OldValue is NowPlayingWidgetSettings old) old.PropertyChanged -= OptionsChanged;
                if (e.NewValue is NowPlayingWidgetSettings now) now.PropertyChanged += OptionsChanged;
                RefreshOrder();
            };
            Unloaded += (s,e) => { if (DataContext is NowPlayingWidgetSettings now) now.PropertyChanged -= OptionsChanged; };
            Loaded += (s,e) => { if (DataContext is NowPlayingWidgetSettings now) { now.PropertyChanged -= OptionsChanged; now.PropertyChanged += OptionsChanged; } RefreshOrder(); };
        }

        // Owner request: the order of the widget's lines.
        internal sealed class OrderEntry { public string Key { get; set; } public string Name { get; set; } public override string ToString() => Name; }
        private static readonly System.Collections.Generic.Dictionary<string,string> orderNames = new System.Collections.Generic.Dictionary<string,string>
        {
            ["Title"] = "Title", ["Artist"] = "Artist", ["Album"] = "Album", ["Game"] = "Game (UniPlaySong)", ["Player"] = "Player name",
            ["Progress"] = "Progress", ["Times"] = "Times", ["Buttons"] = "Buttons",
        };
        private void OptionsChanged(object sender,System.ComponentModel.PropertyChangedEventArgs e) { if (e.PropertyName == nameof(NowPlayingWidgetSettings.LineOrder)) RefreshOrder(); }
        public void RefreshOrder()
        {
            var options = DataContext as NowPlayingWidgetSettings; var selected = (OrderList.SelectedItem as OrderEntry)?.Key;
            var entries = options == null ? new System.Collections.Generic.List<OrderEntry>()
                : System.Linq.Enumerable.ToList(System.Linq.Enumerable.Select(NowPlayingWidgetSettings.NormalizeOrder(options.LineOrder),key => new OrderEntry { Key = key, Name = orderNames[key] }));
            OrderList.ItemsSource = entries;
            if (selected != null) OrderList.SelectedItem = System.Linq.Enumerable.FirstOrDefault(entries,entry => entry.Key == selected);
        }
        private void Move(int delta) { if (DataContext is NowPlayingWidgetSettings options && OrderList.SelectedItem is OrderEntry entry) options.MoveLine(entry.Key,delta); }
        private void OrderUp_Click(object sender,RoutedEventArgs e) => Move(-1);
        private void OrderDown_Click(object sender,RoutedEventArgs e) => Move(1);
        private void OrderReset_Click(object sender,RoutedEventArgs e) { if (DataContext is NowPlayingWidgetSettings options) options.LineOrder = string.Join(",",NowPlayingWidgetSettings.DefaultOrder); }
        // The apps Windows lists now, to pick one.
        private async void WindowsApps_DropDownOpened(object sender,System.EventArgs e)
        {
            try
            {
                var sessions = await System.Threading.Tasks.Task.Run(() => LandingPage.Utils.WindowsMediaSessions.ReadAll(false));
                WindowsAppBox.ItemsSource = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Distinct(System.Linq.Enumerable.Select(sessions,session => session.SourceName)));
            }
            catch (System.Exception) { }
        }
        private void Reset_Click(object sender,RoutedEventArgs e) => (DataContext as NowPlayingWidgetSettings)?.ResetOptions();
    }
}
