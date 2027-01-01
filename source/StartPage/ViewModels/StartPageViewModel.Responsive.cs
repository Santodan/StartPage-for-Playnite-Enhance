using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;
using LandingPage.Models;
using LandingPage.Models.Layout;
using LandingPage.ViewModels.Layout;
using Playnite.SDK;

namespace LandingPage.ViewModels
{
    // Step 26.3: a page can have extra layouts (Models.PageLayout) for other window sizes. DashboardPage.Layout always holds the
    // normal layout with every widget; the page's live root shows either that layout or one built from an extra arrangement.
    public partial class StartPageViewModel
    {
        private sealed class ShownState
        {
            public Guid LayoutId;
            // The normal layout while an extra one is on screen, with the same widget objects.
            public GridNode Normal;
        }

        private readonly Dictionary<Guid, ShownState> shownLayouts = new Dictionary<Guid, ShownState>();
        // Widgets with a living control that the shown layout leaves out; they were told that the page closed.
        private readonly HashSet<Guid> closedWidgets = new HashSet<Guid>();
        private LayoutEnvironment layoutArea;
        private DispatcherTimer layoutTimer;
        private bool isChangingLayout;
        private bool finishingLayout;
        private PageLayout observedLayout;

        public sealed class LayoutChoice
        {
            public Guid Id { get; set; }
            public string Name { get; set; }
            public string Description { get; set; }
        }

        private void InitializeLayouts()
        {
            AddLayoutCommand = new RelayCommand<object>(kind => _ = RunLayoutChange(() => AddLayoutAsync(kind as string)), kind => IsEditMode && pageEditSnapshot == null);
            RemoveLayoutCommand = new RelayCommand(() => _ = RunLayoutChange(RemoveShownLayoutAsync), () => IsEditMode && ShownLayout != null);
            MoveLayoutUpCommand = new RelayCommand(() => MoveShownLayout(-1), () => ShownLayout != null && SelectedPage.Layouts.IndexOf(ShownLayout) > 0);
            MoveLayoutDownCommand = new RelayCommand(() => MoveShownLayout(1), () => ShownLayout != null && SelectedPage.Layouts.IndexOf(ShownLayout) < SelectedPage.Layouts.Count - 1);
            PlaceWidgetCommand = new RelayCommand<LayoutChoice>(PlaceWidget, widget => IsEditMode && ShownLayout != null);
            PropertyChanged += (sender, args) =>
            {
                if (args.PropertyName == nameof(SelectedPage) || args.PropertyName == nameof(RootNodeViewModel)) RefreshLayouts();
                if (args.PropertyName == nameof(IsLoading) || args.PropertyName == nameof(IsEditMode) || args.PropertyName == nameof(RootNodeViewModel)) QueueLayoutCheck();
            };
            ResetWidgetLookCommand = new RelayCommand(() => WidgetLook?.Reset(), () => WidgetLook?.IsEmpty == false);
            LayoutHistory.Changed += () => { RefreshWidgetLook(); OnPropertyChanged(nameof(UnplacedWidgets)); OnPropertyChanged(nameof(HasUnplacedWidgets)); };
        }

        public ICommand AddLayoutCommand { get; private set; }
        public ICommand RemoveLayoutCommand { get; private set; }
        public ICommand MoveLayoutUpCommand { get; private set; }
        public ICommand MoveLayoutDownCommand { get; private set; }
        public ICommand PlaceWidgetCommand { get; private set; }
        public ICommand ResetWidgetLookCommand { get; private set; }

