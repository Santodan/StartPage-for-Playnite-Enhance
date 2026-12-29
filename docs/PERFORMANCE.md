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
| Playnite minimized | pause | pause | - |
| Another window in front | pause | reduce | - |
| A game runs | pause | pause | - |
| On battery | pause | reduce | - |
| Windows' energy saver on | pause | pause | - |
| PC not used for 5 minutes | pause | reduce | - |

- After an update you have **Quality**, which works as before. New installations, and StartPage after a reset, start with **Balanced**.
- **Custom** has your own values. **Change this preset's values** copies the preset in use to Custom.
- **Reduce** means fewer GIF pictures, no endless animations and simple page transitions. **Pause** stops GIFs, videos and animations.
- When several situations apply, the strictest counts, and everything returns only when none is left. For example: a game closes while Playnite is minimized, and the video stays paused until you bring Playnite back.
- A video you paused yourself stays paused. A video you start with its play button also plays under Ultra Light, but not while a situation pauses it.
- Background motion stands still where it is and goes on from there. Long text that scrolls only rests during a pause.
- Startup intros play as chosen. Page transitions keep their GIF or video only with **As chosen**.
- "Not used" means no mouse or keyboard input in Windows; a controller does not count. Battery, energy saver and idle time are checked every 2 seconds, and only when one of them is used.
- Blur, shadows and the cover cache are not part of the presets yet.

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
- Covers are kept decoded in a shared cache of at most 64 MB. A changed picture file is loaded again.

## At rest and while a game runs

- While Playnite is minimized, widget colors, music and the background playlist rest.
- While a game runs, background motion, parallax and frosted glass also stand still. What GIFs and videos do is up to **While a game runs** (background settings, Playback tab) and the performance preset; the stricter one counts.
- Changes in the library within about half a second are handled together. Statistics can follow up to 0.4 s later during an import.

## Finding a slow spot

Turn on **Extension settings > Updates and tools > Enable StartPage debug logging**, restart Playnite and open the log folder. `Startup timing` lines show each step and every moment the interface was busy for longer than half a second; `Dashboard widget ... initialize/open` and `Switch complete` show widgets and page switches. Turn logging off afterwards.
