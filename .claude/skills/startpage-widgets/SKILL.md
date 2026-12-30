---
name: startpage-widgets
description: File map of every StartPage dashboard widget (ViewId -> view, settings class, Appearance editor, test script, doc) plus checklists for adding a widget or a widget setting. Use before changing, debugging or adding any widget, shelf, toolbar, chart, achievement, featured/game-detail, divider, shortcut, image, text or clock feature, to open the right files directly instead of searching.
---

# Widget map

Paths are relative to `source/StartPage/`. Tests are `tests/Test-<Name>.ps1`, docs are `docs/`.
All built-in widgets share PluginId `a6a3dcf6-9bfe-426c-afb0-9f49409ae0c5`.

## How a widget is wired (4 places)

1. **Registry** `LandingPageExtension.GetAvailableViews` (~l.750): `StartPageViewArgsBase { ViewId, Name, Description, AllowMultipleInstances }`.
2. **Factory** `LandingPageExtension.GetStartPageView(id, instanceId)` (~l.840) creates the control;
   `OnViewRemoved(viewId, instanceId)` (~l.925) disposes it and removes per-instance state.
3. **Per-instance settings** live on `Models/Layout/ViewProperties.cs` (`TextSettings`, `ClockSettings`,
   `DividerSettings`, `ShortcutSettings`, `ImageSettings`, `ToolbarSettings`, `AchievementSettings`,
   `LibraryStatisticsSettings`, `FeaturedGameSettings`, `GameDetailSettings`), so they persist inside the
   page layout `GridNode` and copy with profiles automatically. Exception: shelves (below).
4. **Appearance editor**: `Views/PanelAppearanceView.xaml` shows one editor per ViewId via
   `DataTrigger Binding="{Binding GridNode.ViewProperties.ViewId}" Value="..."`. Common panel styling
   (background/border/title) is in the same view (model `PanelAppearance`, drawn by `Controls/PanelAppearanceFrame.cs` on
   `PanelFrame` in `GridNodeView.xaml`: gradients, shadow/glow, hover, looping animations, presets; Test-PanelAppearance, doc PANEL-APPEARANCE); `Views/Settings/PanelLookEditor` (step 25.17: the one look editor, pages Colors/Frame/Title/Effects; `Section="True"`) is reused
   by featured/detail sections. Legacy gear-settings come from `GetStartPageViewSettings` (only
   MostPlayed, GameShelves, RecentAchivements).

## Widgets

