using System;
using System.Collections.Generic;
using System.Linq;
using LandingPage.Controls;
using LandingPage.Models;
using LandingPage.Settings;

namespace LandingPage.ViewModels
{
    public enum GuideStep { Welcome, Topics, Extensions, Layout, Look, Motion, Settings, Sidebar, Results, Finished, Reset }

    public sealed class GuideOption : ObservableObject
    {
        private readonly GuideQuestion question;
        private bool isSelected;
        internal GuideOption(GuideQuestion question, string title, string text, object value) { this.question = question; Title = title; Text = text; Value = value; }
        public string Title { get; }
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
            set { if (!value && !question.Multiple && isSelected) { OnPropertyChanged(); question.Reselected?.Invoke(this); return; } SetValue(ref isSelected, value); if (value) question.Selected(this); }
        }
        internal void Clear() { if (!isSelected) return; isSelected = false; OnPropertyChanged(nameof(IsSelected)); }
    }

    public sealed class GuideQuestion : ObservableObject
    {
        private bool isShown = true;
        public bool IsShown { get => isShown; internal set => SetValue(ref isShown, value); }
        public string Title { get; internal set; }
        public string Hint { get; internal set; }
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
        internal void Selected(GuideOption chosen) { if (!Multiple) foreach (var option in Options) if (!ReferenceEquals(option, chosen)) option.Clear(); Changed?.Invoke(); }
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
        private readonly GuideQuestion topics, style, arrangement, theme, background, extensions, place, sidebarLook, sidebarDisplay, sidebarExtras, picture, intro, starting, pageChange, clip, follow, toggles;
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
            topics.Add("Statistics", "Library totals and playtime charts", GuideInterests.Statistics);

            style = new GuideQuestion { Title = "How do you use Playnite?" };
            style.Add("At my desk", "Mouse and keyboard, a balanced page", GuideStyle.Desktop, true);
            style.Add("Like a game launcher", "The game list is always on the left", GuideStyle.Launcher);
            style.Add("From the couch", "Larger text and wide cards, readable from a distance", GuideStyle.Couch);
            arrangement = new GuideQuestion { Title = "One page or several?" };
            arrangement.Add("Everything on one page", "See it all at a glance", GuideArrangement.SinglePage, true);
            arrangement.Add("A page for each topic", "Calmer pages you switch between", GuideArrangement.PagePerTopic);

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
            follow.Add("The one I point at", "Otherwise the selected game", GameFollowMode.HoveredOrSelected, current.GameFollow.Mode == GameFollowMode.HoveredOrSelected);
            follow.Add("The one I select", "Nothing changes until I click a game", GameFollowMode.Selected, current.GameFollow.Mode == GameFollowMode.Selected);
            // Only for whoever chose it before; it is empty while the mouse is elsewhere.
            if (current.GameFollow.Mode == GameFollowMode.Hovered) follow.Add("Only the one I point at", "As it is now", GameFollowMode.Hovered, true);
            toggles = new GuideQuestion { Title = "Anything else?", Hint = "What is on now is checked. The first two take effect the next time Playnite starts.", Multiple = true };
            void Toggle(GuideToggles value, string name, string text) => toggles.Add(name, text, value, (GuideSettings.CurrentToggles(current) & value) != 0);
            Toggle(GuideToggles.OpenAtStartup, "Start with StartPage", "Playnite opens on this dashboard");
            Toggle(GuideToggles.ButtonFirst, "StartPage button first", "At the top of Playnite's sidebar");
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
            Extension(GuideExtensions.Trailers, "Trailers", "The game's trailer, from Extra Metadata Loader", "Extra Metadata Loader (trailers)");
            Extension(GuideExtensions.Screenshots, "Screenshots", "A slideshow of the game, from your screenshots extension", "Screenshot Utilities (screenshots)");
            Extension(GuideExtensions.HowLongToBeat, "How long to beat", "The game's times against your playtime, from HowLongToBeat", "HowLongToBeat (game length)");
            Extension(GuideExtensions.News, "Steam news", "The latest news of your Steam games", "Steam News and Players Viewer (news)");
            Extension(GuideExtensions.Activity, "Weekly activity", "What you played this week, from GameActivity", "GameActivity (weekly activity)");
            Extension(GuideExtensions.Wrapped, "Playnite Wrapped", "Your year in games", "Playnite Wrapped (your year in games)");
            Extension(GuideExtensions.Music, "Music", "The song UniPlaySong is playing", "UniPlaySong (music)");
            // Extensions with their own widgets fill a page each, so they are not chosen beforehand.
            foreach (var provider in dashboard.GuideProviders())
                extensions.Add(provider.Name, "A page with its own widgets: " + string.Join(", ", provider.Views.Select(view => view.Name)), provider);
            extensions.Hint = "These were found in your Playnite. Pick any, or none." + (missing.Count > 0 ? " StartPage also works with extensions you do not have: " + string.Join(", ", missing) + "." : "");

            place = new GuideQuestion { Title = "Where do you want Playnite's sidebar?", Hint = "The bar with the Library and StartPage buttons. Your Playnite settings are not changed." };
            var customized = dashboard.HasCustomSidebar;
            if (customized) place.Add("Keep it as it is", "Do not touch the sidebar I have now", keepSidebar, true);
            place.Add("The default place", "Where your Playnite settings put it", SidebarPlacement.Playnite, !customized);
            place.Add("Left", "", SidebarPlacement.Left); place.Add("Right", "", SidebarPlacement.Right);
            place.Add("Top", "The buttons in a row", SidebarPlacement.Top); place.Add("Bottom", "The buttons in a row, like a dock", SidebarPlacement.Bottom);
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
            sidebarExtras.Add("Centered buttons", "In the middle of the bar", GuideSidebarExtras.Center);
            sidebarExtras.Add("Glowing buttons", "A soft glow under the mouse", GuideSidebarExtras.Glow);
            sidebarExtras.Add("Larger buttons", "Easier to hit from a distance", GuideSidebarExtras.Larger);
            sidebarExtras.Add("Everywhere in Playnite", "Also in the library; otherwise only while StartPage is open", GuideSidebarExtras.Everywhere);
            void ShowSidebarQuestions() => sidebarLook.IsShown = sidebarDisplay.IsShown = sidebarExtras.IsShown = place.Value != keepSidebar;
            place.Changed = ShowSidebarQuestions; ShowSidebarQuestions();
            // An answer clears the message about a missing one.
            topics.Changed = () => Status = null;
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
                foreach (var name in new[] { nameof(Questions), nameof(IsWelcome), nameof(IsQuestion), nameof(IsMotion), nameof(IsResults), nameof(IsFinished), nameof(IsReset), nameof(CanGoBack), nameof(Progress), nameof(Heading), nameof(HasDashboard), nameof(ChangesSettings), nameof(CanUndoSettings) }) OnPropertyChanged(name);
            }
        }
        // The question pages, without the extensions when none was found.
        private IReadOnlyList<GuideStep> Steps => new[] { GuideStep.Topics, GuideStep.Extensions, GuideStep.Layout, GuideStep.Look, GuideStep.Motion, GuideStep.Settings, GuideStep.Sidebar }
            .Where(item => item != GuideStep.Extensions || extensions.Options.Count > 0).ToList();
        private int StepIndex => Steps.TakeWhile(item => item != Step).Count();
        public bool IsWelcome => Step == GuideStep.Welcome;
        public bool IsQuestion => Steps.Contains(Step);
        public bool IsResults => Step == GuideStep.Results;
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
                    case GuideStep.Finished: return "All set";
                    case GuideStep.Reset: return "Reset StartPage";
                    default: return "Set up my dashboard";
                }
            }
        }

        public IReadOnlyList<GuideQuestion> Questions
            => Step == GuideStep.Topics ? new[] { topics } : Step == GuideStep.Extensions ? new[] { extensions } : Step == GuideStep.Sidebar ? new[] { place, sidebarLook, sidebarDisplay, sidebarExtras } : Step == GuideStep.Layout ? new[] { style, arrangement } : Step == GuideStep.Look ? new[] { background, picture, theme } : Step == GuideStep.Motion ? new[] { intro, starting, pageChange, clip } : Step == GuideStep.Settings ? new[] { follow, toggles } : new GuideQuestion[0];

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
            Interests = topics.Options.Where(option => option.IsSelected).Aggregate(GuideInterests.None, (all, option) => all | (GuideInterests)option.Value),
            Style = (GuideStyle)style.Value, Arrangement = (GuideArrangement)arrangement.Value,
            Theme = (DashboardTheme)theme.Value, Background = (GuideBackground)background.Value,
            Picture = (GuidePicture)picture.Value, PictureFile = pictureFile.Path, CurrentBackground = dashboard.CurrentBackground(),
            Settings = new GuideSettings
            {
                Intro = intro.Value is GuideIntro kind ? kind : GuideIntro.File, IntroFile = (intro.Value as ExampleMedia)?.Path ?? introFile.Path, Start = (StartupAnimationEffect?)starting.Value, Transition = (GuideTransition)pageChange.Value,
                Clip = clip.Value == ownClip ? new GuideClip { File = clipFile.Path } : (GuideClip)clip.Value, Follow = (GameFollowMode)follow.Value,
                Toggles = toggles.Chosen.Aggregate(GuideToggles.None, (all, option) => all | (GuideToggles)option.Value)
            },
            AchievementsProvider = dashboard.InstalledAchievementsProvider(),
            Extensions = extensions.Chosen.Where(option => option.Value is GuideExtensions).Aggregate(GuideExtensions.None, (all, option) => all | (GuideExtensions)option.Value),
            Providers = extensions.Chosen.Select(option => option.Value).OfType<GuideProvider>().ToList(),
            Sidebar = place.Value == keepSidebar ? null : new GuideSidebar
            {
                Placement = (SidebarPlacement)place.Value, Style = (GuideSidebarStyle)sidebarLook.Value, Display = (SidebarDisplayMode)sidebarDisplay.Value,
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

        public void Next()
        {
            if (Step == GuideStep.Topics && !topics.Options.Any(option => option.IsSelected)) { Status = "Pick at least one topic to continue."; return; }
            if (!IsQuestion) return;
            if (StepIndex == Steps.Count - 1) ShowResults(true); else Step = Steps[StepIndex + 1];
        }
        public void Back()
        {
            if (!CanGoBack) return;
            if (Step == GuideStep.Results) Step = fromAnswers ? GuideStep.Sidebar : GuideStep.Welcome;
            else if (Step == GuideStep.Reset) Step = GuideStep.Welcome;
            else Step = StepIndex == 0 ? GuideStep.Welcome : Steps[StepIndex - 1];
        }
    }
}
