# Picks the tests that cover the files you changed, so you do not run the whole suite (~5-12 min) after every edit.
# Usage (from any shell; Windows PowerShell 5.1):
#   powershell.exe -NoProfile -ExecutionPolicy Bypass -File .claude/skills/startpage-test-selection/scripts/select-tests.ps1 [-Run] [-Quick] [-Base <ref>] [-Files a,b] [-All] [-Explain]
#   (no switch)  list the selected tests for the uncommitted changes (tracked edits + new files)
#   -Base        compare against a commit/branch instead (e.g. -Base HEAD~3 or -Base origin/master), plus uncommitted changes
#   -Files       explicit repo-relative paths instead of git (comma separated)
#   -Quick       inner loop: leave out Test-DashboardPages (the 4-12 min test); run it before reporting done
#   -Run         build (Release) and run the selection with run-tests.ps1
#   -All         also the tests that already passed for the files as they are now (default: only what is still needed)
#   -Explain     print which rule picked which tests for every changed file
# Unmapped source files select the FULL suite (safe default): add a rule below when that happens.
param([switch]$Run, [switch]$Quick, [string]$Base, [string[]]$Files, [switch]$All, [switch]$Explain)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..')).Path
$D = 'DashboardPages'
# Tests that execute the Test-DashboardPages.ps1 prefix as their fixture (changing that prefix affects them all).
$fixtureUsers = @('SharedLibrary','HiddenPages','PerformanceStability','PerformanceProfiles','GlobalGameFilter','WidgetEditors','WelcomeGuide','LauncherDashboards','SettingsCenter','AdjacentPanelMerge','BackgroundAppearance','BackgroundMedia','BackgroundPlaylist','WidgetColors','DashboardThemes','DividerWidget','ImageWidgetMedia','LayoutEditing','ResponsiveLayouts','SettingsLayout','SettingsWindow','ShelfLook','ShortcutWidget','StartupAnimation','StartupIntro','ToolbarSizeAndSharing','UtilityWidgets')

