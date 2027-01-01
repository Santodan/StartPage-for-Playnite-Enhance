# StartPage Enhanced customization roadmap

Development roadmap toward the first stable release. Checked items are implemented and remain open to bug reports and feedback; unchecked items are planned, without promised release dates. See the [README](README.md) for installation, compatibility and reporting guidance.

Suggestions and bug reports are welcome through [GitHub Issues](https://github.com/Santodan/StartPage-for-Playnite-Enhance/issues).

1. [x] **Per-widget appearance.** Optional background color/opacity, border color/width, corner radius, internal padding, outer spacing, shadow, custom title, title visibility/color/size/alignment, and reset to theme defaults. Includes optional widget text, small bitmap icon, chart, and selection/highlight colors, including FusionZ row/header highlights used by DuplicateHider. Settings follow the widget and persist with its layout. Existing layouts retain their appearance until customization is enabled. Effects for every widget: linear/radial gradient fills, gradient borders and border opacity, shadow color/blur/distance/direction/opacity and glow, bold/italic titles with an optional line under the title, hover effects (grow, lift, glow, border highlight, brighten) with duration and easing, looping animations (breathe, float, pulse, sway, glow pulse, rotating gradient, color shift) and quick presets (Card, Glass, Gradient, Neon, Outline, Minimal). See [docs/PANEL-APPEARANCE.md](docs/PANEL-APPEARANCE.md).
2. [x] **Customizable clock.** Size, color, alignment, date visibility/format, 12/24-hour time, optional seconds, and optional clock animation.
3. [x] **Text widget.** Custom headings and notes with font size, color, alignment, and wrapping.
4. [x] **Image widget.** Local images, banners, and logos with fit/fill choices and optional links.
5. [x] **Shelf display styles.** Horizontal cover rows, wrapping grids, compact lists, and wide artwork cards; configure styles per shelf.
6. [x] **Shelf customization.** Per-shelf hover animations: dock-style neighbor magnification, zoom, lift, tilt, bounce, optional glow and dimming, with strength, reach, timing, easing, artwork overflow and reset controls. Implemented.
7. [x] **Shelf metadata and badges.** Selectable titles, playtime, last played, platform, favorites, installation status, and achievement progress where available.
8. [x] **Advanced shelf rules.** Never played, inactivity and date-added ranges, include/exclude rules, and match-all/match-any selection.
9. [x] **Multiple dashboard pages and toolbar widget.** Named pages with independent layouts/backgrounds. A placeable toolbar supports configurable native Playnite toolbar items, a page selector, previous/next arrows, and page management.
10. [x] **Complete dashboard profiles.** Save/import/export layout, appearance, widget settings, backgrounds, and shelf configuration together. Ensure saved presets are independent snapshots and handle missing extensions gracefully.
11. [x] **Starter profiles.** Refreshed Minimal, Achievements, and Library layouts, plus Game spotlight, Game inspector, and Library insights with previews.
12. [x] **Dashboard transitions.** Optional None/Fade/Slide transitions with duration and direction controls. Prepare the destination before revealing it and coordinate the page/background change.
13. [x] **Featured game widget.** Pinned or automatically selected game, large artwork, description, play button, playtime, and optional achievement progress.
14. [x] **Selected/hovered game detail widgets.** Separate placeable widgets for a game's title/artwork, description, activity, game details, library information, scores, links, and actions. Each widget can follow Playnite's selected game or the game under the mouse, with a shared selected-or-hovered mode for synchronized layouts. Reuse Featured Game section fields/appearance controls, allow independent placement and resizing through dashboard panels, and persist choices in profiles. See scope below.
15. [x] **Library statistics widget.** Choose counters for total, installed, unplayed, completed games, and total playtime. Implemented.
16. [x] **Library charts widget.** Independent multiple-instance graphs for game counts and recorded playtime, bar/doughnut/pie styles, configurable breakdowns, label placement, legends and colorful palettes. Implemented.
17. [x] **Customizable achievement widgets and dashboard.** Independent StartPage progress cards, finish-next games and pinned game percentage goals, with card/ring/bar layouts, filters, typography, colors and borders. Read existing provider data and keep the optional PlayniteAchievements dashboard integration. Implemented; awaiting user testing.
18. [x] **Shortcut widget.** Independent game, application, folder and website buttons with configurable labels/icons; add, duplicate, reorder and remove entries; wrap/horizontal/vertical layouts; compact typography, sizing and color controls; native game/application/Windows folder icons and automatic website favicons with optional overrides. Applications support separate arguments and working directories; missing targets are disabled, and Edit Mode prevents activation. Saved with dashboard profiles. Implemented; awaiting user testing.
19. [x] **Divider/spacer widget.** Independent horizontal/vertical separator lines and blank spacers; solid/dashed/dotted styles, thickness, percentage length, end insets, position/alignment, opacity and themed/custom colors. Preferred spacing for auto-sized panels, bounded drawing in small panels, settings reset and profile persistence. Implemented; awaiting user testing.
20. [x] **Background options.** Per-page Fill/Fit/Stretch/Original size, zoom, horizontal/vertical positioning, flips and image opacity; optional solid base/tint colors, directional edge fades and vignette. Reuse cached images without reloading for appearance changes, preserve legacy blur/noise controls and save independent page/profile settings. Implemented; awaiting user testing.
21. [x] **Consistent, compact widget settings.** Review every built-in widget and its appearance/settings editor, then apply the same formatting throughout: labeled color swatches opening themed popup pickers with custom-color toggles; text-element dropdowns showing only the selected text editor; compact size and formatting controls; two-column layouts for related fields and full-width sliders where appropriate. Standardize section grouping, labels, spacing and theme colors while preserving each widget's existing options, saved settings and default appearance. Verify the editors at different window sizes and check settings persistence. New or changed editors use the shared editor layout kit. External providers retain their own settings UI. Implemented; awaiting user testing.
22. [x] **Startup intros and dashboard reveal.** Startup intro: your own image, GIF or video (a file or a random file from a folder) over the whole Playnite window or only the StartPage area, when Playnite starts or every time StartPage opens; per-page intros when switching dashboard pages (first switch each session or every switch), saved with pages and carried by profiles. Whole-window intros can start while Playnite is still loading, in their own window over Playnite's saved position (or full screen) on a separate UI thread, held until Playnite is ready. Length until the media ends, a fixed time or until the dashboard has loaded (with minimum/maximum), fade in, fade/zoom/spotlight/curtain/cut exit, background color, framing and playback (fit, zoom, position, opacity, flips, speed, loop, mute, volume), skip on input with a hint, and in-editor previews. Optional dashboard reveal (fade, rise, zoom, cascade, ripple, spotlight, curtain) that waits for widgets and for the intro. Windows animation preference respected. Implemented and approved.
23. [x] **Animated GIF and video support.** Animated GIFs and videos in dashboard backgrounds, startup intros and the Image widget, with play/pause, looping, restart, speed, fit/fill/stretch/original size, opacity, video mute/volume, pause while Playnite is inactive and GIF frame-rate/resolution limits. Playback pauses when hidden and media is released when no longer needed. Implemented and approved.
24. [x] **Extension settings menu review.** The extension settings are reorganized into General (startup, dashboard, notifications, library and achievements), Covers and shelves (all shelves and Most Played, then defaults for new shelves), Background (shared background, image, effects, running game, framing and playback), Startup intro and Updates and tools (updates, import from the original StartPage, debug logging). Labels and help text are clearer, related options sit in sections with the compact editor layout, and the global number-of-games box that no longer affected the dashboard is removed; saved preferences are kept and widget-specific settings stay in each widget's gear. Implemented; awaiting user testing.
25. [x] **Full review pass: improvements and new features.** Review every implemented area again, in use and in the code, to find rough edges, missing options and new feature ideas. Each substep records its findings below the list before anything is built, then ships the agreed changes with tests and docs. Mark a substep done when its review is finished and its agreed changes are released.
    - [x] **25.1 Dashboard layout, pages and Edit Mode.** Panel splitting, resizing, merging and drag behavior; page creation, ordering, switching and quick actions; undo for layout edits; keyboard navigation between pages; Edit Mode discoverability and on-dashboard hints.
    - [x] **25.2 Shelves and Most Played.** Display styles, hover effects, metadata badges, advanced rules and wildcard patterns; per-shelf versus global cover options; performance with large libraries; new sort/filter ideas (recently updated, by playtime range, by user score).
    - [x] **25.3 Game widgets.** Featured game, the nine game detail widgets and their selected/hovered/pinned sources; description rendering, links and actions; synchronized layouts; ideas such as screenshots, trailers and similar-game suggestions.
    - [x] **25.4 Library statistics and charts.** Counters, breakdowns, chart styles, labels and legends; period playtime accuracy; ideas such as trend lines over time, goals and comparisons between periods.
    - [x] **25.5 Achievements.** Progress cards, finish-next, goals, game achievement lists and Recent Achievements; provider caching and refresh; ideas such as rarity, unlock timelines and milestone notifications.
    - [x] **25.6 Utility widgets.** Text, clock, image, shortcut, divider/spacer and toolbar widgets; options still missing from their editors; ideas such as a weather/date widget, a notes checklist or a launcher grid. Add GIFs/videos/images to the `Divider / Spacer`
    - [x] **25.7 Backgrounds and media.** Page/shared backgrounds, effects, separator lines, GIF/video playback in backgrounds and the Image widget; memory and CPU use; ideas such as playlists, per-time-of-day backgrounds and audio ducking during games. Also: optional transparency for the whole Playnite window, so lowering the background opacity lets the desktop show through Playnite itself (not only the StartPage area), for use with the planned Glass theme (25.13). Check what Windows and Playnite allow without restarting (a Windows 11 Mica/Acrylic backdrop or a layered-window opacity), keep text readable, turn it off automatically in Fullscreen mode and restore the normal window when the option is off. Add a backwards effect in the end. Add a way of adding more than one GIFs/Videos. Add a way of randomize the startup between the selected GIFs/Videos.
    - [x] **25.8 Startup intros, reveal and transitions.** Launch, global and page intros, dashboard reveal effects and page transitions; how they combine; ideas such as intro sequences, sound fade-out and transition presets per page. Correct the startup not occupying the whole playnite window size, it seems to keep the toolbar visible. Choose a folder of GIFs/Videos/Image to have them randomize it on the startup/transition. Add  Images to startup and transitions.
    - [x] **25.9 Game launch with Splash Plus.** Make starting a game from StartPage work together with the Splash Plus extension (launch splash screens): check what happens when a game is started from a shelf, Featured game, a game detail widget or a shortcut while Splash Plus shows its splash (window order and focus, StartPage intros, transitions or a background video and its sound playing over or under the splash, the running-game background, returning to StartPage when the game closes), fix what conflicts and add the options needed so both work together (for example pausing StartPage media while the splash is shown, or a StartPage launch effect that hands over to the splash). Install Splash Plus first to test it; StartPage must keep working when it is not installed.
    - [x] **25.10 Compatibility with other extensions.** Check StartPage with popular extensions installed and use what they provide where it fits: for each one, what data or views it offers (its files, its extension data, an SDK interface or a StartPage widget of its own), conflicts with StartPage (sound, windows, the same artwork, performance), and widgets or options worth adding. StartPage must keep working, with clear messages, when an extension is missing or changes. Install each one to test it; record the findings per extension:
        - **Extra Metadata Loader** by darklinkpower (https://github.com/darklinkpower/PlayniteExtensionsCollection): logos, trailers and micro trailers in shelves, the hover popup, Featured game and game detail widgets; missing files and a changed metadata folder.
        - **HowLongToBeat** by Lacro59 (https://github.com/Lacro59/playnite-howlongtobeat-plugin): its times (main story, main + extras, completionist) and progress in game detail widgets, shelf badges, sorting/filters and statistics.
        - **Steam News and Players Viewer** by darklinkpower (https://github.com/darklinkpower/PlayniteExtensionsCollection): news and current player counts for the selected game, or a way to open its views from the dashboard.
        - **Screenshot Utilities, with Screenshot Utilities Steam Provider** by HerrKnarz (https://github.com/HerrKnarz/Playnite-Extension-LinkUtilities): the game's screenshots in a game detail widget, the Image widget or as a background.
        - **Steam Store Screenshots Viewer** by darklinkpower (https://github.com/darklinkpower/PlayniteExtensionsCollection): store screenshots for the selected game, next to the Screenshot Utilities ones.
        - **Splash Plus** by Ad1Bb (https://github.com/Ad1Bb/Splash-Plus): the game launch hand-over itself is step 25.9; here, its settings and media next to StartPage's.
        - **ImageRotater** by Huddini x Mike Aniki (https://github.com/Mike-Aniki/ImageRotater): rotated backgrounds and artwork it provides, used by StartPage backgrounds and widgets without both changing the same image.
        - **UniPlaySong** by Huddini (https://github.com/aHuddini/UniPlaySong): game music playing together with StartPage intro, transition, background and trailer sound (lower or pause one of them).
        - **Playnite-Wrapped** by MatisAgr (https://github.com/MatisAgr/Playnite-Wrapped): its yearly summary next to Library statistics, or a way to open it from the dashboard.
    - [x] **25.11 Playnite top bar and sidebar.** Verify what an extension can change in Playnite's own top bar and sidebar, with the Default theme and popular themes (FusionZ and others): hide or auto-hide them, size, colors and transparency over the StartPage background, order, hide or add sidebar and top bar buttons, while keeping Playnite usable. Everything must apply without restarting, be restored exactly when turned off, when another view opens or in Fullscreen mode. Record what is possible and what is not, then build the options that are.
    - [x] **25.12 Game shelf details popup.** The popup that opens when a game in a shelf is hovered. More customization: which parts show and in what order (logo or title, cover, description, genres, tags and features, playtime, last played, release date, scores, achievements, HowLongToBeat times), its size and where it opens, the delay and the open/close animation, what is behind it (trailer, background image or Glass) with its opacity, colors, corner radius and border, and the text sizes and colors; set for the widget with per-shelf overrides. Performance check: how long it takes to open and to switch between games, decoding the images and logo at the size shown, trailer loading and its sound, memory while hovering along a long shelf, and what to cache or skip (Windows animations off).
    - [x] **25.13 Themes, dashboard themes, accessibility and localization.** Behavior with popular Playnite themes, light and dark palettes, display scaling, keyboard and screen reader access, reduced motion, and strings still hard-coded in English. Dashboard themes: (Groundwork from 25.7: frosted Glass panels and the Glass look, Material You colors and look, readable widget colors, the Windows 11 window backdrop and toolbar button styles.) One-click themes that restyle the whole dashboard at once (panel appearance, text and accent colors, shelves, toolbar, backgrounds, hover effects and transitions) and can be adjusted afterwards: launcher-style themes inspired by the look of other gaming platforms' launchers (for example Steam, Xbox, PlayStation, Epic Games, GOG Galaxy and Nintendo Switch), without copying their logos or artwork; a Glass theme (translucent frosted panels, soft borders and highlights); a Material You theme (rounded tonal surfaces and colors derived from one seed color or the current background); and a Color palette theme that builds a matching set of colors from a palette the user picks. Includes previews, apply to one page or every page, and reset to the previous look.
    - [x] **25.14 Controller and keyboard navigation.** Use the whole dashboard without a mouse: move between widgets and the games inside shelves, lists and grids with arrow keys or a gamepad D-pad/stick, with a clear focus highlight; Enter/A to start or open, Escape/B to go back, a context or details action, switching dashboard pages with bumpers/triggers or keyboard shortcuts, and scrolling long widgets. Configurable key and button mapping, focus that is remembered per page and restored after a page switch, and behaviour that does not interfere with Playnite's own shortcuts or Fullscreen mode.
    - [x] **25.15 Fullscreen-style Desktop launcher.** Per-page launcher options (title bar, sidebar, page tabs, input hints, centered games), and Page tabs, Game filters, Fullscreen game browser, Game carousel, Game spotlight and Fullscreen layers widgets. New Home - Console, Home - Cinema, Home - Vertical library and Home - Cover gallery layouts, a Layers example, and adding one page of a layout. See the [Fullscreen comparison and setup guide](docs/FULLSCREEN-COMPARISON.md).
    - [x] **25.16 Profiles and starter templates and starter guide.** Profile save/apply/export/import flow, previews and backups; missing-extension handling; new starter templates using recent widgets (intros, charts, achievements, shortcuts); sharing profiles with relative media paths.
    - [x] **25.17 Settings and editors.** The extension settings window and every widget editor after steps 21 and 24; wording, defaults, help text, search or filtering for long editors, and consistent reset buttons. **Duplicated settings and the Appearance tab**: go through every widget editor again and find settings that exist twice for the same thing (for example a widget's own Look tab repeating what the shared Appearance tab already sets: background, border, corner radius, padding, title, font, colors), keep each setting in one place (the shared Appearance tab for the panel look, the widget tab only for what is specific to the widget) and migrate saved values so existing dashboards and profiles look the same. Bring the richer options some widgets have to the shared Appearance tab for every widget, and extend its Colors section: gradients (linear and radial, angle, two or more stops) for the panel background, border and title, plus the other color options that today exist only in specific widgets (accent, highlight, hover, shadow and glow colors, opacity per color), still following Theme, Readable and Material You widget colors. Consistent labels, order and Reset buttons across editors.
    - [x] **25.18 Performance, stability and diagnostics.** Startup time, page switch time, memory over long sessions, handling of unavailable extensions, error messages and the debug log; automated test coverage gaps and slow or flaky tests. Found in 25.16: `config.json` can grow to several MB (every widget stores every option, indented), which makes saving slow and needs memory; store only changed options. Found in 25.17: the Featured game and Game detail editors take about 0.9 s to open (other editors about 0.1 s), because they build some 16 copies of `GameWidgetOptionsView` and hide most of each. It also takes the place of the overall performance check before 1.0.0: everything built in step 25 measured together (startup, page switches, memory, idle CPU).
    - [x] **25.19 Documentation and release readiness for 1.0.0.** Released as **1.0.0**, the next version after 0.25.18 (owner decision, 2026-12-23). README, feature docs and screenshots; install, update and migration notes; a stable-release checklist and the criteria for calling a version 1.0.0.
26. [ ] **After 1.0.0: CODEX 6.3 Astra recommendations.** Planned for after the first stable release (owner request, 2026-12-16). From the proposal [CODEX 6.3 Astra Recommendations](CODEX%206.3%20Astra%20Recommendations.md) (owner request, 2026-12-14), which explains each one with its priority, expected cost and acceptance check; its design principle: features nobody uses should cost nothing. Its "Additional widget candidates" and "Guardrails" sections apply to all of them. The proposal numbers these items 25.19 to 25.37 (local to it); here they are 26.1 to 26.18 in the same order, and its "Details" links still point to its sections.
    - [x] **26.1 Performance profiles and resource management.** Ultra Light, Balanced, Quality and Custom presets, and policies for minimized, unfocused, game running, battery and idle (pause media, freeze GIFs, suspend animations and refreshes). Builds on the 25.7 running-game media options; coordinate with 25.9 Splash Plus. Details: [CODEX 6.3 Astra Recommendations](CODEX%206.3%20Astra%20Recommendations.md#2520--performance-profiles-and-resource-management).
    - [x] **26.2 Shared library data and intelligent caching.** One shared library snapshot and filter results across widgets, targeted invalidation, bounded caches, a common widget lifecycle and a virtualization audit for large libraries. Details: [CODEX 6.3 Astra Recommendations](CODEX%206.3%20Astra%20Recommendations.md#2521--shared-library-data-and-intelligent-caching).
    - [x] **26.3 Responsive layouts and breakpoints.** Different arrangements of the same widgets per window width, monitor, orientation and DPI. Extends the 25.1 minimum sizes and responsive hiding. Details: [CODEX 6.3 Astra Recommendations](CODEX%206.3%20Astra%20Recommendations.md#2522--responsive-layouts-and-breakpoints).
    - [ ] ➡️ **26.4 Global design system and reusable styles.** Design variables and linked styles (theme, dashboard, page, style, override) with the source of each value shown. Builds on 25.17 (Appearance tab) and 25.13 (dashboard themes). Left from 26.3 (owner request, 2027-01-01): text size and details per page layout for the other widgets too (for example Featured game and the launcher), which now have only their size per layout. Details: [CODEX 6.3 Astra Recommendations](CODEX%206.3%20Astra%20Recommendations.md#2523--global-design-system-and-reusable-styles).
    - [ ] **26.5 Conditional visibility and dynamic layouts.** A rule editor (AND, OR, NOT) to show or hide widgets, panels, pages and toolbar buttons by game, data, extensions, window state and time, reclaiming the space. Details: [CODEX 6.3 Astra Recommendations](CODEX%206.3%20Astra%20Recommendations.md#2524--conditional-visibility-and-dynamic-layouts).
    - [ ] **26.6 Visual game card designer.** Reusable card templates for shelves and search: elements, placement, states (hover, selected, running) and starter templates. Details: [CODEX 6.3 Astra Recommendations](CODEX%206.3%20Astra%20Recommendations.md#2525--visual-game-card-designer).
    - [ ] **26.7 Advanced desktop navigation.** Bars, sidebars, docks, tabs and favorites with destinations such as pages, games, filters and extension views; history and section anchors. Extends the 25.1 navigation. Details: [CODEX 6.3 Astra Recommendations](CODEX%206.3%20Astra%20Recommendations.md#2526--advanced-desktop-navigation).
    - [ ] **26.8 Dynamic content and variables.** One variable syntax with formatting and fallbacks for text, titles, tooltips, cards and conditions. Extends the 25.6 Text widget values. Details: [CODEX 6.3 Astra Recommendations](CODEX%206.3%20Astra%20Recommendations.md#2527--dynamic-content-and-variables).
    - [ ] **26.9 Universal search and command palette.** A search widget and an optional Ctrl+K palette for games, pages, settings and commands. Details: [CODEX 6.3 Astra Recommendations](CODEX%206.3%20Astra%20Recommendations.md#2528--universal-search-and-command-palette).
    - [ ] **26.10 Context menus and interaction customization.** Configurable click, double click, middle click, wheel and modifier actions, and editable context menus. Details: [CODEX 6.3 Astra Recommendations](CODEX%206.3%20Astra%20Recommendations.md#2529--context-menus-and-interaction-customization).
    - [ ] **26.11 Advanced artwork and media management.** Artwork fallback chains per place, focal points and cropping, decoding at display size, shared caches and smarter trailer loading. Details: [CODEX 6.3 Astra Recommendations](CODEX%206.3%20Astra%20Recommendations.md#2530--advanced-artwork-and-media-management).
    - [ ] **26.12 Modular widget containers.** Tabs, accordion, carousel, stack, overlay, drawer, scroll, conditional and sticky containers. Details: [CODEX 6.3 Astra Recommendations](CODEX%206.3%20Astra%20Recommendations.md#2531--modular-widget-containers).
    - [ ] **26.13 Advanced layout editor.** Multi-selection, alignment, grouping, a layer hierarchy, previews at several sizes and an optional freeform canvas. Details: [CODEX 6.3 Astra Recommendations](CODEX%206.3%20Astra%20Recommendations.md#2532--advanced-layout-editor).
    - [ ] **26.14 Desktop-specific customization.** A feasibility matrix and Desktop modes (Standard, Minimal, Immersive, Launcher, Media Center), maybe a companion theme. Extends 25.11 (top bar and sidebar) and 25.15 (Fullscreen comparison). Details: [CODEX 6.3 Astra Recommendations](CODEX%206.3%20Astra%20Recommendations.md#2533--desktop-specific-customization).
    - [ ] **26.15 On-demand diagnostics.** An Edit Mode overlay and exportable report with widget, rendering, resource and data timings, and a performance advisor. Builds on the 25.8 startup timeline. Details: [CODEX 6.3 Astra Recommendations](CODEX%206.3%20Astra%20Recommendations.md#2534--on-demand-diagnostics).
    - [ ] **26.16 Community customization packages.** Shareable packages of dashboards, pages, styles, card templates and presets with previews, requirements and relative media. Extends 25.16 (profiles). Details: [CODEX 6.3 Astra Recommendations](CODEX%206.3%20Astra%20Recommendations.md#2535--community-customization-packages).
    - [ ] **26.17 Safe mode and recovery.** Backups, starting without media or effects, resetting one widget or page, and isolating failed widgets. Details: [CODEX 6.3 Astra Recommendations](CODEX%206.3%20Astra%20Recommendations.md#2536--safe-mode-and-recovery).
    - [ ] **26.18 Performance certification.** Provisional targets (startup, page switch, idle CPU, memory) measured on documented test configurations, plus a regression checklist. Uses the 25.18 baseline and comparisons. Details: [CODEX 6.3 Astra Recommendations](CODEX%206.3%20Astra%20Recommendations.md#2537--performance-certification).

## First change: testing in Playnite

- Install the latest locally built `.pext` package from `source/StartPage/bin/` and restart Playnite when prompted.
- Enter StartPage Edit Mode and click **Appearance** in the upper-left corner of a populated panel (or right-click it and choose **Panel appearance...**). An overlay inside StartPage shows all controls, without a separate operating-system window. Close it with Done, Escape, or a click outside the editor.
- Enable **Use custom appearance**. Expand each color picker to choose palette swatches, adjust RGB/alpha channels, or enter a color name/hex value. Try opacity, borders, corners, padding, spacing, and shadow.
- Enable **Show title** and try a custom title, size, color, and alignment. A blank title uses the widget name.
- Leave Edit Mode and restart Playnite to check persistence. Move/split the panel and check that appearance follows the widget.
- Background opacity supports fractional steps of 0.01 and direct numeric entry. Done appears immediately above Reset.
- Enable the widget text/icon/chart/highlight checkboxes and test each picker. Disable customization to restore original widget colors. External widgets that draw their own content may need specific support.
- Invalid colors should show validation feedback without replacing the last valid value.
- Try a quick preset, then **Background and border** (gradient fill/border), **Shadow and glow**, **Title**, **Hover effects** and **Animation**. Hover effects play outside Edit Mode; looping animations pause while the dashboard is hidden and follow the Windows animation setting unless that option is turned off.
- **Reset appearance to theme defaults** disables customization and clears its appearance settings; title visibility remains controlled by **Show title**.

Build verification does not replace visual testing in Playnite. Rounded corners affect the panel background/border; widget content is not cropped to rounded corners.

## Second change: testing in Playnite

- Install the rebuilt package and restart Playnite. Open the clock panel's **Appearance** overlay; **Clock settings** appears at the top.
- Try time/date sizes, horizontal/vertical alignment, and 12-hour, 24-hour, and system formats.
- Toggle seconds and date visibility. Choose long, short, ISO, or a custom .NET date format such as `dddd, d MMMM yyyy`.
- Enable **Use separate time and date colors** and select each color with its picker. These take priority over the general widget text color and do not require **Use custom appearance**.
- Toggle **Animate at 13:37** to control the clock's existing animation.
- Restart Playnite and check persistence. **Reset clock settings** restores clock defaults without changing panel appearance.
- Build and runtime checks passed; user testing completed and the user authorized the commit.

## Third change: testing in Playnite

- Enter Edit Mode, choose an empty panel, and select **Add view > StartPage > Text**. Multiple Text widgets are supported.
- Open **Appearance > Text settings** to edit multiline text, font size, bold/italic, wrapping, horizontal/vertical alignment, and an optional custom color.
- Text uses the theme color by default. A custom text color takes priority over the general widget text color.
- Use **Appearance settings** for backgrounds, borders, and spacing. Resetting text settings leaves panel appearance unchanged.
- Add two text widgets and verify that editing one does not change the other. Restart Playnite to check persistence.
- Release build and runtime checks passed; user testing completed and the user authorized the commit.

## Fourth change: testing in Playnite

- Enter Edit Mode and choose **Add view > StartPage > Image**. Multiple independent Image widgets are supported.
- Open **Appearance > Image settings** and browse for a local PNG, JPEG, BMP, GIF, TIFF, or ICO. GIFs display a still frame.
- Try **Fit**, **Fill**, **Stretch**, and **Original size**. Fill/original-size content is clipped to the widget panel. Image opacity supports fractional steps and direct numeric entry.
- Optionally enter an `https://` or `http://` website link. Outside Edit Mode, clicking the image opens it in the default browser.
- General icon-color settings leave image-widget artwork unchanged. Use Appearance settings for panel backgrounds, borders, and spacing.
- Test two independent image widgets and restart Playnite to verify persistence. Missing/corrupt files show a message; **Clear image** and **Reset image settings** are available.
- Local files are referenced in place, not copied into settings or presets. Keep them available at their saved paths.
- Release build and runtime checks passed; user testing completed and the user authorized the commit.

## Fifth change: testing in Playnite

- Open a Game Shelves widget. Open an individual shelf's existing settings popup (the button beside its shelf label).
- Choose **Display style**: Horizontal cover row, Wrapping cover grid, Compact list, or Wide artwork cards.
- The default cover row retains the existing appearance. Grid/list/wide styles have a per-shelf **Card width** setting; wide cards use landscape artwork and fall back to covers when no background is set.
- Verify that each shelf can use its own style. Try resizing the panel, scrolling, grouping, filters, sorting, game details, selecting a game, and double-clicking to play.
- Grid/list styles scroll vertically; cover rows and wide cards scroll horizontally. Settings persist when Playnite restarts.
- Missing artwork uses the standard placeholder. Switching layouts does not refresh game data unnecessarily.
- Release build and rendered-view checks passed, including grouped grids; user testing completed and the user authorized the commit.

## Sixth change: testing in Playnite

- Open an individual shelf's settings popup and expand **Metadata and badges**.
- Choose **Info placement > Over artwork (card overlay)** to place details on cover rows, cover grids, or wide cards. Customize the overlay background with its color picker and opacity slider. Compact lists keep details beside the image.
- Expand **Text style** and enable **Customize metadata text** for separate title/info colors and sizes, alignment, bold, italic, and wrapping. These colors take priority over the general widget text color.
- Expand **Translucent background** to show/hide the backdrop, pick its color, enter opacity, and adjust padding/corner radius.
- Select **Default**, **Show**, or **Hide** for game titles. Toggle playtime, last played date, platform, favorites, installation status, and achievement progress independently for each shelf.
- Metadata works with cover rows, cover grids, compact lists, and wide cards. Existing metadata defaults remain unchanged.
- For storefronts, enable **Source/library icon** and optionally **Source/library name** (Steam, Epic, GOG, etc.). These use the game's library integration; missing icons fall back to the source name. Platforms remain a separate option.
- Toggle **Platform icons** independently of **Platform names**. Icons come from Playnite platform settings; a missing icon falls back to its name. Enable **Trophy beside achievement progress** and adjust **Metadata icon size**. Trophy color follows the metadata text color.
- Favorite labels appear for favorites only. Missing platforms and unavailable achievement data stay hidden. Unplayed games show **Last played: Never**.
- Achievement progress reads the provider selected in StartPage settings: SuccessStory JSON or the PlayniteAchievements cache. Access is read-only; progress refreshes about every 10 seconds while visible.
- Try changing a game's favorite/installation status, restart Playnite, and check the options persist. Use the appearance palette to recolor text and progress highlights.
- Shelf settings can scroll when the expanded options exceed the available height.
- Release build and rendered-view/provider checks passed; user testing completed and the user authorized the commit.

## Seventh change: testing in Playnite

- Open an individual shelf's settings popup and expand **Advanced rules**.
- Enable **Never played only**, set a minimum inactivity age, or set minimum/maximum days since added. Date endpoints are inclusive calendar days; zero means today. Missing dates do not match enabled date rules.
- Inactivity omits never-played games unless **Include never-played games in inactivity rule** is enabled. Never played means zero recorded playtime and no last played date.
- Under **Filters**, expand a group (categories, tags, genres, platforms, sources, features, or completion statuses) and use its separate **Include** and **Exclude** pickers. Both lists can be populated at once; exclusions always win. Existing selections saved with the earlier exclude mode are preserved as separate exclusions.
- Choose **All groups** or **Any group** for active include groups. Optionally require all selected values within multi-value groups. Exclusions always veto matches; date/activity and installed/favorite/hidden rules always apply.
- Example: to find installed games you have not played for 90 days, enable Installed only and minimum inactivity 90. To combine tag rules, choose a required tag under Tags > Include and an unwanted tag under Tags > Exclude.
- Empty selections remain unrestricted. Existing shelves keep their previous all-groups/any-value behavior until these options change. Reset filters also resets advanced rules and clears separate exclusions.
- Shelf settings use collapsible sections except **Game count and sorting** and **Shelf actions**, which stay visible. The popup follows Playnite behind other applications when focus changes. Close it with an outside click inside Playnite, **Close**, **Escape**, or its shelf toggle. **Game count and sorting** accepts counts/skips above 30 and offers **Show all matching games**; the skipped-game count still applies.
- The Playnite source badge now uses the default icon embedded in the Playnite executable when no library icon is available.
- Automated checks: `powershell.exe -STA -ExecutionPolicy Bypass -File tests/Test-AdvancedShelfRules.ps1` after a Release build.
- Release build, rule tests, pattern tests, and rendered shelf regression checks passed; user testing completed and the user authorized the commit.

Advanced shelf rules also support separate include/exclude wildcard patterns for game names and recorded installation directories. One pattern per line; `*` matches any characters, `?` one character; case is ignored. Path separators are normalized. These restrictions always apply independently of ID-group All/Any mode, exclusions win, and reset clears all patterns.

Pattern filters now cover 21 fields, with independent include/exclude boxes, extended glob sets/ranges, optional regular expressions with timeout, literal/contains/starts/ends helpers, missing-value matching, and inline validation. See [the shelf pattern guide](docs/SHELF-PATTERNS.md). The pattern panel has a `?` button pointing to that guide on the fork?s GitHub master branch; publication awaits an explicitly requested commit/push.


## Eighth change: testing in Playnite

- Your existing layout becomes **Main**, retaining widget instance IDs and settings. The fixed top-left page bar has been replaced by a configurable widget.
- Right-click the StartPage background and choose **Manage dashboard pages...**, or use the toolbar widget's page-management button, to open the page manager inside Playnite. Expand **Create a page**, enter a name, and choose **Create empty page**. The new page starts empty and copies the current page's background settings independently.
- Add widgets using the existing Edit Mode. Each page retains its layout and per-widget appearance/settings. Clocks now support multiple independent instances; so do text, images, and game shelves.
- In **Page name and order**, rename the current page and move it left/right in the selector. The most recently selected page is restored on restart.
- Expand **Page background** to select game-artwork sources, a local image, or an image folder, and adjust blur, overlay opacity, noise, and refresh interval for that page. Existing background settings/context-menu controls also edit the current page. Clearing a background never retains another page's image.
- Switch between two differently configured pages, then restart Playnite and verify layouts, backgrounds, shelf filters, and selection. Shelf settings on unvisited pages are retained.
- Page switching ends Edit Mode and sends existing widget hidden/closed and shown/opened callbacks. Visited page controls are cached, without removing their settings. Providers that allow only one widget instance remain limited to one across all pages; remove it from its old page before adding it elsewhere.
- Expand **Delete this page** and confirm deletion to remove the current page and its widget settings. At least one page remains. Page deletion does not delete games or local images.
- Close the manager with **Done**, **Escape**, or a click outside it. Changes save when leaving the manager, switching pages, leaving Edit Mode/StartPage, or shutting down.
- Automated checks: `powershell.exe -STA -ExecutionPolicy Bypass -File tests/Test-DashboardPages.ps1` after a Release build. Tests use an in-memory API and a unique temporary settings directory, never your installed Playnite configuration.
- Release build, page migration/persistence/lifecycle/UI tests, and existing filter regressions passed. User testing completed and the user authorized the commit.


Settings-opening crash fix: validation-only `ShelveProperties.Error` and its `IDataErrorInfo` indexer are excluded from both Playnite and Json.NET serialization. The reported `Item` cloning crash was reproduced with the installed Playnite serializer and verified fixed through `BeginEdit`/`CancelEdit`. Run `powershell.exe -STA -ExecutionPolicy Bypass -File tests/Test-SettingsSerialization.ps1` for this regression; it automatically uses an x86 process to load Playnite's assembly and does not touch installed settings.


### Toolbar widget: added to step 8

- Enter Edit Mode, select a panel, and choose **Add view > StartPage > Toolbar**. Multiple independent toolbars are supported. Leave Edit Mode to interact with the toolbar.
- The default toolbar has **previous page**, **page selector**, **next page**, and **manage pages**. Arrows stop at the first/last page. Navigation controls explicitly allow hit testing in Playnite window chrome.
- Open **Appearance > Toolbar settings > Toolbar items** to add/remove/reorder items and customize their labels. Choose native main menu, search/search box, view settings, filter presets, grouping, sorting, details/grid/list views, random selection, explorer, filters, notifications, updates, progress/status/cancel, and extension toolbar buttons exposed by Playnite.
- **Toolbar layout** configures horizontal/vertical direction, icons/labels, text size, and spacing. **Appearance settings** supplies the existing colors/background/border customization. Resetting toolbar settings restores its default items without affecting panel appearance.
- Native items reuse existing commands, bindings, and dropdown menus without moving the original controls. Unavailable controls/providers remain saved and disabled. Some native controls depend on the active Playnite theme/context; extension item IDs follow their supplied titles.
- A new empty page does not force a toolbar into its layout. Right-click **Manage dashboard pages...**, **Previous dashboard page**, and **Next dashboard page** remain available without a widget.
- Page initialization now clears loading flags in a finally block so failed loading does not permanently disable navigation. The previous settings-cloning crash fix remains included.
- Tests cover native command forwarding/CanExecute, dropdown anchoring and restoration, search/filter/progress bindings, extension buttons, clickable page selection, settings refresh, independent serialization, and page lifecycle. See [dashboard and toolbar usage](docs/DASHBOARD-PAGES.md).

Toolbar native-icon follow-up: both the item picker and widget now render actual native templates and extension font/image/vector icons. The editor refreshes previews in place without clearing selections; native toolbar discovery also searches other application windows when needed. Use Show icons on / Show labels off to match the native icon-only toolbar. Tests cover preserving an extension font icon and leaving its original control in place.

Toolbar refinements: theme-colored labels, actual theme templates with Playnite icon-font fallbacks, a distinct page-management icon, independent horizontal/vertical alignment per configurable group, native filter/notification button behavior, and refresh-safe extension selections with provider-based IDs. Existing items start in the Main group. Regression tests cover theme colors/resources, groups/persistence, notification panel activation, temporary provider loss, and renamed extension titles.

Toolbar follow-up: explicit theme style/foreground is applied to labels inside repeated item templates. Refresh native items now requests a render of the configured toolbar, and a loaded-only retry resolves saved native/extension entries when Playnite initializes its toolbar later. Tests realize the repeated Group/Custom label rows and simulate both explicit refresh and automatic late extension loading.

Extension-icon fallback: the catalog now queries loaded extensions through the SDK GetTopPanelItems API when native visual buttons cannot be found. Provider metadata, the original activation callback, and Playnite?s icon resolver supply working icons/actions without a native toolbar control. Provider results are cached, empty/not-ready results can retry, and explicit refresh clears the cache. Unresolved selected extension IDs are logged with discovered IDs. Regression coverage removes native extension controls entirely and verifies the SDK-supplied icon and action in the rendered widget.

Per-extension launch mode: Automatic retains the supported PlayniteAchievements native overlay action and routes other extensions to native pages when available. Extension page mode bypasses that overlay. Extensions without pages retain their native action. Toolbar Visible preferences no longer disable explicitly configured buttons. Tests cover hidden native icons with working actions, automatic fallback to a real page, explicit page selection, native-action fallback without a page, mode persistence, and both PlayniteAchievements modes using an isolated fixture assembly.

Sidebar coverage: toolbar choices now include native sidebar entries and SDK GetSidebarItems providers, not only GetTopPanelItems. Sidebar-only extensions such as Aniki Helper are selectable with their own icons and native navigation/action. The list uses Sidebar: labels and keeps top-toolbar actions separate; sidebar items always use their page/action. SDK metadata fills gaps in partially initialized native sidebars. Tests cover sidebar-only discovery/icons, direct native page routing, title-independent IDs, and persistence.

Group sizing/appearance: each toolbar group now independently supports Fill/Fit contents/Fixed width and height, weighted fill shares, optional background with a color picker and opacity, border color picker/width, corner radius, internal padding, outer spacing, and appearance reset. Background opacity leaves icons/text unchanged. Tests cover pixel/auto/star sizing, rendered decoration, persistence/reset, and actual Playnite settings cloning.


## Ninth change: complete dashboard profiles

- Right-click the StartPage background and choose **Dashboard profiles...**, or add **Manage dashboard profiles** to a Toolbar widget.
- **Save new profile** captures all pages, the selected page, layouts, panel appearance, clocks/text/images/toolbars (including group appearance and extension launch modes), page backgrounds, shared dashboard presentation settings, and referenced shelf settings/rules.
- Each profile is an independent snapshot. Editing the current dashboard or an applied profile does not update the stored snapshot. Saving an existing layout preset now also clones its layout instead of retaining a live reference.
- Import/export use a versioned JSON dashboard profile. Import validates the format and configuration before adding it, and does not apply it automatically. Rename and delete saved profiles from the manager; deleting a saved profile leaves the current dashboard intact.
- **Apply selected profile** saves a named backup of the current dashboard first, then replaces dashboard pages. Select that backup to restore the previous dashboard. Application failures attempt to restore the saved backup automatically.
- Built-in widget instance IDs are remapped together with shelf configuration so profiles are independent. Existing external widget identities and live controls are retained/reused where available; their private extension settings are not exported or changed.
- Missing extensions/view types retain placeholders and saved layout/appearance data instead of clearing their view configuration. Enable/install them and restart Playnite to restore their controls. Local images/folders remain referenced in place and missing local assets are reported after applying.
- Profile import includes only supported dashboard settings; startup preferences, operational settings, profile lists, and other extensions' configuration are excluded. Imported filter IDs refer to the originating library's metadata; reselect missing metadata when sharing across libraries.
- Verify save, edit, apply, backup restore, import/export, missing extensions, local images, and restart persistence in Playnite. Tests cover immutable snapshots, all widget/shelf/page data, safe JSON validation, ID remapping, automatic backup, runtime apply, unavailable-provider placeholders, external lifecycle reuse, and Playnite's actual settings serializer.
- Commands: `powershell.exe -STA -ExecutionPolicy Bypass -File tests/Test-DashboardProfiles.ps1`, `tests/Test-DashboardPages.ps1`, and `tests/Test-SettingsSerialization.ps1` after a Release build. Test fixtures use a temporary configuration directory and never overwrite installed settings.
- Release build and regression tests passed; user testing completed and the user authorized the commit.


## Tenth change: starter profiles with previews

- Open **Dashboard profiles...** from the background menu or toolbar and expand **Starter profiles**.
- **Minimal:** one Home page with toolbar navigation, clock, welcome note, and recently played shelf.
- **Achievements:** one page with recent unlocks and game cards showing achievement progress/trophy metadata, using the achievement provider currently selected in StartPage. Missing achievement data leaves relevant sections empty; no external provider data/settings are modified.
- **Library:** Library and Backlog pages, with recent games, additions, favorites, never-played games, and an installed list. Both pages have navigation and profile-management toolbar items.
- Every card previews each page's actual layout tree and shelf styles. These are schematic previews; installed theme, artwork, window dimensions, and library/provider data determine the final appearance.
- **Add profile** creates an independent saved copy without changing the running dashboard. **Apply** adds a copy and applies it using the existing automatic backup mechanism. Copies get their own page/widget IDs and shelf settings; editing or applying a copy never alters the template recipe.
- Starters use built-in widgets, game-artwork backgrounds, and no hardcoded local files or library-specific metadata filters. Current notification/global-background preferences, ignore tags, and achievement-provider selection are respected when the gallery is generated. Saved copies can be exported through the existing JSON profile workflow.
- Tests: `tests/Test-StarterProfiles.ps1` covers recipe validity, shelf mapping, portability, independent generations, profile round-trip, and distinct rendered previews. `tests/Test-DashboardPages.ps1` covers four gallery page previews, command bindings, adding without applying, and applying with a backup. Run using Windows PowerShell STA after a Release build.
- Release build and regression tests passed; user testing completed. Step 10 and its dashboard fixes were committed as `af89018` with user authorization.
- Profile crash fix: normalize missing/null Most Played options, detach removed widgets from settings/activity events, and discard refresh results after removal or settings replacement. Regression coverage applies a starter from a second page containing Most Played, including older profiles with null options.

Profile manager follow-up: Apply now defaults to appending independent profile pages, preserving existing page/control identities, the active page and shared settings. Unchecking the option retains full replacement. Saved profiles support Ctrl/Shift multi-selection and bulk deletion with confirmation. Regression tests cover repeated append, unique identities/names, navigation, preservation and bulk deletion through the real WPF list.

Dashboard smoothness follow-up (committed as `af89018`): retain decoded local backgrounds in a bounded 64 MiB / eight-image cache with file-change invalidation; bind cached backgrounds directly without asynchronous binding queue delays; debounce navigation saves until 750 ms after the last switch, while explicit saves and closing StartPage flush immediately. Existing page roots, shelf models and layout templates remain reused.


## Eleventh change: dashboard transitions (awaiting user testing)

- Open **Manage dashboard pages... > Dashboard transitions** from the background menu or toolbar.
- Choose None, Fade (default), or Slide; set duration from 50 to 1000 ms (default 200 ms).
- Slide direction supports Automatic based on page order, Left, Right, Up, or Down.
- The outgoing dashboard is captured before background/widget changes and stays visible while the destination prepares. Then the selected animation reveals it. Snapshot resolution is bounded to 2048 pixels on its longest side and released after completion/interruption.
- Global backgrounds are included in the outgoing snapshot. Page management/profile/settings overlays remain outside the animated surface.
- Windows animation preferences are respected by default. Uncheck **Follow Windows animation preference** to explicitly enable animations when Windows has disabled them.
- Preferences are global navigation settings and persist in Playnite settings; applying a profile does not overwrite them. Navigation saves begin after the transition finishes.
- Tests cover real fade/slide completion, all directions, None, Windows preference/override, interruption cleanup, command release and Playnite settings cloning. Step 11 and its follow-up fixes were committed as `69bd2f6` after user testing and approval.


Dashboard performance follow-up: Game Shelves reuses its loaded results on unchanged revisits, keeps lightweight library notifications while hidden, and defers hidden-page refreshes until needed. Library/settings changes and day changes invalidate the cached results. A widget refresh now shares one library snapshot across its shelves and avoids redundant game lookups for already-required queries. Refreshes are serialized per widget. Per-widget opening times over 100 ms are logged alongside dashboard/background timings. Awaiting user measurements on the installed build; no fixed load-time improvement is claimed.

Additional transition customization has been requested for a follow-up after loading performance is reviewed; keep step 11 open for user feedback before proceeding to step 12.

Extension debug logging follow-up: the dashboard-only diagnostics controls were removed from page management and moved to **Extensions > StartPage > Debug**. The opt-in `startpage-debug.log` captures the extension's logger at every level with exception details, lifecycle callbacks, and widget/dashboard/cache/background timings. The Debug tab shows its full path and opens its folder. Existing dashboard-only files are retained. No separate commit has been made for this follow-up.


Step 11 transition customization follow-up: added Slide and fade, Zoom in/out and Wipe alongside the existing Fade/Slide/None modes. Custom presets independently configure incoming/outgoing opacity, X/Y percentage movement, scale and delay, with Linear/Quadratic/Cubic/Sine easing and optional reverse movement for backward navigation. Users can preview without changing pages, save/load/delete independent named presets, and import/export validated versioned JSON. See `docs/TRANSITION-PRESETS.md` and `docs/transition-presets/gentle-slide.json`. Animation parameters remain bounded; no script engine or blur effects were added. Awaiting user testing; no commit authorized for this follow-up.


## Twelfth change: featured game widget (awaiting user testing)

- In Edit Mode, add **Featured game** to an empty panel. Multiple independent instances are supported.
- Open the widget's **Appearance > Featured game settings** to choose a pinned game, Last played, Recently added, Random, Random favorite, or Selected library game.
- The native searchable picker pins a specific game. Automatic sources can filter installed/hidden games; explicit pins override those filters. Missing/deleted pins show a selection prompt rather than a different game.
- Random selections persist across cached page visits; **Another game** rerolls when alternatives exist. Library/selection changes and day changes invalidate relevant cached selection.
- Configure description visibility/length, playtime, last played, source name/icon, optional achievement progress, Play/Install and Open in library buttons.
- Configure background/cover artwork, artwork opacity, overlay color picker/opacity, title/text sizes, optional title/text color pickers, content width and alignment. Text follows the theme by default. Missing artwork leaves usable text/actions. Descriptions are displayed as plain text, without a browser.
- The achievement section uses the selected StartPage provider and is omitted if data is unavailable. Profiles preserve per-widget settings; pinned game IDs refer to the current Playnite library and may need reselection when sharing.
- Cached revisits avoid rescanning an unchanged selection. Hidden widgets defer rendering. Removed widgets detach settings/database/selection listeners.
- Tests cover selection/filter/missing-pin/random behavior, description conversion, live rendered configuration, provider registration, settings editor, cache reuse, cleanup and actual Playnite settings cloning. Step 12 was committed as `52e1eae` after user testing and approval.


## Shelf interaction follow-up (awaiting user testing)

Optional per-shelf Dock magnification with neighboring-card falloff, Zoom, Lift, pointer-driven Tilt and Bounce, plus Classic/None choices. Controls include magnification, dock radius, lift, tilt, response duration/easing, dimming, glow color/radius, artwork overflow beyond widget bounds, Windows animation preference and reset. Hover settings do not refresh game data. Render-container state is restored on leave/unload. See `docs/SHELF-HOVER-EFFECTS.md`. This is now roadmap step 6 (Shelf customization) and remains uncommitted. The next pending feature is step 14 (Selected/hovered game detail widgets); Library statistics moves to step 15.

Appearance organization follow-up: all existing appearance color pickers now sit in collapsed Colors sections (general panel, clock/text/featured widgets, toolbar groups, shelf metadata/background/glow). Hover space now uses measured per-item/group layout margins rather than theme-dependent ListBox padding, and adapts resting card size to fixed-height viewport space. Bounds tests cover magnification and reduced shelf height. Awaiting user testing; no commit made.

Featured game sections follow-up: Appearance > Featured game settings now offers individual title visibility and optional Game details (platforms, genres, release date, developers, publishers), Library information (completion, categories, tags, features, date added, installation status, version), Scores (user, critic, community), and Links sections. Each detail field and section heading can be toggled; missing data is omitted. Detail rows use metadata formatting, long content scrolls, and profile snapshots retain all choices. Existing content defaults are preserved. Built and verified with selection/profile round-trip and live WPF section/field/theme/link rendering checks; uncommitted.

Featured section positioning follow-up: Section layout offers opt-in custom positioning, individual width/height and horizontal/vertical coordinates for Title, Description, Activity, Game details, Library information, Scores, Links and Actions. Edit sections on the widget reveals drag handles and resize grips; Done sections locks interaction. The dashboard edit overlay yields input during section editing. Initial custom placement uses the current stacked geometry, positions are saved with profiles, editing is temporary, numeric changes update without rebuilding the game widget, and Reset restores automatic layout. Overflow remains scrollable. Implemented.

## Step 14: selected/hovered game detail widgets (awaiting user testing)

- Expose Featured Game sections as independent dashboard widgets: title/artwork, description, activity (playtime, last played, source, achievements), game details (platforms, genres, release date, developers, publishers), library information (completion, categories, tags, features, date added, installation, version), scores, links, and game actions.
- Choose the game source per widget: **Selected game**, **Hovered game**, or **Hovered game, otherwise selected game**. Use a shared game context so widgets configured alike stay synchronized.
- Track hover from StartPage game shelves. Confirm supported native Playnite views during implementation; use native hover information only where it can be obtained reliably. This mode previews a hovered game without changing the actual library selection.
- Configure hover activation delay to avoid updating every widget while sweeping over covers. On leaving a game, use the selected game in fallback mode; offer keeping the last hovered game in hover-only mode. Show a clear empty state when no game is available.
- Reuse section field toggles and theme-aware text/color/icon controls. Each widget has independent dashboard position, size, appearance and profile persistence; users can compose a game details page without one large Featured Game widget.
- Subscribe only while visible, share/cache game context and metadata, cancel stale work, and update only affected content. Preserve the shelf hover performance improvements; avoid rebuilding dashboard layouts or decoding unchanged artwork on pointer movement.
- Verify synchronized hover/selection updates, fallback/empty states, independent settings, profile round-trips, page-switch cleanup and rapid-hover performance. Build for user testing before any commit or next roadmap step.

Step 14 is implemented for user testing. The preceding customization work was committed as 51147c8; step 14 remains uncommitted. Library statistics (step 15) must wait for user approval.

Section editing lifecycle follow-up: the explicit Edit sections on widget button starts editing and closes Appearance automatically. Done sections stays above the content; Escape and exiting dashboard Edit Mode also stop section editing and cancel active drag handles. Section editing is cleared on widget unload/page hiding. Position and size choices remain saved when editing stops. No commit made.

Section drag surface follow-up: in section editing, a transparent move handle covers the full section, including text and buttons, while the corner resize grip remains above it. Leaving section editing removes the move surface so normal content interaction returns. Hit tests cover starting a move over title text and reaching the resize grip. Implemented.

Featured artwork and edit-mode follow-up: Artwork sizing offers Fit entire image (Uniform, uncropped) or Fill widget (UniformToFill, original behavior), saved with widget profiles. Edit sections now has an entry button on the dashboard edit overlay; section controls are hidden outside dashboard Edit Mode, and leaving that mode locks sections. Starting from Appearance enters dashboard Edit Mode before closing the panel. Implemented.

Additional Featured Game artwork sizing: Fill, Fit, Fit without enlarging small images, Stretch, and Original size. Fit/Fill profiles retain their prior settings. All modes update live and persist through profiles; Stretch may distort proportions, and original-size images can be cropped when larger than the widget. Implemented.

Section controls and focus follow-up: one right-aligned Edit sections / Done sections toggle now lives above the dashboard edit overlay; the left duplicate and covered widget toggle are removed. The button stays clickable in both section states and is hidden outside dashboard Edit Mode. Application deactivation no longer exits Edit Mode, preserving dashboard/section editing across Alt+Tab. Implemented.

Section editing geometry follow-up: labels, outlines and resize grips overlay the content instead of adding a temporary header row or border thickness. Entering/leaving section editing preserves text position, wrapping and section geometry. Initial automatic-layout capture no longer adds editor-only header space. Implemented.

Featured game source follow-up: the existing Featured Game widget now supports Hovered StartPage game and Hovered game, otherwise selected game, alongside Selected library game. Hover follows Game Shelves, Most Played and the legacy StartPage game view without changing library selection. A configurable 0-1000 ms delay defaults to 150 ms; hover-only mode can retain the last hovered game to keep widget actions usable. Combined mode returns to the selected game on pointer leave. Shared owner-aware hover context ignores stale leave events, and targeted game lookups avoid full library scans. Timers stop while hidden/closed and settings persist in profiles. This does not implement roadmap step 14's separate widgets. Implemented.

Featured descriptions follow-up: length 0 now means the full description; positive limits accept values through the numeric input's integer range rather than the previous 2,000-character cap. Show description remains the explicit hide control. Optional description images are displayed in order alongside native text, with failed/unsupported images omitted. Overflow is scrollable in the widget or individual custom sections. Scrolling settings add optional automatic looping, speed, and pause-on-hover; auto scroll stops during dashboard editing, inactivity and hiding/removal. Native text/image rendering does not execute description HTML scripts. Implemented.

Description sizing/scrolling correction: description images no longer decode at an artificial fixed width; they keep natural size and shrink only when the section is narrower. Automatic scrolling uses physical pixel offsets with accumulated sub-pixel progress, previews in general dashboard Edit Mode, pauses during section editing, and follows application activation rather than only the host window's active flag. Debug logs report running/paused reasons and viewport/overflow values. Native image sizing at several widget widths and an actual DispatcherTimer scrolling cycle are covered by regression checks. Implemented.

Featured section appearance follow-up: Shared section appearance applies a global style within each Featured Game widget. Individual section appearance offers a full override per section, with opt-in styling, background color/opacity, border color/width, corner radius, padding, automatic-layout spacing, shadow and optional text color. Color pickers are inside collapsed Colors sections; reset controls restore defaults, and unchecking an override returns to the shared style. Styles update live in automatic and custom layouts, persist independently in profiles, and survive resetting section geometry. Existing widgets retain their old appearance until enabled. Built and checked with actual WPF style inheritance/override/reset, per-section text palette and profile cloning tests; uncommitted.

The user approved the completed shelf animation and Featured Game customization changes for commit. Step 14 (separate selected/hovered game detail widgets) is the next implementation step.

## Step 14 implementation and testing

- Add any of the nine **Game:** widgets: Artwork, Title, Description, Activity, Details, Library information, Scores, Links or Actions. Each occupies its own dashboard panel; split, resize and arrange panels using the normal dashboard editor.
- Open a widget's Appearance and expand **Game detail settings**. All default to **Hovered game, otherwise selected game** and share the existing preview context. Choose Selected, Hovered, combined, or Pinned per instance. Matching sources/delays stay synchronized; pinned instances remain independent.
- Each widget renders only its own section and exposes relevant field toggles, text/layout/scrolling or artwork options. Per-widget panel appearance supplies backgrounds, borders, colors and spacing. Description supports images and length 0 for all text. Artwork defaults to a fitted cover, with the existing image sizing choices.
- Hover comes from StartPage shelves and Most Played, not the native library's unsupported hover state. Native library selection is supported. Empty game contexts show instructions rather than random data; missing metadata is omitted. All controls and state survive profile import/export and actual Playnite settings cloning.
- Rendering reuses the Featured Game implementation and shared context/background image cache. Selected/hovered changes use direct game lookups; unrelated game updates are ignored by detail widgets. Hidden widgets stop timers and removed widgets release event subscriptions.
- Regression checks cover all nine registrations, actual ancestor settings binding, isolated sections/artwork, settings editors, synchronized hover/selection fallback, no full-library scans, independent profile/settings serialization and cleanup. See `docs/GAME-DETAIL-WIDGETS.md` for usage. Awaiting testing in Playnite; do not commit step 14 until asked.

Step 14 preview latency follow-up: the supplied log showed millisecond image decoding beginning seconds after hover. Hover timers and coalesced refresh callbacks now run at Loaded priority rather than background priority; selected/hovered/pinned lookups avoid settings cloning and worker scheduling. Unchanged game previews reuse rendered sections, while database/filter changes force fresh content. Debug logging adds shared Game preview hover context and per-widget Game preview update timings (request-to-start including configured delay, lookup, render, reuse). Regression tests verify all nine previews update before input/background work, indexed lookups complete synchronously, and same-game previews retain their visual sections. Built and tested; uncommitted.

Step 14 description image follow-up: newly added Description widgets enable images by default; existing per-widget choices remain intact. The parser now supports lazy image attributes and srcset, including empty/unsupported placeholder src values before a valid image URL. Debug logs report the toggle, parsed image count and load failures. Implemented.

Step 14 accepted by the user for commit: includes nine independent game detail widgets, responsive preview updates, description images and Playnite library HTML formatting in both description renderers. Step 15 (Library statistics) is now authorized to begin.

## Step 15: Library statistics (awaiting user testing)

Step 14 was committed as `c907e0f` after user approval. Step 15 adds an independent Library statistics widget with selectable counters, hidden/installed scope, explicit completion status choices, wrapping tiles/rows, text sizes, alignment, width and spacing. General panel appearance handles backgrounds/borders/colors. The shared library index updates incrementally and avoids repeat enumeration on dashboard visits. Profiles preserve per-widget choices and unrelated widget profiles omit statistics settings. See `docs/LIBRARY-STATISTICS.md` for usage and counter definitions. Build and verify before user testing; do not commit this step or start step 16 until authorized.

Step 15 verification: Release package built; counter/scope/empty-library/update/removal tests, independent profile cloning, actual Playnite settings serialization and WPF dashboard tests passed. WPF checks cover registration, ancestor settings binding, the completion status editor, library addition/playtime refresh, shared index across instances, cached revisits and removal cleanup. Step 15 remains uncommitted for user testing.

Step 15 follow-up: dashboard page management now holds edits until Done; outside click, Escape and Close discard pending settings/names/page additions/deletions. Draft names do not appear in the live selector. New dashboards contain an auto-height toolbar above an empty star-sized content panel. Library statistics adds native WPF bar/doughnut/pie charts, seven breakdowns, titles, legend/percent controls, group limits and a six-color picker palette. Unconfigured completion now shows a dash with the exact setup location rather than the vague Not configured label. Changes remain uncommitted for user testing.

Step 15 chart separation follow-up: added a multiple-instance Library chart widget with independent settings/profile persistence. New Library statistics defaults to counters; existing combined settings remain usable. Chart metrics include game counts and recorded playtime, with per-game and playtime-range breakdowns plus existing metadata groups. Optional average-playtime and played-game counters were added. Labels support grouped top/bottom/left/right legends, horizontal/vertical alignment and flow, beside-segment leader labels and above-bar labels. Shared caches avoid repeated library enumeration; per-game aggregates are collected only when that breakdown is requested. Awaiting user testing; no commit authorized.

Completed counter correction: Completed is now detected automatically from the Playnite status named Completed; Beaten/Played are separate. Required checkbox setup and the setup message were removed. Custom mapping is an opt-in advanced override for renamed statuses/custom groups. Automatic detection also supplies completion playtime and chart groups. No commit made.

Library charts is now its own roadmap step 16; remaining pending steps move to 17–21. Library Statistics renders counters only and no longer exposes graph settings. Library Charts hides custom completion mapping and always uses the automatic Completed definition. Bar labels now use explicit grid rows/columns for distinct beside/above positions. The default palette is colorful; custom colors override it. No commit made.

## Step 16: Library charts (awaiting user testing)

Add independent Library chart widgets for counts or recorded playtime, with bar/doughnut/pie styles, nine breakdowns, customizable titles/colors/labels and profile persistence. Default charts use a colorful six-color palette; custom colors are optional. Label modes include a positioned/aligned grouped legend, beside-bar labels and above-bar labels, or outside circular labels with leader lines. Completion mapping controls are excluded from charts. Library Statistics is counters-only. Achievement dashboard is now the next pending step, 17. Build and test this step before requesting a commit or starting the next feature.

Period playtime and circular-label correction: Library Statistics offers current-calendar today/week/month/year counters using shared GameActivity history, asynchronous calculation, configurable week start, scope filters and session boundary splitting. Missing history is explicit. Library chart outside labels now follow their segment angles; the above-bar/inside-slice mode renders circular labels inside the colored slice instead of reusing outside labels. Built for user testing; no commit authorized.

Label/layout follow-up for steps 15?16: removed the chart-editor explanatory label and completion-mapping section/footer from Statistics. Label fonts, bold/italic/underline and optional color pickers are available. A Library chart widget can contain additional independently configurable charts with add/duplicate/remove/reorder and chart-column controls. Statistics supports explicit counter grid rows, columns and spans, including period counters. Nested settings persist in profiles and removed charts clean up listeners. No commit made.

Unified Charts editor: renamed Additional charts to Charts and included the first chart in that single list. All per-chart options are inside the selected-chart editor, with no separate default editor. Any chart may be reordered/deleted, including the first; the last chart cannot be removed. Saved chart settings are preserved. No commit made.

Game preview empty-state follow-up: Featured Game and separate game-detail widgets use the first matching game from shelves on the current dashboard when their source has no game, then a shared stable random match if no shelf game is usable. Shelf refresh/order notifications update these previews without repeat library scans. Hover instructions are removed; explicit pins and source filters remain respected. WPF regression checks cover synchronized shelf/random fallbacks and cache reuse. No commit made.

Background-import crash fix: FeaturedGameView previously read WPF Settings/UsesHover directly from worker-thread database events, breaking Xbox imports and install-size scans. Database, selection, hover, fallback, settings and refresh callbacks now defer to the owning dispatcher before accessing UI state, without synchronously waiting for it. Closed widgets ignore queued work. Release build and worker-thread regression tests for all nine game-detail widgets passed. No commit made.

Chart geometry follow-up: vertical bars, explicit width/height/scale, pie/doughnut rotation, measured automatic outside fallback for labels that do not fit, global/per-series label offsets, and connector visibility/style/thickness/color controls. Charts keep label fonts independent of geometry size. Built for testing; no commit made.

Direct chart editing follow-up: rotation uses a slider; chart frames expose resize grips and labels can be dragged in chart-edit mode, with saved offsets and live connector updates. The dashboard edit overlay yields input while editing charts; Done charts and leaving Edit Mode lock controls. Inside text fit tries multiple wrapping widths before falling back outside. General Appearance defaults collapsed when specialized widget sections exist, expanded otherwise. No commit made.

Chart interaction correction: wheel input routes to the chart viewport, pixel scroll offsets survive redraws, and the viewport participates in window-chrome hit testing. Chart action buttons have explicit spacing/minimum size. Dragged inside labels create/update connector lines when outside their slice and remove them when back inside. No commit made.

Nested chart scrolling fix: non-leaf layout content and chart hosts stretch within their allocated cells; the chart viewport is capped to its actual host slot height. A nested toolbar/column dashboard regression without a direct chart-height override confirms the widget has its own scrollbar and reaches its final chart. Release build and dashboard checks passed; no commit made.

Library charts rendering follow-up: replaced hand-drawn graphs with LiveCharts 0.9.7, following PlayniteAchievements' glossy fills, subtle separators, Cartesian axes, themed hover tooltips and aligned separate legends. Added glossy/flat colors, axis/grid visibility, optional chart animations and separator width. Retained library aggregation, multiple charts, saved settings, label offsets/connectors and dashboard editing. New charts use a right-side legend; saved placements remain intact. PlayniteAchievements was read-only. Implemented.

Library chart scrolling follow-up: one collection scrollbar with full-height additional charts, measure-constrained viewport without a host ActualHeight feedback binding, legend/widget/dashboard wheel handoff at boundaries, stable settings binding across vertical splits, and debounced Debug layout snapshots (chart counts, positions, extents and offsets). Regression coverage includes visible final-chart bounds, fixed-height dashboards and live splits. Implemented.

Chart interaction follow-up: rotation updates native pie/doughnut geometry in place with normalized angles; label work is coalesced on chart/size/drag events instead of every WPF layout pass. Added segment border color pickers and shared border width for slices/bars. Chart edit frames stretch to normal plot width, and dashboard edit mode no longer zooms content out. Doughnut hole sizing uses the rendered radius. Implemented.

Statistics typography follow-up: compared native Playnite font/size/rendering preferences and theme resources. Added independent value fonts/styles/colors/opacity, dynamic theme-size presets for values and labels, label strike-through/line height/opacity, wrapping/trimming and opt-in text rendering overrides. Value/label colors remain in Colors; defaults and profiles are preserved. Implemented.

Chart edit performance follow-up: edit overlays and label/global/individual offsets update in place, including drag completion, with no native chart rebuild. Metadata-only chart renames do not redraw. Real visual/data updates arriving during a drag are deferred and applied once afterward. Added drag rebuild-count diagnostics and plot-identity/render-count regressions. Implemented.

Statistics catalog expansion: 39 opt-in counters for collection size, represented metadata, favorites, launch counts, percentages, playtime summaries and metadata coverage, plus nine independently configurable text count/playtime breakdowns (source/platform/genre/category/tag/feature/developer/publisher/completion status). Shared cached aggregation, existing typography and counter grid placement are retained; older layouts preserve positions and new options remain disabled. Implemented.

Selected source/platform statistics follow-up: source and platform breakdowns can show only one saved selection, including explicit zero counts. Added independent name/icon/heading visibility and icon size for selected and all-entry modes. Icons use provider IDs/library icons, platform metadata, Playnite fallback for no source and neutral placeholders for missing icons; per-widget caching and tooltip names are retained. Implemented.

Counter placement editor follow-up: only enabled base/additional/period/breakdown statistics appear, with live updates and grid-only enabled position inputs. Disabled statistics retain their saved positions, and editor subscriptions detach on closure. Implemented.

Statistic colors follow-up: every base/additional/period statistic and breakdown has collapsed Colors controls with independent global/custom value and label colors. Shared controls are labeled Global colors. Overrides persist with profiles and survive grid-position resets; explicit text colors take precedence over panel styling. Picker controls load lazily on opening Colors. Implemented.

November 14 follow-up: retain chart controls during host/widget resizing; move placement fields into each statistic/breakdown with a top-level grid switch; unify the global statistic text color control; replace formatting descriptions with styled B/I/U/S toggles across statistics/text/shelf settings. Added a startup-only safeguard for the logged automatic normal-window expansion to monitor bounds, with manual/maximized/DPI/display exclusions and an opt-out in Common settings. Implemented.

## Step 17: Achievement dashboard integration (awaiting user testing)

Compared the local PlayniteAchievements fork catalog, showcase options and projection code. Game summaries already cover per-game progress, completed games, recent unlock sorting, Finish next suggestions and game collections; achievement grids support achievement collections. Statistics, charts, scores, timelines and calendars are also provided. StartPage does not add parallel achievement widgets or a second cache/pinning system.

A new **Achievement dashboard** starter is offered in Manage dashboard profiles when one enabled provider advertises all four required, multiple-instance views. It places Game summaries beside Recent unlocks, Achievement statistics and Activity calendar, below an auto-height toolbar. The existing portable Achievements starter remains available. Configure provider-specific filters, sources, collections and styling through each widget's Settings menu; the starter does not write private provider settings. See [the integration guide](docs/ACHIEVEMENT-DASHBOARD.md). No commit or release update without approval.

Step 17 verification: Release build/package 0.17.0, starter discovery/profile round-trip tests, actual Playnite settings serialization and full WPF dashboard regression passed. Published installer manifest and GitHub release remain unchanged until release authorization.

Step 17 scope correction: the user requested additional StartPage-owned widgets with independent customization, not only an external-provider layout. Added Achievement progress cards, Achievement finish next and Achievement goals, plus a built-in Achievement dashboard starter. The optional external starter is now named PlayniteAchievements dashboard. Each new instance saves its own content/layout/text/color/card style and per-game percentage goals; uses shared read-only achievement snapshots; and pauses polling while hidden. See the integration guide for controls and limitations. No commit or release update authorized.

Step 17 native-widget verification: card/ring/bar rendering, progress/remaining filters, goals and target changes, independent profile cloning, shared SuccessStory snapshots, real ancestor settings/reset binding, hidden/removal cleanup and actual Playnite serializer passed. Full existing dashboard regression also passed. Build 0.17.0 is ready for user testing.

Achievement goals source follow-up: selected library game, hovered StartPage game, hovered-or-selected and existing pinned goals; immediate cached-context updates, shared shelf/random fallback and a default target percentage with per-game overrides. Source/default-target profile persistence and selection precedence checks passed; Release package rebuilt.

Step 17 achievement-list follow-up: independent Game achievements list widget with selected/hovered/combined/pinned sources, full locked/unlocked provider definitions, filtering/sorting, optional icons/descriptions/state/unlock dates, shared card typography/colors/borders, asynchronous cached reads and stale-result protection. No commit authorized.

Achievement list responsiveness follow-up: retain the last hovered game by default with an opt-out, cache database discovery, select game IDs before achievement joins, virtualize row-mode text/icons and report read/build timings to Debug. Read-only provider tests, a 1,000-row virtualization/scroll test and real-context hover-retention/lifecycle checks passed.

Recent Achievements customization: preserve its original widget ID, migrate legacy total/per-game limits into panel settings, move display controls to Appearance, add unlimited counts/date range/grouping/content toggles and shared row/card/text/icon/color/border controls. Provider selection is available under Common; old number fields and provider-only widget popup are replaced. Both provider feeds filter scope and apply per-game caps before filling the total. Migration, refill/unlimited/date-range, WPF binding/lifecycle and actual serializer checks passed.

Startup configuration fix: achievement-settings model getters no longer access the plugin singleton/settings while deserialization is in progress. Legacy recent counts migrate explicitly after loading, including saved profiles/presets; existing per-widget choices remain intact. The supplied nine-page/nine-profile configuration reproduces the original failure and now loads/round-trips using Playnite's actual serializer without an initialized settings view model. The supplied and installed configuration files were not modified.

Recent Achievements UI scope correction: restore its original XAML list, group headers/progress bars, compact rounded-icon rows, hover effect and expandable descriptions. Keep new settings in Appearance, add grouping by game/day/source/platform/none and group order, plus game/source/platform text filters. Typography/icon/color/detail additions are optional; card/row replacement controls are hidden for this existing widget. Other new achievement widgets retain their own UI.

Recent UI correction verification: actual original XAML renders compact 35-pixel icon rows, title/description, expansion toggles and game progress headers. Optional row visibility/typography and source/none grouping passed. Both provider feeds, serialization and the supplied nine-page/nine-profile startup configuration passed; package rebuilt for visual testing.

Unified widget settings: replace the Appearance text button and provider-only popup with one top-right gear opening the in-app movable/resizable editor. Audit retained built-in Game Shelves/Most Played settings and SDK-advertised external settings in a dedicated section; Recent Achievements controls remain integrated. Shift chart/section editing buttons beside the gear. WPF checks cover opening, provider controls, detachment and non-overlapping buttons.

Unified settings verification: full dashboard regression passed; a separate SDK-provider fixture confirms existing external settings controls are reused, instantiated once per opening and detached for reopening. Release package rebuilt; no commit made.

Independent panel resizing: regroup compatible aligned rows into columns with separate height dividers, or aligned columns into rows with separate width dividers. Available from gear > Panel layout and the panel context menu; fixed toolbars remain outside the converted group. Reuse existing widgets/settings and detach obsolete layout observers rather than call provider removal. WPF geometry checks cover unchanged neighboring sizes, changed target dimensions, serialization and the actual settings button/return to edit mode.

Widget picker organization: group StartPage Add view entries into General, Achievements, Library and Game details submenus, retaining external provider menus and all original widget IDs/availability rules. WPF leaf-style checks cover nested commands, unavailable duplicate instances and adding a library chart; Release package rebuilt.

Achievement typography follow-up: compact size inputs with inline B/I controls for titles and shared detail text, plus per-text overrides for descriptions, game names, counts, percentages, remaining counts, status, dates, goals and Recent group headers. Relevant controls are shown per widget, inherit existing settings by default and persist in profiles. Render checks cover progress/finish-next/goals, game-list metadata and the original Recent template.

Compact text editors: reusable text-element dropdown showing one set of fields at a time. Applied to all achievement text roles/shared styles, clock time/date, featured title/description/metadata, statistics values/labels, shelf title/metadata and applicable game-detail text. Existing controls and bindings are retained; selection does not alter settings. UI checks cover visibility and unchanged values across selections.

Compact editor polish: use stable label/data choices rather than UI controls as dropdown items so the selected text remains visible when closed; opacity spans both columns; text color pickers are inline beside size/style without an extra Colors wrapper. Closed-selection labels, unchanged formatting values, opacity geometry and inline-picker placement are covered by WPF checks.

Widget editor consistency follow-up: all remaining built-in color expanders now use labeled popup swatches, including lazy per-statistic overrides, global chart/statistic text colors, chart series/separators/connectors and toolbar group appearance. Preserve global/custom inheritance inside the popups; single-text editors stay direct while multi-text editors use the shared selector. Remove the duplicate game-detail color switch and compact the Text widget font/style/color row. Three-column palette layout retains wrapped labels and accessible swatches.

GitHub update notifications: optional background checks after startup and every six hours, plus Settings > Updates > Check now. Experimental 0.x builds include prereleases; 1.0.0 and later use stable releases only. Compare published version tags, require a finished fork .pext asset, ignore drafts/downgrades and link notifications to the release page for manual review/install. Requests run asynchronously with cancellation, failure handling and duplicate-notification suppression per session.

## Step 18: Shortcut widget testing

- Install the locally built 0.18.0 package and restart Playnite. In Edit Mode, choose **Add view > StartPage > General > Shortcuts**, then open its gear > **Shortcut settings**.
- Add a game, an application, a folder and a website. Choose library games with the search dialog; applications/folders can be browsed or use absolute paths, including environment variables such as `%LOCALAPPDATA%`. Websites require `https://` or `http://`.
- For applications, keep the executable path separate from arguments and optionally choose a working directory. A blank working directory uses the application folder. Supported targets are `.exe`, `.com`, `.bat`, `.cmd` and Windows `.lnk` shortcuts.
- Choose custom icons, or leave the field blank for game/application icons and fallback symbols. Blank labels use the game name or target. Try duplicate, move up/down and remove. Multiple widget instances keep independent lists.
- Try wrapping, a horizontal row or a vertical list; alignment; icons above/beside labels; icon/label visibility; icon/button sizes; spacing/padding; label size/B/I/color; custom button backgrounds and borders. Popup swatches retain custom-color toggles, and palette labels wrap in three-column rows. Corner radius and border width apply to custom button backgrounds/borders.
- Leave Edit Mode to launch. Installed games launch through Playnite; uninstalled games use Playnite's install action. Missing targets are disabled with a tooltip. Do not launch shortcuts while editing.
- Restart Playnite and round-trip a profile to verify persistence. Profiles reference local paths and library game IDs; they do not copy applications, icons or games to another installation.
- Release build, in-memory WPF editor/render/lifecycle checks, launch-info validation, profile isolation and actual Playnite serialization passed. Process launch tests do not execute applications or open websites; verify actual launching manually in Playnite. No step-18 commit or release update authorized.

Shortcut icon follow-up: use the Windows stock folder icon; discover website icon links and fall back to /favicon.ico without third-party icon services. Fetch and decode in the background, deduplicate concurrent requests, limit download size/time/concurrency, keep successful icons for seven days in ExtensionsData/<runtime GUID>/cache/shortcut-icons, cancel on widget unload and retain custom-icon priority. Native icon, HTML discovery, invalid-image/fallback, cache and live GitHub favicon checks passed.

## Step 19: Divider / spacer widget testing

- Install the locally built 0.19.0 package and restart Playnite. In Edit Mode choose **Add view > StartPage > General > Divider / spacer**, then open the widget gear > **Divider / spacer settings**.
- Choose **Divider line** or **Empty spacer**, and horizontal or vertical orientation. In split dashboard layouts, drag the panel divider to choose the space occupied by the widget. **Preferred spacing** controls its cross-axis size only when the panel uses content-based/Auto sizing; it does not change neighboring panels.
- Try solid, dashed and dotted lines, thickness, percentage length and end insets. Place horizontal lines toward the top/center/bottom or vertical lines toward the left/center/right; align shorter lines at the start/center/end of their available length.
- Adjust opacity and the labeled popup color picker. Turning off custom color restores the current theme's text brush. Spacer mode draws nothing and hides the line-only controls; general Appearance settings can still provide a panel background or border if desired.
- Add multiple instances, reset one without affecting another, restart Playnite and round-trip a dashboard profile. Shrink panels to confirm separators stay within their bounds and do not force extra scrolling.
- Release build, actual rendered line-style/spacer checks, small-panel containment, settings binding/reset/lifecycle, independent profile snapshots and Playnite serialization passed. Step 19 remains uncommitted pending user testing; no release update authorized.

Adjacent-space merge follow-up: replace branch-deleting merges with directional leaf-panel merges. Merge only matching rectangular neighboring spaces, regroup the affected band across nested columns/rows, and retain every surrounding panel, cached widget and fixed toolbar. Keep the populated widget when its partner is empty; ask before removing a populated neighbor. Splitter menus no longer delete nested sections. Directional/middle-band, unequal lower subdivisions, retained-control, fixed-size and profile checks passed.

Divider connections: optional start/end extensions to the nearest aligned or crossing divider, including T-junctions across widget boundaries. Configure Connections and maximum distance per divider. A non-interactive dashboard overlay follows current layout/scroll positions without resizing panels or rebuilding widgets; connections inherit source line style/color/opacity, exclude hidden/spacer targets and clear on unload. Rendered junction, target movement/distance, endpoint switches and cleanup checks passed.

Divider connector alignment fix: render a connected divider and its extensions as one continuous stroke instead of mixing local and dashboard drawing. Transform line thickness into dashboard coordinates and retain inherited opacity; restore local drawing when disconnected or unloaded. Pixel-column checks cover fractional positioning and scaling, alongside junction/cleanup tests.

Decorative dividers: thickness is a full-width slider with a numeric input. Added divider type selection for single/double/triple lines, waves/double waves, zigzags, chevrons, circles, squares and diamonds; independent solid/dash/dot/dash-dot/dash-dot-dot/custom stroke patterns; pattern size and spacing; optional filled shapes and rounded ends. Decorative envelopes clamp to small panels, and local/connected dividers share one renderer. Existing divider settings default to the original single-line type. All ten types in both orientations, shape fill, custom strokes, slider/type binding, wave connectors and actual Playnite persistence checks passed.

Decorative junction correction: resolve perpendicular connections against the widened geometry actually painted by the target (including waves and strokes), rather than its nominal axis. Connected decorative ends taper into the junction, and repeating shapes gain a terminal link so they do not stop short. Re-resolve dependent junctions when spans change and cache target outlines per layout update. Curve-contact and rendered-junction checks cover wave-to-wave joins and all decorative source types.

Connected-divider appearance matching: Connections includes a one-time Match connected divider appearance button, with nearest/start/end target selection. Copy decoration, stroke style, thickness, opacity, colors, shape/pattern sizing, dash pattern and cap/fill settings; preserve orientation, mode, layout, insets, length and connection choices. Disable matching without a target, update availability as connections change and detach editor listeners on closure. Actual button/endpoint, independent-copy and preserved-placement tests passed.

## Step 20: Background appearance testing

- Install the locally built 0.21.0 package. Open **Dashboard pages > Page background** for the current page, or the extension's **Background** settings tab.
- Expand **Image framing**. Try Fill, Fit, Stretch and Original size; horizontal/vertical positioning, zoom, flips and image opacity. Fit shows the whole image at zoom 1; zoom can intentionally crop it. Original size uses native bitmap pixels adjusted for display scaling; at zoom 1 it does not enlarge the image based on embedded DPI metadata.
- Expand **Colors** to enable a base color behind the image or a color tint. Choose fade/vignette colors with the same labeled popup swatches used by widgets. Under **Background effects**, set tint opacity, a fade direction/strength and vignette strength.
- Existing image/folder/game selection, cycling interval, blur, noise and transition settings remain available. **Reset image framing and effects** resets only these new appearance fields.
- Use different framing/colors on two pages, switch between them, restart Playnite and save/export/import a profile. Page copies must remain independent; closing the page manager without Done must discard pending appearance edits.
- Defaults retain centered Fill, full image opacity and disabled new effects. No image reload or game/background query is required when adjusting the new appearance controls. The controls affect the dashboard background and the extension's global background view.
- GIF/video backgrounds were brought forward into this step; Image widget playback remains in step 23, and startup animations remain in step 22. Build, rendered image/effect checks, cached source reuse, page isolation, rollback, settings UI and actual Playnite serialization passed. No step-20 commit or release update authorized.

Original-size quality fix: use native bitmap pixel dimensions and physical-pixel-aligned placement, accounting for display scaling. Bypass the legacy low-resolution bitmap cache in Original size mode and use the normal blur radius rather than its cache-compensated value. The same full-resolution rendering is now used by all sizing modes. Rendered low-DPI-metadata images, display-scale calculations and cache/blur mode-switch checks passed.

Background quality follow-up: remove low-resolution render caching for Fill, Fit, Stretch and Original size, including zoom. Use high-quality bitmap scaling and the configured blur radius directly for every mode. Remove the obsolete cache-scale/effective-blur controls from extension settings while retaining legacy saved values. Decoded source-image caching remains intact. All-mode quality, source reuse, rendering and serialization checks passed.

Animated-background follow-up: GIF and Windows-decoded video backgrounds in file/folder selection, using the same framing and effects. Add play/pause, loop/restart, speed, muted video/volume, inactive pause and GIF frame-rate/resolution controls. Decode GIFs off the UI thread into reusable buffers; pause idle sessions and release hidden/unloaded sessions, with bounded downloads and stale-result cancellation. Video errors are handled and GIF timing/performance is logged in Debug. Synthetic animated GIF/native-frame reference comparison, actual MP4 playback, pause/one-shot/restart, invalid-file handling, folder fallback and cleanup checks passed. See docs/ANIMATED-BACKGROUNDS.md. No commit or release update authorized.

Sidebar background exclusion: opt-in per-page Keep background out of Playnite sidebar setting. Global backgrounds use the native PART_ContentView bounds, with sidebar-edge fallback, so artwork/effects/media fit the content area rather than bleeding behind the sidebar. Track resize, sidebar placement/visibility and page settings live, cache native parts, avoid redundant layout writes and release native references on unload. All four sidebar positions, resizing, hidden-sidebar recovery, local/global isolation and Playnite persistence checks passed.

## Step 21: Consistent, compact widget settings (awaiting user testing)

Shared editor kit in `Controls/SettingsLayout.cs`, used by every converted editor so labels, spacing, numeric boxes and formatting controls match:

- **SettingsField**: a label above one control. **SettingsHint**: smaller, dimmer help text below a field.
- **SettingsSlider**: full-width labeled slider with a numeric box for exact values, kept in sync both ways.
- Inner controls write through `SetCurrentValue`, so kit controls keep their bindings inside data templates (repeated toolbar groups, chart lists).
- **TextFormatBar**: font size, optional **B**/*I* toggles and the labeled popup color swatch with its custom-color toggle, on one wrapping row.
- **SettingsColumns**: two equal columns for related fields, stacking into one column when each would be narrower than 150 px; `SettingsColumns.Span="True"` gives a child (for example a slider) the full row.

Converted so far (existing options, bindings, saved settings and defaults unchanged):

- **Text**: size/B/I/color on one format bar; text and vertical alignment side by side.
- **Clock**: time and date stay behind the text-element dropdown, each with a size/color bar; time format with Show seconds, and date format with capitalization, side by side; the custom date format box appears only when **Custom** is chosen; horizontal/vertical alignment side by side.
- **Image**: path, Browse and Clear on one row; image opacity as a full-width slider; help text as hints.
- **Divider / spacer**: mode and orientation, divider type and stroke style, and inset/position/alignment side by side; thickness, opacity (now with a numeric box), pattern, dash, length and connection distance as full-width sliders; connection start/end side by side.
- **Shortcut**: type and label side by side; target, working directory and custom icon keep their Browse buttons on the same row; label size/B/I/color on one format bar; display checkboxes and button dimensions in columns.
- **Toolbar**: item group picker with hints; the item picker and **Add item** on one row; each item's group and extension open mode side by side; group name, horizontal/vertical alignment, width/height sizing with fixed sizes, and group border/radius/padding/spacing in columns; group background opacity as one slider with a numeric box (previously a separate slider and box); show icons/labels and text size/item spacing side by side.
- **Library statistics / charts** (targeted, keeping every named section and show/hide rule): counter grid rows/columns, statistic position row/column/spans, chart style/statistic, chart name/title, label and legend placement, label offsets, connector style/thickness, chart width/height/scale and text rendering options in columns; segment border width, doughnut hole size and value/label opacity gain numeric boxes; pie/doughnut rotation keeps its slider and gains a numeric box. Long counter names in checkbox headers now wrap instead of running past narrow panels.
- **Featured game**: source and hover delay fields, pinned game name with its button on one row, filter and display checkboxes in columns, title/text/metadata size and color as format bars, artwork/overlay opacity and scroll speed as sliders, horizontal/vertical position and section position/size side by side; help text as hints.
- **Game detail widgets**: the same patterns per widget section (pinned game row, filter checkboxes, artwork sizing, opacity sliders, metadata checkboxes, title/text format bars, content position and scroll speed); each widget still shows only its own sections.
- **Section appearance** (shared and per-section, Featured game and Game detail): background opacity as a slider, border/radius/padding/spacing in columns.
- **Achievement widgets**: recent-achievement limits, grouping and name filters, list/recent/content display checkboxes and progress limits in columns; checkbox labels wrap; explanatory text as hints.
- **Shelves** and **Most played** (gear settings): checkboxes in columns with wrapping labels, cover width and video volume as kit sliders, timeframe rows with a sized Skip box and a short explanation.
- **Panel Appearance section** (all widgets): custom appearance and show title side by side, background opacity as a slider, border width/corner radius/padding/spacing as labeled sliders with numeric boxes in two columns (previously sliders without values), title size beside title alignment.

Testing in Playnite: open each converted widget's settings in a narrow and a wide settings panel. Related fields should sit side by side when there is room and stack when narrow, nothing should be clipped or scroll sideways, and changes must still save after a restart and in profiles.

Every built-in widget editor has been reviewed and converted. New or changed editors should use the same kit; adjustments from user testing follow up here. External providers keep their own settings UI.

Build, kit layout/binding checks, 260 px and 520 px fit checks for every converted editor (verified to catch overflow), unchanged-settings-on-open checks, and the DashboardPages, DashboardProfiles, SettingsSerialization, DividerWidget, AdjacentPanelMerge, ShortcutWidget, WebsiteIcons, LibraryStatistics, LibraryChartPlot and PeriodPlaytime suites passed; the AchievementWidgets, FeaturedGame, GameDetailWidgets, LibraryDescription and shelf suites cover the latest editors.

## Step 22: Startup intros and dashboard reveal (approved)

Startup intro:

- Open the extension settings, **Startup intro** tab. Check **Play a startup intro**, choose a GIF, a video and an image in turn, and use **Preview intro** to play each inside the preview box.
- With **Whole Playnite window** and **When Playnite starts**, keep **Start while Playnite is loading** on and restart Playnite: the intro should appear while Playnite loads, where its window opens (try a maximized Playnite and **Full screen** too), keep playing smoothly, and reveal Playnite once it is ready. Add `--hidesplashscreen` to the Playnite shortcut to also hide Playnite's own banner. Turn the option off to compare with the intro playing after the window appears.
- Try **Cover: Whole Playnite window** (sidebar and top bar covered) and **StartPage area only**; restart Playnite with each. Whole-window intros play right after Playnite starts, even when it opens on another view; StartPage-area intros play when StartPage first opens.
- Try **Play: When Playnite starts** (once per session) and **Every time StartPage opens** (switch to Library and back to StartPage).
- Try each **Length**: until the video or GIF ends (a looping GIF or an image uses the fixed time), fixed time, and until the dashboard has loaded with different minimum/maximum values. Try every **Exit** and the fade-in/exit durations, background color, fit/zoom/position/flips, speed, loop, mute and volume.
- Click or press a key during an intro (with **Skip on click or key press**); turn the skip hint on and off. Point the intro at a missing file or an empty folder and confirm Playnite opens normally.
- In **Manage dashboard pages > Page intro**, give a page its own intro, then switch to it with **First switch to this page each session** and **Every switch to this page**. Try **Also play when StartPage opens on this page**. Save, export and import a profile, and confirm the page intro travels with it; Cancel in the page manager discards intro edits.

Dashboard reveal:

- Right-click the dashboard, choose **Manage dashboard pages...**, expand **Dashboard reveal (when StartPage opens)** and pick an effect. Only the options that apply to the chosen effect are shown. Use **Preview startup animation** to play it on the current page.
- Try each effect: Fade, Rise, Zoom, Cascade, Ripple, Spotlight and Curtain. For Cascade, compare panel orders (reading, top/bottom, left/right, center outward, edges inward, random); for Ripple, Zoom and Spotlight, try different origins; for Rise, Cascade and Curtain, try each direction.
- Adjust duration, start delay, delay between panels, easing (Smooth, Gentle, Snappy, Overshoot, Bounce, Elastic), movement distance and start scale. **Reset options** keeps the effect and restores the rest.
- Restart Playnite with **Play: First time each session**: the animation plays once; returning to StartPage from another sidebar view does not replay it. Switch to **Every time StartPage opens** and confirm it plays on each return.
- With **Fade in the background** on, the page or global background fades in slightly ahead of the widgets; off, the background is visible immediately. Check both with a shared background and a page-specific background.
- Click or press a key during a long animation: with **Skip on click or key press** on, it jumps to the finished dashboard. Switch pages or leave StartPage during an animation: nothing should stay transparent, moved, scaled or clipped.
- Turn off Windows animations (Settings > Accessibility > Visual effects > Animation effects) with **Follow Windows animation preference** checked: StartPage opens without the animation.
- With an intro and a reveal both enabled, the reveal runs as the intro exits.
- The global intro and the reveal are global, like page transitions, and are not saved in dashboard profiles; page intros are. Existing configurations load with every intro and the reveal off.
- Build and the StartupIntro and StartupAnimation tests passed: intro defaults/legacy load/clamping/file and folder resolution/reset, page intros in profiles, real PNG and GIF playback (GIF end, looping fallback), fixed time, until loaded with minimum/maximum, skip, missing media, all exit effects and overlay cleanup, coverage targets, the launch intro (saved window bounds, own UI thread with GIF playback, hold until Playnite is ready, maximum, skip, cleanup), page intros on first/every switch, the global intro once per session or on every open, the reveal waiting for the intro, intro editors; plus the reveal settings, panel ordering, all seven reveal effects with exact restoration, loading wait, skip, first/every open, reduced motion and its editor. See [docs/STARTUP-ANIMATIONS.md](docs/STARTUP-ANIMATIONS.md).

## Step 23: Image widget GIF and video (approved)

- In Edit Mode, open an Image widget's settings (Appearance > Image settings) and **Browse...** to an animated GIF, then to a video (MP4, WMV, MOV, MKV or WebM with installed codecs). Both should play inside the widget; still images (PNG, JPEG, BMP, TIFF, WebP, ICO) keep working as before.
- Try each **Image display** mode (Fit, Fill, Stretch, Original size) and **Image opacity** with a GIF and a video.
- Expand **GIF and video playback**: toggle Play and Loop, change Playback speed, unmute and set the Video volume (videos start muted), toggle **Pause while Playnite is inactive**, lower the GIF frame rate and resolution limits, and use **Restart playback**.
- Switch to another dashboard page and back, minimize Playnite and switch to another sidebar view: playback should pause and resume. Remove the widget: the file must no longer be in use (for example, it can be renamed).
- With a website link set, clicking a GIF or video outside Edit Mode still opens the link. Restart Playnite and round-trip a dashboard profile to confirm the playback options persist. Existing Image widgets load muted, looping and playing.
- Build, playback defaults/legacy load/clamping/display-mode mapping/round-trip, GIF playback with option sync, restart, pause while hidden, video opening, still/animated switching, missing files, media release on removal and the editor (saving and 260/520 px fit) passed; DashboardPages, DashboardProfiles, BackgroundMedia, StartupIntro and SettingsLayout passed.

## Step 24: Extension settings menu testing

- Open Playnite > Add-ons > Extensions settings > StartPage (or the StartPage settings from the main menu). There are five tabs: **General**, **Covers and shelves**, **Background**, **Startup intro** and **Updates and tools**.
- **General**: startup (open a sidebar view on launch, move the StartPage icon to the top, preserve the restored window size), dashboard (lock layout, fixed grid height, global progress bar), notifications and library/achievements (tag creation, achievement provider). Options marked (Unsupported) keep their warning tooltip and a short explanation.
- **Covers and shelves**: cover aspect ratio, low-resolution cover loading and hidden shelf scrollbars apply to all shelves and Most Played; maximum cover width, titles on covers, game details and skipping games already shown are the defaults for shelves you add later (each shelf keeps its own copy in its gear).
- **Background**: the shared background toggle, the outside-StartPage option and opacity; image source, path, refresh interval and animation duration; blur, overlay, noise and game info opacity; running-game background; then the framing, colors and playback editor.
- **Updates and tools**: automatic update checks and Check now; import from the original StartPage; debug logging and the log folder.
- Change options on each tab, save, restart Playnite and confirm they persist; cancel and confirm changes are discarded. Resize the settings window narrow and wide: nothing should be clipped or scroll sideways.
- Existing configurations keep every saved value, including options that are no longer shown (the removed global number of games is still saved and carried by dashboard profiles).
- Build, settings window structure, controls for every live setting, hidden legacy options, unchanged settings on open, saving through controls, 560 px fit for every tab and label polish passed.

## Step 25.1 findings: Edit Mode, layout editing and page navigation (approved)

Review of the dashboard layout, pages and Edit Mode, built from the owner's request for as much freedom as possible. Tested and approved by the owner; step 25.1 is complete. Details: [Edit Mode and layout editing](docs/LAYOUT-EDITING.md) and [Dashboard pages](docs/DASHBOARD-PAGES.md).

- **Undo, redo and discard**: enter Edit Mode, split, merge, resize, drag, remove widgets, change alignment/padding/appearance, then use **Undo**/**Redo** in the new Edit Mode bar (or Ctrl+Z / Ctrl+Y). A removed widget comes back with its settings, including a shelf's shelves. **Discard changes** restores the layout as it was on entering Edit Mode (and can itself be undone before leaving). **Clear page** empties the page; undo restores it.
- **Edit Mode bar**: Undo, Redo, Outline, Clear page, Sizes, Quick buttons, Snap, Tips, Discard changes and Exit Edit Mode. Turn **Sizes** on and resize panels: each shows its name, pixel size and mode. Set **Snap** to 20 px and drag a divider.
- **Panel menu**: under **Panel**, try **Name panel...**, **Lock panel** (remove/split/resize/drag disabled, neighbouring dividers fixed), **Set size...** with `40%`, `300px`, `2*` and `auto`, **Proportional size**, **Fixed at current size**, **Fit content**, **Make panels in this row or column equal**, **Size limits...** and **Hide on small sizes...** (shrink Playnite below the width: the panel hides outside Edit Mode and is dimmed and marked inside it). **Split into** 2/3/4 columns or rows and 1:2, 2:1, 1:2:1.
- **Widget menu**: copy, cut, paste (Ctrl+C/X/V on the panel under the mouse), duplicate right (Ctrl+D) or below, copy/paste appearance, swap with previous/next panel, **Move to page** and **Copy to page**. Copies have their own settings; extension widgets that allow one copy refuse.
- **Drag and drop**: drag a widget onto the middle of another panel (swap) or onto an edge (insert beside, the emptied panel disappears); hold Ctrl to copy. The highlighted drop area follows the mouse, and panels no longer swap while you are only passing over them.
- **Quick buttons** on the panel under the mouse: split into columns/rows, duplicate, swap with next, lock, remove. **Outline** lists every panel; picking one highlights it, with Name, Lock, Size and Remove buttons.
- **Tips and empty pages**: the first Edit Mode shows a tips card (Hide / Don't show again; **Tips** brings it back). An empty page outside Edit Mode shows a card with **Edit layout**, **Dashboard profiles...** and **Manage pages...** (can be turned off on the card or in the settings).
- **Pages**: **Duplicate current page** and **Create a page > Start from** (empty, copy of the current page, or any page of a saved or starter profile; widgets get their own settings). Drag pages in **Page order**. Under **Page name**: icon, accent color and **Hide from page navigation**. **Page layout**: space between panels (0-40 px).
- **Navigation and start page**: **Open StartPage on** a chosen page (restart Playnite to check), **Wrap around**, keyboard shortcuts (Ctrl+PageUp/PageDown, Ctrl+Home/End, Ctrl+1-9, Ctrl+E), mouse back/forward buttons and the wheel over the toolbar page selector, and **Switch pages automatically** every N seconds with pause on hover. The same options are in the extension settings (**General > Pages and navigation** and **General > Edit Mode**, with the Edit Mode color).
- **Toolbar items**: Dashboard page dots (accent colors, click to switch), First/Last page, Duplicate current page and Edit Mode.
- Old configurations load unchanged (new options default to off/neutral; panel gap 5 px). Panel options and page icon/color/hidden travel with profiles; wrap-around and auto-rotation travel as profile settings.
- Build and tests: LayoutEditing (parsing of sizes/splits/limits/drop zones, persistence and legacy load, split/undo/redo reusing live widgets, undo restoring a removed widget, lock, sizes, limits, responsive hiding, panel gap, snapping, edge and Ctrl drops, copy/paste/duplicate/appearance/swap, discard, the dashboard Edit Mode session with Ctrl+Y/Ctrl+E/clear page, hidden pages, wrap-around, Ctrl+PageDown/Ctrl+1, auto-rotation with hover pause, toolbar items, duplicate page, create from a copy or a profile page, cancel, drag reorder, start page applied once).
- **Second pass (owner request: finish 25.1 and add a restart button):**
  - **Restart Playnite** toolbar item: saves the dashboard and restarts through Playnite (settings and library saved first). It asks first (optional, **General > Dashboard**) and always while a game is running.
  - **Undo now covers widget settings** of StartPage's widgets, including a shelf widget's shelves. Undo rebuilds only the widgets whose settings changed. One visit to the widget settings or the panel properties is one undo step, and both editors have **Revert**. Turning chart or section editing on and off is not counted as a change. Extension widgets: only their place and appearance are undone.
  - **Panel properties** editor replaces the typed dialogs: name, lock, size (type 40%, 300px, 2* or auto, or use the buttons), min/max size, hide on small sizes with **Now** buttons, padding and alignment. Also opened from the panel menu and the outline.
  - **Rebindable shortcuts** in **General > Pages and navigation**: click a box and press keys. It covers previous/next/first/last page, the 1-9 page modifier (Ctrl, Alt, Ctrl+Shift, Ctrl+Alt, none, off), Edit Mode, undo, redo (two keys), and copy/cut/paste/duplicate widget. Duplicate keys are reported, and **Reset shortcuts** is available.
  - **Swipe and touchpad**: a touch swipe left/right or touchpad sideways scrolling switches pages. Over a shelf that scrolls sideways, it scrolls the shelf instead (touchpad sideways scrolling did not move shelves before).
  - **Start page by time of day** under **Navigation and start page**: rules with from/to times (past midnight allowed), every day/weekdays/weekends/one day, and a page. The first match wins over **Open StartPage on**. Optionally switch once when a rule starts while Playnite runs.
  - **Export this page... / Import pages...** in **Create a page**: one page in the profile file format, with its shelves. Importing adds pages from a page or profile file as independent new pages.
  - Test these: restart with and without the confirmation and with a game running; change a widget's settings, then Undo and Revert; edit a panel in Panel properties, then Undo; rebind Next page to F6; swipe on a touch screen and scroll sideways on a touchpad over the dashboard and over a shelf; add an evening time rule and restart Playnite; export a page, then import it.
  - Tests: LayoutEditing gains restart (unavailable, and restart with saving), widget-settings undo and rebuilding only changed widgets, transient editor flags, paused editor sessions and Revert, Panel properties sizes/errors/Now/one undo step, shortcut parsing/rebinding/page modifier/conflicts/reset, swipe and short drags, shelves keeping their swipe, touchpad scrolling of shelves and pages, time rules (overnight, weekdays, start page, switch once while running) and single-page export/import.
- **Edit Mode responsiveness (owner report: Edit Mode felt laggy):** each undo snapshot re-read every settings class by reflection (about 1.2 s with 40 widgets, taken before and after every layout action), and the Undo button compared the whole page on each mouse move. Snapshots now reuse one cached serializer setup (about 30 ms), the once-a-second check compares only panels, sizes and appearance, and the Undo button only checks whether a step exists. Profiles and widget copies use the same faster serializer. LayoutEditing measures this with 40+ widgets.
- Still open after this pass: media files are referenced by full path in exported pages (relative media paths are part of step 25.16 (profiles and starter templates)). Mouse back/forward buttons, real touch input and touchpad scrolling cannot be simulated reliably in tests and need trying in Playnite.

## Step 25.2 findings: Shelves and Most Played (released in 0.25.2; second pass awaiting user testing)

Review of the shelf widget and Most Played, built from the owner's request for as much freedom as possible and an editor that matches the earlier steps. Step 25.2 is complete and released in 0.25.2; feedback from use follows up here. Details: [Game shelves and Most Played](docs/SHELVES.md).

Findings from the review:

- The shelf settings popup was one long column of about 500 lines of separate labels and number boxes, with none of the shared editor layout (columns, labelled sliders, format bars). Sorting direction was a button showing *Ascending*/*Descending*.
- Shelves could only be edited from each shelf's own popup; the widget settings window only had the widget-wide options.
- **Add shelf** always added *Recently played*; there was no way to duplicate a shelf.
- Sorting had no second sort, and nothing for recently updated games, play count, installation status or favorites. Grouping had no release year, installation status or favorites.
- Rules had no playtime, play count, score, release year, played-recently or recently-updated ranges (the roadmap's "by playtime range" and "by user score").
- Cover width was only per widget; shelf names could not be hidden; shelves were always stacked at the bottom of the widget with no spacing option.
- Most Played showed exactly one game per timeframe, labels could not be changed, there were no calendar or custom periods, and the widget silently appended an empty *None* row to the saved settings so the user could add another.
- Performance and stability: *Skip games already shown in shelves above* read the other shelves' live collections from worker threads, once per game per earlier shelf; Random sorting shared one `System.Random` across parallel workers (not thread-safe: it can start returning zeros); every new look-only shelf option had to be added to a long exclusion list or it re-queried the library; Most Played kept its activity read lock if a query failed, and scanned the library twice for *All time*.

Built:

- **Tabbed shelf editor** (Games, Filters, Rules, Look, Hover) in the shared editor layout, with **Refresh, Duplicate, Extend, move up/down, Remove** along the top. It reopens on the last tab used. The shelf popup is wider (400 x 600, still resizable) and hosts this editor.
- **Shelves in the widget settings window**: Edit Mode > gear on a shelf widget > Widget tab > **Shelves** lists the widget's shelves (**Shelf to edit**) with the same editor, and **Add a shelf** with a preset.
- **Ready-made shelves** in every Add shelf menu (right-click the widget, the empty widget's button, the widget settings): Recently played, Recently added, Never played, Not played in a while, Favorites, Installed games, Most played, Top rated, Random picks, Recently updated, All games (A to Z). **Duplicate** copies a shelf below itself.
- **Sorting**: Order as a drop-down; new fields Recently updated, Play count, Installation status and Favorites; **Then sort by another field** with its own order. **Grouping** by release year, installation status and favorites.
- **Rules**: played within the last N days, minimum/maximum playtime in hours, minimum/maximum play count, updated within the last N days, release year range, and a score range for user, critic or community score (optionally keeping unscored games). The date rules and the include-list matching moved into labelled sections.
- **Look**: own cover width per shelf (otherwise the widget's maximum cover width), show or hide the shelf name, card width, info/badges in columns, info text with the size/bold/italic/color bar, and the info background with sliders.
- **Widget options**: place the shelves at the bottom, top, middle or filling the widget, and space between shelves (0-100 px).
- **Most Played**: per timeframe a heading, number of games (1-50), rank by playtime or sessions, and new timeframes This week, This month, This year and a custom number of days; rows have up/down/remove buttons and **Add timeframe**. The widget no longer adds empty rows by itself.
- **More hover effects and options** (owner request): new effects Pop, Wave, Spotlight, Press, Lean, Perspective, Spread, Pulse, Float and Wiggle (Pulse and Float keep moving while hovered; Wiggle plays once). New options: grow from the center, falloff (smooth/linear/sharp) for Dock, Wave and Spread, spread distance, extra rotation for any effect, return duration, delay before the effect starts, cycle length for the looping effects, easings Ease in and out, Snappy, Bounce and Elastic, shrink and blur the other games, and glow strength, shadow distance and shadow direction (a drop shadow). The Hover tab is grouped into Size and movement, Timing, Other games and Glow and shadow, with a description of the chosen effect. Existing shelves keep their hover exactly as before; Reset hover animations covers the new options.
- **Custom hover effect** (owner request): **Custom (build your own)** sets the hovered game's size, transparency, movement up/down and left/right, rotation and slant; how it turns, slants and slides toward the pointer; whether nearby games follow it (with strength, reach and falloff) and how far they are pushed aside; how it starts (smooth, overshoot, bounce); and what it does while hovered (stay still, pulse, float, sway, wiggle once, spin once) with an amount. **Customize this effect** copies any built-in effect into these fields as a starting point. **Use this hover on every shelf** copies the whole Hover tab to the widget's other shelves.
- **Windows animations notice** (owner report: Pulse, Float and Wiggle seemed to do nothing): the owner's PC has Windows animations turned off, and shelves follow that preference by default, so the looping effects were silently skipped and every effect jumped without motion. The Hover tab now shows a notice when this applies, with **Play hover animations anyway** (turns off Follow Windows animation preference for that shelf).
- **Buttons and hover follow enlarged artwork** (owner report: play/install/info buttons stayed in place when a cover grew, and the hover ended when the pointer left the shelf over enlarged artwork): with **Allow enlarged artwork outside the widget**, the drawn artwork is a copy in an overlay and the real card underneath kept its normal size. The real card now gets the same transform (same pivot), so its buttons and click area sit under the drawn artwork. When the pointer leaves the shelf (or its scrolling area) while over the enlarged artwork, the hover stays on and the overlay takes input: clicks on the play/install and info buttons, a click on the cover and a double-click to play are passed to the game. The buttons stay visible while the game is hovered, and the hover ends when the pointer leaves the artwork. Follow-up (owner report: moving on across Playnite left the hover stuck on that game): the overlay layer never receives the pointer, so it never reported leaving. The Playnite window now follows the pointer while it is over artwork outside the shelf (every move, plus a 120 ms check for fast exits, leaving the window or switching apps) and ends the hover as soon as the pointer is neither on the artwork nor back on the shelf; clicks on that artwork are taken from the window too.
- **Fixes**: earlier shelves' games are collected once on the UI thread for *Skip games already shown*; Random shuffles with its own generator per refresh; look-only options are listed once on the shelf model, so they never re-query the library; Most Played releases its read lock in a `finally` and queries the library once; the score comparer used for non-generic comparisons compared a value with itself.
- Old configurations load unchanged: every new option is off or neutral (shelves stay at the bottom without spacing, Most Played rows keep one game ranked by playtime under the timeframe name). New sort, group and timeframe values were appended to their lists so saved numbers keep their meaning.

Testing in Playnite:

- Open a shelf's settings from the button beside its name. Try every tab at a narrow and a wide panel size. Change the sort, turn on a second sort, group by release year, add a playtime range, hide the shelf name, and give the shelf its own cover width.
- In Edit Mode, open the shelf widget's gear: pick each shelf under **Shelves**, edit it there, and add a preset shelf. Try **Place the shelves** and **Space between shelves**.
- Right-click a shelf widget > **Add shelf** and try several presets. Duplicate a shelf and confirm the copy is independent. Remove every shelf and use the **Add shelf** button.
- Hover tab: try every effect, especially Pulse, Float and Wiggle (they must stop when the pointer leaves), Spread and Spotlight. Try a 300 ms delay while sweeping across a shelf, a long return duration, Elastic easing, shrink and blur other games, and a dark glow with a shadow distance. Turn off Windows animations: looping effects must not play. Pick an effect, press **Customize this effect** (it must look the same), then change the Custom fields; try nearby games, push, overshoot, sway and spin. Use **Use this hover on every shelf** and check the other shelves. With a large magnification and lift, click Play, Install and Info on an enlarged cover, both inside the shelf and on the part above it; move the pointer up out of the shelf over the cover (the hover must stay) and then off the cover (it must end).
- Most Played: add timeframes (This month, a custom 45 days), give one a heading, show 3 games, rank by sessions, reorder and remove rows. Restart Playnite to confirm everything persists. Save and apply a dashboard profile with shelves.

Tests: AdvancedShelfRules (each new rule, reset and round-trip, play count/name and installation second sorts, Random refused as second sort, shuffles keep every game once, presets, look-only properties, widget defaults and clamping, Most Played legacy rows, calendar/custom timeframes, headings and limits, new rule controls), SettingsLayout (every shelf editor tab at 280 and 520 px with no overflow and no changes on open, tab switching, own cover width and widget width fallback, sorting/grouping controls, last tab reopened, widget shelf placement and spacing, Most Played add/remove rows and fit), FloatingPanels (the shelf popup hosts the editor and the details option is on its Hover tab), ShelfHover (Custom fields, pointer following, nearby games, push, repeat, Customize this effect keeping every built-in effect's look, copying to other shelves; each new effect, extra rotation, shrink others, falloff order, grow-from origins, bounds, legacy defaults and reset) and DashboardPages (pulse/float/wiggle keep moving while hovered and settle after leaving, spread neighbours, perspective, hover delay, blur of other games).

### Second pass: more customization and editors matching the recent ones (awaiting user testing)

Owner request: check step 25.2 again, add as much customization as possible, and make the shelf and Most Played editors follow the way the other editors were changed recently (tabbed pages, the shared editor kit, readable drop-downs, theme text colors).

Findings:

- The shelf editor already used the shared kit, but the Look tab only covered widths, titles and the info card: cover corners (fixed 10 px), the space around games (fixed 7 px), borders, the cover shape (one shared ratio for every shelf; grid cards a fixed 2:2.8), fading uninstalled games and the play/info buttons could not be changed. The shelf name used the theme's large bold text only, group headers could not be hidden, and the number of games was not shown anywhere.
- A click always selected the game in the library and a double-click always played it. A shelf with no match always showed an empty cover.
- Sorting and grouping had nothing for developer, publisher, series, platform, source or genre, and no release decade. The info card had no score, play count, date added, release year, completion status, genres, developers or publishers, and every line carried a label.
- Most Played was a single editor page of timeframe rows: headings, covers, hover (a fixed 5% zoom in a style trigger) and clicks were fixed, and the playtime or sessions behind each rank were not shown.
- Performance: Playnite's ObservableObject reports every write, including unchanged values. Opening a shelf editor writes its number boxes back, so each opening queried the library again for that shelf.
- Stability: Most Played's resize handler could throw (and crash the dispatcher) when a group list or its first game container did not exist yet, or when the widget was not inside a dashboard panel.

Built:

- **Look > Covers**: corner radius for the cover row and for the grid/list/wide styles, space around each game, border width and color, **Use its own cover shape** (width divided by height, cover row and grid), **Fade games that are not installed** with their opacity, and showing or hiding the play and info buttons.
- **Look > Shelf name and group labels**: show the name, **Show the number of games beside it**, **Show group labels**, and **Customize the shelf name text** (size, bold, italic, color) for both the horizontal and the sideways label.
- **Look > Info and badges**: play count, date added, release year, completion status, user, critic and community score, genres, developers and publishers, and **Name each line** (off: "12 h" instead of "Playtime: 12 h").
- **Use this look on every shelf** and **Reset look** at the bottom of the Look tab (the Look tab, clicks and empty-shelf choice; never names, rules or hover).
- **Games > Clicks**: click and double-click actions (select in the library, play or install, nothing). **Games > When no game matches**: an empty cover (as before), a custom message, or hide the shelf (still shown in Edit Mode, back as soon as a game matches).
- **Sorting** by developer, publisher, series, platform, source/library and genre (first name alphabetically), and **grouping** by platform, genre, developer, publisher, series and release decade. New values are appended, so saved shelves keep their numbers.
- **Most Played editor** with **Timeframes**, **Look** and **Hover** tabs in the shelf editor's tab style. Look: show/hide headings, the line under them, alignment, custom heading text; playtime-or-sessions and rank badges on the covers; corner radius, spacing, border, fading, buttons and titles on covers; click and double-click actions; **Reset look**. Hover: the shelf Hover tab (hover-only mode) editing a Most Played hover setting, so Most Played gets every shelf hover effect, the Custom effect, timing, other games, glow and shadow. Its default is Classic growing from the center, the earlier 5% zoom. All Most Played look options are stored in `MostPlayedLook` and travel with dashboard profiles.
- **Most Played follow-up (step 25.19, owner request: the same options as a game shelf):** `MostPlayedLookSettings.Shelf` is a full `ShelveProperties`; the editor adds **Filters**, **Rules**, **Display** and **Popup** tabs and hosts the shelf editor's own pages, and the widget draws the shelf display styles, cover sizes and shapes, info card, achievement progress and details popup. Old covers, clicks and hover are read into it. **Use this look on** / **Use this hover on** copy styles both ways between shelves and Most Played.
- **Welcome guide and page changes (step 25.19, owner request):** the guide's layout step asks how the main shelf looks (`GuideShelfLook`: side by side or banner stack). Page changes: the snapshot of the old page draws a blurred background small (`DrawBackground`), grid and compact covers are read on worker threads (`CoverLoader`), and the page no longer waits for a library that is still being added. The *Dashboard switch* log line now lists where the time went.
- **Ready-made shelves are no longer grouped by accident (step 25.19):** only rows of recently played games keep the date groups (`RuleGrouping`). A grouped cover grid builds every cover, which made the guide's Library page slow to open and to leave, and a grouped banner stack is split. Dashboards made earlier keep their grouping until the guide is run again or **Group by** is changed.
- **Cover grid columns (step 25.19):** `VirtualizingWrapPanel` takes its column width from the shelf options (card width and spacing), never from a card. A card that is still being built has another size, which left a large library with three wide columns and could keep the layout busy without an end.
- **Mouse wheel over a card's info (step 25.19):** it scrolls the shelf unless the info itself can scroll (`ScrollViewerHelper.PassUnusedWheel`).
- **Themes and pie charts (step 25.19):** a theme's chart color is no longer painted on pie and doughnut slices, which made every slice the same color and the legend wrong (`WidgetPalette`).
- **Readable selected rows (step 25.19):** themes such as Harmony draw the selection of a row beside its text, so the readability check did not see it and left light text on yellow. It now does. Dates below 30-day charts are thinned out so that they never overlap, and weekly activity, achievement dates and the random game picker follow the date language of the settings.
- **Launch intro size (step 25.19):** the intro no longer shrinks to Playnite's loading banner for half a second while Playnite starts, and it opens at the window position current Playnite versions save (`Main_V3`).
- **Featured game with light themes (step 25.19):** the readability check now counts the artwork and its shade as what is behind the text, so a light theme (Sakura, Arctic) no longer leaves dark text on dark artwork.
- **Documentation (step 25.19):** new README with screenshots and GIFs (`docs/images`), videos (`docs/videos`) and a gallery (`docs/SHOWCASE.md`), `docs/INSTALL.md` (install, update, migration) and `docs/RELEASE-CHECKLIST.md` (criteria and checklist for 1.0.0). Released as 1.0.0 on 2026-12-24. Known issue: on the Cinema page the artwork can stay on the first game while the text follows the game pointed at.
- **Startup speed (step 25.19, owner report: slow first start):** `profiles.json` is read on a worker thread (`ProfileStore`; 9 MB blocked the start for about 1.3 s), each shelf builds its settings editor when it is first opened instead of at startup, and the diagnostics log names every piece of work that holds the interface for 500 ms or more (`UI work '...'`).
- **Banner stack (step 25.19, owner request):** new `ShelfDisplayStyle.CardStack` for shelves and Most Played (`CardStackPanel`, `StackedGameCard`, `Stack*` options) and the **Continue playing (banner stack)** shelf preset. See `docs/SHELVES.md`.
- **Performance fix**: a shelf remembers its simple selection values and only queries the library when one really changes; lists edited in place always count as a change, and **Clear filters** refreshes the remembered values.
- **Stability fix**: the Most Played resize handler skips lists and containers that do not exist yet and widgets outside a dashboard panel.
- Old configurations load unchanged: every new option defaults to the earlier look and behaviour (10 px cover corners, square cards, 7 px spacing, no border, the shared cover shape, no fading, buttons shown, theme shelf name, group labels shown, empty cover, select on click, play on double-click, labelled info lines; Most Played headings with their line, no badges, the 5% zoom).

- **Follow-up (owner report: "Below artwork" still drew a strip at the bottom of the artwork):** that strip is the game title on the cover, which *Below artwork* keeps (shown when titles on covers are on). Info placement now has *Below artwork, title on the cover* (unchanged default), *Below artwork with the title (nothing on the cover)* and *Over artwork*.
- **Follow-up (owner request: a position for the info over the artwork):** over the artwork, the card can sit at the bottom, middle, top or over the whole artwork, at full width or left/center/right, with a distance from the edges, and optionally only while the game is hovered (also over enlarged artwork).
- **Follow-up (owner report: Show all matching games froze Playnite for a long time):** every game was added one at a time on the UI thread and the cover row built a cover (image, info, buttons) for every game, including the ones off screen. Shelves of 80 games or more are now filled 40 games at a time, yielding to Playnite between batches, with a progress bar and "Loading games... N of M" above the shelf (and "Finding games..." when the query takes longer than 0.4 s). A newer refresh stops an older fill. Large cover rows and compact lists switch to a virtualizing panel (pixel scrolling, no container recycling, so hover state stays with its game) and only build the covers on screen; smaller shelves keep the earlier panel.

- **Follow-up (owner request: as much customization as possible for the achievement progress on shelves):** it was a fixed "Achievements: 12/40 (30%)" line, an optional trophy and the theme's 5 px bar. Look > **Achievement progress** now has the style (text and bar, text only, bar only, ring, ring and text), the text from a template with {unlocked}/{total}/{percent}/{remaining} plus ready-made formats and a separate text when complete, text size/bold/color, the bar's position (below, above, beside the text), height, corner radius and width, the ring's size, thickness and percentage (a check mark when complete), own progress and track colors, a completed color for bar/ring/text/trophy, the trophy only when complete and its size, hiding at 0% or when complete, and a reset. Old shelves keep the earlier line and theme bar; the options are look-only and copied by Use this look on every shelf.
- **Follow-up (owner request: more progress types and effects than a line or a circle):** new types (appended to the style list): segmented bar with partial blocks, dots, thin line with a marker, one block per achievement (grouped above 120), half-circle gauge and five stars, each with the text unless hidden; fill effects (solid, gradient to a second color, stripes, glossy, glow), percentage inside the bar and a track outline; animations (fill in, fade in, pulse when complete, shimmer) with a length. Looping animations stop when the game leaves the screen and every animation follows the shelf's Windows animation preference.
- **Follow-up (owner report: the stars squeezed the achievement text into a column of single letters on a narrow card):** the text shared one docked line with the trophy and the graphic and got only the width left over (9 px beside five stars on a 130 px card). The line now wraps: the text moves to its own row at full width when it does not fit beside them, and rings, gauges and stars shrink to fit cards narrower than they are. ShelfLook checks a 130 px card with stars, gauge and ring at the default and the largest size.
- **Follow-up (owner request: review the rest of the info card and add customization):** the card's lines had a fixed order, one per line, short dates, decimal hours, every name in a list, fixed favorite/installed texts and a flat background. Look > **Info order, layout and formats** adds the order (move lines up/down), one per line / a row with a separator / chips with their color and corners, the space between lines, date formats (short, long, month and year, relative), playtime formats (hours, hours and minutes, minutes, automatic), a limit of names per list ("+N"), own favorite and installed/not-installed texts with a filter, a text shadow and a fading background over the artwork. Defaults keep the earlier card; all options are look-only and copied by Use this look on every shelf.

Testing in Playnite:

- Open a shelf's settings > Look > Covers: change both corner radii, the space around games, a 2 px colored border, an own cover shape of 1 (square) on a cover row and on a grid, and fade not-installed games. Hide the play and info buttons and hover a cover.
- Shelf name and group labels: show the game count, customize the name (size 28, not bold, a color) with the widget's horizontal labels on and off; group by developer and hide the group labels.
- Info and badges: turn on scores, genres and developers, then turn off Name each line.
- Games tab: set click to Play and double-click to Nothing; set an impossible filter and try the empty cover, a message and Hide (enter and leave Edit Mode: the hidden shelf shows only in Edit Mode).
- Sort by developer and by genre; group by platform, series and release decade.
- Press Use this look on every shelf and check another shelf, then Reset look.
- Most Played gear > Widget: on Look show the rank and playtime badges, center the headings, customize them, hide them, change spacing and corners and fade uninstalled games; on Hover choose Lift or Dock and hover the games; change the click actions. Save and apply a dashboard profile and restart Playnite to confirm everything persists.
- Open a shelf's settings on a large library and confirm the shelf no longer refreshes just from opening it.
- Info placement: try all three placements; over the artwork try top/middle/whole artwork, left/right, a distance and hover-only.
- Info card: reorder lines, try a row with " | " and chips, relative dates and hours-and-minutes playtime, a name limit of 2 with many genres, own favorite/installed texts with "only when not installed", a text shadow and the fading background over the artwork (top and bottom positions).
- Achievement progress types and effects: try segments (20, with a gap), dots, the line, blocks on a game with many achievements, the gauge and stars; each fill effect with own colors; percentage inside a 12 px bar; fill-in, pulse (on a completed game) and shimmer on a large shelf, then scroll it away and check CPU drops.
- Achievement progress: try every style, a few text formats and a completed text, own colors with a completed color, the bar above and beside the text with rounded corners and a fixed width, a large ring, the trophy only when complete, and hiding at 0% / when complete.
- Turn on Show all matching games on a large library: the progress bar should fill while Playnite stays responsive, and scrolling the shelf should stay smooth. Hover effects and enlarged artwork should still work on that shelf.

Tests: AdvancedShelfRules (look defaults and clamping, invalid colors, look-only options, copy and reset look, profile round-trip, first-name helper, live sort paths, saved sort/group numbers, release decade, developer grouping, Most Played look defaults, old configs, round-trip, reset and stat text), SettingsLayout (click actions, empty-shelf message enabling, cover sliders, game count and info labels, copy/reset look, the Look tab fitting at 280 and 520 px, hover-only editor not changing the reopened tab, unchanged writes not querying the library, Most Played Timeframes/Look/Hover pages fitting at 260 and 520 px and editing the settings) and the new ShelfLook test, which renders the real shelf and Most Played views (earlier defaults, spacing, corners, border, own cover shape for rows and grids, rounded grid clip, fading, shelf name text and count, hidden buttons, the three info placements, the over-artwork position and hover-only card, a 400-game shelf filled in steps with progress, its order and only visible covers built, the return to the normal panel, empty cover/message/hide and return, Most Played hover engine, headings, rank and playtime badges, spacing, fading and reset).

## Step 25.3 findings: Featured game and Game: widgets (released in 0.25.3)

Review of the Featured game widget and the Game: detail widgets, built from the owner's request for as much customization as possible and for the additions of the earlier sub-steps (tabbed editors, the shared editor kit, the shelf info card's layouts and formats, achievement progress looks, click actions, an empty-state choice, Windows animation preference handling). Details: [Featured game](docs/FEATURED-GAME.md) and [Game detail widgets](docs/GAME-DETAIL-WIDGETS.md).

Findings from the review:

- Both editors were one long column of expanders; the Featured game editor mixed sources, sections, text, artwork and layout in one page.
- Sources were limited to pinned, last played, recently added, random, random favorite, selected and hovered; sorted sources always showed the very first game, nothing changed the game over time, and when no game matched the widget always fell back to a shelf or random game.
- Fields were fixed "Label: value" lines with short dates, every name in a list, raw score numbers and fixed headings; there was no series, age rating, region, playtime, play count or folder field. None of the shelf info card's layouts (row, chips), date/playtime formats or name limits from step 25.2 were available.
- The title was always semi-bold with no alignment, line limit, logo or subtitle; text over bright artwork had no shadow.
- Artwork could only be the cover or background, with opacity and one flat overlay; no position, zoom, blur, rounded corners, trailer, slideshow, movement, transition between games or clicks.
- Links were always theme buttons for every link; actions were only Play/Install, Open in library and Another game, all theme buttons with fixed labels.
- The roadmap's ideas (screenshots, trailers, similar-game suggestions) were missing, and there was no way to keep the page's game widgets in step except setting each one by hand.

Built:

- **Tabbed editors** in the shelf editor's style: Featured game (Game, Content, Text, Artwork, Sections, Scrolling) and Game: widgets (Game, Content, Look, Scrolling; Game: Artwork has Game and Artwork). Each reopens on the last page used. New options live in one shared control (`GameWidgetOptionsView`) so both editors stay alike.
- **Sources**: Most played, Top rated (user/critic/community), Recently updated, Random game never played; **choose among the first N games**; **change the game every N minutes**; **favorites only**; **when no game matches** (shelf/random fallback as before, a message, or nothing). The Game: widgets can now use every source.
- **Synchronized game widgets**: **Use this game source on every game widget** and **Use this text look on every game widget** copy the settings to the Featured game and Game: widgets on the same page.
- **Title**: bold/italic, alignment, line limit, the Extra Metadata Loader **logo** instead of the title (with its largest size) and a **line under the title** (year, platforms, developers, genres, series).
- **Fields**: one per line, a row with a separator or chips; field names on/off and bold; date and playtime formats; most names per list; new fields series, age rating, region, library, last played, playtime, play count, favorite, last updated and installation folder; scores as number, out of 100, out of 10, stars or a bar.
- **Headings**: own text for every section (empty hides it), size, color, bold, italic, capitals and a line under the heading.
- **Activity**: play count, completion status, favorite, installation and date added, plus the shelf's achievement progress looks (style, fill, animation, text template, bar height, ring size, own and completed colors).
- **Description**: the description, the notes, or one when the other is empty.
- **Links**: buttons, text links or chips; website icons; a limit; a name filter that also sets the order.
- **Buttons**: favorite, installation folder, manual, first link and Another game; theme, flat or pill styles with colors and corners; symbols, text size, button size, spacing, alignment, one per row and own labels.
- **Artwork**: background, cover, icon, logo, **trailer** (muted/volume, repeat, short trailer, start delay) or a **slideshow** of the background, cover and description images (the "screenshots" idea, as Playnite has no screenshot field); position, zoom, blur, corner radius, black and white, mirror; overlay fades from any side or a vignette; slow zoom/pan movement; fade/slide/zoom **when the game changes**; click and double-click actions. Movement, changes and slideshow fades follow the Windows animation preference unless turned on anyway (the editor says when Windows animations are off).
- **Game: Similar games** (new widget, and a section of the Featured game widget): covers of the games sharing the most series, developers, genres, publishers, tags, categories, features or platforms, computed on a worker and cached per game; a click shows the game in the page's game widgets, selects it in the library or plays it.
- **Similar games from the stores** (owner request: suggestions from the providers, grouped by provider/platform): **Suggestions from** your library, the store or both. For games from Playnite's Steam library the widget reads Steam's public "More like this" page (the first block of similar games); for GOG games it uses GOG's public recommendations API. Epic and the other stores have no public similar-games list, so their games only get library suggestions (the widget says so). Owned suggestions show as your games (or are left out); the rest show a store label and open the store page. Results are kept for the Playnite session; failures are not kept. **Group the games by** library/store (Steam, Epic, GOG, "Steam store", "GOG store") or platform, with a heading and count per group. Steam titles come from the store link, so some punctuation is missing. Steam has no public API for similar games (its Web API only offers tag recommendations for a signed-in user), so the editor shows a **Where store suggestions come from** box (Steam page, GOG API, no list for Epic and the others, Steam/GOG library games only, internet and session cache), and the widget adds a small line under store suggestions naming the source (option, on by default).
- **Filters for similar games** (owner request: the same filter as the game shelves): include/exclude lists for platforms, genres, categories, tags, features, completion status and sources plus favorites only, in the Similar games options; every list with ticked items must match, exclusions win, (None) = no value. Applied to library games and owned store suggestions.
- **Trailer showed only the still image** (owner report): the owner's Extra Metadata folder has logos for 1,427 games but no trailer files, so every game fell back to the still image with no explanation. Steam games now play their Steam trailer when none is downloaded (Steam's appdetails API lists the trailers; only streaming playlists are given, so the trailer's MP4 file on Steam's servers is streamed; some recent trailers have no MP4). In Edit Mode the widget shows why only the still image is shown (searching, none found, or how to get trailers).
- **Follow-up (owner report: still no trailer for The First Descendant):** the lookup crashed when Steam answered `"data": []` (a game without store data), and newer Steam trailers (The First Descendant's only one) have no MP4 file at all, only DASH segments that WPF cannot play. The empty answer is handled, and for DASH-only trailers StartPage downloads the 720p video segments once (about 17 MB for a 55 s trailer), joins them into a local MP4 in its cache (newest 40 kept, reused after restarts) and plays that file, without sound (Steam keeps the sound in separate segments).
- **Follow-up (owner report: Destiny 2's trailer did not play, the artwork stayed behind the trailer; owner request: a setting for the download, and look at how the FusionZ theme gets trailers):** WPF's MediaPlayer cannot open https addresses (MediaPlayer.Open throws a NullReferenceException, the warnings in the owner's log) but plays http ones, and Steam's video servers answer on http. FusionZ shows trailers through Extra Metadata Loader's video player, which streams Steam trailers on demand and finds the Steam app of manually added games (its cached `<game id>_SteamAppDetails.json`). StartPage now streams over http: the trailer's MP4 at `video.akamai.steamstatic.com/store_trailers/<id>/movie480.mp4` (with sound; most trailers, including Assassin's Creed Shadows), then the older address, then the microtrailer beside the newest trailers' streaming playlist (The First Descendant, Destiny 2). Downloading the full video of the newest trailers is now an option (off by default). New options: high quality Steam trailers, and keeping the artwork visible behind the trailer (off: the artwork hides once the trailer draws, through a new MediaReady event on the media control, and comes back if playback fails). Games that are not from Playnite's Steam library use the Steam app Extra Metadata Loader matched to them, for trailers and store suggestions.
- **Games per group** (owner request: for example 5 per source): with a grouping, each group shows up to N games (0 = no limit); the library search returns more candidates so every group can fill up, store suggestions are no longer cut by Number of games, and the heading shows "5 of 12" when a group has more.
- **Back to the artwork when the trailer ends** (owner request): for trailers that do not repeat, an option (off by default) hides the finished trailer and fades the still artwork back in instead of keeping the last frame.
- **Drop-downs and menus past the window edge** (owner report: in every widget editor and menu, a drop-down or context menu reaching outside the Playnite window could not be clicked there, scroll bar included, and stayed stuck until another field was focused): StartPage's own drop-downs now open above their box when there is more room there and are never taller than the room inside the window, and its context menus are moved back inside the window (`Controls/PopupFit.cs`, registered at startup; only controls inside StartPage views and editors, never Playnite's or other extensions'). Test: PopupFit.
- **Excluding manually added games from similar games** (owner report): games without a source are grouped as "Playnite", but the Sources filter called them "(None)", so there was nothing named Playnite to exclude. The entry is now "Playnite (no source, for example added manually)". (The owner's "LocalExtension" is a source value some games carry, also listed in Duplicate Hider's source priorities.)
- **Artwork type reset after every update** (owner report: Trailer went back to Background): the artwork type was stored through a private property, which Playnite's settings serializer skips, so it was never written to config.json and the old cover/background value came back on every restart. It is now a normal public setting; settings saved before still load their cover/background choice. FeaturedGame checks that no Featured game option is saved through a non-public property.
- **Follow-up (owner request: the filters should be the same as the game shelves'):** the Similar games filters are now laid out like the shelf's Filters page: one expandable section per list (platforms, genres, categories, tags, features, completion status, sources) with Include and Exclude boxes, typing a name and pressing Enter adds it (Ctrl+Delete removes it), ticked items are listed first, and a line under each list shows what is included and excluded.
- **Text shadow** and **space between sections**.
- Old configurations load unchanged: every option is off or neutral, the old cover/background choice maps to the new artwork type, new enum values were appended, invalid colors fall back to their defaults.

Testing in Playnite:

- Open a Featured game widget's settings and visit every page at a narrow and a wide Appearance panel; close and reopen (it returns to the last page).
- Game: try Most played and Top rated with **first 5 games** and press Another game a few times; set **change every 1 minute** and wait; set Favorites only; pin a missing game, then a source with no match and try the message and nothing choices.
- Content: turn on series, age rating, playtime and folder; show scores as stars and as a bar; links as chips with icons and the filter `Steam, Wiki`; add the favorite/folder/manual buttons with pill style, symbols and your own Play label; one button per row; turn on similar games and click a cover in each click mode.
- Text: logo instead of title on a game with Extra Metadata Loader logos, a subtitle, title line limit 1 on a long name, headings in capitals with a line, fields as a row and as chips, relative dates, a name limit of 2, and the text shadow over a bright background.
- Artwork: try every artwork type (trailer with a 3 s delay and sound, slideshow on a game with description images), zoom/blur/corners/black and white/mirror, each overlay style, slow pan and zoom, and each change effect while hovering shelf games. Turn Windows animations off and check movement stops unless the option is on. Set click to Play and double-click to Open in library and try them on the artwork (not on the text or buttons).
- Game: widgets: build a page with Artwork, Title, Activity, Scores, Links, Actions and Similar games; set the source on one and press **Use this game source on every game widget**, set the look and press **Use this text look on every game widget**. Click a similar game: every widget should move to it.
- Save and apply a dashboard profile and restart Playnite to confirm everything persists; open an old configuration to confirm the widgets look as before.

Tests: FeaturedGame (new sources, first-N cycling, favorites only, bounds, look defaults, legacy cover mapping, invalid color fallback, profile round-trip, copy source/look lists, similar games ranking/options/hidden/self, link filter order and limit), GameDetailWidgets (ten widgets), SettingsLayout (every Featured game page and the Game: widget pages fit at 280 and 520 px, tabs per widget, title bold/italic bound, opening changes nothing) and DashboardPages (stars/out of 10 scores, custom upper-case heading, row and chips layouts, unnamed fields, text links, pill button with symbol and own label, favorite button, title style/limit/subtitle, text shadow, section spacing, overlay gradient and blur; Game: Similar games scans the library at most once).

## Step 25.4 findings: Library statistics and charts (released in 0.25.5)

Review of the Library statistics and Library chart widgets, built from the owner's request for as much customization as possible and for an editor that matches the other widgets after steps 25.2 and 25.3 (tabbed pages, the shared editor kit, section headings, readable drop-downs). Details: [Library statistics and charts](docs/LIBRARY-STATISTICS.md).

Findings from the review:

- Both editors were one long column of expanders (Counter grid, Counters, More statistics, Breakdowns, Playtime by period, Library scope, Chart, Colors, Layout and text), unlike the tabbed shelf, Most Played, Featured game and Game: editors; chart settings mixed style, data, labels and size in one expander.
- Playtime always showed as "12.5 h"; the shelf's playtime formats from step 25.2 were not available.
- Period playtime covered only the current day, week, month and year: no previous periods, rolling 7/30 days, days played, games played or streaks, and no way to tell whether this week was more or less than the last.
- There were no goals, so "10 hours this week" or "100 completed games" could not be tracked.
- Charts had four styles and nine breakdowns; categories, tags, features, developers and publishers were only text breakdowns; nothing showed change over time, groups were always largest first and the rest always became Other, labels always showed name, value and percent, and a doughnut had nothing in its center.

Built:

- **Tabbed editors** in the shelf/Featured style, reopening on the last page used. Library statistics: Counters, Periods, Breakdowns, Goals, Layout, Text, Colors. Library chart: the chart list stays on top and the selected chart has Chart, Data, Labels, Text, Colors. Section headings, two-column fields and hints replace the top-level expanders; per-counter Colors, Position and the new Goal stay inside each counter.
- **Playtime format** (Counters page, Data page for charts): hours, hours and minutes, minutes or automatic, as on the shelves. Hours stays the default, so existing widgets look the same.
- **More periods** (Periods page): playtime yesterday, last week, last month, last year, the last 7 and 30 days, games played this week/month, sessions this week/month, days played this month/year, and the current and longest play streak.
- **Compare with the previous period**: off, same point in the previous period (Monday to Wednesday against last Monday to Wednesday) or the whole previous period; shown as difference and percent, difference, percent or the previous value; optional "vs last week", own text size, rise/fall colors (on/off). Shown under today, this week/month/year and the last 7/30 days.
- **Goals**: any counter with a number gets a Goal (hours for playtime, percent for percentages, otherwise games/days/sessions), drawn with the widget's goal progress look (see below).
- **Charts**: line and area styles; breakdowns by category, tag, feature, developer and publisher; **release years**, **games added over time** and **playtime / games played over time** (GameActivity sessions split at period boundaries) by days, weeks, months or years for the last N periods; order largest first, smallest first or by name; keep or drop the Other group; label content (name/value/percent combinations); average, trend and goal lines over vertical bars, lines and areas; the total inside a doughnut with own text; line thickness, smoothing, points and area opacity.
- Old configurations load unchanged: new enum values were appended, every new option is off or neutral, the new period counters start disabled and goals start at 0.
- **Achievement counters** (owner request: counters and periods for achievements): a new **Achievements** page with totals (unlocked, available, remaining, completion, average per game, games with achievements, perfect games, in progress) and unlocks by period (today to last year, last 7/30 days, days with unlocks this month, latest achievement), with comparisons and goals. Read from SuccessStory or Playnite Achievements, following the Library scope.
- **Charts use the new data** (owner request): achievement charts (unlocked over time, progress, completion ranges, by game) and a **Period** for charts (today to last year, last 7/30 days or a custom period), which turns playtime into session time in the period and game counts into games played in it.
- **Custom periods** (owner request: a custom entry for period counters, from a list managed in the settings and from the widget): one list shared by every statistics widget and chart (StartPage settings, kept in profiles), editable (add, edit, delete) from the Periods, Achievements and chart Data pages; counters for a custom period on the Periods and Achievements pages (8 measures, own label, colors, position, goal, comparison with the period before).
- **Final UI pass** (owner request: more user-friendly): chart options appear only where they apply (pie/doughnut, bars/lines/areas, line and area, reference lines by chart style; period and order/groups by breakdown; the custom period picker and period list only for "A custom period"; legend options only for the grouped legend, distance and connectors only for labels beside the chart); the breakdown list is grouped (Library, Metadata, Playtime, Over time, Achievements); Statistic is disabled for achievement charts; label content is disabled without labels; the comparison options are disabled while the comparison is off.
- **Look tab** (owner request: one row of tabs): Layout, Text and Colors are now sub-tabs of **Look** in both editors; the Look tab reopens the sub-tab used last.
- **One progress look for every progress bar** (owner request: the goal bars and all progress bars should have the customization of the shelves' achievement progress): the shelf's progress drawing moved to a shared renderer (`ProgressGraphic`) and a shared editor (`ProgressLookEditor`), with the same option names everywhere. Statistics goals get one goal look (replacing the simpler bar/text options added earlier in this step); the Featured game and Game: widgets gain the shelf options they did not have; Progress, Finish next and Goals cards get a Progress look section (old Bar/Ring/Both, sizes and colors converted; **Show a progress graphic** replaces the old choice); Recent achievements gets a Game-group progress look (the old 2 px bar and its color kept). New style **Ring and bar** (also on shelves). Shelves draw exactly as before.

Testing in Playnite:

- Open a Library statistics widget's Appearance and visit every page at a narrow and a wide panel; close and reopen (it returns to the last page). Do the same for a Library chart.
- Counters: set the playtime format to hours and minutes. Periods: turn on the last 7 days, days played this month and the current streak; set Comparison to "Same point" and check this week against last week; try each change format and turn colors off.
- Custom periods: add a period "Holidays" between two dates and one "Last 2 months"; add a playtime and an achievements counter for them with a goal; delete a period and check its counter says Period deleted; on a chart pick Sources with the period Last 30 days and then a custom period; try Achievements unlocked over time and Achievement progress.
- Achievements: turn on achievements unlocked, perfect games, achievements this week (with the comparison) and the latest achievement; give perfect games a goal; switch the provider in StartPage settings. Check that the main tabs fit on one row and Look opens Layout/Text/Colors as sub-tabs.
- Goals: give Playtime this week a goal of 10 and Completed games a goal of 100; on the Goals page try the ring, segments and gauge styles, a gradient fill with shimmer, own colors, the trophy and a text preset.
- Progress looks elsewhere: on a Progress cards widget open Progress look and try Ring and bar and Stars; turn Show a progress graphic off and on; on Recent achievements change the Game-group progress look; on a Featured game with achievements try the new options (complete text, trophy only when complete). Check that shelves look the same as before.
- Charts: try Line and Area with Playtime over time by weeks (12) and by months, Games added over time by years, Release years, Tags with 10 groups and Other off, smallest first, label content "Value only", the average/trend/goal lines on vertical bars, and the doughnut total.
- Save and apply a dashboard profile and restart Playnite to confirm everything persists; open an old configuration to confirm the widgets look as before.

Tests: AchievementWidgets (old card and Recent graphics converted, the old choice still updates the style, hiding keeps the style, looks in profiles, segmented card, Recent group bar from its look, matching option names on shelves/Featured/ProgressLook), ShelfLook and AdvancedShelfRules (shelves unchanged on the shared renderer), PeriodPlaytime (goal ring with own color, template and trophy; goal look in profiles), Tests: PeriodPlaytime (previous periods, same point in the previous week, rolling 7/30 days, games/sessions/days played, streaks, monthly and weekly buckets, playtime formats, comparison and goal decorations, profile round-trip, old settings with neutral defaults), LibraryChartPlot (line and area series, average/trend/goal values), SettingsLayout (every statistics and chart page fits at 280 and 520 px, only the mode's tabs, reopening on the last page, opening changes nothing) and DashboardPages (doughnut total, average line over bars, games added over time on the real widget).

## Step 25.5 findings: Achievements (released in 0.25.5)

Review of the five achievement widgets (Progress cards, Finish next, Achievement goals, Game achievements list and Recent achievements), built from the owner's request for as much customization as possible and for an editor that matches the other widgets after steps 25.2 to 25.4. Details: [Achievement dashboard](docs/ACHIEVEMENT-DASHBOARD.md).

Findings from the review:

- The achievement editor was still one long column of expanders (Game source, Achievement list, Content and filters, Layout, Text formatting, Colors, Progress look, Goals), unlike the tabbed shelf, Featured game, Game: and Library statistics editors; Recent achievements hid most sections and showed its own options inside the list section.
- Both providers store each achievement's rarity (share of players), hidden flag and points, but StartPage read only names, descriptions, icons and unlock dates: no rarity, no spoiler protection for hidden achievements, no points.
- The Game achievements list could only filter locked/unlocked and sort by provider order, name, recent unlock or state: no rarest first, no timeline (oldest unlock first) and no groups; it showed no progress for the game.
- Cards had four orders, no way to skip games with few achievements, and a click always selected the game.
- Every widget checked the provider every 10 seconds with no option.
- Goals had no notification when reached.

Built:

- **Tabbed editor** for all five widgets, showing only each widget's tabs (Games/Game, Achievements, Content, Progress, Goals/Pinned games, Look with Layout/Text/Colors sub-tabs) and reopening on the last page used per kind of widget. Section headings, two-column fields and hints replace the expanders. Show a progress graphic moved to Content.
- **Rarity and points** (list and Recent): rarity line (tier and percent, percent or tier), points, tier thresholds and colors, colored rarity line and row borders, own text style; a rarity filter (also before the Recent limits).
- **Hidden achievements** (list): keep locked hidden achievements secret.
- **List orders and groups**: rarest first, most common first, oldest unlock first; groups by unlocked/locked, rarity, unlock month or unlock day; an optional game summary with the shared progress look.
- **Cards**: minimum achievements in the game; least progress, most achievements and most remaining first; click action (select, start, nothing).
- **Side positions and vertical bars** (owner request: the bar, rings and stars on the sides of these big widgets, and vertical as its own option): Bar position gains **Left side** and **Right side** on the achievement cards, moving the whole graphic (bar, ring, gauge, stars, trophy, text) beside the game info; a new shared look option **Vertical bar** (all progress looks, shelves included) fills bars from the bottom, along the full card height on the sides and with Bar width as length elsewhere. The progress dropdowns show readable names. A **Side area** section sets the width (0 = automatic), the arrangement (automatic wrap, one row, stacked) and the vertical position; Vertical bar sits at the top of Bar and ring.
- **Spacing for every progress look** (owner request: the gap on the card sides should exist wherever the progress look is used): **Gap to the content** and **Gap between the bar and the text**, shared by shelves, the Featured game and Game: widgets, statistics goals, Recent achievements, the list summary and the achievement cards (where the first replaces the side-only gap). Both add to the existing spacing and start at 0.
- **Graphic and Bar type** (owner request: the bar types with the ring, for every widget, as two dropdowns): the progress Style is split into **Graphic** (text and bar, bar only, text only, ring, ring and text, ring and bar, and the new gauge and bar, stars and bar) and **Bar type** (solid, segmented, dots, thin line, one block per achievement), in the shared look editor and the shelf editor. Old combined styles load as Text and bar + their bar type (saved as numbers, so the old values stay in the enum). Text and bar now also respects Hide the text.
- **Bar and Ring sections with their own looks** (owner request: separate sections revealed by the graphic, the ring with its own gradient, and copying between them): the progress look editor has a Bar section and a Ring, gauge and stars section shown only when the graphic uses them; the ring gets its own colors, track color, fill effect, gradient color and animation (Same look as the bar stays on for existing looks), with Copy the bar look to the ring / Copy the ring look to the bar. The shelf editor now hosts the same shared editor instead of its own copy.
- **Progress look sub-tabs** (owner request: the Progress tab was too long and sections appearing/disappearing were easy to miss): Graphic, Text, Bar, Ring/gauge/stars and Trophy & more pills (the Look sub-tab style); Bar and Ring are greyed out with a tooltip instead of hidden, the Graphic tab says which tabs hold the drawn parts, and the editor reopens on the last sub-tab. Same editor on shelves, Featured game, Game: widgets, statistics goals and achievement widgets.
- **Stars as a bar type** (owner request: a ring with stars): Bar type gains Stars (five, three times the bar height, with the bar's colors, fill effect and animation), so Ring and bar / Gauge and bar can show stars.
- **Instant achievement refresh** (performance): one shared watcher (`Models/AchievementDataWatcher.cs`) on the Playnite Achievements cache (including `achievement_cache.db-wal`: the cache runs in WAL mode, so the old watcher on `achievement_cache.db` alone missed most writes) and SuccessStory's JSON folder; changes are debounced, the StartPage achievement caches are cleared and achievement widgets, shelf game cards and statistics refresh at once. Polling becomes a safety net: widgets default to 60 s, shelf cards poll every 60 s instead of 10 s while the watcher runs. The legacy Recent achievements watcher now also sees WAL writes.
- **Cheaper card refresh** (performance): Progress cards, Finish next and Goals no longer build a string of the whole library on every refresh; an integer hash over only the games with achievement data decides whether to redraw.
- **Overlap with Playnite Achievements widgets** (owner request: avoid duplicating PA): PA already offers Game summaries (Library/Favorites/Finish next, collections), Recent and Achievement grids (with Unlock next by rarity), Timeline, Activity calendar, Statistics, Rarity/Trophy/Provider/Completed pies, Icon mosaic, Scores, Profile and Friend unlocks/leaderboard/games. Decision: StartPage does not add a calendar/heatmap, rarity showcase, trophy or rarity pies, or friend widgets; its achievement widgets stay for what PA cannot do (SuccessStory data, StartPage hover/selection context, percentage goals with notifications, the shared progress look on shelves/Featured/Game: widgets/statistics, mixed playtime + achievement statistics).
- **Applied recommendations** (owner request): Game achievements list shows **progress inside locked achievements** (Playnite Achievements ProgressNum/ProgressDenom, e.g. 37/100; 25,739 such rows in the owner's database) with the progress look and a **Closest to unlocking first** sort; **trophy type** badges (bronze to platinum) in the rarity line; the achievement doc has a **Which widget for what** table pointing to the Playnite Achievements widgets; **Progress cards and Finish next are frozen** (look options only; Game summaries covers them for Playnite Achievements users). The reader falls back step by step on older databases (without trophy/progress, then without rarity).
- **Fixes from testing** (owner report): stars as the bar type were centered in the available width instead of starting where the other bars start (now left-aligned). Recent achievements, Most played and Weekly activity were single-instance, so the widget picker greyed them out once they were on any page (the owner has them on Main); they now allow several instances (Most played gets one view model per instance; its timeframes and look stay shared). A widget that still allows one instance (for example from another extension) explains in its picker tooltip which page it is already on.
- **Trophy icon for games without trophy types** (owner report: the trophy only showed on The First Descendant, not Destiny 2): only 3 of the owner's games have trophy types (Steam has none). Like Playnite Achievements, achievements without one now get the trophy of their rarity (Ultra rare platinum, Rare gold, Uncommon silver, otherwise bronze) with **Trophy icon from rarity** (Levels, on by default); short codes p/g/s/b are read too.
- **Refresh on game close instead of a timer** (owner request: checking every X seconds makes no sense when no game ran): widgets refresh when they appear, when the extension saves (watcher) and, with Check for new achievements when a game closes (on by default), 3 s and 20 s after a game closes (`OnGameStopped` -> `AchievementDataWatcher.NotifyGameStopped`); Also check every N seconds is now off by default; shelf cards stop polling while the watcher runs; statistics refresh on game close too.
- **Columns per row** (owner request): cards and rows of Progress cards, Finish next, Goals and the Game achievements list can be laid out N per row (0 = automatic as before; up to 12; they stretch and Card width is not used; list group headers and the summary keep a full line).
- **Levels: per-rarity and per-trophy settings and badges** (owner report: silver and bronze had the same blue; request: settings and a badge per rarity like Playnite Achievements): coloring used the rarity tier only, so trophies of the same tier matched. New **Color by** (Automatic = trophy type when present, else rarity; Rarity only; Trophy type) and a **Levels** sub-tab with, per level, name, color, badge shape, badge fill (preview) and Show; rarity thresholds moved there; Content gets **Show rarity icon** and **Show trophy icon**, each beside its text toggle (owner report: only the trophy showed; request: one option per icon next to the text options). Badges reuse Playnite Achievements' shapes and metal fills (MIT, THIRD-PARTY-NOTICES.md) in `Controls/AchievementBadges.cs`; level model in `Settings/AchievementLevels.cs`. The earlier tier color properties are kept as pass-throughs (not saved).
- **Achievement data source per widget** (owner request: choose where the data comes from): achievement widgets, Library statistics/charts, shelves, Featured game and Game: widgets get **Achievement data from**: the StartPage setting (default), SuccessStory or Playnite Achievements; kept in profiles.
- **Playnite Achievements fixes** (owner report: Local provider games showed no achievements): the fork's Local provider leaves UserGameProgress.AchievementsUnlocked at 0 for most games while UserAchievements has the unlocks (43 of 64 Local games had unlocks, 3 showed); StartPage now counts the unlocked rows. The cache also holds friends' progress (2,513 rows in the owner's database) which was merged into the user's games (Lost Ark showed a friend's 116 instead of 97); StartPage now reads only the current users (progress, lists, recent feed, legacy Recent achievements).
- **Refresh interval** (5 to 3600 seconds) for every achievement widget.
- **Goal notifications**: once when a pinned goal is reached after being below it; a new target re-arms it.
- Old settings load unchanged (new enum values appended, new options off or neutral); older Playnite Achievements databases without rarity columns fall back to the earlier query.

Testing in Playnite:

- Open the Appearance of each achievement widget and visit every tab at a narrow and a wide panel; close and reopen (it returns to the last page). Check that Progress cards have no Achievements or Goals tab, Recent achievements has no Games tab and no Layout sub-tab, and Look opens Layout/Text/Colors.
- Game achievements list: turn on Show rarity, Show points, Color the rarity by tier and Color row borders by rarity; try each rarity format; sort Rarest first and Oldest unlock first; group by rarity and by unlock month; set the rarity filter to 10%; turn on Keep locked hidden achievements secret with a game that has hidden achievements; turn on the game summary and change the Progress look.
- Recent achievements: turn on Show rarity and set the rarity filter to 10%; check the rarity line under each row and that the group bars still work.
- Progress cards: set Bar position to Left side and Right side with Ring, Ring and bar, Stars, Gauge and Bar only; the whole graphic must move beside the game info. Turn Vertical bar on and off on the sides (full card height) and below/above/beside the text (length = Bar width). Try Vertical bar on a shelf and a Featured game. Check that shelves, Featured game and statistics goals do not offer the side positions and that the dropdowns show readable names. In Side area try a 40 px gap, a 250 px width, One row (trophy, ring, text and bar on one line), Stacked, and the Top/Bottom positions.
- Spacing: set Gap to the content to 20 and Gap between the bar and the text to 8 on a shelf, a Featured game, a statistics goal, Recent achievements and a progress card (below, above, beside and on the sides); check the space appears and that 0 looks as before.
- Graphic and Bar type: on a shelf, a Featured game, a statistics goal, Recent achievements and a progress card try Ring and bar, Gauge and bar and Stars and bar with each bar type (segmented, dots, thin line, blocks); open a look saved earlier with Segmented bar or Dots and check it shows Text and bar + that bar type and looks the same.
- Bar and Ring sections: switch the graphic between Text only, Bar only, Gauge and Stars and bar and check which sections appear; turn off Same look as the bar, give the ring a gradient while the bar stays solid, then use both copy buttons. Check a shelf's achievement progress editor looks like the others.
- Progress look sub-tabs: on a progress card, a shelf and a Featured game, check the five sub-tabs; pick Gauge and check Bar is greyed out with its tooltip, open Ring, gauge, stars, then pick Bar only (it returns to Graphic); close and reopen the editor (it reopens on the last sub-tab).
- Achievement data: check a Local provider game shows its achievements on a shelf, a progress card and the Game achievements list, and that a Steam game you share with friends shows your own count. Set Achievement data from to SuccessStory on one widget and Playnite Achievements on another (with both extensions installed) and check each reads its own source; save and apply a profile.
- Progress inside achievements: on a Game achievements list for a game with counters (for example Crysis-style kill counts), turn on Show progress inside locked achievements, sort Closest to unlocking first, try another Progress look; turn on Show trophy type for a PlayStation game. Check that achievements appear as soon as Playnite Achievements saves (no 60 s wait).
- Levels: on a list with a PlayStation game turn on Color the rarity line and Show a badge; bronze and silver must differ; switch Color by to Rarity only; on Look > Levels rename Rare, recolor Gold, give Common the Star shape with its own color, hide Bronze; check Recent achievements too.
- Progress cards / Finish next: set Minimum achievements to 20, try the new orders, set the click action to Start the game and Nothing (no clicks in Edit Mode).
- Achievement goals: pin a game a little below its target, turn on Notify me when a goal is reached, unlock an achievement (or lower the target below the current progress) and check that one notification appears and selects the game.
- Set Check for new achievements to 60 seconds. Save and apply a dashboard profile and restart Playnite to confirm everything persists; open an old configuration to confirm the widgets look as before.

Tests: AchievementWidgets (old settings with neutral defaults, profile round-trip of every new option, rarity tiers and text, SuccessStory percent/hidden/points with 100% as unknown, Playnite Achievements rarity columns and the fallback for older databases, rarity filter on the Recent feed, rarest/timeline orders, rarity and unlock groups, secret hidden achievements, rarity colors, minimum achievements and new card orders, goal notifications armed and re-armed, each widget's tabs and Look sub-tabs, opening changes nothing), SettingsLayout (every achievement editor page fits at 280 and 520 px) and DashboardPages (achievement text selector and card opacity on the Text and Layout pages).

## Step 25.6 findings: utility widgets (released in 0.25.6)

Review of the Text, Clock, Image, Divider / spacer and Shortcut widgets (the toolbar was reviewed first, below), built from the owner's request for as much customization as possible and for editors that match the tabbed editors of steps 25.2 to 25.5. Details: [Utility widgets](docs/UTILITY-WIDGETS.md).

Findings from the review:

- These five editors were still single columns with expanders (or no sections at all), unlike the tabbed shelf, Featured game, statistics and achievement editors, and did not reopen where they were left.
- Text: no font, letter case, underline, line spacing, padding, opacity, shadow or link; long text could only scroll; no way to show changing values (greeting, date, library counts, countdowns).
- Clock: digital only, local time only, no bold/italic, no font, the date always below the time, no greeting, no date-only mode, AM/PM and leading zeros fixed by Windows.
- Image: one file only; no rounded corners, alignment, flips, blur, caption, or click action other than a website link.
- Divider / spacer: lines only (owner request: images, GIFs and videos); no label for section titles.
- Shortcuts: no launcher grid with fixed columns, no files or protocol links (`steam://`, `ms-settings:`), no game covers, no hover effect, one color for every button, tooltips always on.
- Ideas from the step: a notes checklist (built as a new widget), a launcher grid (built into Shortcuts), a date widget (the clock's date-only mode), a weather widget (not built: it needs an online weather service with an account key and the user's location; the clock and the Text widget's live values cover dates, time zones, greetings and countdowns).

Built:

- **Shared editor tabs** (`Controls/SettingsTabs.cs`): the underlined tabs of the other editors, one page at a time, reopening on the last tab per widget kind; section headings (`SettingsHeading`). Used by all six editors below.
- **Text** (tabs Text, Look, Effects): font (blank = theme), letter case, underline, line height, padding, **shrink long text to fit**, opacity, shadow or glow, optional link, and **live values** (`Models/TextPlaceholders.cs`): `{greeting}`, `{user}`, `{time}`/`{time:HH:mm}`, `{date}`, `{weekday}`, `{month}`, `{year}`, `{games}`, `{installed}`, `{favorites}`, `{played}`, `{hours}`, `{days-until:date}`, `{days-since:date}`; off by default so braces in old notes stay as typed.
- **Clock** (tabs Clock, Text, Layout, Effects): **Analog** and **Analog and digital** styles (`Controls/AnalogClockFace.cs`: face size, hand thickness, tick marks, numbers, second hand, custom colors), **time zone** with a label (world clocks), **date-only** (time off), a **greeting line** with live values, bold/italic per part, font, date above/below/left/right, greeting above/below, spacing, show AM/PM, leading zero, shadow.
- **Image** (tabs Image, Look, Playback, Caption, Click): **folder slideshow** (subfolders, random order, seconds per image, fade, Next image), alignment, corner radius, blur, flips, a **caption** (`{file}`, `{folder}`, `{index}`, `{count}` and the live values) and a **click action** (link, next image, open the file, nothing).
- **Divider / spacer** (tabs Divider, Placement, Image, Label, Connections; owner request): an **image, GIF or video** on the line, behind the divider (also filling a spacer) or **repeated along the line**, with size, opacity, fit, spacing and playback (`Controls/WidgetMediaView.cs`); a **label** on the line (font, size, style, color, case); start/center/end position, gap, and whether the line is cut around them (also when a connection draws the line).
- **Shortcuts** (tabs Shortcuts, Layout, Look): **launcher grid** with fixed columns, **File** and **Link or command** shortcuts, per-shortcut tooltip and button color, game **cover or background** instead of the icon, icon corner radius, **hover effect** (theme, grow, lift, glow), labels on one line, tooltips on/off, button height, label font; readable names in the drop-downs.
- **Notes / checklist** (new widget, tabs Items, Behaviour, Look): tick, add (Enter), rename (double-click) and remove items on the dashboard, saved a moment later; free-notes mode; read-only mode; done items kept, moved to the bottom or hidden; strike-through, done opacity and a "2 of 5 done" counter; the list editable as text in the settings (`[x]` = done) with Uncheck all / Remove done / Remove all.
- **Trailer video controls** (owner request: controls on the trailer that appear on hover and hide after a few seconds, like the big video sites): Artwork option **Show video controls when the mouse moves over the trailer** for the Game: Artwork and Featured game widgets: play/pause, restart, seek bar with the time, mute and volume (`Controls/VideoControls.cs` over `BackgroundMediaArtwork`, which gained pause/seek/mute/volume overrides that last until the file changes); hide delay, top or bottom, size, volume on/off; hidden in Edit Mode; off for existing widgets.
- **Random game picker** (new widget from the review: owner request to check what else the dashboard needs): the Featured game widget can show a random game but cannot filter it or roll again; the new widget rolls through matching games' art and lands on one, with filters (installed, never played, favorites, hours played, hidden), avoid the last ten picks, a new pick per load or a kept pick, cover/background/icon art, Roll again and Play buttons and an art click action. Added to the test starter as a second page, **Step 25.6 new widgets** (Update my pages adds it).
- **Second example media set** (owner request: 5 more GIFs and 5 more images per folder): `examples/media/make_more_examples.py` adds 40 files (line wheel/fish/flame/butterfly/rocket and gamepad/trophy/moon/leaf/coin; rain/snow/fireflies/plasma/clouds backgrounds and mountains/blobs/night city/forest/planet; iris/diamonds/shutters/paint/confetti transitions and loading/vignette/flash/checker/star images; logo pulse/loading dots/ring spinner/letters/equalizer intros and five still intro cards), all 1920x1080 for full-frame media.
- **Launch intro in place** (owner report: the startup came out of place): the launch intro opens in its own window before Playnite's window exists, at the position Playnite saved last time, which can differ from where Playnite opens. It now snaps to Playnite's main window as soon as it is shown (physical pixels, so display scaling cannot shift it); full-screen launch intros still cover the monitor.
- **1080p example media and more intros** (owner request): the logo intro is 1920x1080, `examples/media/intros/` has it plus neon horizon, particle ring and curtain reveal intros, and the example backgrounds and transitions are 1920x1080.
- **Sidebar and top bar coverage** (owner report: neither the transition nor the startup covered Playnite's top bar and sidebar; the background had no top bar option): intros on the whole window were drawn in an overlay layer that the theme keeps inside the content area, and transition media lived inside StartPage. Both now draw in Playnite's root grid (where the shared background lives, `Utils/PlayniteWindowArea.cs`), with **Cover the sidebar** / **Cover the top bar** for whole-window intros and a new **Show it over the whole Playnite window** for transitions. Follow-up (owner report: with a transition effect the media still left the sidebar and top bar visible): Revealed by the effect also covers the window now; since the page cannot uncover media outside StartPage, the effect brings the media in over the window itself, and every effect moves or clips each element by its own size. The background gains **Keep background out of Playnite top bar**, separate from the sidebar option (older settings keep both, as before).
- **New random background on every page switch** (owner report: a random background did not change when switching dashboards): pages sharing the background skipped it on a switch; the new option (off by default, extension Background settings and the page manager) picks another file from the folder or another random game on every switch.
- **Shared toolbar kept on updates** (owner report: after Update my pages the toolbars lost the shared toolbar): applying a dashboard gives widgets new ids, but the shared toolbar id was not changed with them; profile apply now maps it, and Update my pages hands it to the refreshed page's toolbar when the shared one was on that page. New **Follow the main dashboard's toolbar** button in the toolbar's Shared toolbar section reconnects a lost toolbar to the first page's toolbar (and saves).
- **Random file from a folder everywhere** (owner request: every GIF/video setting can take a folder and show a random file on each reload, startup included): shared picker `Utils/MediaFolder.cs` (skips non-media files and avoids the same file twice in a row), used by the startup and page intros and transitions (which already had folders); new for the divider (**Random file from a folder**, kept while the dashboard is open, a new one after a reload) and the Image widget (**One random file each load** for a folder). Backgrounds already picked a random file from a folder.
- **StartPage logo intro** (owner request: a startup with the extension's new logo): bundled 3.2 s video of the house logo with a gold glow and the name (`Resources/Intro`, drawn from `icon.png` by `make_intro.py`), set up with **Use the StartPage logo intro** in the intro settings.
- **Update my pages** (owner request: update the dashboard added from a starter instead of removing and adding it): each starter card has **Update my pages**; pages remember the starter they came from (`DashboardPage.StarterKey`; older ones match by name), are refreshed in place keeping their background, icon, color, navigation, intro and transition, new starter pages are added and retired ones removed (the test starter's trailer page, `RetiredPages`); a backup is saved first. The trailer page was removed from the test starter (owner confirmed the controls work). Toolbar item **Update this page from its starter** (owner request) runs it for the page shown and reports in a notification; pages not from a starter are left alone.
- **Running along the divider** (owner request: a GIF such as a horse running along the whole line): the image on the line can run across or back and forth (turning around), with seconds to cross, a hop, facing left, standing on the line, and an opt-in to stop when Windows animations are off; animations stop while hidden or removed.
- **Test dashboard** (owner request, now a rule for every sub-step): starter **Test: step 25.6 utility widgets** with every utility widget preset, a Notes checklist of the tests below. (Its trailer page was removed once the owner confirmed the video controls.)
- Old configurations load unchanged: every new option is off or neutral, new enum values are appended, and invalid colors are rejected.

Testing in Playnite:

- If you added **Test: step 25.6 utility widgets** before, press its **Update my pages** (or add **Update this page from its starter** to the toolbar and press it on that page): the widgets page refreshes in place (keeping its icon and background) and the old trailer page disappears; a backup profile is saved. Otherwise apply it as a new dashboard and tick its checklist as you go. Its dividers show a spinning GIF, a star PNG and a horse that gallops back and forth along the bottom line; in that divider's Image tab try Runs across, a hop of 10 and a different speed.
- Random folders: give the divider (Image > Use > Random file from a folder) and an Image widget (folder, One random file each load) a folder of a few GIFs; switch pages or restart Playnite and check another file shows. Set the startup intro to Random file from a folder and restart twice.
- Logo intro: in Startup intro press **Use the StartPage logo intro**, restart Playnite and watch the house and name animate in; try it as a page intro too.
- Trailer controls (confirmed by the owner): on a Game: Artwork widget with the Trailer artwork, hover a game that has a trailer, move the mouse over the video: the controls appear, then fade after 2.5 s without movement (and stay while the mouse is on them). Pause, restart, drag the seek bar, mute and change the volume; switch game (the choices reset). Try **Controls at the top**, a larger size and a longer delay; check nothing appears in Edit Mode.

- Open the Appearance of a Text, Clock, Image, Divider, Shortcuts and Notes widget and click through every tab at a narrow and a wide panel; close and reopen (it returns to the last tab).
- Text: turn on live values and type `{greeting}, {user}! {installed} of {games} installed. {days-until:2027-01-01} days left`; try Uppercase, a font, a shadow, line height, and Shrink long text to fit with a long note in a small panel; add a link and click outside Edit Mode.
- Clock: switch Digital / Analog / Analog and digital; change the face size, ticks, numbers, second hand and custom colors; pick another time zone with a label; turn the time off; show a greeting below; put the date left and right; try bold, a font, AM/PM off and a leading zero.
- Image: choose a folder for a slideshow (random order, 3 seconds, fade); turn on a caption with `{file}`; round the corners, flip, blur; set the click action to Next image and click outside Edit Mode.
- Divider: give a horizontal divider a label and a small PNG (centered, at the start, without the gap); try a GIF on the line, a video behind a spacer and a repeated PNG along a vertical line; check a connected divider keeps the gap.
- Shortcuts: switch to Launcher grid with 4 columns; add a File shortcut and a `steam://open/games` link; show game covers with rounded corners; try Grow, Lift and Glow; give one shortcut its own color and tooltip.
- Notes: add items on the dashboard, tick, rename and remove them, restart Playnite and check they are kept; move done items to the bottom, hide them, make it read-only, switch to free notes; edit the list in the settings.
- Save and apply a dashboard profile, and open an older configuration to confirm the widgets look as before.

Tests: UtilityWidgets (new: catalog, legacy load, profile copies, live values, text, clock, divider media/label, image slideshow, shortcuts, notes, and the six tabbed editors fitting 300 px, reopening on the last tab and changing nothing when opened), SettingsLayout, DividerWidget, ShortcutWidget, ImageWidgetMedia and DashboardPages.

### Toolbar window size button and shared toolbar

Added from the owner's requests during the review of the toolbar widget.

- Add **Playnite window size** to a toolbar. Its menu lists 4K, 2K, 1080p and 720p, then custom sizes, then **Add or manage custom sizes...**. Choose each built-in size and confirm Playnite's window takes that pixel size (or the largest that fits the screen, with a notification), stays centered and is restored first when maximized. Try it with display scaling above 100%.
- In **Add or manage custom sizes...**, add a size by typing a name, width and height; add another with **Use current size**; use **Add and apply**, **Apply** and **Remove**. Custom sizes appear in every toolbar's menu and persist after restarting Playnite.
- In a toolbar's settings, use **Use this toolbar on every dashboard**, then open other dashboards: their toolbars show the shared items and layout. Edit the toolbar from another dashboard and confirm the change appears everywhere. Try **Keep this dashboard's own toolbar**, **Make this the shared toolbar** and **Stop sharing** (each dashboard's own toolbar returns unchanged).
- Delete the shared toolbar's panel or page: other dashboards fall back to their own toolbars. Save and apply a dashboard profile and confirm the shared toolbar setting is kept.
- Open **Notifications panel** from the toolbar (the bell opens StartPage's notifications flyout on a dashboard, Playnite's own panel elsewhere): clicking outside it, **Dismiss all**, or dismissing the last notification closes it; clicking inside it or on the bell does not. DashboardPages covers the flyout and NotificationPanel covers Playnite's panel. Confirmed working by the owner.
- Build and the ToolbarSizeAndSharing test passed: built-in sizes, limits, persistence and legacy load; fit math and pixel-accurate resizing of a real window, restore from maximized and shrink to fit; the toolbar button, menu entries, applying and checking the current size; the custom size dialog; shared toolbar resolution (off, source, followers, keep own, missing source, source page) and profile round-trip; the editor host; and the toolbar widget rendering the shared toolbar.

## Step 25.7 findings: backgrounds and media (released in 0.25.7)

Review of page and shared backgrounds, effects, separator lines, GIF/video playback and the background editors. Already done for this step during 25.6/25.8: **New random background on every page switch**, **Keep background out of Playnite top bar**, random file from a folder for intros, transitions, divider and Image widget, and transition/intro media over the whole window.

Findings from the review:

- **Editor layout out of line with the rest of the extension.** The background editor (`BackgroundAppearanceSettingsView`) is still five collapsed expanders, while every widget editor since 25.2 uses the underlined tabs (`SettingsTabs`) with section headings and reopens on the last tab. Colors live in their own expander, away from the option they belong to (tint color far from tint opacity, line colors far from the lines). Some sliders have a number box, others (line thickness, line opacity, video volume) do not.
- **Two different editors for the same background.** Source, file/folder, blur, overlay, noise, refresh interval and random-on-switch are outside the shared editor and written twice: the Background settings tab (localized labels, read-only path, number boxes) and Manage dashboard pages > Page background (other labels such as "Dark overlay opacity", an editable path, bare sliders, no animation duration or game-info opacity). They drift apart with every change.
- **One file or one folder only.** No list of chosen files (playlist), no order (in order / shuffle), no per-item time, no "until the video ends"; a folder cycles only on the refresh interval (minutes) or a page switch.
- **No schedule.** The start page has time rules (`StartupPageRule`) but backgrounds cannot change by time of day or weekday.
- **Running games.** The running-game option swaps the image only; a background video keeps playing (and its sound, if unmuted) while a game runs. No pause/mute/lower-volume while playing.
- **No reverse playback.** Clips can loop, hold the last frame or repeat a part (intros/transitions), but not play backwards at the end (boomerang).
- **Startup intro**: Random file from a folder exists, but there is no way to pick several files and randomize only between them.
- **Still images are static**: no slow pan/zoom (Ken Burns) or mouse parallax.
- **Whole-window transparency**: not possible today. Playnite's main window is not created with `AllowsTransparency` and WPF refuses to change it after the window is shown, so a layered-window approach would need a restart and also fades text. Windows 11 (22H2+) allows a Mica/Acrylic backdrop on an existing window without restart (`DwmSetWindowAttribute` `DWMWA_SYSTEMBACKDROP_TYPE` + transparent composition background + the theme's opaque root brushes cleared); Windows 10 has no supported equivalent. Needs a prototype to check against the default theme.
- **Docs**: ANIMATED-BACKGROUNDS.md still says Image widget media "remains a roadmap task", contradicting its own later section, and does not mention the top bar option or random-on-switch.

Built (owner: apply all of them):

- **One tabbed background editor** (`Views/Settings/BackgroundEditorView`, replaces `BackgroundAppearanceSettingsView` and the duplicated fields): tabs Source, Look, Framing, Motion, Playback and Playnite window, the same in Extension settings > Background and Manage dashboard pages > Page background (where a new file or folder also refreshes and saves the page). Colors sit next to their options, every slider has a number box, it reopens on the last tab, fits a 300 px panel, and **Reset look, framing, motion and playback** keeps the file, folder, playlist, schedule, blur and overlay. Long paths in lists are trimmed with the full path as a tooltip; time rules use two lines.
- **Background playlist** (Source tab): files and folders (`Controls/MediaFileList`: add files, add folder, remove, reorder), in order or shuffled (never twice in a row), seconds per item, and optionally letting GIFs and videos finish first (at most 10 minutes; the player raises `ClipEnded` on every end, also when looping). Pauses while a game runs; works with the refresh timer and page switches.
- **Backwards playback (boomerang)**: background option **Play backwards at the end (boomerang)** (back and forth while looping, otherwise forwards and backwards once and stop on the first frame), the same in the Image widget, and **Play it backwards and forwards (boomerang)** as an end choice for intros and transitions (previews show three passes). GIFs reverse frame by frame without caching frames; videos step backwards with scrubbing (they keep their own position, as MediaPlayer reports 0 right after the end).
- **Random file from a list** for startup and page intros and transition media: your own files, a random existing one each time, never the same twice in a row (`MediaFolder.PickRandomFrom`).
- **By time of day** backgrounds (`Settings/BackgroundScheduleRule`): from, until (past midnight allowed), days and a file or folder; the first matching rule beats the playlist and the file; checked every 30 seconds, not while the running game's background is shown. Shares the day check with the start page rules.
- **While a game is running** (Playback tab): keep playing (default), pause, mute or lower the volume; back when the last game closes (`BackgroundMediaArtwork.SetGameRunning` from the plugin's game events).
- **Motion** tab: slow zoom, slow pan or pan and zoom (seconds, strength), and mouse **parallax** (`Views/BackgroundView.Motion.cs`): render transforms of the image layer only, enlarged so edges never show; stops when hidden, minimized, unloaded or with Windows animations off.
- **Window backdrop** (Extension settings > Background > Whole Playnite window, `Utils/WindowBackdrop`): Windows 11 22H2+ Mica, Acrylic or Mica Alt with theme background opacity and dark mode, live and without restart (also back after Cancel), off in Fullscreen mode, fully restored when Off or when Playnite closes; a status line explains when it is not available. Prototype for the Glass theme (25.13).
- **Keep background out of Playnite top bar fixed** (owner report: the background always showed in the top bar): Playnite's content area starts at the top of the window, under the top bar, so its top edge (0) was used as the limit. The option now uses the top bar's real bottom, measured like the top bar border line (window buttons, Playnite's top panel, caption area). BackgroundAppearance covers a content area that starts under the top bar.
- **Docs**: ANIMATED-BACKGROUNDS.md rewritten for the editor and the new options (and the stale Image widget note removed); STARTUP-ANIMATIONS, TRANSITION-PRESETS and UTILITY-WIDGETS updated.
- **Glass look, groundwork for 25.13** (owner request: add what the Glass theme needs): **Frosted glass** in the shared panel appearance and in Featured/game detail section appearance (`Models/Layout/ViewProperties.cs` `Frosted`/`FrostBlur`, `Controls/GlassFrost.cs`): each visible dashboard background keeps a small blurred snapshot of itself (quarter size, per blur strength, refreshed every 2 s, or ~5 times a second while a GIF plays, the background moves or crossfades, only while frosted panels are shown), and frosted panels paint the part behind them under their fill. Video backgrounds cannot be captured (panels show their fill). The **Glass** preset is now frosted with a light gradient border; other presets turn the frost off. **Manage dashboard pages > Page look**: Glass look on this page / every page (backup profile first) and **Undo the last look change** (exact previous look). No per-widget changes were needed: every widget and section already draws through the shared appearance.
- **Toolbar buttons** (owner request: a way to customize the toolbar buttons): Toolbar settings > **Buttons** (`Controls/ToolbarButtonLook.cs`): Theme (as before), Flat, Filled, Outlined or Pill; button, hover, pressed-in and outline colors, text and icon color, opacity, corner radius, outline width, height, padding, icon size, label under the icon, hover effect (grow, lift, glow), a per-item button color and Reset buttons. Older toolbars load unchanged.
- **Widget colors that adapt to the background, and Material You** (owner request: readable colors in every widget, e.g. black shelf labels on a random background; the Material You theme): extension settings > Background > **Widget colors** (`Controls/AdaptiveColors.cs`, `WidgetPalette`, `PanelAppearanceFrame`): **Readable on any background** picks near-white or near-black text, titles and icons from what is actually behind each widget (background area under the panel fill, read from the frost snapshots; at least 4.5:1), and **Material You** builds a tonal palette (text, accent icons and charts, highlight containers, optional tonal surfaces for plain panels) from the background's most vibrant color or a chosen seed, dark/light/automatic tone; both follow the background when it changes (a 1 s watcher with coarse steps so animated backgrounds do not repaint constantly). Per panel and per Featured/detail section: **Widget colors** follow the dashboard, Theme, Readable or Material You; customized colors still win. New **Material You** quick preset and **Page look > Material You look** (this page / every page, with undo). Dashboard color settings travel in profiles. Every widget is covered through the shared palette, so no widget needed its own change.
- **Theme separators** (owner report: a line stays between the sidebar/top bar and the content when the background covers them): Background > Playnite window > **Hide Playnite's sidebar line** / **Hide Playnite's top bar line**. Both themes in use draw them with `PanelSeparatorBrush` (the sidebar's `BorderContentHolder`, a bottom border along the top panel); only those borders turn transparent, restored when off, hidden or unloaded (keeping the theme resource).
- **One test dashboard** (owner request: delete the other steps' test dashboards, keep one with the Glass look): starter **Test: step 25.7 backgrounds and glass** (key `test-step`, reused by later steps) replaces Test: step 25.6 utility widgets and the first 25.7 starter. A third page shows Material You panels next to a plain shelf, styled Pill toolbar buttons (one with its own color) and a colors checklist. Its pages have their own backgrounds (a playlist with boomerang, pan and zoom and parallax; a time-of-day schedule with slow zoom), hidden theme separators, frosted Glass panels, a boomerang Image widget and checklists. Starters can retire earlier starters (`RetiredKeys`): Update my pages on it also removes pages added from the old test starters.
- **Owner test feedback**: (1) the lines on StartPage with the shared background were StartPage's own Border lines (on in the shared background), and FusionZ draws no top line on StartPage (its top panel lives in the Library view); the line options are now one choice per edge (theme line, hidden, or StartPage's line: turning one on turns the other off) and the hint says to set them in the extension settings when the background is shared. (2) A shelf name in the theme's dark text stayed black over a black background: **With theme colors, keep text readable** (Background > Widget colors, on by default, saved in profiles) switches only unreadable theme text (contrast below 3:1 against what is behind the widget) to readable text, following the background; widgets given their look after loading now also follow color changes. (3) The test dashboard keeps only the Material You page; the confirmed pages are retired. A failed profile apply now shows the error in its status.
- **Shelf hover popup** (owner request: the popup option could not be found; choose the trailer or the banner): Shelf settings > Widget options now has a **Game details popup** section: the on/off switch (renamed from "Show game details"), **Behind the details** (Trailer over the background image, as before, or Background image only, which loads no video), **Background image opacity** and the trailer volume; the per-shelf switch in the Hover tab points to it. Older widgets keep the trailer. Tests: ShelfLook. Lines: turning Hide off now brings back StartPage's own line it had turned off (remembered with the background), and a theme line set in a template is re-read when shown again.
- **Widget colors fixes** (owner reports): (1) choosing Readable crashed Playnite: recoloring an icon whose image cannot be frozen (still loading, animated) threw from the colors timer; such icons are now left as they are, and any recoloring error is logged and stops that widget's recoloring instead of crashing. (2) Material You (and Readable) gave black text on a black overlay inside a widget: text color is now judged against the nearest solid backdrop it sits on inside the widget (info cards, overlay bars, rows), layered on the widget's surface, and switches to light or dark text when unreadable; the theme safeguard does the same. (3) Text that only inherits its color was never recolored (WPF ignores SetCurrentValue there); it now gets a value that is cleared again on restore. Tests: BackgroundPlaylist (overlay text in Readable and Material You, icon that cannot be frozen).
- **Clock layout** (owner request): with **Analog and digital**, Clock > Layout > **Digital time** places the digital time (and its zone label) below (default, as before), above, left or right of the analog clock; the greeting can also go left or right of the clock. Tests: UtilityWidgets.
- **Language of dates and times** (owner report: dates in Portuguese on an English system, because Windows formats dates with the regional format): extension settings > General > **Dates and times** chooses the Windows regional format (default, as before), the Windows display language, Playnite's language or any language, with an example; used by clocks, Text widget values, shelf dates and statistics labels (`Utils/DisplayCulture`), and clocks redraw at once. Unknown codes fall back to the regional format. Tests: UtilityWidgets.
- **Review pass (owner request: bugs and options some widgets lack)**: no StartPage errors in Playnite's logs; full suite run. Fixed: switching a widget from Theme to Readable kept the theme safeguard's color and repainted a custom panel title. Added where widgets differed: a **Font for all this widget's text** in every panel's appearance (Title section; before, only Text, Clock, Notes, Divider label, Shortcut labels and Statistics had a font), **boomerang** and **pause while a game runs** for the Divider's media, and **pause while a game runs** for the Image widget (backgrounds had both). Tests: PanelAppearance, UtilityWidgets, WidgetColors (updated for the readability safeguard).
- Old configurations load unchanged: every new option is off or neutral, new enum values are appended, and the backdrop status is not saved.

Testing in Playnite:

- Add or update **Test: step 25.7 colors, toolbar and lines** (one page: the playlist/motion and schedule pages were confirmed by the owner and are removed by **Update my pages**) and tick its checklist.
- Glass: the panels show the background blurred through them and follow the playlist, the pan/zoom and a GIF; in Edit Mode > Appearance > Background and border turn **Frosted glass** off/on and change **Frost blur**; on a video background they show their fill. Manage dashboard pages > **Page look**: Glass look on every page, then **Undo the last look change**. Try it on your FusionZ pages.
- Widget colors: Extension settings > Background > Widget colors > **Readable on any background** with a random or playlist background; check the shelf names and panel titles stay readable as it changes. Switch to **Material You**: plain panels get tonal surfaces; try a chosen seed color, Dark/Light, surfaces off; in Edit Mode set one panel to Theme and one to Readable; Page look > Material You look and Undo.
- Toolbar buttons: Toolbar settings > Buttons: each style, hover effect, colors, text/icon color, icon size, label under the icon; give an item its own color; Reset buttons.
- Separators: with the background over the sidebar and top bar (shared background), turn **Hide Playnite's sidebar line** and **Hide Playnite's top bar line** on and off; leave StartPage (the lines come back) and return.
- Open Manage dashboard pages > Page background and Extension settings > Background: click through the six tabs at a narrow and a wide window; close and reopen (last tab).
- Playlist: add files and a folder, reorder, try Shuffle and 5 seconds per item; with a long video and **Let GIFs and videos finish** on, check it waits for the end; start a game and check it does not change meanwhile.
- Boomerang: on a GIF background with Loop on and off; on a video (choppier is expected); in the Image widget; as the intro's and a transition's end choice with Preview.
- Time of day: add a rule starting a minute from now with a folder; wait; remove it and check the normal background returns.
- Motion: each movement, strength and seconds; parallax with the mouse; minimize Playnite and switch pages.
- While a game is running: Pause, Mute and Lower the volume with an unmuted video background.
- Window backdrop (Windows 11): Mica, Acrylic, Mica Alt with Theme background opacity 0 to 1 and a lower Shared background opacity; Cancel the settings window; set Off; restart Playnite with it on; open Fullscreen mode.
- Intro and transition **Random file from a list**: add three files, restart Playnite or switch pages several times.
- Save and apply a dashboard profile; open an older configuration and check the backgrounds look as before.

Tests: WidgetColors (new: contrast and Material You palette math, defaults, older settings, presets, profiles, reading the background, readable text and titles following the background and panel fill, own colors winning, Material You surfaces from the seed or a chosen color, tones, surfaces off, Material You look and undo, toolbar button looks, per-button color, reset, round-trip and editor), BackgroundPlaylist (new: settings defaults, limits, notifications, deep copies, round-trip and older settings; time rules; playlist order, shuffle, timing, waiting for clip ends, running games, schedule priority and switching; motion and parallax; pause while a game runs; the six-tab editor fitting 300/620 px, unchanged on open, reopening on the last tab, browse, rules and reset; media file list; intro/transition lists; window backdrop apply/restore), MediaEndRepeat (boomerang GIF end choice, looping and one-shot boomerang, video boomerang), BackgroundAppearance (new editor), StarterProfiles (the new starter) and DashboardPages (gallery counts).

## Step 25.8 findings: GIF or video during page transitions, global and per-page transitions (released in 0.25.8)

Added from the owner's request: the page transitions can play an image, GIF or video too, with or without the existing effects. Step 25.8 stays open for the rest of the intro and transition review.

- Open **Manage dashboard pages > Dashboard transitions > GIF or video during the transition**, turn on **Play an image, GIF or video when switching pages** and choose a file (or a folder for a random file each switch). Switch pages with the toolbar or the menu.
- **Revealed by the effect** (default): try Wipe (the media comes in along the wipe line, then the new page is wiped in over it), Fade (the old page fades into the media, then the media fades into the page), Slide, Slide and fade, Zoom and a custom preset. The new page must not show through while the media plays.
- **Instead of the effect**: the old page fades into the media, it plays, then it fades into the new page. **Over the effect**: the media plays on top while the effect runs (try a transparent GIF or a lower opacity in Framing and playback). With the transition set to **None** the media still plays, directly.
- **Size** (owner request: the GIF looked stretched to Playnite's size): **Fit (whole image)** is now the default; **Fill (crop edges)**, **Stretch** and **Original size (centered)** are the other choices, shown with the main options. Try a small GIF with each one.
- **If the GIF or video ends first** (owner request, also in the startup intro): **Hold the last frame**, **Repeat its first part** or **Repeat its last part**, with **Repeated part (ms)**. Give the launch intro a short clip and a slow Playnite start (or *until the dashboard has loaded*, or a long minimum), and a transition a fixed time longer than its clip: the chosen part keeps playing until the intro or transition ends. Previews (Preview intro, Preview transition in the extension settings and in the page manager) play the whole clip and then the repeated part three times, so the repeat can be checked even with *until the dashboard has loaded*; the status line says what it is showing. This also fixed a freeze: after a clip ended, an intro waiting for its minimum/fixed time or the dashboard (and transition media with a fixed time) busy-waited on the UI thread.
- Length: **Until the video or GIF ends** (bounded by **Longest wait**) or **Fixed time** (also used for still images and looping media). Fade in/out, background color, skip on click, and framing/playback (fit, zoom, position, opacity, speed, loop, mute, volume, flips) apply. **Preview transition** plays it on the current page.
- A page whose own intro is due plays that intro instead of the transition media. Turning Windows animations off (with **Follow Windows animation preference** on) skips the transition media too. Existing configurations load with it off.
- **Global and per-page transitions** (owner request): the extension settings have a new **Transitions** tab with the global transition (effect, duration, direction, GIF/video, custom preset editor and saved presets). Its **Preview transition** plays in a box between two sample pages, with the GIF/video, and **Stop** ends it. In **Manage dashboard pages > Dashboard transitions**, the editor shows the global transition until **Use its own transition when switching to this page** is turned on; the page then starts from a copy of the global one and its transition plays when you switch to it.
- Try **Copy from global**, **Copy to global** (every page without its own picks it up) and **Use on all dashboards** (makes the shown transition global and turns off every page's own; their settings stay for when you turn them back on). Change the global transition in the extension settings and confirm pages without their own follow it. Save and apply a dashboard profile: page transitions travel with their pages, the global one stays.
- Build, DashboardPages (all three placements with every effect, None, GIF end detection, skip, page-intro priority, limits, round-trip, legacy load and cleanup; global vs page transition editing, copy from/to global, use on all dashboards, destination-page transitions on switch, page round-trip and legacy load), SettingsWindow (six tabs, Transitions tab edits the global transition), SettingsLayout (media and transition editors fit 260/520 px and are unchanged on open), TransitionMediaFit (pixel checks for each Size; the preview box plays media, switches pages and stops), MediaEndRepeat (hold vs first/last part on GIFs and video, end reported once, UI responsive during fixed time, intros pass the choice, previews show the clip and three repeats), StartupIntro (intro preview with until-loaded shows the whole clip and three repeats), ImageWidgetMedia, TransitionPresets, StartupIntro, StartupAnimation, SettingsSerialization and profile tests passed.
- **Launch intro window order** (owner report: Playnite stayed on top of other windows): the launch intro window is no longer always on top. It stays above Playnite's own windows only, so another app can be used while Playnite loads, and Playnite no longer steals the focus at the end if you switched away. **Keep it above other apps while Playnite loads** (Startup intro > launch options, off by default) restores the old always-on-top window. Start Playnite, switch to another app during the intro, and confirm that app stays in front; with the option on, the intro stays above everything. LaunchIntroOrder covers the window order and focus rule.

### Step 25.8 review: intros, reveal and transitions (released in 0.25.8)

Review of the roadmap items. Already done in earlier steps: the intro covering the whole window including the top bar (25.6, `PlayniteWindowArea`), images, a random file from a folder or a list for intros and transitions (25.6/25.7), per-page transitions (above). Found and built:

- **Bug: the launch intro popped up over the desktop when Playnite started minimized or closed to the tray** (Playnite's *Start minimized*, or *start with Windows* closed to the tray, `--startclosedtotray`). No launch window opens then (`LaunchIntro.StartsHidden` reads Playnite's config.json and command line); the global intro waits until Playnite's window is first shown and not minimized (`IntroHost.WaitUntilShownAsync`), also for StartPage-area intros. New **When > If Playnite starts minimized or in the tray, play it when Playnite's window first opens** (on by default; off skips it that session).
- **Sound fade-out** (roadmap idea): the intro's video sound faded with nothing, it stopped at once when the intro was removed. **Exit > Fade the sound out during the exit** and transition media **Fade the sound out at the end** (both on by default) lower the volume to silence over the exit or the fade/effect (`BackgroundMediaArtwork.FadeOutSound`; a new file restores the volume).
- **Intro sequences** (roadmap idea): Media **Sequence (every file of a list, in order)**: a logo, then a GIF, then a video..., with a short fade between files; still images stay for **Each still image stays**; Loop restarts the sequence; the end choice applies to the last file. Works for the launch intro, the global intro and page intros (and so travels with profiles). Not offered for transitions.
- **More intro exits**: Blur and fade, Slide up/down/left/right and Wipe (left to right), besides Fade, Zoom in/out, Spotlight, Curtain and Cut.
- **Random transition** (transition presets per page, more freedom): **Random (a different effect each switch)** picks one of the six built-in effects on every switch, never the same twice in a row; usable as the global or a page's own transition.
- **Intro editor in tabs**: it was the last long flat editor; now Media, When, Length, Exit and Framing like the background and widget editors, reopening on the last tab, with the preview below.
- How they combine (checked, unchanged): a due page intro plays instead of the transition media; the dashboard reveal waits behind an intro and starts as it exits, and never runs during a page transition; Windows animations off skips transitions and plays intros without motion.
- **Owner report: slow start, the library shown frozen after the intro, then StartPage still loading.** The StartPage debug log showed the launch intro ending at its 12 s maximum with Playnite still not responding (`playniteReady=False`): Playnite's UI thread was blocked for about 12 s right after StartPage was selected in the sidebar, so the intro revealed a frozen library. Fixed: the launch intro keeps covering Playnite until it responds, beyond its maximum (at most 60 s, click still skips), and when StartPage opens at startup *until the dashboard has loaded* waits for StartPage's dashboard instead of 2 s. Added a **startup timeline** to the debug log (`Utils/StartupTrace`, with Dashboard diagnostics on): each startup step and every stretch over 0.5 s in which Playnite's window did not respond (first 90 s), with the step before and after, to find what blocks it. Next: read that timeline from the owner's start and speed up the blocking part.
- **Slow start, root cause** (from the startup timeline of the owner's restarts: creating StartPage's view blocked Playnite for 10-13 s, then 5-8 s more before the widgets started): the view built the Edit Mode Appearance editor up front although it is hidden, and that editor built all 15 widget settings editors plus the list of installed fonts (the panel font box added in 25.7), about 3 s here and much longer in Playnite with its theme. Now the Appearance editor is created the first time it opens, each widget's settings editor only when its section is shown (a content template), and font boxes read the fonts only when opened (`Controls/FontList`), with the list read in the background after startup. Measured with the test fixture: view creation 2.6-3.0 s -> about 85 ms, Appearance editor 2.1 s -> about 25 ms. The timeline also records when the dashboard's first frame is drawn, to check the remaining time after the view loads.
- **Logo intro pulse** (owner report: the StartPage logo intro felt plain, the pulse was barely visible): its 2 s loop is now a heartbeat (a strong and a soft beat, the logo grows 12%), each beat sends a gold shock ring outwards, the glow flares and eight sparkles circle the logo; the intro part already pulses gently. Same timings (2.2 s + 2 s loop), so **Use the StartPage logo intro** is unchanged. `Resources/Intro/make_intro.py`.
- **More example media** (owner request: heartbeat, lightning and similar GIFs, about five per folder): `examples/media/make_extra_examples.py` adds 5 GIFs to each of line, backgrounds, transitions and intros (ECG pulse, lightning bolt, electric arc, sparkles, pulsing orb; thunderstorm, heartbeat monitor, neon grid, bubbles, light rays; lightning flash, glitch, heartbeat pulse, ripple wave, light sweep; heartbeat logo, lightning logo, neon sign, orbiting dots, glitch title). Listed in `examples/media/README.md`.
- Old configurations load unchanged: the new enum values are appended, sound fades and the window-opens option default to on (they only change what happens at the very end of an intro or when Playnite starts hidden).

Testing in Playnite:

- Add or update **Test: step 25.8 intros and transitions** (Update my pages replaces the step 25.7 page) and tick its checklist.
- Switch between its two pages: the sequence page plays a PNG, a GIF and the logo video in order, then slides up with the sound fading; the other page arrives with a different effect and the pulse GIF each time.
- Extension settings > Startup intro: click through the five tabs; try Sequence with your own files, each new exit with **Preview intro**, and an unmuted video with the sound fade on and off.
- Transitions: **Random** for the global transition; an unmuted transition video with **Fade the sound out at the end**.
- Playnite settings > General > **Start minimized**, restart: no intro pops up; restoring the window plays it. Turn the new When option off and restart again: no intro.

Tests: StartupIntro (sequences in order, missing files, looping and with a GIF; new exits; sound fade; minimized/tray detection; waiting for a shown, restored window; defaults, round-trip and reset; editor tabs, sequence and minimized-start options), TransitionPresets (Random never twice in a row, covers every effect, saved and copied; Sequence kept out of transition media; sound fade default and reset), StarterProfiles, UtilityWidgets and DashboardPages (the 25.8 test dashboard and its two gallery previews). Full suite: 45/45 passed.

## Step 25.9 findings: game launch with Splash Plus (released in 0.25.10)

Checked against the Splash Plus 2.3 source (github.com/Ad1Bb/Splash-Plus): on `OnGameStarting` it opens a borderless,
always-on-top, activated window titled `SplashAddonPlusSplashScreen` (full screen, or in Desktop mode 75%/50% of the screen
or exactly over the Playnite window), and closes it when the game's window appears (after a short delay), after a fixed
time, on `OnGameStopped`, on a cancelled start, on Esc/click/B, or after its maximum wait (60 s). It ignores windows of
Playnite's own process when looking for the game, so StartPage's windows cannot close it early. Its preview (menu and
settings) uses the same window. Found in StartPage:

- **StartPage did nothing until `OnGameStarted`**: the background GIF/video (and its sound), Image and Divider media,
  Featured game trailers and a running intro or page transition kept playing under the splash screen, and the running
  game's background only switched once the game ran. `OnGameStarting` was empty.
- **No cancelled-start handling**: the SDK StartPage builds against (6.1.0) has no `OnGameStartupCancelled`.
- Every widget started games with its own `PlayniteApi.StartGame` call (shelves and Most Played through `GameModel`,
  Featured game twice, Random game, achievement cards, shortcuts), so there was no place for a launch hand-over.
- Window order and focus: no conflict found. Splash Plus is always on top and activates itself; StartPage's launch intro
  is no longer always on top since 25.8 and plays only while Playnite starts; StartPage never activates Playnite's window
  on game events. Playnite's own *After launching a game* option still decides whether its window minimizes.

Built (new **Extension settings > Extensions** page, Integrations group, with one tab per extension; Splash Plus is the
first, and the step 25.10 extensions get their own tabs there; `docs/GAME-LAUNCH.md`):

- **Splash screen recognition** (`GameLaunchCoordinator`): each Playnite window is checked once, by title, when first
  laid out (a `SizeChanged` class handler: WPF does not pass a Window's `Loaded` to class handlers). The titles are
  editable (**Splash screens** tab) for other splash add-ons. Works when the splash appears before or after StartPage's
  `OnGameStarting`, and for Splash Plus' preview. Nothing runs between launches.
- **Use these options**: When a splash screen is shown (default, so nothing changes without Splash Plus), Every time a
  game starts, or Never.
- **During the launch**: StartPage GIFs and videos **Pause** (default), **Mute**, **Lower their volume** or **Keep
  playing**, with a sound fade, coming back **when the splash screen closes** or **when the game closes**
  (`BackgroundMediaArtwork.SetLaunchMedia`, applied on top of each background's *While a game runs*). **End intros, page
  transitions and the dashboard reveal** when a game starts. **Show the running game's background as soon as the game
  starts** (under the splash screen; a cancelled start restores the previous one).
- **Cancelled starts**: detected from the game's `IsLaunching` flag being cleared without `IsRunning` (database update
  events, only while a launch is followed); plus **Stop waiting for a game after** (120 s) for starts that never run.
- **Launch effect** for games started from StartPage (every widget now starts games through
  `GameLaunchCoordinator.StartFromStartPage`): Fade to a color, Blur, Zoom into the dashboard or The game's artwork, over
  the whole window or the StartPage area, with length, color, strength, blur, zoom, a text (`{name}`, `{platform}`,
  `{source}`), the game's cover, **Start the game when the effect has finished** (the splash fades in over it), **Only
  when Splash Plus is installed**, staying until the splash closes or until the game closes, fade out, click to close,
  removed if the game does not start, and **Preview launch effect** on a sample dashboard.
- **After the game**: **Open StartPage when the game closes**, **Go back to the dashboard page the game was started
  from** and **Play the dashboard reveal again**, once Playnite's window is back (Desktop mode).
- **Last launches** on the Splash screens tab (and the StartPage debug log) list what happened in each launch.
- Old configurations load with the defaults; StartPage keeps working without Splash Plus (status line on the page).

Testing in Playnite:

- Install Splash Plus and restart Playnite. Add or update **Test: step 25.9 game launch** (Update my pages replaces the
  step 25.8 pages) and tick its checklist.
- Start games from its shelf and the Random game picker: the GIF stops under the splash screen and plays again after it.
  Try a video background with sound for the fade.
- Extensions > Splash Plus > Launch effect: each effect with **Preview launch effect**, then real launches from a shelf, a Featured game
  Play button and a shortcut; Start the game when the effect has finished on and off.
- Background > Show the running game's background on: it switches under the splash; close a launcher before the game
  starts: the old background comes back.
- Start a game while a page transition or an intro plays: they end at once.
- After the game: start a game from the library with Open StartPage when the game closes; start one from the second page
  with Go back to the dashboard page, then switch pages while it runs.
- Turn Splash Plus off: launches behave as before; then try Every time a game starts.

Tests: GameLaunch (new: settings defaults, older configs, limits, round-trip and reset; launch media volume math; a
stand-in Splash Plus window: media paused and resumed, sound fade, intros stopped, running background, cancelled start,
early updates ignored, resume when the game closes, every-launch and never modes, the splash before the game event,
previews, custom titles; launch effects before the game starts, start at once, until the game closes, only with Splash
Plus, never, click to close; the editor), SettingsWindow (eleven pages, the Extensions page with its Splash Plus tab), StarterProfiles, UtilityWidgets and
DashboardPages (the 25.9 test dashboard and the gallery).

## Step 25.10 findings: compatibility with other extensions (released in 0.25.10)

All nine extensions are installed here; each was checked in its source and its data on disk. What each offers and what
was found:

- **Extra Metadata Loader** 1.87 (darklinkpower): logos and trailers in `ExtraMetadata\games\<game id>` (Logo.png,
  VideoTrailer.mp4, VideoMicrotrailer.mp4); the folder is fixed (its own code uses the same path, there is no setting to
  move it), so StartPage's existing reads stay correct. 1428 of 1503 games here have a logo, none a trailer. Theme
  elements: six video player variants, LogoLoaderControl (two). No conflict.
- **HowLongToBeat** 3.13 (Lacro59): already a StartPage extension (`IStartPageExtension`, widget HltbChartStats in Add
  view). Data per game in `ExtensionsData\e08cd51f-...\HowLongToBeat\<game id>.json` (`Items[0].GameHltbData`:
  MainStory/MainExtra/Completionist/Solo/CoOp/Vs, each Classic/Median/Average/Rushed/Leisure, in seconds; which one is
  shown follows its UseHtltb* settings). No data fetched here yet. Theme elements: PluginButton, PluginProgressBar,
  PluginViewItem.
- **Steam News and Players Viewer** 1.39 (darklinkpower): no stored data (downloads on demand); a Steam News sidebar
  button (already offered by the StartPage toolbar as Sidebar items); elements NewsViewerControl,
  PlayersInGameViewerControl.
- **Screenshot Utilities** 0.9.1 + Steam provider 0.7.0 (HerrKnarz): one JSON per game and provider
  (`ExtensionsData\485d682f-...\<game id>\<provider id>\<provider id>.json`) with screenshot and thumbnail URLs (not
  downloaded files); elements ScreenshotViewerControl, ButtonControl.
- **Steam Store Screenshots Viewer** 1.17 (darklinkpower): `appdetails\<steam id>_appdetails.json` and a thumbnail cache
  keyed by file name (Steam games only); element SteamScreenshotsViewControl.
- **Splash Plus** 2.3: step 25.9.
- **ImageRotater** 1.6.4 (Huddini x Mike Aniki): since 1.6 it draws its rotation into Playnite's own background, cover and
  logo elements and no longer rewrites `Game.BackgroundImage`/`CoverImage` (older writes are restored at startup), so
  StartPage and ImageRotater never change the same image. Its images: `ExtensionsData\72b7d457-...\Images\<game
  id>\backgrounds|covers|logos`. With StartPage's shared background shown outside StartPage, StartPage's background is
  drawn over Playnite's (and so over ImageRotater's) in the library: expected, the option is off by default. Elements
  Background, Cover, Logo.
- **UniPlaySong** 1.9.7 (Huddini): **conflict**: its *Pause on trailer* watches Playnite's MediaElements only; StartPage
  plays video with MediaPlayer, so the music and a StartPage video's sound played together. It exposes
  `Settings.ThemeOverlayActive` (themes set it for their own overlays; it pauses the music). 16 elements (music control,
  now playing, media controllers, visualizers, recent tracks).
- **Playnite Wrapped** 1.2.1 (MatisAgr): a sidebar button and main/game menu items to open Wrapped; elements
  PluginButton, PluginPanel. No stored summary to read (it computes from the library).
- Common to all but Splash Plus: Playnite theme **custom elements**. Any extension's element can be created with
  `Plugin.GetGameViewControl(name)` and given a game through `PluginUserControl.GameContext`, which the SDK StartPage builds
  against supports.

Built (version 0.25.10):

- **Extensions page**: one tab per extension (Splash Plus, Extra Metadata, HowLongToBeat, Steam News, Screenshot
  Utilities, Steam Screenshots, ImageRotater, UniPlaySong, Wrapped) with installed status and version, author and link,
  what StartPage uses from it, notes and its elements (`Utils/ExtensionCatalog.cs`, `Controls/ExtensionInfoView.cs`).
- **Extension element widget** (`ExtensionElement`): hosts any extension's theme element for the hovered or selected
  game (or the last played one), with hover delay, keep last hovered, zoom, fill or centered, the game's name and
  messages for a missing extension, an unknown element or an error. Known extensions and their elements are listed;
  **Other installed extensions** take a typed element name.
- **UniPlaySong**: **Pause its music while a StartPage video with sound plays** (on), **Music comes back after** (600 ms)
  and **A video counts as sound from volume** (0.02) (`Utils/UniPlaySongBridge.cs`, fed by every StartPage video player).
  Only a pause StartPage made is cleared; released when Playnite closes.
- **StartPage widgets on the extensions' data** (owner request: widgets of our own compatible with these extensions, not
  only their theme elements), each following the hovered/selected/last played game with a hover delay, the game's name and
  messages (`Views/ExtensionGameWidgetView.cs`, readers in `Models/ExtensionData.cs`):
  - **HowLongToBeat times**: the six times read from HowLongToBeat's data (its own Classic/Median/... choice or a fixed
    one), your playtime as bars and percentages, rows/compact/tiles, three time formats, labels and colors, click opens
    HowLongToBeat.
  - **Screenshots**: Screenshot Utilities (every provider) and Steam Store Screenshots Viewer (with its cached thumbnails),
    duplicates shown once; slideshow, strip or grid; click opens them large over Playnite (arrows, wheel, Esc).
  - **Trailer**: Extra Metadata Loader's micro or full trailer with StartPage's video controls and a start delay; without
    one, the background, an ImageRotater background, the cover or nothing.
  - **Game logo**: ImageRotater's logos first (optionally rotating), then Extra Metadata Loader's, else the name or cover.
  - **Music now playing**: UniPlaySong's song, game, cover, progress and play/pause/next (its public GetPlaybackService()).
- **Music now playing from other players and online** (owner request; the owner uses foobar2000): sources UniPlaySong,
  **Windows media controls** (WinRT through reflection, no extra files: foobar2000 2.x, MusicBee, Spotify/Apple Music apps,
  Tidal, Deezer, VLC, Media Player, browsers; checked live here with foobar2000 2.24.5: title, artist, cover art and
  previous/next, no song position), **Winamp** (window messages and caption), **Spotify** online (PKCE sign-in through
  127.0.0.1, encrypted for the Windows user, Premium for buttons) and **Last.fm** (read-only). The widget has **Automatic**
  with **When several play, prefer** (answering the owner's question: yes, choose UniPlaySong or an app first), a single
  source, **Only this app**, track art, artist/album, player name and Previous. **Extensions > Music** tab with the accounts
  and **Show what plays now** (`Utils/MusicHub.cs`, `WindowsMediaSessions.cs`, `WinampPlayer.cs`, `OnlineMusic.cs`).
- **Dashboard default for game widgets** (owner request: changing hover/selected in every widget was tedious): General >
  Game widgets (hovered else selected, selected, hovered; keep last hovered; hover delay), a **Dashboard default** source in
  Featured, game detail, achievement and extension widgets (new detail and extension widgets use it) and **Use the dashboard
  default on every game widget** for every page (`Settings/GameFollowSettings.cs`, `Models/GameFollowApply.cs`).
- The step 25.9 page is removed from the test dashboard (owner request).
- **Owner report: the new widgets were not in Edit Mode's add menu**: they were listed among the General widgets; they now have
  their own **Extensions** group (Extension element, HowLongToBeat times, Screenshots, Trailer, Game logo, Music now playing,
  Steam news).
- **Owner report: a widget moved onto another panel kept asking to choose an extension**: a moved panel's view is briefly out of
  the dashboard and its settings binding then falls back to a blank placeholder; the Extension element rebuilt itself from
  it and lost its element. The extension widgets now ignore that placeholder once they have shown real settings (test in
  ExtensionIntegration).
- **Steam news like the Steam News Hub** (owner request with a screenshot): Steam News and Players Viewer shows only the article
  text (its cover picture, the RSS enclosure, is not shown). New **Steam news** widget on the same Steam feed
  (`Models/SteamNews.cs`, `Views/SteamNewsWidgetView.cs`): picture, title, date and summary or the whole article with its
  pictures, Hub/Card/List, previous/next, click to read. Checked live with The First Descendant's feed (10 items, covers).
- **Steam news without images** (owner report): the news element renders HTML with Playnite's HtmlRenderer; reproduced with a
  real Steam news item: the image address (`.../english.png`) answers 404, the working one is in `data-fallback-src`, and the
  renderer's own file loader then throws (`ImageLoadHandler.LoadImageFromFile`). `Utils/HtmlImageLoader.cs` handles the
  renderer's bubbling ImageLoad event on the Extension element host (found by reflection), downloads the address or the
  fallback, caches it and calls back; checked with the same item: the picture shows. Test in ExtensionIntegration.
- **Last.fm needs Pro now** (owner report: an API key is subscription-only): since 1 December 2026 Last.fm gives API keys only
  to Last.fm Pro subscribers. On 26 November it kept scrobbling free for existing keys (track.scrobble,
  track.updateNowPlaying, auth): that is why foo_scrobble keeps working after its browser sign-in (its own old key). Reading
  (user.getRecentTracks) needs Pro for every key, so a browser sign-in in StartPage would not help, and the old keyless
  feeds (ws.audioscrobbler.com/1.0 recenttracks) answer 404 (checked). Using another program's key was rejected. Scraping
  the public profile page was not done (against Last.fm's terms and fragile). Free replacement: **ListenBrainz** (free and open, imports Last.fm history, scrobblers for
  phones, browsers, foobar2000 and MusicBee): `/1/user/<name>/playing-now` and the last listen, an optional user token
  (stored with DPAPI) for its browser check, Cover Art Archive covers (`ListenBrainzClient` in `Utils/OnlineMusic.cs`,
  Extensions > Music > ListenBrainz, source in the widget and Automatic). The Last.fm tab says Pro is needed.
- **Playnite Wrapped widget** (owner request): Wrapped keeps no file, so `Utils/WrappedBridge.cs` calls its public parts by
  reflection (History(), Period.Containing/Previous, WrappedCalculator.Calculate, OpenWrapped(Period?),
  OpenGameWrapped), checked against the installed PlayniteWrapped.dll (Period is a struct; the report has TotalTime,
  PreviousTotalTime, SessionCount, ActiveDays, AverageSession, LongestSession, TopGames). Widget `PlayniteWrapped`
  (`Views/WrappedWidgetView.cs`): this or the last week/month/year, total against the period before, sessions/days/average,
  longest session, top games with covers and bars, click to the game's story or library, Open Wrapped.
- **Steam news header pictures** (owner report, second time): the covers loaded and laid out in tests with the live feed of
  The First Descendant, and the settings saved in Playnite were right, but inside Playnite they did not show. They were
  the only web pictures left to WPF's own download (BitmapImage.UriSource); the article's pictures, which show in Playnite,
  come through `Utils/HtmlImageLoader.cs` (HttpClient, TLS 1.2, a browser User-Agent, decoded and cached). Covers and list
  pictures now use that loader in the background (a picture that fails hides its frame and is logged), and so do the Image
  widget's web pictures.
- **Steam news "whole article" was plain text** (owner report: no pictures, no bold): the log showed the HTML renderer
  failing with "'' is not a valid value for property 'FontFamily'": the widget passes no font and the renderer set it
  anyway. It now keeps the inherited font when none is given (checked with Playnite's own HtmlTextView and SDK in a
  32-bit host). The **Card** picture's height is now a share of the panel (owner request), and it can fill its frame.
- **Music now playing** (owner requests): foobar2000 2.x reports no time to Windows media controls (checked live: no
  position, no length). `Utils/PlaybackTimeline.cs` reads beefweb (`/api/player`: position, duration, state) when the
  component is installed, else counts the time since the song began (stops while paused). Time formats (current/total,
  current, left, both), times beside the bar, centered Card text, a font and per-line styles (`Settings/WidgetTextStyle.cs`).
- **Owner reports, third pass**: (1) a Steam news article drew its text over itself: reproduced in a 32-bit host with
  Playnite's own HtmlTextView: Steam's `bb_table` div tables with stray `<colgroup>/<col>` (and a YouTube iframe with
  `position:absolute`) broke the renderer; `SteamNewsItem.CleanArticle` makes real tables, a YouTube thumbnail link and
  drops iframes, scripts and positioning (checked: no overlap). (2) The Trailer widget played nothing: Extra Metadata Loader
  is set to stream Steam videos on demand (no files); the widget now plays the Steam trailer like the Featured game.
  (3) Music now playing: long text cut, wrapped or scrolled (`Controls/MarqueeHost.cs`), smooth text (Ideal) and drawn icons
  (the theme's Display mode under the panel's effect looked blocky), and the shared progress look; HowLongToBeat and
  Wrapped bars use it too (owner: similar things get the same options everywhere). (4) The Extension element widget offers
  other extensions only when Playnite's list of registered elements (ExtensionFactory.CustomElementList) has some, with
  their element names.
- **foobar2000 time without beefweb** (owner request: use the owner's own component, Remote Mirror, instead of a second
  one): foo_remote_mirror 1.1.0 (`E:\Things\Programas\foobar2000\RemoteMirror`, `component/now_playing.h`) publishes
  foobar2000's state (playing/paused/stopped, position, length, title, artist, album, path, update time) as JSON in the
  read-only shared memory `Local\foo_remote_mirror_nowplaying` (magic RMNP, layout 1, seqlock counter) on playback events
  and every second; StartPage reads it first (`PlaybackTimeline`, Extensions > Music > foobar2000 song time). Built
  against the SDK; tested from StartPage with the same block written by the test, not yet run inside foobar2000.
- **Owner reports, fourth pass**: (1) long titles did not scroll: this PC has Windows animations off and the scrolling stood
  still then; it now scrolls whenever Scroll is chosen (checked in the widget). (2) Red rectangles around valid numbers in
  many editors: WPF's error marker on the Gu.Wpf.NumericInput boxes (the theme's boxes are rounded); not reproduced outside
  Playnite. `Controls/NumberBoxRepair.cs` (class handlers for every number box) clears a stale error when the box shows a
  valid number in its range, puts invalid text back to the value when the box is left, and logs the first error
  ("Number box error: ...") to find the cause. (3) The Remote Mirror time was missing because the PlayniteAchievements
  package had been installed instead of StartPage (Playnite log); the component's block was checked live.
- **Owner reports, fifth pass**: (1) the red marks stayed: the log line showed the cause ("value between 40 and 600",
  text '0'): boxes checked on their placeholder 0 were not checked again when the real value came after the first
  second; `NumberBoxRepair` now re-checks on every text change (test with that exact case). (2) No album for foobar2000:
  it sends Windows media controls no album (checked live); Remote Mirror's album (and artist if missing) fill it.
  (3) Editor review: Music now playing in tabs (Music, Layout, Text, Progress, Buttons), HowLongToBeat with a Progress
  tab, Wrapped in tabs (Period, Content, Text, Progress); `ProgressLookEditor.PlainProgress` hides the text tab, text
  graphics, bar position, bar-to-text gap and trophy options for progress that is not an achievement count
  (AllowComplete false also hides the completed color: songs and Wrapped).
- **Music now playing line order** (owner request): Layout > Order lists title, artist, album, game, player name, progress,
  times and buttons with move up/down and Default (`LineOrder`, older widgets get the default order); the album is its own
  line now (was "artist · album") so it can be moved; times beside the progress go with the progress.
- **Glassnite Desktop theme** (owner reports): (1) its own background (`GdWindowBackground`: gradient, dots, the game's
  picture, dim) sits at the back of the main window over StartPage's shared background, with no theme option to turn it
  off (Window background: Sharp, Satin or Blurred) and Playnite's "background image on the main window" only removes the
  picture. New **Hide the theme's own window background while StartPage's background shows** (Background tab, on;
  `Utils/ThemeWindowBackground.cs`): the known layer is hidden while the shared background shows and given back as it
  was. (2) "Strange windows in the middle of widgets in Edit Mode": the theme's Button style sets MinWidth = ActualHeight,
  so the 8 px vertical split bar became a square glass box as wide as the panel is high; the split bars use their own
  template (`SplitBarButton`). The theme's other general styles only set small minimums StartPage already meets.
  Test: ThemeCompatibility (new).
- **Readable colors painted covers solid everywhere** (owner report: shelves in list mode, achievement widgets, Library
  statistics): the color modes took every image up to 64 px, roughly square, for an icon. They now tint only glyphs:
  drawn (vector) icons, or bitmaps with a transparent background whose visible pixels are close to one color (measured
  once per bitmap on a 32 px copy). Covers, achievement icons and game icons keep their colors anywhere.
- **Library statistics column headers stayed dark with Readable colors** (owner report, Glassnite): the theme's header
  style never sets a background, so the Windows default (an almost white gradient) stayed on the header control although
  its template never draws it. The color modes read it as a light surface and chose dark text. A control's own Background
  is no longer counted; the template's Border or Panel that really draws it is. Test: BackgroundPlaylist (list headers).
- **Pause between pressing a page button and the transition** (owner report): the transition held a still picture of the
  old page until the slowest widget on the new page had opened (achievement widgets: 1.2 s; switches logged 0.75-2 s).
  The effect, GIF or video now starts when the button is pressed and plays while the page loads behind it; the new page
  shows only its background until its widgets are ready, then they fade in. Test: DashboardPages (transition while loading).
- **Delete all backups / Delete profiles not in use** (owner request; Manage profiles > Delete saved profiles): both ask
  first and list what goes. Automatic backups are now marked (`DashboardProfile.IsBackup`); older ones are known by their
  "Before applying ..." / "Before the ... look" names. A profile is in use when a dashboard page was applied from it
  (`DashboardPage.SourceProfileId`, set on apply) or it holds a page with the same name and starter as a current page;
  backups count only through the first rule. Test: DashboardPages (profile cleanup).
- **Screenshots: no buttons to change images** (owner report): the slideshow now has previous/next arrows (Look tab:
  on hover by default, always, or hidden), and the large view has on-screen arrows too. Found on the way: every render
  after the first (another game, a changed setting) failed, because the reused image and counter were still inside the
  previous frames; they are now taken out first. Test: ExtensionWidgets (arrows, re-render).
- **Glassnite and page switches** (owner report: much quicker with other themes): Glassnite's sidebar and top bar are
  painted from a blurred live copy of the window background (`GdWindowBlurSource`, VisualBrush + BlurEffect), and
  several of its controls use drop shadows. Not measured inside Playnite; StartPage already hides the theme background
  and view glass while it is shown.
- **Game launch options set to Never, yet StartPage followed a launch** (owner report, The First Descendant with Splash
  Plus): with Never nothing was applied (Engage checks it), but the launch and its splash screen were still tracked and
  logged. Never now ignores game starts completely, and choosing Never mid-launch ends the followed launch. The media
  pause the owner saw came from the background's "Pause media when Playnite is not active" (the splash took focus).
  Test: GameLaunch (Never).
- **Leaving the settings was very slow** (owner report): config.json was 75 MB, 43 MB of it 34 dashboard profiles
  (automatic "Before applying ..." and "Before the Glass/Material You look" backups, 1.6-2.5 MB each). Opening the
  settings cloned them, leaving parsed and compared ~45 MB twice, and saving wrote them again. They now live in
  `profiles.json` (`Utils/ProfileStore.cs`), written only when the list changes; every settings object shows the one stored
  list (copies and rollbacks cannot lose them); older configs move over on the first start, and the settings keep them
  if the file cannot be written. Test: ProfileStore (new).
- **Main dashboard slow, text blurry** (owner report with a screenshot): the Main page shows the shared video background
  (aurora.mp4) behind 8 panels, each with a drop shadow (blur 28) and glass. The shadow was the panel border's Effect, so
  each widget's whole content was drawn through it: text lost ClearType (soft), and as WPF does not cache effects, every
  video frame re-drew all 8 panels with their shadows. Panels in a layout cell now draw fill, frost and shadow on a plate
  behind their content (`PanelAppearanceFrame` plate: non-clickable, in a BitmapCache at the screen's DPI, following the
  panel's margin, corners, visibility, opacity and hover/idle transforms); the content has no effect. The glass frost does
  no work over a video (video frames are not captured). The theme only adds a frost layer while a dialog is open; its
  text mode is the standard Ideal. Tests: PanelAppearance (plate), BackgroundPlaylist (frost on the plate).
- **Glassnite Desktop slows StartPage down** (owner report): the theme puts a window-sized glass pane (`GdViewGlass`, a
  DropShadowEffect plus a blurred copy of its background and a tint) under every view except the library, so also between
  StartPage's shared background and its widgets. WPF does not cache effect results, so every repaint around it
  (animated backgrounds, trailers, scrolling text, hover effects, transitions) ran the shadow again; StartPage covers the
  pane anyway and its tint dulled the shared background. The theme option now also hides `GdViewGlass` while StartPage is
  open, giving back no value of its own afterwards so the theme's triggers (collapsed in the library) keep working. The
  theme's base text and control styles carry no effects; its list-row blur is library-only. Not measured inside Playnite.
- **Covers turned into shapes with Readable / Material You** (owner report, Wrapped): the widget color modes tint small,
  square-ish images (up to 64 px) as icons in the text color; Wrapped's covers (about 36 x 49) and the music cover were
  taken for icons. New `WidgetPalette.KeepImageColors` on Wrapped, Music now playing and the extension game widgets: their
  images keep their colors, text still follows the mode (test in BackgroundPlaylist). Note: DashboardPages' Recent
  Achievements check failed twice when run in parallel with other tests (passes alone, in the full suite and in later
  parallel runs).
- **Other extensions inside existing widgets** (owner request: ImageRotater in the Image widget like the screenshots): Image
  widget **Pictures of a game** (ImageRotater backgrounds/covers/logos, screenshots, Steam store, Playnite background or
  cover, Extra Metadata logo) as a slideshow of the followed game (`Utils/GameFollower.cs`, dashboard default included in
  Use everywhere), web pictures allowed; Featured game and game detail **ImageRotater background/cover/logo/background
  slideshow** artwork (appended enum values).
- Docs: `docs/EXTENSIONS.md` (with **Where each integration is**). Tests: ExtensionIntegration, ExtensionWidgets,
  MusicSources and GameFollow (new).

Still open in step 25.10 (later passes):

- HowLongToBeat in shelves (badges, sorting/filters) and statistics.
- Screenshots and ImageRotater's images as a dashboard background source.
- Steam players natively (the extension keeps no data; the Extension element shows them today).

Testing in Playnite:

- Add or update **Test: step 25.10 extensions and 25.9 game launch** (Update my pages; the step 25.9 page stays as the
  second page until that step is tested) and tick both checklists.
- Hover games in its shelf: the trailer, HowLongToBeat bar, players, now playing, news and screenshots follow.
- Add a **Playnite Wrapped** widget (Add view > Extensions) and an **Image** widget on **Pictures of a game** >
  ImageRotater backgrounds; set a Featured game's artwork to **ImageRotater background**.
- Extensions > Music > ListenBrainz: your user name, **Test ListenBrainz**, then a Music now playing widget on ListenBrainz.
- Extension settings > Extensions: click through the nine tabs.
- UniPlaySong music with a StartPage video with sound (unmuted background video or a Featured game trailer).

## Step 25.11 findings: Playnite top bar and sidebar (released in 0.25.11)

Checked in the Playnite 10 desktop app (by reflection) and in the templates of the eight installed desktop themes (Default,
FusionZ 2.6.1, Glassnite Desktop, Mythos 2.0, Neon 3.0, Calling Card 1.5.2, Helium (kkcd fork), eMixedNite 2.60; DefaultExtend
only adds resources).

How Playnite builds them:

- **Sidebar**: `Sidebar x:Name="PART_Sidebar"` (class `Playnite.DesktopApp.Controls.Views.Sidebar`, ZIndex 999) docked in
  `MainWindow.xaml` next to `PART_ContentView`, in every theme that has a MainWindow. Its template holds `PART_ElemMainMenu` (the
  logo/main menu button) and `PART_PanelSideBarItems` (the buttons). The buttons come from
  `DesktopAppViewModel.SidebarItems` (`ObservableCollection<SidebarWrapperItem>`); each wrapper has a settable `Visible`,
  `Selected`, `Title` and the extension's `SidebarItem`.
- **Top bar**: `TopPanel` sits inside `Library.xaml` in every theme, so it only exists while the library view is shown.
  **While StartPage is open there is no Playnite top bar**: what remains is the window caption strip (`WindowChrome`
  CaptionHeight 24-25, the title and `PART_ButtonMinimize/Maximize/Close`), drawn over the top of `PART_ContentView`.
  StartPage's Toolbar widget already brings the top bar's buttons into the dashboard (`NativeToolbarCatalog`).
- **Playnite settings** (`PlayniteSettings`, INotifyPropertyChanged, all settable at runtime): `ShowSidebar`,
  `SidebarPosition` (Left/Right/Top/Bottom), `MainMenuButtonSidebarMove`, `ShowPanelSeparators`, the `ShowTopPanel*Item`
  switches, `TopPanelSectionSeparatorWidth`, `PluginTopPanelAlignment`. Themes bind to them, so a change applies at once,
  but Playnite saves them to its own `config.json`: changing them would change the user's Playnite settings, not just
  StartPage, and a crash would leave them changed.

What an extension can do without restarting (and undo exactly):

| Option | Possible | How / limit |
| --- | --- | --- |
| Hide the sidebar while StartPage is open | Yes | Local `Visibility=Collapsed` on `PART_Sidebar`, `ClearValue` to restore (theme value comes back). Not through `ShowSidebar` (persisted). |
| Auto-hide sidebar (show on hover at the edge) | Yes | Collapse plus a thin hot zone mounted with `PlayniteWindowArea.Mount`; slide in as an overlay over the dashboard. Keyboard/controller users need a key to show it. |
| Sidebar width / item size | Partly | Theme sizes are fixed in the templates (44 px Default, 60 px FusionZ); a `LayoutTransform` scale on `PART_Sidebar` works in every theme; exact widths do not. |
| Sidebar background, transparency, color | Yes | Local `Background`/`Opacity` on `PART_Sidebar` and its template border (`BorderContentHolder` in most themes, found by type when renamed). Themes that paint inside other elements need the "theme decides" fallback. |
| Hide individual sidebar buttons | Yes | `SidebarWrapperItem.Visible = false`, restored to the saved value. Checked: `SidebarWrapperItem.Visible`'s setter does nothing and its getter reads the extension's `SidebarItem.Visible`, which only lives in memory. |
| Reorder sidebar buttons | Yes, at runtime | `SidebarItems.Move`; checked: `Sidebar` rebuilds its buttons from the collection on every change (`SidebarItems_CollectionChanged` -> `LoadSidebarItems`). Must be re-applied after Playnite adds items (extensions loading late) and undone on close. |
| Add sidebar buttons | Already | Only through an extension's own `GetSidebarItems` at startup; StartPage can register its pages as extra sidebar entries only with a restart. Not done at runtime. |
| Sidebar position (left/right/top/bottom) | Yes, without the Playnite setting | `SidebarPosition` itself is persisted, so it is not written. Instead the sidebar's own `DockPanel.Dock` is set locally (beats the theme's `{Settings SidebarPosition}` binding), and for Top/Bottom the template parts the themes' triggers change are set too (`PART_PanelSideBarItems` orientation, `PART_ElemMainMenu` and the scroll area's dock, scroll bars), plus room for the window buttons. |
| Hide the caption strip (title, min/max/close) | Partly | The buttons can be hidden or faded; the 25 px drag area is `WindowChrome` and stays. Keep at least Close reachable. |
| Caption strip background / transparency | Yes | It is transparent in all themes; the shared background already reaches under it ("Keep background out of top bar" off). |
| Top bar items (sorting, grouping, view switches) | Not while StartPage is open | The `TopPanel` is not in the tree; its buttons are offered by the Toolbar widget instead. Hiding them in the library is a Playnite setting. |
| Library top bar look | Out of scope | Changing the library view's top bar is a theme's job, not StartPage's. |
| Fullscreen mode | Nothing to do | Fullscreen has no sidebar or top bar; options switch off automatically. |

Rules for anything built: apply only while the StartPage view is the active sidebar view (restore when another view opens),
never write `PlayniteSettings`, restore by `ClearValue`/saved values (so the theme's own values return), re-find parts after a
theme template reapplies, and keep a way back (Esc or a hot zone) when the sidebar is hidden.

Proposed options (Extension settings, new **Playnite sidebar and top bar** group, per page with a shared default):

1. Sidebar: Visible / Auto-hide (hover or key) / Hidden while StartPage is open.
2. Sidebar look: background color and opacity, scale, theme default.
3. Sidebar buttons: show/hide and order per button (list of the current `SidebarItems`), StartPage's own button always shown.
4. Caption buttons: Visible / Show on hover / Faded, with opacity.

Built (version 0.25.11, global options, not in profiles; a per-page sidebar mode is not built yet):

- **Extension settings > Sidebar and top bar** (`PlayniteChromeTab`, Look and feel group): Sidebar Visible / Auto-hide /
  Hidden, Edge that shows it, Hide after, Everywhere; Sidebar look (own background color and opacity, sidebar opacity,
  size); Sidebar buttons (hide, move up/down, Read the buttons again, Playnite's order and show all); Window buttons
  (Visible, show when near, faded with opacity), Hide the window title; a status line with what was found; Reset.
- Icon colors (owner request): sidebar icons (normal, under the mouse, open view) and window buttons (normal, under the
  mouse), as a style on top of the theme's (implicit style in the sidebar's resources, so buttons Playnite builds again get
  it; the window buttons' `{DynamicResource}` style is given back as a resource reference). Icon-font icons only: picture
  icons and the theme logo keep their colors. The library's own top bar is not recolored (it only exists in the library).
- Third pass (owner request: more customization, sub-tabs): the page has three tabs (Sidebar, Sidebar buttons, Top bar).
  Sidebar **Position** (Playnite's setting / Left / Right / Top / Bottom, see the table). Sidebar buttons: alignment
  (start, center, end), logo before/after the buttons, button size, spacing, icon opacity, zoom under the mouse, glow
  (off / under the mouse / always, color, size). Top bar: window buttons on the left, close first, size, spacing, zoom,
  glow; window title color and size. All as one style on top of the theme's (`IconLook` in `PlayniteChrome`).
- Fourth pass (owner requests): **Glass dock** sidebar style (rounded tinted frame on the template's root or inner
  `BorderContentHolder` Border, border, shadow, gap, fit to the buttons, own rounded button template keeping the theme's
  icon and `PART_ProgressStatus`, open-view highlight); **hover animation** of the sidebar buttons with the shelves'
  effects (`ShelfHoverMath.Evaluate` driving a per-button scale/rotate/translate animator, outward from the window edge);
  **Toolbar** items Minimize, Maximize/restore, Close and Exit Playnite (`Utils/PlayniteWindowCommands`, Exit through
  `DesktopAppViewModel.ShutdownCommand`).
- **Theme parts beside the buttons** (owner report: Glassnite Desktop at the bottom showed three rows): every DockPanel
  between `PART_PanelSideBarItems` and the sidebar is walked and its other children are the theme's parts (Glassnite:
  `MenuHost` with the logo, `GdOptionsHost`). On a turned sidebar they are docked into the button row with their fixed
  height (or width) dropped, as the themes' own Top/Bottom triggers do; each part can be placed before or after the
  buttons or hidden (`SidebarParts`, by the part's name). Decorations beside the frame (Glassnite's `GdSidebarPill`) get
  their margins turned to the new side (`Turn`), the inner frame's padding too.
- Owner report (Glassnite Desktop at the bottom: the logo and Options buttons sat under the pill's rounded ends): a turned
  part's fixed row height becomes its width (Glassnite: 66 px around a 40 px button) and its margins are turned too, so
  the end buttons keep their distance from the ends of the row.
- Owner reports: the toolbar window buttons were too big (the icon font fills its whole box: a margin gives them the size
  of the other icons); the glass dock made Glassnite Desktop unusable (its buttons are sized from a theme resource the
  glass template does not keep, so each filled the window: the glass buttons get their own **Button size**, and a check
  turns the glass dock off if the sidebar takes more than half the window). New **Hide the top bar**: title and window
  buttons collapsed, the window's `WindowChrome` replaced by a copy with a thin drag strip (`CaptionHeight`), and the
  dashboard's top clearance (`StartPageView.UpdateDashboardTopInset`, at least 32 px) follows it.
- Owner report (shelves): **Use this look on every shelf** did nothing with a single shelf in the widget (it only reached
  the widget's own shelves, with the count in a tooltip). Look and Hover now copy to a chosen scope (`ShelfCopyScope`:
  this widget, every shelf on this dashboard page, every shelf on every page; `ShelveProperties.CopyTargets` through
  `ShelveInstanceSettings` and the pages' layouts) and say how many shelves next to the button. Test: AdvancedShelfRules.
- Owner requests (shelf editor): the Look and Hover tabs use sub-tabs instead of collapsible sections; the shadow behind the
  info text (with a new color, `InfoShadowColor`) is under **Info text**, the fade (with **How much of it fades**,
  `MetadataGradientLength`, 0.6 as before) under **Info background**.
- Filters and Rules use sub-tabs too (Filters: Platforms, Genres, Categories, Tags, Features, Completion, Sources; Rules:
  Activity, Dates, Score, Patterns, Combine). The 21 pattern fields are picked from a list (`PatternFieldBox`) marking the
  fields in use; the first one in use opens. Tests: ShelfPatterns, SettingsLayout.
- Owner request: the extension settings window opens wide enough for the page list on the left (720 px of page) and
  cannot be made narrower while StartPage's settings are open; the window's own minimum width comes back when they close
  (`LandingPageSettingsView.KeepWindowWideEnough`; not Playnite's main window, a maximized window or a fixed-width host).
  Test: SettingsWindow.
- Owner reports: the launch intro window is now in the taskbar (Playnite's icon and title), so switching away and back
  works without Alt+Tab. Auto-hide made the sidebar fill the window (with the glass dock at the bottom): the negative
  margin that takes it out of the layout gave it more room on every pass, and content that stretches grew it again; its
  size is now measured once in its normal place and held (at most 40 % of the window) while it slides. Test: PlayniteChrome.
- Owner request: the notification badge sits on the bell's top-right corner (red dot, or red count pill with 99+), not
  beside it. Test: DashboardPages.
- Owner report (FusionZ, glass dock at the bottom with auto-hide: it only moved a little down): themes keep space between
  the sidebar's area and the window's edge, so moving it by its own size left it in sight. Hidden, it now goes past the
  window's real edge (measured from where it sits, plus room for the glass dock's shadow). Test: PlayniteChrome.
- Owner request: the logo (Playnite's menu button) can also sit just before or after the buttons, or in their middle like
  a home button. It keeps its place in the theme with no room of its own (negative margin) and its margin puts it beside
  the buttons after each layout pass; for the middle, the first button of the second half gets a gap (`PlaceLogo`).
  Test: PlayniteChrome.
- Owner request: the extension settings window opens again at the size it had when StartPage's settings were last
  closed (also after Cancel and a Playnite restart; maximized too), from `settings-window.json` in StartPage's data folder;
  never narrower than the page list needs or larger than the screen. Test: SettingsWindow.
- Owner request: the sidebar background can **fade** toward the dashboard like the shelves' info background
  (`SidebarFade`, `SidebarFadeLength`; `PlayniteChrome.FadeBrush` on the own color, the theme's background or the glass
  dock's tint, full at the window edge). Test: PlayniteChrome.
- Owner reports (shelves): black flashes, the ready badge outside the cover's rounded corner, and a slow details popup.
  The cover row was rounded with a `VisualBrush` opacity mask; inside the hover effect's `VisualBrush` copy of the cover
  this nested brush could draw a black frame: it is now a `RoundedClip` geometry like the other styles. The installed /
  not installed badges moved inside the cover, so its corner clips them. The details popup closed and reopened (a new
  transparent window, its fade, a new trailer) for every game crossed, and forced a full garbage collection on a quarter
  of the closes: it now stays open between games (`ShelvesViewModel.RequestHideDetails`, 160 ms), follows the hovered game
  (repositioned on a new target), switches its trailer only once the pointer rests (250 ms), and never forces a collection.
- **Keyboard shortcuts > Playnite sidebar** (Ctrl+B): shows/hides an auto-hidden or hidden sidebar, in every view.
- Engine `Utils/PlayniteChrome.cs`: auto-hide = negative margin along the dock side (the content gets the whole width)
  plus a translate animation, hot zone from the window's mouse moves, hide timer that waits for the main menu. Every
  changed value is remembered as the element had it (local value, binding or none) and given back. Buttons: SDK
  `SidebarItem.Visible` and `SidebarItems.Move`, applied in every Desktop view. Settings `Settings/PlayniteChromeSettings.cs`
  (`LandingPageSettings.PlayniteChrome`); plugin hooks `ApplyPlayniteChrome`/`QueuePlayniteChrome` (view opened/closed,
  settings changes, Cancel), `Restore` on shutdown and in Fullscreen mode.
- Docs `docs/SIDEBAR-AND-TOP-BAR.md`. Test `Test-PlayniteChrome` (new); SettingsWindow, StarterProfiles and
  UtilityWidgets updated for the new page and the step 25.11 test dashboard.

Testing in Playnite:

- Add or update **Test: step 25.11 sidebar and top bar** (Update my pages replaces the step 25.10 page) and tick its
  checklist; the options themselves are in Extension settings > Sidebar and top bar.
- Try Auto-hide with the Default theme and FusionZ, Glassnite Desktop and Mythos, and with the sidebar on the right or top.
- Close Playnite with options on and check Playnite settings > Layout did not change.

## Step 25.12 findings: game shelf details popup (released in 0.25.13)

What existed: the popup (`Views/GameDetailsPopup`) showed a fixed list (logo or title, source, features, time played, last
played) over Playnite's dark fill, the faded background image and Extra Metadata Loader's trailer control; step 25.7 added
trailer or background image only, the image opacity and the volume; step 25.11 kept it open between games and delayed the
trailer. Shelves themselves already show much more per game (genres, developers, publishers, scores, completion status,
play count, date added, platforms, achievement progress) and HowLongToBeat times are read for the HowLongToBeat widget.

Built (version 0.25.12):

- **Popup settings** (`Settings/ShelfPopupSettings.cs`, `ShelvesSettings.Popup`): parts and their order (21 parts, saved
  by name as one text, new parts can be appended), logo or title, cover beside or above the details, description lines,
  names per list, labels, formats, achievement bar; width, height (same as the cover / fixed / fit the content),
  placement right, left, above or below, distance, padding; open delay, close delay, open animation, fade between games,
  Windows animation preference, trailer delay; behind the details: trailer over the image, image only, **Glass** (the
  dashboard background blurred under a tint, from the frosted panels' snapshots) or a color; background image or cover,
  image opacity and fade, micro trailer, volume, trailer opacity, repeat; theme or own fill, corners, border, shadow;
  own text sizes and colors, bold labels, text shadow. The step 25.7 options (`PopupMedia`, `PopupImageOpacity`,
  `TrailerVolume`) now forward to it, so older widgets load and look the same.
- **Per-shelf popup**: `ShelveProperties.PopupOverride` (null = the widget's; not a `Hover*` name so CopyHover does not
  share one object between shelves, and it does not re-query the library). Shelf settings > Hover > **This shelf has its
  own game details popup settings** copies the widget's popup and shows the editor (`ShelveViewModel.HasOwnPopup`).
  The hovered shelf's settings reach the popup through `ShelvesViewModel.PopupSettings` / `PopupShelf`.
- **Popup** rewritten: the details are built in code (`Views/GameDetailsPopup.Content.cs`), the look/size/placement in
  `GameDetailsPopup.xaml.cs`, applied just before the window shows (no flash of the previous game). StartPage plays the
  trailer itself with `BackgroundMediaArtwork` (Extra Metadata Loader's files) instead of the extension's video control:
  one player, only once the pointer rests, stopped on close. Achievements (the shelf's source) and HowLongToBeat times are
  read in the background, once per game per minute. Editor `Views/Settings/ShelfPopupEditor` (Content, Size and position,
  Timing, Background, Text, Reset), used by the widget settings and by a shelf's Hover tab.
- **Performance**: images, covers and logos decoded at the size shown and the last 24 kept (`PopupImages`); descriptions
  converted to text once per game; no video load while sweeping; diagnostics log a `Shelf popup details` line with the
  build time; animations off when Windows animations are off (unless the popup says otherwise).
- **Owner feedback, first pass**: (1) the shelf widget settings use tabs (**Shelves**, **Widget**, **Game details popup**)
  instead of the collapsible Shelves section. (2) The popup settings are also in each shelf's own window (the button beside
  its name): a new **Popup** tab with the widget's switch, the shelf's switch, **This shelf has its own popup settings** and
  the editor for whichever settings are in use (moved out of the Hover tab). (3) In the dashboard's Edit Mode the window
  edge no longer slides in the auto-hidden sidebar (Ctrl+B still does; `PlayniteChrome.EditModeActive`). (4) Red marks on
  number boxes: the log showed a saved value outside the box's range (Cover width 0 with 40-600); that mark is the number
  box's own range check, which the earlier repair could not clear. `NumberBoxRepair` now widens a bound box's range to take
  in the saved value (typed numbers outside the range are still refused), re-checks whenever a box gains an error, and
  logs each box with an error once (up to 50) instead of only the first. Tests: SettingsLayout, PlayniteChrome, ExtensionWidgets.
- **Owner feedback, second pass**: (1) no trailer played: the owner's ExtraMetadata folder has no trailer files at all
  (the earlier popup used Extra Metadata Loader's player); the popup now plays the Steam trailer when there is no file
  (`SteamTrailers`, as Featured game: streamed, newest downloaded once as an option, high quality), and closing or a
  setting change stops it. (2) Glass unreadable: blur 12 (was 24) under its own **Glass tint** (0.65). (3) Achievements:
  the shared progress graphic, **Same look as the shelf** by default, or the popup's own `ProgressLook` in the shared
  editor (new Achievements tab). (4) Text: font; size, bold, italic and color for title, labels, values and description;
  title alignment; line and label spacing; text shadow color and opacity. (5) Long content scrolls: Scroll (the popup
  takes the pointer and stays open while it is over it), Scroll by itself (`ContentAutoScroll`) or Cut off. (6) Edit
  Mode's shelf widget gear only keeps the widget-wide options (Layout, Covers); shelves and the popup are edited in each
  shelf's window. Tests: ShelfLook, SettingsLayout, StarterProfiles.
- **Owner request: overlay**: Background > **Overlay behind the text** (off by default), like the shelf's info background:
  over the whole popup or as a card behind the details, color, opacity, fade in from a clear edge (top, bottom, left,
  right) and how much fades, card padding and corners; drawn over the image, trailer or Glass (`OverlayBrush`). Test: ShelfLook.
- **Owner request: frame options**: a **Frame** tab with what widget panels have (the fill and border brushes come from
  `PanelAppearanceFrame`): solid or linear/radial gradient fill, border opacity and a two-color gradient border with its
  angle, shadow color/blur/distance/direction/opacity, a separate glow (`GlowPlate`), lines under the title and between the
  details; the popup leaves room for the shadow and glow. Test: ShelfLook.
- **Owner request: the switch first**: the Popup tab starts with one **Show the game details popup** switch for the shelf
  (`ShelveViewModel.ShowPopup`: the widget's switch and the shelf's together; turning it on while the widget's switch is off
  turns that on and keeps the widget's other shelves off), and the rest of the tab is enabled only when it is on.
  FloatingPanels now checks it (and is in the shelf rule of the test selector). Tests: ShelfLook, SettingsLayout, FloatingPanels.
- Test dashboard: **Test: step 25.12 game details popup** (the step 25.11 page is retired). Tests: ShelfLook (defaults,
  legacy options, parts, limits, reset, round-trip and per-shelf copies, open/close delays, rendered parts in order,
  backgrounds, sizes, placements, animations, text, trailer only after resting and stopped on close, editor);
  StarterProfiles and UtilityWidgets for the new page. Docs: SHELVES.md, SHELF-HOVER-EFFECTS.md.

Testing in Playnite:

- Add or update **Test: step 25.12 game details popup** (Manage dashboard pages > starters, Update my pages) and follow its
  checklist: the top widget's popup (every part, cover on the left, trailer after a moment), its "Own popup" shelf (below,
  image only, open delay, own text), the bottom widget's Glass popup on the left.
- Widget settings > Game details popup: go through the five tabs; each change shows on the next hover.
- An older dashboard: the popup looks as before (right of the game, trailer over the faded image).

## Step 25.13 findings: dashboard themes (released in 0.25.13)

Step 25.13 added one-click themes, launcher-inspired dashboard layouts and a consolidated dashboard settings window.
The High Contrast preset provides solid surfaces and a stationary page transition. Layout tests cover desktop and
high-resolution viewports. Broader Playnite theme and display-scaling checks, screen reader verification and remaining
hard-coded strings are follow-ups. Step 25.14 tracks controller and keyboard navigation.

Is it possible? Yes, within what the dashboard owns:

- Possible: everything StartPage draws. Panel fill/gradient/border/corners/shadow/text, icon and chart colors (25.7
  panel look and widget colors), toolbar button styles (25.7), shelf hover effects, cover corners and names (25.2), the
  game details popup look (25.12), page transitions (25.8), the background tint and the page accent. A theme is a set of
  these values, so the result stays adjustable per widget afterwards.
- Not possible / not done: Playnite's own sidebar, top bar and other views keep the Playnite theme (25.11 options can
  hide or recolor parts of them); fonts are not changed (launcher fonts are not ours to ship); no logos, artwork or
  sounds of the launchers are used, only colors and shapes. Widgets from other extensions get the panel look around them
  but keep their own content colors.

Built (version 0.25.13):

- **Launcher flickering (owner feedback)**: starter layouts use fixed panel and toolbar hit areas and stationary cover glow without duplicating artwork in the shelf overlay. Hovered backgrounds wait 250 ms before updating, and PlayStation and Switch retain the last hovered game in their detail widgets.

- **Dashboard theme menu** (Manage dashboard pages > Dashboard theme, replaces Page look; `Models/DashboardThemes.cs`,
  `ViewModels/DashboardThemesViewModel.cs`): twelve themes as cards with a live preview (Glass, Material You, Color
  palette, High Contrast, Retro Arcade, Steam, Xbox, PlayStation, Epic Games, GOG Galaxy, Nintendo Switch and Big Picture), a
  description, **Apply to this page** / **Apply to every page**, the parts to change (widget panels, toolbar buttons,
  shelves and game popup, page transition, background tint, page accent) and **Reset to the previous look**.
- **Color palette** theme: ready-made palettes (Ocean, Sunset, Forest, Retro, Crimson, Graphite, Sakura, Arctic) or a
  base color and accent, dark or light; text at least 4.5:1 and the accent at least 3:1 on the panels.
- **Material You** theme: colors from the background or a seed color, dark or light (written to the Widget colors
  settings, restored by Reset).
- **Reset**: a backup profile before each theme; every option the theme changed is remembered by page and widget, so
  Reset restores exactly those values (also after a page switch). The Glass/Material You panel looks share it.
- **Page theme**: pages remember the theme last applied (`DashboardPage.ThemeKey`, not saved when empty; older pages
  load without one), shown as "Theme on this page".
- **Owner feedback (first test)**: (1) the theme section was too long: it is now four tabs (Themes, Customize, What
  changes, My themes; `SettingsTabs`, reopens on the last tab) with Apply/Reset always below. (2) Themes can be edited
  (**Customize**: colors, shapes, toolbar, shelves, transition, live preview), saved (**Save as my theme**, Save changes,
  Undo my edits), deleted, exported and imported (`LandingPageSettings.CustomDashboardThemes`, `DashboardThemes.Export/Import`,
  checked values, new keys, unique names; older settings load with none). (3) The mouse wheel stopped over the theme
  cards: the ListBox's own ScrollViewer took the wheel; the theme lists now have no ScrollViewer, so the page manager
  scrolls. (4) The leftover test page **Step 25.10 extensions** in the live dashboard is removed by Update my pages of the
  test starter (or Delete pages).
- **Owner feedback (second test)**: (1) the whole page manager and the profiles had too many sections: the page manager is
  now four tabs (This page: name, layout, background; Pages: order, create, navigation, delete; Motion: transitions,
  page intro, reveal; Theme) and Dashboard profiles three (Starters; My profiles: save, list, apply, import, export;
  Clean up). Sections keep their names; opening a section on a hidden tab shows that tab (`SettingsTabs` listens for
  Expander.Expanded). (2) **Save my current look** (Theme tab): the look made before themes existed is saved as a
  **Saved look** in My themes (`DashboardTheme.Look`: every look value by page and widget key, without panel titles or
  shelf contents, plus the widget color settings and the global and page transitions); applying it to every page puts
  it back exactly; widgets added later get its main colors (taken from the most used panel look); it exports/imports.
- **One window for the dashboard settings** (owner request: an easier way through the settings of every widget and the
  dashboard): Extension settings > Dashboard > **Dashboard settings**: Separate panels (default, as before) or **One
  window** (`DashboardSettingsWindowStyle`, `Views/StartPageView.SettingsCenter.cs`): a list on the left with Pages,
  Profiles and every widget of every page (grouped by page, search box, Extension settings button) beside the usual
  editor, which gets one width so both read as one window. Picking another item keeps page manager changes (like Done)
  and switches to the widget's page; closing the editor or the list closes both. Manage dashboard pages, Dashboard
  profiles and the widget gear open it at their item; **All dashboard settings** (right-click menu, toolbar button
  `dashboard.settings`) opens it in either mode. Tests: SettingsCenter (new).
- **Owner test feedback**: (1) the list and the editor were two floating panels, and the editor could be resized under
  the list: it is now one floating window (list and editor move and resize together); the chosen editor's content is
  moved into it while open and put back when it closes. (2) Number boxes stayed red on valid values (Face size 160, Hand
  thickness 1; the log showed each box checked on the placeholder 0 first): the box keeps that range error on its own
  text binding, which the repair could not reach; the repair now asks the box to check its text again and clears the
  error there (typed numbers outside the range are still refused). Tests: ExtensionWidgets (a valid number with that
  stale error), SettingsCenter.
- **Launcher dashboards** in **Theme > Dashboard layouts > Launcher layouts** (`Models/DashboardStarterTemplates.Launchers.cs`,
  starters with key `launcher-<theme>`): Steam (library + game page), Epic Games (rotating featured + Discover,
  cover grid library), GOG Galaxy (list by library, totals, grid, game summary), Xbox (installed list, hero, Jump back
  in), PlayStation (tile row, hovered game background, details), Switch (square tile row, round buttons) and Big Picture
  (large game actions, recent, installed and favorite games), each with its
  dashboard theme applied to every panel, toolbar, shelf, popup, transition, tint and accent. Add these pages / Use as my
  dashboard (backup profile first); Update this page from its starter works on them. New: the **Game library list**
  widget (`Views/GameLibraryListView.cs`, `Settings/GameLibraryListSettings.cs`, editor `GameLibraryListSettingsView`:
  favorites/recent sections, icons, filter, order, grouping, search, virtualized) and the click action **Show it on the
  dashboard** (`GameClickAction.ShowOnDashboard`, appended; `LandingPageExtension.ShowGameOnDashboard` makes the game the
  dashboard selection so game widgets follow it). Tests: LauncherDashboards (new), DashboardThemes.
- Launcher layout follow-up: Epic and GOG start with a 200-game limit on their cover grids, editable in the shelf's
  Games settings. The grids use non-virtualized wrapping panels, so limiting the initial selection reduces artwork
  and card creation on large libraries. The launcher presets use compact headers, proportional content areas,
  and more space for details and shelves. Layout allocations are checked at compact desktop and 2080p-height
  viewports; the large-library selection test uses 850 games. Previously added pages can be refreshed from their starter.
- Switch layout follow-up: a dark charcoal palette replaces the large white panels. The page has its own subdued
  hovered-game artwork background, transparent content surfaces, an uninterrupted square tile row, a centered
  game title and compact navigation with a centered footer. Refreshing the legacy starter updates its original
  background; custom page backgrounds are preserved. Tests: DashboardThemes, LauncherDashboards.
- **Dashboard layouts** unifies previews and install controls for **Complete dashboards** (Beginner, Expert and Library),
  **Launcher layouts**, and **Individual layouts** (including Retro Arcade). Dashboard profiles links to the gallery.
  The step 25.13 test layout was removed from the gallery.
- Tests: DashboardThemes, LauncherDashboards, StarterProfiles and UtilityWidgets. See [Dashboard themes](docs/DASHBOARD-THEMES.md).

## Step 25.14 findings: controller and keyboard navigation (released in 0.25.16)

- Use the existing Desktop sidebar view as the input scope. Keyboard and controller actions should share WPF focus and the existing previous/next page and widget commands. Give game items a visible focus indicator, keep focused items in view, and restore focus after the destination page initializes using page, widget instance and game IDs.
- Preserve native keyboard behavior in text fields, lists, menus and dialogs. Handle dashboard actions only while StartPage owns the interaction, and suspend them during editing, transitions and game launch.
- Use Playnite's [Desktop controller events](https://api.playnite.link/docs/tutorials/extensions/events.html), which users enable in Playnite's Desktop input settings. Desktop button events require SDK 6.15 or newer. Verify directional stick and trigger delivery on hardware before deciding whether SDK 6.17 analog state access is needed. The 0.25.13 release used SDK 6.1. The 0.25.14 build now requires SDK 6.15.
- Start by exercising a shelf and a second page with the keyboard and a physical controller, including scrolling, context/details, focus restoration and switching away from StartPage. Native Fullscreen hosts a different view, so adding a StartPage surface there would need its own integration.


First implementation (version 0.25.14): Desktop keyboard and controller share WPF focus for shelves, Most Played and the game library list. The test starter has two Glass pages with a cover shelf, list, grid and checklist. Enable Desktop controller support in Playnite's Input settings.

- A hidden dock or sidebar is excluded from keyboard focus until it is revealed.
- Navigation focus uses the configured shelf hover effect on the focused cover. Moving the mouse hands hover back to the pointer.
- Extension settings > Keymaps has Keyboard and Controller tabs. On Controller, select an action and press a controller button to bind it, or use the individual input dropdowns. The owner confirmed the navigation and keymap behaved as intended.

## Step 25.15 findings: Fullscreen-style Desktop launcher (released in 0.25.16)

The installed Fullscreen themes (Default, Aniki ReMake, PS5 Experience and Solaris) were compared with StartPage. Doc: [Fullscreen comparison and setup guide](docs/FULLSCREEN-COMPARISON.md).

- **Per-page launcher options** (Manage dashboard pages > This page > Fullscreen-style launcher): hide the window title and buttons, auto-hide Playnite's sidebar, remove the outer padding, fixed page tabs, keyboard and controller hints, and centered focused games. Leaving the page restores the usual window.
- **Page tabs** widget with its own button styles, icons and a label or color per page. Dashboard themes style it together with the toolbar buttons.
- **Game filters** widget: dropdowns, search and a game count (1-500) that apply to the shelves, lists, rankings and other game widgets of the page. Playnite's own library filters are left alone.
- **Fullscreen game browser**, **Game carousel** and **Game spotlight** widgets, and four **Home** launcher layouts built from them. The PlayStation-style layout uses the new page options.
- **Fullscreen layers** (Add widget > General): one widget in the background and any widgets on top. Owner report: the first version was in the wrong group, added widgets by itself and showed no layers, size or settings. It now starts empty, outlines the area with its size, edits the background or the widgets on top, and has settings for shade, blur, corners, space and showing on hover, plus ready arrangements. An existing widget can become a background, and a browser can be split into layers.
- **Layers** under Individual layouts is an example with every layer option.
- **Pages to use** on the layout cards previews, adds or updates one page of a layout. The step 25.14 test dashboard was removed from the gallery.
- Fixes: undo no longer slows down on large pages, and game detail widgets no longer keep default colors and sizes when their settings load after the first drawing.
- Tests: LauncherDashboards, StarterProfiles, PlayniteChrome, DashboardPages, UtilityWidgets. Live theme compatibility, controller hardware and monitor scaling still need testing in Playnite.

## Step 25.16 findings: welcome guide and reset (released in 0.25.16)

Added from the owner's request. The owner tested the points below in Playnite and confirmed that they work as wanted. Doc: [Welcome guide and reset](docs/WELCOME-GUIDE.md).

- [x] A guide opens on the first start and after a reset. It asks about topics, use, pages, background and look, generates two or three dashboards from the answers and lists the best-fitting ready-made layouts.
- [x] Reset StartPage (dashboard menu, guide, Updates and tools) returns every setting to its default, copies the settings files first, keeps saved items unless asked otherwise, and starts the guide again.
- [x] Owner request: the guide asks which installed extensions to use (Extra Metadata Loader, screenshots, HowLongToBeat, Steam news, GameActivity, Playnite Wrapped, UniPlaySong, and any extension with StartPage widgets) and builds them into the generated dashboards.
- [x] Owner request: the guide asks where Playnite's sidebar goes (the default place or another), its look, when it shows and extras. It can be changed alone and put back from the last page.
- [x] Owner request: the guide also fills in extension settings: the shared background (with a picture choice, including an own file), animations, the game widgets follow, startup, notifications and the background in other views. They start from the current values, can be changed without touching the dashboard, and can be put back.
- [x] Owner request: **Run the welcome guide** is at the top of every extension settings page and in Playnite's Extensions menu; it closes the settings by itself.
- [x] Owner request: the guide has a page for the startup intro (the StartPage logo or an own file), how the dashboard appears and how pages change (the built-in effects, Gentle slide, saved transitions or an own GIF or video). Each choice plays in a small sample dashboard. **Animate anyway** is offered when Windows has its animation effects off.
- [x] Owner report: with the Harmony theme the sidebar stayed on the left whatever position was chosen, and the glass dock turned itself off. Harmony and Mythos float the sidebar over the page instead of docking it beside the page; its alignment, size and the page's margin are now moved too. Test: PlayniteChrome.
- [x] Owner report: the generated **Game details** page showed the music widget and looked like **Library**. **Library** now is filters with every game; **Game details** has a game list and the picked game's title, artwork, description, details and buttons, plus the chosen extensions' widgets for that game. Now playing moved to a strip on **Home**. Pages made earlier stay as they were; use a new layout from the guide.
- [x] Owner request: the guide offers the example clips: ten for the page change (its own question, also for an own GIF or video) and five intros. They are packed with the extension.
- [x] Owner request: extension settings > **Sidebar and top bar** shows a live preview of Playnite's window and a close-up of the sidebar's buttons while you edit.
- [x] Found while testing the preview: moving a sidebar set to Auto-hide or Hidden could push it out of the window or give it a wrong height. Test: PlayniteChrome.
- [x] Owner report: text and progress bars flickered and Playnite was slow, although "readable" was off. The guide's glass and Material You looks give every panel its own Material You colors, and those were read again with every step of a background fade (28 repaints of one progress bar in a single fade). Colors now change once the background rests, unchanged colors are not painted again, and a still background is read less often. Test: WidgetColors.
- [x] Owner report: more than 800 games in a shelf crashed Playnite. Cause: the **Cover grid** built every cover at once, and the cover grid, wide cards and compact list kept every picture at full size, until Playnite (a 32-bit program) ran out of memory. The grid now builds only the covers near the visible part and pictures are kept at the size they are shown. Test: ShelfLook (2000 games).
- [x] Owner request: skip the first X games in a shelf. The option existed; the editor now says which games a shelf shows, and **Continue in a new shelf** makes the next one (games 201 to 400, and so on).
- [x] Owner request: live previews on the **Background** and **Covers and shelves** settings pages.
- [x] Owner request: sub tabs instead of folding sections in every widget editor, the page manager and the extension settings. Searching the settings also opens the sub tab with the match.
- [x] Owner request: the guide suggests **Fullscreen artwork**, built with the Fullscreen layers area; it comes first for use from the couch. Its library page now shows every game.
- How to test the last points:
  - Apply a guide dashboard with a dashboard look, and move between games: text and bars change color once per background, without flicker.
  - Shelf settings > Games: set 200 games, press **Continue in a new shelf** a few times. Or turn on **Show all matching games** with **Cover grid** and scroll to the end.
  - Open StartPage, then the extension settings > **Background** and **Covers and shelves**, and change something while watching the preview.
- [x] Owner request: arrows under the guide's pictures show every page of a dashboard, and **All dashboards** is the same menu as Dashboard themes > Dashboard layouts (complete, launcher and individual).
- [x] Owner report: the background of **Game details** did not change with the selected game. Games opened on the dashboard never reached the background, and "last hovered" ignored them. It now follows the last game pointed at or opened; a page with a list and no shelves uses its selected game. Test: LauncherDashboards.
- [x] Owner report: with Fullscreen layers, the details and buttons stayed on the first game of the shelf. The spotlight now follows the game pointed at and keeps it when the pointer leaves. Test: LauncherDashboards.
- [x] Owner report: slow while the background changes to the hovered game. A still picture was reloaded on every frame of the fade, which laid out the whole dashboard again each time (43 layouts per change in the measurement, now 5). Pictures are also read outside the interface thread, at most three are drawn in a fade, glass panels follow a fade in fewer steps, and the cleanup after a fade no longer stops Playnite. Test: BackgroundAppearance.
  - To test: on Home, move over the shelf and then to the buttons; on Game details, click through the list; with a hovered background, move quickly over many covers.
- [x] Owner report: sidebar buttons were cut at the edge of the dock when they grew or glowed. The theme's scroll area cut them; it is now used only when there are too many buttons to fit. Test: PlayniteChrome.
- [x] Owner request: one background setting for the sidebar. **Own background color** and its opacity now also color the glass dock; the separate glass tint is gone and its saved color is carried over. Test: PlayniteChrome.
- [ ] Still open in this step: the save/apply/export/import review, missing-extension handling, and sharing profiles with relative media paths.

How to test:

- Right-click the dashboard > **Welcome guide...**, answer the questions and compare the suggestions. Try **Add as extra pages**, then **Use this**.
- Check that the extensions page lists what you have installed, then use a dashboard and see that each widget shows data for the game you pick.
- Pick a background and picture, use a layout, then open extension settings > **Background**: it shows the same background, and a change there shows on every page.
- On the startup page choose a few cards and watch the sample. Pick **The StartPage logo**, an animation and a page change, use **Change only the settings**, restart Playnite and switch pages. Try an own video too.
- On the sidebar page try **Bottom** with **Glass dock**, then **Change only the settings** and **Put my old settings back**. Run the guide again after changing the sidebar yourself: **Keep it as it is** should be selected.
- With the Harmony theme, choose each sidebar position with the theme's style and with the glass dock, then open the library with **Everywhere** on and off.
- Run the guide with several pages, **Browse my library** and a few extensions: compare **Library** and **Game details**, and pick games in the list on the left.
- On the startup page try the example intros and the clips for the page change, then switch pages.
- Open extension settings > **Sidebar and top bar** and change the position, style, size and hover animation while watching the preview, also with **Auto-hide** and with the library open behind the settings. Then press Cancel: everything is as before.
- Try the guide with the keyboard only and with a controller.
- **Reset StartPage...**, then apply the profile **Before the reset** to get the pages back.
- First start: close Playnite, move `config.json` and `profiles.json` out of StartPage's extension data folder, start Playnite and click the notification. Move them back afterwards.

Test: WelcomeGuide.

## Step 25.18 findings: performance and stability (completed)

Measured with the owner's real library (1518 games), dashboards and debug log. Doc: [Performance and stability](docs/PERFORMANCE.md).

- [x] **Startup and page switches.** The widgets of a page were all built in one go, which froze Playnite for up to 5 seconds twice; now one at a time, with input and drawing in between. Every panel also built its complete Edit Mode menu, buttons and drop zones; they are built when Edit Mode is first opened.
- [x] **Featured game and Game detail editors** open in about 0.1 s instead of 1 s: only the option groups shown are built.
- [x] **Smaller settings.** Every widget saved the options of Text, Clock, Image, Featured game and Toolbar widgets too: 59 % of `config.json`. Each widget now saves only its own, without indentation (5.35 MB to about 0.9 MB on the owner's settings). Unchanged settings are not written again.
- [x] Decided against leaving out options that have their default value: a missing value already has a meaning in older files (some widgets would lose titles, fonts or colors), later changes of a default would change saved dashboards, and it would save less than 1 MB more.
- [x] **Safe files.** `config.json` and `profiles.json` are written beside the old file and then swapped; the previous version stays as `.bak`. A damaged or empty file is kept, the backup is loaded, and it is no longer taken for a first start (which replaced every dashboard with the defaults). A save that fails is logged and cannot close Playnite.
- [x] **Data loss fixed**: with a shared background, saving while a game ran stored the game's temporary blur, sharpness and fade in it.
- [x] **Crashes fixed**: refreshing shelves and weekly activity, reopening the dashboard, a page switch failing twice, an unreadable background folder, a shelf with custom order (the whole shelf widget was missing after a restart), a running game without a background, another extension failing while listing its widgets, achievement sources changing.
- [x] **Less memory**: screenshots, logos, covers, images and pictures in descriptions are decoded at the size needed; covers are shared from a cache of at most 64 MB; Edit Mode no longer keeps old panels alive; forced garbage collections, which froze the interface, are gone.
- [x] **Less work at rest**: widget colors are checked only after something changed; music, missing toolbar items, separator lines and the sidebar no longer search or redraw all the time. While a game runs, background motion, frosted glass and widget colors rest.
- [x] **Less work on library changes**: starting or stopping a game no longer searches the library for every list, and changes in a row are handled together.
- [x] **Debug log** lines are written in the background instead of one file access per line on the interface thread.
- [x] Found while testing: a replaced cover kept showing the old picture until Playnite was restarted.
- [x] **Playnite's game menu** (owner request): right-clicking a game in a widget opens Playnite's own menu (General > Game widgets, on by default; Shift gives StartPage's menu).
- [x] **Last hovered game** (owner report): widgets set to the hovered, else the selected game went back to the library list's selection as soon as the pointer left the shelf, although "Keep last hovered game" was on. They now stay until another game is hovered or selected. The dashboard default for this is now on, also in settings that had saved the old default.
- [x] **Recent achievements** (owner request): new widgets show 50 achievements, at most 5 per game.
- [x] **Guide, Glass dock** (owner report): black at 40 % opacity with every look, instead of the look's own surface color (white for Glass).
- [x] **More of the extensions on the dashboards** (owner request): every extension picked in the guide gets a page of its own next to its small widget, with the parts it offers to themes (GameActivity charts, players in game, UniPlaySong visualizer, a game's achievements), and PlayniteAchievements up to four pages. The page called "More" is gone. New ready-made dashboard **Your extensions**. Widgets beside the library list follow the game chosen there.
- [x] **Loading held back by animations** (found by the tests): the pauses between widgets and between batches of a large shelf waited for an idle moment, which animations could put off for seconds. A pause now takes at most 50 ms (`Utils/DispatcherPause.cs`).
- [x] **Reset keeps the global game filter** (owner request), also when saved items are deleted.
- [x] **Playnite Wrapped: every version** (owner report: 1.3.0 was "not supported yet"). The bridge only took a calculator with five arguments; it now matches them by type and name, and adds up the sessions itself when a part is missing.
- [x] **Guide: how the widgets look** (owner request): a page for Steam news, screenshots, trailers, How long to beat, Wrapped and music, only for the extensions picked.
- [x] **Guide previews** (owner request): the dashboard so far (topics, extensions, layout), a drawn widget, a sample page in the chosen look, and Playnite's window with the sidebar (`Controls/GuideSamplePreview.cs`); new questions for where the sidebar's buttons gather and where Playnite's menu button goes (`SidebarLogoPosition`; first built for StartPage's own button, corrected by the owner).
- [x] **Choose what goes on each page** (owner request): the layout question has **I choose the pages**, with a step to fill, name and add pages (`DashboardStarterTemplates.GuidePages.cs`).
- [x] **Fuller Statistics and Activity pages** (owner report): counters above two rows of charts, a separate Game activity page, the same layout in Library insights, and two new choices for own pages (Library charts, Your playtime).
- [x] **All pages or only some** (owner request): using a dashboard with several pages asks which to start with, with a preview.
- [x] **Guide: missing news and extension parts** (owner report): with "I choose the pages", the page with the Steam player count had no news. It is now a **News** page with both, and the charts of a game have their own **Game activity** page. Playnite's list of the parts extensions offer was looked up in the wrong object, so the GameActivity charts and the Playnite Achievements "Game achievements" page never appeared in the real Playnite.
- [x] **New logo** (owner request): new icon, logo and startup video (`Resources/Intro/make_intro.py`), and the example clips made from them; the welcome guide shows the logo on its first page and the icon on the others.
- Test dashboard: **Test: step 25.18 performance and stability** (Manage dashboard pages > Theme > Dashboard layouts > Individual layouts), two full pages with a checklist.
- Left for 26.18: compare startup, page switches, memory and processor use in the owner's Playnite with this version installed (Task Manager and `Startup timing` in the debug log), and record them as the baseline for 26.18.
- Tests: PerformanceStability (new), WelcomeGuide, UtilityWidgets, DashboardPages, ShelfLook.

## Step 26.3 findings: responsive layouts (completed)

- [x] **Extra layouts per page** (`Models/PageLayout.cs`): one Normal layout with every widget, plus any number of arrangements that refer to those widgets by id. Widget settings exist once, so they cannot differ or get lost between layouts.
- [x] **Conditions:** dashboard width, landscape or portrait, aspect ratio, window maximized or not, monitor and display scaling. The first enabled match wins.
- [x] **Calm switching:** 200 ms after the last size change, with limits that are 24 px looser for the layout in use. No switching in Edit Mode, while loading or while changing pages. Widgets that stay on screen keep their control and are not loaded again.
- [x] **Layouts card in Edit Mode:** add (one column, two columns, ultrawide, maximized, copy), order, rename, switch off, delete, set conditions, page height and widget size, place widgets that were left out, and preview the width.
- [x] Undo, page copies, page export and import, profiles, refreshed starter pages and closing Playnite all handle extra layouts. Pages without them are saved exactly as before.
- [x] **Options of one widget per layout** (`Models/WidgetOverride.cs`, owner request: everything in the description): shelf style and direction, columns, cover width, title and details, text and icon size, spacing; toolbar direction, labels, size and spacing; the size of any widget. The widget's own settings are never written: shelves and toolbars show a changed copy, so everything else keeps following them.
- [x] **Background framing per layout:** fill, fit or stretch, position and zoom. A GIF or video keeps playing when it changes.
- [x] **Spacing and margins:** the panel gap and panel padding already belong to each layout; the space between games and buttons is an option of the widget.
- [x] **Selection and scroll position** stay when the layout changes (tested with a list).
- **Limits:** other widgets than shelves and toolbars have only their size per layout, not separate text or detail options. "Original size" cannot be chosen for the background of one layout, because large pictures are read at screen size.
- **Not possible here:** a check on two real monitors and on a display with other scaling (the owner has one display). The test uses simulated values for both.
- **How to check:** Edit Mode > **Layouts** > **One column**, leave Edit Mode and make Playnite narrow: the widgets stack and the page scrolls. Make it wide again: the normal layout returns.
- Test: ResponsiveLayouts (100 crossings without losing or rebuilding a widget, limits, undo, left-out widgets, copies, profiles, the card, resizing the real window, options per widget, columns counted on screen, background framing, selection and scroll position).

## Step 26.2 findings: shared library data (completed, released in 1.0.1)

Doc: [Performance and stability](docs/PERFORMANCE.md). The version stays 1.0.1.

Measured before (owner's debug log, 17 to 29 December 2026, 1523 games, 499 shelf refreshes, medians): copying the library 0 ms, one shelf's filter and sort 2 ms, a whole shelf refresh 691 ms, a page switch about 2.1 s including its transition. Most of it is waiting for Playnite's interface thread. The times with this version are in the table below.

- [x] **One shared library** (owner request; `Models/SharedLibrary.cs`): one list of games and one memory of filter results for shelves, library list, launcher, Most played, featured and random game, achievements, similar games and dynamic backgrounds. The list is copied once per library change. Widgets that ask for the same games share one search, also when they ask at the same moment. Kept in memory only and limited.
- [x] **A. Measure**: the debug log shows every copy and shared search with its time and thread, and how often a result was reused. The new test uses 20,000 games.
- [x] **B. Less work on the interface thread**: the library list and the achievement widgets search on a worker. Dynamic backgrounds search once per library change. A large shelf no longer looks up the position of games that stay in place.
- [x] **C. Refresh only what a change affects**: the changed fields are compared once per event and widgets name the fields they use. A favorite change no longer recalculates library charts; starting or stopping a game no longer rebuilds the game filter.
- [x] **D. Hidden widgets wait**: the library list, Most played and the game filter's lists stay as they are when a page is shown again and nothing changed.
- [x] **E. Shared results** for identical shelves, across widgets and pages. Random shelves and shelves that leave out the games of the shelves above them search for themselves.
- [x] **Grouped cover grids** built every card. Every group now builds only its rows near the visible part of the list (`VirtualizingWrapPanel`, `MeasureGroup`). Not measured yet in the owner's Playnite.
- [x] **Similar games results** (`StoreSimilarGames`) had no limit: the 50 used last are kept.
- [x] **Scrolling a cover grid stutters** (owner report, 30 Dec): every row that came into view was built at once. Cards that leave are now used again for those that arrive (`VirtualizingWrapPanel`), two to four per step while scrolling, and a card is one item for accessibility programs (`GameCardGrid`). Test page, 13 cards per row: longest pause 150 to 330 ms before, 17 to 26 ms now. Confirmed by the owner with 400 games (30 Dec); covers still appear a moment later, which is fine.
- [x] **Startup intro in Fullscreen mode** (owner report, 30 Dec): the intro that plays once Playnite has started did not check the mode. It now plays in Desktop mode only. Test: StartupIntro.
- [x] **Use this look on / Use this hover on** (owner request, 30 Dec): *every shelf* also copies to Most Played, with an **Also Most Played** box to leave it out.
- [x] **F. Size of the cover cache** was fixed at 64 MB, too little for 400 covers (about 90 MB), so covers were read again when scrolling back. It now follows the performance preset: Ultra Light 32, Balanced 64, Quality 128 MB, Custom 32 to 512 (`PerformanceLimits.CoverMemory`). The memory line of the debug log shows the use, the limit and the number of pictures.
- [x] **Last searches on the interface thread** (owner request, 30 Dec; first left out by mistake): the game filter (`GameFilterView.Apply`) and the launcher widgets (`LauncherView.Rebuild`) search on a worker with more than 300 games, and the newest search counts. The games for dynamic backgrounds are looked up on a worker right after a library change (`BackgroundViewModel.PrepareSearches`). Tested with 20,000 games; the owner's dashboard has no game filter or launcher.
- [x] **Toolbar took about 60 ms to draw** (owner's log: 73 times, 122 ms at most). It is kept when nothing it shows changed (`ToolbarWidgetView.State`), is no longer asked for twice at a start, and finds Playnite's top bar, the icon resolver and extensions without buttons only once (`NativeToolbarCatalog`). The log line `Toolbar render` has the time. Not measured yet in the owner's Playnite.
- [x] **Toolbar: only on the first visit** (owner's log, 30 Dec): making its 20 buttons takes 32 to 65 ms (before up to 122 ms), spread evenly over the buttons, so no single one is slow. With *Keep visited pages in memory* on, returning to a page does not draw it again (9 of 9 returns). With it off, every visit does.
- [x] Slow timers appear in the debug log by name instead of `DispatcherTimer.FireTick` (in the owner's log up to 811 ms, owner unknown until the next log). Next log: closing the Most Played popup up to 88 ms, saving the page after a switch 127 ms; the one of 811 ms did not come back.
- [x] **View settings was always greyed out** (owner report, 30 Dec): it is a menu of Playnite's library view, which is not there while the dashboard shows. It now opens the StartPage settings then, and **StartPage settings** is a toolbar item of its own. Test: ToolbarSizeAndSharing.
- [x] **Covers in cover rows and Most played** were read on the interface thread. They now load on workers at the size they are shown (`RowCoverConverter`, `Controls/CoverLoader.cs`), so a cover wider than the maximum cover width is no longer blurry. Not measured yet in the owner's Playnite.
- [x] **Library page froze for about 4 s** (owner's log, 30 December): wide cards show game backgrounds, which Playnite keeps as web addresses, and they were downloaded on the interface thread one after another. Wide cards, the banner stack and Most played now download on workers (`Controls/CoverLoader.cs`).
- [x] **About 300 ms at the start of every switch**: mostly the shadows of the panels in the picture of the old page. They are drawn small there (`Controls/PanelPlateHost.cs`); in the test the picture takes 86 instead of 155 ms.
- [x] The debug log shows the time for that picture and what keeps the interface busy after a switch.
- [x] **Measured** in the owner's Playnite (30 December, 16 switches): 136 instead of 310 ms until the background shows. The Library page's first visit took 1.8 s, but its pictures were already downloaded, so the download fix itself is only proven by the test.
- [x] **Transition GIF opened twice**: moving it over the window closed the opened GIF and opened it again, so it started 0.3 to 0.6 s late. It now stays open (`Controls/BackgroundMediaArtwork.cs`). Measured on 30 December: opened once at every switch, but on Main it still starts only about 1 s after the click (1.07 s before), because it waits for the page to be drawn.
- [x] **Main is slower to return to** than the other pages (about 1.1 to 1.25 s against 0.5 s): 240 to 270 ms went to putting the page back into the window and 270 to 300 ms to laying it out and drawing it, although nothing on it changed. **Built**: visited pages stay in the window and are only hidden (`Views/StartPageView.Pages.cs`); their widgets rest meanwhile (`Utils/PageLife.cs`). On a test page with 90 shelf cards, returning takes 86 instead of 184 ms; pages with few elements gain little. **Measured** by the owner on 30 Dec, option on against off: Main ready in 1.0 to 1.2 s against 1.6 to 1.7 s, Home in 0.7 to 0.8 s against 1.4 to 1.6 s, for about 80 MB more memory (750 against 670 MB). It stays on by default.
- [x] **Kept pages slowed every switch down** (owner's log, 30 Dec): the picture of the old page took 0.2 s with one page and up to 3.0 s with nine, because it draws the bitmap cache of every panel in the window again, also on hidden pages (about 300 ms for each page). Panels now have that cache only while they are visible (`Controls/PanelPlateHost.cs`). On the test dashboard with seven pages: 2.3 s before, 0.6 s now.
- [x] **Keep visited pages in memory** (owner request) is an option on the Performance page: on in Balanced and Quality, off in Ultra Light, free to choose in Custom. The owner saw about 200 MB more memory with it. Turning it off releases the hidden pages at once.
- [x] **Debug log topics** (owner request): startup and pages, library, menus and mouse, memory (`Settings/DebugLogSettings.cs`, `Utils/InteractionTrace.cs`).
- [x] **Menus and hovering feel sluggish in Glass** (owner report, 30 Dec; much less in High Contrast). The owner had a demanding game open during the tests (about 66% of the graphics card, memory not full); with the game closed Playnite is much faster. In the log, shelf hovers went from 5 to 18 slow frames to mostly 0 or 1. Likely, not measured: Playnite's drawing waits for the game's, and Glass draws more per frame. Wasted drawing removed so far: brightening a panel no longer draws its frost and shadow again (`hoverLight`); toolbar buttons with a glow have the effect only while it shows; the background has a blur effect only when its blur is above 0. The test windows do not use the graphics card, so their frame rates say nothing about this. Confirmed by the owner (30 Dec): with the game open it is much better, almost as without it.
- [x] **Startup stopped halfway** (found in Playnite's log, 30 Dec): with a video launch intro and a performance preset that changes something, `OnApplicationStarted` ended with a wrong-thread error, so the sidebar and top bar look, the date language and the menu/mouse/memory log lines were not started. `BackgroundMediaArtwork` now handles the change on its own thread.
- [x] **Shorter transitions** (owner request): **Fixed time** already existed; new is **Stop as soon as the page is loaded** (off by default). A page that is ready before the media starts skips the media.
- Page switches before, medians from the owner's debug logs (other pages, dashboards and load, so only a rough comparison):

| Version | First visit | Page opened before | Until the background shows | Switches over 4 s |
| --- | --- | --- | --- | --- |
| 0.25.6 | 3.2 s | 1.6 s | 68 ms | 10 of 54 |
| 0.25.10 | 3.5 s | 2.7 s | 98 ms | 15 of 75 |
| 0.25.13 | 4.2 s | 2.9 s | 282 ms | 16 of 39 |
| 0.25.15 | 1.3 s | 1.2 s | 174 ms | 5 of 56 |
| 0.25.17 | 2.2 s | 2.6 s | 276 ms | 4 of 18 |
| 1.0.1 before these two fixes | 1.7 s | 2.0 s | 310 ms | 1 of 26 |
| 1.0.1 with these two fixes | 1.5 s | 1.8 s | 136 ms | 0 of 16 |

Before and after 1.0.1, medians from the owner's debug logs (17 to 28 December against the builds of 30 December from 12:32). Dashboards, pages and other load differ, so a rough comparison:

| | Before 1.0.1 | 1.0.1 |
| --- | --- | --- |
| Start until the dashboard shows | 5.7 s (84 starts) | 5.4 s (10 starts) |
| Start until every widget is ready | 14.2 s | 7.2 s |
| Page switch with transition | 2.2 s (140 switches), slowest 9.2 s | 1.4 s (39 switches), slowest 2.4 s |
| Switches over 4 s | 28 of 140 | 0 of 39 |
| Page opened before, pages kept | not available | 1.0 s |
| First visit, pages kept | not available | 1.3 s |
| Playnite's memory, pages not kept | not logged | about 840 MB |
| Playnite's memory, 9 pages kept | not available | about 930 MB |

- Library statistics keep their own index, which follows changes game by game; only the reasons to refresh changed.
- Tests: SharedLibrary, PageSwitchSpeed and HiddenPages (new); MediaEndRepeat covers the early end of a transition. StarterProfiles counted the removed test dashboard and is corrected.

## Step 26.1 findings: performance profiles (part two built)

Doc: [Performance and stability](docs/PERFORMANCE.md). The version stays 1.0.1 (owner decision).

- [x] **One place decides** what may play and move (`Utils/PerformancePolicy.cs`): the preset plus the situations minimized, not in front, game running, battery, energy saver and idle, each with Do nothing, Reduce or Pause. The strictest wins, so nothing returns while another reason is left.
- [x] **Presets** Ultra Light, Balanced, Quality and Custom (Extension settings > Performance, `Settings/PerformanceSettings.cs`). They only hold back and never change saved options. Existing users keep Quality; new installations and a reset start with Balanced (owner decision).
- [x] **Media**: backgrounds, Image and Divider widgets and trailers. A video held back shows its first picture, its play button works under Ultra Light, manual pauses stay. Intros and transition media are left alone, because StartPage waits for their end.
- [x] **Animations**: background and artwork motion, panels, shelf hover, card stacks, layers, the shelf popup, progress bars, divider runners, the launch effect, the dashboard reveal and page transitions.
- [x] A playlist that waits for its GIF or video goes by seconds while the preset keeps that media still.
- [x] **Part two: blur, frost and shadows** (`PerformanceLimits.Effects`, `PerformancePolicy.EffectsAllowed` and `FollowEffects`): Ultra Light hides them, Balanced only while a game runs, Quality shows them. For the Glass theme, which was slow while a game used the graphics card. The size of the cover cache moved to 26.2.
- [x] **Repeating updates** (owner request, 30 Dec; `PerformanceLimits.Updates`, `RefreshGate`): four times less often in Ultra Light and while a situation reduces, none during a pause; Balanced and Quality as set. Colors keep following slowly. Clocks are not affected.
- The test dashboard was removed from the package after the owner tried part one (owner request). Test: PerformanceProfiles (new, with the acceptance check).

## Step 25.17 findings: one place per setting (completed)

Every widget editor, the extension settings and the page manager were reviewed for duplicates, wording and layout. Doc: [Panel appearance](docs/PANEL-APPEARANCE.md).

- [x] **Nothing is set twice.** The font, text color and spacing of the Text, Notes, Clock, Shortcuts, Divider and Music widgets are only in the **Appearance** tab. Saved values move there when a dashboard or profile is loaded, so it looks the same. The page manager no longer repeats navigation and animation options of the extension settings. Shortcuts in the Edit Mode bar stay, as quick toggles of the same option.
- [x] **One look editor** for widget panels and for the sections of Featured game and Game detail widgets: Colors, Frame, Title, Effects.
- [x] **More colors for every widget**: linear and radial gradients with up to eight colors for the background, border and title; accent color; hover background color. Text, icon, chart, highlight and accent colors and the font no longer need the custom panel.
- [x] **Search in every widget's settings**, over both tabs. The settings window and this search now share their code.
- [x] **One reset button per widget**, **Reset widget settings**, which keeps text, notes, shortcuts and pictures. Every other reset button says what it resets.
- [x] **One style**: the same headings, sliders for sizes, number boxes for counts and positions, units, font lists and wording in every editor.
- [x] Second check: long check box labels wrap in every editor (they were cut off, for example in Trailer); size, bold, italic and color use the same **B / I** bar for the Now playing lines, page tabs, panel title and section headings; Game detail widgets name their game list.
- [x] Owner report: valid numbers framed red (Clock: Face size, Hand thickness) until a letter was typed. The box had no error anymore; the frame was drawn late and never removed.
- [x] Owner report: in Edit Mode, choosing a widget of another page in the settings window left Edit Mode. It stays on, with undo for that page.
- [x] **Global game filter** (owner request; Extension settings > General > Global game filter): for example exclude the tag NSFW, and those games appear in no widget or game background on any dashboard. A widget can **Ignore the global game filter** in its settings. Not part of profiles; other extensions' own widgets are not filtered.
- [x] Found while testing: a Featured game section without its own style always showed the first page of its look editor.
- Test dashboard: **Test: step 25.17 settings and editors** (Manage dashboard pages > Theme > Dashboard layouts > Individual layouts), two pages with a checklist.
- How to test on your own dashboards: open StartPage after the update and compare Text, Clock, Notes, Shortcuts, Divider and Music widgets with before; fonts and colors must be the same. Known difference: when one of these widgets had its own font and its panel another one, the title now uses the theme's font.
- Tests: GlobalGameFilter (new), SettingsCenter, WidgetEditors (new: moving saved values, every widget's window opens unchanged, search, reset, look editor, wording), PanelAppearance, SettingsLayout, SettingsWindow, WidgetColors.

## Step 25.17 findings: extension settings navigation (completed)

Added from the owner's request: the General tab had grown too long.

- The extension settings now list their pages in a left column under group captions, like PlayniteAchievements:
  - **Behaviour**: General (startup, notifications, library and achievements), Dashboard, Pages and navigation, Keyboard shortcuts, Edit Mode.
  - **Look and feel**: Covers and shelves, Background, Transitions, Startup intro.
  - **Maintenance**: Updates and tools.
- Open the settings and click through every page: each option is where its page name says. The fixed grid height and global progress bar moved back to **Dashboard** (they had ended up under Edit Mode).
- Type in **Search settings**: pages without a match are hidden and the first match opens (try `swipe`, `restart playnite`, `blur`). Esc or clearing the box shows every page again; "No matching settings" appears when nothing matches.
- Make the settings window narrow (below about 720 px): the page list moves to a wrapped row above the content, so nothing is clipped.
- Close and reopen the settings: the last page you looked at opens again (until Playnite restarts). Saved settings are unchanged.
- **Friendlier editors (owner request: text in Keyboard shortcuts was black, and many settings looked scattered):**
  - Every settings page and widget editor now draws its text in the theme text color. Before, labels such as the keyboard shortcut names, statistics options and the shelf rules editor fell back to black on themes that do not color plain text. Check the keyboard shortcuts page, a statistics widget's settings and a shelf's advanced rules on a dark theme.
  - The widget settings window has **Widget** and **Appearance** tabs instead of one long column. It is slightly wider, opens on Widget when the widget has its own settings, and shows only Appearance for widgets without them. The panel colors use two columns, so long names no longer break mid-word.
  - Toolbar items are one row each (item, up, down, &#x22EF;, remove); &#x22EF; shows that item's group, custom label and how an extension opens.
  - Featured game: **Individual section appearance** and **Section layout** each have a **Section** picker and edit one section at a time instead of eight stacked editors. Both pickers follow the same section.
  - Drop-downs built from internal values show readable names, such as *Most progress first* instead of *ProgressDescending* in achievement widgets, and the shortcut widget's type and layout.
  - **Covers and shelves**: cover shape presets (Steam grid 2:3, DVD case, 3:4, Square, Wide 16:9) next to the aspect ratio.
  - Tests: SettingsWindow, SettingsLayout, DashboardPages (the unified widget window, now with tabs), FeaturedGame, GameDetailWidgets, AchievementWidgets, ShortcutWidget and LibraryStatistics.
- Test: SettingsWindow (ten pages in three groups, every live setting still has a control, no overflow at 560 px with the list on top or at 1000 px with the left column, search filtering, no-match message and clearing).
