using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace LandingPage.Settings
{
    public enum ClockTimeFormat { System, TwelveHour, TwentyFourHour }
    public enum ClockDateFormat { Long, Short, ISO, Custom }
    public enum ClockDateCapitalization { Default, UppercaseMonth, UppercaseDate, CapitalizeMonth }
    public enum ClockStyle { Digital, Analog, AnalogAndDigital }
    public enum ClockDatePosition { Below, Above, Left, Right }
    // Step 25.7 (owner request): where the digital time goes next to the analog face (Analog and digital style).
    public enum ClockDigitalPosition { Below, Above, Left, Right }
    // Step 25.7 (owner request): left and right too, like the date.
    public enum ClockGreetingPosition { Above, Below, Left, Right }
    public enum ClockTicks { HoursAndMinutes, Hours, None }

    public class ClockSettings : ObservableObjectExt
    {
        private double timeSize = 140;
        public double TimeSize { get => timeSize; set => SetValue(ref timeSize, Clamp(value, 20, 300), nameof(TimeSize), nameof(DesignatorSize)); }
        [Playnite.SDK.Data.DontSerialize]
        public double DesignatorSize => TimeSize * 24 / 140;
        private double dateSize = 16;
        public double DateSize { get => dateSize; set => SetValue(ref dateSize, Clamp(value, 8, 72)); }
        private HorizontalAlignment horizontalAlignment = HorizontalAlignment.Center;
        public HorizontalAlignment HorizontalAlignment { get => horizontalAlignment; set => SetValue(ref horizontalAlignment, value); }
        private VerticalAlignment verticalAlignment = VerticalAlignment.Center;
        public VerticalAlignment VerticalAlignment { get => verticalAlignment; set => SetValue(ref verticalAlignment, value); }
        private bool showDate = true;
        public bool ShowDate { get => showDate; set => SetValue(ref showDate, value); }
        private bool showSeconds;
        public bool ShowSeconds { get => showSeconds; set => SetValue(ref showSeconds, value, nameof(ShowSeconds), nameof(NeedsSeconds)); }
        private bool enableAnimation = true;
        public bool EnableAnimation { get => enableAnimation; set => SetValue(ref enableAnimation, value); }
        private ClockTimeFormat timeFormat;
        public ClockTimeFormat TimeFormat { get => timeFormat; set => SetValue(ref timeFormat, value); }
        private ClockDateFormat dateFormat;
        public ClockDateFormat DateFormat { get => dateFormat; set => SetValue(ref dateFormat, value); }
        private ClockDateCapitalization dateCapitalization;
        public ClockDateCapitalization DateCapitalization { get => dateCapitalization; set => SetValue(ref dateCapitalization, value); }
        private string customDateFormat = "dddd, d MMMM yyyy";
        public string CustomDateFormat
        {
            get => customDateFormat;
            set
            {
                if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Enter a date format, for example yyyy-MM-dd.");
                try { DateTime.Now.ToString(value, CultureInfo.CurrentCulture); }
                catch (FormatException) { throw new ArgumentException("Invalid date format. Try yyyy-MM-dd or dddd, d MMMM yyyy."); }
                SetValue(ref customDateFormat, value);
            }
        }
        private bool useCustomColors;
        public bool UseCustomColors { get => useCustomColors; set => SetValue(ref useCustomColors, value); }
        private string timeColor = "#FFFFFF";
        public string TimeColor { get => timeColor; set { ValidateColor(value); SetValue(ref timeColor, value); } }
        private string dateColor = "#FFFFFF";
        public string DateColor { get => dateColor; set { ValidateColor(value); SetValue(ref dateColor, value); } }

        // Step 25.6: analog face, time zone, greeting line, fonts, layout and shadow. Old layouts load as before
        // (digital, local time, no greeting, theme font, date below the time).
        private bool showTime = true;
        public bool ShowTime { get => showTime; set => SetValue(ref showTime, value); }
        private ClockStyle style;
        public ClockStyle Style { get => style; set => SetValue(ref style, value, nameof(Style), nameof(NeedsSeconds), nameof(HasAnalog), nameof(ShowsBoth)); }
        private bool timeBold, timeItalic, dateBold, dateItalic, greetingBold, greetingItalic;
        public bool TimeBold { get => timeBold; set => SetValue(ref timeBold, value); }
        public bool TimeItalic { get => timeItalic; set => SetValue(ref timeItalic, value); }
        public bool DateBold { get => dateBold; set => SetValue(ref dateBold, value); }
        public bool DateItalic { get => dateItalic; set => SetValue(ref dateItalic, value); }
        public bool GreetingBold { get => greetingBold; set => SetValue(ref greetingBold, value); }
        public bool GreetingItalic { get => greetingItalic; set => SetValue(ref greetingItalic, value); }
        // Step 25.17: only read from older layouts; the font is in Appearance now (ViewProperties.MoveTextLook).
        public bool ShouldSerializeFontFamily() => FontFamily.Length > 0;
        private string fontFamily = string.Empty;
        public string FontFamily { get => fontFamily; set => SetValue(ref fontFamily, (value ?? string.Empty).Trim()); }
        private ClockDatePosition datePosition;
        public ClockDatePosition DatePosition { get => datePosition; set => SetValue(ref datePosition, value); }
        private ClockDigitalPosition digitalPosition;
        public ClockDigitalPosition DigitalPosition { get => digitalPosition; set => SetValue(ref digitalPosition, Enum.IsDefined(typeof(ClockDigitalPosition), value) ? value : ClockDigitalPosition.Below, nameof(DigitalPosition), nameof(ShowsBoth)); }
        private double textSpacing;
        public double TextSpacing { get => textSpacing; set => SetValue(ref textSpacing, Clamp(value, 0, 200)); }
        private bool showDesignator = true, leadingZero;
        public bool ShowDesignator { get => showDesignator; set => SetValue(ref showDesignator, value); }
        public bool LeadingZero { get => leadingZero; set => SetValue(ref leadingZero, value); }
        private string timeZoneId = string.Empty;
        // Blank = this computer's time zone.
        public string TimeZoneId { get => timeZoneId; set => SetValue(ref timeZoneId, value ?? string.Empty); }
        private string zoneLabel = string.Empty;
        public string ZoneLabel { get => zoneLabel; set => SetValue(ref zoneLabel, value ?? string.Empty); }
        private bool showGreeting;
        public bool ShowGreeting { get => showGreeting; set => SetValue(ref showGreeting, value); }
        private string greetingText = "{greeting}, {user}";
        public string GreetingText { get => greetingText; set => SetValue(ref greetingText, value ?? string.Empty); }
        private double greetingSize = 20;
        public double GreetingSize { get => greetingSize; set => SetValue(ref greetingSize, Clamp(value, 8, 120)); }
        private string greetingColor = "#FFFFFF";
        public string GreetingColor { get => greetingColor; set { ValidateColor(value); SetValue(ref greetingColor, value); } }
        private ClockGreetingPosition greetingPosition;
        public ClockGreetingPosition GreetingPosition { get => greetingPosition; set => SetValue(ref greetingPosition, Enum.IsDefined(typeof(ClockGreetingPosition), value) ? value : ClockGreetingPosition.Above); }
        private double analogSize = 160;
        public double AnalogSize { get => analogSize; set => SetValue(ref analogSize, Clamp(value, 40, 800)); }
        private ClockTicks analogTicks;
        public ClockTicks AnalogTicks { get => analogTicks; set => SetValue(ref analogTicks, value); }
        private bool analogNumbers, analogSecondHand = true, analogCustomColors;
        public bool AnalogNumbers { get => analogNumbers; set => SetValue(ref analogNumbers, value); }
        public bool AnalogSecondHand { get => analogSecondHand; set => SetValue(ref analogSecondHand, value, nameof(AnalogSecondHand), nameof(NeedsSeconds)); }
        public bool AnalogCustomColors { get => analogCustomColors; set => SetValue(ref analogCustomColors, value); }
        private double analogHandWidth = 1;
        public double AnalogHandWidth { get => analogHandWidth; set => SetValue(ref analogHandWidth, Clamp(value, .25, 4)); }
        private string faceColor = "#20FFFFFF", rimColor = "#FFFFFF", handColor = "#FFFFFF", secondHandColor = "#FF5A5A";
        public string FaceColor { get => faceColor; set { ValidateColor(value); SetValue(ref faceColor, value); } }
        public string RimColor { get => rimColor; set { ValidateColor(value); SetValue(ref rimColor, value); } }
        public string HandColor { get => handColor; set { ValidateColor(value); SetValue(ref handColor, value); } }
        public string SecondHandColor { get => secondHandColor; set { ValidateColor(value); SetValue(ref secondHandColor, value); } }
        private bool shadowEnabled;
        public bool ShadowEnabled { get => shadowEnabled; set => SetValue(ref shadowEnabled, value); }
        private string shadowColor = "#000000";
        public string ShadowColor { get => shadowColor; set { ValidateColor(value); SetValue(ref shadowColor, value); } }
        private double shadowBlur = 8, shadowDepth = 2, shadowOpacity = .6;
        public double ShadowBlur { get => shadowBlur; set => SetValue(ref shadowBlur, Clamp(value, 0, 60)); }
        public double ShadowDepth { get => shadowDepth; set => SetValue(ref shadowDepth, Clamp(value, 0, 40)); }
        public double ShadowOpacity { get => shadowOpacity; set => SetValue(ref shadowOpacity, Clamp(value, 0, 1)); }
        [Playnite.SDK.Data.DontSerialize]
        public bool HasAnalog => Style != ClockStyle.Digital;
        [Playnite.SDK.Data.DontSerialize]
        public bool ShowsBoth => Style == ClockStyle.AnalogAndDigital;
        // The clock ticks every second when seconds are shown or an analog second hand moves.
        [Playnite.SDK.Data.DontSerialize]
        public bool NeedsSeconds => ShowSeconds || (Style != ClockStyle.Digital && AnalogSecondHand);
        public DateTime ConvertTime(DateTime local)
        {
            if (string.IsNullOrWhiteSpace(TimeZoneId)) return local;
            try { return TimeZoneInfo.ConvertTime(local, TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId)); }
            catch (Exception ex) when (ex is TimeZoneNotFoundException || ex is InvalidTimeZoneException || ex is ArgumentException) { return local; }
        }

        private static double Clamp(double value, double min, double max)
            => double.IsNaN(value) || double.IsInfinity(value) ? min : Math.Max(min, Math.Min(max, value));
        private static void ValidateColor(string value)
        {
            try { ColorConverter.ConvertFromString(value ?? string.Empty); }
            catch (Exception) { throw new ArgumentException("Enter a valid color."); }
        }
    }
}
