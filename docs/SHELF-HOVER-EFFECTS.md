# Game shelf hover effects

Open a shelf's settings (the button beside its name, or the shelf widget's gear > Shelves) and choose the **Hover** tab. Settings apply to that shelf and persist in dashboard profiles. The text under **Effect** describes the chosen effect. The Most Played widget uses the same effects: its gear > Widget tab > **Hover** page shows this tab for all Most Played widgets (default: Classic growing from the center).

Keyboard and controller navigation applies the chosen effect to the focused game. Moving the mouse hands hover back to the pointer. To change the controller inputs, open **Extension settings → Keymaps → Controller**. Select an action, choose **Bind with controller**, and press the button you want to use.

- **Classic:** the previous subtle 5% hover zoom (the default).
- **None:** no movement or magnification; optional glow/dimming still work.
- **Dock magnification:** cards near the pointer grow smoothly, with a falloff across neighboring games. The focused item is raised above nearby cards. Horizontal rows use horizontal distance; grids/lists use two-dimensional proximity.
- **Zoom:** enlarge the hovered card.
- **Lift:** enlarge and raise it.
- **Tilt:** enlarge it and rotate slightly toward the pointer.
- **Bounce:** a short overshoot before settling into the enlarged/raised state.
- **Pop:** the hovered game springs in larger with a strong overshoot.
- **Wave:** games near the pointer rise in a wave without growing (uses reach and falloff).
- **Spotlight:** the hovered game grows while every other game shrinks and fades (uses the **Other games** size and opacity).
- **Press:** the hovered game shrinks slightly, like a pressed button.
- **Lean:** the hovered game grows and leans by the tilt angle.
- **Perspective:** the hovered game grows and slants toward the pointer, up to the tilt angle.
- **Spread:** the hovered game grows and its neighbours move aside by the spread distance (uses reach and falloff).
- **Pulse:** the hovered game grows and keeps gently pulsing while the pointer stays on it.
- **Float:** the hovered game rises and keeps bobbing up and down while the pointer stays on it.
- **Wiggle:** the hovered game grows and wiggles once by the tilt angle.

- **Custom:** build your own effect (see below).

## Custom effect

Choose **Custom (build your own)**, or pick any effect and press **Customize this effect**: its look is copied into the
Custom fields, so you can start from it and change anything. The **Custom effect** section then shows:

- **Hovered game:** size (0.5-2, 1 = unchanged), transparency, move up/down and left/right (-80 to 80 px), rotate
  (-45 to 45 degrees) and slant (-30 to 30 degrees).
- **Follow the pointer:** turn, slant and slide toward the pointer.
- **Nearby games:** let nearby games follow the hovered game (weaker with distance, using Reach and Falloff, with a
  strength from 0 to 1), and push nearby games aside by a distance.
- **Start and repeat:** how it starts (smooth with the chosen easing, overshoot, or bounce) and what it does while
  hovered: stay still, pulse (size in %), float (px), sway side to side (degrees), wiggle once (degrees) or spin once.
  The cycle length is under Timing.

Timing, the other-game options (dim, shrink, blur), glow and shadow, extra rotation and grow-from all still apply to a
Custom effect.

**Use this hover on** copies every option on the Hover tab to the chosen shelves: the other shelves of this widget, every
shelf on this dashboard page every shelf on every dashboard page, or the Most Played widget (whose Hover tab copies to shelves too). Their games,
filters and look stay unchanged.

## Options

Options, grouped on the Hover tab:

- **Size and movement:** grow from the bottom, top or center; falloff (smooth, linear for a wide effect, sharp for a narrow one) for Dock, Wave and Spread; maximum magnification, reach, lift, tilt/lean angle, spread distance and an **extra rotation** (-20 to 20 degrees) that turns the hovered game in any effect except None.
- **Timing:** response duration, **return duration** (how long games take to settle; 0 = same as response), **delay before it starts** (up to 1 s, so sweeping across a shelf stays calm), the pulse/float/wiggle cycle length, and easing: Smooth, Linear, Spring, Ease in and out, Snappy, Bounce or Elastic.
- **Other games:** dim them (opacity), **shrink them** (size 0.6-1) and **blur them** (radius 0-20). Blur adds drawing work on large shelves.
- **Glow and shadow:** color, softness, **strength**, **shadow distance** and **shadow direction**. Distance 0 is an even glow; a larger distance with a dark color is a drop shadow (270 = straight down).

