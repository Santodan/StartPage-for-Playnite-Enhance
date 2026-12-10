using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using LandingPage.Models;
using LandingPage.Settings;

namespace LandingPage.Views
{
    // Step 25.6: Notes / checklist widget. Tick, add, rename (double-click) and remove items on the dashboard,
    // or write free notes; changes are saved a moment later with the page layout.
    public sealed class NotesWidgetView : UserControl
    {
        public static readonly DependencyProperty SettingsProperty = DependencyProperty.Register(nameof(Settings), typeof(NotesWidgetSettings), typeof(NotesWidgetView), new PropertyMetadata(null, (s, e) => ((NotesWidgetView)s).Attach()));
        public NotesWidgetSettings Settings { get => (NotesWidgetSettings)GetValue(SettingsProperty); set => SetValue(SettingsProperty, value); }
        private NotesWidgetSettings observed;
        private System.Collections.ObjectModel.ObservableCollection<NoteItem> items;
        private readonly HashSet<NoteItem> watched = new HashSet<NoteItem>();
        private readonly DispatcherTimer saveTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        private bool pending, editing;
        internal TextBox AddBox { get; private set; }
        internal TextBox NotesBox { get; private set; }
        internal StackPanel List { get; private set; }
        internal TextBlock Counter { get; private set; }
        // Test hook: counts saves instead of writing the plugin settings.
        public static Action SaveOverride { get; set; }

