# CODEX 6.3 Astra Recommendations

## StartPage Enhanced for Playnite Desktop

**Design principle** — A user who chooses a clock, search and one shelf should pay only for those features. Someone who wants a cinematic dashboard should be able to build it with the same extension. Keep customization optional, preserve saved designs and stop unnecessary work when features are unused.

This is a proposal alongside the [customization roadmap](CUSTOMIZATION-ROADMAP.md). The numbers below are local to this document. The roadmap already assigns 25.19 to release readiness. If these proposals are adopted, move that review to the end or renumber the additions. Existing features are starting points for the proposed work.

## Five priorities

1. Centralize resource management so a game can take priority over the dashboard.
2. Link widgets to shared styles so one edit can redesign a whole dashboard.
3. Adapt layouts to window size and available content, reclaiming empty space.
4. Give users a visual designer for game cards across shelves and search.
5. Investigate an optional companion Desktop theme for the parts of Playnite outside StartPage.

## Proposed additions

| Step | Scope | Priority | Expected runtime cost or benefit |
|---|---|---|---|
| 25.20 | Performance profiles and resource management | Essential | Less idle and background work |
| 25.21 | Shared library data and caching | Essential | Fewer scans and duplicate decodes |
| 25.22 | Responsive layouts and breakpoints | Essential | Low if changes are batched |
| 25.23 | Global design variables and linked styles | Essential | Low |
| 25.24 | Conditional visibility | Essential | Can eliminate hidden work |
| 25.25 | Game card designer | Essential | Depends on template complexity |
| 25.26 | Desktop navigation | High | Low |
| 25.27 | Dynamic content and variables | High | Low with targeted updates |
| 25.28 | Search and command palette | High | Mainly while searching |
| 25.29 | Context menus and interactions | High | Negligible while idle |
| 25.30 | Artwork and media management | High | Lower decode and memory costs |
| 25.31 | Widget containers | High | Can reduce active widget count |
| 25.32 | Advanced layout editor | High | Mostly in Edit Mode |
| 25.33 | Desktop customization | High | Theme-dependent |
| 25.34 | Diagnostics | High | On demand |
| 25.35 | Community packages | Medium | Mainly during import and export |
| 25.36 | Safe mode and recovery | Medium | Mainly during saves and recovery |
| 25.37 | Performance certification | Essential | Verification only |

These are engineering expectations. Establish a baseline before claiming improvements.

## Phase 1 — Performance foundation

Continue the investigations in roadmap steps 25.9–25.13 and 25.17–25.18. Use 25.18 to record the first baseline with the scenarios in 25.37 and to compare results as the work progresses. Start collecting the timings needed for 25.34 here.

### 25.20 — Performance profiles and resource management

Add a **Performance** category with three presets and a Custom option. Recommend Balanced by default for new configurations. Apply runtime overrides without rewriting saved appearance, animation or media preferences.

| Setting | Ultra Light | Balanced | Quality |
|---|---|---|---|
| Background video | Off | On demand | Enabled |
| Animated GIFs | Static frame | Limited frame rate | Original timing |
| Cover resolution | Reduced | Adaptive | High |
| Blur and shadows | Off | Limited | Full |
| Hover animations | Off | On | On |
| Page transitions | None | Simple | Full |
| Background preloading | Off | Limited | On |
| Inactive widgets | Suspended | Suspended | Configurable |
| Memory cache | Small | Adaptive | Large |
| Statistics | On demand | Event-driven | Event-driven |

Allow separate policies for minimizing, losing focus, switching Playnite views, running a game, using battery power, entering Windows energy saver and leaving the dashboard idle. Suspend aggressively while minimized or playing by default. Coordinate with Splash Plus and existing running-game media controls.

Available actions should include pausing video and audio, freezing GIFs, lowering frame rates, suspending animations and refreshes, releasing unused artwork, unloading hidden pages, suppressing expensive effects and pausing compatible integrations. When conditions overlap, keep restrictions in effect until every applicable reason clears.

**Acceptance check** — Switch from Quality to Ultra Light, start a game, minimize Playnite, close the game and restore Playnite. Media should stay paused while minimized. Returning to Quality should restore the saved design and respect anything the user manually paused.

### 25.21 — Shared library data and intelligent caching

[ShelvesViewModel.cs](source/StartPage/ViewModels/ShelvesViewModel.cs) already shares a snapshot between shelves in a widget. Measure duplicate work across separate widgets, statistics, charts and Featured Game before extending that approach.

