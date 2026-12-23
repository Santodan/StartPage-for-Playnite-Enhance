using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace LandingPage.Utils
{
    // Step 25.10: one period of Playnite Wrapped, as Wrapped itself calculates it.
    public sealed class WrappedSummary
    {
        public string Kind { get; set; }
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public TimeSpan Total { get; set; }
        public TimeSpan? Previous { get; set; }
        public int Sessions { get; set; }
        public int ActiveDays { get; set; }
        public TimeSpan Average { get; set; }
        public Guid? LongestGame { get; set; }
        public TimeSpan Longest { get; set; }
        public List<KeyValuePair<Guid,TimeSpan>> Top { get; set; } = new List<KeyValuePair<Guid,TimeSpan>>();
        public bool HasData => Total > TimeSpan.Zero || Sessions > 0;
        // Wrapped's own Period value, to open the story on this period.
        public object Period { get; set; }
        public string Error { get; set; }
    }

    // Step 25.10 (owner request: a widget for Playnite Wrapped): Wrapped keeps no file to read; it builds a snapshot of the
    // library (GameActivity sessions, achievements) and calculates each week, month or year with its own WrappedCalculator.
    // StartPage calls those public members by reflection (History(), Period.Containing/Previous, WrappedCalculator.Calculate,
    // OpenWrapped(Period?), OpenGameWrapped(games)), so the widget shows exactly Wrapped's numbers and opens its story.
    // No version is refused (step 25.18, owner request): Calculate gets its arguments by type and name, however many it has, and
    // when a part is missing or fails, StartPage adds up the same sessions itself (Wrapped's history, else GameActivity's files).
    public static class WrappedBridge
    {
        public static Func<object> PluginSource = () => ExtensionCatalog.Plugin(ExtensionCatalog.PlayniteWrappedId);

        public static async Task<WrappedSummary> LoadAsync(string kind,bool previous,bool excludeHidden)
        {
            var plugin = PluginSource?.Invoke();
            if (plugin == null) return new WrappedSummary { Kind = kind, Error = "Playnite Wrapped is not installed (or is turned off)." };
            object snapshot = null, period = null;
            try { snapshot = await HistoryAsync(plugin).ConfigureAwait(false); }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Playnite Wrapped's history could not be read."); }
            try
            {
                period = PeriodOf(plugin.GetType().Assembly,kind,previous);
                var summary = snapshot == null || period == null ? null : Calculated(plugin.GetType().Assembly,snapshot,period,kind,excludeHidden);
                if (summary != null) return summary;
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug(ex,"Playnite Wrapped's calculator could not be used; StartPage adds up the sessions."); }
            try
            {
                var own = Sessions(snapshot); if (own.Count == 0) own = Models.ExtensionData.GameActivitySessions();
                return AddUp(own,kind,previous,excludeHidden,DateTime.Now,period);
            }
            catch (Exception ex)
            {
                LandingPageExtension.logger?.Debug(ex,"Reading Playnite Wrapped failed.");
                return new WrappedSummary { Kind = kind, Error = "Playnite Wrapped could not be read (" + (ex.GetBaseException().Message) + ")." };
            }
        }

        private static async Task<object> HistoryAsync(object plugin)
        {
            var history = plugin.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance).Where(method => method.Name == "History" && method.GetParameters().All(item => item.IsOptional)).OrderBy(method => method.GetParameters().Length).FirstOrDefault();
            var value = history?.Invoke(plugin,history.GetParameters().Select(Unknown).ToArray());
            if (!(value is Task task)) return value;
            await task.ConfigureAwait(false);
            return task.GetType().GetProperty("Result")?.GetValue(task);
        }

        // Wrapped's own Period value; null when this version has none.
        private static object PeriodOf(Assembly assembly,string kind,bool previous)
        {
            var type = assembly.GetType("PlayniteWrapped.Stats.Period"); var kinds = assembly.GetType("PlayniteWrapped.Stats.PeriodKind");
            var containing = type?.GetMethod("Containing",BindingFlags.Public | BindingFlags.Static); if (containing == null || kinds == null) return null;
            var period = containing.Invoke(null,new[] { Enum.Parse(kinds,kind),(object)DateTime.Now,FirstDay });
            return previous ? type.GetMethod("Previous").Invoke(period,null) : period;
        }

        private static WrappedSummary Calculated(Assembly assembly,object snapshot,object period,string kind,bool excludeHidden)
        {
            var calculator = assembly.GetType("PlayniteWrapped.Stats.WrappedCalculator"); var optionsType = assembly.GetType("PlayniteWrapped.Stats.CalcOptions");
            if (calculator == null || optionsType == null) return null;
            var options = Activator.CreateInstance(optionsType);
            Set(options,"ExcludeHidden",excludeHidden); Set(options,"NowLocal",DateTime.Now); Set(options,"FirstDayOfWeek",FirstDay);
            var calculate = calculator.GetMethods(BindingFlags.Public | BindingFlags.Static).Where(method => method.Name == "Calculate" && method.GetParameters().Any(item => item.ParameterType == period.GetType()))
                .OrderByDescending(method => method.GetParameters().Length).FirstOrDefault();
            if (calculate == null) return null;
            var report = calculate.Invoke(null,Arguments(calculate.GetParameters(),snapshot,period,options));
            if (!(Prop(report,"TotalTime") is TimeSpan total)) return null;
            var summary = new WrappedSummary
            {
                Kind = kind, Period = period, Start = (DateTime)Prop(period,"Start"), End = (DateTime)Prop(period,"End"),
                Total = total, Previous = Prop(report,"PreviousTotalTime") as TimeSpan?,
                Sessions = Prop(report,"SessionCount") as int? ?? 0, ActiveDays = Prop(report,"ActiveDays") as int? ?? 0, Average = Prop(report,"AverageSession") as TimeSpan? ?? TimeSpan.Zero,
            };
            var longest = Prop(report,"LongestSession");
            if (longest != null) { summary.LongestGame = Prop(longest,"GameId") as Guid?; summary.Longest = Prop(longest,"Duration") as TimeSpan? ?? TimeSpan.Zero; }
            if (Prop(report,"TopGames") is IEnumerable top)
                foreach (var item in top) summary.Top.Add(new KeyValuePair<Guid,TimeSpan>(Prop(item,"GameId") as Guid? ?? Guid.Empty,Prop(item,"Time") as TimeSpan? ?? TimeSpan.Zero));
            return summary;
        }

        // The period, the options, and the parts of the snapshot: the one of exactly that type first, then the one with the
        // closest name. An argument StartPage does not know gets its default.
        private static object[] Arguments(ParameterInfo[] wanted,object snapshot,object period,object options)
        {
            var parts = snapshot.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(item => item.CanRead && item.GetIndexParameters().Length == 0).ToList();
            return wanted.Select(item =>
            {
                if (item.ParameterType == period.GetType()) return period;
                if (item.ParameterType == options.GetType()) return options;
                var name = item.Name ?? string.Empty;
                int Score(PropertyInfo part)
                    => (part.PropertyType == item.ParameterType ? 1 : 0) + (item.ParameterType != typeof(object) && part.PropertyType == item.ParameterType ? 4 : 0)
                        + (name.Length > 2 && (part.Name.IndexOf(name,StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf(part.Name,StringComparison.OrdinalIgnoreCase) >= 0) ? 2 : 0);
                var match = parts.Where(part => item.ParameterType.IsAssignableFrom(part.PropertyType)).OrderByDescending(Score).FirstOrDefault(part => Score(part) > 1);
                return match != null ? match.GetValue(snapshot) : Unknown(item);
            }).ToArray();
        }

        private static object Unknown(ParameterInfo item) => item.HasDefaultValue ? item.DefaultValue : item.ParameterType.IsValueType ? Activator.CreateInstance(item.ParameterType) : null;
        private static DayOfWeek FirstDay => CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;

        // Wrapped's sessions (game, local start, seconds).
        private static List<Models.PeriodSession> Sessions(object snapshot)
        {
            var result = new List<Models.PeriodSession>();
            if (Prop(snapshot,"Sessions") is IEnumerable items)
                foreach (var item in items)
                    if (Prop(item,"GameId") is Guid game && Prop(item,"StartLocal") is DateTime start && Prop(item,"Seconds") is object seconds)
                        result.Add(new Models.PeriodSession { GameId = game, DateSession = DateTime.SpecifyKind(start,DateTimeKind.Local), ElapsedSeconds = (ulong)Math.Max(0,Convert.ToDouble(seconds,CultureInfo.InvariantCulture)) });
            return result;
        }

        public static Func<Guid,bool> IsHidden = id => LandingPageExtension.Instance?.PlayniteApi?.Database?.Games?.Get(id)?.Hidden == true;

        public static WrappedSummary AddUp(IEnumerable<Models.PeriodSession> sessions,string kind,bool previous,bool excludeHidden,DateTime now,object period = null)
        {
            DateTime Move(DateTime day,int by) => kind == "Week" ? day.AddDays(7 * by) : kind == "Month" ? day.AddMonths(by) : day.AddYears(by);
            var start = kind == "Week" ? Models.PeriodPlaytime.WeekStart(now,FirstDay) : new DateTime(now.Year,kind == "Month" ? now.Month : 1,1);
            if (previous) start = Move(start,-1);
            var end = Move(start,1); var before = Move(start,-1);
            var hidden = new Dictionary<Guid,bool>();
            bool Counts(Guid id) { if (!excludeHidden) return true; if (!hidden.TryGetValue(id,out var value)) hidden[id] = value = IsHidden?.Invoke(id) == true; return !value; }
            var all = sessions.Where(item => item.ElapsedSeconds > 0).Select(item => (item.GameId, Start: item.DateSession.Kind == DateTimeKind.Local ? item.DateSession : DateTime.SpecifyKind(item.DateSession,DateTimeKind.Utc).ToLocalTime(), Seconds: (double)item.ElapsedSeconds))
                .Where(item => item.Start >= before && item.Start < end && Counts(item.GameId)).ToList();
            var inside = all.Where(item => item.Start >= start).ToList(); var total = inside.Sum(item => item.Seconds); var earlier = all.Where(item => item.Start < start).Sum(item => item.Seconds);
            var summary = new WrappedSummary
            {
                Kind = kind, Period = period, Start = start, End = end, Total = TimeSpan.FromSeconds(total), Previous = earlier > 0 ? TimeSpan.FromSeconds(earlier) : (TimeSpan?)null,
                Sessions = inside.Count, ActiveDays = inside.Select(item => item.Start.Date).Distinct().Count(), Average = TimeSpan.FromSeconds(inside.Count == 0 ? 0 : total / inside.Count),
                Top = inside.GroupBy(item => item.GameId).Select(group => new KeyValuePair<Guid,TimeSpan>(group.Key,TimeSpan.FromSeconds(group.Sum(item => item.Seconds)))).OrderByDescending(item => item.Value).ToList()
            };
            if (inside.Count > 0) { var longest = inside.OrderByDescending(item => item.Seconds).First(); summary.LongestGame = longest.GameId; summary.Longest = TimeSpan.FromSeconds(longest.Seconds); }
            return summary;
        }

        // Opens Wrapped's story on the period (or its start page).
        public static bool Open(object period)
        {
            var plugin = PluginSource?.Invoke(); if (plugin == null) return false;
            try
            {
                if (period != null)
                {
                    var nullable = typeof(Nullable<>).MakeGenericType(period.GetType());
                    var open = plugin.GetType().GetMethod("OpenWrapped",new[] { nullable });
                    if (open != null) { open.Invoke(plugin,new[] { period }); return true; }
                }
                var plain = plugin.GetType().GetMethod("OpenWrapped",Type.EmptyTypes); if (plain == null) return false;
                plain.Invoke(plugin,null); return true;
            }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex,"Opening Playnite Wrapped failed."); return false; }
        }

        // Wrapped's story of one game.
        public static bool OpenGame(Guid game)
        {
            var plugin = PluginSource?.Invoke(); if (plugin == null) return false;
            try
            {
                var open = plugin.GetType().GetMethod("OpenGameWrapped",new[] { typeof(ICollection<Guid>) }); if (open == null) return false;
                open.Invoke(plugin,new object[] { new List<Guid> { game } }); return true;
            }
            catch (Exception ex) { LandingPageExtension.logger?.Warn(ex,"Opening Playnite Wrapped for a game failed."); return false; }
        }

        private static object Prop(object target,string name) => target?.GetType().GetProperty(name,BindingFlags.Public | BindingFlags.Instance)?.GetValue(target);
        private static void Set(object target,string name,object value) { var property = target.GetType().GetProperty(name); if (property != null && property.CanWrite) property.SetValue(target,value); }
    }
}
