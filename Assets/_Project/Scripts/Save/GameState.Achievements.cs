using System;
using Dustline.Achievements;
using Dustline.Profile;

namespace Dustline.Save
{
    // The achievements (Dustline.Achievements.AchievementBook works on this block).
    public partial class GameState
    {
        public SavedAchievements AchievementsSave { get; private set; } = new SavedAchievements { version = SavedAchievements.CurrentVersion };

        // What the statistics say when the tutorial ends was done in it and does not count.
        void LeaveTutorialOutOfAchievements()
        {
            if (!TutorialDone)
                AchievementsSave.before = Stats.Copy();
        }

        // Runs after the statistics. A file from before there were achievements: what it proves counts, only the raid of the
        // tutorial is taken off (the few kills and crates in it are not known any more).
        void RestoreAchievements(SaveData data)
        {
            if (data.achievements != null)
                AchievementsSave = data.achievements;
            AchievementsSave.Heal();
            if (AchievementsSave.version >= SavedAchievements.CurrentVersion)
                return;

            AchievementsSave.version = SavedAchievements.CurrentVersion;
            AchievementsSave.deathsSeen = Stats.deaths;
            if (TutorialDone)
                AchievementsSave.before = new PlayerStats { raids = Math.Min(1, Stats.raids), extractions = Math.Min(1, Stats.extractions) };
        }
    }
}
