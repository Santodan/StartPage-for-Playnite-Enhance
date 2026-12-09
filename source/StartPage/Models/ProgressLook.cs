using System;
using System.Linq;
using System.Reflection;
using LandingPage.Settings;

namespace LandingPage.Models
{
    /// <summary>
    /// Step 25.4: the look of a progress graphic (bar, ring, segments, gauge, stars...), shared by shelves, the Featured game and
    /// Game: widgets, the achievement widgets, Recent achievements and statistics goals. The member names match the shelf's
    /// achievement progress options, so ShelveProperties and FeaturedGameSettings implement it with their existing properties
    /// and one editor (ProgressLookEditor) binds to any of them.
    /// </summary>
    // Step 25.5: how the parts sit in the side area of an achievement card (Bar position Left side / Right side).
    public enum ProgressSideArrangement { Automatic, Row, Stacked }
    public enum ProgressSideAlignment { Center, Top, Bottom }
    /// <summary>Step 25.5: the graphic (text, bar, ring, gauge, stars and their combinations) and the bar type are separate choices.</summary>
    public static class ProgressStyles
    {
        /// <summary>The graphics offered in the editors (the older combined bar styles are not listed; they convert).</summary>
        public static readonly ShelfAchievementStyle[] Graphics = { ShelfAchievementStyle.TextAndBar, ShelfAchievementStyle.BarOnly, ShelfAchievementStyle.TextOnly,
            ShelfAchievementStyle.Ring, ShelfAchievementStyle.RingAndText, ShelfAchievementStyle.RingAndBar, ShelfAchievementStyle.Gauge, ShelfAchievementStyle.GaugeAndBar,
            ShelfAchievementStyle.Stars, ShelfAchievementStyle.StarsAndBar };
        /// <summary>Converts the older combined values (Segmented bar, Dots, Thin line, One block per achievement) into "Text and bar" + their bar type.</summary>
        public static bool SplitLegacy(ref ShelfAchievementStyle style, out ProgressBarType bar)
        {
            switch (style)
            {
                case ShelfAchievementStyle.Segments: bar = ProgressBarType.Segments; break;
                case ShelfAchievementStyle.Dots: bar = ProgressBarType.Dots; break;
                case ShelfAchievementStyle.Line: bar = ProgressBarType.Line; break;
                case ShelfAchievementStyle.PerAchievement: bar = ProgressBarType.Blocks; break;
                default: bar = ProgressBarType.Solid; return false;
            }
            style = ShelfAchievementStyle.TextAndBar; return true;
        }
        public static bool HasRing(ShelfAchievementStyle style) => style == ShelfAchievementStyle.Ring || style == ShelfAchievementStyle.RingAndText || style == ShelfAchievementStyle.RingAndBar
            || style == ShelfAchievementStyle.Gauge || style == ShelfAchievementStyle.GaugeAndBar || style == ShelfAchievementStyle.Stars || style == ShelfAchievementStyle.StarsAndBar;
        // The options the bar and the ring each have, as (bar, ring) property names, for the copy buttons.
        private static readonly string[][] Pairs = {
            new[] { "AchievementCustomColors", "AchievementRingCustomColors" }, new[] { "AchievementBarColor", "AchievementRingColor" },
            new[] { "AchievementTrackColor", "AchievementRingTrackColor" }, new[] { "AchievementFill", "AchievementRingFill" },
            new[] { "AchievementGradientColor", "AchievementRingGradientColor" }, new[] { "AchievementAnimation", "AchievementRingAnimation" },
            new[] { "AchievementAnimationMs", "AchievementRingAnimationMs" } };
        /// <summary>Copies the bar's colors, fill effect and animation to the ring (which then uses its own look) or back.</summary>
        public static void CopyBarToRing(object look) { Copy(look, 0, 1); SetProperty(look, "AchievementRingSameAsBar", false); }
        public static void CopyRingToBar(object look) => Copy(look, 1, 0);
        private static void Copy(object look, int from, int to)
        {
            if (look == null) return;
            foreach (var pair in Pairs)
            {
                var source = look.GetType().GetProperty(pair[from]); var target = look.GetType().GetProperty(pair[to]);
                if (source != null && target != null && target.CanWrite) target.SetValue(look, source.GetValue(look));
            }
        }
        private static void SetProperty(object look, string name, object value) { var property = look?.GetType().GetProperty(name); if (property != null && property.CanWrite) property.SetValue(look, value); }
        public static bool HasBar(ShelfAchievementStyle style) => style == ShelfAchievementStyle.TextAndBar || style == ShelfAchievementStyle.BarOnly || style == ShelfAchievementStyle.RingAndBar
            || style == ShelfAchievementStyle.GaugeAndBar || style == ShelfAchievementStyle.StarsAndBar;
    }

