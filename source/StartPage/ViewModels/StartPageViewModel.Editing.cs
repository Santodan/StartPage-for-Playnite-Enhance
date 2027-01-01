using LandingPage.Models;
using LandingPage.Models.Layout;
using LandingPage.ViewModels.Layout;
using Playnite.SDK;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;

namespace LandingPage.ViewModels
{
    // Step 25.1: Edit Mode session (undo/redo/discard, clear page, tips, empty-page hint) and page navigation
    // (hidden pages, wrap-around, shortcuts, auto-rotation, start page, duplicating and creating pages from templates).
    public partial class StartPageViewModel
    {
        public LayoutHistory LayoutHistory { get; } = new LayoutHistory();
        public ICommand UndoLayoutCommand { get; private set; }
        public ICommand RedoLayoutCommand { get; private set; }
        public ICommand DiscardLayoutCommand { get; private set; }
        public ICommand ClearPageCommand { get; private set; }
        public ICommand ToggleEditModeCommand { get; private set; }
        public ICommand DismissEditTipsCommand { get; private set; }
        public ICommand HideEditTipsCommand { get; private set; }
        public ICommand ShowEditTipsCommand { get; private set; }
        public ICommand DuplicatePageCommand { get; private set; }
        public ICommand FirstPageCommand { get; private set; }
        public ICommand LastPageCommand { get; private set; }

        public bool IsEditMode => RootNodeViewModel?.EditModeEnabled == true;
        private bool editTipsHiddenThisSession;
        public bool ShowEditTips => IsEditMode && !editTipsHiddenThisSession && Settings.Settings.ShowEditModeTips;
        private bool isCurrentPageEmpty;
        public bool IsCurrentPageEmpty { get => isCurrentPageEmpty; private set { if (value != isCurrentPageEmpty) SetValue(ref isCurrentPageEmpty, value); } }
        public string UndoToolTip => LayoutHistory.CanUndo ? "Undo (Ctrl+Z) - " + LayoutHistory.UndoCount + " step(s)" : "Nothing to undo";
        public string RedoToolTip => LayoutHistory.CanRedo ? "Redo (Ctrl+Y) - " + LayoutHistory.RedoCount + " step(s)" : "Nothing to redo";

        private GridNodeViewModel observedRoot;
        private DispatcherTimer historyTimer;

        private void InitializeEditing()
        {
            UndoLayoutCommand = new RelayCommand(() => { if (LayoutHistory.Undo()) AfterHistoryChange(); }, () => IsEditMode && LayoutHistory.CanUndo);
            RedoLayoutCommand = new RelayCommand(() => { if (LayoutHistory.Redo()) AfterHistoryChange(); }, () => IsEditMode && LayoutHistory.CanRedo);
            DiscardLayoutCommand = new RelayCommand(() =>
            {
                if (playniteAPI?.Dialogs != null && LayoutHistory.HasChanges
                    && playniteAPI.Dialogs.ShowMessage("Discard the layout changes made since you entered Edit Mode?", "Edit Mode", System.Windows.MessageBoxButton.YesNo) != System.Windows.MessageBoxResult.Yes) return;
                LayoutHistory.Discard();
                ExitEditModeCommand.Execute(null);
            }, () => IsEditMode);
            ClearPageCommand = new RelayCommand(ClearCurrentPage, () => IsEditMode && RootNodeViewModel?.GridNode.Enumerate().Any(node => node.ViewProperties != null || node.Children.Count > 0) == true);
            ToggleEditModeCommand = new RelayCommand(() => { if (IsEditMode) ExitEditModeCommand.Execute(null); else EnterEditModeCommand.Execute(null); });
            DismissEditTipsCommand = new RelayCommand(() => { Settings.Settings.ShowEditModeTips = false; plugin?.SavePluginSettings(Settings.Settings); OnPropertyChanged(nameof(ShowEditTips)); });
            HideEditTipsCommand = new RelayCommand(() => { editTipsHiddenThisSession = true; OnPropertyChanged(nameof(ShowEditTips)); });
            ShowEditTipsCommand = new RelayCommand(() => { editTipsHiddenThisSession = false; Settings.Settings.ShowEditModeTips = true; OnPropertyChanged(nameof(ShowEditTips)); });
            DuplicatePageCommand = new RelayCommand(async () => await DuplicatePageAsync(SelectedPage), () => CanChangePages && SelectedPage != null);
            FirstPageCommand = new RelayCommand(async () => { var pages = NavigationPages; if (pages.Count > 0) await SwitchPageAsync(pages[0]); }, () => CanChangePages && NavigationPages.Count > 1);
            LastPageCommand = new RelayCommand(async () => { var pages = NavigationPages; if (pages.Count > 0) await SwitchPageAsync(pages[pages.Count - 1]); }, () => CanChangePages && NavigationPages.Count > 1);
            LayoutHistory.Changed += () => { OnPropertyChanged(nameof(UndoToolTip)); OnPropertyChanged(nameof(RedoToolTip)); CommandManager.InvalidateRequerySuggested(); RefreshEmptyPage(); };
            historyTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(1000) };
            historyTimer.Tick += (sender, args) => { try { LayoutHistory.CheckpointIfChanged(); } catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Edit Mode history checkpoint failed."); } };
            PropertyChanged += (sender, args) => { if (args.PropertyName == nameof(RootNodeViewModel)) ObserveRoot(); };
            Settings.PropertyChanged += (sender, args) => { if (args.PropertyName == nameof(LandingPageSettingsViewModel.Settings)) { WatchEditPreferences(); OnPropertyChanged(nameof(ShowEditTips)); RefreshNavigation(); } };
            WatchEditPreferences();
            ObserveRoot();
            InitializeNavigation();
        }

