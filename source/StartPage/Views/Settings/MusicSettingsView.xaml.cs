using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using LandingPage.Settings;
using LandingPage.Utils;

namespace LandingPage.Views.Settings
{
    // Step 25.10: extension settings > Extensions > Music.
    public partial class MusicSettingsView : UserControl
    {
        public MusicSettingsView()
        {
            InitializeComponent();
            Loaded += (s,e) => { UpdateSpotifyStatus(); UpdateListenBrainzToken(); };
        }

        private MusicSettings Options => DataContext as MusicSettings;

        private void UpdateSpotifyStatus(string message = null)
        {
            SpotifyStatus.Text = message ?? (SpotifyClient.IsSignedIn ? "Signed in to Spotify." : Options?.HasSpotifyApp == true ? "Not signed in." : "Enter your app's Client ID, then sign in.");
            SpotifySignOutButton.IsEnabled = SpotifyClient.IsSignedIn;
        }

        // Lists what plays now in each place (a quick check that a player is found).
        private async void Detect_Click(object sender,RoutedEventArgs e)
        {
            try
            {
                DetectText.Text = "Looking...";
                var result = await Task.Run(() =>
                {
                    var lines = WindowsMediaSessions.ReadAll(false).Select(state => "Windows media · " + state.SourceName + ": " + Describe(state)).ToList();
                    if (!WindowsMediaSessions.IsAvailable) lines.Add("Windows media controls are not available on this Windows version.");
                    else if (lines.Count == 0) lines.Add("Windows media: no app is playing or paused.");
                    var winamp = WinampPlayer.Read(); lines.Add("Winamp: " + (winamp.Available ? Describe(winamp) : "not running"));
                    var ups = UniPlaySongPlayer.Read(); lines.Add("UniPlaySong: " + (ups.Available ? Describe(ups) : "not installed"));
                    return string.Join(Environment.NewLine,lines);
                });
                DetectText.Text = result;
            }
            catch (Exception ex) { DetectText.Text = ex.Message; }
        }

        private static string Describe(NowPlayingState state) => !state.HasSong ? "nothing" : (state.Artist != null ? state.Artist + " - " : string.Empty) + state.Title + (state.IsActive ? " (playing)" : state.IsPaused ? " (paused)" : string.Empty);

        private void CopyRedirect_Click(object sender,RoutedEventArgs e) { try { Clipboard.SetText(Options?.SpotifyRedirectUri ?? string.Empty); UpdateSpotifyStatus("Redirect URI copied."); } catch (Exception) { } }

        private async void SpotifySignIn_Click(object sender,RoutedEventArgs e)
        {
            try
            {
                SpotifySignInButton.IsEnabled = false; UpdateSpotifyStatus("Your browser opens Spotify's sign-in. Allow StartPage, then come back here...");
                var error = await SpotifyClient.SignInAsync(Options);
                MusicHub.Invalidate(MusicSourceKind.Spotify);
                UpdateSpotifyStatus(error ?? "Signed in to Spotify.");
            }
            catch (Exception ex) { UpdateSpotifyStatus(ex.Message); }
            finally { SpotifySignInButton.IsEnabled = true; }
        }

        private void SpotifySignOut_Click(object sender,RoutedEventArgs e) { SpotifyClient.SignOut(); MusicHub.Reset(); UpdateSpotifyStatus("Signed out."); }

        private void UpdateListenBrainzToken() => ListenBrainzTokenStatus.Text = Options?.HasListenBrainzToken == true ? "A user token is saved." : "No user token saved.";
        private void SaveListenBrainzToken_Click(object sender,RoutedEventArgs e)
        {
            if (Options == null) return;
            Options.ListenBrainzToken = ListenBrainzTokenBox.Password; ListenBrainzTokenBox.Clear(); MusicHub.Invalidate(MusicSourceKind.ListenBrainz); UpdateListenBrainzToken();
        }
        private void ForgetListenBrainzToken_Click(object sender,RoutedEventArgs e) { if (Options == null) return; Options.ListenBrainzToken = null; MusicHub.Invalidate(MusicSourceKind.ListenBrainz); UpdateListenBrainzToken(); }
        private async void TestListenBrainz_Click(object sender,RoutedEventArgs e)
        {
            try
            {
                ListenBrainzStatus.Text = "Asking ListenBrainz...";
                var state = await ListenBrainzClient.ReadAsync(Options);
                MusicHub.Invalidate(MusicSourceKind.ListenBrainz);
                ListenBrainzStatus.Text = state.Status ?? (state.HasSong ? (state.IsRecent ? "Last listen: " : "Now playing: ") + Describe(state) : "Connected. Nothing is playing now.");
            }
            catch (Exception ex) { ListenBrainzStatus.Text = ex.Message; }
        }

        private async void TestLastFm_Click(object sender,RoutedEventArgs e)
        {
            try
            {
                LastFmStatus.Text = "Asking Last.fm...";
                var state = await LastFmClient.ReadAsync(Options);
                MusicHub.Invalidate(MusicSourceKind.LastFm);
                LastFmStatus.Text = state.Status ?? (state.HasSong ? (state.IsRecent ? "Last scrobbled: " : "Now playing: ") + Describe(state) : "Connected. Nothing is playing now.");
            }
            catch (Exception ex) { LastFmStatus.Text = ex.Message; }
        }
    }
}
