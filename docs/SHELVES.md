# Game shelves and Most Played

This page covers the shelf editor, ready-made shelves, sorting, grouping, the extra rules and the Most Played widget.
The wildcard pattern fields are explained in [shelf patterns](SHELF-PATTERNS.md), and the hover animations in
[shelf hover effects](SHELF-HOVER-EFFECTS.md).

## Where to edit a shelf

- **Each shelf's settings button** (beside its name, shown when the pointer is over the name) opens the shelf editor in
  a floating panel. Drag it by its edge or resize it; Esc or **Close** closes it.
- **The widget settings window** (Edit Mode > gear on the shelf widget > Widget tab) lists every shelf of the widget
  under **Shelves**. Pick one in **Shelf to edit** to show the same editor there.

Both places edit the same shelf. In Edit Mode, Undo and Revert cover shelf changes like other widget settings.

The buttons along the top of the editor are **Refresh**, **Duplicate**, **Continue in a new shelf**, move up, move down and
**Remove**. Below them are five tabs. The editor opens on the tab you used last, until Playnite restarts.

| Tab | What it holds |
| --- | --- |
| Games | Name, number of games (or all matching games), skip, sort, second sort, group, click and double-click actions, what to show when no game matches |
| Filters | Installed, favorites and hidden switches; sub-tabs with the include and exclude lists for **Platforms**, **Genres**, **Categories**, **Tags**, **Features**, **Completion** status and **Sources**; **Clear filters** |
| Rules | Sub-tabs: **Activity** (never played, inactive, playtime, play count), **Dates**, **Score**, **Patterns** (the wildcard patterns, one field at a time from a list that marks the fields in use) and **Combine** (how include lists combine) |
| Look | Sub-tabs: **Layout** (display style, game titles, cover and card width), **Covers**, **Shelf name**, **Info** (placement and lines), **Info layout** (order, layout, formats, texts), **Info text** (fonts, alignment, the shadow behind the text with its strength and color), **Info background** (color, opacity, padding, corners, and the fade with how much of it fades), **Achievements** |
| Hover | Sub-tabs: **Effect** (details popup, 17 hover effects plus a Custom effect built from fields, copy the hover to other shelves), **Size and movement**, **Timing**, **Other games** (dim, shrink, blur), **Glow and shadow** |

## Adding shelves

Right-clicking a game opens Playnite's own game menu, as in the library (Extension settings > General > Game widgets > **Right-clicking a game opens Playnite's game menu**). Hold Shift for StartPage's menu.

Right-click an empty part of a shelf widget and choose **Add shelf**, or use **Add a shelf** in the widget settings.
In a widget with no shelves, the **Add shelf** button opens the same list. Each choice is only a starting point, and
every option can be changed afterwards:

Recently played, Recently added, Never played, Not played in a while (90 days), Favorites, Installed games, Most
played (playtime), Top rated (user score), Random picks, Recently updated, All games (A to Z).

**Duplicate** adds an independent copy of a shelf below it. **Continue in a new shelf** adds a shelf that carries on where this one
stops, by skipping the games already shown: 200 games, then games 201 to 400, and so on. The **Games** tab says which games
the shelf shows. **Skip** has no effect while the widget skips games already shown in earlier shelves.

Large shelves (80 games or more) build only the covers near the visible part, also in the **Cover grid**, so
**Show all matching games** works for big libraries. Large shelves only build the covers near the visible part, also in a grouped cover grid.

## Sorting and grouping

