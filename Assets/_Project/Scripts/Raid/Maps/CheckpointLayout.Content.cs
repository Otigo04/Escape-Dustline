using System.Collections.Generic;
using Dustline.Enemies;
using UnityEngine;
using Member = Dustline.Raid.SuburbsLayout.Member;

namespace Dustline.Raid
{
    // Checkpoint Zero, who waits there and what there is to find. Everybody is there from the start, nobody comes later: what
    // is cleared stays cleared. A raid takes away some of these squads or some of their members (EnemyRange), so nothing here
    // may need a certain squad. The west belongs to whoever arrives: nobody stands west of QuietWest. The plaza belongs to
    // Paulingo alone.
    // Furniture is in CheckpointRooms, everything under the open sky in CheckpointDressing.
    public static partial class CheckpointLayout
    {
        // west of this line there is nobody, only things to find
        public const float QuietWest = -84f;

        static Member M(string prefab, int count = 1) => new Member(prefab, count);

        // ----- people -----

        // 28 with the boss, of which a raid keeps 20 to 28. The breach, the scanner and the telephone exchange have nobody in their rooms.
        // Made when first asked for, like all lists here: nobody knows which part of this class C# sets up first.
        static Squad[] ownSquads;
        public static Squad[] Squads => ownSquads ??= new Squad[]
        {
            // before the wall: who looks at the papers, who walks around the canopy, who helps himself
            new Squad("lane_check", CheckpointZone.Inspection, -78.6f, 10.4f, 0, false, M(EnemyRoster.Scavenger), M(EnemyRoster.Raider)).Camp(),
            new Squad("canopy_round", CheckpointZone.Inspection, -41.6f, 14.8f, 0, false, M(EnemyRoster.Rifleman), M(EnemyRoster.Shotgunner)).Patrol(-41.6f, 14.8f, -76.4f, 15.4f, -78f, 0f, -76.4f, -15.4f, -42f, -15.4f, -41f, 0f),
            new Squad("hall_clerks", CheckpointZone.CustomsHall, -58f, 36f, 0, false, M(EnemyRoster.Raider), M(EnemyRoster.Stormer)),
            new Squad("impound_thieves", CheckpointZone.Impound, -52f, -58f, 0, false, M(EnemyRoster.Scavenger), M(EnemyRoster.Bomber)).Camp(),
            // the gate: heavy armour on both sides of it
            new Squad("gate_west", CheckpointZone.Inspection, -34f, 7.6f, 0, false, M(EnemyRoster.Tank), M(EnemyRoster.Rifleman)),
            new Squad("gate_east", CheckpointZone.PoppyStrip, -7f, 5.2f, 0, false, M(EnemyRoster.Tank)),

            // in the wall
            new Squad("barracks_cook", CheckpointZone.TheWall, -24.2f, -68.6f, 0, false, M(EnemyRoster.Shotgunner)),
            new Squad("armoury_guard", CheckpointZone.TheWall, -23f, -20f, 0, false, M(EnemyRoster.Stormer), M(EnemyRoster.Raider)),
            new Squad("stamp_office", CheckpointZone.TheWall, -23f, 3f, 1, false, M(EnemyRoster.Rifleman)),
            new Squad("cell_warders", CheckpointZone.TheWall, -23f, 48f, 0, false, M(EnemyRoster.Shotgunner), M(EnemyRoster.Raider)),

            // on the wall, one marksman each (Snipers)
            Marksman(0), Marksman(1), Marksman(2),

            // the strip: two rounds that keep to the trodden paths, whoever leaves them learns why
            new Squad("strip_south", CheckpointZone.PoppyStrip, 32f, -49f, 0, false, M(EnemyRoster.Raider), M(EnemyRoster.Bomber)).Patrol(32f, -49f, 20f, -51f, 5f, -51.5f, 20f, -51f, 32f, -49f, 30.9f, -43f, 32f, -49f, 42f, -52f, 42.2f, -24f, 42f, -52f),
            new Squad("strip_north", CheckpointZone.PoppyStrip, -7f, 24f, 0, false, M(EnemyRoster.Rifleman), M(EnemyRoster.Stormer)).Patrol(-7f, 24f, 1f, 25.5f, 9f, 21f, 17f, 25f, 9f, 21f, 1f, 25.5f, -7f, 24f, -6.9f, 40f, -7f, 48f, -6.9f, 40f),
            new Squad("eye_switchman", CheckpointZone.TheEye, 20f, 43f, 1, false, M(EnemyRoster.Rifleman)),

            new Squad("paulingo", CheckpointZone.ZeroPlaza, CheckpointPlan.BossHome.x, CheckpointPlan.BossHome.z, 0, true, M(EnemyRoster.Paulingo)),
            // the rest of the other side is nearly empty, it is waiting for somebody nicer
            new Squad("bridge_post", CheckpointZone.FarSide, 73f, 3f, 0, false, M(EnemyRoster.Shotgunner)),
            new Squad("village_guests", CheckpointZone.FarSide, 103.4f, -36f, 0, false, M(EnemyRoster.Stormer)).Patrol(103.4f, -36f, 102.8f, -26f, 103.6f, -14f, 102.8f, -26f, 103.4f, -36f, 103f, -50f, 103.6f, -64f, 104.6f, -75f, 96f, -77.4f, 104.6f, -75f, 103.6f, -64f, 103f, -50f),
        };

