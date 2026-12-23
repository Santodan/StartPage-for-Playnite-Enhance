

<p align="center">
  <img src="source/icon.png" width="128" alt="StartPage Enhanced icon" />
</p>

# StartPage-for-Playnite-Enhance

<p align="center">
  <a href="https://github.com/Santodan/StartPage-for-Playnite-Enhance/releases"><img src="https://img.shields.io/github/v/release/Santodan/StartPage-for-Playnite-Enhance?include_prereleases&amp;sort=date&amp;style=for-the-badge&amp;logo=github&amp;label=Release&amp;color=00A8E8" alt="Latest release, including experimental releases" /></a>
  <a href="https://github.com/JosefNemec/PlayniteSDK"><img src="https://img.shields.io/badge/Playnite%20SDK-6.15.0-6C63FF?style=for-the-badge" alt="Playnite SDK 6.15.0" /></a>
  <a href="https://github.com/Santodan/StartPage-for-Playnite-Enhance/releases"><img src="https://img.shields.io/github/downloads/Santodan/StartPage-for-Playnite-Enhance/total?style=for-the-badge&amp;label=Total%20downloads&amp;color=00BE8E" alt="Total release downloads" /></a>
  <a href="https://github.com/Santodan/StartPage-for-Playnite-Enhance/releases"><img src="https://img.shields.io/github/downloads-pre/Santodan/StartPage-for-Playnite-Enhance/latest/total?style=for-the-badge&amp;label=Latest%20release%20downloads&amp;color=8B5CF6" alt="Latest release downloads" /></a>
    <a href="https://github.com/Santodan/StartPage-for-Playnite-Enhance/stargazers"><img src="https://img.shields.io/github/stars/Santodan/StartPage-for-Playnite-Enhance?style=for-the-badge&amp;logo=github&amp;label=Stars&amp;color=F5A000" alt="GitHub stars" /></a>
</p>

> **Disclaimer:** I'm not a developer. All changes and enhancements in this fork were made using AI, I'm just a troubleshooting guy that try to test everything as much as possible. The original StartPage extension and SDK remain credited to felixkmh.

