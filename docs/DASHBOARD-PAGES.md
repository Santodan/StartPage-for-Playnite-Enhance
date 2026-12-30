# Dashboard pages and the toolbar widget

## Add and configure a toolbar

1. Enter StartPage **Edit Mode**.
2. Select a panel and choose **Add view > StartPage > Toolbar**.
3. Open the toolbar panel’s gear menu and choose **Widget**.
4. Under **Items**, choose an item by its actual icon preview and name, then click **Add item**. Each item is one row: change its dropdown to replace it, use the up/down arrows to reorder, ✕ to remove, and ⋯ to set its group, a custom label and (for extensions) how it opens.
5. Under **Toolbar layout**, choose horizontal/vertical layout, icons, labels, text size, and spacing. Horizontal toolbars wrap when necessary.
6. Leave Edit Mode to use the toolbar normally.

The initial items are previous page, page selector, next page, and manage pages. Multiple toolbar widgets have independent settings. A blank custom label uses the default/native title. If both icons and labels are disabled, buttons retain text when needed to stay identifiable. Use the panel's existing **Appearance settings** for colors, backgrounds, borders, and spacing.

### Toolbar buttons (step 25.7)

**Toolbar settings > Buttons** changes how the buttons look. **Button style**: **Theme** (Playnite's own buttons, as before), **Flat** (transparent until hovered), **Filled**, **Outlined** or **Pill** (fully rounded). Then the button, hover, pressed-in (Edit Mode, notifications, open menus) and outline colors, a **Text and icon color**, opacity, corner radius, outline width, height (0 = automatic), side and top/bottom padding, **Icon size**, **Label under the icon** and a **Hover effect** (Grow, Lift, Glow). Padding, height, icon size, text color and the hover effect also work with the Theme style. Each item in **Items** can have its **Own button color**. **Reset buttons** returns to the theme look. Older toolbars load unchanged.

### Window buttons (step 25.11)

The toolbar items **Minimize Playnite**, **Maximize or restore Playnite**, **Close Playnite's window** and **Exit Playnite**
can replace the window's own buttons (for example with **Sidebar and top bar > Top bar > Window buttons** set to show only
when the mouse is near). Close behaves like Playnite's close button (it follows Playnite's *close to the tray* setting);
Exit quits Playnite through its own Exit command, as the tray menu does.

## Dashboard pages

Use the toolbar's selector or arrows to change pages. Arrows are disabled at the first/last page. Choose **Manage dashboard pages** to create, rename, reorder, or delete pages, or to configure the current page's background.

Without a toolbar, right-click StartPage's background and select **Manage dashboard pages...**, **Previous dashboard page**, or **Next dashboard page**. The old fixed top-left page bar is no longer used.

Your original layout becomes **Main**. New pages start empty and copy the current page's background settings independently. Add your preferred widgets and toolbar to each page. Layouts, widget settings, background settings, page order, and the selected page persist across restarts. Switching pages exits Edit Mode.

**One window** (step 25.13, Extension settings > Dashboard > **Dashboard settings**): instead of separate panels, Manage dashboard pages, Dashboard profiles and a widget's gear open one settings window. On the left it lists **Pages**, **Profiles** and every widget of every page (grouped by page, by panel title or widget name, with a search box); the chosen item's usual editor opens on the right, in the same window (move or resize it as one). Picking another item keeps the page manager's changes (like Done) and switches to the widget's page when needed; closing the editor (Close, Escape or a click beside it) or the list's **Close** closes the window, and **Extension settings...** opens the extension settings. **All dashboard settings** (dashboard right-click menu, or the toolbar button of that name) opens it in either mode.

The page manager has four tabs (step 25.13): **This page** (name, icon, layout spacing, background), **Pages** (order, create, navigation and start page, delete), **Motion** (transitions, page intro, dashboard reveal) and **Theme**. It reopens on the last tab. Dashboard profiles has **My profiles** and **Clean up**, plus a shortcut to **Theme > Dashboard layouts**.

**Theme** (step 25.13, was Page look; with **Save my current look**) restyles the page, or every page, at once: Glass, Material You, Color palette and launcher-style themes for panels, toolbar buttons, shelves and the game popup, transitions, background tint and page accent, with a backup profile and **Reset to the previous look**; see [Dashboard themes](DASHBOARD-THEMES.md).

