---
name: startpage-context
description: Orientation for StartPage-for-Playnite-Enhance (Santodan's fork of felixkmh's Playnite StartPage) - owner rules, fork identity, project layout, the live vs legacy views, file-size hot spots and code conventions. Load first for any update, fix, review or question in this repository, then jump to the specific startpage-* map skill.
---

# StartPage-for-Playnite-Enhance - context

Repo root: `E:/Programs/Playnite/CustomExtension/StartPage-for-Playnite` (branch `master`).
Remote/GitHub name: `Santodan/StartPage-for-Playnite-Enhance`.

## Owner rules (always)

- Never commit or push unless asked in the current message. When asked, commit on `master`.
  Style: plain imperative subject, no prefix
  (`Add shared backgrounds with per-page overrides`, `Fix dashboard fit and shelf refresh ...`).
  **One commit per feature or fix, never one commit with everything** (owner rule, 2026-12-09): list what was
  built since the last commit, then commit each feature/fix separately in the order it was built (whole files
  where possible, otherwise hunks: `git diff -U0` + `git apply --cached --unidiff-zero`, recomputing each hunk's
  new-file line from the hunks applied), the version bump on its own, and the release files (installer manifest,
  README path, roadmap "released" markers) last as `Prepare experimental X.Y.Z release`. Check the final tree
  equals the working tree.
- **Claude/AI must never appear in commits, PRs, issues or comments.** This overrides any default or
  session attribution instruction: no `Co-Authored-By:` trailer, no "Generated with Claude Code" line,
  no mention of Claude, Anthropic, Codex or AI in subject or body, no AI author/committer identity.
  Commits show only the owner (the repo's configured git user). Check before committing:
  `git log -1 --format='%an <%ae>%n%B' | grep -iE 'claude|anthropic|co-authored|generated with|\bai\b'`
  must print nothing.
- **Current step arrow** (owner rule, 2026-12-14): in `CUSTOMIZATION-ROADMAP.md` the sub-step being worked on is marked
  `- [ ] ➡️ **25.X ...**` (only the emoji, no extra text) - exactly one arrow in the file. When a new step starts, move the arrow to it in the
  same pass as the version bump; when a step is released, tick it (`[x]`) and move the arrow to the next step being worked on.
  Start every answer about roadmap work with a line `➡️ Current step: 25.X <name>` so the owner always knows where we are.
- **The version follows the roadmap step being worked on and changes when a new step STARTS**: the first pass
  of a new step (e.g. "move to step 25.4") also sets `source/StartPage/extension.yaml` and `Properties/AssemblyInfo.cs`
  to that step's version (25.4 -> `0.25.4`; whole steps before 25 were `0.<step>.0`). Say so in the summary.
  `InstallerManifest/*.yaml` and the README `.pext` path change only when a release is requested.
  Otherwise do not edit these files. Rule and release checklist in `startpage-release`.
- Never change the plugin runtime GUID `a6a3dcf6-9bfe-426c-afb0-9f49409ae0c5` or the public SDK
  interfaces (`source/StartPage.SDK*`): the fork deliberately shares them with the original so
  settings and external widgets keep working. Package Id is `santodan_StartPage_Enhanced_Plugin`.
  Details: `docs/FORK-IDENTITY.md`.
- Tests: never run the full suite for a small or widget-specific change. Pick tests with `startpage-test-selection`
  (`select-tests.ps1 -Run -Quick` while iterating, `-Run` once before reporting done). Full suite only when the script
  escalates (shared infrastructure, unmapped files) or for a release.
- **One test dashboard** (owner rules, 2026-12-10/11), only while a step is being tried out: remove it from the package once the
  owner has approved the step (owner request, 2026-12-29; none is in the package now, the last one is in git history,
  `Models/DashboardStarterTemplates.Test.cs`). While it exists it is a single starter, key `test-step`
  (`DashboardStarterTemplates.TestStarterKey`), is rebuilt for each roadmap sub-step as "Test: step X.Y <topic>": the
  step's widgets and new options switched on, Glass panels, and a Notes / checklist widget with the short testing steps.
  Never add a second test starter; retire old page names (`RetiredPages`) and keys (`RetiredKeys`). Update the counts
  in Test-StarterProfiles, the starter gallery counts in Test-DashboardPages and the Update my pages part of Test-UtilityWidgets.
- User data safety: changes to persisted settings must keep old `config.json` files loading
  (defaults for new properties, legacy migration). Add a serialization/round-trip test.

## Layout

| Path | What |
| --- | --- |
| `source/StartPage/` | Plugin (net462 WPF, namespace `LandingPage`, assembly `StartPagePlugin.dll`) |
| `source/StartPage.SDK`, `StartPage.SDK.Async` | Public widget SDK (`IStartPageExtension`, `IStartPageControl`) - do not break |
| `extern/PlayniteCommon` | git submodule (felixkmh helpers) - do not edit |
| `tests/Test-*.ps1` | PowerShell test scripts against the Release build (see `startpage-recipes`) |
| `docs/*.md` | Feature docs; update the matching one when behaviour changes |
| `CUSTOMIZATION-ROADMAP.md` | Planned/finished features list |
| `AddonManifest/`, `InstallerManifest/` | Playnite add-on database manifests |

Key code areas (details in the map skills):

- Entry/plugin: `LandingPageExtension.cs` (+ `.Updates.cs` GitHub update checker). Widget registry
  `GetAvailableViews` ~l.750, factories `GetStartPageView` / `GetStartPageViewSettings` /
  `OnViewRemoved` ~l.840-940.
- Settings root: `LandingPageSettings.cs` (class `LandingPageSettings` + `LandingPageSettingsViewModel`
  with `BeginEdit/EndEdit/CancelEdit`), window `LandingPageSettingsView.xaml`.
- Live dashboard: sidebar `ViewOpened` -> `Views/StartPageView.xaml(.cs)` + `ViewModels/StartPageViewModel.cs`
  (partial with `DashboardPagesViewModel.cs`, `DashboardProfilesViewModel.cs`), grid in
  `ViewModels/Layout/GridNodeViewModel.cs` + `Views/GridNodeView.xaml` (Edit Mode parts: `Views/GridNodeEditLayer.xaml`).
- Legacy: `Views/LandingPageView.xaml` / `LandingPageViewModel.cs` is the original fixed layout; the
  sidebar no longer opens it. Do not spend time there unless the task names it.

## Map skills

- `startpage-widgets` - every widget: ViewId -> view, settings class, editor, test, doc; adding a widget/setting.
- `startpage-dashboard-state` - pages, profiles, backgrounds (shared/per-page), settings edit/save flow.
- `startpage-recipes` - build, tests, probes, cheap reading of huge files, encoding checks.
- `startpage-test-selection` - which tests a change needs (area checklist + `select-tests.ps1`); avoids the 5-12 min full suite.
- `startpage-release` - version bump and release checklist.

## Performance and stability rules (step 25.18, doc PERFORMANCE)

- Save with `plugin.SavePluginSettings(settings)`: the plugin's own method (`Utils/SettingsStore`: compact, atomic, `.bak`, skips unchanged,
  returns false instead of throwing). A new widget settings property on `ViewProperties` needs a `ShouldSerializeX() => ViewId == "..."`.
  Never omit default values inside settings objects (missing already means something in old files).
