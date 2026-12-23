# Panel appearance

Every widget panel (built-in and external) has the same **Appearance** tab in its Edit Mode settings window, with the pages
**Colors**, **Frame**, **Title** and **Effects**. It is the only place for a widget's look: the font, text color and spacing that the
Text, Notes, Clock, Shortcuts, Divider and Music widgets used to have as well are now here (a button in their own tab opens it).

- **Colors** (font, text, icons, charts, highlights, accent) and the title text work for every panel, each with its own switch.
- **Custom panel** turns on the frame, title style and effects. With it off, the panel follows the Playnite theme.
- The search box above the tabs finds an option in both tabs and opens the page it is on.
- **Reset appearance** restores the look. **Reset widget settings** (Widget tab) restores the widget's own options and keeps your text,
  notes, shortcuts, pictures and labels.

## Quick presets

**Card**, **Glass**, **Gradient**, **Neon**, **Outline** and **Minimal** turn on custom appearance and set the fill, border,
shadow, hover and animation in one click. They keep your title, text/icon/chart/highlight colors, padding and spacing.
Adjust anything afterwards.

## Font

**Colors > Font for all this widget's text** (blank = the theme's font) changes the title and every text of the widget. Library
statistics can still give its values and labels a font each.

## Gradients (step 25.17)

The background, the border and the title can each be **Solid**, a **Linear gradient** (with an angle) or a **Radial gradient**. **Add a color**
puts up to six more colors between the first and the end color, each with its own position.

## Frosted glass (step 25.7)

**Frame > Frosted glass (blurs the background behind)** shows a blurred copy of the dashboard background
behind the panel, under its own fill, with **Frost blur** (4-60). Keep the background opacity low (the **Glass** preset uses
10%) so the frost shows. Featured game and game detail sections have the same option in their section appearance.

- WPF cannot blur what is behind an element, so each visible dashboard background keeps a small blurred snapshot of
  itself (a quarter of its size, one per blur strength in use); a frosted panel paints the part that lies behind it.
- Snapshots refresh every 2 seconds for still backgrounds and about 5 times a second while a GIF plays, the background
  pans/zooms or crossfades, and only while frosted panels are shown; nothing runs while Playnite is minimized.
- Video backgrounds cannot be captured, so panels over a video show their fill only. The desktop shown through the
  Windows 11 window backdrop is not blurred by the panels (Acrylic blurs it itself).
- **Glass** preset: frosted, 10% white fill fading along a 135-degree gradient, a light gradient border, 16 px corners, a
  soft shadow and a subtle hover highlight. Other presets turn the frost off. Older panels load unchanged.

To restyle every panel at once, use **Manage dashboard pages > Theme** (below).

## Widget colors: readable text and Material You (step 25.7)

**Extension settings > Background > Widget colors** applies to every widget that does not set its own colors:

