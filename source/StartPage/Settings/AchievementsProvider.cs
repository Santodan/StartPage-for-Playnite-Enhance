using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LandingPage.Settings
{
    public enum AchievementsProvider
    {
        SuccessStory,
        PlayniteAchievements,
    }

    // Step 25.5: where a widget reads its achievements: the provider chosen in the StartPage settings, or a specific one.
    public enum AchievementDataSource
    {
        StartPageSetting,
        SuccessStory,
        PlayniteAchievements,
    }

    public static class AchievementSources
    {
        public static AchievementsProvider Resolve(AchievementDataSource source)
            => source == AchievementDataSource.SuccessStory ? AchievementsProvider.SuccessStory
             : source == AchievementDataSource.PlayniteAchievements ? AchievementsProvider.PlayniteAchievements
             : LandingPageExtension.Instance?.Settings?.SelectedAchievementsProvider ?? AchievementsProvider.SuccessStory;
    }
}
