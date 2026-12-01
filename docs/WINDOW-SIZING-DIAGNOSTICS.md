# Monitor reconnect and window sizing

Enable **StartPage settings > Debug > Enable StartPage debug logging** to record main-window bounds, native pixels, DPI scale, monitor/work area, state/restore bounds, SizeToContent, sizing constraints and display/power messages. The observer remains attached when another Playnite page is visible. Logs use the existing 4 MiB rotation.

Use **Open log folder** and share `startpage-debug.log`. For this portable installation the path is `E:\Programs\Playnite\ExtensionsData\a6a3dcf6-9bfe-426c-afb0-9f49409ae0c5\diagnostics\startpage-debug.log`. The Debug tab shows the actual path for other installations.

## Cause of the full-monitor enlargement

The November 14 and 30 logs showed a normal 1920x1080 window becoming a normal window at exactly the monitor bounds (0,0 2560x1440) 2-6 seconds after `WM_DISPLAYCHANGE` (same resolution: monitor wake, input switch or reconnect), without user input. The resize happened in-process as separate Left/Top, Width and Height property changes.

StartPage does not do this; its only window resize is the toolbar window size button. The source is the **PS5-Experience-Core** extension (`PS5Core.dll`, 0.9.9): `DispHook` subscribes to `SystemEvents.DisplaySettingsChanged` and `OnDisplayChanged` fits `Application.MainWindow` to the monitor bounds, without checking for Fullscreen mode.

## Window size safeguard

**Common settings > Keep Playnite's window size when the screen changes** (setting `PreserveWindowedStartupSize`, enabled by default) remembers the last normal-window bounds the user settled on: the bounds at start, after a manual move/resize, after any change that settled for 0.7 s without filling the monitor, and any size chosen with the toolbar window size button. Whenever the normal window is then stretched to exactly the monitor bounds by something else, it puts the remembered size back (in physical pixels, so a DPI change keeps the same pixel size), at the same place when it still fits, otherwise centered in the work area.

It never touches a maximized or minimized window, a manual drag-resize, or a size picked with the window size button, and it does nothing in Fullscreen mode. It does not edit `windowPositions.json`. A correction is recorded as `Window size safeguard` when logging is enabled.
