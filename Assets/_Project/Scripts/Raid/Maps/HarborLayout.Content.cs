using System.Collections.Generic;
using Dustline.Enemies;
using UnityEngine;
using Member = Dustline.Raid.SuburbsLayout.Member;

namespace Dustline.Raid
{
    // Rust Harbor, who waits there and what there is to find. Everybody is there from the start, nobody comes later: what is
    // cleared stays cleared. A raid takes away some of these squads or some of their members (EnemyRange), so nothing here
    // may need a certain squad. The north of the stilt village, the west of the beach and the north of Anchor Street are quiet,
    // the grove belongs to The Dschungelmungel alone.
    // Scenes and small things are in HarborDressing, what lies about in the houses in HarborRooms.
    public static partial class HarborLayout
    {
        static Member M(string prefab, int count = 1) => new Member(prefab, count);

        // ----- people -----

        // 26 with the boss, of which a raid keeps 18 to 26.
        static Squad[] ownSquads;
        public static Squad[] Squads => ownSquads ??= new Squad[]
        {
            // the north shore: who guards what is left of the fish
            new Squad("eel_thieves", HarborZone.StiltVillage, -90f, 61f, 0, false, M(EnemyRoster.Scavenger), M(EnemyRoster.Raider)).Camp(),
            new Squad("mole_watch", HarborZone.Lighthouse, -80f, 19f, 0, false, M(EnemyRoster.Rifleman)),
            new Squad("auctioneers", HarborZone.FishMarket, -46f, 45f, 0, false, M(EnemyRoster.Raider), M(EnemyRoster.Shotgunner)),
            new Squad("quay_round", HarborZone.FishMarket, -28f, 18.6f, 0, false, M(EnemyRoster.Rifleman)).Patrol(-28f, 18.6f, -58f, 18.6f, -28f, 18.6f, 2f, 18.4f),
            new Squad("sailors", HarborZone.AnchorStreet, 4.6f, 47f, 0, false, M(EnemyRoster.Raider), M(EnemyRoster.Stormer)).Patrol(4.6f, 47f, 5.4f, 32f, 4.6f, 47f, 5f, 59f),

            // the east shore: heavy armour before the aquarium, eyes over Boxtown
            new Squad("aquarium_door", HarborZone.Aquarium, 65f, 48f, 0, false, M(EnemyRoster.Tank), M(EnemyRoster.Rifleman)),
            new Squad("tank_cleaner", HarborZone.Aquarium, 65f, 64f, 0, false, M(EnemyRoster.Stormer)),
            new Squad("box_players", HarborZone.Boxtown, 62f, 22f, 0, false, M(EnemyRoster.Raider), M(EnemyRoster.Bomber)).Camp(),
            Marksman(1),

            // the freighter from the hold to the bridge, and the few hard men of the casino
            Marksman(0),
            new Squad("hold_sleeper", HarborZone.Freighter, -20f, -26f, 0, false, M(EnemyRoster.Stormer)),
            new Squad("helmsman", HarborZone.Freighter, 12f, -26f, 2, false, M(EnemyRoster.Rifleman)),
            new Squad("house_rules", HarborZone.Barge, -29f, -2f, 0, false, M(EnemyRoster.Tank), M(EnemyRoster.Shotgunner)),

            // the south shore
            new Squad("welders", HarborZone.Shipyard, -30f, -53f, 0, false, M(EnemyRoster.Bomber)).Camp(),
            new Squad("cutters", HarborZone.CuttersBeach, -77f, -70f, 0, false, M(EnemyRoster.Shotgunner)),
            new Squad("night_shift", HarborZone.FishFactory, 12f, -70f, 0, false, M(EnemyRoster.Stormer), M(EnemyRoster.Bomber)),
            new Squad("fruit_pickers", HarborZone.Jungle, 42f, -72f, 0, false, M(EnemyRoster.Raider)),
            new Squad("tree_guest", HarborZone.Jungle, 44f, -42f, 0, false, M(EnemyRoster.Shotgunner)),

            new Squad("dschungelmungel", HarborZone.BossGrove, HarborPlan.BossHome.x, HarborPlan.BossHome.z, 0, true, M(EnemyRoster.Dschungelmungel)),
        };

        static Squad Marksman(int number)
        {
            Sniper post = Snipers[number];
            return new Squad("eye_" + post.Id, ZoneAt(post.Position), post.Position.x, post.Position.z, LevelOf(post.Position), false, M(EnemyRoster.Marksman));
        }