        private LandingPageSettings watchedPreferences;
        // Edit Mode display options changed from the Edit Mode bar apply to the panels immediately.
        private void WatchEditPreferences()
        {
            if (watchedPreferences != null) watchedPreferences.PropertyChanged -= EditPreferenceChanged;
            watchedPreferences = Settings.Settings;
            if (watchedPreferences != null) watchedPreferences.PropertyChanged += EditPreferenceChanged;
        }

        private void EditPreferenceChanged(object sender, PropertyChangedEventArgs args)
        {
            switch (args.PropertyName)
            {
                case nameof(LandingPageSettings.EditModeShowPanelSizes): case nameof(LandingPageSettings.EditModeQuickButtons):
                case nameof(LandingPageSettings.EditModeAccentColor): case nameof(LandingPageSettings.EditModeSnap):
                    if (RootNodeViewModel != null) foreach (var node in RootNodeViewModel.AllNodes.ToList()) node.RefreshEditPreferences();
                    break;
                case nameof(LandingPageSettings.ShowEditModeTips):
                    OnPropertyChanged(nameof(ShowEditTips)); break;
            }
        }

        private void AfterHistoryChange()
        {
            OnPropertyChanged(nameof(UndoToolTip)); OnPropertyChanged(nameof(RedoToolTip));
            CommandManager.InvalidateRequerySuggested();
        }

        private void ObserveRoot()
        {
            if (observedRoot != null) observedRoot.PropertyChanged -= RootPropertyChanged;
            observedRoot = RootNodeViewModel;
            if (observedRoot != null) observedRoot.PropertyChanged += RootPropertyChanged;
            SyncEditSession();
        }

        private void RootPropertyChanged(object sender, PropertyChangedEventArgs args)
        {
            if (args.PropertyName == nameof(GridNodeViewModel.EditModeEnabled)) SyncEditSession();
        }

        // Starts an undo session when Edit Mode turns on for the displayed page and ends it when Edit Mode ends.
        private void SyncEditSession()
        {
            var editing = RootNodeViewModel?.EditModeEnabled == true;
            if (editing && LayoutHistory.Root != RootNodeViewModel) { LayoutHistory.Begin(RootNodeViewModel); historyTimer?.Start(); }
            else if (!editing && LayoutHistory.Root != null) { historyTimer?.Stop(); LayoutHistory.End(); }
            OnPropertyChanged(nameof(IsEditMode)); OnPropertyChanged(nameof(ShowEditTips));
            AfterHistoryChange();
            RefreshEmptyPage();
        }

