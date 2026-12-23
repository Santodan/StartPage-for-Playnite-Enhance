using PlayniteCommon.Extensions;
using LandingPage.Models;
using Playnite.SDK;
using Playnite.SDK.Models;
using StartPage.SDK;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using StartPage.SDK.Async;
using System.Diagnostics;

namespace LandingPage.ViewModels
{
    public class ShelvesViewModel : BusyObservableObject, IAsyncStartPageControl, IStartPageViewModel, IGlobalFilterOwner
    {
        internal ObservableCollection<ShelveViewModel> shelveViewModels = new ObservableCollection<ShelveViewModel>();
        public ObservableCollection<ShelveViewModel> ShelveViewModels { get => shelveViewModels; set => SetValue(ref shelveViewModels, value); }

        public ICommand AddShelveCommand { get; set; }

        public ICommand RemoveShelveCommand { get; set; }

        public ICommand ExtendShelveCommand { get; set; }

        public ICommand DuplicateShelveCommand { get; set; }

        // Step 25.2: presets offered by the Add shelf menus.
        public static IReadOnlyList<ShelfPreset> ShelfPresets { get; } = Enum.GetValues(typeof(ShelfPreset)).Cast<ShelfPreset>().ToList();

        public ICommand MoveShelveUpCommand { get; set; }
        public ICommand MoveShelveDownCommand { get; set;}

        private bool showDetails;
        public bool ShowDetails { get => showDetails; set { hideDetailsTimer?.Stop(); showDetailsTimer?.Stop(); SetValue(ref showDetails, value); } }

        // Step 25.12: the popup settings of the hovered shelf (its own or the widget's) and the shelf itself.
        private LandingPage.Settings.ShelfPopupSettings popupSettings;
        public LandingPage.Settings.ShelfPopupSettings PopupSettings { get => popupSettings; set { if (!ReferenceEquals(popupSettings, value)) SetValue(ref popupSettings, value); } }
        private ShelveProperties popupShelf;
        public ShelveProperties PopupShelf { get => popupShelf; set { if (!ReferenceEquals(popupShelf, value)) SetValue(ref popupShelf, value); } }

        // Step 25.12: open after a delay (the pointer must rest on a game); a popup already open just follows the game.
        private DispatcherTimer showDetailsTimer;
        public bool ShowPending => showDetailsTimer?.IsEnabled == true;
        public void RequestShowDetails(int delayMs)
        {
            hideDetailsTimer?.Stop();
            if (showDetails || delayMs <= 0) { ShowDetails = true; return; }
            if (showDetailsTimer == null)
            {
                showDetailsTimer = new DispatcherTimer();
                showDetailsTimer.Tick += (sender, args) => { showDetailsTimer.Stop(); ShowDetails = true; };
            }
            showDetailsTimer.Stop(); showDetailsTimer.Interval = TimeSpan.FromMilliseconds(delayMs); showDetailsTimer.Start();
        }

        // Step 25.11 (owner report: the details popup cost a lot and flashed black): moving from one game to the next used
        // to close the popup and open it again (a new transparent window, its fade and a new trailer each time). Leaving a
        // game now only asks for the popup to close; entering the next one in time keeps it open and moves it along.
        public const int HideDetailsDelayMs = 160;
        private DispatcherTimer hideDetailsTimer;
        public bool HidePending => hideDetailsTimer?.IsEnabled == true;
        public void RequestHideDetails()
        {
            showDetailsTimer?.Stop();
            if (!showDetails) return;
            if (hideDetailsTimer == null)
            {
                hideDetailsTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(HideDetailsDelayMs) };
                hideDetailsTimer.Tick += (sender, args) => { hideDetailsTimer.Stop(); ShowDetails = false; };
            }
            // Step 25.12: the close delay is a popup setting (160 ms by default, as before).
            var delay = Math.Max(1, PopupSettings?.CloseDelayMs ?? HideDetailsDelayMs);
            hideDetailsTimer.Stop(); hideDetailsTimer.Interval = TimeSpan.FromMilliseconds(delay); hideDetailsTimer.Start();
        }
        public void CancelHideDetails() => hideDetailsTimer?.Stop();

        public Game LastSelectedGame { get => plugin.startPageViewModel.BackgroundViewModel.LastSelectedGame; set => plugin.startPageViewModel.BackgroundViewModel.LastSelectedGame = value; }

        public Game LastHoveredGame { get => plugin.startPageViewModel.BackgroundViewModel.LastHoveredGame; set => plugin.startPageViewModel.BackgroundViewModel.LastHoveredGame = value; }

