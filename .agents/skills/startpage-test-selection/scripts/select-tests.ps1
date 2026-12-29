# Picks the tests that cover the files you changed, so you do not run the whole suite (~5-12 min) after every edit.
# Usage (from any shell; Windows PowerShell 5.1):
#   powershell.exe -NoProfile -ExecutionPolicy Bypass -File .claude/skills/startpage-test-selection/scripts/select-tests.ps1 [-Run] [-Quick] [-Base <ref>] [-Files a,b] [-Explain]
#   (no switch)  list the selected tests for the uncommitted changes (tracked edits + new files)
#   -Base        compare against a commit/branch instead (e.g. -Base HEAD~3 or -Base origin/master), plus uncommitted changes
#   -Files       explicit repo-relative paths instead of git (comma separated)
#   -Quick       inner loop: leave out Test-DashboardPages (the 4-12 min test); run it before reporting done
#   -Run         build (Release) and run the selection with run-tests.ps1
#   -Explain     print which rule picked which tests for every changed file
# Unmapped source files select the FULL suite (safe default): add a rule below when that happens.
param([switch]$Run, [switch]$Quick, [string]$Base, [string[]]$Files, [switch]$Explain)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..')).Path
$D = 'DashboardPages'
# Tests that execute the Test-DashboardPages.ps1 prefix as their fixture (changing that prefix affects them all).
$fixtureUsers = @('PerformanceStability','PerformanceProfiles','GlobalGameFilter','WidgetEditors','WelcomeGuide','LauncherDashboards','SettingsCenter','AdjacentPanelMerge','BackgroundAppearance','BackgroundMedia','BackgroundPlaylist','WidgetColors','DashboardThemes','DividerWidget','ImageWidgetMedia','LayoutEditing','SettingsLayout','SettingsWindow','ShelfLook','ShortcutWidget','StartupAnimation','StartupIntro','ToolbarSizeAndSharing','UtilityWidgets')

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
    @('^tests/Test-DashboardPages\.ps1$', (@($D) + $fixtureUsers)),
    @('^tests/Test-(\w+)\.ps1$', 'SELF'),
    # --- whole-plugin infrastructure: full suite
    @('^(source/StartPage\.SDK|extern/)', 'ALL'),
    @('^(LandingPageSettings\.cs|Markup/LandingPageSettings|ObservableObjectExt\.cs|Models/ObservableObject\.cs|BusyObservableObject\.cs)', 'ALL'),
    @('^StartPage\.(csproj|sln)$', 'BUILD'),
    @('^Localization/', @('SettingsWindow','SettingsLayout')),
    @('^LandingPageSettingsView', @('SettingsWindow','SettingsLayout')),
    @('^LandingPageExtension\.Updates\.cs$|^Utils/GitHubUpdateChecker', @('UpdateChecker')),
    @('^LandingPageExtension\.cs$', @($D,'ConfigStartup','LayoutEditing','StarterProfiles')),
    @('^(ExtensionDiagnostics|Utils/HostWindowDiagnostics)', @($D,'NotificationPanel')),
    # --- dashboard pages, profiles, layout model
    @('^Models/Layout/ViewProperties\.cs$', @('PanelAppearance','SettingsSerialization','DashboardProfiles','ConfigStartup','LayoutEditing','FeaturedGame','GameDetailWidgets','AchievementWidgets')),
    @('^Models/Layout/AdjacentPanelMerge', @('AdjacentPanelMerge','LayoutEditing')),
    @('^(Models/DashboardThemes|ViewModels/DashboardThemesViewModel)', @('DashboardThemes','WidgetColors','StarterProfiles','LauncherDashboards')),
    @('^(Models/DashboardStarterTemplates\.Launchers|Views/GameLibraryListView|Settings/GameLibraryListSettings|Views/Settings/GameLibraryListSettingsView)', @('LauncherDashboards','StarterProfiles')),
    @('^Models/(DashboardPage|DashboardProfile|Layout/GridNode)', @('DashboardThemes',$D,'DashboardProfiles','SettingsSerialization','ConfigStartup','StarterProfiles','LayoutEditing','OriginalSettingsImport')),
    @('^(Models/(DashboardStarterTemplates\.Guide|GuideChoices|GuideSettings)|ViewModels/(WelcomeGuideViewModel|StartPageViewModel\.WelcomeGuide)|Views/(WelcomeGuideView|StartPageView\.WelcomeGuide)|LandingPageExtension\.WelcomeGuide|Controls/GuideMotionPreview)', @('WelcomeGuide','StarterProfiles')),
    @('^Settings/ExampleMedia', @('ExampleMedia','WelcomeGuide','StartupIntro','TransitionMediaFit')),
    @('^Settings/WidgetChoices', @('LayoutEditing','SettingsWindow')),
    @('^Models/DashboardStarterTemplates\.Layers', @('LauncherDashboards','StarterProfiles')),
    @('^(Models/DashboardStarterTemplates|Controls/DashboardTemplatePreview)', @('StarterProfiles','UtilityWidgets',$D)),
    @('^ViewModels/(DashboardPagesViewModel|DashboardProfilesViewModel|StartPageViewModel)', @($D,'LayoutEditing','DashboardProfiles','StartupIntro','ToolbarSizeAndSharing')),
    @('^(Utils/PerformancePolicy|Settings/PerformanceSettings|Views/Settings/PerformanceSettingsView)', @('PerformanceProfiles','BackgroundMedia','BackgroundPlaylist','PanelAppearance','ShelfHover','SettingsWindow','SettingsSerialization')),
    @('^Utils/(SettingsStore|GameUpdates|BoundedImage|PlayniteGameMenu)', @('PerformanceStability','ConfigStartup','SettingsSerialization','ShelfLook','ImageWidgetMedia','ExtensionWidgets','LibraryStatistics')),
    @('^(ViewModels/Layout/|Views/GridNode(View|EditLayer)|Views/StartPageView\.Editing)', @($D,'PerformanceStability','LayoutEditing','AdjacentPanelMerge','DividerWidget','ShortcutWidget','PanelAppearance')),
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
    @('^Views/StartPageView', @($D,'DashboardThemes','SettingsCenter','LayoutEditing','StartupAnimation','StartupIntro','ToolbarSizeAndSharing')),
    @('^(Models/DashboardTransitionPreset|Settings/PageTransitionSettings)', @('TransitionPresets','SettingsSerialization','TransitionMediaFit',$D)),
    @('^(Settings/TransitionMediaSettings|Controls/TransitionMediaLayer|Controls/TransitionPreviewBox|Views/Settings/TransitionMediaSettingsView)', @('TransitionMediaFit','MediaEndRepeat','SettingsLayout',$D)),
    @('^(Settings/StartupPageRule|Settings/ShortcutSettings|Utils/PlayniteRestart|Controls/ShortcutBox)', @('LayoutEditing','SettingsSerialization','SettingsWindow','PlayniteChrome')),
    @('^(Utils/PlayniteChrome|Controls/PlayniteWindowPreview|Utils/PlayniteWindowCommands|Settings/PlayniteChromeSettings)', @('PlayniteChrome','SettingsWindow','SettingsSerialization','ToolbarSizeAndSharing')),
    # --- backgrounds and media
    @('^ViewModels/BackgroundViewModel\.cs$', @('BackgroundAppearance','BackgroundPlaylist','SettingsSerialization','LauncherDashboards',$D)),
    @('^(Settings/BackgroundAppearanceSettings|Settings/BackgroundScheduleRule|Controls/BackgroundArtwork\.|Views/BackgroundView|ViewModels/BackgroundViewModel|Views/Settings/BackgroundEditorView|Views/Settings/BackgroundAppearanceSettingsView)', @('BackgroundAppearance','BackgroundPlaylist','SettingsSerialization',$D)),
    @('^(Controls/MediaFileList|Utils/WindowBackdrop)', @('BackgroundPlaylist','SettingsLayout')),
    @('^(Controls/GlassFrost|ViewModels/DashboardLooksViewModel)', @('BackgroundPlaylist','WidgetColors','DashboardThemes','PanelAppearance','FeaturedGame',$D)),
    @('^Utils/MediaFolder', @('BackgroundPlaylist','DividerWidget','ImageWidgetMedia','StartupIntro','TransitionMediaFit')),
    @('^(Controls/BackgroundMediaArtwork|Utils/BackgroundGifDecoder|Utils/BackgroundMediaFiles)', @('BackgroundMedia','PerformanceProfiles','BackgroundPlaylist','ImageWidgetMedia','MediaEndRepeat','TransitionMediaFit')),
    # --- shared panel look and editor kit
    @('^(Controls/PanelAppearanceFrame|Views/PanelAppearanceView)', @('PanelAppearance','SettingsLayout',$D)),
    @('^(Controls/SectionAppearanceBorder|Controls/FeaturedSectionFrame|Views/Settings/PanelLookEditor|Views/Settings/SectionAppearanceSettingsView)', @('FeaturedGame','GameDetailWidgets','PanelAppearance','SettingsLayout',$D)),
    @('^Controls/(GradientStopsEditor|SettingsSearch|AppearanceLink)', @('WidgetEditors','SettingsWindow','SettingsLayout')),
    @('^Controls/WidgetPalette', @('PanelAppearance','WidgetColors','SettingsLayout',$D)),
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
    @('^(Models/(ShelveProperties|AdvancedShelfRules|GameModel|GameGroup|GameFilters/)|Settings/(ShelvesSettings|ShelfPopupSettings)|ViewModels/(ShelveViewModel|ShelvesViewModel|ShelvesSettingsViewModel)|Views/(ShelveView|ShelvesView|StackedGameCard|ShelfGameInfo|AdvancedShelfRulesView|Settings/ShelfEditorView|Settings/ShelvesSettingsView|Settings/ShelfPopupEditor|GameDetailsPopup)|Controls/(RoundedClip|CardStackPanel|CoverLoader|SidewaysTextBlock|VirtualizingWrapPanel)|Converters/ShelfArtworkConverter|ScrollViewerHelper|Converters/)', @('AdvancedShelfRules','ShelfPatterns','ShelfLook','ShelfHover','SettingsSerialization','SettingsLayout','FloatingPanels',$D)),
    @('^(Models/GameActivity/|ViewModels/GameActivity/|Views/MostPlayedView|Views/Settings/MostPlayedSettingsView|Views/GameDetails|Controls/TrailerPlayer)', @('AdvancedShelfRules','ShelfLook','SettingsLayout',$D)),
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