        internal void RefreshEmptyPage()
        {
            var root = RootNodeViewModel?.GridNode;
            IsCurrentPageEmpty = root != null && !root.Enumerate().Any(node => node.ViewProperties != null);
        }

        // Removes every widget and panel from the displayed page, leaving one empty panel (undo brings them back).
        private void ClearCurrentPage()
        {
            if (playniteAPI?.Dialogs != null && playniteAPI.Dialogs.ShowMessage("Remove every widget and panel from this page? You can undo this until you leave Edit Mode.",
                "Clear page", System.Windows.MessageBoxButton.YesNo) != System.Windows.MessageBoxResult.Yes) return;
            LayoutHistory.Checkpoint();
            var root = RootNodeViewModel;
            foreach (var view in root.GridNode.Enumerate().Select(node => node.ViewProperties).Where(view => view != null).ToList())
            {
                if (HideInLayout(view)) continue;
                view.view = null;
                GridNodeViewModel.OnNodeRemoved(new GridNode { ViewProperties = view });
            }
            root.ReplaceLayout(new GridNode { Orientation = root.GridNode.Orientation, PanelGap = root.GridNode.PanelGap });
            LayoutHistory.Checkpoint();
            RefreshEmptyPage();
        }

        // ----- Navigation -----

        // Pages reachable with previous/next, the page selector, page dots, shortcuts and auto-rotation:
        // every page not hidden from navigation, plus the current page.
        public IReadOnlyList<DashboardPage> NavigationPages => Pages?.Where(page => !page.HideFromNavigation || page == SelectedPage).ToList() ?? new List<DashboardPage>();

        public sealed class StartupPageChoice
        {
            public Guid Id { get; set; }
            public string Name { get; set; }
        }
        // Guid.Empty stands for "the last page used" so the selector can show it as selected.
        public IReadOnlyList<StartupPageChoice> StartupPageChoices
            => new[] { new StartupPageChoice { Id = Guid.Empty, Name = "The last page used" } }.Concat(Pages.Select(page => new StartupPageChoice { Id = page.Id, Name = page.DisplayName })).ToList();
        public Guid StartupPageId
        {
            get { var id = Settings.Settings.StartupPageId; return id != null && Pages.Any(page => page.Id == id.Value) ? id.Value : Guid.Empty; }
            set { Settings.Settings.StartupPageId = value == Guid.Empty ? (Guid?)null : value; OnPropertyChanged(nameof(StartupPageId)); }
        }

        public double PageGap
        {
            get => RootNodeViewModel?.GridNode.EffectivePanelGap ?? 5;
            set
            {
                if (RootNodeViewModel == null) return;
                RootNodeViewModel.GridNode.PanelGap = Math.Max(0, Math.Min(100, Math.Round(value)));
                OnPropertyChanged(nameof(PageGap));
            }
        }

        private readonly List<DashboardPage> watchedPages = new List<DashboardPage>();
        private DispatcherTimer rotationTimer;
        private int rotationElapsed;
        private bool isPointerOverDashboard;
        public bool IsPointerOverDashboard { get => isPointerOverDashboard; set { isPointerOverDashboard = value; if (value && Settings.Settings.AutoRotatePauseOnHover) rotationElapsed = 0; } }
        private static bool startupPageApplied;

        private void InitializeNavigation()
        {
            PropertyChanged += (sender, args) =>
            {
                if (args.PropertyName == nameof(SelectedPage) || args.PropertyName == nameof(Pages)) RefreshNavigation();
                if (args.PropertyName == nameof(RootNodeViewModel)) OnPropertyChanged(nameof(PageGap));
            };
            RefreshNavigation();
            rotationTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromSeconds(1) };
            rotationTimer.Tick += async (sender, args) =>
            {
                try { await RotationTickAsync(); }
                catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Dashboard auto-rotation failed."); }
            };
            rotationTimer.Start();
        }

        // Re-reads hidden pages, names and order for the selector, dots and navigation commands.
        internal void RefreshNavigation()
        {
            foreach (var page in watchedPages) page.PropertyChanged -= WatchedPageChanged;
            watchedPages.Clear();
            if (Pages != null) foreach (var page in Pages) { page.PropertyChanged += WatchedPageChanged; watchedPages.Add(page); }
            OnPropertyChanged(nameof(NavigationPages)); OnPropertyChanged(nameof(StartupPageChoices)); OnPropertyChanged(nameof(StartupPageId));
            CommandManager.InvalidateRequerySuggested();
        }

