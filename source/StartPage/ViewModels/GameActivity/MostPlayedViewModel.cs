using LandingPage.Converters;
using PlayniteCommon.Extensions;
using LandingPage.Models;
using LandingPage.Models.GameActivity;
using Playnite.SDK;
using Playnite.SDK.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows;
using System.Windows.Threading;
using StartPage.SDK.Async;

namespace LandingPage.ViewModels.GameActivity
{
    public class MostPlayedViewModel : ObservableObject, IStartPageViewModel, IAsyncStartPageControl, IGlobalFilterOwner
    {
        private static readonly EnumDescriptionTypeConverter converter = new EnumDescriptionTypeConverter(typeof(Timeframe));

        public GameActivityViewModel GameActivityViewModel { get; set; }

        internal ObservableCollection<GameGroup> specialGames = new ObservableCollection<GameGroup>();
        public ObservableCollection<GameGroup> SpecialGames => specialGames;

        internal IPlayniteAPI playniteAPI;
        internal LandingPageSettingsViewModel settings;
        public LandingPageSettingsViewModel Settings => settings;

        // Step 25.2 second pass: look, clicks and hover shared by the Most Played widgets.
        public MostPlayedLookSettings Look => settings?.Settings?.MostPlayedLook;

        public MostPlayedViewModel(IPlayniteAPI playniteApi, LandingPageSettingsViewModel settingsViewModel, GameActivityViewModel gameActivityViewModel)
        {
            GameActivityViewModel = gameActivityViewModel;
            this.playniteAPI = playniteApi;
            this.settings = settingsViewModel;
            settingsViewModel.PropertyChanged += SettingsViewModel_PropertyChangedAsync;
            BindSettings();
            observedActivities = gameActivityViewModel.Activities;
            observedActivities.CollectionChanged += Activities_CollectionChanged;
            gameActivityViewModel.PropertyChanged += GameActivityViewModel_PropertyChangedAsync;
            FillWithPlaceholders();
            if (GameActivityViewModel.Activities.Count > 0)
            {
                // UpdateMostPlayedGame();
            }
        }

        private LandingPageSettings observedSettings;
        private ShelveProperties observedShelf;
        // Step 25.19: the filters and rules of Look.Shelf; look options do not read the library again.
        private void Shelf_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (!closed && ShelveProperties.AffectsGameSelection(e.PropertyName)) QueueRefresh();
        }
        private ObservableCollection<MostPlayedOptions> observedOptions;
        private readonly List<MostPlayedOptions> observedOptionItems = new List<MostPlayedOptions>();
        private ObservableCollection<Activity> observedActivities;
        private volatile bool closed;
        private int settingsRevision;

