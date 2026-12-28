# Welcome guide and reset

<p align="center"><img src="../examples/media/intros/logo-card.png" width="480" alt="StartPage Enhanced logo" /></p>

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
3. How the widgets of the extensions you picked look: Steam news (picture and text, card, headlines or the whole article, and where an item opens), screenshots, trailer sound, How long to beat, the Playnite Wrapped period and the song. Left out when there is nothing to ask.
4. How you use Playnite (at a desk, like a launcher, from the couch) and whether you prefer one page, a page for each topic, or to choose the pages yourself. **I choose the pages** adds a step (see below). The same page asks how your games should be shown: side by side, or as **a stack of banners** you flip through (see the banner stack in [SHELVES.md](SHELVES.md)).
5. The background, its picture and the look.
6. Startup and page changes: the intro, how the dashboard appears, how pages change and a clip to play with it (see below).
7. Settings: the game the widgets show, startup, notifications.
8. Playnite's sidebar (see below).

Most pages show a preview above the questions that follows your answers:

- **Topics, extensions, layout and your pages**: the dashboard made from your answers so far. The arrows go through its pages; a page you just added is shown at once.
- **Widgets of your extensions**: a drawn example of the widget you are answering about.
- **Background and look**: a sample page in the chosen colors, with your own picture when you pick one.
- **Startup and page changes**: plays your choice.
- **Sidebar**: a sample of Playnite's window with the sidebar and Playnite's menu button.

The game, startup and notification settings have no preview, because they change nothing you can see on a still page.

It then shows three to five dashboards made from your answers, with the arrangement you prefer first. The arrows under a picture go through all pages of that dashboard; looking around changes nothing.

**All dashboards**, below the suggestions, is the same menu as **Dashboard themes > Dashboard layouts**: **Complete dashboards**, **Launcher layouts** and **Individual layouts**, where you can also pick one page from any of them. **Show all dashboards** on the first page skips the questions and goes straight there.

**Fullscreen artwork** puts your games on top of the artwork of the game you point at (the *Fullscreen layers* area of Edit Mode). It comes first when you use Playnite from the couch.

- **Use this** replaces your dashboard. An existing dashboard is first saved as a **Before applying ...** profile.
- **Add as extra pages** keeps your pages and adds the new ones.

When the dashboard has more than one page, the guide then asks whether you want **all** of them or want to **pick** the ones to start with. The preview shows each page you pick, and the arrows show the rest. Add the others later: open the guide again and choose **Add as extra pages**.

The **Statistics** page has twelve library counters above six charts: playtime per month (without GameActivity: games added per month), most played games, playtime by source, genres, completion status and how long you played your games. **Everything on one page** keeps the totals on the home page and gives the charts a page of their own.

Everything a layout sets is an ordinary option, so you can change it later. Achievement widgets need SuccessStory or PlayniteAchievements. If only one of them is installed, the generated dashboards use that one.

### Choosing what goes on each page

With **I choose the pages**, the next step has a card for every page:

- Choose a page and pick what it should show. The pages start filled in from your topics and extensions, so you only change what you want different.
- **+ Add a page** makes an empty page, up to 16. A page with nothing on it is left out.
- Pages are named after what is on them. Type a **Page name** to use your own; clear it to go back.
- Only things from the topics and extensions you picked are offered, besides the featured game, Continue playing, the library list and the game details. The text under **Your pages** lists what is not on any page.
- With the **Library list** on a page, the other widgets there show the game you choose in it.
- Some extensions allow a widget only once. Picking it on another page moves it there.

StartPage places the widgets: games and details take the width, smaller widgets go beside or below them. Move and resize them later in Edit Mode.

### Other extensions

The guide only offers what is installed and turned on:

| Extension | On the home page (or **Game details**) | Pages of its own |
| --- | --- | --- |
| Extra Metadata Loader | Trailer | **Trailers**: a large trailer with controls |
| Screenshot Utilities, Steam Store Screenshots Viewer | Screenshots | **Screenshots** (one page with the trailers when you pick both) |
| HowLongToBeat | How long to beat | HowLongToBeat's own StartPage widget, on **Activity** |
| Steam News and Players Viewer | Steam news | **News**: the news and how many people are playing |
| GameActivity (once it has data) | Your week | **Activity**: playtime counters and streaks, your week, playtime per day, most played, the games of the last 30 days and the genres of this year. **Game activity**: the totals, playtime and performance charts of the chosen game |
| Playnite Wrapped | Playnite Wrapped | **Wrapped**: your year, month and week |
| UniPlaySong | Now playing | **Music**: the song, a visualizer and the game's recent tracks |
| PlayniteAchievements | | **Playnite Achievements** (summaries, unlocks, statistics, calendar), **Achievement showcase** (profile, scores, charts, timeline...), **Achievement friends** (when its friends features are on) and **Game achievements** (the chosen game's list and charts) |
| Any other extension with StartPage widgets (DuplicateHider...) | | One or two pages with up to 12 of its widgets |

All are selected beforehand, except the last two rows, which only add pages. On a single page, up to four extension widgets share a row under your games. Pages about one game have your library on the left: choose the game there. Parts your version of an extension does not offer are left out. A part that is turned off in its extension's own settings stays empty. Other extensions that only offer parts for themes are not listed; add those with the **Extension element** widget.

**Your extensions**, under **Complete dashboards**, is a ready-made dashboard of everything above that you have installed. It is also in **Dashboard themes > Dashboard layouts**.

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
| Start with StartPage, Notifications | **General** |
| Sidebar, its buttons and the place of Playnite's menu button | **Sidebar and top bar** |

They change when you use a layout. **Change only the settings** on the results page keeps your dashboard and changes just these. **Put my old settings back** on the last page undoes them until you close the guide; after a new dashboard, its backup profile brings the old background back.

- **Add as extra pages** leaves the shared background alone: the added pages use the background you picked as their own.
- Ready-made layouts keep their own background.

### Startup and page changes

Choosing a card plays it in the small dashboard at the top; **Play again** repeats it.

- **Intro**: nothing, the StartPage logo, one of the five example clips, or your own picture, GIF or video.
- **How the dashboard appears**: at once, or one of the seven startup animations.
- **How pages change**: at once, fade, slide, slide and fade, zoom, wipe, a random effect, the **Gentle slide** example or any transition you saved.
- **Add a clip to the page change**: no clip, one of the ten example GIFs and videos, or your own file. See-through clips play over the page change; the others cover the page while it changes.
- The example clips are downloaded from this repository the first time you choose one, and kept in `Examples` in StartPage's extension data folder.

A file you already set up keeps its options, such as length and size; a new file starts with the defaults. Windows can have its animation effects turned off. StartPage then skips the startup animation and the page change, and the guide offers **Animate anyway** on the next page. More options are in [Startup animations](STARTUP-ANIMATIONS.md) and [Transition presets](TRANSITION-PRESETS.md).

### Playnite's sidebar

Choose where it sits (the default place, left, right, top or bottom), where its buttons gather (as your theme places them, at the start, in the middle or at the end), where Playnite's menu button (the logo) goes (where it is now, at the start or end edge, just before or after the buttons, or in the middle of them), how it looks (your theme, a glass dock, or fading into the dashboard), when it shows (always, at the window edge, or only with its shortcut) and extras such as animated, glowing or larger buttons. It changes only while StartPage is open unless you pick **Everywhere in Playnite**. If you changed the sidebar before, **Keep it as it is** is selected and only the place of Playnite's menu button is asked. To reorder the other buttons, including StartPage's own, use **Sidebar and top bar** in the extension settings.

Dashboard profiles do not include the sidebar, so a backup profile does not bring the old one back; **Put my old settings back** does. Hidden sidebar buttons, the order of the other buttons and the window's top bar stay as they are. Every option is in [Sidebar and top bar](SIDEBAR-AND-TOP-BAR.md).

The guide works with the mouse, the keyboard (Tab, arrows, Space, Escape to go back) and a controller.

## Reset StartPage

**Reset StartPage...** is in the dashboard's right-click menu, in the guide, and in extension settings > **Updates and tools**. It explains what happens and does nothing until you press **Reset StartPage** there. It then:

- removes every dashboard page and widget;
- puts all StartPage settings back to their defaults;
- starts the guide again.

The [global game filter](GLOBAL-GAME-FILTER.md) always stays, so games you left out do not appear again. Your saved profiles, themes, presets and window sizes are kept, and the dashboard is saved as the profile **Before the reset**. Apply that profile to get the pages back. Check **Also delete my saved profiles, themes and presets** to remove those too; no **Before the reset** profile is made in that case.

Either way, `config.json` and `profiles.json` are first copied to `backups\before-reset-<date>` in StartPage's extension data folder. If they cannot be copied, nothing is reset. To go back completely, close Playnite and copy both files back. The backup folders are not deleted automatically.

Games, tags and the settings of other extensions are not touched.
