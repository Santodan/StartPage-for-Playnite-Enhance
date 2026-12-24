# Playnite sidebar and top bar

![Sidebar and top bar looks](images/sidebar.gif)

Extension settings > **Sidebar and top bar** (step 25.11) changes Playnite's own sidebar and the window's title strip.
It has three tabs: **Sidebar**, **Sidebar buttons** and **Top bar**. Every option applies at once, also while the
settings window is open, and Cancel puts it back.

Nothing is saved in Playnite's settings. StartPage changes the live window only and gives every value back exactly as
the theme had it when you turn an option off, when another view opens (unless **Everywhere** is on), when Playnite
closes, and in Fullscreen mode (which has no sidebar or top bar).

**Everywhere** (above the tabs): also in the library and other views. Off by default: the sidebar, its buttons' look and
the window buttons change only while StartPage is open. Hiding and ordering sidebar buttons always applies everywhere.

## Live preview

The page starts with a live picture of Playnite's own window and a close-up of the sidebar's buttons, so you can see every
change without closing the settings. While the page is open:

- the sidebar's look is applied in every view, also when the library is open behind the settings;
- a sidebar that hides itself stays in view; clear **Keep the sidebar in view when it hides itself** to see it hidden, and
  move the mouse to its edge in the picture to make it slide in;
- moving the mouse over the picture plays the hover animation. Colors that the buttons get under the real mouse (hover glow)
  do not show there.

The preview needs Playnite's desktop window, not minimized.

## What the top bar is while StartPage is open

Playnite's top bar (search, sorting, grouping, view switches, filters) is part of the library view in every theme, so
it is not there while StartPage is open. What remains is the window's caption strip: the title and the minimize,
maximize and close buttons. To use the library top bar's buttons on a dashboard, add the **Toolbar** widget and pick
them there.

## Sidebar tab

- **Sidebar**:
  - **Visible**: as the theme shows it.
  - **Auto-hide**: the dashboard gets the whole width. Moving the mouse to the window edge where the sidebar sits
    makes it slide in over the dashboard; it slides out after **Hide after** once the mouse has left it. While Playnite's
    main menu (the sidebar logo) is open, the sidebar stays.
  - **Hidden**: only the **Playnite sidebar** shortcut shows and hides it (Keymaps → Keyboard, Ctrl+B by default). If
    keyboard shortcuts are off, Hidden works like Auto-hide, so the sidebar can always be reached.
    In both sliding modes, the sidebar accepts keyboard focus while it is revealed.
