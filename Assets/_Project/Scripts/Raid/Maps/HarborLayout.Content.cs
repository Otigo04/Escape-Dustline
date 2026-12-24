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
            new Squad("tank_cleaner", HarborZone.Aquarium, 64f, 60f, 0, false, M(EnemyRoster.Stormer)),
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
            C("Suitcase", -102.6f, 52f, 180f), C("MedicalBox", -86.2f, 50.6f, 180f), C("Footlocker", -74f, 52f, 90f), C("Toolbox", -103f, 61.8f, 270f), C("SupplyCrate", -104.95f, 71.7f, 180f),
            C("Suitcase", -72f, 60.8f, 270f), C("AmmoCan", -74f, 66.95f, 0f), C("Footlocker", -84.4f, 72.2f, 180f), C("DuffelBag", -99.6f, 82.6f, 180f), C("WeaponCase", -84.42f, 81f, 90f), C("Toolbox", -73.4f, 84f, 180f),
            C("Toolbox", -109.4f, 91.4f, 180f), C("Suitcase", -85.2f, 87f, 270f), C("Footlocker", -109.3f, 55f, 90f), C("ScrapPile", -77.8f, 73f, 270f), C("DuffelBag", -84.1f, 62.3f, 270f),
            // the mole and the lighthouse
            C("Toolbox", -73.4f, 22.8f, 180f), C("AmmoCan", -67.4f, 15.4f), C("Footlocker", -105.1f, 20.9f, 90f), C("SupplyCrate", -104.7f, 20.9f, 90f, 1), C("WeaponCase", -101.1f, 21.7f, 270f, 2),
            // the market
            C("SupplyCrate", -56.5f, 53.3f, 90f), C("Footlocker", -45.2f, 53.7f, 180f), C("MedicalBox", -36f, 40f, 0f), C("WeaponCase", -28.9f, 52.7f, 180f), C("Toolbox", -56.9f, 39.2f, 90f), C("AmmoCan", -28.9f, 39.9f, 180f),
            C("Suitcase", -52.6f, 33.4f, 20f), C("DuffelBag", -27.4f, 33.6f, 200f), C("Toolbox", -64f, 27f, 270f), C("ScrapPile", -21.6f, 46.4f, 270f),
            C("SupplyCrate", -57.9f, 72.9f, 90f), C("Footlocker", -56.8f, 69.75f, 0f), C("Toolbox", -36.75f, 71.65f, 90f), C("DuffelBag", -30.2f, 78f, 0f),
            C("Suitcase", -50.5f, 90.8f, 30f), C("Toolbox", -39.8f, 82.6f, 200f), C("ScrapPile", -52.6f, 59.4f), C("WeaponCase", -63.6f, 85f, 90f), C("Footlocker", -21.8f, 70f, 270f), C("AmmoCan", -31.4f, 91.4f, 180f),
            // Anchor Street: what sailors left as a deposit
            C("Suitcase", -8.1f, 39.8f, 90f), C("MedicalBox", -2.9f, 40f, 180f), C("DuffelBag", -6.7f, 54.1f, 180f), C("Suitcase", -4.1f, 54.3f, 180f), C("SupplyCrate", 19.1f, 48.4f, 180f), C("Footlocker", 19.9f, 41.7f, 180f),
            C("ArmoredCrate", 14.7f, 55.5f, 270f), C("WeaponCase", 13.1f, 52.6f, 0f), C("Suitcase", 20.35f, 71.4f, 270f), C("Suitcase", 13.6f, 62f, 0f), C("DuffelBag", 21f, 62.8f, 270f), C("MedicalBox", 15.2f, 88.4f, 270f), C("SupplyCrate", 8.8f, 88.6f, 90f),
            C("SupplyCrate", 35.5f, 83.1f, 90f), C("Toolbox", 24.3f, 82.7f, 270f), C("ControlCabinet", 30.45f, 51.1f, 180f), C("WeaponCase", 28.8f, 51.1f, 180f),
            C("Toolbox", -18.6f, 28f, 90f), C("Suitcase", -14f, 66.3f, 40f), C("Footlocker", 22.7f, 91.8f, 180f), C("AmmoCan", -18.4f, 92.6f, 0f), C("ScrapPile", 35.6f, 60f, 270f), C("DuffelBag", 20.4f, 29.2f, 10f), C("Toolbox", 31.6f, 71.8f, 180f),
            // the aquarium: the best of it behind the large glass
            C("ArmoredCrate", 78.1f, 74.3f, 90f), C("SupplyCrate", 53.3f, 74.1f, 90f), C("WeaponCase", 77.1f, 60.2f, 270f), C("MedicalBox", 54f, 58f, 90f), C("Suitcase", 73.8f, 55.4f, 0f), C("ControlCabinet", 55.9f, 78.7f, 0f),
            C("Footlocker", 97.1f, 70.7f, 180f), C("DuffelBag", 89.4f, 71.4f, 180f),
            C("Suitcase", 98.1f, 91.5f, 160f), C("Suitcase", 112.4f, 74f, 270f), C("Toolbox", 85.9f, 49.8f, 180f), C("Footlocker", 109.6f, 58.8f, 20f), C("AmmoCan", 45f, 76f, 90f), C("SupplyCrate", 67.6f, 91.9f, 180f), C("Toolbox", 50f, 90.6f, 180f), C("ScrapPile", 112f, 47.6f, 270f),
            // Boxtown, below and above
            C("Suitcase", 42.9f, 35.9f, 90f), C("SupplyCrate", 65.9f, 35.3f, 180f), C("Footlocker", 74.5f, 33.1f, 180f), C("MedicalBox", 42.9f, 12.3f, 90f), C("Toolbox", 65.9f, 13.5f, 180f), C("DuffelBag", 79.9f, 13.3f, 180f),
            C("WeaponCase", 51.5f, 35.7f, 90f, 1), C("Suitcase", 59.1f, 34.5f, 180f, 1), C("Footlocker", 73f, 35.6f, 180f, 1), C("Suitcase", 51.1f, 14.1f, 180f, 1), C("SupplyCrate", 59f, 13.6f, 180f, 1), C("ArmoredCrate", 81.1f, 10.3f, 270f, 1),
            C("Toolbox", 88f, 9f, 90f), C("Suitcase", 104f, 32.7f, 200f), C("Footlocker", 112.8f, 20f, 270f), C("DuffelBag", 95.6f, 43.7f, 160f), C("AmmoCan", 46f, -13.6f, 0f), C("Toolbox", 85f, -12f, 0f), C("ScrapPile", 71f, -14f, 10f),
            C("Suitcase", 111.6f, 2f, 270f), C("WeaponCase", 37f, 16f, 90f), C("MedicalBox", 97.4f, -11.8f, 180f), C("SupplyCrate", 56f, 4.6f, 180f),
            // the freighter: hold, deck, bridge
            C("Suitcase", -36f, -20f, 180f), C("SupplyCrate", -26.8f, -20f, 180f), C("DuffelBag", -13.9f, -20.2f, 180f), C("ArmoredCrate", -5.8f, -20.1f, 180f), C("MedicalBox", 1.9f, -20.2f, 180f), C("ControlCabinet", 18.2f, -20.1f, 180f),
            C("AmmoCan", -38f, -21f, 180f, 1), C("Suitcase", -10.7f, -18.8f, 180f, 1), C("SupplyCrate", 8.1f, -20.8f, 180f, 1), C("WeaponCase", 16f, -21.4f, 180f, 2), C("ControlCabinet", 10.7f, -20.4f, 180f, 2),
            // The Lucky Herring
            C("ArmoredCrate", -14.8f, 0.2f, 270f), C("WeaponCase", -36f, 3f, 180f), C("Suitcase", -30.7f, 1.9f, 180f), C("MedicalBox", -37.3f, -3.9f, 90f), C("SupplyCrate", -16f, -4.6f, 270f),
            // the south quay and the yard
            C("Suitcase", -9.9f, -44.8f, 30f), C("Suitcase", -38f, -42.4f, 340f), C("SupplyCrate", 18.8f, -41.4f, 0f), C("Toolbox", -51f, -46f, 80f),
            C("Toolbox", -47f, -62f, 0f), C("WeaponCase", -20.2f, -72.6f, 180f), C("ScrapPile", -30f, -73f, 180f), C("SupplyCrate", -51.9f, -81.9f, 90f), C("Footlocker", -43.7f, -82.5f, 180f), C("Toolbox", -24f, -87.6f, 180f), C("DuffelBag", -42f, -91.6f, 0f),
            C("AmmoCan", -10f, -80f, 270f), C("Footlocker", -14.7f, -56.8f, 200f), C("MedicalBox", -25f, -80f, 180f),
            // Cutters' Beach
            C("Suitcase", -98.2f, -68.9f, 0f), C("ScrapPile", -80f, -72.2f, 0f), C("Footlocker", -72.2f, -84.4f, 270f), C("SupplyCrate", -85f, -87f, 0f), C("Toolbox", -64f, -50f, 270f), C("DuffelBag", -67f, -66f, 90f), C("WeaponCase", -98.9f, -57.5f, 180f), C("AmmoCan", -83.6f, -54.2f, 180f),
            C("Suitcase", -112.4f, -74.4f, 90f), C("Toolbox", -103f, -91.6f, 0f), C("DuffelBag", -99f, -82f, 210f), C("Footlocker", -111.8f, -57.8f, 180f), C("ScrapPile", -65.5f, -87.9f, 356f), C("Suitcase", -80.6f, -91.8f, 0f),
            // Three Sardines
            C("SupplyCrate", 1.1f, -78.6f, 90f), C("Footlocker", 22.8f, -63.8f, 270f), C("WeaponCase", 22.8f, -71.4f, 270f), C("Toolbox", 2.2f, -72f, 90f), C("ArmoredCrate", 22.8f, -81f, 270f), C("MedicalBox", 10.1f, -83.8f, 0f), C("DuffelBag", 3.2f, -83.8f, 90f),
            C("AmmoCan", 25f, -54.8f, 270f), C("Suitcase", -2.9f, -92.8f, 0f), C("ScrapPile", 25.4f, -92f, 270f),
            // the jungle: around the fruit hall, the tree house, along the edge of the grove
            C("SupplyCrate", 35.1f, -67.8f, 90f), C("SupplyCrate", 47.7f, -67.3f, 270f), C("ArmoredCrate", 49f, -78f, 270f), C("WeaponCase", 35f, -78f, 90f), C("MedicalBox", 42.1f, -84.8f, 0f), C("Footlocker", 48.1f, -84.5f, 90f), C("Toolbox", 35.3f, -85.1f, 90f),
            C("DuffelBag", 53.3f, -72.5f, 90f), C("Suitcase", 41f, -91.6f, 0f), C("AmmoCan", 50.8f, -66.1f, 180f),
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
