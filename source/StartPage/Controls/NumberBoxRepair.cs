using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using Gu.Wpf.NumericInput;

namespace LandingPage.Controls
{
    // Owner report: in Playnite many settings number boxes showed WPF's red error rectangle around a valid value. The
    // boxes (Gu.Wpf.NumericInput) can be checked while their value is still a placeholder (0, below their minimum) before
    // the settings arrive, and that error stays after the real value comes. For every number box StartPage shows:
    // - when it loads (and shortly after), an error is cleared if the box now shows a valid number within its range;
    // - when the box is left with text that is not valid, the text goes back to the box's value.
    // The first error seen is written to the log with its message, so another cause can be found.
    public static class NumberBoxRepair
    {
        private static bool registered, logged;

        public static void Register()
        {
            if (registered) return; registered = true;
            EventManager.RegisterClassHandler(typeof(BaseBox),FrameworkElement.LoadedEvent,new RoutedEventHandler(Loaded));
            EventManager.RegisterClassHandler(typeof(BaseBox),UIElement.LostKeyboardFocusEvent,new KeyboardFocusChangedEventHandler(LostFocus));
            // Owner report (red marks stayed): the log showed "value between 40 and 600" with text '0' - the box was checked
            // on its placeholder 0 and not again when the real value came later. Every text change (the real value arriving,
            // typing) now checks again.
            EventManager.RegisterClassHandler(typeof(BaseBox),System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent,new TextChangedEventHandler(TextChanged));
        }

        private static void TextChanged(object sender,TextChangedEventArgs e)
        {
            if (sender is BaseBox box && Validation.GetHasError(box)) box.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(() => Repair(box)));
        }

        private static void Loaded(object sender,RoutedEventArgs e)
        {
            if (!(sender is BaseBox box)) return;
            box.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(() => Repair(box)));
            var timer = new DispatcherTimer(DispatcherPriority.Background,box.Dispatcher) { Interval = TimeSpan.FromMilliseconds(600) };
            timer.Tick += (s,a) => { timer.Stop(); Repair(box); };
            timer.Start();
        }

        private static void LostFocus(object sender,KeyboardFocusChangedEventArgs e)
        {
            if (!(sender is BaseBox box) || box.IsKeyboardFocusWithin) return;
            if (!Validation.GetHasError(box)) return;
            if (!Repair(box))
            {
                // Not a valid number for this box: show its current value again.
                var value = Property(box,"Value");
                box.SetCurrentValue(TextBox.TextProperty,value == null ? string.Empty : Convert.ToString(value,Culture(box)));
                Repair(box);
            }
        }

        // Clears the errors when the box's text is a valid number within its range. True when nothing is wrong now.
        public static bool Repair(BaseBox box)
        {
            if (box == null || !Validation.GetHasError(box)) return true;
            if (!logged)
            {
                logged = true;
                var errors = Validation.GetErrors(box);
                LandingPageExtension.logger?.Debug($"Number box error: '{(errors.Count > 0 ? errors[0].ErrorContent : null)}' text='{box.Text}' value={Property(box,"Value")} min={Property(box,"MinValue")} max={Property(box,"MaxValue")} culture={Culture(box).Name} name={box.ToolTip}");
            }
            if (!double.TryParse(box.Text ?? string.Empty,NumberStyles.Float | NumberStyles.AllowThousands,Culture(box),out var number)) return false;
            if (Property(box,"MinValue") is IConvertible min && number < min.ToDouble(CultureInfo.InvariantCulture) - 1e-9) return false;
            if (Property(box,"MaxValue") is IConvertible max && number > max.ToDouble(CultureInfo.InvariantCulture) + 1e-9) return false;
            foreach (var error in Validation.GetErrors(box).ToArrayCopy())
                if (error.BindingInError is BindingExpressionBase binding) Validation.ClearInvalid(binding);
            return !Validation.GetHasError(box);
        }

        private static ValidationError[] ToArrayCopy(this System.Collections.ObjectModel.ReadOnlyObservableCollection<ValidationError> errors)
        {
            var copy = new ValidationError[errors.Count]; errors.CopyTo(copy,0); return copy;
        }

        private static object Property(object target,string name) { try { return target.GetType().GetProperty(name)?.GetValue(target); } catch (Exception) { return null; } }

        private static CultureInfo Culture(BaseBox box) => box.Culture as CultureInfo ?? (box.Culture != null ? CultureInfo.CurrentCulture : box.Language?.GetSpecificCulture() ?? CultureInfo.CurrentCulture);
    }
}
