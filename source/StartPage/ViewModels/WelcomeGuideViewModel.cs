using System;
using System.Collections.Generic;
using System.Linq;
using LandingPage.Controls;
using LandingPage.Models;
using LandingPage.Settings;

namespace LandingPage.ViewModels
{
    public enum GuideStep { Welcome, Topics, Extensions, Widgets, Layout, Pages, Look, Motion, Settings, Sidebar, Results, Choose, Finished, Reset }

    public sealed class GuideOption : ObservableObject
    {
        private readonly GuideQuestion question;
        private bool isSelected;
        internal GuideOption(GuideQuestion question, string title, string text, object value) { this.question = question; Title = title; Text = text; Value = value; }
        private string title;
        public string Title { get => title; internal set => SetValue(ref title, value); }
        private bool isShown = true;
        public bool IsShown { get => isShown; internal set => SetValue(ref isShown, value); }
        private string text;
        public string Text { get => text; internal set => SetValue(ref text, value); }
        public object Value { get; }
        // Theme choices show a color sample.
        public DashboardTheme Theme { get; internal set; }
        public bool HasTheme => Theme != null;
        public bool IsSelected
        {
            get => isSelected;
            // A single choice stays selected when it is clicked again; the binding is refreshed so the card does not look off.
            set { if (!value && !question.Multiple && isSelected) { OnPropertyChanged(); question.Reselected?.Invoke(this); return; } SetValue(ref isSelected, value); if (value) question.Selected(this); else if (question.Multiple) question.Unselected(); }
        }
        internal void Clear() => Set(false);
        // Without telling the question.
        internal void Set(bool value) { if (isSelected == value) return; isSelected = value; OnPropertyChanged(nameof(IsSelected)); }
    }

    public sealed class GuideQuestion : ObservableObject
    {
        private bool isShown = true;
        public bool IsShown { get => isShown; internal set => SetValue(ref isShown, value); }
        private string title, hint, name;
        public string Title { get => title; internal set => SetValue(ref title, value); }
        public string Hint { get => hint; internal set => SetValue(ref hint, value); }
        // The pages the user fills have a name that can be typed over; null follows what is on the page.
        public bool HasName { get; internal set; }
        internal string AutomaticName { get; set; }
        internal bool HasOwnName => !string.IsNullOrWhiteSpace(name);
        public string Name { get => name ?? AutomaticName; set { if (value == Name) return; name = value; OnPropertyChanged(); Renamed?.Invoke(); Answered?.Invoke(this); } }
        internal string PageName => HasOwnName ? name.Trim() : AutomaticName;
        internal void NameChanged() => OnPropertyChanged(nameof(Name));
        internal Action Renamed { get; set; }
        public bool Multiple { get; internal set; }
        public List<GuideOption> Options { get; } = new List<GuideOption>();
        internal GuideOption Add(string title, string text, object value, bool selected = false)
        {
            var option = new GuideOption(this, title, text, value); Options.Add(option);
            if (selected) option.IsSelected = true;
            return option;
        }
        internal Action Changed { get; set; }
        // The chosen card of a single choice was pressed again.
        internal Action<GuideOption> Reselected { get; set; }
        internal void Selected(GuideOption chosen) { if (!Multiple) foreach (var option in Options) if (!ReferenceEquals(option, chosen)) option.Clear(); Changed?.Invoke(); Answered?.Invoke(this); }
        internal void Unselected() { Changed?.Invoke(); Answered?.Invoke(this); }
        // After every answer, for the still previews.
        internal event Action<GuideQuestion> Answered;
        internal IEnumerable<GuideOption> Chosen => Options.Where(option => option.IsSelected);
        // The answer can be shown in the preview above the questions (GuideMotionPreview).
        public bool CanPreview { get; internal set; }
        internal object Value => Options.FirstOrDefault(option => option.IsSelected)?.Value;
    }

    // Step 25.16: the state of the welcome guide (steps, questions, answers and suggestions). It changes nothing by itself:
    // StartPageViewModel.ApplyGuideTemplateAsync and ResetEverythingAsync do, when the user presses their buttons.
    public sealed class WelcomeGuideViewModel : ObservableObject
    {
        private readonly StartPageViewModel dashboard;
        private readonly GuideQuestion topics, style, arrangement, shelfLook, theme, background, extensions, newsLook, newsOpens, screenshotsLook, trailerSound, timesLook, wrappedPeriod, musicLook, place, sidebarButtons, menuButton, sidebarLook, sidebarDisplay, sidebarExtras, pageList, picture, intro, starting, pageChange, clip, follow, toggles;
        // One question for each page the user can fill, and what those pages can show.
        private const int MaxPages = 16;
        private readonly List<GuideQuestion> pageContents = new List<GuideQuestion>();
        private int pageCount;
        private bool pagesEdited;
        private readonly OwnFile pictureFile, introFile, clipFile;
        // What "keep it" means as an answer.
        private static readonly object keepSidebar = new object();
        private static readonly object ownClip = new object();

