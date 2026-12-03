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

The buttons along the top of the editor are **Refresh**, **Duplicate**, **Extend**, move up, move down and
**Remove**. Below them are five tabs. The editor opens on the tab you used last, until Playnite restarts.

| Tab | What it holds |
| --- | --- |
| Games | Name, show or hide the name, number of games (or all matching games), skip, sort, second sort, group |
| Filters | Installed, favorites and hidden switches; include and exclude lists for platforms, genres, categories, tags, features, completion status and sources; **Clear filters** |
| Rules | Activity, playtime, play count, dates, release year, score, how include lists combine, and the wildcard patterns |
| Look | Display style, game titles, the shelf's own cover width, card width, info and badges, info text and info background |
| Hover | Details popup, 17 hover effects plus a Custom effect built from fields, copy the hover to every shelf, size and movement, timing (delay, return, easing), other games (dim, shrink, blur), glow and shadow, **Reset hover animations** |

## Adding shelves

Right-click an empty part of a shelf widget and choose **Add shelf**, or use **Add a shelf** in the widget settings.
In a widget with no shelves, the **Add shelf** button opens the same list. Each choice is only a starting point, and
every option can be changed afterwards:

Recently played, Recently added, Never played, Not played in a while (90 days), Favorites, Installed games, Most
played (playtime), Top rated (user score), Random picks, Recently updated, All games (A to Z).

**Duplicate** adds an independent copy of a shelf below it. **Extend** adds a shelf that carries on where this one
stops, by skipping the games already shown.

## Sorting and grouping

Sort fields are name, sorting name, last activity, date added, playtime, release date, critic, user and community
score, completion status, random, custom, **recently updated** (when the game's library entry last changed),
**play count**, **installation status** and **favorites**. Choose **Ascending** or **Descending** in **Order**.

**Then sort by another field** orders games that tie on the first field, for example play count and then name.
Random and Custom cannot be the second sort.

Grouping adds headers by last activity, date added, critic, user or community score, library, completion status,
**release year**, **installation status** (Installed, then Not installed) and **favorites** (Favorites, then Other
games). Games without a release date are grouped under *Unknown release year* at the end.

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
- **Show the shelf name** hides or shows the shelf's label (vertical or horizontal, as set for the widget).
- **Info and badges**, **Info text** and **Info background** are the shelf metadata options, now with the same size,
  bold, italic and color bar and labelled sliders used by the other widget editors.

## Widget options

In the widget settings window, under the shelf list:

- **Place the shelves**: at the bottom (default), at the top, in the middle, or filling the widget.
- **Space between shelves**: 0 to 100 px.
- **Skip games already shown in shelves above**: when it is on, each shelf's own skip count is ignored.
- Horizontal labels, game details, titles on covers, installed indicators, maximum cover width and video volume, as
  before.

## Most Played

Most Played settings are shared by every Most Played widget (gear > Widget tab). Each row is one timeframe:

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

## Performance notes

- Changing how a shelf looks (style, widths, info, badges, hover, name) never queries the library again. Only
  options that change which games are shown refresh the shelf.
- *Skip games already shown in shelves above* collects the earlier shelves' games once per refresh, instead of
  checking every earlier shelf for every game.
- Random shelves shuffle with their own random generator, so several random shelves refreshing at once can no
  longer interfere with each other.
