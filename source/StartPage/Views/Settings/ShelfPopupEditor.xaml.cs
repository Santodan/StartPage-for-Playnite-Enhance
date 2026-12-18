using LandingPage.Settings;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace LandingPage.Views.Settings
{
    // Step 25.12: the game details popup editor (widget settings > Game details popup, and a shelf's Hover tab when it
    // has its own popup). The part list is rebuilt from ShelfPopupSettings.Parts; each change writes it back.
    public partial class ShelfPopupEditor : UserControl
    {
        private ShelfPopupSettings observed;

        public ShelfPopupEditor()
        {
            InitializeComponent();
            DataContextChanged += (s, e) => Observe();
            Loaded += (s, e) => Observe();
            Unloaded += (s, e) => { if (observed != null) observed.PropertyChanged -= SettingChanged; observed = null; };
        }

        private ShelfPopupSettings Popup => DataContext as ShelfPopupSettings;

        private void Observe()
        {
            if (observed != null) observed.PropertyChanged -= SettingChanged;
            observed = IsLoaded ? Popup : null;
            if (observed != null) observed.PropertyChanged += SettingChanged;
            RefreshParts();
        }

        private void SettingChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ShelfPopupSettings.Parts) && !writing) RefreshParts();
        }

        private bool writing;
        internal void RefreshParts() => PartList.ItemsSource = Popup == null ? null : ShelfPopupSettings.Parse(Popup.Parts);

        private void WriteParts()
        {
            if (Popup == null || !(PartList.ItemsSource is System.Collections.Generic.List<ShelfPopupPartItem> items)) return;
            writing = true;
            try { Popup.Parts = ShelfPopupSettings.Format(items); } finally { writing = false; }
        }

        private void Part_Click(object sender, RoutedEventArgs e) => WriteParts();

        private void Move(object sender, int offset)
        {
            if (Popup == null || !((sender as FrameworkElement)?.DataContext is ShelfPopupPartItem item)) return;
            Popup.MovePart(item.Part, offset);
            RefreshParts();
        }
        private void PartUp_Click(object sender, RoutedEventArgs e) => Move(sender, -1);
        private void PartDown_Click(object sender, RoutedEventArgs e) => Move(sender, 1);

        private void Reset_Click(object sender, RoutedEventArgs e) { Popup?.ResetToDefaults(); RefreshParts(); }

        internal void ShowPage(string header) => Tabs.ShowPage(header);
    }
}
