using LandingPage.Models;
using Playnite.SDK;
using Playnite.SDK.Models;
using PlayniteCommon.Extensions;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace LandingPage.ViewModels
{
    public class BackgroundViewModel : ObservableObject
    {
        internal Uri backgroundImagePath = null;
        internal ObservableCollection<BackgroundQueueItem> backgroundImageQueue = new ObservableCollection<BackgroundQueueItem>();
        internal DispatcherTimer backgroundImageTimer;
        internal DispatcherTimer backgroundRefreshTimer;
        private DispatcherTimer hoverBackgroundTimer;
        internal GameModel backgroundSourceGame = null;
        internal Game currentlyHoveredGame;
        internal Game lastHoveredGame;
        internal Game lastSelectedGame;
        // The game pointed at or opened on the dashboard, whichever happened last.
        private Game followedGame;
        private int artworkRequest;
        private static readonly Random rng = new Random();

        private IPlayniteAPI playniteAPI;

        private LandingPageExtension plugin;
        private LandingPageSettings observedBackgroundSettings;

        // Step 26.3: how the shown page layout places the picture; null = as set with the background.
        private LandingPage.Settings.BackgroundAppearanceSettings layoutFraming;
        public LandingPage.Settings.BackgroundAppearanceSettings LayoutFraming { get => layoutFraming; internal set { if (!ReferenceEquals(layoutFraming, value)) SetValue(ref layoutFraming, value); } }

        public BackgroundViewModel(IPlayniteAPI playniteAPI, LandingPageExtension landingPageExtension)
        {
            this.plugin = landingPageExtension;
            this.playniteAPI = playniteAPI;
            this.Settings = landingPageExtension.SettingsViewModel;

            backgroundImageQueue.CollectionChanged += BackgroundImageQueue_CollectionChanged;

            observedBackgroundSettings = Settings.Settings;
            observedBackgroundSettings.PropertyChanged += Settings_PropertyChanged;
            Settings.PropertyChanged += Settings_PropertyChanged1;
            ObserveAppearance();

            if (playniteAPI.MainView?.SelectedGames?.FirstOrDefault() is Game last)
            {
                lastSelectedGame = last;
            }

            UpdateBackgroundTimer();

            _ = UpdateBackgroundImagePathAsync(Settings.Settings.BackgroundRefreshInterval != 0);

            Subscribe();
        }

        public Uri BackgroundImagePath
        {
            get => backgroundImagePath;
            set
            {
                ++artworkRequest; // artwork that is still loading for an earlier game comes too late now
                SetValue(ref backgroundImagePath, value);
                if (BackgroundImageQueue.Count == 0)
                {
                    BackgroundImageQueue.Add(new BackgroundQueueItem(value, 1) { TTL = 0 });
                }
                else if (BackgroundImageQueue.LastOrDefault()?.Uri != value)
                {
                    BackgroundImageQueue.Add(new BackgroundQueueItem(value, 0));
                }
                // Pointing at one game after another: every picture in the queue is drawn and blurred on each frame of the fade.
                while(BackgroundImageQueue.Count > 3)
                {
                    BackgroundImageQueue.RemoveAt(0);
                }
            }
        }

        public ObservableCollection<BackgroundQueueItem> BackgroundImageQueue => backgroundImageQueue;
        public GameModel BackgroundSourceGame { get => backgroundSourceGame; set => SetValue(ref backgroundSourceGame, value); }
        public Game CurrentlyHoveredGame
        {
            get => currentlyHoveredGame;
            set
            {
                SetValue(ref currentlyHoveredGame, value);
                if (value is Game && LastHoveredGame != value)
                {
                    LastHoveredGame = value;
                }
            }
        }

        public Game LastHoveredGame
        {
            get => lastHoveredGame;
            set
            {
                if (ReferenceEquals(lastHoveredGame, value)) return;
                SetValue(ref lastHoveredGame, value);
                if (value != null) followedGame = value;
                QueueFollowedBackground();
            }
        }

        private void QueueFollowedBackground()
        {
            hoverBackgroundTimer?.Stop();
            if (!CanRefreshHoverBackground()) return;
            // Let the pointer settle before loading full-screen artwork for a newly hovered tile.
            if (hoverBackgroundTimer == null)
            {
                hoverBackgroundTimer = new DispatcherTimer(DispatcherPriority.Background, Application.Current.Dispatcher)
                { Interval = TimeSpan.FromMilliseconds(250) };
                hoverBackgroundTimer.Tick += (sender, args) =>
                {
                    hoverBackgroundTimer.Stop();
                    if (CanRefreshHoverBackground()) UpdateBackgroundImagePath(false);
                };
            }
            hoverBackgroundTimer.Start();
        }

        // Step 25.16 (owner report: the background of the Game details page never changed). "The game I point at" on a page
        // with a list of games and nothing to point at is the game selected in that list, the one the page shows.
        private bool PageShowsSelectedGame
        {
            get
            {
                var views = Settings.Settings.GridLayout?.Enumerate().Select(node => node.ViewProperties?.ViewId).Where(id => id != null).ToList();
                return views != null && !views.Contains("GameShelves") && views.Any(id => id == "GameLibraryList" || id == "LauncherRail" || id == "LauncherBrowser");
            }
        }

        internal Game FollowedGame => (PageShowsSelectedGame ? plugin?.FeaturedSelectedGame ?? lastSelectedGame : null) ?? followedGame ?? LastHoveredGame;

        // A game was opened on the dashboard itself (a list, a launcher row or "Show it on the dashboard").
        internal void ShowDashboardGame(Game game)
        {
            if (game == null) return;
            followedGame = game;
            LastSelectedGame = game;
            if (!PageShowsSelectedGame) QueueFollowedBackground();
        }

        private bool CanRefreshHoverBackground() => !IsApplyingPage
            && Settings.Settings.BackgroundImageSource == BackgroundImageSource.LastHovered
            && (!Settings.Settings.ShowCurrentlyPlayedBackground || plugin.RunningGames.Count == 0);

        public Game LastSelectedGame
        {
            get => lastSelectedGame;
            set
            {
                SetValue(ref lastSelectedGame, value);
                var source = Settings.Settings.BackgroundImageSource;
                if (source == BackgroundImageSource.LastHovered) { if (PageShowsSelectedGame) QueueFollowedBackground(); }
                else if (source == BackgroundImageSource.LastSelected && (!Settings.Settings.ShowCurrentlyPlayedBackground || plugin.RunningGames.Count == 0))
                    UpdateBackgroundImagePath(false);
            }
        }

        public LandingPageSettingsViewModel Settings { get; set; }
        private bool unsubscribed;
        public void Subscribe()
        {
            unsubscribed = false;
            playniteAPI.Database.Games.ItemUpdated += Games_ItemUpdated;
            playniteAPI.Database.Games.ItemCollectionChanged += Games_ItemCollectionChanged;
        }

        public void Unsubscribe()
        {
            unsubscribed = true; hoverBackgroundTimer?.Stop(); libraryTimer?.Stop();
            playniteAPI.Database.Games.ItemUpdated -= Games_ItemUpdated;
            playniteAPI.Database.Games.ItemCollectionChanged -= Games_ItemCollectionChanged;
        }

        // Step 26.2: searched once per library change, not at every page switch.
        private static IReadOnlyList<Game> GamesWithBackground() => Models.SharedLibrary.Current?.Query("Background: games", DashboardGameFilter.GlobalKey(false), null,
            games => games.Where(g => !string.IsNullOrEmpty(g.BackgroundImage) && DashboardGameFilter.GlobalMatches(g)).ToList()) ?? new List<Game>();
        private static Game LibraryGame(string name, Func<IReadOnlyList<Game>, Game> pick) => Models.SharedLibrary.Current?.Query(name, DashboardGameFilter.GlobalKey(false), null,
            games => new List<Game> { pick(GamesWithBackground()) })[0];
        private static Game LastPlayedGame() => LibraryGame("Background: last played", games => games.OrderByDescending(g => g.LastActivity).FirstOrDefault());
        private static Game LastAddedGame() => LibraryGame("Background: last added", games => games.OrderByDescending(g => g.Added).FirstOrDefault());
        private static Game MostPlayedGame() => LibraryGame("Background: most played", games => games.OrderByDescending(g => g.Playtime).FirstOrDefault());
        // Step 26.2: the searches a dynamic background can ask for, done on a worker right after a change. Choosing one on the
        // interface thread, also at the next page switch, then only reads the answer.
        internal static Task PrepareSearches() => Task.Run(() =>
        {
            try { LastPlayedGame(); LastAddedGame(); MostPlayedGame(); }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex, "The background searches could not be prepared."); }
        });

        public void UpdateBackgroundImagePath(bool updateRandomBackground = true)
        {
            Game gameSource = null;
            var follows = false;
            // Step 25.17: the picture of a game the global game filter leaves out is replaced, not kept.
            var shownIsExcluded = !DashboardGameFilter.GlobalMatches(BackgroundSourceGame?.Game);
            Uri path = ScheduledOrPlaylistPath(updateRandomBackground);
            if (path == null && Settings.Settings.BackgroundImageUri is Uri)
            {
                path = Settings.Settings.BackgroundImageUri;
            }
            if (path == null)
            {
                if (System.IO.Directory.Exists(Settings.Settings.BackgroundImagePath))
                {
                    var mediaPaths = Utils.MediaFolder.Files(Settings.Settings.BackgroundImagePath); // empty when the folder cannot be read
                    var current = BackgroundImagePath?.IsAbsoluteUri == true && BackgroundImagePath.IsFile ? BackgroundImagePath.LocalPath : null;
                    var candidates = mediaPaths.Where(file => !string.Equals(file,current,StringComparison.OrdinalIgnoreCase)).ToList();
                    var selected = !updateRandomBackground && mediaPaths.Any(file => string.Equals(file,current,StringComparison.OrdinalIgnoreCase)) ? current
                        : candidates.Count>0 ? candidates[rng.Next(candidates.Count)] : mediaPaths.FirstOrDefault();
                    if(selected != null) path = new Uri(System.IO.Path.GetFullPath(selected));

                }
            }
            if (path == null)
            {
                switch (Settings.Settings.BackgroundImageSource)
                {
                    case BackgroundImageSource.LastPlayed:
                        {
                            Game mostRecent = null;
                            mostRecent = LastPlayedGame();
                            var databasePath = mostRecent?.BackgroundImage;
                            if (!string.IsNullOrEmpty(databasePath))
                            {
                                var fullPath = GetFullFilePath(databasePath);
                                if (Uri.TryCreate(fullPath, UriKind.RelativeOrAbsolute, out var uri))
                                {
                                    path = uri;
                                    gameSource = mostRecent;
                                }
                            }
                            break;
                        }
                    case BackgroundImageSource.LastAdded:
                        {
                            var mostRecent = LastAddedGame();
                            var databasePath = mostRecent?.BackgroundImage;
                            if (!string.IsNullOrEmpty(databasePath))
                            {
                                var fullPath = GetFullFilePath(databasePath);
                                if (Uri.TryCreate(fullPath, UriKind.RelativeOrAbsolute, out var uri))
                                {
                                    path = uri;
                                    gameSource = mostRecent;
                                }
                            }
                            break;
                        }
                    case BackgroundImageSource.MostPlayed:
                        {
                            var mostPlayed = MostPlayedGame();
                            if (mostPlayed != null)
                            {
                                var databasePath = mostPlayed.BackgroundImage;
                                if (!string.IsNullOrEmpty(databasePath))
                                {
                                    var fullPath = GetFullFilePath(databasePath);
                                    if (Uri.TryCreate(fullPath, UriKind.RelativeOrAbsolute, out var uri))
                                    {
                                        path = uri;
                                        gameSource = mostPlayed;
                                    }
                                }
                            }
                            break;
                        }
                    case BackgroundImageSource.Random:
                        {
                            if (Settings.Settings.LastRandomBackgroundId is Guid id && !updateRandomBackground
                                && playniteAPI.Database.Games.Get(id) is Game lastGame && DashboardGameFilter.GlobalMatches(lastGame))
                            {
                                var databasePath = lastGame.BackgroundImage;
                                if (!string.IsNullOrEmpty(databasePath))
                                {
                                    var fullPath = GetFullFilePath(databasePath);
                                    if (Uri.TryCreate(fullPath, UriKind.RelativeOrAbsolute, out var uri))
                                    {
                                        path = uri;
                                        gameSource = lastGame;
                                        Settings.Settings.LastRandomBackgroundId = lastGame.Id;
                                    }
                                }
                            }
                            else if (updateRandomBackground || BackgroundImagePath == null || shownIsExcluded)
                            {
                                var candidates = GamesWithBackground().Where(game => !game.Hidden).ToList();
                                var randomGame = candidates.ElementAtOrDefault(rng.Next(candidates.Count));
                                if (randomGame is Game)
                                {
                                    var databasePath = randomGame.BackgroundImage;
                                    if (!string.IsNullOrEmpty(databasePath))
                                    {
                                        var fullPath = GetFullFilePath(databasePath);
                                        if (Uri.TryCreate(fullPath, UriKind.RelativeOrAbsolute, out var uri))
                                        {
                                            path = uri;
                                            gameSource = randomGame;
                                            Settings.Settings.LastRandomBackgroundId = randomGame.Id;
                                        }
                                    }
                                }
                            }
                            else
                            {
                                path = BackgroundImagePath;
                            }
                            break;
                        }
                    case BackgroundImageSource.LastSelected:
                        {
                            follows = LastSelectedGame != null;
                            if (LastSelectedGame != null && LastSelectedGame.BackgroundImage != null && DashboardGameFilter.GlobalMatches(LastSelectedGame))
                            {
                                var databasePath = LastSelectedGame.BackgroundImage;
                                if (!string.IsNullOrEmpty(databasePath))
                                {
                                    var fullPath = GetFullFilePath(databasePath);
                                    if (Uri.TryCreate(fullPath, UriKind.RelativeOrAbsolute, out var uri))
                                    {
                                        path = uri;
                                        gameSource = lastSelectedGame;
                                    }
                                }
                            }
                        }
                        break;

                    case BackgroundImageSource.LastHovered:
                        {
                            var followed = FollowedGame;
                            follows = followed != null;
                            if (followed?.BackgroundImage != null && DashboardGameFilter.GlobalMatches(followed))
                            {
                                var databasePath = followed.BackgroundImage;
                                if (!string.IsNullOrEmpty(databasePath))
                                {
                                    var fullPath = GetFullFilePath(databasePath);
                                    if (Uri.TryCreate(fullPath, UriKind.RelativeOrAbsolute, out var uri))
                                    {
                                        path = uri;
                                        gameSource = followed;
                                    }
                                }
                            }
                        }
                        break;
                }
            }
            // A game without a background picture keeps the one that is shown.
            if (path == null && follows && BackgroundImagePath != null && !shownIsExcluded) { ++artworkRequest; return; }
            if (path == null)
            {
                gameSource = LastPlayedGame();
                var databasePath = gameSource?.BackgroundImage;
                if (!string.IsNullOrEmpty(databasePath))
                {
                    var fullPath = GetFullFilePath(databasePath);
                    if (Uri.TryCreate(fullPath, UriKind.RelativeOrAbsolute, out var uri))
                    {
                        path = uri;
                    }
                }
            }
            if (path is Uri && path != BackgroundImagePath)
            {
                var dispatcher = Application.Current.Dispatcher;
                dispatcher.Invoke(() =>
                {
                    var request = ++artworkRequest;
                    // Reading a full-screen picture takes a while; the dashboard stays responsive and the fade starts once it is ready.
                    var loading = follows && BackgroundImagePath != null ? Converters.DashboardBackgroundCache.LoadAsync(path) : null;
                    if (loading == null || loading.IsCompleted) { Publish(path, gameSource); return; }
                    loading.ContinueWith(done => dispatcher.BeginInvoke(new Action(() => { if (request == artworkRequest) Publish(path, gameSource); })), TaskScheduler.Default);
                });
            }
            else
            {
                ++artworkRequest;
                if (path == null && shownIsExcluded) Application.Current.Dispatcher.Invoke(() => Publish(null, null));
            }
        }

        internal async void RefreshAfterGlobalFilter()
        {
            await PrepareSearches();
            try { ReplaceExcludedBackground(); }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Choosing the background after a filter change failed."); }
        }
        private void ReplaceExcludedBackground()
        {
            if (DashboardGameFilter.GlobalMatches(BackgroundSourceGame?.Game) || plugin.RunningGames.Count > 0) return;
            UpdateBackgroundImagePath(false);
        }

        private void Publish(Uri path, Game gameSource)
        {
            itemShownAt = DateTime.UtcNow; clipEndedSinceShown = false;
            if (backgroundRefreshTimer != null && backgroundRefreshTimer.IsEnabled)
            {
                backgroundRefreshTimer.Stop();
                backgroundRefreshTimer.Start();
            }
            BackgroundSourceGame = gameSource != null ? new GameModel(gameSource) : null;
            BackgroundImagePath = path;
        }

        public void UpdateBackgroundTimer()
        {
            if (Settings.Settings.BackgroundRefreshInterval != 0)
            {
                if (backgroundRefreshTimer == null)
                {
                    backgroundRefreshTimer = new DispatcherTimer(DispatcherPriority.Background, Application.Current.Dispatcher);
                    backgroundRefreshTimer.Tick += async (s, e) =>
                    {
                        if (LandingPageExtension.Instance.RunningGames.Count == 0)
                        {
                            await UpdateBackgroundImagePathAsync(true);
                        }
                    };
                }
                if (backgroundRefreshTimer.Interval.TotalMinutes != Settings.Settings.BackgroundRefreshInterval)
                {
                    backgroundRefreshTimer.Stop();
                    backgroundRefreshTimer.Interval = TimeSpan.FromMinutes(Settings.Settings.BackgroundRefreshInterval);
                }
                if (!backgroundRefreshTimer.IsEnabled)
                {
                    backgroundRefreshTimer.Start();
                }
            }
            else
            {
                backgroundRefreshTimer?.Stop();
                backgroundRefreshTimer = null;
            }
        }

        internal Task UpdateBackgroundImagePathAsync(bool updateRandomBackground = true)
        {
            // Resolve and publish against the active settings on the UI thread. An older
            // background task must not publish artwork after a dashboard page switch.
            if (Application.Current.Dispatcher.CheckAccess())
            {
                UpdateBackgroundImagePath(updateRandomBackground);
                return Task.CompletedTask;
            }
            return Application.Current.Dispatcher.InvokeAsync(() => UpdateBackgroundImagePath(updateRandomBackground)).Task;
        }

        private string GetFullFilePath(string path)
        {
            if (path.StartsWith("http"))
            {
                return path;
            }

            return playniteAPI.Database.GetFullFilePath(path);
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
            if (old.BackgroundImage != updated.BackgroundImage) return true;
            if (old.CoverImage != updated.CoverImage) return true;
            if (old.Icon != updated.Icon) return true;
            var oldPlatformIds = old.PlatformIds ?? new List<Guid>();
            var updatedPlatformIds = updated.PlatformIds ?? new List<Guid>();
            if (!(oldPlatformIds.All(id => updatedPlatformIds.Contains(id)) && oldPlatformIds.Count == updatedPlatformIds.Count)) return true;
            var oldFeatureIds = old.FeatureIds ?? new List<Guid>();
            var updatedFeatureIds = updated.FeatureIds ?? new List<Guid>();
            if (!(oldFeatureIds.All(id => updatedFeatureIds.Contains(id)) && oldFeatureIds.Count == updatedFeatureIds.Count)) return true;
            return false;
        }

        private void BackgroundImageQueue_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Add)
            {
                if (BackgroundImageQueue.Count > 1)
                {
                    BackgroundImageQueue[BackgroundImageQueue.Count - 2].TTL = Settings.Settings.AnimationDuration - BackgroundImageQueue[BackgroundImageQueue.Count - 2].TTL;
                }
                if (backgroundImageTimer == null)
                {
                    backgroundImageTimer = new DispatcherTimer(DispatcherPriority.Render, Application.Current.Dispatcher);
                    backgroundImageTimer.Interval = TimeSpan.FromMilliseconds(16);
                    Stopwatch stopwatch = new Stopwatch();
                    backgroundImageTimer.Tick += (_, args) =>
                    {
                        double elapsedSeconds = backgroundImageTimer.Interval.TotalSeconds;
                        if (!stopwatch.IsRunning)
                        {
                            stopwatch.Start();
                        }
                        else
                        {
                            elapsedSeconds = stopwatch.Elapsed.TotalSeconds;
                            stopwatch.Restart();
                        }
                        // Debug.WriteLine(string.Join("|", BackgroundImageQueue.Select(i => string.Format("TTL = {0}, Opacity = {1}", i.TTL, i.Opacity))));
                        if (BackgroundImageQueue.Count > 0)
                        {
                            BackgroundImageQueue.ForEach(item => item.TTL -= elapsedSeconds);
                        }
                        for (int i = 0; i < BackgroundImageQueue.Count; ++i)
                        {
                            if (i < BackgroundImageQueue.Count - 1)
                            {
                                BackgroundImageQueue[i].Acceleration -= BackgroundImageQueue[i].Force * elapsedSeconds;
                            }
                            else
                            {
                                BackgroundImageQueue[i].Acceleration += BackgroundImageQueue[i].Force * elapsedSeconds;
                            }
                            BackgroundImageQueue[i].Velocity += BackgroundImageQueue[i].Acceleration * elapsedSeconds;
                            BackgroundImageQueue[i].Position += BackgroundImageQueue[i].Velocity * elapsedSeconds;
                            BackgroundImageQueue[i].Opacity = Math.Sqrt(BackgroundImageQueue[i].Position);
                            BackgroundImageQueue[i].elapsed += elapsedSeconds;
                        }
                        for (int i = BackgroundImageQueue.Count - 2; i >= 0; --i)
                        {
                            if (BackgroundImageQueue[i].Position <= 0)
                            {
                                BackgroundImageQueue.RemoveAt(i);
                            }
                        }
                        if (BackgroundImageQueue.Count > 0 && BackgroundImageQueue.Last().Position >= 1)
                        {
                            // Debug.WriteLine(string.Format("Animation duration: {0}", BackgroundImageQueue.Last().elapsed));
                            BackgroundImageQueue.Last().Velocity = 0;
                            BackgroundImageQueue.Last().Acceleration = 0;
                            BackgroundImageQueue.Last().Opacity = 1;
                            for (int i = BackgroundImageQueue.Count - 2; i >= 0; --i)
                            {
                                BackgroundImageQueue.RemoveAt(i);
                            }
                            backgroundImageTimer.Stop();
                            stopwatch.Stop();
                            // Free the old pictures in the background: a full blocking collection stops the whole client.
                            GC.Collect(2, GCCollectionMode.Optimized, false);
                        }
                    };
                }
                if (!backgroundImageTimer.IsEnabled && BackgroundImageQueue.Count > 1)
                {
                    backgroundImageTimer.Start();
                }
            }
        }

        private void Games_ItemCollectionChanged(object sender, ItemCollectionChangedEventArgs<Game> e)
        {
            if (e.RemovedItems.Count + e.AddedItems.Count > 0)
            {
                QueueLibraryBackground();
            }
        }

        // Library updates arrive in bursts, also from worker threads: the background is chosen once, on the UI thread.
        private DispatcherTimer libraryTimer;
        private bool chooseBackground;
        // choose: this change can also lead to another background, not only to other answers.
        private void QueueLibraryBackground(bool choose = true)
        {
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher == null) { if (choose) UpdateBackgroundImagePath(false); return; }
            if (!dispatcher.CheckAccess()) { dispatcher.BeginInvoke(new Action(() => QueueLibraryBackground(choose))); return; }
            chooseBackground |= choose;
            if (libraryTimer == null)
            {
                libraryTimer = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = TimeSpan.FromMilliseconds(400) };
                libraryTimer.Tick += async (s, a) =>
                {
                    libraryTimer.Stop();
                    var chooses = chooseBackground; chooseBackground = false;
                    await PrepareSearches();
                    try { if (chooses && !unsubscribed && plugin.RunningGames.Count == 0) UpdateBackgroundImagePath(false); }
                    catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Choosing the background after a library change failed."); }
                };
            }
            if (!libraryTimer.IsEnabled) libraryTimer.Start();
        }

        private void Games_ItemUpdated(object sender, ItemUpdatedEventArgs<Game> e)
        {
            if (Utils.GameUpdates.ChangesLists(e)) QueueLibraryBackground(false);
            if (plugin.RunningGames.Count > 0)
            {
                return;
            }
            if (e.UpdatedItems.Count == 1)
            {
                if (e.UpdatedItems[0].OldData.IsRunning != e.UpdatedItems[0].NewData.IsRunning)
                {
                    return;
                }
                if (e.UpdatedItems[0].OldData.IsLaunching != e.UpdatedItems[0].NewData.IsLaunching)
                {
                    return;
                }
            }
            if (e.UpdatedItems.Any(u => IsRelevantUpdate(u)))
            {
                QueueLibraryBackground();
            }
        }
        internal bool IsApplyingPage { get; set; }

        internal void RefreshPageBackground()
        {
            hoverBackgroundTimer?.Stop();
            ++artworkRequest;
            backgroundImageTimer?.Stop();
            BackgroundImageQueue.Clear();
            backgroundImagePath = null;
            OnPropertyChanged(nameof(BackgroundImagePath));
            BackgroundSourceGame = null;
            UpdateBackgroundTimer();
            UpdateBackgroundImagePath(true);
            UpdateSourceTimers();
        }

        // ---- Step 25.7: playlist and time-of-day schedule ----
        private LandingPage.Settings.BackgroundAppearanceSettings observedAppearance;
        private DispatcherTimer playlistTimer, scheduleTimer;
        private string playlistKey; private int playlistIndex = -1; private List<int> shuffleBag;
        private BackgroundScheduleRuleKey activeRule;
        internal DateTime itemShownAt = DateTime.UtcNow; internal bool clipEndedSinceShown;
        // Longest a GIF or video may hold the playlist while waiting for its end.
        internal static TimeSpan PlaylistWaitLimit = TimeSpan.FromMinutes(10);
        // Lets tests use another clock for the schedule.
        public static Func<DateTime> Now = () => DateTime.Now;

        private sealed class BackgroundScheduleRuleKey { public string From, To, Days, Path; public static BackgroundScheduleRuleKey Of(LandingPage.Settings.BackgroundScheduleRule rule) => rule == null ? null : new BackgroundScheduleRuleKey { From = rule.From, To = rule.To, Days = rule.Days, Path = rule.Path }; public bool Same(BackgroundScheduleRuleKey other) => other != null && From == other.From && To == other.To && Days == other.Days && Path == other.Path; }

        private void ObserveAppearance()
        {
            var current = Settings.Settings.BackgroundAppearance;
            if (ReferenceEquals(current, observedAppearance)) return;
            if (observedAppearance != null) observedAppearance.PropertyChanged -= Appearance_PropertyChanged;
            observedAppearance = current;
            if (observedAppearance != null) observedAppearance.PropertyChanged += Appearance_PropertyChanged;
            UpdateSourceTimers();
        }

        private void Appearance_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(LandingPage.Settings.BackgroundAppearanceSettings.UsePlaylist):
                case nameof(LandingPage.Settings.BackgroundAppearanceSettings.Playlist):
                case nameof(LandingPage.Settings.BackgroundAppearanceSettings.PlaylistOrder):
                case nameof(LandingPage.Settings.BackgroundAppearanceSettings.UseSchedule):
                case nameof(LandingPage.Settings.BackgroundAppearanceSettings.Schedule):
                    UpdateSourceTimers();
                    if (!IsApplyingPage) { playlistKey = null; UpdateBackgroundImagePath(true); }
                    break;
                case nameof(LandingPage.Settings.BackgroundAppearanceSettings.PlaylistSeconds):
                    UpdateSourceTimers();
                    break;
            }
        }

        // Files of the playlist: each file, and each folder's supported files, without duplicates.
        public static List<string> PlaylistFiles(LandingPage.Settings.BackgroundAppearanceSettings appearance)
        {
            var files = new List<string>(); var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var raw in appearance?.Playlist ?? Enumerable.Empty<string>())
            {
                var item = Environment.ExpandEnvironmentVariables(raw ?? string.Empty).Trim();
                if (item.Length == 0) continue;
                try
                {
                    if (System.IO.File.Exists(item)) { if (Utils.BackgroundMediaFiles.IsSupportedFile(item) && seen.Add(System.IO.Path.GetFullPath(item))) files.Add(System.IO.Path.GetFullPath(item)); }
                    else if (System.IO.Directory.Exists(item)) foreach (var file in Utils.MediaFolder.Files(item)) if (seen.Add(file)) files.Add(file);
                }
                catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is System.IO.IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException) { }
            }
            return files;
        }

        public LandingPage.Settings.BackgroundScheduleRule ActiveScheduleRule()
        {
            var appearance = Settings.Settings.BackgroundAppearance;
            return appearance != null && appearance.UseSchedule ? LandingPage.Settings.BackgroundScheduleRule.Active(appearance.Schedule, Now()) : null;
        }

        private string CurrentFile => BackgroundImagePath?.IsAbsoluteUri == true && BackgroundImagePath.IsFile ? BackgroundImagePath.LocalPath : null;

        // A scheduled file/folder first, then the playlist; null when neither applies.
        private Uri ScheduledOrPlaylistPath(bool advance)
        {
            var rule = ActiveScheduleRule();
            activeRule = BackgroundScheduleRuleKey.Of(rule);
            if (rule != null)
            {
                var item = Environment.ExpandEnvironmentVariables(rule.Path);
                try
                {
                    if (System.IO.File.Exists(item) && Utils.BackgroundMediaFiles.IsSupportedFile(item)) return new Uri(System.IO.Path.GetFullPath(item));
                    if (System.IO.Directory.Exists(item))
                    {
                        var current = CurrentFile;
                        var files = Utils.MediaFolder.Files(item);
                        if (!advance && current != null && files.Any(file => string.Equals(file, current, StringComparison.OrdinalIgnoreCase))) return BackgroundImagePath;
                        var pick = Utils.MediaFolder.PickRandom(item);
                        if (pick != null) return new Uri(pick);
                    }
                }
                catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is UriFormatException) { }
            }
            var appearance = Settings.Settings.BackgroundAppearance;
            if (appearance == null || !appearance.UsePlaylist) return null;
            var list = PlaylistFiles(appearance);
            if (list.Count == 0) return null;
            var key = appearance.PlaylistOrder + "|" + string.Join("|", list);
            if (shuffleBag == null) shuffleBag = new List<int>();
            if (key != playlistKey) { playlistKey = key; playlistIndex = -1; shuffleBag.Clear(); }
            var now = CurrentFile;
            var currentIndex = now == null ? -1 : list.FindIndex(file => string.Equals(file, now, StringComparison.OrdinalIgnoreCase));
            if (!advance && currentIndex >= 0) { playlistIndex = currentIndex; return BackgroundImagePath; }
            if (appearance.PlaylistOrder == LandingPage.Settings.BackgroundPlaylistOrder.Shuffle && list.Count > 1)
            {
                if (shuffleBag.Count == 0)
                {
                    shuffleBag.AddRange(Enumerable.Range(0, list.Count).OrderBy(_ => rng.Next()));
                    // Never the same item twice in a row across two rounds.
                    if (shuffleBag[0] == playlistIndex) { shuffleBag.RemoveAt(0); shuffleBag.Add(playlistIndex); }
                }
                playlistIndex = shuffleBag[0]; shuffleBag.RemoveAt(0);
            }
            else playlistIndex = (Math.Max(-1, playlistIndex) + 1) % list.Count;
            return new Uri(list[playlistIndex]);
        }

        public void UpdateSourceTimers()
        {
            var appearance = Settings.Settings.BackgroundAppearance;
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher == null) return;
            if (appearance != null && appearance.UsePlaylist && appearance.Playlist.Count > 0)
            {
                if (playlistTimer == null)
                {
                    playlistTimer = new DispatcherTimer(DispatcherPriority.Background, dispatcher);
                    playlistTimer.Tick += (s, e) => { if (Application.Current?.MainWindow?.WindowState != WindowState.Minimized && !Utils.PerformancePolicy.Paused) PlaylistTick(); };
                }
                // Checked every second; the item changes once its time has passed (and its clip has ended, when waiting).
                playlistTimer.Interval = TimeSpan.FromSeconds(1);
                if (!playlistTimer.IsEnabled) playlistTimer.Start();
            }
            else playlistTimer?.Stop();
            if (appearance != null && appearance.UseSchedule && appearance.Schedule.Count > 0)
            {
                if (scheduleTimer == null)
                {
                    scheduleTimer = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = TimeSpan.FromSeconds(30) };
                    scheduleTimer.Tick += (s, e) => ScheduleTick();
                }
                if (!scheduleTimer.IsEnabled) scheduleTimer.Start();
            }
            else scheduleTimer?.Stop();
        }

        // True when the playlist should move on now.
        public bool PlaylistItemDue()
        {
            var appearance = Settings.Settings.BackgroundAppearance;
            if (appearance == null || !appearance.UsePlaylist || ActiveScheduleRule() != null) return false;
            if ((plugin?.RunningGames?.Count ?? 0) > 0) return false;
            var shown = DateTime.UtcNow - itemShownAt;
            if (shown < TimeSpan.FromSeconds(appearance.PlaylistSeconds)) return false;
            var animated = Utils.BackgroundMediaFiles.IsAnimated(BackgroundImagePath);
            return !(appearance.PlaylistWaitsForMedia && animated && appearance.PlayMedia && !Utils.PerformancePolicy.KeepsStill(Utils.BackgroundMediaFiles.IsGif(BackgroundImagePath)) && !clipEndedSinceShown && shown < PlaylistWaitLimit);
        }

        public void PlaylistTick()
        {
            if (PlaylistItemDue()) UpdateBackgroundImagePath(true);
        }

        // Called by BackgroundView when the shown GIF or video reaches its end.
        public void OnClipEnded(Uri uri)
        {
            if (uri == null || uri != BackgroundImagePath) return;
            clipEndedSinceShown = true;
            if (PlaylistItemDue()) UpdateBackgroundImagePath(true);
        }

        public void ScheduleTick()
        {
            if ((plugin?.RunningGames?.Count ?? 0) > 0 && Settings.Settings.ShowCurrentlyPlayedBackground) return; // checked again after the game
            var rule = BackgroundScheduleRuleKey.Of(ActiveScheduleRule());
            if ((rule == null) != (activeRule == null) || (rule != null && !rule.Same(activeRule))) UpdateBackgroundImagePath(true);
        }

        private void Settings_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (IsApplyingPage) { if (e.PropertyName == nameof(LandingPageSettings.BackgroundAppearance)) ObserveAppearance(); return; }
            if (e.PropertyName == nameof(LandingPageSettings.BackgroundImagePath)) UpdateBackgroundImagePath(true);
            if (e.PropertyName == nameof(LandingPageSettings.BackgroundImageUri))
            {
                UpdateBackgroundImagePath();
            }
            if (e.PropertyName == nameof(LandingPageSettings.BackgroundImageSource))
            {
                UpdateBackgroundImagePath();
            }
            if (e.PropertyName == nameof(LandingPageSettings.BackgroundRefreshInterval))
            {
                UpdateBackgroundTimer();
            }
            if (e.PropertyName == nameof(LandingPageSettings.BackgroundAppearance)) ObserveAppearance();
            //if (e.PropertyName == nameof(LandingPageSettings.SkipGamesInPreviousShelves))
            //{
            //    Update();
            //}
        }

        private void Settings_PropertyChanged1(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(LandingPageSettingsViewModel.Settings))
            {
                if (observedBackgroundSettings != null) observedBackgroundSettings.PropertyChanged -= Settings_PropertyChanged;
                observedBackgroundSettings = Settings.Settings;
                observedBackgroundSettings.PropertyChanged += Settings_PropertyChanged;
                ObserveAppearance();
                UpdateBackgroundImagePath(Settings.Settings.BackgroundRefreshInterval != 0);
                UpdateBackgroundTimer();
            }
        }
    }
}