        private void WatchedPageChanged(object sender, PropertyChangedEventArgs args)
        {
            if (sender == SelectedPage && (args.PropertyName == nameof(DashboardPage.HideCaption) ||
                args.PropertyName == nameof(DashboardPage.AutoHideSidebar))) plugin.ApplyPlayniteChrome();
            if (args.PropertyName == nameof(DashboardPage.HideFromNavigation) || args.PropertyName == nameof(DashboardPage.Name)
                || args.PropertyName == nameof(DashboardPage.Icon) || args.PropertyName == nameof(DashboardPage.DisplayName) || args.PropertyName == nameof(DashboardPage.AccentColor))
            { OnPropertyChanged(nameof(NavigationPages)); OnPropertyChanged(nameof(StartupPageChoices)); CommandManager.InvalidateRequerySuggested(); }
        }

        // The page `offset` steps away among the navigation pages, wrapping around when asked; null when there is none.
        internal DashboardPage NeighborPage(int offset, bool wrap)
        {
            var pages = NavigationPages;
            var index = pages.ToList().IndexOf(SelectedPage);
            if (pages.Count < 2 || index < 0) return null;
            var target = index + offset;
            if (wrap) target = ((target % pages.Count) + pages.Count) % pages.Count;
            return target >= 0 && target < pages.Count && target != index ? pages[target] : null;
        }

        internal bool CanNavigate(int offset) => CanChangePages && NeighborPage(offset, Settings.Settings.PageNavigationWrapAround) != null;
        internal async Task NavigateAsync(int offset)
        {
            var target = NeighborPage(offset, Settings.Settings.PageNavigationWrapAround);
            if (target != null && CanChangePages) await SwitchPageAsync(target, offset > 0);
        }

        // Ctrl+1..9: the n-th navigation page (1-based).
        internal async Task GoToPageNumberAsync(int number)
        {
            var pages = NavigationPages;
            if (number >= 1 && number <= pages.Count && CanChangePages) await SwitchPageAsync(pages[number - 1]);
        }

        public ICommand AddStartupRuleCommand => new RelayCommand(() =>
        {
            Settings.Settings.StartupPageRules.Add(new LandingPage.Settings.StartupPageRule { PageId = SelectedPage?.Id ?? Guid.Empty });
            lastScheduledPage = ScheduledPage(DateTime.Now);
        });
        public ICommand RemoveStartupRuleCommand => new RelayCommand<LandingPage.Settings.StartupPageRule>(rule => { if (rule != null) Settings.Settings.StartupPageRules.Remove(rule); });

        private Guid? lastScheduledPage;
        private bool scheduleInitialized;
        private int scheduleTicks;

        internal Guid? ScheduledPage(DateTime now) => LandingPage.Settings.StartupPageRule.PageFor(Settings.Settings.StartupPageRules, now, id => Pages.Any(page => page.Id == id));

        // When "switch while running" is on and a different time rule starts, open its page once; you can still move away.
        internal async Task CheckScheduleAsync(DateTime now)
        {
            var scheduled = ScheduledPage(now);
            if (!scheduleInitialized) { scheduleInitialized = true; lastScheduledPage = scheduled; return; }
            if (scheduled == lastScheduledPage) return;
            lastScheduledPage = scheduled;
            if (scheduled == null || !Settings.Settings.SwitchByScheduleWhileRunning || IsEditMode || IsSwitchingPage || IsLoading || pageEditSnapshot != null) return;
            var page = Pages.FirstOrDefault(item => item.Id == scheduled.Value);
            if (page != null && page != SelectedPage) await SwitchPageAsync(page);
        }

