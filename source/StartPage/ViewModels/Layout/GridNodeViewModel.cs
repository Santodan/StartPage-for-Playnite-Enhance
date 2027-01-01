using LandingPage.Models.Layout;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows;
using LandingPage.Views;
using System.Collections.Specialized;
using StartPage.SDK;
using System.Windows.Input;
using System.Windows.Data;
using Playnite.SDK;
using System.Windows.Shell;
using System.Diagnostics;
using System.Collections.ObjectModel;
using PlayniteCommon.Models;
using StartPage.SDK.Async;
using LandingPage.Models.Objects;
using System.Xml.Linq;
using Playnite.SDK.Models;

namespace LandingPage.ViewModels.Layout
{
    public partial class GridNodeViewModel : ObservableObject
    {
        private GridNode gridNode;
        public GridNode GridNode { get => gridNode; set => SetValue(ref gridNode, value); }

        private bool editModeEnabled = false;
        public bool EditModeEnabled
        {
            get => editModeEnabled;
            set
            {
                SetValue(ref editModeEnabled, value);
                if (!value) IsEditingBackground = false;
                OnPropertyChanged(nameof(ShowEditPanel));
                if (!value && GridNode.ViewProperties?.FeaturedGameSettings?.EditSectionLayout == true)
                    GridNode.ViewProperties.FeaturedGameSettings.EditSectionLayout = false;
                foreach (FrameworkElement child in View.Children)
                {
                    if (child.DataContext is GridNodeViewModel model)
                    {
                        if (model.EditModeEnabled != value)
                        {
                            model.EditModeEnabled = value;
                        }
                    }
                }
                // Dividers widen to stay draggable and responsive-hidden panels show (marked) while editing.
                ApplyChildConstraints();
                if (value) NotifyEditingProperties("EditAccent");
            }
        }

        private bool isLoading = false;
        public bool IsLoading
        {
            get => isLoading;
            set { if (value != isLoading) SetValue(ref isLoading, value); }
        }

        private bool isInitializing = false;
        public bool IsInitializing
        {
            get => isInitializing;
            set { if (value != isInitializing) SetValue(ref isInitializing, value); }
        }

        private bool isLeaf = false;
        public bool IsLeaf { get => isLeaf; set { if (value != isLeaf) SetValue(ref isLeaf, value); } }

        private bool hasView = false;
        public bool HasView { get => hasView; set { if (value != hasView) SetValue(ref hasView, value); } }

        private Grid view = new Grid();
        public Grid View { get => view; set => SetValue(ref view, value); }

        public ICommand AddCommand { get; private set; }
        public ICommand SplitHorizontallyCommand { get; private set; }
        public ICommand IndependentColumnHeightsCommand { get; private set; }
        public ICommand IndependentRowWidthsCommand { get; private set; }
        public ICommand SplitVerticallyCommand { get; private set; }
        public ICommand RemoveViewCommand { get; private set; }
        public ICommand RemovePanelCommand { get; private set; }
        public ICommand MergeLeftSpaceCommand { get; private set; }
        public ICommand MergeRightSpaceCommand { get; private set; }
        public ICommand MergeAboveSpaceCommand { get; private set; }
        public ICommand MergeBelowSpaceCommand { get; private set; }
        public ICommand MergeWithPreviousPanelCommand { get; private set; }
        public ICommand MergeWithNextPanelCommand { get; private set; }
        public ICommand SetVerticalAlignmentCommand { get; private set; }
        public ICommand SetHorizontalAlignmentCommand { get; private set; }
        public ICommand OpenWikiCommand { get; private set; }

        public Control ViewSettings
        {
            get
            {
                if (GridNode.ViewProperties?.StartPageViewArgs?.HasSettings ?? false)
                {
                    var owner = LandingPageExtension.Instance;
                    var plugin = GridNode.ViewProperties.PluginId == owner.Id ? owner : owner.PlayniteApi.Addons.Plugins.FirstOrDefault(p => p.Id == GridNode.ViewProperties.PluginId);
                    if (plugin is IStartPageExtension extension)
                    {
                        return extension.GetStartPageViewSettings(GridNode.ViewProperties.ViewId, GridNode.ViewProperties.InstanceId);
                    }
                }
                return null;
            }
        }

        public GridNodeViewModel Parent { get; internal set; } = null;

        public GridNodeViewModel Root
        {
            get
            {
                var current = this;
                while (current.Parent != null)
                {
                    current = current.Parent;
                }
                return current;
            }
        }

        public IEnumerable<ViewProperties> ActiveViews
        {
            get
            {
                var root = Root;
                var stack = new Stack<GridNodeViewModel>();
                stack.Push(root);
                while (stack.Count > 0)
                {
                    var current = stack.Pop();
                    if (current.GridNode.ViewProperties != null)
                    {
                        yield return current.GridNode.ViewProperties;
                    }
                    if (current.GridNode.Children.Any())
                    {
                        var children = current.View.Children.OfType<FrameworkElement>().Select(fe => fe.DataContext).OfType<GridNodeViewModel>();
                        foreach (var child in children)
                        {
                            if (child != current)
                            {
                                stack.Push(child);
                            }
                        }
                    }
                }
            }
        }

        public IEnumerable<GridNodeViewModel> AllNodes
        {
            get
            {
                var root = this;
                var stack = new Stack<GridNodeViewModel>();
                stack.Push(root);
                while (stack.Count > 0)
                {
                    var current = stack.Pop();
                    yield return current;

                    if (current.GridNode.Children.Any())
                    {
                        var children = current.View.Children.OfType<FrameworkElement>().Select(fe => fe.DataContext).OfType<GridNodeViewModel>();
                        foreach (var child in children)
                        {
                            if (child != current)
                            {
                                stack.Push(child);
                            }
                        }
                    }
                }
            }
        }

