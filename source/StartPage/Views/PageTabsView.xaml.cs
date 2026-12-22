using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using LandingPage.Settings;
using LandingPage.Controls;
using LandingPage.Models;
using System;
using System.ComponentModel;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace LandingPage.Views
{
    public partial class PageTabsView : ListBox
    {
        public static readonly DependencyProperty OptionsProperty = DependencyProperty.Register(
            nameof(Options), typeof(PageTabsSettings), typeof(PageTabsView));
        public PageTabsSettings Options { get => (PageTabsSettings)GetValue(OptionsProperty); set => SetValue(OptionsProperty, value); }

        public static readonly DependencyProperty VerticalProperty = DependencyProperty.Register(
            nameof(Vertical), typeof(bool), typeof(PageTabsView), new PropertyMetadata(false, OrientationChanged));
        public static readonly DependencyProperty ShowIconsProperty = DependencyProperty.Register(
            nameof(ShowIcons), typeof(bool), typeof(PageTabsView), new PropertyMetadata(true));

        public bool Vertical { get => (bool)GetValue(VerticalProperty); set => SetValue(VerticalProperty, value); }
        public bool ShowIcons { get => (bool)GetValue(ShowIconsProperty); set => SetValue(ShowIconsProperty, value); }

        public PageTabsView()
        {
            Options = new PageTabsSettings();
            InitializeComponent();
            ScrollViewerHelper.SetUseHorizontalScrolling(this, true);
            Loaded += (sender, args) => RevealSelection();
            SelectionChanged += (sender, args) => RevealSelection();
        }

        public static PageTabsView CreateWidget()
        {
            var tabs = new PageTabsView();
            tabs.SetBinding(OptionsProperty, new Binding("DataContext.GridNode.ViewProperties.PageTabsSettings")
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(GridNodeView), 1),
                FallbackValue = tabs.Options
            });
            Binding Option(string property) => new Binding("Options." + property) { Source = tabs };
            tabs.SetBinding(VerticalProperty, Option(nameof(LandingPage.Settings.PageTabsSettings.Vertical)));
            tabs.SetBinding(ShowIconsProperty, Option(nameof(LandingPage.Settings.PageTabsSettings.ShowIcons)));
            tabs.SetBinding(FontSizeProperty, Option(nameof(LandingPage.Settings.PageTabsSettings.FontSize)));
            return tabs;
        }

        private static void OrientationChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            var tabs = (PageTabsView)sender;
            ScrollViewerHelper.SetUseHorizontalScrolling(tabs, !tabs.Vertical);
            tabs.RevealSelection();
        }

        private void RevealSelection()
        {
            if (IsLoaded && SelectedItem != null) ScrollIntoView(SelectedItem);
        }
    }

    // Keep ListBox selection and keyboard navigation. The visual button is checked
    // by the container, so clicking the active page cannot uncheck it.
    public sealed class PageTabSurface : Decorator
    {
        public static readonly DependencyProperty OptionsProperty = DependencyProperty.Register(
            nameof(Options), typeof(PageTabsSettings), typeof(PageTabSurface),
            new PropertyMetadata(null, (d, e) => ((PageTabSurface)d).Observe()));
        public PageTabsSettings Options { get => (PageTabsSettings)GetValue(OptionsProperty); set => SetValue(OptionsProperty, value); }

        private PageTabsSettings settings;
        private DashboardPage page;
        private ToolbarEntry entry;
        private bool queued;

        public PageTabSurface()
        {
            Loaded += (s, e) => Observe();
            Unloaded += (s, e) => Disconnect();
            DataContextChanged += (s, e) => Observe();
        }

        private void Disconnect()
        {
            if (settings != null) settings.PropertyChanged -= Changed;
            if (page != null) page.PropertyChanged -= Changed;
            if (entry != null) entry.PropertyChanged -= Changed;
            settings = null;
            page = null;
            entry = null;
        }

        private void Observe()
        {
            Disconnect();
            if (!IsLoaded || Options == null || !(DataContext is DashboardPage item)) return;
            settings = Options;
            page = item;
            settings.PropertyChanged += Changed;
            page.PropertyChanged += Changed;
            settings.Overrides?.TryGetValue(page.Id, out entry);
            if (entry != null) entry.PropertyChanged += Changed;
            RenderButton();
        }

        private void Changed(object sender, PropertyChangedEventArgs args)
        {
            if (sender == page && args.PropertyName != nameof(DashboardPage.DisplayName)) return;
            if (queued) return;
            queued = true;
            Dispatcher.BeginInvoke(new Action(() => { queued = false; Observe(); }));
        }

        private void RenderButton()
        {
            if (!(TemplatedParent is ListBoxItem item)) return;
            var tabs = ItemsControl.ItemsControlFromItemContainer(item) as PageTabsView;
            var button = new ToggleButton { Focusable = false, IsTabStop = false,
                Margin = new Thickness(settings.Spacing / 2), ToolTip = page.Name };
            if (settings.ButtonWidth > 0) button.Width = settings.ButtonWidth;
            button.SetBinding(ToggleButton.IsCheckedProperty, new Binding("IsSelected") { Source = item, Mode = BindingMode.OneWay });
            button.Click += (s, e) =>
            {
                item.Focus();
                item.IsSelected = true;
                button.GetBindingExpression(ToggleButton.IsCheckedProperty)?.UpdateTarget();
                e.Handled = true;
            };
            ToolbarButtonLook.Apply(button, entry, settings);
            var icon = (tabs?.ShowIcons ?? settings.ShowIcons) && !string.IsNullOrEmpty(page.Icon);
            var label = settings.ShowLabels || !icon;
            var above = icon && label && settings.IconAboveLabel;
            var content = new StackPanel { Orientation = above ? Orientation.Vertical : Orientation.Horizontal };
            if (icon) content.Children.Add(new TextBlock { Text = page.Icon, FontSize = settings.IconSize,
                VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center,
                Margin = !label ? new Thickness() : above ? new Thickness(0,0,0,4) : new Thickness(0,0,6,0) });
            if (label)
            {
                var text = new TextBlock { Text = string.IsNullOrWhiteSpace(entry?.Label) ? page.Name : entry.Label,
                    TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center };
                text.SetBinding(TextBlock.FontSizeProperty, new Binding("FontSize") { Source = tabs });
                content.Children.Add(text);
            }
            button.FontStyle = settings.Italic ? FontStyles.Italic : FontStyles.Normal;
            var style = new Style(typeof(StackPanel));
            style.Setters.Add(new Setter(TextBlock.FontWeightProperty, settings.Bold ? FontWeights.Bold : FontWeights.Normal));
            var selected = new DataTrigger { Binding = new Binding("IsSelected") { Source = item }, Value = true };
            if (!settings.Bold) selected.Setters.Add(new Setter(TextBlock.FontWeightProperty, FontWeights.SemiBold));
            if (settings.UseStateTextColors)
            {
                var hover = new DataTrigger { Binding = new Binding("IsMouseOver") { Source = button }, Value = true };
                hover.Setters.Add(new Setter(TextBlock.ForegroundProperty, new SolidColorBrush(ToolbarButtonLook.Parse(settings.HoverTextColor, Colors.White))));
                style.Triggers.Add(hover);
                selected.Setters.Add(new Setter(TextBlock.ForegroundProperty, new SolidColorBrush(ToolbarButtonLook.Parse(settings.SelectedTextColor, Colors.Black))));
            }
            style.Triggers.Add(selected);
            content.Style = style;
            button.Content = content;
            Child = button;
        }
    }
}
