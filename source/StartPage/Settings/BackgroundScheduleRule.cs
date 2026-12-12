using Playnite.SDK;
using System;
using System.Collections.Generic;
using System.Linq;

namespace LandingPage.Settings
{
    // Step 25.7: "between From and To (on these days) show this image, GIF, video or folder" as the background.
    // Saved with the background (page or shared), so profiles carry it. The first matching rule wins.
    public class BackgroundScheduleRule : ObservableObject
    {
        private string from = "20:00";
        public string From { get => from; set => SetValue(ref from, value?.Trim() ?? string.Empty); }
        private string to = "06:00";
        public string To { get => to; set => SetValue(ref to, value?.Trim() ?? string.Empty); }
        private string days = "Every day";
        public string Days { get => days; set => SetValue(ref days, string.IsNullOrWhiteSpace(value) ? "Every day" : value); }
        // A file or a folder (a random file from it, like the background folder).
        private string path = string.Empty;
        public string Path { get => path; set => SetValue(ref path, value?.Trim() ?? string.Empty); }

        public BackgroundScheduleRule Copy() => new BackgroundScheduleRule { From = From, To = To, Days = Days, Path = Path };

        // True when `now` falls in the rule's time range (a range past midnight belongs to the day it started on).
        public bool Matches(DateTime now)
        {
            if (string.IsNullOrWhiteSpace(Path) || !StartupPageRule.TryParseTime(From, out var start) || !StartupPageRule.TryParseTime(To, out var end)) return false;
            var time = now.TimeOfDay;
            if (start == end) return StartupPageRule.DayMatches(Days, now.DayOfWeek);
            if (start < end) return time >= start && time < end && StartupPageRule.DayMatches(Days, now.DayOfWeek);
            if (time >= start) return StartupPageRule.DayMatches(Days, now.DayOfWeek);
            return time < end && StartupPageRule.DayMatches(Days, now.AddDays(-1).DayOfWeek);
        }

        // The first matching rule, or null.
        public static BackgroundScheduleRule Active(IEnumerable<BackgroundScheduleRule> rules, DateTime now)
            => rules?.FirstOrDefault(rule => rule != null && rule.Matches(now));
    }
}