        private void UnbindSettings()
        {
            if (observedSettings != null) observedSettings.PropertyChanged -= Settings_PropertyChangedAsync;
            if (observedOptions != null) observedOptions.CollectionChanged -= MostPlayedOptions_CollectionChanged;
            foreach (var option in observedOptionItems) option.PropertyChanged -= Options_PropertyChangedAsync;
            if (observedShelf != null) observedShelf.PropertyChanged -= Shelf_PropertyChanged;
            observedOptionItems.Clear(); observedSettings = null; observedOptions = null; observedShelf = null;
        }
        private void BindSettings()
        {
            UnbindSettings();
            ++settingsRevision;
            if (closed || Settings?.Settings == null) return;
            observedSettings = Settings.Settings;
            observedOptions = observedSettings.MostPlayedOptions;
            observedShelf = observedSettings.MostPlayedLook.Shelf;
            observedShelf.PropertyChanged += Shelf_PropertyChanged;
            observedSettings.PropertyChanged += Settings_PropertyChangedAsync;
            observedOptions.CollectionChanged += MostPlayedOptions_CollectionChanged;
            foreach (var option in observedOptions.Distinct()) { option.PropertyChanged += Options_PropertyChangedAsync; observedOptionItems.Add(option); }
        }
        private async Task RefreshSafelyAsync()
        {
            if (closed) return;
            try { await UpdateMostPlayedAsync(); }
            catch (Exception ex) { if (!closed) LandingPageExtension.logger?.Warn(ex, "Unable to refresh Most Played after a settings/activity update."); }
        }
        private async void GameActivityViewModel_PropertyChangedAsync(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (closed || e.PropertyName != nameof(GameActivityViewModel.Activities)) return;
            if (observedActivities != null) observedActivities.CollectionChanged -= Activities_CollectionChanged;
            observedActivities = GameActivityViewModel.Activities;
            if (observedActivities != null) observedActivities.CollectionChanged += Activities_CollectionChanged;
            await RefreshSafelyAsync();
        }
        private async void Options_PropertyChangedAsync(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (closed) return;
            ++settingsRevision;
            await RefreshSafelyAsync();
        }
        private async void SettingsViewModel_PropertyChangedAsync(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (closed || e.PropertyName != nameof(LandingPageSettingsViewModel.Settings)) return;
            OnPropertyChanged(nameof(Look));
            BindSettings();
            await RefreshSafelyAsync();
        }
        private async void Settings_PropertyChangedAsync(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (closed) return;
            if (e.PropertyName == nameof(LandingPageSettings.MostPlayedLook)) { OnPropertyChanged(nameof(Look)); BindSettings(); await RefreshSafelyAsync(); return; }
            if (e.PropertyName == nameof(LandingPageSettings.MostPlayedOptions))
            {
                BindSettings();
                await RefreshSafelyAsync();
            }
            else if (e.PropertyName == nameof(LandingPageSettings.SkipGamesInPreviousMostPlayed) || e.PropertyName == nameof(LandingPageSettings.ShowHiddenInMostPlayed) || e.PropertyName == nameof(LandingPageSettings.IgnoreMostPlayedTagId))
            {
                ++settingsRevision;
                await RefreshSafelyAsync();
            }
        }
        private void MostPlayedOptions_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            if (!closed) BindSettings();
        }

        private DispatcherTimer timer = null;

        private void Activities_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            if (!closed) QueueRefresh();
        }

        // Several changes at once (a session import, a filter reset) refresh the widget once.
        private void QueueRefresh()
        {
            if (timer == null)
            {
                timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
                timer.Tick += async (s, a) =>
                {
                    if (s is DispatcherTimer dt)
                    {
                        dt.Stop();
                    }
                    ++settingsRevision;
                    await RefreshSafelyAsync();
                };
            }
            timer.Stop();
            timer.Start();
        }

        Task backgroundTask = Task.CompletedTask;

        public async Task UpdateMostPlayedAsync()
        {
            if (closed || Settings?.Settings == null) return;
            // Step 25.2: rows are added and removed with the editor's buttons; the widget no longer appends
            // an empty "None" row to the saved settings for the user to fill in.
            var revision = settingsRevision;
            var state = LibraryState();
            var groups = await GetMostPlayedGroupsAsync();
            if (closed || revision != settingsRevision) return;
            shownState = state; shownRevision = revision;

            for (int i = 0; i < groups.Count; i++)
            {
                if (specialGames.Count > i)
                {
                    specialGames[i].Label = groups[i].Label;
                    UpdateGroupGames(specialGames[i].Games, groups[i].Games);
                }
                else
                {
                    specialGames.Add(groups[i]);
                }
            }

            int j = specialGames.Count - 1;
            while (specialGames.Count > groups.Count)
            {
                specialGames.RemoveAt(j--);
            }
        }

        private static void UpdateGroupGames(ObservableCollection<GameModel> current, ObservableCollection<GameModel> incoming)
        {
            var ids = new HashSet<Guid>(incoming.Select(model => model.Game.Id));
            for (var i = current.Count - 1; i >= 0; --i)
                if (!ids.Contains(current[i].Game.Id)) current.RemoveAt(i);
            for (var i = 0; i < incoming.Count; ++i)
            {
                var next = incoming[i];
                var existing = current.FirstOrDefault(model => model.Game.Id == next.Game.Id);
                if (existing == null) current.Insert(i, next);
                else
                {
                    if (!ReferenceEquals(existing.Game, next.Game)) existing.Game = next.Game;
                    existing.Caption = next.Caption; existing.Rank = next.Rank;
                    var index = current.IndexOf(existing);
                    if (index != i) current.Move(index, i);
                }
            }
        }

        public void UpdateMostPlayedGame()
        {
            backgroundTask = backgroundTask.ContinueWith(t =>
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    for (int i = Settings.Settings.MostPlayedOptions.Count - 1; i > 0; --i)
                    {
                        if (Settings.Settings.MostPlayedOptions[i].Timeframe == Timeframe.None &&
                            Settings.Settings.MostPlayedOptions[i - 1].Timeframe == Timeframe.None)
                        {
                            Settings.Settings.MostPlayedOptions.RemoveAt(i);
                            continue;
                        }
                        break;
                    }

                    if (Settings.Settings.MostPlayedOptions.LastOrDefault() is MostPlayedOptions option &&
                        option.Timeframe != Timeframe.None)
                    {
                        Settings.Settings.MostPlayedOptions.Add(new MostPlayedOptions { Timeframe = Timeframe.None });
                    }

                    if (Settings.Settings.MostPlayedOptions.Count == 0)
                    {
                        Settings.Settings.MostPlayedOptions.Add(new MostPlayedOptions { Timeframe = Timeframe.None });
                    }
                });
                t?.Dispose();
                return GetMostPlayedGroups();
            }).ContinueWith(t =>
            {
                var groups = t.Result;
                for (int i = 0; i < groups.Count; i++)
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        if (specialGames.Count > i)
                        {
                            specialGames[i].Label = groups[i].Label;
                            specialGames[i].Games[0].Game = groups[i].Games[0].Game;
                        }
                        else
                        {
                            specialGames.Add(groups[i]);
                        }
                    });
                }

                int j = specialGames.Count - 1;
                while(specialGames.Count > groups.Count)
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        specialGames.RemoveAt(j--);
                    });
                }

                t?.Dispose();
            });
        }

        private async Task<List<GameGroup>> GetMostPlayedGroupsAsync()
        {
            return await Task.Run(GetMostPlayedGroups);
        }

        private List<GameGroup> GetMostPlayedGroups()
        {
            var groups = new List<GameGroup>();
            var tagId = Settings.Settings.IgnoreMostPlayedTagId;
            var showHidden = Settings.Settings.ShowHiddenInMostPlayed;
            var skipShown = Settings.Settings.SkipGamesInPreviousMostPlayed;
            var shown = new HashSet<Guid>();
            var today = DateTime.Today;
            var shelf = Look.Shelf; var now = DateTime.Now;

            foreach (var options in Settings.Settings.MostPlayedOptions.ToArray())
            {
                if (options == null || options.Timeframe == Timeframe.None) continue;
                // Each game with the value it is ranked by (playtime in seconds or number of sessions in the timeframe).
                List<KeyValuePair<Game, double>> ranked;
                var start = options.StartDate(today);
                var bySessions = options.RankBy == MostPlayedRank.Sessions;
                if (!start.HasValue)
                {
                    ranked = (SharedLibrary.Current?.Games ?? playniteAPI.Database.Games.ToList())
                        .Where(g => !g.Hidden || showHidden)
                        .Where(g => !(g.TagIds?.Contains(tagId) ?? false))
                        .Where(g => bySessions ? g.PlayCount > 0 : g.Playtime > 0)
                        .Select(g => new KeyValuePair<Game, double>(g, bySessions ? (double)g.PlayCount : g.Playtime))
                        .OrderByDescending(pair => pair.Value)
                        .ToList();
                }
                else
                {
                    GameActivityViewModel.ActivityLock.EnterReadLock();
                    try
                    {
                        ranked = GameActivityViewModel.Activities
                            .Select(a => new { Game = playniteAPI.Database.Games.Get(a.Id), Items = a.Items.Where(i => i.DateSession >= start.Value).ToList() })
                            .Where(a => a.Game is Game && a.Items.Count > 0)
                            .Where(a => !a.Game.Hidden || showHidden)
                            .Where(a => !(a.Game.TagIds?.Contains(tagId) ?? false))
                            .Select(a => new KeyValuePair<Game, double>(a.Game, bySessions ? a.Items.Count : a.Items.Sum(i => (double)i.ElapsedSeconds)))
                            .OrderByDescending(pair => pair.Value)
                            .ToList();
                    }
                    finally { GameActivityViewModel.ActivityLock.ExitReadLock(); }
                }

                var picked = ranked.Where(pair => DashboardGameFilter.Matches(pair.Key, ignoreGlobalGameFilter) && ShelfFilterRules.Matches(pair.Key, shelf, now)).Skip(Math.Max(0, options.SkippedGames))
                    .Where(pair => !skipShown || !shown.Contains(pair.Key.Id))
                    .Take(DashboardGameFilter.CountOr(Math.Max(1, options.GameCount)))
                    .ToList();
                if (picked.Count == 0) continue;
                var label = options.DisplayLabel;
                var group = groups.LastOrDefault();
                if (group?.Label != label) { group = new GameGroup { Label = label }; groups.Add(group); }
                var position = 0;
                foreach (var pair in picked)
                {
                    var game = pair.Key;
                    ++position;
                    if (group.Games.Any(model => model.Game.Id == game.Id)) continue;
                    group.Games.Add(new GameModel(game) { Caption = MostPlayedLookSettings.FormatStat(options.RankBy, pair.Value), Rank = position });
                    shown.Add(game.Id);
                }
            }
            return groups;
        }

        public void FillWithPlaceholders()
        {
            var specialGames = SpecialGames;
            var groups = GetPlaceholderGroups();
            for (int i = 0; i < groups.Count; i++)
            {
                if (specialGames.Count > i)
                {
                    specialGames[i].Label = groups[i].Label;
                    specialGames[i].Games[0].Game = groups[i].Games[0].Game;
                }
                else
                {
                    specialGames.Add(groups[i]);
                }
            }

            int j = specialGames.Count - 1;
            while (specialGames.Count > groups.Count)
            {
                specialGames.RemoveAt(j--);
            }
        }

        private List<GameGroup> GetPlaceholderGroups()
        {
            var groups = new List<GameGroup>();
            var tagId = Settings.Settings.IgnoreMostPlayedTagId;

            foreach (var options in Settings.Settings.MostPlayedOptions.ToArray())
            {
                if (options == null || options.Timeframe == Timeframe.None)
                {
                    continue;
                }
                var group = new GameGroup();
                group.Games.Add(new GameModel(ShelveViewModel.DummyGame));
                group.Label = options.DisplayLabel;
                groups.Add(group);
            }
            return groups;
        }

        public void OnViewClosed()
        {
            if (closed) return;
            DashboardGameFilter.Changed -= FilterChanged;
            closed = true; ++settingsRevision;
            timer?.Stop();
            UnbindSettings();
            settings.PropertyChanged -= SettingsViewModel_PropertyChangedAsync;
            if (observedActivities != null) observedActivities.CollectionChanged -= Activities_CollectionChanged;
            GameActivityViewModel.PropertyChanged -= GameActivityViewModel_PropertyChangedAsync;
        }

        private bool ignoreGlobalGameFilter;
        bool IGlobalFilterOwner.IgnoreGlobalGameFilter { get => ignoreGlobalGameFilter; set { if (ignoreGlobalGameFilter == value) return; ignoreGlobalGameFilter = value; FilterChanged(); } }
        private object shownState; private int shownRevision = -1;
        private static object LibraryState() => Tuple.Create(SharedLibrary.CurrentRevision(), DashboardGameFilter.Revision, DateTime.Today);
        private void FilterChanged() { ++settingsRevision; _ = RefreshSafelyAsync(); }

        public Task OnViewShownAsync()
        {
            DashboardGameFilter.Changed -= FilterChanged;
            DashboardGameFilter.Changed += FilterChanged;
            // Step 26.2: back on a page where nothing changed, the games stay as they are.
            if (shownRevision == settingsRevision && Equals(shownState, LibraryState())) return Task.CompletedTask;
            FilterChanged();
            return Task.CompletedTask;
        }

        public async Task InitializeAsync()
        {
            await GameActivityViewModel.Initialize();
            await UpdateMostPlayedAsync();
        }

        public Task OnViewHiddenAsync()
        {
            DashboardGameFilter.Changed -= FilterChanged;
            return Task.CompletedTask;
        }

        public Task OnDayChangedAsync(DateTime newTime)
        {
            return UpdateMostPlayedAsync();
        }
    }
}
