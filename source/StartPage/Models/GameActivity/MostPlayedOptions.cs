using LandingPage.Converters;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LandingPage.Models.GameActivity
{
    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum Timeframe
    {
        [Description("LOC_SPG_TimeframeNone")]
        None,
        [Description("LOC_SPG_TimeframeLastDay")]
        LastDay,
        [Description("LOC_SPG_TimeframeLast7Days")]
        Last7Days,
        [Description("LOC_SPG_TimeframeLast14Days")]
        Last14Days,
        [Description("LOC_SPG_TimeframeLast21Days")]
        Last21Days,
        [Description("LOC_SPG_TimeframeLastMonth")]
        LastMonth,
        [Description("LOC_SPG_TimeframeLast3Months")]
        Last3Month,
        [Description("LOC_SPG_TimeframeLast6Months")]
        Last6Month,
        [Description("LOC_SPG_TimeframeLastYear")]
        LastYear,
        [Description("LOC_SPG_TimeframeLast5Years")]
        Last5Years,
        [Description("LOC_SPG_TimeframeAllTime")]
        AllTime,
        // Step 25.2: appended so saved rows keep their numeric values.
        [Description("This week")]
        ThisWeek,
        [Description("This month")]
        ThisMonth,
        [Description("This year")]
        ThisYear,
        [Description("Custom number of days")]
        CustomDays
    }

    [TypeConverter(typeof(EnumDescriptionTypeConverter))]
    public enum MostPlayedRank
    {
        [Description("Playtime")]
        Playtime,
        [Description("Number of sessions")]
        Sessions
    }

    public class MostPlayedOptions : ObservableObject
    {
        public static readonly Dictionary<Timeframe, TimeSpan> TimeframeToTimespan
        = new Dictionary<Timeframe, TimeSpan>
        {
            { Timeframe.None,       TimeSpan.FromDays(0)       },
            { Timeframe.LastDay,    TimeSpan.FromDays(1)       },
            { Timeframe.Last7Days,  TimeSpan.FromDays(7)       },
            { Timeframe.Last14Days, TimeSpan.FromDays(14)      },
            { Timeframe.Last21Days, TimeSpan.FromDays(21)      },
            { Timeframe.LastMonth,  TimeSpan.FromDays(31)      },
            { Timeframe.Last3Month, TimeSpan.FromDays(93)      },
            { Timeframe.Last6Month, TimeSpan.FromDays(6 * 31)  },
            { Timeframe.LastYear,   TimeSpan.FromDays(365)     },
            { Timeframe.Last5Years, TimeSpan.FromDays(365 * 5) },
            { Timeframe.AllTime,    TimeSpan.MaxValue          },
            { Timeframe.ThisWeek,   TimeSpan.FromDays(7)       },
            { Timeframe.ThisMonth,  TimeSpan.FromDays(31)      },
            { Timeframe.ThisYear,   TimeSpan.FromDays(366)     },
            { Timeframe.CustomDays, TimeSpan.FromDays(30)      }
        };

        private Timeframe timeframe;
        public Timeframe Timeframe { get => timeframe; set => SetValue(ref timeframe, value); }

        public TimeSpan TimeSpan => Timeframe == Timeframe.CustomDays ? TimeSpan.FromDays(CustomDays)
            : TimeframeToTimespan.TryGetValue(Timeframe, out var span) ? span : TimeSpan.Zero;

        private int skippedGames = 0;
        public int SkippedGames { get => skippedGames; set => SetValue(ref skippedGames, Math.Max(0, value)); }

        // Step 25.2 options. Defaults keep saved rows showing one game ranked by playtime under the timeframe name.
        private int gameCount = 1;
        public int GameCount { get => gameCount; set => SetValue(ref gameCount, Math.Max(1, Math.Min(50, value))); }

        private string label = string.Empty;
        public string Label { get => label; set => SetValue(ref label, value ?? string.Empty); }

        private int customDays = 30;
        public int CustomDays { get => customDays; set => SetValue(ref customDays, Math.Max(1, Math.Min(36500, value))); }

        private MostPlayedRank rankBy = MostPlayedRank.Playtime;
        public MostPlayedRank RankBy { get => rankBy; set => SetValue(ref rankBy, value); }

        // First day counted by the timeframe (null for all time).
        public DateTime? StartDate(DateTime today)
        {
            today = today.Date;
            switch (Timeframe)
            {
                case Timeframe.AllTime: return null;
                case Timeframe.ThisWeek:
                    var offset = ((int)today.DayOfWeek - (int)System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek + 7) % 7;
                    return today.AddDays(-offset);
                case Timeframe.ThisMonth: return new DateTime(today.Year, today.Month, 1);
                case Timeframe.ThisYear: return new DateTime(today.Year, 1, 1);
                default: return today - TimeSpan;
            }
        }

        [Playnite.SDK.Data.DontSerialize]
        [Newtonsoft.Json.JsonIgnore]
        public string DisplayLabel => !string.IsNullOrWhiteSpace(Label) ? Label
            : Timeframe == Timeframe.CustomDays ? $"Last {CustomDays} days"
            : new EnumDescriptionTypeConverter(typeof(Timeframe)).ConvertToString(Timeframe);
    }

    // Step 25.2 second pass: how every Most Played widget looks and reacts. Defaults reproduce the earlier fixed look
    // (headings shown, 10 px corners, 7 px around each game, the original 5% hover zoom, click selects, double-click plays).
    public class MostPlayedLookSettings : ObservableObject
    {
        private static double Clamp(double value, double fallback, double min, double max) => double.IsNaN(value) || double.IsInfinity(value) ? fallback : Math.Max(min, Math.Min(max, value));
        private static string ValidColor(string value)
        {
            try { System.Windows.Media.ColorConverter.ConvertFromString(value ?? string.Empty); }
            catch (Exception) { throw new ArgumentException("Enter a valid color."); }
            return value;
        }

        private bool showHeadings = true;
        public bool ShowHeadings { get => showHeadings; set => SetValue(ref showHeadings, value); }
        private System.Windows.HorizontalAlignment headingAlignment = System.Windows.HorizontalAlignment.Left;
        public System.Windows.HorizontalAlignment HeadingAlignment { get => headingAlignment; set => SetValue(ref headingAlignment, value); }
        private bool customizeHeading = false;
        public bool CustomizeHeading { get => customizeHeading; set => SetValue(ref customizeHeading, value); }
        private double headingSize = 14;
        public double HeadingSize { get => headingSize; set => SetValue(ref headingSize, Clamp(value, 14, 8, 72)); }
        private bool headingBold = false;
        public bool HeadingBold { get => headingBold; set => SetValue(ref headingBold, value); }
        private bool headingItalic = false;
        public bool HeadingItalic { get => headingItalic; set => SetValue(ref headingItalic, value); }
        private string headingColor = "#FFFFFF";
        public string HeadingColor { get => headingColor; set => SetValue(ref headingColor, ValidColor(value)); }
        private bool showHeadingLine = true;
        public bool ShowHeadingLine { get => showHeadingLine; set => SetValue(ref showHeadingLine, value); }

        private bool showStats = false;
        public bool ShowStats { get => showStats; set => SetValue(ref showStats, value); }
        private bool showRank = false;
        public bool ShowRank { get => showRank; set => SetValue(ref showRank, value); }

        // The ready / not installed badge in the corner of a cover (a widget option of shelves).
        private bool showInstalledIndicator = false;
        public bool ShowInstalledIndicator { get => showInstalledIndicator; set => SetValue(ref showInstalledIndicator, value); }
        private bool showNotInstalledIndicator = false;
        public bool ShowNotInstalledIndicator { get => showNotInstalledIndicator; set => SetValue(ref showNotInstalledIndicator, value); }
        // Where the games sit in a widget taller than they are.
        private System.Windows.VerticalAlignment verticalPosition = System.Windows.VerticalAlignment.Top;
        public System.Windows.VerticalAlignment VerticalPosition { get => verticalPosition; set => SetValue(ref verticalPosition, value == System.Windows.VerticalAlignment.Stretch ? System.Windows.VerticalAlignment.Top : value); }
        // Shown when no game matches (empty = nothing, as before).
        private string emptyMessage = string.Empty;
        public string EmptyMessage { get => emptyMessage; set => SetValue(ref emptyMessage, value ?? string.Empty); }

        // Step 25.19 (owner request: the same options as a game shelf): display style, covers, info card, achievements, filters, rules,
        // hover and popup are a shelf's own settings, edited with the shelf editor. Name, sorting, grouping and counts are not used.
        private global::LandingPage.Models.ShelveProperties shelf;
        public global::LandingPage.Models.ShelveProperties Shelf { get => shelf ?? (shelf = NewShelf()); set => SetValue(ref shelf, value ?? NewShelf()); }
        // Hidden games follow the widget's own "hidden games" option, so the shelf rule is off.
        public static global::LandingPage.Models.ShelveProperties NewShelf() => new global::LandingPage.Models.ShelveProperties
        {
            Name = "Most Played", HoverDirection = global::LandingPage.Models.ShelfHoverDirection.Center, GroupBy = global::LandingPage.Models.GroupingField.None,
            IgnoreHidden = false, PopupOverride = new global::LandingPage.Settings.ShelfPopupSettings()
        };

        // Names saved before Shelf existed: read into it and no longer saved. Hover reads as null so that loading an old file
        // creates a separate object and only its hover options are copied (its other values were unused defaults).
        public double CoverCornerRadius { get => Shelf.CoverCornerRadius; set => Shelf.CoverCornerRadius = value; }
        public double GameSpacing { get => Shelf.GameSpacing; set => Shelf.GameSpacing = value; }
        public double CoverBorderWidth { get => Shelf.CoverBorderWidth; set => Shelf.CoverBorderWidth = value; }
        public string CoverBorderColor { get => Shelf.CoverBorderColor; set => Shelf.CoverBorderColor = value; }
        public bool DimNotInstalled { get => Shelf.DimNotInstalled; set => Shelf.DimNotInstalled = value; }
        public double NotInstalledOpacity { get => Shelf.NotInstalledOpacity; set => Shelf.NotInstalledOpacity = value; }
        public bool ShowCoverButtons { get => Shelf.ShowCoverButtons; set => Shelf.ShowCoverButtons = value; }
        public global::LandingPage.Models.GameClickAction ClickAction { get => Shelf.ClickAction; set => Shelf.ClickAction = value; }
        public global::LandingPage.Models.GameClickAction DoubleClickAction { get => Shelf.DoubleClickAction; set => Shelf.DoubleClickAction = value; }
        public global::LandingPage.Models.ShelveProperties Hover { get => null; set => global::LandingPage.Models.ShelveProperties.CopyHover(value, Shelf); }
        public bool ShouldSerializeCoverCornerRadius() => false;
        public bool ShouldSerializeGameSpacing() => false;
        public bool ShouldSerializeCoverBorderWidth() => false;
        public bool ShouldSerializeCoverBorderColor() => false;
        public bool ShouldSerializeDimNotInstalled() => false;
        public bool ShouldSerializeNotInstalledOpacity() => false;
        public bool ShouldSerializeShowCoverButtons() => false;
        public bool ShouldSerializeClickAction() => false;
        public bool ShouldSerializeDoubleClickAction() => false;
        public bool ShouldSerializeHover() => false;

        // The Display page of the editor (the Look page resets the shelf look itself).
        public void ResetDisplay()
        {
            ShowHeadings = true; HeadingAlignment = System.Windows.HorizontalAlignment.Left; CustomizeHeading = false; HeadingSize = 14; HeadingBold = false;
            HeadingItalic = false; HeadingColor = "#FFFFFF"; ShowHeadingLine = true; ShowStats = false; ShowRank = false;
            ShowInstalledIndicator = false; ShowNotInstalledIndicator = false; VerticalPosition = System.Windows.VerticalAlignment.Top; EmptyMessage = string.Empty;
            ClickAction = global::LandingPage.Models.GameClickAction.OpenInLibrary; DoubleClickAction = global::LandingPage.Models.GameClickAction.Play;
        }

        public void ResetLook()
        {
            ResetDisplay();
            global::LandingPage.Models.ShelveProperties.CopyLook(new global::LandingPage.Models.ShelveProperties(), Shelf);
        }

        // Text under a cover: the playtime or number of sessions counted for the timeframe.
        public static string FormatStat(MostPlayedRank rank, double value)
        {
            if (rank == MostPlayedRank.Sessions) return value == 1 ? "1 session" : string.Format(System.Globalization.CultureInfo.CurrentCulture, "{0:0} sessions", value);
            var hours = value / 3600d;
            return hours < 1 ? string.Format(System.Globalization.CultureInfo.CurrentCulture, "{0:0} min", Math.Max(0, value / 60d))
                : string.Format(System.Globalization.CultureInfo.CurrentCulture, "{0:0.#} h", hours);
        }
    }
}