    public interface IProgressLook
    {
        ShelfAchievementStyle AchievementStyle { get; }
        /// <summary>Step 25.5: the kind of bar for every graphic with a bar.</summary>
        ProgressBarType AchievementBarType { get; }
        /// <summary>Step 25.5: the ring, gauge and stars use the bar's colors, fill effect and animation (true) or their own.</summary>
        bool AchievementRingSameAsBar { get; }
        bool AchievementRingCustomColors { get; }
        string AchievementRingColor { get; }
        string AchievementRingTrackColor { get; }
        string AchievementRingGradientColor { get; }
        ShelfAchievementFill AchievementRingFill { get; }
        ShelfAchievementAnimation AchievementRingAnimation { get; }
        int AchievementRingAnimationMs { get; }
        string AchievementTextTemplate { get; }
        string AchievementCompleteTemplate { get; }
        ShelfAchievementBarPosition AchievementBarPosition { get; }
        double AchievementBarHeight { get; }
        double AchievementBarCornerRadius { get; }
        double AchievementBarWidth { get; }
        /// <summary>Step 25.5: bars, segments, dots, lines and blocks drawn vertically (filling from the bottom).</summary>
        bool AchievementBarVertical { get; }
        /// <summary>Step 25.5: extra space (px) between the progress and the content around it (the game info, the text above it, or the card side).</summary>
        double AchievementGap { get; }
        /// <summary>Step 25.5: extra space (px) between the bar and the trophy/ring/text line.</summary>
        double AchievementBarGap { get; }
        double AchievementRingSize { get; }
        double AchievementRingThickness { get; }
        bool AchievementRingPercent { get; }
        bool AchievementCustomColors { get; }
        string AchievementBarColor { get; }
        string AchievementTrackColor { get; }
        bool AchievementHighlightComplete { get; }
        string AchievementCompleteColor { get; }
        bool AchievementCustomTextColor { get; }
        string AchievementTextColor { get; }
        double AchievementTextSize { get; }
        bool AchievementTextBold { get; }
        bool ShowAchievementTrophy { get; }
        double AchievementTrophySize { get; }
        bool AchievementTrophyOnlyComplete { get; }
        bool AchievementHideWhenNone { get; }
        bool AchievementHideWhenComplete { get; }
        bool AchievementHideText { get; }
        int AchievementSegments { get; }
        double AchievementSegmentGap { get; }
        ShelfAchievementFill AchievementFill { get; }
        string AchievementGradientColor { get; }
        ShelfAchievementAnimation AchievementAnimation { get; }
        int AchievementAnimationMs { get; }
        bool AchievementPercentInBar { get; }
        bool AchievementTrackBorder { get; }
        /// <summary>Animations stop when Windows animations are off.</summary>
        bool ProgressFollowsWindowsAnimations { get; }
    }

