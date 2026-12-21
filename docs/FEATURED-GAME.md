# Featured game widget

Enter StartPage Edit Mode, select an empty panel and add **Featured game**. Open **Appearance > Featured game settings** to configure it.

## Selection

- **Pinned game:** click **Choose pinned game...** and search your library. A removed/missing pinned game shows a prompt; it is not silently replaced.
- **Last played / Recently added:** automatically choose the latest matching game.
- **Random game / Random favorite:** choose a matching game and keep it on page revisits. Click **Another game** to choose a different one when alternatives exist.
- **Selected library game:** follow the game selected in Playnite's library.

Automatic sources can restrict results to installed games and include/exclude hidden games. Explicit pins ignore these automatic filters.

## Presentation and actions

Each instance has its own artwork, content and formatting settings. Choose background or cover artwork (background falls back to cover), image opacity and an overlay color/opacity. Choose description length, title/text size, content width/alignment and optional custom text colors. Theme colors are used until customization is enabled. All color fields use color pickers.

Optional metadata includes playtime, last played, source name/icon and achievement progress. Achievements come from the provider selected in StartPage settings; missing provider data is omitted.

Enable **Play / Install** and **Open in library** buttons as needed. They use Playnite's native actions. Game actions are disabled while editing the dashboard layout. Descriptions preserve HTML formatting by default using the same Playnite control as library descriptions. Under Description, disable **Preserve HTML formatting** to use plain text instead. **Show description images** controls embedded images independently. Set description length to **0** to show the full description; positive limits count text rather than HTML tags. Existing scrolling and automatic scrolling settings also apply to formatted descriptions. HTML/CSS support follows Playnite's library renderer.

Settings persist with the widget, including dashboard profiles and independent copies. Pinned IDs refer to the current library; reselect a missing pin when importing a profile from another library. Reset featured game settings restores the defaults without changing the panel appearance.


### Metadata formatting

Expand **Metadata formatting** for independent text size, text color and icon size. By default, metadata matches the description text size/color, and icons match the effective metadata text size. Font and icon sizes apply even when custom colors are off.

Uncheck **Use the same size as description text** to use the metadata size field. Uncheck **Use the same color as description text** to choose a separate color (enable **Use custom metadata color**) or retain theme colors. Uncheck **Match icon size to metadata text** to set icon size independently. When matching description color, metadata follows its theme color until custom text colors are enabled.

Under **Artwork and text**, horizontal and vertical content position controls place the title, description, metadata and actions at any of the nine top/center/bottom and left/center/right combinations. The default remains bottom-left.

## Default preview when no game is hovered/selected

When the configured preview source has no matching game, the widget uses the first matching game from the current dashboard's Game Shelves, in dashboard/shelf/display order. If there is no usable shelf game, it uses a random matching library game. The fallback is shared and cached so matching game widgets stay synchronized and do not reshuffle or scan the library on every refresh. Shelf loading/reordering updates previews when its first game becomes available.

Normal hover/selection and keep-last-hovered behavior still take priority. Hidden/installed filters apply to fallbacks; random-favorite mode still requires favorites. Explicit pinned games remain explicit. If the library has no eligible game, preview widgets remain empty instead of showing a hover instruction.

## Editor pages and more options (step 25.3)

The Featured game settings are split into pages like the shelf editor: **Game**, **Content**, **Text**, **Artwork**, **Sections** and **Scrolling**. The editor reopens on the last page used. Every new option is off or neutral, so existing widgets look the same.

**Game**

- New sources: **Most played**, **Top rated** (by user, critic or community score), **Recently updated** and **Random game never played**.
- **Choose among the first N games**: sorted sources (last played, recently added, most played, top rated, recently updated) pick from their first N games; **Another game** moves to the next one.
- **Change the game every N minutes** (0 = never): random sources pick again and sorted sources move through their first N games. It pauses while the page is hidden or in Edit Mode.
- **Favorites only** for automatic selection.
- **When no game matches**: a game from the shelves or a random game (as before), a message of your own, or nothing.
- **Game widgets on this page**: **Use this game source on every game widget** and **Use this text look on every game widget** copy this widget's source or text look to the Featured game and Game: widgets on the same page.

**Content**

Use the **Description**, **Activity & details**, **Library & scores**, **Links & buttons**, and **Similar games** subtabs.