        private async Task RotationTickAsync()
        {
            if (++scheduleTicks >= 15 || !scheduleInitialized) { scheduleTicks = 0; await CheckScheduleAsync(DateTime.Now); }
            var settings = Settings.Settings;
            if (!settings.AutoRotatePages || !isPageVisible || IsEditMode || IsSwitchingPage || IsLoading || pageEditSnapshot != null
                || (settings.AutoRotatePauseOnHover && IsPointerOverDashboard) || NavigationPages.Count < 2)
            { rotationElapsed = 0; return; }
            if (++rotationElapsed < settings.AutoRotateSeconds) return;
            rotationElapsed = 0;
            var next = NeighborPage(1, true);
            if (next != null) await SwitchPageAsync(next, true);
        }

        internal void ResetRotation() => rotationElapsed = 0;

        // Moves the active page to the configured start page once per Playnite session, before the layout is built.
        internal static void ApplyStartupPage(LandingPageSettings settings) => ApplyStartupPage(settings, DateTime.Now);

        internal static void ApplyStartupPage(LandingPageSettings settings, DateTime now)
        {
            if (startupPageApplied) return;
            startupPageApplied = true;
            if (settings.DashboardPages == null) return;
            var id = LandingPage.Settings.StartupPageRule.PageFor(settings.StartupPageRules, now, page => settings.DashboardPages.Any(item => item.Id == page)) ?? settings.StartupPageId;
            if (id == null) return;
            DashboardPages.Ensure(settings);
            var target = settings.DashboardPages.FirstOrDefault(page => page.Id == id.Value);
            if (target == null || target.Id == settings.ActiveDashboardPageId) return;
            settings.ActiveDashboardPageId = target.Id;
            settings.GridLayout = target.Layout;
            if (DashboardPages.UsesGlobalBackground(settings, target)) settings.GlobalDashboardBackground?.Apply(settings);
            else target.Background.Apply(settings);
        }

        // ----- Duplicating and creating pages -----

        public sealed class PageStartOption
        {
            public string Name { get; set; }
            internal Func<string, DashboardPage> Create { get; set; }
        }
        private IReadOnlyList<PageStartOption> pageStartOptions;
        public IReadOnlyList<PageStartOption> PageStartOptions => pageStartOptions ?? (pageStartOptions = BuildPageStartOptions());
        private PageStartOption selectedPageStart;
        public PageStartOption SelectedPageStart { get => selectedPageStart ?? PageStartOptions.FirstOrDefault(); set => SetValue(ref selectedPageStart, value); }
        private string pageCreationStatus;
        public string PageCreationStatus { get => pageCreationStatus; private set => SetValue(ref pageCreationStatus, value); }

        internal void RefreshPageStartOptions()
        {
            var selected = SelectedPageStart?.Name;
            pageStartOptions = BuildPageStartOptions();
            selectedPageStart = pageStartOptions.FirstOrDefault(option => option.Name == selected) ?? pageStartOptions.FirstOrDefault();
            OnPropertyChanged(nameof(PageStartOptions)); OnPropertyChanged(nameof(SelectedPageStart));
        }

        private IReadOnlyList<PageStartOption> BuildPageStartOptions()
        {
            var options = new List<PageStartOption>
            {
                new PageStartOption { Name = "Empty page (toolbar and one empty panel)", Create = name => null },
                new PageStartOption { Name = "Copy of the current page", Create = name => CreatePageCopy(SelectedPage, name) }
            };
            IEnumerable<Tuple<string, DashboardProfile>> sources = (Profiles ?? Enumerable.Empty<DashboardProfile>()).Select(profile => Tuple.Create("Saved profile", profile));
            if (StarterProfiles != null) sources = sources.Concat(StarterProfiles.Select(template => Tuple.Create("Starter profile", template.Profile)));
            foreach (var source in sources)
            {
                var pages = source.Item2?.Snapshot?.Pages;
                if (pages == null) continue;
                for (var index = 0; index < pages.Count; index++)
                {
                    var profile = source.Item2; var pageIndex = index;
                    options.Add(new PageStartOption
                    {
                        Name = source.Item1 + " “" + profile.Name + "” › " + pages[index].Name,
                        Create = name => CreatePageFromProfile(profile, pageIndex, name)
                    });
                }
            }
            return options;
        }

        private int lastSkippedWidgets;

