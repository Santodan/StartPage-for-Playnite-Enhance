using LandingPage.Settings;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace LandingPage.Controls
{
    // A text box that records the key combination pressed in it ("Ctrl+PageDown"). Backspace or Delete clears it;
    // Tab and Shift+Tab still move the focus.
    public class ShortcutBox : TextBox
    {
        public ShortcutBox()
        {
            IsReadOnlyCaretVisible = false;
            IsUndoEnabled = false;
            ToolTip = "Click, then press the keys. Backspace or Delete clears the shortcut.";
            TextAlignment = TextAlignment.Center;
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            var modifiers = Keyboard.Modifiers;
            if (key == Key.Tab && (modifiers == ModifierKeys.None || modifiers == ModifierKeys.Shift)) { base.OnPreviewKeyDown(e); return; }
            e.Handled = true;
            if (ShortcutSettings.IsModifierKey(key)) return;
            if ((key == Key.Back || key == Key.Delete) && modifiers == ModifierKeys.None) SetCurrentValue(TextProperty, string.Empty);
            else SetCurrentValue(TextProperty, ShortcutSettings.Format(key, modifiers));
            GetBindingExpression(TextProperty)?.UpdateSource();
            SelectAll();
        }

        protected override void OnPreviewTextInput(TextCompositionEventArgs e) => e.Handled = true;
    }
}
