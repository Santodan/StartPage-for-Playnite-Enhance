using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using LandingPage.Models;
using LandingPage.Settings;
using LandingPage.Utils;

namespace LandingPage.ViewModels
{
    // Step 25.16: what the welcome guide does to the dashboard: suggest and apply layouts, and reset StartPage.
    public partial class StartPageViewModel
    {
        // Only toolbars and empty panels: a new installation, or right after a reset.
        public bool IsDashboardUntouched => RootNodeViewModel.GridNode.Enumerate().Concat(Pages.Where(page => page != SelectedPage).SelectMany(page => page.Layout.Enumerate()))
            .All(node => node.ViewProperties == null || node.ViewProperties.ViewId == "ToolbarWidget");

        // The chosen achievement extension, or the other supported one when only that one is installed.
        internal AchievementsProvider InstalledAchievementsProvider()
        {
            var chosen = Settings.Settings.SelectedAchievementsProvider;
            var plugins = playniteAPI?.Addons?.Plugins;
            if (plugins == null) return chosen;
            bool Installed(AchievementsProvider provider) => plugins.Any(item => item?.GetType().FullName.IndexOf(provider.ToString(), StringComparison.OrdinalIgnoreCase) >= 0);
            var other = chosen == AchievementsProvider.SuccessStory ? AchievementsProvider.PlayniteAchievements : AchievementsProvider.SuccessStory;
            return !Installed(chosen) && Installed(other) ? other : chosen;
        }

        // Installed extensions whose data StartPage's own widgets show.
        internal bool IsGuideExtensionInstalled(GuideExtensions extension)
        {
            switch (extension)
            {
                case GuideExtensions.Trailers: return ExtensionCatalog.IsInstalled(ExtensionCatalog.ExtraMetadataLoaderId);
                case GuideExtensions.Screenshots: return ExtensionCatalog.IsInstalled(ExtensionCatalog.ScreenshotUtilitiesId) || ExtensionCatalog.IsInstalled(ExtensionCatalog.SteamScreenshotsId);
                case GuideExtensions.HowLongToBeat: return ExtensionCatalog.IsInstalled(ExtensionCatalog.HowLongToBeatId);
                case GuideExtensions.News: return ExtensionCatalog.IsInstalled(ExtensionCatalog.NewsViewerId);
                case GuideExtensions.Music: return ExtensionCatalog.IsInstalled(ExtensionCatalog.UniPlaySongId);
                case GuideExtensions.Wrapped: return ExtensionCatalog.IsInstalled(ExtensionCatalog.PlayniteWrappedId);
                // StartPage only registers this widget when GameActivity has data.
                case GuideExtensions.Activity: return ExtensionCatalog.IsInstalled(GuideParts.GameActivityId) && plugin.AllAvailableViews.Values.SelectMany(views => views).Any(view => view.PluginId == plugin.Id && view.ViewId == "WeeklyActivity");
                default: return false;
            }
        }

        // Extensions with StartPage widgets of their own. HowLongToBeat is offered with StartPage's widget instead.
        internal IReadOnlyList<GuideProvider> GuideProviders()
        {
            return plugin.AllAvailableViews
                .Select(item => new GuideProvider
                {
                    Name = item.Key,
                    Views = GuideProvider.Choose(item.Value.Where(view => view.PluginId != plugin.Id && view.PluginId != ExtensionCatalog.HowLongToBeatId))
                })
                .Where(provider => provider.Views.Count > 0).ToList();
        }

        internal IReadOnlyList<Models.Layout.StartPageViewArgs> HowLongToBeatViews()
            => plugin.AllAvailableViews.Values.SelectMany(views => views).Where(view => view.PluginId == ExtensionCatalog.HowLongToBeatId).ToList();

        // Everything installed, for the ready-made "Your extensions" dashboard.
        internal DashboardStarterTemplate ExtensionsDashboard()
            => DashboardStarterTemplates.CreateForExtensions(new GuideAnswers
            {
                Interests = GuideInterests.Continue, AchievementsProvider = InstalledAchievementsProvider(), Providers = GuideProviders(),
                Extensions = Enum.GetValues(typeof(GuideExtensions)).Cast<GuideExtensions>().Where(IsGuideExtensionInstalled).Aggregate(GuideExtensions.None, (all, item) => all | item),
                HowLongToBeatViews = HowLongToBeatViews(), Elements = GuideParts.Installed()
            }, Settings.Settings, plugin.Id);