        public class AvailableView
        {
            public GridNodeViewModel Model { get; private set; }
            public StartPageViewArgs ViewArgs { get; private set; }

            public static ICommand AddCommand { get; } = new RelayCommand<AvailableView>(
                v =>
                {
                    RecordHistory();
                    v.Model.RemoveCurrentView();
                    v.Model.GridNode.ViewProperties = new ViewProperties { PluginId = v.ViewArgs.PluginId, StartPageViewArgs = v.ViewArgs, ViewId = v.ViewArgs.ViewId };
                    QueueHistoryCheckpoint();
                },
                v =>
                {
                    if (v?.ViewArgs == null) return false;
                    return v.ViewArgs.AllowMultipleInstances || !LandingPageExtension.Instance.Settings.DashboardPages.SelectMany(page => page.Layout.Enumerate())
                        .Select(node => node.ViewProperties).Where(properties => properties != null)
                        .Any(vp => vp.PluginId == v.ViewArgs.PluginId && vp.ViewId == v.ViewArgs.ViewId);
                });

            public AvailableView(GridNodeViewModel model, StartPageViewArgs args)
            {
                ViewArgs = args;
                Model = model;
            }
        }

        public class WidgetMenuEntry
        {
            public string Name { get; set; }
            public List<WidgetMenuEntry> Children { get; set; } = new List<WidgetMenuEntry>();
            public AvailableView View { get; set; }
            public ICommand LayoutCommand { get; set; }
            public ICommand Command => LayoutCommand ?? (View == null ? null : AvailableView.AddCommand);
            // Step 25.5: a disabled entry says why (a widget that can be added once and where it already is).
            public string Description
            {
                get {
                    if (LayoutCommand != null) return "Put one widget in the background, such as artwork or an image, and place other widgets on top of it.";
                    var args = View?.ViewArgs; if (args == null) return null;
                    if (args.AllowMultipleInstances) return args.Description;
                    var owner = LandingPageExtension.Instance;
                    var page = owner?.Settings?.DashboardPages?.FirstOrDefault(item => item?.Layout?.Enumerate().Any(node => node.ViewProperties?.PluginId == args.PluginId && node.ViewProperties?.ViewId == args.ViewId) == true);
                    if (page == null) return args.Description;
                    var note = "This widget can be added only once. It is already on the page \"" + page.Name + "\"; remove it there to add it here.";
                    return string.IsNullOrWhiteSpace(args.Description) ? note : args.Description + "\n\n" + note;
                }
            }
        }
        public IEnumerable<WidgetMenuEntry> WidgetMenuEntries
        {
            get {
                var owner = LandingPageExtension.Instance;
                foreach (var provider in owner.AllAvailableViews) {
                    var folder = new WidgetMenuEntry { Name = provider.Key };
                    // Widgets hidden in the settings (General > Choose your widgets) are left out of the menu only.
                    foreach (var group in provider.Value.Where(args => !Settings.WidgetChoices.IsHidden(owner.Settings, args)).GroupBy(args => args.PluginId == owner.Id ? WidgetCategory(args.ViewId) : "")
                        .OrderBy(group => CategoryOrder(group.Key))) {
                        var items = group.Select(args => new WidgetMenuEntry { Name = args.Name, View = new AvailableView(this,args) }).ToList();
                        if (group.Key == "General") items.Add(new WidgetMenuEntry { Name = "Fullscreen layers", LayoutCommand = AddLayersCommand });
                        if (string.IsNullOrEmpty(group.Key)) folder.Children.AddRange(items);
                        else folder.Children.Add(new WidgetMenuEntry { Name = group.Key, Children = items });
                    }
                    if (folder.Children.Count > 0) yield return folder;
                }
            }
        }
        internal static int CategoryOrder(string category) => category == "General" ? 0 : category == "Achievements" ? 1 : category == "Library" ? 2 : category == "Extensions" ? 4 : 3;
        internal static string WidgetCategory(string id)
        {
            // Step 25.10: widgets built on other extensions (and music players) in their own group.
            if (id == "ExtensionElement" || id == "HowLongToBeatTimes" || id == "GameScreenshots" || id == "GameTrailer" || id == "GameLogo" || id == "MusicNowPlaying" || id == "SteamNews" || id == "PlayniteWrapped") return "Extensions";
            if (id == "RecentAchivements" || Settings.AchievementWidgetSettings.IsWidget(id)) return "Achievements";
            if (id == "FeaturedGame" || Models.GameDetailWidgets.Find(id) != null) return "Game details";
            if (id == "GameFilters" || id == "LauncherBrowser" || id == "LauncherRail" || id == "LauncherSpotlight") return "Library";
            if (id == "GameShelves" || id == "GameLibraryList" || id == "LibraryStatistics" || id == "LibraryChart" || id == "MostPlayed" || id == "WeeklyActivity") return "Library";
            return "General";
        }

        public Dictionary<string, IEnumerable<AvailableView>> AvailableViews
            => LandingPageExtension.Instance.AllAvailableViews.ToDictionary(p => p.Key, p => p.Value.Select(v => new AvailableView(this, v)));

