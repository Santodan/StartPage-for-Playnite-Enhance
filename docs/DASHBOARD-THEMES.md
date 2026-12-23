# Dashboard themes (step 25.13)

**Manage dashboard pages > Theme** restyles the whole dashboard at once. (The page manager has four tabs: **This page**,
**Pages**, **Motion** and **Theme**; Dashboard profiles has **My profiles** and **Clean up**. Both reopen on
the last tab, and opening a section from elsewhere shows its tab.)

## Selecting pages from a layout

Open **Dashboard layouts > Individual layouts** and use **Pages to use** at the top to find one page from any dashboard. The four Home layouts appear here and under **Launcher layouts**. Choose **Browse individual layouts** to reset the list.

On the other tabs, multi-page layouts start with **All pages** selected. Choose a page under **Pages to use** to preview it on its own. **Add this page** keeps your existing pages. **Use as my dashboard** replaces them with the selection after saving a backup. **Add profile** saves just the selection for later.

**Update this page** refreshes the selected layout page without adding its siblings. A page added individually also stays independent when refreshed from its toolbar, even if you rename it.

## Launcher dashboards

**Home - Console**, **Home - Cinema**, **Home - Vertical library** and **Home - Cover gallery** are available under Launcher layouts. See [Fullscreen-style widgets and layouts](FULLSCREEN-COMPARISON.md) for the browser, independent carousel and spotlight controls.

**Theme > Dashboard layouts** houses the entire layout gallery. **Complete dashboards** includes Beginner, Expert and Library.
**Launcher layouts** contains the launcher-inspired dashboards. **Individual layouts** contains Retro Arcade and the other focused starters. Launcher layouts come
with their own theme. Choose **Add these pages** to open the first new page alongside yours or **Use as my dashboard**
to replace your pages. Both actions create a backup profile. Select **Done** to keep your changes.

| Launcher dashboard | Pages and placement |
| --- | --- |
| **Steam style library** | *Steam: Library*: the Game library list on the left; the selected game's header (logo, Play, last played, time played, achievements), a What's New list with Steam news for that game, Recent games and Favorites on the right. *Steam: Game*: the list, the game's artwork, Play, activity, About this game and details. |
| **Epic Games style** | Both pages have vertical tabs and a Quick Launch list. Click an installed game to play, with the most recently played games first. *Epic: Home*: a large featured game that changes every 15 seconds with a Discover list beside it, Recently played and New in your library below. *Epic: Library*: a cover grid of up to 200 games by default (a click plays). |
| **GOG Galaxy style** | *GOG: Owned games*: the list grouped by library (Steam, GOG, Epic...), library totals and the owned games grid, and the selected game's summary and ratings on the right. |
| **Xbox style** | *Xbox: Home*: My library (installed games, large icons) on the left, the hovered or selected game as a large tile beside More like this recommendations, Jump back in (wide cards) and Recently added. |
| **PlayStation style** | *PlayStation: Games*: the toolbar and the time, a row of square game tiles, the hovered game's artwork as the whole background, and its logo (or name if unavailable), Play, progress and description below. |
| **Nintendo Switch style** | *Switch: HOME*: a dark charcoal background with subdued hovered-game artwork, one uninterrupted row of large square tiles, the centered game name, clock and a centered row of rounded controls. |
| **Big Picture style** | *Big Picture: Home* has a selected-game hero with a large Play button and a Continue playing row. *Big Picture: Library* has wide Installed and Favorites cards that launch games directly. |

Steam and Big Picture have horizontal page tabs. PlayStation, Switch and Big Picture use edge-to-edge layouts with input hints and keep the focused game centered.

**Individual layouts** also offers **Retro Arcade**, a themed page with a searchable platform list, featured game, favorites and a random game picker. Its appearance is available separately in **Theme > Themes**.

