using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace LandingPage.Models
{
    // Step 25.6: live values for the Text widget and the clock greeting, such as {greeting}, {time} or
    // {days-until:2027-03-01}. Unknown names stay as typed, so ordinary braces in a note are kept.
    public static class TextPlaceholders
    {
        public sealed class LibraryCounts { public int Games, Installed, Favorites, Played; public double Hours; }
        public const string Help = "{greeting}, {user}, {time}, {date}, {shortdate}, {weekday}, {month}, {year}, {games}, {installed}, {favorites}, {played}, {hours}, {days-until:2027-12-31}, {days-since:2020-01-01}";
        private static readonly Regex Token = new Regex(@"\{([a-z\-]+)(?::([^{}]+))?\}", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static LibraryCounts cached; private static DateTime cachedAt;
        // Test hook: replaces the Playnite library counts.
        public static Func<LibraryCounts> CountsProvider { get; set; }

        public static bool HasTokens(string text) => !string.IsNullOrEmpty(text) && Token.IsMatch(text);

        public static string Greeting(DateTime now)
            => now.Hour >= 5 && now.Hour < 12 ? "Good morning" : now.Hour >= 12 && now.Hour < 18 ? "Good afternoon" : now.Hour >= 18 && now.Hour < 22 ? "Good evening" : "Good night";

        public static string Expand(string text,DateTime now)
        {
            if (!HasTokens(text)) return text ?? string.Empty;
            LibraryCounts counts = null;
            return Token.Replace(text,match =>
            {
                var name = match.Groups[1].Value.ToLowerInvariant(); var argument = match.Groups[2].Success ? match.Groups[2].Value.Trim() : null;
                switch (name)
                {
                    case "greeting": return Greeting(now);
                    case "user": return Environment.UserName;
                    case "time": return now.ToString(argument ?? "t",Utils.DisplayCulture.Current);
                    case "date": return SafeFormat(now,argument ?? "D");
                    case "shortdate": return now.ToString("d",Utils.DisplayCulture.Current);
                    case "weekday": return now.ToString("dddd",Utils.DisplayCulture.Current);
                    case "month": return now.ToString("MMMM",Utils.DisplayCulture.Current);
                    case "year": return now.Year.ToString(CultureInfo.CurrentCulture);
                    case "days-until":
                    case "days-since":
                        if (argument == null || !DateTime.TryParse(argument,CultureInfo.InvariantCulture,DateTimeStyles.None,out var target)
                            && !DateTime.TryParse(argument,CultureInfo.CurrentCulture,DateTimeStyles.None,out target)) return match.Value;
                        var days = (int)Math.Round((target.Date - now.Date).TotalDays);
                        return Math.Max(0,name == "days-until" ? days : -days).ToString(CultureInfo.CurrentCulture);
                    case "games": case "installed": case "favorites": case "played": case "hours":
                        counts = counts ?? Counts(now);
                        if (counts == null) return "0";
                        return name == "games" ? counts.Games.ToString("N0") : name == "installed" ? counts.Installed.ToString("N0") : name == "favorites" ? counts.Favorites.ToString("N0")
                            : name == "played" ? counts.Played.ToString("N0") : counts.Hours.ToString("N0");
                    default: return match.Value;
                }
            });
        }

        private static string SafeFormat(DateTime now,string format)
        {
            try { return now.ToString(format,Utils.DisplayCulture.Current); } catch (FormatException) { return now.ToString("D",Utils.DisplayCulture.Current); }
        }

        private static LibraryCounts Counts(DateTime now)
        {
            if (CountsProvider != null) return CountsProvider();
            if (cached != null && (DateTime.Now - cachedAt).TotalSeconds < 60) return cached;
            try
            {
                var games = LandingPageExtension.Instance?.PlayniteApi?.Database?.Games;
                if (games == null) return null;
                var list = games.ToList();
                cached = new LibraryCounts { Games = list.Count, Installed = list.Count(g => g.IsInstalled), Favorites = list.Count(g => g.Favorite), Played = list.Count(g => g.Playtime > 0), Hours = list.Sum(g => (double)g.Playtime) / 3600 };
                cachedAt = DateTime.Now; return cached;
            }
            catch (Exception ex) { LandingPageExtension.logger?.Debug("Text placeholders: library counts unavailable: " + ex.GetType().Name); return null; }
        }

        // Drop shadow / glow for widget text (Text widget, clock); null when off.
        public static Effect Shadow(bool enabled,string color,double blur,double depth,double opacity)
        {
            if (!enabled) return null;
            Color shadow;
            try { shadow = (Color)ColorConverter.ConvertFromString(color ?? "#000000"); } catch (FormatException) { shadow = Colors.Black; }
            return new DropShadowEffect { Color = shadow, BlurRadius = blur, ShadowDepth = depth, Opacity = opacity, Direction = 315, RenderingBias = RenderingBias.Performance };
        }

        public static string ApplyCase(string text,TextCase textCase)
        {
            if (string.IsNullOrEmpty(text)) return text ?? string.Empty;
            var info = CultureInfo.CurrentCulture.TextInfo;
            switch (textCase)
            {
                case TextCase.Uppercase: return info.ToUpper(text);
                case TextCase.Lowercase: return info.ToLower(text);
                case TextCase.TitleCase: return info.ToTitleCase(info.ToLower(text));
                default: return text;
            }
        }

        // Font from a family name; null keeps the theme font.
        public static FontFamily Font(string name) => string.IsNullOrWhiteSpace(name) ? null : new FontFamily(name.Trim());
        private static string[] fontNames;
        private static readonly object fontGate = new object();
        // Font names for the editors' font boxes (blank = theme font). Reading them can take seconds with many fonts installed:
        // font boxes ask only when opened (Controls.FontList), and WarmFontNames reads them in the background after startup.
        public static string[] FontNames
        {
            get
            {
                if (fontNames != null) return fontNames;
                lock (fontGate) return fontNames ?? (fontNames = Fonts.SystemFontFamilies.Select(f => f.Source).Distinct().OrderBy(f => f,StringComparer.CurrentCultureIgnoreCase).ToArray());
            }
        }
        public static void WarmFontNames()
        {
            if (fontNames != null) return;
            System.Threading.Tasks.Task.Run(() => { try { var names = FontNames; } catch (Exception) { } });
        }
    }

    public enum TextCase { AsTyped, Uppercase, Lowercase, TitleCase }
}
