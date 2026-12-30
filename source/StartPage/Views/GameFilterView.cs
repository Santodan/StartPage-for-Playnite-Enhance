using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using LandingPage.Settings;
using Playnite.SDK.Models;

namespace LandingPage.Views
{
    public sealed class GameFilterView : WrapPanel
    {
        private readonly DispatcherTimer timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
        private readonly Dictionary<string, object> selections = new Dictionary<string, object>();
        private readonly TextBlock hint = new TextBlock { Text = "Search games", Margin = new Thickness(8,0,0,0), VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false, Opacity = .7 };
        private readonly TextBox search = new TextBox { ToolTip = "Search game names", VerticalContentAlignment = VerticalAlignment.Center };
        private readonly Grid searchBox = new Grid { Margin = new Thickness(4), MinHeight = 32 };
        private GameFilterSettings options;
        private bool active, rebuild;
        private int? count;
        private int Count => options.ShowCount ? count ?? options.DefaultCount : 0;
        public Func<IEnumerable<Game>> GamesSource { get; set; } = () => Models.SharedLibrary.Current?.Games ?? Enumerable.Empty<Game>();

        public GameFilterView()
        {
            SetBinding(DataContextProperty, new Binding("DataContext.GridNode.ViewProperties.GameFilterSettings")
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(GridNodeView), 1),
                FallbackValue = new GameFilterSettings()
            });
            searchBox.Children.Add(search);
            searchBox.Children.Add(hint);
            AutomationProperties.SetName(search, "Search game names");
            search.TextChanged += (s, e) => { hint.Visibility = search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; Delay(false); };
            timer.Tick += (s, e) => { timer.Stop(); if (rebuild) Build(); else Apply(); };
            Loaded += (s, e) => Activate(IsVisible);
            Unloaded += (s, e) => Activate(false);
            IsVisibleChanged += (s, e) => Activate(IsLoaded && IsVisible);
            DataContextChanged += (s, e) => { if (active) { Activate(false); selections.Clear(); count = null; search.Clear(); Activate(true); } };
        }

        private void Activate(bool on)
        {
            if (active == on) return;
            active = on;
            var games = LandingPageExtension.Instance?.PlayniteApi?.Database?.Games;
            if (on)
            {
                options = DataContext as GameFilterSettings ?? new GameFilterSettings();
                options.PropertyChanged += OptionsChanged;
                if (games != null) { games.ItemCollectionChanged += DatabaseChanged; games.ItemUpdated += GamesUpdated; }
                // Step 26.2: back on the page, the lists are only filled again when their choices can have changed.
                if (builtFor != null && Equals(builtFor, Choices())) Apply(); else Build();
            }
            else
            {
                options.PropertyChanged -= OptionsChanged;
                if (games != null) { games.ItemCollectionChanged -= DatabaseChanged; games.ItemUpdated -= GamesUpdated; }
                timer.Stop(); ++request;
                DashboardGameFilter.Set(this, null);
            }
        }

        private void OptionsChanged(object sender, PropertyChangedEventArgs args)
        {
            if (args.PropertyName == nameof(GameFilterSettings.DefaultCount)) count = null;
            if (args.PropertyName != nameof(GameFilterSettings.Width)) { Build(); return; }
            foreach (FrameworkElement child in Children)
                if (!(child is Button)) child.Width = options.Width;
        }
        private void DatabaseChanged(object sender, EventArgs args) => Dispatcher.BeginInvoke(new Action(() => Delay(true)));
        // Starting or rating a game changes nothing here; a favorite or an installed game only the matching games.
        private void GamesUpdated(object sender, Playnite.SDK.ItemUpdatedEventArgs<Game> args)
        {
            if (!Utils.GameUpdates.Affects(args, Utils.GameUpdates.FilterWidgetFields)) return;
            var groups = Utils.GameUpdates.Affects(args, Utils.GameUpdates.GroupFields);
            Dispatcher.BeginInvoke(new Action(() => Delay(groups)));
        }
        private object builtFor;
        private object Choices()
        {
            var signature = Models.SharedLibrary.Signature(options);
            return signature == null ? null : Tuple.Create(options, signature, Models.SharedLibrary.CurrentRevision(Utils.GameUpdates.GroupFields));
        }
        private void Delay(bool refresh)
        {
            if (!active) return;
            rebuild |= refresh;
            timer.Stop();
            timer.Start();
        }

        private void Add(Control control)
        {
            control.Margin = new Thickness(4);
            control.MinHeight = 32;
            Children.Add(control);
        }

        private sealed class Choice
        {
            public object Id;
            public string Label { get; set; }
        }

        private void Dropdown(string name, bool enabled, IEnumerable<Choice> values)
        {
            if (!enabled) { selections.Remove(name); return; }
            var items = new List<Choice> { new Choice { Label = "All " + name } };
            if (values != null) items.AddRange(values);
            var box = new ComboBox { Width = options.Width, ToolTip = name, ItemsSource = items, DisplayMemberPath = "Label" };
            AutomationProperties.SetName(box, name);
            selections.TryGetValue(name, out var saved);
            box.SelectedIndex = Math.Max(0, items.FindIndex(item => Equals(item.Id, saved)));
            if (box.SelectedIndex == 0) selections.Remove(name);
            box.SelectionChanged += (s, e) =>
            {
                if (!(box.SelectedItem is Choice choice)) return;
                if (choice.Id == null) selections.Remove(name);
                else selections[name] = choice.Id;
                Apply();
            };
            Add(box);
        }

        private void AddCount()
        {
            const string original = "Games: default";
            var box = new ComboBox { IsEditable = true, IsTextSearchEnabled = false, Width = options.Width,
                ToolTip = "Games per list or shelf. Pick a value or type 1 to 500 and press Enter." };
            AutomationProperties.SetName(box, "Games per list");
            box.Items.Add(original);
            foreach (var n in new[] { 1, 3, 5, 10, 15, 20, 25, 30, 50, 100, 200, 500 })
                box.Items.Add(n + (n == 1 ? " game" : " games"));
            string Label() => Count == 0 ? original : Count + (Count == 1 ? " game" : " games");
            box.Text = Label();
            void Commit(string text)
            {
                var value = text.Trim();
                if (value == original || value == "") count = 0;
                else if (int.TryParse(value.Split(' ')[0], out var n) && n >= 0 && n <= 500) count = n;
                box.Text = Label();
                Apply();
            }
            box.SelectionChanged += (s, e) => { if (box.SelectedItem is string value) Commit(value); };
            box.PreviewKeyDown += (s, e) =>
            {
                if (e.Key != System.Windows.Input.Key.Enter || box.IsDropDownOpen) return;
                Commit(box.Text);
                e.Handled = true;
            };
            box.LostKeyboardFocus += (s, e) => { if (box.IsLoaded && box.Parent == this && !box.IsKeyboardFocusWithin && !box.IsDropDownOpen) Commit(box.Text); };
            Add(box);
        }

        private void Build()
        {
            rebuild = false;
            builtFor = Choices();
            Children.Clear();
            var db = LandingPageExtension.Instance?.PlayniteApi?.Database;
            Dropdown("games", options.ShowGames, new[] { "Installed", "Uninstalled", "Favorites", "Played", "Unplayed" }
                .Select(label => new Choice { Id = label, Label = label }));
            Dropdown("platforms", options.ShowPlatforms, db?.Platforms?.OrderBy(i => i.Name).Select(i => new Choice { Id = i.Id, Label = i.Name }));
            Dropdown("sources", options.ShowSources, db?.Sources?.OrderBy(i => i.Name).Select(i => new Choice { Id = i.Id, Label = i.Name }));
            Dropdown("genres", options.ShowGenres, db?.Genres?.OrderBy(i => i.Name).Select(i => new Choice { Id = i.Id, Label = i.Name }));
            Dropdown("categories", options.ShowCategories, db?.Categories?.OrderBy(i => i.Name).Select(i => new Choice { Id = i.Id, Label = i.Name }));
            Dropdown("tags", options.ShowTags, db?.Tags?.OrderBy(i => i.Name).Select(i => new Choice { Id = i.Id, Label = i.Name }));
            Dropdown("features", options.ShowFeatures, db?.Features?.OrderBy(i => i.Name).Select(i => new Choice { Id = i.Id, Label = i.Name }));
            Dropdown("statuses", options.ShowStatus, db?.CompletionStatuses?.OrderBy(i => i.Name).Select(i => new Choice { Id = i.Id, Label = i.Name }));
            if (options.ShowCount) AddCount();
            if (options.ShowSearch) { searchBox.Width = options.Width; Children.Add(searchBox); }
            else search.Clear();
            var reset = new Button { Content = "Reset", ToolTip = "Clear these game filters" };
            reset.Click += (s, e) => { selections.Clear(); count = 0; search.Clear(); Build(); };
            Add(reset);
            Apply();
        }

        private void Apply()
        {
            if (!active) return;
            var current = ++request;
            var query = search.Text.Trim();
            if (selections.Count == 0 && query.Length == 0) { DashboardGameFilter.Set(this, null, Count); return; }
            var tests = new List<Func<Game, bool>>();
            if (query.Length > 0) tests.Add(g => g.Name?.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0);
            foreach (var pair in selections)
            {
                var id = pair.Value is Guid value ? value : Guid.Empty;
                switch (pair.Key)
                {
                    case "games":
                        switch ((string)pair.Value)
                        {
                            case "Installed": tests.Add(g => g.IsInstalled); break;
                            case "Uninstalled": tests.Add(g => !g.IsInstalled); break;
                            case "Favorites": tests.Add(g => g.Favorite); break;
                            case "Played": tests.Add(g => g.PlayCount > 0); break;
                            case "Unplayed": tests.Add(g => g.PlayCount == 0); break;
                        }
                        break;
                    case "platforms": tests.Add(g => g.PlatformIds?.Contains(id) == true); break;
                    case "sources": tests.Add(g => g.SourceId == id); break;
                    case "genres": tests.Add(g => g.GenreIds?.Contains(id) == true); break;
                    case "categories": tests.Add(g => g.CategoryIds?.Contains(id) == true); break;
                    case "tags": tests.Add(g => g.TagIds?.Contains(id) == true); break;
                    case "features": tests.Add(g => g.FeatureIds?.Contains(id) == true); break;
                    case "statuses": tests.Add(g => g.CompletionStatusId == id); break;
                }
            }
            // Step 26.2: a large library is searched on a worker. Back on its page the widget gives its last answer at once when
            // nothing changed, so the other widgets do not show every game first.
            var state = Tuple.Create(GamesSource, query, string.Join("|", selections.OrderBy(pair => pair.Key).Select(pair => pair.Key + "=" + pair.Value)), Models.SharedLibrary.CurrentRevision());
            if (found != null && Models.SharedLibrary.Current != null && state.Equals(foundFor)) { DashboardGameFilter.Set(this, found, Count); return; }
            var games = Models.SharedLibrary.AsList(GamesSource());
            HashSet<Guid> Search() => new HashSet<Guid>(games.Where(g => tests.All(test => test(g))).Select(g => g.Id));
            void Use(HashSet<Guid> ids) { found = ids; foundFor = state; DashboardGameFilter.Set(this, ids, Count); }
            if (games.Count <= Models.SharedLibrary.SmallLibrary) { Use(Search()); return; }
            Task.Run((Func<HashSet<Guid>>)Search).ContinueWith(task => Dispatcher.BeginInvoke(new Action(() =>
            {
                if (task.Status != TaskStatus.RanToCompletion) { LandingPageExtension.logger?.Warn(task.Exception, "Game filter: the library could not be searched."); return; }
                if (current == request && active) Use(task.Result);
            })), TaskScheduler.Default);
        }
        private int request; private HashSet<Guid> found; private object foundFor;
    }
}
