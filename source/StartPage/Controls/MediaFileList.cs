using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace LandingPage.Controls
{
    // Step 25.7: an editable list of image, GIF and video files (and optionally folders), used by the background playlist
    // and by the "random file from a list" choice of intros and transitions. Add, remove and reorder; double-click opens
    // nothing, so the list is safe to use in Edit Mode.
    public class MediaFileList : StackPanel
    {
        public static readonly DependencyProperty ItemsProperty = DependencyProperty.Register(nameof(Items), typeof(ObservableCollection<string>), typeof(MediaFileList),
            new PropertyMetadata(null, (s, e) => ((MediaFileList)s).List.ItemsSource = e.NewValue as ObservableCollection<string>));
        public ObservableCollection<string> Items { get => (ObservableCollection<string>)GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
        public static readonly DependencyProperty AllowFoldersProperty = DependencyProperty.Register(nameof(AllowFolders), typeof(bool), typeof(MediaFileList),
            new PropertyMetadata(false, (s, e) => ((MediaFileList)s).AddFolderButton.Visibility = (bool)e.NewValue ? Visibility.Visible : Visibility.Collapsed));
        public bool AllowFolders { get => (bool)GetValue(AllowFoldersProperty); set => SetValue(AllowFoldersProperty, value); }

        public ListBox List { get; } = new ListBox { MinHeight = 60, MaxHeight = 180, SelectionMode = SelectionMode.Extended, Margin = new Thickness(0, 4, 0, 4) };
        public Button AddFilesButton { get; } = new Button { Content = "Add files...", Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 6, 4) };
        public Button AddFolderButton { get; } = new Button { Content = "Add folder...", Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 6, 4), Visibility = Visibility.Collapsed };
        public Button RemoveButton { get; } = new Button { Content = "Remove", Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 6, 4) };
        public Button UpButton { get; } = new Button { Content = "▲", ToolTip = "Move up", Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(0, 0, 4, 4) };
        public Button DownButton { get; } = new Button { Content = "▼", ToolTip = "Move down", Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(0, 0, 0, 4) };
        // Tests replace the dialogs.
        public Func<List<string>> PickFiles = () => LandingPageExtension.Instance?.PlayniteApi?.Dialogs?.SelectFiles(Utils.BackgroundMediaFiles.Filter);
        public Func<string> PickFolder = () => LandingPageExtension.Instance?.PlayniteApi?.Dialogs?.SelectFolder();

        public MediaFileList()
        {
            // Long paths are trimmed (full path in the tooltip) so the list never widens the editor.
            ScrollViewer.SetHorizontalScrollBarVisibility(List, ScrollBarVisibility.Disabled);
            var text = new FrameworkElementFactory(typeof(TextBlock));
            text.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding());
            text.SetBinding(ToolTipProperty, new System.Windows.Data.Binding());
            text.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
            List.ItemTemplate = new DataTemplate { VisualTree = text };
            List.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            Children.Add(List);
            var buttons = new WrapPanel();
            foreach (var button in new[] { AddFilesButton, AddFolderButton, RemoveButton, UpButton, DownButton }) buttons.Children.Add(button);
            Children.Add(buttons);
            AddFilesButton.Click += (s, e) => AddFiles(PickFiles?.Invoke());
            AddFolderButton.Click += (s, e) => { var folder = PickFolder?.Invoke(); if (!string.IsNullOrWhiteSpace(folder)) AddFiles(new List<string> { folder }); };
            RemoveButton.Click += (s, e) => RemoveSelected();
            UpButton.Click += (s, e) => MoveSelected(-1);
            DownButton.Click += (s, e) => MoveSelected(1);
            List.SelectionChanged += (s, e) => UpdateButtons();
            UpdateButtons();
        }

        public void AddFiles(IEnumerable<string> files)
        {
            var items = Items; if (items == null || files == null) return;
            foreach (var file in files.Where(file => !string.IsNullOrWhiteSpace(file)))
                if (!items.Any(item => string.Equals(item, file, StringComparison.OrdinalIgnoreCase))) items.Add(file);
            UpdateButtons();
        }

        public void RemoveSelected()
        {
            var items = Items; if (items == null) return;
            foreach (var item in List.SelectedItems.Cast<string>().ToList()) items.Remove(item);
            UpdateButtons();
        }

        public void MoveSelected(int offset)
        {
            var items = Items; if (items == null || !(List.SelectedItem is string item)) return;
            var index = items.IndexOf(item); var target = index + offset;
            if (index < 0 || target < 0 || target >= items.Count) return;
            items.Move(index, target); List.SelectedItem = item;
        }

        private void UpdateButtons()
        {
            var selected = List.SelectedItems.Count;
            RemoveButton.IsEnabled = selected > 0;
            UpButton.IsEnabled = DownButton.IsEnabled = selected == 1;
        }
    }
}
