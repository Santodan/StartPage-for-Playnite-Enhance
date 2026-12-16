using System;
using Newtonsoft.Json;

namespace LandingPage.Settings
{
    // Step 25.10: which game an extension element shows.
    // DashboardDefault (step 25.10): follow Extension settings > General > Game widgets.
    public enum ExtensionGameSource { HoveredOrSelected, Selected, Hovered, LastPlayed, DashboardDefault }

    // Step 25.10: the Extension element widget: another extension's theme element (Extra Metadata Loader's trailer,
    // HowLongToBeat's progress bar, Steam news, screenshots, UniPlaySong's player...) shown for a game.
    public sealed class ExtensionElementSettings : ObservableObjectExt
    {
        private static int Limit(int value,int min,int max) => Math.Max(min,Math.Min(max,value));

        private Guid extensionId;
        public Guid ExtensionId { get => extensionId; set => SetValue(ref extensionId,value); }
        private string elementName = string.Empty;
        public string ElementName { get => elementName; set => SetValue(ref elementName,(value ?? string.Empty).Trim()); }
        private ExtensionGameSource source = ExtensionGameSource.DashboardDefault;
        public ExtensionGameSource Source { get => source; set => SetValue(ref source,Enum.IsDefined(typeof(ExtensionGameSource),value) ? value : ExtensionGameSource.DashboardDefault); }
        // Hovered sources wait this long before switching game (moving across a shelf does not rebuild the element each time).
        private int hoverDelayMs = 300;
        public int HoverDelayMs { get => hoverDelayMs; set => SetValue(ref hoverDelayMs,Limit(value,0,3000)); }
        private bool keepLastHovered = true;
        public bool KeepLastHovered { get => keepLastHovered; set => SetValue(ref keepLastHovered,value); }
        private double zoom = 1;
        public double Zoom { get => zoom; set => SetValue(ref zoom,double.IsNaN(value) ? 1 : Math.Max(.5,Math.Min(3,value))); }
        private bool stretch = true;
        public bool Stretch { get => stretch; set => SetValue(ref stretch,value); }
        private bool showGameName;
        public bool ShowGameName { get => showGameName; set => SetValue(ref showGameName,value); }
        private bool showMessages = true;
        public bool ShowMessages { get => showMessages; set => SetValue(ref showMessages,value); }

        [JsonIgnore] public bool HasElement => extensionId != Guid.Empty && !string.IsNullOrEmpty(elementName);

        public void ResetOptions()
        {
            Source = ExtensionGameSource.DashboardDefault; HoverDelayMs = 300; KeepLastHovered = true; Zoom = 1; Stretch = true; ShowGameName = false; ShowMessages = true;
        }
    }
}
