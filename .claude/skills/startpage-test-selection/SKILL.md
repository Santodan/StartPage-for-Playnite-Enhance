---
name: startpage-test-selection
description: Which StartPage-for-Playnite-Enhance tests to run after a code change, instead of the whole 5-12 minute suite - a source-area to test checklist, when the slow Test-DashboardPages is really needed, and a script that picks (and runs) the tests for the changed files. Use after every code change, before running tests, and when adding a test or a new source file.
---

# Test selection

Repo root: `E:/Programs/Playnite/CustomExtension/StartPage-for-Playnite`. Tests: `tests/Test-*.ps1` (64 scripts), run
with Windows PowerShell 5.1 through `startpage-recipes` (`run-tests.ps1`).

## Why the suite is slow

| Test | Typical time |
| --- | --- |
| **DashboardPages** | **4-12 min** (pumps the dispatcher ~125 times; alone it is ~60-85% of the suite) |
| ShelfLook, StartupIntro, SettingsLayout | 27-40 s each |
| LayoutEditing, MediaEndRepeat | 17-18 s |
| SettingsWindow, StartupAnimation, DividerWidget, BackgroundMedia, ImageWidgetMedia, LaunchIntroOrder | 6-8 s |
| the other 29 | under 5 s each (most about 1 s) |

Skipping DashboardPages is the biggest saving. A typical selection without it finishes in 10-60 s.

## Script (do this, not a manual pick)

```powershell
# what to run for the uncommitted changes (tracked edits + new files); -Explain shows the rule per file
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .claude/skills/startpage-test-selection/scripts/select-tests.ps1 -Explain
# inner loop while iterating: build + selected tests without DashboardPages
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .claude/skills/startpage-test-selection/scripts/select-tests.ps1 -Run -Quick
# before reporting done: the same selection including DashboardPages when the map selects it
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .claude/skills/startpage-test-selection/scripts/select-tests.ps1 -Run
# -All: also the tests that already passed for the files as they are now
# other inputs: -Base HEAD~3 (commits + uncommitted) or -Files source/StartPage/Views/ClockView.xaml,tests/Test-X.ps1
```

It prints `Tests (N): A,B,C`, `No tests needed`, `build only` or `FULL SUITE`. A plugin `.cs`/`.xaml` file that no rule
matches selects the full suite and is printed as **Unmapped**: add a rule (see Maintenance).

**It only selects what is still needed.** A version is made without commits, so all its files stay "changed". `run-tests.ps1`
remembers in `%TEMP%\StartPageTests\tested.json` which tests passed for the content of every changed file
(`startpage-recipes/scripts/tested-files.ps1`), and the selection leaves those out until the file changes again. A failed test
is selected again. Nothing is remembered when a source file is newer than the Release build, so build first (`-Build`).

## Levels

1. **No tests:** only `*.md`, `docs/`, `.claude/`/`.agents/` skills, `AddonManifest/`, `InstallerManifest/`,
   `extension.yaml`, `AssemblyInfo.cs`.
2. **Build only:** `StartPage.csproj`/`.sln`, the legacy original layout (`Views/LandingPageView`, `LandingPageViewModel`,
   `GameCover`, `LoadingView`, grid presets, `GroupListBox`, `Models/Objects`).
3. **Inner loop:** `select-tests.ps1 -Run -Quick` after each edit.
4. **Before reporting done:** `select-tests.ps1 -Run` (adds DashboardPages only when the changed area needs it).
5. **Full suite** (`run-tests.ps1 -Build`): only before a release or when the owner asks (say so first), and automatically for
   `Markup/LandingPageSettings`, `ObservableObjectExt`, `Models/ObservableObject`,
   `BusyObservableObject`, the SDK projects, `extern/`, or any unmapped file.

## Checklist: changed area -> tests

D = DashboardPages (slow). Paths are under `source/StartPage/`. The script holds the exact regexes; this is the readable copy.