# Ordered rules: the first matching regex (against the path relative to source/StartPage/, or the repo path for
# other files) decides. 'NONE' = no test needed, 'ALL' = full suite.
$rules = @(
    # --- no tests: documentation, skills, manifests, release files
    @('\.(md|txt|png|jpg|gif)$', 'NONE'),
    @('^(\.claude|\.agents|docs|AddonManifest|InstallerManifest)/', 'NONE'),
    @('^(extension\.yaml|Properties/AssemblyInfo\.cs)$', 'NONE'),
    @('^(Views/LauncherView\.|Views/PageTabsView|Views/GameFilterView|DashboardGameFilter|Settings/(LauncherSettings|GameFilterSettings))', @('LauncherDashboards','StarterProfiles','SettingsSerialization')),
    @('^(DashboardGameFilter|Settings/GameListFilter|Views/Settings/GameListFilterEditor)', @('GlobalGameFilter','LauncherDashboards','FeaturedGame','SettingsLayout','SettingsWindow')),
    @('^(Models/Layout/LayerLook|ViewModels/Layout/GridNodeViewModel\.Layers)', @('LauncherDashboards','LayoutEditing','SettingsSerialization')),
    # --- tests themselves
    # "#fixture" is the part of Test-DashboardPages.ps1 that other tests run too (see tested-files.ps1).
    @('^tests/Test-DashboardPages\.ps1#fixture$', (@($D) + $fixtureUsers)),
    @('^tests/Test-(\w+)\.ps1$', 'SELF'),
    # --- whole-plugin infrastructure: full suite
    @('^(source/StartPage\.SDK|extern/)', 'ALL'),
    @('^(Markup/LandingPageSettings|ObservableObjectExt\.cs|Models/ObservableObject\.cs|BusyObservableObject\.cs)', 'ALL'),
    # Saving, pages, profiles and the settings window. A setting used by one widget is covered by that widget's own files.
    @('^LandingPageSettings\.cs$', @($D,'SettingsSerialization','SettingsWindow','SettingsLayout','SettingsCenter','DashboardProfiles','StarterProfiles','OriginalSettingsImport','ConfigStartup','PerformanceStability','LayoutEditing')),
    @('^StartPage\.(csproj|sln)$', 'BUILD'),
    @('^Localization/', @('SettingsWindow','SettingsLayout')),
    @('^LandingPageSettingsView', @('SettingsWindow','SettingsLayout')),
    @('^LandingPageExtension\.Updates\.cs$|^Utils/GitHubUpdateChecker', @('UpdateChecker')),
    @('^Utils/ExtensionUpdateChecks', @('ToolbarSizeAndSharing','UpdateChecker')),
    @('^LandingPageExtension\.cs$', @($D,'ConfigStartup','LayoutEditing','ResponsiveLayouts','StarterProfiles','StartupIntro')),
    @('^(Utils/InteractionTrace|Settings/DebugLogSettings)', @('PerformanceStability','SettingsWindow','SettingsSerialization')),
    @('^(ExtensionDiagnostics|Utils/HostWindowDiagnostics)', @($D,'NotificationPanel')),
    # --- dashboard pages, profiles, layout model
    @('^Models/WidgetOverride', @('ResponsiveLayouts','ShelfLook','ToolbarSizeAndSharing',$D)),
    @('^(Models/PageLayout|ViewModels/StartPageViewModel\.Responsive|ViewModels/Layout/GridNodeViewModel\.Responsive|Views/StartPageView\.Responsive)', @('ResponsiveLayouts','LayoutEditing','DashboardProfiles',$D)),
    @('^Models/Layout/ViewProperties\.cs$', @('PanelAppearance','SettingsSerialization','DashboardProfiles','ConfigStartup','LayoutEditing','FeaturedGame','GameDetailWidgets','AchievementWidgets')),
    @('^Models/Layout/AdjacentPanelMerge', @('AdjacentPanelMerge','LayoutEditing')),
    @('^(Models/DashboardThemes|ViewModels/DashboardThemesViewModel)', @('DashboardThemes','WidgetColors','StarterProfiles','LauncherDashboards')),
    @('^(Models/DashboardStarterTemplates\.Launchers|Views/GameLibraryListView|Settings/GameLibraryListSettings|Views/Settings/GameLibraryListSettingsView)', @('LauncherDashboards','StarterProfiles')),
    @('^Models/(DashboardPage|DashboardProfile|Layout/GridNode)', @('DashboardThemes',$D,'DashboardProfiles','SettingsSerialization','ConfigStartup','StarterProfiles','LayoutEditing','ResponsiveLayouts','OriginalSettingsImport')),
    @('^(Models/(DashboardStarterTemplates\.Guide|GuideChoices|GuideSettings)|ViewModels/(WelcomeGuideViewModel|StartPageViewModel\.WelcomeGuide)|Views/(WelcomeGuideView|StartPageView\.WelcomeGuide)|LandingPageExtension\.WelcomeGuide|Controls/GuideMotionPreview)', @('WelcomeGuide','StarterProfiles')),
    @('^Settings/ExampleMedia', @('ExampleMedia','WelcomeGuide','StartupIntro','TransitionMediaFit')),
    @('^Settings/WidgetChoices', @('LayoutEditing','SettingsWindow')),
    @('^Models/DashboardStarterTemplates\.Layers', @('LauncherDashboards','StarterProfiles')),
    @('^(Models/DashboardStarterTemplates|Controls/DashboardTemplatePreview)', @('StarterProfiles','UtilityWidgets',$D)),
    @('^ViewModels/(DashboardPagesViewModel|DashboardProfilesViewModel|StartPageViewModel)', @($D,'HiddenPages','LayoutEditing','ResponsiveLayouts','DashboardProfiles','StartupIntro','ToolbarSizeAndSharing')),
    @('^(Utils/PerformancePolicy|Settings/PerformanceSettings|Views/Settings/PerformanceSettingsView)', @('PerformanceProfiles','BackgroundMedia','BackgroundPlaylist','PanelAppearance','ShelfHover','SettingsWindow','SettingsSerialization')),
    @('^(Controls/PanelPlateHost|Utils/StartupTrace)', @('PageSwitchSpeed','PanelAppearance',$D)),
    @('^Models/SharedLibrary', @('SharedLibrary','GlobalGameFilter','LauncherDashboards','ShelfLook','FeaturedGame','AchievementWidgets','LibraryStatistics',$D)),
    @('^Utils/(SettingsStore|GameUpdates|BoundedImage|PlayniteGameMenu)', @('PerformanceStability','SharedLibrary','ConfigStartup','SettingsSerialization','ShelfLook','ImageWidgetMedia','ExtensionWidgets','LibraryStatistics')),
    @('^(ViewModels/Layout/|Views/GridNode(View|EditLayer)|Views/StartPageView\.Editing)', @($D,'PerformanceStability','LayoutEditing','ResponsiveLayouts','AdjacentPanelMerge','DividerWidget','ShortcutWidget','PanelAppearance')),
    @('^Views/StartPageView\.Startup|^Controls/(StartupAnimator|RevealControl)|^Settings/StartupAnimationSettings', @('StartupAnimation','StartupIntro')),
    @('^Settings/(ExtensionElementSettings|ExtensionIntegrationSettings)|^Utils/(ExtensionCatalog|UniPlaySongBridge|HtmlImageLoader)|^Views/ExtensionElementView|^Views/Settings/ExtensionElementSettingsView|^Controls/ExtensionInfoView', @('ExtensionIntegration','SettingsWindow','SettingsSerialization')),
    @('^Models/ExtensionData|^Settings/ExtensionWidgetSettings|^Utils/UniPlaySongPlayer|^Models/SteamNews|^Utils/WrappedBridge|^Views/(ExtensionGameWidgetView|HowLongToBeatWidgetView|ScreenshotsWidgetView|TrailerLogoWidgetViews|NowPlayingWidgetView|SteamNewsWidgetView|WrappedWidgetView)|^Views/Settings/(ExtensionGameSourceEditor|HowLongToBeatWidgetSettingsView|ScreenshotsWidgetSettingsView|TrailerWidgetSettingsView|LogoWidgetSettingsView|NowPlayingWidgetSettingsView|SteamNewsWidgetSettingsView|WrappedWidgetSettingsView|ExtensionWidgetEditors)', @('ExtensionWidgets','SettingsSerialization')),
    @('^Utils/ThemeWindowBackground|^Views/GridNodeEditLayer\.xaml$', @('ThemeCompatibility','LayoutEditing','DashboardPages')),
    @('^Utils/ProfileStore', @('ProfileStore','PerformanceStability','DashboardProfiles','StarterProfiles')),
    @('^Controls/NumberBoxRepair', @('SettingsCenter','SettingsLayout','SettingsWindow','ExtensionWidgets','UtilityWidgets','LibraryStatistics')),
    @('^Settings/MusicSettings|^Settings/WidgetTextStyle|^Controls/MarqueeHost|^Utils/(WindowsMediaSessions|WinampPlayer|OnlineMusic|MusicHub|PlaybackTimeline)|^Views/Settings/MusicSettingsView', @('MusicSources','ExtensionWidgets','SettingsWindow','SettingsSerialization')),
    @('^Settings/GameFollowSettings|^Models/GameFollowApply|^Utils/GameFollower', @('GameFollow','FeaturedGame','GameDetailWidgets','AchievementWidgets','ExtensionWidgets','SettingsWindow','SettingsSerialization')),
    @('^Settings/GameLaunchSettings|^Utils/GameLaunchCoordinator|^Controls/LaunchEffectOverlay|^Views/Settings/GameLaunchSettingsView', @('GameLaunch','SettingsWindow','SettingsSerialization')),
    @('^Views/StartPageView\.Intro|^Settings/StartupIntroSettings|^Utils/(IntroHost|LaunchIntro)|^Controls/IntroPresenter|^Views/Settings/StartupIntroSettingsView', @('StartupIntro','LaunchIntroOrder','MediaEndRepeat','SettingsLayout')),
    @('^Views/StartPageView\.PageTransition|^Controls/TransitionPlayer|^Views/Settings/TransitionSettingsView', @($D,'TransitionMediaFit','MediaEndRepeat','SettingsLayout')),
    @('^Views/StartPageView\.SettingsCenter', @('SettingsCenter','DashboardThemes')),
    @('^(Utils/PageLife|Views/StartPageView\.Pages)', @($D,'HiddenPages','PageSwitchSpeed','LayoutEditing','PanelAppearance')),
    @('^Views/StartPageView', @($D,'HiddenPages','PageSwitchSpeed','DashboardThemes','SettingsCenter','LayoutEditing','ResponsiveLayouts','StartupAnimation','StartupIntro','ToolbarSizeAndSharing')),
    @('^(Models/DashboardTransitionPreset|Settings/PageTransitionSettings)', @('TransitionPresets','SettingsSerialization','TransitionMediaFit',$D)),
    @('^(Settings/TransitionMediaSettings|Controls/TransitionMediaLayer|Controls/TransitionPreviewBox|Views/Settings/TransitionMediaSettingsView)', @('TransitionMediaFit','MediaEndRepeat','SettingsLayout',$D)),
    @('^(Settings/StartupPageRule|Settings/ShortcutSettings|Utils/PlayniteRestart|Controls/ShortcutBox)', @('LayoutEditing','SettingsSerialization','SettingsWindow','PlayniteChrome')),
    @('^(Utils/PlayniteChrome|Controls/PlayniteWindowPreview|Utils/PlayniteWindowCommands|Settings/PlayniteChromeSettings)', @('PlayniteChrome','SettingsWindow','SettingsSerialization','ToolbarSizeAndSharing')),
    # --- backgrounds and media
    @('^ViewModels/BackgroundViewModel\.cs$', @('BackgroundAppearance','BackgroundPlaylist','SettingsSerialization','LauncherDashboards',$D)),
    @('^(Settings/BackgroundAppearanceSettings|Settings/BackgroundScheduleRule|Controls/BackgroundArtwork\.|Views/BackgroundView|ViewModels/BackgroundViewModel|Views/Settings/BackgroundEditorView|Views/Settings/BackgroundAppearanceSettingsView)', @('BackgroundAppearance','BackgroundPlaylist','SettingsSerialization',$D)),
    @('^(Controls/MediaFileList|Utils/WindowBackdrop)', @('BackgroundPlaylist','SettingsLayout')),
    @('^(Controls/GlassFrost|ViewModels/DashboardLooksViewModel)', @('HiddenPages','BackgroundPlaylist','WidgetColors','DashboardThemes','PanelAppearance','FeaturedGame',$D)),
    @('^Utils/MediaFolder', @('BackgroundPlaylist','DividerWidget','ImageWidgetMedia','StartupIntro','TransitionMediaFit')),
    @('^(Controls/BackgroundMediaArtwork|Utils/BackgroundGifDecoder|Utils/BackgroundMediaFiles)', @('BackgroundMedia','PerformanceProfiles','BackgroundPlaylist','ImageWidgetMedia','MediaEndRepeat','TransitionMediaFit')),
    # --- shared panel look and editor kit
    @('^(Controls/PanelAppearanceFrame|Views/PanelAppearanceView)', @('PanelAppearance','HiddenPages','PageSwitchSpeed','SettingsLayout',$D)),
    @('^(Controls/SectionAppearanceBorder|Controls/FeaturedSectionFrame|Views/Settings/PanelLookEditor|Views/Settings/SectionAppearanceSettingsView)', @('FeaturedGame','GameDetailWidgets','PanelAppearance','SettingsLayout',$D)),
    @('^Controls/(GradientStopsEditor|SettingsSearch|AppearanceLink)', @('WidgetEditors','SettingsWindow','SettingsLayout')),
    @('^Controls/WidgetPalette', @('PanelAppearance','HiddenPages','WidgetColors','SettingsLayout',$D)),
    @('^Controls/(AdaptiveColors|ToolbarButtonLook)', @('WidgetColors','PanelAppearance',$D)),
    @('^Controls/(SettingsLayout|PopupColorPicker|ColorPicker|TextSettingsSelector)', @('SettingsLayout','ColorPickerLayout',$D)),
    @('^Controls/ContentAutoScroll', @('ContentAutoScroll',$D)),
    @('^Controls/FloatingPanel', @('FloatingPanels')),
    @('^Controls/PopupFit', @('PopupFit','SettingsLayout')),
    # Step 25.4: the shared progress look and graphic (shelves, Featured game/Game: widgets, achievement widgets, Recent achievements, statistics goals).
    @('^(Models/ProgressLook|Controls/ProgressGraphic|Views/Settings/ProgressLookEditor)', @('ShelfLook','AdvancedShelfRules','AchievementWidgets','FeaturedGame','PeriodPlaytime','SettingsLayout','DashboardPages')),
    @('^Controls/NotificationPanelCloser', @('NotificationPanel',$D)),
    @('^Utils/PopupHelper', @('PopupZOrder')),
    # --- shelves and Most Played
    @('^Controls/ShelfHover', @('ShelfHover','ShelfLook',$D)),
    @('^(Models/(ShelveProperties|AdvancedShelfRules|GameModel|GameGroup|GameFilters/)|Settings/(ShelvesSettings|ShelfPopupSettings)|ViewModels/(ShelveViewModel|ShelvesViewModel|ShelvesSettingsViewModel)|Views/(ShelveView|ShelvesView|StackedGameCard|ShelfGameInfo|AdvancedShelfRulesView|Settings/ShelfEditorView|Settings/ShelvesSettingsView|Settings/ShelfPopupEditor|GameDetailsPopup)|Controls/(RoundedClip|CardStackPanel|CoverLoader|SidewaysTextBlock|VirtualizingWrapPanel|GameCardGrid)|Converters/ShelfArtworkConverter|ScrollViewerHelper|Converters/)', @('AdvancedShelfRules','PageSwitchSpeed','ShelfPatterns','ShelfLook','ShelfHover','SettingsSerialization','SettingsLayout','FloatingPanels',$D)),
    @('^(Models/GameActivity/|ViewModels/GameActivity/|Views/MostPlayedView|Views/Settings/MostPlayedSettingsView|Views/GameDetails|Controls/TrailerPlayer)', @('AdvancedShelfRules','PageSwitchSpeed','ShelfLook','SettingsLayout',$D)),
    @('^Views/GameActivityView', @($D)),
    # --- widgets
    @('^(Settings/ToolbarWidgetSettings|Models/SharedToolbar|Controls/(NativeToolbarCatalog|SharedToolbarEditor)|Views/ToolbarWidgetView|Views/Settings/ToolbarSettingsView)', @('ToolbarSizeAndSharing','SettingsSerialization','SettingsLayout','DashboardProfiles',$D)),
    @('^(Utils/WindowSizer|Settings/WindowSizePreset|Views/WindowSizeDialog)', @('ToolbarSizeAndSharing',$D)),
    @('^(Settings/TextWidgetSettings|Views/TextWidgetView|Views/Settings/TextWidgetSettingsView)', @('SettingsLayout','DashboardProfiles','SettingsSerialization','UtilityWidgets')),
    @('^(Settings/ClockSettings|Models/Clock|Views/ClockView|Views/Settings/ClockSettingsView)', @('SettingsLayout','DashboardProfiles','UtilityWidgets',$D)),
    @('^(Settings/ImageWidgetSettings|Views/ImageWidgetView|Views/Settings/ImageWidgetSettingsView)', @('ImageWidgetMedia','SettingsLayout','StartupAnimation','UtilityWidgets','ExtensionWidgets','GameFollow')),
    @('^(Settings/DividerWidgetSettings|Views/DividerWidgetView|Controls/Divider|Views/Settings/DividerWidgetSettingsView)', @('DividerWidget','SettingsLayout','UtilityWidgets')),
    @('^(Settings/ShortcutWidgetSettings|Views/ShortcutWidgetView|Utils/(ShortcutLauncher|ShortcutIcons|WebsiteIconCache)|Views/Settings/ShortcutWidgetSettingsView)', @('ShortcutWidget','WebsiteIcons','SettingsLayout','UtilityWidgets')),
    @('^(Controls/(SettingsTabs|AnalogClockFace|WidgetMediaView|VideoControls)|Models/TextPlaceholders|Settings/NotesWidgetSettings|Views/NotesWidgetView|Views/Settings/NotesWidgetSettingsView|Settings/RandomGameSettings|Views/RandomGameView|Views/Settings/RandomGameSettingsView)', @('UtilityWidgets','SettingsLayout','DashboardThemes','StartupAnimation')),
    @('^(Controls/AchievementBadges|Settings/(AchievementWidgetSettings|AchievementLevels|AchievementsProvider)|PlayniteAchievementsProvider|IAchievementsProvider|Models/(GameAchievementList|ShelfAchievementProgress|AchievementDataWatcher|IAchievement|IGameAchievementsInfo|SuccessStory/)|ViewModels/(PlayniteAchievements/|SuccessStory/|RecentAchievementsViewModel|AchievementsSettingsViewModel)|Views/(AchievementWidgetView|RecentAchievementsView|Settings/AchievementWidgetSettingsView|Settings/AchievementsSettingsView))', @('AchievementWidgets','ShelfLook','SettingsLayout','SettingsSerialization',$D)),
    @('^(Settings/LibraryStatisticsSettings|Models/(LibraryStatistics|PeriodPlaytime|AchievementStatistics|StatisticsPeriod)|Views/LibraryStatisticsView|Controls/LibraryChartPlot|Views/Settings/LibraryStatisticsSettingsView)', @('LibraryStatistics','LibraryChartPlot','PeriodPlaytime','SettingsLayout',$D)),
    @('^(Settings/(FeaturedGameSettings|GameListFilter)|Models/(FeaturedDescription|FeaturedGameSelection|GameDetailWidgets|SimilarGames|StoreSimilarGames)|Views/FeaturedGameView|Controls/LibraryDescriptionRenderer|Views/Settings/(FeaturedGameSettingsView|GameDetailSettingsView|GameWidgetOptionsView))', @('FeaturedGame','GameDetailWidgets','LibraryDescription','SettingsLayout',$D)),
    # --- legacy original layout (sidebar no longer opens it): build only
    @('^(Views/(LandingPageView|GameCover|LoadingView|GridNodePresetsView)|ViewModels/(LandingPageViewModel|GridNodePresetsViewModel)|Models/(LandingPage|Layout/GridNodePreset)|Controls/GroupListBox|IStartPageViewModel|Models/Objects/)', 'BUILD')
)