- Share one read-only library snapshot per relevant database revision. Reuse platform, source, genre and category lookups, achievement data and decoded artwork.
- Share identical filter results only when all inputs match, including ordering, exclusions from earlier shelves and time-dependent rules. Coalesce simultaneous requests and cancel obsolete work without interrupting other consumers.
- Invalidate only affected results. A favorite change should update favorite indicators and dependent queries without refreshing unrelated charts.
- Bound caches by memory use, evict unused entries and release old revisions. Compare retained memory against the cost of recomputing results.
- Standardize the built-in widget lifecycle internally while preserving the existing public SDK and external widget compatibility.

| State | Expected behavior |
|---|---|
| Visible | Render and update relevant content |
| Outside viewport | Suspend expensive rendering |
| Hidden | Avoid unnecessary refreshes and mark stale data for later |
| Inactive page | Keep minimal state such as selection and scroll position |
| Unloaded | Release subscriptions, timers, media and other resources |
| Game running | Apply the selected performance policy across states |

Audit [shelf virtualization](source/StartPage/Views/ShelveView.xaml), wrapping grids, compact lists, achievement grids, large shortcut collections, long metadata lists, nested containers and pages with many widgets. Verify actual visual counts while scrolling. Preserve hover, keyboard focus and selection.

**Acceptance check** — With 20,000 matching games, create visuals for the viewport and a small buffer. Compare scan counts for identical shelves across widgets and confirm that hidden pages refresh once when reopened after changes.

## Phase 2 — Customization foundation

### 25.22 — Responsive layouts and breakpoints

Extend [layout editing](docs/LAYOUT-EDITING.md) beyond minimum sizes and responsive hiding. Let users rearrange the same widgets at configurable window widths, preserving settings, selection and scroll position.

| Example width in WPF layout units | Layout |
|---|---|
| Below 900 | Compact single column |
| 900 to below 1,400 | Two columns |
| 1,400 to below 2,000 | Standard desktop |
| 2,000 and above | Ultrawide |
| Maximized override | Immersive layout |

Support per-monitor, orientation, aspect ratio and DPI-aware rules. Offer overrides for panel positions, visibility, shelf direction, columns, automatic cover size limits, font sizes, toolbar layout, background framing, spacing, margins and metadata. Show which rule wins when several match.

**Acceptance check** — Drag the window between monitors and across thresholds repeatedly. Check that layouts settle without oscillation, duplicated widgets or lost state.

### 25.23 — Global design system and reusable styles

Extend roadmap 25.13 and [panel appearance](docs/PANEL-APPEARANCE.md) with linked styles. Resolve each property in order from Playnite theme to dashboard theme, page style, reusable style and individual override. Show the source of each value and allow resetting one property to inheritance.

Offer styles for primary, secondary, transparent, featured, shelf and achievement panels, primary and secondary buttons, and section headings.

| Example variable | Value |
|---|---|
| Primary and secondary accent | `#8B5CF6`, `#22D3EE` |
| Panel background | `#18181B` |
| Primary and secondary text | `#FFFFFF`, `#A1A1AA` |
| Corner radius, gap and padding | 12, 16 and 12 layout units |
| Heading font | Segoe UI Semibold |
| Animation duration | 180 ms |

Include installed fonts, weight, letter spacing, icon packs, light and dark variants, Windows theme synchronization and selected-game artwork accents. Support style import and export, applying by widget type and finding every linked widget.

**Acceptance check** — Change a shared accent across several pages. Local color overrides should survive. Reset one override and verify that it follows the linked style after profile export and import.

### 25.24 — Conditional visibility and dynamic layouts

Give widgets, panels, pages and toolbar buttons a visual rule editor with AND, OR and NOT. Offer selection, hover, installation, platform, achievement data, logo or trailer availability, installed extensions, running games, matching game counts, window state, time ranges, weekdays and offline status as inputs.

| Condition | Example action |
|---|---|
| No achievement data or provider | Collapse the achievement section |
| Trailer available | Show a preview |
| No recently played games | Remove the empty shelf and reclaim its space |
| Installed or uninstalled | Switch between Play and Install |
| Narrow window | Collapse secondary information |
| Game running | Show a minimal dashboard |
| Weekend evening | Show a local multiplayer collection |

Evaluate rules from relevant events and scheduled boundaries. Avoid constructing a hidden widget just to evaluate its condition. Provide a preview explaining why something is hidden and keep it reachable in Edit Mode.

**Acceptance check** — Remove an optional provider, switch games rapidly and resize the window. Verify that surviving panels reclaim space and stale content never reappears.

### 25.27 — Dynamic content and variables

