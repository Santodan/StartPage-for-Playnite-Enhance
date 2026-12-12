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

        private void GameDetailsPopup_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (VideoLoaderControl_NoControls_Sound.Content is PluginUserControl control)
            {
                if (DataContext is GameModel model && ShowTrailer)
                {
                    control.GameContext = model.Game;
                } else
                {
                    control.GameContext = null;
                }

            }
        }

        static readonly Random rng = new Random();

        private void Description_Closed(object sender, EventArgs e)
        {
            if (Player is MediaElement element)
            {
                element.Volume = 0;
                element.IsMuted = element.Volume <= 0;
            }
            if (rng.NextDouble() <= 0.25)
            {
                GC.Collect();
            }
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
