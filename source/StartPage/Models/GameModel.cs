using LandingPage.Converters;
using Playnite.SDK;
using Playnite.SDK.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace LandingPage.Models
{
    public class GameModel : ObservableObject
    {
        private readonly static GameSource DefaultGameSource = new GameSource("Playnite");

        public GameModel(Game game)
        {
            Game = game;
            OpenCommand = new RelayCommand(() =>
            {
                try
                {
                    if (game is Game && LandingPageExtension.Instance.PlayniteApi.Database.Games.Get(Game.Id) is Game)
                    {
                        LandingPageExtension.Instance.PlayniteApi.MainView.SwitchToLibraryView();
                        LandingPageExtension.Instance.PlayniteApi.MainView.SelectGame(Game.Id);
                    }
                }
                catch (Exception ex)
                {
                    LandingPageExtension.logger.Error(ex, $"Error when switching to library view to select game: {Game.Name} (ID: {Game.Id})");
                }
            });
            StartCommand = new RelayCommand(() =>
            {
                if (game is Game && LandingPageExtension.Instance.PlayniteApi.Database.Games.Get(Game.Id) is Game)
                {
                    // Step 25.9: through the launch coordinator (launch effect, splash screen hand-over).
                    Utils.GameLaunchCoordinator.StartFromStartPage(Game, LaunchSource);
                }
            });
        }

        private Game game = null;
        public Game Game
        { 
            get => game;
            set
            {
                if (value != game) 
                {
                    SetValue(ref game, value);
                    OnPropertyChanged(nameof(CoverImagePath));
                    OnPropertyChanged(nameof(LogoUri));
                    OnPropertyChanged(nameof(SortingName));
                    OnPropertyChanged(nameof(TrailerUri));
                    OnPropertyChanged(nameof(PlatformName));
                    OnPropertyChanged(nameof(GenreName));
                    OnPropertyChanged(nameof(DeveloperName));
                    OnPropertyChanged(nameof(PublisherName));
                    OnPropertyChanged(nameof(SeriesName));
                    OnPropertyChanged(nameof(SourceName));
                    OnPropertyChanged(nameof(ReleaseDecade));
                }
            }
        }

        public string CoverImagePath => LandingPageExtension.Instance.PlayniteApi.Database.GetFullFilePath(Game.CoverImage);

        public Uri LogoUri
        {
            get
            {
                var metadataPath = Path.Combine(LandingPageExtension.Instance.PlayniteApi.Paths.ConfigurationPath, "ExtraMetadata", "games", game.Id.ToString());
                if (Directory.Exists(metadataPath))
                {
                    var logoPath = Path.Combine(metadataPath, "Logo.png");
                    if (File.Exists(logoPath) && Uri.TryCreate(logoPath, UriKind.RelativeOrAbsolute, out var uri))
                    {
                        return uri;
                    }
                }
                return null;
            }
        }

        public Uri TrailerUri 
        { 
            get 
            {
                var playniteApi = LandingPageExtension.Instance.PlayniteApi;
                var dir = System.IO.Path.Combine(playniteApi.Paths.ConfigurationPath, "ExtraMetadata", "games", Game.Id.ToString());
                var trailerPath = System.IO.Path.Combine(dir, "VideoTrailer.mp4");
                if (System.IO.File.Exists(trailerPath))
                {
                    return new Uri(trailerPath);
                }
                var microTrailerPath = System.IO.Path.Combine(dir, "VideoMicrotrailer.mp4");
                if (System.IO.File.Exists(microTrailerPath))
                {
                    return new Uri(microTrailerPath);
                }
                return null;
            } 
        }

        public string SortingName => string.IsNullOrEmpty(Game?.SortingName) ? Game?.Name : Game?.SortingName;
        // Step 25.9: the widget name StartPage's launch text and debug log show ({source}).
        public string LaunchSource { get; set; } = "Shelf";
        public GameSource Source => Game?.Source ?? DefaultGameSource;

        // Step 25.2 second pass: first name of each list, used to sort and group shelves.
        public static string FirstName<T>(IEnumerable<T> items) where T : DatabaseObject
            => items?.Where(item => item != null && !string.IsNullOrWhiteSpace(item.Name)).Select(item => item.Name).OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase).FirstOrDefault();
        public string PlatformName => FirstName(Game?.Platforms);
        public string GenreName => FirstName(Game?.Genres);
        public string DeveloperName => FirstName(Game?.Developers);
        public string PublisherName => FirstName(Game?.Publishers);
        public string SeriesName => FirstName(Game?.Series);
        public string SourceName => Game?.Source?.Name;
        public string ReleaseDecade => Game?.ReleaseDate is ReleaseDate date ? (date.Year / 10 * 10) + "s" : null;

        // Optional line under the cover (Most Played: playtime or sessions in the timeframe) and position in its list.
        private string caption;
        public string Caption { get => caption; set => SetValue(ref caption, value); }
        private int rank;
        public int Rank { get => rank; set => SetValue(ref rank, value); }

        // Runs a shelf or Most Played click action; false when the action is Nothing (the click is left alone).
        public bool Execute(GameClickAction action)
        {
            switch (action)
            {
                case GameClickAction.Play: StartCommand?.Execute(null); return true;
                case GameClickAction.OpenInLibrary: OpenCommand?.Execute(null); return true;
                case GameClickAction.ShowOnDashboard: LandingPageExtension.Instance?.ShowGameOnDashboard(Game); return Game != null;
                default: return false;
            }
        }

        public ICommand OpenCommand { get; private set; }

        public ICommand StartCommand { get; private set; }
    }
}
