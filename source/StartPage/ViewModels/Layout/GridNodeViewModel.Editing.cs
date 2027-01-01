using LandingPage.Models;
using LandingPage.Models.Layout;
using LandingPage.Views;
using Newtonsoft.Json;
using Playnite.SDK;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace LandingPage.ViewModels.Layout
{
    // Step 25.1 Edit Mode additions: exact sizes, size limits, responsive hiding, names, locking, split into several
    // panels, copy/paste/duplicate widgets, move/copy to another page, drop zones and undo checkpoints.
    public partial class GridNodeViewModel
    {
        public ICommand AddLayersCommand { get; private set; }
        public ICommand ConvertBrowserCommand { get; private set; }
        public ICommand LayerPanelCommand { get; private set; }
        public ICommand LayerOverCommand { get; private set; }
        public ICommand ToggleBackgroundEditingCommand { get; private set; }
        public ICommand LayerSettingsCommand { get; private set; }
        public ICommand PanelPropertiesCommand { get; private set; }
        public ICommand UseCurrentWidthCommand { get; private set; }
        public ICommand UseCurrentHeightCommand { get; private set; }
        // Opens the panel properties editor (StartPageView listens).
        public static event Action<GridNodeViewModel> PanelPropertiesRequested;
        public ICommand ProportionalSizeCommand { get; private set; }
        public ICommand FixedSizeCommand { get; private set; }
        public ICommand FitContentSizeCommand { get; private set; }
        public ICommand DistributeEvenlyCommand { get; private set; }
        public ICommand ToggleLockCommand { get; private set; }
        public ICommand SplitIntoCommand { get; private set; }
        public ICommand CopyWidgetCommand { get; private set; }
        public ICommand CutWidgetCommand { get; private set; }
        public ICommand PasteWidgetCommand { get; private set; }
        public ICommand DuplicateWidgetCommand { get; private set; }
        public ICommand CopyAppearanceCommand { get; private set; }
        public ICommand PasteAppearanceCommand { get; private set; }
        public ICommand SwapWithPreviousCommand { get; private set; }
        public ICommand SwapWithNextCommand { get; private set; }

        public sealed class PageTarget
        {
            public string Name { get; set; }
            public ICommand Command { get; set; }
        }
        public IEnumerable<PageTarget> MoveToPageTargets => PageTargets(false);
        public IEnumerable<PageTarget> CopyToPageTargets => PageTargets(true);

        private static string clipboardWidget;
        private static string clipboardShelves;
        // Cut in an extra page layout: pasting there puts the same widget back instead of adding a copy to the page.
        private static Guid? cutWidget;
        private static string clipboardAppearance;
        public static bool HasClipboardWidget => clipboardWidget != null;

        private string dropZone = string.Empty;
        // Drop target shown while dragging a widget over this panel: Center (swap), Left/Right/Top/Bottom (insert beside).
        public string DropZone { get => dropZone; set { if (value != dropZone) SetValue(ref dropZone, value ?? string.Empty); } }
        private bool isHighlighted;
        // Briefly true when the panel is picked in the layout outline.
        public bool IsHighlighted { get => isHighlighted; set { if (value != isHighlighted) SetValue(ref isHighlighted, value); } }
        private bool isHiddenBySize;
        // True while a responsive rule hides this panel (it stays visible, marked, in Edit Mode).
        public bool IsHiddenBySize { get => isHiddenBySize; private set { if (value != isHiddenBySize) SetValue(ref isHiddenBySize, value); } }

        public bool IsLocked => GridNode?.Locked == true;
        public bool CanResize => Parent != null && !IsLocked && !(IsBackgroundLayer && Parent.IsStackedGroup);

        // ----- Layers: a group with one panel behind the others -----
        public bool IsLayerGroup => GridNode?.BackgroundChild != null;
        // The background takes no space of its own, so Edit Mode shows the real stack and edits one layer at a time.
        public bool IsStackedGroup => IsLayerGroup && GridNode.BackgroundLayer == BackgroundPanel.Full;
        internal bool IsBackgroundLayer => Parent != null && Parent.GridNode.BackgroundChild == GridNode;
        public GridNodeViewModel BackgroundModel => ChildModels.FirstOrDefault(model => model.IsBackgroundLayer);
        private bool isEditingBackground;
        // True while the background of a stacked group is being edited; its other panels are then dimmed and click-through.
        public bool IsEditingBackground
        {
            get => isEditingBackground;
            set
            {
                if (value == isEditingBackground) return;
                SetValue(ref isEditingBackground, value);
                RefreshLayers();
            }
        }
        // Editing controls of the layer that is not being edited stay hidden, so the two layers do not overlap.
        public bool ShowEditPanel
        {
            get
            {
                for (var model = this; model.Parent != null; model = model.Parent)
                    if (model.Parent.IsStackedGroup && model.Parent.IsEditingBackground != model.IsBackgroundLayer) return false;
                return EditModeEnabled;
            }
        }
        // Bars of nested layer groups go below each other.
        public Thickness LayerBarMargin
        {
            get
            {
                var top = 8;
                for (var model = Parent; model != null; model = model.Parent) if (model.IsLayerGroup) top += 44;
                return new Thickness(8, top, 8, 8);
            }
        }
        // Layer settings: how the background is placed. Changing it keeps the same panel as the background.
        public string LayerMode
        {
            get => GridNode?.BackgroundLayer.ToString();
            set
            {
                if (IsLocked || !IsLayerGroup || !Enum.TryParse(value, out BackgroundPanel mode) || mode == GridNode.BackgroundLayer) return;
                var children = GridNode.Children;
                var from = children.IndexOf(GridNode.BackgroundChild);
                var to = mode == BackgroundPanel.None ? from : mode == BackgroundPanel.Last ? children.Count - 1 : 0;
                if (from == to) { GridNode.BackgroundLayer = mode; return; }
                foreach (var child in ChildModels.ToList()) child.DetachLayoutObservers();
                View.Children.Clear();
                GridNode.BackgroundLayer = mode;
                children.Move(from, to);
            }
        }
        private void RefreshLayers()
        {
            foreach (var node in AllNodes.ToList())
            {
                node.ApplyChildConstraints();
                node.OnPropertyChanged(nameof(ShowEditPanel)); node.OnPropertyChanged(nameof(PanelLabel)); node.OnPropertyChanged(nameof(LayerBarMargin));
                node.OnPropertyChanged(nameof(SizeDescription)); node.OnPropertyChanged(nameof(SizeText)); node.OnPropertyChanged(nameof(CanResize));
            }
            OnPropertyChanged(nameof(LayerMode));
        }
        // Before a panel leaves a layered group: without its background the group is a plain split, and a background
        // that takes no space neither gives nor receives any.
        private static void KeepLayersOnRemove(GridNode parent, GridNode removed, List<GridNode> siblings)
        {
            var background = parent.BackgroundChild;
            if (background == null) return;
            if (parent.BackgroundLayer == BackgroundPanel.Full)
            {
                if (removed == background) siblings.Clear();
                else siblings.Remove(background);
            }
            if (removed == background) parent.BackgroundLayer = BackgroundPanel.None;
        }
        public bool HasParent => Parent != null;
        public string AreaText => "StartPage is " + Math.Round(Root.View.ActualWidth).ToString(CultureInfo.InvariantCulture) + " x " + Math.Round(Root.View.ActualHeight).ToString(CultureInfo.InvariantCulture) + " px now.";
        private string sizeError;
        public string SizeError { get => sizeError; private set => SetValue(ref sizeError, value); }
        // The panel size as text for the properties editor: "40%", "300px", "2*" or "auto"; typing one applies it.
        public string SizeText
        {
            get
            {
                if (GridNode == null || Parent == null) return string.Empty;
                if (IsBackgroundLayer && Parent.IsStackedGroup) return "100%";
                if (GridNode.Size.IsAuto) return "auto";
                if (GridNode.Size.IsAbsolute) return GridNode.Size.Value.ToString("0", CultureInfo.InvariantCulture) + "px";
                var total = Parent.GridNode.SizedChildren.Where(child => child.Size.IsStar).Sum(child => child.Size.Value);
                return (total > 0 ? GridNode.Size.Value / total * 100 : 100).ToString("0.#", CultureInfo.InvariantCulture) + "%";
            }
            set
            {
                if (!CanResize) return;
                var size = ParseSize(value, GridNode, Parent.GridNode);
                if (size == null) { SizeError = "\"" + value + "\" is not a size. Use 40%, 300px, 2* or auto."; OnPropertyChanged(nameof(SizeText)); return; }
                SizeError = null;
                GridNode.Size = size.Value;
            }
        }
        public bool ShowPanelInfo => LandingPageExtension.Instance?.Settings?.EditModeShowPanelSizes != false;
        public bool ShowQuickButtons => LandingPageExtension.Instance?.Settings?.EditModeQuickButtons != false;
        // Re-reads the Edit Mode display preferences (color, sizes, quick buttons) after they change.
        public void RefreshEditPreferences()
        {
            OnPropertyChanged(nameof(EditAccentColor)); OnPropertyChanged(nameof(ShowPanelInfo)); OnPropertyChanged(nameof(ShowQuickButtons));
            ApplyChildConstraints();
        }
        // Edit Mode outline/highlight/drop color from the extension settings (read when Edit Mode turns on).
        public string EditAccentColor
        {
            get
            {
                var color = LandingPageExtension.Instance?.Settings?.EditModeAccentColor;
                try { if (!string.IsNullOrWhiteSpace(color)) { System.Windows.Media.ColorConverter.ConvertFromString(color); return color; } }
                catch (FormatException) { }
                return "#FFFFFF";
            }
        }
        public string PanelLabel => (IsBackgroundLayer ? "Background: " : "")
            + (string.IsNullOrEmpty(GridNode?.Name) ? (GridNode?.ViewProperties?.StartPageViewArgs?.Name ?? GridNode?.ViewProperties?.ViewId ?? "Empty panel") : GridNode.Name);
        public string SizeDescription
        {
            get
            {
                if (GridNode == null) return string.Empty;
                var size = GridNode.Size;
                string text;
                if (Parent == null) text = "Page";
                else if (IsBackgroundLayer && Parent.IsStackedGroup) text = "Fills the layered area";
                else if (size.IsAuto) text = "Fit content";
                else if (size.IsAbsolute) text = "Fixed " + size.Value.ToString("0", CultureInfo.InvariantCulture) + " px";
                else
                {
                    var total = Parent.GridNode.SizedChildren.Where(child => child.Size.IsStar).Sum(child => child.Size.Value);
                    text = (total > 0 ? (size.Value / total * 100).ToString("0", CultureInfo.InvariantCulture) : "100") + "% share";
                }
                if (GridNode.MinSize > 0 || GridNode.MaxSize > 0)
                    text += " · " + (GridNode.MinSize > 0 ? "min " + GridNode.MinSize.ToString("0", CultureInfo.InvariantCulture) : "") + (GridNode.MinSize > 0 && GridNode.MaxSize > 0 ? " " : "")
                        + (GridNode.MaxSize > 0 ? "max " + GridNode.MaxSize.ToString("0", CultureInfo.InvariantCulture) : "");
                if (GridNode.HideBelowWidth > 0 || GridNode.HideBelowHeight > 0) text += IsHiddenBySize ? " · hidden at this size" : " · responsive";
                if (GridNode.Locked) text += " · locked";
                return text;
            }
        }

        private void InitializeEditingCommands()
        {
            Func<bool> editable = () => EditModeEnabled && !IsLocked;
            Func<bool> resizable = () => EditModeEnabled && CanResize;
            AddLayersCommand = new RelayCommand(() => Edit(AddLayers), () => editable() && IsLeaf && !HasView);
            LayerOverCommand = new RelayCommand(() => Edit(AddLayers), () => editable() && IsLeaf && HasView && !IsBackgroundLayer);
            ToggleBackgroundEditingCommand = new RelayCommand(() => IsEditingBackground = !IsEditingBackground, () => EditModeEnabled && IsStackedGroup);
            LayerSettingsCommand = new RelayCommand(() => PanelPropertiesRequested?.Invoke(IsLayerGroup ? this : Parent), () => EditModeEnabled && (IsLayerGroup || Parent?.IsLayerGroup == true));
            ConvertBrowserCommand = new RelayCommand(() => Edit(SplitBrowser),
                () => editable() && IsLeaf && GridNode.ViewProperties?.ViewId == "LauncherBrowser");
            LayerPanelCommand = new RelayCommand<object>(value => Edit(() =>
            {
                if (Enum.TryParse(value as string, out BackgroundPanel placement)) Parent.GridNode.BackgroundLayer = placement;
            }), value => editable() && Parent != null && !Parent.IsLocked && Parent.GridNode.Children.Count > 1);
            PanelPropertiesCommand = new RelayCommand(() => PanelPropertiesRequested?.Invoke(this), () => EditModeEnabled);
            UseCurrentWidthCommand = new RelayCommand(() => GridNode.HideBelowWidth = Math.Round(Root.View.ActualWidth) + 1, () => EditModeEnabled && Parent != null);
            UseCurrentHeightCommand = new RelayCommand(() => GridNode.HideBelowHeight = Math.Round(Root.RuleHeight) + 1, () => EditModeEnabled && Parent != null);
            ProportionalSizeCommand = new RelayCommand(() => Edit(() => MakeProportional()), () => resizable() && !GridNode.Size.IsStar);
            FixedSizeCommand = new RelayCommand(() => Edit(() => { var length = CurrentLength(); if (length > 0) GridNode.Size = new GridLength(Math.Round(length)); }), resizable);
            FitContentSizeCommand = new RelayCommand(() => Edit(() => GridNode.Size = GridLength.Auto), () => resizable() && !GridNode.Size.IsAuto);
            DistributeEvenlyCommand = new RelayCommand(() => Edit(() => { foreach (var sibling in Parent.GridNode.Children.Where(child => !child.Locked)) sibling.Size = new GridLength(1, GridUnitType.Star); }),
                () => resizable() && Parent.GridNode.Children.Count > 1);
            ToggleLockCommand = new RelayCommand(() => Edit(() => GridNode.Locked = !GridNode.Locked), () => EditModeEnabled);
            SplitIntoCommand = new RelayCommand<object>(parameter => Edit(() => SplitInto(parameter as string)), parameter => editable() && IsLeaf);
            CopyWidgetCommand = new RelayCommand(CopyWidget, () => GridNode.ViewProperties != null);
            CutWidgetCommand = new RelayCommand(() => { CopyWidget(); cutWidget = GridNode.ViewProperties.InstanceId; Edit(() => DetachWidget(keepSettings: false)); }, () => editable() && GridNode.ViewProperties != null);
            PasteWidgetCommand = new RelayCommand(PasteWidget, () => editable() && IsLeaf && clipboardWidget != null);
            DuplicateWidgetCommand = new RelayCommand<object>(parameter => DuplicateWidget(parameter as string), parameter => editable() && GridNode.ViewProperties != null && IsLeaf);
            CopyAppearanceCommand = new RelayCommand(() => clipboardAppearance = JsonConvert.SerializeObject(GridNode.ViewProperties.Appearance, DashboardProfiles.JsonSettings()), () => GridNode.ViewProperties != null);
            PasteAppearanceCommand = new RelayCommand(() => Edit(() => JsonConvert.PopulateObject(clipboardAppearance, GridNode.ViewProperties.Appearance, DashboardProfiles.JsonSettings())),
                () => EditModeEnabled && GridNode.ViewProperties != null && clipboardAppearance != null);
            SwapWithPreviousCommand = new RelayCommand(() => SwapWithSibling(-1), () => editable() && SwapSibling(-1) != null);
            SwapWithNextCommand = new RelayCommand(() => SwapWithSibling(1), () => editable() && SwapSibling(1) != null);
            InitializeLayerCommands();
            // Responsive rules depend on the StartPage size, which only the page root sees change.
            View.SizeChanged += (sender, args) =>
            {
                if (Parent == null) RefreshHiddenPanels();
            };
        }

        // Runs a layout change as one undo step.
        private void Edit(Action change)
        {
            RecordHistory();
            change();
            QueueHistoryCheckpoint();
            CommandManager.InvalidateRequerySuggested();
        }

        internal static void RecordHistory() => LandingPageExtension.Instance?.startPageViewModel?.LayoutHistory?.Checkpoint();
        internal static void QueueHistoryCheckpoint()
        {
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher == null) { RecordHistory(); return; }
            dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(RecordHistory));
        }

        internal void RefreshMenus()
        {
            OnPropertyChanged(nameof(MoveToPageTargets)); OnPropertyChanged(nameof(CopyToPageTargets));
            OnPropertyChanged(nameof(SizeDescription)); OnPropertyChanged(nameof(PanelLabel));
            CommandManager.InvalidateRequerySuggested();
        }

        private void NotifyEditingProperties(string propertyName)
        {
            switch (propertyName)
            {
                case nameof(GridNode.Size): case nameof(GridNode.MinSize): case nameof(GridNode.MaxSize):
                case nameof(GridNode.HideBelowWidth): case nameof(GridNode.HideBelowHeight): case nameof(GridNode.Locked):
                    OnPropertyChanged(nameof(SizeDescription)); OnPropertyChanged(nameof(IsLocked)); OnPropertyChanged(nameof(SizeText)); OnPropertyChanged(nameof(CanResize));
                    if (propertyName != nameof(GridNode.Size)) Parent?.ApplyChildConstraints();
                    if (propertyName == nameof(GridNode.Size) && Parent != null) foreach (var sibling in Parent.ChildModels) { sibling.OnPropertyChanged(nameof(SizeDescription)); sibling.OnPropertyChanged(nameof(SizeText)); }
                    break;
                case nameof(GridNode.Name): case nameof(GridNode.ViewProperties):
                    OnPropertyChanged(nameof(PanelLabel)); break;
                case "EditAccent":
                    OnPropertyChanged(nameof(EditAccentColor)); OnPropertyChanged(nameof(ShowPanelInfo)); OnPropertyChanged(nameof(ShowQuickButtons)); break;
                case nameof(GridNode.BackgroundLayer): case nameof(GridNode.LayerLook):
                    RefreshLayers();
                    break;
                case nameof(GridNode.PanelGap):
                    foreach (var node in AllNodes) node.ApplyChildConstraints(); break;
            }
        }

        internal IEnumerable<GridNodeViewModel> ChildModels => View.Children.OfType<GridNodeView>().Select(element => element.DataContext).OfType<GridNodeViewModel>();
        private FrameworkElement Element => Parent?.View.Children.OfType<GridNodeView>().FirstOrDefault(element => element.DataContext == this);
        private double CurrentLength()
        {
            var element = (FrameworkElement)Element ?? View;
            return Parent?.GridNode.Orientation == Orientation.Vertical ? element.ActualHeight : element.ActualWidth;
        }

        // Separator width/height between child panels: the page's panel gap, at least 5 px in Edit Mode so it can be dragged.
        internal double SeparatorLength
        {
            get
            {
                var gap = Root.GridNode.EffectivePanelGap;
                return EditModeEnabled ? Math.Max(gap, 5) : gap;
            }
        }

        // Applies min/max sizes, responsive hiding, lock state and snapping to this container's rows/columns and dividers.
        internal void ApplyChildConstraints()
        {
            if (GridNode == null || GridNode.Children.Count == 0) return;
            var horizontal = GridNode.Orientation == Orientation.Horizontal;
            var children = View.Children.OfType<UIElement>().ToList();
            var root = Root;
            var width = root.View.ActualWidth; var height = root.RuleHeight;
            var snap = LandingPageExtension.Instance?.Settings?.EditModeSnap ?? 0;
            var separator = SeparatorLength;
            var hiddenSlots = new HashSet<int>();
            // A background that keeps its own space stays beside the others in Edit Mode; a Full one is always behind them.
            var stacked = IsStackedGroup;
            var background = IsLayerGroup && (stacked || !EditModeEnabled) ? GridNode.Children.IndexOf(GridNode.BackgroundChild) * 2 : -1;
            var foreground = false;
            for (var model = this; model != null && !foreground; model = model.Parent)
                foreground = model.Parent?.IsLayerGroup == true && !model.IsBackgroundLayer;
            var count = horizontal ? View.ColumnDefinitions.Count : View.RowDefinitions.Count;
            foreach (var element in children.OfType<GridNodeView>())
            {
                if (!(element.DataContext is GridNodeViewModel model)) continue;
                var node = model.GridNode;
                // The logical slot stays fixed even when the background spans all slots.
                int slot = GridNode.Children.IndexOf(node) * 2;
                if (slot < 0) continue;
                bool behind = slot == background;
                Panel.SetZIndex(element, behind ? -1 : 0);
                var inactive = stacked && !behind && IsEditingBackground;
                element.IsHitTestVisible = !inactive;
                // Empty space in front of a background lets clicks through to it, except in Edit Mode.
                element.Background = !EditModeEnabled && !behind && (foreground || IsLayerGroup) && node.ViewProperties == null ? null : System.Windows.Media.Brushes.Transparent;
                if (horizontal)
                {
                    Grid.SetColumn(element, behind ? 0 : slot);
                    Grid.SetColumnSpan(element, behind ? Math.Max(1, count) : 1);
                }
                else
                {
                    Grid.SetRow(element, behind ? 0 : slot);
                    Grid.SetRowSpan(element, behind ? Math.Max(1, count) : 1);
                }
                var hide = IsTooSmallFor(node, width, height);
                if (model.IsHiddenBySize != hide) root.hiddenPanels = null;
                model.IsHiddenBySize = hide;
                model.ApplyContentScale();
                var collapse = hide && !EditModeEnabled;
                if (collapse) hiddenSlots.Add(slot);
                element.Visibility = collapse ? Visibility.Collapsed : Visibility.Visible;
                if (horizontal && slot < View.ColumnDefinitions.Count)
                {
                    var column = View.ColumnDefinitions[slot];
                    column.MinWidth = collapse || (behind && stacked) ? 0 : node.MinSize;
                    column.MaxWidth = collapse || (behind && stacked) ? 0 : node.MaxSize > 0 ? Math.Max(node.MaxSize, node.MinSize) : double.PositiveInfinity;
                }
                else if (!horizontal && slot < View.RowDefinitions.Count)
                {
                    var row = View.RowDefinitions[slot];
                    row.MinHeight = collapse || (behind && stacked) ? 0 : node.MinSize;
                    row.MaxHeight = collapse || (behind && stacked) ? 0 : node.MaxSize > 0 ? Math.Max(node.MaxSize, node.MinSize) : double.PositiveInfinity;
                }
            }
            foreach (var splitter in children.OfType<GridSplitter>())
            {
                var slot = horizontal ? Grid.GetColumn(splitter) : Grid.GetRow(splitter);
                // A divider disappears with a hidden neighbor (the one after it, or before it for the last panel).
                var hidden = hiddenSlots.Contains(slot + 1) || (hiddenSlots.Contains(slot - 1) && slot + 1 == count - 1);
                var overBackground = background >= 0 && Math.Abs(slot - background) == 1;
                if (overBackground) splitter.Visibility = Visibility.Collapsed;
                else splitter.ClearValue(UIElement.VisibilityProperty);
                var length = hidden || overBackground ? 0 : separator;
                if (horizontal) View.ColumnDefinitions[slot].Width = new GridLength(length);
                else View.RowDefinitions[slot].Height = new GridLength(length);
                var before = (children.ElementAtOrDefault(slot - 1) as GridNodeView)?.DataContext as GridNodeViewModel;
                var after = (children.ElementAtOrDefault(slot + 1) as GridNodeView)?.DataContext as GridNodeViewModel;
                splitter.IsEnabled = !(before?.IsLocked == true || after?.IsLocked == true);
                splitter.IsHitTestVisible = !IsEditingBackground;
                splitter.DragIncrement = snap > 0 ? snap : 1;
                splitter.KeyboardIncrement = snap > 0 ? snap : 10;
            }
            ApplyLayerLook();
            OnPropertyChanged(nameof(IsLayerGroup)); OnPropertyChanged(nameof(IsStackedGroup)); OnPropertyChanged(nameof(BackgroundModel));
        }

        // Re-evaluates responsive rules after StartPage was resized.
        internal void ApplyAllConstraints()
        {
            foreach (var node in AllNodes.ToList()) node.ApplyChildConstraints();
            if (Parent == null) { hiddenPanels = HiddenPanels(); ApplyContentScale(); }
        }

        private void MakeProportional()
        {
            var siblings = Parent.GridNode.SizedChildren;
            var stars = siblings.Where(child => child.Size.IsStar && child != GridNode).ToList();
            if (stars.Count == 0) { GridNode.Size = new GridLength(1, GridUnitType.Star); return; }
            var lengths = Parent.ChildModels.Where(model => stars.Contains(model.GridNode)).Sum(model => model.CurrentLength());
            var value = lengths > 0 ? CurrentLength() / lengths * stars.Sum(child => child.Size.Value) : 1;
            GridNode.Size = new GridLength(value > 0 ? value : 1, GridUnitType.Star);
        }

        // Parses "40%", "300px", "300", "2*" or "auto" into a panel size (null when invalid).
        internal static GridLength? ParseSize(string input, GridNode node, GridNode parent)
        {
            var text = (input ?? string.Empty).Trim().ToLowerInvariant().Replace(" ", "");
            if (text.Length == 0) return null;
            if (text == "auto" || text == "fit" || text == "fitcontent") return GridLength.Auto;
            double value;
            if (text.EndsWith("%"))
            {
                if (!double.TryParse(text.TrimEnd('%'), NumberStyles.Float, CultureInfo.InvariantCulture, out value) || value <= 0 || value >= 100) return null;
                var others = parent?.SizedChildren.Where(child => child != node && child.Size.IsStar).Sum(child => child.Size.Value) ?? 0;
                return others <= 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(value / (100 - value) * others, GridUnitType.Star);
            }
            if (text.EndsWith("*"))
            {
                var number = text.TrimEnd('*');
                if (number.Length == 0) return new GridLength(1, GridUnitType.Star);
                return double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && value > 0 ? new GridLength(value, GridUnitType.Star) : (GridLength?)null;
            }
            if (text.EndsWith("px")) text = text.Substring(0, text.Length - 2);
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && value > 0 && value <= 20000 ? new GridLength(value) : (GridLength?)null;
        }

        // "H3" = three columns, "V2" = two rows, "H1:2" = two columns at 1:2.
        internal static Tuple<Orientation, double[]> ParseSplit(string parameter)
        {
            if (string.IsNullOrEmpty(parameter) || parameter.Length < 2) return null;
            var orientation = char.ToUpperInvariant(parameter[0]) == 'H' ? Orientation.Horizontal : char.ToUpperInvariant(parameter[0]) == 'V' ? Orientation.Vertical : (Orientation?)null;
            if (orientation == null) return null;
            var rest = parameter.Substring(1);
            double[] ratios;
            if (rest.Contains(":")) ratios = rest.Split(':').Select(part => double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : 0).ToArray();
            else ratios = int.TryParse(rest, out var count) ? Enumerable.Repeat(1.0, count).ToArray() : new double[0];
            if (ratios.Length < 2 || ratios.Length > 12 || ratios.Any(value => value <= 0)) return null;
            return Tuple.Create(orientation.Value, ratios);
        }

        // Turns this panel into a layered area: its widget (if any) becomes the background, with one empty panel over it.
        private void AddLayers()
        {
            var node = GridNode;
            var widget = node.ViewProperties;
            var background = new GridNode
            {
                ViewProperties = widget, Padding = node.Padding,
                HorizontalAlignment = node.HorizontalAlignment, VerticalAlignment = node.VerticalAlignment
            };
            if (widget != null) node.ViewProperties = null;
            node.Orientation = Orientation.Vertical;
            node.BackgroundLayer = BackgroundPanel.Full;
            node.Children = new ObservableCollection<GridNode> { background, new GridNode() };
            // Start with the layer that still needs a widget.
            IsEditingBackground = widget == null;
        }

        private void SplitBrowser()
        {
            var owner = LandingPageExtension.Instance;
            var layers = DashboardStarterTemplates.FullscreenLayers(owner.Settings, owner.Id, GridNode.ViewProperties.LauncherSettings);
            RemoveCurrentView();
            // Assign the widget properties after creating the child view models,
            // using the same initialization path as Add widget.
            var widgets = layers.Children.Select(node => node.ViewProperties).ToArray();
            foreach (var child in layers.Children) child.ViewProperties = null;
            GridNode.Orientation = layers.Orientation;
            GridNode.BackgroundLayer = layers.BackgroundLayer;
            GridNode.Children = layers.Children;
            for (int i = 0; i < widgets.Length; ++i) GridNode.Children[i].ViewProperties = widgets[i];
        }

        internal void SplitInto(string parameter)
        {
            var plan = ParseSplit(parameter);
            if (plan == null || !IsLeaf || IsLocked) return;
            var node = GridNode;
            var view = node.ViewProperties;
            var first = new GridNode
            {
                ViewProperties = view, Size = new GridLength(plan.Item2[0], GridUnitType.Star), Padding = node.Padding,
                HorizontalAlignment = node.HorizontalAlignment, VerticalAlignment = node.VerticalAlignment, Name = node.Name
            };
            var children = new ObservableCollection<GridNode> { first };
            foreach (var ratio in plan.Item2.Skip(1)) children.Add(new GridNode { Size = new GridLength(ratio, GridUnitType.Star) });
            node.ViewProperties = null;
            node.Name = null;
            node.Orientation = plan.Item1;
            node.Children = children;
        }

        internal static GridNode FindParent(GridNode root, GridNode node) => root?.Enumerate().FirstOrDefault(candidate => candidate.Children.Contains(node));

        // Adds an empty panel beside a leaf panel and returns it. When the leaf's parent runs the other way, the leaf
        // becomes a two-panel container holding its widget and the new panel.
        internal static GridNode InsertBeside(GridNode root, GridNode target, Orientation orientation, bool after)
        {
            if (target == null || !target.IsLeaf) return null;
            var parent = FindParent(root, target);
            var created = new GridNode();
            if (parent != null && parent.Orientation == orientation && parent.BackgroundChild != target)
            {
                var index = parent.Children.IndexOf(target);
                if (target.Size.IsStar) { var half = target.Size.Value / 2; target.Size = new GridLength(half, GridUnitType.Star); created.Size = new GridLength(half, GridUnitType.Star); }
                parent.Children.Insert(after ? index + 1 : index, created);
                return created;
            }
            var moved = new GridNode
            {
                ViewProperties = target.ViewProperties, Padding = target.Padding, HorizontalAlignment = target.HorizontalAlignment,
                VerticalAlignment = target.VerticalAlignment, Name = target.Name, MinSize = 0, MaxSize = 0
            };
            target.ViewProperties = null; target.Name = null;
            target.Orientation = orientation;
            target.Children = after ? new ObservableCollection<GridNode> { moved, created } : new ObservableCollection<GridNode> { created, moved };
            return created;
        }

        // Removes a panel from a layout at the model level, giving its space to its neighbors (like Remove panel).
        internal static bool RemoveFromLayout(GridNode root, GridNode node)
        {
            var parent = FindParent(root, node);
            if (parent == null || node.Locked) return false;
            var index = parent.Children.IndexOf(node);
            var siblings = new List<GridNode>();
            if (index > 0) siblings.Add(parent.Children[index - 1]);
            if (index < parent.Children.Count - 1) siblings.Add(parent.Children[index + 1]);
            KeepLayersOnRemove(parent, node, siblings);
            if (node.Size.IsStar) foreach (var sibling in siblings.Where(sibling => sibling.Size.IsStar))
                sibling.Size = new GridLength(sibling.Size.Value + node.Size.Value / siblings.Count(item => item.Size.IsStar), GridUnitType.Star);
            parent.Children.Remove(node);
            GridNode.Minimize(root, null);
            return true;
        }

        // Copy of a widget with a new instance id; null with a reason when the widget allows one instance only.
        internal static ViewProperties CloneWidget(ViewProperties source, out string error)
        {
            error = null;
            var plugin = LandingPageExtension.Instance;
            if (source == null) { error = "There is no widget to copy."; return null; }
            var builtin = plugin != null && source.PluginId == plugin.Id;
            var args = source.StartPageViewArgs;
            if (!builtin && args?.AllowMultipleInstances != true)
            {
                error = (args?.Name ?? source.ViewId) + " allows only one copy on the dashboard.";
                return null;
            }
            var copy = DashboardProfiles.Clone(source);
            copy.InstanceId = Guid.NewGuid();
            copy.StartPageViewArgs = args;
            if (source.ViewId == "GameShelves" && plugin?.Settings != null)
            {
                Settings.ShelvesSettings shelves = null;
                if (plugin.shelvesViewModels != null && plugin.shelvesViewModels.TryGetValue(source.InstanceId, out var live)) shelves = live.Shelves;
                if (shelves == null) plugin.Settings.ShelveInstanceSettings?.TryGetValue(source.InstanceId, out shelves);
                if (shelves != null)
                {
                    if (plugin.Settings.ShelveInstanceSettings == null) plugin.Settings.ShelveInstanceSettings = new Dictionary<Guid, Settings.ShelvesSettings>();
                    plugin.Settings.ShelveInstanceSettings[copy.InstanceId] = DashboardProfiles.Clone(shelves);
                }
            }
            return copy;
        }

        private static void ShowError(string message, string caption) => LandingPageExtension.Instance?.PlayniteApi?.Dialogs?.ShowErrorMessage(message, caption);

        private void CopyWidget()
        {
            var source = GridNode.ViewProperties;
            if (source == null) return;
            clipboardWidget = JsonConvert.SerializeObject(source, DashboardProfiles.JsonSettings());
            clipboardShelves = null; cutWidget = null;
            var plugin = LandingPageExtension.Instance;
            if (source.ViewId == "GameShelves" && plugin != null)
            {
                Settings.ShelvesSettings shelves = null;
                if (plugin.shelvesViewModels != null && plugin.shelvesViewModels.TryGetValue(source.InstanceId, out var live)) shelves = live.Shelves;
                if (shelves == null) plugin.Settings?.ShelveInstanceSettings?.TryGetValue(source.InstanceId, out shelves);
                if (shelves != null) clipboardShelves = JsonConvert.SerializeObject(shelves, DashboardProfiles.JsonSettings());
            }
            CommandManager.InvalidateRequerySuggested();
        }

        // Rebuilds the copied widget with a new instance id (and the copied shelves, for a shelf widget).
        internal static ViewProperties WidgetFromClipboard(out string error)
        {
            error = null;
            if (clipboardWidget == null) { error = "Copy a widget first."; return null; }
            var plugin = LandingPageExtension.Instance;
            var copy = JsonConvert.DeserializeObject<ViewProperties>(clipboardWidget, DashboardProfiles.JsonSettings());
            var args = plugin?.AllAvailableViews.Values.SelectMany(views => views).FirstOrDefault(view => view.PluginId == copy.PluginId && view.ViewId == copy.ViewId);
            var builtin = plugin != null && copy.PluginId == plugin.Id;
            if (args == null && !builtin) { error = "The copied widget's extension is not available."; return null; }
            if (!builtin && args?.AllowMultipleInstances != true
                && plugin.Settings.DashboardPages.SelectMany(page => page.Layout.Enumerate()).Any(node => node.ViewProperties?.PluginId == copy.PluginId && node.ViewProperties?.ViewId == copy.ViewId))
            { error = (args?.Name ?? copy.ViewId) + " allows only one copy on the dashboard."; return null; }
            copy.InstanceId = Guid.NewGuid();
            copy.StartPageViewArgs = args;
            if (clipboardShelves != null && plugin?.Settings != null)
            {
                if (plugin.Settings.ShelveInstanceSettings == null) plugin.Settings.ShelveInstanceSettings = new Dictionary<Guid, Settings.ShelvesSettings>();
                plugin.Settings.ShelveInstanceSettings[copy.InstanceId] = JsonConvert.DeserializeObject<Settings.ShelvesSettings>(clipboardShelves, DashboardProfiles.JsonSettings());
            }
            return copy;
        }

        private void PasteWidget()
        {
            if (GridNode.ViewProperties != null)
            {
                var dialogs = LandingPageExtension.Instance?.PlayniteApi?.Dialogs;
                if (dialogs != null && dialogs.ShowMessage("Replace " + PanelLabel + " with the copied widget?", "Paste widget", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            }
            string error = null;
            var model = LandingPageExtension.Instance?.startPageViewModel;
            var kept = cutWidget == null || Root.GridNode.Enumerate().Any(node => node.ViewProperties?.InstanceId == cutWidget) ? null : model?.NormalWidget(cutWidget.Value);
            var copy = kept ?? WidgetFromClipboard(out error);
            if (copy == null) { ShowError(error, "Paste widget"); return; }
            Edit(() => { if (GridNode.ViewProperties != null) RemoveCurrentView(); GridNode.ViewProperties = copy; });
            if (kept != null) model.OpenReturningWidgets(Root);
        }

        // Duplicates the widget into a new panel to the right ("right") or below ("below").
        internal void DuplicateWidget(string direction)
        {
            var copy = CloneWidget(GridNode.ViewProperties, out var error);
            if (copy == null) { ShowError(error, "Duplicate widget"); return; }
            Edit(() =>
            {
                var created = InsertBeside(Root.GridNode, GridNode, direction == "below" ? Orientation.Vertical : Orientation.Horizontal, true);
                if (created != null) created.ViewProperties = copy;
            });
        }

        // Takes the widget out of this panel. keepSettings keeps its saved data so it can be placed elsewhere.
        private ViewProperties DetachWidget(bool keepSettings)
        {
            var properties = GridNode.ViewProperties;
            if (properties == null) return null;
            if (!keepSettings) { RemoveCurrentView(); return properties; }
            var plugin = LandingPageExtension.Instance;
            string shelves = null;
            if (properties.ViewId == "GameShelves" && plugin != null)
            {
                Settings.ShelvesSettings live = null;
                if (plugin.shelvesViewModels != null && plugin.shelvesViewModels.TryGetValue(properties.InstanceId, out var model)) live = model.Shelves;
                if (live == null) plugin.Settings?.ShelveInstanceSettings?.TryGetValue(properties.InstanceId, out live);
                if (live != null) shelves = JsonConvert.SerializeObject(live, DashboardProfiles.JsonSettings());
            }
            GridNode.ViewProperties = null;
            // Close the control (its provider drops it), then keep the widget's data under the same instance id.
            OnNodeRemoved(new GridNode { ViewProperties = properties });
            properties.view = null;
            if (shelves != null && plugin?.Settings?.ShelveInstanceSettings != null)
                plugin.Settings.ShelveInstanceSettings[properties.InstanceId] = JsonConvert.DeserializeObject<Settings.ShelvesSettings>(shelves, DashboardProfiles.JsonSettings());
            return properties;
        }

        private IEnumerable<PageTarget> PageTargets(bool copy)
        {
            var model = LandingPageExtension.Instance?.startPageViewModel;
            if (model == null || GridNode.ViewProperties == null) return Enumerable.Empty<PageTarget>();
            return model.Pages.Where(page => page != model.SelectedPage).Select(page => new PageTarget
            {
                Name = page.DisplayName,
                Command = new RelayCommand(() => SendToPage(page, copy), () => EditModeEnabled && (copy || !IsLocked))
            }).ToList();
        }

        // Places this panel's widget (or a copy) in a new panel at the end of another page.
        internal void SendToPage(DashboardPage page, bool copy)
        {
            if (page == null || GridNode.ViewProperties == null) return;
            ViewProperties widget;
            if (copy)
            {
                widget = CloneWidget(GridNode.ViewProperties, out var error);
                if (widget == null) { ShowError(error, "Copy widget to page"); return; }
            }
            else
            {
                RecordHistory();
                LandingPageExtension.Instance?.startPageViewModel?.TakeFromNormalLayout(GridNode.ViewProperties);
                widget = DetachWidget(keepSettings: true);
                QueueHistoryCheckpoint();
            }
            var target = AppendPanel(page.Layout);
            target.ViewProperties = widget;
            LandingPageExtension.Instance?.startPageViewModel?.SaveCurrentPage();
            ExtensionDiagnostics.Record(LandingPageExtension.Instance, (copy ? "Copied" : "Moved") + " widget " + widget.ViewId + " to page " + page.Id + ".");
        }

        // Returns an empty panel at the end of a layout: an empty root, or a new last panel.
        internal static GridNode AppendPanel(GridNode root)
        {
            if (root.IsLeaf && root.ViewProperties == null) return root;
            if (root.IsLeaf)
            {
                var existing = new GridNode { ViewProperties = root.ViewProperties, Padding = root.Padding, HorizontalAlignment = root.HorizontalAlignment, VerticalAlignment = root.VerticalAlignment };
                var created = new GridNode();
                root.ViewProperties = null;
                root.Orientation = Orientation.Vertical;
                root.Children = new ObservableCollection<GridNode> { existing, created };
                return created;
            }
            var panel = new GridNode();
            // The last panel may be the background: keep it last.
            root.Children.Insert(root.BackgroundLayer == BackgroundPanel.Last ? root.Children.Count - 1 : root.Children.Count, panel);
            return panel;
        }

        private GridNodeViewModel SwapSibling(int offset)
        {
            if (Parent == null || !IsLeaf) return null;
            var siblings = Parent.ChildModels.ToList();
            var index = siblings.IndexOf(this) + offset;
            if (index < 0 || index >= siblings.Count) return null;
            var sibling = siblings[index];
            return sibling.IsLeaf && !sibling.IsLocked ? sibling : null;
        }

        private void SwapWithSibling(int offset)
        {
            var sibling = SwapSibling(offset);
            if (sibling == null) return;
            Edit(() => SwapViewProperties(this, sibling));
        }

        // Drop zone for a point in a panel of the given size: the outer quarter of each side inserts, the middle swaps.
        internal static string ZoneAt(Point point, Size size)
        {
            if (size.Width <= 0 || size.Height <= 0) return "Center";
            var x = point.X / size.Width; var y = point.Y / size.Height;
            var edge = 0.25;
            var distances = new[] { Tuple.Create("Left", x), Tuple.Create("Right", 1 - x), Tuple.Create("Top", y), Tuple.Create("Bottom", 1 - y) };
            var nearest = distances.OrderBy(item => item.Item2).First();
            return nearest.Item2 < edge ? nearest.Item1 : "Center";
        }

        internal bool CanDrop(GridNodeViewModel source, bool copy, string zone)
        {
            if (source == null || source == this || !EditModeEnabled || !IsLeaf || source.GridNode.ViewProperties == null) return false;
            if (zone == "Center")
            {
                if (IsLocked) return false;
                if (copy) return GridNode.ViewProperties == null;
                return !source.IsLocked;
            }
            if (Root != source.Root) return false;
            return copy || !source.IsLocked;
        }

        // Performs a widget drop: Center swaps (or copies into an empty panel), an edge inserts the widget (or a copy)
        // in a new panel on that side. A moved widget's emptied panel is removed.
        internal bool Drop(GridNodeViewModel source, bool copy, string zone)
        {
            if (!CanDrop(source, copy, zone)) return false;
            var root = Root.GridNode;
            if (zone == "Center")
            {
                if (copy)
                {
                    var clone = CloneWidget(source.GridNode.ViewProperties, out var error);
                    if (clone == null) { ShowError(error, "Copy widget"); return false; }
                    Edit(() => GridNode.ViewProperties = clone);
                    return true;
                }
                Edit(() => SwapViewProperties(this, source));
                return true;
            }
            var orientation = zone == "Left" || zone == "Right" ? Orientation.Horizontal : Orientation.Vertical;
            var after = zone == "Right" || zone == "Bottom";
            ViewProperties widget;
            if (copy)
            {
                widget = CloneWidget(source.GridNode.ViewProperties, out var error);
                if (widget == null) { ShowError(error, "Copy widget"); return false; }
            }
            else widget = source.GridNode.ViewProperties;
            var sourceNode = source.GridNode;
            Edit(() =>
            {
                if (!copy) sourceNode.ViewProperties = null;
                var created = InsertBeside(root, GridNode, orientation, after);
                if (created == null) { if (!copy) sourceNode.ViewProperties = widget; return; }
                created.ViewProperties = widget;
                if (!copy && sourceNode.IsLeaf && sourceNode.ViewProperties == null && sourceNode != root) RemoveFromLayout(root, sourceNode);
            });
            return true;
        }

        // Replaces this (root) node's layout with another tree, reusing it in place so the view stays attached.
        internal void ReplaceLayout(GridNode target)
        {
            foreach (var child in ChildModels.ToList()) child.DetachLayoutObservers();
            View.Children.Clear();
            var node = GridNode;
            node.Orientation = target.Orientation;
            node.BackgroundLayer = target.BackgroundLayer;
            node.LayerLook = target.LayerLook;
            node.HorizontalAlignment = target.HorizontalAlignment; node.VerticalAlignment = target.VerticalAlignment;
            node.Padding = target.Padding; node.Locked = target.Locked; node.MinSize = target.MinSize; node.MaxSize = target.MaxSize;
            node.HideBelowWidth = target.HideBelowWidth; node.HideBelowHeight = target.HideBelowHeight; node.Name = target.Name; node.PanelGap = target.PanelGap;
            var children = new ObservableCollection<GridNode>(target.Children);
            if (children.Count > 0 && node.ViewProperties != null) node.ViewProperties = null;
            node.Children = children;
            if (children.Count == 0) node.ViewProperties = target.ViewProperties;
            ApplyAllConstraints();
        }
    }
}
