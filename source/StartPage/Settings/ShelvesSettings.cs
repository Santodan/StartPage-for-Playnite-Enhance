using LandingPage.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LandingPage.Settings
{
    // Step 25.7 (owner request): what the game details popup shows behind the details: the trailer (Extra Metadata Loader)
    // over the faded background image, as before, or the background image only (no video is loaded).
    public enum ShelfPopupMedia { Trailer, BackgroundImage }

    public class ShelvesSettings : ObservableObject
    {
        public int TTL { get; set; } = 5;

        private ObservableCollection<ShelveProperties> shelveProperties = new ObservableCollection<ShelveProperties>();
        public ObservableCollection<ShelveProperties> ShelveProperties { get => shelveProperties; set => SetValue(ref shelveProperties, value); }

        private bool horizontalLabels = false;
        public bool HorizontalLabels { get => horizontalLabels; set => SetValue(ref horizontalLabels, value); }

        private bool showDetails = true;
        public bool ShowDetails { get => showDetails; set => SetValue(ref showDetails, value); }

        private bool showTitleOnCover = true;
        public bool ShowTitleOnCover { get => showTitleOnCover; set => SetValue(ref showTitleOnCover, value); }

        private bool skipGamesInPreviousShelves = false;
        public bool SkipGamesInPreviousShelves { get => skipGamesInPreviousShelves; set => SetValue(ref skipGamesInPreviousShelves, value); }

        private double maxCoverWidth = 140;
        public double MaxCoverWidth { get => maxCoverWidth; set { SetValue(ref maxCoverWidth, value); } }

        private double trailerVolume = 0;
        public double TrailerVolume { get => trailerVolume; set { SetValue(ref trailerVolume, value); } }

        private ShelfPopupMedia popupMedia = ShelfPopupMedia.Trailer;
        public ShelfPopupMedia PopupMedia { get => popupMedia; set => SetValue(ref popupMedia, Enum.IsDefined(typeof(ShelfPopupMedia), value) ? value : ShelfPopupMedia.Trailer); }

        // Opacity of the background image behind the popup's details (0.3 = the original look).
        private double popupImageOpacity = .3;
        public double PopupImageOpacity { get => popupImageOpacity; set => SetValue(ref popupImageOpacity, double.IsNaN(value) || double.IsInfinity(value) ? .3 : Math.Max(0, Math.Min(1, value))); }

        private bool showNotInstalledIndicator = false;
        public bool ShowNotInstalledIndicator { get => showNotInstalledIndicator; set => SetValue(ref showNotInstalledIndicator, value); }

        private bool showInstalledIndicator = false;
        public bool ShowInstalledIndicator { get => showInstalledIndicator; set => SetValue(ref showInstalledIndicator, value); }

        // Step 25.2: where the shelves sit in the widget and the space between them.
        private System.Windows.VerticalAlignment shelfAlignment = System.Windows.VerticalAlignment.Bottom;
        public System.Windows.VerticalAlignment ShelfAlignment { get => shelfAlignment; set => SetValue(ref shelfAlignment, value); }

        private double shelfSpacing = 0;
        public double ShelfSpacing { get => shelfSpacing; set => SetValue(ref shelfSpacing, double.IsNaN(value) || double.IsInfinity(value) ? 0 : Math.Max(0, Math.Min(100, value))); }

        public ShelvesSettings()
        {

        }

        public ShelvesSettings(LandingPageSettings landingPageSettings)
        {
            showDetails = landingPageSettings.ShowDetails;
            showTitleOnCover = landingPageSettings.ShowTitleOnCover;
            skipGamesInPreviousShelves = landingPageSettings.SkipGamesInPreviousShelves;
            maxCoverWidth = landingPageSettings.MaxCoverWidth;
        }
    }
}