        public WelcomeGuideViewModel(StartPageViewModel dashboard)
        {
            this.dashboard = dashboard;
            topics = new GuideQuestion { Title = "What would you like to see?", Hint = "Pick as many as you like.", Multiple = true };
            topics.Add("Continue playing", "The games you played last, ready to start again", GuideInterests.Continue, true);
            topics.Add("Browse my library", "A searchable list of your games with their details", GuideInterests.Library);
            topics.Add("Find something to play", "Games you have not played yet and a random pick", GuideInterests.Discover);
            topics.Add("Achievements", AchievementsText(), GuideInterests.Achievements);
            topics.Add("Statistics", "Totals, playtime, genres, completion and more charts", GuideInterests.Statistics);

            style = new GuideQuestion { Title = "How do you use Playnite?" };
            style.Add("At my desk", "Mouse and keyboard, a balanced page", GuideStyle.Desktop, true);
            style.Add("Like a game launcher", "The game list is always on the left", GuideStyle.Launcher);
            style.Add("From the couch", "Larger text and wide cards, readable from a distance", GuideStyle.Couch);
            arrangement = new GuideQuestion { Title = "One page or several?" };
            arrangement.Add("Everything on one page", "See it all at a glance", GuideArrangement.SinglePage, true);
            arrangement.Add("A page for each topic", "Calmer pages you switch between", GuideArrangement.PagePerTopic);
            arrangement.Add("I choose the pages", "You pick what goes on each page next", GuideArrangement.Own);

            shelfLook = new GuideQuestion { Title = "How should your games be shown?", Hint = "For the games you continue or have not played yet. Every shelf can be changed later." };
            shelfLook.Add("Side by side", "A row of covers, or wide pictures from the couch", GuideShelfLook.Row, true);
            shelfLook.Add("A stack of banners", "One large picture with the next games behind it, to flip through", GuideShelfLook.Stack);

            theme = new GuideQuestion { Title = "And which look do you like?", Hint = "Every color can be changed later." };
            theme.Add("My Playnite theme", "Keeps your theme's colors", null, true);
            void Theme(DashboardTheme value, string name, string text) => theme.Add(name, text, value).Theme = value;
            Theme(DashboardThemes.Glass(), "Glass", "Frosted, see-through panels");
            Theme(DashboardThemes.Material(AdaptiveColors.FallbackSeed, true), "Material You", "Rounded, colors follow the background");
            foreach (var palette in DashboardThemes.Palettes)
                Theme(DashboardThemes.FromPalette(palette.Base, palette.Accent, palette.Light), palette.Name, palette.Light ? "Light panels" : "Dark panels");
            Theme(DashboardThemes.RetroArcade(), "Retro Arcade", "Deep plum with amber highlights");
            Theme(DashboardThemes.HighContrast(), "High Contrast", "Black, white and yellow, no motion");
            background = new GuideQuestion { Title = "What should be behind the widgets?" };
            background.Hint = "The same on every page. It is the shared background in the extension settings under Background.";
            var hasDashboard = HasDashboard;
            if (hasDashboard) background.Add("Keep it as it is", "The background I have now", GuideBackground.Keep, true);
            background.Add("A soft picture", "Blurred, so the widgets stand out", GuideBackground.SoftArtwork, !hasDashboard);
            background.Add("A clear picture", "Almost sharp", GuideBackground.Artwork);
            background.Add("A plain background", "No picture", GuideBackground.Plain);
            picture = new GuideQuestion { Title = "Which picture?" };
            picture.Add("The last played game", "Its background artwork", GuidePicture.LastPlayed, true);
            picture.Add("The game I point at", "Changes with the mouse", GuidePicture.Pointed);
            picture.Add("A random game", "A surprise from the library", GuidePicture.Random);
            pictureFile = new OwnFile(this, picture, picture.Add("My own picture or video", "Choose a file...", GuidePicture.File));
            void ShowPicture() => picture.IsShown = background.Value is GuideBackground value && (value == GuideBackground.SoftArtwork || value == GuideBackground.Artwork);
            background.Changed = ShowPicture; ShowPicture();

            var current = dashboard.Settings.Settings;
            // The examples StartPage has, the user's saved presets, or the user's own files.
            intro = new GuideQuestion { Title = "What should play while Playnite starts?", Hint = "It covers Playnite until the dashboard is ready. A click or key skips it.", CanPreview = true };
            var keepIntro = hasDashboard || current.StartupIntro.Enabled;
            if (keepIntro) intro.Add("Keep it as it is", current.StartupIntro.Enabled ? "The intro I have now" : "No intro, as now", GuideIntro.Keep, true);
            intro.Add("Nothing", "Straight to Playnite", GuideIntro.None, !keepIntro);
            if (StartupIntroSettings.BundledLogoIntro != null) intro.Add("The StartPage logo", "An animated logo that comes with StartPage", GuideIntro.Logo);
            foreach (var example in ExampleMedia.Intros()) intro.Add(example.Name, example.Text, example);
            introFile = new OwnFile(this, intro, intro.Add("My own picture or video", "Choose a file...", GuideIntro.File));

            starting = new GuideQuestion { Title = "How should the dashboard appear?", Hint = "The first time you open StartPage after starting Playnite.", CanPreview = true };
            if (current.DashboardRespectWindowsAnimations && !System.Windows.SystemParameters.ClientAreaAnimation)
                starting.Hint += " Animation effects are turned off in Windows, so this and the page change below stay off unless you pick Animate anyway on the next page.";
            var keepStart = hasDashboard || current.StartupAnimation.IsEnabled;
            if (keepStart) starting.Add("Keep it as it is", "The animation I have now", null, true);
            void Start(StartupAnimationEffect effect, string name, string text) => starting.Add(name, text, effect, !keepStart && effect == StartupAnimationEffect.Fade);
            Start(StartupAnimationEffect.None, "At once", "No animation"); Start(StartupAnimationEffect.Fade, "Fade", "Everything fades in");
            Start(StartupAnimationEffect.Rise, "Rise", "Slides up into place"); Start(StartupAnimationEffect.Zoom, "Zoom", "Grows from the middle");
            Start(StartupAnimationEffect.Cascade, "Cascade", "Widgets slide in one by one"); Start(StartupAnimationEffect.Ripple, "Ripple", "Widgets pop up from the middle outwards");
            Start(StartupAnimationEffect.Spotlight, "Spotlight", "A growing circle"); Start(StartupAnimationEffect.Curtain, "Curtain", "Opens from the middle");
            starting.Changed = () => PreviewRequested?.Invoke(starting); starting.Reselected = option => PreviewRequested?.Invoke(starting);

            pageChange = new GuideQuestion { Title = "How should pages change?", Hint = "When you switch to another dashboard page.", CanPreview = true };
            var keepChange = hasDashboard || current.GlobalTransition.Transition != DashboardTransition.Fade;
            if (keepChange) pageChange.Add("Keep it as it is", "The page change I have now", null, true);
            void Change(DashboardTransition effect, int ms, string name, string text) => pageChange.Add(name, text, new GuideTransition { Effect = effect, DurationMs = ms }, !keepChange && effect == DashboardTransition.Fade);
            Change(DashboardTransition.None, 200, "At once", "No animation"); Change(DashboardTransition.Fade, 200, "Fade", "A short fade");
            Change(DashboardTransition.Slide, 260, "Slide", "Pages move sideways"); Change(DashboardTransition.SlideFade, 260, "Slide and fade", "Pages move and fade");
            Change(DashboardTransition.ZoomIn, 260, "Zoom", "The new page grows into view"); Change(DashboardTransition.Wipe, 300, "Wipe", "The new page is uncovered");
            Change(DashboardTransition.Random, 260, "Surprise me", "Another effect every time");
            var gentle = GuideTransition.GentleSlide();
            if (!current.DashboardTransitionPresets.Any(preset => string.Equals(preset?.Name, gentle.Name, StringComparison.OrdinalIgnoreCase))) pageChange.Add(gentle.Name, "A small, soft movement", new GuideTransition { Preset = gentle });
            foreach (var preset in current.DashboardTransitionPresets) if (IsUsable(preset)) pageChange.Add(preset.Name, "Your saved transition", new GuideTransition { Preset = preset });
            pageChange.Changed = () => PreviewRequested?.Invoke(pageChange); pageChange.Reselected = option => PreviewRequested?.Invoke(pageChange);

            clip = new GuideQuestion { Title = "Add a clip to the page change?", Hint = "A GIF or video that plays together with the effect above.", CanPreview = true };
            var keepClip = hasDashboard || current.GlobalTransition.Media.Enabled;
            if (keepClip) clip.Add("Keep it as it is", current.GlobalTransition.Media.Enabled ? "The clip I have now" : "No clip, as now", null, true);
            clip.Add("No clip", "Only the effect", new GuideClip(), !keepClip);
            foreach (var example in ExampleMedia.Transitions()) clip.Add(example.Name, example.Text, new GuideClip { File = example.Path, Placement = example.Placement });
            clipFile = new OwnFile(this, clip, clip.Add("My own GIF or video", "Choose a file...", ownClip));

            follow = new GuideQuestion { Title = "Which game should the widgets show?" };
            follow.Add("The one I point at", "It stays until I point at or select another one", GameFollowMode.HoveredOrSelected, current.GameFollow.Mode == GameFollowMode.HoveredOrSelected);
            follow.Add("The one I select", "Nothing changes until I click a game", GameFollowMode.Selected, current.GameFollow.Mode == GameFollowMode.Selected);
            // Only for whoever chose it before; it is empty while the mouse is elsewhere.
            if (current.GameFollow.Mode == GameFollowMode.Hovered) follow.Add("Only the one I point at", "As it is now", GameFollowMode.Hovered, true);
            toggles = new GuideQuestion { Title = "Anything else?", Hint = "What is on now is checked. Starting with StartPage takes effect the next time Playnite starts.", Multiple = true };
            void Toggle(GuideToggles value, string name, string text) => toggles.Add(name, text, value, (GuideSettings.CurrentToggles(current) & value) != 0);
            Toggle(GuideToggles.OpenAtStartup, "Start with StartPage", "Playnite opens on this dashboard");
            Toggle(GuideToggles.Notifications, "Notifications", "Playnite's messages on the dashboard");
            Toggle(GuideToggles.BackgroundEverywhere, "Background everywhere", "Also behind the library and other views");
            // Only where it matters: Windows has its animation effects off, or StartPage already ignores that.
            if (!System.Windows.SystemParameters.ClientAreaAnimation || !current.DashboardRespectWindowsAnimations) Toggle(GuideToggles.AlwaysAnimate, "Animate anyway", "Also while Windows has its animation effects off");
            extensions = new GuideQuestion { Title = "Which of your extensions should be on the dashboard?", Multiple = true };
            var missing = new List<string>();
            void Extension(GuideExtensions value, string title, string text, string needs)
            {
                if (dashboard.IsGuideExtensionInstalled(value)) extensions.Add(title, text, value, true); else missing.Add(needs);
            }
            Extension(GuideExtensions.Trailers, "Trailers", "Small on the home page and large on their own page, from Extra Metadata Loader", "Extra Metadata Loader (trailers)");
            Extension(GuideExtensions.Screenshots, "Screenshots", "A slideshow and a page of the game's pictures, from your screenshots extension", "Screenshot Utilities (screenshots)");
            Extension(GuideExtensions.HowLongToBeat, "How long to beat", "The game's times against your playtime, and HowLongToBeat's own widget", "HowLongToBeat (game length)");
            Extension(GuideExtensions.News, "Steam news", "The news of your Steam games and how many people are playing", "Steam News and Players Viewer (news)");
            Extension(GuideExtensions.Activity, "Activity", "Your week, playtime per day, streaks and charts of each game, from GameActivity", "GameActivity (weekly activity)");
            Extension(GuideExtensions.Wrapped, "Playnite Wrapped", "Your year, month and week in games", "Playnite Wrapped (your year in games)");
            Extension(GuideExtensions.Music, "Music", "The song that is playing, a visualizer and recent tracks, from UniPlaySong", "UniPlaySong (music)");
            // Extensions with their own widgets fill pages of their own, so they are not chosen beforehand.
            foreach (var provider in dashboard.GuideProviders())
                extensions.Add(provider.Name, (provider.Pages().Count == 1 ? "A page" : provider.Pages().Count + " pages") + " with " + (provider.Views.Count == 1 ? "its own widget: " : provider.Views.Count + " of its own widgets: ")
                    + string.Join(", ", provider.Views.Take(5).Select(view => view.Name)) + (provider.Views.Count > 5 ? "..." : ""), provider);
            extensions.Hint = "These were found in your Playnite. Pick any, or none." + (missing.Count > 0 ? " StartPage also works with extensions you do not have: " + string.Join(", ", missing) + "." : "");

            // Step 25.18 (owner request): how their widgets look. Each is asked only for an extension that is picked.
            newsLook = new GuideQuestion { Title = "How should Steam news look?" };
            newsLook.Add("Picture and text", "One item at a time, with its picture beside it", (SteamNewsLayout.Hub, false), true);
            newsLook.Add("Card", "One item at a time, with its picture on top", (SteamNewsLayout.Card, false));
            newsLook.Add("Headlines", "A list of the latest titles", (SteamNewsLayout.List, false));
            newsLook.Add("Whole article", "Read it on the dashboard, with all its pictures", (SteamNewsLayout.Hub, true));
            newsOpens = new GuideQuestion { Title = "Where should a news item open?" };
            newsOpens.Add("In Playnite", "In a window of its own", SteamNewsOpen.PlayniteWindow, true);
            newsOpens.Add("In my browser", "On Steam's website", SteamNewsOpen.Browser);
            newsOpens.Add("In Steam", "In the Steam app", SteamNewsOpen.Steam);
            screenshotsLook = new GuideQuestion { Title = "How should screenshots look?" };
            screenshotsLook.Add("A mix", "A slideshow on the home page, all pictures on their own page", null, true);
            screenshotsLook.Add("Slideshow", "One at a time, everywhere", ScreenshotLayout.Slideshow);
            screenshotsLook.Add("Strip", "A large picture over a row of small ones", ScreenshotLayout.Strip);
            screenshotsLook.Add("Grid", "All of them side by side", ScreenshotLayout.Grid);
            trailerSound = new GuideQuestion { Title = "Should trailers have sound?" };
            trailerSound.Add("Silent", "They play without sound", false, true);
            trailerSound.Add("With sound", "At half volume", true);
            timesLook = new GuideQuestion { Title = "How should How long to beat look?" };
            timesLook.Add("Rows", "Each time with a bar of your playtime", HltbLayout.Rows, true);
            timesLook.Add("Tiles", "Each time in a box of its own", HltbLayout.Tiles);
            timesLook.Add("Compact", "Small, for little space", HltbLayout.Compact);
            wrappedPeriod = new GuideQuestion { Title = "Which Playnite Wrapped goes on the home page?", Hint = "The Wrapped page always shows all three." };
            wrappedPeriod.Add("My year", "Since January", WrappedPeriod.Year, true);
            wrappedPeriod.Add("My month", "This month", WrappedPeriod.Month);
            wrappedPeriod.Add("My week", "This week", WrappedPeriod.Week);
            musicLook = new GuideQuestion { Title = "How should the song on the home page look?", Hint = "The Music page always shows a large card." };
            musicLook.Add("Row", "A small cover beside the title", NowPlayingLayout.Row, true);
            musicLook.Add("Card", "The cover on top, the title below", NowPlayingLayout.Card);
            void ShowWidgetQuestions()
            {
                foreach (var item in new[] { (newsLook, GuideExtensions.News), (newsOpens, GuideExtensions.News), (screenshotsLook, GuideExtensions.Screenshots), (trailerSound, GuideExtensions.Trailers), (timesLook, GuideExtensions.HowLongToBeat), (wrappedPeriod, GuideExtensions.Wrapped), (musicLook, GuideExtensions.Music) })
                    item.Item1.IsShown = (PickedExtensions & item.Item2) != 0;
                OnPropertyChanged(nameof(Progress));
            }
            extensions.Changed = ShowWidgetQuestions; ShowWidgetQuestions();

            place = new GuideQuestion { Title = "Where do you want Playnite's sidebar?", Hint = "The bar with the Library and StartPage buttons. Your Playnite settings are not changed." };
            var customized = dashboard.HasCustomSidebar;
            if (customized) place.Add("Keep it as it is", "Do not touch the sidebar I have now", keepSidebar, true);
            place.Add("The default place", "Where your Playnite settings put it", SidebarPlacement.Playnite, !customized);
            place.Add("Left", "", SidebarPlacement.Left); place.Add("Right", "", SidebarPlacement.Right);
            place.Add("Top", "The buttons in a row", SidebarPlacement.Top); place.Add("Bottom", "The buttons in a row, like a dock", SidebarPlacement.Bottom);
            sidebarButtons = new GuideQuestion { Title = "Where should its buttons be?", Hint = "All of them together, along the sidebar." };
            sidebarButtons.Add("As my theme places them", "Usually at the start", ButtonsAlignment.Theme, true);
            sidebarButtons.Add("At the start", "At the top, or on the left of a row", ButtonsAlignment.Start);
            sidebarButtons.Add("In the middle", "Centered", ButtonsAlignment.Center);
            sidebarButtons.Add("At the end", "At the bottom, or on the right of a row", ButtonsAlignment.End);
            menuButton = new GuideQuestion { Title = "Where should Playnite's menu button be?", Hint = "The Playnite logo in the sidebar, which opens the main menu." };
            menuButton.Add("Where it is now", "Do not move it", null, true);
            menuButton.Add("At the start edge", "At the top, or on the left of a row", LogoPlacement.Start);
            menuButton.Add("Just before the buttons", "Together with them", LogoPlacement.BeforeButtons);
            menuButton.Add("In the middle of the buttons", "Like a home button", LogoPlacement.Center);
            menuButton.Add("Just after the buttons", "Together with them", LogoPlacement.AfterButtons);
            menuButton.Add("At the end edge", "At the bottom, or on the right of a row", LogoPlacement.End);
            sidebarLook = new GuideQuestion { Title = "How should it look?", Hint = "The dock and the fade use the colors of the look you picked." };
            sidebarLook.Add("My Playnite theme", "As your theme draws it", GuideSidebarStyle.Theme, true);
            sidebarLook.Add("Glass dock", "A floating, rounded, see-through bar", GuideSidebarStyle.GlassDock);
            sidebarLook.Add("Fade", "Blends into the dashboard", GuideSidebarStyle.Fade);
            sidebarDisplay = new GuideQuestion { Title = "When should it show?" };
            sidebarDisplay.Add("Always", "It keeps its own space", SidebarDisplayMode.Visible, true);
            sidebarDisplay.Add("At the window edge", "Slides in when the mouse touches the edge", SidebarDisplayMode.AutoHide);
            // Without its shortcut a hidden sidebar works like the option above.
            if (!string.IsNullOrEmpty(dashboard.SidebarShortcut)) sidebarDisplay.Add("Only when I ask", "Shows and hides with " + dashboard.SidebarShortcut, SidebarDisplayMode.Hidden);
            sidebarExtras = new GuideQuestion { Title = "Any extras?", Hint = "Pick as many as you like, or none. There is more in the extension settings under Sidebar and top bar.", Multiple = true };
            sidebarExtras.Add("Animated buttons", "They grow under the mouse", GuideSidebarExtras.Animate);
            sidebarExtras.Add("Glowing buttons", "A soft glow under the mouse", GuideSidebarExtras.Glow);
            sidebarExtras.Add("Larger buttons", "Easier to hit from a distance", GuideSidebarExtras.Larger);
            sidebarExtras.Add("Everywhere in Playnite", "Also in the library; otherwise only while StartPage is open", GuideSidebarExtras.Everywhere);
            void ShowSidebarQuestions() => sidebarButtons.IsShown = sidebarLook.IsShown = sidebarDisplay.IsShown = sidebarExtras.IsShown = place.Value != keepSidebar;
            place.Changed = ShowSidebarQuestions; ShowSidebarQuestions();
            // Step 25.18 (owner request): what goes on each page.
            var contents = GuideContent.All(extensions.Options.Select(option => option.Value).OfType<GuideProvider>(), dashboard.HowLongToBeatViews(), GuideParts.Installed());
            pageList = new GuideQuestion { Title = "Your pages" };
            for (var index = 0; index < MaxPages; ++index)
            {
                pageList.Add("", "", index, index == 0);
                var page = new GuideQuestion { Multiple = true, HasName = true, Hint = "Pick as many as you like; about six fit well. A page with nothing on it is left out.", IsShown = index == 0 };
                foreach (var item in contents) page.Add(item.Title, item.Text, item);
                page.Changed = () =>
                {
                    pagesEdited = true; Status = null;
                    foreach (var once in page.Chosen.Where(option => ((GuideContent)option.Value).Once))
                        foreach (var other in pageContents.Where(other => other != page)) other.Options.First(option => option.Value == once.Value).Clear();
                    DescribePages();
                };
                page.Renamed = () => { pagesEdited = true; DescribePages(); };
                pageContents.Add(page);
            }
            var addPage = pageList.Add("+ Add a page", "An empty page to fill", -1);
            pageList.Changed = () =>
            {
                if (addPage.IsSelected) { pagesEdited = true; pageList.Options[pageCount++].IsSelected = true; return; }
                DescribePages();
            };
            arrangement.Changed = () => { RefreshPages(); OnPropertyChanged(nameof(Progress)); };
            style.Changed = RefreshPages;
            extensions.Changed = () => { ShowWidgetQuestions(); RefreshPages(); };
            // An answer clears the message about a missing one.
            topics.Changed = () => { Status = null; RefreshPages(); };
            RefreshPages();
            foreach (var question in new[] { topics, extensions, style, arrangement, shelfLook, background, picture, theme, place, sidebarButtons, menuButton, sidebarLook, sidebarDisplay, sidebarExtras, pageList }.Concat(WidgetQuestions).Concat(pageContents)) question.Answered += UpdatePreview;
        }

