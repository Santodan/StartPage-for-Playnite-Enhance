# Complete dashboard profiles

Open **Dashboard profiles...** from StartPage's background right-click menu. You can also add **Manage dashboard profiles** to a Toolbar widget. The manager opens inside Playnite.

## Save and apply

1. Enter a name under **Save current dashboard** and click **Save new profile**.
2. Continue editing your dashboard. The saved profile stays unchanged.
3. Select a saved profile and click **Apply selected profile** to restore its snapshot.

Applying replaces the current dashboard pages and first saves an independent **Before applying ...** backup profile. To undo an application, select and apply that backup. Each application creates its own backup, and failed applications attempt to restore the backup automatically.

The manager allows renaming profiles. Deleting requires confirmation and removes only the saved profile; it leaves the current dashboard intact. Close with Done, Escape, or a click outside the manager.

## What is included

- All named pages, their order, and the selected page.
- Layout splits, alignments, sizes, and panel appearance.
- Clock, text, image, and toolbar settings, including toolbar groups and their appearance.
- Per-page background sources/images/folders, blur, opacity, noise, and refresh settings.
- Referenced game-shelf instances, metadata styling, display layouts, counts, sorting, and all include/exclude/advanced/pattern rules.
- Shared dashboard presentation, achievement-provider selection, recent-achievement display counts, and Most Played options.

Profiles contain independent copies. Applying a profile creates new built-in widget IDs and remaps their shelf settings, so subsequent edits cannot change the saved copy. External widget IDs are retained so their providers can continue finding existing settings, and existing live controls are reused when available.

Existing layout-only presets remain separate. Saving a layout preset now also takes an independent copy rather than referencing the active layout.

## Import and export

**Export selected JSON...** writes the selected saved snapshot, not unsaved changes to the active dashboard. Save a new profile first if you want to export current edits.

**Import JSON...** accepts version 1 `StartPage.DashboardProfile` files, validates their structure/settings, and adds them to the saved list. It does not replace your dashboard until you click Apply. Invalid or unsupported files leave the current dashboard intact. Layout-only preset JSON is a different format and should be imported through the existing layout-preset settings.

## External extensions and local assets

External extensions keep control of their own private settings and data. Profiles save their placement, identity, and StartPage appearance; they do not export credentials, achievement caches, private widget configuration, or install extensions. Their callbacks are used when hiding/opening controls; arbitrary extension content is not serialized.

A missing extension or unavailable widget type appears as a placeholder while preserving its saved placement/appearance. Enable or install its provider and restart Playnite to restore it.

Local image files and folders are referenced, not embedded or copied. Keep the paths available, or select replacement files after import. Missing local references are reported after applying. Nothing deletes or moves your images.

Shelf metadata selections use Playnite IDs. A profile shared with another library may need its tag/category/platform/source selections adjusted. Operational settings such as startup behavior and other extensions' configuration are not changed by applying a profile.


## Starter profiles

Choose **Browse dashboard layouts** from Dashboard profiles, or open **Manage dashboard pages > Theme > Dashboard layouts**. Beginner, Expert and Library are under **Complete dashboards**. The **Launcher layouts** tab contains launcher-inspired dashboards. **Individual layouts** contains the focused starters, including Retro Arcade.

| Starter | Included layout |
| --- | --- |
| Beginner | One home page with a searchable library, selected-game details and recent games. |
| Expert | Three pages for browsing detailed game information, planning a backlog with notes and a random picker, and reviewing library and achievement insights. Achievement progress uses your selected provider. |
| Retro Arcade | A platform-grouped game browser, featured game, favorites and a random picker in the Retro Arcade theme. |
| Minimal | Home page with toolbar, clock, welcome note, and a dock-style recently played shelf with source icons. |
| Achievements | Recent unlocks alongside game cards with progress and trophy metadata. Uses your selected achievement provider. |
| Library | Library overview counters and recent/favorite shelves, plus a Backlog page with unplayed/installed shelves. Navigation on both pages. |
| Game spotlight | A featured game follows hover/selection, with fitted artwork and a dock-style shelf below it. |
| Game inspector | Separate artwork, title, full HTML description with images, activity and actions follow hover/selection. A top shelf expands downward. |
| Achievement dashboard | StartPage progress cards and finish-next games, with independent ring/bar/card/text customization. |
| PlayniteAchievements dashboard (when available) | Existing PlayniteAchievements game summaries, recent unlocks, statistics and activity calendar. See [setup and provider settings](ACHIEVEMENT-DASHBOARD.md). |
| Library insights | Twelve library counters above six charts: playtime (or, without GameActivity, added games) per month, most played games, playtime by source, genres, completion status and playtime ranges. |

Each card shows a schematic preview for every page, including shelf styles. These diagrams represent layout structure rather than screenshots; your theme, artwork, library, window size, and achievement data determine the rendered dashboard.

**Add profile** saves an independent copy in Dashboard profiles. **Add these pages** adds the layout alongside your current dashboard. **Use as my dashboard** replaces all pages. Both install actions create a backup. Select **Done** to keep the changes. You can edit the widgets and export a copy through Dashboard profiles.

**Update my pages** (step 25.6) refreshes the pages you added earlier from that starter to its current version, in place: pages are matched by the starter they came from (or by name for pages added before this button existed), keep their position, background, icon, accent color, navigation, intro and transition, and get the starter's current widgets. Pages the starter gained are added, pages it no longer has are removed, and your other pages are not touched. Like Apply, it saves a backup profile first. The toolbar item **Update this page from its starter** does the same for the page you are on, without opening the profile manager, and shows the result as a Playnite notification.

Starters do not reference local images or require library-specific tags. They retain your selected achievement provider and relevant notification/global-background preferences. The Achievements starter can have empty sections until its provider has data; it does not download achievements or change provider configuration.


## Keep existing pages and delete multiple profiles

**Add profile pages to the existing dashboard** is checked by default and applies to saved profiles and starter cards. Apply appends independent pages without changing your existing pages, active page, shared appearance settings, or running widget controls. Each appended page retains its profile layout, background and widget/shelf configuration. Repeated applications get fresh page/widget identities and numbered page names when needed. Shared settings, including the achievement provider, remain those of your current dashboard.

Uncheck the option to replace the entire dashboard and load the profile's shared settings. Both modes save an automatic backup first.

The saved profiles list supports Ctrl-click and Shift-click selection. In **My profiles**, choose **Delete selected profiles...** next to **Apply selected profile**, then choose **Delete** to remove all selected saved snapshots together. This leaves the active dashboard intact. Apply, rename and export use the active profile selection.

The six starter recipes include newer widget features without editing your previously saved profiles. Add a fresh copy from the gallery to try them. Period playtime needs GameActivity session history; lifetime playtime charts use Playnite totals. Starter charts have animations disabled. Toolbar height follows its content.
