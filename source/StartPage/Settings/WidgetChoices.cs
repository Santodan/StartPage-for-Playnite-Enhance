using System;
using System.Collections.Generic;
using System.Linq;
using LandingPage.Models.Layout;
using LandingPage.ViewModels.Layout;

namespace LandingPage.Settings
{
    // General > Choose your widgets: which widgets the Add widget menu offers. Only the menu changes; widgets that are
    // already on a dashboard stay there and keep working. LandingPageSettings.HiddenWidgets holds the hidden ones.
    public sealed class WidgetChoice : ObservableObject
    {
        private readonly LandingPageSettings settings;
        private readonly string key;
        public string Name { get; }
        public string Description { get; }

        internal WidgetChoice(LandingPageSettings settings, StartPageViewArgs args)
        {
            this.settings = settings; key = WidgetChoices.Key(args.PluginId, args.ViewId);
            Name = args.Name; Description = args.Description;
        }

        internal string Key => key;
        public bool IsShown
        {
            get => !settings.HiddenWidgets.Contains(key);
            set
            {
                if (value == IsShown) return;
                if (value) settings.HiddenWidgets.Remove(key); else settings.HiddenWidgets.Add(key);
                OnPropertyChanged(nameof(IsShown));
            }
        }
    }

    public sealed class WidgetChoiceGroup
    {
        public string Name { get; internal set; }
        public IReadOnlyList<WidgetChoice> Widgets { get; internal set; }
    }

    public static class WidgetChoices
    {
        internal static string Key(Guid pluginId, string viewId) => pluginId + "/" + viewId;
        internal static bool IsHidden(LandingPageSettings settings, StartPageViewArgs args) => settings?.HiddenWidgets.Contains(Key(args.PluginId, args.ViewId)) == true;

        // The same groups as the Add widget menu; other extensions' widgets are listed under the extension's name.
        internal static List<WidgetChoiceGroup> Groups(LandingPageSettings settings, Dictionary<string, List<StartPageViewArgs>> providers, Guid ownId)
            => providers.SelectMany(provider => provider.Value.Where(args => args != null)
                .GroupBy(args => args.PluginId == ownId ? GridNodeViewModel.WidgetCategory(args.ViewId) : provider.Key)
                .OrderBy(group => GridNodeViewModel.CategoryOrder(group.Key))
                .Select(group => new WidgetChoiceGroup { Name = group.Key, Widgets = group.Select(args => new WidgetChoice(settings, args)).ToList() })).ToList();

        // Hides every listed widget that is on no dashboard page.
        internal static void HideUnused(LandingPageSettings settings, IEnumerable<WidgetChoiceGroup> groups)
        {
            var used = new HashSet<string>((settings.DashboardPages ?? Enumerable.Empty<Models.DashboardPage>()).Where(page => page?.Layout != null)
                .SelectMany(page => page.Layout.Enumerate()).Where(node => node.ViewProperties != null)
                .Select(node => Key(node.ViewProperties.PluginId, node.ViewProperties.ViewId)));
            foreach (var choice in groups.SelectMany(group => group.Widgets)) choice.IsShown = used.Contains(choice.Key);
        }

        internal static void ShowAll(IEnumerable<WidgetChoiceGroup> groups)
        {
            foreach (var choice in groups.SelectMany(group => group.Widgets)) choice.IsShown = true;
        }
    }
}
