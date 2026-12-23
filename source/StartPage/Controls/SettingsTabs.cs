using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace LandingPage.Controls
{
    // Step 25.6: tabbed pages for widget editors, drawn like the shelf, Featured game, statistics and achievement
    // editors (underlined tabs, or rounded pills for sub-tabs). Children that are SettingsPage become tabs;
    // the editor reopens on the last page used for the same Key until Playnite restarts.
    public class SettingsTabs : StackPanel
    {
        private static readonly Dictionary<string,string> lastPages = new Dictionary<string,string>(StringComparer.Ordinal);
        private static Style tabStyle, pillStyle;
        public static readonly DependencyProperty KeyProperty = DependencyProperty.Register(nameof(Key),typeof(string),typeof(SettingsTabs),new PropertyMetadata(null));
        public string Key { get => (string)GetValue(KeyProperty); set => SetValue(KeyProperty,value); }
        public static readonly DependencyProperty PillsProperty = DependencyProperty.Register(nameof(Pills),typeof(bool),typeof(SettingsTabs),new PropertyMetadata(false));
        public bool Pills { get => (bool)GetValue(PillsProperty); set => SetValue(PillsProperty,value); }
        private readonly WrapPanel strip = new WrapPanel();
        private readonly List<SettingsPage> pages = new List<SettingsPage>();
        private readonly List<RadioButton> tabs = new List<RadioButton>();
        private readonly string group = "SettingsTabs" + Guid.NewGuid().ToString("N");
        public IReadOnlyList<SettingsPage> Pages => pages;
        public IReadOnlyList<RadioButton> Tabs => tabs;
        public string CurrentPage { get; private set; }
        public event EventHandler PageChanged;

        protected override void OnInitialized(EventArgs e)
        {
            base.OnInitialized(e);
            pages.AddRange(Children.OfType<SettingsPage>());
            foreach (var page in pages)
            {
                var tab = new RadioButton { Content = page.Header, Tag = page, GroupName = group, Style = Pills ? PillStyle : TabStyle, ToolTip = string.IsNullOrEmpty(page.Tip) ? null : page.Tip };
                tab.Checked += (s,a) => { if (CurrentPage != page.Header) ShowPage(page.Header); };
                tabs.Add(tab); strip.Children.Add(tab);
            }
            FrameworkElement header = strip;
            if (Pills) strip.Margin = new Thickness(0,2,0,8);
            else { var border = new Border { BorderThickness = new Thickness(0,0,0,1), Margin = new Thickness(0,0,0,8), Child = strip }; border.SetResourceReference(Border.BorderBrushProperty,"NormalBorderBrush"); header = border; }
            Children.Insert(0,header);
            // Step 25.13: a section opened on a hidden tab (from code, a shortcut or a test) brings its tab forward.
            AddHandler(Expander.ExpandedEvent,new RoutedEventHandler((s,a) =>
            {
                for (var node = a.OriginalSource as DependencyObject; node != null && !ReferenceEquals(node,this); node = LogicalTreeHelper.GetParent(node) ?? (node is Visual || node is System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(node) : null))
                    if (node is SettingsPage page && pages.Contains(page)) { if (page.Header != CurrentPage) ShowPage(page.Header); return; }
            }));
            string last = null;
            if (!string.IsNullOrEmpty(Key)) lastPages.TryGetValue(Key,out last);
            ShowPage(last);
        }

        // Shows the page with this header (or the first page when there is none).
        public void ShowPage(string header)
        {
            // A page turned off on its own cannot be shown; when the whole editor is off, every page can still be looked at.
            var page = pages.FirstOrDefault(item => item.Header == header && (item.IsEnabled || !IsEnabled)) ?? pages.FirstOrDefault();
            if (page == null) return;
            CurrentPage = page.Header;
            if (!string.IsNullOrEmpty(Key)) lastPages[Key] = page.Header;
            foreach (var item in pages) item.Visibility = ReferenceEquals(item,page) ? Visibility.Visible : Visibility.Collapsed;
            foreach (var tab in tabs) if (ReferenceEquals(tab.Tag,page) && tab.IsChecked != true) tab.IsChecked = true;
            PageChanged?.Invoke(this,EventArgs.Empty);
        }

        internal static void ForgetLastPages() => lastPages.Clear();

        private static Style TabStyle => tabStyle ?? (tabStyle = Parse(
            "<Grid Background='Transparent'><Border x:Name='Fill' CornerRadius='6,6,0,0' Background='{DynamicResource TextBrush}' Opacity='0'/>" +
            "<ContentPresenter x:Name='Label' Margin='9,6' HorizontalAlignment='Center' TextElement.Foreground='{TemplateBinding Foreground}'/>" +
            "<Border x:Name='Underline' Height='3' VerticalAlignment='Bottom' CornerRadius='1.5' Background='{DynamicResource GlyphBrush}' Visibility='Collapsed'/></Grid>",
            "<Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Fill' Property='Opacity' Value='.07'/></Trigger>" +
            "<Trigger Property='IsChecked' Value='True'><Setter TargetName='Fill' Property='Opacity' Value='.12'/><Setter TargetName='Underline' Property='Visibility' Value='Visible'/><Setter TargetName='Label' Property='TextElement.FontWeight' Value='SemiBold'/></Trigger>",
            "0,0,2,0"));
        private static Style PillStyle => pillStyle ?? (pillStyle = Parse(
            "<Grid Background='Transparent'><Border x:Name='Fill' CornerRadius='10' Background='{DynamicResource TextBrush}' Opacity='0.06'/>" +
            "<Border x:Name='Outline' CornerRadius='10' BorderThickness='1' BorderBrush='{DynamicResource GlyphBrush}' Visibility='Collapsed'/>" +
            "<ContentPresenter x:Name='Label' Margin='10,3' HorizontalAlignment='Center' TextElement.Foreground='{TemplateBinding Foreground}'/></Grid>",
            "<Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Fill' Property='Opacity' Value='.12'/></Trigger>" +
            "<Trigger Property='IsChecked' Value='True'><Setter TargetName='Fill' Property='Opacity' Value='.16'/><Setter TargetName='Outline' Property='Visibility' Value='Visible'/><Setter TargetName='Label' Property='TextElement.FontWeight' Value='SemiBold'/></Trigger>" +
            "<Trigger Property='IsEnabled' Value='False'><Setter TargetName='Label' Property='Opacity' Value='.45'/></Trigger>",
            "0,0,4,4"));
        private static Style Parse(string template,string triggers,string margin) => (Style)XamlReader.Parse(
            "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='RadioButton'>" +
            "<Setter Property='Foreground' Value='{DynamicResource TextBrush}'/><Setter Property='Cursor' Value='Hand'/><Setter Property='Margin' Value='" + margin + "'/>" +
            "<Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RadioButton'>" + template +
            "<ControlTemplate.Triggers>" + triggers + "</ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>");
    }

    // One page of a SettingsTabs editor.
    public class SettingsPage : StackPanel
    {
        public static readonly DependencyProperty HeaderProperty = DependencyProperty.Register(nameof(Header),typeof(string),typeof(SettingsPage),new PropertyMetadata(null));
        public string Header { get => (string)GetValue(HeaderProperty); set => SetValue(HeaderProperty,value); }
        public static readonly DependencyProperty TipProperty = DependencyProperty.Register(nameof(Tip),typeof(string),typeof(SettingsPage),new PropertyMetadata(null));
        public string Tip { get => (string)GetValue(TipProperty); set => SetValue(TipProperty,value); }
        // Brings this page forward, also when it is inside another tabbed page.
        public void Open()
        {
            for (DependencyObject node = this; node != null; node = LogicalTreeHelper.GetParent(node) ?? (node is Visual ? VisualTreeHelper.GetParent(node) : null))
                if (node is SettingsPage page && page.Parent is SettingsTabs tabs) tabs.ShowPage(page.Header);
        }
    }

    // Section heading inside an editor page (same look as the statistics and achievement editors).
    public class SettingsHeading : TextBlock
    {
        public SettingsHeading() { FontWeight = FontWeights.SemiBold; Margin = new Thickness(0,10,0,4); TextWrapping = TextWrapping.Wrap; SetResourceReference(ForegroundProperty,"TextBrush"); }
    }
}
