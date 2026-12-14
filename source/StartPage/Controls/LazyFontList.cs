using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace LandingPage.Controls
{
    // Step 25.8 (owner report: slow start): listing the installed fonts took seconds, and every font box asked for the list
    // while its editor was built (the Appearance editor was built with StartPage itself). Font boxes now get the list only
    // when they are opened or focused (FontList.Lazy="True"); the list is also read in the background after startup
    // (TextPlaceholders.WarmFontNames), so the first open is usually instant. Typing a font name works without the list.
    public static class FontList
    {
        public static readonly DependencyProperty LazyProperty = DependencyProperty.RegisterAttached("Lazy",typeof(bool),typeof(FontList),new PropertyMetadata(false,LazyChanged));
        public static bool GetLazy(DependencyObject element) => (bool)element.GetValue(LazyProperty);
        public static void SetLazy(DependencyObject element,bool value) => element.SetValue(LazyProperty,value);

        private static void LazyChanged(DependencyObject sender,DependencyPropertyChangedEventArgs args)
        {
            if (!(sender is ComboBox box)) return;
            box.DropDownOpened -= Fill; box.GotKeyboardFocus -= Fill;
            if ((bool)args.NewValue) { box.DropDownOpened += Fill; box.GotKeyboardFocus += Fill; }
        }

        private static void Fill(object sender,EventArgs args)
        {
            if (!(sender is ComboBox box) || box.ItemsSource != null) return;
            // Keep the typed or saved text: setting the items can otherwise clear an editable box's text.
            var text = box.Text;
            box.ItemsSource = Models.TextPlaceholders.FontNames;
            if (box.IsEditable && box.Text != text) box.Text = text;
        }
    }
}
