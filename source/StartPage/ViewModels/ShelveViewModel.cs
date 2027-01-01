using LandingPage.Models;
using Playnite.SDK;
using Playnite.SDK.Models;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;

namespace LandingPage.ViewModels
{
    public class ShelveViewModel : BusyObservableObject, IStartPageViewModel
    {
        protected IPlayniteAPI playniteAPI;

        protected static Random random = new Random();

        private ShelveProperties observedProperties;
        private ShelveProperties shelveProperties = ShelveProperties.RecentlyPlayed;
        public ShelveProperties ShelveProperties { get => shelveProperties; set => SetValue(ref shelveProperties, value); }

        // Step 26.3: what the shelf shows: its properties, or a changed copy of them while the page layout has other options for it.
        // Everything that edits or saves the shelf uses ShelveProperties.
        private WidgetOverride layoutLook;
        private int layoutLookVersion;
        private ShelveProperties look;
        private double listWidth;
        public ShelveProperties Look => look ?? ShelveProperties;
        internal void UseLayoutLook(WidgetOverride change)
        {
            if (change?.ChangesContent != true) change = null;
            if (ReferenceEquals(change, layoutLook) && (change?.Version ?? 0) == layoutLookVersion) return;
            layoutLook = change; layoutLookVersion = change?.Version ?? 0;
            RefreshLook();
        }
        private void RefreshLook()
        {
            look = layoutLook == null || ShelveProperties == null ? null : layoutLook.Apply(ShelveProperties, listWidth);
            OnPropertyChanged(nameof(Look)); OnPropertyChanged(nameof(CoverWidth));
        }
        // The width of the list, for a fixed number of columns.
        internal void SetListWidth(double width)
        {
            if (width <= 0 || width == listWidth) return;
            listWidth = width;
            if (look != null) layoutLook.FitColumns(look, width);
        }

        private LandingPage.Settings.ShelvesSettings shelveSettings = new LandingPage.Settings.ShelvesSettings();
        public LandingPage.Settings.ShelvesSettings ShelveSettings { get => shelveSettings; 
            set
            {
                if (ReferenceEquals(shelveSettings, value)) return;
                if (shelveSettings != null) shelveSettings.PropertyChanged -= ShelveSettings_PropertyChanged;
                SetValue(ref shelveSettings, value);
                if (shelveSettings != null) shelveSettings.PropertyChanged += ShelveSettings_PropertyChanged;
            }
        }

        // Step 25.12: this shelf's own popup settings (a copy of the widget's when turned on) or the widget's.
        public bool HasOwnPopup
        {
            get => ShelveProperties?.PopupOverride != null;
            set
            {
                if (ShelveProperties == null || value == HasOwnPopup) return;
                ShelveProperties.PopupOverride = value ? (ShelveSettings?.Popup?.Copy() ?? new LandingPage.Settings.ShelfPopupSettings()) : null;
                OnPropertyChanged(); OnPropertyChanged(nameof(EffectivePopup));
            }
        }
        // Step 25.12 (owner request: one switch, first on the Popup tab): whether this shelf shows the popup. It is on when the
        // widget's popup is on and the shelf's own switch is on. Turning it on while the widget's switch is off turns that on and
        // keeps the widget's other shelves as they were (off).
        public bool ShowPopup
        {
            get => ShelveSettings?.ShowDetails != false && ShelveProperties?.HoverShowDetails == true;
            set
            {
                if (ShelveProperties == null || value == ShowPopup) return;
                if (value && ShelveSettings != null && !ShelveSettings.ShowDetails)
                {
                    foreach (var other in ShelveSettings.ShelveProperties.Where(item => item != null && !ReferenceEquals(item, ShelveProperties))) other.HoverShowDetails = false;
                    ShelveSettings.ShowDetails = true;
                }
                ShelveProperties.HoverShowDetails = value;
                OnPropertyChanged();
            }
        }
        public LandingPage.Settings.ShelfPopupSettings EffectivePopup => ShelveProperties?.PopupOverride ?? ShelveSettings?.Popup;

        private CollectionViewSource collectionViewSource = new CollectionViewSource();
        public CollectionViewSource CollectionViewSource { get => collectionViewSource; set => SetValue(ref collectionViewSource, value); }

        private ObservableCollection<GameModel> games = new ObservableCollection<GameModel>();
        public ObservableCollection<GameModel> Games { get => games; set => SetValue(ref games, value); }

        private ShelvesViewModel parentViewModel;
        public ShelvesViewModel ParentViewModel { get => parentViewModel; set => SetValue(ref parentViewModel, value); }

        private ICommand resetFiltersCommand;
        public ICommand ResetFiltersCommand { get => resetFiltersCommand; set => SetValue(ref resetFiltersCommand, value); }

        private ICommand manualUpdateCommand;
        public ICommand ManualUpdateCommand { get => manualUpdateCommand; set => SetValue(ref manualUpdateCommand, value); }

        public ICommand ToggleSortDirectionCommand { get; }

        protected ObservableCollection<ShelveViewModel> viewModels;

        public static readonly Game DummyGame = new Game() { CoverImage = LandingPageExtension.Instance.PlaceholderCoverPath, Name = "" };

        // Step 25.19: only the shelf editor uses this model (Most Played): it never looks for games. A filter list edited in
        // place reports a change, so whoever shows the games can read them again.
        internal bool EditorOnly { get; set; }

        // Cover width used by this shelf: its own width when set, otherwise the widget's maximum cover width.
        public double CoverWidth => Look?.UseCustomCoverWidth == true ? Look.CoverWidth : (ShelveSettings?.MaxCoverWidth ?? 140);

        // Step 25.2 second pass: true once a query found no game (the shelf then shows only the placeholder).
        private bool hasResult;
        public bool IsEmpty => hasResult && !isLoadingGames && Games.All(model => ReferenceEquals(model.Game, DummyGame));