        public GridNodeViewModel(GridNode node)
        {
            gridNode = node;
            node.Children.CollectionChanged += Children_CollectionChanged;
            node.PropertyChanged += Node_PropertyChanged;

            AddCommand = new Playnite.SDK.RelayCommand(() =>
            {
                if (GridNode.Children.Count == 0)
                {
                    GridNode.Children.Add(new GridNode());
                }
                GridNode.Children.Add(new GridNode());
            });
            SplitHorizontallyCommand = new Playnite.SDK.RelayCommand(() =>
            {
                RecordHistory(); Split(Orientation.Horizontal); QueueHistoryCheckpoint();
            }, () => !IsLocked);
            SplitVerticallyCommand = new Playnite.SDK.RelayCommand(() =>
            {
                RecordHistory(); Split(Orientation.Vertical); QueueHistoryCheckpoint();
            }, () => !IsLocked);

            IndependentColumnHeightsCommand = new RelayCommand(() => MakeSplitsIndependent(Orientation.Horizontal),
                () => EditModeEnabled && FindIndependentSplitGroup(Orientation.Horizontal) != null);
            IndependentRowWidthsCommand = new RelayCommand(() => MakeSplitsIndependent(Orientation.Vertical),
                () => EditModeEnabled && FindIndependentSplitGroup(Orientation.Vertical) != null);
            RemoveViewCommand = new RelayCommand(() => { RecordHistory(); RemoveCurrentView(); QueueHistoryCheckpoint(); }, () => !IsLocked);
            RemovePanelCommand = new RelayCommand(() => { RecordHistory(); RemovePanel(); QueueHistoryCheckpoint(); }, () => Parent != null && !IsLocked);

            MergeLeftSpaceCommand = new RelayCommand(() => MergeAdjacentSpace(Orientation.Horizontal,false),() => EditModeEnabled && !IsLocked && FindAdjacentSpace(Orientation.Horizontal,false) != null);
            MergeRightSpaceCommand = new RelayCommand(() => MergeAdjacentSpace(Orientation.Horizontal,true),() => EditModeEnabled && !IsLocked && FindAdjacentSpace(Orientation.Horizontal,true) != null);
            MergeAboveSpaceCommand = new RelayCommand(() => MergeAdjacentSpace(Orientation.Vertical,false),() => EditModeEnabled && !IsLocked && FindAdjacentSpace(Orientation.Vertical,false) != null);
            MergeBelowSpaceCommand = new RelayCommand(() => MergeAdjacentSpace(Orientation.Vertical,true),() => EditModeEnabled && !IsLocked && FindAdjacentSpace(Orientation.Vertical,true) != null);
            MergeWithNextPanelCommand = new RelayCommand(MergeWithNextPanel,() => EditModeEnabled && !IsLocked && Parent != null && FindAdjacentSpace(Parent.GridNode.Orientation,true) != null);
            MergeWithPreviousPanelCommand = new RelayCommand(MergeWithPreviousPanel,() => EditModeEnabled && !IsLocked && Parent != null && FindAdjacentSpace(Parent.GridNode.Orientation,false) != null);

            SetHorizontalAlignmentCommand = new RelayCommand<HorizontalAlignment>(align => { RecordHistory(); SetHorizontalAlignment(align); QueueHistoryCheckpoint(); });
            SetVerticalAlignmentCommand = new RelayCommand<VerticalAlignment>(align => { RecordHistory(); SetVerticalAlignment(align); QueueHistoryCheckpoint(); });
            InitializeEditingCommands();

            OpenWikiCommand = new RelayCommand(() => Process.Start("https://github.com/felixkmh/StartPage-for-Playnite/wiki/Integrating-with-other-Extensions"));
        }

        public async Task InititalizeGrid(Action<GridNode> visitor = null)
        {
            await CreateViewAsync(GridNode, visitor);
        }

        public async Task InitializeAndOpenViewAsync()
        {
            if (GridNode?.ViewProperties is ViewProperties viewProperties)
            {
                // Initialize
                IsInitializing = true;
                IsLoading = true;
                try
                {
                    if (!(viewProperties.view is FrameworkElement))
                    {
                        var initializeWatch = System.Diagnostics.Stopwatch.StartNew();
                        InitializeView();
                        await InitializeViewAsync();
                        ExtensionDiagnostics.Record(LandingPageExtension.Instance, $"Dashboard widget '{viewProperties.ViewId}' initialize: {initializeWatch.ElapsedMilliseconds} ms.");
                    }
                }
                catch (Exception ex)
                {
                    LandingPageExtension.logger.Error(ex, $"Failed to initialize view {viewProperties.ViewId}");
                }
                IsInitializing = false;

                // Loading
                try
                {
                    OpenView();
                    await OpenViewAsync();
                }
                catch (Exception ex)
                {
                    LandingPageExtension.logger.Error(ex, $"Failed to open view {viewProperties.ViewId}");
                }
                IsLoading = false;
            }
        }

        public async Task OpenViewAsync()
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            if (GridNode?.ViewProperties?.view is IAsyncStartPageControl asyncControl)
            {
                await asyncControl.OnViewShownAsync();
            }
            if (GridNode?.ViewProperties?.view is FrameworkElement asyncElement && asyncElement.DataContext is IAsyncStartPageControl asyncContext)
            {
                await asyncContext.OnViewShownAsync();
            }
            var timing = $"Dashboard widget '{GridNode?.ViewProperties?.ViewId}' open: {watch.ElapsedMilliseconds} ms.";
            if (watch.ElapsedMilliseconds >= 100) LandingPageExtension.logger?.Debug(timing);
            else ExtensionDiagnostics.Record(LandingPageExtension.Instance, timing);
        }