        // Makes the widgets of a copied page independent: new instance ids, copied shelves, and single-instance
        // extension widgets left out (counted in lastSkippedWidgets).
        private void MakeWidgetsIndependent(DashboardPage copy, Func<Guid, Settings.ShelvesSettings> shelvesFor)
        {
            lastSkippedWidgets = 0;
            var settings = Settings.Settings;
            var renamed = new Dictionary<Guid, Guid>();
            foreach (var node in copy.Layout.Enumerate().ToList())
            {
                var view = node.ViewProperties;
                if (view == null) continue;
                var builtin = view.PluginId == plugin.Id;
                var args = plugin.AllAvailableViews.Values.SelectMany(views => views).FirstOrDefault(item => item.PluginId == view.PluginId && item.ViewId == view.ViewId);
                if (!builtin && args?.AllowMultipleInstances != true) { node.ViewProperties = null; lastSkippedWidgets++; continue; }
                var original = view.InstanceId;
                view.InstanceId = Guid.NewGuid();
                renamed[original] = view.InstanceId;
                if (view.ViewId == "GameShelves")
                {
                    var shelves = shelvesFor(original);
                    if (shelves != null)
                    {
                        if (settings.ShelveInstanceSettings == null) settings.ShelveInstanceSettings = new Dictionary<Guid, Settings.ShelvesSettings>();
                        settings.ShelveInstanceSettings[view.InstanceId] = DashboardProfiles.Clone(shelves);
                    }
                }
            }
            PageLayouts.Remap(copy, renamed);
        }

        private Settings.ShelvesSettings LiveShelves(Guid id)
        {
            if (plugin.shelvesViewModels != null && plugin.shelvesViewModels.TryGetValue(id, out var live)) return live.Shelves;
            return Settings.Settings.ShelveInstanceSettings != null && Settings.Settings.ShelveInstanceSettings.TryGetValue(id, out var saved) ? saved : null;
        }

        internal DashboardPage CreatePageCopy(DashboardPage source, string name)
        {
            if (source == null) return null;
            CaptureCurrentPage();
            var copy = DashboardProfiles.Clone(source);
            copy.Id = Guid.NewGuid();
            copy.Name = DashboardPages.UniqueName(Settings.Settings, string.IsNullOrWhiteSpace(name) || name == "New page" ? source.Name + " (copy)" : name);
            MakeWidgetsIndependent(copy, LiveShelves);
            return copy;
        }

        private DashboardPage CreatePageFromProfile(DashboardProfile profile, int index, string name)
        {
            var snapshot = DashboardProfiles.Prepare(profile, plugin.Id);
            var page = snapshot.Pages[index];
            page.Id = Guid.NewGuid();
            page.Name = DashboardPages.UniqueName(Settings.Settings, string.IsNullOrWhiteSpace(name) || name == "New page" ? page.Name : name);
            MakeWidgetsIndependent(page, id => snapshot.Shelves != null && snapshot.Shelves.TryGetValue(id, out var shelves) ? shelves : null);
            return page;
        }

        // ----- Exporting and importing single pages -----

        public ICommand ExportPageCommand => new RelayCommand(() =>
        {
            try
            {
                var path = playniteAPI.Dialogs.SaveFile("StartPage page|*.json");
                if (string.IsNullOrEmpty(path)) return;
                System.IO.File.WriteAllText(path, ExportPage(SelectedPage));
                PageCreationStatus = "Exported " + SelectedPage.Name + " to " + System.IO.Path.GetFileName(path) + ".";
            }
            catch (Exception ex)
            {
                LandingPageExtension.logger.Error(ex, "Unable to export a dashboard page.");
                playniteAPI.Dialogs?.ShowErrorMessage("The page could not be exported: " + ex.Message, "Dashboard pages");
            }
        }, () => SelectedPage != null);

        public ICommand ImportPagesCommand => new RelayCommand(async () =>
        {
            try
            {
                var path = playniteAPI.Dialogs.SelectFile("StartPage page or dashboard profile|*.json");
                if (string.IsNullOrEmpty(path)) return;
                var imported = ImportPages(System.IO.File.ReadAllText(path));
                if (imported.Count > 0 && CanChangePages) await SwitchPageAsync(imported[0]);
                SaveCurrentPage();
            }
            catch (Exception ex)
            {
                LandingPageExtension.logger.Error(ex, "Unable to import dashboard pages.");
                playniteAPI.Dialogs?.ShowErrorMessage("The file could not be imported: " + ex.Message, "Dashboard pages");
            }
        }, () => CanChangePages);