Sort fields are name, sorting name, last activity, date added, playtime, release date, critic, user and community
score, completion status, random, custom, **recently updated** (when the game's library entry last changed),
**play count**, **installation status**, **favorites**, **developer**, **publisher**, **series**, **platform**,
**source/library** and **genre**. Choose **Ascending** or **Descending** in **Order**. For fields that can hold
several names (developer, publisher, series, platform, genre) the first name in alphabetical order is used; games
without one sort first in ascending order.

**Then sort by another field** orders games that tie on the first field, for example play count and then name.
Random and Custom cannot be the second sort.

Grouping adds headers by last activity, date added, critic, user or community score, library, completion status,
**release year**, **installation status** (Installed, then Not installed), **favorites** (Favorites, then Other
games), **platform**, **genre**, **developer**, **publisher**, **series** and **release decade** (1990s, 2000s, ...).
Games without a release date are grouped under *Unknown release year* at the end; games without a platform, genre,
developer, publisher, series or release date are grouped under *Other games* at the end. **Show group labels**
(Look > Shelf name and group labels) hides the group headers while keeping the grouping order.

## Clicks and empty shelves

On the Games tab:

- **Click on a game** and **Double-click** choose between *Select it in the library* (the earlier click), *Play (or
  install)* (the earlier double-click) and *Nothing*. The play and info buttons on a cover always play and select the
  game. Their entire button area, including the padding, is clickable and does not trigger the cover's click or
  double-click action. The buttons appear above the over-artwork info card and remain clickable when it overlaps
  their position. The same independent button actions apply in Most Played.
- **When no game matches > Show**: *Show an empty cover* (as before), *Show a message* (your own text, for example
  "Nothing installed right now"), or *Hide the shelf*. A hidden shelf still shows in Edit Mode, so you can find and
  edit it, and comes back as soon as a game matches again.

## Rules

All rules are off on existing shelves. Each one narrows the shelf further:

- **Never played only**: no recorded playtime and no last played date.
- **Played within the last N days**: games played recently. **Minimum days since last played**: games not played
  for a while, optionally including never-played games.
- **Minimum / maximum playtime (hours)**: for example 1 to 10 hours finds games you started but did not get far
  in. A maximum of 0 means no upper limit.
- **Minimum / maximum play count**: a maximum of 0 means no upper limit.
- **Minimum / maximum days since added** and **Updated within the last N days**.
- **Released from / up to year**: 0 means any year. Games without a release date are left out while this rule is on.
- **Limit by score**: choose user, critic or community score and a range from 0 to 100. **Also show games without
  that score** keeps unscored games.

Rules apply together with the filters, the installed, favorite and hidden switches, and games carrying the ignore
tag. **Clear filters** also resets every rule.

## Look

- **Use its own cover width** gives a horizontal cover row its own cover width. Shelves without their own width use
  the widget's **Maximum cover width**.
- **Card width** sizes the grid, compact list and wide card styles.
- **Covers**:
  - **Corner radius** for the cover row (10 by default, as before) and for the grid, list and wide styles (square by
    default). 0 gives square corners.
  - **Space around each game** (7 px by default, as before).
  - **Border width** and **Border color** around the artwork.
  - **Use its own cover shape**: width divided by height for this shelf's cover row and grid (for example 1 for
    square box art), instead of the shape set for all shelves in the extension settings. Wide cards keep the shape of
    the background artwork.
  - **Fade games that are not installed**, with their opacity.
  - **Show the play and info buttons on the hovered cover** (cover row).
- **Shelf name and group labels**: show or hide the shelf name, **Show the number of games beside it** (for example
  *Backlog (24)*), **Show group labels**, and **Customize the shelf name text** with size, bold, italic and color.
  Whether the name sits above or beside the shelf is the widget's horizontal labels option.
- **Info placement**:
  - *Below artwork, title on the cover* (the default): the info is under the artwork, and the game title stays on its
    dark strip at the bottom of the cover when titles on covers are on.
  - *Below artwork with the title (nothing on the cover)*: the title moves into the info under the artwork.
  - *Over artwork (card overlay)*: the info card sits on the artwork. Choose **up and down** (bottom, middle, top or the
    whole artwork), **side to side** (full width, left, center, right), the **distance from the edges**, and **Only
    while the game is hovered**.
- **Info and badges**, **Info text** and **Info background** are the shelf metadata options with the size, bold,
  italic and color bar and labelled sliders used by the other widget editors. Besides playtime, last played, source,
  platform, favorite, installation status and achievement progress, the info can list **play count**, **date
  added**, **release year**, **completion status**, **user**, **critic** and **community score**, **genres**,
  **developers** and **publishers**. **Name each line** can be turned off to show "12 h" instead of
  "Playtime: 12 h".