        // ---- the pages the user fills ----
        private static IEnumerable<GuideContent> OnPage(GuideQuestion page) => page.Chosen.Where(option => option.IsShown).Select(option => (GuideContent)option.Value);
        private int CurrentPage => (int)pageList.Value;

        // Only what belongs to the picked topics and extensions is offered. Until the user changes a page, the pages follow those answers.
        private void RefreshPages()
        {
            var picked = PickedExtensions; var providers = extensions.Chosen.Select(option => option.Value).OfType<GuideProvider>().ToList(); var interests = PickedInterests;
            bool Offered(GuideContent item) => item.Provider != null ? providers.Contains(item.Provider) : item.Extension != GuideExtensions.None ? (picked & item.Extension) != 0 : (interests & item.Interest) == item.Interest;
            foreach (var option in pageContents.SelectMany(page => page.Options)) option.IsShown = Offered((GuideContent)option.Value);
            if (!pagesEdited)
            {
                var pages = GuideContent.Suggest(pageContents[0].Options.Where(option => option.IsShown).Select(option => (GuideContent)option.Value).ToList(), new GuideAnswers { Interests = interests, Style = (GuideStyle)style.Value }).Take(MaxPages).ToList();
                pageCount = pages.Count;
                for (var index = 0; index < MaxPages; ++index) foreach (var option in pageContents[index].Options) option.Set(index < pages.Count && pages[index].Contains(((GuideContent)option.Value).Key));
                foreach (var option in pageList.Options) option.Set(Equals(option.Value, 0));
            }
            DescribePages();
        }

