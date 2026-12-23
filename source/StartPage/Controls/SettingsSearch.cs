using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace LandingPage.Controls
{
    // Editors with their own tab strip (Featured game, Game details, Library statistics, Achievements): each page element names
    // the page(s) it belongs to in its Tag.
    internal interface ISearchableSettingsPages
    {
        string CurrentPage { get; }
        IEnumerable<FrameworkElement> SearchPages { get; }
        void ShowPage(string page);
    }

    // Step 25.17: the search of the extension settings, shared with the widget settings: words on a page, and bringing the first
    // page with every word forward (also inside nested tabs).
    internal static class SettingsSearch
    {
        internal static string[] Words(string query) => (query ?? string.Empty).Split(new[] { ' ' },StringSplitOptions.RemoveEmptyEntries);

        // Words shown on a settings page: headings, labels, check box texts, choices, hints and tooltips.
        internal static string PageText(DependencyObject page,string header)
        {
            var text = new StringBuilder(); text.Append(header).Append(' ');
            var visited = new HashSet<object>();
            void Walk(object node,int depth)
            {
                if (node == null || depth > 80 || !visited.Add(node)) return;
                if (node is string value) { text.Append(value).Append(' '); return; }
                if (!(node is DependencyObject element)) return;
                foreach (var name in new[] { "Text","Label","Header","Content","ToolTip" })
                {
                    var property = element.GetType().GetProperty(name);
                    if (property?.GetIndexParameters().Length == 0 && property.GetValue(element) is string found) text.Append(found).Append(' ');
                }
                foreach (var child in Below(element)) Walk(child,depth + 1);
            }
            foreach (var part in (page as ContentControl)?.Content is object content ? new[] { content } : new object[] { page }) Walk(part,0);
            return text.ToString();
        }

        // Editors inside a data template are only in the visual tree.
        private static IEnumerable<object> Below(DependencyObject element)
        {
            var children = LogicalTreeHelper.GetChildren(element).Cast<object>().ToList();
            if (element is ContentPresenter || element is ContentControl control && control.ContentTemplate != null)
                for (var index = 0; index < System.Windows.Media.VisualTreeHelper.GetChildrenCount(element); index++) children.Add(System.Windows.Media.VisualTreeHelper.GetChild(element,index));
            return children;
        }

        internal static bool Matches(DependencyObject page,string header,string[] words)
        {
            if (words.Length == 0) return true;
            var text = PageText(page,header);
            return words.All(word => text.IndexOf(word,StringComparison.CurrentCultureIgnoreCase) >= 0);
        }

        // The match can be on a tab that is not in front: brings the first one with every word forward, at every level.
        internal static void OpenMatch(DependencyObject root,string[] words)
        {
            var visited = new HashSet<object>();
            void Open(DependencyObject node)
            {
                if (node == null || !visited.Add(node)) return;
                if (node is SettingsTabs tabs)
                {
                    foreach (var tab in tabs.Tabs) tab.Opacity = words.Length == 0 || Matches((SettingsPage)tab.Tag,((SettingsPage)tab.Tag).Header,words) ? 1 : .4;
                    if (words.Length > 0)
                    {
                        var match = tabs.Pages.FirstOrDefault(page => page.Header == tabs.CurrentPage && Matches(page,page.Header,words)) ?? tabs.Pages.FirstOrDefault(page => Matches(page,page.Header,words));
                        if (match == null) return;
                        if (match.Header != tabs.CurrentPage) tabs.ShowPage(match.Header);
                        node = match;
                    }
                }
                else if (node is ISearchableSettingsPages editor && words.Length > 0)
                {
                    bool Shown(FrameworkElement page) => ((page.Tag as string) ?? string.Empty).Split(' ').Contains(editor.CurrentPage);
                    var pages = editor.SearchPages.Where(page => !string.IsNullOrEmpty(page.Tag as string)).ToList();
                    var match = pages.FirstOrDefault(page => Shown(page) && Matches(page,null,words)) ?? pages.FirstOrDefault(page => Matches(page,null,words));
                    if (match == null) return;
                    if (!Shown(match)) editor.ShowPage(((string)match.Tag).Split(' ')[0]);
                    node = match;
                }
                foreach (var child in Below(node).OfType<DependencyObject>().ToList()) Open(child);
            }
            Open(root);
        }
    }
}
