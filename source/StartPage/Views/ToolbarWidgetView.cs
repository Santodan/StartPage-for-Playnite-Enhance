using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;
using LandingPage.Controls;
using LandingPage.Settings;
using LandingPage.ViewModels;
using LandingPage.ViewModels.Layout;

namespace LandingPage.Views
{
    public class ToolbarWidgetView : UserControl
    {
        public static readonly DependencyProperty SettingsProperty = DependencyProperty.Register(nameof(Settings), typeof(ToolbarWidgetSettings), typeof(ToolbarWidgetView),
            new PropertyMetadata(null, (sender, args) => ((ToolbarWidgetView)sender).AttachSettings()));
        public ToolbarWidgetSettings Settings { get => (ToolbarWidgetSettings)GetValue(SettingsProperty); set => SetValue(SettingsProperty, value); }
        private ToolbarWidgetSettings observedSettings;
        private readonly List<ToolbarEntry> observedEntries = new List<ToolbarEntry>();
        private System.Collections.ObjectModel.ObservableCollection<ToolbarEntry> observedItems;
        private readonly List<ToolbarGroup> observedGroups = new List<ToolbarGroup>();
        private System.Collections.ObjectModel.ObservableCollection<ToolbarGroup> groupCollection;
        private ContextMenu openNativeMenu;
        private bool renderPending;
        private readonly HashSet<string> reportedMissing = new HashSet<string>();
        private readonly HashSet<string> unresolvedNativeItems = new HashSet<string>();
        private readonly DispatcherTimer nativeRetryTimer;

