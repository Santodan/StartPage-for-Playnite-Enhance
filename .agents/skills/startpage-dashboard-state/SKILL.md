---
name: startpage-dashboard-state
description: How StartPage dashboard state flows - the active-page projection model, dashboard pages, profiles (capture/apply/import/export/starter templates), shared vs per-page backgrounds, the background view and Playnite separator lines, and the settings window BeginEdit/EndEdit/CancelEdit flow. Use before touching pages, profiles, backgrounds, persistence or anything that reads LandingPageSettings, to avoid the known projection/refresh pitfalls.
---

# Dashboard state

Paths relative to `source/StartPage/`.

## The projection model (read this first)

`LandingPageSettings` keeps the **legacy top-level fields** (`GridLayout`, `BackgroundImagePath`,
`BackgroundAppearance`, `BlurAmount`, ... ) as the **projection of the active page**. Existing
controls/bindings read those. The real per-page data is `DashboardPages` (`Models/DashboardPage.cs`:
`Layout`, `Background` = `DashboardBackground`, `UseGlobalBackground`).

- `DashboardBackground.Capture(settings)` copies projection -> object; `.Apply(settings)` copies object
  -> projection (replaces `BackgroundAppearance` with a new `Copy()` instance, so observers must re-hook).
- `DashboardPages.Ensure(settings)` (startup): dedupe ids, pick active, sync projection, seed
  `GlobalDashboardBackground` for configs saved before shared backgrounds existed.
- Page switching / capture: `ViewModels/DashboardPagesViewModel.cs` (partial `StartPageViewModel`):
  `CaptureCurrentPage` (projection -> page or shared bg), `SwitchPageAsync`, `ApplyPageBackground`,
  `SaveCurrentPage`, page editor `BeginPageEditing`/`EndPageEditingAsync(save)` (snapshot + cancel rollback),
  `DeletePagesAsync` (calls `GridNodeViewModel.OnNodeRemoved` -> plugin `OnViewRemoved`).

## Shared ("global") background

- `EnableGlobalBackground` + page `UseGlobalBackground` (default true) -> page uses
  `LandingPageSettings.GlobalDashboardBackground`. Test: `DashboardPages.UsesGlobalBackground(settings, page)`.
- `ApplyPageBackground(page, force)`: without `force` it **skips** when both `page` and the current
  `SelectedPage` share the global background. Call sites that have *already* set `selectedPage` (cancel,
  rollback, profile apply) must pass `force: true`, otherwise `BackgroundViewModel.RefreshPageBackground()`
  never runs and the old image stays.
- Writes to the projection while applying a page must be wrapped in
  `BackgroundViewModel.IsApplyingPage = true ... finally false`, then `RefreshPageBackground()`.
- Settings window save (`LandingPageSettingsViewModel.EndEdit`, `LandingPageSettings.cs` ~l.489):
  captures the shared background, or re-applies the active page's own background when global was just
  disabled.
- Running-game background is temporary: `plugin.lastBackgroundUri/lastBlur/...` must not be captured into
  page data (see `CaptureCurrentPage`).

## Background rendering

- `ViewModels/BackgroundViewModel.cs`: image source selection (last played / random / file / folder),
  refresh timer, `RefreshPageBackground`.
- `Views/BackgroundView.xaml(.cs)`: one instance inside StartPage and one "global" instance injected
  into Playnite's main window (`LandingPageExtension.SetGlobalBackground`, `UpdateGlobalBackgroundVisibility`).
  `IsGlobalBackground` instance also draws the sidebar/top-bar separator lines (`UpdateLines`) and can
  exclude the sidebar (`ExcludeSidebar`). It looks up theme parts by name (`PART_Sidebar`,
  `PART_ContentView`, `BorderContentHolder`, `PART_Button*`) - cache lookups, `LayoutUpdated` fires
  constantly. Restores the theme's sidebar border on hide/unload.
- `Controls/BackgroundArtwork.cs`, `BackgroundMediaArtwork.cs`, `Utils/BackgroundGifDecoder.cs`,
  `Utils/BackgroundMediaFiles.cs`: images, GIF, video. Effects: `BackgroundEffectsLayer` (in `Controls/BackgroundArtwork.cs`).
