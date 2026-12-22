# Step 25.15 · Give Playnite Desktop a Fullscreen-style launcher

The goal is to let users configure a Desktop launcher with the density, artwork, layout and interaction they like in Playnite Fullscreen. This audit covers all four installed Fullscreen themes. It compares their manifests, XAML and theme options with StartPage's current widgets and Desktop integration.

## Start with a layout

Open **Manage dashboard pages > Theme > Dashboard layouts > Launcher layouts**. Choose **Add this page** to try one alongside your current dashboard. Each Home layout has a separate Game filters row and an editable Game spotlight behind a shelf or carousel. Use the game count dropdown to set a limit per list or shelf, or choose **Games: default** to restore each widget's own limit.

| Layout | Browsing behavior | Reference |
| --- | --- | --- |
| Home - Console | A top row of square games with the current game's background, logo or title and actions below. | PS5 Experience |
| Home - Cinema | Portrait covers across the bottom and an optional delayed, muted local trailer behind the game information. | Aniki ReMake |
| Home - Vertical library | A left column of covers with the current game's spotlight on the right. | Solaris |
| Home - Cover gallery | A wrapping grid with dashboard filters and search. Open a cover for details and actions. | Default |

### Build your own

In **Edit Mode > Add widget > General**, select **Page tabs**. Place the widget above your games or in a side panel. Tabs follow the dashboard's page order and hidden-page rules. Use the mouse wheel to scroll a long horizontal strip.

Open the widget editor to choose horizontal or vertical placement, show icons, and set bold or italic text. Type a value in **Tab text size** or move the slider. Under **Button layout**, set width and height to zero for automatic sizing, or enter fixed dimensions for equal buttons. Adjust padding, spacing, corner radius and border width. Choose **Theme** for Playnite's native buttons, or choose **Flat**, **Filled**, **Outlined** or **Pill**. Hover effects include Grow, Lift and Glow. You can show icons alone, place labels under icons, and customize each page's button color and label without renaming the dashboard page.

In the theme editor, **Toolbar and page tab buttons** applies the same style to both widgets. The selected tab uses the toolbar's pressed color. Applying a theme switches tab text to the theme color. Enable **Use separate hover and selected text colors** to customize these states again. Individual page overrides stay in place. Each Page tabs widget saves its own style.

The Home layouts include this widget. For an earlier page, turn off **Show fixed page tabs** before adding the widget, or refresh its starter with **Update this page from its starter**. Refreshing replaces the starter layout and creates a backup.

In Edit Mode, choose **Add widget > Library**. Open the widget settings to adjust the layout.