- Description: show the description, the notes, or one when the other is empty, and an optional heading.
- Activity: play count, completion status, favorite, installed/not installed and date added, plus every option of the shelf's achievement progress through the shared progress look editor (step 25.4: also bar position, complete text, text size/bold/color, corners, width, ring thickness and percent, segments, track outline, gradient color, animation length, trophy and hiding at 0% or 100%).
- Game details: series, age rating and region. Library information: library, last played, playtime, play count, favorite, last updated and installation folder.
- Scores as a number, out of 100, out of 10, stars or a bar with its own color.
- Links as buttons, text links or chips, with website icons, a limit, and a name filter that also sets their order (for example `Steam, Wikipedia`).
- Buttons: add/remove favorite, open the installation folder, open the manual, open the first link, and Another game; theme buttons, flat text or pills with their own colors and corners; symbols, text size, button size, spacing, alignment, one per row and your own Play/Install/Library labels.
- **Similar games**: covers of the games that share the most series, developers, genres, publishers, tags, categories, features or platforms with the shown game. Choose what to match, how many, installed only, cover width and corners, names, mixed order, and whether a click shows the game in the game widgets, selects it in the library or plays it.
- **Suggestions from**: your library, the store, or both. Store suggestions come from Steam's "More like this" page and GOG's recommendations for games imported by Playnite's Steam or GOG library (Epic and other stores have no public list). Games you already own show as your games (or are left out); the others carry a store label and open their store page. They need an internet connection and are kept until Playnite restarts. Steam has no public API for similar games, so its list is read from the Steam store page and can stop working if Steam changes that page; the editor explains this, and a short line under store suggestions on the widget says where they came from (turn it off with **Show where store suggestions come from on the widget**).
- **Group the games by** library or store (Steam, Epic, GOG... and "Steam store"/"GOG store" for store suggestions) or by platform, with a heading and count per group. **Games per group** (0 = no limit) gives each group its own limit, for example 5 per source; the heading then shows "5 of 12" when a group has more matches, and **Number of games** no longer limits the whole list.
- **Filters** (laid out like a shelf's Filters page: one section per list with Include and Exclude, type a name and press Enter, Ctrl+Delete removes it, and a line showing what is included and excluded): include or exclude platforms, genres, categories, tags, features, completion statuses and sources, plus favorites only. A game must match every list with ticked items, exclusions always win, and **(None)** means games without a value. The filters apply to your library games, including store suggestions you own.
- Every section heading can be renamed (empty hides it).

**Text**

- Title: bold and italic, alignment, a line limit, the game's **logo** instead of the title (Extra Metadata Loader's `Logo.png`) with its largest size, and a line under the title with release year, platforms, developers, genres and series.
- Section headings: size, color, bold, italic, capital letters and a line under each heading.
- Fields: one per line (as before), in a row with a separator, or chips; name each field or not, bold names, date and playtime formats, and the most names per list (`+N`).
- Text alignment and a text shadow (strength, softness and color) for text over artwork.

**Artwork**

- **Artwork**: background, cover, icon, logo, **trailer** (Extra Metadata Loader's `VideoTrailer.mp4`/`VideoMicrotrailer.mp4`, muted or with volume, repeated, after a delay). When a game has no downloaded trailer, Steam games stream their Steam trailer (**When no trailer is downloaded, play the game's Steam trailer**, on by default). Games added manually or from other stores count as Steam games when Extra Metadata Loader matched them to a Steam app. Steam's store API lists the trailers; StartPage plays the trailer's MP4 (with sound, 480p, or the best quality with **Steam trailers in high quality**). The newest trailers only have a short clip (microtrailer) to stream; **Download the full trailer when Steam only streams a short clip** (off by default) downloads their full video once into StartPage's cache (15-35 MB each, newest 40 kept, no sound). **Keep the artwork visible behind the trailer** is off by default: the still artwork hides as soon as the trailer shows. **When the trailer ends, go back to the artwork** (for trailers that do not repeat, off by default) fades back to the still artwork instead of keeping the last frame; the trailer plays again when the game changes or the page is shown again. **Show video controls when the mouse moves over the trailer** (step 25.6, off by default) adds play/pause, restart, a seek bar with the time, mute and volume that appear on mouse movement and fade out after a few seconds (see [Utility widgets](UTILITY-WIDGETS.md#trailer-video-controls-artwork-and-featured-game)). In Edit Mode the widget says when a game has no trailer and only the still image shows or a **slideshow** of the background, cover and description images.
- Position, zoom, blur, corner radius, black and white and mirror.
- Overlay: even, fading from any side, or darker edges.
- Slow zoom, pan, or pan and zoom with cycle length and amount; a fade, slide or zoom when the game changes. Both follow the Windows animation preference unless **Play movement and changes even when Windows animations are off** is on.
- Click and double-click on the artwork: select the game in the library, play it, or nothing.

**Sections → Layout** controls automatic spacing and custom positioning. In **Sections → Appearance**, choose **Shared appearance** or an individual section under **Style target**.
