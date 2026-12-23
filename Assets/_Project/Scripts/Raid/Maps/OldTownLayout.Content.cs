using System.Collections.Generic;
using Dustline.Enemies;
using UnityEngine;
using Member = Dustline.Raid.SuburbsLayout.Member;

namespace Dustline.Raid
{
    // Old Tungelheim, who waits there and what there is to find. Everybody is there from the start, nobody comes later: a
    // house that is cleared stays cleared. A raid takes away some of these squads or some of their members (EnemyRange), so
    // nothing here may need a certain squad: no crate, no door and no quest place belongs to one.
    // Furniture is in OldTownRooms, streets and tunnel in OldTownDressing.
    public static partial class OldTownLayout
    {
        static Member M(string prefab, int count = 1) => new Member(prefab, count);

        // ----- people -----

        // 27 with the boss. A house has two of them at most on its ground floor, every second house has nobody at all.
        public static readonly Squad[] Squads =
        {
            // the ground: two who watch who comes in, two rounds through the open
            new Squad("gate_watch", OldTownZone.CityGate, -61f, -60f, 0, false, M(EnemyRoster.Scavenger), M(EnemyRoster.Raider)).Camp(),
            new Squad("market_round", OldTownZone.MarketSquare, 2f, 22.6f, 0, false, M(EnemyRoster.Rifleman), M(EnemyRoster.Shotgunner)).Patrol(2f, 22.6f, 13f, 14f, 6f, 1f, -7f, 2f, -10f, 16f, -6f, 22.6f),
            new Squad("tram_round", OldTownZone.TramStreet, 22f, -29f, 0, false, M(EnemyRoster.Stormer), M(EnemyRoster.Raider)).Patrol(22f, -29f, 46f, -29f, 22f, -29f, 6f, -26f, -20f, -26f, 6f, -26f),
            new Squad("theatre_guests", OldTownZone.TheatrePlace, 46f, -59f, 0, false, M(EnemyRoster.Shotgunner), M(EnemyRoster.Stormer)),

            // in the houses
            new Squad("tap_regulars", OldTownZone.LindenRow, -31.4f, 7.4f, 0, false, M(EnemyRoster.Tank), M(EnemyRoster.Raider)).Camp(),
            new Squad("tram_nine", OldTownZone.LindenRow, -43f, -18f, 1, false, M(EnemyRoster.Stormer)),
            new Squad("pharmacy_thieves", OldTownZone.GuildRow, 24.6f, 32f, 0, false, M(EnemyRoster.Rifleman), M(EnemyRoster.Raider)),
            new Squad("clock_thieves", OldTownZone.GuildRow, 41.4f, 7.4f, 0, false, M(EnemyRoster.Tank), M(EnemyRoster.Shotgunner)),
            new Squad("guild_two", OldTownZone.GuildRow, 63.2f, 8.4f, 1, false, M(EnemyRoster.Bomber)),

            // on the roofs, one marksman each (Snipers)
            Marksman(0), Marksman(1), Marksman(2), Marksman(3),

            // the smugglers in the tunnel: two camps on the northern platform, one round on the southern
            new Squad("smugglers_west", OldTownZone.Tunnel, -24f, -133.6f, 0, false, M(EnemyRoster.Raider), M(EnemyRoster.Shotgunner)).Camp(),
            new Squad("smugglers_east", OldTownZone.Tunnel, 24f, -134.4f, 0, false, M(EnemyRoster.Bomber), M(EnemyRoster.Rifleman)).Camp(),
            new Squad("smugglers_south", OldTownZone.Tunnel, -30f, -145.6f, 0, false, M(EnemyRoster.Stormer), M(EnemyRoster.Raider)).Patrol(-30f, -145.6f, -52f, -145.6f, -30f, -145.6f, -22f, -145.6f),

            // nobody else in the hall, he likes it quiet
            new Squad("bullnuss", OldTownZone.TownHall, OldTownPlan.BossHome.x, OldTownPlan.BossHome.z, 0, true, M(EnemyRoster.Bullnuss)),
        };

