using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using LandingPage.Models;
using LandingPage.ViewModels;

namespace LandingPage.Views
{
    public partial class StackedGameCard : UserControl
    {
        // The text always sits over the picture, on the info background fading out.
        public static readonly object Fade = true;

        public static readonly DependencyProperty SettingsProperty = DependencyProperty.Register(nameof(Settings), typeof(ShelveProperties), typeof(StackedGameCard), new PropertyMetadata(null, Changed));
        public ShelveProperties Settings { get => (ShelveProperties)GetValue(SettingsProperty); set => SetValue(SettingsProperty, value); }
        public static readonly DependencyProperty ShowInstalledProperty = DependencyProperty.Register(nameof(ShowInstalled), typeof(bool), typeof(StackedGameCard), new PropertyMetadata(false, Changed));
        public bool ShowInstalled { get => (bool)GetValue(ShowInstalledProperty); set => SetValue(ShowInstalledProperty, value); }
        public static readonly DependencyProperty ShowNotInstalledProperty = DependencyProperty.Register(nameof(ShowNotInstalled), typeof(bool), typeof(StackedGameCard), new PropertyMetadata(false, Changed));
        public bool ShowNotInstalled { get => (bool)GetValue(ShowNotInstalledProperty); set => SetValue(ShowNotInstalledProperty, value); }
        public static readonly DependencyProperty IsPlaceholderProperty = DependencyProperty.Register(nameof(IsPlaceholder), typeof(bool), typeof(StackedGameCard), new PropertyMetadata(false));
        public bool IsPlaceholder { get => (bool)GetValue(IsPlaceholderProperty); set => SetValue(IsPlaceholderProperty, value); }

        private ShelveProperties observedSettings;
        private GameModel observedModel;
        private Playnite.SDK.Models.Game observedGame;

        public StackedGameCard()
        {
            InitializeComponent();
            Loaded += (sender, args) => Observe();
            Unloaded += (sender, args) => StopObserving();
            DataContextChanged += (sender, args) => Observe();
        }

        private static void Changed(DependencyObject sender, DependencyPropertyChangedEventArgs args) => ((StackedGameCard)sender).Observe();

        private void Observe()
        {
            StopObserving();
            if (IsLoaded)
            {
                observedSettings = Settings; observedModel = DataContext as GameModel; observedGame = observedModel?.Game;
                if (observedSettings != null) observedSettings.PropertyChanged += Settings_PropertyChanged;
                if (observedModel != null) observedModel.PropertyChanged += Model_PropertyChanged;
                if (observedGame != null) observedGame.PropertyChanged += Game_PropertyChanged;
            }
            Refresh();
        }

        private void StopObserving()
        {
            if (observedSettings != null) observedSettings.PropertyChanged -= Settings_PropertyChanged;
            if (observedModel != null) observedModel.PropertyChanged -= Model_PropertyChanged;
            if (observedGame != null) observedGame.PropertyChanged -= Game_PropertyChanged;
            observedSettings = null; observedModel = null; observedGame = null;
        }

        private void Settings_PropertyChanged(object sender, PropertyChangedEventArgs args)
        {
            if (args.PropertyName == nameof(ShelveProperties.StackShowLogo) || args.PropertyName == nameof(ShelveProperties.TitleDisplay)) Refresh();
        }
        // The library can report changes from another thread.
        private void Model_PropertyChanged(object sender, PropertyChangedEventArgs args) { if (args.PropertyName == nameof(GameModel.Game)) Dispatcher.InvokeAsync(Observe); }
        private void Game_PropertyChanged(object sender, PropertyChangedEventArgs args) { if (args.PropertyName == "IsInstalled" || args.PropertyName == "InstallationStatus") Dispatcher.InvokeAsync(Refresh); }

        private System.Guid logoGame;
        private void Refresh()
        {
            var game = (DataContext as GameModel)?.Game;
            IsPlaceholder = game == null || ReferenceEquals(game, ShelveViewModel.DummyGame) || string.IsNullOrWhiteSpace(game.Name);
            var installed = game?.IsInstalled == true;
            InstalledBadge.Visibility = !IsPlaceholder && ShowInstalled && installed ? Visibility.Visible : Visibility.Collapsed;
            NotInstalledBadge.Visibility = !IsPlaceholder && ShowNotInstalled && !installed ? Visibility.Visible : Visibility.Collapsed;
            if (IsPlaceholder || Settings?.StackShowLogo != true) { Logo.Source = null; logoGame = default; }
            else if (logoGame != game.Id) { logoGame = game.Id; Logo.Source = Utils.BoundedImage.LoadFile(ExtensionData.Logo(game.Id), 600); }
            Logo.Visibility = Logo.Source == null ? Visibility.Collapsed : Visibility.Visible;
            // The logo names the game, unless titles are set to always show.
            Info.IncludeTitle = Logo.Source == null || Settings?.TitleDisplay == ShelfTitleDisplay.Show;
        }

        private void PlayButton_Click(object sender, RoutedEventArgs args) { args.Handled = true; (DataContext as GameModel)?.StartCommand?.Execute(null); }
        private void InfoButton_Click(object sender, RoutedEventArgs args) { args.Handled = true; (DataContext as GameModel)?.OpenCommand?.Execute(null); }
    }
}