- Hovered/selected backgrounds: `BackgroundViewModel.FollowedGame` (last game pointed at or opened via `ShowGameOnDashboard`;
  on a page with a list and no shelves the selected game), published after `DashboardBackgroundCache.LoadAsync` decoded it.
  `BackgroundMediaArtwork` must do nothing per opacity change for still pictures: invalidating it lays out the dashboard every frame.
- Appearance settings: `Settings/BackgroundAppearanceSettings.cs` (has `Copy()` - add new props there; deep-copy
  collections). Step 25.7 per-background options also live there so pages, the shared background and profiles carry them:
  `Boomerang`, playlist (`UsePlaylist`, `Playlist`, order, seconds, wait for media), schedule (`UseSchedule`, `Schedule` of
  `Settings/BackgroundScheduleRule`), `WhileGameRuns`/`GameVolume`, `Motion`/`Parallax`. `SourceProperties` = what Reset keeps.
- Editor: one tabbed `Views/Settings/BackgroundEditorView` (DataContext = `LandingPageSettings`, the projection; tabs Source,
  Look, Framing, Motion, Playback, Playnite window), hosted by the settings Background tab and the page manager (This page > Background sub tab, `PageBackgroundEditor`, whose `SetPath` = `StartPageViewModel.SetPageImage`). File lists:
  `Controls/MediaFileList`.
- Playlist/schedule resolution: `BackgroundViewModel.ScheduledOrPlaylistPath` (schedule > playlist > file > folder > game),
  timers `UpdateSourceTimers` (1 s playlist check, 30 s schedule), `OnClipEnded` from `BackgroundMediaArtwork.ClipEndedEvent`
  (routed, raised on every clip end). Motion/parallax: `Views/BackgroundView.Motion.cs` (transforms on `BackgroundImageLayer`).
  Game running: `BackgroundMediaArtwork.SetGameRunning` (plugin OnGameStarted/Stopped). Boomerang: GIF loop + `StartReverse`.
- Window backdrop (global, not in profiles): `Utils/WindowBackdrop` (DWM system backdrop, restore), `LandingPageExtension.
  ApplyWindowBackdrop` (live on setting change, skipped in Fullscreen). Test: BackgroundPlaylist.
- Playnite sidebar and caption strip (step 25.11, global, not in profiles): settings `Settings/PlayniteChromeSettings` (
  `LandingPageSettings.PlayniteChrome`), engine `Utils/PlayniteChrome` (remembers each changed value - local, binding or none -
  and gives it back; auto-hide = negative margin + translate; buttons via SDK `SidebarItem.Visible` and `SidebarItems.Move`),
  plugin `ApplyPlayniteChrome`/`QueuePlayniteChrome`, settings page `PlayniteChromeTab`, shortcut `Shortcuts.ToggleSidebar`.
  Also: sidebar position (local DockPanel.Dock + turned template parts), theme parts beside the buttons (`Sections`, rules
  `SidebarParts`), glass dock (`ApplyGlassFrame`), hover animation (`ShelfHoverMath.Evaluate` + `UpdateHover`, test hook `HoverAt`).
  Toolbar window/Exit buttons: `Utils/PlayniteWindowCommands`.
  Step 25.16: sidebars that float over the page (Harmony, Mythos) are handled by `DetectFloating`/`PlaceFloating`/`UpdateFloatingInsets`;
  `ApplyOverflow` opens the theme's scroll viewer while every button fits, so growing buttons are not cut; one background color for
  both styles (`UseSidebarColor`/`SidebarColor`/`SidebarColorOpacity`; `DockTint*` only load old files).
  Live preview: `Controls/PlayniteWindowPreview` (sidebar, Background and Covers settings pages; `PreviewReveal`, plugin `PreviewChrome`).
  Never write `PlayniteSettings` (Playnite saves them). Test: PlayniteChrome. Doc: SIDEBAR-AND-TOP-BAR.
