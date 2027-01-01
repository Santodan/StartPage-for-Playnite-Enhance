using System;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Controls;
using LandingPage.Settings;

namespace LandingPage.Models
{
    public enum LayoutShelfStyle { Same, CoverRow, CoverGrid, CompactList, WideCards, CardStack }
    public enum LayoutDetails { Same, Hide, TitleOnly, Basic }
    public enum LayoutDirection { Same, Horizontal, Vertical }
    public enum LayoutLabels { Same, Show, Hide }

    // Step 26.3: what one widget does differently in an extra page layout. The widget's own settings are never written: shelves and
    // toolbars show a changed copy of them, so what is not set here keeps following the normal layout.
    public class WidgetOverride : ObservableObjectExt
    {
        // Rises with every change, so a widget can tell whether it already shows these values.
        internal int Version { get; private set; }
        private void Set<T>(ref T field, T value, [CallerMemberName] string name = null)
        {
            if (Equals(field, value)) return;
            Version++;
            SetValue(ref field, value, name);
        }
        private static double Limit(double value, double minimum, double maximum, double fallback)
            => double.IsNaN(value) || double.IsInfinity(value) ? fallback : Math.Max(minimum, Math.Min(maximum, value));

        private double size = 100, textSize = 100, coverWidth, spacing = -1;
        private int columns;
        private LayoutShelfStyle style;
        private LayoutDetails details;
        private LayoutDirection direction;
        private LayoutLabels labels;

        // Percent, on top of the layout's own widget size.
        public double Size { get => size; set => Set(ref size, Limit(value, 50, 200, 100)); }
        public double TextSize { get => textSize; set => Set(ref textSize, Limit(value, 50, 250, 100)); }
        // -1 = as in the normal layout.
        public double Spacing { get => spacing; set => Set(ref spacing, Limit(value, -1, 40, -1) < 0 ? -1 : Limit(value, -1, 40, -1)); }

        // ----- Shelves (0 = as in the normal layout) -----
        public LayoutShelfStyle Style { get => style; set => Set(ref style, value); }
        public double Columns { get => columns; set => Set(ref columns, (int)Math.Round(Limit(value, 0, 12, 0))); }
        public double CoverWidth { get => coverWidth; set => Set(ref coverWidth, Limit(value, 0, 500, 0) <= 0 ? 0 : Limit(value, 40, 500, 0)); }
        public LayoutDetails Details { get => details; set => Set(ref details, value); }

        // ----- Toolbar -----
        public LayoutDirection Direction { get => direction; set => Set(ref direction, value); }
        public LayoutLabels Labels { get => labels; set => Set(ref labels, value); }

        internal bool ChangesContent => TextSize != 100 || Spacing >= 0 || Style != LayoutShelfStyle.Same || Columns > 0 || CoverWidth > 0
            || Details != LayoutDetails.Same || Direction != LayoutDirection.Same || Labels != LayoutLabels.Same;
        internal bool IsEmpty => Size == 100 && !ChangesContent;

        internal void Reset()
        {
            Size = 100; TextSize = 100; Spacing = -1; Style = LayoutShelfStyle.Same; Columns = 0; CoverWidth = 0;
            Details = LayoutDetails.Same; Direction = LayoutDirection.Same; Labels = LayoutLabels.Same;
        }

        private static readonly System.Reflection.PropertyInfo[] shelfDetails = new[]
        {
            nameof(ShelveProperties.ShowPlaytime), nameof(ShelveProperties.ShowLastPlayed), nameof(ShelveProperties.ShowPlatform), nameof(ShelveProperties.ShowSource),
            nameof(ShelveProperties.ShowSourceIcon), nameof(ShelveProperties.ShowPlatformIcons), nameof(ShelveProperties.ShowAchievementTrophy), nameof(ShelveProperties.ShowFavoriteBadge),
            nameof(ShelveProperties.ShowInstallationStatus), nameof(ShelveProperties.ShowAchievementProgress), nameof(ShelveProperties.ShowCompletionStatus), nameof(ShelveProperties.ShowReleaseYear),
            nameof(ShelveProperties.ShowUserScore), nameof(ShelveProperties.ShowCriticScore), nameof(ShelveProperties.ShowCommunityScore), nameof(ShelveProperties.ShowPlayCount),
            nameof(ShelveProperties.ShowDateAdded), nameof(ShelveProperties.ShowGenres), nameof(ShelveProperties.ShowDevelopers), nameof(ShelveProperties.ShowPublishers)
        }.Select(name => typeof(ShelveProperties).GetProperty(name)).ToArray();

        internal ShelveProperties Apply(ShelveProperties source, double listWidth)
        {
            var look = DashboardProfiles.Clone(source);
            switch (Style)
            {
                case LayoutShelfStyle.CoverRow: look.DisplayStyle = ShelfDisplayStyle.CoverRow; break;
                case LayoutShelfStyle.CoverGrid: look.DisplayStyle = ShelfDisplayStyle.CoverGrid; break;
                case LayoutShelfStyle.CompactList: look.DisplayStyle = ShelfDisplayStyle.CompactList; break;
                case LayoutShelfStyle.WideCards: look.DisplayStyle = ShelfDisplayStyle.WideCards; break;
                case LayoutShelfStyle.CardStack: look.DisplayStyle = ShelfDisplayStyle.CardStack; break;
            }
            if (Spacing >= 0) look.GameSpacing = Spacing;
            if (CoverWidth > 0) { look.UseCustomCoverWidth = true; look.CoverWidth = CoverWidth; look.CardWidth = CoverWidth; }
            look.TextScale = TextSize / 100;
            if (Details != LayoutDetails.Same)
            {
                foreach (var property in shelfDetails) property.SetValue(look, false);
                look.TitleDisplay = Details == LayoutDetails.Hide ? ShelfTitleDisplay.Hide : ShelfTitleDisplay.Show;
                if (Details == LayoutDetails.Basic) { look.ShowPlaytime = true; look.ShowLastPlayed = true; }
            }
            FitColumns(look, listWidth);
            return look;
        }

        // Gives the cards of a cover grid the width that puts the chosen number of them in a row.
        internal void FitColumns(ShelveProperties look, double listWidth)
        {
            if (Columns <= 0 || listWidth <= 0 || look.DisplayStyle != ShelfDisplayStyle.CoverGrid) return;
            var room = listWidth - System.Windows.SystemParameters.VerticalScrollBarWidth - 6;
            var width = Math.Floor(room / Columns - 2 * look.GameSpacing);
            if (Math.Abs(look.CardWidth - width) >= 1) look.CardWidth = width;
        }

        // A copy for drawing. It shares the buttons and groups with the original.
        internal ToolbarWidgetSettings Apply(ToolbarWidgetSettings source)
        {
            var look = new ToolbarWidgetSettings();
            foreach (var property in typeof(ToolbarWidgetSettings).GetProperties())
                if (property.CanRead && property.GetSetMethod() != null && property.GetIndexParameters().Length == 0) property.SetValue(look, property.GetValue(source));
            if (Direction != LayoutDirection.Same) look.Orientation = Direction == LayoutDirection.Vertical ? Orientation.Vertical : Orientation.Horizontal;
            if (Labels == LayoutLabels.Show) look.ShowLabels = true;
            if (Labels == LayoutLabels.Hide) { look.ShowLabels = false; look.ShowIcons = true; }
            if (Spacing >= 0) look.Spacing = Spacing;
            if (TextSize != 100) { look.FontSize = source.FontSize * TextSize / 100; look.IconSize = source.IconSize * TextSize / 100; }
            return look;
        }
    }
}
