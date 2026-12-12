using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace LandingPage.Utils
{
    // Step 25.7 (owner report: dates were in Portuguese on an English system): the language used for dates and times
    // (month and weekday names, date and time patterns). Windows formats dates with the regional format, which can differ
    // from the display language, so the user can choose: the Windows regional format (default, as before), the Windows
    // display language, Playnite's language, or a specific language.
    public static class DisplayCulture
    {
        public const string RegionalFormat = "", WindowsLanguage = "windows-language", PlayniteLanguage = "playnite";
        // Raised when the choice changes (clocks and text widgets redraw).
        public static event EventHandler Changed;
        private static string choice = RegionalFormat;
        private static CultureInfo cached;

        // The chosen language code (see the constants, or a culture name such as "en-GB").
        public static string Choice
        {
            get => choice;
            set
            {
                var next = value ?? RegionalFormat;
                if (next == choice) return;
                choice = next; cached = null;
                Changed?.Invoke(null, EventArgs.Empty);
            }
        }

        // The culture for dates and times now.
        public static CultureInfo Current => cached ?? (cached = Resolve(choice));

        public static CultureInfo Resolve(string code)
        {
            try
            {
                switch (code ?? RegionalFormat)
                {
                    case RegionalFormat: return CultureInfo.CurrentCulture;
                    case WindowsLanguage: return SpecificOf(CultureInfo.CurrentUICulture) ?? CultureInfo.CurrentCulture;
                    case PlayniteLanguage:
                        var language = LandingPageExtension.Instance?.PlayniteApi?.ApplicationSettings?.Language;
                        return string.IsNullOrWhiteSpace(language) ? CultureInfo.CurrentCulture : SpecificOf(CultureInfo.GetCultureInfo(language.Replace('_', '-'))) ?? CultureInfo.CurrentCulture;
                    // Windows makes up a culture for any unknown name instead of failing: only accept real ones.
                    default: return Known(code) ? SpecificOf(CultureInfo.GetCultureInfo(code)) ?? CultureInfo.CurrentCulture : CultureInfo.CurrentCulture;
                }
            }
            catch (Exception ex) when (ex is CultureNotFoundException || ex is ArgumentException || ex is NullReferenceException) { return CultureInfo.CurrentCulture; }
        }

        private static HashSet<string> knownNames;
        private static bool Known(string code) => (knownNames ?? (knownNames = new HashSet<string>(CultureInfo.GetCultures(CultureTypes.AllCultures).Select(culture => culture.Name), StringComparer.OrdinalIgnoreCase))).Contains(code ?? string.Empty);

        // Neutral cultures (for example "en") cannot format dates: use their default specific culture.
        private static CultureInfo SpecificOf(CultureInfo culture)
        {
            if (culture == null) return null;
            if (!culture.IsNeutralCulture) return culture;
            try { return CultureInfo.CreateSpecificCulture(culture.Name); } catch (ArgumentException) { return null; }
        }

        public sealed class Option { public string Code { get; set; } public string Name { get; set; } }

        // The choices for the settings: the three automatic ones (with what they resolve to now), then every language.
        public static IReadOnlyList<Option> Options
        {
            get
            {
                var list = new List<Option>
                {
                    new Option { Code = RegionalFormat, Name = "Windows regional format (" + Resolve(RegionalFormat).DisplayName + ")" },
                    new Option { Code = WindowsLanguage, Name = "Windows display language (" + Resolve(WindowsLanguage).DisplayName + ")" },
                    new Option { Code = PlayniteLanguage, Name = "Playnite's language (" + Resolve(PlayniteLanguage).DisplayName + ")" }
                };
                list.AddRange(CultureInfo.GetCultures(CultureTypes.SpecificCultures).Where(culture => !string.IsNullOrEmpty(culture.Name))
                    .OrderBy(culture => culture.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                    .Select(culture => new Option { Code = culture.Name, Name = culture.DisplayName }));
                return list;
            }
        }

        // Settings preview: "Example: <date and time in that language>".
        public static System.Windows.Data.IValueConverter ExampleConverter { get; } = new ExampleText();
        private sealed class ExampleText : System.Windows.Data.IValueConverter
        {
            public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => "Example: " + Example(value as string);
            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
        }
        // An example date in the chosen language (settings preview).
        public static string Example(string code) => DateTime.Now.ToString("D", Resolve(code)) + ", " + DateTime.Now.ToString("t", Resolve(code));
    }
}