        private ShownState ShownOn(DashboardPage page) => page != null && shownLayouts.TryGetValue(page.Id, out var state) ? state : null;
        private PageLayout LayoutOn(DashboardPage page) => ShownOn(page) is ShownState state ? page.Layouts.FirstOrDefault(layout => layout.Id == state.LayoutId) : null;
        // The extra layout on screen; null for the normal layout.
        public PageLayout ShownLayout => LayoutOn(SelectedPage);
        public bool ShowsNormalLayout => ShownLayout == null;
        public IReadOnlyList<LayoutChoice> LayoutChoices => new[] { new LayoutChoice { Id = Guid.Empty, Name = "Normal", Description = "used when no other layout matches" } }
            .Concat(SelectedPage?.Layouts.Select(layout => new LayoutChoice { Id = layout.Id, Name = layout.Name, Description = (layout.Enabled ? "" : "off: ") + layout.Describe() }) ?? Enumerable.Empty<LayoutChoice>()).ToList();
        // In Edit Mode: the layout being edited.
        public Guid SelectedLayoutId
        {
            get => ShownLayout?.Id ?? Guid.Empty;
            set
            {
                // A list that is being refilled reports an empty selection.
                if (value == SelectedLayoutId || !IsEditMode || (value != Guid.Empty && SelectedPage.Layouts.All(layout => layout.Id != value))) return;
                _ = RunLayoutChange(() => ShowLayoutAsync(SelectedPage.Layouts.FirstOrDefault(layout => layout.Id == value)));
            }
        }
        public string LayoutStatus => PageLayouts.Explain(SelectedPage, layoutArea, IsEditMode ? null : ShownLayout?.Id);
        // Widgets of the page that the shown extra layout leaves out.
        public IReadOnlyList<LayoutChoice> UnplacedWidgets
        {
            get
            {
                var state = ShownOn(SelectedPage);
                if (state == null) return new LayoutChoice[0];
                var placed = new HashSet<Guid>(PageLayouts.Widgets(RootNodeViewModel.GridNode).Select(view => view.InstanceId));
                return PageLayouts.Widgets(state.Normal).Where(view => !placed.Contains(view.InstanceId))
                    .Select(view => new LayoutChoice { Id = view.InstanceId, Name = view.StartPageViewArgs?.Name ?? WidgetName(view) }).ToList();
            }
        }
        public bool HasUnplacedWidgets => UnplacedWidgets.Count > 0;
        private string WidgetName(ViewProperties view) => plugin.AllAvailableViews.Values.SelectMany(views => views)
            .FirstOrDefault(args => args.PluginId == view.PluginId && args.ViewId == view.ViewId)?.Name ?? view.ViewId;

        // ----- What a widget does differently in the shown layout -----

        private Guid selectedWidgetId;
        private WidgetOverride widgetLook;
        private PageLayout widgetLookLayout;
        // The widgets in the shown extra layout.
        public IReadOnlyList<LayoutChoice> PlacedWidgets
        {
            get
            {
                if (ShownLayout == null) return new LayoutChoice[0];
                var names = new Dictionary<string, int>();
                return PageLayouts.Widgets(RootNodeViewModel.GridNode).Select(view =>
                {
                    var name = view.StartPageViewArgs?.Name ?? WidgetName(view);
                    names[name] = names.TryGetValue(name, out var count) ? count + 1 : 1;
                    return new LayoutChoice { Id = view.InstanceId, Name = names[name] > 1 ? name + " (" + names[name] + ")" : name, Description = view.ViewId };
                }).ToList();
            }
        }
        public Guid SelectedWidgetId
        {
            get => selectedWidgetId;
            set { if (value != selectedWidgetId && PlacedWidgets.Any(widget => widget.Id == value)) { selectedWidgetId = value; RefreshWidgetLook(); } }
        }
        public WidgetOverride WidgetLook => widgetLook;
        public bool WidgetIsShelf => PlacedWidgets.Any(widget => widget.Id == selectedWidgetId && widget.Description == "GameShelves");
        public bool WidgetIsToolbar => PlacedWidgets.Any(widget => widget.Id == selectedWidgetId && widget.Description == "ToolbarWidget");

