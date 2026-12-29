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

**Turn Playnite's desktop mode into your own dashboard.** Put your games, achievements, statistics, news and shortcuts on as many pages as you like, and make them look the way you want. This fork extends [StartPage by felixkmh](https://github.com/felixkmh/StartPage-for-Playnite) and keeps its layout system and its support for widgets of other extensions.

[Download](https://github.com/Santodan/StartPage-for-Playnite-Enhance/releases) - [Install guide](docs/INSTALL.md) - [Documentation](#documentation) - [Roadmap](CUSTOMIZATION-ROADMAP.md) - [Report a bug](https://github.com/Santodan/StartPage-for-Playnite-Enhance/issues/new) - [Suggest a feature](https://github.com/Santodan/StartPage-for-Playnite-Enhance/issues)

[![Watch the video](docs/images/video-poster.jpg)](docs/videos/startpage-showcase.mp4)

**[Watch the video (2:59)](docs/videos/startpage-showcase.mp4)** - [All videos and screenshots](docs/SHOWCASE.md)

## Highlights

### Make it look like your favorite launcher

Ready-made layouts inspired by Steam, Epic Games, GOG Galaxy, Xbox, PlayStation, Nintendo Switch and Big Picture, plus four fullscreen-style Home pages and a Retro Arcade. Add one page or use the whole layout, then change anything.

![Launcher-style layouts](docs/images/launchers.gif)

[Watch the video](docs/videos/03-launchers.mp4)

| | |
| --- | --- |
| ![Cinema layout](docs/images/launcher-cinema.jpg) | ![PlayStation style layout](docs/images/launcher-playstation.jpg) |
| ![Steam style layout](docs/images/launcher-steam.jpg) | ![Retro Arcade layout](docs/images/retro-arcade.jpg) |

### Game shelves in five styles

A stack of banners to flip through, wide cards, cover rows, grids and compact lists, each with its own filters, sorting, info lines and achievement progress.

![Shelf styles](docs/images/shelves.gif)

[Watch the video](docs/videos/04-shelves.mp4)

### Covers that react

Dock, zoom, tilt, perspective, spotlight and more, or an effect of your own.

![Hover effects](docs/images/hover-effects.gif)

[Watch the video](docs/videos/05-hover.mp4)

### One click, a new theme

Restyle a page or the whole dashboard. Your previous look is saved first.

![Themes](docs/images/themes.gif)

[Watch the video](docs/videos/08-themes.mp4)

### A sidebar and top bar of your own

Put Playnite's sidebar on any side, turn it into a glass dock, let it hide by itself, and choose its colors, glow and hover animation. Move, recolor or hide the window buttons too. See [sidebar and top bar](docs/SIDEBAR-AND-TOP-BAR.md).

![Sidebar and top bar looks](docs/images/sidebar.gif)

[Watch the video](docs/videos/09-sidebar.mp4)

| | |
| --- | --- |
| ![Sidebar at the bottom](docs/images/sidebar-bottom.jpg) | ![Sidebar on the right with a glow](docs/images/sidebar-right.jpg) |

### Animated backgrounds, transitions and intros

Use GIFs and videos as backgrounds, choose how pages change, and play an intro while Playnite starts.

![Animated backgrounds](docs/images/backgrounds.gif)

[Watch the video](docs/videos/07-backgrounds.mp4) - [Startup intro video](docs/videos/01-intro.mp4)

### Everything about your library

| | |
| --- | --- |
| ![Statistics page](docs/images/statistics.jpg) | ![Achievements page](docs/images/achievements.jpg) |
| ![Library page](docs/images/library.jpg) | ![Artwork that follows the game you point at](docs/images/layers.jpg) |

[Page tour video](docs/videos/02-tour.mp4) - [Changing artwork video](docs/videos/06-layers.mp4)

### A guide that sets it up, and an editor for the rest

The [welcome guide](docs/WELCOME-GUIDE.md) asks a few questions and suggests dashboards. In [Edit Mode](docs/LAYOUT-EDITING.md) you split, resize, move and restyle widgets right on the page.

| | |
| --- | --- |
| ![Welcome guide](docs/images/guide-layout.jpg) | ![Widget appearance in Edit Mode](docs/images/edit-appearance.jpg) |

[Welcome guide video](docs/videos/11-guide.mp4) - [Edit Mode video](docs/videos/10-edit.mp4)

## Quick start

1. Download the `.pext` package from [Releases](https://github.com/Santodan/StartPage-for-Playnite-Enhance/releases). For a local build, use `source/StartPage/bin/santodan_StartPage_Enhanced_Plugin_1_0_0.pext`.
2. If you have the original StartPage, disable it first. **They must not run together.** Your settings are kept.
3. Open the `.pext` with Playnite and restart when asked.
4. Open StartPage from Playnite's sidebar and answer the welcome guide.

Needs Playnite's desktop mode with SDK API 6.15.0 or newer. See [install, update and migration](docs/INSTALL.md) for details, going back to the original, and update notifications.

## What you can customize

| Area | Features |
| --- | --- |
| Dashboard layout | Split panels, resize widgets, arrange multiple named pages and give each page its own background. |
| Themes | Glass, Material You, color palettes, Retro Arcade, high contrast and launcher styles for one page or the whole dashboard; save, share and import your own. |
| Widget appearance | Backgrounds, opacity, borders, corners, spacing, shadows, titles, text and supported content colors, with color pickers and theme defaults. |
| Game shelves and Most Played | Cover rows, grids, compact lists, wide cards and a stack of banners; ready-made shelves, sorting with a second sort, grouping, include/exclude filters, playtime/score/year/activity rules and advanced wildcard rules, edited in a tabbed shelf editor. Looks can be copied between shelves and Most Played. |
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

## Documentation

- [Showcase: all videos and screenshots](docs/SHOWCASE.md)
- [Install, update and move from the original StartPage](docs/INSTALL.md)
- [Dashboard themes and ready-made layouts](docs/DASHBOARD-THEMES.md)
- [Backgrounds, GIFs and videos](docs/ANIMATED-BACKGROUNDS.md)
- [Appearance of a widget's panel](docs/PANEL-APPEARANCE.md)
- [Edit Mode](docs/LAYOUT-EDITING.md)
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
- [Performance presets, and what StartPage does to stay fast](docs/PERFORMANCE.md)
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

## Roadmap

The [roadmap](CUSTOMIZATION-ROADMAP.md) lists what is done and what is planned. **1.0.0** is the first stable release. There are no promised dates for what comes next.

## External widgets and attribution

Compatible extensions can provide widgets through the original StartPage SDK. Keep their providers installed and enabled. A missing provider cannot be restored by importing a dashboard profile. See the [original SDK integration guide](https://github.com/felixkmh/StartPage-for-Playnite/wiki/Integrating-with-other-Extensions); compatibility with every third-party provider is not guaranteed.

Original StartPage and SDK work by **felixkmh**; fork enhancements maintained by **Santodan**. The original attribution is retained under the [MIT license](LICENSE).

Launcher and console names are trademarks of their owners. The layouts only borrow colors and placement, and this project is not affiliated with them. Game artwork in the screenshots belongs to the respective publishers.
