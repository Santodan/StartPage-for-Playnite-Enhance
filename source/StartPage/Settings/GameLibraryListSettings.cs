using System;
using LandingPage.Models;

namespace LandingPage.Settings
{
    // Saved as numbers: append new values at the end.
    public enum LibraryListFilter { All, Installed, NotInstalled, Favorites }
    public enum LibraryListGrouping { None, FirstLetter, Source, Platform, Installation }
    public enum LibraryListSort { Name, LastPlayed, Playtime, DateAdded }

    // Step 25.13 (launcher dashboards): the Game library list widget, a searchable list of the library like the left
    // column of the Steam, Xbox or GOG Galaxy library. A click shows the game on the dashboard (game widgets follow it).
    public sealed class GameLibraryListSettings : ObservableObjectExt
    {
        private LibraryListFilter filter = LibraryListFilter.All;
        public LibraryListFilter Filter { get => filter; set => SetValue(ref filter, Enum.IsDefined(typeof(LibraryListFilter), value) ? value : LibraryListFilter.All); }
        private LibraryListGrouping grouping = LibraryListGrouping.None;
        public LibraryListGrouping Grouping { get => grouping; set => SetValue(ref grouping, Enum.IsDefined(typeof(LibraryListGrouping), value) ? value : LibraryListGrouping.None); }
        private LibraryListSort sort = LibraryListSort.Name;
        public LibraryListSort Sort { get => sort; set => SetValue(ref sort, Enum.IsDefined(typeof(LibraryListSort), value) ? value : LibraryListSort.Name); }
        private bool includeHidden;
        public bool IncludeHidden { get => includeHidden; set => SetValue(ref includeHidden, value); }
        private bool showFavorites = true;
        // A Favorites section above the list.
        public bool ShowFavorites { get => showFavorites; set => SetValue(ref showFavorites, value); }
        private int recentCount = 5;
        // A Recent section (last played games) above the list; 0 = none.
        public int RecentCount { get => recentCount; set => SetValue(ref recentCount, Math.Max(0, Math.Min(20, value))); }
        private bool showSearch = true;
        public bool ShowSearch { get => showSearch; set => SetValue(ref showSearch, value); }
        private bool showIcons = true;
        public bool ShowIcons { get => showIcons; set => SetValue(ref showIcons, value); }
        private bool showCounts = true;
        // The number of games next to each section heading.
        public bool ShowCounts { get => showCounts; set => SetValue(ref showCounts, value); }
        private bool showPlaytime;
        public bool ShowPlaytime { get => showPlaytime; set => SetValue(ref showPlaytime, value); }
        private bool dimNotInstalled = true;
        public bool DimNotInstalled { get => dimNotInstalled; set => SetValue(ref dimNotInstalled, value); }
        private double rowHeight = 30;
        public double RowHeight { get => rowHeight; set => SetValue(ref rowHeight, Limit(value, 20, 80, 30)); }
        private double iconSize = 20;
        public double IconSize { get => iconSize; set => SetValue(ref iconSize, Limit(value, 12, 64, 20)); }
        private double textSize = 13;
        public double TextSize { get => textSize; set => SetValue(ref textSize, Limit(value, 9, 28, 13)); }
        private GameClickAction clickAction = GameClickAction.ShowOnDashboard;
        public GameClickAction ClickAction { get => clickAction; set => SetValue(ref clickAction, Enum.IsDefined(typeof(GameClickAction), value) ? value : GameClickAction.ShowOnDashboard); }
        private GameClickAction doubleClickAction = GameClickAction.Play;
        public GameClickAction DoubleClickAction { get => doubleClickAction; set => SetValue(ref doubleClickAction, Enum.IsDefined(typeof(GameClickAction), value) ? value : GameClickAction.Play); }

        private static double Limit(double value, double min, double max, double fallback)
            => double.IsNaN(value) || double.IsInfinity(value) ? fallback : Math.Max(min, Math.Min(max, value));
    }
}