    /// <summary>A stand-alone progress look (goals, achievement widgets, Recent achievements).</summary>
    public sealed class ProgressLook : ObservableObjectExt, IProgressLook
    {
        private static double Clamp(double value, double fallback, double min, double max) => double.IsNaN(value) || double.IsInfinity(value) ? fallback : Math.Max(min, Math.Min(max, value));
        private static string Color(string value, string fallback) { try { return ((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(value ?? string.Empty)).ToString(); } catch { return fallback; } }

        private ShelfAchievementStyle style = ShelfAchievementStyle.TextAndBar;
        public ShelfAchievementStyle AchievementStyle { get => style; set { if (ProgressStyles.SplitLegacy(ref value, out var bar)) AchievementBarType = bar; SetValue(ref style, value); } }
        private ProgressBarType barType;
        public ProgressBarType AchievementBarType { get => barType; set => SetValue(ref barType, value); }
        private string textTemplate = string.Empty, completeTemplate = string.Empty;
        /// <summary>Empty = the default text of the place it is shown.</summary>
        public string AchievementTextTemplate { get => textTemplate; set => SetValue(ref textTemplate, value ?? string.Empty); }
        public string AchievementCompleteTemplate { get => completeTemplate; set => SetValue(ref completeTemplate, value ?? string.Empty); }
        private ShelfAchievementBarPosition barPosition = ShelfAchievementBarPosition.BelowText;
        public ShelfAchievementBarPosition AchievementBarPosition { get => barPosition; set => SetValue(ref barPosition, value); }
        private double barHeight = 5, barCornerRadius, barWidth, ringSize = 28, ringThickness = 4;
        public double AchievementBarHeight { get => barHeight; set => SetValue(ref barHeight, Clamp(value, 5, 1, 24)); }
        public double AchievementBarCornerRadius { get => barCornerRadius; set => SetValue(ref barCornerRadius, Clamp(value, 0, 0, 12)); }
        public double AchievementBarWidth { get => barWidth; set => SetValue(ref barWidth, Clamp(value, 0, 0, 400)); }
        // Step 25.5: the ring, gauge and stars have their own colors, fill effect and animation unless they use the bar's look.
        private bool achievementRingSameAsBar = true, achievementRingCustomColors;
        public bool AchievementRingSameAsBar { get => achievementRingSameAsBar; set => SetValue(ref achievementRingSameAsBar, value); }
        public bool AchievementRingCustomColors { get => achievementRingCustomColors; set => SetValue(ref achievementRingCustomColors, value); }
        private string achievementRingColor = "#62B6FF", achievementRingTrackColor = "#40FFFFFF", achievementRingGradientColor = "#B388FF";
        public string AchievementRingColor { get => achievementRingColor; set => SetValue(ref achievementRingColor, Color(value, "#62B6FF")); }
        public string AchievementRingTrackColor { get => achievementRingTrackColor; set => SetValue(ref achievementRingTrackColor, Color(value, "#40FFFFFF")); }
        public string AchievementRingGradientColor { get => achievementRingGradientColor; set => SetValue(ref achievementRingGradientColor, Color(value, "#B388FF")); }
        private ShelfAchievementFill achievementRingFill = ShelfAchievementFill.Solid;
        public ShelfAchievementFill AchievementRingFill { get => achievementRingFill; set => SetValue(ref achievementRingFill, value); }
        private ShelfAchievementAnimation achievementRingAnimation = ShelfAchievementAnimation.None;
        public ShelfAchievementAnimation AchievementRingAnimation { get => achievementRingAnimation; set => SetValue(ref achievementRingAnimation, value); }
        private int achievementRingAnimationMs = 700;
        public int AchievementRingAnimationMs { get => achievementRingAnimationMs; set => SetValue(ref achievementRingAnimationMs, Math.Max(100, Math.Min(5000, value))); }
        private double sideWidth, gap, barGap;
        public double AchievementGap { get => gap; set => SetValue(ref gap, Clamp(value, 0, 0, 200)); }
        public double AchievementBarGap { get => barGap; set => SetValue(ref barGap, Clamp(value, 0, 0, 100)); }
        /// <summary>Width of the side area (0 = automatic: what the parts need, 120 px for a horizontal bar).</summary>
        public double SideWidth { get => sideWidth; set => SetValue(ref sideWidth, Clamp(value, 0, 0, 800)); }
        private ProgressSideArrangement sideArrangement; private ProgressSideAlignment sideAlignment;
        public ProgressSideArrangement SideArrangement { get => sideArrangement; set => SetValue(ref sideArrangement, value); }
        public ProgressSideAlignment SideAlignment { get => sideAlignment; set => SetValue(ref sideAlignment, value); }
        private bool barVertical;
        public bool AchievementBarVertical { get => barVertical; set => SetValue(ref barVertical, value); }
        public double AchievementRingSize { get => ringSize; set => SetValue(ref ringSize, Clamp(value, 28, 12, 200)); }
        public double AchievementRingThickness { get => ringThickness; set => SetValue(ref ringThickness, Clamp(value, 4, 1, 16)); }
        private bool ringPercent = true, customColors, highlightComplete, customTextColor, textBold, showTrophy, trophyOnlyComplete, hideWhenNone, hideWhenComplete, hideText, percentInBar, trackBorder, respectWindowsAnimations = true;
        public bool AchievementRingPercent { get => ringPercent; set => SetValue(ref ringPercent, value); }
        public bool AchievementCustomColors { get => customColors; set => SetValue(ref customColors, value); }
        private string barColor = "#62B6FF", trackColor = "#40FFFFFF", completeColor = "#FFD54F", textColor = "#FFFFFF", gradientColor = "#B388FF";
        public string AchievementBarColor { get => barColor; set => SetValue(ref barColor, Color(value, "#62B6FF")); }
        public string AchievementTrackColor { get => trackColor; set => SetValue(ref trackColor, Color(value, "#40FFFFFF")); }
        public bool AchievementHighlightComplete { get => highlightComplete; set => SetValue(ref highlightComplete, value); }
        public string AchievementCompleteColor { get => completeColor; set => SetValue(ref completeColor, Color(value, "#FFD54F")); }
        public bool AchievementCustomTextColor { get => customTextColor; set => SetValue(ref customTextColor, value); }
        public string AchievementTextColor { get => textColor; set => SetValue(ref textColor, Color(value, "#FFFFFF")); }
        private double textSize, trophySize, segmentGap = 2;
        /// <summary>0 = the size of the text around it.</summary>
        public double AchievementTextSize { get => textSize; set => SetValue(ref textSize, Clamp(value, 0, 0, 72)); }
        public bool AchievementTextBold { get => textBold; set => SetValue(ref textBold, value); }
        public bool ShowAchievementTrophy { get => showTrophy; set => SetValue(ref showTrophy, value); }
        public double AchievementTrophySize { get => trophySize; set => SetValue(ref trophySize, Clamp(value, 0, 0, 64)); }
        public bool AchievementTrophyOnlyComplete { get => trophyOnlyComplete; set => SetValue(ref trophyOnlyComplete, value); }
        public bool AchievementHideWhenNone { get => hideWhenNone; set => SetValue(ref hideWhenNone, value); }
        public bool AchievementHideWhenComplete { get => hideWhenComplete; set => SetValue(ref hideWhenComplete, value); }
        public bool AchievementHideText { get => hideText; set => SetValue(ref hideText, value); }
        private int segments = 10, animationMs = 700;
        public int AchievementSegments { get => segments; set => SetValue(ref segments, Math.Max(2, Math.Min(40, value))); }
        public double AchievementSegmentGap { get => segmentGap; set => SetValue(ref segmentGap, Clamp(value, 2, 0, 12)); }
        private ShelfAchievementFill fill = ShelfAchievementFill.Solid;
        public ShelfAchievementFill AchievementFill { get => fill; set => SetValue(ref fill, value); }
        public string AchievementGradientColor { get => gradientColor; set => SetValue(ref gradientColor, Color(value, "#B388FF")); }
        private ShelfAchievementAnimation animation = ShelfAchievementAnimation.None;
        public ShelfAchievementAnimation AchievementAnimation { get => animation; set => SetValue(ref animation, value); }
        public int AchievementAnimationMs { get => animationMs; set => SetValue(ref animationMs, Math.Max(100, Math.Min(5000, value))); }
        public bool AchievementPercentInBar { get => percentInBar; set => SetValue(ref percentInBar, value); }
        public bool AchievementTrackBorder { get => trackBorder; set => SetValue(ref trackBorder, value); }
        public bool RespectWindowsAnimations { get => respectWindowsAnimations; set => SetValue(ref respectWindowsAnimations, value); }
        [Playnite.SDK.Data.DontSerialize, Newtonsoft.Json.JsonIgnore]
        public bool ProgressFollowsWindowsAnimations => RespectWindowsAnimations;

        // Every writable look option, used to copy a look between widgets ("Use this look...") and from older settings.
        private static readonly PropertyInfo[] Writable = typeof(ProgressLook).GetProperties().Where(p => p.CanRead && p.CanWrite).ToArray();
        /// <summary>Copies every option with the same name and type from another look (a shelf, Featured game settings or a ProgressLook).</summary>
        public void CopyFrom(object source)
        {
            if (source == null) return;
            var type = source.GetType();
            foreach (var target in Writable)
            {
                var from = type.GetProperty(target.Name, BindingFlags.Instance | BindingFlags.Public);
                if (from != null && from.CanRead && from.PropertyType == target.PropertyType) target.SetValue(this, from.GetValue(source));
            }
            if (source is IProgressLook look && !(source is ProgressLook)) RespectWindowsAnimations = look.ProgressFollowsWindowsAnimations;
        }
        /// <summary>Copies this look onto any object with matching option names (used to copy back into shelf settings).</summary>
        public void CopyTo(object target)
        {
            if (target == null) return;
            var type = target.GetType();
            foreach (var from in Writable)
            {
                var to = type.GetProperty(from.Name, BindingFlags.Instance | BindingFlags.Public);
                if (to != null && to.CanWrite && to.PropertyType == from.PropertyType) to.SetValue(target, from.GetValue(this));
            }
        }
        public ProgressLook Clone() { var copy = new ProgressLook(); copy.CopyFrom(this); return copy; }
    }
}