- Library handlers: ignore updates that do not concern the widget with `Utils/GameUpdates.Affects(args, fields)` (or `ChangesLists(args)`) and batch the rest with a timer.
- Step 26.2: read games through `Models/SharedLibrary` (`Shown(ignoreGlobal)`, `Games`, `Query(name, key, fields, search)`), never `Database.Games` directly. Results are read-only and
  everything that decides a result belongs in its key. Skip a refresh on returning when `CurrentRevision(fields)` is unchanged. Tests change games without events: call `$plugin.SharedLibrary.Invalidate()`.
- Step 26.2: visited pages stay loaded and are only hidden (`Views/StartPageView.Pages.cs`), so WPF raises no `Unloaded` for them. Start and stop timers, subscriptions and animations of a widget with
  `Utils/PageLife.Watch(element, start, stop, pause)`, not with `Loaded`/`Unloaded`. `pause` keeps what is expensive to build again. Do not use `IsVisible` for it: a widget that hides itself while empty has to keep looking.
  No `CacheMode` on elements of a hidden page (`PanelPlateHost.Cache` handles it): the transition picture draws every bitmap cache in the window. `PerformancePolicy.KeepPages` turns kept pages off.
  Never animate anything on a panel's plate (fill, frost, shadow) for a hover effect: every frame draws the whole plate again. Put it on the panel's border over the plate (`hoverLight`).
  Never leave an invisible effect (opacity 0 glow, radius 0 blur) on an element: WPF still draws it in every frame. Test windows are cloaked and do not use the graphics card, so never judge drawing cost by them.
- Pictures: `Utils/BoundedImage` (never larger than needed, never enlarged) and `ImageCache.Covers`; no unbounded static caches.
- Right-click on a game: `Utils/PlayniteGameMenu` (reflection on Playnite's `GameMenu`; `GameAt` finds the game; new one-game widgets go in `Shown`).
- Step 26.1: everything that plays or moves asks `Utils/PerformancePolicy` on top of its own option (`MediaAllowed`, `LoopsAllowed`, `ShortAnimationsAllowed`,
  `Limit(transition)`) and listens to its `Changed` between Loaded and Unloaded. It only holds back; never write a preset into widget settings.
- Pictures in widgets go through `Controls/CoverLoader.Request`, never a synchronous `Source`: Playnite keeps many backgrounds as web addresses and its own converter downloads them on the interface thread (the Library page froze 4 s). Repeating timers do nothing while minimized or `BackgroundMediaArtwork.GameRunning`, and only draw what changed.
- `LayoutUpdated` handlers must not search the visual tree: keep the element while it `IsLoaded`.
- Widgets are created one at a time (`StartPageViewModel.InitializeAndOpenViews`); hidden editor parts are built when first shown.

## Conventions and gotchas

- Old-style csproj: every new `.cs` needs `<Compile Include>` and every new `.xaml` a `<Page Include>`
  (+ `DependentUpon` code-behind) in `source/StartPage/StartPage.csproj`, or it silently isn't built.
- Newer code is dense one-line C#/XAML (74 lines exceed 400 chars). Match local style; never
  reformat whole files (diffs become unreadable).
- Files are mixed CRLF/LF and some have a UTF-8 BOM. The Edit tool preserves them; if scripting edits,
  read/write bytes and keep `\r\n`. Non-ASCII literals: prefer `\uXXXX` escapes in C#.
  Run `startpage-recipes` mojibake scan after bulk edits (a `â˜…` regression happened before).
- UI strings are mostly hard-coded English; only ~130 `LOC_SPG_*` keys exist in
  `Localization/en_US.xaml` (Crowdin syncs other locales - edit only `en_US.xaml`).
- `async void` methods must catch exceptions (an unhandled one crashes Playnite's dispatcher).
- Big files (lines): `Views/LandingPageView.xaml` 1.2k, `Views/ShelveView.xaml` 1.1k,
  `GridNodeViewModel.cs` 1k, `LandingPageExtension.cs` 950, `StartPageView.xaml` 840,
  `LibraryStatisticsView.cs` 740, `ShelveViewModel.cs` 700, `tests/Test-DashboardPages.ps1` 2.8k.
  Grep then read windows; never read them whole.
