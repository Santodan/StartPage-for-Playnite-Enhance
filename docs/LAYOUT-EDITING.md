# Edit Mode and layout editing

Enter Edit Mode from the dashboard's right-click menu (**Enter Edit Mode**), the toolbar's **Edit Mode** button,
**Ctrl+E**, or the **Edit layout** button on an empty page.

## The Edit Mode bar

While editing, a bar at the bottom of StartPage replaces the old single exit button:

- **Undo** / **Redo** (Ctrl+Z / Ctrl+Y or Ctrl+Shift+Z): every change since you entered Edit Mode, up to 100 steps.
  This covers splitting, merging, removing, resizing, dragging, alignment, padding, panel options, the title toggle, panel
  appearance and the settings of StartPage's own widgets, including a shelf widget's shelves. Undo rebuilds only the widgets
  whose settings changed; the others keep running. Everything done in one visit to a widget's settings or the panel
  properties counts as one step. Widgets from other extensions keep their settings inside that extension, so only their
  place and panel appearance are undone.
- **Outline**: lists every panel of the page as a tree, with its name and size. Picking one highlights it on the
  dashboard; **Properties...**, **Lock / unlock** and **Remove panel** act on it. Useful for tiny or deeply nested panels.
- **Clear page**: removes every widget and panel, leaving one empty panel. Undo brings them back.
- **Sizes**: shows each panel's name, its size in pixels and its sizing mode (share, fixed, fit content, limits, locked).
- **Quick buttons**: small buttons on the panel under the mouse to split into two columns or rows, duplicate the widget,
  swap with the next panel, lock and remove.
- **Snap**: the step used when dragging the dividers between panels (off, 5, 10, 20 or 50 px).
- **Tips**: shows the Edit Mode tips again.
- **Discard changes**: leaves Edit Mode and restores the layout as it was when you entered it.
- **Exit Edit Mode** (or Esc): saves and leaves.

The **Widget settings** window has two tabs: **Widget** (that widget's own settings) and **Appearance** (panel background, border, title, colors and spacing). Widgets without their own settings show only Appearance. It also has **Revert** (in Edit Mode), which undoes every change made since it opened.

The first time you enter Edit Mode, a tips card explains the basics. **Hide** closes it until next time, **Don't show
again** turns it off (the **Tips** button or the extension settings turn it back on).

## Panel menu (right-click a panel in Edit Mode)

- **Widget**: copy, cut and paste a widget with its settings (Ctrl+C / Ctrl+X / Ctrl+V on the panel under the mouse);
  duplicate it to the right (Ctrl+D) or below; copy and paste only the panel appearance (background, border, title,
  colors); swap with the previous or next panel; **Move to page** or **Copy to page** places it in a new panel at the end
  of another page. Copies are independent: they get their own settings (a shelf copy gets its own shelves). Extension
  widgets that allow a single copy cannot be copied.
- **Panel properties...** (also at the top of the menu): one editor for the panel's **name** (shown in Edit Mode and in
  the outline), **lock** (a locked panel cannot be moved, resized, split, merged or removed, and the dividers next to it are
  fixed), **size** (type `40%` for a share of the space used by proportional panels, `300px` or `300` for a fixed size,
  `2*` for a weight or `auto` to fit the widget, then Enter; or use Proportional, Fixed now, Fit content, Equal
  row/column), **size limits** (minimum and maximum pixels), **hide on small sizes** (hide the panel while StartPage is
  narrower or shorter than a size; **Now** uses the current size; a hidden panel stays visible in Edit Mode, dimmed and
  marked "hidden at this size"), **padding** and **alignment**. **Revert** undoes everything changed since it opened;
  **Close** keeps the changes as one undo step.
- **Panel**: **Lock panel**, **Proportional size**, **Fixed at current size**, **Fit content** and **Make panels in this row
  or column equal** as quick actions.
- **Split into**: 2, 3 or 4 columns or rows at once, or columns/rows at 1:2, 2:1 or 1:2:1. The widget stays in the first panel.
- The existing split, merge, alignment, padding and remove options are unchanged.

## Dragging widgets

Drag a widget onto another panel. A highlighted area shows what will happen:

- **Middle of the panel**: swap the two widgets.
- **Outer quarter of a side**: insert the widget in a new panel on that side. Its old panel, now empty, is removed.
- Hold **Ctrl** while dropping to copy instead of move (a copy dropped in the middle needs an empty panel).

