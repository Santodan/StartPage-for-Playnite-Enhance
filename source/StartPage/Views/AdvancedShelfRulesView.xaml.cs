using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace LandingPage.Views
{
    public partial class AdvancedShelfRulesView : UserControl
    {
        public const string PatternHelpUrl = "https://github.com/Santodan/StartPage-for-Playnite/blob/master/docs/SHELF-PATTERNS.md";

        public AdvancedShelfRulesView()
        {
            InitializeComponent();
            // Step 25.11: one pattern field at a time, picked from a list (21 fields were 21 collapsing sections).
            foreach (var field in PatternFields.Children.OfType<FrameworkElement>().Where(element => element.Tag is string))
                PatternFieldBox.Items.Add(new ComboBoxItem { Content = field.Tag, Tag = field });
            // After the bindings have filled the boxes for the new shelf.
            DataContextChanged += (sender, args) => Dispatcher.BeginInvoke(new Action(SelectPatternField), System.Windows.Threading.DispatcherPriority.DataBind);
            SelectPatternField();
        }

        // The first field with patterns, else the first field.
        private void SelectPatternField()
        {
            UpdatePatternFieldLabels();
            var items = PatternFieldBox.Items.OfType<ComboBoxItem>().ToList();
            PatternFieldBox.SelectedItem = items.FirstOrDefault(item => InUse(item.Tag as FrameworkElement)) ?? items.FirstOrDefault();
        }

        private void PatternField_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var chosen = (PatternFieldBox.SelectedItem as ComboBoxItem)?.Tag as FrameworkElement;
            foreach (var field in PatternFields.Children.OfType<FrameworkElement>()) field.Visibility = ReferenceEquals(field, chosen) ? Visibility.Visible : Visibility.Collapsed;
        }

        private void PatternField_DropDownOpened(object sender, EventArgs e) => UpdatePatternFieldLabels();

        private void UpdatePatternFieldLabels()
        {
            foreach (var item in PatternFieldBox.Items.OfType<ComboBoxItem>())
            {
                var field = item.Tag as FrameworkElement;
                item.Content = (field?.Tag as string) + (InUse(field) ? " (in use)" : string.Empty);
            }
        }

        private static bool InUse(FrameworkElement field)
            => field != null && Descendants(field).OfType<TextBox>().Any(box => !string.IsNullOrWhiteSpace(box.Text));

        private static System.Collections.Generic.IEnumerable<DependencyObject> Descendants(DependencyObject node)
        {
            yield return node;
            foreach (var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>())
                foreach (var nested in Descendants(child)) yield return nested;
        }

        private void PatternHelp_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            try { Process.Start(new ProcessStartInfo(PatternHelpUrl) { UseShellExecute = true }); }
            catch (Exception ex)
            {
                LandingPageExtension.logger.Error(ex, "Unable to open shelf pattern guide.");
                LandingPageExtension.Instance.PlayniteApi.Dialogs.ShowErrorMessage(
                    "Unable to open the shelf pattern guide.\n" + PatternHelpUrl, "Shelf patterns");
            }
        }
    }
}
