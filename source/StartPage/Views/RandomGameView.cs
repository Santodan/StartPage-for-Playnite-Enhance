using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LandingPage.Controls;
using LandingPage.Models;
using LandingPage.Settings;
using LandingPage.ViewModels.Layout;
using Playnite.SDK.Models;

namespace LandingPage.Views
{
    // Step 25.6: Random game picker. On load (or Roll again) it flips quickly through the art of matching games, slowing
    // down, and lands on one; Play starts it (or installs it), clicking the art selects it in the library.
    public sealed class RandomGameView : UserControl
    {
        public static readonly DependencyProperty SettingsProperty = DependencyProperty.Register(nameof(Settings), typeof(RandomGameSettings), typeof(RandomGameView), new PropertyMetadata(null, (s, e) => ((RandomGameView)s).Attach(e.OldValue as RandomGameSettings)));
        public RandomGameSettings Settings { get => (RandomGameSettings)GetValue(SettingsProperty); set => SetValue(SettingsProperty, value); }
        // Test hook and data source: the games to pick from (Playnite's library by default).
        public Func<IEnumerable<Game>> GamesSource { get; set; } = () => LandingPageExtension.Instance?.PlayniteApi?.Database?.Games?.ToList() ?? new List<Game>();
        public Func<string, string> ResolvePath { get; set; } = path => LandingPageExtension.Instance?.PlayniteApi?.Database?.GetFullFilePath(path) ?? path;
        public Game Current { get; private set; }
        public bool IsRolling => rollTimer.IsEnabled;
        internal Image Art { get; } = new Image { Stretch = Stretch.UniformToFill };
        internal TextBlock NameText { get; } = new TextBlock { TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 0) };
        internal TextBlock DetailsText { get; } = new TextBlock { TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Opacity = .75, Margin = new Thickness(0, 2, 0, 0) };
        internal TextBlock EmptyText { get; } = new TextBlock { TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12), Visibility = Visibility.Collapsed };
        internal Button RollButton { get; } = new Button { Padding = new Thickness(14, 5, 14, 5), Margin = new Thickness(4) };
        internal Button PlayButton { get; } = new Button { Padding = new Thickness(14, 5, 14, 5), Margin = new Thickness(4) };
        private readonly Border artFrame = new Border { Background = Brushes.Transparent, Cursor = Cursors.Hand };
        private readonly DispatcherTimer rollTimer = new DispatcherTimer();
        private readonly Random random = new Random();
        private readonly Dictionary<string, ImageSource> images = new Dictionary<string, ImageSource>(StringComparer.OrdinalIgnoreCase);
        private List<Game> rollCandidates = new List<Game>();
        private Game target;
        private DateTime rollStart;
        private RandomGameSettings observed;

        public RandomGameView()
        {
            DashboardGameFilter.Watch(this, () => Roll(false));
            foreach (var text in new[] { NameText, DetailsText, EmptyText }) text.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            artFrame.Child = Art;
            var buttons = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 0) };
            buttons.Children.Add(RollButton); buttons.Children.Add(PlayButton);
            var info = new StackPanel(); info.Children.Add(NameText); info.Children.Add(DetailsText); info.Children.Add(buttons);
            var root = new DockPanel { LastChildFill = true, Margin = new Thickness(4) };
            DockPanel.SetDock(info, Dock.Bottom); root.Children.Add(info); root.Children.Add(artFrame);
            var host = new Grid(); host.Children.Add(root); host.Children.Add(EmptyText);
            Content = host;
            RollButton.Click += (s, e) => { if (!InEditMode()) Roll(true); };
            PlayButton.Click += (s, e) => { if (!InEditMode()) Play(); };
            artFrame.MouseLeftButtonUp += (s, e) => { if (!InEditMode()) ArtClicked(); };
            rollTimer.Tick += (s, e) => RollTick();
            Settings = new RandomGameSettings();
            SetBinding(SettingsProperty, new Binding("DataContext.GridNode.ViewProperties.RandomGameSettings") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(GridNodeView), 1), FallbackValue = Settings, TargetNullValue = Settings });
            Loaded += (s, e) => { Attach(null); Start(); };
            Unloaded += (s, e) => { rollTimer.Stop(); if (observed != null) observed.PropertyChanged -= Changed; observed = null; images.Clear(); };
        }

        private void Attach(RandomGameSettings previous)
        {
            if (previous != null) previous.PropertyChanged -= Changed;
            if (observed != null) observed.PropertyChanged -= Changed;
            observed = IsLoaded ? Settings : null;
            if (observed != null) observed.PropertyChanged += Changed;
            ApplyLook();
        }

        private void Changed(object sender, PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(RandomGameSettings.InstalledOnly): case nameof(RandomGameSettings.NeverPlayedOnly): case nameof(RandomGameSettings.FavoritesOnly):
                case nameof(RandomGameSettings.IncludeHidden): case nameof(RandomGameSettings.MaxPlaytimeHours): Roll(false); break;
                case nameof(RandomGameSettings.LastGameId): case nameof(RandomGameSettings.Recent): break;
                case nameof(RandomGameSettings.Artwork): images.Clear(); ShowGame(Current); break;
                default: ApplyLook(); break;
            }
        }

        private void Start()
        {
            var options = Settings; if (options == null) return;
            var last = options.RollOnLoad ? null : options.Candidates(GamesSource().Where(game => DashboardGameFilter.Matches(game, DashboardGameFilter.Ignores(this)))).FirstOrDefault(game => game.Id == options.LastGameId);
            if (last != null) ShowGame(last); else Roll(options.RollSeconds > 0);
        }

        // Picks a new game; `animate` flips through other games' art first.
        public void Roll(bool animate)
        {
            var options = Settings; if (options == null) return;
            var games = GamesSource().Where(game => DashboardGameFilter.Matches(game, DashboardGameFilter.Ignores(this))).ToList();
            target = options.Pick(games, random);
            if (target == null) { rollTimer.Stop(); ShowGame(null); return; }
            rollCandidates = options.Candidates(games).ToList();
            if (!animate || options.RollSeconds <= 0 || rollCandidates.Count < 2 || !IsLoaded) { rollTimer.Stop(); ShowGame(target); return; }
            rollStart = DateTime.Now; rollTimer.Interval = TimeSpan.FromMilliseconds(50); rollTimer.Start();
            RollButton.IsEnabled = PlayButton.IsEnabled = false;
        }

        private void RollTick()
        {
            var progress = (DateTime.Now - rollStart).TotalSeconds / Math.Max(.1, Settings?.RollSeconds ?? 1);
            if (progress >= 1 || Settings == null) { rollTimer.Stop(); ShowGame(target); return; }
            ShowGame(rollCandidates[random.Next(rollCandidates.Count)], true);
            rollTimer.Interval = TimeSpan.FromMilliseconds(50 + 250 * progress * progress); // slows down before landing
        }

        private void ShowGame(Game game, bool rolling = false)
        {
            if (!rolling) Current = game;
            var options = Settings ?? new RandomGameSettings();
            EmptyText.Text = "No game matches the picker's filters. Change them in Appearance > Random game picker.";
            EmptyText.Visibility = game == null ? Visibility.Visible : Visibility.Collapsed;
            Art.Source = game == null ? null : Artwork(game, options.Artwork);
            NameText.Text = game?.Name ?? string.Empty;
            DetailsText.Text = game == null ? string.Empty : Details(game);
            RollButton.IsEnabled = PlayButton.IsEnabled = !rolling && game != null;
            PlayButton.Content = game != null && !game.IsInstalled ? "Install" : options.PlayText;
            ApplyLook();
        }

        internal static string Details(Game game)
        {
            var parts = new List<string>();
            if (game.Playtime > 0) parts.Add(game.Playtime >= 3600 ? Math.Round(game.Playtime / 3600.0, 1) + " h played" : Math.Max(1, game.Playtime / 60) + " min played"); else parts.Add("Never played");
            if (game.LastActivity is DateTime last) parts.Add("last " + last.ToString("d", Utils.DisplayCulture.Current));
            if (!game.IsInstalled) parts.Add("not installed");
            return string.Join(" - ", parts);
        }

        private ImageSource Artwork(Game game, RandomGameArtwork kind)
        {
            var file = kind == RandomGameArtwork.Background ? game.BackgroundImage ?? game.CoverImage : kind == RandomGameArtwork.Icon ? game.Icon ?? game.CoverImage : game.CoverImage ?? game.BackgroundImage;
            if (string.IsNullOrEmpty(file)) return null;
            if (images.TryGetValue(file, out var cached)) return cached;
            ImageSource image = null;
            try
            {
                var path = ResolvePath(file);
                if (!string.IsNullOrEmpty(path) && File.Exists(path))
                    using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        var bitmap = new BitmapImage(); bitmap.BeginInit(); bitmap.CacheOption = BitmapCacheOption.OnLoad; bitmap.DecodePixelWidth = 600; bitmap.StreamSource = stream; bitmap.EndInit(); bitmap.Freeze(); image = bitmap;
                    }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is ArgumentException || ex is FileFormatException || ex is InvalidOperationException || ex is System.Runtime.InteropServices.COMException) { image = null; }
            if (images.Count >= 20) images.Clear();
            images[file] = image; return image;
        }

        private void ApplyLook()
        {
            var options = Settings; if (options == null) return;
            NameText.FontSize = options.NameSize; DetailsText.FontSize = Math.Max(8, options.NameSize * .6);
            NameText.Visibility = options.ShowName ? Visibility.Visible : Visibility.Collapsed;
            DetailsText.Visibility = options.ShowDetails ? Visibility.Visible : Visibility.Collapsed;
            RollButton.Content = options.RollText; RollButton.Visibility = options.ShowRollButton ? Visibility.Visible : Visibility.Collapsed;
            if (Current == null || Current.IsInstalled) PlayButton.Content = options.PlayText;
            PlayButton.Visibility = options.ShowPlayButton ? Visibility.Visible : Visibility.Collapsed;
            Art.Stretch = options.Artwork == RandomGameArtwork.Icon ? Stretch.Uniform : Stretch.UniformToFill;
            RoundedClip.SetRadius(artFrame, options.CornerRadius);
            artFrame.Cursor = options.ArtworkClick == GameClickAction.Nothing ? null : Cursors.Hand;
        }

        private bool InEditMode()
        {
            DependencyObject parent = this;
            while (parent != null && !(parent is GridNodeView)) parent = VisualTreeHelper.GetParent(parent);
            return (parent as FrameworkElement)?.DataContext is GridNodeViewModel model && model.EditModeEnabled;
        }

        private void ArtClicked()
        {
            var action = Settings?.ArtworkClick ?? GameClickAction.Nothing;
            if (action == GameClickAction.Play) Play();
            else if (action == GameClickAction.ShowOnDashboard && Current != null) LandingPageExtension.Instance?.ShowGameOnDashboard(Current);
            else if (action == GameClickAction.OpenInLibrary && Current != null)
                try { LandingPageExtension.Instance?.PlayniteApi?.MainView.SelectGame(Current.Id); } catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Random game picker: select failed."); }
        }

        private void Play()
        {
            var game = Current; var api = LandingPageExtension.Instance?.PlayniteApi; if (game == null || api == null) return;
            try { if (game.IsInstalled) Utils.GameLaunchCoordinator.StartFromStartPage(game, "Random game"); else api.InstallGame(game.Id); }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "Random game picker: start failed."); }
        }
    }
}