        public Game CurrentlyHoveredGame
        {
            get => plugin.startPageViewModel.BackgroundViewModel.CurrentlyHoveredGame;
            set
            {
                if (value is Game && plugin.startPageViewModel.BackgroundViewModel.LastHoveredGame != value)
                {
                    plugin.startPageViewModel.BackgroundViewModel.LastHoveredGame = value;
                }
            }
        }

        private GameModel _currentlyHoveredModel;
        public GameModel CurrentlyHoveredGameModel
        {
            get => _currentlyHoveredModel;
            set => SetValue(ref _currentlyHoveredModel, value);
        }

        private FrameworkElement popupTarget;
        public FrameworkElement PopupTarget { get => popupTarget; set => SetValue(ref popupTarget, value); }

        internal IPlayniteAPI playniteAPI;
        internal LandingPageExtension plugin;

        internal LandingPageSettingsViewModel settings;
        public LandingPageSettingsViewModel Settings => settings;

        internal DispatcherTimer dispatcherTimer;

        private Guid instanceId;
        public Guid InstanceId { get => instanceId; set => SetValue(ref instanceId, value); }

        private LandingPage.Settings.ShelvesSettings shelves;
        

        public LandingPage.Settings.ShelvesSettings Shelves
        {
            get => shelves;
            set
            {
                if (ReferenceEquals(shelves, value)) return;
                if (shelves != null) shelves.PropertyChanged -= Settings_PropertyChangedAsync;
                SetValue(ref shelves, value);
                if (shelves != null) shelves.PropertyChanged += Settings_PropertyChangedAsync;
            }
        }

        public ShelvesViewModel(
            IPlayniteAPI playniteAPI,
            LandingPageExtension landingPage,
            LandingPageSettingsViewModel settings,
            Guid instanceId)
        {
            this.playniteAPI = playniteAPI;
            this.plugin = landingPage;
            this.settings = settings;
            this.instanceId = instanceId;

            dispatcherTimer = new DispatcherTimer(DispatcherPriority.Background, Application.Current.Dispatcher);
            dispatcherTimer.Tick += DispatcherTimer_TickAsync;
            dispatcherTimer.Interval = TimeSpan.FromMilliseconds(500);

            //Settings.Settings.PropertyChanged += Settings_PropertyChangedAsync;
            Settings.PropertyChanged += Settings_PropertyChanged1Async;
            observedGlobalSettings = Settings.Settings;
            observedGlobalSettings.PropertyChanged += GlobalShelfSettingsChanged;

            if (!Settings.Settings.ShelveInstanceSettings.ContainsKey(InstanceId))
            {
                if (Settings.Settings.ShelveInstanceSettings.Count == 0)
                {
                    Settings.Settings.ShelveInstanceSettings.Add(InstanceId, new LandingPage.Settings.ShelvesSettings(Settings.Settings) { ShelveProperties = Settings.Settings.ShelveProperties });
                } else
                {
                    Settings.Settings.ShelveInstanceSettings.Add(InstanceId, new LandingPage.Settings.ShelvesSettings(Settings.Settings));
                }
            }

            Shelves = Settings.Settings.ShelveInstanceSettings[instanceId];

            foreach (var shelveProperties in Shelves.ShelveProperties)
            {
                ShelveViewModels.Add(new ShelveViewModel(shelveProperties, Shelves, playniteAPI, ShelveViewModels) { ParentViewModel = this });
            }

            AddShelveCommand = new RelayCommand<object>(async preset =>
            {
                try { await AddShelfAsync(preset is ShelfPreset chosen ? ShelveProperties.CreatePreset(chosen) : ShelveProperties.RecentlyPlayed, ShelveViewModels.Count); }
                catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Unable to add a shelf."); }
            });

            DuplicateShelveCommand = new RelayCommand<ShelveViewModel>(async svm =>
            {
                var idx = ShelveViewModels.IndexOf(svm);
                if (idx < 0) return;
                var copy = svm.ShelveProperties.Copy();
                copy.Name = string.IsNullOrWhiteSpace(copy.Name) ? copy.Name : copy.Name + " (copy)";
                try { await AddShelfAsync(copy, idx + 1); }
                catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Unable to duplicate a shelf."); }
            });

            RemoveShelveCommand = new RelayCommand<ShelveViewModel>(async svm =>
            {
                if (svm != null)
                {
                    Shelves.ShelveProperties.Remove(svm.ShelveProperties);
                    ShelveViewModels.Remove(svm);
                    svm.OnViewClosed();
                    await RefreshShelvesAsync();
                }
            });


            ExtendShelveCommand = new RelayCommand<ShelveViewModel>(async svm =>
            {
                var idx = ShelveViewModels.IndexOf(svm);
                if (idx > -1)
                {
                    var properties = svm.ShelveProperties.Copy();
                    properties.SkippedGames = svm.ShelveProperties.NumberOfGames + svm.ShelveProperties.SkippedGames;
                    properties.Name = string.Empty;
                    ShelveViewModel item = new ShelveViewModel(properties, Shelves, playniteAPI, ShelveViewModels) { ParentViewModel = this };
                    Shelves.ShelveProperties.Insert(idx + 1, item.ShelveProperties);
                    ShelveViewModels.Insert(idx + 1, item);
                    await UpdateShelvesAsync();
                }
            });
            MoveShelveUpCommand = new RelayCommand<ShelveViewModel>(async svm =>
            {
                var idx = ShelveViewModels.IndexOf(svm);
                if (idx > 0)
                {
                    ShelveViewModels.Move(idx, idx - 1);
                    Shelves.ShelveProperties.Move(idx, idx - 1);
                }
                await UpdateShelvesAsync();
            }, svm => ShelveViewModels.IndexOf(svm) > 0);

            MoveShelveDownCommand = new RelayCommand<ShelveViewModel>(async svm =>
            {
                var idx = ShelveViewModels.IndexOf(svm);
                if (idx < ShelveViewModels.Count - 1)
                {
                    ShelveViewModels.Move(idx, idx + 1);
                    Shelves.ShelveProperties.Move(idx, idx + 1);
                }
                await UpdateShelvesAsync();
            }, svm => ShelveViewModels.IndexOf(svm) < ShelveViewModels.Count - 1);
        }