| Changed area | Tests | D? |
| --- | --- | --- |
| Model `ViewProperties` / `PanelAppearance` | PanelAppearance, SettingsSerialization, DashboardProfiles, ConfigStartup, LayoutEditing, FeaturedGame, GameDetailWidgets, AchievementWidgets | no |
| `PanelAppearanceFrame`, `PanelAppearanceView` | PanelAppearance, HiddenPages, PageSwitchSpeed, SettingsLayout | yes |
| `SectionAppearanceBorder`, `FeaturedSectionFrame`, `PanelLookEditor` | FeaturedGame, GameDetailWidgets, PanelAppearance, SettingsLayout | yes |
| Any `Settings/*`, `Views/Settings/*`, `PanelAppearanceView`, `ViewProperties` (added to the rows below) | WidgetEditors (opens, searches and resets every widget's settings; checks labels, units, sliders and reset wording in the editor files) | - |
| `GradientStopsEditor`, `SettingsSearch`, `AppearanceLink` | WidgetEditors, SettingsWindow, SettingsLayout | no |
| `WidgetPalette` | PanelAppearance, HiddenPages, SettingsLayout | yes |
| Editor kit: `SettingsLayout`, `PopupColorPicker`, `ColorPicker`, `TextSettingsSelector` | SettingsLayout, ColorPickerLayout | yes |
| Performance presets (`PerformancePolicy`, `PerformanceSettings(View)`) | PerformanceProfiles, BackgroundMedia, BackgroundPlaylist, PanelAppearance, ShelfHover, SettingsWindow, SettingsSerialization | no |
| `Models/SharedLibrary` (one list of games and shared filter results) | SharedLibrary, GlobalGameFilter, LauncherDashboards, ShelfLook, FeaturedGame, AchievementWidgets, LibraryStatistics | yes |
| `Utils/SettingsStore`, `GameUpdates`, `BoundedImage`, `PlayniteGameMenu` (settings file, update filter, picture sizes and cache, Playnite's game menu) | PerformanceStability, SharedLibrary, ConfigStartup, SettingsSerialization, ShelfLook, ImageWidgetMedia, ExtensionWidgets, LibraryStatistics | no |
| `GridNodeView`, `GridNodeEditLayer`, `ViewModels/Layout/*` (GridNodeViewModel, LayoutHistory), `StartPageView.Editing` | LayoutEditing, ResponsiveLayouts, AdjacentPanelMerge, DividerWidget, ShortcutWidget, PanelAppearance | yes |
| `Models/Layout/AdjacentPanelMerge` | AdjacentPanelMerge, LayoutEditing | no |
| Extra layouts per window size (`PageLayout`, `*.Responsive.cs`) | ResponsiveLayouts, LayoutEditing, DashboardProfiles | yes |
| Widget options per layout (`WidgetOverride`) | ResponsiveLayouts, ShelfLook, ToolbarSizeAndSharing | yes |
| Pages/profiles models: `DashboardPage(s)`, `DashboardProfile(s)`, `GridNode` | DashboardProfiles, SettingsSerialization, ConfigStartup, StarterProfiles, LayoutEditing, ResponsiveLayouts, OriginalSettingsImport | yes |
| Starter templates, `DashboardTemplatePreview` | StarterProfiles, UtilityWidgets | yes |
| Launcher layouts (`DashboardStarterTemplates.Launchers`), Game library list | LauncherDashboards, StarterProfiles | no |
| Fullscreen-style widgets (`LauncherView`, `PageTabsView`, `GameFilterView`, `DashboardGameFilter`, their settings) | LauncherDashboards, StarterProfiles, SettingsSerialization | no |
| Layered areas (`LayerLook`, `GridNodeViewModel.Layers`), Layers example (`DashboardStarterTemplates.Layers`) | LauncherDashboards, LayoutEditing, SettingsSerialization, StarterProfiles | no |
| `StartPageViewModel`, `DashboardPagesViewModel`, `DashboardProfilesViewModel` | HiddenPages, LayoutEditing, ResponsiveLayouts, DashboardProfiles, StartupIntro, ToolbarSizeAndSharing | yes |
| Kept pages (`Utils/PageLife`, `StartPageView.Pages`) | HiddenPages, PageSwitchSpeed, LayoutEditing, PanelAppearance | yes |
| Other `StartPageView` parts (`StartPageView.xaml/.cs`) | HiddenPages, PageSwitchSpeed, LayoutEditing, ResponsiveLayouts, StartupAnimation, StartupIntro, ToolbarSizeAndSharing | yes |
| Startup animation (`StartupAnimator`, `StartPageView.Startup`, settings) | StartupAnimation, StartupIntro | no |
| Extensions page and Extension element widget (`ExtensionCatalog`, `ExtensionInfoView`, `ExtensionElementView`/`Settings`/editor, `ExtensionIntegrationSettings`, `UniPlaySongBridge`) | ExtensionIntegration, SettingsWindow, SettingsSerialization | no |
| Extension data widgets (`ExtensionData`, `ExtensionWidgetSettings`, `UniPlaySongPlayer`, HowLongToBeat/Screenshots/Trailer/Logo/Now playing views and editors) | ExtensionWidgets, SettingsSerialization | no |
| Music sources (`MusicSettings`, `WindowsMediaSessions`, `WinampPlayer`, `OnlineMusic` (Last.fm, Spotify), `MusicHub`, `MusicSettingsView`) | MusicSources, ExtensionWidgets, SettingsWindow, SettingsSerialization | no |
| Global game filter (`DashboardGameFilter`, `GameListFilter`, `GameListFilterEditor`) | GlobalGameFilter, LauncherDashboards, FeaturedGame, SettingsLayout, SettingsWindow, StarterProfiles, SettingsSerialization | no |
| Dashboard default for game widgets (`GameFollowSettings`, `GameFollowApply`) | GameFollow, FeaturedGame, GameDetailWidgets, AchievementWidgets, ExtensionWidgets, SettingsWindow, SettingsSerialization | no |
| Game launch / Splash Plus (`GameLaunchSettings`, `GameLaunchCoordinator`, `LaunchEffectOverlay`, `GameLaunchSettingsView`) | GameLaunch, SettingsWindow, SettingsSerialization | no |
| Startup intros (`IntroHost`, `LaunchIntro`, `IntroPresenter`, `StartPageView.Intro`, settings/editor) | StartupIntro, LaunchIntroOrder, MediaEndRepeat, SettingsLayout | no |
| Page transitions (`TransitionPlayer`, `StartPageView.PageTransition`, `TransitionSettingsView`) | TransitionMediaFit, MediaEndRepeat, SettingsLayout | yes |
| Transition presets / `PageTransitionSettings` | TransitionPresets, SettingsSerialization, TransitionMediaFit | yes |
| Transition media (`TransitionMediaSettings/Layer`, `TransitionPreviewBox`, editor) | TransitionMediaFit, MediaEndRepeat, SettingsLayout | yes |
| Backgrounds (`BackgroundAppearanceSettings`, `BackgroundScheduleRule`, `BackgroundArtwork`, `BackgroundView` (+ `.Motion`), `BackgroundEditorView`) | BackgroundAppearance, BackgroundPlaylist, SettingsSerialization | yes |
| `BackgroundViewModel` (including hover background delay) | BackgroundAppearance, BackgroundPlaylist, SettingsSerialization, LauncherDashboards | yes |
| `MediaFileList`, `WindowBackdrop` | BackgroundPlaylist, SettingsLayout | no |
| `GlassFrost` (frosted panels), `DashboardLooksViewModel` (panel looks) | BackgroundPlaylist, PanelAppearance, FeaturedGame, DashboardThemes | yes |
| `DashboardThemes`, `DashboardThemesViewModel` (dashboard themes, step 25.13) | DashboardThemes, WidgetColors, StarterProfiles, LauncherDashboards | no |
| Welcome guide and reset (`DashboardStarterTemplates.Guide`, `WelcomeGuideView(Model)`, `*.WelcomeGuide.cs`) | WelcomeGuide, StarterProfiles | no |
| `ExampleMedia` (ready-made intros and clips, downloaded when chosen) | ExampleMedia, WelcomeGuide, StartupIntro, TransitionMediaFit | no |
| `WidgetChoices` (General > Choose your widgets) | LayoutEditing, SettingsWindow | no |
| `StartPageView.SettingsCenter` ("One window" dashboard settings) | SettingsCenter, DashboardThemes | yes |
| GIF/video (`BackgroundMediaArtwork`, `BackgroundGifDecoder`, `BackgroundMediaFiles`) | BackgroundMedia, PerformanceProfiles, BackgroundPlaylist, ImageWidgetMedia, MediaEndRepeat, TransitionMediaFit | no |
| Shelves (`ShelveProperties`, `AdvancedShelfRules`, `ShelvesSettings`, shelf VMs/views/editors, `GameModel`, `GameFilters`, `CoverLoader`, `Converters/`) | PageSwitchSpeed, AdvancedShelfRules, ShelfPatterns, ShelfLook, ShelfHover, SettingsSerialization, SettingsLayout | yes |
| `ShelfHover` | ShelfHover, ShelfLook | yes |
| Most Played (`Models/GameActivity`, `MostPlayedViewModel/View`, `MostPlayedSettingsView`, `GameDetailsView/Popup`, `TrailerPlayer`) | PageSwitchSpeed, AdvancedShelfRules, ShelfLook, SettingsLayout | yes |
| Weekly activity (`GameActivityView`) | - | yes |
| Toolbar (`ToolbarWidgetSettings`, `SharedToolbar`, `NativeToolbarCatalog`, `SharedToolbarEditor`, `ToolbarWidgetView`, editor) | ToolbarSizeAndSharing, SettingsSerialization, SettingsLayout, DashboardProfiles | yes |
| Window size (`WindowSizer`, `WindowSizePreset`, `WindowSizeDialog`) | ToolbarSizeAndSharing | yes |
| Text widget | SettingsLayout, DashboardProfiles, SettingsSerialization, UtilityWidgets | no |
| Clock | SettingsLayout, DashboardProfiles, UtilityWidgets | yes |
| Image widget | ImageWidgetMedia, SettingsLayout, StartupAnimation, UtilityWidgets | no |
| Divider/spacer (`DividerWidget*`, `Controls/Divider*`) | DividerWidget, SettingsLayout, UtilityWidgets | no |
| Shortcuts (`ShortcutWidget*`, `ShortcutLauncher`, `ShortcutIcons`, `WebsiteIconCache`) | ShortcutWidget, WebsiteIcons, SettingsLayout, UtilityWidgets | no |
| Notes, `SettingsTabs`, `AnalogClockFace`, `WidgetMediaView`, `TextPlaceholders` | UtilityWidgets, SettingsLayout | no |
| Achievements (settings, providers, SuccessStory/PlayniteAchievements VMs, achievement views/editors) | AchievementWidgets, ShelfLook, SettingsLayout, SettingsSerialization | yes |
| Library statistics/charts (`LibraryStatistics*`, `PeriodPlaytime`, `LibraryChartPlot`) | LibraryStatistics, LibraryChartPlot, PeriodPlaytime, SettingsLayout | yes |
| Featured game / game detail (`FeaturedGame*`, `GameDetailWidgets`, `SimilarGames`, `LibraryDescriptionRenderer`, editors incl. `GameWidgetOptionsView`) | FeaturedGame, GameDetailWidgets, LibraryDescription, SettingsLayout | yes |
| `LandingPageExtension.cs` (registry, factories, save) | ConfigStartup, LayoutEditing, ResponsiveLayouts, StarterProfiles, StartupIntro | yes |
| `LandingPageSettings.cs` | SettingsSerialization, SettingsWindow, SettingsLayout, SettingsCenter, DashboardProfiles, StarterProfiles, OriginalSettingsImport, ConfigStartup, PerformanceStability, LayoutEditing | yes |
| `LandingPageExtension.Updates.cs`, `GitHubUpdateChecker` | UpdateChecker | no |
| `ExtensionUpdateChecks` (updates button asks other extensions) | ToolbarSizeAndSharing, UpdateChecker | no |
| Debug log topics, menu/mouse/memory lines (`Utils/InteractionTrace`, `DebugLogSettings`) | PerformanceStability, SettingsWindow, SettingsSerialization | no |
| `ExtensionDiagnostics`, `HostWindowDiagnostics` | NotificationPanel | yes |
| `LandingPageSettingsView`, `Localization/en_US.xaml` | SettingsWindow, SettingsLayout | no |
| `StartupPageRule`, `ShortcutSettings`, `PlayniteRestart`, `ShortcutBox` | LayoutEditing, SettingsSerialization, SettingsWindow, PlayniteChrome | no |
| Playnite sidebar and top bar (`PlayniteChrome`, `PlayniteChromeSettings`, `PlayniteWindowPreview`), toolbar window buttons (`PlayniteWindowCommands`) | PlayniteChrome, SettingsWindow, SettingsSerialization, ToolbarSizeAndSharing | no |
| `ContentAutoScroll` | ContentAutoScroll | yes |
| `FloatingPanel` / `PopupHelper` / `NotificationPanelCloser` | FloatingPanels / PopupZOrder / NotificationPanel (+D) | no / no / yes |
| A test script `tests/Test-X.ps1` | that test | - |
| `tests/Test-DashboardPages.ps1` | D; the fixture users (below) only when its part up to `$window.Show()` changed | yes |

**Fixture users** run the Test-DashboardPages prefix up to `$window.Show()` (not the slow part): AdjacentPanelMerge,
BackgroundAppearance, BackgroundMedia, BackgroundPlaylist, DividerWidget, HiddenPages, ImageWidgetMedia, LayoutEditing, ResponsiveLayouts, SettingsLayout, SettingsWindow,
SharedLibrary, ShelfLook, ShortcutWidget, StartupAnimation, StartupIntro, ToolbarSizeAndSharing. Editing that prefix (fixture setup,
proxies, helper functions) affects all of them.

## When DashboardPages is really needed

It is the only test that drives the real `StartPageView` with pages, profiles, transitions, live widgets and their
registrations. Run it when the change touches: page/profile switching or persistence, `StartPageView*`/`StartPageViewModel*`,
`GridNodeView`/`GridNodeViewModel`, widget registration in `LandingPageExtension`, shelf refresh/caching, live
statistics/charts, featured/detail/achievement views, toolbar and window sizing, transitions, background view, the
unified panel editor (`PanelAppearanceView`) or the notification bell. A change only to a settings model's property
with a round-trip test, an editor-only layout tweak, or a self-contained control (ShelfHover math, FloatingPanel,
PopupHelper, GIF decoder, divider renderer) does not need it.

## Maintenance

- New source file: add it to a rule in `scripts/select-tests.ps1` (or it selects the full suite) and to the table above.
- New test: add it to the rules of the files it covers; if it uses the DashboardPages fixture, add it to `$fixtureUsers`.
- Keep the two skill copies identical: `cp -r .claude/skills/startpage-test-selection .agents/skills/`.
