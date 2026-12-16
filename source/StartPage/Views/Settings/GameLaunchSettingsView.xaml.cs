using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using LandingPage.Controls;
using LandingPage.Settings;
using LandingPage.Utils;

namespace LandingPage.Views.Settings
{
    // Step 25.9: extension settings > Extensions > Splash Plus (game launch hand-over, launch effect, after the game).
    public partial class GameLaunchSettingsView : UserControl
    {
        private LaunchEffectOverlay preview;

        public GameLaunchSettingsView()
        {
            InitializeComponent();
            Loaded += (sender,args) => { GameLaunchCoordinator.Changed -= LaunchChanged; GameLaunchCoordinator.Changed += LaunchChanged; Refresh(); };
            Unloaded += (sender,args) => { GameLaunchCoordinator.Changed -= LaunchChanged; StopPreview(); };
        }

        private GameLaunchSettings Options => DataContext as GameLaunchSettings;

        private void LaunchChanged(object sender,EventArgs args) => Dispatcher.BeginInvoke(new Action(Refresh));

        private void Refresh()
        {
            SplashPlusStatus.Text = GameLaunchCoordinator.SplashPlusStatus();
            var lines = GameLaunchCoordinator.History.Reverse().Take(8).ToList();
            HistoryText.Text = lines.Count == 0 ? "No game started since Playnite started." : string.Join(Environment.NewLine,lines);
        }

        private void Reset_Click(object sender,RoutedEventArgs e) => Options?.ResetOptions();

        private void SplashPlusLink_RequestNavigate(object sender,System.Windows.Navigation.RequestNavigateEventArgs e)
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true }); }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Opening the Splash Plus page failed."); }
            e.Handled = true;
        }

        // Plays the effect on the sample dashboard below, holds it briefly, then fades it out.
        private async void Preview_Click(object sender,RoutedEventArgs e)
        {
            try
            {
                var options = Options; if (options == null) return;
                if (!options.HasEffect) { PreviewStatus.Text = "Choose an effect to preview."; return; }
                StopPreview();
                var game = SampleGame();
                var overlay = preview = new LaunchEffectOverlay();
                overlay.Configure(options,PreviewScene,GameLaunchCoordinator.ResolveFile?.Invoke(game?.BackgroundImage),GameLaunchCoordinator.ResolveFile?.Invoke(game?.CoverImage),
                    options.FormatLaunchText(game?.Name ?? "Example game",game?.Platforms?.FirstOrDefault()?.Name ?? "PC","Shelf"));
                if (!overlay.Show(PreviewScene)) { PreviewStatus.Text = "The preview could not be shown."; preview = null; return; }
                PreviewStatus.Text = "Playing the launch effect" + (game != null ? " with " + game.Name : string.Empty) + ".";
                await overlay.PlayInAsync(options,options.EffectMs);
                await GameLaunchCoordinator.UiDelay(900);
                if (!ReferenceEquals(preview,overlay)) return;
                await overlay.CloseAsync(options.EffectExitMs);
                if (ReferenceEquals(preview,overlay)) preview = null;
                PreviewStatus.Text = "Preview finished.";
            }
            catch (Exception ex) { StopPreview(); PreviewStatus.Text = ex.Message; }
        }

        private void StopPreview() { preview?.Remove(); preview = null; }

        // A random installed game with a background, for the artwork effect and the text.
        private static Playnite.SDK.Models.Game SampleGame()
        {
            try
            {
                var games = LandingPageExtension.Instance?.PlayniteApi?.Database?.Games; if (games == null) return null;
                var list = games.Where(game => !string.IsNullOrEmpty(game.BackgroundImage)).Take(200).ToList();
                if (list.Count == 0) list = games.Take(50).ToList();
                return list.Count == 0 ? null : list[new Random().Next(list.Count)];
            }
            catch (Exception) { return null; }
        }
    }
}
