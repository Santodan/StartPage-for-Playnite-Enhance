# Global game filter

Leaves games out of every StartPage widget on every dashboard, for example everything tagged NSFW.

1. Open the extension settings, **General > Global game filter**.
2. Under **Filter category** choose **Tags**, open **Exclude** and tick the tag. You can also type its name and press Enter.
3. Save. The page shows how many games are left out.

You can include or exclude platforms, genres, categories, tags, features, completion statuses and sources, and choose
favorites only. When a category has included items, a game needs at least one of them. An excluded item always wins.

## Where it applies

- Shelves, Most played, Weekly activity, lists, launchers, Random game, Featured game and game details, achievements, library
  statistics and charts, game shortcuts, pinned games, Playnite Wrapped's games and the widgets built on other extensions' data.
- Backgrounds that show a game: last played, last added, most played, random, selected and hovered.
- A game that gets the excluded tag later disappears at once, and comes back when the tag is removed.

It does not hide games in Playnite's own library, and it cannot filter widgets that other extensions add to StartPage. The
total times that Playnite Wrapped reports still count every game.

## Showing the games in one widget

Open the widget's settings and turn on **Ignore the global game filter**. **Reset widget settings** turns it off again.
The widget's own filters still apply.

## Saved data

The filter is saved with the extension settings, not in dashboard profiles: its tags belong to your library, and loading a profile
must not bring excluded games back. The choice of a widget is saved with its page. Older settings load without a filter.

## Code

- `source/StartPage/DashboardGameFilter.cs` (which games a widget may show), `Settings/GameListFilter.cs`,
  `Views/Settings/GameListFilterEditor.xaml` (also the similar games filters), `ViewProperties.IgnoreGlobalGameFilter`.
- Test: `tests/Test-GlobalGameFilter.ps1`.