- **Theme colors** (default): the theme's colors. With **With theme colors, keep text readable** (on by default), only text whose theme color is too close to what is behind the widget (contrast below 3:1, for example a dark shelf name over a dark background) switches to near-white or near-black; it follows the background (playlist, schedule, random) and goes back to the theme color when readable again or when the option is off. Panels with their own text color are left alone.
- In every adaptive mode (and the theme safeguard), text on a solid backdrop inside a widget (an info card, an overlay bar, a highlighted row) is judged against that backdrop, so it switches to light text on a dark overlay even when the widget's own surface is light.
- **Readable on any background**: text, titles and icons switch between near-white and near-black by what is actually behind each widget (the background area behind it, under the panel's fill), so shelf names and labels stay readable on any background, also random backgrounds, playlists and schedules. It follows the background as it changes and always reaches at least 4.5:1 contrast.
- **Material You**: a tonal palette from one seed color, the background's most vibrant color (or a **Seed color** you choose with **Seed color from the background** off). Text uses the palette's on-surface color, icons and charts the accent, selections and hovers the accent container. **Material You tone**: automatic (from the background's brightness), dark or light. **Tonal surfaces for panels without their own look** gives plain panels a rounded, translucent surface in the palette (**Surface opacity**). The palette follows the background when it changes.

Each panel can choose for itself in **Appearance > Colors**: follow the dashboard (default), **Theme (and my own colors)**, **Readable** or **Material You**; Featured game and game detail sections have the same choice. Colors you customize in **Colors** (text, icons, charts, highlights) always win; a custom panel title color is kept unless the panel chose its own adaptive mode. The **Material You** quick preset (and the **Material You** dashboard theme) makes a panel's fill the palette surface (rounded 22 px, soft shadow) with Material You colors, whatever the dashboard setting. The dashboard color settings are saved in dashboard profiles.

What is behind a widget is read from the same small background snapshots as frosted glass; video backgrounds cannot be read, so widgets over a video assume a dark background.

## Page look

Step 25.13 replaced the Page look buttons with **Manage dashboard pages > Theme**: Glass, Material You, Color
palette and launcher-style themes that restyle panels, toolbar buttons, shelves and the game popup, transitions and the
background tint at once, with a backup profile and **Reset to the previous look**. See [Dashboard themes](DASHBOARD-THEMES.md).

## Appearance subtabs

| Subtab | Options |
| --- | --- |
| Colors | Widget colors mode; text, icon, chart, highlight and accent color, each optional; the widget's font. The accent colors the theme-styled parts inside the widget. |
| Frame | Background opacity and fill, border fill, width and opacity, gradients (above), frosted glass, corner radius, padding, outer spacing; for Text and Notes also the space around the text. |
| Title | Size, alignment, bold, italic, solid or gradient color, and a line under the title. |
| Effects | Shadow on/off, shadow color, blur, distance, direction and opacity. **Glow color** is used by the hover glow and the glow pulse animation. Distance 0 with a bright color gives a glow. |
| Effects | Hover: background color, grow, lift, brighten background, glow, highlight border (needs a border width), duration and easing (Smooth, Linear, Spring, Snappy, Bounce, Elastic). Plays outside Edit Mode. |
| Effects | Looping animation: Breathe, Float, Pulse, Sway, Glow pulse, Rotate gradient (needs a gradient fill or border), Color shift (between the Background/Border colors and their end colors); cycle length and intensity. |

Looping animations pause while the dashboard is hidden. By default hover and looping animations follow the Windows
**Show animations in Windows** setting (hover changes apply instantly and loops stop when it is off); untick
**Follow the Windows animation setting** to always animate.

Featured game and game detail **sections** use the same editor (Colors, Frame and Effects), without the options a section does not have
(title, font, hover, looping animation).

## Compatibility

Old `config.json` files load with the original look: solid fill, the original shadow (blur 16, distance 3, opacity 0.4),
no hover effects and no animation. Since step 25.17 fonts and text colors saved in a widget move to its Appearance when the layout is
loaded; colors, a font and a title that were saved but not shown (custom panel off) are turned off, so panels look the same.
Dashboards saved by this version and opened in an older one show these texts in the theme's font and color. New enum values are saved as numbers; append new values at the end.

## Code

- Model: `PanelAppearance` in `source/StartPage/Models/Layout/ViewProperties.cs` (`ApplyPreset`, `HistoryKey`, enums
  `PanelFill`, `PanelEasing`, `PanelIdleAnimation`).
- Rendering: `Controls/PanelAppearanceFrame.cs`, attached to the `PanelFrame` border in `Views/GridNodeView.xaml`; its
  `CreateBackground`/`CreateBorderBrush`/`CreateShadow` helpers are shared with `Controls/SectionAppearanceBorder.cs`.
- Editor: `Views/PanelAppearanceView.xaml` (Appearance tab), `Views/Settings/PanelLookEditor.xaml` (also the sections), `Controls/GradientStopsEditor.cs`.
- Tests: `tests/Test-PanelAppearance.ps1`, `tests/Test-WidgetEditors.ps1`, editor checks in `tests/Test-SettingsLayout.ps1`.