| ViewId | View | Settings / model | Editor (`Views/Settings/`) | Tests | Doc |
| --- | --- | --- | --- | --- | --- |
| `GameShelves` | `Views/ShelvesView`, `ShelveView`, `ShelfGameInfo.cs`, `Controls/ShelfHover.cs`; hover popup `Views/GameDetailsPopup` (look/size/placement/trailer/Glass in `.xaml.cs`, details built in `GameDetailsPopup.Content.cs`, step 25.12) | `Settings/ShelvesSettings.cs` (`Popup` = `Settings/ShelfPopupSettings.cs`; per shelf `ShelveProperties.PopupOverride`, `ShelveViewModel.HasOwnPopup`/`EffectivePopup`, `ShelvesViewModel.PopupSettings`/`RequestShowDetails`), `Models/ShelveProperties.cs`, `Models/AdvancedShelfRules.cs`; VMs `ShelvesViewModel`, `ShelveViewModel` | `ShelfEditorView` (tabbed per-shelf editor; popup editor `ShelfPopupEditor` in Shelf settings and a shelf's Hover tab, DataContext `ShelveViewModel`; hosted by the shelf popup in `ShelveView.xaml` and by `ShelvesSettingsView` via the live `ShelvesViewModel`; `HoverOnly` shows just the Hover tab), `ShelvesSettingsView`, `Views/AdvancedShelfRulesView` | AdvancedShelfRules, ShelfPatterns, ShelfHover, SettingsLayout, FloatingPanels, ShelfLook (renders the real ShelveView/MostPlayedView) | SHELVES, SHELF-PATTERNS, SHELF-HOVER-EFFECTS |
| `ToolbarWidget` | `Views/ToolbarWidgetView.cs` (renders `EffectiveSettings()`: own or shared; button look via `Controls/ToolbarButtonLook.cs`, step 25.7), `Controls/NativeToolbarCatalog.cs`; window size item `window.size` -> `Utils/WindowSizer.cs`, `Views/WindowSizeDialog`, `Settings/WindowSizePreset.cs` | `Settings/ToolbarWidgetSettings.cs` (`Defaults()` = 7 items, `KeepOwnToolbar`); shared source `Models/SharedToolbar.cs` + `LandingPageSettings.UseSharedToolbar/SharedToolbarId` | `Controls/SharedToolbarEditor` hosting `ToolbarSettingsView` | DashboardPages, ToolbarSizeAndSharing | DASHBOARD-PAGES |
| `TextWidget` | `Views/TextWidgetView` (code-behind `Apply`/`Fit`: font, case, shadow, shrink to fit, link; live values via `Models/TextPlaceholders.cs`) | `Settings/TextWidgetSettings.cs` | `TextWidgetSettingsView` (tabs Text/Look/Effects) | UtilityWidgets, SettingsLayout, SettingsSerialization, DashboardProfiles | UTILITY-WIDGETS |
| `ImageWidget` | `Views/ImageWidgetView` (still `Image` + `Controls/BackgroundMediaArtwork` for GIF/video; folder slideshow `Slides`/`Advance`, caption, corners/flips/blur, `ImageClickAction`; step 25.10 `GameArtwork` source: `GameArtworkSlides` (ImageRotater, screenshots, Playnite art) for the game from `Utils/GameFollower.cs`, web pictures in `Show`) | `Settings/ImageWidgetSettings.cs` (`ApplyTo` media options, `NextImage()`, `Artwork`/`GameSource`/`ArtworkFallback`) | `ImageWidgetSettingsView` (tabs Image/Look/Playback/Caption/Click) | UtilityWidgets, ImageWidgetMedia, ExtensionWidgets, GameFollow, DashboardProfiles, DashboardPages | UTILITY-WIDGETS, ANIMATED-BACKGROUNDS |
| `DigitalClock` | `Views/ClockView` (code-behind `Apply` arranges greeting/time/date), `Models/Clock.cs` (`GreetingString`, `TimeChanged`), `Controls/AnalogClockFace.cs` | `Settings/ClockSettings.cs` (`ConvertTime` time zone, `NeedsSeconds`) | `ClockSettingsView` (tabs Clock/Text/Layout/Effects; Text keeps the `TextSettingsSelector` Time/Date/Greeting) | UtilityWidgets, SettingsLayout, DashboardProfiles | UTILITY-WIDGETS |
| `DividerWidget` | `Views/DividerWidgetView.cs` (`ApplyExtras`/`PlaceOrnament`: media on the line/behind/repeated + label; `DividerDrawing.Gap` cuts the line, also in the connection layer), `Controls/DividerRenderer.cs`, `DividerConnectionLayer.cs`, `Controls/WidgetMediaView.cs` | `Settings/DividerWidgetSettings.cs` | `DividerWidgetSettingsView` (tabs Divider/Placement/Image/Label/Connections) | DividerWidget, UtilityWidgets, AdjacentPanelMerge | UTILITY-WIDGETS |
| `ShortcutWidget` | `Views/ShortcutWidgetView.cs` (launcher grid, `AddHover`), `Utils/ShortcutLauncher.cs` (File, Command kinds), `ShortcutIcons.cs`, `WebsiteIconCache.cs` | `Settings/ShortcutWidgetSettings.cs` | `ShortcutWidgetSettingsView` (tabs Shortcuts/Layout/Look) | ShortcutWidget, UtilityWidgets, WebsiteIcons | UTILITY-WIDGETS |
| `RandomGame` | `Views/RandomGameView.cs` (code-only; `GamesSource`/`ResolvePath` hooks, `Roll`, roll timer) | `Settings/RandomGameSettings.cs` (`Candidates`, `Pick` with recent history) | `RandomGameSettingsView` (tabs Games/Look/Buttons) | UtilityWidgets | UTILITY-WIDGETS |
| `ExtensionElement` (step 25.10) | `Views/ExtensionElementView.cs` (code-only; hosts `plugin.GetGameViewControl(name)` and sets `PluginUserControl.GameContext`; hooks `SelectedGame`/`HoveredGame`/`LastPlayedGame`/`FindPlugin`) | `Settings/ExtensionElementSettings.cs`; known extensions and their theme elements in `Utils/ExtensionCatalog.cs` | `ExtensionElementSettingsView` (tabs Element/Game/Look) | ExtensionIntegration | GAME-LAUNCH (Extensions) |
| `HowLongToBeatTimes`, `GameScreenshots`, `GameTrailer`, `GameLogo`, `MusicNowPlaying`, `SteamNews`, `PlayniteWrapped` (step 25.10; add-menu group "Extensions", `GridNodeViewModel.WidgetCategory`; Steam feed in `Models/SteamNews.cs`; Wrapped by reflection in `Utils/WrappedBridge.cs`) | `Views/ExtensionGameWidgetView.cs` (generic base: game source, hover delay, message), `HowLongToBeatWidgetView.cs`, `ScreenshotsWidgetView.cs`, `TrailerLogoWidgetViews.cs`, `NowPlayingWidgetView.cs`, `SteamNewsWidgetView.cs`, `WrappedWidgetView.cs` (code-only) | `Settings/ExtensionWidgetSettings.cs`; data readers `Models/ExtensionData.cs` (test hooks `ExtensionsDataRoot`/`ConfigurationRoot`), `Utils/UniPlaySongPlayer.cs` | `HowLongToBeatWidgetSettingsView`, `ScreenshotsWidgetSettingsView`, `TrailerWidgetSettingsView`, `LogoWidgetSettingsView`, `NowPlayingWidgetSettingsView`, `SteamNewsWidgetSettingsView`, `WrappedWidgetSettingsView` (+ shared `ExtensionGameSourceEditor`; code-behind in `ExtensionWidgetEditors.cs`) | ExtensionWidgets | EXTENSIONS |
| `GameLibraryList` (step 25.13, launcher dashboards) | `Views/GameLibraryListView.cs` (code-only; flat virtualized rows `GameListRow`: Favorites/Recent/All or grouped; search; selection runs `ShowOnDashboard`, double-click/Enter plays; hooks `GamesSource`/`IconPath`/`RunAction`) | `Settings/GameLibraryListSettings.cs` (`LibraryListFilter`/`LibraryListGrouping`/`LibraryListSort`) | `GameLibraryListSettingsView` (tabs Games/Look/Clicks) | LauncherDashboards | DASHBOARD-THEMES |
| `LauncherBrowser`, `LauncherRail`, `LauncherSpotlight` (step 25.15; browser, carousel, spotlight) | `Views/LauncherView` (one control for the three ids; `GamesSource`, layer handling via `BackgroundLayer`, trailer preview, `MoveTile`/`OpenDetails`/`CloseDetails` for navigation; a spotlight behind a shelf follows the game pointed at: `FollowsHover`, `HoverChangedElsewhere`) | `Settings/LauncherSettings.cs` (`LauncherLayout`, `FollowShelf`, `GameLimit`) | templates `LauncherEditor`/`LauncherBrowseOptions`/`LauncherSpotlightOptions` in `PanelAppearanceView.xaml` | LauncherDashboards | FULLSCREEN-COMPARISON |
| `GameFilters` (step 25.15) | `Views/GameFilterView.cs` (code-only); shared state `DashboardGameFilter.cs` (`Matches`/`Includes`/`CountOr`/`Watch`): every widget that lists games must use it | `Settings/GameFilterSettings.cs` | template `GameFilterEditor` | LauncherDashboards | FULLSCREEN-COMPARISON |
| `PageTabs` (step 25.15) | `Views/PageTabsView` (also the fixed tabs of a page's launcher options); buttons drawn by `Controls/ToolbarButtonLook.cs` | `PageTabsSettings` in `Settings/LauncherSettings.cs`, based on `ToolbarButtonSettings` (`Settings/ToolbarWidgetSettings.cs`) | template `PageTabsEditor` | LauncherDashboards, StarterProfiles | FULLSCREEN-COMPARISON |
| `NotesWidget` | `Views/NotesWidgetView.cs` (code-only; edits on the dashboard save after 1.5 s, `SaveOverride` test hook) | `Settings/NotesWidgetSettings.cs` (`NoteItem`, `Add`, `ClearDone`) | `NotesWidgetSettingsView` (tabs Items/Behaviour/Look; `Format`/`Parse` list text) | UtilityWidgets | UTILITY-WIDGETS |
| `AchievementProgress`, `AchievementFinishNext`, `AchievementGoals`, `GameAchievementList`, `RecentAchivements` (sic - keep the typo, it is a persisted id) | `Views/AchievementWidgetView.cs` (Recent wraps `RecentAchievementsView`) | `Settings/AchievementWidgetSettings.cs` (`IsWidget`, `Create(id)`); data `PlayniteAchievementsProvider.cs`, `ViewModels/SuccessStory/*`, `ViewModels/PlayniteAchievements/*` | `AchievementWidgetSettingsView.cs` (code-only, tabbed since 25.5: pages `GamesPage`/`AchievementsPage`/`ContentPage`/`ProgressPage`/`GoalsPage` + Look sub-pages `LayoutPage`/`TextPage`/`ColorsPage`; `KindPages()` per widget kind, `Only(element,kinds)` hides options per widget, `ShowPage`), `AchievementsSettingsView`; rarity/hidden/points on `GameAchievementEntry` (SQL `LoadWithDetails` falls back for old databases) | AchievementWidgets, SettingsLayout | ACHIEVEMENT-DASHBOARD |
| `LibraryStatistics`, `LibraryChart` | `Views/LibraryStatisticsView.cs` (`chartOnly` ctor flag; + `.Insights.cs`: playtime format, period counters, comparisons, goals `DecorateCounter`, charts over time `TimeSeries`, doughnut total), `Controls/LibraryChartPlot.cs` (line/area, average/trend/goal lines) | `Settings/LibraryStatisticsSettings.cs` (+ `.Insights.cs`: step 25.4 options, `PeriodCounters`), `CounterPlacement.Goal`, `Models/LibraryStatistics.cs`, `Models/PeriodPlaytime.cs` (`PeriodSession`, previous/rolling periods, streaks, `Buckets`/`SessionBuckets`), `Models/AchievementStatistics.cs` (achievement counters), `Models/StatisticsPeriod.cs` (custom periods shared in `LandingPageSettings.StatisticsPeriods` + profile `sharedNames`, `CustomPeriodCounter`, `RangeTotals`); chart periods use `LibraryStatisticsIndex.Calculate(...,periodSeconds)` | `LibraryStatisticsSettingsView` (tabs: statistics Counters/Periods/Breakdowns/Goals/Layout/Text/Colors, selected chart Chart/Data/Labels/Text/Colors, chart list has none; sections under `Pages` list their pages in `Tag`; `ShowPage`) | LibraryStatistics, LibraryChartPlot, PeriodPlaytime, SettingsLayout, DashboardPages | LIBRARY-STATISTICS |
| `FeaturedGame` | `Views/FeaturedGameView.cs` (+ `.Look.cs`: artwork types/effects/motion, trailer, slideshow, transitions, rotation, artwork clicks, styled buttons, link icons, similar games), `Controls/FeaturedSectionFrame.cs` | `Settings/FeaturedGameSettings.cs` (+ `.Look.cs`: step 25.3 options, `SourceProperties`/`TextLookProperties` copy lists), `Models/FeaturedGameSelection.cs` (sources, first-N), `Models/FeaturedDescription.cs`, `Models/SimilarGames.cs` | `FeaturedGameSettingsView` (tabs Game/Content/Text/Artwork/Sections/Scrolling, `ShowPage`); new options in the shared `GameWidgetOptionsView` (each group is a DataTemplate, built only when in `Parts`; a new group also goes in `groupNames`) (`Parts="Source,Sync,Title,..."`) | FeaturedGame, LibraryDescription, SettingsLayout, DashboardPages | FEATURED-GAME |
| `GameDetail{Artwork,Title,Description,Activity,Details,Library,Scores,Links,Actions,Similar}` | `FeaturedGameView(detail)` | `Models/GameDetailWidgets.cs` (`Definitions`, `Find`, `CreateSettings`) -> `FeaturedGameSettings` | `GameDetailSettingsView` (tabs Game/Content/Artwork/Look/Scrolling per widget) + `GameWidgetOptionsView` | GameDetailWidgets, SettingsLayout, DashboardPages | GAME-DETAIL-WIDGETS |
| `MostPlayed` | `Views/MostPlayedView` (cover sizes in `ApplySizes`; styles, info card, hover and popup from `MostPlayedLook.Shelf`, a full `ShelveProperties`; the banner stack style of shelves and Most Played is `Controls/CardStackPanel.cs` + `Views/StackedGameCard.xaml`) | `ViewModels/GameActivity/MostPlayedViewModel.cs` (`Look`), `Models/GameActivity/MostPlayedOptions.cs` (`MostPlayedOptions` rows + `MostPlayedLookSettings`; both global on `LandingPageSettings`, in profile `sharedNames`) | `MostPlayedSettingsView` (own pages Timeframes/Display; Filters/Rules/Look/Hover/Popup host `ShelfEditorView { EmbeddedPage = ... }` over a `ShelveViewModel { EditorOnly = true }`) | AdvancedShelfRules (options, look), SettingsLayout, ShelfLook | SHELVES |
| `WeeklyActivity` | `Views/GameActivityView` | `ViewModels/GameActivity/GameActivityViewModel.cs` | - | - | - |

`MostPlayed` / `WeeklyActivity` return `null` unless the GameActivity extension data folder
(`ExtensionsDataPath/afbb1a0d-04a1-4d0c-9afa-c6e42ca855b4/GameActivity`) exists.

Progress graphics (step 25.4): every progress bar/ring is drawn by `Controls/ProgressGraphic.cs` (`Build`/`BuildPanel`, `ProgressGraphicHost` for XAML templates) from an `IProgressLook` (`Models/ProgressLook.cs`). `ShelveProperties` and `FeaturedGameSettings` implement it with their `Achievement*` properties; `ProgressLook` is the stand-alone look (`LibraryStatisticsSettings.GoalLook`, `AchievementWidgetSettings.ProgressLook`/`RecentProgressLook`, created from the old graphic/colors when missing). One editor for all: `Views/Settings/ProgressLookEditor` (DataContext = any look; `Presets`, `Placeholders`, `Defaults`). Step 25.5 look options: `AchievementBarVertical`, `AchievementGap`, `AchievementBarGap` (shared); `SideWidth`/`SideArrangement`/`SideAlignment` only on `ProgressLook` (achievement card sides, `AchievementWidgetView.SideLayout`; editor `AllowSideBars`). A new look option must be added to `IProgressLook`, `ProgressLook`, `ShelveProperties` (+ `ResetAchievementLook`, `displayOnlyProperties`), `FeaturedGameSettings` and the editor. Test: AchievementWidgets, ShelfLook.

Shared infrastructure: `Controls/WidgetPalette.cs` (Add-widget catalog), `Controls/PopupColorPicker.cs` /
`ColorPicker.xaml` (color fields), `Controls/TextSettingsSelector.cs`, `Controls/SectionAppearanceBorder.cs`,
`Controls/FloatingPanel.cs` (Test-FloatingPanels), `Controls/ContentAutoScroll.cs` (Test-ContentAutoScroll).

Editor layout kit `Controls/SettingsLayout.cs` (Test-SettingsLayout): `SettingsField` (label above a control),
`SettingsHint`, `SettingsSlider` (label + full-width slider + numeric box), `TextFormatBar` (size + B/I + popup
color swatch), `SettingsColumns` (2 columns, stacks below 150 px each; `SettingsColumns.Span`). Use it for new or
reworked editors. Tabbed editors in XAML (step 25.6): `Controls/SettingsTabs.cs` - `<controls:SettingsTabs x:Name="Tabs" Key="WidgetId">`
with `<controls:SettingsPage Header=".." Tip="..">` children (`Pills="True"` for sub-tabs, `ShowPage(header)`, reopens on the last page per Key)
and `SettingsHeading` for section titles. Controls on a hidden page are not measured: tests must `ShowPage` before reading layout. All built-in editors converted (Library statistics/charts, Featured, Game detail and Achievement with
targeted edits that keep their named sections); the rest are listed in `CUSTOMIZATION-ROADMAP.md`
("Consistent, compact widget settings"). Add each converted editor to the fit/unchanged-on-open loop in the test. Inner kit bindings go through
`SettingsLayout.Bind` (proxy + `SetCurrentValue`); never bind inner controls TwoWay straight to the owner's DP, or
template-applied bindings (DataTemplate rows) get replaced on the first write-back.

Rules for every editor (step 25.17, checked by Test-WidgetEditors):
- Text size + bold/italic (+ color) = one `TextFormatBar`, never Bold/Italic check boxes. A local `CheckBox` style sets the wrapping `ContentTemplate` (`<TextBlock Text="{Binding}" TextWrapping="Wrap"/>`), or long labels are cut off.
- The panel look, the widget's font and its text, icon, chart, highlight and accent colors exist only in the Appearance tab
  (`PanelAppearance`). A widget editor links there with `controls:AppearanceLink` and keeps only what is specific to one part (a line's
  style, a button color, statistics value/label fonts). Old per-widget values are load-only and moved by `ViewProperties.MoveTextLook`.
- One reset per widget: **Reset widget settings** (`ViewProperties.ResetWidgetSettings`, a case per ViewId; keep what the user typed or
  chose). Other reset buttons name what they reset; never "Reset options".
- `SettingsHeading` for headings, `SettingsSlider` for bounded sizes, a number box in a `SettingsField` for counts, days, goals and
  coordinates, `FontList.Lazy` font boxes, units `(ms)`, `(px)`, `(seconds)`, `(%)`, "Corner radius", "Follow the Windows animation setting".
- Editors with their own tab strip implement `ISearchableSettingsPages`, so the search of the widget window finds their pages.

## Shelves are special

Shelf settings are **not** on `ViewProperties`: they live in
`LandingPageSettings.ShelveInstanceSettings[instanceId]` (dictionary keyed by the node InstanceId),
created on first view in `ShelvesViewModel` ctor (new shelves via `AddShelfAsync`/`ShelveProperties.CreatePreset`), saved from `shelvesViewModels` in
`LandingPageExtension` (~l.704), captured by `DashboardProfile` as `Snapshot.Shelves`, and removed in
`OnViewRemoved`. Any new shelf-level feature must survive profile capture/apply and page deletion.
A look-only shelf property must be added to `ShelveProperties.displayOnlyProperties` (or start with `Hover`), otherwise
changing it re-queries the library; that list is also what **Use this look on every shelf** / **Reset look** copy (`CopyLook`).
Playnite's `ObservableObject` fires on unchanged writes, so `ShelveViewModel.SelectionValueChanged` skips re-queries for
unchanged simple values (call `RememberSelectionValues` after changing selection properties while unsubscribed).
Selections of `LargeShelfThreshold` (80)+ games fill in batches (`ApplyInStepsAsync`, `IsLoadingGames`/`LoadingProgress`, the
`ShelfLoadingPanel` in `ShelveView.xaml`) and set `IsLargeShelf`, which makes `ShelveView.ApplyVirtualization` use a
virtualizing panel (`Controls/VirtualizingWrapPanel` for a Cover grid, in a grouped one a panel per group, which follows the list's scrolling itself; it uses containers again, so a card must follow its DataContext and never remember its first game; pictures through `Converters/ShelfArtworkConverter`,
kept at the size shown); tests must pump the dispatcher until `IsLoadingGames` is false. Append new `SortingField`/`GroupingField`/`Timeframe` values at the end (saved as numbers).

The Add view menu (`GridNodeViewModel.WidgetMenuEntries`) leaves out `LandingPageSettings.HiddenWidgets` (General > Choose your widgets,
`Settings/WidgetChoices.cs`); new widgets are listed there by themselves. Unknown widgets keep their data and show `ShowMissingWidget`.

## Checklist: add a setting to an existing widget

1. Property with default in the widget's `Settings/*.cs` (pattern: `private T x = default; public T X { get => x; set => SetValue(ref x, Clamp(value)); }`).
   If the class has a `Copy()` method, add the property there too (e.g. `BackgroundAppearanceSettings.Copy`, easy to forget).
2. Control in the editor (`Views/Settings/<Widget>SettingsView.xaml`), bound to the property.
3. Render it in the view; react to `PropertyChanged` if the view caches visuals.
4. Persisted-compat: old JSON without the property must load with the old behaviour.
5. Test: extend the widget's test (round-trip via `[LandingPage.Models.DashboardProfiles]::Clone(...)`), run it.
6. Update the widget doc.

## Checklist: add a new widget

Registry entry + factory branch + `OnViewRemoved` cleanup (if it holds timers/subscriptions) +
`ViewProperties` settings property (lazy `?? (x = new ...)` getter so old layouts load) +
`PanelAppearanceView.xaml` editor trigger + `StartPage.csproj` `<Compile>`/`<Page>` items +
a `tests/Test-<Widget>.ps1` + README feature table / doc + `CUSTOMIZATION-ROADMAP.md`.

## Panel looks and widget colors (step 25.7)

- Every widget panel draws through `Controls/PanelAppearanceFrame.cs` (fill, border, shadow, hover; frosted glass via
  `Controls/GlassFrost.cs` `FrostLayer`; Material You surfaces) and its content/title colors through `Controls/WidgetPalette.cs`
  (custom colors, or adaptive Readable / Material You from `Controls/AdaptiveColors.cs`). Featured/detail sections use
  `Controls/SectionAppearanceBorder.cs` with the same appearance model. A new widget needs nothing extra to follow them.
- Dashboard-wide colors: `LandingPageSettings.WidgetColorMode` + `Material*`; per panel `PanelAppearance.ColorMode`; presets incl.
  "Glass" and "Material You"; one-click looks in `ViewModels/DashboardLooksViewModel.cs`; step 25.13 dashboard themes (Manage dashboard pages > Theme: catalog and what each theme sets in `Models/DashboardThemes.cs`, apply/reset in `ViewModels/DashboardThemesViewModel.cs`, menu in `Views/StartPageView.xaml` `PageLookSection`). Test: WidgetColors, BackgroundPlaylist, DashboardThemes; doc `docs/DASHBOARD-THEMES.md`.

## Global game filter (step 25.17)

`LandingPageSettings.GlobalGameFilter` (a `GameListFilter`; General > Global game filter; never in profiles) hides games in every widget.
`DashboardGameFilter` keeps a read-only copy (`SetGlobal`, applied on load, save and reset); each widget can ignore it with
`ViewProperties.IgnoreGlobalGameFilter`, shown once in `PanelAppearanceView` for widgets in `ViewProperties.ShowsGames`.
A new widget that shows games must: be added to `ShowsGames`, call `DashboardGameFilter.Matches(game, DashboardGameFilter.Ignores(this))`
(read `Ignores` before starting a worker), and use `Watch` (or `OnIgnoreChanged`) to refresh. View models implement `IGlobalFilterOwner`.
Editor for any `GameListFilter`: `Views/Settings/GameListFilterEditor`. Test: GlobalGameFilter.

## Layered areas ("Fullscreen layers", add-menu group General)

Not a widget: a `GridNode` group with `BackgroundLayer` (`Full` = background takes no space, the menu entry's default; `First`/`Last` = keeps
its own slot, used by the Home layouts) and a `LayerLook` (`Models/Layout/LayerLook.cs`: shade, blur, corners, space, hover).
Styling and arrangements in `ViewModels/Layout/GridNodeViewModel.Layers.cs`, placement in `ApplyChildConstraints`, Edit Mode bar `LayerBar` in
`Views/GridNodeEditLayer.xaml`, options `LayerSettings` in Panel properties (`StartPageView.xaml`). Use `GridNode.BackgroundChild`/`SizedChildren`,
never the first/last index. Test: LauncherDashboards; doc FULLSCREEN-COMPARISON.