. (Join-Path $repo '.claude\skills\startpage-recipes\scripts\tested-files.ps1')
$state = [ordered]@{}; $memory = @{}
if ($Files) { $changed = @($Files | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim().Replace('\','/') } | Where-Object { $_ }) }
else {
    $state = Get-ChangedState $repo; $changed = @($state.Keys)
    if (!$All) { $memory = Read-TestMemory }
    if ($Base) { Push-Location $repo; try { $changed += @(git -c core.safecrlf=false diff --name-only "$Base...HEAD" 2>$null) } finally { Pop-Location } }
    $changed = @($changed | Where-Object { $_ } | Sort-Object -Unique)
}
if (!$changed.Count) { 'No changed files: nothing to test.'; exit 0 }

$existing = @(Get-ChildItem (Join-Path $repo 'tests\Test-*.ps1') | ForEach-Object { $_.BaseName -replace '^Test-','' })
$selected = New-Object System.Collections.Generic.HashSet[string]; $covered = New-Object System.Collections.Generic.HashSet[string]
$build = $false; $unmapped = @()
foreach ($file in $changed) {
    $path = $file -replace '^source/StartPage/',''
    # Tests that already passed with this exact content of the file.
    $seen = $memory[$file]; $same = $seen -and $seen.Hash -eq $state[$file]; $passed = $(if ($same) { @($seen.Tests) } else { @() })
    $hit = $null
    foreach ($rule in $rules) { if ($path -match $rule[0]) { $hit = $rule; break } }
    if (!$hit) {
        if ($file -match '^source/StartPage/.*\.(cs|xaml)$') { $tests = 'ALL' }
        else { if ($Explain) { "  $file -> no tests (not plugin code)" }; continue }
    } else { $tests = $hit[1] }
    if ($tests -eq 'SELF') { $tests = @($Matches[1]) }
    if ($tests -eq 'NONE') { if ($Explain) { "  $file -> NONE" }; continue }
    if ($file -match '\.(cs|xaml|csproj|sln)$' -and !$same) { $build = $true }
    if ($tests -eq 'BUILD') { if ($Explain) { "  $file -> BUILD" }; continue }
    if ($tests -eq 'ALL') { $tests = $existing; $build = $build -or !$same }
    # Step 25.17: every editor and settings model is also covered by the test that opens and resets every widget's settings.
    if ($path -match '^(Settings/|Views/Settings/|Views/PanelAppearanceView|Controls/(Settings|PanelAppearanceFrame|WidgetPalette|PopupColorPicker)|Models/Layout/ViewProperties|LandingPageSettingsView)') { $tests = @($tests) + 'WidgetEditors' }
    $needed = @($tests | Where-Object { $existing -contains $_ -and $passed -notcontains $_ } | Select-Object -Unique)
    foreach ($t in @($tests)) { if ($passed -contains $t) { [void]$covered.Add($t) } }
    if (!$hit -and $needed.Count) { $unmapped += $file }
    if ($Explain) { "  $file -> $(if (!$needed.Count) { "already passed" } elseif ($needed.Count -eq $existing.Count) { 'ALL' } else { $needed -join ', ' })" }
    foreach ($t in $needed) { [void]$selected.Add($t) }
}
$list = @($selected | Sort-Object); $full = $list.Count -eq $existing.Count
$covered.ExceptWith($selected)
$skipped = $Quick -and ($list -contains $D)
if ($Quick) { $list = @($list | Where-Object { $_ -ne $D }) }

if ($unmapped) { "Unmapped plugin files (add a rule in select-tests.ps1): $($unmapped -join ', ')" }
if ($full) { "FULL SUITE ($($list.Count) tests)$(if ($skipped) { ' without DashboardPages (-Quick)' })" }
elseif (!$list.Count) { if ($build) { 'No test covers these files: build only.' } elseif ($covered.Count) { 'Nothing left to test: every test for these changes already passed.' } else { 'No tests needed for these changes.' } }
else { "Tests ($($list.Count)): $($list -join ',')" }
if ($covered.Count) { "Already passed for the files as they are now: $($covered.Count) (repeat them with -All)" }
if ($skipped) { "NOTE: DashboardPages skipped (-Quick); run it once before reporting the change as done." }
if (!$Run) { exit 0 }

$runner = Join-Path $repo '.claude\skills\startpage-recipes\scripts\run-tests.ps1'
if (!$list.Count) {
    if ($build) { Push-Location (Join-Path $repo 'source\StartPage'); try { $out = msbuild StartPage.sln /p:Configuration=Release /t:Rebuild /v:minimal /nologo 2>&1; $bad = $out | Select-String ' error | warning CS'; if ($bad) { $bad | Select-Object -First 20 | ForEach-Object { $_.Line }; exit 100 } else { 'build ok' } } finally { Pop-Location } }
    exit 0
}
& $runner -Build -Only ($list -join ',')
exit $LASTEXITCODE