        internal bool IsAchievementsExtensionInstalled(AchievementsProvider provider)
            => playniteAPI?.Addons?.Plugins?.Any(item => item?.GetType().FullName.IndexOf(provider.ToString(), StringComparison.OrdinalIgnoreCase) >= 0) == true;

        // ---- Playnite's sidebar ----
        internal bool HasCustomSidebar => GuideSidebar.IsCustomized(Settings.Settings.PlayniteChrome);
        internal string SidebarShortcut => Settings.Settings.EnablePageKeyboardShortcuts ? Settings.Settings.Shortcuts?.ToggleSidebar : null;
        // The sidebar's settings after the answers, or null when they stay the same.
        internal PlayniteChromeSettings GuideChrome(GuideAnswers answers)
        {
            var before = Settings.Settings.PlayniteChrome;
            if (answers == null || answers.Sidebar == null && answers.MenuButton == null) return null;
            var after = answers.Sidebar?.Create(before, answers.Theme) ?? DashboardProfiles.Clone(before);
            after.SidebarLogoPosition = answers.MenuButton ?? before.SidebarLogoPosition;
            return GuideSidebar.Same(before, after) ? null : after;
        }


        // ---- the extension settings ----
        internal Func<string> PickBackgroundFile = () => LandingPageExtension.Instance?.PlayniteApi?.Dialogs?.SelectFile(BackgroundMediaFiles.Filter);
        internal DashboardBackground CurrentBackground()
        {
            CaptureCurrentPage();
            return (DashboardPages.UsesGlobalBackground(Settings.Settings, SelectedPage) ? Settings.Settings.GlobalDashboardBackground : SelectedPage.Background).Copy();
        }
        internal bool ChangesSettings(GuideAnswers answers)
            => answers != null && (GuideChrome(answers) != null || answers.Settings?.Changes(Settings.Settings) == true || answers.Background != GuideBackground.Keep);

        // Writes the answers that are settings. With a new dashboard its background is already in place. Returns what puts the
        // old settings back, or null when nothing changed.
        internal Action ApplyGuideSettings(GuideAnswers answers, bool includeBackground)
        {
            if (answers == null) return null;
            var settings = Settings.Settings; Action undo = null;
            var chrome = GuideChrome(answers);
            if (chrome != null)
            {
                var before = settings.PlayniteChrome;
                settings.PlayniteChrome = chrome;
                undo += () => settings.PlayniteChrome = before;
            }
            if (answers.Settings?.Changes(settings) == true)
            {
                var everywhere = (answers.Settings.Toggles & GuideToggles.BackgroundEverywhere) != 0;
                undo += answers.Settings.Apply(settings);
                // Only the shared background can show in Playnite's other views.
                if (everywhere && !settings.EnableGlobalBackground) includeBackground = true;
                else if (answers.Background == GuideBackground.Keep) includeBackground = false;
            }
            else if (answers.Background == GuideBackground.Keep) includeBackground = false;
            if (includeBackground) undo += ShareBackground(DashboardStarterTemplates.CreateBackground(answers, settings));
            if (undo == null) return null;
            FinishSettings();
            return () => { undo(); FinishSettings(); };
        }

        private void FinishSettings()
        {
            SaveCurrentPage();
            plugin.UpdateGlobalBackgroundVisibility();
        }

        // The background becomes the shared one and every page follows it, as in Extension settings > Background.
        private Action ShareBackground(DashboardBackground background)
        {
            var settings = Settings.Settings;
            CaptureCurrentPage();
            var pages = Pages.ToDictionary(page => page, page => page.UseGlobalBackground);
            var enabled = settings.EnableGlobalBackground; var shared = settings.GlobalDashboardBackground?.Copy();
            foreach (var page in Pages) page.UseGlobalBackground = true;
            settings.GlobalDashboardBackground = background.Copy(); settings.EnableGlobalBackground = true;
            ApplyPageBackground(SelectedPage, true);
            return () =>
            {
                // Another dashboard since then: its own backup profile brings the old background back.
                if (!Pages.Any(pages.ContainsKey)) return;
                CaptureCurrentPage();
                foreach (var pair in pages) pair.Key.UseGlobalBackground = pair.Value;
                settings.EnableGlobalBackground = enabled; settings.GlobalDashboardBackground = shared;
                ApplyPageBackground(SelectedPage, true);
            };
        }