        static Squad Marksman(int number)
        {
            Sniper post = Snipers[number];
            return new Squad("walk_" + post.Section, CheckpointZone.WallWalk, post.Position.x, post.Position.z, 2, false, M(EnemyRoster.Marksman));
        }

        // Every raid finds the same place. What changes is who is there (EnemyRange), the events and what the crates hold.
        public static readonly MapVariant[] Variants = new MapVariant[0];

        // ----- what stands -----

        // Everything under the open sky and everything in the rooms, in one list.
        static Prop[] ownProps;
        public static Prop[] Props => ownProps ??= new List<Prop>(CheckpointDressing.AllProps()).ToArray();

        // ----- loot -----

        static ContainerSpot C(string model, float x, float z, float yaw = 0f, int level = 0) => new ContainerSpot(model, ZoneAt(At(x, z, level)), x, z, level, yaw);

        // x and z from the middle of a section of the wall. Its long walls are 6.5 away: what stands at them touches them nearly, or
        // there is a slit behind it that looks like a way.
        static ContainerSpot W(string section, string model, float x, float z, int level = 0, float yaw = 0f)
        {
            Vector2 c = System.Array.Find(CheckpointPlan.Sections, s => s.Id == section).Area.center;
            return C(model, c.x + x, c.y + z, yaw, level);
        }

        // x, z and yaw from the middle of a house, before its turn
        static ContainerSpot H(string house, string model, float x, float z, float yaw = 0f)
        {
            Landmark m = FindLandmark(house);
            Vector2 at = m.Point(x, z);
            return C(model, at.x, at.y, Mathf.Repeat(yaw + m.Yaw, 360f));
        }

