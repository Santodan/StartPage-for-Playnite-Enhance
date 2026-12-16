using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using LandingPage.Settings;
using LandingPage.Utils;

namespace LandingPage.Views.Settings
{
    // Step 25.10: editor of the Extension element widget.
    public partial class ExtensionElementSettingsView : UserControl
    {
        private bool updating;

        public ExtensionElementSettingsView()
        {
            InitializeComponent();
            DataContextChanged += (sender,args) => Fill();
            Loaded += (sender,args) => Fill();
        }

        private ExtensionElementSettings Options => DataContext as ExtensionElementSettings;

        // The known extensions first (installed ones marked), then any other installed extension.
        public static List<KnownExtension> Choices()
        {
            var list = ExtensionCatalog.Known.Where(item => item.Elements.Count > 0)
                .Select(item => new KnownExtension { Id = item.Id, Name = item.Name + (ExtensionCatalog.IsInstalled(item.Id) ? string.Empty : " (not installed)"), Elements = item.Elements, Author = item.Author }).ToList();
            try
            {
                // Owner request: only extensions with elements. Playnite's own list of registered elements decides (and names
                // them); without it, every other installed extension is offered with a typed element name, as before.
                var registered = ExtensionCatalog.RegisteredElements?.Invoke();
                var others = (ExtensionCatalog.InstalledPlugins?.Invoke() ?? Enumerable.Empty<Playnite.SDK.Plugins.Plugin>())
                    .Where(plugin => ExtensionCatalog.Find(plugin.Id) == null && plugin.Id != LandingPageExtension.Instance?.Id)
                    .Where(plugin => registered == null || (registered.TryGetValue(plugin.Id,out var names) && names.Count > 0))
                    .Select(plugin => new KnownExtension { Id = plugin.Id, Name = "Other installed extensions: " + plugin.GetType().Assembly.GetName().Name,
                        Elements = registered != null && registered.TryGetValue(plugin.Id,out var names) ? names.Select(name => new ExtensionElementInfo { Name = name, Title = name, Description = "An element of this extension." }).ToList() : new List<ExtensionElementInfo>() })
                    .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase);
                list.AddRange(others);
            }
            catch (Exception) { }
            return list;
        }

        private void Fill()
        {
            var options = Options; if (options == null || !IsLoaded) return;
            updating = true;
            try
            {
                var choices = Choices();
                if (options.ExtensionId != Guid.Empty && choices.All(item => item.Id != options.ExtensionId))
                    choices.Add(new KnownExtension { Id = options.ExtensionId, Name = "Extension " + options.ExtensionId + " (not installed)" });
                ExtensionSelector.ItemsSource = choices;
                ExtensionSelector.SelectedItem = choices.FirstOrDefault(item => item.Id == options.ExtensionId);
                FillElements();
            }
            finally { updating = false; }
        }

        private void FillElements()
        {
            var options = Options; var extension = ExtensionSelector.SelectedItem as KnownExtension;
            var elements = extension?.Elements?.ToList() ?? new List<ExtensionElementInfo>();
            ElementSelector.ItemsSource = elements;
            var match = elements.FirstOrDefault(item => item.Name == options?.ElementName);
            if (match != null) ElementSelector.SelectedItem = match;
            else { ElementSelector.SelectedItem = null; ElementSelector.Text = options?.ElementName ?? string.Empty; }
            ExtensionStatus.Text = extension == null ? "Choose an extension." : ExtensionCatalog.Status(extension.Id);
            ElementDescription.Text = match?.Description ?? (string.IsNullOrEmpty(options?.ElementName) ? string.Empty : "Element " + options.ElementName + ".");
        }

        private void Extension_SelectionChanged(object sender,SelectionChangedEventArgs e)
        {
            if (updating || Options == null || !(ExtensionSelector.SelectedItem is KnownExtension extension)) return;
            updating = true;
            try
            {
                Options.ExtensionId = extension.Id;
                // Pick its first element so the widget shows something at once.
                if (extension.Elements.All(item => item.Name != Options.ElementName)) Options.ElementName = extension.Elements.FirstOrDefault()?.Name ?? string.Empty;
                FillElements();
            }
            finally { updating = false; }
        }

        private void Element_SelectionChanged(object sender,SelectionChangedEventArgs e)
        {
            if (updating || Options == null || !(ElementSelector.SelectedItem is ExtensionElementInfo element)) return;
            Options.ElementName = element.Name; ElementDescription.Text = element.Description;
        }

        // A typed name (an extension StartPage does not list).
        private void Element_LostFocus(object sender,RoutedEventArgs e)
        {
            if (updating || Options == null || ElementSelector.SelectedItem is ExtensionElementInfo) return;
            var typed = ElementSelector.Text?.Trim();
            if (!string.IsNullOrEmpty(typed)) Options.ElementName = typed;
        }

        private void Reset_Click(object sender,RoutedEventArgs e) => Options?.ResetOptions();
    }
}