**Layers**, also under **Individual layouts**, shows what [layered areas](FULLSCREEN-COMPARISON.md#build-a-layered-area) can do. *Layers: Game* fills the page with the artwork of the game you point at or select, with the toolbar, game details, a clock, a smaller layered card and a shelf on top. *Layers: Examples* has four areas: widgets that show on hover, a blurred background with a widget in each corner, a colored shade behind text, and a background with a clear area next to a shelf. Add both pages or one of them, then open Edit Mode to change their layers.

Epic and GOG library grids show up to 200 games by default to limit the initial artwork and card workload.
Open the shelf's Games settings to change **Number of games**, or enable **Show all matching games**.
The searchable game library list still provides access to the full library. The layouts use proportional
content panels, compact header clocks and more space for game actions, activity and library totals to
accommodate different dashboard sizes and display scaling. Use **Update this page from its starter** to
refresh a previously added launcher page with these defaults (a backup profile is saved first).
The refreshed Switch dashboard uses its own background and transparent panel surfaces. Updating the original
Switch starter replaces its legacy white/shared background with the dark preset when it still has the original accent,
and preserves custom page backgrounds.

Launcher layouts use stationary panel, toolbar and cover highlights by default to prevent hover effects from moving the clickable area. You can enable movement in the individual widget settings. Hovered backgrounds wait for 250 ms of settled input before loading new artwork, and PlayStation and Switch keep the last hovered game's details visible when the pointer leaves the tiles.

On most launcher pages a click on a game **shows it on the dashboard**: the game widgets that follow the selected game (the
header, the game page) show it, without leaving StartPage; a double-click plays. Only colors and placements are
borrowed: no logos, artwork or fonts.

New for them (usable on any page):

- **Game library list** widget (Add widget > Library): a searchable list of your games like a launcher's sidebar, with
  Favorites and Recent sections, icons, dimmed uninstalled games, a filter (all, installed, not installed, favorites),
  order (name, last played, time played, date added) and grouping (first letter, library, platform, installed). A click
  or the arrow keys show the game on the dashboard, a double-click or Enter plays (both can be changed). It follows the
  dashboard selection and library changes, and stays fast with large libraries.
- **Show it on the dashboard**, a new click action for shelves, Most Played, the Featured game artwork and the random
  game picker.

## Keep your current look

At the top of the Theme tab, **Save my current look** keeps the look you have now, before trying any theme: every page's
widget panels (and Featured / game detail sections), toolbar buttons, shelf looks and game popups, page and global
transitions, background tints, page accents and the widget color settings (Readable, Material You and its seed). Give it
a name or leave it blank ("My look" and the date). It is listed under **Saved look** in Themes and My themes; select it
and **Apply to every page** to bring the look back exactly, also after a restart. Panel titles, games, shelf rules and
sorting, and layouts are not part of a look, so they stay as they are. Widgets added after saving get the look's main
colors. A saved look can be exported and imported like any theme of yours (its exact values only fit the same dashboard).

## The Theme tab

It has five tabs of its own (it reopens on the last one):

- **Themes**: the theme cards, each with a small preview (hover one for its description).
- **Dashboard layouts**: complete dashboards and individual layouts, with previews and install controls.
- **Customize**: the selected theme's colors and shapes with a live preview, the palette (Color palette) or seed color
  (Material You), **Save as my theme** and **Undo my edits to this theme**.
- **What changes**: the parts of the dashboard a theme may restyle.
- **My themes**: your saved and imported themes, with import, export and delete.

The theme tabs have **Apply to this page**, **Apply to every page** and **Reset to the previous look** below them. The layout gallery has its own controls on each card.
**Theme on this page** shows the theme last applied to the page shown.

## Themes

| Theme | Look |
| --- | --- |
| **High Contrast** | Opaque black panels, white text and borders, yellow accents, solid game popups and no page transition. |
| **Retro Arcade** | Deep plum surfaces, amber highlights, outlined toolbar buttons and squared corners. |
| **Big Picture style** | Dark slate surfaces, light blue highlights, bold white titles and outlined controls. |
| **Glass** | Frosted translucent panels with soft light borders, readable text that follows the background, Pill toolbar buttons, a Glass game popup, a slow fade. No tint. |
| **Material You** | Rounded tonal panels in the Material You palette. Colors come from the background (they follow it) or from a **Seed color** (untick **Take the colors from the background**); **Light tone** for light panels. These choices are written to Extension settings > Background > Widget colors. Toolbar buttons, page tabs, shelves and the popup take the palette of the seed at the moment the theme is applied. |
| **Color palette** | A full, readable set of colors from a **Base color** and an **Accent**, dark or **Light theme**. Ready-made palettes: Ocean, Sunset, Forest, Retro, Crimson, Graphite, Sakura (light) and Arctic (light). Text always reaches 4.5:1 on the panels; an accent that would not stand out (below 3:1) is made lighter or darker. |
| **Steam style** | Deep navy panels with a soft gradient, light blue accents, small corners, a zoom on covers and a calm fade. |
| **Xbox style** | Charcoal tiles, a green accent and focus border, bold titles, filled buttons that grow, a pop on covers and a quick slide. |
| **PlayStation style** | Translucent deep blue panels with a faint white border, rounded cards that lift with a glow, Pill buttons and a zoom-in transition. |
| **Epic Games style** | Near-black flat panels without shadows, a bright blue accent, medium corners and minimal effects. |
| **GOG Galaxy style** | Dark gray panels with thin borders, a violet accent, outlined buttons and gentle motion. |
| **Nintendo Switch style** | A dark theme: graphite surfaces, bright text, cyan highlights, Pill buttons and a playful bounce with a cyan glow. |

The launcher styles are only inspired by the colors and shapes of those launchers. They use no logos, artwork, fonts or
sounds.

## Customize and My themes

- **Customize** edits the selected theme: panel, second panel, accent, text, title, border, tint and preview colors; panel
  opacity, corner radius, border width and opacity, tint opacity, gradient, shadow, bold titles; toolbar button style,
  hover and corners; shelf hover effect, cover glow and corners; page transition and its duration. The preview follows at
  once and **Apply** uses the edited values. Invalid colors are ignored and numbers are kept within their limits.
- **Save as my theme** keeps the selected theme, with your edits, under a name (blank: the theme's name with "(mine)";
  names are made unique). Saved themes show in **Themes** (group My themes) and **My themes**.
- With one of your themes selected, **Save changes to my theme** writes your edits (and **Name of my theme**) to it;
  **Undo my edits to this theme** goes back to the saved version (for a built-in theme, to how it comes).
- **My themes > Delete the selected theme** (asks first). Pages that use it keep their look; the page then shows
  "A deleted theme of mine". Built-in themes cannot be deleted.
- **Export the selected theme...** (also a built-in one) or **Export all my themes...** writes a `.json` theme file;
  **Import...** adds the themes of a file (a StartPage theme file, a list of themes or one theme) to My themes, each with a
  new identity and a unique name. Every value is checked on import, so a hand-edited file cannot break a theme.
- My themes are saved with the extension settings (`CustomDashboardThemes`); older settings load with none. They are not
  part of dashboard profiles.

## What a theme changes

Each part can be left out under **Change**:

- **Widget panels**: the panel look of every widget (fill, gradient, border, corners, shadow, title and text, icon,
  chart and highlight colors, hover highlight), and Featured game / game detail sections that have their own look.
  Panel titles, spacing and fonts are kept.
- **Toolbar and page tab buttons** share the theme's style, colors, opacity, corners, outline and hover effect.
  The selected page uses the pressed button color. The theme also applies to a shared toolbar hosted on another page.
  Clear this option to preserve both widgets' button styles when applying a theme.
- **Shelves and game popup**: each shelf's hover effect and glow, cover and card corners, shelf name color and boldness,
  info chip color, and the game details popup of the widget (and a shelf's own popup): fill, corners, border, title,
  label, value and description colors (Glass uses the Glass popup). Shelf contents, sorting and filters are not touched.
- **Page transition**: on one page the page gets its own transition; on every page the global transition changes.
- **Background tint**: a tint in the theme's page color (the shared background when the page uses it). Glass removes
  the tint.
- **Page accent color**: the color next to the page name.

Everything a theme sets is an ordinary option, so any widget can be adjusted afterwards in Edit Mode > Appearance, the
toolbar settings or a shelf's settings.

## Reset and backups

- A dashboard profile named **Before the ... theme** is saved before each theme (Dashboard profiles): applying it brings
  the whole previous dashboard back, also after a restart.
- **Reset to the previous look** puts back exactly the options the last theme changed (and nothing else), also after
  switching pages or saving settings, until Playnite restarts. It also undoes a one-panel look applied after it.
- Older dashboards and profiles load unchanged and show no theme.
- The theme lists have no scroll area of their own, so the mouse wheel over them scrolls the page manager.

## Related

- [Panel appearance](PANEL-APPEARANCE.md): one panel at a time, quick presets, Glass and widget colors.
- [Animated backgrounds](ANIMATED-BACKGROUNDS.md): the Windows 11 window backdrop that shows the desktop through Playnite.
