# Game launch and Splash Plus

Since 0.25.9, StartPage works together with [Splash Plus](https://github.com/Ad1Bb/Splash-Plus) by Ad1Bb, the add-on
that shows an animated splash screen while a game starts. StartPage does not need Splash Plus: without it, game starts
behave as before unless you choose otherwise.

The options are in **Extension settings > Extensions > Splash Plus** (Integrations group). The **Extensions** page has one
tab per extension StartPage works together with; more follow with step 25.10.

## How StartPage recognises the splash screen

Splash Plus opens its splash screen when Playnite reports that a game is starting. The splash screen is a window titled
`SplashAddonPlusSplashScreen` that stays on top of everything until the game's window appears, the game closes or the
start is cancelled (or Esc, a click or the gamepad's B button closes it). StartPage looks at the title of each window
Playnite shows, once, when it is first laid out. Nothing runs between launches.

**Splash screens > Splash screen window titles** lists the titles StartPage treats as a splash screen, one per line. Add
the title of another splash screen add-on to use it the same way.

**Use these options**:

- **When a splash screen is shown (Splash Plus)** (default): the options below apply only while a splash screen is
  shown. Games started without one (Splash Plus not installed, or turned off for that game) behave as before.
- **Every time a game starts**: from the moment Playnite reports the start until the game runs (or the splash screen
  closes).
- **Never**: StartPage ignores game starts. Splash Plus still shows its own splash screen: that is turned off in Splash Plus's own settings (globally or per game), not by StartPage.

## During the launch

- **StartPage GIFs and videos**: **Pause them** (default), **Mute their sound**, **Lower their volume** (to **Lowered
  volume**) or **Keep playing**. This covers backgrounds, the Image and Divider widgets, Featured game trailers, intros
  and transition media. The sound fades over **Sound fade (ms)** first.
- **They come back**: **When the splash screen closes** (default; with no splash screen, when the game runs) or **When
  the game closes**. While the game runs, each background's own *While a game runs* option applies as before.
- **End intros, page transitions and the dashboard reveal when a game starts** (on): their media sound would otherwise
  keep playing under the splash screen.
- **Show the running game's background as soon as the game starts** (on): with *Show the running game's background*
  on (Background tab), StartPage switches to it under the splash screen. A cancelled start puts the previous background
  back.

## Launch effect

For games started from a StartPage widget: shelves, Most Played, Featured game (Play button or click action), Random
game, achievement cards (click action Start the game) and game shortcuts.

- **Effect**: None (default), **Fade to a color**, **Blur the dashboard**, **Zoom into the dashboard** or **The game's
  artwork** (its background, or its cover, fades in like the start of a Splash Plus splash screen).
- **Cover**: the whole Playnite window or only the StartPage area.
- **Length**, **Color**, **Color strength**, **Blur**, **Zoom**.
- **Start the game when the effect has finished** (on): the splash screen then fades in over the finished effect. Off,
  the game starts at once and the effect plays under the splash screen.
- **Only when Splash Plus is installed**.
- **Show a text** (`Starting {name}…` by default; `{name}`, `{platform}` and `{source}`, the StartPage widget) and
  **Show the game's cover**.
- **The effect stays** until the splash screen closes (or the game runs), or until the game closes; **Fade out (ms)**.
- A click on the effect after its first second closes it. If Playnite does not start the game (it is already running,
  an error), the effect goes away after a few seconds.
- **Preview launch effect** plays it on a sample dashboard with a random game from your library.
- With *Follow the Windows animation setting* on and Windows animations off, the effect appears and leaves without motion.

## After the game

These run after the last running game closes, once Playnite's window is back (Desktop mode):

- **Open StartPage when the game closes** (unsupported: selects StartPage with Playnite's sidebar button).
- **Go back to the dashboard page the game was started from** (games started from StartPage).
- **Play the dashboard reveal again** (the effect chosen in Edit Mode > Startup animation).

Playnite's own *After launching a game* option (minimize, close to tray) decides whether its window comes back.

## Cancelled starts and safety

The Playnite SDK version StartPage builds against has no "startup cancelled" event. StartPage instead watches the game's
*launching* flag: when Playnite clears it without the game running, the start counts as cancelled and everything is put
back. **Stop waiting for a game after** (120 s by default) ends a start that never reports the game running.

**Splash screens > Last launches** lists the last steps (splash shown and closed, game started, launch ended and why).
With *Enable StartPage debug logging* (Updates and tools) on, the same lines go to the debug log.

Tests: `tests/Test-GameLaunch.ps1` (settings, a stand-in Splash Plus window, media, cancel, modes, launch effects, editor).
