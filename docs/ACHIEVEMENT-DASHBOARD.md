# Achievement dashboard

StartPage offers its own configurable achievement widgets alongside the widgets supplied by PlayniteAchievements. They share the selected provider's achievement data, while keeping their presentation and game targets independent.

## StartPage achievement widgets

Enter Edit Mode and choose **Add view > StartPage**:

- **Achievement progress cards**: a wrapping card gallery or vertical rows with progress rings, bars, both, or neither.
- **Achievement finish next**: incomplete games ordered by fewest remaining achievements by default. Change the sort or narrow the list with minimum progress and maximum remaining achievements.
- **Game achievements list**: individual locked/unlocked achievements for the selected, hovered, hovered-or-selected or pinned game(s), with icons, descriptions and unlock dates.
- **Achievement goals**: pin games and set an individual target percentage for each. A target is reached when the current unlocked percentage meets it. These goals do not change the provider's pins or Playnite completion status.

Open **Appearance > Achievement widget settings**. Each instance independently controls content/filtering, maximum games (0 means all), layout, card/artwork size, title/detail sizes, B/I styling, text alignment, visible title/count/percentage/remaining fields, ring size, bar/ring thickness, spacing, padding, rounded corners, border width, background opacity and colors. Text colors have inline pickers beside size/style; other palette colors are inside collapsed **Colors** sections. Text uses the theme by default, with optional separate title/detail colors. The progress accent changes when a game is fully unlocked or its goal is reached.

In **Achievement goals > Appearance > Achievement widget settings > Game source**, choose **Selected library game**, **Hovered StartPage game**, **Hovered game, otherwise selected game**, or **Pinned games (saved goals)**. Selected/hovered modes follow the same context as artwork widgets and use the shared shelf/random fallback when no game is available. Set the default target percentage for these dynamic games; a saved per-game target takes priority. Source changes update from cached achievement data without waiting for the ten-second poll. Existing goal widgets keep pinned mode by default.

Expand **Goals** in the Achievement goals settings, choose **Add game goal**, search for a game and enter its target percentage (1 to 100). Remove individual goals with **Remove goal**. A game with no available achievement data is omitted; missing data is never shown as a fabricated 0% result.

The built-in **Achievement dashboard** starter arranges progress cards and finish-next rows beneath the toolbar. Add goals as a separate widget wherever you want. It does not require the provider to export StartPage widget types, but does require achievement data from your selected provider.

Provider data is read on a worker and shared in a ten-second cache. Hidden widgets stop their refresh timers; appearance edits reuse the current snapshot. Unchanged refreshes keep the visuals intact. Cover images are decoded at display size and cached per widget. Game artwork/counts update on the next visible refresh, normally within ten seconds. Clicking a card selects its game in Playnite outside Edit Mode.

Settings and goals persist in StartPage layouts/profiles. Each instance has independent settings. Progress refers to unlocked / total achievements; it does not infer completion from a Playnite status or the presence of a capstone. The progress/finish-next/goals widgets show game-level summaries; the separate Game achievements list shows individual achievements. Deadlines and historical game-completion dates are not tracked.

## Which widget for what (StartPage or Playnite Achievements)

Playnite Achievements offers its own StartPage widgets (Add view > Playnite Achievements). StartPage does not duplicate them; use them for the things in the second column.

| You want | StartPage widget | Playnite Achievements widget |
| --- | --- | --- |
| Achievements of the game you hover or select on the StartPage | Game achievements list | - |
| A target percentage per game, with a notification when reached | Achievement goals | - |
| Progress on shelves, the Featured game, Game: widgets and statistics goals | Progress look (every widget) | - |
| Achievement counters mixed with playtime, with comparisons and goals | Library statistics | Statistics (achievements only) |
| Data from SuccessStory | Every StartPage achievement widget | - |
| Recently unlocked achievements | Recent achievements | Recent unlocks grid |
| Games by progress, finish next | Progress cards, Finish next (kept for SuccessStory and the shared look; no new features) | Game summaries (Library, Favorites, Finish next; collections) |
| What to unlock next | Game achievements list sorted by Closest to unlocking (progress such as 37/100) | Achievements grid / Icon mosaic with Unlock next (by rarity) |
| Unlock history, calendar | - | Timeline, Activity calendar |
| Rarity, trophy, provider or completion breakdowns | - | Rarity, Trophy, Provider and Completed pies; Icon mosaic with rarity |
| Scores, profile, screenshots | - | Scores, Profile, Screenshot slideshow |
| Friends | - | Friend unlocks, Friend leaderboard, Friend games |

