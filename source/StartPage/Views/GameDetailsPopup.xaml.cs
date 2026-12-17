using LandingPage.Models;
using Playnite.SDK.Controls;
using Playnite.SDK.Plugins;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace LandingPage.Views
{
    /// <summary>
    /// Interaktionslogik für GameDetailsPopup.xaml
    /// </summary>
    public partial class GameDetailsPopup : Popup
    {   
        public double Volume
        {
            get { return (double)GetValue(VolumeProperty); }
            set { SetValue(VolumeProperty, value); }
        }

        // Using a DependencyProperty as the backing store for Volume.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty VolumeProperty =
            DependencyProperty.Register("Volume", typeof(double), typeof(GameDetailsPopup), new PropertyMetadata(0.0));



        // Step 25.7: trailer or background image only, and the background image opacity (set by the shelf widget).
        public static readonly DependencyProperty ShowTrailerProperty = DependencyProperty.Register("ShowTrailer", typeof(bool), typeof(GameDetailsPopup), new PropertyMetadata(true, (s, e) => ((GameDetailsPopup)s).UpdateTrailer()));
        public bool ShowTrailer { get => (bool)GetValue(ShowTrailerProperty); set => SetValue(ShowTrailerProperty, value); }
        public static readonly DependencyProperty ImageOpacityProperty = DependencyProperty.Register("ImageOpacity", typeof(double), typeof(GameDetailsPopup), new PropertyMetadata(.3));
        public double ImageOpacity { get => (double)GetValue(ImageOpacityProperty); set => SetValue(ImageOpacityProperty, value); }

        // Background image only: hide the player and give it no game, so no trailer is loaded or heard.
        private void UpdateTrailer()
        {
            VideoHost.Visibility = ShowTrailer ? Visibility.Visible : Visibility.Collapsed;
            if (VideoLoaderControl_NoControls_Sound.Content is PluginUserControl control)
                control.GameContext = ShowTrailer && DataContext is GameModel model ? model.Game : null;
            if (!ShowTrailer && Player is MediaElement element) { element.Volume = 0; element.IsMuted = true; }
        }

        public MediaElement Player { get; private set; }

        public GameDetailsPopup()
        {
            InitializeComponent();
            DataContextChanged += GameDetailsPopup_DataContextChanged;
            var loader = LandingPageExtension.Instance.PlayniteApi.Addons.Plugins.FirstOrDefault(p => p.Id == Guid.Parse("705fdbca-e1fc-4004-b839-1d040b8b4429"));
            if (loader is GenericPlugin plugin)
            {
                var player = plugin.GetGameViewControl(new GetGameViewControlArgs { Mode = Playnite.SDK.ApplicationMode.Desktop, Name = "VideoLoaderControl_NoControls_Sound" });
                VideoLoaderControl_NoControls_Sound.Content = player;
                Player = player.FindName("player") as MediaElement;
            }
        }

        // Step 25.11 (owner report: the details popup was slow): the trailer follows the game only once the mouse rests on it,
        // so sweeping across a shelf does not start loading a video for every game passed (the popup stays open between games).
        public const int TrailerDelayMs = 250;
        private System.Windows.Threading.DispatcherTimer trailerTimer;
        public int TrailerSwitches { get; private set; }

        private void GameDetailsPopup_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (!(VideoLoaderControl_NoControls_Sound.Content is PluginUserControl)) return;
            if (!IsOpen) { ApplyTrailerGame(); return; }
            if (trailerTimer == null)
            {
                trailerTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TrailerDelayMs) };
                trailerTimer.Tick += (s, args) => { trailerTimer.Stop(); ApplyTrailerGame(); };
            }
            trailerTimer.Stop(); trailerTimer.Start();
        }

        private void ApplyTrailerGame()
        {
            if (!(VideoLoaderControl_NoControls_Sound.Content is PluginUserControl control)) return;
            var game = DataContext is GameModel model && ShowTrailer ? model.Game : null;
            if (ReferenceEquals(control.GameContext, game)) return;
            control.GameContext = game; ++TrailerSwitches;
        }

        // The popup moves with the hovered game while it stays open (WPF only places it again when an offset changes).
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            if (e.Property == PlacementTargetProperty && IsOpen)
            {
                var offset = HorizontalOffset;
                HorizontalOffset = offset + 0.01; HorizontalOffset = offset;
            }
        }


        private void Description_Closed(object sender, EventArgs e)
        {
            if (Player is MediaElement element)
            {
                element.Volume = 0;
                element.IsMuted = element.Volume <= 0;
            }
            // Step 25.11: no forced garbage collection here any more (it froze Playnite on a quarter of the closes).
            trailerTimer?.Stop();
        }

        private void Popup_Opened(object sender, EventArgs e)
        {
            if (Player is MediaElement element && ShowTrailer)
            {
                element.Volume = Math.Pow(Volume, 2);
                element.IsMuted = element.Volume <= 0; 
            }
        }
    }
}
