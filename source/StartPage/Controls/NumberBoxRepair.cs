using System;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using Gu.Wpf.NumericInput;

namespace LandingPage.Controls
{
    // NumericInput can validate a placeholder before WPF supplies the setting. Updating Value
    // then changes the displayed text without necessarily clearing the previous validation error.
    public static class NumberBoxRepair
    {
        private static bool registered;
        private static readonly PropertyInfo textBindingProperty = typeof(BaseBox).GetProperty(
            "TextBindingExpression", BindingFlags.Instance | BindingFlags.NonPublic);

        public static void Register()
        {
            if (registered) return;
            registered = true;
            EventManager.RegisterClassHandler(typeof(BaseBox), FrameworkElement.LoadedEvent, new RoutedEventHandler(Loaded));
            EventManager.RegisterClassHandler(typeof(BaseBox), FrameworkElement.UnloadedEvent, new RoutedEventHandler(Unloaded));
            EventManager.RegisterClassHandler(typeof(BaseBox), TextBoxBase.TextChangedEvent, new TextChangedEventHandler(TextChanged), true);
            EventManager.RegisterClassHandler(typeof(BaseBox), Validation.ErrorEvent, new EventHandler<ValidationErrorEventArgs>(ErrorChanged), true);
            EventManager.RegisterClassHandler(typeof(BaseBox), UIElement.LostKeyboardFocusEvent, new KeyboardFocusChangedEventHandler(LostFocus), true);
        }

        private static void Loaded(object sender, RoutedEventArgs e)
        {
            if (!(sender is BaseBox box) || !ReferenceEquals(e.Source, box)) return;
            box.IsVisibleChanged -= DisplayChanged;
            box.IsEnabledChanged -= DisplayChanged;
            box.IsVisibleChanged += DisplayChanged;
            box.IsEnabledChanged += DisplayChanged;
            QueueRepair(box);
        }

        private static void Unloaded(object sender, RoutedEventArgs e)
        {
            if (!(sender is BaseBox box) || !ReferenceEquals(e.Source, box)) return;
            box.IsVisibleChanged -= DisplayChanged;
            box.IsEnabledChanged -= DisplayChanged;
        }

        private static void DisplayChanged(object sender, DependencyPropertyChangedEventArgs e) => QueueRepair((BaseBox)sender);

        private static void TextChanged(object sender, TextChangedEventArgs e)
        {
            if (ReferenceEquals(sender, e.Source)) QueueRepair((BaseBox)sender);
        }

        private static void ErrorChanged(object sender, ValidationErrorEventArgs e)
        {
            if (e.Action == ValidationErrorEventAction.Added && ReferenceEquals(sender, e.Source)) QueueRepair((BaseBox)sender);
        }

        private static void QueueRepair(BaseBox box)
        {
            if (!Validation.GetHasError(box)) return;
            box.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                if (box.IsLoaded) Repair(box);
            }));
        }

        private static void LostFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (!(sender is BaseBox box) || !Validation.GetHasError(box)) return;
            box.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                if (!box.IsLoaded || box.IsKeyboardFocusWithin || Repair(box)) return;
                var textBinding = TextBinding(box);
                if (textBinding?.HasValidationError != true) return;
                var value = ValueProperty(box);
                if (value == null || !(FormatValue(box, box.GetValue(value)) is string savedText)) return;
                // Restore the existing value after the numeric control has finished its own focus handling.
                box.SetCurrentValue(TextBox.TextProperty, savedText);
                Repair(box);
            }));
        }

        public static bool Repair(BaseBox box)
        {
            if (box == null || !Validation.GetHasError(box)) return true;

            var textBinding = TextBinding(box);
            var valueProperty = ValueProperty(box);
            if (textBinding?.HasValidationError != true || valueProperty == null) return false;

            var value = box.GetValue(valueProperty);
            var savedText = FormatValue(box, value);
            if (savedText == null || !string.Equals(box.Text, savedText, StringComparison.Ordinal)) return false;
            if (value == null && !NumericBox.GetCanValueBeNull(box)) return false;
            if (value is IComparable number && IsOutsideRange(box, number)
                && (box.TextSource == TextSource.UserInput || !BindingOperations.IsDataBound(box, valueProperty))) return false;

            // Clear only the library's text error. UpdateValidation would parse the display and could
            // write a rounded value back to settings. The configured minimum and maximum stay intact.
            Validation.ClearInvalid(textBinding);
            return !Validation.GetHasError(box);
        }

        private static BindingExpression TextBinding(BaseBox box) => textBindingProperty?.GetValue(box) as BindingExpression;

        private static DependencyProperty ValueProperty(BaseBox box) => BoxProperty(box, "ValueProperty");

        private static bool IsOutsideRange(BaseBox box, IComparable value)
        {
            var minProperty = BoxProperty(box, "MinValueProperty");
            var maxProperty = BoxProperty(box, "MaxValueProperty");
            var minimum = minProperty == null ? null : box.GetValue(minProperty);
            var maximum = maxProperty == null ? null : box.GetValue(maxProperty);
            return (minimum != null && value.CompareTo(minimum) < 0) || (maximum != null && value.CompareTo(maximum) > 0);
        }

        private static DependencyProperty BoxProperty(BaseBox box, string name) => box.GetType().GetField(
            name, BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null) as DependencyProperty;

        private static string FormatValue(BaseBox box, object value) =>
            box.TextValueConverter?.ConvertBack(value, typeof(string), box, null) as string;
    }
}