        internal IReadOnlyList<DashboardStarterTemplate> GuideSuggestions(GuideAnswers answers)
            => DashboardStarterTemplates.CreateFromAnswers(answers, Settings.Settings, plugin.Id);

        // An extension widget that can exist only once stays where it is; the added pages leave its place empty.
        // The shared background belongs to the pages that are already there, so added pages bring their own.
        private DashboardSnapshot AddedPages(DashboardSnapshot source)
        {
            var copy = DashboardProfiles.Clone(WithoutRepeatedWidgets(source));
            foreach (var page in copy.Pages.Where(page => page.StarterKey?.StartsWith(DashboardStarterTemplates.GuidePrefix, StringComparison.Ordinal) == true)) page.UseGlobalBackground = false;
            return copy;
        }
        private DashboardSnapshot WithoutRepeatedWidgets(DashboardSnapshot source)
        {
            string Key(Guid owner, string id) => owner + ":" + id;
            var single = new HashSet<string>(plugin.AllAvailableViews.Values.SelectMany(views => views).Where(view => view.PluginId != plugin.Id && !view.AllowMultipleInstances).Select(view => Key(view.PluginId, view.ViewId)));
            single.IntersectWith(Pages.SelectMany(page => page.Layout.Enumerate()).Where(node => node.ViewProperties != null).Select(node => Key(node.ViewProperties.PluginId, node.ViewProperties.ViewId)));
            if (single.Count == 0) return source;
            var copy = DashboardProfiles.Clone(source);
            foreach (var node in copy.Pages.SelectMany(page => page.Layout.Enumerate()))
                if (node.ViewProperties != null && single.Contains(Key(node.ViewProperties.PluginId, node.ViewProperties.ViewId))) node.ViewProperties = null;
            return copy;
        }

        public async Task<bool> ApplyGuideTemplateAsync(DashboardStarterTemplate template, bool append, GuideAnswers answers = null)
        {
            if (template?.Profile == null || !CanChangePages || pageEditSnapshot != null) return false;
            var untouched = IsDashboardUntouched;
            var pages = new HashSet<Guid>(Pages.Select(page => page.Id));
            var saved = new HashSet<Guid>(Profiles.Select(profile => profile.Id));
            if (!await ApplyDashboardProfileAsync(new DashboardProfile { Name = template.Profile.Name, Snapshot = append ? AddedPages(template.Profile.Snapshot) : template.Profile.Snapshot }, append)) return false;
            // A backup of an empty dashboard is only clutter in Dashboard profiles.
            if (untouched) foreach (var backup in Profiles.Where(profile => profile.IsAutomaticBackup && !saved.Contains(profile.Id)).ToArray()) Profiles.Remove(backup);
            SelectedProfile = Profiles.FirstOrDefault();
            if (append && Pages.FirstOrDefault(page => !pages.Contains(page.Id)) is DashboardPage first && first != SelectedPage) await SwitchPageAsync(first);
            OnPropertyChanged(nameof(CurrentPageThemeName));
            // "Always visible" was asked for, so a fullscreen layout must not slide the sidebar away.
            var added = Pages.Where(page => !pages.Contains(page.Id)).ToList();
            if (answers?.Sidebar?.Display == SidebarDisplayMode.Visible) foreach (var page in added) page.AutoHideSidebar = false;
            // The same for the page transition of a ready-made layout.
            if (answers?.Settings?.ChangesTransition == true) foreach (var page in added) page.UseOwnTransition = false;
            if (answers != null) SaveCurrentPage();
            plugin.UpdateGlobalBackgroundVisibility();
            FinishWelcomeGuide();
            return true;
        }

        // The guide does not open by itself again.
        public void FinishWelcomeGuide()
        {
            if (!Settings.Settings.WelcomeGuidePending) return;
            Settings.Settings.WelcomeGuidePending = false;
            SaveCurrentPage();
        }