        private void DescribePages()
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var current = CurrentPage;
            for (var index = 0; index < MaxPages; ++index)
            {
                var page = pageContents[index]; var card = pageList.Options[index]; var items = OnPage(page).ToList();
                card.IsShown = index < pageCount; page.IsShown = index == current;
                if (!card.IsShown) continue;
                var name = items.Count == 0 && index > 0 ? "Page " + (index + 1) : GuideContent.PageName(index, items);
                if (names.Contains(name)) name = "Page " + (index + 1);
                page.AutomaticName = name; names.Add(page.PageName); page.NameChanged();
                card.Title = page.PageName; card.Text = items.Count == 0 ? "Empty, so it is left out" : string.Join(", ", items.Select(item => item.Title));
                page.Title = "What should be on \"" + page.PageName + "\"?";
            }
            pageList.Options[MaxPages].IsShown = pageCount < MaxPages;
            // What was picked before but is on no page. The basics are always offered, so they are not missed.
            var used = new HashSet<object>(pageContents.Take(pageCount).SelectMany(OnPage));
            var left = pageContents[0].Options.Where(option => option.IsShown && !used.Contains(option.Value)).Select(option => (GuideContent)option.Value)
                .Where(item => item.Interest != GuideInterests.None || item.Extension != GuideExtensions.None || item.Provider != null).Select(item => item.Title).ToList();
            pageList.Hint = "Choose a page to fill it." + (left.Count > 0 ? " Not on any page: " + string.Join(", ", left) + "." : "");
        }

