using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using LandingPage.Models;
using LandingPage.Settings;
using LandingPage.Models.Layout;
using LandingPage.ViewModels.Layout;
using Playnite.SDK;

namespace LandingPage.ViewModels
{
    public partial class StartPageViewModel
    {
        public ObservableCollection<DashboardProfile> Profiles => Settings.Settings.DashboardProfiles;
        public IReadOnlyList<DashboardStarterTemplate> StarterProfiles { get; private set; }
        public ICommand AddStarterProfileCommand { get; private set; }
        public ICommand UpdateStarterPagesCommand { get; private set; }
        // Toolbar: update the starter the current page came from.
        public ICommand UpdateCurrentStarterCommand { get; private set; }
        private bool appendProfilePages = true;
        public bool AppendProfilePages { get => appendProfilePages; set => SetValue(ref appendProfilePages, value); }
        public ObservableCollection<DashboardProfile> SelectedProfiles { get; } = new ObservableCollection<DashboardProfile>();
        public void SetSelectedProfiles(IEnumerable<DashboardProfile> profiles)
        {
            SelectedProfiles.Clear();
            foreach (var profile in profiles) SelectedProfiles.Add(profile);
            ConfirmDeleteProfile = false;
            CommandManager.InvalidateRequerySuggested();
        }
        private DashboardProfile selectedProfile;
        public DashboardProfile SelectedProfile { get => selectedProfile; set { SetValue(ref selectedProfile, value); ConfirmDeleteProfile = false; } }
        private string newProfileName = "My dashboard";
        public string NewProfileName { get => newProfileName; set => SetValue(ref newProfileName, value); }
        private string profileStatus;
        public string ProfileStatus { get => profileStatus; private set => SetValue(ref profileStatus, value); }
        private bool confirmDeleteProfile;
        public bool ConfirmDeleteProfile { get => confirmDeleteProfile; set => SetValue(ref confirmDeleteProfile, value); }
        public ICommand SaveDashboardProfileCommand { get; private set; }
        public ICommand ApplyDashboardProfileCommand { get; private set; }
        public ICommand ImportDashboardProfileCommand { get; private set; }
        public ICommand ExportDashboardProfileCommand { get; private set; }
        public ICommand RequestDeleteProfileCommand { get; private set; }
        public ICommand DeleteDashboardProfileCommand { get; private set; }
        public ICommand CancelDeleteProfileCommand { get; private set; }
        private readonly Dictionary<string, FrameworkElement> profileExternalViews = new Dictionary<string, FrameworkElement>();

