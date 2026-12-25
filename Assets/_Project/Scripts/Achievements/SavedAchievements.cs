using System;
using System.Collections.Generic;
using Dustline.Profile;

namespace Dustline.Achievements
{
    // The achievements block of the save file. Plain fields for JsonUtility. Only what no other part of the save knows is
    // counted here; everything else (kills, levels, quests ...) is read where it stands, so it counts for older saves too.
    [Serializable]
    public class SavedAchievements
    {
        public const int CurrentVersion = 1;

        // 0 = a file from before there were achievements (GameState.RestoreAchievements)
        public int version;
        // the statistics at the end of the tutorial: what was done in there does not count
        public PlayerStats before = new PlayerStats();

        // maps extracted from, and the exits used as "<map>:<exit>"
        public List<string> maps = new List<string>();
        public List<string> exits = new List<string>();
        public int nightRuns;
        public int hardRuns;
        // extractions with loot and without a kill
        public int quietRuns;
        // extractions after beating a boss, raids with two bosses beaten
        public int bossRuns;
        public int doubleBosses;
        public int doorsOpened;
        // extractions in a row; deathsSeen: Stats.deaths at the last one, another number means the row is broken
        public int streak;
        public int bestStreak;
        public int deathsSeen;
        // jobs taken out of the forges, coins earned by selling
        public int craftJobs;
        public int soldCoins;

        // paid tiers and tiers the player was told about, both as "<id>:<tier>"
        public List<string> claimed = new List<string>();
        public List<string> told = new List<string>();

        public void Heal()
        {
            before ??= new PlayerStats();
            maps ??= new List<string>();
            exits ??= new List<string>();
            claimed ??= new List<string>();
            told ??= new List<string>();
            maps.RemoveAll(string.IsNullOrEmpty);
            exits.RemoveAll(string.IsNullOrEmpty);
            claimed.RemoveAll(string.IsNullOrEmpty);
            told.RemoveAll(string.IsNullOrEmpty);
        }
    }
}