        public NotesWidgetView()
        {
            SetResourceReference(ForegroundProperty, "TextBrush");
            Settings = new NotesWidgetSettings();
            SetBinding(SettingsProperty, new Binding("DataContext.GridNode.ViewProperties.NotesSettings") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(GridNodeView), 1), FallbackValue = Settings, TargetNullValue = Settings });
            saveTimer.Tick += (s, e) => { saveTimer.Stop(); Save(); };
            Loaded += (s, e) => { Attach(); Render(); };
            Unloaded += (s, e) => { Detach(); if (saveTimer.IsEnabled) { saveTimer.Stop(); Save(); } };
        }

        private void Detach()
        {
            if (observed != null) observed.PropertyChanged -= Changed;
            if (items != null) items.CollectionChanged -= ItemsChanged;
            foreach (var item in watched) item.PropertyChanged -= ItemChanged;
            watched.Clear(); observed = null; items = null;
        }

        private void Attach()
        {
            Detach(); if (!IsLoaded || Settings == null) return;
            observed = Settings; observed.PropertyChanged += Changed;
            items = observed.Items; items.CollectionChanged += ItemsChanged;
            foreach (var item in observed.Items) if (item != null && watched.Add(item)) item.PropertyChanged += ItemChanged;
            Schedule();
        }

        private void Changed(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(NotesWidgetSettings.Items)) Attach();
            if (e.PropertyName == nameof(NotesWidgetSettings.NotesText)) { QueueSave(); if (NotesBox != null && NotesBox.Text == observed?.NotesText) return; }
            Schedule();
        }
        private void ItemsChanged(object sender, NotifyCollectionChangedEventArgs e) { Attach(); QueueSave(); }
        private void ItemChanged(object sender, PropertyChangedEventArgs e) { QueueSave(); Schedule(); }

        private void QueueSave() { saveTimer.Stop(); saveTimer.Start(); }
        private void Save()
        {
            if (SaveOverride != null) { SaveOverride(); return; }
            try { var plugin = LandingPageExtension.Instance; if (plugin?.SettingsViewModel?.Settings != null) plugin.SavePluginSettings(plugin.SettingsViewModel.Settings); }
            catch (Exception ex) { LandingPageExtension.logger?.Error(ex, "Saving notes failed."); }
        }

        private void Schedule()
        {
            if (!IsLoaded || pending || editing) return; pending = true;
            Dispatcher.BeginInvoke(new Action(() => { pending = false; if (IsLoaded && !editing) Render(); }), DispatcherPriority.Background);
        }

        private Brush TextColor(NotesWidgetSettings options)
        {
            if (!options.UseCustomColor) return null;
            try { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(options.Color)); } catch (FormatException) { return null; }
        }

        private void StyleControl(Control control, NotesWidgetSettings options, Brush brush)
        {
            control.FontSize = options.FontSize; control.FontWeight = options.Bold ? FontWeights.Bold : FontWeights.Normal; control.FontStyle = options.Italic ? FontStyles.Italic : FontStyles.Normal;
            var font = TextPlaceholders.Font(options.FontFamily); if (font != null) control.FontFamily = font;
            if (brush != null) control.Foreground = brush; else control.SetResourceReference(ForegroundProperty, "TextBrush");
        }
        private TextBlock Text(string text, NotesWidgetSettings options, Brush brush)
        {
            var block = new TextBlock { Text = text, FontSize = options.FontSize, FontWeight = options.Bold ? FontWeights.Bold : FontWeights.Normal, FontStyle = options.Italic ? FontStyles.Italic : FontStyles.Normal, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
            var font = TextPlaceholders.Font(options.FontFamily); if (font != null) block.FontFamily = font;
            if (brush != null) block.Foreground = brush; else block.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            return block;
        }

        internal void Render()
        {
            var options = Settings; if (options == null) return;
            var brush = TextColor(options);
            var root = new DockPanel { Margin = new Thickness(options.Padding), LastChildFill = true };
            AddBox = null; NotesBox = null; List = null; Counter = null;
            if (options.Mode == NotesMode.Notes)
            {
                NotesBox = new TextBox { Text = options.NotesText, AcceptsReturn = true, AcceptsTab = true, TextWrapping = TextWrapping.Wrap, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, IsReadOnly = !options.AllowEditing, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0) };
                StyleControl(NotesBox, options, brush);
                NotesBox.TextChanged += (s, e) => { if (Settings != null && Settings.NotesText != NotesBox.Text) Settings.NotesText = NotesBox.Text; };
                root.Children.Add(NotesBox); Content = root; return;
            }
            var total = options.Items.Count; var done = options.Items.Count(item => item.Done);
            if (options.ShowCounter && total > 0)
            {
                Counter = Text(done + " of " + total + " done", options, brush); Counter.Opacity = .7; Counter.FontSize = Math.Max(8, options.FontSize * .85); Counter.Margin = new Thickness(0, 0, 0, 6);
                DockPanel.SetDock(Counter, Dock.Top); root.Children.Add(Counter);
            }
            if (options.AllowEditing && options.ShowAddBox)
            {
                var host = new Grid { Margin = new Thickness(0, 6, 0, 0) };
                AddBox = new TextBox { VerticalContentAlignment = VerticalAlignment.Center };
                var hint = Text(options.Placeholder, options, brush); hint.Opacity = .5; hint.IsHitTestVisible = false; hint.Margin = new Thickness(6, 0, 0, 0); hint.TextWrapping = TextWrapping.NoWrap; hint.TextTrimming = TextTrimming.CharacterEllipsis;
                AddBox.FontSize = options.FontSize;
                AddBox.TextChanged += (s, e) => hint.Visibility = AddBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
                AddBox.KeyDown += (s, e) => { if (e.Key == Key.Enter && Settings?.Add(AddBox.Text) != null) { AddBox.Text = string.Empty; e.Handled = true; Dispatcher.BeginInvoke(new Action(() => AddBox?.Focus()), DispatcherPriority.Input); } };
                host.Children.Add(AddBox); host.Children.Add(hint);
                DockPanel.SetDock(host, Dock.Bottom); root.Children.Add(host);
            }
            List = new StackPanel();
            IEnumerable<NoteItem> shown = options.Items.Where(item => item != null);
            if (options.DoneHandling == NotesDoneHandling.Hide) shown = shown.Where(item => !item.Done);
            else if (options.DoneHandling == NotesDoneHandling.MoveToBottom) shown = shown.OrderBy(item => item.Done ? 1 : 0);
            foreach (var item in shown.ToList()) List.Children.Add(Row(item, options, brush));
            if (List.Children.Count == 0)
            {
                var empty = Text(total == 0 ? (options.AllowEditing ? "No items yet." : "No items yet. Add them in this widget's settings.") : "Everything is done.", options, brush); empty.Opacity = .6;
                List.Children.Add(empty);
            }
            root.Children.Add(new ScrollViewer { Content = List, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
            Content = root;
        }

        private FrameworkElement Row(NoteItem item, NotesWidgetSettings options, Brush brush)
        {
            var row = new Grid { Margin = new Thickness(0, 0, 0, options.ItemSpacing), Background = Brushes.Transparent, Tag = item };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); row.ColumnDefinitions.Add(new ColumnDefinition()); row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var check = new CheckBox { IsChecked = item.Done, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0), IsEnabled = options.AllowEditing, Focusable = options.AllowEditing };
            check.Checked += (s, e) => item.Done = true; check.Unchecked += (s, e) => item.Done = false;
            row.Children.Add(check);
            var label = Text(item.Text, options, brush); Grid.SetColumn(label, 1);
            if (item.Done) { label.Opacity = options.DoneOpacity; if (options.StrikeDone) label.TextDecorations = TextDecorations.Strikethrough; }
            if (options.AllowEditing)
            {
                label.ToolTip = "Double-click to rename";
                label.MouseLeftButtonDown += (s, e) => { if (e.ClickCount == 2) { BeginRename(row, label, item, options); e.Handled = true; } };
            }
            row.Children.Add(label);
            if (options.AllowEditing && options.ShowDeleteButtons)
            {
                var remove = new Button { Content = "✕", ToolTip = "Remove", Padding = new Thickness(6, 0, 6, 0), MinWidth = 0, MinHeight = 0, Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, Opacity = 0, Focusable = false };
                remove.Click += (s, e) => Settings?.Items.Remove(item);
                row.MouseEnter += (s, e) => remove.Opacity = 1; row.MouseLeave += (s, e) => remove.Opacity = 0;
                Grid.SetColumn(remove, 2); row.Children.Add(remove);
            }
            return row;
        }

        private void BeginRename(Grid row, TextBlock label, NoteItem item, NotesWidgetSettings options)
        {
            editing = true;
            var box = new TextBox { Text = item.Text, FontSize = options.FontSize, VerticalContentAlignment = VerticalAlignment.Center };
            Grid.SetColumn(box, 1); label.Visibility = Visibility.Collapsed; row.Children.Add(box);
            var finished = false;
            Action<bool> finish = keep =>
            {
                if (finished) return; finished = true; editing = false;
                var text = box.Text.Trim();
                if (keep && text.Length > 0 && text != item.Text) item.Text = text; else Schedule();
            };
            box.KeyDown += (s, e) => { if (e.Key == Key.Enter) { finish(true); e.Handled = true; } else if (e.Key == Key.Escape) { finish(false); e.Handled = true; } };
            box.LostKeyboardFocus += (s, e) => finish(true);
            box.Loaded += (s, e) => { box.Focus(); box.SelectAll(); };
        }
    }
}