Extend [TextPlaceholders.cs](source/StartPage/Models/TextPlaceholders.cs) and preserve existing tokens such as `{greeting}`, `{games}` and `{hours}`. Use one declarative format across text, titles, toolbar labels, tooltips, cards, buttons, conditions, background selection and window titles where supported.

| Category | Values to expose |
|---|---|
| System and user | Time, date, battery, computer name, custom name, greeting and user values |
| Library | Game count, installed count and total playtime |
| Selected or hovered game | Name, description, platform, artwork, score and playtime |
| Achievements and activity | Unlocked, remaining, completion, daily and weekly playtime |
| Dashboard | Current page, page number and profile |

Example proposed syntax with formatting and fallbacks

```text
Welcome back, {UserName}
You have {Library.GameCount} games.
Last played: {LastPlayed.Name}
Unlocked today: {Achievements.Today}
{SelectedGame.Name|Select a game}
{SelectedGame.Playtime:hours}
{Date:dddd, dd MMMM}
```

Parse templates once, subscribe only to referenced data and avoid executable scripts. Verify that a date-only label never needs a per-second timer and that missing providers produce useful fallback text.

### 25.31 — Modular widget containers

| Container | Purpose |
|---|---|
| Tabs | Switch between Overview, Achievements and Activity in one area |
| Accordion | Expand or collapse sections |
| Carousel | Rotate widgets |
| Stack | Arrange children vertically or horizontally |
| Overlay | Layer content |
| Drawer | Reveal widgets on demand |
| Scroll container | Scroll one group independently |
| Conditional container | Apply a visibility rule to a group |
| Sticky container | Keep navigation visible while scrolling |

Initialize the active tab first. Preserve state while suspending inactive children. Test nested scrolling, keyboard focus, profile round-trips and cleanup when a container is removed.

### 25.32 — Advanced layout editor

- Add multi-selection, alignment, even spacing, matching dimensions, grouping, named panels, a searchable hierarchy and layers, and temporary hiding while editing.
- Support copying selected properties, batch appearance changes, moving widgets between pages, reusable groups, recent fonts and colors, and inspection of inherited values.
- Preview multiple resolutions and DPI settings. Keep undo, redo and discard available for group operations.
- Explore an optional freeform canvas with absolute and percentage positions, edge anchors, overlap, layer order, rotation, grid snapping, alignment guides and aspect-ratio locking. Keep the existing split layout as the default.

**Acceptance check** — Preview a complex page at several sizes, undo a group move and discard an edit session. Verify that the original layout returns and editor-only visuals are released.

## Phase 3 — Complete desktop experience

Coordinate these steps with dashboard themes, controller navigation and the Fullscreen comparison in 25.13–25.15.

### 25.25 — Visual game card designer

Build reusable templates on top of [shelves](docs/SHELVES.md). A card might place a favorite star and source icon over the cover, an achievement bar along the bottom, and the title, hours and score underneath.

- **Elements** include covers, backgrounds, logos, game icons, titles, platform and source icons, favorite and installation markers, completion status, achievement progress, playtime, last played, user, community and critic scores, release year, custom text and images, progress bars, gradients, Play buttons and integration indicators.
- **Placement and styling** include anchors, position, dimensions, alignment, margins, rotation, opacity, typography, backgrounds, borders, visibility rules and layer order.
- **States** include normal, hovered, selected, keyboard focused, running, uninstalled and completed. Preview combined states and define which properties win.
- **Starter templates** include minimal cover, Steam-style landscape, console tile, compact row, achievement-focused, cinematic, icon-only, text-only and custom aspect ratio.

Compile each template once and reuse it across cards. Omit unused elements and create costly effects only when needed. Keep the designer out of live card instances. Verify scrolling, hover and focus with large libraries and compare a minimal template against existing shelves.

### 25.26 — Advanced desktop navigation

Offer horizontal bars, vertical and collapsible sidebars, floating or icon-only docks, auto-hide, tabs, breadcrumbs, overlay menus and favorites bars. Support shared navigation with per-page overrides.

Destinations can include pages, widget anchors, individual games, saved library filters, platforms, sources, categories, recently played, installed games, favorites, extension views, settings, applications and websites.

For example, use Home, Library, Achievements, Activity and Search across the top, platform shortcuts down the side and Featured Game, Continue Playing and Recently Added in the center.

Remember the last page per session. Add configurable history, mouse back and forward, and scrolling to a dashboard section. Verify keyboard and controller focus restoration without intercepting shortcuts in other Playnite views.

### 25.28 — Universal search and command palette

Provide a placeable search widget and an optional shortcut such as `Ctrl+K`. Group results into games, pages, settings and commands. Example commands include opening achievements, changing the background, switching profiles and enabling a performance preset.

