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
}