The page manager remains inside Playnite. Close it with Done, Escape, or a click outside it. Deletion requires confirmation and leaves at least one page; it removes that page's widget configuration, not games or local images.

## Native toolbar items

The widget exposes these native Playnite toolbar controls:

- Main menu.
- Search button and library search box.
- View settings, filter presets, grouping, and sorting dropdowns.
- Details, grid, and list view switches.
- Random game selection, including selection from the current view.
- Explorer panel, filters panel, and notifications panel.
- Playnite updates. Besides Playnite's own check, which only covers Playnite and the official add-on list, this asks
  every extension that offers its own update check. Those extensions report updates as Playnite notifications, so
  Playnite's window can still say that there are no updates. To take part, an extension's plugin class needs a public
  method `CheckForUpdatesNow()` without parameters, preferably returning a `Task`. It is called on a background thread.
- Global operation progress, status text, and cancel action.
- Extension buttons supplied to Playnite's native toolbar.

**StartPage settings** (gear) opens this extension's settings directly. Playnite's **View settings** menu belongs to the top bar of the library view, which is usually not there while the dashboard shows; a View settings button then opens the StartPage settings too, instead of being greyed out.

Native actions use Playnite's own commands and availability checks. Dropdowns open the existing menus at the widget button and restore their original placement/context afterward. Original toolbar controls remain in their original locations.

Some items operate on the library view rather than the dashboard layout. A native command can be disabled in a context where Playnite does not allow it. This widget does not bypass those restrictions.

## Missing items and themes

The native toolbar is discovered from the current desktop theme. If a theme omits a native control, its menu/search binding may be unavailable; the chosen item stays saved and is disabled rather than crashing or disappearing from configuration. Basic commands can fall back to the desktop view model when available.

Use **Refresh native items** in the toolbar editor after the native toolbar or extensions change. Extension buttons are identified by their supplied titles because Playnite does not give them persistent IDs. If a title changes, including after changing language, select the replacement item in the editor.

Extensions that permit only one dashboard widget instance remain limited to one across pages. Toolbar, clock, text, image, and game-shelf widgets support independent multiple instances.


### Matching the native icon toolbar

The picker and widget use the native toolbar's icon templates and extension-provided font glyphs, images, and vector icons. Original native controls stay in place. In **Toolbar layout**, keep **Show icons** enabled and disable **Show labels** for the icon-only appearance of the Playnite toolbar.

Extension actions appear as **Extension: <name>** with an icon preview. If the native toolbar initializes after the editor opens, use **Refresh native items**. Existing choices remain selected when refreshed.


## Groups and alignment

Open **Toolbar settings > Groups**. The initial **Main** group contains existing items. Center that group to center a single icon row, or add groups and choose left/center/right and top/center/bottom alignment independently. Assign each toolbar item using its **Group** dropdown. Groups can fill weighted shares of available space, fit their contents, or use fixed pixel sizes; items keep their configured order inside each group. Removing a group moves its items to a remaining group.

Labels and editor text use the theme's text brush. Native icons prefer the active theme's templates and original icon visuals; missing templates use Playnite's corresponding default icon-font glyphs. Page management has its own page icon, distinct from view settings.

Filter and notification entries are toolbar toggle buttons that invoke the native panel controls. Refreshing native items cannot write a missing selection back to your configuration. Selected temporarily unavailable extension entries retain their last-known title/icon in the editor. New extension identifiers use their activation-provider assembly and item position; older title-based choices are upgraded when resolved, so changing a button title does not discard the selected extension.

Native toolbar buttons can initialize after the dashboard. The widget retries unresolved entries while loaded, and Refresh native items also refreshes the widget itself. Saved extension selections do not need to be re-added after late initialization. Repeated editor labels explicitly use the active theme text style and brush.

Extension buttons also fall back to the loaded extension?s SDK toolbar items, independently of the theme?s native toolbar controls. Their original icons and activation callbacks are used. Refresh native items clears the provider cache. If an entry still cannot resolve, the Playnite debug log records its saved ID and discovered extension IDs for diagnosis.


## Choose how an extension opens

Each extension item has **Open extension** under **Toolbar settings > Items**:

- **Automatic (overlay when supported)** preserves PlayniteAchievements' existing overlay action. Other extensions open their real extension page when one is available.
- **Extension page (when available)** opens the native extension page, including for PlayniteAchievements, instead of its toolbar overlay action.

