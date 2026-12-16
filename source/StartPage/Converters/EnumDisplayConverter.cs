using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace LandingPage.Converters
{
    // Shows enum values as readable text in drop-downs built from Enum.GetValues ("ProgressDescending" ->
    // "Most progress first"); values without an override get their words split ("LastPlayed" -> "Last played").
    public class EnumDisplayConverter : IValueConverter
    {
        private static readonly Dictionary<string, string> names = new Dictionary<string, string>
        {
            ["AchievementGameOrder.ProgressDescending"] = "Most progress first",
            ["ShortcutKind.File"] = "File (open with its app)",
            ["ShortcutKind.Command"] = "Link or command (steam://, ms-settings:)",
            ["ShortcutLayout.Wrap"] = "Wrap (as many per row as fit)",
            ["ShortcutLayout.Horizontal"] = "One row",
            ["ShortcutLayout.Vertical"] = "One column",
            ["ShortcutLayout.Grid"] = "Launcher grid (fixed columns)",
            ["ShortcutHover.Theme"] = "Theme highlight only",
            ["ShortcutHover.Grow"] = "Grow",
            ["ShortcutHover.Lift"] = "Lift",
            ["ShortcutHover.Glow"] = "Glow",
            ["ShortcutGameArt.Icon"] = "Game icon",
            ["ShortcutGameArt.Cover"] = "Cover",
            ["ShortcutGameArt.Background"] = "Background image",
            ["AchievementGameOrder.RemainingAscending"] = "Fewest remaining first",
            ["AchievementGameOrder.Name"] = "Name (A to Z)",
            ["AchievementGameOrder.LastPlayed"] = "Recently played first",
            ["AchievementListOrder.ProviderOrder"] = "Provider order",
            ["AchievementListOrder.Name"] = "Name (A to Z)",
            ["AchievementListOrder.RecentUnlock"] = "Recently unlocked first",
            ["AchievementListOrder.LockedFirst"] = "Locked first",
            ["AchievementListOrder.UnlockedFirst"] = "Unlocked first",
            ["AchievementGoalSource.PinnedGames"] = "Pinned games",
            ["AchievementGoalSource.DashboardDefault"] = "Dashboard default",
            ["FeaturedGameSource.DashboardDefault"] = "Dashboard default",
            ["AchievementGoalSource.SelectedGame"] = "Selected game",
            ["AchievementGoalSource.HoveredGame"] = "Game under the mouse",
            ["AchievementGoalSource.HoveredOrSelectedGame"] = "Game under the mouse, else the selected game",
            ["AchievementProgressStyle.Both"] = "Bar and ring",
            ["AchievementTextRole.GameName"] = "Game name",
            ["AchievementTextRole.UnlockState"] = "Unlocked / locked",
            ["AchievementTextRole.UnlockDate"] = "Unlock date",
            ["AchievementTextRole.GroupTitle"] = "Group title",
            // Step 25.5: rarity, timelines and more orders.
            ["AchievementGameOrder.ProgressAscending"] = "Least progress first",
            ["AchievementGameOrder.MostAchievements"] = "Most achievements first",
            ["AchievementGameOrder.MostRemaining"] = "Most remaining first",
            ["AchievementListOrder.RarestFirst"] = "Rarest first",
            ["AchievementListOrder.MostCommonFirst"] = "Most common first",
            ["AchievementListOrder.OldestUnlock"] = "Oldest unlock first (timeline)",
            ["AchievementListOrder.ClosestToUnlock"] = "Closest to unlocking first (progress)",
            ["AchievementLevel.UltraRare"] = "Ultra rare",
            ["AchievementLevel.UnknownRarity"] = "Unknown rarity",
            ["AchievementColorSource.Automatic"] = "Automatic (trophy type, else rarity)",
            ["AchievementColorSource.Rarity"] = "Rarity only",
            ["AchievementColorSource.TrophyType"] = "Trophy type (else rarity)",
            ["AchievementBadgeShape.Automatic"] = "Automatic (Playnite Achievements style)",
            ["AchievementBadgeFill.Automatic"] = "Automatic (Playnite Achievements style)",
            ["AchievementBadgeFill.LevelColor"] = "The level's color",
            ["AchievementListGrouping.None"] = "No groups",
            ["AchievementListGrouping.UnlockState"] = "Unlocked / locked",
            ["AchievementListGrouping.Rarity"] = "Rarity",
            ["AchievementListGrouping.UnlockMonth"] = "Unlock month (timeline)",
            ["AchievementListGrouping.UnlockDay"] = "Unlock day (timeline)",
            ["AchievementRarityFormat.TierAndPercent"] = "Rarity and percent (Rare, 7.5%)",
            ["AchievementRarityFormat.Percent"] = "Percent only (7.5%)",
            ["AchievementRarityFormat.Tier"] = "Rarity only (Rare)",
            ["AchievementClickAction.SelectGame"] = "Select the game in the library",
            ["AchievementClickAction.StartGame"] = "Start the game",
            ["AchievementClickAction.None"] = "Nothing",
            ["AchievementTextRole.Rarity"] = "Rarity and points",
            ["AchievementDataSource.StartPageSetting"] = "StartPage setting (default)",
            ["AchievementDataSource.SuccessStory"] = "SuccessStory",
            ["AchievementDataSource.PlayniteAchievements"] = "Playnite Achievements",
            ["ProgressSideArrangement.Automatic"] = "Automatic (wrap when narrow)",
            ["ProgressSideArrangement.Row"] = "In one row (trophy, ring, text, bar)",
            ["ProgressSideArrangement.Stacked"] = "Stacked (one above the other)",
            ["ProgressSideAlignment.Center"] = "Middle",
        };

        public static string Display(object value)
        {
            if (value == null) return string.Empty;
            if (!(value is Enum)) return value.ToString();
            if (names.TryGetValue(value.GetType().Name + "." + value, out var name)) return name;
            var text = value.ToString();
            // Enums with [Description] (shelf progress styles and positions) show their description.
            var description = value.GetType().GetField(text)?.GetCustomAttributes(typeof(System.ComponentModel.DescriptionAttribute), false);
            if (description != null && description.Length > 0) return ((System.ComponentModel.DescriptionAttribute)description[0]).Description;
            var builder = new StringBuilder();
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (i > 0 && char.IsUpper(c) && !char.IsUpper(text[i - 1])) builder.Append(' ').Append(char.ToLowerInvariant(c));
                else builder.Append(c);
            }
            return builder.ToString();
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => Display(value);
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;

        private static DataTemplate template;
        // Item template for ComboBoxes whose items are enum values.
        public static DataTemplate Template
        {
            get
            {
                if (template != null) return template;
                var text = new FrameworkElementFactory(typeof(TextBlock));
                text.SetBinding(TextBlock.TextProperty, new Binding { Converter = new EnumDisplayConverter() });
                template = new DataTemplate { VisualTree = text };
                template.Seal();
                return template;
            }
        }
    }
}
