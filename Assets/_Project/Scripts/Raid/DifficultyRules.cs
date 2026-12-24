using UnityEngine;

namespace Dustline.Raid
{
    // What a difficulty is worth: one row per RaidDifficulty with who stands on a map and how they work together: squads,
    // patrols, camps, alarms, specialists. How hard one enemy hits, aims and shoots and how many are veterans is not here,
    // that goes by map (Enemies.RaidThreat). A map only says which row it is (RaidMap.Difficulty). More enemies shall mean
    // more fights, not one that nobody wins: groups stay small, and whoever is called comes one squad after the other.
    // No column gets easier from row to row (DifficultyRulesTests).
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
            // chance that a small squad of the scene (one or two) has one more man
            public float ExtraMember;

            // squads of the raiders that walk long rounds, on top of the scene
            public int Patrols, PatrolSize;
            // camps of the raiders per raid
            public int CampsMin, CampsMax;
            // guards on top of what the size of a camp brings
            public int CampGuards;
            // share of guards and patrolmen with a job of their own (medic, grenadier, ...), 0..1
            public float Specialists;

            // men in the stronghold of the raiders, their leader included (Raid/Forts); it stands in for one camp
            public int FortMen;
            // at least so many are at home in the houses, those of the scene included (Raid/Indoors)
            public int Indoors;
            // and people live in this share of the houses, 0..1, with no more men in all of them together than this. Whoever
            // is at home beyond Indoors does not count for Most: he rests until somebody comes near (Enemies.EnemySleep).
            public float Homes;
            public int HomeMen;

            // how hard the place of a camp, a patrol or a new arrival counts, 0..1: who comes and which tier (RaidThreat adds to it)
            public float Danger;

            // the alarm of a camp: seconds until it rings, and how many squads hear it from how far. Nobody new comes.
            public float AlarmSeconds;
            public int AlarmSquads;
            public float AlarmReach;

            // dead comrades (Enemies.BodyWatch): from how far somebody sees one, whether his squad comes along and looks where the
            // shot came from, how long they look at each place, and how long they stay wary
            public float BodySight, BodySeconds, WarySeconds;
            public bool BodyWarnsSquad;

            // groups that walk in while the raid is under way (RaidArrivals): how many a raid, how big, seconds before the first
            // one and between two. The only ones who come later; Easy and Medium maps have none.
            public int ArrivalsMin, ArrivalsMax, ArrivalSizeMin, ArrivalSizeMax;
            public float FirstArrival, ArrivalGap;

            // strongholds, camps, patrols, extra men and arrivals stop at this many enemies on the map
            public int Most;
        }

        static readonly Row[] rows =
        {
            new Row
            {
                Label = "Easy", Css = "easy", SentAway = 6, ExtraMember = 0f, Patrols = 0, PatrolSize = 0, CampsMin = 1, CampsMax = 1, CampGuards = 0,
                Specialists = 0f, Danger = 0.1f, AlarmSeconds = 7f, AlarmSquads = 0, AlarmReach = 0f, FortMen = 5, Indoors = 4, Homes = 0.45f, HomeMen = 16, Most = 22,
                BodySight = 8f, BodySeconds = 4f, WarySeconds = 0f, BodyWarnsSquad = false
            },
            new Row
            {
                Label = "Medium", Css = "medium", SentAway = 5, ExtraMember = 0.15f, Patrols = 1, PatrolSize = 2, CampsMin = 2, CampsMax = 2, CampGuards = 0,
                Specialists = 0.3f, Danger = 0.35f, AlarmSeconds = 5.5f, AlarmSquads = 1, AlarmReach = 45f, FortMen = 7, Indoors = 8, Homes = 0.46f, HomeMen = 32, Most = 36,
                BodySight = 11f, BodySeconds = 5f, WarySeconds = 30f, BodyWarnsSquad = true
            },
            new Row
            {
                Label = "Hard", Css = "hard", SentAway = 4, ExtraMember = 0.3f, Patrols = 2, PatrolSize = 2, CampsMin = 2, CampsMax = 3, CampGuards = 1,
                Specialists = 0.5f, Danger = 0.55f, AlarmSeconds = 4.5f, AlarmSquads = 1, AlarmReach = 60f, FortMen = 9, Indoors = 10, Homes = 0.47f, HomeMen = 33, Most = 44,
                BodySight = 14f, BodySeconds = 6f, WarySeconds = 60f, BodyWarnsSquad = true,
                ArrivalsMin = 1, ArrivalsMax = 2, ArrivalSizeMin = 1, ArrivalSizeMax = 3, FirstArrival = 240f, ArrivalGap = 300f
            },
            new Row
            {
                Label = "Very Hard", Css = "veryhard", SentAway = 3, ExtraMember = 0.5f, Patrols = 3, PatrolSize = 3, CampsMin = 3, CampsMax = 3, CampGuards = 1,
                Specialists = 0.7f, Danger = 0.75f, AlarmSeconds = 3.5f, AlarmSquads = 2, AlarmReach = 80f, FortMen = 11, Indoors = 11, Homes = 0.48f, HomeMen = 34, Most = 48,
                BodySight = 17f, BodySeconds = 7f, WarySeconds = 90f, BodyWarnsSquad = true,
                ArrivalsMin = 2, ArrivalsMax = 3, ArrivalSizeMin = 2, ArrivalSizeMax = 4, FirstArrival = 210f, ArrivalGap = 240f
            }
        };

        public static Row Of(RaidDifficulty difficulty) => rows[Mathf.Clamp((int)difficulty, 0, rows.Length - 1)];

        public static Row Of(RaidMap map) => Of(map != null ? map.Difficulty : RaidDifficulty.Easy);

        // "Very Hard", for the player
        public static string Label(this RaidDifficulty difficulty) => Of(difficulty).Label;

        public static string Css(this RaidDifficulty difficulty) => Of(difficulty).Css;

        // The fewest enemies of the scene that stay: the map's own number, or more where the difficulty sends fewer away.
        public static int Fewest(RaidMap map) => map == null ? 0 : Mathf.Min(map.EnemiesMax, Mathf.Max(map.EnemiesMin, map.EnemiesMax - Of(map).SentAway));
    }
}