        // Step 25.2 second pass: large shelves (for example "Show all matching games" on a big library) are filled in
        // steps with a progress bar instead of blocking Playnite, and the view switches to a virtualizing panel for them.
        internal const int LargeShelfThreshold = 80;
        internal const int LoadBatchSize = 40;
        private int applyGeneration;
        private bool isLargeShelf;
        public bool IsLargeShelf { get => isLargeShelf; private set => SetValue(ref isLargeShelf, value); }
        private bool isLoadingGames;
        public bool IsLoadingGames { get => isLoadingGames; private set { SetValue(ref isLoadingGames, value); OnPropertyChanged(nameof(ShowLoading)); } }
        private bool loadingIndeterminate;
        public bool LoadingIndeterminate { get => loadingIndeterminate; private set { SetValue(ref loadingIndeterminate, value); OnPropertyChanged(nameof(ShowLoading)); } }
        private double loadingProgress;
        public double LoadingProgress { get => loadingProgress; private set => SetValue(ref loadingProgress, value); }
        private string loadingText = string.Empty;
        public string LoadingText { get => loadingText; private set => SetValue(ref loadingText, value); }
        public bool ShowLoading => isLoadingGames || loadingIndeterminate;
        public int GameCount => Games.Count(model => !ReferenceEquals(model.Game, DummyGame));
        // Shelf name as shown beside the shelf, with the number of games when that option is on.
        public string ShelfTitle => ShelveProperties == null ? string.Empty
            : ShelveProperties.ShowGameCount && hasResult ? $"{ShelveProperties.Name} ({GameCount})" : ShelveProperties.Name;
        private void NotifyResult() { OnPropertyChanged(nameof(IsEmpty)); OnPropertyChanged(nameof(GameCount)); OnPropertyChanged(nameof(ShelfTitle)); }

        public ICommand SetSortOrderCommand { get; }

        public ShelveViewModel(ShelveProperties shelveProperties, LandingPage.Settings.ShelvesSettings shelveSettings, IPlayniteAPI playniteAPI, ObservableCollection<ShelveViewModel> viewModels, ObservableCollection<GameModel> customSource = null)
        {
            this.viewModels = viewModels;
            if (customSource != null)
            {
                games = customSource;
            } else
            {
                collectionViewSource.SortDescriptions.Add(new System.ComponentModel.SortDescription());
                UpdateOrder(shelveProperties, collectionViewSource);
                UpdateSorting(shelveProperties, collectionViewSource);
                UpdateGrouping(shelveProperties, collectionViewSource);
                collectionViewSource.IsLiveSortingRequested = true;
                collectionViewSource.IsLiveGroupingRequested = true;
            }

            collectionViewSource.Source = Games;
            this.playniteAPI = playniteAPI;
            this.shelveProperties = shelveProperties;
            this.shelveSettings = shelveSettings;
            // UpdateGames(shelveProperties);
            observedProperties = this.shelveProperties;
            RememberSelectionValues(observedProperties);
            observedProperties.PropertyChanged += ShelveProperties_PropertyChangedAsync;
            PropertyChanged += ShelveViewModel_PropertyChangedAsync;
            if (shelveSettings != null) shelveSettings.PropertyChanged += ShelveSettings_PropertyChanged;
            SetSortOrderCommand = new RelayCommand<object>(value => { if (ShelveProperties != null && value is Order order) ShelveProperties.Order = order; });

            resetFiltersCommand = new RelayCommand(async () =>
            {
                ShelveProperties.PropertyChanged -= ShelveProperties_PropertyChangedAsync;
                try { ShelveProperties.ResetAdvancedFilters(); }
                finally { ShelveProperties.PropertyChanged += ShelveProperties_PropertyChangedAsync; }
                RememberSelectionValues(ShelveProperties);
                ShelveProperties.Categories.Clear();
                ShelveProperties.Tags.Clear();
                ShelveProperties.Genres.Clear();
                ShelveProperties.Platforms.Clear();
                ShelveProperties.Sources.Clear();
                ShelveProperties.Features.Clear();
                ShelveProperties.CompletionStatus.Clear();
                OnPropertyChanged(nameof(ExcludedCategories));
                OnPropertyChanged(nameof(ExcludedTags));
                OnPropertyChanged(nameof(ExcludedGenres));
                OnPropertyChanged(nameof(ExcludedPlatforms));
                OnPropertyChanged(nameof(ExcludedSources));
                OnPropertyChanged(nameof(ExcludedFeatures));
                OnPropertyChanged(nameof(ExcludedCompletionStatus));
                OnPropertyChanged(nameof(Categories));
                OnPropertyChanged(nameof(Tags));
                OnPropertyChanged(nameof(Genres));
                OnPropertyChanged(nameof(Platforms));
                OnPropertyChanged(nameof(Sources));
                OnPropertyChanged(nameof(Features));
                OnPropertyChanged(nameof(CompletionStatus));
                if (EditorOnly) UpdateGames(ShelveProperties, true);
                await UpdateGamesAsync(ShelveProperties, true);
            });
            // FillWithPlaceholders(shelveProperties);
            manualUpdateCommand = new RelayCommand(async () =>
            {
                await UpdateGamesAsync(ShelveProperties, true);
                // An explicit refresh also repairs the view when the game IDs did not change.
                CollectionViewSource.View.Refresh();
            });

            ToggleSortDirectionCommand = new RelayCommand(() =>
            {
                if (ShelveProperties.Order == Order.Ascending)
                {
                    ShelveProperties.Order = Order.Descending;
                }
                else
                {
                    ShelveProperties.Order = Order.Ascending;
                }
            }, () => ShelveProperties != null);
        }

        // Which games this shelf shows, in words (shelf editor).
        public string RangeText
        {
            get
            {
                if (ShelveProperties == null) return string.Empty;
                var skipped = ShelveProperties.SkippedGames; var count = ShelveProperties.NumberOfGames;
                if (ShelveSettings?.SkipGamesInPreviousShelves == true)
                    return "Skipping has no effect now: this widget already leaves out the games of the shelves above (\"Skip games already shown in earlier shelves\").";
                if (ShelveProperties.UnlimitedGames) return skipped == 0 ? "Shows every matching game." : $"Shows every matching game from number {skipped + 1} on.";
                return count == 0 ? "Shows no games." : $"Shows games {skipped + 1} to {skipped + count}. To go on with the next {count}, use Continue in a new shelf above.";
            }
        }