The swap no longer happens while you are still dragging, so moving across other panels does not shuffle them.

## Page layout

**Manage dashboard pages > Page layout** sets the space between panels on that page (0 to 40 px, default 5). Dividers stay at
least 5 px wide in Edit Mode so they can still be dragged.

## Layouts for other window sizes

A page can arrange the same widgets differently for a narrow, wide or maximized window, another monitor, portrait
orientation or another display scaling. Nothing changes until you add a layout.

1. Turn on Edit Mode and click **Layouts** in the bar.
2. Under **Add a layout**, choose one:
   - **One column**: every widget below the other, used below 900 px. The page scrolls.
   - **Two columns**: used from 900 to 1400 px.
   - **Ultrawide**: a copy of the layout shown now, used from 2000 px.
   - **Maximized**: a copy of the layout shown now, used while the window is maximized.
   - **Copy**: a copy that stays off until you set when it is used.
3. Arrange it like any page, and change when it is used in the same card. **Preview at this layout's width** narrows the
   page without resizing Playnite.

How it works:

- The **Normal** layout is used when no other one matches. If several match, the first in the list wins
  (**Move up** / **Move down**). The card shows the current size and why a layout is used.
- All conditions of a layout must be true. A limit of 0 means no limit. Widths are those of the dashboard, not of the whole
  window, and are already corrected for display scaling.
- The layout changes shortly after you stop resizing, and not while Edit Mode is on.
- A widget has one set of settings; a layout can only show some of them differently (below). Removing it in an extra layout only leaves it out there: it is listed
  under **Widgets this layout leaves out**, where **Place** puts it back. Removing it in the Normal layout deletes it from
  the page. A widget added in an extra layout is also added to the Normal one.
- **Page height** makes a layout higher than the window, so it scrolls. **Widget size** scales its widgets from 50 to 200%.
- **Background in this layout** places the background picture differently: fill, fit or stretch, position and zoom.
- **One widget in this layout** changes a single widget for this layout only. What you do not change keeps following the
  widget's own settings, and **Reset** gives them all back.
  - Every widget: its size (50 to 200%, on top of the layout's widget size).
  - Shelves: style and direction (row, grid, compact list, wide cards, banner stack), number of columns of a cover grid,
    cover width, title and details of the games, text and icon size, and space between games. It counts for all shelves in
    the widget. Columns give the covers a width from 80 to 500 px, so a very narrow shelf shows fewer. The banner stack keeps
    its own size.
  - Toolbar: direction, button labels, text and icon size, and space between buttons.
- The panel gap, panel padding and panel sizes also belong to the layout you are editing.
- Selection and scroll position stay when the layout changes. A shelf that changes its style starts at the beginning.
- Copied pages, page exports and profiles include the layouts. An older version of StartPage ignores them and shows the
  Normal layout; if that version saves the settings, the extra layouts are lost.

## Extension settings

**General > Edit Mode** has the tips, sizes and quick-button switches, the divider snap step and the **Edit Mode color**
used for panel outlines, the highlighted panel and drop targets. **General > Dashboard** has **Show a hint card on empty
pages**: an empty page shows a card with **Edit layout**, **Dashboard profiles...** and **Manage pages...**.

Panel names, locks, sizes, limits, responsive rules and the panel gap are saved with the page and travel with dashboard profiles.
Layouts saved before these options load unchanged.

## Keyboard shortcuts

**General > Pages and navigation** in the extension settings lists every shortcut. Click a box and press the keys
(Backspace clears it); **Reset shortcuts** restores the defaults. Defaults: Ctrl+PageUp/PageDown previous/next page,
Ctrl+Home/End first/last page, Ctrl+1 to Ctrl+9 the page at that position (the modifier can be Ctrl, Alt, Ctrl+Shift,
Ctrl+Alt, none or off), Ctrl+E Edit Mode, and in Edit Mode Ctrl+Z undo, Ctrl+Y or Ctrl+Shift+Z redo, Ctrl+C/X/V copy, cut
or paste and Ctrl+D duplicate the widget under the mouse. A key used twice is reported in red.

## Restart Playnite

Add **Restart Playnite** from **Toolbar settings > Toolbar items**. It saves the dashboard and restarts Playnite the way
Playnite does after changing a setting that needs a restart (library and settings are saved first). It asks first unless
**General > Dashboard > Ask before the toolbar's Restart Playnite button restarts Playnite** is off, and always asks while a
game is running.