        private void RefreshWidgetLook()
        {
            var layout = ShownLayout; var placed = PlacedWidgets;
            var id = placed.Any(widget => widget.Id == selectedWidgetId) ? selectedWidgetId : placed.FirstOrDefault()?.Id ?? Guid.Empty;
            WidgetOverride look = null;
            if (layout != null && id != Guid.Empty)
                look = layout.LookOf(id) ?? (widgetLookLayout == layout && id == editedWidgetId && widgetLook?.IsEmpty == true ? widgetLook : new WidgetOverride());
            selectedWidgetId = id; editedWidgetId = id; widgetLookLayout = layout;
            if (!ReferenceEquals(look, widgetLook))
            {
                if (widgetLook != null) widgetLook.PropertyChanged -= WidgetLookChanged;
                widgetLook = look;
                if (widgetLook != null) widgetLook.PropertyChanged += WidgetLookChanged;
            }
            OnPropertyChanged(nameof(PlacedWidgets)); OnPropertyChanged(nameof(SelectedWidgetId)); OnPropertyChanged(nameof(WidgetLook));
            OnPropertyChanged(nameof(WidgetIsShelf)); OnPropertyChanged(nameof(WidgetIsToolbar));
        }
        private Guid editedWidgetId;

        private void WidgetLookChanged(object sender, PropertyChangedEventArgs args)
        {
            if (widgetLook == null || widgetLookLayout == null) return;
            // Only widgets with a difference are saved.
            if (widgetLook.IsEmpty) widgetLookLayout.Widgets.Remove(editedWidgetId); else widgetLookLayout.Widgets[editedWidgetId] = widgetLook;
            if (widgetLookLayout == ShownLayout) RootNodeViewModel.UseLayoutOptions(ShownLayout);
            CommandManager.InvalidateRequerySuggested();
        }

        private void ApplyLayoutFraming() { if (BackgroundViewModel != null) BackgroundViewModel.LayoutFraming = ShownLayout?.Framing(); }

        private void RefreshLayouts()
        {
            RefreshWidgetLook(); ApplyLayoutFraming();
            var shown = ShownLayout;
            if (shown != observedLayout)
            {
                if (observedLayout != null) observedLayout.PropertyChanged -= ShownLayoutChanged;
                observedLayout = shown;
                if (observedLayout != null) observedLayout.PropertyChanged += ShownLayoutChanged;
            }
            OnPropertyChanged(nameof(LayoutChoices)); OnPropertyChanged(nameof(ShownLayout)); OnPropertyChanged(nameof(SelectedLayoutId)); OnPropertyChanged(nameof(ShowsNormalLayout));
            OnPropertyChanged(nameof(UnplacedWidgets)); OnPropertyChanged(nameof(HasUnplacedWidgets)); OnPropertyChanged(nameof(LayoutStatus)); OnPropertyChanged(nameof(PageGap));
            CommandManager.InvalidateRequerySuggested();
        }

        private void ShownLayoutChanged(object sender, PropertyChangedEventArgs args)
        {
            if (sender == ShownLayout) { RootNodeViewModel.UseLayoutOptions(ShownLayout); ApplyLayoutFraming(); }
            OnPropertyChanged(nameof(LayoutChoices)); OnPropertyChanged(nameof(SelectedLayoutId)); OnPropertyChanged(nameof(LayoutStatus));
        }

        // ----- Choosing -----

        // Called by the view for every size, window state or monitor change. Costs nothing for a page without extra layouts.
        internal void UpdateLayoutArea(LayoutEnvironment area)
        {
            if (area == null || area.Width <= 0 || area.Height <= 0 || area.SameAs(layoutArea)) return;
            layoutArea = area;
            RootNodeViewModel?.SetAreaHeight(area.Height);
            QueueLayoutCheck();
            if (IsEditMode) OnPropertyChanged(nameof(LayoutStatus));
        }

        private bool UsesLayouts(DashboardPage page) => page != null && (page.Layouts.Count > 0 || shownLayouts.ContainsKey(page.Id));

        internal void QueueLayoutCheck()
        {
            if (!UsesLayouts(SelectedPage)) return;
            if (layoutTimer == null)
            {
                // Waits until the window stops moving: a layout is never changed while an edge is dragged.
                layoutTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(200) };
                layoutTimer.Tick += (sender, args) => { layoutTimer.Stop(); _ = RunLayoutChange(CheckLayoutAsync); };
            }
            layoutTimer.Stop(); layoutTimer.Start();
        }

