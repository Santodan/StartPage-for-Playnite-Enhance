# Backgrounds, animated backgrounds and media

Every dashboard page has a background (or shares one with every page, below). It is edited in one tabbed editor (step 25.7), found in two places that show the same options:

- **Extension settings > Background**: the shared background when **Use one background for every dashboard** is on, otherwise the background of the page that is open.
- **Manage dashboard pages > This page > Background**: this page's background (or the shared one while **Use global background** is checked).

The extension settings page shows Playnite's window live while you edit. StartPage has to be the open page in Playnite; if it was open before, a button brings it back.

The editor reopens on the last tab used until Playnite restarts. **Reset look, framing, motion and playback** returns those tabs to their defaults; the file, folder, playlist, schedule, blur and overlay stay.

## Source

- **File or folder**: an image, GIF or video, or a folder (a random supported file from it). Type a path and press Enter, or use **File...**, **Folder...** and **Clear**. With nothing chosen, **Game artwork** picks a game's background (last played, last added, most played, random, last selected or last hovered). **Last hovered** follows the game you point at or open on the dashboard, whichever was last; a page with a game list and no shelves, such as **Game details**, uses the game selected in its list. A game without a background picture keeps the one that is shown.
- **New pick every (minutes)** picks another file from the folder (or another random game) on a timer; **Crossfade** is the fade between backgrounds. **New random background on every dashboard page switch** also picks a new one on each switch, also when pages share the background.
- **Playlist**: turn on **Play a list of images, GIFs, videos and folders**, then **Add files...** or **Add folder...** (each folder adds its supported files), remove and reorder with the arrows. **In order** or **Shuffle** (every item once per round, never the same twice in a row); **Seconds per item** (3-600). **Let GIFs and videos finish before the next item** keeps a GIF or video until it reaches its end after its seconds (a short GIF finishes its current loop; at most 10 minutes). The playlist replaces the file or folder while it has files, pauses while a game runs, and keeps working with the refresh timer and page switches.
- **By time of day**: turn on **Change the background by time of day** and **Add time rule**: from, until (a time before From runs past midnight), days (every day, weekdays, weekends or one day) and a file or folder. The first matching rule replaces the file, folder or playlist; outside every rule the normal background shows. Rules are checked every 30 seconds, and not while the running game's background is shown.
- **While a game is running**: **Show the running game's background** (optionally without blur), as before.