        private void ShelveSettings_PropertyChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(LandingPage.Settings.ShelvesSettings.SkipGamesInPreviousShelves)) OnPropertyChanged(nameof(RangeText));
            if (e.PropertyName == nameof(LandingPage.Settings.ShelvesSettings.MaxCoverWidth)) OnPropertyChanged(nameof(CoverWidth));
        }

        private ToggleFilter GetNoneToggleFilter(HashSet<Guid> source)
        {
            return new ToggleFilter(Guid.Empty, ResourceProvider.GetString("LOCNone"), source, this, source?.Contains(Guid.Empty) ?? false);
        }

        private async void ShelveViewModel_PropertyChangedAsync(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ShelveProperties))
            {
                RefreshLook();
                if (observedProperties != null) observedProperties.PropertyChanged -= ShelveProperties_PropertyChangedAsync;
                observedProperties = ShelveProperties;
                RememberSelectionValues(observedProperties);
                observedProperties.PropertyChanged += ShelveProperties_PropertyChangedAsync;
                UpdateOrder(ShelveProperties, CollectionViewSource);
                UpdateSorting(ShelveProperties, CollectionViewSource);
                UpdateGrouping(ShelveProperties, CollectionViewSource);
                await RefreshGamesAsync(ShelveProperties);
            }
        }

        // For event handlers: a failed refresh is logged and never reaches Playnite's dispatcher.
        private async Task RefreshGamesAsync(ShelveProperties properties)
        {
            try { await UpdateGamesAsync(properties, true); }
            catch (Exception ex) { LandingPageExtension.logger?.Error(ex, "Refreshing a shelf failed."); }
        }

        private async void ShelveProperties_PropertyChangedAsync(object sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (sender is ShelveProperties shelveProperties)
            {
                var cvs = CollectionViewSource;
                if (look != null) RefreshLook();
                if (e.PropertyName == nameof(ShelveProperties.SkippedGames) || e.PropertyName == nameof(ShelveProperties.NumberOfGames) || e.PropertyName == nameof(ShelveProperties.UnlimitedGames)) OnPropertyChanged(nameof(RangeText));
                if (ShelveProperties.AffectsGameSelection(e.PropertyName) && SelectionValueChanged(shelveProperties, e.PropertyName))
                {
                    await RefreshGamesAsync(shelveProperties);
                }
                if (e.PropertyName == nameof(ShelveProperties.Order))
                {
                    UpdateOrder(shelveProperties, cvs);
                    UpdateGrouping(shelveProperties, cvs);
                    LandingPageExtension.Instance.NotifyPreviewFallbackChanged();
                }
                if (e.PropertyName == nameof(ShelveProperties.UseCustomCoverWidth) || e.PropertyName == nameof(ShelveProperties.CoverWidth))
                    OnPropertyChanged(nameof(CoverWidth));
                if (e.PropertyName == nameof(ShelveProperties.HoverShowDetails)) OnPropertyChanged(nameof(ShowPopup));
                if (e.PropertyName == nameof(ShelveProperties.Name) || e.PropertyName == nameof(ShelveProperties.ShowGameCount))
                    OnPropertyChanged(nameof(ShelfTitle));
                if (e.PropertyName == nameof(ShelveProperties.SortBy) || e.PropertyName == nameof(ShelveProperties.UseSecondarySort)
                    || e.PropertyName == nameof(ShelveProperties.ThenBy) || e.PropertyName == nameof(ShelveProperties.ThenOrder))
                {
                    UpdateSorting(shelveProperties, cvs);
                    LandingPageExtension.Instance.NotifyPreviewFallbackChanged();
                }
                if (e.PropertyName == nameof(ShelveProperties.GroupBy))
                {
                    UpdateGrouping(shelveProperties, cvs);
                    LandingPageExtension.Instance.NotifyPreviewFallbackChanged();
                }
            }
        }

        // Playnite's ObservableObject reports every write, also of an unchanged value (an editor opening writes its
        // number boxes back). Simple values are remembered so that only a real change queries the library again;
        // lists (filters edited in place) always count as changed.
        private readonly Dictionary<string, object> selectionValues = new Dictionary<string, object>();
        private ShelveProperties selectionValuesOf;
        private bool SelectionValueChanged(ShelveProperties shelf, string propertyName)
        {
            if (!ReferenceEquals(selectionValuesOf, shelf)) { selectionValues.Clear(); selectionValuesOf = shelf; }
            var property = typeof(ShelveProperties).GetProperty(propertyName);
            if (property == null || property.GetIndexParameters().Length > 0) return true;
            object value;
            try { value = property.GetValue(shelf); } catch (Exception) { return true; }
            if (!(value is ValueType || value is string)) return true;
            var known = selectionValues.TryGetValue(propertyName, out var previous);
            selectionValues[propertyName] = value;
            if (known) return !Equals(previous, value);
            // First report of this property: compare with the value it had when the shelf was observed.
            return !(initialSelectionValues != null && ReferenceEquals(initialSelectionValuesOf, shelf)
                && initialSelectionValues.TryGetValue(propertyName, out var initial) && Equals(initial, value));
        }
        private Dictionary<string, object> initialSelectionValues;
        private ShelveProperties initialSelectionValuesOf;
        private void RememberSelectionValues(ShelveProperties shelf)
        {
            initialSelectionValuesOf = shelf; initialSelectionValues = new Dictionary<string, object>();
            selectionValues.Clear(); selectionValuesOf = shelf;
            if (shelf == null) return;
            foreach (var property in typeof(ShelveProperties).GetProperties())
            {
                if (!property.CanRead || property.GetIndexParameters().Length > 0 || !ShelveProperties.AffectsGameSelection(property.Name)) continue;
                try { var value = property.GetValue(shelf); if (value is ValueType || value is string) initialSelectionValues[property.Name] = value; }
                catch (Exception) { }
            }
        }

        public class ToggleFilter : ObservableObject
        {
            public ToggleFilter(Guid id, string name, HashSet<Guid> source, ShelveViewModel viewModel, bool isChecked = false)
            {
                ViewModel = viewModel;
                Source = source;
                this.id = id;
                this.name = name;
                this.isChecked = isChecked;
            }

            private Guid id;
            public Guid Id { get => id; set => SetValue(ref id, value); }
            private string name;
            public string Name { get => name; set => SetValue(ref name, value); }
            private bool isChecked;
            public bool IsChecked { get => isChecked;
                set
                {
                    var oldValue = isChecked;
                    SetValue(ref isChecked, value);
                    if (value)
                    {
                        Source.Add(id);
                    } else
                    {
                        Source.Remove(id);
                    }
                    if (oldValue != isChecked)
                    {
                        ViewModel.UpdateGames(ViewModel.ShelveProperties, true);
                    }
                }
            }

            public HashSet<Guid> Source { get; private set; }
            public ShelveViewModel ViewModel { get; private set; }
        }

        public IEnumerable<ToggleFilter> Categories => new List<ToggleFilter>() { GetNoneToggleFilter(shelveProperties.Categories) }.Concat(playniteAPI.Database.Categories
                .Select(item => new ToggleFilter(item.Id, item.Name, shelveProperties.Categories, this, shelveProperties.Categories?.Contains(item.Id) ?? false)).OrderByDescending(f => f.IsChecked).ThenBy(f => f.Name));

        public IEnumerable<ToggleFilter> Tags => new List<ToggleFilter>() { GetNoneToggleFilter(shelveProperties.Tags) }.Concat(playniteAPI.Database.Tags
                .Select(item => new ToggleFilter(item.Id, item.Name, shelveProperties.Tags, this, shelveProperties.Tags?.Contains(item.Id) ?? false)).OrderByDescending(f => f.IsChecked).ThenBy(f => f.Name));

        public IEnumerable<ToggleFilter> CompletionStatus => new List<ToggleFilter>() { GetNoneToggleFilter(shelveProperties.CompletionStatus) }.Concat(playniteAPI.Database.CompletionStatuses
                .Select(item => new ToggleFilter(item.Id, item.Name, shelveProperties.CompletionStatus, this, shelveProperties.CompletionStatus?.Contains(item.Id) ?? false)).OrderByDescending(f => f.IsChecked).ThenBy(f => f.Name));

        public IEnumerable<ToggleFilter> Features => new List<ToggleFilter>() { GetNoneToggleFilter(shelveProperties.Features) }.Concat(playniteAPI.Database.Features
                .Select(item => new ToggleFilter(item.Id, item.Name, shelveProperties.Features, this, shelveProperties.Features?.Contains(item.Id) ?? false)).OrderByDescending(f => f.IsChecked).ThenBy(f => f.Name));

        public IEnumerable<ToggleFilter> Platforms => new List<ToggleFilter>() { GetNoneToggleFilter(shelveProperties.Platforms) }.Concat(playniteAPI.Database.Platforms
                .Select(item => new ToggleFilter(item.Id, item.Name, shelveProperties.Platforms, this, shelveProperties.Platforms?.Contains(item.Id) ?? false)).OrderByDescending(f => f.IsChecked).ThenBy(f => f.Name));

        public IEnumerable<ToggleFilter> Sources => new List<ToggleFilter>() { GetNoneToggleFilter(shelveProperties.Sources) }.Concat(playniteAPI.Database.Sources
                .Select(item => new ToggleFilter(item.Id, item.Name, shelveProperties.Sources, this, shelveProperties.Sources?.Contains(item.Id) ?? false)).OrderByDescending(f => f.IsChecked).ThenBy(f => f.Name));

        public IEnumerable<ToggleFilter> Genres => new List<ToggleFilter>() { GetNoneToggleFilter(shelveProperties.Genres) }.Concat(playniteAPI.Database.Genres
                .Select(item => new ToggleFilter(item.Id, item.Name, shelveProperties.Genres, this, shelveProperties.Genres?.Contains(item.Id) ?? false)).OrderByDescending(f => f.IsChecked).ThenBy(f => f.Name));

        public IEnumerable<ToggleFilter> ExcludedCategories => new List<ToggleFilter>() { GetNoneToggleFilter(shelveProperties.ExcludedCategories) }.Concat(playniteAPI.Database.Categories
            .Select(item => new ToggleFilter(item.Id, item.Name, shelveProperties.ExcludedCategories, this, shelveProperties.ExcludedCategories.Contains(item.Id))).OrderByDescending(f => f.IsChecked).ThenBy(f => f.Name));

        public IEnumerable<ToggleFilter> ExcludedTags => new List<ToggleFilter>() { GetNoneToggleFilter(shelveProperties.ExcludedTags) }.Concat(playniteAPI.Database.Tags
            .Select(item => new ToggleFilter(item.Id, item.Name, shelveProperties.ExcludedTags, this, shelveProperties.ExcludedTags.Contains(item.Id))).OrderByDescending(f => f.IsChecked).ThenBy(f => f.Name));

        public IEnumerable<ToggleFilter> ExcludedGenres => new List<ToggleFilter>() { GetNoneToggleFilter(shelveProperties.ExcludedGenres) }.Concat(playniteAPI.Database.Genres
            .Select(item => new ToggleFilter(item.Id, item.Name, shelveProperties.ExcludedGenres, this, shelveProperties.ExcludedGenres.Contains(item.Id))).OrderByDescending(f => f.IsChecked).ThenBy(f => f.Name));

        public IEnumerable<ToggleFilter> ExcludedPlatforms => new List<ToggleFilter>() { GetNoneToggleFilter(shelveProperties.ExcludedPlatforms) }.Concat(playniteAPI.Database.Platforms
            .Select(item => new ToggleFilter(item.Id, item.Name, shelveProperties.ExcludedPlatforms, this, shelveProperties.ExcludedPlatforms.Contains(item.Id))).OrderByDescending(f => f.IsChecked).ThenBy(f => f.Name));

        public IEnumerable<ToggleFilter> ExcludedSources => new List<ToggleFilter>() { GetNoneToggleFilter(shelveProperties.ExcludedSources) }.Concat(playniteAPI.Database.Sources
            .Select(item => new ToggleFilter(item.Id, item.Name, shelveProperties.ExcludedSources, this, shelveProperties.ExcludedSources.Contains(item.Id))).OrderByDescending(f => f.IsChecked).ThenBy(f => f.Name));

        public IEnumerable<ToggleFilter> ExcludedFeatures => new List<ToggleFilter>() { GetNoneToggleFilter(shelveProperties.ExcludedFeatures) }.Concat(playniteAPI.Database.Features
            .Select(item => new ToggleFilter(item.Id, item.Name, shelveProperties.ExcludedFeatures, this, shelveProperties.ExcludedFeatures.Contains(item.Id))).OrderByDescending(f => f.IsChecked).ThenBy(f => f.Name));

        public IEnumerable<ToggleFilter> ExcludedCompletionStatus => new List<ToggleFilter>() { GetNoneToggleFilter(shelveProperties.ExcludedCompletionStatus) }.Concat(playniteAPI.Database.CompletionStatuses
            .Select(item => new ToggleFilter(item.Id, item.Name, shelveProperties.ExcludedCompletionStatus, this, shelveProperties.ExcludedCompletionStatus.Contains(item.Id))).OrderByDescending(f => f.IsChecked).ThenBy(f => f.Name));

        internal class ScoreGroupComparer : IComparer, IComparer<ScoreGroup>
        {
            public readonly static ScoreGroupComparer Ascending = new ScoreGroupComparer(false);
            public readonly static ScoreGroupComparer Descending = new ScoreGroupComparer(true);

            private ScoreGroupComparer(bool descending)
            {
                multiplier = descending ? -1 : 1;
            }

            private int multiplier = 1;

            public int Compare(object x, object y)
            {
                if (x is CollectionViewGroup xView && y is CollectionViewGroup yView)
                {
                    if (xView.Name is ScoreGroup xGroup && yView.Name is ScoreGroup yGroup)
                    {
                        return Compare(xGroup, yGroup);
                    }
                }
                return 0;
            }

            public int Compare(ScoreGroup x, ScoreGroup y)
            {
                if (x != ScoreGroup.None && y != ScoreGroup.None)
                {
                    var xScore = (int)x + 1;
                    var yScore = (int)y + 1;
                    return multiplier * xScore.CompareTo(yScore);
                }
                if (x == ScoreGroup.None && y != ScoreGroup.None) return 1;
                if (y == ScoreGroup.None && x != ScoreGroup.None) return -1;
                return 0;
            }
        }

        internal class ScoreComparer : IComparer, IComparer<int?>
        {
            public readonly static ScoreComparer Ascending = new ScoreComparer(false);
            public readonly static ScoreComparer Descending = new ScoreComparer(true);

            private ScoreComparer(bool descending)
            {
                multiplier = descending ? -1 : 1;
            }

            private int multiplier = 1;

            public int Compare(object x, object y)
            {
                return Compare((int?)x, (int?)y);
            }

            public int Compare(int? x, int? y)
            {
                if (x is int xScore && y is int yScore)
                {
                    return multiplier * xScore.CompareTo(yScore);
                }
                if (x == null && y != null) return 1;
                if (y == null && x != null) return -1;
                return 0;
            }
        }

        private static void UpdateGrouping(ShelveProperties shelveProperties, CollectionViewSource cvs)
        {
            var groupDescriptions = cvs.GroupDescriptions;
            var groupDescription = groupDescriptions.FirstOrDefault() ?? new PropertyGroupDescription();
            groupDescriptions.Clear();
            var newGroupDescription = new PropertyGroupDescription();
            switch (shelveProperties.GroupBy)
            {
                case GroupingField.None:
                    {
                        break;
                    }
                case GroupingField.LastActivity:
                    {
                        newGroupDescription.PropertyName = "Game.LastActivity.Date";
                        var newSortDescription = new SortDescription { Direction = (ListSortDirection)shelveProperties.Order, PropertyName = "Name" };
                        newGroupDescription.SortDescriptions.Add(newSortDescription);
                        groupDescriptions.Add(newGroupDescription);
                        break;
                    }
                case GroupingField.DateAdded:
                    {
                        newGroupDescription.PropertyName = "Game.Added.Date";
                        var newSortDescription = new SortDescription { Direction = (ListSortDirection)shelveProperties.Order, PropertyName = "Name" };
                        newGroupDescription.SortDescriptions.Add(newSortDescription);
                        groupDescriptions.Add(newGroupDescription);
                        break;
                    }
                case GroupingField.CriticScore:
                    {
                        newGroupDescription.PropertyName = "Game.CriticScoreGroup";
                        //var newSortDescription = new SortDescription { PropertyName = "Name" };
                        //newGroupDescription.SortDescriptions.Add(newSortDescription);
                        newGroupDescription.CustomSort = ScoreGroupComparer.Descending;
                        groupDescriptions.Add(newGroupDescription);
                        break;
                    }
                case GroupingField.UserScore:
                    {
                        newGroupDescription.PropertyName = "Game.UserScoreGroup";
                        //var newSortDescription = new SortDescription { PropertyName = "Name" };
                        //newGroupDescription.SortDescriptions.Add(newSortDescription);
                        newGroupDescription.CustomSort = ScoreGroupComparer.Descending;
                        groupDescriptions.Add(newGroupDescription);
                        break;
                    }
                case GroupingField.CommunityScore:
                    {
                        newGroupDescription.PropertyName = "Game.CommunityScoreGroup";
                        //var newSortDescription = new SortDescription { PropertyName = "Name" };
                        //newGroupDescription.SortDescriptions.Add(newSortDescription);
                        newGroupDescription.CustomSort = ScoreGroupComparer.Descending;
                        groupDescriptions.Add(newGroupDescription);
                        break;
                    }
                case GroupingField.Library:
                    {
                        newGroupDescription.PropertyName = "Source";
                        var newSortDescription = new SortDescription { PropertyName = "Name" };
                        newGroupDescription.SortDescriptions.Add(newSortDescription);
                        groupDescriptions.Add(newGroupDescription);
                        break;
                    }
                case GroupingField.ReleaseYear:
                    {
                        newGroupDescription.PropertyName = "Game.ReleaseDate";
                        newGroupDescription.Converter = GroupLabelConverter.ReleaseYear;
                        newGroupDescription.CustomSort = new GroupNameComparer(shelveProperties.Order);
                        groupDescriptions.Add(newGroupDescription);
                        break;
                    }
                case GroupingField.InstallationStatus:
                    {
                        newGroupDescription.PropertyName = "Game.IsInstalled";
                        newGroupDescription.Converter = GroupLabelConverter.Installed;
                        newGroupDescription.CustomSort = new GroupNameComparer(Order.Ascending);
                        groupDescriptions.Add(newGroupDescription);
                        break;
                    }
                case GroupingField.Favorite:
                    {
                        newGroupDescription.PropertyName = "Game.Favorite";
                        newGroupDescription.Converter = GroupLabelConverter.Favorite;
                        newGroupDescription.CustomSort = new GroupNameComparer(Order.Ascending);
                        groupDescriptions.Add(newGroupDescription);
                        break;
                    }
                case GroupingField.Platform:
                case GroupingField.Genre:
                case GroupingField.Developer:
                case GroupingField.Publisher:
                case GroupingField.Series:
                case GroupingField.ReleaseDecade:
                    {
                        // Step 25.2 second pass: grouped by the first name of the list; games without one come last.
                        var field = shelveProperties.GroupBy;
                        newGroupDescription.PropertyName = field == GroupingField.Platform ? "PlatformName" : field == GroupingField.Genre ? "GenreName"
                            : field == GroupingField.Developer ? "DeveloperName" : field == GroupingField.Publisher ? "PublisherName"
                            : field == GroupingField.Series ? "SeriesName" : "ReleaseDecade";
                        newGroupDescription.Converter = GroupLabelConverter.Named;
                        newGroupDescription.CustomSort = new GroupNameComparer(field == GroupingField.ReleaseDecade ? shelveProperties.Order : Order.Ascending);
                        groupDescriptions.Add(newGroupDescription);
                        break;
                    }
                case GroupingField.CompletionStatus:
                    {
                        newGroupDescription.PropertyName = "Game.CompletionStatus";
                        var newSortDescription = new SortDescription { Direction = (ListSortDirection)shelveProperties.Order, PropertyName = "Name" };
                        newGroupDescription.SortDescriptions.Add(newSortDescription);
                        groupDescriptions.Add(newGroupDescription);
                        break;
                    }
                default:
                    break;
            }

        }

        // Group labels for the step 25.2 groupings; the sort key keeps "Unknown"/"Not installed" after the real values.
        internal sealed class GroupLabelConverter : IValueConverter
        {
            internal static readonly GroupLabelConverter ReleaseYear = new GroupLabelConverter(0), Installed = new GroupLabelConverter(1), Favorite = new GroupLabelConverter(2), Named = new GroupLabelConverter(3);
            private readonly int kind;
            private GroupLabelConverter(int kind) { this.kind = kind; }
            public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
            {
                switch (kind)
                {
                    case 0: return value is ReleaseDate date ? date.Year.ToString() : "Unknown release year";
                    case 1: return value is bool installed && installed ? "Installed" : "Not installed";
                    case 3: return value is string name && !string.IsNullOrWhiteSpace(name) ? name : "Other games";
                    default: return value is bool favorite && favorite ? "Favorites" : "Other games";
                }
            }
            public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture) => throw new NotSupportedException();
        }

        internal sealed class GroupNameComparer : IComparer
        {
            private readonly int multiplier;
            internal GroupNameComparer(Order order) { multiplier = order == Order.Descending ? -1 : 1; }
            private static bool IsFallback(string name) => name == "Unknown release year" || name == "Not installed" || name == "Other games";
            public int Compare(object x, object y)
            {
                var a = (x as CollectionViewGroup)?.Name as string; var b = (y as CollectionViewGroup)?.Name as string;
                if (IsFallback(a) != IsFallback(b)) return IsFallback(a) ? 1 : -1;
                return multiplier * string.Compare(a, b, StringComparison.CurrentCultureIgnoreCase);
            }
        }

        internal static string SortPropertyPath(SortingField field)
        {
            switch (field)
            {
                case SortingField.Name: return "Game.Name";
                case SortingField.SortingName: return "SortingName";
                case SortingField.LastActivity: return "Game.LastActivity";
                case SortingField.DateAdded: return "Game.Added";
                case SortingField.Playtime: return "Game.Playtime";
                case SortingField.UserScore: return "Game.UserScore";
                case SortingField.CommunityScore: return "Game.CommunityScore";
                case SortingField.CriticScore: return "Game.CriticScore";
                case SortingField.ReleaseDate: return "Game.ReleaseDate";
                case SortingField.CompletionStatus: return "Game.CompletionStatus";
                case SortingField.Modified: return "Game.Modified";
                case SortingField.PlayCount: return "Game.PlayCount";
                case SortingField.InstallationStatus: return "Game.IsInstalled";
                case SortingField.Favorite: return "Game.Favorite";
                case SortingField.Developer: return "DeveloperName";
                case SortingField.Publisher: return "PublisherName";
                case SortingField.Series: return "SeriesName";
                case SortingField.Platform: return "PlatformName";
                case SortingField.Source: return "SourceName";
                case SortingField.Genre: return "GenreName";
                default: return null;
            }
        }

        private static void UpdateSorting(ShelveProperties shelveProperties, CollectionViewSource cvs)
        {
            var sortDescriptions = cvs.SortDescriptions;
            sortDescriptions?.Clear();

            if (shelveProperties.SortBy == SortingField.Custom)
            {
                cvs.View?.Refresh(); // no view yet while the shelf is created
                return;
            }

            if (shelveProperties.SortBy == SortingField.Random) return;
            var path = SortPropertyPath(shelveProperties.SortBy);
            if (path == null) return;
            sortDescriptions.Add(new SortDescription(path, shelveProperties.Order == Order.Ascending ? ListSortDirection.Ascending : ListSortDirection.Descending));
            var thenPath = shelveProperties.UseSecondarySort ? SortPropertyPath(shelveProperties.ThenBy) : null;
            if (thenPath != null && thenPath != path)
                sortDescriptions.Add(new SortDescription(thenPath, shelveProperties.ThenOrder == Order.Ascending ? ListSortDirection.Ascending : ListSortDirection.Descending));
        }

        private static void UpdateOrder(ShelveProperties shelveProperties, CollectionViewSource cvs)
        {
            var sortDescriptions = cvs.SortDescriptions;
            if (sortDescriptions == null || sortDescriptions.Count == 0 || sortDescriptions[0].PropertyName == null) return;
            sortDescriptions[0] = new SortDescription(sortDescriptions[0].PropertyName, shelveProperties.Order == Order.Ascending ? ListSortDirection.Ascending : ListSortDirection.Descending);
        }

        internal IEnumerable<T> OrderBy<T, U>(IEnumerable<T> enumerable, Func<T, U> func, Order order = Order.Descending)
        {
            if (order == Order.Descending)
            {
                return enumerable.OrderByDescending(func);
            }
            return enumerable.OrderBy(func);
        }

        public void FillWithPlaceholders(ShelveProperties shelveProperties)
        {
            IsBusy = true;
            using (var defer = CollectionViewSource.DeferRefresh())
            {
                Games.Clear();
                for (int i = 0; i < shelveProperties.NumberOfGames; i++)
                {
                    Games.Add(new GameModel(DummyGame));
                }
            }
            IsBusy = false;
        }

        public async Task UpdateGamesAsync(ShelveProperties shelveProperties, bool manualUpdate = false, IReadOnlyList<Game> librarySnapshot = null)
        {
            if (EditorOnly) return;
            var needsUpdate = manualUpdate;
            needsUpdate |= Games.Count == 0;
            needsUpdate |= ShelveProperties.SortBy != SortingField.Random;
            if (!needsUpdate && Games.Any(g => playniteAPI.Database.Games.Get(g.Game.Id) == null))
            {
                needsUpdate |= true;
            }

            if (!needsUpdate)
                return;

            IsBusy = true;
            try
            {
                var selectionWatch = System.Diagnostics.Stopwatch.StartNew();
                // A query that takes a while shows "Finding games..." instead of nothing.
                DispatcherTimer slowQuery = null;
                if (Application.Current?.Dispatcher?.CheckAccess() == true)
                {
                    slowQuery = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
                    slowQuery.Tick += (sender, args) => { slowQuery.Stop(); LoadingText = "Finding games..."; LoadingIndeterminate = true; };
                    slowQuery.Start();
                }
                List<Game> gameSelection;
                try { gameSelection = await GetGamesAsync(shelveProperties, librarySnapshot, PreviousShelfGameIds()); }
                finally { slowQuery?.Stop(); LoadingIndeterminate = false; }
                ExtensionDiagnostics.Record(LandingPageExtension.Instance, $"Shelf selection available: widget {ParentViewModel?.InstanceId}, sort {shelveProperties.SortBy}, {selectionWatch.ElapsedMilliseconds} ms (includes scheduling/UI wait).");
                var applyWatch = System.Diagnostics.Stopwatch.StartNew();
                ApplyRequestedSelection(gameSelection, manualUpdate);
                LandingPageExtension.Instance.NotifyPreviewFallbackChanged();
                ExtensionDiagnostics.Record(LandingPageExtension.Instance, $"Shelf models applied: widget {ParentViewModel?.InstanceId}, {gameSelection.Count} games, {applyWatch.ElapsedMilliseconds} ms.");
            }
            finally { IsBusy = false; }
        }

        // Preserve GameModels and item containers; an unchanged shelf must not emit
        // a collection-view Reset and reload every cover/metadata control.
        private void ApplyRequestedSelection(IList<Game> selection, bool filterRefresh)
        {
            var currentIds = filterRefresh ? new HashSet<Guid>(Games.Select(model => model.Game.Id)) : null;
            var membershipChanged = filterRefresh && (Games.Count != selection.Count
                || selection.Any(game => !currentIds.Contains(game.Id)));
            ApplyGameSelectionThen(selection, () =>
            {
            // Re-evaluate grouped/virtualized views after all replacements are in place.
            // Do not defer source mutations on a live-sorted view: WPF may access its
            // CurrentPosition while processing each collection change.
            if (filterRefresh && membershipChanged) CollectionViewSource.View.Refresh();
            if (LandingPageExtension.Instance?.SettingsViewModel?.Settings?.EnableDashboardDiagnostics == true)
                ExtensionDiagnostics.Record(LandingPageExtension.Instance,
                    $"Shelf filter display: shelf={ShelveProperties.Name}; requested={ShelveProperties.NumberOfGames}; unlimited={ShelveProperties.UnlimitedGames}; selected={selection.Count}; models={Games.Count}; view={CollectionViewSource.View.Cast<object>().Count()}; skip={ShelveProperties.SkippedGames}; excludedTags={ShelveProperties.ExcludedTags.Count}; groupedRefresh={filterRefresh && membershipChanged}.");
            });
        }

        private void ApplyGameSelection(IList<Game> selection) => ApplyGameSelectionThen(selection, null);

        private void ApplyGameSelectionThen(IList<Game> selection, Action completed)
        {
            var generation = ++applyGeneration;
            var ids = new HashSet<Guid>(selection.Select(game => game.Id));
            var retained = new HashSet<Guid>();
            for (var i = 0; i < Games.Count;)
            {
                if (!ids.Contains(Games[i].Game.Id) || !retained.Add(Games[i].Game.Id)) Games.RemoveAt(i);
                else ++i;
            }
            var models = Games.ToDictionary(model => model.Game.Id);
            var large = selection.Count >= LargeShelfThreshold;
            // The view picks its panel from this before the games arrive, so a large shelf only builds visible covers.
            if (IsLargeShelf != large) IsLargeShelf = large;
            var added = selection.Count(game => !models.ContainsKey(game.Id));
            if (added >= LargeShelfThreshold && Application.Current?.Dispatcher?.CheckAccess() == true)
            {
                _ = ApplyInStepsAsync(selection, models, generation, completed);
                return;
            }
            for (var i = 0; i < selection.Count; ++i) ApplyAt(i, selection[i], models);
            FinishSelection(completed);
        }

        private void ApplyAt(int index, Game game, Dictionary<Guid, GameModel> models)
        {
            if (!models.TryGetValue(game.Id, out var model))
            {
                model = new GameModel(game);
                models[game.Id] = model;
                Games.Insert(Math.Min(index, Games.Count), model);
                return;
            }
            if (!ReferenceEquals(model.Game, game)) model.Game = game;
            // Most games stay where they are; searching each one's position made a large shelf slow.
            if (index < Games.Count && ReferenceEquals(Games[index], model)) return;
            var current = Games.IndexOf(model);
            if (current != index && index < Games.Count) Games.Move(current, index);
        }

        private void FinishSelection(Action completed)
        {
            IsLoadingGames = false;
            hasResult = true;
            NotifyResult();
            completed?.Invoke();
        }

        // Adds the games a batch at a time and lets Playnite draw and respond between batches. A newer selection
        // (another refresh) stops this one.
        private async Task ApplyInStepsAsync(IList<Game> selection, Dictionary<Guid, GameModel> models, int generation, Action completed)
        {
            try
            {
                LoadingProgress = 0; LoadingText = $"Loading games... 0 of {selection.Count}"; IsLoadingGames = true;
                OnPropertyChanged(nameof(IsEmpty));
                for (var i = 0; i < selection.Count; ++i)
                {
                    ApplyAt(i, selection[i], models);
                    if ((i + 1) % LoadBatchSize != 0 || i + 1 >= selection.Count) continue;
                    LoadingProgress = (i + 1) / (double)selection.Count;
                    LoadingText = $"Loading games... {i + 1} of {selection.Count}";
                    await Utils.DispatcherPause.Breathe();
                    if (generation != applyGeneration) return;
                }
                if (generation == applyGeneration) FinishSelection(completed);
            }
            catch (Exception ex)
            {
                LandingPageExtension.logger?.Warn(ex, "Unable to fill a large shelf.");
                if (generation == applyGeneration) { IsLoadingGames = false; NotifyResult(); }
            }
        }

        public void UpdateGames(ShelveProperties shelveProperties, bool manualUpdate = false)
        {
            if (EditorOnly) { shelveProperties.OnPropertyChanged(nameof(ShelveProperties.Platforms)); return; }
            if (!manualUpdate && Games.Count > 0 && shelveProperties.SortBy == SortingField.Random
                && Games.All(game => playniteAPI.Database.Games.Get(game.Game.Id) != null)) return;
            IsBusy = true;
            try
            {
                var previousIds = Application.Current.Dispatcher.CheckAccess() ? PreviousShelfGameIds() : Application.Current.Dispatcher.Invoke(PreviousShelfGameIds);
                var selection = GetGames(shelveProperties, null, previousIds);
                Application.Current.Dispatcher.Invoke(() => ApplyRequestedSelection(selection, manualUpdate));
            }
            finally { IsBusy = false; }
        }

        // Games shown by the shelves above this one, read on the calling thread so the worker never touches
        // another shelf's live collection (step 25.2: was read from worker threads, once per game).
        private HashSet<Guid> PreviousShelfGameIds()
        {
            if (ShelveSettings?.SkipGamesInPreviousShelves != true || viewModels == null) return null;
            var ids = new HashSet<Guid>();
            var current = viewModels.IndexOf(this);
            for (var i = current - 1; i >= 0; --i)
                foreach (var model in viewModels[i].Games.ToArray()) if (model?.Game != null) ids.Add(model.Game.Id);
            return ids;
        }

        private Task<List<Game>> GetGamesAsync(ShelveProperties shelveProperties, IReadOnlyList<Game> librarySnapshot = null, HashSet<Guid> previousIds = null)
        {
            return Task.Run(() =>
            {
                var worker = System.Diagnostics.Stopwatch.StartNew();
                var selected = GetSharedGames(shelveProperties, librarySnapshot, previousIds);
                ExtensionDiagnostics.Record(LandingPageExtension.Instance, $"Shelf query worker: widget {ParentViewModel?.InstanceId}, sort {shelveProperties.SortBy}, {worker.ElapsedMilliseconds} ms.");
                return selected;
            });
        }

        // Step 26.2: shelves with the same rules, order and filters share one search, also across widgets and pages. The rules only
        // use the date, not the time. Random shelves and shelves that leave out the games above them search for themselves.
        private List<Game> GetSharedGames(ShelveProperties shelf, IReadOnlyList<Game> librarySnapshot, HashSet<Guid> previousIds)
        {
            var library = SharedLibrary.Current;
            var filterRevision = DashboardGameFilter.Revision;
            var signature = library == null || shelf.SortBy == SortingField.Random || previousIds?.Count > 0 ? null : SharedLibrary.Signature(shelf, ShelveProperties.AffectsGameSelection);
            if (signature == null) return GetGames(shelf, librarySnapshot, previousIds);
            var key = Tuple.Create(filterRevision, DashboardGameFilter.GlobalKey(ParentViewModel?.IgnoreGlobalGameFilter == true), DateTime.Today,
                LandingPageExtension.Instance?.SettingsViewModel?.Settings?.IgnoreTagId, ShelveSettings.SkipGamesInPreviousShelves, signature);
            return library.Query("Shelf", key, Utils.GameUpdates.ShelfFields, games => GetGames(shelf, games, previousIds)).ToList();
        }

        private List<Game> GetGames(ShelveProperties shelveProperties, IReadOnlyList<Game> librarySnapshot = null, HashSet<Guid> previousIds = null)
        {
            var now = DateTime.Now;
            var ignoreTag = LandingPageExtension.Instance?.SettingsViewModel?.Settings?.IgnoreTagId ?? Guid.Empty;
            var filter = DashboardGameFilter.Current; var global = DashboardGameFilter.Global(ParentViewModel?.IgnoreGlobalGameFilter == true);
            var games = (librarySnapshot ?? SharedLibrary.Current?.Games ?? playniteAPI.Database.Games.ToList()).AsParallel()
                .Where(g => (filter == null || filter.Contains(g.Id)) && (global == null || global.Matches(g)))
                .Where(g => (!g.TagIds?.Contains(ignoreTag)) ?? true)
                .Where(g => ShelfFilterRules.Matches(g, shelveProperties, now))
                .Where(g => previousIds == null || !previousIds.Contains(g.Id))
                .ToList();

            var skipped = ShelveSettings.SkipGamesInPreviousShelves ? 0 : shelveProperties.SkippedGames;
            List<Game> gameSelection = ShelfFilterRules.SelectWindow(SortGames(games, shelveProperties), shelveProperties, skipped, DashboardGameFilter.Limit).ToList();
            if (!gameSelection.Any())
            {
                gameSelection = new List<Game> { DummyGame };
            }

            return gameSelection;
        }

        // Sorts the matching games by the shelf's sort field and optional secondary sort. Random uses its own
        // generator per call (System.Random is not thread-safe and shelves are filled on worker threads).
        public static IEnumerable<Game> SortGames(List<Game> games, ShelveProperties shelf)
        {
            if (shelf.SortBy == SortingField.Random)
            {
                var generator = new Random(Guid.NewGuid().GetHashCode());
                for (var i = games.Count - 1; i > 0; --i) { var j = generator.Next(i + 1); var swap = games[i]; games[i] = games[j]; games[j] = swap; }
                return games;
            }
            if (shelf.SortBy == SortingField.Custom) return games;
            var ordered = OrderGames(games, shelf.SortBy, shelf.Order, null);
            if (shelf.UseSecondarySort && shelf.ThenBy != shelf.SortBy) ordered = OrderGames(games, shelf.ThenBy, shelf.ThenOrder, ordered);
            return ordered;
        }

        private static IOrderedEnumerable<Game> OrderGames(IEnumerable<Game> games, SortingField field, Order order, IOrderedEnumerable<Game> previous)
        {
            switch (field)
            {
                case SortingField.UserScore: return By(games, previous, g => g.UserScore, order == Order.Ascending ? ScoreComparer.Ascending : ScoreComparer.Descending);
                case SortingField.CommunityScore: return By(games, previous, g => g.CommunityScore, order == Order.Ascending ? ScoreComparer.Ascending : ScoreComparer.Descending);
                case SortingField.CriticScore: return By(games, previous, g => g.CriticScore, order == Order.Ascending ? ScoreComparer.Ascending : ScoreComparer.Descending);
            }
            Func<Game, IComparable> key;
            switch (field)
            {
                case SortingField.SortingName: key = g => string.IsNullOrEmpty(g.SortingName) ? g.Name : g.SortingName; break;
                case SortingField.LastActivity: key = g => g.LastActivity; break;
                case SortingField.DateAdded: key = g => g.Added; break;
                case SortingField.Playtime: key = g => g.Playtime; break;
                case SortingField.ReleaseDate: key = g => g.ReleaseDate; break;
                case SortingField.CompletionStatus: key = g => g.CompletionStatus?.Name; break;
                case SortingField.Modified: key = g => g.Modified; break;
                case SortingField.PlayCount: key = g => g.PlayCount; break;
                case SortingField.InstallationStatus: key = g => g.IsInstalled; break;
                case SortingField.Favorite: key = g => g.Favorite; break;
                case SortingField.Developer: key = g => GameModel.FirstName(g.Developers); break;
                case SortingField.Publisher: key = g => GameModel.FirstName(g.Publishers); break;
                case SortingField.Series: key = g => GameModel.FirstName(g.Series); break;
                case SortingField.Platform: key = g => GameModel.FirstName(g.Platforms); break;
                case SortingField.Source: key = g => g.Source?.Name; break;
                case SortingField.Genre: key = g => GameModel.FirstName(g.Genres); break;
                default: key = g => g.Name; break;
            }
            var comparer = Comparer<IComparable>.Create((a, b) => a == null ? (b == null ? 0 : -1) : b == null ? 1 : a.CompareTo(b));
            if (previous == null) return order == Order.Descending ? games.OrderByDescending(key, comparer) : games.OrderBy(key, comparer);
            return order == Order.Descending ? previous.ThenByDescending(key, comparer) : previous.ThenBy(key, comparer);
        }

        private static IOrderedEnumerable<Game> By(IEnumerable<Game> games, IOrderedEnumerable<Game> previous, Func<Game, int?> key, IComparer<int?> comparer)
            => previous == null ? games.OrderBy(key, comparer) : previous.ThenBy(key, comparer);

        public void OnViewClosed()
        {
            if (observedProperties != null) observedProperties.PropertyChanged -= ShelveProperties_PropertyChangedAsync;
            PropertyChanged -= ShelveViewModel_PropertyChangedAsync;
            if (shelveSettings != null) shelveSettings.PropertyChanged -= ShelveSettings_PropertyChanged;
        }
    }
}
