# Install, update and migrate

## Requirements

- Playnite's **desktop mode** with SDK API 6.15.0 or newer. StartPage does not run in Playnite's Fullscreen mode; for a similar look see [fullscreen-style layouts](FULLSCREEN-COMPARISON.md).
- The original StartPage must be disabled or removed. Both use the same internal ID, so they must not run together.

Some widgets show data of other extensions: **GameActivity** for playtime by period, Weekly Activity and Most Played, and an achievement extension for achievements. Without them the rest works as usual. See [other extensions](EXTENSIONS.md).

## New installation

1. Download the `.pext` file from [Releases](https://github.com/Santodan/StartPage-for-Playnite-Enhance/releases).
2. Open it with Playnite and restart when asked.
3. Open StartPage from the sidebar. The [welcome guide](WELCOME-GUIDE.md) opens on the first start.

## Update

Open the new `.pext` the same way, over the installed version. Pages, profiles and settings are kept: they are stored in `ExtensionsData`, not in the extension's folder.

- Settings saved by a newer version are not guaranteed to work in an older one. To be able to go back, close Playnite and copy the folder `ExtensionsData/a6a3dcf6-9bfe-426c-afb0-9f49409ae0c5` **before** updating.
- Shelves made by the welcome guide or a starter in earlier versions can still be grouped by date. A large cover grid opens faster with **Group by** set to none.

### Update notifications

Open **Add-ons > Extension settings > StartPage-for-Playnite-Enhance > Updates** to enable or disable automatic GitHub checks, or press **Check now**. Checks run 30 seconds after startup and every six hours without blocking dashboard loading. Available updates appear in Playnite notifications; clicking one opens the release page to review the notes and download the `.pext`. Installation remains manual, alongside Playnite's existing add-on update mechanism.

Experimental **0.x** builds include published prereleases. From **1.0.0**, the checker accepts stable releases only. Only newer version tags with a finished extension package are offered; drafts, source-only releases and older versions are ignored. No GitHub account or token is required. Network/API failures leave the extension usable and are recorded in its logs; a manual check also shows a status message.

## Move from the original StartPage

1. Close Playnite and copy `ExtensionsData/a6a3dcf6-9bfe-426c-afb0-9f49409ae0c5` somewhere safe.
2. Disable or uninstall the original StartPage. Do not delete that settings folder.
3. Install this version and restart. Your earlier layout is still there, because both use the same settings folder.

To bring in a configuration from another computer or a backup, open **Add-ons > Extension settings > StartPage-for-Playnite-Enhance > Import from original StartPage**, choose its `config.json` and save. It becomes a dashboard profile and does not replace your pages. See [fork identity and import scope](FORK-IDENTITY.md).

## Go back to the original

Close Playnite, put the copy of the settings folder back, then uninstall this version and enable the original.

## Start over

Right-click the dashboard, choose **Welcome guide...**, then the reset option. See [welcome guide and reset](WELCOME-GUIDE.md).

## Something does not work

See [feedback and troubleshooting](../README.md#feedback-and-troubleshooting) for the debug log and what to include in a report.
