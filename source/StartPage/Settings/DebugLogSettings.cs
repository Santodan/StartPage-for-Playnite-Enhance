using LandingPage;

namespace LandingPage.Settings
{
    // Step 26.2 (owner request): what the debug log gathers. Errors, warnings and lifecycle lines are always written.
    public sealed class DebugLogSettings : ObservableObjectExt
    {
        private bool pages = true, library = true, menus = true, memory = true;
        // Startup, page switches, transitions and widget loading.
        public bool Pages { get => pages; set => SetValue(ref pages, value); }
        // Library searches, shelves, statistics and achievement lists.
        public bool Library { get => library; set => SetValue(ref library, value); }
        // How long menus, hovering and the mouse have to wait.
        public bool Menus { get => menus; set => SetValue(ref menus, value); }
        // Memory in use, after every page switch and once a minute.
        public bool Memory { get => memory; set => SetValue(ref memory, value); }
    }
}
