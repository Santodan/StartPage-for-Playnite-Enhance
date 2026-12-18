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
    // Step 25.12: Glass (the dashboard background, blurred, under a tint) and a plain color; appended, saved as numbers.
    public enum ShelfPopupMedia { Trailer, BackgroundImage, Glass, Color }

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

        // Step 25.12: every popup option lives in Popup (a shelf can have its own copy). These three are the step 25.7
        // names, kept so older widgets load (and are saved) with the same values.
        private ShelfPopupSettings popup;
        public ShelfPopupSettings Popup { get => popup ?? (popup = new ShelfPopupSettings()); set => SetValue(ref popup, value ?? new ShelfPopupSettings()); }
        public double TrailerVolume { get => Popup.Volume; set { Popup.Volume = value; OnPropertyChanged(); } }
        public ShelfPopupMedia PopupMedia { get => Popup.Media; set { Popup.Media = value; OnPropertyChanged(); } }
        public double PopupImageOpacity { get => Popup.ImageOpacity; set { Popup.ImageOpacity = value; OnPropertyChanged(); } }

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
