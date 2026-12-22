# Welcome guide and reset

## The guide

After StartPage is installed for the first time, Playnite shows a notification, and the guide opens when you open StartPage. It keeps opening until you use a layout or close it. Updating from an earlier version does not open it, and neither does an existing setup of the original StartPage, which shares its settings with this fork.

Open it at any time:

- **Run the welcome guide** at the top of the extension settings, on every page (also under **Updates and tools**). It closes the settings window and asks first when your changes are not saved.
- Right-click the dashboard and choose **Welcome guide...**
- Playnite's menu > **Extensions** > **StartPage** > **Run the welcome guide...**

Running it again changes nothing until you use a layout or press **Change only the settings**. Questions about your settings start with what you have now.

**Set up my dashboard** asks about:

1. The topics you want: continue playing, browse my library, find something to play, achievements, statistics.
2. Your other extensions, when the guide finds any it can use (see below).
3. How you use Playnite (at a desk, like a launcher, from the couch) and whether you prefer one page or several.
4. The background, its picture and the look.
5. Startup and page changes: the intro, how the dashboard appears, how pages change and a clip to play with it (see below).
6. Settings: the game the widgets show, startup, notifications.
7. Playnite's sidebar (see below).

It then shows three or four dashboards made from your answers, with the arrangement you prefer first. The arrows under a picture go through all pages of that dashboard; they do not change which pages are used.

**All dashboards**, below the suggestions, is the same menu as **Dashboard themes > Dashboard layouts**: **Complete dashboards**, **Launcher layouts** and **Individual layouts**, where you can also pick one page from any of them. **Show all dashboards** on the first page skips the questions and goes straight there.

**Fullscreen artwork** puts your games on top of the artwork of the game you point at (the *Fullscreen layers* area of Edit Mode). It comes first when you use Playnite from the couch.

- **Use this** replaces your dashboard. An existing dashboard is first saved as a **Before applying ...** profile.
- **Add as extra pages** keeps your pages and adds the new ones.

Everything a layout sets is an ordinary option, so you can change it later. Achievement widgets need SuccessStory or PlayniteAchievements. If only one of them is installed, the generated dashboards use that one.

### Other extensions

The guide only offers what is installed and turned on:

| Extension | On the dashboard |
| --- | --- |
| Extra Metadata Loader | Trailer |
| Screenshot Utilities, Steam Store Screenshots Viewer | Screenshots |
| HowLongToBeat | How long to beat |
| Steam News and Players Viewer | Steam news |
| GameActivity (once it has data) | Your week |
| Playnite Wrapped | Playnite Wrapped |
| UniPlaySong | Now playing |
| Any extension with StartPage widgets of its own (PlayniteAchievements, DuplicateHider...) | A page with up to four of its widgets |

The widgets in the upper rows are selected beforehand; the pages of the last row are not. On a single page, up to four extension widgets share a row under your games and the rest move to a page named **More**. With a page for each topic, they get the pages **Game details** and **Activity** (or join **Statistics**). Extensions that only offer parts for themes are not listed; add those with the **Extension element** widget.

A widget its extension allows only once is not added again by **Add as extra pages**; its panel stays empty there.

### What it changes in the extension settings

| Answer | Extension settings |
| --- | --- |
| Background and picture (last played game, the game you point at, a random game, or your own file) | **Background**: the one shared background, turned on for every page |
| Background everywhere | **Background**: also in the library and other extensions |
| What plays while Playnite starts | **Startup intro** |
| How the dashboard appears | The startup animation (Manage dashboard pages) |
| How pages change, the clip, Animate anyway | **Transitions** |
| Which game the widgets show | **General** > Game widgets |
| Start with StartPage, StartPage button first, Notifications | **General** |
| Sidebar | **Sidebar and top bar** |

They change when you use a layout. **Change only the settings** on the results page keeps your dashboard and changes just these. **Put my old settings back** on the last page undoes them until you close the guide; after a new dashboard, its backup profile brings the old background back.

- **Add as extra pages** leaves the shared background alone: the added pages use the background you picked as their own.
- Ready-made layouts keep their own background.

### Startup and page changes

Choosing a card plays it in the small dashboard at the top; **Play again** repeats it.

- **Intro**: nothing, the StartPage logo, one of the five example clips that come with the extension, or your own picture, GIF or video.
- **How the dashboard appears**: at once, or one of the seven startup animations.
- **How pages change**: at once, fade, slide, slide and fade, zoom, wipe, a random effect, the **Gentle slide** example or any transition you saved.
- **Add a clip to the page change**: no clip, one of the ten example GIFs and videos that come with the extension, or your own file. See-through clips play over the page change; the others cover the page while it changes.

A file you already set up keeps its options, such as length and size; a new file starts with the defaults. Windows can have its animation effects turned off. StartPage then skips the startup animation and the page change, and the guide offers **Animate anyway** on the next page. More options are in [Startup animations](STARTUP-ANIMATIONS.md) and [Transition presets](TRANSITION-PRESETS.md).

### Playnite's sidebar

Choose where it sits (the default place, left, right, top or bottom), how it looks (your theme, a glass dock, or fading into the dashboard), when it shows (always, at the window edge, or only with its shortcut) and extras such as animated, centered, glowing or larger buttons. It changes only while StartPage is open unless you pick **Everywhere in Playnite**. If you changed the sidebar before, **Keep it as it is** is selected and nothing else is asked.

Dashboard profiles do not include the sidebar, so a backup profile does not bring the old one back; **Put my old settings back** does. Hidden or reordered sidebar buttons and the window's top bar stay as they are. Every option is in [Sidebar and top bar](SIDEBAR-AND-TOP-BAR.md).

The guide works with the mouse, the keyboard (Tab, arrows, Space, Escape to go back) and a controller.

## Reset StartPage

**Reset StartPage...** is in the dashboard's right-click menu, in the guide, and in extension settings > **Updates and tools**. It explains what happens and does nothing until you press **Reset StartPage** there. It then:

- removes every dashboard page and widget;
- puts all StartPage settings back to their defaults;
- starts the guide again.

Your saved profiles, themes, presets and window sizes are kept, and the dashboard is saved as the profile **Before the reset**. Apply that profile to get the pages back. Check **Also delete my saved profiles, themes and presets** to remove those too; no **Before the reset** profile is made in that case.

Either way, `config.json` and `profiles.json` are first copied to `backups\before-reset-<date>` in StartPage's extension data folder. If they cannot be copied, nothing is reset. To go back completely, close Playnite and copy both files back. The backup folders are not deleted automatically.

Games, tags and the settings of other extensions are not touched.