        // Things the user made and saved, kept by a reset unless asked otherwise.
        private static readonly string[] savedCollections =
        {
            nameof(LandingPageSettings.CustomDashboardThemes), nameof(LandingPageSettings.DashboardTransitionPresets),
            nameof(LandingPageSettings.GridNodePresets), nameof(LandingPageSettings.CustomWindowSizes)
        };
        // The dashboard itself is replaced through the profile path below; the tags belong to the Playnite library.
        // Step 25.18 (owner request): the global game filter always stays, so games left out on purpose do not show up after a reset.
        private static readonly string[] resetElsewhere =
        {
            nameof(LandingPageSettings.DashboardProfiles), nameof(LandingPageSettings.DashboardPages), nameof(LandingPageSettings.ActiveDashboardPageId),
            nameof(LandingPageSettings.GridLayout), nameof(LandingPageSettings.ShelveInstanceSettings),
            nameof(LandingPageSettings.IgnoreTagId), nameof(LandingPageSettings.IgnoreMostPlayedTagId),
            nameof(LandingPageSettings.GlobalGameFilter)
        };

        // Puts every StartPage setting back to its default and leaves one empty page. The settings files are copied first;
        // when that fails nothing is changed. Returns the folder with the copies.
        public async Task<string> ResetEverythingAsync(bool deleteSaved)
        {
            if (!CanChangePages || pageEditSnapshot != null) throw new InvalidOperationException("The dashboard is busy. Close its editors and try again.");
            SaveCurrentPage();
            if (!deleteSaved) SaveDashboardProfile("Before the reset", true);
            if (Utils.ProfileStore.Active && !Utils.ProfileStore.SaveNow()) throw new IOException("The saved profiles could not be written, so nothing was reset.");
            var backup = BackUpSettingsFiles(plugin.GetPluginUserDataPath());

            var settings = Settings.Settings;
            var fresh = new LandingPageSettings
            {
                ShelveProperties = new ObservableCollection<ShelveProperties> { ShelveProperties.RecentlyPlayed, ShelveProperties.RecentlyAdded },
                IgnoreTagId = settings.IgnoreTagId, IgnoreMostPlayedTagId = settings.IgnoreMostPlayedTagId,
                Performance = new LandingPage.Settings.PerformanceSettings { Preset = LandingPage.Settings.PerformancePreset.Balanced } // like a new installation
            };
            DashboardPages.Ensure(fresh);
            var snapshot = DashboardProfiles.Prepare(DashboardProfiles.Capture(fresh, "Default"), plugin.Id);
            IsSwitchingPage = true; IsLoading = true;
            try
            {
                BackgroundViewModel.IsApplyingPage = true;
                try
                {
                    foreach (var property in typeof(LandingPageSettings).GetProperties(BindingFlags.Public | BindingFlags.Instance))
                    {
                        if (property.GetSetMethod() == null || property.GetGetMethod() == null || property.GetIndexParameters().Length > 0
                            || Attribute.IsDefined(property, typeof(Playnite.SDK.Data.DontSerializeAttribute))
                            || resetElsewhere.Contains(property.Name) || (!deleteSaved && savedCollections.Contains(property.Name))) continue;
                        property.SetValue(settings, property.GetValue(fresh));
                    }
                }
                finally { BackgroundViewModel.IsApplyingPage = false; }
                await ReplaceDashboardAsync(snapshot);
                var used = new HashSet<Guid>(settings.DashboardPages.SelectMany(page => page.Layout.Enumerate()).Where(node => node.ViewProperties != null).Select(node => node.ViewProperties.InstanceId));
                settings.ShelveInstanceSettings = settings.ShelveInstanceSettings.Where(item => used.Contains(item.Key)).ToDictionary(item => item.Key, item => item.Value);
                if (deleteSaved) { Profiles.Clear(); SelectedProfiles.Clear(); SelectedProfile = null; }
                themes = null; themeUndo = null; SelectedTheme = null;
                foreach (var name in new[] { nameof(Themes), nameof(MyThemes), nameof(CurrentPageThemeName) }) OnPropertyChanged(name);
                RefreshStarterProfiles();
                settings.WelcomeGuidePending = true;
                SaveCurrentPage();
            }
            finally { IsLoading = false; IsSwitchingPage = false; }
            plugin.RefreshAfterReset();
            LandingPageExtension.logger?.Info($"StartPage was reset; saved items deleted: {deleteSaved}; previous settings copied to {backup}.");
            return backup;
        }

        internal static string BackUpSettingsFiles(string folder)
        {
            var target = Path.Combine(folder, "backups", "before-reset-" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss-fff"));
            Directory.CreateDirectory(target);
            foreach (var name in new[] { "config.json", Utils.ProfileStore.FileName })
            {
                var file = Path.Combine(folder, name);
                if (File.Exists(file)) File.Copy(file, Path.Combine(target, name));
            }
            return target;
        }
    }
}
