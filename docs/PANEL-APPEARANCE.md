# Panel appearance

Every widget panel (built-in and external) has the same **Appearance** tab in its Edit Mode settings window. Turn on
**Use custom appearance** to unlock the options below. With it off, the panel follows the Playnite theme, and the options
are greyed out.

## Quick presets

**Card**, **Glass**, **Gradient**, **Neon**, **Outline** and **Minimal** turn on custom appearance and set the fill, border,
shadow, hover and animation in one click. They keep your title, text/icon/chart/highlight colors, padding and spacing.
Adjust anything afterwards.

## Font (step 25.7)

**Title > Font for all this widget's text** (blank = the theme's font) changes the title and every text of the widget, also
widgets without a font option of their own (Featured game, game details, achievements, shelves, Random game, toolbar).
Widgets with their own font (Text, Clock, Notes, Divider label, Shortcut labels, Statistics) keep it. Applies while the
panel's custom appearance is on.

## Frosted glass (step 25.7)

**Background and border > Frosted glass (blur the background behind)** shows a blurred copy of the dashboard background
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

To restyle every panel at once, use **Manage dashboard pages > Page look** (below).

## Widget colors: readable text and Material You (step 25.7)

**Extension settings > Background > Widget colors** applies to every widget that does not set its own colors:

- **Theme colors** (default): the theme's colors. With **With theme colors, keep text readable** (on by default), only text whose theme color is too close to what is behind the widget (contrast below 3:1, for example a dark shelf name over a dark background) switches to near-white or near-black; it follows the background (playlist, schedule, random) and goes back to the theme color when readable again or when the option is off. Panels with their own text color are left alone.
- In every adaptive mode (and the theme safeguard), text on a solid backdrop inside a widget (an info card, an overlay bar, a highlighted row) is judged against that backdrop, so it switches to light text on a dark overlay even when the widget's own surface is light.
- **Readable on any background**: text, titles and icons switch between near-white and near-black by what is actually behind each widget (the background area behind it, under the panel's fill), so shelf names and labels stay readable on any background, also random backgrounds, playlists and schedules. It follows the background as it changes and always reaches at least 4.5:1 contrast.
- **Material You**: a tonal palette from one seed color, the background's most vibrant color (or a **Seed color** you choose with **Seed color from the background** off). Text uses the palette's on-surface color, icons and charts the accent, selections and hovers the accent container. **Material You tone**: automatic (from the background's brightness), dark or light. **Tonal surfaces for panels without their own look** gives plain panels a rounded, translucent surface in the palette (**Surface opacity**). The palette follows the background when it changes.

Each panel can choose for itself in **Appearance > Widget colors**: follow the dashboard (default), **Theme (and my own colors)**, **Readable** or **Material You**; Featured game and game detail sections have the same choice. Colors you customize in **Colors** (text, icons, charts, highlights) always win; a custom panel title color is kept unless the panel chose its own adaptive mode. The **Material You** quick preset (and **Page look > Material You look**) makes a panel's fill the palette surface (rounded 22 px, soft shadow) with Material You colors, whatever the dashboard setting. The dashboard color settings are saved in dashboard profiles.

What is behind a widget is read from the same small background snapshots as frosted glass; video backgrounds cannot be read, so widgets over a video assume a dark background.

## Page look

**Manage dashboard pages > Page look**: **Glass look** and **Material You look**, on this page or on every page, apply the Glass or Material You preset to every
widget panel (and to Featured game and game detail sections that already have a look), keeping titles, text colors and
spacing. A dashboard profile is saved first, and **Undo the last look change** puts back the exact previous look of every
changed panel (until Playnite restarts).

## Sections

| Section | Options |
| --- | --- |
| Colors | Background, border, title; optional widget text, icon, chart and highlight colors. |
| Background and border | Background opacity; fill **Solid**, **Linear gradient** or **Radial gradient** with an end color, end opacity and angle (90 = top to bottom); border width, corner radius, padding, outer spacing; border opacity and an optional gradient border end color. |
| Shadow and glow | Shadow on/off, shadow color, blur, distance, direction and opacity. **Glow color** is used by the hover glow and the glow pulse animation. Distance 0 with a bright color gives a glow. |
| Title | Size, alignment, bold, italic and a line under the title (title color at low opacity). |
| Hover effects | Grow, lift, brighten background, glow, highlight border (needs a border width), duration and easing (Smooth, Linear, Spring, Snappy, Bounce, Elastic). Plays outside Edit Mode. |
| Animation | Looping animation: Breathe, Float, Pulse, Sway, Glow pulse, Rotate gradient (needs a gradient fill or border), Color shift (between the Background/Border colors and their end colors); cycle length and intensity. |

Looping animations pause while the dashboard is hidden. By default hover and looping animations follow the Windows
**Show animations in Windows** setting (hover changes apply instantly and loops stop when it is off); untick
**Follow the Windows 'Show animations' setting** to always animate.

Featured game and game detail **sections** reuse the gradient fill, gradient border and shadow options in their own
section appearance editor (**Gradient and shadow**).

## Compatibility

Old `config.json` files load with the original look: solid fill, the original shadow (blur 16, distance 3, opacity 0.4),
no hover effects and no animation. New enum values are saved as numbers; append new values at the end.

## Code

- Model: `PanelAppearance` in `source/StartPage/Models/Layout/ViewProperties.cs` (`ApplyPreset`, `HistoryKey`, enums
  `PanelFill`, `PanelEasing`, `PanelIdleAnimation`).
- Rendering: `Controls/PanelAppearanceFrame.cs`, attached to the `PanelFrame` border in `Views/GridNodeView.xaml`; its
  `CreateBackground`/`CreateBorderBrush`/`CreateShadow` helpers are shared with `Controls/SectionAppearanceBorder.cs`.
- Editor: `Views/PanelAppearanceView.xaml` (Appearance tab), `Views/Settings/SectionAppearanceSettingsView.xaml`.
- Tests: `tests/Test-PanelAppearance.ps1`, editor checks in `tests/Test-SettingsLayout.ps1`.