        // The four posts of the design. OldTownContentTests holds them against Snipers (which another file sets up).
        static Squad Marksman(int number)
        {
            float[] x = { -41f, -24.4f, 24.4f, 42f }, z = { 30.4f, -8.4f, 15.6f, -17.6f };
            return new Squad("roof_" + (number + 1), OldTownZone.Rooftops, x[number], z[number], 2, false, M(EnemyRoster.Marksman));
        }

        // Every raid finds the same town. What changes is who is there (EnemyRange), the events and what the crates hold.
        public static readonly MapVariant[] Variants = new MapVariant[0];

        // ----- what stands -----

        // Streets, tunnel and everything in and on the houses, in one list.
        public static readonly Prop[] Props = AllProps();

        static Prop[] AllProps()
        {
            var list = new List<Prop>(OldTownDressing.Streets);
            list.AddRange(OldTownDressing.Below);
            list.AddRange(OldTownRooms.Props());
            return list.ToArray();
        }

        // ----- loot -----

        // Yaw of a crate: its lid opens to the north at 0. Against a wall:
        const float South = 0f, West = 90f, North = 180f, East = 270f;

        static ContainerSpot C(string model, OldTownZone zone, float x, float z, float yaw = 0f) => new ContainerSpot(model, zone, x, z, 0, yaw);

        // in or on a house, meters from its middle
        static ContainerSpot H(string model, string house, int level, float x, float z, float yaw)
        {
            Vector3 at = OldTownRooms.On(house, x, z, 0f);
            OldTownZone zone = level == 2 ? OldTownZone.Rooftops : at.x < 0f ? OldTownZone.LindenRow : OldTownZone.GuildRow;
            return new ContainerSpot(model, zone, at.x, at.z, level, yaw);
        }

        // in the chamber behind an hour door: so far behind it, right of the middle
        static ContainerSpot V(string model, OldTownZone zone, int door, float right, float behind, float yaw)
        {
            Vector3 at = OldTownPlan.HourDoors[door];
            return new ContainerSpot(model, zone, at.x + right, at.z + behind, 0, yaw);
        }