- Welcome guide and reset (step 25.16): `Views/WelcomeGuideView` + `ViewModels/WelcomeGuideViewModel` (questions, suggestions), host
  `Views/StartPageView.WelcomeGuide.cs`, apply/undo/reset `ViewModels/StartPageViewModel.WelcomeGuide.cs`, entry points
  `LandingPageExtension.WelcomeGuide.cs`, generated dashboards `Models/DashboardStarterTemplates.Guide.cs` (pages the user fills: `.GuidePages.cs`), answers to settings
  `Models/GuideChoices.cs` (sidebar; also `GuideProvider` pages and `GuideParts`, the installed extensions' theme elements;
  their pages are made in `GuideExtensionPages`, also for the ready-made "Your extensions" dashboard) and `Models/GuideSettings.cs` (the rest), ready-made clips `Settings/ExampleMedia.cs` (downloaded when chosen,
  checked by SHA-256, saved paths go through `ExampleMedia.Resolve`). `LandingPageSettings.WelcomeGuidePending` is on only for new installations and after a reset. Test: WelcomeGuide.
  Doc: WELCOME-GUIDE.
- Search in the extension settings and the widget settings: `Controls/SettingsSearch.cs`. Editors use `controls:SettingsTabs`/`SettingsPage`, never folding `Expander`s (SettingsWindow test checks every XAML file).
- Tests: BackgroundAppearance, BackgroundMedia, BackgroundPlaylist (all reuse the Test-DashboardPages fixture). Doc:
  `docs/ANIMATED-BACKGROUNDS.md`.

## Profiles

`Models/DashboardProfile.cs` (`DashboardProfiles` static): `Capture(settings, name)`, `Export`/`Import`
(JSON, new Id on import), `Validate`, `Prepare(profile, builtinPluginId)`, `ApplyData(settings, snapshot)`,
`ImportOriginalSettings(json)` (original StartPage `config.json`), `Clone<T>` (JSON deep copy - the
canonical way tests round-trip objects). `sharedNames` lists the top-level settings a profile carries
- add new dashboard-wide settings there. VM: `ViewModels/DashboardProfilesViewModel.cs`. Starters:
`Models/DashboardStarterTemplates.cs`. Transitions: `Settings/PageTransitionSettings.cs` bundles effect/duration/direction/custom preset/media; the global one is `LandingPageSettings.GlobalTransition` (DontSerialize; stored in the original Dashboard* properties, which forward to it), a page's own is `DashboardPage.Transition` + `UseOwnTransition` (null until first used; saved with the page, so profiles carry it); `DashboardPages.EffectiveTransition(settings, destination)` picks one at switch time. Shared editor `Views/Settings/TransitionSettingsView` (extension settings Transitions tab, page manager via `Views/StartPageView.PageTransition.cs` with copy from/to global and use on all dashboards; saved presets shared). Presets: `Models/DashboardTransitionPreset.cs`; effects and the GIF/video run in `Controls/TransitionPlayer.cs` (outgoing/incoming elements + `Controls/TransitionMediaLayer.cs`; placements revealed by the effect, instead of it, over it), used by `StartPageView` (snapshot -> page, `Player`) and by `Controls/TransitionPreviewBox.cs` (two sample pages; the editor's `PreviewInBox` mode in the extension settings). Media options: `Settings/TransitionMediaSettings.cs` (`Media.Fit` is the Size option, default Fit). `AfterEnd`/`AfterEndRepeatMs` (also on `StartupIntroSettings`) map to `BackgroundMediaArtwork.EndBehavior`/`EndRepeatMs`: hold the last frame or repeat the first/last part after a non-looping clip ends (MediaFinished still fires once; `RepeatCount` counts repeats; previews use `TransitionMediaLayer.PreviewRepeats` = 3 and `StartupIntroSettingsView.PlanPreview` to show the whole clip plus three repeats; test MediaEndRepeat). Never await an already-finished media task in a wait loop (it spins the UI thread). The launch intro window (`Utils/LaunchIntro.cs`) is not topmost unless `LaunchAboveOtherApps`: a 30 ms timer on its thread moves Playnite-thread windows below it (`KeepAbovePlaynite`, async SetWindowPos) and Playnite is only activated at the end if the intro still had the focus (test LaunchIntroOrder). Tests: DashboardPages, SettingsLayout, SettingsWindow, TransitionMediaFit. Startup animation (global, not in profiles): `Settings/StartupAnimationSettings.cs`
(`LandingPageSettings.StartupAnimation`), engine `Controls/StartupAnimator.cs` (only animates opacity, restores raw local
transform/origin/clip), hookup `Views/StartPageView.Startup.cs` (waits for `IsSelectedPageInitialized`), editor in the page
manager; test StartupAnimation, doc STARTUP-ANIMATIONS. Startup intros: `Settings/StartupIntroSettings.cs` (global
`LandingPageSettings.StartupIntro`, per page `DashboardPage.Intro` - travels with profiles), player `Controls/IntroPresenter.cs`,
adorner host + session bookkeeping `Utils/IntroHost.cs` (coverage = window root or StartPage view), early launch intro
`Utils/LaunchIntro.cs` (plugin ctor, own STA thread/window, held until `PlayniteReady`), launch hook
`LandingPageExtension.PlayStartupIntroAtLaunch`, open/page-switch hooks `Views/StartPageView.Intro.cs`, editor
`Views/Settings/StartupIntroSettingsView` (settings tab + page manager; tabs Media/When/Length/Exit/Framing, `SettingsTabs` key
StartupIntro); test StartupIntro. Step 25.8: `IntroMediaSource.Sequence` (intros only; `IntroPresenter.PlaySequenceAsync`, the
artwork must stay above opacity 0 or it stops loading media), sound fade `BackgroundMediaArtwork.FadeOutSound` (reset only by a new
`MediaUri`), hidden start `LaunchIntro.StartsHidden` + `IntroHost.WaitUntilShownAsync`, `DashboardTransition.Random` resolved in
`TransitionPlayer.Configure` (`PickRandomEffect`, test TransitionPresets).
Tests: DashboardProfiles, StarterProfiles, OriginalSettingsImport, TransitionPresets, ConfigStartup.
Docs: DASHBOARD-PROFILES, DASHBOARD-PAGES, TRANSITION-PRESETS.