The **PlayniteAchievements dashboard** starter profile places the main Playnite Achievements widgets for you.

## Optional provider dashboard

The following comparison is based on the local Santodan PlayniteAchievements fork; other releases may expose fewer widgets or different settings.

## Add the dashboard

1. Enable PlayniteAchievements and restart Playnite so it can register its StartPage widgets.
2. Open **Manage dashboard profiles**, then **Starter profiles**.
3. Choose **PlayniteAchievements dashboard** and **Apply**. Keep **Add profile pages** enabled to preserve existing pages.
4. Enter StartPage Edit Mode and click the panel's top-right **settings gear**. The unified window includes the external widget's own settings and StartPage panel appearance controls.

The starter contains an auto-height StartPage toolbar, a large Game summaries panel, and Recent unlocks, Achievement statistics and Activity calendar panels. It appears only when one enabled provider advertises all four supported multiple-instance widget types. It does not install or enable extensions. The existing **Achievements** starter remains available without this dependency.

## Existing capabilities to reuse

| Wanted feature | PlayniteAchievements capability |
| --- | --- |
| Per-game achievement progress | Game summaries, including progress and earned/total counts. |
| Recently completed games | Game summaries with the completed progress filter and Recent unlock sorting. This sorts by the most recent unlock; it is not a separate completion-date history. |
| Closest to completion | Game summaries source **Finish next**, with closest-to-completion, fewest-remaining or easiest-remaining ranking, minimum progress and maximum remaining settings. |
| Pinned goals | Game collections in Game summaries; achievement collections in the achievement grid. These are existing pinning/collection features, not a new target-date or target-count goal tracker. |
| Achievement totals, distribution and history | Existing Statistics, Pie, Scores, Timeline and Activity calendar widgets. Add other provider widgets from its Add view group as needed. |

The starter leaves provider defaults intact. It does not silently select Finish next, change collections or copy private provider settings. Labels may be localized by PlayniteAchievements.

## External provider data ownership and profiles

External widget data, completion rules, collection membership and ranking remain owned by PlayniteAchievements. The new StartPage widgets read the selected provider cache using StartPage's shared read-only reader. Neither dashboard writes to the achievement database. Achievement progress is distinct from Playnite's library Completion Status used by Library statistics.

For external widgets, saved StartPage profiles contain widget placement, IDs and panel appearance, but not private PlayniteAchievements options. Configure the widgets after applying the starter. Exporting a profile to another PC does not export those private options or achievement data. If the provider is later disabled, saved panels retain their positions and show the existing missing-provider placeholder.

## Test this step

- Apply the starter as additional pages and confirm your original pages remain present.
- Configure Game summaries for Finish next, then for completed games, and check provider settings open correctly.
- Select a game or achievement collection in the corresponding provider widget.
- Change panel appearance, save a StartPage profile, restart Playnite and check the layout and provider-owned settings.
- With PlayniteAchievements disabled, confirm the ordinary portable starters remain available and existing external panels are preserved.

## Game achievements list

Add **StartPage > Game achievements list** in Edit Mode. It defaults to **Hovered game, otherwise selected game**; the **Game source** section offers the same choices as Achievement goals. For pinned mode, add games under **Pinned games** (goal percentages are not used by this widget).

Under **Achievement list**, choose All, Locked or Unlocked and provider/name/recent-unlock/locked-first/unlocked-first sorting. Maximum achievements defaults to 0 (all); positive limits apply after filtering. Toggle icons, achievement names, descriptions, game name, locked/unlocked state and unlock date independently. Layout/typography and Colors control row/card appearance using the same sizing, borders and text styling as the other achievement widgets. The list scrolls within its panel.

Reads full definitions from the selected PlayniteAchievements or SuccessStory cache, including locked achievements without a recorded user row. Per-game reads run in the background and are cached for ten seconds. Switching hovered/selected games discards late results for the previous game. Hidden/removed widgets ignore pending results. Icons use the provider's cached paths or image URLs; absent icons leave the text usable. Settings persist with the panel/profile.

### Hover retention and performance diagnostics

**Game source > Keep last hovered game when leaving the shelf** is enabled by default for goals and the achievement list. Hover-based sources keep the last game when the pointer leaves; disable this to return to selected-game/shared fallback behavior. Selected-only and pinned sources are unaffected.

