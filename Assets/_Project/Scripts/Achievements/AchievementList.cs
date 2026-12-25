using System;
using System.Collections.Generic;
using Dustline.BaseBuilding;
using Dustline.Mastery;
using Dustline.Profile;
using Dustline.Quests;
using Dustline.Save;

namespace Dustline.Achievements
{
    public enum AchievementGroup
    {
        Raids,
        Combat,
        Bosses,
        Exploration,
        Camp,
        Collecting
    }

    // One achievement: a number that only grows, and the goals of its tiers.
    public sealed class Achievement
    {
        // stands in the save, never change it
        public string Id;
        public AchievementGroup Group;
        public string Name;
        // {0} = the goal of the tier
        public string Text;
        // for a goal of 1, where the sentence would read wrong; null = Text
        public string One;
        // Resources/Icons
        public string Icon;
        // bronze, silver, gold; an achievement with fewer has only the first ones
        public int[] Goals;
        // crystals on top of the coins of the last tier
        public int Crystals;
        public Func<GameState, int> Value;

        public int Tiers => Goals.Length;
        public int Coins(int tier) => AchievementList.TierCoins[tier];
        public int CrystalsAt(int tier) => tier == Goals.Length - 1 ? Crystals : 0;
        public string Describe(int tier) => Goals[tier] == 1 && One != null ? One : string.Format(Text, Goals[tier]);
        // for messages: "Way Home II"
        public string TierName(int tier) => Tiers == 1 ? Name : Name + " " + AchievementList.Numerals[tier];
    }