Support fuzzy matching, platform and installed filters, recent searches, favorite commands and configurable shortcuts. Evaluate reuse of Playnite search and optional QuickSearch integration before maintaining a separate index. Cancel stale searches and measure typing latency on large libraries.

### 25.29 — Context menus and interaction customization

| Gesture | Example assignment |
|---|---|
| Single click | Select game |
| Double click | Launch |
| Middle click | Open details |
| Right click | Custom context menu |
| Long press | Quick actions |
| Wheel | Change shelf or selection |
| Ctrl + click | Open game folder |
| Shift + click | Open achievements |
| Mouse back | Previous page |

Allow reordering and hiding commands, separators, submenus, registered extension actions, custom shortcuts, labels, icons, visibility conditions and reset. Keep the native Playnite menu accessible. Test conflicting bindings, single versus double click and normal scrolling.

### 25.30 — Advanced artwork and media management

Define separate fallback orders for shelves, Featured Game, details, backgrounds, search, navigation and hover previews. One possible chain goes from game logo to Extra Metadata Loader logo, cover, background, platform artwork and finally a custom placeholder.

Offer per-game focal points and cropping, platform defaults, orientation selection, placeholders, letterboxing, color adjustments, desaturation for uninstalled games and logo placement.

Build on [animated backgrounds](docs/ANIMATED-BACKGROUNDS.md). Decode near the displayed pixel size with DPI and zoom in mind. Share images, combine duplicate requests, generate thumbnails where useful, bound memory and disk use, and make persistent thumbnails optional. Delay trailers until hover is intentional, cancel obsolete requests during rapid scrolling, cap simultaneous playback and show static previews when inactive.

**Acceptance check** — Scroll through high-resolution covers at thumbnail size, disconnect an artwork drive and switch pages during a pending trailer load. Check memory, fallbacks and decoder cleanup.

### 25.33 — Desktop-specific customization

Expand 25.11 and 25.15 with a feasibility matrix for the Default theme, FusionZ and other popular themes. Record each capability as supported by public interfaces, supported through theme resources, experimental or unavailable. These are investigation targets.

| Area | Options to investigate |
|---|---|
| Title bar and window | Visibility, title, buttons, background, borders, transparency and rounded corners |
| Top bar and sidebar | Position, visibility, width, icons, spacing and auto-hide |
| Search and filters | Placement, appearance, panel width and collapse behavior |
| Status bar and main menu | Displayed information, visibility, shortcuts and simplified access |
| Game details and library | Coordinated appearance, visibility, navigation and dashboard integration |

Offer **Standard Desktop** with native navigation, **Minimal Desktop** with compact controls, **Immersive Desktop** with edge-to-edge content and custom navigation, **Launcher Mode** with search, favorites and recents, and **Media Center** with large artwork and controller navigation.

Investigate an optional companion Desktop theme for deeper integration. Keep the extension usable with other themes. Test immediate application, restoration on disable, navigation away and Fullscreen entry, and an accessible way out of every mode.

## Phase 4 — Stability, sharing and release

### 25.34 — On-demand diagnostics

Offer an optional Edit Mode overlay and exportable report. Keep detailed instrumentation disabled by default.

| Group | Measurements |
|---|---|
| Dashboard | Initial display, page switches, visible and suspended widgets |
| Widgets | Initialization time, refresh count, last refresh reason and slowest widgets |
| Rendering | Animations, active media and decoder count |
| Resources | Artwork cache size, hit rate, pending requests and memory changes after navigation |
| Data and work | Library snapshots, active timers, background operations and measurable query timings |

Add a performance advisor that points to actionable findings, such as four simultaneous videos or identical shelf queries that still run separately. Label process-wide numbers clearly. Verify that closing diagnostics stops detailed sampling.

### 25.35 — Community customization packages

Extend [dashboard profiles](docs/DASHBOARD-PROFILES.md) and 25.16 to share complete dashboards, individual pages, widget configurations and groups, card templates, styles, palettes, navigation layouts, background playlists, transition presets and icon packs.

Include name, author, version, description, preview, required extensions, minimum compatible StartPage version, asset inventory and estimated performance category. Support relative media paths, import previews, selective application and backup before replacement.

Keep packages declarative, validate asset paths and require explicit activation of imported external application shortcuts. Test missing extensions, absent media, conflicting style names and partial imports.

### 25.36 — Safe mode and recovery

- Back up before major changes and retain a last known working dashboard and earlier profile versions.
- Allow startup without media, effects, third-party widgets or custom appearance. Make recovery reachable even when the normal page fails to load.
- Reset one widget or page, detect missing media and integrations, recover invalid settings and bring off-screen panels back after monitor changes.
- Isolate failed widgets with a small placeholder offering retry, reset or removal. Preserve their configuration for recovery.