Serialization excludes runtime members (`StartPageViewArgs`, `DesignatorSize`, `IsLeaf`, `ViewCount`,
`Item`, `Error`) - Test-DashboardProfiles asserts this; mark new runtime-only props `[JsonIgnore]`.

## Settings window

`LandingPageSettingsView.xaml` pages (a `TabControl` restyled as a left column with group captions from `TabItem.Tag`, a
wrapped row above the content below 720 px, and a search box that hides pages without a match): Behaviour = General (startup,
notifications, library/achievements), Dashboard, Pages and navigation, Keyboard shortcuts, Edit Mode, Performance (`Views/Settings/PerformanceSettingsView`); Look and feel = Covers and
shelves, Background, Transitions, Startup intro; Maintenance = Updates and tools. Legacy options
that no longer affect the widget dashboard (ShowClock, ShowMostPlayedGames, EnableGameActivity, ShowRecentAchievements,
KeepInMemory, global NumberOfGames) stay in `LandingPageSettings` for old configs but have no control. Test: SettingsWindow.
`BeginEdit` clones (`editingClone`) and snapshots JSON; `CancelEdit` restores the clone only if the JSON
changed; `EndEdit` saves only if changed, then raises `SettingsChanged` (plugin re-applies global
background). Per-widget settings are edited on the dashboard (Edit Mode -> Appearance), not here.

## Edit Mode and layout editing (step 25.1)

- Undo/redo/discard: `ViewModels/Layout/LayoutHistory.cs` (one session per Edit Mode on the displayed root; `Checkpoint()` compares a
  structural key, `Apply` rebuilds via `GridNodeViewModel.ReplaceLayout`, reusing live `ViewProperties` by InstanceId and recreating
  removed widgets after the tree exists). `StartPageViewModel.Editing.cs` starts/ends it (`SyncEditSession`, 700 ms checkpoint timer),
  plus clear page, tips, empty-page card, navigation (`NavigationPages` skips `DashboardPage.HideFromNavigation`, wrap-around,
  `NeighborPage`, auto-rotation), start page (`ApplyStartupPage`, once per session, before `Ensure`), duplicate/create-from pages
  (`MakeWidgetsIndependent`: new instance ids, cloned shelves, single-instance extension widgets dropped).
- Panel features: `ViewModels/Layout/GridNodeViewModel.Editing.cs` (sizes, limits, responsive hiding, lock, split into, copy/paste,
  duplicate, move/copy to page, drop zones `ZoneAt`/`CanDrop`/`Drop`, `ApplyChildConstraints` for min/max/hidden/gap/snap/locked
  dividers). New `GridNode` props: `Locked`, `MinSize`, `MaxSize`, `HideBelowWidth/Height`, `Name`, `PanelGap` (root only, -1 = 5 px);
  copy new props in `GridNode.Minimize` and `ReplaceLayout`. Call `RecordHistory()` before and `QueueHistoryCheckpoint()` after new
  layout mutations.