        private IReadOnlyList<GuidePagePlan> OwnPages => pageContents.Take(pageCount).Select(page => new GuidePagePlan { Name = page.PageName, Keys = OnPage(page).Select(item => item.Key).ToList() }).Where(plan => plan.Keys.Count > 0).ToList();
        private bool ChoosesPages => Equals(arrangement.Value, GuideArrangement.Own);

        // ---- the still previews: the dashboard made so far, a page in the chosen look, a widget, or the sidebar ----
        private DashboardStarterTemplate previewTemplate, lastPreview;
        public DashboardStarterTemplate PreviewTemplate { get => previewTemplate; private set { SetValue(ref previewTemplate, value); OnPropertyChanged(nameof(HasPreviewTemplate)); } }
        public bool HasPreviewTemplate => PreviewTemplate != null;
        private GuideSample sample;
        public GuideSample Sample { get => sample; private set { SetValue(ref sample, value); OnPropertyChanged(nameof(HasSample)); } }
        public bool HasSample => Sample != null;
        private string sampleText;
        public string SampleText { get => sampleText; private set => SetValue(ref sampleText, value); }

        private void UpdatePreview(GuideQuestion answered)
        {
            GuideSample next = null; string words = null; DashboardStarterTemplate made = null;
            try
            {
                if (Step == GuideStep.Topics || Step == GuideStep.Extensions || Step == GuideStep.Layout || Step == GuideStep.Pages) made = PreviewDashboard(answered);
                else if (Step == GuideStep.Choose) made = choosing;
                else if (Step == GuideStep.Look) next = PreviewLook(out words);
                else if (Step == GuideStep.Widgets) next = PreviewWidget(answered, out words);
                else if (Step == GuideStep.Sidebar) next = PreviewSidebar(out words);
            }
            // The guide works without its pictures.
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex, "The welcome guide could not draw a preview."); }
            SampleText = words; Sample = next; PreviewTemplate = made;
        }

        // The first suggestion. It stays on the page that is shown, or goes to a page the answer added.
        private DashboardStarterTemplate PreviewDashboard(GuideQuestion answered)
        {
            var made = topics.Chosen.Any() ? dashboard.GuideSuggestions(Answers).FirstOrDefault() : null; var before = lastPreview;
            if (made == null) return null;
            // The page that is being filled; an empty one is not on the dashboard, so the page before it is shown.
            if (Step == GuideStep.Pages) made.PreviewIndex = Math.Max(0, pageContents.Take(CurrentPage + 1).Count(page => OnPage(page).Any()) - 1);
            else if (before != null)
            {
                var names = made.Profile.Snapshot.Pages.Select(page => page.Name).ToList(); var known = before.Profile.Snapshot.Pages.Select(page => page.Name).ToList();
                var added = answered == topics || answered == extensions ? names.FindIndex(name => !known.Contains(name)) : -1;
                made.PreviewIndex = added >= 0 ? added : Math.Max(0, names.IndexOf(before.PreviewPage?.Name));
            }
            return lastPreview = made;
        }

        private bool HasOwnPicture => picture.IsShown && Equals(picture.Value, GuidePicture.File);
        // A tiny version drawn large looks blurred. A video has no picture here.
        private System.Windows.Media.ImageSource OwnPicture => HasOwnPicture ? Utils.BoundedImage.LoadFile(pictureFile.Path, Equals(background.Value, GuideBackground.SoftArtwork) ? 20 : 480) : null;

        private GuideSample PreviewLook(out string words)
        {
            var look = theme.Chosen.First(); var behind = (GuideBackground)background.Value;
            words = "A sample page. " + (look.Theme == null ? "Your Playnite theme's own colors replace these." : "The " + look.Title + " look.")
                + (behind == GuideBackground.Keep ? " Your background stays as it is now." : behind == GuideBackground.Plain ? " No picture behind the widgets." : HasOwnPicture ? " Your own picture is behind it." : " A game's artwork takes the place of the background.");
            return new GuideSample { Kind = GuideSampleKind.Page, Theme = look.Theme, Background = behind, Picture = OwnPicture };
        }

        private GuideQuestion lastWidget;
        private GuideSample PreviewWidget(GuideQuestion answered, out string words)
        {
            if (answered != null) lastWidget = answered;
            if (lastWidget?.IsShown != true) lastWidget = WidgetQuestions.First(question => question.IsShown);
            var kind = lastWidget == screenshotsLook ? GuideSampleKind.Screenshots : lastWidget == trailerSound ? GuideSampleKind.Trailer : lastWidget == timesLook ? GuideSampleKind.Times
                : lastWidget == wrappedPeriod ? GuideSampleKind.Wrapped : lastWidget == musicLook ? GuideSampleKind.Music : GuideSampleKind.News;
            words = lastWidget.Title + " " + lastWidget.Chosen.First().Title + ". This is a drawn example; choose any card to see its widget here.";
            return new GuideSample { Kind = kind, Background = GuideBackground.Plain, Looks = Answers.Looks };
        }

        private GuideSample PreviewSidebar(out string words)
        {
            var answers = Answers; var settings = dashboard.Settings.Settings; var chrome = dashboard.GuideChrome(answers) ?? settings.PlayniteChrome;
            words = "A sample of Playnite's window. The highlighted button is Playnite's menu button."
                + (chrome.SidebarMode == SidebarDisplayMode.AutoHide ? " The sidebar slides in over the page when the mouse touches the edge." : chrome.SidebarMode == SidebarDisplayMode.Hidden ? " The faint sidebar is hidden until you press its shortcut." : "")
                + (chrome.SidebarStyle == SidebarStyleKind.Theme && !chrome.SidebarFade ? " Your theme draws its own colors and icons." : "");
            return new GuideSample
            {
                Kind = GuideSampleKind.Sidebar, Theme = answers.Theme, Background = answers.Background, Picture = OwnPicture, Chrome = chrome,
                Dock = chrome.SidebarPosition == SidebarPlacement.Playnite ? Utils.PlayniteChrome.ThemeDock : (System.Windows.Controls.Dock)Enum.Parse(typeof(System.Windows.Controls.Dock), chrome.SidebarPosition.ToString())
            };
        }

        private static bool IsUsable(DashboardTransitionPreset preset)
        {
            try { TransitionPresets.Validate(preset); return true; } catch (ArgumentException) { return false; }
        }

        // A card that asks for a file: when it is chosen without one, and when it is pressed again. Cancelling keeps the answer from before.
        private sealed class OwnFile
        {
            private readonly WelcomeGuideViewModel guide;
            private readonly GuideOption card;
            private GuideOption last;
            public string Path { get; private set; }
            public OwnFile(WelcomeGuideViewModel guide, GuideQuestion question, GuideOption card)
            {
                this.guide = guide; this.card = card; last = question.Chosen.First();
                void Answered() { if (question.CanPreview) guide.PreviewRequested?.Invoke(question); }
                question.Changed = () =>
                {
                    var chosen = question.Chosen.FirstOrDefault(); if (chosen == null || ReferenceEquals(chosen, last)) return;
                    if (ReferenceEquals(chosen, card) && Path == null && !Choose()) { last.IsSelected = true; return; }
                    last = chosen; Answered();
                };
                question.Reselected = option => { if (!ReferenceEquals(option, card) || Choose()) Answered(); };
            }
            private bool Choose()
            {
                var path = guide.dashboard.PickBackgroundFile?.Invoke();
                if (string.IsNullOrEmpty(path)) return false;
                if (!System.IO.File.Exists(path) || !Utils.BackgroundMediaFiles.IsSupportedFile(path)) { guide.Status = "This file cannot be used. Choose a picture, GIF or video."; return false; }
                guide.Status = null; Path = System.IO.Path.GetFullPath(path); card.Text = System.IO.Path.GetFileName(path) + " (press again to change)";
                return true;
            }
        }

        // ---- the preview of the intro, startup animation and page change ----
        internal event Action<GuideQuestion> PreviewRequested;
        public bool IsMotion => Step == GuideStep.Motion;
        // The settings the answer would give: StartupIntroSettings, StartupAnimationSettings or PageTransitionSettings.
        internal object PreviewOf(GuideQuestion question)
        {
            var settings = dashboard.Settings.Settings; var answers = Answers.Settings;
            return question == intro ? answers.CreateIntro(settings) : question == starting ? answers.CreateStart(settings) : question == pageChange || question == clip ? (object)answers.CreateTransition(settings) : null;
        }

        private string AchievementsText()
        {
            var installed = new[] { AchievementsProvider.PlayniteAchievements, AchievementsProvider.SuccessStory }.Where(dashboard.IsAchievementsExtensionInstalled).ToList();
            return installed.Count == 0 ? "Recent unlocks and progress (needs SuccessStory or PlayniteAchievements)"
                : "Recent unlocks and progress, from " + (installed.Count == 1 ? installed[0] : dashboard.InstalledAchievementsProvider());
        }

        private GuideStep step;
        public GuideStep Step
        {
            get => step;
            private set
            {
                SetValue(ref step, value); Status = null;
                foreach (var name in new[] { nameof(Questions), nameof(IsWelcome), nameof(IsQuestion), nameof(IsMotion), nameof(IsResults), nameof(IsChoosing), nameof(HasQuestions), nameof(NextCaption), nameof(PreviewTitle), nameof(PreviewHint), nameof(IsFinished), nameof(IsReset), nameof(CanGoBack), nameof(Progress), nameof(Heading), nameof(HasDashboard), nameof(ChangesSettings), nameof(CanUndoSettings) }) OnPropertyChanged(name);
                UpdatePreview(null);
            }
        }
        // The question pages, without the extensions when none was found.
        private IReadOnlyList<GuideStep> Steps => new[] { GuideStep.Topics, GuideStep.Extensions, GuideStep.Widgets, GuideStep.Layout, GuideStep.Pages, GuideStep.Look, GuideStep.Motion, GuideStep.Settings, GuideStep.Sidebar }
            .Where(item => item == GuideStep.Extensions ? extensions.Options.Count > 0 : item == GuideStep.Pages ? ChoosesPages : item != GuideStep.Widgets || WidgetQuestions.Any(question => question.IsShown)).ToList();
        private GuideQuestion[] WidgetQuestions => new[] { newsLook, newsOpens, screenshotsLook, trailerSound, timesLook, wrappedPeriod, musicLook };
        private GuideExtensions PickedExtensions => extensions.Chosen.Where(option => option.Value is GuideExtensions).Aggregate(GuideExtensions.None, (all, option) => all | (GuideExtensions)option.Value);
        private GuideInterests PickedInterests => topics.Chosen.Aggregate(GuideInterests.None, (all, option) => all | (GuideInterests)option.Value);
        private int StepIndex => Steps.TakeWhile(item => item != Step).Count();
        public bool IsWelcome => Step == GuideStep.Welcome;
        public bool IsQuestion => Steps.Contains(Step);
        public bool IsResults => Step == GuideStep.Results;
        public bool IsChoosing => Step == GuideStep.Choose;
        public bool HasQuestions => IsQuestion || IsChoosing;
        public string NextCaption => !IsChoosing ? "Next" : choosingAppend ? "Add as extra pages" : "Use this";
        public string PreviewTitle => IsChoosing ? "The pages of this dashboard" : "Your dashboard so far";
        public string PreviewHint => IsChoosing ? "The arrows show every page, also the ones you leave out." : "It changes with your answers. The end of the guide offers more variants.";
        public bool IsFinished => Step == GuideStep.Finished;
        public bool IsReset => Step == GuideStep.Reset;
        public bool CanGoBack => Step != GuideStep.Welcome && Step != GuideStep.Finished;
        public string Progress => IsQuestion ? "Step " + (StepIndex + 1) + " of " + Steps.Count : string.Empty;
        // There are widgets on the dashboard, so using a layout replaces something and adding pages makes sense.
        public bool HasDashboard => !dashboard.IsDashboardUntouched;

        public string Heading
        {
            get
            {
                switch (Step)
                {
                    case GuideStep.Welcome: return "Welcome to StartPage";
                    case GuideStep.Results: return fromAnswers ? "Your dashboards" : "Ready-made layouts";
                    case GuideStep.Choose: return choosing.Name;
                    case GuideStep.Finished: return "All set";
                    case GuideStep.Reset: return "Reset StartPage";
                    default: return "Set up my dashboard";
                }
            }
        }

        public IReadOnlyList<GuideQuestion> Questions
        {
            get
            {
                switch (Step)
                {
                    case GuideStep.Topics: return new[] { topics };
                    case GuideStep.Extensions: return new[] { extensions };
                    case GuideStep.Widgets: return WidgetQuestions;
                    case GuideStep.Layout: return new[] { style, arrangement, shelfLook };
                    case GuideStep.Pages: return new[] { pageList }.Concat(pageContents).ToList();
                    case GuideStep.Look: return new[] { background, picture, theme };
                    case GuideStep.Motion: return new[] { intro, starting, pageChange, clip };
                    case GuideStep.Settings: return new[] { follow, toggles };
                    case GuideStep.Sidebar: return new[] { place, sidebarButtons, menuButton, sidebarLook, sidebarDisplay, sidebarExtras };
                    case GuideStep.Choose: return new[] { howMany, whichPages };
                    default: return new GuideQuestion[0];
                }
            }
        }

        private bool fromAnswers;
        private IReadOnlyList<DashboardStarterTemplate> suggestions = new DashboardStarterTemplate[0];
        public IReadOnlyList<DashboardStarterTemplate> Suggestions { get => suggestions; private set => SetValue(ref suggestions, value); }
        // The same lists as Dashboard themes > Dashboard layouts: complete dashboards, launcher and individual layouts.
        public StartPageViewModel Dashboard => dashboard;
        public bool HasSuggestions => Suggestions.Count > 0;

        private string status;
        public string Status { get => status; set => SetValue(ref status, value); }
        private bool isBusy;
        public bool IsBusy { get => isBusy; set { SetValue(ref isBusy, value); OnPropertyChanged(nameof(IsReady)); } }
        public bool IsReady => !IsBusy;
        private bool deleteSaved;
        public bool DeleteSaved { get => deleteSaved; set => SetValue(ref deleteSaved, value); }
        private string finishedText;
        public string FinishedText { get => finishedText; set => SetValue(ref finishedText, value); }

        public GuideAnswers Answers => new GuideAnswers
        {
            Interests = PickedInterests,
            Style = (GuideStyle)style.Value, Arrangement = (GuideArrangement)arrangement.Value, Shelf = (GuideShelfLook)shelfLook.Value, Pages = ChoosesPages ? OwnPages : new GuidePagePlan[0],
            Theme = (DashboardTheme)theme.Value, Background = (GuideBackground)background.Value,
            Picture = (GuidePicture)picture.Value, PictureFile = pictureFile.Path, CurrentBackground = dashboard.CurrentBackground(),
            Settings = new GuideSettings
            {
                Intro = intro.Value is GuideIntro kind ? kind : GuideIntro.File, IntroFile = (intro.Value as ExampleMedia)?.Path ?? introFile.Path, Start = (StartupAnimationEffect?)starting.Value, Transition = (GuideTransition)pageChange.Value,
                Clip = clip.Value == ownClip ? new GuideClip { File = clipFile.Path } : (GuideClip)clip.Value, Follow = (GameFollowMode)follow.Value,
                Toggles = toggles.Chosen.Aggregate(GuideToggles.None, (all, option) => all | (GuideToggles)option.Value)
            },
            AchievementsProvider = dashboard.InstalledAchievementsProvider(),
            Extensions = PickedExtensions,
            Looks = new GuideWidgetLooks
            {
                News = (((SteamNewsLayout, bool))newsLook.Value).Item1, FullArticle = (((SteamNewsLayout, bool))newsLook.Value).Item2, NewsOpens = (SteamNewsOpen)newsOpens.Value,
                Screenshots = (ScreenshotLayout?)screenshotsLook.Value, TrailerSound = (bool)trailerSound.Value, Times = (HltbLayout)timesLook.Value, Wrapped = (WrappedPeriod)wrappedPeriod.Value, Music = (NowPlayingLayout)musicLook.Value
            },
            HowLongToBeatViews = dashboard.HowLongToBeatViews(), Elements = GuideParts.Installed(),
            Providers = extensions.Chosen.Select(option => option.Value).OfType<GuideProvider>().ToList(),
            MenuButton = (LogoPlacement?)menuButton.Value,
            Sidebar = place.Value == keepSidebar ? null : new GuideSidebar
            {
                Placement = (SidebarPlacement)place.Value, Alignment = (ButtonsAlignment)sidebarButtons.Value, Style = (GuideSidebarStyle)sidebarLook.Value, Display = (SidebarDisplayMode)sidebarDisplay.Value,
                Extras = sidebarExtras.Chosen.Aggregate(GuideSidebarExtras.None, (all, option) => all | (GuideSidebarExtras)option.Value)
            }
        };
        // The answers behind the layouts on the results page; null for ready-made layouts opened without the questions.
        internal GuideAnswers GivenAnswers => fromAnswers ? Answers : null;

        // ---- extension settings and Playnite's sidebar, changed together with a layout or on their own ----
        private readonly Stack<Action> undo = new Stack<Action>();
        public bool ChangesSettings => IsResults && HasDashboard && dashboard.ChangesSettings(GivenAnswers);
        public bool CanUndoSettings => IsFinished && undo.Count > 0;
        internal bool ApplySettings(bool includeBackground)
        {
            var restore = dashboard.ApplyGuideSettings(GivenAnswers, includeBackground);
            if (restore != null) undo.Push(restore);
            return restore != null;
        }
        // Back to what the user had before the guide.
        internal void UndoSettings()
        {
            while (undo.Count > 0) undo.Pop()();
            OnPropertyChanged(nameof(CanUndoSettings));
        }

        public void Start() => Step = GuideStep.Topics;
        public void ShowWelcome() => Step = GuideStep.Welcome;
        public void ShowReset() { DeleteSaved = false; Step = GuideStep.Reset; }
        public void ShowFinished(string text) { FinishedText = text; Step = GuideStep.Finished; }

        public void ShowAllDashboards() => ShowResults(false);
        private void ShowResults(bool answered)
        {
            fromAnswers = answered;
            var answers = Answers;
            Suggestions = answered ? dashboard.GuideSuggestions(answers) : new DashboardStarterTemplate[0];
            dashboard.RefreshStarterProfiles();
            OnPropertyChanged(nameof(HasSuggestions));
            Step = GuideStep.Results;
        }

        // ---- all pages of the picked dashboard, or only some (owner request) ----
        private DashboardStarterTemplate choosing;
        private bool choosingAppend;
        private GuideQuestion howMany, whichPages;
        internal bool Appends => choosingAppend;
        public void ChoosePages(DashboardStarterTemplate template, bool append)
        {
            choosing = template; choosingAppend = append;
            var pages = template.Profile.Snapshot.Pages.ToList();
            howMany = new GuideQuestion { Title = append ? "Which pages do you want to add?" : "Which pages do you want to start with?", Hint = "You can add the others later: open this guide again and choose Add as extra pages." };
            howMany.Add("All " + pages.Count + " pages", string.Join(", ", pages.Select(page => page.Name)), false, true);
            howMany.Add("Let me pick", "Only the pages I choose", true);
            whichPages = new GuideQuestion { Title = "Your pages", Hint = "Pick as many as you like. The preview shows the page you pick.", Multiple = true, IsShown = false };
            foreach (var page in pages)
            {
                var widgets = page.Layout.Enumerate().Where(node => node.ViewProperties != null && !string.IsNullOrWhiteSpace(node.ViewProperties.Appearance?.Title)).Select(node => node.ViewProperties.Appearance.Title).Distinct().ToList();
                whichPages.Add(page.Name, string.Join(", ", widgets.Take(4)) + (widgets.Count > 4 ? "..." : ""), page, page == pages[0]);
            }
            howMany.Changed = () => { whichPages.IsShown = (bool)howMany.Value; Status = null; };
            var before = whichPages.Chosen.ToList();
            whichPages.Changed = () =>
            {
                var added = whichPages.Chosen.Except(before).FirstOrDefault(); before = whichPages.Chosen.ToList(); Status = null;
                if (added != null) template.PreviewIndex = whichPages.Options.IndexOf(added);
            };
            template.PreviewIndex = 0;
            Step = GuideStep.Choose;
        }
        // Null while no page is picked.
        internal DashboardStarterTemplate ChosenLayout()
        {
            if (!(bool)howMany.Value) return choosing;
            var pages = whichPages.Chosen.Select(option => (DashboardPage)option.Value).ToList();
            if (pages.Count == 0) { Status = "Pick at least one page to continue."; return null; }
            return pages.Count == whichPages.Options.Count ? choosing : choosing.ForPages(pages);
        }

        public void Next()
        {
            if (Step == GuideStep.Topics && !topics.Options.Any(option => option.IsSelected)) { Status = "Pick at least one topic to continue."; return; }
            if (Step == GuideStep.Pages && OwnPages.Count == 0) { Status = "Put something on at least one page to continue."; return; }
            if (!IsQuestion) return;
            if (StepIndex == Steps.Count - 1) ShowResults(true); else Step = Steps[StepIndex + 1];
        }
        public void Back()
        {
            if (!CanGoBack) return;
            if (Step == GuideStep.Choose) Step = GuideStep.Results;
            else if (Step == GuideStep.Results) Step = fromAnswers ? GuideStep.Sidebar : GuideStep.Welcome;
            else if (Step == GuideStep.Reset) Step = GuideStep.Welcome;
            else Step = StepIndex == 0 ? GuideStep.Welcome : Steps[StepIndex - 1];
        }
    }
}