        // Every house is worth the way in: something small below, something better in the flat, now and then the good things on
        // the roof. What it is fits who lived there.
        public static readonly ContainerSpot[] Containers =
        {
            // ----- Linden Row -----
            H("Suitcase", "nw1", 0, -6f, -3f, West), H("Footlocker", "nw1", 1, -5.6f, -6.2f, South), H("MedicalBox", "nw1", 1, 1.6f, 6.2f, North),
            H("Toolbox", "nw2", 0, -6.2f, -3f, West), H("Suitcase", "nw2", 1, -5.6f, -6f, South), H("DuffelBag", "nw2", 1, 1.4f, 6.1f, North),
            H("Toolbox", "nw3", 0, 1.6f, 6.2f, North), H("SupplyCrate", "nw3", 0, -5f, -1.6f, West), H("Footlocker", "nw3", 1, 4.9f, 0.6f, North), H("WeaponCase", "nw3", 2, -5f, 3f, West),
            H("AmmoCan", "w1", 0, -6.2f, -2.4f, West), H("Suitcase", "w1", 1, -5.6f, -6f, South), H("DuffelBag", "w1", 1, 1.4f, 6.1f, North),
            H("SupplyCrate", "w2", 0, -6f, 3f, West), H("MedicalBox", "w2", 0, 2.4f, 6.2f, North), H("Footlocker", "w2", 1, -5.6f, -6.2f, South),
            H("SupplyCrate", "w3", 0, 1.6f, 6f, North), H("AmmoCan", "w3", 0, -5.3f, -1.1f, West), H("WeaponCase", "w3", 1, 4.7f, 0.6f, North), H("Suitcase", "w3", 2, 4.4f, -5.8f, South),
            H("ScrapPile", "sw1", 0, 2.3f, 6f, North), H("DuffelBag", "sw1", 1, -5.6f, -6.1f, South), H("Footlocker", "sw1", 1, 1.4f, 6.2f, North),
            H("Toolbox", "sw2", 0, -6.2f, -2.4f, West), H("SupplyCrate", "sw2", 1, -5.6f, -6f, South), H("Suitcase", "sw2", 1, 1.4f, 6.1f, North), H("AmmoCan", "sw2", 2, -6.2f, 1.8f, West),
            H("Suitcase", "sw3", 0, 1.6f, 6f, North), H("MedicalBox", "sw3", 1, 5f, 0.6f, North), H("WeaponCase", "sw3", 2, 5f, 1.9f, East),

            // ----- Guild Row -----
            H("MedicalBox", "ne1", 0, -5f, 0.5f, North), H("MedicalBox", "ne1", 0, -5.1f, 3.2f, West), H("SupplyCrate", "ne1", 1, -5f, -1.6f, West),
            H("Toolbox", "ne2", 0, -6.2f, -3f, West), H("WeaponCase", "ne2", 1, -5.6f, -6.2f, South), H("Suitcase", "ne2", 1, 1.4f, 6.1f, North), H("DuffelBag", "ne2", 2, 2.2f, 5.9f, North),
            H("Footlocker", "ne3", 0, 2.4f, 6.2f, North), H("ArmoredCrate", "ne3", 1, -5.6f, -5.9f, South), H("DuffelBag", "ne3", 1, 1.4f, 6.1f, North), H("SupplyCrate", "ne3", 2, -5.8f, -5.6f, West),
            H("Suitcase", "e1", 0, 1.6f, 6f, North), H("Suitcase", "e1", 1, -5f, -1.6f, West), H("DuffelBag", "e1", 1, 1.3f, 6.1f, North), H("WeaponCase", "e1", 2, 5f, 1.8f, East),
            H("Toolbox", "e2", 0, -6.2f, 3f, West), H("AmmoCan", "e2", 0, 2.4f, 6.3f, North), H("SupplyCrate", "e2", 1, -5.6f, -6f, South), H("WeaponCase", "e2", 1, 1.2f, 6.2f, North),
            H("ScrapPile", "e3", 0, 2.3f, 6f, North), H("Footlocker", "e3", 1, -5.6f, -6.2f, South), H("MedicalBox", "e3", 1, 1.6f, 6.2f, North), H("ArmoredCrate", "e3", 2, 5.3f, -2.8f, East),
            H("Toolbox", "se1", 0, -5.1f, 3.2f, West), H("DuffelBag", "se1", 1, -5f, -1.6f, West), H("SupplyCrate", "se1", 2, 0.9f, 4f, West),
            H("SupplyCrate", "se2", 0, 2.4f, 6f, North), H("WeaponCase", "se2", 1, -5.6f, -6.2f, South), H("Suitcase", "se2", 1, 1.4f, 6.1f, North), H("AmmoCan", "se2", 2, 6.2f, 1.8f, East),
            H("Toolbox", "se3", 0, -6.2f, -3f, West), H("Footlocker", "se3", 1, -5.6f, -6.2f, South), H("SupplyCrate", "se3", 1, 1.4f, 6f, North),

            // ----- the streets -----
            C("Suitcase", OldTownZone.CityGate, -53.8f, -64.6f, North), C("DuffelBag", OldTownZone.CityGate, -78.4f, -58f, West), C("ScrapPile", OldTownZone.CityGate, -78.6f, -47.6f, West), C("Footlocker", OldTownZone.CityGate, 1f, -52f, North),
            C("SupplyCrate", OldTownZone.MarketSquare, -13.4f, 28.8f, North), C("Toolbox", OldTownZone.MarketSquare, 13.2f, 30.2f, North), C("DuffelBag", OldTownZone.MarketSquare, -18.4f, -17f, West), C("AmmoCan", OldTownZone.MarketSquare, 18.6f, -8.6f, East),
            C("MedicalBox", OldTownZone.TramStreet, 22f, -43.6f, North), C("SupplyCrate", OldTownZone.TramStreet, 35.4f, -43f, North), C("Suitcase", OldTownZone.TramStreet, -56f, -43f, North), C("ScrapPile", OldTownZone.TramStreet, 66f, -43f, North),

            // ----- the theatre: foyer, between the seats and behind the stage -----
            C("Suitcase", OldTownZone.TheatrePlace, 37.4f, -49.4f, West), C("MedicalBox", OldTownZone.TheatrePlace, 46.2f, -47.2f, North), C("SupplyCrate", OldTownZone.TheatrePlace, 59.8f, -48.2f, North), C("WeaponCase", OldTownZone.TheatrePlace, 64.6f, -53f, East),
            C("ArmoredCrate", OldTownZone.TheatrePlace, 57.4f, -48.2f, North),

            // ----- the town hall: along the walls, around his floor -----
            C("ArmoredCrate", OldTownZone.TownHall, -16f, 71.3f, North), C("WeaponCase", OldTownZone.TownHall, 12f, 71.6f, North), C("SupplyCrate", OldTownZone.TownHall, -8f, 72f, North), C("AmmoCan", OldTownZone.TownHall, -18.2f, 58f, West), C("MedicalBox", OldTownZone.TownHall, 17.5f, 50f, East),

            // ----- behind the hour doors -----
            V("ArmoredCrate", OldTownZone.TownHall, 0, 0f, 1.1f, North),
            V("ArmoredCrate", OldTownZone.TramStreet, 1, 0f, 2.4f, North), V("WeaponCase", OldTownZone.TramStreet, 1, 1.1f, 0.95f, East),
            V("WeaponCase", OldTownZone.TramStreet, 2, 0f, 2.55f, North), V("SupplyCrate", OldTownZone.TramStreet, 2, -0.95f, 1.1f, West),

            // ----- the tunnel: whatever was to leave the town without papers -----
            C("WeaponCase", OldTownZone.Tunnel, -21.2f, -128.9f, North), C("SupplyCrate", OldTownZone.Tunnel, -36.4f, -129.4f, North), C("AmmoCan", OldTownZone.Tunnel, -18f, -129f, North), C("Suitcase", OldTownZone.Tunnel, -43f, -129f, North),
            C("WeaponCase", OldTownZone.Tunnel, 29.6f, -128.8f, North), C("MedicalBox", OldTownZone.Tunnel, 17f, -129f, North), C("DuffelBag", OldTownZone.Tunnel, 43.4f, -129f, North),
            C("ArmoredCrate", OldTownZone.Tunnel, -40.6f, -150.8f, South), C("SupplyCrate", OldTownZone.Tunnel, 27.4f, -150.6f, South), C("DuffelBag", OldTownZone.Tunnel, -24f, -150.6f, South), C("ScrapPile", OldTownZone.Tunnel, 47f, -150.4f, South),
        };

        // Containers of a zone with tier 1 or 2 get extra items from Loot_Tier<n>.
        public static int LootTier(OldTownZone zone)
        {
            switch (zone)
            {
                case OldTownZone.CityGate:
                case OldTownZone.LindenRow:
                case OldTownZone.MarketSquare: return 1;
                default: return 2;
            }
        }

        // How hard a zone is for veterans and champions (SquadTiers). Few enemies on this map, so more of them are elites than
        // the hardness of the zone in the design alone would give: at least four in nearly every raid, even with the smallest crowd.
        public static float Difficulty(OldTownZone zone)
        {
            switch (zone)
            {
                case OldTownZone.CityGate: return 0.5f;
                case OldTownZone.LindenRow:
                case OldTownZone.TramStreet: return 0.65f;
                case OldTownZone.MarketSquare: return 0.7f;
                case OldTownZone.GuildRow:
                case OldTownZone.TheatrePlace:
                case OldTownZone.Tunnel: return 0.75f;
                case OldTownZone.Rooftops: return 0.8f;
                default: return 0.95f;
            }
        }
    }
}