- Views: `Views/GridNodeView.xaml(.cs)` (panel) and `Views/GridNodeEditLayer.xaml(.cs)` (panel menu, overlay, drag handlers; built when Edit Mode first opens, its names are registered on the panel), `Views/StartPageView.Editing.cs` (window-level shortcuts,
  mouse buttons, page-order drag, outline). Do not use `{mu:LandingPageSettings}` for element properties or brush colors (it returns a
  raw Binding); expose a view-model property instead. Test: LayoutEditing. Doc: LAYOUT-EDITING.
- Second 25.1 pass: undo also covers built-in widget settings (`LayoutHistory.Normalized` strips editor toggles
  `EditSectionLayout`/`EditCharts` and shelf `TTL`; changed widgets are closed via `OnNodeRemoved` and recreated). Editors pause the
  history (`Paused`, `Mark`/`RevertTo`) through `StartPageView.Editing.cs` `BeginEditorSession`/`EndEditorSession`; Panel properties
  overlay (`PanelPropertiesOverlay`, raised by `GridNodeViewModel.PanelPropertiesRequested`). Shortcuts: `Settings/ShortcutSettings.cs`
  (`LandingPageSettings.Shortcuts`), capture box `Controls/ShortcutBox.cs`. Time rules: `Settings/StartupPageRule.cs`
  (`StartupPageRules`, `ApplyStartupPage(settings, now)`, `CheckScheduleAsync`). Swipe/touchpad: `HandleSwipe`/`HandleHorizontalWheel`
  (WM_MOUSEHWHEEL hook). Page export/import: `ExportPage`/`ImportPages` (one-page profile format). Restart button: `Utils/PlayniteRestart.cs`
  (reflection on `Playnite.PlayniteApplication.Current.Restart(bool)`; internal types need reflection in PowerShell tests).

## Extra layouts per window size (step 26.3)

- `DashboardPage.Layout` is always the normal tree with every widget, so code that lists a page's widgets needs no change.
  `DashboardPage.Layouts` holds `PageLayout`s (`Models/PageLayout.cs`): conditions, page height, widget size and an
  `Arrangement` of panels that names widgets by `GridNode.WidgetId` only. It is not saved when empty.
- While an extra layout is shown, `RootNodeViewModel.GridNode` is NOT `SelectedPage.Layout`. To save, use
  `CaptureFinishedPage`, never assign the live root to `page.Layout`.
- `StartPageViewModel.Responsive.cs` chooses and swaps (`UpdateLayoutArea` -> 200 ms timer -> `CheckLayoutAsync` ->
  `ShowLayoutAsync`). First enabled match wins; the shown layout has limits that are 24 px looser. Never in Edit Mode, while
  loading or switching pages. Widgets keep their control; only widgets that appear or disappear are opened or closed.
- Removing a widget in an extra layout hides it there; in the normal layout it deletes it from the page. A widget added in an
  extra layout is also added to the normal layout. Undo history is per layout.
- Options of one widget per layout: `PageLayout.Widgets` (`Models/WidgetOverride.cs`, by widget id, only non-empty ones).
  Never write them to the widget's settings (profiles, undo and editors serialize those). `GridNodeViewModel.ApplyContentScale`
  hands them to the live control; `ShelveViewModel.Look` and `ToolbarWidgetView.EffectiveSettings()` return a changed copy.
  Shelf views bind to `Look`; editors, sorting and saving use `ShelveProperties`. A new option: property + `Reset` +
  `ChangesContent` + `Apply` in `WidgetOverride`, and a control in the Layouts card.
- Background framing per layout: `PageLayout.Framing()` -> `BackgroundViewModel.LayoutFraming` -> `BackgroundArtwork.Framing`.
  Do not replace `Appearance` for it: that can restart a GIF or video.
- Anything that copies a page must remap the ids (`PageLayouts.Remap`; `Transfer` for a refreshed starter page).
- The view (`StartPageView.Responsive.cs`) measures `StartPageScrollViewer.ActualWidth/Height`, outside the scroll bar, so a
  layout that scrolls cannot switch itself back. Test: ResponsiveLayouts. Doc: LAYOUT-EDITING.
