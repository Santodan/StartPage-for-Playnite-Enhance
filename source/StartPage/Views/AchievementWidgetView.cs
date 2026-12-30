using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using LandingPage.Models;
using LandingPage.Settings;
using StartPage.SDK.Async;

namespace LandingPage.Views
{
    public sealed class AchievementWidgetView : UserControl, IAsyncStartPageControl, IStartPageViewModel
    {
        public static readonly DependencyProperty SettingsProperty = DependencyProperty.Register(nameof(Settings),typeof(AchievementWidgetSettings),typeof(AchievementWidgetView),new PropertyMetadata(null,SettingsChanged));
        public AchievementWidgetSettings Settings { get => (AchievementWidgetSettings)GetValue(SettingsProperty); set => SetValue(SettingsProperty,value); }
        private readonly string widgetId;
        private readonly RecentAchievementsView recentView;
        private bool IsRecent => widgetId == "RecentAchivements";
        private bool IsList => widgetId == "GameAchievementList" || IsRecent;
        private long listRequest, styleRevision;
        private string listSignature;
        private readonly ScrollViewer viewport = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        private readonly DispatcherTimer timer;
        private readonly DispatcherTimer editTimer;
        private AchievementWidgetSettings observed;
        private LandingPageExtension context;
        private System.Collections.ObjectModel.ObservableCollection<AchievementGoal> observedCollection;
        private readonly List<AchievementTextStyle> observedTextStyles = new List<AchievementTextStyle>();
        private readonly List<AchievementGoal> observedGoals = new List<AchievementGoal>();
        private bool visible, closed;
        private Task pending = Task.CompletedTask;
        private Dictionary<Guid,ShelfAchievementProgress> progress = new Dictionary<Guid,ShelfAchievementProgress>();
        private List<Playnite.SDK.Models.Game> games = new List<Playnite.SDK.Models.Game>();
        private string fingerprint;
        private readonly Dictionary<string,ImageSource> images = new Dictionary<string,ImageSource>();
        public AchievementWidgetView(string id)
        {
            DashboardGameFilter.Watch(this, () => { _ = IsList ? RefreshList() : Refresh(); });
            widgetId = id;
            if (IsRecent) { recentView = new RecentAchievementsView(); Content = recentView; } else Content = viewport;
            System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(this,true);
            timer = new DispatcherTimer(DispatcherPriority.Background,Dispatcher) { Interval = TimeSpan.FromSeconds(10) };
            var gate = new Utils.RefreshGate(); timer.Tick += async (s,e) => { if (gate.Due()) await Refresh(); };
            editTimer = new DispatcherTimer(DispatcherPriority.Background,Dispatcher) { Interval = TimeSpan.FromMilliseconds(60) };
            editTimer.Tick += (s,e) => { editTimer.Stop(); Render(); };
            Settings = AchievementWidgetSettings.Create(id);
            SetBinding(SettingsProperty,new Binding("DataContext.GridNode.ViewProperties.AchievementSettings") {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor,typeof(GridNodeView),1), FallbackValue = Settings, TargetNullValue = Settings });
            Utils.PageLife.Watch(this, async () => { if (!closed) { visible = true; Observe(); StartTimer(); await Refresh(); } },
                () => { visible = false; listRequest++; timer.Stop(); editTimer.Stop(); Unobserve(); });
        }
        private static void SettingsChanged(DependencyObject sender,DependencyPropertyChangedEventArgs e)
        {
            var view = (AchievementWidgetView)sender;
            view.styleRevision++;
            view.Unobserve();
            if (view.visible) { view.Observe(); view.Render(); }
        }
        private void Observe()
        {
            Unobserve(); observed = Settings;
            if (observed == null) return;
            if (widgetId == "AchievementGoals" || (IsList && !IsRecent)) {
                context = LandingPageExtension.Instance;
                if (context != null) { context.FeaturedSelectionChanged += GameContextChanged; context.FeaturedHoverChanged += GameContextChanged; context.FeaturedFallbackChanged += GameContextChanged; }
            }
            observed.PropertyChanged += Changed;
            foreach (var style in observed.TextStyles.Values) { style.PropertyChanged += Changed; observedTextStyles.Add(style); }
            observedCollection = observed.Goals; observedCollection.CollectionChanged += GoalsChanged;
            foreach (var goal in observed.Goals) { goal.PropertyChanged += Changed; observedGoals.Add(goal); }
            observedLook = observed.ProgressLook; observedLook.PropertyChanged += Changed;
            AchievementDataWatcher.Changed += AchievementDataChanged;
            ApplyRefreshInterval();
        }
        // Step 25.5: how often the widget checks the provider for new achievements.
        private void ApplyRefreshInterval() { var interval = TimeSpan.FromSeconds(Settings?.RefreshSeconds ?? 60); if (timer.Interval != interval) timer.Interval = interval; StartTimer(); }
        // Step 25.5: the timer only runs when "Also check every" is on.
        private void StartTimer() { if (visible && !closed && Settings?.PeriodicRefresh == true) timer.Start(); else timer.Stop(); }
        private Models.ProgressLook observedLook;
        // Step 25.5: refresh as soon as the achievement extension writes (the timer is a slower safety net).
        private void AchievementDataChanged(object sender,EventArgs e)
        {
            // The watcher raises this from a background thread: Settings (a dependency property) is read on the UI thread
            // (it threw "The calling thread cannot access this object" after every game closed).
            var gameClosed = e is AchievementDataChangedEventArgs change && change.GameClosed;
            Dispatcher.BeginInvoke(new Action(() => { if (gameClosed && Settings?.RefreshOnGameClosed == false) return; if (visible && !closed) _ = Refresh(); }));
        }
        private void Unobserve()
        {
            if (context != null) { context.FeaturedSelectionChanged -= GameContextChanged; context.FeaturedHoverChanged -= GameContextChanged; context.FeaturedFallbackChanged -= GameContextChanged; context = null; }
            if (observed != null) observed.PropertyChanged -= Changed;
            if (observedCollection != null) observedCollection.CollectionChanged -= GoalsChanged; observedCollection = null;
            foreach (var style in observedTextStyles) style.PropertyChanged -= Changed; observedTextStyles.Clear();
            foreach (var goal in observedGoals) goal.PropertyChanged -= Changed;
            if (observedLook != null) observedLook.PropertyChanged -= Changed; observedLook = null;
            AchievementDataWatcher.Changed -= AchievementDataChanged;
            observedGoals.Clear(); observed = null;
        }
        private Guid? ResolveContextGame(LandingPageExtension plugin)
        {
            var hovered = plugin?.FeaturedHoveredGame;
            if (hovered == null && Settings.EffectiveKeepLastHoveredGame
                && (Settings.EffectiveGameSource == AchievementGoalSource.HoveredGame || (Settings.EffectiveGameSource == AchievementGoalSource.HoveredOrSelectedGame && LandingPageExtension.KeepsHovered(true))))
                hovered = plugin?.LastFeaturedHoveredGame;
            return Settings.ResolveGoalGame(plugin?.FeaturedSelectedGame?.Id ?? plugin?.PlayniteApi.MainView?.SelectedGames?.FirstOrDefault()?.Id,hovered?.Id);
        }
        private void GameContextChanged(object sender,EventArgs e)
        {
            if (!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(new Action(() => GameContextChanged(sender,e))); return; }
            if (Settings.GameSource != AchievementGoalSource.PinnedGames) ScheduleRender();
        }
        private void GoalsChanged(object sender,NotifyCollectionChangedEventArgs e) { styleRevision++; Observe(); ScheduleRender(); }
        private void Changed(object sender,PropertyChangedEventArgs e)
        {
            if (!Dispatcher.CheckAccess()) { Dispatcher.BeginInvoke(new Action(() => Changed(sender,e))); return; }
            styleRevision++;
            if (e.PropertyName == nameof(AchievementWidgetSettings.Goals) || e.PropertyName == nameof(AchievementWidgetSettings.TextStyles) || e.PropertyName == nameof(AchievementWidgetSettings.ProgressLook)) Observe();
            if (e.PropertyName == nameof(AchievementWidgetSettings.RefreshSeconds) || e.PropertyName == nameof(AchievementWidgetSettings.PeriodicRefresh)) { ApplyRefreshInterval(); return; }
            if (e.PropertyName == nameof(AchievementWidgetSettings.RefreshOnGameClosed)) return;
            ScheduleRender();
        }
        private void ScheduleRender() { if (visible && !closed) { editTimer.Stop(); editTimer.Start(); } }
        private Task Refresh()
        {
            if (!visible || closed) return Task.CompletedTask;
            if (!pending.IsCompleted) return pending;
            return pending = RefreshCore();
        }
        private async Task RefreshCore()
        {
            try {
                var plugin = LandingPageExtension.Instance;
                if (IsList) { await RefreshList(); return; }
                var data = await ShelfAchievements.GetSnapshotAsync(AchievementSources.Resolve(Settings.DataSource),plugin.PlayniteApi.Paths.ExtensionsDataPath);
                if (!visible || closed) return;
                // Step 26.2: the library is read and compared on a worker.
                var ignoreGlobal = DashboardGameFilter.Ignores(this); var provider = AchievementSources.Resolve(Settings.DataSource);
                var library = await Task.Run(() => SharedLibrary.Shown(ignoreGlobal).ToList());
                var key = await Task.Run(() => Fingerprint(provider,library,data));
                if (!visible || closed) return;
                progress = data; games = library;
                if (fingerprint != key) { fingerprint = key; Render(); }
            } catch (Exception ex) {
                LandingPageExtension.logger?.Warn(ex,"Unable to update achievement widget.");
                fingerprint = null;
                if (visible && !closed) viewport.Content = Text("Achievement data could not be read. Check the selected provider in StartPage settings.",false);
            }
        }
        // Step 25.5: what decides whether the cards must be redrawn. Only games with achievement data can be shown, so only they
        // count, and the result is an integer hash (the old key joined every library game into one string on each refresh).
        internal static string Fingerprint(AchievementsProvider provider,IEnumerable<Playnite.SDK.Models.Game> library,IDictionary<Guid,ShelfAchievementProgress> data)
        {
            unchecked {
                long hash = 17; var count = 0;
                foreach (var game in library) {
                    if (game == null || !data.TryGetValue(game.Id,out var progress)) continue;
                    long h = game.Id.GetHashCode();
                    h = h*31 + (game.Name?.GetHashCode() ?? 0);
                    h = h*31 + (game.Hidden ? 1 : 0) + (game.IsInstalled ? 2 : 0) + (game.Favorite ? 4 : 0);
                    h = h*31 + (game.LastActivity?.Ticks ?? 0).GetHashCode();
                    h = h*31 + (game.CoverImage?.GetHashCode() ?? 0);
                    h = h*31 + progress.Unlocked*65599 + progress.Total;
                    hash += h*(count+7); hash ^= hash >> 17; count++;
                }
                return provider + "|" + count + "|" + hash;
            }
        }
        private void Render()
        {
            if (Settings == null || closed || !visible) return;
            if (IsList) { _ = RefreshList(); return; }
            var options = Settings;
            var candidates = games.Where(game => (options.IncludeHidden || !game.Hidden) && (!options.InstalledOnly || game.IsInstalled)
                && (!options.FavoritesOnly || game.Favorite));
            if (widgetId == "AchievementGoals" || (IsList && !IsRecent)) {
                if (options.GameSource == AchievementGoalSource.PinnedGames) candidates = candidates.Where(game => options.Goals.Any(goal => goal.GameId == game.Id));
                else {
                    var plugin = LandingPageExtension.Instance;
                    var selected = ResolveContextGame(plugin);
                    if (!selected.HasValue && plugin != null) selected = plugin.GetPreviewFallback(new FeaturedGameSettings {
                        IncludeHidden = options.IncludeHidden, InstalledOnly = options.InstalledOnly }, DashboardGameFilter.Ignores(this))?.Id;
                    candidates = candidates.Where(game => game.Id == selected);
                }
            }
            if (widgetId == "AchievementGoals") NotifyReachedGoals(options);
            candidates = candidates.Where(game => progress.TryGetValue(game.Id,out var data) && data.Total > 0 && data.Total >= options.MinimumTotal
                && ((widgetId != "AchievementFinishNext" && options.IncludeCompleted) || data.Unlocked < data.Total)
                && 100.0*data.Unlocked/data.Total >= options.MinimumPercent
                && (options.MaximumRemaining == 0 || data.Total-data.Unlocked <= options.MaximumRemaining));
            switch (options.Order) {
                case AchievementGameOrder.RemainingAscending: candidates = candidates.OrderBy(game => progress[game.Id].Total-progress[game.Id].Unlocked).ThenBy(game => game.Name); break;
                case AchievementGameOrder.Name: candidates = candidates.OrderBy(game => game.Name); break;
                case AchievementGameOrder.LastPlayed: candidates = candidates.OrderByDescending(game => game.LastActivity).ThenBy(game => game.Name); break;
                case AchievementGameOrder.ProgressAscending: candidates = candidates.OrderBy(game => (double)progress[game.Id].Unlocked/progress[game.Id].Total).ThenBy(game => game.Name); break;
                case AchievementGameOrder.MostAchievements: candidates = candidates.OrderByDescending(game => progress[game.Id].Total).ThenBy(game => game.Name); break;
                case AchievementGameOrder.MostRemaining: candidates = candidates.OrderByDescending(game => progress[game.Id].Total-progress[game.Id].Unlocked).ThenBy(game => game.Name); break;
                default: candidates = candidates.OrderByDescending(game => (double)progress[game.Id].Unlocked/progress[game.Id].Total).ThenBy(game => game.Name); break;
            }
            var limit = DashboardGameFilter.CountOr(options.Limit);
            if (limit > 0) candidates = candidates.Take(limit);
            // Step 25.5: a fixed number of cards or rows per row (they stretch), otherwise cards wrap by width and rows stack.
            Panel panel = options.ColumnsPerRow > 0 ? new System.Windows.Controls.Primitives.UniformGrid { Name = "AchievementGrid", Columns = options.ColumnsPerRow }
                : options.Layout == AchievementCardLayout.Cards ? (Panel)new WrapPanel() : new StackPanel();
            var count = 0;
            foreach (var game in candidates) { panel.Children.Add(Card(game,progress[game.Id])); count++; }
            if (count == 0) panel.Children.Add(Text(widgetId == "AchievementGoals" && options.GameSource == AchievementGoalSource.PinnedGames && options.Goals.Count == 0
                ? "Add games and their targets in Appearance > Achievement widget settings > Goals."
                : "No matching achievement data. Check the provider in StartPage settings and this widget's filters.",false));
            var offset = viewport.VerticalOffset; viewport.Content = panel; viewport.ScrollToVerticalOffset(offset);
        }
        // Step 25.5: a Playnite notification when a pinned goal goes from below its target to reached (once per target).
        private void NotifyReachedGoals(AchievementWidgetSettings options)
        {
            if (progress.Count == 0) return;
            foreach (var goal in options.Goals.ToList()) {
                if (!progress.TryGetValue(goal.GameId,out var data) || data.Total <= 0) continue;
                var reached = 100.0*data.Unlocked/data.Total >= goal.TargetPercent;
                if (!reached) { goal.WasBelowTarget = true; goal.Notified = false; continue; }
                if (!options.NotifyGoalReached || !goal.WasBelowTarget || goal.Notified) continue;
                goal.Notified = true;
                try {
                    var api = LandingPageExtension.Instance?.PlayniteApi; var id = goal.GameId;
                    api?.Notifications.Add(new Playnite.SDK.NotificationMessage("StartPage-achievement-goal-" + id,
                        "Achievement goal reached: " + (goal.GameName ?? "game") + " is at " + (100.0*data.Unlocked/data.Total).ToString("0.#",CultureInfo.CurrentCulture) + "% (target " + goal.TargetPercent.ToString("0.#",CultureInfo.CurrentCulture) + "%).",
                        Playnite.SDK.NotificationType.Info,() => { try { api.MainView.SwitchToLibraryView(); api.MainView.SelectGame(id); } catch { } }));
                } catch (Exception ex) { LandingPageExtension.logger?.Warn(ex,"Unable to show the achievement goal notification."); }
            }
        }
        private static bool MatchesText(string text,string filter) => string.IsNullOrWhiteSpace(filter) || (text ?? "").IndexOf(filter.Trim(),StringComparison.CurrentCultureIgnoreCase) >= 0;
        private sealed class AchievementListRow
        {
            public Guid GameId;
            public string GameName;
            public GameAchievementEntry Entry;
            public bool Header;
            public int Unlocked, Total;
        }
        private FrameworkElement RowView(AchievementListRow row)
        {
            if (row.Entry != null) return AchievementRow(row.GameName,row.Entry);
            if (row.Header) { var header = Text(row.GameName,false,AchievementTextRole.GroupTitle); header.FontWeight = FontWeights.SemiBold; header.Margin = new Thickness(Settings.Spacing/2,8,Settings.Spacing/2,2);
                if (Settings.Layout == AchievementCardLayout.Cards && Settings.ColumnsPerRow <= 0) header.Width = Math.Max(10,ActualWidth-24); return header; }
            return ListSummary(row);
        }
        private FrameworkElement ListSummary(AchievementListRow row)
        {
            var o = Settings; var panel = new StackPanel { Margin = new Thickness(o.Spacing/2,4,o.Spacing/2,6) };
            if (o.Layout == AchievementCardLayout.Cards && o.ColumnsPerRow <= 0) panel.Width = Math.Max(10,ActualWidth-24);
            panel.Children.Add(Text(row.GameName,true));
            var complete = row.Total > 0 && row.Unlocked >= row.Total; int unlocked = row.Unlocked, total = row.Total;
            var line = Text(Models.ShelveProperties.FormatAchievementText(Models.ShelveProperties.DefaultAchievementTemplate,unlocked,total),false,AchievementTextRole.Counts); panel.Children.Add(line);
            if (o.ShowProgressGraphic && total > 0) {
                var look = o.ProgressLook;
                var graphic = Controls.ProgressGraphic.BuildPanel(new Controls.ProgressGraphic.Request {
                    Look = look, Value = unlocked, Total = total, Complete = complete, Units = total, UnitsDone = unlocked, Resources = this, IconSize = Math.Max(12,o.DetailSize),
                    Text = Controls.ProgressGraphic.Text(look,complete,AchievementWidgetSettings.DefaultCardTemplate,t => Models.ShelveProperties.FormatAchievementText(t,unlocked,total)),
                    Tooltip = Models.ShelveProperties.FormatAchievementText(Models.ShelveProperties.DefaultAchievementTemplate,unlocked,total),
                    MakeLabel = t => Text(t,false,AchievementTextRole.Percentage) });
                ((FrameworkElement)graphic).Margin = new Thickness(0,4,0,0);
                if (Controls.ProgressGraphic.Shows(look,unlocked,total)) panel.Children.Add(graphic);
            }
            return panel;
        }
        internal static IEnumerable<KeyValuePair<string,List<GameAchievementEntry>>> GroupEntries(List<GameAchievementEntry> entries,AchievementWidgetSettings o)
        {
            if (o.ListGrouping == AchievementListGrouping.None) { yield return new KeyValuePair<string,List<GameAchievementEntry>>(null,entries); yield break; }
            Func<GameAchievementEntry,string> key; Func<string,int> rank = name => 0;
            switch (o.ListGrouping) {
                case AchievementListGrouping.UnlockState: key = entry => entry.Unlocked != 0 ? "Unlocked" : "Locked"; break;
                case AchievementListGrouping.Rarity:
                    key = entry => o.LevelName(AchievementLevels.FromTier(o.TierOf(entry.Rarity)));
                    var order = AchievementLevels.RarityLevels.Select(o.LevelName).ToList();
                    rank = name => order.IndexOf(name); break;
                case AchievementListGrouping.UnlockDay: key = entry => entry.Unlocked != 0 && entry.UnlockedOn.HasValue ? entry.UnlockedOn.Value.ToLocalTime().ToString("D", Utils.DisplayCulture.Current) : "Locked"; break;
                default: key = entry => entry.Unlocked != 0 && entry.UnlockedOn.HasValue ? entry.UnlockedOn.Value.ToLocalTime().ToString("MMMM yyyy", Utils.DisplayCulture.Current) : "Locked"; break;
            }
            // Groups keep the first-seen order of the sorted list (so a timeline sorted by unlock date stays in date order); rarity groups go rarest first.
            var groups = entries.GroupBy(key).ToList();
            foreach (var group in o.ListGrouping == AchievementListGrouping.Rarity ? groups.OrderBy(item => rank(item.Key)).ToList() : groups)
                yield return new KeyValuePair<string,List<GameAchievementEntry>>(group.Key,group.ToList());
        }
        private sealed class RowConverter : IValueConverter
        {
            private readonly AchievementWidgetView owner;
            internal RowConverter(AchievementWidgetView owner) { this.owner = owner; }
            public object Convert(object value,Type targetType,object parameter,CultureInfo culture) => value is AchievementListRow row ? owner.RowView(row) : null;
            public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture) => throw new NotSupportedException();
        }
        private ListBox CreateVirtualList(List<AchievementListRow> rows)
        {
            var list = new ListBox { ItemsSource = rows, BorderThickness = new Thickness(0), Background = Brushes.Transparent,
                HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(0) };
            ScrollViewer.SetCanContentScroll(list,true);
            ScrollViewer.SetVerticalScrollBarVisibility(list,ScrollBarVisibility.Auto);
            ScrollViewer.SetHorizontalScrollBarVisibility(list,ScrollBarVisibility.Disabled);
            VirtualizingPanel.SetIsVirtualizing(list,true);
            VirtualizingPanel.SetVirtualizationMode(list,VirtualizationMode.Recycling);
            list.ItemsPanel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(VirtualizingStackPanel)));
            var row = new FrameworkElementFactory(typeof(ContentControl));
            row.SetValue(Control.HorizontalContentAlignmentProperty,HorizontalAlignment.Stretch);
            row.SetBinding(ContentControl.ContentProperty,new Binding { Converter = new RowConverter(this) });
            list.ItemTemplate = new DataTemplate { VisualTree = row };
            return list;
        }
        private async Task RefreshList()
        {
            if (!visible || closed || Settings == null) return;
            var request = ++listRequest;
            try {
                var plugin = LandingPageExtension.Instance;
                if (plugin == null) return;
                var watch = System.Diagnostics.Stopwatch.StartNew();
                var o = Settings;
                var ids = !IsRecent && o.GameSource == AchievementGoalSource.PinnedGames ? o.Goals.Select(goal => goal.GameId).Distinct().ToList() : new List<Guid>();
                if (!IsRecent && o.GameSource != AchievementGoalSource.PinnedGames) {
                    var id = ResolveContextGame(plugin)
                        ?? plugin.GetPreviewFallback(new FeaturedGameSettings { IncludeHidden = o.IncludeHidden, InstalledOnly = o.InstalledOnly }, DashboardGameFilter.Ignores(this))?.Id;
                    if (id.HasValue) ids.Add(id.Value);
                }
                var ignoreGlobal = DashboardGameFilter.Ignores(this);
                Func<Playnite.SDK.Models.Game,bool> passes = game => (o.IncludeHidden || !game.Hidden) && (!o.InstalledOnly || game.IsInstalled) && (!o.FavoritesOnly || game.Favorite)
                    && (!IsRecent || (MatchesText(game.Name,o.GameNameFilter) && MatchesText(game.Source?.Name ?? "Playnite",o.SourceNameFilter)
                        && MatchesText(string.Join(", ",game.Platforms?.Select(platform => platform.Name) ?? Enumerable.Empty<string>()),o.PlatformNameFilter)));
                var selected = IsRecent ? await Task.Run(() => SharedLibrary.Shown(ignoreGlobal).Where(passes).ToList())
                    : ids.Select(id => plugin.PlayniteApi.Database.Games.Get(id)).Where(game => DashboardGameFilter.Matches(game,ignoreGlobal) && passes(game)).ToList();
                if (!visible || closed || request != listRequest) return;
                int maxGames = DashboardGameFilter.CountOr(int.MaxValue);
                if (!IsRecent) selected = selected.Take(maxGames).ToList();
                List<GameAchievementEntry>[] results;
                if (IsRecent) {
                    var recent = await GameAchievementList.GetRecentAsync(plugin.PlayniteApi.Paths.ExtensionsDataPath,AchievementSources.Resolve(Settings.DataSource),
                        selected.Select(game => game.Id.ToString()).ToArray(),o.Limit,o.PerGameLimit,o.RecentDays,o.MaximumRarity);
                    if (maxGames < int.MaxValue)
                    {
                        var idsToShow = new HashSet<string>(recent.Select(a => a.GameId).Distinct(StringComparer.OrdinalIgnoreCase).Take(maxGames), StringComparer.OrdinalIgnoreCase);
                        selected = selected.Where(game => idsToShow.Contains(game.Id.ToString())).ToList();
                    }
                    var byGame = recent.ToLookup(entry => entry.GameId,StringComparer.OrdinalIgnoreCase);
                    results = selected.Select(game => byGame[game.Id.ToString()].ToList()).ToArray();
                } else {
                    var tasks = selected.Select(game => GameAchievementList.GetAsync(plugin.PlayniteApi.Paths.ExtensionsDataPath,AchievementSources.Resolve(Settings.DataSource),game.Id)).ToList();
                    results = await Task.WhenAll(tasks);
                }
                var readMs = watch.ElapsedMilliseconds;
                if (!visible || closed || request != listRequest) return;
                var signature = styleRevision + "|" + string.Join(";",selected.Select(game => game.Id + game.Name)) + "|" +
                    string.Join(";",results.SelectMany(entries => entries).Select(row => row.Name + row.Description + row.Unlocked + row.UnlockedOn + row.UnlockedIconPath + row.LockedIconPath + row.Rarity + row.ProgressNum + "/" + row.ProgressDenom));
                if (listSignature == signature) return;
                if (IsRecent) {
                    var summary = await ShelfAchievements.GetSnapshotAsync(AchievementSources.Resolve(Settings.DataSource),plugin.PlayniteApi.Paths.ExtensionsDataPath);
                    if (!visible || closed || request != listRequest) return;
                    listSignature = signature;
                    recentView.SetFeed(selected,results,summary,o); Content = recentView;
                    _ = ExtensionDiagnostics.RecordAsync(plugin,"Recent achievements loaded: entries=" + results.Sum(items => items.Count) + "; readMs=" + readMs + "; readyMs=" + watch.ElapsedMilliseconds + ".");
                    return;
                }
                listSignature = signature;
                var rows = new List<AchievementListRow>();
                var total = 0;
                for (var index = 0; index < selected.Count; index++) {
                    // Step 25.5: an optional game summary (name and progress look) and groups (unlocked/locked, rarity, unlock month or day).
                    if (o.ShowListSummary && results[index].Count > 0)
                        rows.Add(new AchievementListRow { GameId = selected[index].Id, GameName = selected[index].Name, Unlocked = results[index].Count(entry => entry.Unlocked != 0), Total = results[index].Count });
                    foreach (var group in GroupEntries(FilterEntries(results[index],o).ToList(),o)) {
                        if (o.Limit > 0 && total >= o.Limit) break;
                        if (group.Key != null) rows.Add(new AchievementListRow { GameId = selected[index].Id, GameName = group.Key, Header = true });
                        foreach (var entry in group.Value) {
                            if (o.Limit > 0 && total >= o.Limit) break;
                            rows.Add(new AchievementListRow { GameId = selected[index].Id, GameName = selected[index].Name, Entry = entry }); total++;
                        }
                    }
                }
                if (total > 0 && o.Layout == AchievementCardLayout.Rows && o.ColumnsPerRow <= 1) Content = CreateVirtualList(rows);
                else {
                    // With columns per row, each group gets its own grid; group headers and the game summary keep a full line.
                    Panel panel = o.ColumnsPerRow > 0 ? new StackPanel() : (Panel)new WrapPanel();
                    System.Windows.Controls.Primitives.UniformGrid grid = null;
                    foreach (var row in rows) {
                        if (o.ColumnsPerRow <= 0) { panel.Children.Add(RowView(row)); continue; }
                        if (row.Entry == null) { grid = null; panel.Children.Add(RowView(row)); continue; }
                        if (grid == null) { grid = new System.Windows.Controls.Primitives.UniformGrid { Name = "AchievementGrid", Columns = o.ColumnsPerRow }; panel.Children.Add(grid); }
                        grid.Children.Add(RowView(row));
                    }
                    if (total == 0) panel.Children.Add(Text(!IsRecent && o.GameSource == AchievementGoalSource.PinnedGames && ids.Count == 0
                        ? "Choose pinned games in Appearance > Achievement widget settings > Pinned games."
                        : IsRecent ? "No recent achievements match this widget's filters." : "No matching achievements available for this game and filter.",false));
                    var offset = viewport.VerticalOffset; viewport.Content = panel; Content = viewport; viewport.ScrollToVerticalOffset(offset);
                }
                _ = ExtensionDiagnostics.RecordAsync(plugin,(IsRecent ? "Recent achievements loaded: scopeGames=" + selected.Count : "Achievement list loaded: games=" + string.Join(",",selected.Select(game => game.Id)))
                    + "; entries=" + total + "; readMs=" + readMs + "; buildMs=" + (watch.ElapsedMilliseconds-readMs) + "; source=" + o.GameSource + "; keepHover=" + o.KeepLastHoveredGame + ".");
            } catch (Exception ex) {
                if (!visible || closed || request != listRequest) return;
                listSignature = null;
                LandingPageExtension.logger?.Warn(ex,"Unable to read game achievement list.");
                Content = viewport;
                viewport.Content = Text("Achievement list could not be read. Check your selected provider and Playnite log.",false);
            }
        }
        internal static IEnumerable<GameAchievementEntry> FilterEntries(IEnumerable<GameAchievementEntry> entries,AchievementWidgetSettings o)
        {
            entries = entries.Where(entry => (o.ListFilter == AchievementListFilter.All || (o.ListFilter == AchievementListFilter.Unlocked ? entry.Unlocked != 0 : entry.Unlocked == 0))
                && GameAchievementList.PassesRarity(entry,o.MaximumRarity) && o.IsLevelShown(entry.Rarity,entry.TrophyType));
            switch (o.ListOrder) {
                case AchievementListOrder.RarestFirst: return entries.OrderBy(entry => entry.Rarity.HasValue && entry.Rarity > 0 ? entry.Rarity.Value : double.MaxValue).ThenBy(entry => entry.Name);
                case AchievementListOrder.MostCommonFirst: return entries.OrderByDescending(entry => entry.Rarity ?? -1).ThenBy(entry => entry.Name);
                case AchievementListOrder.OldestUnlock: return entries.OrderBy(entry => entry.UnlockedOn ?? DateTime.MaxValue).ThenBy(entry => entry.Name);
                // Locked achievements with the most progress first, then the other locked ones, then the unlocked ones.
                case AchievementListOrder.ClosestToUnlock: return entries.OrderBy(entry => entry.Unlocked != 0).ThenByDescending(entry => entry.ProgressShare ?? -1).ThenBy(entry => entry.Name);
                case AchievementListOrder.Name: return entries.OrderBy(entry => entry.Name);
                case AchievementListOrder.RecentUnlock: return entries.OrderByDescending(entry => entry.UnlockedOn).ThenBy(entry => entry.Name);
                case AchievementListOrder.LockedFirst: return entries.OrderBy(entry => entry.Unlocked != 0).ThenBy(entry => entry.Name);
                case AchievementListOrder.UnlockedFirst: return entries.OrderByDescending(entry => entry.Unlocked != 0).ThenBy(entry => entry.Name);
                default: return entries;
            }
        }
        private Border AchievementRow(string gameName,GameAchievementEntry entry)
        {
            var o = Settings;
            var row = new DockPanel();
            if (o.ShowArtwork) {
                var image = new Image { Width = o.ArtworkSize, Height = o.ArtworkSize, Stretch = Stretch.Uniform, Margin = new Thickness(0,0,10,0) };
                var path = entry.Unlocked != 0 ? entry.UnlockedIconPath : entry.LockedIconPath;
                if (string.IsNullOrWhiteSpace(path)) path = entry.UnlockedIconPath;
                try {
                    if (!string.IsNullOrWhiteSpace(path) && Uri.TryCreate(path,UriKind.Absolute,out var uri)) {
                        var key = path + "|achievement|" + (int)o.ArtworkSize;
                        if (!images.TryGetValue(key,out var source)) {
                            var bitmap = new System.Windows.Media.Imaging.BitmapImage(); bitmap.BeginInit(); bitmap.DecodePixelWidth = (int)o.ArtworkSize*2;
                            bitmap.UriSource = uri; if (uri.IsFile) bitmap.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                            bitmap.EndInit(); if (bitmap.CanFreeze) bitmap.Freeze();
                            if (images.Count >= 256) images.Clear(); images[key] = source = bitmap;
                        }
                        image.Source = source;
                    }
                } catch { }
                if (image.Source != null) { DockPanel.SetDock(image,Dock.Left); row.Children.Add(image); }
            }
            var content = new StackPanel();
            // Step 25.5: locked hidden achievements can keep their name and description secret.
            var secret = o.HideHiddenLocked && entry.Hidden != 0 && entry.Unlocked == 0;
            if (o.ShowTitle) content.Children.Add(Text(secret ? "Hidden achievement" : entry.Name ?? "Achievement",true));
            if (o.ShowDescription && !secret && !string.IsNullOrEmpty(entry.Description)) content.Children.Add(Text(entry.Description,false,AchievementTextRole.Description));
            // Step 25.5: the level (trophy type when it has one, otherwise rarity tier, per Color by) gives the color and the badge.
            var level = o.LevelOf(entry.Rarity,entry.TrophyType); var hasLevel = level != AchievementLevel.UnknownRarity;
            var levelColor = o.LevelStyle(level).Color; var rarity = o.RarityText(entry.Rarity,entry.Points,entry.TrophyType);
            TextBlock line = null;
            if (rarity.Length > 0) {
                line = Text(rarity,false,AchievementTextRole.Rarity);
                var style = o.TextStyles[AchievementTextRole.Rarity.ToString()];
                if (o.ColorByRarity && hasLevel && (style.UseDefaults || !style.UseCustomColor)) line.Foreground = Brush(levelColor);
            }
            if (o.ShowLevelBadge) {
                var levelRow = new DockPanel { Name = "LevelRow", LastChildFill = true, Margin = new Thickness(0,2,0,0) };
                // The rarity badge (every achievement) and the trophy badge (when it has a trophy type), like Playnite Achievements.
                foreach (var badgeLevel in o.BadgeLevels(entry.Rarity,entry.TrophyType)) {
                    var badge = new Image { Name = "LevelBadge", Source = Controls.AchievementBadges.For(badgeLevel,o.LevelStyle(badgeLevel)), Width = o.BadgeSize, Height = o.BadgeSize,
                        Margin = new Thickness(0,0,5,0), VerticalAlignment = VerticalAlignment.Center, ToolTip = o.LevelName(badgeLevel) };
                    DockPanel.SetDock(badge,Dock.Left); levelRow.Children.Add(badge);
                }
                if (line != null) { line.VerticalAlignment = VerticalAlignment.Center; levelRow.Children.Add(line); }
                content.Children.Add(levelRow);
            } else if (line != null) content.Children.Add(line);
            if (o.ShowCounts) content.Children.Add(Text(gameName,false,AchievementTextRole.GameName));
            if (o.ShowUnlockState) {
                var state = Text(entry.Unlocked != 0 ? "Unlocked" : "Locked",false,AchievementTextRole.UnlockState);
                if (o.TextStyles[AchievementTextRole.UnlockState.ToString()].UseDefaults || !o.TextStyles[AchievementTextRole.UnlockState.ToString()].UseCustomColor) state.Foreground = Brush(entry.Unlocked != 0 ? o.CompleteColor : o.ProgressColor); content.Children.Add(state);
            }
            if (o.ShowUnlockDate && entry.Unlocked != 0 && entry.UnlockedOn.HasValue) content.Children.Add(Text(entry.UnlockedOn.Value.ToLocalTime().ToString("g", Utils.DisplayCulture.Current),false,AchievementTextRole.UnlockDate));
            // Step 25.5: progress inside a locked achievement (for example 37/100), with the widget's progress look.
            if (o.ShowAchievementProgress && entry.Unlocked == 0 && entry.ProgressShare.HasValue) {
                int done = entry.ProgressNum ?? 0, goal = entry.ProgressDenom ?? 0; var look = o.ProgressLook;
                var graphic = Controls.ProgressGraphic.BuildPanel(new Controls.ProgressGraphic.Request {
                    Look = look, Value = done, Total = goal, Complete = false, Units = goal, UnitsDone = done, Resources = this, IconSize = Math.Max(12,o.DetailSize),
                    Text = done + "/" + goal, Tooltip = done + " of " + goal, MakeLabel = t => Text(t,false,AchievementTextRole.Counts) });
                ((FrameworkElement)graphic).Name = "AchievementProgressGraphic"; ((FrameworkElement)graphic).Margin = new Thickness(0,4,0,0);
                content.Children.Add(graphic);
            }
            row.Children.Add(content);
            var background = Brush(o.CardColor); background.Opacity = o.BackgroundOpacity;
            var border = new Border { Child = row, Background = background, Padding = new Thickness(o.Padding), Margin = new Thickness(o.Spacing/2),
                BorderBrush = Brush(o.RarityBorders && hasLevel ? levelColor : o.BorderColor), BorderThickness = new Thickness(o.RarityBorders && hasLevel ? Math.Max(1,o.BorderWidth) : o.BorderWidth), CornerRadius = new CornerRadius(o.CornerRadius) };
            if (o.Layout == AchievementCardLayout.Cards && o.ColumnsPerRow <= 0) border.Width = o.CardWidth;
            return border;
        }
        private Border Card(Playnite.SDK.Models.Game game,ShelfAchievementProgress data)
        {
            var o = Settings;
            var percent = 100.0 * data.Unlocked/data.Total;
            var goal = widgetId == "AchievementGoals" ? o.Goals.FirstOrDefault(item => item.GameId == game.Id) : null;
            var target = goal?.TargetPercent ?? o.TargetPercent;
            var reached = percent >= (widgetId == "AchievementGoals" ? target : 100);
            var accent = Brush(reached ? o.CompleteColor : o.ProgressColor);
            var body = new StackPanel();
            var header = new DockPanel();
            if (o.ShowArtwork) {
                var image = new Image { Width = o.ArtworkSize, Height = o.ArtworkSize, Stretch = Stretch.Uniform,
                    Margin = new Thickness(0,0,10,4), IsHitTestVisible = false };
                try {
                    var path = LandingPageExtension.Instance.PlayniteApi.Database.GetFullFilePath(game.CoverImage);
                    if (!string.IsNullOrEmpty(path)) {
                        var key = path + "|" + (int)o.ArtworkSize;
                        if (!images.TryGetValue(key,out var source)) {
                            var bitmap = new System.Windows.Media.Imaging.BitmapImage(); bitmap.BeginInit(); bitmap.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                            bitmap.DecodePixelWidth = (int)o.ArtworkSize*2; bitmap.UriSource = new Uri(path); bitmap.EndInit(); bitmap.Freeze();
                            if (images.Count >= 256) images.Clear(); images[key] = source = bitmap;
                        }
                        image.Source = source;
                    }
                } catch { }
                DockPanel.SetDock(image,Dock.Left); header.Children.Add(image);
            }
            var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            if (o.ShowTitle) text.Children.Add(Text(game.Name,true));
            var parts = new List<Tuple<string,AchievementTextRole>>();
            if (o.ShowCounts) parts.Add(Tuple.Create(data.Unlocked + " / " + data.Total,AchievementTextRole.Counts));
            if (o.ShowPercent) parts.Add(Tuple.Create(percent.ToString("0.#",CultureInfo.CurrentCulture) + "%",AchievementTextRole.Percentage));
            if (o.ShowRemaining) parts.Add(Tuple.Create((data.Total-data.Unlocked) + " remaining",AchievementTextRole.Remaining));
            if (parts.Count > 0) {
                var line = Text("",false);
                foreach (var part in parts) {
                    if (line.Inlines.Count > 0) line.Inlines.Add(new System.Windows.Documents.Run("  |  "));
                    var style = Text(part.Item1,false,part.Item2);
                    line.Inlines.Add(new System.Windows.Documents.Run(part.Item1) { FontSize = style.FontSize, FontWeight = style.FontWeight, FontStyle = style.FontStyle, Foreground = style.Foreground });
                }
                text.Children.Add(line);
            }
            if (widgetId == "AchievementGoals") text.Children.Add(Text("Target: " + target.ToString("0.#") + "%" + (reached ? " - reached" : ""),false,AchievementTextRole.Goal));
            header.Children.Add(text); body.Children.Add(header);
            // Step 25.4: the shared progress graphic (every shelf style, fill, animation, color, text and trophy option).
            if (o.ShowProgressGraphic) {
                var look = o.ProgressLook; int unlocked = data.Unlocked, total = data.Total;
                var graphic = Controls.ProgressGraphic.BuildPanel(new Controls.ProgressGraphic.Request {
                    Look = look, Value = unlocked, Total = total, Complete = reached, Units = total, UnitsDone = unlocked, Resources = this, IconSize = Math.Max(12,o.DetailSize), SideLayout = Controls.ProgressGraphic.IsSide(look.AchievementBarPosition),
                    Text = Controls.ProgressGraphic.Text(look,reached,AchievementWidgetSettings.DefaultCardTemplate,t => Models.ShelveProperties.FormatAchievementText(t,unlocked,total)),
                    Tooltip = Models.ShelveProperties.FormatAchievementText(Models.ShelveProperties.DefaultAchievementTemplate,unlocked,total),
                    MakeLabel = t => Text(t,false,AchievementTextRole.Percentage) });
                ((FrameworkElement)graphic).Margin = new Thickness(0,6,0,0);
                if (Controls.ProgressGraphic.Shows(look,unlocked,total)) {
                    if (Controls.ProgressGraphic.IsSide(look.AchievementBarPosition)) body = SideLayout(body,(Panel)graphic,look);
                    else body.Children.Add(graphic);
                }
            }
            var background = Brush(o.CardColor); background.Opacity = o.BackgroundOpacity;
            var card = new Border { Child = body, Padding = new Thickness(o.Padding), Margin = new Thickness(o.Spacing/2),
                CornerRadius = new CornerRadius(o.CornerRadius), BorderThickness = new Thickness(o.BorderWidth),
                BorderBrush = Brush(o.BorderColor), Background = background, ToolTip = game.Name };
            if (o.Layout == AchievementCardLayout.Cards && o.ColumnsPerRow <= 0) card.Width = o.CardWidth;
            if (o.ClickAction != AchievementClickAction.None) card.Cursor = System.Windows.Input.Cursors.Hand;
            card.MouseLeftButtonUp += (s,e) => {
                var ancestor = (DependencyObject)this;
                while (ancestor != null) { if ((ancestor as FrameworkElement)?.DataContext is ViewModels.Layout.GridNodeViewModel node && node.EditModeEnabled) return; ancestor = VisualTreeHelper.GetParent(ancestor); }
                var api = LandingPageExtension.Instance.PlayniteApi;
                if (Settings.ClickAction == AchievementClickAction.SelectGame) api.MainView.SelectGame(game.Id);
                else if (Settings.ClickAction == AchievementClickAction.StartGame) Utils.GameLaunchCoordinator.StartFromStartPage(game,"Achievements");
            };
            return card;
        }
        // Step 25.5: Bar position "Left side" / "Right side" moves the whole progress graphic (bar, ring, gauge, stars, trophy and text)
        // to that side of the card, next to the game info. With "Vertical bar" the bars run along the card's full height at the outer
        // edge. The side area has its own gap to the game info, width (0 = automatic), arrangement (wrap, one row or stacked) and
        // vertical position.
        internal static StackPanel SideLayout(StackPanel info,Panel graphic,Models.IProgressLook look)
        {
            var side = look as Models.ProgressLook;
            var gap = 10 + look.AchievementGap; var width = side?.SideWidth ?? 0;
            var arrangement = side?.SideArrangement ?? Models.ProgressSideArrangement.Automatic;
            var alignment = side?.SideAlignment == Models.ProgressSideAlignment.Top ? VerticalAlignment.Top : side?.SideAlignment == Models.ProgressSideAlignment.Bottom ? VerticalAlignment.Bottom : VerticalAlignment.Center;
            var left = look.AchievementBarPosition == Models.ShelfAchievementBarPosition.LeftSide;
            var parts = graphic.Children.OfType<FrameworkElement>().ToList(); graphic.Children.Clear();
            var line = parts.FirstOrDefault(part => part.Name == "ProgressLine") as Panel;
            var bars = parts.Where(part => part != line).ToList();
            var area = new DockPanel { Name = "ProgressSide", LastChildFill = false, Margin = left ? new Thickness(0,0,gap,0) : new Thickness(gap,0,0,0) };
            if (width > 0) area.Width = width;
            if (look.AchievementBarVertical) {
                foreach (var bar in bars) {
                    bar.LayoutTransform = new RotateTransform(-90); bar.Margin = new Thickness(2);
                    var holder = new Border { Name = "VerticalProgressBar", Child = bar, MinHeight = 40, VerticalAlignment = VerticalAlignment.Stretch,
                        Margin = left ? new Thickness(0,0,look.AchievementBarGap,0) : new Thickness(look.AchievementBarGap,0,0,0) };
                    DockPanel.SetDock(holder,left ? Dock.Left : Dock.Right); area.Children.Add(holder);
                }
                bars.Clear();
            }
            var items = line?.Children.OfType<FrameworkElement>().ToList() ?? new List<FrameworkElement>();
            Panel column;
            if (arrangement == Models.ProgressSideArrangement.Row) {
                // Trophy, ring and text side by side; a horizontal bar fills the rest of the row.
                var row = new DockPanel { Name = "ProgressColumn", LastChildFill = bars.Count > 0, VerticalAlignment = alignment };
                if (line != null) line.Children.Clear();
                foreach (var item in items) { item.VerticalAlignment = VerticalAlignment.Center; item.Margin = new Thickness(0,0,6,0); DockPanel.SetDock(item,Dock.Left); row.Children.Add(item); }
                foreach (var bar in bars) { bar.VerticalAlignment = VerticalAlignment.Center; row.Children.Add(bar); }
                if (bars.Count > 0 && width <= 0 && look.AchievementBarWidth <= 0) row.MinWidth = 200;
                column = row;
            } else {
                var stack = new StackPanel { Name = "ProgressColumn", VerticalAlignment = alignment };
                if (arrangement == Models.ProgressSideArrangement.Stacked) {
                    // One part per line, centered.
                    if (line != null) line.Children.Clear();
                    foreach (var item in items) { item.HorizontalAlignment = HorizontalAlignment.Center; item.Margin = new Thickness(0,2,0,2); stack.Children.Add(item); }
                } else if (line != null && line.Children.Count > 0) { line.Margin = new Thickness(2,0,2,0); stack.Children.Add(line); }
                foreach (var bar in bars) stack.Children.Add(bar);
                if (bars.Count > 0 && width <= 0 && look.AchievementBarWidth <= 0) stack.Width = 120;
                column = stack;
            }
            if (column.Children.Count > 0) {
                // A fixed-width area gives the parts the room beside the vertical bar; otherwise they take what they need.
                if (width > 0) area.LastChildFill = true; else DockPanel.SetDock(column,left ? Dock.Left : Dock.Right);
                area.Children.Add(column);
            }
            var body = new DockPanel { LastChildFill = true };
            DockPanel.SetDock(area,left ? Dock.Left : Dock.Right); body.Children.Add(area); body.Children.Add(info);
            var result = new StackPanel(); result.Children.Add(body); return result;
        }
        private TextBlock Text(string value,bool title,AchievementTextRole? role = null)
        {
            var o = Settings;
            var block = new TextBlock { Text = value, FontSize = title ? o.TitleSize : o.DetailSize, TextWrapping = TextWrapping.Wrap,
                TextAlignment = o.Alignment, FontWeight = (title ? o.Bold : o.DetailBold) ? FontWeights.Bold : FontWeights.Normal, FontStyle = (title ? o.Italic : o.DetailItalic) ? FontStyles.Italic : FontStyles.Normal };
            if (o.CustomTextColors) block.Foreground = Brush(title ? o.TitleColor : o.DetailColor);
            else block.SetResourceReference(TextBlock.ForegroundProperty,"TextBrush");
            if (role.HasValue && o.TextStyles.TryGetValue(role.Value.ToString(),out var custom) && !custom.UseDefaults) {
                block.FontSize = custom.Size; block.FontWeight = custom.FontWeight; block.FontStyle = custom.FontStyle;
                if (custom.UseCustomColor) block.Foreground = Brush(custom.Color);
            }
            return block;
        }
        private static SolidColorBrush Brush(string value) => new SolidColorBrush((Color)ColorConverter.ConvertFromString(value));
        public Task InitializeAsync() => Task.CompletedTask;
        public Task OnViewShownAsync() { if (closed) return Task.CompletedTask; visible = true; Observe(); StartTimer(); Render(); return Refresh(); }
        public Task OnViewHiddenAsync() { visible = false; listRequest++; timer.Stop(); editTimer.Stop(); Unobserve(); return Task.CompletedTask; }
        public Task OnDayChangedAsync(DateTime time) => Refresh();
        public void OnViewClosed() { closed = true; visible = false; listRequest++; timer.Stop(); editTimer.Stop(); Unobserve(); images.Clear(); }
    }
}

