namespace Dustline.Raid
{
    public enum RaidDifficulty
    {
        Easy,
        Medium,
        Hard
    }

    // A place to raid, as shown on the map screen. The first two exist as scenes; the others are announced.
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

        public bool Available => !string.IsNullOrEmpty(Scene);
    }

    public static class RaidMaps
    {
        public static readonly RaidMap[] All =
        {
            new RaidMap
            {
                Id = "valeria", Name = "Valeria Village", Tagline = "Farms, a ruin and an old guard post",
                Description = "A quiet village the raiders have not finished picking clean. Narrow lanes, a few ruins and a trail of crates. " +
                              "Good ground to learn the dust. The Scrap Warlord keeps a camp at the far end.",
                Difficulty = RaidDifficulty.Easy, Enemies = "Scavengers and a few raiders", Loot = "Common to rare", Boss = "Scrap Warlord",
                Scene = Dustline.Core.SceneNames.Raid
            },
            new RaidMap
            {
                Id = "suburbs", Name = "Tungelheim Suburbs", Tagline = "Rows of houses, cars and crossfire",
                Description = "Streets and gardens, a lot of cover and a lot of raiders. Houses you can walk into, a supermarket, a school and a gated block at the far end where the Block Captain sits. " +
                              "Better crates, tougher fights.",
                Difficulty = RaidDifficulty.Medium, Enemies = "Raiders in squads", Loot = "Uncommon to epic", Boss = "Block Captain",
                Scene = Dustline.Core.SceneNames.RaidSuburbs
            },
            new RaidMap
            {
                Id = "industrial", Name = "Tungelheim Industrial Zone", Tagline = "Factories, rails and the best loot",
                Description = "Rusted factories, a rail yard and a lot of noise. Only the best geared come back from here. Not on the map yet.",
                Difficulty = RaidDifficulty.Hard, Enemies = "Elite raiders, heavy armor", Loot = "Rare to legendary", Boss = "The Foreman",
                UnlockText = "Coming soon"
            },
        };

        public static RaidMap Get(string id) => System.Array.Find(All, m => m.Id == id) ?? All[0];
    }
}
