# Utility widgets

Text, Clock, Image, Divider / spacer, Shortcuts and Notes / checklist. Add them in Edit Mode with **Add view > StartPage > General**; each panel keeps its own settings, saved with the dashboard page and carried by profiles. Their editors (panel **Appearance**) use tabs like the shelf, Featured game and achievement editors and reopen on the last tab used.

## Text

- **Text**: the note itself; **Replace live values in braces** turns on live values (below); an optional website link opens on click (not in Edit Mode).
- **Look**: size, bold, italic (font and color are in the [Appearance tab](PANEL-APPEARANCE.md)), letter case (as typed, UPPERCASE, lowercase, Title Case), underline, alignment, wrapping, **Shrink long text to fit the panel** (lowers the size down to 8 until the text fits), and line height. The space around the text is in Appearance > Frame.
- **Effects**: text opacity and a shadow or glow (color, softness, distance; distance 0 = glow).

### Live values

Used by the Text widget, the clock greeting and the Image widget caption. Unknown names stay as typed.

| Value | Shows |
| --- | --- |
| `{greeting}` | Good morning / afternoon / evening / night |
| `{user}` | Windows user name |
| `{time}`, `{time:HH:mm}` | Current time, optionally in your own format |
| `{date}`, `{date:dddd d MMMM}`, `{shortdate}`, `{weekday}`, `{month}`, `{year}` | Date parts |
| `{games}`, `{installed}`, `{favorites}`, `{played}`, `{hours}` | Library counts and total hours played (refreshed at most once a minute) |
| `{days-until:2027-12-31}`, `{days-since:2020-01-01}` | Countdown or days since a date |

Example: `{greeting}, {user}! {installed} of {games} games installed.`

## Clock

- **Clock**: show the time, the date and a greeting (turn the time off for a date-only widget); **Digital**, **Analog** or **Analog and digital**; a time zone and a label under the time (add several clocks for a world clock); the analog face size, hand thickness, tick marks (hours and minutes, hours, none), numbers, second hand and custom face/rim/hand/second-hand colors.
- **Text**: the time, date and greeting (size, bold, italic, color), time format, seconds, AM/PM, leading zero (09:05), date format and capitalization, greeting text with live values.
- **Layout**: alignment, with **Analog and digital** the digital time below/above/left/right of the analog clock (step 25.7), date below/above/left/right of the time, greeting above/below/left/right of the clock, space between the parts, the 13:37 animation.
- **Language of dates and times** (extension settings > General > Dates and times, step 25.7): month and weekday names and the date/time order for clocks, the Text widget's live values, shelf dates and statistics. **Windows regional format** (default, as before), **Windows display language**, **Playnite's language** or a specific language. Windows formats dates with its regional format, which can differ from the display language.
- **Effects**: shadow or glow behind the whole clock.

## Image

- **Image**: one image, GIF or video, or a **slideshow of a folder** (subfolders, random order, seconds per image, fade and its length, **Next image**).
- **Look**: fit, alignment (for Fit and Original size), opacity, corner radius, blur, horizontal and vertical flips.
- **Playback**: GIF and video playback, as before, plus **Play backwards at the end (boomerang)** (step 25.7): forwards, then backwards; with Loop it keeps going back and forth. **Pause while a game is running** (step 25.7) stops GIFs and videos until the last game closes.
- **Caption**: text over the image with `{file}`, `{folder}`, `{index}`, `{count}` and the live values; size, bold, italic, color, background and position.
- **Click**: open the website link, show the next image, open the file, or nothing.

## Divider / spacer

Choose **Add view > StartPage > General > Divider / spacer** to add a horizontal/vertical separator or leave an area blank. Its gear offers lines, double/triple lines, waves, zigzags, chevrons and repeating circles/squares/diamonds. Configure stroke patterns, thickness with a slider/numeric input, pattern height/spacing, shape fill, length, insets, positioning, opacity and color. Drag dashboard dividers to allocate space; preferred spacing applies to auto-sized panels. Each instance saves independently with dashboard profiles. Under **Connections**, enable **Connect ends to nearby dividers** to bridge widget spacing and form continuous lines or T-junctions; select the start/end and maximum distance. **Match connected divider's appearance** copies a connected divider's styling once while preserving orientation and placement; choose nearest/start/end if needed. A divider can also carry a **label** (a section title on the line) and an **image, GIF or video** on the line, behind it (also in a spacer) or repeated along it.