Row-mode achievement lists virtualize their contents, creating icons and text only for visible rows. Database location discovery is cached, and queries identify the game's internal IDs before joining its achievement records. Card mode retains its wrapping layout.

Enable Debug logging in the extension settings to capture `Achievement list loaded` entries in the existing `diagnostics/startpage-debug.log`. `readMs` measures the data wait; `buildMs` measures list preparation (visible-row layout/icon decoding can happen afterward). Each entry identifies the game, entry count, source and hover-retention setting. Cached unchanged lists retain their existing visuals.

## Existing Recent Achievements widget

The original **Recent Achievements** UI is retained: compact rows, rounded icons, game headers with progress bars, hover animation and click-to-expand descriptions. New controls are in **Appearance > Achievement widget settings**; they do not replace it with the new achievement-card UI.

- Total/per-game limits and last-N-days filter (0 means unlimited/any date).
- Group by game, unlock day, source, platform, or none. Platform grouping uses the game's combined platform names. Groups can sort by latest unlock or name; entries sort by recent unlock or achievement name.
- Filter by game/source/platform name, hidden/installed/favorite state. These filters apply before limits so later eligible games can refill the count.
- Show/hide icons, names, descriptions and game-group progress. Optionally show the game name or unlock date in each row.
- Optional icon sizing and typography. Both are disabled by default, retaining the original 35-pixel icons and themed text. Optional title/description/progress colors use pickers in Colors.

Existing limits migrate into panel settings after loading. New per-widget settings persist in layouts/profiles without changing the legacy shared values. The old two number fields are removed from extension settings; **Common > Achievement provider** selects the provider for all StartPage achievement widgets. The original widget ID is preserved. The new progress/goals/game-achievement-list widgets keep their separate presentation controls.


Legacy recent-limit migration runs after configuration loading; loading saved achievement widget settings does not require the plugin settings view model to exist yet. Per-profile legacy limits are retained independently, and preparing an old profile does not modify the saved original.

The panel's top-right settings gear now opens the unified editor. References to Appearance in this guide mean its appearance/specialized settings sections in that window.

## Text formatting controls

Title and shared detail-size fields use compact numeric inputs with **B** (bold) and **I** (italic) beside them. Under **Text formatting**, choose a text element from the dropdown and disable **Use shared style** to set a specific text type's size, bold/italic and optional color. Only types used by that widget are shown: counts/percentage/remaining for progress and finish-next cards; goal targets for Goals; descriptions/game names/status/dates for the game list; and descriptions/game names/dates/group headers for Recent Achievements. Text color pickers sit beside size/style; other palette controls remain in collapsed Colors sections. Existing layouts inherit their previous style until an override is enabled.

The achievement text editor now shows one selected element at a time. The dropdown includes Title, Shared detail style and the relevant individual text types; size, B/I and Colors controls belong to that selection. Switching entries preserves all other text settings.

Text colors use a compact swatch beside size and B/I. Click it to open a Playnite-themed popup with **Use custom color**, a palette, RGB/transparency sliders and hex input. Disable custom color to use the theme while keeping your saved color. Card background opacity spans the full width below the two-column dimension fields. The selected text element remains visible in the closed dropdown.

## Progress look (step 25.4)

Progress, Finish next and Goals cards draw their progress with the same **progress look** as the shelves, the Featured game and Game: widgets and the statistics goals. In **Layout**, **Show a progress graphic** turns it on or off; the **Progress look** section has every shelf option: style (bar, ring, ring and bar, segments, dots, line, one block per achievement, gauge, stars, with or without text), bar position, text templates (`{unlocked}`, `{total}`, `{percent}`, `{remaining}`) and a text when complete, text size/bold/color, bar height/corners/width, ring size and thickness, percentage in the ring or bar, segments, track outline, fill effects, animations, progress/track/completed colors, trophy and hiding at 0% or 100%. For Achievement goals, "complete" means the goal's target is reached.

Settings saved before 0.25.4 are converted: the old Bar/Ring/Both graphic becomes Bar only, Ring or Ring and bar, Ring size, Bar / ring thickness and the Progress, Completed and Track colors move into the look, and the card's own text lines stay as they were (the look's text is hidden). These options left the Layout and Colors sections.

Recent achievements has a **Game-group progress look** for the bar under each game group, starting as the earlier 2 px bar that grows in (its old custom Progress color is kept). The group progress is a share, so its text uses `{percent}`.

