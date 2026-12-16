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
    // A Wrapped version without these members reads as not available.
    public static class WrappedBridge
    {
        public static Func<object> PluginSource = () => ExtensionCatalog.Plugin(ExtensionCatalog.PlayniteWrappedId);

        public static async Task<WrappedSummary> LoadAsync(string kind,bool previous,bool excludeHidden)
        {
            var plugin = PluginSource?.Invoke();
            if (plugin == null) return new WrappedSummary { Kind = kind, Error = "Playnite Wrapped is not installed (or is turned off)." };
            try
            {
                var assembly = plugin.GetType().Assembly;
                var history = plugin.GetType().GetMethod("History",BindingFlags.Public | BindingFlags.Instance,null,Type.EmptyTypes,null);
                if (!(history?.Invoke(plugin,null) is Task task)) return Unsupported(kind);
                await task.ConfigureAwait(false);
                var snapshot = task.GetType().GetProperty("Result")?.GetValue(task); if (snapshot == null) return Unsupported(kind);
                var sessions = Prop(snapshot,"Sessions"); var achievements = Prop(snapshot,"Achievements"); var library = Prop(snapshot,"Library");
                var periodType = assembly.GetType("PlayniteWrapped.Stats.Period"); var kindType = assembly.GetType("PlayniteWrapped.Stats.PeriodKind");
                var calculator = assembly.GetType("PlayniteWrapped.Stats.WrappedCalculator"); var optionsType = assembly.GetType("PlayniteWrapped.Stats.CalcOptions");
                if (periodType == null || kindType == null || calculator == null || optionsType == null) return Unsupported(kind);
                var firstDay = CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
                var period = periodType.GetMethod("Containing",BindingFlags.Public | BindingFlags.Static).Invoke(null,new[] { Enum.Parse(kindType,kind),(object)DateTime.Now,firstDay });
                if (previous) period = periodType.GetMethod("Previous").Invoke(period,null);
                var options = Activator.CreateInstance(optionsType);
                Set(options,"ExcludeHidden",excludeHidden); Set(options,"NowLocal",DateTime.Now); Set(options,"FirstDayOfWeek",firstDay);
                var calculate = calculator.GetMethods(BindingFlags.Public | BindingFlags.Static).FirstOrDefault(method => method.Name == "Calculate" && method.GetParameters().Length == 5);
                if (calculate == null) return Unsupported(kind);
                var report = calculate.Invoke(null,new[] { period,sessions,achievements,library,options });
                var summary = new WrappedSummary
                {
                    Kind = kind, Period = period, Start = (DateTime)Prop(period,"Start"), End = (DateTime)Prop(period,"End"),
                    Total = Prop(report,"TotalTime") as TimeSpan? ?? TimeSpan.Zero, Previous = Prop(report,"PreviousTotalTime") as TimeSpan?,
                    Sessions = Prop(report,"SessionCount") as int? ?? 0, ActiveDays = Prop(report,"ActiveDays") as int? ?? 0, Average = Prop(report,"AverageSession") as TimeSpan? ?? TimeSpan.Zero,
                };
                var longest = Prop(report,"LongestSession");
                if (longest != null) { summary.LongestGame = Prop(longest,"GameId") as Guid?; summary.Longest = Prop(longest,"Duration") as TimeSpan? ?? TimeSpan.Zero; }
                if (Prop(report,"TopGames") is IEnumerable top)
                    foreach (var item in top) summary.Top.Add(new KeyValuePair<Guid,TimeSpan>(Prop(item,"GameId") as Guid? ?? Guid.Empty,Prop(item,"Time") as TimeSpan? ?? TimeSpan.Zero));
                return summary;
            }
            catch (Exception ex)
            {
                LandingPageExtension.logger?.Debug(ex,"Reading Playnite Wrapped failed.");
                return new WrappedSummary { Kind = kind, Error = "Playnite Wrapped could not be read (" + (ex.GetBaseException().Message) + ")." };
            }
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

        private static WrappedSummary Unsupported(string kind) => new WrappedSummary { Kind = kind, Error = "This Playnite Wrapped version is not supported yet." };
        private static object Prop(object target,string name) => target?.GetType().GetProperty(name,BindingFlags.Public | BindingFlags.Instance)?.GetValue(target);
        private static void Set(object target,string name,object value) { var property = target.GetType().GetProperty(name); if (property != null && property.CanWrite) property.SetValue(target,value); }
    }
}