        // Every raid finds the same place. What changes is who is there (EnemyRange), the events and what the crates hold.
        public static readonly MapVariant[] Variants = new MapVariant[0];

        // ----- what stands -----

        static Prop[] ownProps;
        public static Prop[] Props => ownProps ??= new List<Prop>(HarborDressing.AllProps()).ToArray();

        // ----- loot -----

        static ContainerSpot C(string model, float x, float z, float yaw = 0f, int level = 0) => new ContainerSpot(model, ZoneAt(At(x, z, level)), x, z, level, yaw);

        // Around every start much of it lies where nobody stands: suitcases, tool boxes. The good things are in the freighter, in
        // the casino, in the aquarium and in the jungle. The lid opens to the north at yaw 0; against a wall: south 0, west 90,
        // north 180, east 270.
        static ContainerSpot[] ownContainers;
        public static ContainerSpot[] Containers => ownContainers ??= new ContainerSpot[]
        {
            // the village on stilts: one thing in each hut, and what stands on the walks
            C("Suitcase", -102.9f, 51.9f, 180f), C("MedicalBox", -86.3f, 52f, 180f), C("Footlocker", -73.9f, 52f, 180f), C("Toolbox", -103f, 61.8f, 270f), C("SupplyCrate", -101.7f, 70.8f, 270f),
            C("Suitcase", -71.8f, 61f, 270f), C("AmmoCan", -72.6f, 70.2f, 270f), C("Footlocker", -84.5f, 73f, 180f), C("DuffelBag", -99.9f, 84f, 180f), C("WeaponCase", -84.2f, 84f, 180f), C("Toolbox", -74.5f, 84f, 180f),
            C("Toolbox", -109.4f, 91.4f, 180f), C("Suitcase", -85.2f, 87f, 270f), C("Footlocker", -109.3f, 55f, 90f), C("ScrapPile", -77.8f, 72.8f, 270f), C("DuffelBag", -84.1f, 62.3f, 270f),
            // the mole and the lighthouse
            C("Toolbox", -73.4f, 22.8f, 180f), C("AmmoCan", -67.4f, 15.4f), C("Footlocker", -105.6f, 21f, 90f), C("SupplyCrate", -105f, 21f, 90f, 1), C("WeaponCase", -101f, 21.6f, 180f, 2),
            // the market
            C("SupplyCrate", -57f, 53f, 90f), C("Footlocker", -45f, 53.6f, 180f), C("MedicalBox", -36f, 40f, 0f), C("WeaponCase", -29f, 53.4f, 180f), C("Toolbox", -57f, 39f, 90f), C("AmmoCan", -29f, 40f, 270f),
            C("Suitcase", -52.6f, 33.4f, 20f), C("DuffelBag", -27.4f, 33.6f, 200f), C("Toolbox", -64f, 26.6f, 90f), C("ScrapPile", -21.6f, 46.4f, 270f),
            C("SupplyCrate", -59f, 74.2f, 90f), C("Footlocker", -54.9f, 74.4f, 270f), C("Toolbox", -36.2f, 76f, 90f), C("DuffelBag", -30.2f, 76f, 180f),
            C("Suitcase", -50.5f, 90.8f, 30f), C("Toolbox", -39.8f, 82.6f, 200f), C("ScrapPile", -52.6f, 59.4f), C("WeaponCase", -63.6f, 85f, 90f), C("Footlocker", -21.8f, 70f, 270f), C("AmmoCan", -31.4f, 91.4f, 180f),
            // Anchor Street: what sailors left as a deposit
            C("Suitcase", -8.1f, 39.8f, 90f), C("MedicalBox", -2.9f, 40f, 180f), C("DuffelBag", -8.1f, 54.7f, 90f), C("Suitcase", -3.2f, 55f, 180f), C("SupplyCrate", 14.5f, 47.2f, 270f), C("Footlocker", 20.6f, 40.5f, 270f),
            C("ArmoredCrate", 15.8f, 57.4f, 270f), C("WeaponCase", 13.2f, 52.8f, 0f), C("Suitcase", 20f, 72f, 270f), C("Suitcase", 14.2f, 61f, 0f), C("DuffelBag", 21f, 62.2f, 270f), C("MedicalBox", 16f, 88.2f, 270f), C("SupplyCrate", 8f, 88.2f, 90f),
            C("SupplyCrate", 34.9f, 82f, 180f), C("Toolbox", 24.2f, 83f, 180f), C("ControlCabinet", 33.5f, 51.4f, 270f), C("WeaponCase", 28.8f, 51.6f, 180f),
            C("Toolbox", -18.6f, 28f, 90f), C("Suitcase", -14f, 66.3f, 40f), C("Footlocker", 22.7f, 91.8f, 180f), C("AmmoCan", -18.4f, 92.6f, 0f), C("ScrapPile", 35.6f, 60f, 270f), C("DuffelBag", 20.4f, 29.2f, 10f), C("Toolbox", 31.6f, 71.8f, 180f),
            // the aquarium: the best of it behind the large glass
            C("ArmoredCrate", 78f, 74f, 270f), C("SupplyCrate", 52.4f, 74f, 90f), C("WeaponCase", 77f, 60f, 270f), C("MedicalBox", 54f, 58f, 90f), C("Suitcase", 74f, 55f, 0f), C("ControlCabinet", 56f, 78f, 180f),
            C("Footlocker", 97f, 71f, 270f), C("DuffelBag", 89f, 71.6f, 180f),
            C("Suitcase", 98.1f, 91.5f, 160f), C("Suitcase", 112.4f, 74f, 270f), C("Toolbox", 85.9f, 49.6f, 0f), C("Footlocker", 109.6f, 58.8f, 200f), C("AmmoCan", 45f, 76f, 90f), C("SupplyCrate", 67.6f, 91.9f, 180f), C("Toolbox", 50f, 90.6f, 180f), C("ScrapPile", 112f, 47.6f, 270f),
            // Boxtown, below and above
            C("Suitcase", 43.9f, 35f, 90f), C("SupplyCrate", 65.8f, 36f, 180f), C("Footlocker", 79.8f, 36f, 180f), C("MedicalBox", 42.9f, 13.1f, 90f), C("Toolbox", 65.8f, 14f, 180f), C("DuffelBag", 79.8f, 14f, 180f),
            C("WeaponCase", 51f, 35.6f, 180f, 1), C("Suitcase", 59f, 35.6f, 180f, 1), C("Footlocker", 73f, 35.6f, 180f, 1), C("Suitcase", 51f, 13.6f, 180f, 1), C("SupplyCrate", 59f, 13.6f, 180f, 1), C("ArmoredCrate", 79f, 13.6f, 180f, 1),
            C("Toolbox", 88f, 9f, 90f), C("Suitcase", 104f, 32.7f, 200f), C("Footlocker", 112.8f, 20f, 270f), C("DuffelBag", 95.6f, 43.7f, 160f), C("AmmoCan", 46f, -13.6f, 0f), C("Toolbox", 85f, -12f, 0f), C("ScrapPile", 71f, -14f, 10f),
            C("Suitcase", 111.6f, 2f, 270f), C("WeaponCase", 37f, 16f, 90f), C("MedicalBox", 97.4f, -11.8f, 180f), C("SupplyCrate", 56f, 5f, 0f),
            // the freighter: hold, deck, bridge
            C("Suitcase", -36f, -20f, 180f), C("SupplyCrate", -26.8f, -20f, 180f), C("DuffelBag", -15f, -20f, 180f), C("ArmoredCrate", -6f, -20f, 180f), C("MedicalBox", 2f, -20f, 180f), C("ControlCabinet", 18f, -20f, 180f),
            C("AmmoCan", -38f, -21f, 180f, 1), C("Suitcase", -10f, -20f, 180f, 1), C("SupplyCrate", 8f, -20f, 180f, 1), C("WeaponCase", 16f, -21.4f, 180f, 2), C("ControlCabinet", 9f, -21f, 180f, 2),
            // The Lucky Herring
            C("ArmoredCrate", -17.2f, 2.8f, 180f), C("WeaponCase", -36f, 3f, 180f), C("Suitcase", -30.2f, 3f, 180f), C("MedicalBox", -38f, -4f, 90f), C("SupplyCrate", -16f, -4.6f, 270f),
            // the south quay and the yard
            C("Suitcase", -9.9f, -44.8f, 30f), C("Suitcase", -38f, -42.4f, 340f), C("SupplyCrate", 18.8f, -41.4f, 180f), C("Toolbox", -51f, -46f, 80f),
            C("Toolbox", -47f, -62f, 0f), C("WeaponCase", -20f, -73f, 180f), C("ScrapPile", -30f, -73f, 180f), C("SupplyCrate", -52.1f, -82.2f, 90f), C("Footlocker", -44f, -82f, 270f), C("Toolbox", -24f, -87.6f, 180f), C("DuffelBag", -42f, -91.6f, 0f),
            C("AmmoCan", -10f, -80f, 270f), C("Footlocker", -14.7f, -56.8f, 200f), C("MedicalBox", -25f, -80f, 180f),
            // Cutters' Beach
            C("Suitcase", -98f, -69f, 0f), C("ScrapPile", -80f, -72f, 180f), C("Footlocker", -72f, -84f, 270f), C("SupplyCrate", -85f, -87f, 0f), C("Toolbox", -64f, -50f, 270f), C("DuffelBag", -67f, -66f, 90f), C("WeaponCase", -98f, -55f, 180f), C("AmmoCan", -84f, -54f, 180f),
            C("Suitcase", -112.4f, -74.4f, 90f), C("Toolbox", -103f, -91.6f, 0f), C("DuffelBag", -99f, -82f, 210f), C("Footlocker", -112.6f, -59.6f, 90f), C("ScrapPile", -65.5f, -88f, 270f), C("Suitcase", -80.5f, -91.6f, 0f),
            // Three Sardines
            C("SupplyCrate", 2.2f, -58f, 180f), C("Footlocker", 22f, -58f, 270f), C("WeaponCase", 22f, -70f, 270f), C("Toolbox", 2f, -72f, 90f), C("ArmoredCrate", 22f, -83f, 270f), C("MedicalBox", 10f, -84f, 0f), C("DuffelBag", 2.1f, -83.8f, 90f),
            C("AmmoCan", 25f, -54.8f, 270f), C("Suitcase", -2.9f, -92.8f, 0f), C("ScrapPile", 25.4f, -92f, 270f),
            // the jungle: around the fruit hall, the tree house, along the edge of the grove
            C("SupplyCrate", 35f, -68f, 90f), C("SupplyCrate", 47.9f, -67.2f, 270f), C("ArmoredCrate", 49f, -78f, 270f), C("WeaponCase", 35f, -78f, 90f), C("MedicalBox", 42f, -85f, 0f), C("Footlocker", 48f, -85f, 270f), C("Toolbox", 35f, -85f, 90f),
            C("DuffelBag", 53.6f, -73f, 270f), C("Suitcase", 41f, -91.6f, 0f), C("AmmoCan", 52.2f, -64.8f, 200f),
            C("Suitcase", 46.3f, -33.2f, 180f), C("WeaponCase", 41.3f, -33.6f, 180f), C("Toolbox", 34f, -39f, 90f), C("Footlocker", 57.4f, -44f, 200f), C("DuffelBag", 62f, -22.4f, 180f), C("SupplyCrate", 96.1f, -26.7f, 270f), C("ArmoredCrate", 100f, -33f, 270f),
            C("WeaponCase", 72f, -84f, 20f), C("MedicalBox", 97f, -86f, 200f), C("Suitcase", 66f, -92f, 0f), C("WeaponCase", 58f, -73f, 90f), C("Footlocker", 92f, -91.4f, 0f), C("AmmoCan", 80f, -30f, 180f),
        };

        // Containers of a zone with tier 1 or 2 get extra items from Loot_Tier<n>.
        public static int LootTier(HarborZone zone)
        {
            switch (zone)
            {
                case HarborZone.StiltVillage:
                case HarborZone.CuttersBeach:
                case HarborZone.Lighthouse: return 1;
                default: return 2;
            }
        }

        // How hard a zone is for veterans and champions (SquadTiers), the numbers of the design.
        public static float Difficulty(HarborZone zone)
        {
            switch (zone)
            {
                case HarborZone.StiltVillage: return 0.35f;
                case HarborZone.CuttersBeach: return 0.4f;
                case HarborZone.Lighthouse: return 0.5f;
                case HarborZone.FishMarket:
                case HarborZone.AnchorStreet:
                case HarborZone.Shipyard:
                case HarborZone.Basin: return 0.55f;
                case HarborZone.Aquarium:
                case HarborZone.Boxtown:
                case HarborZone.FishFactory: return 0.6f;
                case HarborZone.Jungle: return 0.65f;
                case HarborZone.Freighter: return 0.7f;
                case HarborZone.Barge: return 0.75f;
                default: return 0.9f;
            }
        }
    }
}