An extension without a page keeps its native action (for example, a service-specific dialog). No extension controls are reparented or forced into an unsupported overlay. Page routing uses Playnite's existing page-selection command and is resolved when clicked.

A provider's native toolbar **Visible** flag controls whether its original icon is shown; it does not disable an item explicitly selected for this widget. The widget respects actual command availability. The previous generic ?unavailable in the current Playnite theme/context? tooltip could be triggered by that visibility flag; extension items now have a more specific unavailable-action/page message when no usable route exists.


## Add sidebar-only extensions

The picker includes both **Extension: ...** top-toolbar actions and **Sidebar: ...** entries. Use the Sidebar entries for extensions such as Aniki Helper that do not publish a top-toolbar button. Click **Refresh native items** after installing this build if the editor is already open.

Sidebar entries use their provided icons and the native sidebar navigation/action. They always open the corresponding page/action, so the overlay/page selector is shown only for top-toolbar extension actions. An extension can appear twice when it offers both a top-toolbar action and a sidebar page; these are separate choices. Sidebar selection identifiers do not depend on the displayed title.


## Group sizing and appearance

Under **Toolbar settings > Groups**, select a group and use **Group size**:

- **Fill available space:** shares remaining room with the other Fill groups. A share of 2 gets twice the room of a share of 1 along the toolbar direction.
- **Fit contents:** sizes the group to its items, padding, and border.
- **Fixed size:** uses the entered width or height in pixels. Very small sizes can clip controls.

Width and height are independent. In a horizontal toolbar, width determines each group's column; in a vertical toolbar, height determines each group's row. Alignment positions the contents within the group.

In **Group appearance**, enable a background and use the color picker, opacity slider/numeric field, border color picker, border width, corner radius, internal padding, and outer spacing. Background opacity affects only the background, not icons or labels. Fixed width/height includes padding and border; outer spacing is added outside. **Reset group appearance** clears decoration/spacing while preserving its sizing, alignment, and items.

## Delete several pages without opening them

Open **Manage dashboard pages > Pages**. Select pages from the list with Ctrl-click or Shift-click. Selecting them keeps the current dashboard open. Choose **Delete selected pages...**, then confirm with **Delete**. At least one page must remain, so selecting every page disables deletion. Removing inactive pages keeps the current page and its live widgets in place; removing the active page switches to a surviving page first. Press **Done** to save the deletions. Closing or dismissing the manager without Done restores the pending changes.

New Toolbar widgets include previous page, page selection, next page, Manage dashboard pages, Manage dashboard profiles, quick Add page and quick Remove page by default. Profiles use a stacked-layouts bookmark icon. Existing customized toolbar item lists are preserved; add Manage dashboard profiles from their settings if needed.

## Quick toolbar page actions

New toolbar widgets include **Add dashboard page** (+) and **Remove current dashboard page** (-). Add creates and saves a page immediately with a fitted toolbar above an empty content panel. Remove opens a small in-app confirmation, then switches to a surviving page and saves the removal. Cancel or Escape leaves the page unchanged. The final remaining page cannot be removed. Both quick actions are disabled while switching pages or editing pages in the manager. Existing toolbar item lists are preserved; add these actions through Toolbar settings.

## Organize toolbar items by group

In **Toolbar settings > Items**, select a group to show only its items. **Add item** uses that group, and the arrows reorder items within it. Each item still has a Group selector for moving it to another group; it immediately leaves the current list. The **Groups** tab is available for naming, sizing, styling and ordering the groups. Removing a group moves its items to a remaining group.

## Reorder pages without opening them

Open **Manage dashboard pages > Pages**, select one page in the list, and choose **Move up**, **Move down**, **Move to first** or **Move to last**. Selecting this list does not open the page. The order controls the toolbar page selector and previous/next navigation. Press **Done** to save; dismissing the manager restores the previous order. Moving a page to first does not rename it or change the existing behavior of reopening the last active dashboard.

## Unified widget settings

In Edit Mode, use the gear in the top-right corner of a populated panel. It replaces the Appearance text button and the separate widget settings popup. The same movable/resizable in-app window contains specialized controls, panel appearance, and any settings advertised by the widget provider.