        public async Task<ShelveViewModel> AddShelfAsync(ShelveProperties properties, int index)
        {
            index = Math.Max(0, Math.Min(ShelveViewModels.Count, index));
            var item = new ShelveViewModel(properties, Shelves, playniteAPI, ShelveViewModels) { ParentViewModel = this };
            Shelves.ShelveProperties.Insert(Math.Min(index, Shelves.ShelveProperties.Count), item.ShelveProperties);
            ShelveViewModels.Insert(index, item);
            await UpdateShelvesAsync();
            return item;
        }

        public Task UpdateShelves()
        {
            return Task.Run(() =>
            {
                IsBusy = true;
                foreach(var shelve in ShelveViewModels)
                {
                    shelve.UpdateGames(shelve.ShelveProperties);
                }
                IsBusy = false;
            });
        }

        private bool closed;
        private DateTime refreshedDate;
        private LandingPageSettings observedGlobalSettings;
        private bool isVisible;
        private object appliedFilter;
        // Step 25.17: this widget also shows the games the global game filter leaves out.
        private bool ignoreGlobalGameFilter;
        public bool IgnoreGlobalGameFilter
        {
            get => ignoreGlobalGameFilter;
            set { if (ignoreGlobalGameFilter == value) return; ignoreGlobalGameFilter = value; appliedFilter = new object(); if (isVisible) FilterChanged(); }
        }
        private async void FilterChanged()
        {
            try { await UpdateShelvesAsync(); }
            catch (Exception ex) { ExtensionDiagnostics.Record(plugin, ex.ToString()); }
        }
        private bool subscribed;
        private bool hasLoaded;
        private long libraryRevision;
        private long refreshedRevision = -1;
        private readonly System.Threading.SemaphoreSlim refreshGate = new System.Threading.SemaphoreSlim(1, 1);