        private string UniqueProfileName(string requested)
        {
            var name = string.IsNullOrWhiteSpace(requested) ? "Dashboard" : requested.Trim();
            var result = name;
            for (var suffix = 2; Profiles.Any(profile => string.Equals(profile.Name, result, StringComparison.OrdinalIgnoreCase)); ++suffix) result = name + " (" + suffix + ")";
            return result;
        }
        private void InitializeProfiles()
        {
            SelectedProfile = Profiles.FirstOrDefault();
            RefreshStarterProfiles();
            AddStarterProfileCommand = new RelayCommand<DashboardStarterTemplate>(template => ProfileAction(() => AddStarterProfile(template)), template => CanChangePages && template != null);
            UpdateStarterPagesCommand = new RelayCommand<DashboardStarterTemplate>(async template =>
            {
                if (template == null || !CanChangePages) return;
                try { await UpdateStarterPagesAsync(template); }
                catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Unable to update starter pages."); ProfileStatus = "Could not update the pages: " + ex.Message; }
            }, template => CanChangePages && template != null);
            UpdateCurrentStarterCommand = new RelayCommand(async () =>
            {
                if (!CanChangePages) return;
                try { await UpdateCurrentStarterAsync(); }
                catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Unable to update the current page's starter."); Notify("Could not update the pages: " + ex.Message, NotificationType.Error); }
            }, () => CanChangePages);
            SaveDashboardProfileCommand = new RelayCommand(() => ProfileAction(() => SaveDashboardProfile(NewProfileName)), () => CanChangePages);
            ApplyDashboardProfileCommand = new RelayCommand(async () => { if (SelectedProfile != null) await ApplyDashboardProfileAsync(SelectedProfile, AppendProfilePages); }, () => CanChangePages && SelectedProfile != null);
            ImportDashboardProfileCommand = new RelayCommand(() =>
            {
                var path = playniteAPI.Dialogs.SelectFile("Dashboard profile|*.json");
                if (!string.IsNullOrWhiteSpace(path)) ProfileAction(() => ImportDashboardProfile(File.ReadAllText(path)));
            }, () => CanChangePages);
            ExportDashboardProfileCommand = new RelayCommand(() =>
            {
                var profile = SelectedProfile;
                if (profile == null) return;
                var path = playniteAPI.Dialogs.SaveFile("Dashboard profile|*.json");
                if (!string.IsNullOrWhiteSpace(path)) ProfileAction(() => { File.WriteAllText(path, DashboardProfiles.Export(profile)); ProfileStatus = "Exported " + profile.Name + "."; });
            }, () => CanChangePages && SelectedProfile != null);
            RequestDeleteProfileCommand = new RelayCommand(() => ConfirmDeleteProfile = true, () => CanChangePages && SelectedProfiles.Count > 0);
            CancelDeleteProfileCommand = new RelayCommand(() => ConfirmDeleteProfile = false);
            DeleteDashboardProfileCommand = new RelayCommand(() => ProfileAction(() =>
            {
                if (SelectedProfiles.Count == 0 || !ConfirmDeleteProfile) return;
                var removed = SelectedProfiles.ToArray();
                foreach (var profile in removed) Profiles.Remove(profile);
                SelectedProfiles.Clear(); SelectedProfile = Profiles.FirstOrDefault();
                ConfirmDeleteProfile = false;
                SaveCurrentPage(); ProfileStatus = "Deleted " + removed.Length + " saved profile(s). Current dashboard unchanged.";
            }), () => CanChangePages && SelectedProfiles.Count > 0 && ConfirmDeleteProfile);
            RequestDeleteBackupsCommand = new RelayCommand(() => RequestCleanup(ProfileCleanup.Backups), () => CanChangePages && Profiles.Any(profile => profile.IsAutomaticBackup));
            RequestDeleteUnusedCommand = new RelayCommand(() => RequestCleanup(ProfileCleanup.Unused), () => CanChangePages && Profiles.Count > 0);
            ConfirmCleanupCommand = new RelayCommand(() => ProfileAction(() => DeleteProfiles(pendingCleanup)), () => CanChangePages && pendingCleanup != ProfileCleanup.None);
            CancelCleanupCommand = new RelayCommand(() => RequestCleanup(ProfileCleanup.None));
        }

        // Step 25.10 (owner request): delete every automatic backup at once, or every profile no dashboard page uses.
        public enum ProfileCleanup { None, Backups, Unused }
        private ProfileCleanup pendingCleanup;
        public bool ConfirmCleanup => pendingCleanup != ProfileCleanup.None;
        private string cleanupQuestion;
        public string CleanupQuestion { get => cleanupQuestion; private set => SetValue(ref cleanupQuestion, value); }
        public ICommand RequestDeleteBackupsCommand { get; private set; }
        public ICommand RequestDeleteUnusedCommand { get; private set; }
        public ICommand ConfirmCleanupCommand { get; private set; }
        public ICommand CancelCleanupCommand { get; private set; }

        // A profile is in use when a dashboard page was applied from it, or (pages applied before this was remembered, and
        // profiles saved from the dashboard) when it holds a page with the same name and starter as a current page. Automatic
        // backups count only through the first rule: they always hold copies of the current pages.
        public bool IsProfileInUse(DashboardProfile profile)
        {
            var pages = Settings.Settings.DashboardPages; if (profile == null || pages == null) return false;
            if (pages.Any(page => page.SourceProfileId == profile.Id)) return true;
            if (profile.IsAutomaticBackup) return false;
            return profile.Snapshot?.Pages?.Any(saved => pages.Any(page => string.Equals(page.Name, saved.Name, StringComparison.OrdinalIgnoreCase)
                && string.Equals(page.StarterKey ?? "", saved.StarterKey ?? "", StringComparison.Ordinal))) == true;
        }

        public IList<DashboardProfile> ProfilesToClean(ProfileCleanup cleanup) =>
            cleanup == ProfileCleanup.Backups ? Profiles.Where(profile => profile.IsAutomaticBackup).ToList()
            : cleanup == ProfileCleanup.Unused ? Profiles.Where(profile => !IsProfileInUse(profile)).ToList()
            : new List<DashboardProfile>();

