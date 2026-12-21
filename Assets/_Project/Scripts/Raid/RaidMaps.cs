namespace Dustline.Raid
{
    public enum RaidDifficulty
    {
        Easy,
        Medium,
        Hard
    }

    // A place to raid, as shown on the map screen. A map without a scene is only announced.
    public sealed class RaidMap
    {
        public string Id;
        public string Name;
        public string Tagline;
        public string Description;
        public RaidDifficulty Difficulty;
        public string Enemies;
        public string Loot;
        public string Boss;
        // null until the map exists
        public string Scene;
        public string UnlockText = "";
        // the raid clock and its escalation (RaidClock); null = no clock
        public RaidClockSettings Clock;
        // where reinforcements walk in (x, z), snapped to the NavMesh at runtime
        public UnityEngine.Vector2[] ReinforcementSpots = new UnityEngine.Vector2[0];
        // how hard the reinforcements start (EnemyRoster difficulty 0..1), rising with the raid time
        public float ReinforcementDifficulty = 0.3f;

        public bool Available => !string.IsNullOrEmpty(Scene);
    }

    public static class RaidMaps
    {
        public static readonly RaidMap[] All =
        {
            new RaidMap
            {
                Id = "valeria", Name = "Valeria Village", Tagline = "A farm, a chapel and an old guard post",
                Description = "A farming village in the valley, where your truck went off the road. Scavengers by the crash, a farm and a chapel, " +
                              "the ruin with its cellar and an old guard post. The Scrap Warlord keeps a camp at the far end.",
                Difficulty = RaidDifficulty.Easy, Enemies = "Scavengers and a few raiders", Loot = "Common to rare", Boss = "Scrap Warlord",
                Scene = Dustline.Core.SceneNames.Raid,
                Clock = new RaidClockSettings { Minutes = 12f, WaveEvery = 90f, WaveSize = 2, OvertimeEvery = 30f, OvertimeWaveSize = 3, MaxAlive = 8 },
                ReinforcementSpots = ValeriaLayout.ReinforcementSpots,
                ReinforcementDifficulty = 0.2f
            },
            new RaidMap
            {
                Id = "suburbs", Name = "Tungelheim Suburbs", Tagline = "Rows of houses, cars and crossfire",
                Description = "Streets and gardens, a lot of cover and a lot of raiders. Houses you can walk into, a supermarket, a school and a gated block at the far end where the Block Captain sits. " +
                              "Better crates, tougher fights.",
                Difficulty = RaidDifficulty.Medium, Enemies = "Raiders in squads", Loot = "Uncommon to epic", Boss = "Block Captain",
                Scene = Dustline.Core.SceneNames.RaidSuburbs,
                Clock = new RaidClockSettings { Minutes = 20f, WaveEvery = 90f, WaveSize = 3, OvertimeEvery = 30f, OvertimeWaveSize = 4, MaxAlive = 12 },
                // the ends of the streets and the edge of the park, the school and the heights, away from the start
                ReinforcementDifficulty = 0.45f,
                ReinforcementSpots = new[]
                {
                    new UnityEngine.Vector2(-62f, 36f), new UnityEngine.Vector2(66f, -28f), new UnityEngine.Vector2(-10f, -70f),
                    new UnityEngine.Vector2(66f, 0f), new UnityEngine.Vector2(-4f, 64f), new UnityEngine.Vector2(72f, 60f)
                }
            },
            new RaidMap
            {
                Id = "industrial", Name = "Tungelheim Industrial Zone", Tagline = "Factories, rails and the best loot",
                Description = "Rusted factories, a rail yard, a power plant and a smelter that never goes cold. Halls with upper floors, machines that still run " +
                              "and three bosses. Only the best geared come back from here.",
                Difficulty = RaidDifficulty.Hard, Enemies = "Elite raiders, heavy armor", Loot = "Rare to legendary",
                Boss = "The Foreman, The Dynamo, The Compactor",
                Scene = Dustline.Core.SceneNames.RaidIndustrial,
                Clock = new RaidClockSettings { Minutes = 22f, WaveEvery = 90f, WaveSize = 3, OvertimeEvery = 30f, OvertimeWaveSize = 4, MaxAlive = 12 },
                ReinforcementSpots = IndustrialLayout.ReinforcementSpots,
                ReinforcementDifficulty = 0.6f
            },
        };

        public static RaidMap Get(string id) => System.Array.Find(All, m => m.Id == id) ?? All[0];

        // The map of a scene, null for scenes that are no raid map (the tutorial).
        public static RaidMap ForScene(string scene) => string.IsNullOrEmpty(scene) ? null : System.Array.Find(All, m => m.Scene == scene);
    }
}