    // All achievements (idea of a tester). Rewards are small on purpose: coins, a few crystals at the very top, no XP and no gear,
    // so the pace of the levels stays as it is (docs/analyse-progression.md, section 9). All tiers together: AchievementTests.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class AchievementList
    {
        public static readonly int[] TierCoins = { 50, 125, 300 };
        public static readonly string[] Numerals = { "I", "II", "III" };

        // extracting with nothing at all is no art
        public const int QuietLoot = 100;

        // Asset names of the bosses, as the codex enters them.
        public static readonly string[] Bosses =
        {
            "Enemy_Warlord", "Enemy_Captain", "Enemy_Reaper", "Enemy_Foreman", "Enemy_Dynamo", "Enemy_Compactor", "Enemy_Switchman",
            "Enemy_Powderman", "Enemy_Dschungelmungel", "Enemy_Bullnuss", "Enemy_Poacher", "Enemy_Lampman", "Enemy_Paulingo"
        };

        static Achievement A(string id, AchievementGroup group, string icon, string name, string text, Func<GameState, int> value, int[] goals, int crystals = 0, string one = null) =>
            new Achievement { Id = id, Group = group, Icon = icon, Name = name, Text = text, One = one, Value = value, Goals = goals, Crystals = crystals };

        static int[] G(params int[] goals) => goals;

        public static readonly Achievement[] All =
        {
            // ----- Raids -----
            A("extract", AchievementGroup.Raids, "raid_extract", "Way Home", "Extract {0} times", s => Since(s, p => p.extractions), G(5, 25, 100)),
            A("streak", AchievementGroup.Raids, "quest_streak", "On a Roll", "Extract {0} times in a row", s => s.AchievementsSave.bestStreak, G(3, 6, 10)),
            A("night", AchievementGroup.Raids, "event_mystery", "Night Shift", "Extract from {0} night raids", s => s.AchievementsSave.nightRuns, G(1, 10, 30), one: "Extract from a night raid"),
            A("best_haul", AchievementGroup.Raids, "raid_loot", "Big Haul", "Bring out loot worth {0} coins in one raid", s => s.Stats.bestLootValue, G(500, 1000, 2000)),
            A("loot_total", AchievementGroup.Raids, "ui_storage", "Supply Line", "Bring out loot worth {0} coins in total", s => Since(s, p => p.lootValue), G(5000, 30000, 150000)),
            A("quiet", AchievementGroup.Raids, "skill_quiet", "Ghost", "{0} times: extract with loot worth 100 coins and no kill", s => s.AchievementsSave.quietRuns, G(1, 5), one: "Extract with loot worth 100 coins and no kill"),
            A("very_hard", AchievementGroup.Raids, "raid_skull", "The Hard Way", "Extract {0} times from Very Hard maps", s => s.AchievementsSave.hardRuns, G(1, 5, 15), 5, "Extract from a Very Hard map"),
            A("level", AchievementGroup.Raids, "ui_level", "Veteran", "Reach level {0}", s => s.Profile.Level, G(5, 12, 25)),

            // ----- Combat -----
            A("kills", AchievementGroup.Combat, "raid_kills", "Dust Settles", "Defeat {0} enemies", s => Since(s, p => p.Kills), G(50, 400, 2000), 5),
            A("raiders", AchievementGroup.Combat, "quest_kill", "Raider Trouble", "Defeat {0} raiders", s => Since(s, p => p.raiderKills), G(25, 250, 1200)),
            A("best_kills", AchievementGroup.Combat, "stat_damage", "Busy Day", "Defeat {0} enemies in one raid", s => s.Stats.bestKills, G(8, 14, 20)),
            A("grenades", AchievementGroup.Combat, "event_danger", "Fire in the Hole", "Throw {0} grenades", s => Since(s, p => p.grenadesThrown), G(10, 60, 250)),
            A("mastery", AchievementGroup.Combat, "slot_weapon", "Trusted Weapon", "Reach mastery {0} with one weapon", BestMastery, G(1, 2, 3), 5),

            // ----- Bosses -----
            A("boss_kills", AchievementGroup.Bosses, "quest_boss", "Boss Hunter", "Defeat {0} bosses", s => Since(s, p => p.bossKills), G(1, 10, 40), one: "Defeat a boss"),
            A("boss_types", AchievementGroup.Bosses, "boss_paulingo", "A Baker's Dozen", "Defeat {0} different bosses", BossTypes, G(3, 7, 13), 10),
            A("boss_home", AchievementGroup.Bosses, "boss_warlord", "Out Alive", "Defeat a boss and extract, {0} times", s => s.AchievementsSave.bossRuns, G(1, 10, 30), one: "Defeat a boss and extract"),
            A("boss_double", AchievementGroup.Bosses, "boss_foreman", "Double Trouble", "Defeat 2 bosses in one raid", s => s.AchievementsSave.doubleBosses, G(1)),

            // ----- Exploration -----
            A("maps", AchievementGroup.Exploration, "quest_visit", "Cartographer", "Extract from {0} different maps", s => s.AchievementsSave.maps.Count, G(3, 6, 11), 10),
            A("exits", AchievementGroup.Exploration, "quest_extract", "Many Ways Out", "Use {0} different exits", s => s.AchievementsSave.exits.Count, G(5, 12, 22)),
            A("doors", AchievementGroup.Exploration, "ui_keyring", "Locksmith", "Open {0} locked rooms with a key", s => s.AchievementsSave.doorsOpened, G(1, 8, 25), one: "Open a locked room with a key"),
            A("crates", AchievementGroup.Exploration, "act_search", "Look Everywhere", "Search {0} crates", s => Since(s, p => p.containersSearched), G(50, 300, 1200)),
            A("bodies", AchievementGroup.Exploration, "quest_search", "Empty Pockets", "Search {0} bodies", s => Since(s, p => p.bodiesSearched), G(40, 300, 1200)),

            // ----- Camp -----
            A("quests", AchievementGroup.Camp, "quest_handin", "Good Neighbor", "Finish {0} quests", QuestsDone, G(5, 30, 100), 5),
            A("building", AchievementGroup.Camp, "ui_build_hammer", "Master Builder", "Upgrade a camp building to level {0}", s => Buildings(s, best: true), G(3, 5, 8), 5),
            A("all_buildings", AchievementGroup.Camp, "cat_buildings", "Solid Ground", "Upgrade storage, container and both forges to level {0}", s => Buildings(s, best: false), G(2, 4, 6)),
            A("craft", AchievementGroup.Camp, "act_craft", "Hot Iron", "Collect {0} finished jobs from the forges", s => s.AchievementsSave.craftJobs, G(5, 40, 150)),
            A("sell", AchievementGroup.Camp, "act_sell", "Trader's Friend", "Earn {0} coins by selling", s => s.AchievementsSave.soldCoins, G(2000, 20000, 100000)),
            A("renown", AchievementGroup.Camp, "ui_flag", "Pillar of the Camp", "Reach renown level {0}", s => s.Renown.Level, G(1, 5, 10)),

            // ----- Collecting -----
            A("codex_items", AchievementGroup.Collecting, "tab_valuables", "Collector", "Find {0} different items for the codex", s => s.CodexSave.items.Count, G(30, 90, 160)),
            A("codex_enemies", AchievementGroup.Collecting, "ui_look", "Know Your Enemy", "Defeat {0} different kinds of enemies", s => s.CodexSave.enemies.Count, G(8, 18, 30)),
            A("blueprints", AchievementGroup.Collecting, "ui_learn", "Bright Mind", "Learn {0} blueprints", s => s.KnownBlueprints.Count, G(1, 4, 8), one: "Learn a blueprint"),
        };

        public static Achievement Find(string id) => Array.Find(All, a => a.Id == id);

        public static List<Achievement> In(AchievementGroup group) => new List<Achievement>(Array.FindAll(All, a => a.Group == group));

        // ----- values -----

        // A statistic without what the tutorial added.
        static int Since(GameState state, Func<PlayerStats, int> number) => Math.Max(0, number(state.Stats) - number(state.AchievementsSave.before));

        static int BestMastery(GameState state)
        {
            int best = 0;
            foreach (SavedWeaponMastery weapon in state.MasterySave.weapons)
                best = Math.Max(best, WeaponMastery.LevelFor(weapon.kills));
            return best;
        }

        static int BossTypes(GameState state)
        {
            int n = 0;
            foreach (string boss in Bosses)
                if (state.CodexSave.enemies.Contains(boss))
                    n++;
            return n;
        }

        static int QuestsDone(GameState state)
        {
            int n = 0;
            foreach (SavedQuest quest in state.QuestsSave.quests)
                if (quest.state == QuestState.Done)
                    n++;
            return n;
        }

        // The level of the best building, or of the lowest one.
        static int Buildings(GameState state, bool best)
        {
            int level = best ? 0 : int.MaxValue;
            foreach (string id in BuildingLevels.Upgradable)
                level = best ? Math.Max(level, state.Buildings.Level(id)) : Math.Min(level, state.Buildings.Level(id));
            return level;
        }
    }
}