        public void OpenView()
        {
            if (GridNode?.ViewProperties?.view is IStartPageControl control)
            {
                control.OnStartPageOpened();
            }
            if (GridNode?.ViewProperties?.view is FrameworkElement element && element.DataContext is IStartPageControl context)
            {
                context.OnStartPageOpened();
            }
        }

        public void SetHorizontalAlignment(HorizontalAlignment align)
        {
            GridNode.HorizontalAlignment = align;
        }

        public void SetVerticalAlignment(VerticalAlignment align)
        {
            GridNode.VerticalAlignment = align;
        }

        private Tuple<GridNodeViewModel,AdjacentPanelMerge> FindAdjacentSpace(Orientation orientation,bool next)
        {
            if(!GridNode.IsLeaf) return null;
            for(var owner = Parent; owner != null; owner = owner.Parent) {
                var plan = AdjacentPanelMerge.Find(owner.GridNode,GridNode,orientation,next);
                if(plan != null) return Tuple.Create(owner,plan);
            }
            return null;
        }
        private void MergeAdjacentSpace(Orientation orientation,bool next)
        {
            if(!EditModeEnabled) return;
            var match = FindAdjacentSpace(orientation,next); if(match == null) return;
            RecordHistory();
            var owner = match.Item1; var plan = match.Item2;
            if(plan.Removed.ViewProperties != null && plan.Kept.ViewProperties != null &&
                LandingPageExtension.Instance.PlayniteApi.Dialogs.ShowMessage("Keep this widget and remove the neighboring widget ("+(plan.Removed.ViewProperties.StartPageViewArgs?.Name ?? plan.Removed.ViewProperties.ViewId)+")? All other panels and widgets will be kept.","Merge adjacent spaces",MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            foreach(var child in owner.View.Children.OfType<GridNodeView>().Select(element => element.DataContext).OfType<GridNodeViewModel>().ToList()) child.DetachLayoutObservers();
            owner.View.Children.Clear();
            plan.Apply();
            if(plan.Removed.ViewProperties != null) OnNodeRemoved(plan.Removed);
            CommandManager.InvalidateRequerySuggested();
            LandingPageExtension.Instance?.startPageViewModel?.SaveCurrentPage();
            ExtensionDiagnostics.Record(LandingPageExtension.Instance,"Merged adjacent spaces: orientation="+orientation+"; next="+next+"; remainingWidgets="+Root.GridNode.ViewCount+".");
        }
        public void MergeWithPreviousPanel() { if(Parent != null) MergeAdjacentSpace(Parent.GridNode.Orientation,false); }
        public void MergeWithNextPanel() { if(Parent != null) MergeAdjacentSpace(Parent.GridNode.Orientation,true); }

        private void RemovePanel()
        {
            if (Parent != null)
            {
                var root = Root.GridNode;
                var index = Parent.GridNode.Children.IndexOf(GridNode);
                var siblings = new List<GridNode>();
                if (index > 0)
                    siblings.Add(Parent.GridNode.Children[index - 1]);
                if (index < Parent.GridNode.Children.Count - 1)
                    siblings.Add(Parent.GridNode.Children[index + 1]);
                KeepLayersOnRemove(Parent.GridNode, GridNode, siblings);
                siblings.ForEach(s => s.Size = new GridLength(s.Size.Value + GridNode.Size.Value / siblings.Count, GridUnitType.Star));
                Parent.GridNode.Children.Remove(GridNode);
                var properties = GridNode.ViewProperties;
                if (properties != null)
                {
                    if (!StaysOnPage(properties)) GridNode.ViewProperties.view = null;
                    GridNode.ViewProperties = null;
                }
                View.Children.Clear();
                GridNode.Minimize(root, null);
            }
        }

        static public void OnNodeRemoved(GridNode removed)
        {
            foreach (var child in removed.Children)
            {
                OnNodeRemoved(child);
            }
            if (!StaysOnPage(removed.ViewProperties)) RemoveWidget(removed.ViewProperties);
        }

        // In an extra page layout (step 26.3) a widget of the normal layout is only left out, with its control and settings kept.
        private static bool StaysOnPage(ViewProperties properties) => properties != null && LandingPageExtension.Instance?.startPageViewModel?.HideInLayout(properties) == true;

        internal static void RemoveWidget(ViewProperties properties)
        {
            if (properties != null)
            {
                LandingPageExtension.Instance?.startPageViewModel?.WidgetRemoved(properties.InstanceId);
                //Debug.WriteLine($"Removed view {removed.ViewProperties.ViewId}, {removed.ViewProperties.InstanceId}.");
                var plugin = LandingPageExtension.Instance.PlayniteApi.Addons.Plugins.FirstOrDefault(p => p.Id == properties.PluginId);
                if (plugin is IStartPageExtension extension)
                {
                    try
                    {
                        extension.OnViewRemoved(properties.ViewId, properties.InstanceId);
                    }
                    catch (Exception ex)
                    {
                        LandingPageExtension.logger.Warn
                            (
                                ex,
                                $"Error when calling OnViewRemoved() on extension {plugin.GetType().Name} with viewId {properties.ViewId} and instanceId {properties.InstanceId}."
                            );
                    }
                }
            }

        }

        private void RemoveCurrentView()
        {
            var properties = GridNode.ViewProperties;
            if (properties != null)
            {
                if (StaysOnPage(properties)) { GridNode.ViewProperties = null; View.Children.Clear(); return; }
                GridNode.ViewProperties.view = null;
                GridNode.ViewProperties = null;
                var plugin = LandingPageExtension.Instance.PlayniteApi.Addons.Plugins.FirstOrDefault(p => p.Id == properties.PluginId);
                if (plugin is IStartPageExtension extension)
                {
                    try
                    {
                        extension.OnViewRemoved(properties.ViewId, properties.InstanceId);
                    }
                    catch (Exception ex)
                    {
                        LandingPageExtension.logger.Warn
                            (
                                ex,
                                $"Error when calling OnViewRemoved() on extension {plugin.GetType().Name} with viewId {properties.ViewId} and instanceId {properties.InstanceId}."
                            );
                    }
                }
            }
            View.Children.Clear();
            GridNode.ViewProperties = null;
        }

        internal static void SwapViewProperties(GridNodeViewModel source, GridNodeViewModel target)
        {
            if (source.GridNode.ViewProperties?.view is UIElement element)
            {
                source.View.Children.Remove(element);
            }
            if (target.GridNode.ViewProperties?.view is UIElement element2)
            {
                target.View.Children.Remove(element2);
            }
            var tempVerticalAlignemnt = source.GridNode.VerticalAlignment;
            var tempHorizontalAlignemnt = source.GridNode.HorizontalAlignment;
            var tempPadding = source.GridNode.Padding;
            source.GridNode.VerticalAlignment = target.GridNode.VerticalAlignment;
            source.GridNode.HorizontalAlignment = target.GridNode.HorizontalAlignment;
            source.GridNode.Padding = target.GridNode.Padding;
            target.GridNode.VerticalAlignment = tempVerticalAlignemnt;
            target.GridNode.HorizontalAlignment = tempHorizontalAlignemnt;
            target.GridNode.Padding = tempPadding;
            var temp = source.GridNode.ViewProperties;
            source.GridNode.ViewProperties = target.GridNode.ViewProperties;
            target.GridNode.ViewProperties = temp;
        }

        private async void Node_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            NotifyEditingProperties(e.PropertyName);
            if (e.PropertyName == nameof(GridNode.Children))
            {
                if (e is PropertyChangedExtendedEventArgs eventArgs && eventArgs.OldValue is ObservableCollection<GridNode> oldValue)
                {
                    oldValue.CollectionChanged -= Children_CollectionChanged;
                }
                await CreateViewAsync(GridNode);
                GridNode.Children.CollectionChanged += Children_CollectionChanged;
                IsLeaf = GridNode.Children.Count == 0;
            }
            if (e.PropertyName == nameof(GridNode.ViewProperties))
            {
                var hasView = false;
                if (GridNode.Children.Count == 0)
                {
                    View.Children.Clear();
                    if (gridNode.ViewProperties is ViewProperties viewProperties)
                    {
                        if (viewProperties.view is FrameworkElement control)
                        {
                            if (control.Parent is Panel panel)
                            {
                                panel.Children.Remove(control);
                            }
                            View.Children.Add(control);
                            hasView = true;
                        }
                        else
                        {
                            var plugin = LandingPageExtension.Instance.PlayniteApi.Addons.Plugins.Where(p => p.Id == viewProperties.PluginId).FirstOrDefault();
                            if (plugin is IStartPageExtension extension)
                            {
                                try
                                {
                                    if (LandingPageExtension.Instance.AllAvailableViews.Values.SelectMany(v => v).Where(v => v.PluginId == viewProperties.PluginId && v.ViewId == viewProperties.ViewId).FirstOrDefault() is StartPageViewArgsBase args)
                                    {
                                        IsInitializing = true;
                                        IsLoading = true;
                                        viewProperties.StartPageViewArgs = args;
                                        FrameworkElement view = null;
                                        if (extension.GetStartPageView(viewProperties.ViewId, viewProperties.InstanceId) is object viewObject)
                                        {
                                            if (viewObject is FrameworkElement control2)
                                            {
                                                view = control2;
                                            } else if (viewObject is IEnumerable<Game> gameView)
                                            {
                                                ShelvesViewModel shelvesViewModel = new ShelvesViewModel(API.Instance, LandingPageExtension.Instance, LandingPageExtension.Instance.SettingsViewModel, viewProperties.InstanceId);
                                                view = new ShelvesView()
                                                {
                                                    DataContext = shelvesViewModel
                                                };
                                            }
                                            
                                        }
                                        if (view is FrameworkElement)
                                        {
                                            view.Name = viewProperties.ViewId;
                                            viewProperties.view = view;
                                            DashboardGameFilter.Attach(view, viewProperties);
                                            ApplyContentScale();
                                            View.Children.Add(view);
                                            hasView = true;
                                        }
                                        if (view is IStartPageControl startPageControl)
                                        {
                                            startPageControl.OnStartPageOpened();
                                        }
                                        if (view?.DataContext is IStartPageControl startPageViewModel)
                                        {
                                            startPageViewModel.OnStartPageOpened();
                                        }
                                        if (view is IAsyncStartPageControl asyncStartPageControl)
                                        {
                                            await asyncStartPageControl.InitializeAsync();
                                            IsInitializing = false;
                                            await asyncStartPageControl.OnViewShownAsync();
                                            IsLoading = false;
                                        }
                                        if (view?.DataContext is IAsyncStartPageControl asyncStartPageViewModel)
                                        {
                                            await asyncStartPageViewModel.InitializeAsync();
                                            IsInitializing = false;
                                            await asyncStartPageViewModel.OnViewShownAsync();
                                            IsLoading = false;
                                        }
                                    }
                                    // Unknown widget: its data stays (ShowMissingWidget below), clearing it lost the user's settings.
                                }
                                catch (Exception ex)
                                {
                                    LandingPageExtension.logger.Error(ex, $"Failed to load view \"{viewProperties.ViewId}\" from Plugin with ID \"{viewProperties.PluginId}\".");
                                }
                                finally
                                {
                                    IsLoading = false;
                                    IsInitializing = false;
                                }
                            }
                            // Another widget may have been put here while this one was loading.
                            if (!hasView && ReferenceEquals(gridNode.ViewProperties, viewProperties) && View.Children.Count == 0)
                            {
                                ShowMissingWidget(viewProperties);
                                hasView = true;
                            }
                        }
                    }
                }
                HasView = hasView;
            }
        }

        private sealed class SplitGroup
        {
            public GridNodeViewModel Owner;
            public int Start, Count;
        }
        private SplitGroup FindIndependentSplitGroup(Orientation outer)
        {
            for (var owner = this; owner != null; owner = owner.Parent) {
                var node = owner.GridNode;
                if (node.Orientation == outer || node.Children.Count < 2 || node.BackgroundChild != null) continue;
                var index = node.Children.ToList().FindIndex(child => child.Enumerate().Contains(GridNode));
                if (index < 0) continue;
                Func<GridNode,bool> eligible = child => child.ViewProperties == null && child.BackgroundChild == null && child.Orientation == outer
                    && child.Size.IsStar && child.Size.Value > 0 && child.Children.Count >= 2
                    && child.Children.All(cell => cell.Size.IsStar && cell.Size.Value > 0);
                if (!eligible(node.Children[index])) continue;
                var reference = node.Children[index].Children.Select(cell => cell.Size.Value).ToArray();
                var sum = reference.Sum();
                Func<GridNode,bool> matches = child => eligible(child) && child.Children.Count == reference.Length
                    && child.Children.Select((cell,i) => Math.Abs(cell.Size.Value / child.Children.Sum(item => item.Size.Value) - reference[i]/sum) < .000001).All(equal => equal);
                var start = index; var end = index;
                while (start > 0 && matches(node.Children[start-1])) start--;
                while (end+1 < node.Children.Count && matches(node.Children[end+1])) end++;
                // Fixed headers/toolbars can stay outside the matrix. Other star-sized siblings
                // would share the recovered splitter space and move when the matrix is regrouped.
                if (end > start && !node.Children.Take(start).Concat(node.Children.Skip(end+1)).Any(child => child.Size.IsStar))
                    return new SplitGroup { Owner = owner, Start = start, Count = end-start+1 };
            }
            return null;
        }
        // Reparenting retained widgets is a layout change, not removal of their provider data.
        private void DetachLayoutObservers()
        {
            foreach (var child in View.Children.OfType<GridNodeView>().Select(element => element.DataContext).OfType<GridNodeViewModel>().ToList()) child.DetachLayoutObservers();
            WatchLook(null);
            GridNode.PropertyChanged -= Node_PropertyChanged;
            GridNode.Children.CollectionChanged -= Children_CollectionChanged;
            View.Children.Clear();
        }
        private void MakeSplitsIndependent(Orientation outer)
        {
            var group = FindIndependentSplitGroup(outer);
            if (group == null || !EditModeEnabled) return;
            RecordHistory();
            var owner = group.Owner;
            var stripes = owner.GridNode.Children.Skip(group.Start).Take(group.Count).ToArray();
            var columnSizes = stripes[0].Children.Select(cell => cell.Size).ToArray();
            var stripeSizes = stripes.Select(stripe => stripe.Size).ToArray();
            var replacement = new GridNode { Orientation = outer, Size = new GridLength(stripeSizes.Sum(size => size.Value),GridUnitType.Star) };
            // Unsubscribe obsolete view models before reusing their nodes and cached controls.
            foreach (var child in owner.View.Children.OfType<GridNodeView>().Select(element => element.DataContext).OfType<GridNodeViewModel>().ToList()) child.DetachLayoutObservers();
            owner.View.Children.Clear();
            for (var column = 0; column < columnSizes.Length; column++) {
                var strip = new GridNode { Orientation = owner.GridNode.Orientation, Size = columnSizes[column] };
                for (var row = 0; row < stripes.Length; row++) {
                    var cell = stripes[row].Children[column]; cell.Size = stripeSizes[row]; strip.Children.Add(cell);
                }
                replacement.Children.Add(strip);
            }
            var children = owner.GridNode.Children.Take(group.Start).Concat(new[] { replacement })
                .Concat(owner.GridNode.Children.Skip(group.Start+group.Count));
            owner.GridNode.Children = new ObservableCollection<GridNode>(children);
            CommandManager.InvalidateRequerySuggested();
            LandingPageExtension.Instance?.startPageViewModel?.SaveCurrentPage();
            ExtensionDiagnostics.Record(LandingPageExtension.Instance,"Independent layout splits: " + (outer == Orientation.Horizontal ? "column heights" : "row widths")
                + "; widgets=" + replacement.ViewCount + ".");
        }

        private void Split(Orientation orientation)
        {
            if (Parent != null)
            {
                if (Parent.GridNode.Children.Count == 0)
                {
                    Parent.GridNode.Orientation = orientation;
                    var temp = GridNode.ViewProperties;
                    GridNode.ViewProperties = null;
                    Parent.GridNode.Children.Add(new GridNode() { ViewProperties = temp, Orientation = GridNode.Orientation, Padding = GridNode.Padding });
                    Parent.GridNode.Children.Add(new GridNode());
                    return;
                }
                else if (Parent.GridNode.Orientation == orientation && !IsBackgroundLayer)
                {
                    var index = Parent.GridNode.Children.IndexOf(GridNode);
                    var length = GridNode.Size.Value / 2;
                    Parent.GridNode.Children[index].Size = new GridLength(length, GridUnitType.Star);
                    Parent.GridNode.Children.Insert(index + 1, new GridNode() { Size = new GridLength(length, GridUnitType.Star) });
                    return;
                }
            }

            if (GridNode.Children.Count == 0)
            {
                GridNode.Orientation = orientation;
                var temp = GridNode.ViewProperties;
                GridNode.ViewProperties = null;
                GridNode.Children.Add(new GridNode()
                {
                    ViewProperties = temp,
                    Orientation = GridNode.Orientation,
                    Padding = GridNode.Padding,
                    HorizontalAlignment = GridNode.HorizontalAlignment,
                    VerticalAlignment = GridNode.VerticalAlignment
                });
                GridNode.Children.Add(new GridNode());
                return;
            }
            else if (GridNode.Orientation == orientation)
            {
                GridNode.Children.Add(new GridNode());
                return;
            }
        }

        private async Task CreateViewAsync(GridNode node, Action<GridNode> visitor = null)
        {
            // The old panels' models would keep listening to the layout (and be kept in memory by it) after every rebuild.
            foreach (var child in View.Children.OfType<GridNodeView>().Select(element => element.DataContext).OfType<GridNodeViewModel>().ToList()) child.DetachLayoutObservers();
            View.Children.Clear();
            View.RowDefinitions.Clear();
            View.ColumnDefinitions.Clear();
            if (node.Children.Count == 0)
            {
                if (gridNode.ViewProperties is ViewProperties viewProperties)
                {
                    if (viewProperties.view is FrameworkElement control)
                    {
                        if (control.Parent is Panel panel)
                        {
                            panel.Children.Remove(control);
                        }
                        View.Children.Add(control);
                        HasView = true;
                        IsLeaf = node.Children.Count == 0;
                        IsInitializing = false;
                        IsLoading = false;
                    } else
                    {
                        IsInitializing = true;
                        IsLoading = true;
                    }
                }
            }
            else
            {
                HasView = node?.ViewProperties?.view != null;
                if (node.Orientation == Orientation.Horizontal)
                {
                    for (int i = 0; i < node.Children.Count; i++)
                    {
                        var column = new ColumnDefinition();
                        column.SetBinding(ColumnDefinition.WidthProperty, new Binding("Size") { Source = node.Children[i], Mode = BindingMode.TwoWay });
                        View.ColumnDefinitions.Add(column);
                        if (i < node.Children.Count - 1)
                        {
                            View.ColumnDefinitions.Add(new ColumnDefinition() { Width = new GridLength(SeparatorLength) });
                        }
                    }
                }
                else
                {
                    for (int i = 0; i < node.Children.Count; i++)
                    {
                        var row = new RowDefinition();
                        row.SetBinding(RowDefinition.HeightProperty, new Binding("Size") { Source = node.Children[i], Mode = BindingMode.TwoWay });
                        View.RowDefinitions.Add(row);
                        if (i < node.Children.Count - 1)
                        {
                            View.RowDefinitions.Add(new RowDefinition() { Height = new GridLength(SeparatorLength) });
                        }
                    }
                }
                if (node.Children.Count > 0)
                {
                    Action<UIElement, int> setGridPosition = Grid.SetRow;
                    if (node.Orientation == Orientation.Horizontal)
                    {
                        setGridPosition = Grid.SetColumn;
                    }
                    for (int i = 0; i < node.Children.Count; ++i)
                    {
                        var child = node.Children[i];
                        GridNodeViewModel gridNodeViewModel = new GridNodeViewModel(node.Children[i]) { Parent = this, EditModeEnabled = EditModeEnabled };
                        await gridNodeViewModel.InititalizeGrid(visitor);
                        var element = new GridNodeView { DataContext = gridNodeViewModel };
                        setGridPosition(element, View.Children.Count);
                        View.Children.Add(element);
                        if (i < node.Children.Count - 1)
                        {
                            var curr = i;
                            var sep = new GridSplitter() { HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch };
                            sep.DragStarted += (sender, args) => RecordHistory();
                            sep.DragCompleted += (sender, args) => QueueHistoryCheckpoint();
                            WindowChrome.SetIsHitTestVisibleInChrome(sep, true);

                            var mergeItem = GetMergeMenuItem(node, curr);
                            var addItem = GetAddMenuItem(node);
                            sep.ContextMenu = new ContextMenu() { DataContext = this };
                            sep.ContextMenu.Items.Add(mergeItem);
                            sep.ContextMenu.Items.Add(addItem);

                            setGridPosition(sep, View.Children.Count);
                            View.Children.Add(sep);
                        }
                    }
                }
            }
            IsLeaf = node.Children.Count == 0;
            ApplyChildConstraints();

            visitor?.Invoke(node);
        }

        private async Task InitializeViewAsync()
        {
            var tasks = new List<Task>();

            if (GridNode?.ViewProperties?.view is FrameworkElement view)
            {
                if (view is IAsyncStartPageControl asynControl)
                {
                    await asynControl.InitializeAsync();
                }
                if (view.DataContext is IAsyncStartPageControl asynDataContext)
                {
                    await asynDataContext.InitializeAsync();
                }
            }
        }

        private void InitializeView()
        {
            var node = GridNode;
            var viewProperties = node?.ViewProperties;
            var hasView = false;
            var plugin = LandingPageExtension.Instance.PlayniteApi.Addons.Plugins.Where(p => p.Id == viewProperties.PluginId).FirstOrDefault();
            if (plugin is IStartPageExtension extension)
            {
                try
                {
                    if (LandingPageExtension.Instance.AllAvailableViews.Values.SelectMany(v => v).Where(v => v.PluginId == viewProperties.PluginId && v.ViewId == viewProperties.ViewId).FirstOrDefault() is StartPageViewArgsBase args)
                    {

                        viewProperties.StartPageViewArgs = args;
                        FrameworkElement view = null;
                        if (extension.GetStartPageView(viewProperties.ViewId, viewProperties.InstanceId) is FrameworkElement control2)
                        {
                            view = control2;
                        }
                        if (view is FrameworkElement)
                        {
                            view.Name = viewProperties.ViewId;
                            viewProperties.view = view;
                            DashboardGameFilter.Attach(view, viewProperties);
                            ApplyContentScale();
                            View.Children.Add(view);
                            hasView = true;
                        }
                    }
                    else
                    {
                        // Keep profile/layout data when the provider is unavailable.
                    }
                    HasView = hasView;
                    IsLeaf = node.Children.Count == 0;
                }
                catch (Exception ex)
                {
                    LandingPageExtension.logger.Error(ex, $"Failed to load view \"{viewProperties.ViewId}\" from Plugin with ID \"{viewProperties.PluginId}\".");
                }
            }
            if (!hasView)
            {
                ShowMissingWidget(viewProperties);
                HasView = true;
                IsLeaf = node.Children.Count == 0;
            }
            IsInitializing = false;
        }

        // Keeps the place and the saved settings of a widget whose extension is missing, disabled or does not know it.
        private void ShowMissingWidget(ViewProperties viewProperties)
        {
            var message = new TextBlock
            {
                Text = "Widget unavailable: " + viewProperties.ViewId + "\nEnable or install its extension to restore it. Its saved settings are retained.",
                TextWrapping = TextWrapping.Wrap, Margin = new Thickness(12), Tag = "StartPage.MissingWidget"
            };
            message.SetResourceReference(TextBlock.StyleProperty, "BaseTextBlockStyle");
            message.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            viewProperties.view = message;
            View.Children.Add(message);
        }

        private static MenuItem GetAddMenuItem(GridNode node)
        {
            MenuItem addItem = new MenuItem
            {
                Header = ResourceProvider.GetString("LOC_SPG_AddPanel")
            };
            addItem.Items.Add(new MenuItem
            {
                Header = node.Orientation == Orientation.Horizontal ? ResourceProvider.GetString("LOC_SPG_AddPanelLeft") : ResourceProvider.GetString("LOC_SPG_AddPanelTop"),
                Command = new RelayCommand(() =>
                {
                    var index = node.BackgroundChild == node.Children.First() ? 1 : 0;
                    var newSize = node.Children[index].Size.Value / 2;
                    var newNode = new GridNode { Size = new GridLength(newSize, GridUnitType.Star) };
                    node.Children.Insert(index, newNode);
                })
            });
            addItem.Items.Add(new MenuItem
            {
                Header = node.Orientation == Orientation.Horizontal ? ResourceProvider.GetString("LOC_SPG_AddPanelRight") : ResourceProvider.GetString("LOC_SPG_AddPanelBottom"),
                Command = new RelayCommand(() =>
                {
                    var index = node.BackgroundChild == node.Children.Last() ? node.Children.Count - 1 : node.Children.Count;
                    var newSize = node.Children[index - 1].Size.Value / 2;
                    var newNode = new GridNode { Size = new GridLength(newSize, GridUnitType.Star) };
                    node.Children.Insert(index, newNode);
                })
            });
            return addItem;
        }

        private MenuItem GetMergeMenuItem(GridNode node,int curr)
        {
            var item = new MenuItem { Header = "Merge adjacent spaces",IsEnabled = node.Children[curr].IsLeaf && node.Children[curr+1].IsLeaf,
                ToolTip = "For nested layouts, use a panel's Merge adjacent space menu to preserve the panels around it." };
            Action<int> merge = index => {
                var model = View.Children.OfType<GridNodeView>().Select(view => view.DataContext).OfType<GridNodeViewModel>().FirstOrDefault(view => view.GridNode == node.Children[index]);
                model?.MergeAdjacentSpace(node.Orientation,index == curr);
            };
            item.Items.Add(new MenuItem { Header = node.Orientation == Orientation.Horizontal ? "Merge from left panel" : "Merge from upper panel",Command = new RelayCommand(() => merge(curr)) });
            item.Items.Add(new MenuItem { Header = node.Orientation == Orientation.Horizontal ? "Merge from right panel" : "Merge from lower panel",Command = new RelayCommand(() => merge(curr+1)) });
            return item;
        }

        private async void Children_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Remove || e.Action == NotifyCollectionChangedAction.Reset)
            {
                foreach (GridNode removed in e.OldItems)
                {
                    var model = View.Children.OfType<FrameworkElement>().FirstOrDefault(fe =>
                    {
                        if (fe.DataContext is GridNodeViewModel m)
                        {
                            return m.GridNode == removed;
                        }
                        return false;
                    })?.DataContext as GridNodeViewModel;
                    if (model != null)
                    {
                        for (int i = model.GridNode.Children.Count - 1; i >= 0; i--)
                        {
                            model.GridNode.Children.RemoveAt(i);
                        }
                        OnNodeRemoved(removed);
                        if (model.GridNode.ViewProperties != null)
                        {
                            var props = model.GridNode.ViewProperties;
                            model.GridNode.ViewProperties = null;
                        }
                    }
                }
            }
            await CreateViewAsync(GridNode);
        }
    }
}
