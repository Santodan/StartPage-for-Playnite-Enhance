# Panel appearance

Every widget panel (built-in and external) has the same **Appearance** tab in its Edit Mode settings window. Turn on
**Use custom appearance** to unlock the options below. With it off, the panel follows the Playnite theme, and the options
are greyed out.

## Quick presets

**Card**, **Glass**, **Gradient**, **Neon**, **Outline** and **Minimal** turn on custom appearance and set the fill, border,
shadow, hover and animation in one click. They keep your title, text/icon/chart/highlight colors, padding and spacing.
Adjust anything afterwards.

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