Playlist and rules are saved with the background (each page's own, or the shared one) and travel in dashboard profiles. Media files are referenced, not embedded.

## Look, Framing and Motion

- **Look**: blur, dark overlay, noise, game name opacity; base color (behind transparent images), tint and its opacity; edge fade (direction, color, strength); vignette (strength, color). Colors sit next to the option they belong to.
- **Framing**: Fill, Fit, Stretch or Original size, zoom, horizontal and vertical position, image opacity and flips. Original size uses native media dimensions, also when a GIF's decoded size is limited for performance.
- **Motion** (step 25.7): **Slow zoom**, **Slow pan** or **Pan and zoom**, with seconds each way and strength; **Parallax** moves the background slightly against the mouse. Only the image moves (tint, fade, vignette and border lines stay still), and it is enlarged a little so its edges never show. Motion stops while the background is hidden or Playnite is minimized, and when Windows animations are off with **Follow the Windows animation setting** on.

## Playback (GIFs and videos)

- Play, loop, **Play backwards at the end (boomerang)**: forwards, then backwards; with looping it keeps going back and forth, without it plays forwards and backwards once and stops on the first frame. GIFs reverse frame by frame without keeping extra frames in memory; videos step backwards about 30 times a second, which can look choppier.
- Pause when Playnite loses focus (on by default), playback speed (0.25x to 2x).
- **Sound**: videos start muted; volume.
- **While a game is running**: **Keep playing** (default, as before), **Pause**, **Mute the sound** or **Lower the volume** to **Volume while playing**. Playback and sound return when the last game closes. The [performance preset](PERFORMANCE.md) can hold them back as well.
- **Performance**: GIF frame-rate limit (default 24 FPS) and maximum decoded size (default 1920 pixels, or Original resolution), and **Restart animated background**.

The same boomerang choice is in the Image widget's Playback tab, and as **Play it backwards and forwards (boomerang)** in the startup intro's and transitions' **If the GIF or video ends first**.

## Playnite window

- **Keep background out of Playnite sidebar** / **top bar** leave those areas to the active theme when the background is shown over the whole window.
- **Lines along the sidebar and the top bar** (step 25.7): one choice per edge: the theme's line (default), no line, or StartPage's own line (**Border lines**, below). Turning **Hide** on turns StartPage's line for that edge off, and the other way round. With **Use one background for every dashboard** on, set them in the extension settings (the shared background), not on a page. In FusionZ (and the Default theme) the only theme line shown on StartPage is the sidebar's; the line under the top area on StartPage comes from StartPage's **Top bar line**. **Hide Playnite's sidebar line** and **Hide Playnite's top bar line** remove the theme's own line between the sidebar or the top bar and the content, so a background that covers them runs through without a seam. Only the theme's separator borders are made transparent (the sidebar's `BorderContentHolder` and the bottom border along Playnite's top panel); they come back when the option is off, StartPage is left (unless the background shows outside StartPage) or the view unloads. They work with or without the shared background.
- **Border lines**: optional sidebar and top bar separators, each with color and thickness, and a shared opacity. They follow the native sidebar and the visible top bar (or the caption area in themes with a hidden top bar), work with dashboard-only backgrounds too, and never intercept clicks. The custom sidebar line temporarily replaces the theme's sidebar separator; the original returns when the line is off, StartPage is left or the view unloads. They hide when leaving StartPage unless **Also show StartPage background in the library and other extensions** is on.

## Whole Playnite window: see-through backdrop (Windows 11)

**Extension settings > Background > Whole Playnite window** (step 25.7, a prototype for the Glass theme of step 25.13): **Window backdrop** Off, **Mica**, **Acrylic** (frosted glass) or **Mica Alt**, **Theme background opacity** (how much of the theme's own window color stays) and **Dark backdrop**. Lowering the background opacity (**Shared background opacity**, or **Image opacity** in Framing) then shows the desktop through Playnite itself, not only through the StartPage area.

- Needs Windows 11 version 22H2 or later; elsewhere the status says so and the window is left alone.
- Switches on, changes and turns off without a restart, also while the settings window is open (Cancel puts the previous choice back). Off restores the normal window.
- Never applied in Fullscreen mode. Not part of dashboard profiles.
- Playnite's window cannot become a layered (transparent) window after it has opened, so this uses the Windows system backdrop behind the window instead, and makes the theme's window background (`WindowBackgourndBrush`) partly transparent. Themes that paint their own solid panels keep those panels solid; text stays as readable as the theme makes it.

## One background for every dashboard

Turn on **Use one background for every dashboard** in the extension's Background settings to share the current background (source, playlist, schedule, look, framing, motion, playback and border lines) across every dashboard. Changing the background while enabled changes the shared background. Page switching keeps it without reloading it. Existing page backgrounds are kept; turning the shared background off and saving restores the open page's own background, and later switches use each page's background again. Saved profiles include the shared background. Showing it outside StartPage is a separate opt-in setting.

To give one dashboard its own background, open **Manage dashboard pages > This page > Background** and uncheck **Use global background**. Edits then affect only that page. Recheck it to return to the shared background. The choice is saved per page and in profiles, and cancelling the page editor restores the previous value.

## Performance

Still images are the lightest option. When the background follows the pointer, the picture is read in the background and the fade starts once it is ready; pictures much larger than your screens are read at a smaller size (not with **Original size**). GIFs need CPU frame decoding and pixel uploads; higher dimensions and frame rates increase the work. StartPage reuses a single GIF output bitmap and pixel buffer rather than keeping every decoded frame (also when playing backwards), skips frames to respect its rate limit, and waits without rendering while paused. Very large GIFs are rejected safely: the source limit is 64 MiB, at most 16 million pixels, 8192 pixels per side and 5000 frames. Pan, zoom and parallax are render transforms of the image layer and stop while hidden.

Videos use WPF's Windows media pipeline. MP4/H.264 is a practical starting point; support depends on the file, Windows codecs and hardware. The picker also accepts M4V, WMV, AVI, MOV, MKV and WebM, but a container extension does not guarantee its codec is installed. Prefer shorter, moderate-resolution files and keep pause-when-inactive on. Remote HTTP/HTTPS GIFs are downloaded with size and time limits; Windows media playback can open supported remote video URLs.

## Troubleshooting

Enable **Settings > Debug**, then reproduce the issue. Open the log folder from that tab. The dedicated file is normally:

`<Playnite configuration folder>/ExtensionsData/a6a3dcf6-9bfe-426c-afb0-9f49409ae0c5/diagnostics/startpage-debug.log`

Logs include media readiness, decoded GIF dimensions and buffer size, playback state and periodic GIF decode timings. Invalid media and missing codecs show an error message in the background and a logged warning rather than an unhandled playback exception. Window backdrop failures are logged and shown in the status line under the option.

## Image widget GIFs and videos

The Image widget plays animated GIFs and videos with the same player: its Playback tab has play, loop, boomerang, restart, playback speed, mute and volume (videos start muted), **Pause while Playnite is inactive**, and the GIF frame rate (default 24 FPS) and resolution limits (default 1280 pixels; 0 keeps the original size). Playback pauses while the widget's page is hidden, StartPage is not shown or Playnite is minimized, and the file is released when the widget is removed. See [Utility widgets](UTILITY-WIDGETS.md).