        // Everything that blocks a change (loading, a page switch, Edit Mode, the page manager) queues a new check when it ends.
        private bool CanCheckLayout => isPageVisible && !IsLoading && !IsSwitchingPage && !IsEditMode && pageEditSnapshot == null && !isChangingLayout
            && layoutArea != null && SelectedPage != null && initializedPages.Contains(SelectedPage.Id);

        internal async Task CheckLayoutAsync()
        {
            if (!UsesLayouts(SelectedPage) || !CanCheckLayout) return;
            await ShowLayoutAsync(PageLayouts.Choose(SelectedPage, layoutArea, ShownLayout?.Id));
        }

        private async Task RunLayoutChange(Func<Task> change)
        {
            try { await change(); }
            catch (Exception ex) { LandingPageExtension.logger?.Error(ex, "Changing the page layout failed."); }
        }

        // ----- Showing -----

        private sealed class LayoutSwap
        {
            public List<ViewProperties> Leaving;
            // Widgets without a control yet: assigning them to their panel creates and opens them.
            public List<Tuple<GridNode, ViewProperties>> Pending = new List<Tuple<GridNode, ViewProperties>>();
            public void Create() { foreach (var item in Pending) item.Item1.ViewProperties = item.Item2; }
        }

        // Puts a layout (null = normal) in the page's live root. Live controls move along, so they keep their selection and scrolling.
        private LayoutSwap SwapLayout(DashboardPage page, GridNodeViewModel root, PageLayout layout, bool initialized)
        {
            var swap = new LayoutSwap();
            var state = ShownOn(page);
            var before = PageLayouts.Widgets(root.GridNode).ToList();
            var normal = state?.Normal ?? PageLayouts.Share(root.GridNode);
            var target = layout == null ? normal : PageLayouts.Build(layout.Arrangement, PageLayouts.Widgets(normal));
            var placed = new HashSet<Guid>(PageLayouts.Widgets(target).Select(view => view.InstanceId));
            swap.Leaving = before.Where(view => !placed.Contains(view.InstanceId)).ToList();
            if (!initialized && target.IsLeaf && target.ViewProperties != null)
            {
                // A single widget set on the root itself would be created here, before the page starts loading its widgets.
                target = new GridNode { PanelGap = target.PanelGap, Children = new System.Collections.ObjectModel.ObservableCollection<GridNode> { target } };
            }
            if (initialized)
                foreach (var node in target.Enumerate().Where(node => node != target && node.ViewProperties != null && node.ViewProperties.view == null).ToList())
                { swap.Pending.Add(Tuple.Create(node, node.ViewProperties)); node.ViewProperties = null; }
            if (layout == null) shownLayouts.Remove(page.Id);
            else shownLayouts[page.Id] = new ShownState { LayoutId = layout.Id, Normal = normal };
            root.ReplaceLayout(target);
            root.UseLayoutOptions(layout);
            if (layoutArea != null) root.SetAreaHeight(layoutArea.Height);
            page.Layout = layout == null ? root.GridNode : normal;
            if (page == SelectedPage) Settings.Settings.GridLayout = page.Layout;
            return swap;
        }

        // Chooses the layout of a page that is about to open, so it does not rearrange right after it appeared.
        private LayoutSwap PrepareLayout(DashboardPage page, GridNodeViewModel root, bool initialized)
        {
            if (!UsesLayouts(page) || layoutArea == null) return null;
            var shown = LayoutOn(page);
            var choice = PageLayouts.Choose(page, layoutArea, shown?.Id);
            if (choice == shown && (choice != null || ShownOn(page) == null)) return null;
            var swap = SwapLayout(page, root, choice, initialized);
            // The page is hidden, so its widgets were already told it closed.
            foreach (var view in swap.Leaving) if (view.view != null) closedWidgets.Add(view.InstanceId);
            foreach (var view in PageLayouts.Widgets(root.GridNode)) closedWidgets.Remove(view.InstanceId);
            RefreshLayouts();
            return swap;
        }