        public void RequestCleanup(ProfileCleanup cleanup)
        {
            var doomed = ProfilesToClean(cleanup);
            if (cleanup != ProfileCleanup.None && doomed.Count == 0)
            {
                ProfileStatus = cleanup == ProfileCleanup.Backups ? "There are no automatic backups to delete." : "Every saved profile is used by a dashboard page.";
                cleanup = ProfileCleanup.None;
            }
            pendingCleanup = cleanup;
            var names = string.Join(", ", doomed.Take(5).Select(profile => profile.Name)) + (doomed.Count > 5 ? " and " + (doomed.Count - 5) + " more" : "");
            CleanupQuestion = cleanup == ProfileCleanup.Backups ? "Delete " + doomed.Count + " automatic backup(s)? " + names + ". Your dashboard and other profiles are kept."
                : cleanup == ProfileCleanup.Unused ? "Delete " + doomed.Count + " profile(s) that no dashboard page uses (backups included)? " + names + ". " + (Profiles.Count - doomed.Count) + " profile(s) in use are kept."
                : null;
            OnPropertyChanged(nameof(ConfirmCleanup)); CommandManager.InvalidateRequerySuggested();
        }

        public int DeleteProfiles(ProfileCleanup cleanup)
        {
            var doomed = ProfilesToClean(cleanup);
            foreach (var profile in doomed) Profiles.Remove(profile);
            SelectedProfiles.Clear(); if (!Profiles.Contains(SelectedProfile)) SelectedProfile = Profiles.FirstOrDefault();
            RequestCleanup(ProfileCleanup.None);
            if (doomed.Count > 0) SaveCurrentPage();
            ProfileStatus = "Deleted " + doomed.Count + " saved profile(s). Current dashboard unchanged.";
            return doomed.Count;
        }
        public void RefreshStarterProfiles()
        {
            StarterProfiles = DashboardStarterTemplates.Create(Settings.Settings, plugin.Id,
                plugin.AllAvailableViews.Values.SelectMany(views => views));
            try { if (ExtensionsDashboard() is DashboardStarterTemplate extensions) StarterProfiles = StarterProfiles.Concat(new[] { extensions }).ToList(); }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "The dashboard of the installed extensions could not be made."); }
            launcherDashboards = null;
            OnPropertyChanged(nameof(StarterProfiles));
            OnPropertyChanged(nameof(CompleteDashboards));
            OnPropertyChanged(nameof(LauncherDashboards));
            OnPropertyChanged(nameof(IndividualLayouts));
            individualPageIndex = 0;
            OnPropertyChanged(nameof(IndividualPageChoices));
            OnPropertyChanged(nameof(IndividualPageIndex));
            OnPropertyChanged(nameof(DisplayedIndividualLayouts));
        }
        public DashboardProfile AddStarterProfile(DashboardStarterTemplate template)
        {
            if (template?.Profile == null) throw new ArgumentException("Choose a starter profile.");
            var created = new DashboardProfile
            {
                Name = UniqueProfileName(template.Name), Snapshot = DashboardProfiles.Prepare(template.Profile, plugin.Id)
            };
            Profiles.Add(created); SelectedProfile = created;
            SaveCurrentPage();
            ProfileStatus = "Added " + created.Name + " to saved profiles. Your current dashboard is unchanged until Apply.";
            return created;
        }

        // Step 25.6: refresh the pages added earlier from a starter instead of removing and adding them again. Pages are
        // matched by the starter stamp or, for pages added before stamps existed, by name; each keeps its position, background,
        // icon, accent color, navigation, intro and transition. New starter pages are added, retired ones removed, all other
        // pages stay as they are. The dashboard is backed up first (through the normal apply).
        public static DashboardSnapshot MergeStarterPages(DashboardSnapshot current, DashboardStarterTemplate template, out int replaced, out int added, out int removed)
        {
            replaced = added = removed = 0;
            var merged = DashboardProfiles.Clone(current);
            var starter = DashboardProfiles.Clone(template.Profile.Snapshot);
            var key = template.Key;
            foreach (var page in starter.Pages)
            {
                page.StarterKey = key;
                var match = merged.Pages.FirstOrDefault(old => old.Id == template.TargetPageId)
                    ?? merged.Pages.FirstOrDefault(old => old.StarterKey == key && string.Equals(old.StarterPageName, page.Name, StringComparison.OrdinalIgnoreCase))
                    ?? merged.Pages.FirstOrDefault(old => old.StarterKey == key && string.Equals(old.Name, page.Name, StringComparison.OrdinalIgnoreCase))
                    ?? merged.Pages.FirstOrDefault(old => string.IsNullOrEmpty(old.StarterKey) && string.Equals(old.Name, page.Name, StringComparison.OrdinalIgnoreCase));
                if (match == null && !template.IsSingleSelection && key.StartsWith(DashboardStarterTemplates.LauncherPrefix, StringComparison.Ordinal))
                    match = merged.Pages.FirstOrDefault(old => old.StarterKey == key && old.Name == DashboardStarterTemplates.OriginalLauncherName(key));
                var pageShelves = page.Layout.Enumerate().Where(node => node.ViewProperties != null).Select(node => node.ViewProperties.InstanceId).ToList();
                foreach (var id in pageShelves) if (starter.Shelves.TryGetValue(id, out var shelves)) merged.Shelves[id] = shelves;
                if (match == null) { merged.Pages.Add(page); ++added; continue; }
                // The shared toolbar lived on the page being refreshed: the refreshed page's toolbar takes over.
                if (merged.SharedSettings != null && merged.SharedSettings.TryGetValue(nameof(LandingPageSettings.SharedToolbarId), out var sharedToken) && Guid.TryParse(sharedToken?.ToString(), out var sharedId)
                    && match.Layout.Enumerate().Any(node => node.ViewProperties?.InstanceId == sharedId))
                {
                    var replacement = page.Layout.Enumerate().FirstOrDefault(node => node.ViewProperties?.ViewId == "ToolbarWidget")?.ViewProperties;
                    if (replacement != null) merged.SharedSettings[nameof(LandingPageSettings.SharedToolbarId)] = Newtonsoft.Json.Linq.JToken.FromObject(replacement.InstanceId);
                }
                foreach (var node in match.Layout.Enumerate()) if (node.ViewProperties != null) merged.Shelves.Remove(node.ViewProperties.InstanceId);
                // The original Switch starter inherited the shared background and used a white base.
                // Refresh that legacy background with the new Switch layout; preserve custom page backgrounds.
                var legacySwitchBackground = key == DashboardStarterTemplates.LauncherPrefix + "switch"
                    && match.AccentColor == "#00A6C8"
                    && (match.UseGlobalBackground || (match.Background?.Appearance?.BaseColor == "#EBEBEB"
                        && match.Background.Appearance.ImageOpacity == 0));
                if (!legacySwitchBackground)
                {
                    page.Background = match.Background;
                    page.UseGlobalBackground = match.UseGlobalBackground;
                    page.AccentColor = match.AccentColor;
                }
                page.HideCaption = match.HideCaption;
                page.AutoHideSidebar = match.AutoHideSidebar;
                var tabs = page.Layout.Enumerate().FirstOrDefault(node => node.ViewProperties?.ViewId == "PageTabs");
                page.ShowPageTabs = match.ShowPageTabs && tabs == null;
                if (tabs != null)
                {
                    var existing = match.Layout.Enumerate().FirstOrDefault(node => node.ViewProperties?.ViewId == "PageTabs");
                    if (existing != null) tabs.ViewProperties.PageTabsSettings = existing.ViewProperties.PageTabsSettings;
                    else if (match.ShowPageTabs)
                    {
                        tabs.ViewProperties.PageTabsSettings.TextSize = (int)match.LauncherTextSize;
                        tabs.ViewProperties.PageTabsSettings.Vertical = match.VerticalTabs;
                    }
                }
                page.ShowInputHints = match.ShowInputHints;
                page.EdgeToEdge = match.EdgeToEdge;
                page.CenterFocusedGame = match.CenterFocusedGame;
                page.VerticalTabs = match.VerticalTabs;
                page.LauncherTextSize = match.LauncherTextSize;
                page.LauncherBarOpacity = match.LauncherBarOpacity;
                page.HideFromNavigation = match.HideFromNavigation;
                page.Icon = match.Icon; page.Intro = match.Intro; page.UseOwnTransition = match.UseOwnTransition; page.Transition = match.Transition;
                PageLayouts.Transfer(match, page);
                if (template.IsSingleSelection && match.StarterPageName != null) page.Name = match.Name;
                page.Id = match.Id;
                merged.Pages[merged.Pages.IndexOf(match)] = page; ++replaced;
            }
            // A one-page update cannot retire its siblings, including older starter pages.
            if (template.IsSingleSelection) return merged;
            var starterNames = new HashSet<string>(starter.Pages.Select(page => page.Name), StringComparer.OrdinalIgnoreCase);
            var retired = new HashSet<string>(template.RetiredPages ?? new string[0], StringComparer.OrdinalIgnoreCase);
            var retiredKeys = new HashSet<string>(template.RetiredKeys ?? new string[0], StringComparer.Ordinal);
            foreach (var page in merged.Pages.Where(page => (page.StarterKey == key && !starterNames.Contains(page.Name)) || (string.IsNullOrEmpty(page.StarterKey) && retired.Contains(page.Name))
                || (!string.IsNullOrEmpty(page.StarterKey) && retiredKeys.Contains(page.StarterKey))).ToList())
            {
                if (merged.Pages.Count <= 1) break;
                foreach (var node in page.Layout.Enumerate()) if (node.ViewProperties != null) merged.Shelves.Remove(node.ViewProperties.InstanceId);
                merged.Pages.Remove(page); ++removed;
            }
            if (merged.Pages.All(page => page.Id != merged.ActivePageId)) merged.ActivePageId = merged.Pages[0].Id;
            return merged;
        }
        // The starter the current page came from: its stamp, or (pages added before stamps existed) a starter page with its name.
        public DashboardStarterTemplate StarterForPage(DashboardPage page)
        {
            if (page == null) return null;
            RefreshStarterProfiles();
            // Step 25.13: launcher dashboards are starters too (Update this page from its starter).
            if (!string.IsNullOrEmpty(page.StarterKey) && page.StarterKey.StartsWith(DashboardStarterTemplates.LauncherPrefix, StringComparison.Ordinal))
                return LauncherDashboards.FirstOrDefault(template => template.Key == page.StarterKey);
            if (!string.IsNullOrEmpty(page.StarterKey)) return StarterProfiles.FirstOrDefault(template => template.Key == page.StarterKey)
                ?? StarterProfiles.FirstOrDefault(template => (template.RetiredKeys ?? new string[0]).Contains(page.StarterKey));
            return StarterProfiles.FirstOrDefault(template => template.Profile?.Snapshot?.Pages.Any(starterPage => string.Equals(starterPage.Name, page.Name, StringComparison.OrdinalIgnoreCase)) == true
                || (template.RetiredPages ?? new string[0]).Contains(page.Name, StringComparer.OrdinalIgnoreCase));
        }
        public async Task<bool> UpdateCurrentStarterAsync()
        {
            var template = StarterForPage(SelectedPage);
            if (template == null)
            {
                Notify("\"" + (SelectedPage?.Name ?? "This page") + "\" was not added from a starter profile, so there is nothing to update.", NotificationType.Info);
                return false;
            }
            if (SelectedPage.StarterPageName != null)
            {
                var source = template.Profile.Snapshot.Pages.FirstOrDefault(page => page.Name == SelectedPage.StarterPageName);
                if (source == null) return false;
                template = template.ForPage(source, SelectedPage.Id);
            }
            var updated = await UpdateStarterPagesAsync(template);
            Notify(ProfileStatus, updated ? NotificationType.Info : NotificationType.Error);
            return updated;
        }
        private void Notify(string text, NotificationType type)
        {
            try { playniteAPI?.Notifications.Add(new NotificationMessage("StartPage-starter-update", text, type)); }
            catch (Exception ex) { LandingPageExtension.logger?.Debug("Notification unavailable: " + ex.GetType().Name); }
        }
        public async Task<bool> UpdateStarterPagesAsync(DashboardStarterTemplate template)
        {
            if (template?.Profile == null || !CanChangePages) return false;
            CaptureCurrentPage();
            var current = DashboardProfiles.Capture(Settings.Settings, "Current dashboard");
            var merged = MergeStarterPages(current.Snapshot, template, out var replaced, out var added, out var removed);
            var applied = await ApplyDashboardProfileAsync(new DashboardProfile { Name = "Updated " + template.Name, Snapshot = merged });
            if (applied) ProfileStatus = "Updated " + template.Name + ": " + replaced + " page(s) refreshed, " + added + " added, " + removed + " removed. " + ProfileStatus;
            return applied;
        }

        private void ProfileAction(Action action)
        {
            try { action(); }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Dashboard profile operation failed."); ProfileStatus = "Profile operation failed: " + ex.Message; }
        }
        public DashboardProfile SaveDashboardProfile(string name) => SaveDashboardProfile(name, false);
        public DashboardProfile SaveDashboardProfile(string name, bool backup)
        {
            CaptureCurrentPage();
            var profile = DashboardProfiles.Capture(Settings.Settings, UniqueProfileName(name));
            profile.IsBackup = backup;
            Profiles.Add(profile); SelectedProfile = profile;
            SaveCurrentPage(); ProfileStatus = "Saved an independent snapshot: " + profile.Name + ".";
            return profile;
        }
        public DashboardProfile ImportDashboardProfile(string json)
        {
            var profile = DashboardProfiles.Import(json); // Validate completely before touching the list.
            profile.Name = UniqueProfileName(profile.Name);
            Profiles.Add(profile); SelectedProfile = profile;
            SaveCurrentPage(); ProfileStatus = "Imported " + profile.Name + ". Select Apply to use it.";
            return profile;
        }
        private static string ExternalViewKey(ViewProperties view) => view.PluginId + ":" + view.ViewId + ":" + view.InstanceId;

        private async Task ReplaceDashboardAsync(DashboardSnapshot snapshot)
        {
            await HidePageAsync();
            var nodes = pageRoots.Values.SelectMany(root => root.AllNodes).Distinct().ToArray();
            foreach (var properties in nodes.Select(node => node.GridNode.ViewProperties).Concat(ParkedWidgets()).ToArray())
            {
                if (properties?.view is FrameworkElement control)
                {
                    if (properties.PluginId != plugin.Id && !(control.Tag as string == "StartPage.MissingWidget"))
                        profileExternalViews[ExternalViewKey(properties)] = control;
                    else if (properties.PluginId == plugin.Id)
                    {
                        if (properties.ViewId != "GameShelves" || plugin.shelvesViewModels.ContainsKey(properties.InstanceId))
                            plugin.OnViewRemoved(properties.ViewId, properties.InstanceId);
                    }
                }
            }
            foreach (var node in nodes) node.View.Children.Clear();
            pageRoots.Clear(); initializedPages.Clear(); ForgetAllLayoutStates();
            BackgroundViewModel.IsApplyingPage = true;
            try { DashboardProfiles.ApplyData(Settings.Settings, snapshot); }
            finally { BackgroundViewModel.IsApplyingPage = false; }
            foreach (var page in snapshot.Pages)
                foreach (var node in page.Layout.Enumerate())
                    if (node.ViewProperties is ViewProperties properties && properties.PluginId != plugin.Id
                        && profileExternalViews.TryGetValue(ExternalViewKey(properties), out var cached)) properties.view = cached;
            selectedPage = snapshot.Pages.First(page => page.Id == snapshot.ActivePageId);
            RootNodeViewModel = new GridNodeViewModel(selectedPage.Layout);
            pageRoots[selectedPage.Id] = RootNodeViewModel;
            OnPropertyChanged(nameof(Pages)); OnPropertyChanged(nameof(SelectedPage));
            ApplyPageBackground(selectedPage, true);
            plugin.RefreshDashboardPresentation();
            PrepareLayout(selectedPage, RootNodeViewModel, false);
            await RootNodeViewModel.InititalizeGrid();
            await InitializeAndOpenViews();
            initializedPages.Add(selectedPage.Id);
            if (!isPageVisible) await HidePageAsync();
            SaveCurrentPage();
        }

        private static int MissingProfileAssets(DashboardSnapshot snapshot)
        {
            var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var page in snapshot.Pages)
            {
                var background = page.Background;
                if (background.ImageUri?.IsAbsoluteUri == true && background.ImageUri.IsFile) paths.Add(background.ImageUri.LocalPath);
                else if (background.ImageUri == null && !string.IsNullOrWhiteSpace(background.ImagePath)) paths.Add(background.ImagePath);
                foreach (var node in page.Layout.Enumerate())
                    if (node.ViewProperties?.ViewId == "ImageWidget" && !string.IsNullOrWhiteSpace(node.ViewProperties.ImageSettings.ImagePath)) paths.Add(node.ViewProperties.ImageSettings.ImagePath);
            }
            return paths.Count(path => !File.Exists(path) && !Directory.Exists(path));
        }

        public async Task<bool> ApplyDashboardProfileAsync(DashboardProfile profile, bool appendPages = false)
        {
            if (profile == null || !CanChangePages) return false;
            DashboardSnapshot prepared;
            try { prepared = DashboardProfiles.Prepare(profile, plugin.Id); }
            catch (Exception ex) { ProfileStatus = "Cannot apply profile: " + ex.Message; return false; }
            // Persist a full backup before releasing controls or replacing dashboard data.
            var backup = SaveDashboardProfile("Before applying " + profile.Name, true);
            SelectedProfile = profile;
            // Remember which saved profile the pages came from (restoring a backup keeps the pages' own marks).
            if (Profiles.Contains(profile) && !profile.IsAutomaticBackup) foreach (var page in prepared.Pages) page.SourceProfileId = profile.Id;
            var previousShelves = Settings.Settings.ShelveInstanceSettings == null ? null
                : new Dictionary<Guid, ShelvesSettings>(Settings.Settings.ShelveInstanceSettings);
            IsSwitchingPage = true; IsLoading = true;
            try
            {
                if (appendPages)
                {
                    // Existing controls, shared settings, active page and backgrounds stay intact.
                    var names = new HashSet<string>(Pages.Select(page => page.Name), StringComparer.OrdinalIgnoreCase);
                    foreach (var page in prepared.Pages)
                    {
                        var name = page.Name;
                        for (var suffix = 2; !names.Add(page.Name); ++suffix) page.Name = name + " (" + suffix + ")";
                        // Appended external widgets also need independent identities.
                        var renamed = new Dictionary<Guid, Guid>();
                        foreach (var node in page.Layout.Enumerate())
                            if (node.ViewProperties is ViewProperties view && view.PluginId != plugin.Id) { var id = Guid.NewGuid(); renamed[view.InstanceId] = id; view.InstanceId = id; }
                        PageLayouts.Remap(page, renamed);
                    }
                    if (Settings.Settings.ShelveInstanceSettings == null) Settings.Settings.ShelveInstanceSettings = new Dictionary<Guid, ShelvesSettings>();
                    foreach (var pair in prepared.Shelves) Settings.Settings.ShelveInstanceSettings[pair.Key] = pair.Value;
                    foreach (var page in prepared.Pages) Pages.Add(page);
                    SaveCurrentPage();
                }
                else await ReplaceDashboardAsync(prepared);
                var unavailable = prepared.Pages.SelectMany(page => page.Layout.Enumerate()).Count(node => (node.ViewProperties?.view as FrameworkElement)?.Tag as string == "StartPage.MissingWidget");
                var missingAssets = MissingProfileAssets(prepared);
                ProfileStatus = (appendPages ? "Added pages from " : "Applied ") + profile.Name + ". Previous dashboard saved as " + backup.Name + "."
                    + (unavailable > 0 ? " " + unavailable + " widget(s) need their extensions enabled." : "")
                    + (missingAssets > 0 ? " " + missingAssets + " local image/folder reference(s) are unavailable." : "");
                return true;
            }
            catch (Exception ex)
            {
                LandingPageExtension.logger?.Error(ex, "Unable to apply dashboard profile; restoring backup.");
                try
                {
                    if (appendPages)
                    {
                        foreach (var page in prepared.Pages) Pages.Remove(page);
                        Settings.Settings.ShelveInstanceSettings = previousShelves;
                        SaveCurrentPage();
                    }
                    else await ReplaceDashboardAsync(DashboardProfiles.Prepare(backup, plugin.Id));
                    ProfileStatus = "Could not apply profile (" + ex.Message + "). Previous dashboard restored.";
                }
                catch (Exception restoreError) { LandingPageExtension.logger?.Error(restoreError, "Dashboard backup restore failed."); ProfileStatus = "Apply failed. The saved backup profile remains available: " + backup.Name; }
                return false;
            }
            finally { IsLoading = false; IsSwitchingPage = false; }
        }
    }
}