        public async Task UpdateShelvesAsync()
        {
            if (closed) return;
            var requestRevision = System.Threading.Interlocked.Increment(ref libraryRevision);
            await refreshGate.WaitAsync();
            IsBusy = true;
            var revision = System.Threading.Interlocked.Read(ref libraryRevision);
            var refreshWatch = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                if (closed) return;
                if (hasLoaded && refreshedRevision >= requestRevision)
                {
                    ExtensionDiagnostics.Record(plugin, $"Shelf refresh coalesced: widget {InstanceId}.");
                    return;
                }
                var filter = DashboardGameFilter.Revision;
                var snapshotWatch = System.Diagnostics.Stopwatch.StartNew();
                var library = await Task.Run(() =>
                {
                    var worker = System.Diagnostics.Stopwatch.StartNew();
                    var snapshot = playniteAPI.Database.Games.Select(game => game).ToList(); // enumerates a copy; ToList would read the live count
                    ExtensionDiagnostics.Record(plugin, $"Library snapshot worker: widget {InstanceId}, {worker.ElapsedMilliseconds} ms.");
                    return snapshot;
                });
                ExtensionDiagnostics.Record(plugin, $"Library snapshot available: widget {InstanceId}, {snapshotWatch.ElapsedMilliseconds} ms (includes scheduling/UI wait).");
                foreach (var shelve in ShelveViewModels.ToArray())
                {
                    if (closed) return;
                    await shelve.UpdateGamesAsync(shelve.ShelveProperties, filter != appliedFilter, library);
                }
                appliedFilter = filter;
                hasLoaded = true; refreshedRevision = revision; refreshedDate = DateTime.Today;
                ExtensionDiagnostics.Record(plugin, $"Shelves refreshed: {ShelveViewModels.Count} shelves, {library.Count} library games, {refreshWatch.ElapsedMilliseconds} ms.");
            }
            finally { IsBusy = false; refreshGate.Release(); if(isVisible && !closed) plugin.NotifyPreviewFallbackChanged(); }
        }

        // For event handlers: a failed refresh is logged and never reaches Playnite's dispatcher.
        private async Task RefreshShelvesAsync()
        {
            try { await UpdateShelvesAsync(); }
            catch (Exception ex) { LandingPageExtension.logger?.Error(ex, "Refreshing the shelves failed."); }
        }

        private async void Games_ItemUpdatedAsync(object sender, ItemUpdatedEventArgs<Game> e)
        {
            if (e.UpdatedItems.Count > 0 && Utils.GameUpdates.ChangesLists(e))
            {
                System.Threading.Interlocked.Increment(ref libraryRevision);
                if (!isVisible) return;
                dispatcherTimer.Stop();
                if(e.UpdatedItems.Any(u => u.NewData.LastActivity != u.OldData.LastActivity))
                {
                    await Application.Current.Dispatcher.InvokeAsync(RefreshShelvesAsync);
                } else
                {
                    dispatcherTimer.Start();
                }
            }
        }

        private async void DispatcherTimer_TickAsync(object sender, EventArgs e)
        {
            dispatcherTimer.Stop();
            dispatcherTimer.Tick -= DispatcherTimer_TickAsync;
            await RefreshShelvesAsync();
            dispatcherTimer.Tick += DispatcherTimer_TickAsync;
        }

        private void Games_ItemCollectionChanged(object sender, ItemCollectionChangedEventArgs<Game> e)
        {
            if (e.RemovedItems.Count + e.AddedItems.Count > 0)
            {
                System.Threading.Interlocked.Increment(ref libraryRevision);
                if (!isVisible) return;
                dispatcherTimer.Stop();
                dispatcherTimer.Start();
            }
        }


        private static bool IsRelevantUpdate(ItemUpdateEvent<Game> update)
        {
            var old = update.OldData;
            var updated = update.NewData;
            if (old.Name != updated.Name) return true;
            if (old.LastActivity != updated.LastActivity) return true;
            if (old.Added != updated.Added) return true;
            if (old.Playtime != updated.Playtime) return true;
            if (old.Hidden != updated.Hidden) return true;
            if (old.Favorite != updated.Favorite) return true;
            if (old.IsInstalled != updated.IsInstalled) return true;
            var oldPlatformIds = old.PlatformIds ?? new List<Guid>();
            var updatedPlatformIds = updated.PlatformIds ?? new List<Guid>();
            if (!(oldPlatformIds.All(id => updatedPlatformIds.Contains(id)) && oldPlatformIds.Count == updatedPlatformIds.Count)) return true;
            var oldFeatureIds = old.FeatureIds ?? new List<Guid>();
            var updatedFeatureIds = updated.FeatureIds ?? new List<Guid>();
            if (!(oldFeatureIds.All(id => updatedFeatureIds.Contains(id)) && oldFeatureIds.Count == updatedFeatureIds.Count)) return true;
            return false;
        }

        public void Subscribe()
        {
            if (subscribed) return;
            subscribed = true;
            playniteAPI.Database.Games.ItemUpdated += Games_ItemUpdatedAsync;
            playniteAPI.Database.Games.ItemCollectionChanged += Games_ItemCollectionChanged;
            Application.Current.MainWindow.Deactivated += MainWindow_Deactivated;
        }

        public void Unsubscribe()
        {
            if (!subscribed) return;
            subscribed = false;
            playniteAPI.Database.Games.ItemUpdated -= Games_ItemUpdatedAsync;
            playniteAPI.Database.Games.ItemCollectionChanged -= Games_ItemCollectionChanged;
            Application.Current.MainWindow.Deactivated -= MainWindow_Deactivated;
        }

        public void UnsubscribeSettings()
        {
            Settings.PropertyChanged -= Settings_PropertyChanged1Async;
            if (Shelves != null) Shelves.PropertyChanged -= Settings_PropertyChangedAsync;
            if (observedGlobalSettings != null) observedGlobalSettings.PropertyChanged -= GlobalShelfSettingsChanged;
        }

        private async void GlobalShelfSettingsChanged(object sender, PropertyChangedEventArgs e)
        {
            if (closed || e.PropertyName != nameof(LandingPageSettings.IgnoreTagId)) return;
            System.Threading.Interlocked.Increment(ref libraryRevision);
            if (isVisible) await RefreshShelvesAsync();
        }

        private void MainWindow_Deactivated(object sender, EventArgs e)
        {
            ShowDetails = false;
            CurrentlyHoveredGame = null;
        }

        private async void Settings_PropertyChangedAsync(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(LandingPage.Settings.ShelvesSettings.SkipGamesInPreviousShelves))
            {
                System.Threading.Interlocked.Increment(ref libraryRevision);
                if (isVisible) await RefreshShelvesAsync();
            }
        }

        private async void Settings_PropertyChanged1Async(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(LandingPageSettingsViewModel.Settings))
            {
                if (observedGlobalSettings != null) observedGlobalSettings.PropertyChanged -= GlobalShelfSettingsChanged;
                observedGlobalSettings = Settings.Settings;
                observedGlobalSettings.PropertyChanged += GlobalShelfSettingsChanged;
                System.Threading.Interlocked.Increment(ref libraryRevision);
                if (Settings.Settings.ShelveInstanceSettings.ContainsKey(InstanceId))
                {
                    Shelves = Settings.Settings.ShelveInstanceSettings[InstanceId];
                    for (int i = 0; i < Math.Min(Shelves.ShelveProperties.Count, ShelveViewModels.Count); ++i)
                    {
                        ShelveViewModels[i].ShelveProperties = Shelves.ShelveProperties[i];
                        ShelveViewModels[i].ShelveSettings = Shelves;
                    }
                    if (isVisible) await RefreshShelvesAsync();
                } else
                {
                    Settings.Settings.ShelveInstanceSettings.Add(InstanceId, Shelves);
                }
                // Settings.Settings.PropertyChanged += Settings_PropertyChangedAsync;
            }
        }

        public async Task OnViewShownAsync()
        {
            if (closed) return;
            isVisible = true;
            DashboardGameFilter.Changed -= FilterChanged;
            DashboardGameFilter.Changed += FilterChanged;
            Subscribe();
            if (!hasLoaded || appliedFilter != DashboardGameFilter.Revision || refreshedRevision != System.Threading.Interlocked.Read(ref libraryRevision) || refreshedDate != DateTime.Today) await UpdateShelvesAsync();
            else ExtensionDiagnostics.Record(plugin, $"Shelves cache hit: {ShelveViewModels.Count} shelves.");
            plugin.NotifyPreviewFallbackChanged();
        }

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public Task OnViewHiddenAsync()
        {
            isVisible = false;
            DashboardGameFilter.Changed -= FilterChanged;
            plugin.ClearFeaturedHoveredGame(this);
            dispatcherTimer.Stop();
            ShowDetails = false;
            // Keep lightweight database notifications: hidden pages only become dirty,
            // and returning to an unchanged page reuses its already loaded shelves.
            return Task.CompletedTask;
        }

        public async Task OnDayChangedAsync(DateTime newTime)
        {
            System.Threading.Interlocked.Increment(ref libraryRevision);
            if (!isVisible) return;
            await UpdateShelvesAsync();
            foreach(var shelve in ShelveViewModels)
            {
                shelve.CollectionViewSource.View.Refresh();
            }
        }

        public void OnViewClosed()
        {
            closed = true;
            plugin.ClearFeaturedHoveredGame(this);
            isVisible = false;
            DashboardGameFilter.Changed -= FilterChanged;
            dispatcherTimer.Stop();
            Unsubscribe();
            UnsubscribeSettings();
            ShelveViewModels.ForEach(m => m.Games.Clear());
            ShelveViewModels.ForEach(m => m.OnViewClosed());
            ShelveViewModels.Clear();
        }

    }
}
