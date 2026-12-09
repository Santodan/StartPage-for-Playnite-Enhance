using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Media;

namespace LandingPage.Settings
{
    // Step 25.5: rarity tiers and trophy types are "levels". Each level has its own name, color, badge (shape and fill) and can be
    // hidden. The badges follow Playnite Achievements: Common bronze triangle, Uncommon silver diamond, Rare gold pentagon,
    // Ultra rare platinum hexagon, Unknown slate hexagon, and a trophy for Bronze/Silver/Gold/Platinum.
    public enum AchievementLevel { UltraRare, Rare, Uncommon, Common, UnknownRarity, Platinum, Gold, Silver, Bronze }
    /// <summary>What colors an achievement (and picks its badge): its trophy type when it has one, its rarity, or only one of them.</summary>
    public enum AchievementColorSource { Automatic, Rarity, TrophyType }
    public enum AchievementBadgeShape { Automatic, Triangle, Diamond, Pentagon, Hexagon, Trophy, Star, Circle }
    public enum AchievementBadgeFill { Automatic, Bronze, Silver, Gold, Platinum, Rainbow, Slate, LevelColor }

    public sealed class AchievementLevelStyle : ObservableObjectExt
    {
        private string name = string.Empty, color = "#FFFFFF";
        private bool show = true;
        private AchievementBadgeShape badge;
        private AchievementBadgeFill badgeFill;
        /// <summary>Text shown for this level (empty = the default name).</summary>
        public string Name { get => name; set => SetValue(ref name, value ?? string.Empty); }
        public string Color { get => color; set { try { SetValue(ref color, ((System.Windows.Media.Color)ColorConverter.ConvertFromString(value)).ToString()); } catch { } } }
        /// <summary>False hides achievements of this level.</summary>
        public bool Show { get => show; set => SetValue(ref show, value); }
        public AchievementBadgeShape Badge { get => badge; set => SetValue(ref badge, value); }
        public AchievementBadgeFill BadgeFill { get => badgeFill; set => SetValue(ref badgeFill, value); }
    }

    public static class AchievementLevels
    {
        public static readonly AchievementLevel[] RarityLevels = { AchievementLevel.UltraRare, AchievementLevel.Rare, AchievementLevel.Uncommon, AchievementLevel.Common, AchievementLevel.UnknownRarity };
        public static readonly AchievementLevel[] TrophyLevels = { AchievementLevel.Platinum, AchievementLevel.Gold, AchievementLevel.Silver, AchievementLevel.Bronze };
        public static readonly AchievementLevel[] All = RarityLevels.Concat(TrophyLevels).ToArray();

        public static string DefaultName(AchievementLevel level) => level == AchievementLevel.UltraRare ? "Ultra rare" : level == AchievementLevel.UnknownRarity ? "Unknown rarity" : level.ToString();
        public static string DefaultColor(AchievementLevel level)
        {
            switch (level)
            {
                case AchievementLevel.UltraRare: return "#FF4FC3F7";
                case AchievementLevel.Rare: return "#FFFFC83D";
                case AchievementLevel.Uncommon: return "#FFC0C8D2";
                case AchievementLevel.Common: return "#FFCD7F32";
                case AchievementLevel.Platinum: return "#FF9FD8FF";
                case AchievementLevel.Gold: return "#FFFFC83D";
                case AchievementLevel.Silver: return "#FFC0C8D2";
                case AchievementLevel.Bronze: return "#FFCD7F32";
                default: return "#FF8A939F";
            }
        }
        public static AchievementBadgeShape DefaultShape(AchievementLevel level)
        {
            switch (level)
            {
                case AchievementLevel.Common: return AchievementBadgeShape.Triangle;
                case AchievementLevel.Uncommon: return AchievementBadgeShape.Diamond;
                case AchievementLevel.Rare: return AchievementBadgeShape.Pentagon;
                case AchievementLevel.UltraRare: case AchievementLevel.UnknownRarity: return AchievementBadgeShape.Hexagon;
                default: return AchievementBadgeShape.Trophy;
            }
        }
        public static AchievementBadgeFill DefaultFill(AchievementLevel level)
        {
            switch (level)
            {
                case AchievementLevel.Common: case AchievementLevel.Bronze: return AchievementBadgeFill.Bronze;
                case AchievementLevel.Uncommon: case AchievementLevel.Silver: return AchievementBadgeFill.Silver;
                case AchievementLevel.Rare: case AchievementLevel.Gold: return AchievementBadgeFill.Gold;
                case AchievementLevel.UltraRare: case AchievementLevel.Platinum: return AchievementBadgeFill.Platinum;
                default: return AchievementBadgeFill.Slate;
            }
        }
        public static AchievementLevelStyle CreateDefault(AchievementLevel level) => new AchievementLevelStyle { Color = DefaultColor(level) };
        public static Dictionary<string, AchievementLevelStyle> CreateDefaults() => All.ToDictionary(level => level.ToString(), CreateDefault);

        public static AchievementLevel FromTier(AchievementRarityTier tier) => tier == AchievementRarityTier.UltraRare ? AchievementLevel.UltraRare
            : tier == AchievementRarityTier.Rare ? AchievementLevel.Rare : tier == AchievementRarityTier.Uncommon ? AchievementLevel.Uncommon
            : tier == AchievementRarityTier.Common ? AchievementLevel.Common : AchievementLevel.UnknownRarity;
        /// <summary>The trophy Playnite Achievements shows for an achievement without a trophy type: Ultra rare platinum, Rare gold,
        /// Uncommon silver, otherwise bronze.</summary>
        public static AchievementLevel TrophyForTier(AchievementRarityTier tier) => tier == AchievementRarityTier.UltraRare ? AchievementLevel.Platinum
            : tier == AchievementRarityTier.Rare ? AchievementLevel.Gold : tier == AchievementRarityTier.Uncommon ? AchievementLevel.Silver : AchievementLevel.Bronze;
        /// <summary>Bronze, Silver, Gold or Platinum from a provider's trophy type; null for none or an unknown value.</summary>
        public static AchievementLevel? FromTrophy(string trophyType)
        {
            switch ((trophyType ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "platinum": case "p": return AchievementLevel.Platinum;
                case "gold": case "g": return AchievementLevel.Gold;
                case "silver": case "s": return AchievementLevel.Silver;
                case "bronze": case "b": return AchievementLevel.Bronze;
                default: return null;
            }
        }
    }
}