Game Shelves and Most Played keep their existing editors in this window. External provider controls are included through the StartPage SDK rather than recreated. Recent Achievements already uses its appearance settings; its shared provider choice remains in Common settings. Individual shelf filter/appearance menus still configure each shelf separately.

The chart/section editing buttons sit beside the gear. Right-click > Widget settings opens the same window. Empty panels have no settings gear.

## Independent panel resizing

For a layout with aligned top/bottom rows, enter Edit Mode and open a widget's **gear > Panel layout > Make column heights independent**. The editor closes and each column gets its own horizontal divider. Drag the divider in the right column to extend its upper widget downward while retaining the left column's heights. The lower-right widget uses the remaining height in that column.

**Make row widths independent** provides the corresponding arrangement for aligned columns: each row gets its own vertical divider. Both actions are also in the panel's right-click menu.

These actions regroup existing panels rather than recreate widgets. They preserve widget identities, settings, cached controls and initial proportions, including a fixed/auto-height toolbar above the content. Resized proportions persist in the dashboard and profiles. The options appear in Panel layout only when the selected widget belongs to a compatible aligned group with matching subdivisions; other flexible siblings outside the group prevent conversion. This uses nested splits; it does not create overlapping/free-positioned panels.

## Widget picker folders

In Edit Mode, **Add view > StartPage** groups widgets into **General**, **Achievements**, **Library**, and **Game details**. The game-detail entries (artwork, title, description, activity, details, library information, scores, links, actions and Featured game) are together below Library. Existing extension-provider menus keep their own entries. Disabled items still indicate single-instance widgets that are already placed on a page.

## Compact text editors

Where a widget has multiple text elements, its formatting editor uses a **Text element** dropdown and shows only that element's controls. This applies to achievement widgets, clock time/date, featured-game title/description/metadata, statistic values/labels, shelf title/metadata and applicable standalone game text. Widgets with just one applicable text element keep a direct editor. Selection changes only which controls are visible; formatting values, inheritance, theme defaults and the rendered widget are preserved.

### Merge adjacent spaces safely

In Edit Mode, right-click the panel you want to extend and choose **Merge adjacent space > Left / Right / Above / Below**. The two spaces must share aligned edges and form a rectangle. The merge changes only those spaces; widgets above, below and beside them are retained, including when the spaces belong to separate nested columns or rows. Adjust the split dividers if an edge needs aligning. If one space is empty, the populated widget is kept. If both contain widgets, a confirmation identifies the neighboring widget that will be removed while retaining the selected widget. Splitter merge menus are limited to individual panels so they cannot remove an entire nested section.

## Playnite window size button

Add **Playnite window size** from the toolbar item picker. Clicking it opens a menu with **4K** (3840 x 2160), **2K** (2560 x 1440), **1080p** (1920 x 1080) and **720p** (1280 x 720), then your custom sizes and **Add or manage custom sizes...**. The size currently in use is checked.

Choosing a size resizes Playnite's window to that many physical pixels, taking display scaling into account. A maximized window is restored first, the window stays centered where it was, and it is kept inside the monitor's work area; a size larger than the screen is reduced to fit and a notification says so.

**Add or manage custom sizes...** opens a window listing your custom sizes with **Apply** and **Remove**, and a form to add one: a name, the width and height in pixels, or **Use current size** to fill them in from Playnite's window. **Add and apply** adds the size and resizes immediately. Custom sizes are saved right away and shared by every toolbar on every dashboard.

## Shared toolbar

Open a toolbar widget’s settings (Edit Mode → gear → **Widget**). The **Shared toolbar** section at the top controls whether every dashboard shows the same toolbar:

- **Use this toolbar on every dashboard** makes this toolbar the shared one. Toolbars on every other dashboard then show its items, groups and layout.
- On another dashboard, the section says which dashboard the shared toolbar comes from, and the toolbar editor below edits the shared toolbar, so it can be changed from any dashboard.
- **Keep this dashboard's own toolbar** opts one dashboard out; its own items and layout are kept and edited separately.
- **Make this the shared toolbar** moves the source to the current toolbar; **Stop sharing** returns every dashboard to its own toolbar.
- **Follow the main dashboard's toolbar** (step 25.6) shares the toolbar of the first dashboard page again and makes this toolbar show it; use it when a toolbar lost the shared one. Applying a profile and **Update my pages** now keep the shared toolbar (before, the link was lost because the widgets got new ids).