- **Position**: Playnite's setting, Left, Right, Top or Bottom. The sidebar moves without changing Playnite's own
  **Sidebar position** setting (Playnite settings > Layout): that setting is saved in Playnite's configuration and used
  by every view, so StartPage leaves it alone and only places the sidebar itself (another view, or turning the option
  off, shows it on Playnite's side again; with **Everywhere** it stays where you put it). Top and Bottom turn the
  buttons into a row, the way the themes do for those sides, and the sidebar leaves room for the window buttons where it
  sits under them. Auto-hide follows the chosen edge. In themes whose sidebar floats over the page (Harmony, Mythos), the
  room the theme leaves for it on the page moves along.
- Buttons that grow or glow may reach outside the sidebar. With more buttons than fit, the row scrolls and they are cut at
  its edge.
- **Edge that shows it** (px) and **Hide after** (ms) tune Auto-hide.
- **Sidebar style**: the theme's, or **Glass dock**: a floating, rounded, tinted frame with a border, a shadow and a gap
  from the window edge, optionally only as long as its buttons (centered on its side, like a dock). Its buttons get a
  rounded highlight behind the open view (half strength under the mouse); the theme's icons stay, its own decorations
  around the sidebar are hidden. Corner radius, gap, inner padding, border color, opacity and
  thickness, shadow, highlight color and opacity, the buttons' size and corner radius can be set. If a theme's sidebar
  still takes over more than half the window with the glass dock, StartPage turns the glass dock off again and says so in
  the status line.
- **Look**: **Own background color** with its opacity (without it, a sidebar that slides over the dashboard uses the
  theme's popup background so its buttons stay readable, and the glass dock dark glass; the color is for both styles), **Sidebar opacity** (the whole sidebar) and **Sidebar size**
  (0.5 to 2, scales the whole sidebar), and **Fade the background toward the dashboard** with **How much of it fades**
  (like the shelves' info background: full color at the window edge, clear toward the dashboard; 0.6 fades over 60 % of
  the sidebar, 1 over all of it). It fades your own color, the theme's background or the glass dock; a theme that
  paints its sidebar with a picture is not faded.

## Sidebar buttons tab

Everything here is added on top of the theme's button style, so the theme's look stays and comes back exactly.

- **Layout**: **Buttons** at the start, centered or at the end of the sidebar (or as the theme places them); **Logo
  (Playnite's main menu)** at the start or end edge, just before or just after the buttons, or **in the middle of the
  buttons** like a home button (the buttons split around it; with **Buttons** centered it sits in the middle of the
  sidebar); **Button size**; **Space between buttons** (-1 = the theme's).
- **Theme parts beside the buttons**: some themes add blocks around the buttons (Glassnite Desktop: the logo block and
  its **Options** button, each in a row of its own). StartPage finds them in any theme (every block docked beside the
  buttons, named from the theme) and lists them; for each one choose **Where the theme puts it**, **Before the buttons**,
  **After the buttons** or **Hidden**. With the sidebar on the top or bottom they all go in the one row with the buttons
  (each part's row height becomes its width in the row and its spacing turns with it, so the buttons at the ends keep
  their distance from the ends of the row), and the theme's decorations (Glassnite Desktop's pill) are turned to the
  new side. **Read the buttons again** finds the parts of the theme in use.
- **Hover animation**: the game shelves' hover effects for the sidebar buttons: Zoom, Dock (the neighbors grow too),
  Lift, Bounce, Pop, Wave, Spread, Spotlight, Press, Tilt and Lean, with the size under the mouse, how far it moves away
  from the window edge, how many neighbors it reaches, the tilt and the speed.
- **Icons**: **Own icon colors** (icons, **Under the mouse**, **Open view**); **Icon opacity** (full under the mouse and
  for the open view); **Glow** (off, under the mouse or always) with its color and size.
  Colors work for icons drawn from an icon font (Playnite's and most extensions'); extensions that use a picture as their
  icon, and the theme's logo, keep their own colors (size, opacity, zoom and glow still apply to them).
- **Show, hide and order**: **Hide** hides a button; the arrows change the order. This applies in every view, so
  buttons do not move under the mouse when you leave StartPage. StartPage's own button cannot be hidden. Buttons are
  hidden through the extensions' own sidebar items (in memory only) and moved in Playnite's list, so they come back in
  Playnite's order when the list is cleared (**Playnite's order, show all**) or Playnite closes. Buttons of extensions
  installed later are added at the end; **Read the buttons again** lists them. A button whose extension is not loaded
  now is marked *(not in the sidebar now)*. New sidebar buttons cannot be added: Playnite asks extensions for their
  buttons once, at startup.

## Top bar tab

- **Hide the top bar (StartPage uses the whole window)**: hides the window title and buttons and gives the dashboard the
  space StartPage kept free for them. Playnite's window is then moved by a thin **Drag strip at the top** (6 px by
  default, 0 = none; themes make that area 25 to 66 px tall) or with Windows' keys (Win+arrows). Add **Minimize**,
  **Maximize or restore**, **Close** and **Exit Playnite** to a Toolbar widget to replace the buttons.
- **Window buttons**: Visible, **Show when the mouse is near** (invisible but still clickable), or **Faded** (with
  **Faded opacity**, full when the mouse is near).
- **On the left** (the title moves to the right) and **Close button first**.
- **Button size**, **Space between buttons**, **Zoom under the mouse**, **Own button colors** (with a color under the
  mouse) and **Glow** with its color.
- **Window title**: hide it, or give it its own color and size.
- The **Toolbar** widget has **Minimize**, **Maximize or restore**, **Close** and **Exit Playnite** buttons, to use the
  dashboard's toolbar instead of the window's buttons.
- The strip itself stays: it is where the window is dragged and resized. Its look follows the background (**Keep
  background out of Playnite top bar** on the Background page).

The status line under the tabs says what was found in the current theme: the sidebar and its side (and where it was
moved from), the window buttons and the sidebar buttons.

## Not possible from an extension

- Changing Playnite's own **Sidebar position** setting and the library top bar's switches: they are saved in Playnite's
  configuration, so StartPage places the sidebar itself instead (see **Position**).
- An exact sidebar width (themes fix it in their templates); use **Sidebar size** and **Button size** instead.
- Recoloring picture icons and the theme's logo.
- Removing the caption strip (Windows needs it to move and resize the window).
- Restyling the library's own top bar: it only exists in the library view and belongs to the theme.

The global options belong to Playnite's window. Dashboard profiles carry the [per-page launcher overrides](FULLSCREEN-COMPARISON.md#set-up-a-launcher-on-desktop) for hiding the title bar and auto-hiding the sidebar.