Build your own Playnite desktop dashboard with configurable pages, game shelves, widgets, statistics and charts. This fork extends [StartPage by felixkmh](https://github.com/felixkmh/StartPage-for-Playnite), retaining its layout system and support for external widget providers.

[Roadmap](CUSTOMIZATION-ROADMAP.md) - [Report a bug](https://github.com/Santodan/StartPage-for-Playnite-Enhance/issues/new) - [Suggest a feature](https://github.com/Santodan/StartPage-for-Playnite-Enhance/issues) - [Releases](https://github.com/Santodan/StartPage-for-Playnite-Enhance/releases)

## Shortcut widget

In dashboard Edit Mode, choose **Add view > StartPage > General > Shortcuts**. Its gear opens **Shortcut settings**, where you can add games, applications, folders, files, websites and links such as `steam://` or `ms-settings:`, set labels/icons, reorder entries and adjust layout, typography and button colors. Application arguments and working directory have separate fields. Shortcuts activate outside Edit Mode; unavailable targets show a disabled button with an explanatory tooltip. Each widget keeps its own list, saved with dashboard profiles. Blank custom-icon fields use native game/application/Windows folder icons, or fetch the website favicon asynchronously. Website icons are cached locally for seven days; sites without a usable favicon keep a Windows web icon. Use the **Launcher grid** layout for a fixed number of columns, show game covers instead of icons, and pick a hover effect. See [utility widgets](docs/UTILITY-WIDGETS.md).

## Divider / spacer widget

Choose **Add view > StartPage > General > Divider / spacer** to add a horizontal/vertical separator or leave an area blank. Its gear offers lines, double/triple lines, waves, zigzags, chevrons and repeating circles/squares/diamonds. Configure stroke patterns, thickness with a slider/numeric input, pattern height/spacing, shape fill, length, insets, positioning, opacity and color. Drag dashboard dividers to allocate space; preferred spacing applies to auto-sized panels. Each instance saves independently with dashboard profiles. Under **Connections**, enable **Connect ends to nearby dividers** to bridge widget spacing and form continuous lines or T-junctions; select the start/end and maximum distance. **Match connected divider's appearance** copies a connected divider's styling once while preserving orientation and placement; choose nearest/start/end if needed. A divider can also carry a **label** (a section title on the line) and an **image, GIF or video** on the line, behind it (also in a spacer) or repeated along it.

## Background customization

Open **Dashboard pages > This page > Background**, or the extension's **Background** tab. Enable **Keep background out of Playnite sidebar** to confine global backgrounds to the theme's content area. Use **Image framing** for sizing, zoom, positioning, flips and opacity; **Background effects** for tint, edge fades and vignette; and **Colors** for their popup color pickers. All sizing modes use full-resolution rendering and high-quality image scaling. Settings are independent per dashboard page and included in profiles. Resetting these controls keeps the chosen image and existing blur/noise settings. GIF and video backgrounds are supported. Choose **Image / GIF / video...**, then open **GIF / video playback** for loop, speed, sound and performance controls. See [animated backgrounds](docs/ANIMATED-BACKGROUNDS.md) for formats, defaults and troubleshooting.

## Update notifications

Open **Add-ons > Extension settings > StartPage-for-Playnite-Enhance > Updates** to enable or disable automatic GitHub checks, or press **Check now**. Checks run 30 seconds after startup and every six hours without blocking dashboard loading. Available updates appear in Playnite notifications; clicking one opens the release page to review the notes and download the `.pext`. Installation remains manual, alongside Playnite's existing add-on update mechanism.

Experimental **0.x** builds include published prereleases. From **1.0.0**, the checker accepts stable releases only. Only newer version tags with a finished extension package are offered; drafts, source-only releases and older versions are ignored. No GitHub account or token is required. Network/API failures leave the extension usable and are recorded in its logs; a manual check also shows a status message.

## Install or move from the original StartPage

1. Download the experimental `.pext` package from [Releases](https://github.com/Santodan/StartPage-for-Playnite-Enhance/releases). For a local build, use `source/StartPage/bin/santodan_StartPage_Enhanced_Plugin_0_25_18.pext`.
2. Disable the original StartPage before enabling this fork. **They must not run together:** the shared runtime identity preserves settings and external widget compatibility.
3. Open the `.pext` with Playnite and restart when prompted.
4. Open StartPage from Playnite's sidebar. Enter Edit Mode from the dashboard's background menu to split panels and add widgets.

The fork has its own package ID, `santodan_StartPage_Enhanced_Plugin`. It keeps the original runtime GUID and public StartPage SDK interfaces, so your original configuration may already be available. Do not delete the original settings data when switching.

To recover an earlier configuration, open **Add-ons --> Extension settings --> StartPage-for-Playnite-Enhance --> Import from original StartPage**, choose the original `config.json`, and save settings. The import becomes a saved dashboard profile; it does not replace your current pages. Open **Dashboard profiles...** from the dashboard background menu to use it.

See [fork identity, import scope and compatibility](docs/FORK-IDENTITY.md) for the details. This extension targets Playnite's desktop interface and SDK API 6.15.0 or newer.

## What you can customize

| Area | Features |
| --- | --- |
| Dashboard layout | Split panels, resize widgets, arrange multiple named pages and give each page its own background. |
| Widget appearance | Backgrounds, opacity, borders, corners, spacing, shadows, titles, text and supported content colors, with color pickers and theme defaults. |
| Game shelves | Cover rows, grids, compact lists and wide cards; ready-made shelves, sorting with a second sort, grouping, include/exclude filters, playtime/score/year/activity rules and advanced wildcard rules, edited in a tabbed shelf editor. |
| Shelf metadata | Titles, source icons, playtime, last played, favorites, installation status and achievement progress, including artwork overlays. |
| Shelf interactions | Dock magnification, zoom, lift, tilt, bounce, glow and dimming; animation direction and optional details popups. |
| Toolbar | Native Playnite and extension items, page navigation, labels, configurable groups, alignment and group appearance. |
| Clock, text and images | Digital or analog clocks with time zones, a greeting and date-only mode; text with fonts, shadows, shrink-to-fit and live values (greeting, library counts, countdowns); images, GIFs, videos and folder slideshows with captions, rounded corners and click actions. |
| Notes / checklist | A checklist or free notes edited right on the dashboard, with done-item handling and a counter. |
| Random game picker | "What should I play?": rolls through your games and lands on one, with filters (installed, never played, favorites, hours played), Roll again and Play. |
| Featured game | Selected, hovered, pinned or automatically chosen game, with artwork, formatted description, activity and actions. |
| Game detail widgets | Independent artwork (cover, background, icon, logo, trailer or slideshow), title, description, activity, details, library information, scores, links, actions and similar games, synchronized to the same game. |
| Library statistics | Library totals, playtime, progress, metadata coverage and source/platform breakdowns; playtime by day, week, month, year, rolling 7/30 days, streaks and your own custom periods, compared with the previous period; achievement totals and unlocks by period; goals with fully customizable progress bars; per-counter layout, text and colors. |
| Library charts | Multiple bar, vertical bar, line, area, pie and doughnut charts with configurable data (including release years, games added, playtime and achievements over time, achievement progress), a period or custom period, order, size, rotation, legends, labels, average/trend/goal lines and segment borders. |
| Fullscreen-style launcher | A game browser, carousel and spotlight, page tabs, dashboard-wide game filters, and per-page options that hide the title bar and sidebar and show input hints. Four ready-made Home layouts. |
| Layered areas | Put one widget, such as game artwork, in the background and place others on top, with shade, blur, rounded corners and ready arrangements. |
| Transitions | Fade, slide, zoom, wipe and custom presets with previews and JSON import/export, plus an optional image, GIF or video revealed by the effect, played instead of it or over it. One global transition (also in the extension settings) or a page's own, with copy to and from global. |
| Startup intros | Your own image, GIF or video when Playnite starts or StartPage opens, over the whole window or only StartPage, plus per-page intros when switching dashboards; length, exit effects, framing, sound and skip controls. An optional dashboard reveal animates the widgets in afterwards. |
| Profiles | Save, import, export, append or restore complete dashboards, with independent snapshots and automatic backups when applying. |

Some data depends on other extensions. Weekly Activity, Most Played and period playtime statistics use **GameActivity** history. Achievement widgets and progress use the achievement provider selected in settings, with data supplied by that provider. Playtime charts grouped by source use Playnite's recorded lifetime playtime.

## Start with a profile

On the first start, the [welcome guide](docs/WELCOME-GUIDE.md) asks a few questions and suggests dashboards. Open it again with a right-click on the dashboard > **Welcome guide...**.

To choose a starter yourself, right-click the dashboard background, choose **Dashboard profiles...**, then expand **Starter profiles**.

| Profile | Layout |
| --- | --- |
| Minimal | Clock, welcome note and a dock-style recently played shelf. |
| Achievements | Recent unlocks and game cards with achievement progress and trophy metadata. |
| Library | Overview counters and recent/favorite shelves, plus a separate Backlog page. |
| Game spotlight | A featured game follows hover/selection, with a dock-style shelf below it. |
| Game inspector | Separate artwork, title, full description with images, activity and actions follow the same game. |
| Achievement dashboard | Customizable StartPage achievement progress cards and finish-next games. |
| PlayniteAchievements dashboard (when available) | PlayniteAchievements game summaries, recent unlocks, statistics and activity calendar. |
| Library insights | Twelve library counters above six charts: playtime or new games per month, most played, sources, genres, completion and playtime ranges. |
| Layers | Two example pages with widgets on top of artwork, images and other backgrounds. |

Each profile includes navigation and can be customized afterward. **Add profile** saves a copy without changing the current dashboard. The add-pages option lets you try a profile alongside existing pages. Refreshing the starter gallery does not overwrite your saved profiles.

## Roadmap

The [full customization roadmap](CUSTOMIZATION-ROADMAP.md) tracks implemented features and planned work.

Implemented areas include widget appearance, shelf customization, dashboard pages and profiles, transitions, featured/selected-game widgets, library statistics and charts.

Step 25.17, settings and editors, is complete: one Appearance tab for every widget's look, search and one reset button in widget settings, and a [global game filter](docs/GLOBAL-GAME-FILTER.md). Step 25.18, [performance and stability](docs/PERFORMANCE.md), is complete. The next version will be **1.0.0**, the first stable release.

Planned areas include:

- Achievement dashboards with completion tracking and goals.
- More achievement display settings.
- More background controls.

Priorities may change based on experimental-release feedback. There are no release dates promised for individual items.

## Guides

- [Welcome guide and reset](docs/WELCOME-GUIDE.md)
- [Dashboard pages and toolbar](docs/DASHBOARD-PAGES.md)
- [Dashboard profiles and starter templates](docs/DASHBOARD-PROFILES.md)
- [Achievement dashboard and existing provider features](docs/ACHIEVEMENT-DASHBOARD.md)
- [Game shelves and Most Played](docs/SHELVES.md)
- [Shelf patterns and typed filter selection](docs/SHELF-PATTERNS.md)
- [Shelf hover effects](docs/SHELF-HOVER-EFFECTS.md)
- [Featured game](docs/FEATURED-GAME.md)
- [Selected/hovered game detail widgets](docs/GAME-DETAIL-WIDGETS.md)
- [Library statistics and counter definitions](docs/LIBRARY-STATISTICS.md)
- [Transitions and custom JSON presets](docs/TRANSITION-PRESETS.md)
- [Startup intros and dashboard reveal](docs/STARTUP-ANIMATIONS.md)
- [Game launch and Splash Plus](docs/GAME-LAUNCH.md)
- [Other extensions and the Extension element widget](docs/EXTENSIONS.md)
- [Global game filter: leave games out everywhere](docs/GLOBAL-GAME-FILTER.md)
- [Playnite sidebar and top bar](docs/SIDEBAR-AND-TOP-BAR.md)
- [Fullscreen-style launcher, game filters and layered areas](docs/FULLSCREEN-COMPARISON.md)
- [Utility widgets: text, clock, image, divider, shortcuts, notes](docs/UTILITY-WIDGETS.md)
- [Fork compatibility and original-settings import](docs/FORK-IDENTITY.md)

## Feedback and troubleshooting

When reporting an issue, include:

- Extension and Playnite versions, plus your theme.
- Steps to reproduce, expected behavior and actual behavior.
- Relevant widget/profile settings, a screenshot or a short recording.
- A debug log for crashes, slow loading or refresh problems, when available.

Enable **Extension settings > Debug > Enable StartPage debug logging**, reproduce the issue, then click **Open log folder**. Disable logging when finished. To capture startup, enable it before restarting Playnite.

The log is `startpage-debug.log` inside:

```text
<Playnite ExtensionsDataPath>/a6a3dcf6-9bfe-426c-afb0-9f49409ae0c5/diagnostics/
```

Portable installations normally keep `ExtensionsData` under the Playnite directory. Logs rotate at 4 MiB and keep one previous file. Review logs and screenshots before sharing them, since they can contain game names or local paths.

## External widgets and attribution

Compatible extensions can provide widgets through the original StartPage SDK. Keep their providers installed and enabled. A missing provider cannot be restored by importing a dashboard profile. See the [original SDK integration guide](https://github.com/felixkmh/StartPage-for-Playnite/wiki/Integrating-with-other-Extensions); compatibility with every third-party provider is not guaranteed.

Original StartPage and SDK work by **felixkmh**; fork enhancements maintained by **Santodan**. The original attribution is retained under the [MIT license](LICENSE).