Step 25.7: the media on the line (Image tab) also has **Play backwards at the end (boomerang)** and **Pause while a game is running**, like the Image widget and backgrounds.

- **Divider**: divider or spacer, orientation, preferred spacing, line type, stroke, thickness, opacity, color, pattern and custom dashes.
- **Placement**: length, inset, position and alignment of the line; where the image and label sit on the line (start, center, end), the gap around them and whether the line is cut there.
- **Image**: an image, GIF or video **on the line** (beside the label), **behind the divider / filling a spacer** (with fit), or **repeated along the line** (still images; GIFs show their first frame). Size, opacity, space between repeats, playback, speed, sound.
- **Movement** (Image tab, for an image on the line): **Runs across and starts again** or **Runs back and forth** (turning around at the ends), seconds to cross, an optional hop (height and speed), the image facing left, standing on the line or centered. A GIF of something walking or galloping then runs along the divider; the label stays in place. It runs even when Windows animation effects are off, unless **Stop when Windows animations are off** is on.
- **Label**: text on the line (a section title), size, style, color and letter case.
- **Connections**: unchanged; the gap around an image or label is kept when the line is drawn by a connection.

## Shortcuts

In dashboard Edit Mode, choose **Add view > StartPage > General > Shortcuts**. Its gear opens **Shortcut settings**, where you can add games, applications, folders, files, websites and links such as `steam://` or `ms-settings:`, set labels/icons, reorder entries and adjust layout, typography and button colors. Application arguments and working directory have separate fields. Shortcuts activate outside Edit Mode; unavailable targets show a disabled button with an explanatory tooltip. Each widget keeps its own list, saved with dashboard profiles. Blank custom-icon fields use native game/application/Windows folder icons, or fetch the website favicon asynchronously. Website icons are cached locally for seven days; sites without a usable favicon keep a Windows web icon. Use the **Launcher grid** layout for a fixed number of columns, show game covers instead of icons, and pick a hover effect.

- **Shortcuts**: games, applications, folders, websites, **files** (open with their app) and **links or commands** (`steam://open/games`, `ms-settings:display`, `discord://`). Each shortcut can have its own tooltip and button color.
- **Layout**: wrap, one row, one column, or a **launcher grid** with a fixed number of columns; icons, labels, labels on one line, tooltips, icon size, button width and height, spacing and padding.
- **Look**: label size and style (font and color are in the [Appearance tab](PANEL-APPEARANCE.md)); games show their icon, cover or background; icon corner radius; hover effect (theme only, grow, lift, glow); button corners, border and colors.

## Random game picker

"What should I play?" (added during the step 25.6 review). On load it flips quickly through the art of matching games, slows down and lands on one; **Roll again** picks another and **Play** starts it (or installs it); clicking the art selects the game in the library (or plays it, or nothing).

- **Games**: installed only, never played only, favorites only, include hidden games, played at most N hours; a new pick each time the dashboard loads (or keep the last one), avoid the last ten picks, roll animation length (0 = straight to the pick).
- **Look**: cover, background or icon art, what a click on the art does, name and playtime/last-played line, name size, art corner radius.
- **Buttons**: show Roll again / Play and their texts.

## Notes / checklist

A checklist or free notes edited right on the dashboard (outside Edit Mode): tick items, type in the add box and press Enter, double-click an item to rename it, hover to remove it. Changes are saved a moment later.

- **Items**: checklist or free notes; the list as text (one item per line, `[x] ` at the start = done), **Uncheck all**, **Remove done items**, **Remove all**.
- **Behaviour**: edit on the dashboard or read-only, add box and its hint, remove buttons, add new items at the top, done items kept in place / moved to the bottom / hidden, strike-through, the "2 of 5 done" counter, done item opacity.
- **Look**: size, style and space between items (font and color are in the [Appearance tab](PANEL-APPEARANCE.md), with the space around the text).

