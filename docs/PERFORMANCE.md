# Performance and stability

How StartPage keeps Playnite responsive, and where to look when it is not.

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
- While a game runs, background motion, parallax and frosted glass also stand still. What GIFs and videos do is still up to **While a game runs** (background settings, Playback tab).
- Changes in the library within about half a second are handled together. Statistics can follow up to 0.4 s later during an import.

## Finding a slow spot

Turn on **Extension settings > Updates and tools > Enable StartPage debug logging**, restart Playnite and open the log folder. `Startup timing` lines show each step and every moment the interface was busy for longer than half a second; `Dashboard widget ... initialize/open` and `Switch complete` show widgets and page switches. Turn logging off afterwards.
