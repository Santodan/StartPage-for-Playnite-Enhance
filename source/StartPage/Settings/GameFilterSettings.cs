using System;
using LandingPage.Models;

namespace LandingPage.Settings
{
    public sealed class GameFilterSettings : ObservableObjectExt
    {
        private bool showGames = true;
        public bool ShowGames { get => showGames; set => SetValue(ref showGames, value); }
        private bool showPlatforms = true;
        public bool ShowPlatforms { get => showPlatforms; set => SetValue(ref showPlatforms, value); }
        private bool showSources = true;
        public bool ShowSources { get => showSources; set => SetValue(ref showSources, value); }
        private bool showGenres = true;
        public bool ShowGenres { get => showGenres; set => SetValue(ref showGenres, value); }
        private bool showCategories = false;
        public bool ShowCategories { get => showCategories; set => SetValue(ref showCategories, value); }
        private bool showTags = false;
        public bool ShowTags { get => showTags; set => SetValue(ref showTags, value); }
        private bool showFeatures = false;
        public bool ShowFeatures { get => showFeatures; set => SetValue(ref showFeatures, value); }
        private bool showStatus = false;
        public bool ShowStatus { get => showStatus; set => SetValue(ref showStatus, value); }
        private bool showSearch = true;
        public bool ShowSearch { get => showSearch; set => SetValue(ref showSearch, value); }
        private bool showCount = true;
        public bool ShowCount { get => showCount; set => SetValue(ref showCount, value); }
        private int defaultCount;
        public int DefaultCount { get => defaultCount; set => SetValue(ref defaultCount, Math.Max(0, Math.Min(500, value))); }
        private int width = 155;
        public int Width { get => width; set => SetValue(ref width, Math.Max(100, Math.Min(350, value))); }
    }
}