## Trailer video controls (Artwork and Featured game)

With the Trailer artwork, **Show video controls when the mouse moves over the trailer** (Artwork options) adds controls like the big video sites: they appear when the mouse moves over the video and fade out after **Hide after (seconds)** without movement (they stay while the mouse is on them). Play/pause, restart, a seek bar with the time, mute and volume (**Show mute and volume**), at the bottom or **at the top**, with a **Controls size**. Pausing, seeking and sound changes last until the trailer changes; the controls do not appear in Edit Mode.

## Test dashboard

The starter gallery has **Test: step 25.6 utility widgets**: a page with every utility widget set up (live-value text, three clocks, folder slideshow, labelled divider, launcher grid) and a Notes checklist of what to try. If you added it before, **Update my pages** on its card refreshes it in place. Its dividers use media bundled with the extension (`Resources/TestMedia`, drawn by `make_test_media.py`): a spinning-dots GIF, a gold star PNG and a galloping horse GIF that runs back and forth along the bottom line. Apply it as a new dashboard, then pick your own image folder and divider image in Appearance.

## Random file from a folder

Every place that takes an image, GIF or video can use a folder instead and show a random file from it each time it loads, a different one than the last time when the folder has several:

- **Dashboard and page backgrounds**: choose **Folder...** (as before; a new file at each load or refresh interval). Pages with their own background pick again on every page switch; turn on **New random background on every page switch** (Background settings, or the page manager's background section) to also change a shared background on every switch (a folder or the Random game source).
- **Startup intro and page intros**: Media > **Random file from a folder**.
- **Page transitions**: GIF or video during the transition > a folder.
- **Image widget**: Show > **Slideshow of a folder**, then **One random file each load (no slideshow)**, or keep the slideshow.
- **Divider / spacer**: Image > Use > **Random file from a folder (a new one each load)**.

Example files to try it with are in the repository folder [`examples/media`](../examples/media/README.md): `line/` (small GIFs such as a galloping horse, a flying bird and a bouncing ball for dividers) `backgrounds/` (aurora and starfield videos, an ocean GIF and a sunset image) `transitions/` (stripes, pixel dissolve, a burst and a comet for page transitions) and `intros/` (the StartPage logo intro plus neon horizon, particle ring and curtain reveal intros), all full-frame media at 1920x1080.

## Sidebar and top bar

To hide or auto-hide Playnite's sidebar, change its look and buttons, or fade the window buttons, see [Playnite sidebar and top bar](SIDEBAR-AND-TOP-BAR.md).

Shared backgrounds, intros and transition media can cover Playnite's sidebar and top bar, or leave them to the theme:

- **Background**: **Keep background out of Playnite sidebar** and **Keep background out of Playnite top bar** are separate now (older settings with the sidebar option keep the top bar out too, as before).
- **Startup intro and page intros**: with **Whole Playnite window**, **Cover the sidebar** and **Cover the top bar** (both on). The intro is drawn over Playnite's whole window, so it really covers both.
- **Page transitions**: **Show it over the whole Playnite window**, with **Cover the sidebar** and **Cover the top bar**, for every placement. With *Revealed by the effect* the effect brings the media in over the whole window (the wipe along the same line, Fade fading it in, slides from the same side, presets with their incoming motion), it plays, then the same effect uncovers the new page.

## StartPage logo intro

Extension settings > **Startup intro** (and a page's intro) has **Use the StartPage logo intro**: the camera pulls back as a controller and two dashboard panels slide into a house. A pulse of light reveals the StartPage Enhanced name at 1920x1080 and 60 fps. The 4.2 s animation plays once, then a soft reflection repeats every two seconds until Playnite and the dashboard have loaded (at most 30 s). The extension includes `Resources/Intro/startpage-intro.mp4`. You can pick your own file or folder any time.

## Not added

A weather widget was considered and left out: it needs an online weather service (an account key and the user's location sent to a third party). The clock covers dates and time zones; the Text widget's live values cover countdowns and greetings.

Tests: `tests/Test-UtilityWidgets.ps1` (plus SettingsLayout, DividerWidget, ShortcutWidget and ImageWidgetMedia).
