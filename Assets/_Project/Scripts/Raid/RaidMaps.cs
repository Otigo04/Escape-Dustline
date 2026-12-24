namespace Dustline.Raid
{
    public enum RaidDifficulty
    {
        Easy,
        Medium,
        Hard,
        // last, so saved numbers stay valid; shown as "Very Hard" (DifficultyRules)
        VeryHard
    }

    // A place to raid, as shown on the map screen. A map without a scene is only announced.
    public sealed class RaidMap
    {
        public string Id;
        public string Name;
        // the name on the signpost of the world map, at most 14 letters
        public string Short;
        public string Tagline;
        public string Description;
        public RaidDifficulty Difficulty;
        public string Enemies;
        public string Loot;
        public string Boss;
        // null until the map exists
        public string Scene;
        // player level that opens the map, and for the late ones a quest that has to be done as well (RaidMapAccess)
        public int UnlockLevel = 1;
        public string UnlockQuest;
        // place on Resources/UI/world_map.png: 0..1 from the left and from the top (written by tools/blender/make_world_map.py)
        public UnityEngine.Vector2 Pin;
        // the raid clock and its escalation (RaidClock); null = no clock
        public RaidClockSettings Clock;
        // how many enemies stand on the map, the boss included: every raid rolls a number in this range (EnemyRange).
        // 0 = as many as the scene has
        public int EnemiesMin, EnemiesMax;
        // where the raid can start (x, z), one is rolled per raid (RaidSpawns); the first is the player's place in the scene
        public UnityEngine.Vector2[] Spawns = new UnityEngine.Vector2[0];
        // where reinforcements walk in (x, z), snapped to the NavMesh at runtime
        public UnityEngine.Vector2[] ReinforcementSpots = new UnityEngine.Vector2[0];
        // how hard the reinforcements start (EnemyRoster difficulty 0..1), rising with the raid time
        public float ReinforcementDifficulty = 0.3f;

        public bool Available => !string.IsNullOrEmpty(Scene);
    }

    public static class RaidMaps
    {
        // The region all maps lie in. The Dustline is the border strip that runs through it.
        public const string Region = "Haldenmark";
        // the camp on the world map, as RaidMap.Pin
        public static readonly UnityEngine.Vector2 CampPin = new UnityEngine.Vector2(0.0842f, 0.8872f);

        // In the order they unlock, which is also the route drawn on the world map. Plan: docs/karten-plan.md.
        public static readonly RaidMap[] All =
        {
            new RaidMap
            {
                Id = "valeria", Name = "Valeria Village", Short = "Valeria", EnemiesMin = 8, EnemiesMax = 14, UnlockLevel = 1, Pin = new UnityEngine.Vector2(0.0907f, 0.6651f),
                Tagline = "A farm, a chapel and an old guard post",
                Description = "A farming village in the valley, where your truck went off the road. Scavengers by the crash, a farm and a chapel, " +
                              "the ruin with its cellar and an old guard post. The Scrap Warlord keeps a camp at the far end.",
                Difficulty = RaidDifficulty.Easy, Enemies = "Scavengers and a few raiders", Loot = "Common to rare", Boss = "Scrap Warlord",
                Scene = Dustline.Core.SceneNames.Raid,
                Clock = new RaidClockSettings { Minutes = 12f, WaveEvery = 90f, WaveSize = 2, OvertimeEvery = 30f, OvertimeWaveSize = 3, MaxAlive = 8 },
                Spawns = ValeriaLayout.PlayerStarts,
                ReinforcementSpots = ValeriaLayout.ReinforcementSpots,
                ReinforcementDifficulty = 0.2f
            },
            new RaidMap
            {
                Id = "suburbs", Name = "Tungelheim Suburbs", Short = "Suburbs", EnemiesMin = 12, EnemiesMax = 18, UnlockLevel = 4, Pin = new UnityEngine.Vector2(0.2551f, 0.7259f),
                Tagline = "Rows of houses, cars and crossfire",
                Description = "Streets and gardens, a lot of cover and a lot of raiders. Houses you can walk into, a supermarket, a school and a gated block at the far end where the Block Captain sits. " +
                              "Better crates, tougher fights.",
                Difficulty = RaidDifficulty.Medium, Enemies = "Raiders in squads", Loot = "Uncommon to epic", Boss = "Block Captain",
                Scene = Dustline.Core.SceneNames.RaidSuburbs,
                Clock = new RaidClockSettings { Minutes = 20f, WaveEvery = 90f, WaveSize = 3, OvertimeEvery = 30f, OvertimeWaveSize = 4, MaxAlive = 12 },
                Spawns = SuburbsLayout.PlayerStarts,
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
                Id = "fields", Name = "Harvest Fields", Short = "Harvest Fields", EnemiesMin = 13, EnemiesMax = 19, UnlockLevel = 7, Pin = new UnityEngine.Vector2(0.2472f, 0.9293f),
                Tagline = "Tall wheat, silos and a man with a scythe",
                Description = "Open farmland south of the road. The wheat hides you as long as you stay low, and it hides everybody else too. When the dust storm rolls in, nobody sees far.",
                Difficulty = RaidDifficulty.Medium, Enemies = "Scavengers and raider patrols", Loot = "Uncommon to rare", Boss = "The Reaper",
                Scene = Dustline.Core.SceneNames.RaidHarvest,
                Clock = new RaidClockSettings { Minutes = 16f, WaveEvery = 90f, WaveSize = 3, OvertimeEvery = 30f, OvertimeWaveSize = 4, MaxAlive = 11 },
                Spawns = HarvestLayout.PlayerStarts,
                ReinforcementSpots = HarvestLayout.ReinforcementSpots,
                ReinforcementDifficulty = 0.4f
            },
            new RaidMap
            {
                Id = "industrial", Name = "Tungelheim Industrial Zone", Short = "Industrial", EnemiesMin = 16, EnemiesMax = 24, UnlockLevel = 10, Pin = new UnityEngine.Vector2(0.4063f, 0.9012f),
                Tagline = "Factories, rails and the best loot",
                Description = "Rusted factories, a rail yard, a power plant and a smelter that never goes cold. Halls with upper floors, machines that still run " +
                              "and three bosses. Only the best geared come back from here.",
                Difficulty = RaidDifficulty.Hard, Enemies = "Elite raiders, heavy armor", Loot = "Rare to legendary",
                Boss = "The Foreman, The Dynamo, The Compactor",
                Scene = Dustline.Core.SceneNames.RaidIndustrial,
                Clock = new RaidClockSettings { Minutes = 22f, WaveEvery = 90f, WaveSize = 3, OvertimeEvery = 30f, OvertimeWaveSize = 4, MaxAlive = 12 },
                Spawns = IndustrialLayout.PlayerStarts,
                ReinforcementSpots = IndustrialLayout.ReinforcementSpots,
                ReinforcementDifficulty = 0.6f
            },
            new RaidMap
            {
                Id = "depot", Name = "Tungelheim Depot", Short = "Rail Depot", EnemiesMin = 15, EnemiesMax = 21, UnlockLevel = 12, Pin = new UnityEngine.Vector2(0.4129f, 0.6862f),
                Tagline = "Freight trains that still run",
                Description = "The freight yard between the Suburbs and the river. Trains roll through on a timetable: they block your way, cover you, or run you over. The best crates ride on them.",
                Difficulty = RaidDifficulty.Hard, Enemies = "Raiders in squads, guards on the trains", Loot = "Uncommon to epic", Boss = "The Switchman",
                Scene = Dustline.Core.SceneNames.RaidDepot,
                Clock = new RaidClockSettings { Minutes = 18f, WaveEvery = 90f, WaveSize = 3, OvertimeEvery = 30f, OvertimeWaveSize = 4, MaxAlive = 12 },
                Spawns = DepotLayout.PlayerStarts,
                ReinforcementSpots = DepotLayout.ReinforcementSpots,
                ReinforcementDifficulty = 0.5f
            },
            new RaidMap
            {
                Id = "quarry", Name = "Kestrel Quarry", Short = "Quarry", EnemiesMin = 17, EnemiesMax = 24, UnlockLevel = 14, Pin = new UnityEngine.Vector2(0.5733f, 0.9343f),
                Tagline = "A deep pit, one ramp, live charges",
                Description = "Terraces cut into the rock with a single ramp down. Sirens warn before each blast, and each blast opens a new way through the rubble. Whoever holds the rim holds the pit.",
                Difficulty = RaidDifficulty.Hard, Enemies = "Raiders with explosives", Loot = "Rare to epic", Boss = "The Powderman",
                Scene = Dustline.Core.SceneNames.RaidQuarry,
                Clock = new RaidClockSettings { Minutes = 20f, WaveEvery = 90f, WaveSize = 3, OvertimeEvery = 30f, OvertimeWaveSize = 4, MaxAlive = 12 },
                Spawns = QuarryLayout.PlayerStarts,
                ReinforcementSpots = QuarryLayout.ReinforcementSpots,
                ReinforcementDifficulty = 0.55f
            },
            new RaidMap
            {
                Id = "harbor", Name = "Rust Harbor", Short = "Harbor", EnemiesMin = 18, EnemiesMax = 26, UnlockLevel = 15, Pin = new UnityEngine.Vector2(0.5733f, 0.6675f),
                Tagline = "Take the boat, mind the jungle",
                Description = "A harbor around its basin, and the quickest way across is the boat you steer yourself. A freighter with its lamps still on, a street of neon, a village on stilts, a casino that floats. " +
                              "And a forest that came with the bananas. Nobody new comes: what you clear stays clear.",
                Difficulty = RaidDifficulty.Hard, Enemies = "Raiders and elite guards", Loot = "Rare to epic", Boss = "The Dschungelmungel",
                Scene = Dustline.Core.SceneNames.RaidHarbor,
                // no waves, not even when the time is up
                Clock = new RaidClockSettings { Minutes = 22f, Reinforcements = false },
                Spawns = HarborLayout.PlayerStarts
            },
            new RaidMap
            {
                Id = "oldtown", Name = "Old Tungelheim", Short = "Old Town", EnemiesMin = 18, EnemiesMax = 26, UnlockLevel = 17, Pin = new UnityEngine.Vector2(0.4155f, 0.4688f),
                Tagline = "House to house below the town hall",
                Description = "Three towns on top of each other: roofs with bridges and long jumps, flats somebody left in a hurry, a tram tunnel below. " +
                              "While the clock of the town hall strikes, nobody hears your shots. Nobody new comes: what you clear stays clear.",
                Difficulty = RaidDifficulty.Hard, Enemies = "Elite raiders, snipers on the roofs", Loot = "Rare to legendary", Boss = "The Bullnuss",
                Scene = Dustline.Core.SceneNames.RaidOldTown,
                // no waves, not even when the time is up: the storm is all that pushes (StormToll)
                Clock = new RaidClockSettings { Minutes = 22f, Reinforcements = false },
                Spawns = OldTownLayout.PlayerStarts
            },
            new RaidMap
            {
                Id = "forest", Name = "Blackpine Forest", Short = "Blackpine", EnemiesMin = 17, EnemiesMax = 25, UnlockLevel = 18, Pin = new UnityEngine.Vector2(0.2551f, 0.4523f),
                Tagline = "High in the north, where the winter stayed",
                Description = "A cold plateau above the old town, in the shadow of the mountains. Down in the valley the wheat is ripe, up here the snow never left. Footprints show who passed and how long ago. The hunting lodge in the clearing belongs to a man who does not like guests.",
                Difficulty = RaidDifficulty.VeryHard, Enemies = "Hunters, traps, few but deadly", Loot = "Rare to legendary", Boss = "The Poacher",
                Scene = Dustline.Core.SceneNames.RaidForest,
                Clock = new RaidClockSettings { Minutes = 20f, WaveEvery = 90f, WaveSize = 3, OvertimeEvery = 30f, OvertimeWaveSize = 4, MaxAlive = 12 },
                Spawns = ForestLayout.PlayerStarts,
                ReinforcementSpots = ForestLayout.ReinforcementSpots,
                ReinforcementDifficulty = 0.65f
            },
            new RaidMap
            {
                Id = "mine", Name = "Hollow Mine", Short = "Hollow Mine", UnlockLevel = 20, Pin = new UnityEngine.Vector2(0.0934f, 0.4454f),
                Tagline = "Underground, and the lamps are out",
                Description = "Tunnels on three levels below the old headframe. It is dark, so your lamp shows you the way and shows you to everybody else. The lift is the only quick way out.",
                Difficulty = RaidDifficulty.VeryHard, Enemies = "Elite raiders in the dark", Loot = "Epic to legendary", Boss = "The Lampman"
            },
            new RaidMap
            {
                Id = "checkpoint", Name = "Checkpoint Zero", Short = "Checkpoint 0", EnemiesMin = 20, EnemiesMax = 28, UnlockLevel = 22, UnlockQuest = "Q-MAIN-4-03", Pin = new UnityEngine.Vector2(0.2091f, 0.2631f),
                Tagline = "The wall across the Dustline",
                Description = "The old border crossing, now the fortress of the raiders. A walk on top of the wall, searchlights below it, an alarm that locks the gate, and five ways through for whoever looks. " +
                              "Nobody new comes: what you clear stays clear.",
                Difficulty = RaidDifficulty.VeryHard, Enemies = "Elite raiders, turrets, heavy armor", Loot = "Epic to legendary", Boss = "Paulingo",
                Scene = Dustline.Core.SceneNames.RaidCheckpoint,
                // no waves, not even when the time is up
                Clock = new RaidClockSettings { Minutes = 24f, Reinforcements = false },
                Spawns = CheckpointLayout.PlayerStarts
            },
            new RaidMap
            {
                Id = "signal", Name = "Signal Mountain", Short = "Signal Mtn.", UnlockLevel = 25, UnlockQuest = "Q-MAIN-5-02", Pin = new UnityEngine.Vector2(0.526f, 0.2037f),
                Tagline = "The voice that gives the orders",
                Description = "A radio station above the clouds. Every order in Haldenmark was read out here. Switch the transmitters off one by one, while the whole mountain hears you do it.",
                Difficulty = RaidDifficulty.VeryHard, Enemies = "The best the raiders have left", Loot = "Epic to legendary", Boss = "The Announcer"
            },
        };

        public static RaidMap Get(string id) => System.Array.Find(All, m => m.Id == id) ?? All[0];

        // The map of a scene, null for scenes that are no raid map (the tutorial).
        public static RaidMap ForScene(string scene) => string.IsNullOrEmpty(scene) ? null : System.Array.Find(All, m => m.Scene == scene);
    }
}
