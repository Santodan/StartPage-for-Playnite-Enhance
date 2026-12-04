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

        private double coverCornerRadius = 10;
        public double CoverCornerRadius { get => coverCornerRadius; set => SetValue(ref coverCornerRadius, Clamp(value, 10, 0, 60)); }
        private double gameSpacing = 7;
        public double GameSpacing { get => gameSpacing; set => SetValue(ref gameSpacing, Clamp(value, 7, 0, 40)); }
        private double coverBorderWidth = 0;
        public double CoverBorderWidth { get => coverBorderWidth; set => SetValue(ref coverBorderWidth, Clamp(value, 0, 0, 10)); }
        private string coverBorderColor = "#FFFFFF";
        public string CoverBorderColor { get => coverBorderColor; set => SetValue(ref coverBorderColor, ValidColor(value)); }
        private bool dimNotInstalled = false;
        public bool DimNotInstalled { get => dimNotInstalled; set => SetValue(ref dimNotInstalled, value); }
        private double notInstalledOpacity = 0.5;
        public double NotInstalledOpacity { get => notInstalledOpacity; set => SetValue(ref notInstalledOpacity, Clamp(value, 0.5, 0.1, 1)); }
        private bool showCoverButtons = true;
        public bool ShowCoverButtons { get => showCoverButtons; set => SetValue(ref showCoverButtons, value); }

        private global::LandingPage.Models.GameClickAction clickAction = global::LandingPage.Models.GameClickAction.OpenInLibrary;
        public global::LandingPage.Models.GameClickAction ClickAction { get => clickAction; set => SetValue(ref clickAction, value); }
        private global::LandingPage.Models.GameClickAction doubleClickAction = global::LandingPage.Models.GameClickAction.Play;
        public global::LandingPage.Models.GameClickAction DoubleClickAction { get => doubleClickAction; set => SetValue(ref doubleClickAction, value); }

        // Hover effect, edited with the shelf Hover tab; only its Hover* options are used.
        private global::LandingPage.Models.ShelveProperties hover;
        public global::LandingPage.Models.ShelveProperties Hover { get => hover ?? (hover = NewHover()); set => SetValue(ref hover, value ?? NewHover()); }
        public static global::LandingPage.Models.ShelveProperties NewHover() => new global::LandingPage.Models.ShelveProperties { Name = "Most Played", HoverDirection = global::LandingPage.Models.ShelfHoverDirection.Center };

        public void ResetLook()
        {
            ShowHeadings = true; HeadingAlignment = System.Windows.HorizontalAlignment.Left; CustomizeHeading = false; HeadingSize = 14; HeadingBold = false;
            HeadingItalic = false; HeadingColor = "#FFFFFF"; ShowHeadingLine = true; ShowStats = false; ShowRank = false; CoverCornerRadius = 10; GameSpacing = 7;
            CoverBorderWidth = 0; CoverBorderColor = "#FFFFFF"; DimNotInstalled = false; NotInstalledOpacity = 0.5; ShowCoverButtons = true;
            ClickAction = global::LandingPage.Models.GameClickAction.OpenInLibrary; DoubleClickAction = global::LandingPage.Models.GameClickAction.Play;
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