        // One page as a one-page dashboard profile file (the same format profiles use), with its shelves.
        internal string ExportPage(DashboardPage page)
        {
            CaptureCurrentPage();
            var copy = DashboardProfiles.Clone(page);
            if (DashboardPages.UsesGlobalBackground(Settings.Settings, page) && Settings.Settings.GlobalDashboardBackground != null)
                copy.Background = Settings.Settings.GlobalDashboardBackground.Copy();
            var snapshot = new DashboardSnapshot { ActivePageId = copy.Id };
            snapshot.Pages.Add(copy);
            foreach (var view in copy.Layout.Enumerate().Select(node => node.ViewProperties).Where(view => view?.ViewId == "GameShelves"))
            {
                var shelves = LiveShelves(view.InstanceId);
                if (shelves != null) snapshot.Shelves[view.InstanceId] = shelves;
            }
            return DashboardProfiles.Export(new DashboardProfile { Name = page.Name, Snapshot = snapshot });
        }

        // Adds every page of a page or profile file as new, independent pages (after the current page order).
        internal List<DashboardPage> ImportPages(string json)
        {
            var profile = DashboardProfiles.Import(json);
            var added = new List<DashboardPage>();
            var skipped = 0;
            for (var index = 0; index < profile.Snapshot.Pages.Count; index++)
            {
                var page = CreatePageFromProfile(profile, index, null);
                skipped += lastSkippedWidgets;
                Settings.Settings.DashboardPages.Add(page);
                added.Add(page);
            }
            PageCreationStatus = "Imported " + added.Count + " page(s): " + string.Join(", ", added.Select(page => page.Name)) + "." + (skipped > 0 ? " " + skipped + " widget(s) that allow a single copy were left out." : "");
            LandingPageExtension.logger.Info($"Dashboard pages imported: {added.Count}; skipped widgets={skipped}.");
            return added;
        }

        // Inserts a copy of a page right after it and opens it.
        public async Task DuplicatePageAsync(DashboardPage source)
        {
            if (source == null || !CanChangePages) return;
            try
            {
                var copy = CreatePageCopy(source, null);
                Pages.Insert(Pages.IndexOf(source) + 1, copy);
                PageCreationStatus = "Duplicated " + source.Name + "." + (lastSkippedWidgets > 0 ? " " + lastSkippedWidgets + " widget(s) that allow a single copy were left out." : "");
                await SwitchPageAsync(copy);
                SaveCurrentPage();
                LandingPageExtension.logger.Info($"Dashboard page duplicated: source={source.Id}; copy={copy.Id}; skipped={lastSkippedWidgets}.");
            }
            catch (Exception ex)
            {
                LandingPageExtension.logger.Error(ex, "Unable to duplicate a dashboard page.");
                playniteAPI.Dialogs?.ShowErrorMessage("The page could not be duplicated. Please check the debug log.", "Dashboard pages");
            }
        }

        // Creates the page chosen under "Start from" (null for the default empty page).
        internal DashboardPage CreatePageFromStart(string name)
        {
            DashboardPage page = null;
            lastSkippedWidgets = 0;
            try { page = SelectedPageStart?.Create?.Invoke(name); }
            catch (Exception ex)
            {
                LandingPageExtension.logger.Error(ex, "Unable to create a page from the chosen start.");
                PageCreationStatus = "That page could not be used (" + ex.Message + "). An empty page was created instead.";
                page = null;
            }
            if (page == null) { page = DashboardPages.Add(Settings.Settings, name); page.Background = SelectedPage.Background.Copy(); return page; }
            Settings.Settings.DashboardPages.Add(page);
            PageCreationStatus = "Created " + page.Name + "." + (lastSkippedWidgets > 0 ? " " + lastSkippedWidgets + " widget(s) that allow a single copy were left out." : "");
            return page;
        }
    }
}