**Acceptance check** — Load a profile with a broken widget and missing assets. Confirm that the rest of the dashboard works and that recovery preserves unaffected settings.

### 25.37 — Performance certification

These are **provisional targets**, pending measurements on documented hardware. Compare equivalent Playnite sessions with StartPage disabled and enabled. Keep the library, theme, extensions, display scaling and power settings constant. Separate cold starts from warm revisits. Record repeated runs, medians and slow cases.

| Metric | Initial target |
|---|---|
| Additional startup time, minimal profile | Under 200 ms |
| Initial display, typical dashboard | Under 500 ms |
| Cached page switch without transition | Under 100 ms |
| Hover response | Under 50 ms |
| Additional static idle CPU | Below 0.5 percentage points |
| Additional CPU while minimized or suspended during a game | Near zero |
| Additional memory, minimal dashboard | Under 50 MB |
| Additional memory, typical dashboard | Under 150 MB |
| Hidden video playback under suspension | Zero |
| Initialization of unused widgets | Zero |
| Repeated navigation after warm-up | No sustained memory growth |

Measure time to first useful content separately from full media readiness. Track managed and native memory, especially artwork, GIFs and video. Record CPU sampling intervals and the memory metric used. Distinguish shared Playnite process measurements from direct StartPage counters.

| Test configuration | Contents |
|---|---|
| Minimal | Clock, search and one shelf |
| Standard | Five shelves, Featured Game and statistics |
| Advanced | Multiple pages, achievements and charts |
| Cinematic | Video backgrounds, effects and transitions |
| Stress | At least 50 widgets across multiple pages |
| Large library | 10,000–50,000 games |
| Low-end hardware | Limited memory and integrated graphics |

#### Regression checklist

- [ ] Switch pages 100 times and inspect memory, subscriptions and active timers after warm-up.
- [ ] Repeatedly open and close Edit Mode and change profiles.
- [ ] Hover hundreds of games rapidly, scroll large grids and resize continuously.
- [ ] Launch and close games, minimize and restore Playnite, then verify resource resumption.
- [ ] Import a large library and count redundant refreshes.
- [ ] Disconnect an artwork drive and remove an optional extension.
- [ ] Leave the dashboard idle for several hours and check for background work or growth.
- [ ] Extend the [WPF refresh audit](docs/WPF-REFRESH-AUDIT.md) with retained subscriptions, obsolete requests and unnecessary redraws.

## Additional widget candidates

Prefer presets of existing widgets when they can deliver the same experience. Treat these cost estimates as guidance for prototyping.

| Widget | Purpose | Expected cost |
|---|---|---|
| Search | Find and launch games | Low |
| Navigation menu | Custom sidebar or dock | Low |
| Continue playing | Resume recent games | Low |
| Random game picker | Choose from a filtered collection | Low |
| Game queue | Manage a personal backlog and play-next list | Low |
| Recently updated | Surface recent metadata changes where tracked | Low |
| Dynamic collection | Display filter-driven groups | Low |
| Game comparison | Compare selected games | Low |
| Release calendar | Show upcoming releases from available metadata | Low |
| Gaming goals | Set playtime and completion targets | Low |
| Activity heatmap | Display gaming history by day | Low to medium |
| Platform overview | Summarize the library by platform | Low |
| System information | Optional hardware and storage details | Low to medium |
| Download manager | Show supported launcher downloads | Variable |
| Music controls | Control compatible media integrations | Low |
| Screenshot gallery | Browse local screenshots | Medium |
| Notification center | Review recent events and achievements | Low |
| Web content | Embed optional web pages | High |
| RSS and news | Display optional gaming feeds | Variable |

## Guardrails and release sequence

Avoid always-running browsers, continuous hardware monitoring, unsolicited online fetching, unlimited animated media and artwork caches, eager loading of every page, independent polling per widget and continuous layout recalculation. Keep integrations optional. Avoid executable widget scripts and fragile theme-specific visual-tree changes. Load network and web components only when requested.

Carry existing settings, profile round-trips, optional extension compatibility, reduced motion, accessibility and localization through every phase. Retain the current starter guide and template work in 25.16. After benchmarking, finish the documentation and release-readiness review with screenshots, installation, upgrades, migration guidance and explicit 1.0.0 criteria.

Keep the main roadmap focused on scope, status and acceptance criteria. Consider moving historical implementation notes and detailed test procedures into linked files under `docs/` so readers can find outstanding work quickly.
