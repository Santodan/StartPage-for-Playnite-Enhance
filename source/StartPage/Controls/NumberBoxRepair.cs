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
        private static bool registered;
        private static readonly System.Collections.Generic.HashSet<string> logged = new System.Collections.Generic.HashSet<string>();
        private static readonly System.ComponentModel.DependencyPropertyDescriptor hasError = System.ComponentModel.DependencyPropertyDescriptor.FromProperty(Validation.HasErrorProperty,typeof(BaseBox));

        public static void Register()
        {
            if (registered) return; registered = true;
            EventManager.RegisterClassHandler(typeof(BaseBox),FrameworkElement.LoadedEvent,new RoutedEventHandler(Loaded));
            EventManager.RegisterClassHandler(typeof(BaseBox),UIElement.LostKeyboardFocusEvent,new KeyboardFocusChangedEventHandler(LostFocus));
            // Owner report (red marks stayed): the log showed "value between 40 and 600" with text '0' - the box was checked
            // on its placeholder 0 and not again when the real value came later. Every text change (the real value arriving,
            // typing) now checks again.
            EventManager.RegisterClassHandler(typeof(BaseBox),System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent,new TextChangedEventHandler(TextChanged));
            EventManager.RegisterClassHandler(typeof(BaseBox),FrameworkElement.UnloadedEvent,new RoutedEventHandler(Unloaded));
        }

        // Step 25.12 (owner report: red marks still on numbers): an error can also be added without the text changing (a
        // page of a tabbed editor shown, the box enabled again). While a box is loaded, every new error is checked.
        private static void ErrorChanged(object sender,EventArgs e)
        {
            if (sender is BaseBox box && Validation.GetHasError(box)) box.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(() => Repair(box)));
        }

        private static void Unloaded(object sender,RoutedEventArgs e) { if (sender is BaseBox box) hasError?.RemoveValueChanged(box,ErrorChanged); }

        private static void TextChanged(object sender,TextChangedEventArgs e)
        {
            if (sender is BaseBox box && Validation.GetHasError(box)) box.Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(() => Repair(box)));
        }

        private static void Loaded(object sender,RoutedEventArgs e)
        {
            if (!(sender is BaseBox box)) return;
            hasError?.RemoveValueChanged(box,ErrorChanged); hasError?.AddValueChanged(box,ErrorChanged);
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
            if (logged.Count < 50 && logged.Add(Convert.ToString(box.ToolTip) ?? string.Empty))
            {
                var errors = Validation.GetErrors(box);
                LandingPageExtension.logger?.Debug($"Number box error: '{(errors.Count > 0 ? errors[0].ErrorContent : null)}' text='{box.Text}' value={Property(box,"Value")} min={Property(box,"MinValue")} max={Property(box,"MaxValue")} culture={Culture(box).Name} name={box.ToolTip}");
            }
            if (!double.TryParse(box.Text ?? string.Empty,NumberStyles.Float | NumberStyles.AllowThousands,Culture(box),out var number)) return false;
            // Step 25.12: the log showed 'value between 40 and 600' with text '0' and value 0: the saved setting itself is
            // outside the box's range (0 = not set, the field is off). A number that is the box's own value came from the
            // settings, not from typing, so it is not marked; typed numbers outside the range still are.
            var current = Property(box,"Value") as IConvertible;
            // Only a box whose value comes from a binding (a setting): a bound box keeps its value while typed text is refused.
            var valueProperty = box.GetType().GetField("ValueProperty",System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.FlattenHierarchy)?.GetValue(null) as DependencyProperty;
            var bound = valueProperty != null && BindingOperations.GetBindingExpressionBase(box,valueProperty) != null;
            var isOwnValue = bound && current != null && Math.Abs(current.ToDouble(CultureInfo.InvariantCulture) - number) < 1e-9;
            // That error is the box's own range check (its BindingInError is a Binding, which ClearInvalid cannot clear), so
            // the box's range is widened to take in the saved value; typing outside the original range is still refused.
            if (isOwnValue) { Widen(box,"MinValueProperty",number,true); Widen(box,"MaxValueProperty",number,false); }
            if (!isOwnValue && Property(box,"MinValue") is IConvertible min && number < min.ToDouble(CultureInfo.InvariantCulture) - 1e-9) return false;
            if (!isOwnValue && Property(box,"MaxValue") is IConvertible max && number > max.ToDouble(CultureInfo.InvariantCulture) + 1e-9) return false;
            foreach (var error in Validation.GetErrors(box).ToArrayCopy())
                if (error.BindingInError is BindingExpressionBase binding) Validation.ClearInvalid(binding);
            return !Validation.GetHasError(box);
        }

        private static ValidationError[] ToArrayCopy(this System.Collections.ObjectModel.ReadOnlyObservableCollection<ValidationError> errors)
        {
            var copy = new ValidationError[errors.Count]; errors.CopyTo(copy,0); return copy;
        }

        private static void Widen(BaseBox box,string field,double number,bool isMin)
        {
            try
            {
                var property = box.GetType().GetField(field,System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.FlattenHierarchy)?.GetValue(null) as DependencyProperty;
                if (property == null || !(box.GetValue(property) is IConvertible limit)) return;
                var bound = limit.ToDouble(CultureInfo.InvariantCulture);
                if (isMin ? number >= bound : number <= bound) return;
                var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
                box.SetCurrentValue(property,Convert.ChangeType(number,type,CultureInfo.InvariantCulture));
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Unable to widen a number box range."); }
        }

        // Several properties can share the name (the generic box hides its base's), so GetProperty(name) can be ambiguous.
        private static object Property(object target,string name)
        {
            foreach (var property in target.GetType().GetProperties())
            {
                if (property.Name != name || property.GetIndexParameters().Length > 0) continue;
                try { var value = property.GetValue(target); if (value != null) return value; } catch (Exception) { }
            }
            return null;
        }

        private static CultureInfo Culture(BaseBox box) => box.Culture as CultureInfo ?? (box.Culture != null ? CultureInfo.CurrentCulture : box.Language?.GetSpecificCulture() ?? CultureInfo.CurrentCulture);
    }
}