        public ToolbarWidgetView()
        {
            // Only interactive items should claim the caption area. Marking the whole
            // widget as client content also swallows Playnite's drag/resize hit tests
            // across empty group space when the theme hides its title bar.
            WindowChrome.SetIsHitTestVisibleInChrome(this, false);
            SetResourceReference(ForegroundProperty, "TextBrush");
            var textStyle = new Style(typeof(TextBlock), TryFindResource("BaseTextBlockStyle") as Style);
            textStyle.Setters.Add(new Setter(TextBlock.ForegroundProperty, new DynamicResourceExtension("TextBrush")));
            Resources[typeof(TextBlock)] = textStyle;
            nativeRetryTimer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher) { Interval = TimeSpan.FromSeconds(1) };
            nativeRetryTimer.Tick += (sender, args) => RefreshPendingNative();
            Settings = new ToolbarWidgetSettings();
            SetBinding(SettingsProperty, new Binding("DataContext.GridNode.ViewProperties.ToolbarSettings")
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(GridNodeView), 1),
                FallbackValue = Settings, TargetNullValue = Settings
            });
            Utils.PageLife.Watch(this, () => { WatchShared(true); AttachSettings(); nativeRetryTimer.Start(); },
                () => { nativeRetryTimer.Stop(); WatchShared(false); DetachSettings(); notificationCloser.Detach(); if (openNativeMenu != null) openNativeMenu.IsOpen = false; });
        }

        protected override Size MeasureOverride(Size constraint)
        {
            if (Content is ScrollViewer viewer && viewer.Content is FrameworkElement layout)
                layout.MinHeight = double.IsInfinity(constraint.Height) ? 0 : Math.Max(0, constraint.Height - Padding.Top - Padding.Bottom);
            return base.MeasureOverride(constraint);
        }

        // Closes Playnite's notifications panel on outside clicks, Dismiss all, or when the last notification goes.
        internal readonly NotificationPanelCloser notificationCloser = new NotificationPanelCloser();
        // Shared toolbar: the settings this toolbar shows (its own, or the shared toolbar's) and what it watches.
        private LandingPageSettings watchedGlobal;
        private ToolbarWidgetSettings watchedOwn;
        private Guid OwnInstanceId()
        {
            DependencyObject current = this;
            while (current != null && !(current is GridNodeView)) current = VisualTreeHelper.GetParent(current);
            return ((current as FrameworkElement)?.DataContext as GridNodeViewModel)?.GridNode?.ViewProperties?.InstanceId ?? Guid.Empty;
        }
        private ToolbarWidgetSettings SourceSettings() => Models.SharedToolbar.Effective(LandingPageExtension.Instance?.Settings, Settings, OwnInstanceId());
        // Step 26.3: with the options of the shown page layout. Changes are watched on the source.
        private Models.WidgetOverride layoutLook; private int layoutLookVersion;
        internal ToolbarWidgetSettings EffectiveSettings() => SourceSettings() is ToolbarWidgetSettings source ? layoutLook == null ? source : layoutLook.Apply(source) : null;
        internal void UseLayoutLook(Models.WidgetOverride change)
        {
            if (change?.ChangesContent != true) change = null;
            if (ReferenceEquals(change, layoutLook) && (change?.Version ?? 0) == layoutLookVersion) return;
            layoutLook = change; layoutLookVersion = change?.Version ?? 0;
            ScheduleRender();
        }
        private void WatchShared(bool watch)
        {
            if (watchedGlobal != null) watchedGlobal.PropertyChanged -= GlobalChanged;
            if (watchedOwn != null) watchedOwn.PropertyChanged -= OwnChanged;
            watchedGlobal = null; watchedOwn = null;
            if (!watch) return;
            watchedGlobal = LandingPageExtension.Instance?.Settings; watchedOwn = Settings;
            if (watchedGlobal != null) watchedGlobal.PropertyChanged += GlobalChanged;
            if (watchedOwn != null) watchedOwn.PropertyChanged += OwnChanged;
        }
        private void GlobalChanged(object sender, PropertyChangedEventArgs args)
        {
            if (args.PropertyName == nameof(LandingPageSettings.UseSharedToolbar) || args.PropertyName == nameof(LandingPageSettings.SharedToolbarId)) AttachSettings();
        }
        private void OwnChanged(object sender, PropertyChangedEventArgs args)
        {
            if (args.PropertyName == nameof(ToolbarWidgetSettings.KeepOwnToolbar)) AttachSettings();
        }

        private void DetachSettings()
        {
            if (observedSettings != null)
            {
                observedSettings.PropertyChanged -= SettingChanged;
                observedSettings.NativeRefreshRequested -= NativeRefreshRequested;
            }
            if (observedItems != null) observedItems.CollectionChanged -= ItemsChanged;
            foreach (var item in observedEntries) item.PropertyChanged -= SettingChanged;
            if (groupCollection != null) groupCollection.CollectionChanged -= ItemsChanged;
            foreach (var group in observedGroups) group.PropertyChanged -= SettingChanged;
            observedGroups.Clear(); groupCollection = null;
            observedEntries.Clear(); observedItems = null; observedSettings = null;
        }
        private void AttachSettings()
        {
            nativeRetryTimer.Interval = TimeSpan.FromSeconds(1);
            DetachSettings();
            if (IsLoaded && !ReferenceEquals(watchedOwn, Settings)) WatchShared(true);
            observedSettings = SourceSettings();
            if (observedSettings != null)
            {
                observedSettings.PropertyChanged += SettingChanged;
                observedSettings.NativeRefreshRequested += NativeRefreshRequested;
                groupCollection = observedSettings.Groups;
                groupCollection.CollectionChanged += ItemsChanged;
                foreach (var group in groupCollection) { group.PropertyChanged += SettingChanged; observedGroups.Add(group); }
                observedItems = observedSettings.Items;
                observedItems.CollectionChanged += ItemsChanged;
                foreach (var item in observedItems.Where(item => item != null)) { item.PropertyChanged += SettingChanged; observedEntries.Add(item); }
            }
            ScheduleRender(false);
        }
        private void NativeRefreshRequested(object sender, EventArgs args) => ScheduleRender();

        private void RefreshPendingNative()
        {
            if (unresolvedNativeItems.Count == 0) return;
            var window = Window.GetWindow(this); if (window?.WindowState == WindowState.Minimized) return;
            // A missing extension stays missing: look for it less and less often, up to every 30 seconds.
            nativeRetryTimer.Interval = TimeSpan.FromSeconds(Math.Min(30, nativeRetryTimer.Interval.TotalSeconds * 1.5));
            var options = NativeToolbarCatalog.Discover(NativeToolbarCatalog.FindNativeTopPanel(window), window?.DataContext);
            // Only replace the rendered controls when a missing source becomes ready;
            // do not interrupt an open menu or search field on every timer tick.
            if (unresolvedNativeItems.Any(id => NativeToolbarCatalog.Resolve(options, id)?.NativeControl != null)) ScheduleRender();
        }

        private void ItemsChanged(object sender, NotifyCollectionChangedEventArgs args) => AttachSettings();
        private void SettingChanged(object sender, PropertyChangedEventArgs args)
        {
            if (args.PropertyName == nameof(ToolbarWidgetSettings.Items) || args.PropertyName == nameof(ToolbarWidgetSettings.Groups)) AttachSettings();
            else ScheduleRender();
        }
        // Step 26.2: back on the page, the toolbar that is still there is kept when nothing it was made from changed.
        private object shownState; private bool renderForced, usesCloser;
        private object State()
        {
            var settings = EffectiveSettings(); var signature = Models.SharedLibrary.Signature(settings); var host = Host(); var window = Window.GetWindow(this);
            return signature == null ? null : Tuple.Create(SourceSettings(), signature, host, host?.DataContext, window, NativeToolbarCatalog.FindNativeTopPanel(window), NativeToolbarCatalog.Version);
        }
        private void ScheduleRender(bool force = true)
        {
            renderForced |= force;
            if (renderPending) return;
            renderPending = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
            {
                renderPending = false;
                var forced = renderForced; renderForced = false;
                try { if (forced || usesCloser || shownState == null || !shownState.Equals(State())) RenderToolbar(); }
                catch (Exception ex)
                {
                    LandingPageExtension.logger.Warn(ex, "Unable to render toolbar widget.");
                    Content = new TextBlock { Text = "Toolbar unavailable. Reopen the page or check the Playnite log.", TextWrapping = TextWrapping.Wrap };
                }
            }));
        }
        // Window size button: built-in sizes, the user's custom sizes, then the custom size manager.
        internal ContextMenu WindowSizeMenu()
        {
            var window = Window.GetWindow(this) ?? Utils.IntroHost.MainWindow();
            var current = Utils.WindowSizer.CurrentPixels(window);
            var menu = new ContextMenu();
            Func<WindowSizePreset, MenuItem> item = preset =>
            {
                var entry = new MenuItem { Header = preset.Label, Tag = preset, IsCheckable = false,
                    IsChecked = !current.IsEmpty && Math.Abs(current.Width - preset.Width) <= 2 && Math.Abs(current.Height - preset.Height) <= 2 && window?.WindowState == WindowState.Normal };
                entry.Click += (sender, args) => ApplyWindowSize(window, preset);
                return entry;
            };
            foreach (var preset in WindowSizePreset.Defaults) menu.Items.Add(item(preset));
            var custom = LandingPageExtension.Instance?.Settings?.CustomWindowSizes;
            if (custom != null && custom.Count > 0) { menu.Items.Add(new Separator()); foreach (var preset in custom) menu.Items.Add(item(preset)); }
            menu.Items.Add(new Separator());
            var manage = new MenuItem { Header = "Add or manage custom sizes..." };
            manage.Click += (sender, args) => OpenWindowSizeDialog(window);
            menu.Items.Add(manage);
            return menu;
        }
        private void OpenWindowSizeMenu(Button button)
        {
            var menu = WindowSizeMenu();
            menu.PlacementTarget = button; menu.Placement = PlacementMode.Bottom; menu.IsOpen = true;
        }
        private void ApplyWindowSize(Window window, WindowSizePreset preset)
        {
            try
            {
                Utils.WindowSizer.Apply(window, preset.Width, preset.Height, out var shrunk);
                if (shrunk) LandingPageExtension.Instance?.PlayniteApi?.Notifications?.Add(new Playnite.SDK.NotificationMessage("StartPage.WindowSize",
                    $"{preset.Label} is larger than the screen, so Playnite's window was reduced to fit.", Playnite.SDK.NotificationType.Info));
            }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Unable to resize the Playnite window."); }
        }
        private static void SaveSettings()
        {
            var plugin = LandingPageExtension.Instance; if (plugin == null) return;
            if (plugin.startPageViewModel != null) plugin.startPageViewModel.SaveCurrentPage();
            else plugin.SavePluginSettings(plugin.Settings);
        }
        private void OpenWindowSizeDialog(Window window)
        {
            var plugin = LandingPageExtension.Instance; if (plugin?.Settings == null) return;
            var dialog = new WindowSizeDialog(plugin.Settings.CustomWindowSizes, () => window, SaveSettings);
            try
            {
                var host = plugin.PlayniteApi.Dialogs.CreateWindow(new Playnite.SDK.WindowCreationOptions { ShowCloseButton = true, ShowMaximizeButton = false, ShowMinimizeButton = false });
                host.Title = "Playnite window sizes"; host.Content = dialog; host.SizeToContent = SizeToContent.WidthAndHeight;
                host.Owner = window; host.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                host.ShowDialog();
            }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Unable to open the window size dialog."); }
        }

        private StartPageView Host()
        {
            DependencyObject current = this;
            while (current != null && !(current is StartPageView)) current = VisualTreeHelper.GetParent(current);
            return current as StartPageView;
        }

        // One dot per navigation page; the current page's dot is filled. A page's accent color tints its dot.
        private static FrameworkElement PageDots(StartPageViewModel model, string title, double fontSize)
        {
            var items = new ItemsControl { ToolTip = title, VerticalAlignment = VerticalAlignment.Center };
            if (model == null) { items.IsEnabled = false; return items; }
            var panel = new FrameworkElementFactory(typeof(StackPanel));
            panel.SetValue(StackPanel.OrientationProperty, Orientation.Horizontal);
            items.ItemsPanel = new ItemsPanelTemplate(panel);
            Action refresh = () =>
            {
                items.Items.Clear();
                foreach (var page in model.NavigationPages)
                {
                    var selected = page == model.SelectedPage;
                    var size = Math.Max(8, fontSize * 0.75);
                    var dot = new System.Windows.Shapes.Ellipse { Width = size, Height = size, StrokeThickness = 1.5 };
                    Brush brush = null;
                    if (!string.IsNullOrEmpty(page.AccentColor)) { try { brush = (Brush)new BrushConverter().ConvertFromString(page.AccentColor); } catch { brush = null; } }
                    if (brush == null) dot.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "TextBrush"); else dot.Stroke = brush;
                    if (selected) { if (brush == null) dot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, "TextBrush"); else dot.Fill = brush; }
                    else dot.Fill = Brushes.Transparent;
                    var target = page;
                    var button = new Button { Content = dot, ToolTip = page.DisplayName, Padding = new Thickness(4), Margin = new Thickness(1, 0, 1, 0),
                        Background = Brushes.Transparent, BorderThickness = new Thickness(0), Cursor = Cursors.Hand };
                    System.Windows.Automation.AutomationProperties.SetName(button, page.Name + (selected ? " (current page)" : ""));
                    WindowChrome.SetIsHitTestVisibleInChrome(button, true);
                    button.Click += async (sender, args) =>
                    {
                        try { if (model.CanChangePages) await model.SwitchPageAsync(target); }
                        catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Page dot navigation failed."); }
                    };
                    items.Items.Add(button);
                }
            };
            System.ComponentModel.PropertyChangedEventHandler changed = (sender, args) =>
            {
                if (args.PropertyName == nameof(model.NavigationPages) || args.PropertyName == nameof(model.SelectedPage)) items.Dispatcher.BeginInvoke(refresh);
            };
            items.Loaded += (sender, args) => { model.PropertyChanged -= changed; model.PropertyChanged += changed; refresh(); };
            items.Unloaded += (sender, args) => model.PropertyChanged -= changed;
            refresh();
            return items;
        }

        internal void RenderToolbar()
        {
            notificationCloser.Detach(); usesCloser = false; shownState = null;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var Settings = EffectiveSettings();
            if (Settings == null) return;
            if (openNativeMenu != null) openNativeMenu.IsOpen = false;
            var host = Host();
            var model = host?.DataContext as StartPageViewModel;
            var window = Window.GetWindow(this);
            var options = NativeToolbarCatalog.Discover(NativeToolbarCatalog.FindNativeTopPanel(window), window?.DataContext).ToDictionary(option => option.Id);
            var lookup = watch.ElapsedMilliseconds;
            var costs = new List<KeyValuePair<string, double>>();
            unresolvedNativeItems.Clear();
            var groups = Settings.Groups.Count == 0 ? new[] { new ToolbarGroup { Id = "main", Name = "Main" } } : Settings.Groups.ToArray();
            var panels = groups.ToDictionary(group => group.Id, group => new WrapPanel { Orientation = Settings.Orientation,
                HorizontalAlignment = group.Alignment, VerticalAlignment = group.VerticalAlignment });
            var panel = panels[groups[0].Id];
            foreach (var entry in Settings.Items.Where(entry => entry != null))
            {
                var began = watch.Elapsed.TotalMilliseconds;
                var option = NativeToolbarCatalog.Resolve(options.Values, entry.Id);
                if (option?.Id == "native.view-settings" && option.NativeControl?.ContextMenu == null) option = options["startpage.settings"];
                if (!string.IsNullOrEmpty(entry.Id) && (entry.Id.StartsWith("native.") || entry.Id.StartsWith("plugin.") || entry.Id.StartsWith("extension.") || entry.Id.StartsWith("sidebar."))
                    && option?.NativeControl == null) unresolvedNativeItems.Add(entry.Id);
                if (option == null && entry.Id?.StartsWith("extension.") == true && reportedMissing.Add(entry.Id))
                    LandingPageExtension.logger?.Debug("StartPage toolbar could not resolve " + entry.Id + "; discovered extension IDs: "
                        + string.Join(", ", options.Keys.Where(id => id.StartsWith("extension.") || id.StartsWith("plugin."))));
                option = option ?? new ToolbarOption { Id = entry.Id, Title = "Unavailable toolbar item", Glyph = "?" };
                var title = string.IsNullOrWhiteSpace(entry.Label) ? option.Title : entry.Label;
                FrameworkElement control;
                if (option.Kind == "separator")
                    control = new Border { Width = Settings.Orientation == Orientation.Horizontal ? 1 : double.NaN,
                        Height = Settings.Orientation == Orientation.Horizontal ? 24 : 1, Background = TryFindResource("TextBrush") as Brush ?? Brushes.Gray, Opacity = 0.4 };
                else if (option.Kind == "pages")
                {
                    var box = new ComboBox { MinWidth = 120, MaxWidth = 260, DisplayMemberPath = "DisplayName", ToolTip = title, FontSize = Settings.FontSize };
                    if (model != null)
                    {
                        // Pages hidden from navigation are left out (the current page always shows).
                        box.SetBinding(ItemsControl.ItemsSourceProperty, new Binding(nameof(model.NavigationPages)) { Source = model });
                        // The wheel over the closed selector switches pages.
                        box.PreviewMouseWheel += (sender, args) =>
                        {
                            if (box.IsDropDownOpen || !model.Settings.Settings.EnableMouseButtonPageNavigation) return;
                            var command = args.Delta > 0 ? model.PreviousPageCommand : model.NextPageCommand;
                            if (command.CanExecute(null)) command.Execute(null);
                            args.Handled = true;
                        };
                        box.SelectedValuePath = "Id";
                        box.SetBinding(Selector.SelectedValueProperty, new Binding(nameof(model.SelectedPageId)) { Source = model, Mode = BindingMode.TwoWay });
                        box.SetBinding(IsEnabledProperty, new Binding(nameof(model.CanChangePages)) { Source = model });
                    }
                    else box.IsEnabled = false;
                    control = box;
                }
                else if (option.Kind == "dots")
                    control = PageDots(model, title, Settings.FontSize);
                else if (option.Id == "page.edit" && model != null)
                {
                    var toggle = new ToggleButton { Content = ButtonContent(option, title), ToolTip = title + " (Ctrl+E)", Padding = new Thickness(8,4,8,4) };
                    toggle.SetBinding(ToggleButton.IsCheckedProperty, new Binding(nameof(model.IsEditMode)) { Source = model, Mode = BindingMode.OneWay });
                    toggle.Click += (sender, args) => model.ToggleEditModeCommand.Execute(null);
                    control = toggle;
                }
                else if (option.Kind == "search")
                {
                    var box = new TextBox { MinWidth = 160, MaxWidth = 300, ToolTip = title, FontSize = Settings.FontSize };
                    var source = option.NativeControl;
                    var property = source == null ? null : DependencyPropertyDescriptor.FromName("Text", source.GetType(), source.GetType())?.DependencyProperty;
                    var binding = property == null ? null : BindingOperations.GetBindingBase(source, property);
                    if (binding != null) box.SetBinding(TextBox.TextProperty, binding); else box.IsEnabled = false;
                    control = box;
                }
                else if (option.Id == "native.notifications" && model != null)
                {
                    // Step 25.11 (owner request): the badge sits on the bell's top-right corner, like on phones: a red dot, or a
                    // red pill with the count (99+ above 99), with a thin dark ring so it reads on any icon.
                    var content = new Grid();
                    content.Children.Add((UIElement)ButtonContent(option, title));
                    var asDot = Settings.NotificationBadgeStyle == NotificationBadgeStyle.Dot;
                    var count = new TextBlock { FontWeight = FontWeights.Bold, Foreground = Brushes.White, FontSize = Math.Max(9, Settings.FontSize * .7),
                        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = asDot ? new Thickness(0) : new Thickness(4,0,4,1) };
                    count.SetBinding(TextBlock.TextProperty, new Binding(nameof(model.NotificationCount)) { Source = model,
                        Converter = new NotificationBadgeTextConverter { BadgeStyle = Settings.NotificationBadgeStyle } });
                    var badge = new Border { Child = count, Background = new SolidColorBrush(Color.FromRgb(0xE5,0x39,0x35)), BorderBrush = new SolidColorBrush(Color.FromArgb(0xB0,0,0,0)),
                        BorderThickness = new Thickness(1.5), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false };
                    if (asDot) { badge.Width = badge.Height = 11; badge.CornerRadius = new CornerRadius(5.5); badge.Margin = new Thickness(0,-3,-4,0); }
                    else { badge.MinWidth = 18; badge.Height = 18; badge.CornerRadius = new CornerRadius(9); badge.Margin = new Thickness(0,-7,-10,0); }
                    var badgeStyle = new Style(typeof(Border));
                    var emptyBadge = new DataTrigger { Binding = new Binding(nameof(model.NotificationCount)) { Source = model }, Value = 0 };
                    emptyBadge.Setters.Add(new Setter(VisibilityProperty, Visibility.Collapsed));
                    badgeStyle.Triggers.Add(emptyBadge);
                    badge.Style = badgeStyle;
                    content.Children.Add(badge);
                    var bell = new ToggleButton { Content = content, ToolTip = title, Padding = new Thickness(8,4,8,4) };
                    bell.Command = new Playnite.SDK.RelayCommand(() => host.ToggleNotificationsAt(bell));
                    host.RegisterNotificationAnchor(bell);
                    bell.Loaded += (sender, args) => host.RegisterNotificationAnchor(bell);
                    bell.SetBinding(ToggleButton.IsCheckedProperty, new Binding(nameof(model.NotificationsOpen)) { Source = model, Mode = BindingMode.OneWay });
                    control = bell;
                }
                else if (option.Kind == "toggle")
                {
                    var toggle = new ToggleButton { Content = ButtonContent(option, title), ToolTip = title, Padding = new Thickness(8,4,8,4) };
                    var sourceToggle = option.NativeControl as ToggleButton;
                    toggle.IsChecked = sourceToggle?.IsChecked ?? false;
                    // Invoke the real native toggle so its handlers/panel logic also run.
                    toggle.Click += (sender, args) =>
                    {
                        if (sourceToggle != null)
                        {
                            sourceToggle.SetCurrentValue(ToggleButton.IsCheckedProperty, toggle.IsChecked);
                            sourceToggle.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, sourceToggle));
                            if (sourceToggle.Command?.CanExecute(sourceToggle.CommandParameter) == true) sourceToggle.Command.Execute(sourceToggle.CommandParameter);
                        }
                        else if (option.NativeModel != null)
                        {
                            var property = option.NativeModel.GetType().GetProperty(option.Id == "native.filters" ? "FilterPanelVisible" : "NotificationPanelVisible");
                            if (property?.CanWrite == true) property.SetValue(option.NativeModel, toggle.IsChecked == true);
                        }
                    };
                    if (sourceToggle != null) toggle.SetBinding(ToggleButton.IsCheckedProperty, new Binding(nameof(sourceToggle.IsChecked)) { Source = sourceToggle, Mode = BindingMode.OneWay });
                    else if (option.NativeModel != null) toggle.SetBinding(ToggleButton.IsCheckedProperty,
                        new Binding(option.Id == "native.filters" ? "FilterPanelVisible" : "NotificationPanelVisible") { Source = option.NativeModel, Mode = BindingMode.OneWay });
                    else toggle.IsEnabled = false;
                    if (option.Id == "native.notifications" && toggle.IsEnabled)
                    {
                        Action closePanel = () =>
                        {
                            if (sourceToggle != null)
                            {
                                if (sourceToggle.IsChecked != true) return;
                                sourceToggle.SetCurrentValue(ToggleButton.IsCheckedProperty, false);
                                sourceToggle.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent, sourceToggle));
                                if (sourceToggle.Command?.CanExecute(sourceToggle.CommandParameter) == true) sourceToggle.Command.Execute(sourceToggle.CommandParameter);
                            }
                            else
                            {
                                var property = option.NativeModel?.GetType().GetProperty("NotificationPanelVisible");
                                if (property?.CanWrite == true) property.SetValue(option.NativeModel, false);
                            }
                        };
                        var messages = LandingPageExtension.Instance?.PlayniteApi?.Notifications?.Messages as INotifyCollectionChanged;
                        usesCloser = true; notificationCloser.Attach(() => Window.GetWindow(toggle) ?? Application.Current?.MainWindow, toggle, closePanel, messages);
                    }
                    control = toggle;
                }
                else if (option.Kind == "status")
                {
                    var text = new TextBlock { FontSize = Settings.FontSize, MaxWidth = 300, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = title };
                    if (option.NativeControl is TextBlock source) text.SetBinding(TextBlock.TextProperty, new Binding(nameof(source.Text)) { Source = source });
                    else text.Text = "No active operation";
                    control = text;
                }
                else if (option.Kind == "progress")
                {
                    var progress = new ProgressBar { Width = 150, Height = 16, ToolTip = title };
                    if (option.NativeControl is ProgressBar source)
                    {
                        progress.SetBinding(RangeBase.ValueProperty, new Binding(nameof(source.Value)) { Source = source });
                        progress.SetBinding(RangeBase.MaximumProperty, new Binding(nameof(source.Maximum)) { Source = source });
                        progress.SetBinding(ProgressBar.IsIndeterminateProperty, new Binding(nameof(source.IsIndeterminate)) { Source = source });
                    }
                    else progress.IsEnabled = false;
                    control = progress;
                }
                else
                {
                    var button = new Button { Content = ButtonContent(option, title), ToolTip = title, Padding = new Thickness(8,4,8,4) };
                    if (option.Id == "page.previous") button.Command = model?.PreviousPageCommand;
                    else if (option.Id == "page.next") button.Command = model?.NextPageCommand;
                    else if (option.Id == "page.add") button.Command = model?.QuickAddPageCommand;
                    else if (option.Id == "page.remove") button.Command = model?.QuickRemovePageCommand;
                    else if (option.Id == "page.manage") button.Click += (sender, args) => host?.ShowPages();
                    else if (option.Id == "page.duplicate") button.Command = model?.DuplicatePageCommand;
                    else if (option.Id == "page.starter-update") button.Command = model?.UpdateCurrentStarterCommand;
                    else if (option.Id == "page.first") button.Command = model?.FirstPageCommand;
                    else if (option.Id == "page.last") button.Command = model?.LastPageCommand;
                    else if (option.Id == "profile.manage") button.Click += (sender, args) => host?.ShowProfiles();
                    else if (option.Id == "dashboard.settings") button.Click += (sender, args) => host?.ShowSettingsCenter();
                    else if (option.Id == "startpage.settings") button.Click += (sender, args) => LandingPageExtension.Instance?.OpenSettingsView();
                    else if (option.Id == "window.size") button.Click += (sender, args) => OpenWindowSizeMenu(button);
                    else if (option.Id == "app.restart") button.Click += (sender, args) => Utils.PlayniteRestart.Request(LandingPageExtension.Instance);
                    else if (option.Id == "window.minimize" || option.Id == "window.maximize" || option.Id == "window.close" || option.Id == "app.exit")
                    { var id = option.Id; button.Click += (sender, args) => Utils.PlayniteWindowCommands.Run(id, Window.GetWindow(button)); }
                    else if (!entry.IsExtension && option.NativeControl?.ContextMenu != null)
                        button.Click += (sender, args) => OpenMenu(option.NativeControl, button);
                    else if (option.Id == "native.update" && option.Command != null)
                    {
                        // Playnite only looks up the add-ons of its official list, so the extensions that check for themselves are asked
                        // too. They start first: Playnite's own check waits in a dialog.
                        button.Click += (sender, args) =>
                        {
                            _ = Utils.ExtensionUpdateChecks.RunAsync(LandingPageExtension.Instance?.PlayniteApi?.Addons?.Plugins);
                            if (option.Command.CanExecute(option.CommandParameter)) option.Command.Execute(option.CommandParameter);
                        };
                    }
                    else if (option.Command != null) { button.Command = option.Command; button.CommandParameter = option.CommandParameter; }

                    else button.IsEnabled = false;
                    if (option.Id?.StartsWith("page.") == true && model == null) button.IsEnabled = false;
                    if (entry.IsExtension)
                    {
                        button.Command = NativeToolbarCatalog.ExtensionCommand(option, entry.OpenMode);
                        button.CommandParameter = null;
                    }
                    control = button;
                }
                control.Margin = new Thickness(Settings.Spacing / 2);
                control.VerticalAlignment = VerticalAlignment.Center;
                // Step 25.7: the chosen button look (style, colors, padding, height, hover effect).
                if (control is ButtonBase styled) ToolbarButtonLook.Apply(styled, entry, Settings);
                WindowChrome.SetIsHitTestVisibleInChrome(control, control is Control);
                if (!control.IsEnabled && !(option.Id?.StartsWith("page.") ?? false))
                { control.ToolTip = title + (entry.IsExtension ? ": no extension page or enabled action is currently available." : ": unavailable in the current Playnite theme/context."); ToolTipService.SetShowOnDisabled(control, true); }
                (panels.TryGetValue(entry.GroupId ?? "main", out var groupPanel) ? groupPanel : panel).Children.Add(control);
                costs.Add(new KeyValuePair<string, double>(entry.Id, watch.Elapsed.TotalMilliseconds - began));
            }
            if (Settings.Items.Count == 0) panel.Children.Add(new TextBlock { Text = "Toolbar is empty. Add items in Appearance > Toolbar settings.", TextWrapping = TextWrapping.Wrap });
            var grid = new Grid();
            for (var i = 0; i < groups.Length; ++i)
            {
                var group = groups[i];
                var horizontal = Settings.Orientation == Orientation.Horizontal;
                var sizing = horizontal ? group.WidthSizing : group.HeightSizing;
                var size = horizontal ? group.Width : group.Height;
                var length = sizing == ToolbarGroupSizing.Fixed ? new GridLength(size + 2 * group.Margin)
                    : sizing == ToolbarGroupSizing.Content ? GridLength.Auto : new GridLength(group.Weight, GridUnitType.Star);
                if (horizontal) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = length });
                else grid.RowDefinitions.Add(new RowDefinition { Height = length });
                var border = new Border
                {
                    ClipToBounds = true, Child = panels[group.Id], Padding = new Thickness(group.Padding), Margin = new Thickness(group.Margin),
                    CornerRadius = new CornerRadius(group.CornerRadius), BorderThickness = new Thickness(group.BorderWidth),
                    BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(group.BorderColor)),
                    Background = group.ShowBackground ? new SolidColorBrush((Color)ColorConverter.ConvertFromString(group.Background)) { Opacity = group.BackgroundOpacity } : null,
                    HorizontalAlignment = group.WidthSizing == ToolbarGroupSizing.Fill ? HorizontalAlignment.Stretch : group.Alignment,
                    VerticalAlignment = group.HeightSizing == ToolbarGroupSizing.Fill ? VerticalAlignment.Stretch : group.VerticalAlignment
                };
                if (group.WidthSizing == ToolbarGroupSizing.Fixed) border.Width = group.Width;
                if (group.HeightSizing == ToolbarGroupSizing.Fixed) border.Height = group.Height;
                if (horizontal) Grid.SetColumn(border, i); else Grid.SetRow(border, i);
                grid.Children.Add(border);
            }
            FrameworkElement layout = grid; var made = watch.Elapsed.TotalMilliseconds;
            // Do not feed ActualHeight back into desired size: Auto dashboard rows must
            // be able to shrink after their content first renders off-tree.
            Content = new ScrollViewer { Content = layout, HorizontalContentAlignment = HorizontalAlignment.Stretch,
                VerticalContentAlignment = VerticalAlignment.Stretch, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Padding = new Thickness(0) };
            shownState = State();
            ExtensionDiagnostics.Record(LandingPageExtension.Instance, $"Toolbar render: items={Settings.Items.Count}; groups={Settings.Groups.Count}; attached={host != null}; loaded={IsLoaded}; bounds={ActualWidth:0.#}x{ActualHeight:0.#}; {watch.ElapsedMilliseconds} ms ({lookup} ms to find the buttons, {watch.Elapsed.TotalMilliseconds - made:0} ms to show them; slowest: {string.Join(", ", costs.OrderByDescending(cost => cost.Value).Take(4).Select(cost => $"{cost.Key} {cost.Value:0.#} ms"))}).");
        }

        private sealed class NotificationBadgeTextConverter : IValueConverter
        {
            public NotificationBadgeStyle BadgeStyle { get; set; }
            public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
                => BadgeStyle == NotificationBadgeStyle.Dot ? string.Empty : value is int number && number > 99 ? "99+" : value?.ToString();
            public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
                => Binding.DoNothing;
        }

        private object ButtonContent(ToolbarOption option, string title)
        {
            var Settings = EffectiveSettings() ?? this.Settings;
            var above = Settings.IconAboveLabel && Settings.ShowIcons && Settings.ShowLabels;
            var content = new StackPanel { Orientation = above ? Orientation.Vertical : Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            if (Settings.ShowIcons)
            {
                // Step 25.7: icon size, and the label under the icon.
                content.Children.Add(new ToolbarIcon { Option = option, Width = Settings.IconSize, Height = Settings.IconSize, HorizontalAlignment = HorizontalAlignment.Center });
            }
            if (Settings.ShowLabels || content.Children.Count == 0)
                content.Children.Add(new TextBlock { Text = title, FontSize = Settings.FontSize, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = content.Children.Count > 0 ? (above ? new Thickness(0,3,0,0) : new Thickness(6,0,0,0)) : new Thickness(0) });
            return content;
        }

        private void OpenMenu(FrameworkElement source, FrameworkElement anchor)
        {
            var menu = source.ContextMenu;
            if (menu == null) return;
            if (menu.IsOpen) menu.IsOpen = false;
            var previousTarget = menu.ReadLocalValue(ContextMenu.PlacementTargetProperty);
            var previousPlacement = menu.ReadLocalValue(ContextMenu.PlacementProperty);
            var previousContext = menu.ReadLocalValue(DataContextProperty);
            if (previousContext == DependencyProperty.UnsetValue) menu.SetCurrentValue(DataContextProperty, source.DataContext);
            menu.SetCurrentValue(ContextMenu.PlacementTargetProperty, anchor);
            menu.SetCurrentValue(ContextMenu.PlacementProperty, PlacementMode.Bottom);
            // IsOpen also changes when a queued popup is dismissed before it creates
            // a window; ContextMenu.Closed is not raised in that case.
            var isOpen = DependencyPropertyDescriptor.FromProperty(ContextMenu.IsOpenProperty, typeof(ContextMenu));
            EventHandler closed = null;
            closed = (sender, args) =>
            {
                if (menu.IsOpen) return;
                isOpen.RemoveValueChanged(menu, closed);
                Restore(menu, ContextMenu.PlacementTargetProperty, previousTarget);
                Restore(menu, ContextMenu.PlacementProperty, previousPlacement);
                Restore(menu, DataContextProperty, previousContext);
                openNativeMenu = null;
            };
            isOpen.AddValueChanged(menu, closed);
            openNativeMenu = menu;
            menu.IsOpen = true;
        }
        private static void Restore(DependencyObject target, DependencyProperty property, object value)
        {
            if (value == DependencyProperty.UnsetValue) target.ClearValue(property);
            else if (!(value is BindingExpressionBase)) target.SetCurrentValue(property, value);
        }
    }
}
