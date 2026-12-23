# Other extensions

Since 0.25.10, **Extension settings > Extensions** (Integrations group) has one tab per extension StartPage works
together with. Each tab says whether the extension is installed (and its version), who makes it with a link, what
StartPage uses from it, notes and conflicts, and its elements for the Extension element widget. StartPage works the same
when an extension is missing; widgets that need it say so instead of failing.

| Tab | Extension | What StartPage does with it |
| --- | --- | --- |
| Splash Plus | [Splash Plus](https://github.com/Ad1Bb/Splash-Plus) by Ad1Bb | Game launch hand-over: see [Game launch and Splash Plus](GAME-LAUNCH.md). |
| Extra Metadata | [Extra Metadata Loader](https://github.com/darklinkpower/PlayniteExtensionsCollection) by darklinkpower | Logos (Featured game, game detail widgets, shelves) and trailers (Featured game, Most Played hover) from `ExtraMetadata\games\<game id>`, the fixed folder it uses itself. Its video and logo players as Extension elements. |
| HowLongToBeat | [HowLongToBeat](https://github.com/Lacro59/playnite-howlongtobeat-plugin) by Lacro59 | Its own StartPage widget (Add view > HowLongToBeat); its progress bar, times and button as Extension elements. |
| Steam News | [Steam News and Players Viewer](https://github.com/darklinkpower/PlayniteExtensionsCollection) by darklinkpower | News and players in game as Extension elements; its sidebar button on the StartPage toolbar (Sidebar: Steam News). |
| Screenshot Utilities | [Screenshot Utilities](https://github.com/HerrKnarz/Playnite-Extension-LinkUtilities) by HerrKnarz | Its screenshot viewer and button as Extension elements. |
| Steam Screenshots | [Steam Store Screenshots Viewer](https://github.com/darklinkpower/PlayniteExtensionsCollection) by darklinkpower | The game's Steam store screenshots as an Extension element. |
| ImageRotater | [ImageRotater](https://github.com/Mike-Aniki/ImageRotater) by Huddini x Mike Aniki | Its pictures in StartPage's Image widget (**Pictures of a game**), Featured game and game detail widgets (ImageRotater artwork), Trailer fallback and Game logo; its rotating background, cover and logo as Extension elements. Since 1.6 it never rewrites the game's images in Playnite's database, so it and StartPage never change the same file. |
| UniPlaySong | [UniPlaySong](https://github.com/aHuddini/UniPlaySong) by Huddini | Pauses its music while a StartPage video with sound plays; its players and visualizers as Extension elements. |
| Wrapped | [Playnite Wrapped](https://github.com/MatisAgr/Playnite-Wrapped) by MatisAgr | StartPage's **Playnite Wrapped** widget (below); its game button and panel as Extension elements; its sidebar button on the StartPage toolbar (Sidebar: Wrapped). |

### Where each integration is

- **Edit Mode > Add view > StartPage > Extensions**: StartPage's own widgets on the extensions' data (HowLongToBeat
  times, Screenshots, Trailer, Game logo, Music now playing, Steam news, Playnite Wrapped) and the **Extension element**
  widget, which places any extension's own control (its theme element) in a panel.
- **Inside existing widgets**: the **Image** widget's **Pictures of a game** (ImageRotater backgrounds, covers and
  logos, Screenshot Utilities, Steam store screenshots, Extra Metadata logo); the **Featured game** and **game detail**
  artwork (Extra Metadata logo and trailer, ImageRotater background, cover, logo and background slideshow); shelves and
  game detail logos (Extra Metadata Loader).
- **Extension settings > Extensions**: one tab per extension (installed or not, what StartPage uses, its elements), the
  **Music** sources, and **Splash Plus** game launch.
- **Toolbar**: the sidebar buttons of Steam News and Wrapped.

## StartPage widgets built on the extensions' data

These are StartPage's own widgets (Edit Mode > Add view > StartPage > **Extensions**, a group of their own with the
Extension element widget), drawn in StartPage's look and following the
panel's Appearance colors. They read what the extensions store on disk (or, for UniPlaySong, its player). Each one has a
**Game** tab: the hovered game, else the selected game (default); the selected game; the hovered game; or the last played
game; with **Hover delay**, **Keep the last hovered game**, **Show the game's name on top**, **Show messages** and **Text
size**. A missing extension or a game without data shows a message (or nothing, with messages off).

- **HowLongToBeat times** (HowLongToBeat): main story, main + extras, completionist, solo, co-op and versus, with your
  playtime as a bar and a percentage against each, and your playtime. **Figures**: as set in HowLongToBeat (its
  Classic/Median/Average/Rushed/Leisure option) or a fixed one. **Layout**: rows with bars, one compact line, or tiles
  (columns). **Time format**: 12h 30m, 13 h or 12.5 h. Labels, bar height, corners and colors (bar, done, track), hide
  times HowLongToBeat does not have, click opens the game on HowLongToBeat, and the text for a game without data. Data
  appears after HowLongToBeat has fetched it for the game. Configure the progress bars under **Look**.
- **Screenshots** (Screenshot Utilities with any provider, Steam Store Screenshots Viewer): **From** both (duplicates
  between the two are shown once), one or the other; **Show them as** a slideshow (next after N seconds or by hand, fade,
  counter, pause while the mouse is over it), a strip that scrolls sideways or a grid (columns, thumbnail height). At
  most N, shuffle, fill or whole image, corners, spacing. **Click** opens it large over Playnite (arrows or the wheel
  move, Esc or a click closes), shows the next one, or nothing. Local thumbnails of Steam Store Screenshots Viewer are used
  when they are cached.
- **Trailer** (Extra Metadata Loader): the micro trailer or the full trailer, muted or with sound and volume, loop, a start
  delay on the same game (moving across a shelf does not start each trailer), StartPage's video controls with or without
  volume, fill or whole video, opacity and corners. **Without a trailer**: the game's background, an ImageRotater
  background (a different one each time), the cover, or nothing. **Without a trailer file** it plays the game's Steam
  trailer (streamed, like Extra Metadata Loader's on-demand videos; optionally downloaded, high quality). Its sound pauses UniPlaySong like other StartPage videos.
- **Game logo** (Extra Metadata Loader, ImageRotater): ImageRotater's logos first when the game has some (optionally a
  different one each time), else Extra Metadata Loader's Logo.png, else the game's name, cover or nothing. Position, size
  (share of the panel), opacity, drop shadow and fade in.
- **Steam news** (the same Steam feed as Steam News and Players Viewer, so it works with or without that extension): the
  game's Steam news like the Steam News Hub: each item's picture (the cover Steam shows for it, else the first picture in
  the article) beside or above its title, date and summary, or **the whole article with its pictures**; **Show as** Steam
  News Hub (picture beside the text), Card (picture above, its height a share of the panel) or a List; the picture fits
  whole or fills its frame; the whole article is cleaned for Playnite's renderer (YouTube embeds become a thumbnail with
  a link, Steam's tables become tables, no iframes, scripts or positioning); at most N items, previous/next and an optional time to
  move on, summary length, picture width, corners and title size, the Steam language, and games from other stores with a
  Steam store link. A click on the picture or title opens the article in a Playnite window, the browser or Steam. News is
  kept for 30 minutes.
- **Music now playing**: what plays now, with the title, artist, album, cover art, the player's name, progress and
  previous/play/next. **Show music from**: **Automatic** (whatever plays; **When several play, prefer** one place, and a
  playing song wins over a paused one), **UniPlaySong**, **an app in Windows media controls** (optionally **only this app**,
  for example foobar2000, MusicBee, Spotify or Chrome; the list shows the apps Windows sees now), **Winamp**, **Spotify**
  (online), **ListenBrainz** (online, free, read-only) or **Last.fm** (online, read-only, needs Last.fm Pro). Row or card layout, the track's own cover (else the game's for UniPlaySong),
  which lines and buttons show, sizes, progress color, and the text when nothing plays or hide everything. A player that
  does not report the song position shows no progress bar. **Times**: `1:23 / 4:05`, the current time, the time left or
  both, under the bar or beside it; Card text centered; the font (Appearance tab) and, per line (title, artist and album, game, player,
  times), its own size, bold, italic and color; the **order** of the lines (Layout > Order: title, artist, album, game,
  player name, progress, times and buttons); **long text** cut with "...", wrapped or scrolling sideways (speed);
  text formatting and rendering (smooth by default); drawn button icons with their size; the progress with the
  **shared progress look** (bar, ring, gauge, segments, colors, fill effects, animation), like shelves and achievement
  widgets. foobar2000 2.x reports no time to Windows: with the **beefweb**
  component StartPage reads its exact time and length, otherwise it counts the time since the song began (no length,
  no bar). See **Music sources** below.
- **Playnite Wrapped** (Playnite Wrapped, which reads GameActivity's sessions): this or the last **week, month or year**
  exactly as Wrapped counts it (StartPage asks Wrapped's own calculator, so the numbers match its story): the title
  (**{period}** becomes week, month, year or the date), the total time, **compared to the period before** (+10%), sessions,
  days played and the average session, the longest session and its game, and the **top games** (0 to 10) with covers and
  bars of their time. **A click on a top game** opens its Wrapped story, selects it in the library or does nothing; **Open
  Wrapped** opens Wrapped's story on that period. Leave hidden games out, text and total sizes, bar color. It asks Wrapped
  again every five minutes. Every Wrapped version works: when one changes its calculator, StartPage adds up the same sessions itself. Without Wrapped it says so.

### Other extensions' pictures in StartPage widgets

- **Image** widget > **Show** > **Pictures of a game**: **ImageRotater backgrounds / covers / logos** (every picture of the
  game becomes a slide), **Screenshots** (yours from Screenshot Utilities, else the Steam store's), only Screenshot
  Utilities, only Steam store screenshots, the Playnite background or cover, or the Extra Metadata logo. **Game**:
  Dashboard default (new widgets), hovered or selected, selected, hovered or last played. With no such picture it shows
  the game's Playnite background (else cover) unless that is turned off. The folder slideshow options apply (seconds,
  fade, random order, one random picture each load, next image), and so do the caption (**{game}** is the game's name),
  look and click options.
- **Featured game** and **game detail** widgets > **Artwork**: **ImageRotater background** and **cover** (the next one
  each time the game changes), **ImageRotater logo**, and a **slideshow of the ImageRotater backgrounds** (with the
  slideshow seconds); each falls back to Playnite's own picture.

Tests: `tests/Test-ExtensionWidgets.ps1` (data readers against a copy of the extensions' folders, each widget, the large
screenshot viewer, a stand-in UniPlaySong player, a stand-in Playnite Wrapped with its real names, the Image widget's game
pictures, ImageRotater artwork in the Featured game, settings and editors).

## Music sources

**Extension settings > Extensions > Music** sets up where the Music now playing widget finds music:

- **On this PC**: **Apps in Windows media controls** (Windows' own media panel and media keys: foobar2000 2.x, MusicBee,
  the Spotify and Apple Music apps, Tidal, Deezer, VLC, Media Player and browsers with YouTube, YouTube Music, SoundCloud
  or the Spotify web player) and **Winamp** (5.x and WACUP, read from its window, which publishes nothing to Windows).
  These are what Automatic uses besides UniPlaySong; **Show what plays now** lists what each place sees.
  **foobar2000 song time**, in this order: **Read the time from Remote Mirror** (on: the owner's foobar2000 component
  foo_remote_mirror 1.1.0+ publishes the song, its position and length in the shared memory block
  `Local\foo_remote_mirror_nowplaying` while foobar2000 runs, without starting sharing), **Read the time from beefweb**
  (on; port 8880, the component's default) and **Otherwise count the time since the song began** (on). Windows media
  needs Windows 10 1809 or later; StartPage reads it through Windows itself and ships nothing extra.
- **Spotify** (online: whatever plays on any of your devices, phone or console included): create an app at
  developer.spotify.com/dashboard (Web API), add the redirect URI shown (`http://127.0.0.1:8890/callback`; change the
  port if it is taken), paste the app's **Client ID** and press **Sign in to Spotify**. The browser opens Spotify's sign-in;
  Spotify sends the answer to StartPage on 127.0.0.1 (Authorization Code with PKCE, no secret). The sign-in is stored
  encrypted for your Windows account in StartPage's data folder, never in its settings file or in profiles; **Sign out**
  deletes it. Reading what plays works with any account; previous/play/next need Spotify Premium (otherwise the widget
  says so). **Check every** (5 s).
- **ListenBrainz** (online and free: whatever your account is playing now, from any device): ListenBrainz
  (listenbrainz.org, by the MetaBrainz Foundation) is an open scrobbling service. Scrobble to it from your phone (Pano
  Scrobbler, Web Scrobbler, its Spotify connection), foobar2000 (foo_listenbrainz2), MusicBee and others; it can also
  import your Last.fm history. Only your **user name** is needed; add your free **user token** (listenbrainz.org/settings)
  if ListenBrainz asks for a browser check. The token is stored encrypted for your Windows account. **Check every** (15 s),
  optionally the last listen when nothing plays (marked "last played"), cover art from the Cover Art Archive, **Test
  ListenBrainz**. Read-only: no buttons.
- **Last.fm** (online: whatever your account is scrobbling now): your user name and an API key. Since 1 December 2026
  Last.fm keeps only **scrobbling** free for existing keys (track.scrobble, track.updateNowPlaying and the sign-in calls:
  this is why foobar2000's foo_scrobble still works after its browser sign-in). Reading plays back
  (user.getRecentTracks, what this widget needs) and creating a new key need **Last.fm Pro**; a browser sign-in does not
  change that, and StartPage does not borrow another program's key. So this is for Pro users; free users see foobar2000 on
  this PC through Windows media controls and other devices through ListenBrainz (above; foo_listenbrainz2 sends
  foobar2000's plays there too). **Check every** (15 s), optionally the last scrobbled track when nothing
  plays. **Test Last.fm** checks the settings. Read-only: no buttons.

Only the sources a widget on screen asks for are read: Windows media and Winamp once a second, the online ones at their
check time. UniPlaySong's own Windows media session (Playnite) is not listed twice.

Tests: `tests/Test-MusicSources.ps1` (Winamp captions, app names, a live Windows media check, Last.fm, ListenBrainz and Spotify answers,
PKCE and the loopback sign-in against a stand-in Spotify, the encrypted sign-in, MusicHub's choice).

## Which game the widgets show (dashboard default)

**Extension settings > General > Game widgets** sets the game that game widgets follow by default: the hovered game,
else the selected game (as before), only the selected game, or only the hovered game; **Keep the last hovered game when the
mouse leaves the games** (instead of going back to the selected game; on by default) and the **Hover delay**
(150 ms, as game detail widgets used before). Every Featured game, game
detail, achievement and extension widget (and Image widget showing a game's pictures) whose game source is **Dashboard default** follows it, live. New game detail and
extension widgets start on Dashboard default; a widget can still choose its own source.

**Use the dashboard default on every game widget** switches every widget on every dashboard page that follows the hovered
or selected game to Dashboard default (pinned, last played, random and other sources stay) and says how many changed;
Cancel in the settings window undoes it.

Tests: `tests/Test-GameFollow.ps1`.

## Extension element widget

**Edit Mode > Add view > StartPage > Extension element** shows a part another extension offers to Playnite themes (a
"custom element"), for a game. Its settings (panel gear > Extension element settings):

- **Element**: the extension (known ones first, marked when not installed, then **Other installed extensions**) and the
  element. For an extension StartPage does not list, type the element name from its documentation.
- **Game**: the hovered game, else the selected game (default); the selected game; the hovered game; or the last played
  game. **Hover delay** (300 ms) waits before switching while you move across a shelf; **Keep the last hovered game**.
- **Look**: **Zoom**, **Fill the panel** (off: centered at its own size), **Show the game's name above it** and **Show
  messages** (no game, extension not installed, unknown element).

StartPage asks the extension for the element (`GetGameViewControl`) and gives it the game (`GameContext`).

**Images in elements that show HTML** (Steam news): these elements use Playnite's HTML renderer, whose own image loading
fails here. Steam news images point to a localized address that answers 404 (the working one is in `data-fallback-src`,
which browsers use and the renderer does not), and its file loader then fails even on a downloaded image. StartPage loads
these images itself (the address, else the fallback), keeps the last 200 in memory, and hands them to the element, so the
news shows its pictures with the extension's own layout. A missing
extension, an unknown element or an error in the extension shows a message in the panel; nothing reaches Playnite.

## UniPlaySong music and StartPage sound

UniPlaySong pauses its music for trailers it can find in Playnite (its *Pause on trailer* option watches Playnite's
MediaElements). StartPage plays its GIFs and videos another way, so before 0.25.10 the music and a StartPage video's sound
played together.

**Extensions > UniPlaySong > Pause its music while a StartPage video with sound plays** (on by default): while a
StartPage video is playing unmuted (background, Image widget, Featured game trailer, intro, transition media), StartPage
sets UniPlaySong's `ThemeOverlayActive` setting, the flag themes use for their own video overlays, and clears it when
no StartPage video is audible for **Music comes back after** (600 ms). **A video counts as sound from volume** (0.02)
ignores near-silent videos. StartPage only clears a pause it made, so a theme's own overlay pause is left alone.

Tests: `tests/Test-ExtensionIntegration.ps1` (catalog, settings, the widget with a stand-in extension, the editor, the
UniPlaySong bridge, the extension tabs).