## Tabbed editor, rarity, timelines and goal notifications (step 25.5)

Every achievement widget's settings now use tabbed pages like the shelf, Featured game and Library statistics editors, and show only the tabs that apply. The editor reopens on the page used last for that kind of widget.

| Widget | Tabs |
| --- | --- |
| Progress cards, Finish next | Games, Content, Progress, Look |
| Achievement goals | Games, Content, Progress, Goals, Look |
| Game achievements list | Game, Achievements, Content, Progress, Pinned games, Look |
| Recent achievements | Achievements, Content, Progress, Look |

**Look** holds the **Layout**, **Text** and **Colors** sub-tabs (Recent achievements keeps its original template, so it has no Layout page). **Show a progress graphic** moved from Layout to **Content**.

New options:

- **Rarity** (Game achievements list and Recent achievements): the share of players who unlocked an achievement, read from SuccessStory (`Percent`; 100% means unknown) or Playnite Achievements (`GlobalPercentUnlocked`). Content > **Show rarity** adds a line such as "Rare, 7.5%" (or the percent or the tier only); **Show points** adds the provider's points. Tiers are Ultra rare, Rare, Uncommon and Common, with editable thresholds (5%, 10% and 50% by default) and colors (Look > Colors). **Color the rarity by tier** colors the line; on the list **Color row borders by rarity** colors the row border. The line has its own **Rarity and points** text style.
- **Rarity filter** (Achievements tab): only achievements unlocked by at most a given share of players (100 = any). Below 100, achievements without a rarity are left out. On Recent achievements the filter is applied before the per-game and total limits.
- **Keep locked hidden achievements secret** (list): locked achievements the provider marks as hidden show as "Hidden achievement" without a description.
- **Orders and groups** (list): Rarest first, Most common first and Oldest unlock first (an unlock timeline). Group achievements by unlocked/locked, rarity tier, unlock month or unlock day; groups keep the sort order (rarity groups go rarest first).
- **Game summary** (list, Content): the game name, its unlocked/total count and the widget's progress look above its achievements.
- **Cards** (Games and Content tabs): Minimum achievements in the game, the orders Least progress first, Most achievements first and Most remaining first, and **When a card is clicked**: select the game (default), start it or do nothing.
- **Side positions** (cards, Progress tab > Bar position): **Left side** and **Right side** move the whole progress graphic (bar, ring, gauge, stars, trophy and text) to that side of the card, next to the game info. They are offered only on Progress cards, Finish next and Achievement goals; shelves, game widgets, statistics goals, Recent achievements and the list summary keep Below/Above/Beside the text. The **Side area** settings (shown under Bar position on these cards) set the **side area width** (0 = automatic), how the parts are **arranged** (automatic wrap, one row: trophy, ring, text and bar side by side, or stacked one above the other) and their **vertical position** (middle, top or bottom). A vertical bar always stays at the outer edge along the whole card.
- **Vertical bar** (every progress look, including shelves and game widgets): bars, segments, dots, lines and blocks fill from the bottom. On the card sides the bar runs along the full card height at the outer edge; in the other positions its length is Bar width (60 px when Bar width is 0). Off by default; on the sides a horizontal bar uses Bar width, or a 120 px column when it is 0. The progress dropdowns show readable names ("Bar only", "Below the text"). The checkbox is at the top of the **Bar and ring** section.
- **Spacing** (every progress look: shelves, Featured game, Game: widgets, statistics goals, Recent achievements, the list summary and the cards): **Gap to the content** adds space between the progress and the game info or text around it (on the card sides, between the side area and the game info), and **Gap between the bar and the text** adds space between the bar and the trophy/ring/text line (also between a vertical side bar and the parts next to it). Both start at 0, so existing looks are unchanged.
- **Graphic and Bar type** (every progress look): the old Style dropdown is split into **Graphic** (text and bar, bar only, text only, ring, ring and text, ring and bar, gauge, gauge and bar, stars, stars and bar) and **Bar type** (solid, segmented, dots, thin line with a marker, one block per achievement, or five stars sized at three times the bar height), so a ring, gauge or stars can be combined with any bar type. Looks saved with a combined style (for example Segmented bar) load as Text and bar with that bar type.
- **Columns per row** (Look > Layout, cards and the Game achievements list): 0 (automatic) keeps cards wrapping by Card width and rows stacking; a number (up to 12) puts that many cards or rows side by side, stretched to fill the width. In the list, group headers and the game summary keep a full line with a grid under each.
- **Progress inside achievements** (Game achievements list, Content tab): locked achievements with a counter (for example 37 of 100 kills, from Playnite Achievements) show it with the widget's progress look; sort **Closest to unlocking first** puts the nearest ones on top. New lists start with Text and bar so the numbers show. **Show trophy type** adds Bronze/Silver/Gold/Platinum to the rarity line (list and Recent achievements). Older databases without these columns are read without them.
- **Levels** (Game achievements list and Recent achievements, Look > Levels): rarity tiers (Ultra rare, Rare, Uncommon, Common, Unknown) and trophy types (Platinum, Gold, Silver, Bronze) are levels. **Color by** Automatic (the default) uses the trophy type when an achievement has one, so bronze and silver no longer share a rarity color, and the rarity otherwise; or Rarity only / Trophy type. Each level has its own **name**, **color**, **badge shape** (Automatic, triangle, diamond, pentagon, hexagon, trophy, star, circle), **badge fill** (Automatic, bronze, silver, gold, platinum, rainbow, slate or the level's color, with a preview) and **Show** (hide its achievements). The rarity thresholds moved here. Content > **Show rarity icon** and **Show trophy icon** (each beside its text toggle) draw the rarity badge and, when the achievement has a trophy type, the trophy badge before the rarity line, like Playnite Achievements (icon size on Levels). Only a few providers store trophy types (PlayStation-style games); for the others (Steam and most stores) **Trophy icon from rarity when there is no trophy type** (Levels, on by default) shows the trophy Playnite Achievements would: Ultra rare platinum, Rare gold, Uncommon silver, otherwise bronze; the default badges follow Playnite Achievements (Common bronze triangle, Uncommon silver diamond, Rare gold pentagon, Ultra rare platinum hexagon, trophies for Bronze to Platinum; artwork adapted under the MIT License, see THIRD-PARTY-NOTICES.md). Default level colors now follow those metals.
- **Bar and Ring sections** (every progress look, shelves included): the editor shows a **Bar** section only when the graphic has a bar (segment options only for segments, dots and blocks) and a **Ring, gauge and stars** section only when it has one. The ring can use **the same colors, fill effect and animation as the bar** (the default, so existing looks are unchanged) or its own colors, track color, fill effect (gradient, stripes, glow; glossy draws as solid), second gradient color and animation. **Copy the bar look to the ring** and **Copy the ring look to the bar** copy those options either way (shown when both are drawn). The completed color stays shared.
- **Progress look sub-tabs** (every progress look): the options are split into **Graphic** (graphic, bar type, bar position, spacing, card side area, and a line saying which tabs hold the drawn parts), **Text**, **Bar**, **Ring, gauge, stars** and **Trophy & more** (completed color, trophy, when to hide, Windows animations, reset). Bar and Ring, gauge, stars never disappear: they are greyed out, with a tooltip, when the graphic does not draw them. The editor reopens on the sub-tab used last.
- **Achievement data from** (every widget that shows achievements: the achievement widgets, Library statistics and charts, shelves, the Featured game and Game: widgets): the provider chosen in the StartPage settings (the default) or a specific extension, SuccessStory or Playnite Achievements. Achievement widgets have it on the Games tab (Recent achievements: Achievements tab), statistics on the Achievements page and the chart Data page, shelves above the progress look and game widgets above their progress look.
- **Playnite Achievements reading fixes**: the cache also stores friends' progress (friend rows of the same games); StartPage now reads only the current user's rows, so a friend's higher count no longer shows as yours (progress, achievement lists and the recent feed). Unlocked counts are counted from the unlocked rows when the saved count is lower, which fixes games from providers that save 0 (the fork's Local provider). Databases without the current-user flag are read as before.
- **Refresh**: achievement widgets, shelves and statistics refresh as soon as Playnite Achievements or SuccessStory saves (StartPage watches their data, including the Playnite Achievements write-ahead log). They also refresh when they appear and, with **Check for new achievements when a game closes** (on by default), a few seconds after a game closes and once more later. **Also check every N seconds** is off by default (shelf cards no longer poll while the watcher runs).
- **Goal notifications** (Achievement goals, Goals tab): a Playnite notification when a pinned game goes from below its target to its target. It fires once per target; changing a target re-arms it. Clicking the notification selects the game.

Older Playnite Achievements databases without the rarity columns are read without rarity. Settings saved before 0.25.5 load unchanged: every new option is off or neutral.
