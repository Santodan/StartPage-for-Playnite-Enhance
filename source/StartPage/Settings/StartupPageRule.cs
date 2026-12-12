using Playnite.SDK;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace LandingPage.Settings
{
    // Step 25.1: "between From and To (on these days) open this page". The first matching rule decides the start page.
    public class StartupPageRule : ObservableObject
    {
        private string from = "08:00";
        public string From { get => from; set => SetValue(ref from, value?.Trim() ?? string.Empty); }
        private string to = "18:00";
        public string To { get => to; set => SetValue(ref to, value?.Trim() ?? string.Empty); }
        private string days = "Every day";
        public string Days { get => days; set => SetValue(ref days, string.IsNullOrWhiteSpace(value) ? "Every day" : value); }
        private Guid pageId;
        public Guid PageId { get => pageId; set => SetValue(ref pageId, value); }

        public static IReadOnlyList<string> DayChoices { get; } = new[] { "Every day", "Weekdays", "Weekends" }
            .Concat(new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday }.Select(day => day.ToString())).ToList();

        public static bool TryParseTime(string text, out TimeSpan time)
        {
            time = TimeSpan.Zero;
            if (string.IsNullOrWhiteSpace(text)) return false;
            if (TimeSpan.TryParseExact(text.Trim(), new[] { @"h\:mm", @"hh\:mm", "%h", "hh" }, CultureInfo.InvariantCulture, out time)) return time >= TimeSpan.Zero && time < TimeSpan.FromDays(1);
            return DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.NoCurrentDateDefault, out var parsed) && (time = parsed.TimeOfDay) >= TimeSpan.Zero;
        }

        public bool IsValid => TryParseTime(From, out _) && TryParseTime(To, out _) && PageId != Guid.Empty;

        private bool DayMatches(DayOfWeek day) => DayMatches(Days, day);

        // Shared with the background schedule (step 25.7).
        internal static bool DayMatches(string days, DayOfWeek day)
        {
            switch (days)
            {
                case "Every day": return true;
                case "Weekdays": return day != DayOfWeek.Saturday && day != DayOfWeek.Sunday;
                case "Weekends": return day == DayOfWeek.Saturday || day == DayOfWeek.Sunday;
                default: return string.Equals(days, day.ToString(), StringComparison.OrdinalIgnoreCase);
            }
        }

        // True when `now` falls in the rule's time range (a range past midnight belongs to the day it started on).
        public bool Matches(DateTime now)
        {
            if (!TryParseTime(From, out var start) || !TryParseTime(To, out var end) || PageId == Guid.Empty) return false;
            var time = now.TimeOfDay;
            if (start == end) return DayMatches(now.DayOfWeek);
            if (start < end) return time >= start && time < end && DayMatches(now.DayOfWeek);
            if (time >= start) return DayMatches(now.DayOfWeek);
            return time < end && DayMatches(now.AddDays(-1).DayOfWeek);
        }

        // The page chosen by the first matching rule whose page still exists.
        public static Guid? PageFor(IEnumerable<StartupPageRule> rules, DateTime now, Func<Guid, bool> exists)
            => rules?.Where(rule => rule != null && rule.Matches(now) && exists(rule.PageId)).Select(rule => (Guid?)rule.PageId).FirstOrDefault();
    }
}