All new options are off or neutral on existing shelves, so they keep animating as before. **Reset hover animations** restores all of them.

Classic uses the original 1.05 scale and 100 ms response; its size and timing options do not apply.

Optional **Dim other games** emphasizes the active card; dock mode fades this emphasis by proximity. **Glow** adds a configurable colored outline/shadow around the focused card, with a color picker and bounded radius.

**Allow enlarged artwork outside the widget** draws enlarged cards in a dashboard overlay. Normal card sizes, shelf dimensions and spacing stay unchanged. Artwork can extend over nearby widgets, while remaining within the dashboard window. Settings and notification panels remain above it. Disable this option to keep the animation inside the normal shelf drawing area.

Buttons and clicks follow the artwork: the real game card underneath gets the same size, movement and rotation as the drawn artwork, so the play/install and info buttons sit exactly where they are drawn. When the pointer moves from the shelf onto the part of the enlarged artwork that reaches outside the shelf, the hover stays on and that part takes the clicks (buttons, a click on the cover, and a double-click to play). The buttons stay visible while a game is hovered. The hover ends when the pointer leaves the artwork. The whole card, including metadata, scales together.

When Windows animations are off (Settings > Accessibility > Visual effects > Animation effects) and the shelf follows that preference, the Hover tab shows a notice at the top: effects then jump without motion and Pulse, Float, Wiggle and Custom repeats do not play. **Play hover animations anyway** turns the preference off for that shelf.

Windows animation preferences are respected by default: disabling animations changes focus size/appearance instantly instead of animating it. Uncheck that option to explicitly enable motion. Close the settings menu and hover games to try changes. **Reset hover animations** restores Classic and disables glow/dimming.

Effects operate on realized WPF item containers and animate render transforms/opacity. They do not change game filters or query the library. Neighbor updates are coalesced to at most one update per WPF render frame, and original transforms, opacity, effects, stacking order and padding are restored when containers unload. Glow is optional because it adds rendering work.

Color pickers are grouped under collapsed **Colors** sections in the appearance editors, including hover glow colors.

Grouped shelves keep their normal header and card layout. Cover-row artwork uses the configured cover width and aspect ratio. Hover effects never shrink cards or reserve extra layout space.

The details popup stays open while the pointer moves from game to game and closes a moment (about 0.16 s) after it leaves
the games; its trailer follows a game once the pointer rests on it (0.25 s), so sweeping across a shelf does not load a
video for every game (step 25.11). Step 25.12: the open and close delays, the trailer delay and the open animation are
popup settings (widget settings > Game details popup > Timing; see SHELVES.md).

Disable **Show game details popup on hover** in an individual shelf's settings to hide the floating game information panel. The option does not remove card metadata, play/info buttons, or hover animations. The global shelf details preference still applies when this option is enabled.

For stuttering, enable logging in extension **Settings > Debug**, hover across several games, then move the pointer outside the shelf. The existing `diagnostics/startpage-debug.log` includes `Shelf hover performance` summaries: frame gaps over 34 ms, maximum frame gap, update CPU time, input queue delay, focus changes, overlay creation/removal counts and WPF rendering tier. `Shelf hover enter` records detail/background update time. Frame samples stay in memory; summaries are written after leaving the shelf, without per-frame disk writes. Compare a run with the details popup enabled to one with it disabled.

Hovering a game updates the background only when its source is **Last hovered**. Disabling the details popup also skips updating its target and metadata model. Diagnostic frame counts ignore duplicate WPF callbacks with the same rendering timestamp.

**Grow from** selects the bottom (moving up) for a shelf at the bottom, the top (moving down) for one at the top, or the center. Magnification grows from the bottom or top edge respectively, and Dock/Lift/Bounce movement follows that direction. Direction is saved per shelf and in profiles; reset restores Up.