- **Info layout** (Look tab):
  - **Order**: pick a line and move it up or down (the title always comes first; lines that are off are skipped).
  - **Show the info**: one per line (as before), in a row with your own separator (for example ` · ` or ` | `), or as
    chips (small pills with your own color and corner radius). Rows and chips wrap when there is no room; the
    achievement progress stays below them. **Space between lines** sets the gap.
  - **Dates** (last played, date added): short date (as before), long date, month and year, or relative ("3 days ago").
    **Playtime**: hours (12.5 h, as before), hours and minutes, minutes, or automatic.
  - **Most names per list**: genres, developers, publishers and platform names show at most this many, then "+N".
  - **Texts**: your own favorite text and installed / not installed texts, and whether installation status shows
    for both, only installed or only not-installed games.
  - **Reset order, layout and formats** (the text shadow and the fade are reset with **Reset look**).
- **Info text** (Look tab): the text look, and a **Shadow behind the info text** with its **strength** and its own
  **color** (black by default).
- **Info background** (Look tab): the background color, opacity, padding and corners, and the **Fade**: **Fade the
  background in (over the artwork)** with **How much of it fades** (0.6 = over 60 % of it, as before; 1 = all of it;
  0.1 = only at its edge).
- **Achievement progress** (Look tab, its own section; it needs SuccessStory or Playnite Achievements data):
  - **Graphic**: text and bar (the default), bar only, text only, a ring, a ring with the text, ring and bar, a half-circle
    gauge, gauge and bar, five stars, or stars and bar. Graphics with a bar, a ring, a gauge or stars show the text too
    unless **Hide the text** is on (bar only and ring never show it). Ring size also sizes the gauge and stars.
  - **Bar type** (step 25.5; used by every graphic with a bar): a solid bar, a segmented bar (the block that is partly
    reached is drawn partly filled), dots, a thin line with a marker, or one block per achievement (grouped when a game
    has more than 120), or five stars (three times the bar height, so a ring can have stars). Segments/dots count and gap are adjustable. Looks saved with the older combined styles
    (segmented bar, dots, thin line, one block per achievement) become text and bar with that bar type.
  - The progress options use the same editor as every other widget: **Bar** and **Ring, gauge and stars** sections that
    show only when the graphic uses them; the ring can have its own colors, fill effect and animation, with copy buttons
    between the bar and the ring.
  - **Fill effect**: solid (the default), a gradient to a second color, stripes, glossy or glow; optional percentage
    inside the bar (8 px or taller) and an outline around the track.
  - **Animation**: none (the default), fill in or fade in when shown, a pulse when complete, or a shimmer, with its
    length. Pulse and shimmer keep redrawing while shown (stopped when the game leaves the screen); all animations
    follow the shelf's Windows animation preference.
  - **Text**: your own text with `{unlocked}`, `{total}`, `{percent}` and `{remaining}`, ready-made formats
    (*Achievements: 12/40 (30%)*, *12/40*, *30%*, *12/40 · 30%*, *28 left*, *12 of 40 unlocked*), a different text
    when every achievement is unlocked (for example *Completed!*), text size, bold and an own text color.
  - **Bar and ring**: the bar below, above or beside the text, its height, corner radius and width (0 = full width);
    the ring's size and thickness and whether it shows the percentage (a check mark when complete).
  - **Colors**: the theme's colors (as before) or your own progress and track colors, and another color when every
    achievement is unlocked (used for the bar, ring, text and trophy).
  - **Trophy and when to show**: the trophy, only when complete, its size; hide the progress at 0% or when complete.
  - **Reset achievement progress** brings back the text line and the theme's 5 px bar.
- **Use this look on** copies the Look tab, the click actions and the empty-shelf choice to the chosen shelves: **the
  other shelves of this widget**, **every shelf on this dashboard page** (the default: every Shelves widget on the page) or
  **every shelf on every dashboard page** (not the names, rules or hover). It says next to the button how many shelves
  it copied to. **The Most Played widget** is a choice too; it keeps its headings and badges. With
  **Also Most Played** on (the default), the two *every shelf* choices copy to it too. **Reset look** puts them back to their defaults.

## Banner stack

**Look > Layout > Display style > Banner stack (flip through)** shows one large banner with the next games peeking out
behind it. It uses the background image (else the cover) and the game logo from Extra Metadata, else the title.
**Add shelf > Continue playing (banner stack)** makes one with the last played games, when they were played and the playtime.

