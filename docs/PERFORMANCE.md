# Performance and stability

How StartPage keeps Playnite responsive, and where to look when it is not.

## Performance presets

**Extension settings > Performance** decides how much StartPage may play and move. A preset only holds back what your widgets, panels and backgrounds are set to do: it never starts something you turned off and never changes their settings. Going back to **Quality** brings everything back.

| | Ultra Light | Balanced | Quality |
| --- | --- | --- | --- |
| Videos | stand still until you press play | play only while Playnite is in front | play |
| GIFs | stand still | at most 12 pictures per second | play |
| Animations | none | all | all |
| Page transitions | none | short, without GIF or video | as chosen |
| Blur, frost and shadows | hidden | hidden while a game runs | shown |
| Repeating updates of widgets | four times less often | as set | as set |
| Visited pages stay in memory | no | yes | yes |
| Most memory for covers | 32 MB | 64 MB | 128 MB |
| Playnite minimized | pause | pause | - |
| Another window in front | pause | reduce | - |
| A game runs | pause | pause | - |
| On battery | pause | reduce | - |
| Windows' energy saver on | pause | pause | - |
| PC not used for 5 minutes | pause | reduce | - |

- After an update you have **Quality**, which works as before. New installations, and StartPage after a reset, start with **Balanced**.
- **Custom** has your own values. **Change this preset's values** copies the preset in use to Custom.
- **Reduce** means fewer GIF pictures, no endless animations, simple page transitions and fewer repeating updates. **Pause** stops GIFs, videos, animations and repeating updates.
- When several situations apply, the strictest counts, and everything returns only when none is left. For example: a game closes while Playnite is minimized, and the video stays paused until you bring Playnite back.
- A video you paused yourself stays paused. A video you start with its play button also plays under Ultra Light, but not while a situation pauses it.
- Background motion stands still where it is and goes on from there. Long text that scrolls only rests during a pause.
- Startup intros play as chosen. Page transitions keep their GIF or video only with **As chosen**.
- "Not used" means no mouse or keyboard input in Windows; a controller does not count. Battery, energy saver and idle time are checked every 2 seconds, and only when one of them is used.
- **Most memory for covers** can be 32 to 512 MB in Custom. Custom values saved before this option existed get 128 MB.
- **Blur, frost and shadows** covers the soft shadows and frosted glass of panels and sections, and the blur of backgrounds, layers and game artwork. The graphics card draws them again whenever something moves, so the Glass theme gets much lighter without them. Panels keep their colors and borders. Shadows behind text and the glow of covers and buttons stay. Only games started from Playnite count as running; for others choose **Hide** in Custom.
- **Repeating updates** are the checks widgets do by themselves: achievements, statistics, StartPage Wrapped, the music position, and colors and frosted glass that follow the background. Clocks stay exact, changes Playnite reports still show at once, and an update missed during a pause runs right after it. Colors keep following slowly during a pause, because StartPage can still be visible.

The page and the debug log say what is held back right now and why.

## Settings files

All files are in StartPage's extension data folder (`ExtensionsData/a6a3dcf6-9bfe-426c-afb0-9f49409ae0c5`).

| File | Content |
| --- | --- |
| `config.json` | Settings and dashboards. Compact JSON; each widget saves only its own options. |
| `config.json.bak` | The settings from before the last change. |
| `profiles.json`, `profiles.json.bak` | Saved dashboard profiles and the version before the last change. |
| `config_<date>.json`, `profiles.json.unreadable` | A damaged file that was put aside. |

A file is written beside the old one and then takes its place, so an interrupted write cannot damage it. When a file cannot be read, StartPage says so, keeps it and loads the backup. To go back by hand: close Playnite, rename `config.json.bak` to `config.json`.

The first start with this version makes `config.json` much smaller. Older versions can still read it.

## Loading

- Widgets are created one after another, so a page fills in steps and Playnite keeps reacting. A widget you do not use costs nothing.
- The achievement database is looked for only directly in each extension's data folder, not in every subfolder.
- Edit Mode parts and editor options are created when they are first needed. The first time Edit Mode opens on a page takes a moment longer.
- Covers are kept decoded in a shared cache whose size follows the performance preset (128 MB with Quality, 64 MB before). Covers used least recently leave it first and are read again when they come back into view. A changed picture file is loaded again.
- Cover rows and Most played read their covers in the background, at the size they are shown, like the other shelf styles. Turning off **Load cover images at a lower resolution** keeps the full size of the file.
- A page you have opened stays in memory and is only hidden when you switch, so returning does not build it again. This uses more memory (about 90 to 200 MB in measurements with several full pages); **Keep visited pages in memory** in the performance settings turns it off. Its clocks, timers and animations stop while it is hidden, and changes made meanwhile are applied when you return.
- A toolbar is drawn again only when something it shows changed. Extensions without toolbar buttons are asked again for one minute; after that, use the refresh button of the toolbar settings.
- A page transition with a GIF or video can end as soon as the page is loaded: see **Length** in [Transition presets](TRANSITION-PRESETS.md).

## One shared library

All widgets read the same list of games, which is copied once after a change in Playnite's library. Results are shared too: shelves with the same rules, order and filters are searched once, also across widgets and pages.

- A widget refreshes only when something it uses changed. Marking a favorite, for example, does not recalculate the library charts.
- Returning to a page where nothing changed does not search again.
- Random shelves, and shelves that leave out the games of the shelves above them, search for themselves. Library statistics keep their own index.
- With more than 300 games, the game filter and the launcher widgets search in the background, and what they show stays until the result is there. The game for a dynamic background is looked up in the background right after a library change.
- It is kept in memory only: at most 64 results with 400,000 entries together. The oldest ones go first.

## At rest and while a game runs

- While Playnite is minimized, widget colors, music and the background playlist rest.
- While a game runs, background motion, parallax and frosted glass also stand still. What GIFs and videos do is up to **While a game runs** (background settings, Playback tab) and the performance preset; the stricter one counts.
- Changes in the library within about half a second are handled together. Statistics can follow up to 0.4 s later during an import.

## Finding a slow spot

Under the debug logging switch you choose what is gathered: startup and pages, library and shelves, menus and mouse, memory. Errors and warnings are always recorded.

- `Menu timing`: how long after the right-click a menu opened and was drawn, submenus, and how quickly items reacted. Playnite's game menu, which other extensions add entries to, is timed on its own.
- `Mouse timing`: how long mouse moves waited for the interface, every 10 seconds of use, and what kept it busy for 30 ms or more meanwhile.
- `Memory`: memory of the whole Playnite process, after every page switch and once a minute.

Turn on **Extension settings > Updates and tools > Enable StartPage debug logging**, restart Playnite and open the log folder. `Startup timing` lines show each step and every moment the interface was busy for longer than half a second; `Dashboard widget ... initialize/open` and `Switch complete` show widgets and page switches. `Page picture` shows the time for the picture of the old page, and `Page switch timing` shows what kept the interface busy for 30 ms or more in the 10 seconds after a switch. `Shared library copied` and `Shared library search` show how long the library took, whether it kept the interface busy (`interface thread` or `worker`) and how often a result was reused. Turn logging off afterwards.
