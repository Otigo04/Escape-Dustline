using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    public enum OldTownZone { CityGate, LindenRow, MarketSquare, GuildRow, TramStreet, TheatrePlace, Rooftops, TownHall, Tunnel }

    // The numbers of Old Tungelheim that the layout, the mechanics, the boss and the models share (contract, see
    // docs/superpowers/specs/2026-12-23-old-tungelheim-design.md). Everything else about the map is in OldTownLayout.
    // Meters, centered on (0, 0), +z is north, the camera looks from (-x, -z). Three storeys of 4 m (World/Storeys): the
    // streets at 0, the upper flats at 4, the roofs at 8. The tram tunnel lies apart in the south, on level 0, and is
    // reached through its stairs with a short fade.
    public static class OldTownPlan
    {
        public const string MapId = "oldtown";
        public const string SceneName = "Raid_OldTown";
        public const float Half = 80f;
        public const float RoofLevel = 8f;

        // A house to walk into: ground floor, upper flat, flat roof terrace. Every one is 14 m deep (z) and 12 or 14 m wide
        // (x), the door is in the middle of the southern side. RoofStairs: its stairs go on up to the roof.
        public readonly struct House
        {
            public readonly string Id;
            public readonly Rect Area;
            public readonly bool RoofStairs;

            public House(string id, float x, float z, float width, bool roofStairs)
            {
                Id = id;
                Area = new Rect(x, z, width, HouseDepth);
                RoofStairs = roofStairs;
            }
        }

        public const float HouseDepth = 14f;

        // Rows with alleys of 4 m between the houses (jumped over on the roofs) and streets of 10 m between the rows.
        public static readonly House[] Houses =
        {
            new House("nw1", -70f, 28f, 14f, false), new House("nw2", -52f, 28f, 14f, true), new House("nw3", -34f, 28f, 12f, false),
            new House("w1", -70f, 4f, 14f, true), new House("w2", -52f, 4f, 14f, false), new House("w3", -34f, 4f, 12f, true),
            new House("sw1", -70f, -20f, 14f, false), new House("sw2", -52f, -20f, 14f, true), new House("sw3", -34f, -20f, 12f, false),
            new House("ne1", 22f, 28f, 12f, true), new House("ne2", 38f, 28f, 14f, false), new House("ne3", 56f, 28f, 14f, true),
            new House("e1", 22f, 4f, 12f, false), new House("e2", 38f, 4f, 14f, true), new House("e3", 56f, 4f, 14f, false),
            new House("se1", 22f, -20f, 12f, true), new House("se2", 38f, -20f, 14f, false), new House("se3", 56f, -20f, 14f, true),
        };

        public enum LinkKind
        {
            // run at the edge and leap across the alley, both ways
            Jump,
            // a bridge to walk on (part of the NavMesh, enemies use it too), both ways
            Bridge,
            // slide along a cable, from From to To only
            Zipline,
            // jump down onto a market awning and from there to the street, from From to To only
            Awning
        }

        // The ways between the roofs. From and To are where the feet stand.
        public readonly struct Link
        {
            public readonly string Id;
            public readonly LinkKind Kind;
            public readonly Vector3 From, To;

            public Link(string id, LinkKind kind, Vector3 from, Vector3 to)
            {
                Id = id;
                Kind = kind;
                From = from;
                To = to;
            }
        }

        const float R = RoofLevel;

        public static readonly Link[] Links =
        {
            new Link("nw12", LinkKind.Jump, new Vector3(-57.2f, R, 35f), new Vector3(-50.8f, R, 35f)),
            new Link("nw23", LinkKind.Jump, new Vector3(-39.2f, R, 35f), new Vector3(-32.8f, R, 35f)),
            new Link("w12", LinkKind.Jump, new Vector3(-57.2f, R, 11f), new Vector3(-50.8f, R, 11f)),
            new Link("w23", LinkKind.Bridge, new Vector3(-39.2f, R, 11f), new Vector3(-32.8f, R, 11f)),
            new Link("sw12", LinkKind.Bridge, new Vector3(-57.2f, R, -13f), new Vector3(-50.8f, R, -13f)),
            new Link("sw23", LinkKind.Jump, new Vector3(-39.2f, R, -13f), new Vector3(-32.8f, R, -13f)),
            new Link("ne12", LinkKind.Jump, new Vector3(32.8f, R, 35f), new Vector3(39.2f, R, 35f)),
            new Link("ne23", LinkKind.Bridge, new Vector3(50.8f, R, 35f), new Vector3(57.2f, R, 35f)),
            new Link("e12", LinkKind.Bridge, new Vector3(32.8f, R, 11f), new Vector3(39.2f, R, 11f)),
            new Link("e23", LinkKind.Jump, new Vector3(50.8f, R, 11f), new Vector3(57.2f, R, 11f)),
            new Link("se12", LinkKind.Jump, new Vector3(32.8f, R, -13f), new Vector3(39.2f, R, -13f)),
            new Link("se23", LinkKind.Jump, new Vector3(50.8f, R, -13f), new Vector3(57.2f, R, -13f)),
            // across the streets, 10 m
            new Link("linden", LinkKind.Bridge, new Vector3(-45f, R, 16.8f), new Vector3(-45f, R, 29.2f)),
            new Link("canal", LinkKind.Bridge, new Vector3(-63f, R, -7.2f), new Vector3(-63f, R, 5.2f)),
            new Link("guild", LinkKind.Bridge, new Vector3(45f, R, 16.8f), new Vector3(45f, R, 29.2f)),
            new Link("cooper", LinkKind.Bridge, new Vector3(63f, R, -7.2f), new Vector3(63f, R, 5.2f)),
            // over the heads of the whole market
            new Link("market_zip", LinkKind.Zipline, new Vector3(-23.2f, R, 13f), new Vector3(23.2f, R, -9f)),
            new Link("tower_zip", LinkKind.Zipline, new Vector3(-23.2f, R, 29.3f), new Vector3(-10f, 0f, -8f)),
            // down into the market, soft
            new Link("awning_w", LinkKind.Awning, new Vector3(-23.2f, R, 8f), new Vector3(-17.5f, 0f, 8f)),
            new Link("awning_e", LinkKind.Awning, new Vector3(23.2f, R, 8f), new Vector3(17.5f, 0f, 8f)),
            new Link("awning_n", LinkKind.Awning, new Vector3(23.2f, R, 35f), new Vector3(17.5f, 0f, 35f)),
        };

        // The market between the two halves of the town.
        public static readonly Rect Market = Rect.MinMaxRect(-20f, -20f, 20f, 40f);
        // The old tram line runs from west to east through here.
        public const float TramZ = -30f, TramWidth = 10f;

        // The town hall: a burnt-out council hall without a roof (the arena), the clock tower at its western corner.
        public static readonly Rect TownHall = Rect.MinMaxRect(-20f, 44f, 20f, 74f);
        public static readonly Vector3 ClockTower = new Vector3(-26f, 0f, 53f);
        public static readonly Vector3 BossHome = new Vector3(0f, 0f, 60f);
        // the floor of the hall, free of walls; the columns stand in it
        public static readonly Rect Arena = Rect.MinMaxRect(-18f, 46f, 18f, 72f);
        public const float BossLeash = 24f;
        // The Bullnuss runs into these: a column breaks, and he is dazed. 1.6 m thick.
        public static readonly Vector3[] Columns =
        {
            new Vector3(-10f, 0f, 53f), new Vector3(0f, 0f, 51f), new Vector3(10f, 0f, 53f),
            new Vector3(-10f, 0f, 66f), new Vector3(0f, 0f, 69f), new Vector3(10f, 0f, 66f),
        };
        // the great bell that fell through the roof
        public static readonly Vector3 FallenBell = new Vector3(14f, 0f, 60f);

        // The theatre in the south east (hall and stage, one storey, walk in from the west).
        public static readonly Rect Theatre = Rect.MinMaxRect(34f, -72f, 66f, -46f);

        // The tunnel: two platforms and the track between them, on level 0, far away from the town.
        public static readonly Rect Tunnel = Rect.MinMaxRect(-64f, -152f, 64f, -128f);
        public const float TunnelTrackZ = -140f, TunnelTrackWidth = 6f;

        // A stair between the town and the tunnel, 1 m in front of its steps on both sides.
        public readonly struct TunnelStair
        {
            public readonly string Id, Name;
            public readonly Vector3 Town, Below;

            public TunnelStair(string id, string name, Vector3 town, Vector3 below)
            {
                Id = id;
                Name = name;
                Town = town;
                Below = below;
            }
        }

        public static readonly TunnelStair[] Stairs =
        {
            new TunnelStair("linden", "Linden Station", new Vector3(-75f, 0f, 23f), new Vector3(-50f, 0f, -132f)),
            new TunnelStair("market", "Market Station", new Vector3(0f, 0f, -38f), new Vector3(0f, 0f, -148f)),
            new TunnelStair("theatre", "Theatre Station", new Vector3(74f, 0f, -42f), new Vector3(50f, 0f, -132f)),
        };

        // The clock strikes every "hour" (a raid second is not a second on its face). It never calls an enemy.
        public const float FirstBell = 180f, BellEvery = 240f, BellSeconds = 14f;

        // Doors that only open at the stroke, one after the other, for OpenSeconds.
        public static readonly Vector3[] HourDoors = { new Vector3(-26f, 0f, 47f), new Vector3(30f, 0f, -45f), new Vector3(-60f, 0f, -44f) };
        public const float HourDoorSeconds = 50f;

        public static bool InTunnel(Vector3 point) => point.z < -Half - 20f;

        // The house whose footprint this is in, null if none.
        public static House? HouseAt(float x, float z)
        {
            foreach (House h in Houses)
                if (h.Area.Contains(new Vector2(x, z)))
                    return h;
            return null;
        }

        // Every roof can be reached on foot from a stair: which houses that holds for, by the links that work both ways.
        public static HashSet<string> ReachableRoofs()
        {
            var reached = new HashSet<string>();
            foreach (House h in Houses)
                if (h.RoofStairs)
                    reached.Add(h.Id);
            for (bool more = true; more;)
            {
                more = false;
                foreach (Link link in Links)
                {
                    if (link.Kind != LinkKind.Jump && link.Kind != LinkKind.Bridge)
                        continue;
                    string a = HouseAt(link.From.x, link.From.z)?.Id, b = HouseAt(link.To.x, link.To.z)?.Id;
                    if (a == null || b == null || reached.Contains(a) == reached.Contains(b))
                        continue;
                    reached.Add(a);
                    reached.Add(b);
                    more = true;
                }
            }
            return reached;
        }
    }
}