- **Flip** with the arrows on the hovered banner, the mouse wheel, or left and right on the keyboard or a controller. Clicking
  a banner behind brings it forward; only the front banner reacts to the click and double-click actions.
- **Options**: largest width, shape, corners, how many banners show behind (0-6), on which side, how far, how much smaller and
  darker each one is, logo and its height, arrows, mouse wheel, and flipping by itself every few seconds (off by default; it
  waits while the pointer or keyboard is on it and while Playnite is in the background).
- The banner shrinks to fit the widget. The info lines always sit over the picture. The Hover effects are not used, the details
  popup is. With grouping, every group gets its own stack.
- Most Played has the same style, one stack per timeframe.

## Widget options

In the widget settings window, under the shelf list:

- **Place the shelves**: at the bottom (default), at the top, in the middle, or filling the widget.
- **Space between shelves**: 0 to 100 px.
- **Skip games already shown in shelves above**: when it is on, each shelf's own skip count is ignored.
- Horizontal labels, titles on covers, installed indicators and maximum cover width, as before.

**Game details popup** (step 25.7): **Show the game details popup when hovering a game** turns the popup on or off for
every shelf of the widget (a single shelf can also turn it off: its settings, **Hover** tab). **Behind the details**:
**Trailer (over the background image)**, as before (the trailer comes from the Extra Metadata Loader extension when
the game has one), or **Background image only** (no video is loaded or heard). **Background image opacity** (0.3 as
before) and **Video volume** (trailer only) sit beside it. Older widgets load with the trailer, as before.

**Popup settings** (step 25.12): in each shelf's own settings window (the button beside its name), **Popup** tab. Its first
setting, **Show the game details popup when hovering this shelf's games**, turns the popup on or off for that shelf (the
rest of the tab is enabled only when it is on). Without
its own settings the tab edits the widget's popup (said above the editor), used by every shelf without its own; **This
shelf has its own popup settings** starts from a copy, changed only for that shelf. The widget's gear in Edit Mode only
has what applies to the whole widget (**Layout**, **Covers**). Older widgets keep the earlier popup: logo or title,
source, features, time played and last played, right of the game, the trailer over the faded background image.