        // Much of it lies in the west, where nobody stands: suitcases, tool boxes, what a tent holds. The good things are behind
        // bars, in the yard and on the other side. The lid opens to the north at yaw 0; against a wall: south 0, west 90,
        // north 180, east 270.
        static ContainerSpot[] ownContainers;
        public static ContainerSpot[] Containers => ownContainers ??= new ContainerSpot[]
        {
            // the queue: out of trunks and glove boxes
            C("Suitcase", -122.9f, 5.2f, 90f), C("Toolbox", -116.7f, 5.4f, 270f), C("DuffelBag", -110f, 5.6f, 14f), C("AmmoCan", -96.7f, 5.2f, 80f), C("Suitcase", -84f, 6.9f, 170f),
            C("Toolbox", -121.7f, -4.8f, 90f), C("Footlocker", -114.9f, -5f, 260f), C("Suitcase", -104.2f, -5f, 95f), C("MedicalBox", -91f, -6.6f, 180f), C("AmmoCan", -85.4f, -7.6f),
            C("Suitcase", -111f, 16.4f, 200f), C("Footlocker", -120.4f, 14.4f, 180f), C("Toolbox", -94.4f, 16.4f), C("DuffelBag", -86.8f, 16.4f, 180f),
            C("Footlocker", -121.6f, -15.2f, 320f), C("Suitcase", -101.6f, -16.6f, 200f), C("Toolbox", -87.6f, -16f, 10f),
            // the meadow
            C("Suitcase", -118.6f, -29.4f, 40f), C("Toolbox", -103.4f, -32.8f, 280f), C("ScrapPile", -86f, -33.6f), C("Footlocker", -110.4f, -49.6f, 180f),
            C("Toolbox", -102.6f, -65.4f, 180f), C("ScrapPile", -96.6f, -59.2f),
            // the town
            C("Footlocker", -112.6f, 26.4f, 180f), C("DuffelBag", -106.8f, 26f, 210f), C("Suitcase", -90.2f, 25.2f, 170f), C("MedicalBox", -101.6f, 24.6f, 180f), C("Footlocker", -114.6f, 34f), C("Toolbox", -117.6f, 41.4f, 90f),
            C("SupplyCrate", -88.4f, 36.4f, 90f), C("MedicalBox", -88.4f, 40f, 90f), C("Suitcase", -109.4f, 49f, 30f), C("Footlocker", -106.6f, 59.4f, 270f), C("DuffelBag", -92.8f, 50.6f, 150f),
            C("Footlocker", -83.6f, 47.4f, 270f), C("Toolbox", -93.6f, 74.2f, 180f), C("WeaponCase", -115.4f, 77.4f, 180f),

            // the crossing
            C("AmmoCan", -81.6f, 13.6f, 90f), C("Footlocker", -76.6f, 18.2f, 180f), C("Toolbox", -71.6f, 9.8f, 180f), C("SupplyCrate", -52.4f, 10.3f, 180f), C("Suitcase", -58.6f, -24.4f),
            C("Toolbox", -76.8f, -18.6f, 180f), C("WeaponCase", -33f, 12.8f, 180f), C("MedicalBox", -54.8f, 22.6f, 180f),
            // customs hall: what the counters kept
            C("Suitcase", -46.4f, 33.2f, 200f), C("SupplyCrate", -38f, 34f, 270f), C("ControlCabinet", -55.8f, 52.6f, 180f), C("Footlocker", -61.5f, 45.2f, 90f), C("WeaponCase", -47f, 52.4f, 180f),
            C("MedicalBox", -74.6f, 52f, 135f), C("DuffelBag", -66f, 52.65f, 180f), C("ArmoredCrate", -37.8f, 45.6f, 270f),
            C("Footlocker", -61.4f, 74f, 180f), C("Toolbox", -33.6f, 74.6f, 180f),
            // the impound yard, the best place to look before the wall
            C("ArmoredCrate", -80.6f, -70f), C("WeaponCase", -44.6f, -39f, 0f), C("SupplyCrate", -53.6f, -36f, 270f), C("Suitcase", -73f, -35f, 20f), C("Footlocker", -81.6f, -36.4f, 90f), C("ScrapPile", -76.4f, -49.6f),
            C("Suitcase", -65.6f, -47f, 260f), C("DuffelBag", -55.4f, -54.2f, 140f), C("SupplyCrate", -50f, -66f, 180f), C("ScrapPile", -70.2f, -61.4f), C("WeaponCase", -67f, -36.2f, 180f), C("Toolbox", -57.8f, -65.6f, 10f), C("ArmoredCrate", -41.2f, -57.6f, 270f),
            C("AmmoCan", -32.2f, -69.4f),

            // in the wall
            W("barracks", "SupplyCrate", 4.6f, 10.9f, 0, 180f), W("barracks", "MedicalBox", 6.03f, 6f, 0, 270f), W("barracks", "AmmoCan", -6.18f, -4f, 0, 90f), W("barracks", "Footlocker", -5.6f, -10.8f, 1), W("barracks", "DuffelBag", 2.8f, -11f, 1),
            W("armoury", "ArmoredCrate", -5.88f, -13f, 0, 90f), W("armoury", "WeaponCase", -6f, -4f, 0, 90f), W("armoury", "WeaponCase", -6f, 5f, 0, 90f), W("armoury", "ArmoredCrate", -4.2f, 14.9f, 0, 180f), W("armoury", "WeaponCase", 6f, 13.6f, 0, 270f), W("armoury", "AmmoCan", 6.18f, 4f, 0, 270f),
            W("armoury", "WeaponCase", -6f, -8.6f, 1, 90f), W("armoury", "SupplyCrate", -5.88f, 0.6f, 1, 90f), W("armoury", "AmmoCan", 2.4f, -14.8f, 1),
            W("gatehouse", "SupplyCrate", 5.88f, 10.6f, 0, 270f), W("gatehouse", "AmmoCan", -5.6f, -11.25f), W("gatehouse", "ControlCabinet", 5.4f, 10.8f, 1, 180f), W("gatehouse", "Suitcase", -5.2f, -10.8f, 1),
            W("scanner", "Suitcase", 5.4f, 10.4f, 0, 200f), W("scanner", "Suitcase", -5.2f, -10.4f, 0, 20f), W("scanner", "WeaponCase", 6f, -10.6f, 1, 270f), W("scanner", "MedicalBox", -5.4f, -11.1f, 1),
            W("cells", "WeaponCase", -5.2f, -10.9f), W("cells", "ArmoredCrate", -5.88f, 10.4f, 0, 90f), W("cells", "Footlocker", -6.03f, 3f, 0, 90f), W("cells", "WeaponCase", -6f, 10.4f, 1, 90f), W("cells", "DuffelBag", -5.4f, 2.6f, 1, 120f),
            W("signals", "ControlCabinet", 6.03f, -3.2f, 0, 270f), W("signals", "Toolbox", -5.6f, 8.6f, 0, 180f), W("signals", "ArmoredCrate", 5.2f, 8.6f, 1, 180f), W("signals", "AmmoCan", 6.18f, -6.4f, 1, 270f),
            // on it
            W("barracks", "AmmoCan", -6.18f, 5f, 2, 90f), W("armoury", "WeaponCase", -6f, 6f, 2, 90f), W("scanner", "AmmoCan", -6.18f, 6f, 2, 90f), W("signals", "SupplyCrate", -5.88f, -6f, 2, 90f),

            // the strip: beside the paths, never in the fields
            C("AmmoCan", 5.3f, 11.6f, 20f), C("DuffelBag", 26.2f, -45.4f, 10f), C("ArmoredCrate", 9.4f, -42.2f, 118f), C("Toolbox", 25f, -8.4f, 200f), C("MedicalBox", 15.87f, 68.4f, 90f), C("WeaponCase", 21.15f, 68.15f, 90f),
            C("SupplyCrate", 33.8f, 44.8f, 90f), C("Footlocker", 10f, 61.6f, 20f), C("ScrapPile", 0.8f, -38.6f),
            C("WeaponCase", 14.2f, 45f, 90f), C("AmmoCan", 21.4f, 40.2f), C("WeaponCase", 17.5f, 51.2f, 180f, 1), C("ControlCabinet", 20.5f, 51.7f, 180f, 1),
            // the river
            C("Toolbox", 46.8f, 23.6f, 200f), C("DuffelBag", 47.2f, -48f, 90f), C("SupplyCrate", 68.6f, 28f, 90f), C("Suitcase", 69.4f, -48.4f, 180f),

            // the other side: everything ready for whoever comes
            C("Suitcase", 88.7f, 10.1f, 270f), C("MedicalBox", 89.75f, 14.3f, 90f), C("Footlocker", 92.9f, 13.75f), C("SupplyCrate", 94.2f, -26.1f, 180f), C("Suitcase", 96.6f, -32.2f, 300f),
            C("ArmoredCrate", 118.8f, -26.4f, 180f), C("Suitcase", 120f, -30.6f, 270f), C("WeaponCase", 119.4f, -33.4f, 0f), C("ArmoredCrate", 115.8f, -56f, 180f), C("WeaponCase", 110.2f, -56f, 180f),
            C("WeaponCase", 72.6f, -66.6f), C("SupplyCrate", 121.4f, -46f, 270f), C("Footlocker", 84.4f, -38.4f, 180f), C("DuffelBag", 78f, 20.6f, 200f),
            // around the plaza, outside of the arena and of the lane his car takes
            C("ArmoredCrate", 124.4f, 40.6f, 270f), C("WeaponCase", 124f, 56f, 270f), C("WeaponCase", 73.6f, 53.6f, 90f),

            // the houses of the west: what one leaves behind where one only meant to stay a night
            H("petrol", "Toolbox", -0.9f, 2.1f, 90f), H("petrol", "SupplyCrate", 3.45f, 1.95f),
            H("caravan_hotel", "Suitcase", -4.75f, 1.6f, 90f), H("caravan_hotel", "WeaponCase", -3.3f, -0.45f), H("caravan_hotel", "DuffelBag", 4.6f, 0f, 270f),
            H("hospital", "MedicalBox", -4.6f, -2.7f), H("hospital", "SupplyCrate", 4.7f, -2.7f), H("hospital", "MedicalBox", 4.4f, 2.75f, 180f),
            H("exchange", "Suitcase", -2.15f, 2.15f, 180f), H("exchange", "DuffelBag", 2.4f, -0.85f, 270f), H("exchange", "ArmoredCrate", -2.35f, -0.6f, 90f),
            H("truck_hall", "Toolbox", -6.7f, -3.7f, 90f), H("truck_hall", "WeaponCase", -1f, -3.85f), H("truck_hall", "SupplyCrate", 6.8f, -1.8f, 270f),
            // those of the strip: worth the walk through the flowers
            H("farm", "Footlocker", -5.5f, -3.4f), H("farm", "SupplyCrate", -0.5f, 3.4f, 180f), H("farm", "Suitcase", 0.6f, -3.6f),
            H("greenhouse", "Toolbox", -1.6f, -1.05f), H("greenhouse", "MedicalBox", 3.4f, 0.85f, 180f),
            H("bunker", "ArmoredCrate", 2.95f, 2.3f, 180f), H("bunker", "WeaponCase", -3.4f, -2f, 90f), H("bunker", "AmmoCan", 0.2f, -2.6f),
            C("Suitcase", 11f, -14.6f, 60f), C("DuffelBag", 28.8f, -14.4f, 130f),
            // the village: nothing is locked, some of it is already wrapped
            H("bakery", "SupplyCrate", 4.3f, -2.9f), H("bakery", "Suitcase", -4.3f, -3f, 90f), H("bakery", "Footlocker", 0.9f, 2.7f, 180f),
            H("cinema", "SupplyCrate", 2.9f, -3.6f), H("cinema", "Suitcase", -3.2f, -3.7f), H("cinema", "WeaponCase", 5.35f, 3.6f, 180f),
            H("fire_station", "MedicalBox", -5.6f, -3.4f, 90f), H("fire_station", "Toolbox", 1.5f, -3.5f, 270f), H("fire_station", "ArmoredCrate", 3.5f, 4.2f, 180f),
            H("row_houses", "Suitcase", 2.15f, -2.8f, 270f), H("row_houses", "SupplyCrate", -0.6f, 3f, 180f),
            H("sheep_barn", "Footlocker", -4.5f, -2.9f), H("sheep_barn", "DuffelBag", 3.2f, -2.9f), H("sheep_barn", "ArmoredCrate", 0.1f, 1.9f, 180f),
            H("market", "SupplyCrate", 0f, 3.9f, 180f), H("market", "Suitcase", 6f, -0.9f, 270f), H("market", "MedicalBox", -6.1f, 1f, 90f),
            H("watermill", "SupplyCrate", -1.9f, -2.7f, 90f), H("watermill", "Toolbox", 0.4f, -2.9f),
            H("flower_shop", "Suitcase", 1.9f, -1f, 270f), H("flower_shop", "MedicalBox", -1.6f, -1.3f, 45f),
            // the fair
            C("DuffelBag", 71.8f, 66.6f, 120f), C("Suitcase", 80.4f, 60.6f, 30f), C("MedicalBox", 112.2f, 66.6f, 200f),
        };

        // Containers of a zone with tier 1 or 2 get extra items from Loot_Tier<n>. Richer towards the east.
        public static int LootTier(CheckpointZone zone)
        {
            switch (zone)
            {
                case CheckpointZone.LongQueue:
                case CheckpointZone.WaitingTown:
                case CheckpointZone.Inspection: return 1;
                default: return 2;
            }
        }

        // How hard a zone is for veterans and champions (SquadTiers), the numbers of the design.
        public static float Difficulty(CheckpointZone zone)
        {
            switch (zone)
            {
                case CheckpointZone.LongQueue: return 0.25f;
                case CheckpointZone.WaitingTown: return 0.35f;
                case CheckpointZone.Impound: return 0.5f;
                case CheckpointZone.Inspection: return 0.55f;
                case CheckpointZone.CustomsHall:
                case CheckpointZone.River:
                case CheckpointZone.FarSide: return 0.6f;
                case CheckpointZone.PoppyStrip: return 0.7f;
                case CheckpointZone.TheWall:
                case CheckpointZone.WallWalk: return 0.75f;
                case CheckpointZone.TheEye: return 0.8f;
                default: return 0.9f;
            }
        }
    }
}
