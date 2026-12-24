using UnityEngine;

namespace Dustline.Raid
{
    // What a difficulty is worth: one row per RaidDifficulty, everything that makes a map harder than the next one in one
    // place (names, tiers, squads, patrols, camps, alarms). A map only says which row it is (RaidMap.Difficulty). Every
    // column gets harder from row to row (DifficultyRulesTests).
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class DifficultyRules
    {
        public sealed class Row
        {
            // on the map screen, and the last part of its USS classes (wm-veryhard)
            public string Label;
            public string Css;

            // of the enemies in the scene at most so many are sent away before the raid (EnemyRange)
            public int SentAway;
            // added to the difficulty of a squad's spot when veterans and champions are rolled (SquadTiers)
            public float TierBonus;
            // chance that a squad of the scene has one more man
            public float ExtraMember;

            // squads of the raiders that walk long rounds, on top of the scene
            public int Patrols, PatrolSize;
            // camps of the raiders per raid
            public int CampsMin, CampsMax;
            // guards on top of what the size of a camp brings
            public int CampGuards;
            // share of guards and patrolmen with a job of their own (medic, grenadier, ...), 0..1
            public float Specialists;

            // the alarm of a camp: seconds until it rings, and how many squads hear it from how far. Nobody new comes.
            public float AlarmSeconds;
            public int AlarmSquads;
            public float AlarmReach;

            // camps, patrols and extra men stop at this many enemies on the map
            public int Most;
        }

        static readonly Row[] rows =
        {
            new Row
            {
                Label = "Easy", Css = "easy", SentAway = 6, TierBonus = 0f, ExtraMember = 0f, Patrols = 0, PatrolSize = 0, CampsMin = 1, CampsMax = 1, CampGuards = 0,
                Specialists = 0f, AlarmSeconds = 7f, AlarmSquads = 0, AlarmReach = 0f, Most = 17
            },
            new Row
            {
                Label = "Medium", Css = "medium", SentAway = 5, TierBonus = 0.08f, ExtraMember = 0.15f, Patrols = 1, PatrolSize = 2, CampsMin = 1, CampsMax = 2, CampGuards = 0,
                Specialists = 0.3f, AlarmSeconds = 5.5f, AlarmSquads = 1, AlarmReach = 45f, Most = 30
            },
            new Row
            {
                Label = "Hard", Css = "hard", SentAway = 4, TierBonus = 0.18f, ExtraMember = 0.3f, Patrols = 2, PatrolSize = 2, CampsMin = 2, CampsMax = 3, CampGuards = 1,
                Specialists = 0.5f, AlarmSeconds = 4.5f, AlarmSquads = 2, AlarmReach = 60f, Most = 40
            },
            new Row
            {
                Label = "Very Hard", Css = "veryhard", SentAway = 3, TierBonus = 0.32f, ExtraMember = 0.5f, Patrols = 3, PatrolSize = 3, CampsMin = 3, CampsMax = 3, CampGuards = 2,
                Specialists = 0.7f, AlarmSeconds = 3.5f, AlarmSquads = 3, AlarmReach = 80f, Most = 48
            }
        };

        public static Row Of(RaidDifficulty difficulty) => rows[Mathf.Clamp((int)difficulty, 0, rows.Length - 1)];

        public static Row Of(RaidMap map) => Of(map != null ? map.Difficulty : RaidDifficulty.Easy);

        // "Very Hard", for the player
        public static string Label(this RaidDifficulty difficulty) => Of(difficulty).Label;

        public static string Css(this RaidDifficulty difficulty) => Of(difficulty).Css;

        // The fewest enemies of the scene that stay: the map's own number, or more where the difficulty sends fewer away.
        public static int Fewest(RaidMap map) => map == null ? 0 : Mathf.Min(map.EnemiesMax, Mathf.Max(map.EnemiesMin, map.EnemiesMax - Of(map).SentAway));

        // For SquadTiers. 0 in a scene that is no raid map, in the arena and for beginners in Valeria.
        public static float TierBonus(string scene)
        {
            RaidMap map = Cheats.ArenaSession.Active ? null : RaidMaps.ForScene(scene);
            return map == null ? 0f : Of(map).TierBonus;
        }
    }
}