| Tab | Options |
| --- | --- |
| Content | Which parts show and their order (logo or title, description, source, platforms, genres, tags, features, categories, developers, publishers, series, time played, last played, play count, release date, date added, completion status, scores, achievements, HowLongToBeat times, installed); logo or title and logo height; the cover left, right or above and its width; description lines; names per list; labels; Playnite's or StartPage's time and date formats |
| Achievements | **Same look as the shelf** (the shelf's achievement progress look), or the popup's own look in the shared progress look editor (graphic, bar type, ring, colors, text, trophy) |
| Size and position | Width; height (same as the cover, fixed, fit the content up to a height); opens right, left, above or below; distance; padding; content taller than the popup: **Scroll** (move the pointer onto the popup, which stays open while the pointer is over it), **Scroll by itself** (speed) or cut off |
| Timing | Open delay, close delay, open animation, fade between games, Windows animation preference, trailer delay |
| Background | Trailer over the image, image only, Glass (blur and tint) or color only; background image or cover; image opacity and fade; micro trailer, volume, trailer opacity, repeat; **Steam trailer** when the game has no trailer file (streamed; newest ones downloaded once as an option; high quality); **overlay behind the text** (over the whole popup or as a card behind the details; color, opacity, fading in from a clear edge and how much fades, card padding and corners, like the shelf's info background); theme or own fill, corners, border, shadow |
| Frame | Theme fill, or a solid / linear / radial gradient fill (colors, opacities, angle); corner radius; border width, color, opacity, two-color gradient border and its angle; shadow (color, blur, distance, direction, opacity); glow (color, size, opacity); lines under the logo or title and between the details (color, width) |
| Text | Font; size, bold, italic and color for the title, labels, values and description; title alignment; space between lines and after labels; text shadow with its color and opacity |

Performance: StartPage plays the trailer itself (Extra Metadata Loader's `VideoTrailer.mp4` / `VideoMicrotrailer.mp4`,
else the Steam trailer) only once the pointer rests on a game, with one player for the popup, stopped when it closes.
The image, cover and logo are decoded at the size shown and the last 24 are kept; achievements and HowLongToBeat times
are read in the background once per game per minute. With dashboard diagnostics on, each popup build logs its time
(`Shelf popup details`) and each Steam lookup its result (`Shelf popup trailer`).

## Most Played

Most Played settings are shared by every Most Played widget (gear > Widget tab). It has the same options as a
game shelf, apart from sorting, grouping and the shelf name. The tabs are **Timeframes**, **Filters**, **Rules**,
**Display**, **Look**, **Hover** and **Popup**.

On **Timeframes**, each row is one timeframe:

- **Timeframe**: last 24 hours to last 5 years, all time, **this week**, **this month**, **this year**, or a
  **custom number of days**.
- **Heading**: your own heading text. Leave it empty to use the timeframe's name. Consecutive rows with the same
  heading are shown together.
- **Rank by**: playtime or number of sessions.
- **Games**: how many games the row shows (1 to 50). **Skip**: how many of the top games to pass over first.
- Use the arrows to reorder rows, **✕** to remove one, and **Add timeframe** to add one. The widget no longer adds an
  empty row by itself.

Timeframes other than *All time* use GameActivity sessions. *All time* uses Playnite's recorded playtime or play
count, and leaves out games with none.

**Filters** and **Rules** are the shelf ones (installed, favorites, platforms, genres, tags, playtime, scores, name patterns, ...)
and apply to every timeframe before the games are counted. Hidden games follow the option on Timeframes.

On **Display**:

- **Headings**: show or hide the timeframe headings, the line under them, their alignment (left, center, right), and
  **Customize the heading text** with size, bold, italic and color.
- **On the covers**: **Playtime or sessions in the timeframe** (a badge such as *12.5 h* or *8 sessions*, following
  the row's Rank by), **Rank** (#1, #2, ...), badges for installed and not installed games, and titles on covers.
- **In the widget**: position (top, middle, bottom) and a message when no game matches.
- **Clicks**: the same click and double-click actions as shelves.
- **Reset display** restores the defaults of this page.

**Look** is the shelf Look tab: display style, covers (width, corners, border, spacing, own shape, fading, buttons), info
lines with their placement, order, formats, text and background, and achievement progress. Specific to Most Played:

- **Horizontal cover row** fits all games into the widget, up to the maximum cover width in the extension settings,
  leaving room for the info below. **Use a fixed cover width** turns the fitting off; the row then scrolls.
- **Wrapping cover grid** and **Compact list** put the timeframes below each other; **Wide artwork cards** scroll sideways.

**Use this look on** and **Use this hover on** copy the Most Played style to every shelf on this dashboard page or on every
page; the shelves keep their names, game count, group labels, empty-shelf choice, filters and rules. The other way round,
choose **the Most Played widget** in a shelf's own Look or Hover tab. Each press copies once; later changes are not linked.

**Hover** is the shelf Hover tab. The default is *Classic* growing from the center, which is the earlier 5% zoom.
**Popup** has the shelf popup options, only for Most Played. It needs *Show game details* in the extension settings.
Covers, clicks and hover options saved by earlier versions are kept.

## Performance notes

- Changing how a shelf looks (style, widths, covers, info, badges, hover, name, clicks, empty-shelf choice) never
  queries the library again. Only options that change which games are shown refresh the shelf.
- Opening a shelf editor no longer refreshes the shelf: its number boxes write their values back when they appear,
  and a value that did not really change is now ignored.
- Large shelves (80 games or more, for example **Show all matching games** on a big library) are filled 40 games at a
  time with a progress bar (*Loading games... 120 of 2400*), so Playnite keeps responding. A query that takes longer
  than 0.4 s shows *Finding games...*. Large cover rows and compact lists only build the covers that are on screen
  and build the rest while you scroll; smaller shelves are unchanged.
- *Skip games already shown in shelves above* collects the earlier shelves' games once per refresh, instead of
  checking every earlier shelf for every game.
- Random shelves shuffle with their own random generator, so several random shelves refreshing at once can no
  longer interfere with each other.