        internal async Task ShowLayoutAsync(PageLayout layout)
        {
            var page = SelectedPage; var root = RootNodeViewModel;
            if (page == null || root == null || isChangingLayout) return;
            if (layout == ShownLayout && (layout != null || ShownOn(page) == null)) return;
            isChangingLayout = true;
            try
            {
                CaptureFinishedPage();
                var editing = root.EditModeEnabled;
                if (editing) LayoutHistory.End();
                // No waiting until the new layout is complete: a page switch in between would find half a page.
                var swap = SwapLayout(page, root, layout, true);
                swap.Create();
                if (editing) { LayoutHistory.Begin(root); AfterHistoryChange(); }
                RefreshLayouts();
                RefreshEmptyPage();
                ExtensionDiagnostics.Record(plugin, $"Page layout: page={page.Id}; layout={layout?.Name ?? "normal"}; left out={swap.Leaving.Count}; created={swap.Pending.Count}.");
                foreach (var view in swap.Leaving) await CloseInLayoutAsync(view);
                if (root == RootNodeViewModel && isPageVisible) await OpenReturningWidgetsAsync(root);
            }
            finally { isChangingLayout = false; }
            if (!IsEditMode) QueueLayoutCheck();
        }

        private async Task CloseInLayoutAsync(ViewProperties view)
        {
            if (view.view != null && closedWidgets.Add(view.InstanceId)) await CloseWidgetAsync(view);
        }

        private async Task OpenReturningWidgetsAsync(GridNodeViewModel root)
        {
            foreach (var node in root.AllNodes.Where(node => node.HasView && node.GridNode.ViewProperties != null).ToList())
            {
                if (!closedWidgets.Remove(node.GridNode.ViewProperties.InstanceId)) continue;
                try { node.OpenView(); }
                catch (Exception ex) { LandingPageExtension.logger.Error(ex, $"Failed to open widget {node.GridNode?.ViewProperties?.ViewId}"); }
                await OpenWidgetAsync(node);
            }
        }
        internal void OpenReturningWidgets(GridNodeViewModel root) => _ = RunLayoutChange(() => OpenReturningWidgetsAsync(root));

        // ----- Storing -----

        private GridNode NormalLayout(Guid pageId, GridNodeViewModel root) => shownLayouts.TryGetValue(pageId, out var state) ? state.Normal : root.GridNode;

        // Writes what is on screen to the layout it belongs to.
        private void StoreShownLayout()
        {
            var state = ShownOn(SelectedPage);
            SelectedPage.Layout = NormalLayout(SelectedPage.Id, RootNodeViewModel);
            if (state == null) return;
            if (ShownLayout is PageLayout layout) layout.Arrangement = PageLayouts.Store(RootNodeViewModel.GridNode);
            foreach (var view in PageLayouts.Widgets(RootNodeViewModel.GridNode).ToList())
            {
                var node = state.Normal.Enumerate().FirstOrDefault(item => item.ViewProperties?.InstanceId == view.InstanceId);
                // Undoing a widget's settings replaces its object.
                if (node != null) { if (!ReferenceEquals(node.ViewProperties, view)) node.ViewProperties = view; }
                // A widget added in an extra layout belongs to the page, so the normal layout gets it too, once it can no longer be undone.
                else if (finishingLayout || !IsEditMode) GridNodeViewModel.AppendPanel(state.Normal).ViewProperties = view;
            }
        }

        // Captures a page that is being left, also out of Edit Mode.
        internal void CaptureFinishedPage()
        {
            finishingLayout = true;
            try { CaptureCurrentPage(); }
            finally { finishingLayout = false; }
        }

        private void ForgetLayoutState(Guid pageId) => shownLayouts.Remove(pageId);
        private void ForgetAllLayoutStates() { shownLayouts.Clear(); closedWidgets.Clear(); RefreshLayouts(); }

        // Widgets that have a control but are in none of the live roots.
        private List<ViewProperties> ParkedWidgets()
        {
            var live = new HashSet<ViewProperties>(pageRoots.Values.SelectMany(root => PageLayouts.Widgets(root.GridNode)));
            return shownLayouts.Values.SelectMany(state => PageLayouts.Widgets(state.Normal)).Where(view => view.view != null && !live.Contains(view)).ToList();
        }