- **Game filters** puts a separate row of dropdowns and search above a shelf, beside a carousel or anywhere else on the page. The four Home layouts include it. Add it manually to existing pages to keep your layout.
- **Fullscreen layers** (under **Add widget > General**) puts any widget in the background and lets you place other widgets on top of it. It starts empty. See [Build a layered area](#build-a-layered-area).
- **Fullscreen game browser** combines the game selector and presentation. Choose the top, bottom, left or gallery arrangement. Use the mouse wheel to browse a horizontal row. Double-click a cover or press Enter to open details. Back or Esc returns to the browser. Play and Install use the selected game.
- **Game carousel** places just the selector in a panel. Choose a starting filter, sorting, game limit, portrait or square shape, size, spacing, selection color, hover selection and centering. Optional local search narrows the carousel further. Search runs before the limit, which defaults to 100 and goes up to 500.
- **Game spotlight** follows the dashboard selection. As the background of a shelf (**Fullscreen layers**) its text and buttons also follow the game you point at, and stay on it when the pointer leaves the shelf, so you can reach the buttons. With extension settings > game widgets set to follow only the selected game, pointing does not change it. Place one beside or below a carousel, or pair it with another widget that uses **Show it on the dashboard**. Adjust text color and size, backdrop shade, logo, metadata, description, buttons and trailer delay. Existing game detail widgets set to **Selected game** can join the same layout.

The [Fullscreen application view model](https://github.com/JosefNemec/Playnite/blob/master/source/Playnite.FullscreenApp/ViewModels/FullscreenAppViewModel.cs) coordinates the current game, details and filters. StartPage uses its own dashboard selection for the equivalent interaction. The installed Fullscreen XAML templates and their helper controls depend on their host. The Desktop layouts use the Playnite library and StartPage widgets. They do not execute Fullscreen theme XAML or provide add-on-specific features such as the PS5Core store and feeds.

The spotlight reads the game's background and cover from Playnite. Local ExtraMetadata files under the game's ID can supply `Logo.png`, `VideoMicrotrailer.mp4` or `VideoTrailer.mp4`. Missing media falls back to the available artwork or title. Previews stop when the selection changes, the widget leaves view or a game starts.

### Build a layered area

1. Open **Edit Mode**. In an empty panel, choose **Add widget > General > Fullscreen layers**. A dashed outline marks the layered area, and the bar at its top shows the size in pixels and the background widget.
2. The background is edited first. Add the widget you want behind everything, such as an image, game artwork or the Game spotlight. **Background settings** opens its settings.
3. Choose **Edit widgets on top**. An empty panel now covers the whole background. Split it into rows and columns, drag the dividers and add widgets where you want them. Leave a panel empty to show the background there. Clicks in empty panels reach the background when you leave Edit Mode.
4. Choose **Edit background** at any time to return to the background.

**Arrange** in the bar places the widgets on top for you: a bar at the top or bottom, a column on a side, a card in the middle, the four corners and more. Your widgets are kept, and an arrangement is available when it has room for all of them.

**Layer settings** also sets the look:

- **Shade** puts a color between the background and the widgets so text stays readable. It can cover everything, fade in from one side or darken the edges.
- **Blur** and **Rounded corners** change only the background.
- **Space around the edges** keeps the widgets on top away from the border of the area.
- **Show only while the mouse is over the area** leaves just the background visible until you point at it or move to it with the keyboard.

To use a widget you already have as the background, right-click it and choose **Layers > Place widgets on top of this one**.

**Layer settings** shows the size of the area and sets how the background is placed. By default, widgets on top can use the whole area. You can also keep a clear area at one end that no widget covers, as the Home layouts do. Edit Mode then shows the panels side by side and you drag the divider to set the size of the clear area. **No layers** returns to a normal split. The same menu has options to use the first or last panel of an existing row or column as the background.

For a launcher, use a Game spotlight as the background with **Keep the spotlight on a game in this group's shelves** enabled, and place a Game shelf on top with its single-click action set to **Show it on the dashboard**.

For an existing Fullscreen game browser, right-click its panel in Edit Mode and choose **Split Fullscreen browser into layers**. This creates a carousel and a separate spotlight using copies of the browser settings. The selector keeps its top, bottom, left or gallery arrangement. Replace it with Game shelves if you prefer. Set the shelf's single-click action to **Show it on the dashboard** and enable **Keep the spotlight on a game in this group's shelves** for automatic selection. Use Undo to restore the original browser.

### Filter a dashboard

Put **Game filters** above two Game shelves. Set the first shelf to show recently played games and the second to show unplayed games. Choose **Installed** in the games dropdown and select a platform. Both shelves now show installed games for that platform while retaining their separate rules, sort orders and limits.

Use **Games: default** to choose how many games to show per shelf or list. Pick a preset or type a number from 1 to 500 and press Enter. The count applies after matching and sorting, so each shelf can show different games. It can raise or lower the saved limit. Choosing **Games: default**, pressing **Reset** or removing the filter restores the widget's own limit. With multiple active count controls the smallest number wins.

In the widget editor, **Games per list** toggles the count control. **Starting count** sets its initial value, with zero meaning each widget's original size. The count affects shelves, carousels, browsers, game lists and supported game rankings. Aggregate statistics and single-game widgets keep their usual scope. When a count is active the library list shows each game once across Favorites, Recent and the remaining groups.

The widget editor lets you change dropdown width and choose which controls to show. Games, platforms, sources, genres and name search appear by default. You can also enable categories, tags, features and completion status. Games offers all games, installed, uninstalled, favorites, played and unplayed.

Selections work together, including across multiple filter widgets. **Reset** clears just that widget. Removing or hiding it stops its filters. Layouts save the control settings. Live selections stay with the widget during use and leave Playnite's main library filters alone.

Game lists, shelves, carousels, random picks, game shortcuts and statistics use the shared filters. A pinned detail panel can be empty if its game falls outside the selection. StartPage can filter the games it passes to integrations. Independent third-party panels and totals supplied by Playnite Wrapped may still describe the full library.

## Installed Fullscreen themes

| Theme | What shapes its appearance | What StartPage can offer |
| --- | --- | --- |
| **Default 1.0** | Spacious cover browser with an artwork backdrop, a header for filter presets and status, and a footer for game actions, search and filters. Game details open in a dedicated view. | Assemble this with a cover shelf, game-driven background, clock and two toolbars. Add a shelf-scoped filter selector and a footer that can combine actions for the current game with input hints. Battery status is an optional header item. |
| **Aniki ReMake 3.6.0** | User-adjustable top and bottom bars, optional side information, cinematic focused-cover effects, artwork shading and delayed trailers. Its settings also expose alternative details layouts and independent visual, color and sound packs. | Reuse the background, gradients, shelf styling, details widgets and trailer controls. Add independent header/footer visibility and opacity, a preview shown after the current card settles, and a details layout the user can launch from that card. Theme presets could expose the matching StartPage settings together while keeping them independently editable. |
| **PS5 Experience 1.1.1** | Horizontal home and folder carousels, a large game-art backdrop, separate Games, Library and Media sections, and an editable welcome hub with widget presets and ambient settings. Its main view binds extensively to the installed PS5Core add-on. | Extend the existing PlayStation-style starter with a configurable rail, text or icon page tabs, and optional collection shortcuts. Use ordinary StartPage pages for a game home, library and media or widget hub. The generic layout needs no PS5Core dependency and can use each user's own artwork. |
| **Solaris 1.3.12** | Horizontal and vertical layouts, adjustable main and details scaling, optional status and filter indicators, selectable cover treatments, and separate artwork and trailer options. The theme also offers profile, intro and lock-screen presentation. | Offer horizontal, vertical and grid browse arrangements built around the same game and filter state. Expose cover density, independent sizing for browse and details, and optional status and profile widgets. Existing startup intros and dashboard media can cover the welcome presentation. A simulated lock screen would be a separate feature. |

## Set up a launcher on Desktop

Open **Manage dashboard pages > This page > Fullscreen-style launcher**. Choose the options for this page and select **Done**. **Cancel** restores the previous page settings. Existing pages inherit the usual Desktop presentation until you enable overrides.

- **Hide window title and buttons** replaces the caption controls with a Library exit. **Auto-hide the Playnite sidebar** gives the shelf more space. Move the pointer to the sidebar edge to reveal it. Leaving the page restores your usual StartPage window preferences.
- **Remove outer dashboard padding** lets the layout reach the edges of the available content area. Panel spacing stays adjustable under Page layout.
- **Show fixed page tabs** places a strip outside the editable layout. Choose **Place navigation on the left** for a vertical list. Hidden pages follow the same rules as the toolbar selector.
- **Show keyboard and controller hints** adds a footer. Keyboard and gamepad input switch the displayed bindings. Focus a game for activation and game actions. Configure the text size and background opacity of the tabs and footer together.
- **Center focused games** scrolls horizontal shelves toward the focused card during keyboard and gamepad navigation. The first and last cards stop at the available scroll limits.

Use **Dashboard layouts > Individual layouts > Pages to use** to preview and add any of the four Home layouts individually. Newly added **PlayStation style** pages also use focused-card centering, their own backdrop, no outer padding and input hints.

Page profiles carry these presentation options. The global sidebar and title-bar settings continue to belong to the window. Refreshing a starter page preserves the page's launcher preferences.

## Related controls

- Start with **Theme > Dashboard layouts > Launcher layouts > PlayStation style** for square tiles, game-driven artwork, a header and game details. The **Nintendo Switch style** starter demonstrates a simpler centered rail. Pages, shared toolbars and profiles already support building a multi-page launcher. See [Dashboard themes](DASHBOARD-THEMES.md) and [Dashboard pages](DASHBOARD-PAGES.md).
- Mix cover rows, wrapping grids, compact lists and artwork cards with the searchable Game library list. Use **Show it on the dashboard** to update game details and reserve a dedicated Play button or double-click for launch. Existing navigation can route focused games through the dashboard's hover handling. See [Shelves](SHELVES.md) and [Game detail widgets](GAME-DETAIL-WIDGETS.md).
- Let the dashboard artwork extend across the available window, hide the top bar, and hide or auto-hide the native sidebar. A dashboard toolbar can supply the window controls. These settings are currently window-level and live outside dashboard profiles. See [Sidebar and top bar](SIDEBAR-AND-TOP-BAR.md).

## Design priorities and remaining opportunities

| Order | User control | Implementation boundary |
| --- | --- | --- |
| 1 | **Immersive dashboard presentation.** Per-page settings for native chrome visibility, edge-to-edge artwork, and optional header/footer. The user can choose what appears in each bar and keep a way to restore the normal window. | Reuse existing Desktop chrome, toolbar and page settings. Start with behavior scoped to the open dashboard, restore the previous chrome when leaving it, and keep the restore action reachable by mouse and keyboard. Validate Default and FusionZ before expanding theme coverage. |
| 2 | **Configurable game rail.** Choose card aspect ratio, size, spacing and alignment. Offer a centered focused card and an optional edge peek, with a choice of when focus, click or pointer hover updates the backdrop and game info. | Extend the existing shelf and its focus path. Use one current game for artwork, details and actions, preserve the current shelf behavior by default, and use the existing artwork debounce. A trailer preview should start only after focus settles and cancel on a game or page change. |
| 3 | **Browse pages and collections.** Place a row of named tabs or a vertical navigation strip, with links to dashboard pages or filters. Support switching among shelf arrangements while retaining the current game if it is still visible. | Reuse dashboard page switching and the shelf rules. The installed SDK exposes stored filter presets. Verify which rules can be evaluated locally before wiring selectors to dashboard shelves, so using one leaves Playnite's library filter alone. |
| 4 | **Game actions and input hints.** Place a configurable strip for Play, Install, Details and Options with the key or button that currently applies. Set its position, density and visibility independently of the header. | Reuse game action widgets and the bindings from step 25.14. A dashboard details panel or page can use the current game. Existing Playnite actions can still open their native UI. |
| 5 | **Optional presentation details.** Add a battery indicator, filtered game count and optional user-supplied navigation and confirmation sounds. Offer visual presets for a cover browser, a cinematic rail and a split library. | Keep these opt-in. StartPage already has backgrounds, transitions and per-widget appearance, so presets should reuse those settings. Review trailer and audio behavior with reduced motion, rapid browsing and games running. |

The browser includes inline trailer previews. The separate Game filters widget uses Playnite library metadata. Saved Playnite filter presets, status indicators and sound packs remain candidates for later work.

## Desktop boundaries and verification

StartPage controls its dashboard contents directly. It can adjust some surrounding Desktop chrome through the existing integration, and the available template parts vary by Desktop theme. Playnite's library toolbar, native dialogs, window behavior, and Fullscreen theme hosts belong to Playnite. A matching experience inside StartPage is feasible. Applying the same design throughout Desktop would require compatibility work with Desktop themes and belongs in step 26.14.

The comparison used installed theme files and the Fullscreen application source. The Desktop widgets were rendered in a WPF fixture with sample data. The automated checks cover selection, filters, details, starter application, settings and profile persistence. Live Playnite theme compatibility, hardware controller input and monitor scaling still need verification.