If the shared toolbar's panel or page is deleted, every dashboard falls back to its own toolbar until another one is shared. Each toolbar keeps its own saved settings while it follows the shared one, so stopping sharing restores them. The shared toolbar choice is saved with the dashboard and carried by dashboard profiles.

## Notifications panel from the toolbar


Pending notifications show on the bell's top-right corner, as on phones: a red dot, or a red badge with the count (99+
above 99) when the toolbar's notification badge is set to the count.
On a dashboard, the toolbar's **Notifications panel** item is a bell that opens StartPage's notifications flyout under it. While it is open, clicking anywhere outside the flyout closes it (the click still reaches what you clicked), as do **Dismiss all** and dismissing the last notification. Clicking the bell toggles it as before, and **Minimize** still closes it. Opening the bell while there are no notifications shows the empty state until you click elsewhere.

When the toolbar is shown outside a dashboard, the same item toggles Playnite's own notifications panel instead, and that panel closes the same way.

## Navigation, hidden pages and the start page

Open **Manage dashboard pages > Pages** and scroll to **Navigation and start page**.

- **Open StartPage on**: the last page used (default) or a chosen page, shown when Playnite starts.
- **By time of day**: rules such as "18:00 - 23:59, every day, Evening" or "09:00 - 17:30, Weekdays, Work". The first matching
  rule picks the start page; a To time before From runs past midnight. **Also switch to a rule's page when its time starts
  while Playnite runs** switches once when a rule begins (you can still move away).
- **Wrap around**: previous on the first page goes to the last one, and next on the last goes to the first.
- **Keyboard shortcuts** (on by default, while StartPage is shown and you are not typing): Ctrl+PageUp/PageDown previous/next page,
  Ctrl+Home/End first/last, Ctrl+1 to Ctrl+9 the page at that position, Ctrl+E Edit Mode. Change them in the extension
  settings (General > Pages and navigation).
- **Swipe and touchpad sideways scrolling** (on by default): swipe left/right on a touch screen, or scroll sideways on a
  touchpad, to switch pages. Over a shelf that scrolls sideways, it scrolls the shelf instead.
- **Mouse back/forward buttons and the wheel over the page selector** (on by default) switch pages.
- **Switch pages automatically** every few seconds (3 to 3600), optionally pausing while the mouse is over the dashboard.
  Rotation always wraps around, and pauses in Edit Mode and while the page manager is open.

Under **Page name**, each page can have an **icon** (a symbol or emoji; Win+. opens the emoji picker), an **accent color**
and **Hide from page navigation**. Hidden pages are skipped by previous/next, the toolbar selector, page dots, shortcuts and
rotation, but stay editable here (choose them under **Current page**). The current page always shows in the selector.

## Duplicate and create pages

Choose **Create page...** below the list and enter a name. **Start from** offers an empty page (toolbar and one empty panel), a copy of the current page, or any page of a
saved or starter profile. **Duplicate current page** inserts a copy right after the current page and opens it. Copied pages
keep the layout, widget settings, background, intro and transition; their widgets get their own settings, so editing the copy
does not change the original. Extension widgets that allow a single copy are left out (the status line says how many).
Cancelling the page manager removes pages created while it was open, like any other change there.

The page list also accepts drag and drop: drag a page onto another to move it there.

**Export this page...** saves the current page (layout, widget settings, shelves, background, intro and transition) to a
file in the dashboard profile format. **Import pages...** adds the pages of such a file, or of any dashboard profile file, as
new independent pages; your pages stay. Media files are referenced by their full path, so share images and videos separately.

## More toolbar items

Add these from **Toolbar settings > Items**: **Dashboard page dots** (one dot per page, the current one filled, tinted
by the page accent color; click to switch), **First / Last dashboard page**, **Duplicate current dashboard page** and
**Edit Mode** (toggles Edit Mode, Ctrl+E) and **Restart Playnite**. The page selector shows page icons and leaves out hidden pages. See
[LAYOUT-EDITING.md](LAYOUT-EDITING.md) for Edit Mode itself.

## Choose your widgets

**Extension settings > General > Choose your widgets** lists every widget. Unchecked widgets are left out of the **Add view** menu. **Show only the widgets I use** hides those on none of your pages. Widgets already on a page stay there, and nothing is downloaded or removed.