        // ----- Editing an extra layout -----

        // Whether the widget also stands in the page's normal layout, so taking it out of this layout must not delete it.
        internal bool KeepsWidget(ViewProperties view) => view != null && PageLayouts.Widgets(ShownOn(SelectedPage)?.Normal).Any(item => item.InstanceId == view.InstanceId);

        internal bool HideInLayout(ViewProperties view)
        {
            if (!KeepsWidget(view)) return false;
            _ = RunLayoutChange(() => CloseInLayoutAsync(view));
            return true;
        }

        internal ViewProperties NormalWidget(Guid id) => PageLayouts.Widgets(ShownOn(SelectedPage)?.Normal).FirstOrDefault(view => view.InstanceId == id);
        internal void WidgetRemoved(Guid id) => closedWidgets.Remove(id);

        // Before a widget moves to another page: it must not stay behind in the normal layout.
        internal void TakeFromNormalLayout(ViewProperties view)
        {
            var normal = ShownOn(SelectedPage)?.Normal;
            var node = normal?.Enumerate().FirstOrDefault(item => view != null && item.ViewProperties?.InstanceId == view.InstanceId);
            if (node == null) return;
            node.ViewProperties = null;
            GridNodeViewModel.RemoveFromLayout(normal, node);
        }

        private void PlaceWidget(LayoutChoice choice)
        {
            var view = choice == null ? null : NormalWidget(choice.Id);
            if (view == null || PageLayouts.Widgets(RootNodeViewModel.GridNode).Any(item => item.InstanceId == view.InstanceId)) return;
            LayoutHistory.Checkpoint();
            GridNodeViewModel.AppendPanel(RootNodeViewModel.GridNode).ViewProperties = view;
            OpenReturningWidgets(RootNodeViewModel);
            LayoutHistory.Checkpoint();
            RefreshLayouts();
        }

        internal async Task AddLayoutAsync(string kind)
        {
            var page = SelectedPage;
            CaptureFinishedPage();
            PageLayout layout;
            switch (kind)
            {
                case "Single": layout = PageLayouts.SingleColumn(page.Layout); break;
                case "Two": layout = PageLayouts.TwoColumns(page.Layout); break;
                default:
                    layout = new PageLayout { Arrangement = PageLayouts.Store(RootNodeViewModel.GridNode) };
                    layout.TakeLook(ShownLayout);
                    if (kind == "Wide") { layout.Name = "Ultrawide"; layout.MinWidth = 2000; }
                    else if (kind == "Maximized") { layout.Name = "Maximized"; layout.Window = LayoutWindow.Maximized; }
                    // Without conditions it would replace every layout below it.
                    else { layout.Name = "New layout"; layout.Enabled = false; }
                    break;
            }
            var name = layout.Name;
            for (var suffix = 2; page.Layouts.Any(item => item.Name == layout.Name); suffix++) layout.Name = name + " (" + suffix + ")";
            if (kind == "Maximized") page.Layouts.Insert(0, layout); else page.Layouts.Add(layout);
            await ShowLayoutAsync(layout);
            RefreshLayouts();
        }

        internal async Task RemoveShownLayoutAsync()
        {
            var layout = ShownLayout;
            if (layout == null) return;
            if (playniteAPI?.Dialogs != null && playniteAPI.Dialogs.ShowMessage("Delete the layout \"" + layout.Name + "\"? The page keeps all its widgets.", "Layouts",
                System.Windows.MessageBoxButton.YesNo) != System.Windows.MessageBoxResult.Yes) return;
            await ShowLayoutAsync(null);
            SelectedPage.Layouts.Remove(layout);
            RefreshLayouts();
        }

        private void MoveShownLayout(int offset)
        {
            var layout = ShownLayout;
            if (layout == null) return;
            var index = SelectedPage.Layouts.IndexOf(layout);
            if (index + offset < 0 || index + offset >= SelectedPage.Layouts.Count) return;
            SelectedPage.Layouts.Move(index, index + offset);
            RefreshLayouts();
        }
    }
}