if ($Files) { $changed = @($Files | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim().Replace('\','/') } | Where-Object { $_ }) }
else {
    Push-Location $repo
    try {
        # core.safecrlf=false: git's LF/CRLF warnings on stderr stop Windows PowerShell 5.1 when errors are terminating.
        $changed = @(git -c core.safecrlf=false diff --name-only HEAD 2>$null) + @(git ls-files --others --exclude-standard 2>$null)
        if ($Base) { $changed += @(git -c core.safecrlf=false diff --name-only "$Base...HEAD" 2>$null) }
    } finally { Pop-Location }
    $changed = @($changed | Where-Object { $_ } | Sort-Object -Unique)
}
if (!$changed.Count) { 'No changed files: nothing to test.'; exit 0 }

$selected = New-Object System.Collections.Generic.HashSet[string]
$all = $false; $build = $false; $unmapped = @()
foreach ($file in $changed) {
    $path = $file -replace '^source/StartPage/',''
    $hit = $null
    foreach ($rule in $rules) { if ($path -match $rule[0]) { $hit = $rule; break } }
    if (!$hit) {
        if ($file -match '^source/StartPage/.*\.(cs|xaml)$') { $unmapped += $file; $all = $true; if ($Explain) { "  $file -> UNMAPPED (full suite)" } }
        elseif ($Explain) { "  $file -> no tests (not plugin code)" }
        continue
    }
    $tests = $hit[1]
    if ($tests -eq 'SELF') { $tests = @($Matches[1]) }
    if ($Explain) { "  $file -> $($tests -join ', ')" }
    if ($tests -eq 'ALL') { $all = $true; continue }
    if ($tests -eq 'NONE') { continue }
    if ($tests -eq 'BUILD') { $build = $true; continue }
    if ($file -match '\.(cs|xaml)$') { $build = $true }
    foreach ($t in @($tests)) { [void]$selected.Add($t) }
    # Step 25.17: every editor and settings model is also covered by the test that opens and resets every widget's settings.
    if ($path -match '^(Settings/|Views/Settings/|Views/PanelAppearanceView|Controls/(Settings|PanelAppearanceFrame|WidgetPalette|PopupColorPicker)|Models/Layout/ViewProperties|LandingPageSettingsView)') { [void]$selected.Add('WidgetEditors') }
}
$existing = @(Get-ChildItem (Join-Path $repo 'tests\Test-*.ps1') | ForEach-Object { $_.BaseName -replace '^Test-','' })
if ($all) { $list = $existing; $build = $true } else { $list = @($selected | Where-Object { $existing -contains $_ } | Sort-Object) }
$skipped = $Quick -and ($list -contains $D)
if ($Quick) { $list = @($list | Where-Object { $_ -ne $D }) }

if ($unmapped) { "Unmapped plugin files (add a rule in select-tests.ps1): $($unmapped -join ', ')" }
if ($all) { "FULL SUITE ($($list.Count) tests)$(if ($skipped) { ' without DashboardPages (-Quick)' })" }
elseif (!$list.Count) { if ($build) { 'No test covers these files: build only.' } else { 'No tests needed for these changes.' } }
else { "Tests ($($list.Count)): $($list -join ',')" }
if ($skipped) { "NOTE: DashboardPages skipped (-Quick); run it once before reporting the change as done." }
if (!$Run) { exit 0 }

$runner = Join-Path $repo '.claude\skills\startpage-recipes\scripts\run-tests.ps1'
if (!$list.Count) {
    if ($build) { Push-Location (Join-Path $repo 'source\StartPage'); try { $out = msbuild StartPage.sln /p:Configuration=Release /t:Rebuild /v:minimal /nologo 2>&1; $bad = $out | Select-String ' error | warning CS'; if ($bad) { $bad | Select-Object -First 20 | ForEach-Object { $_.Line }; exit 100 } else { 'build ok' } } finally { Pop-Location } }
    exit 0
}
& $runner -Build -Only ($list -join ',')
exit $LASTEXITCODE
