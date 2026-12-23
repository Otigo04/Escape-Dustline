using System.Collections.Generic;
using Dustline.Enemies;
using UnityEngine;
using Road = Dustline.Raid.SuburbsLayout.Road;
using Member = Dustline.Raid.SuburbsLayout.Member;
using Exit = Dustline.Raid.ValeriaLayout.Exit;

namespace Dustline.Raid
{
    // Everything fixed about Old Tungelheim, as plain data. The numbers shared with the mechanics, the boss and the models
    // are in OldTownPlan; design and zone table: docs/superpowers/specs/2026-12-23-old-tungelheim-design.md. Built by
    // Dustline > Build Old Tungelheim, checked by OldTownCheck. This part: zones, starts, exits, ways, what stands, what the
    // mechanics use, and the types of the lists in OldTownLayout.Content.cs (Squads, Containers, Props, Variants, LootTier,
    // Difficulty). Landmarks, FacadeRows, CityWalls, Barricades, Houses with their Fronts, Vaults, bridges and tunnel pieces
    // are placed by the builder: they do not belong into Props.
    // Every position has its feet on its storey: y = 0, 4 or 8 (At).
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class OldTownLayout
    {
        public const string MapId = OldTownPlan.MapId;
        public const float Half = OldTownPlan.Half;
        public const float BossLeash = OldTownPlan.BossLeash;

        static Vector2 V(float x, float z) => new Vector2(x, z);
        public static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);
        public static Vector2 Turn(Vector2 v, float yaw) => HarvestLayout.Turn(v, yaw);
        static Rect Box(float x1, float z1, float x2, float z2) => Rect.MinMaxRect(x1, z1, x2, z2);

        // a place on a storey, 0 to 2
        public static Vector3 At(float x, float z, int level = 0) => new Vector3(x, level * World.Storeys.Height, z);
        public static int LevelOf(Vector3 p) => World.Storeys.FloorOf(p.y);

        // ----- types of the content -----

        // A squad keeps to its storey: the waypoints lie on the level of its post.
        public sealed class Squad
        {
            public readonly string Id;
            public readonly OldTownZone Zone;
            public readonly Vector3 Position;
            public readonly bool Boss;
            public readonly Member[] Members;
            public SquadRoutine Routine { get; private set; } = SquadRoutine.Guard;
            public Vector3[] Waypoints { get; private set; } = new Vector3[0];
            // only in raids that roll this variant (RaidVariety), null = always there
            public string Variant { get; private set; }
            public int Level => LevelOf(Position);

            public Squad(string id, OldTownZone zone, float x, float z, int level, bool boss, params Member[] members)
            {
                Id = id;
                Zone = zone;
                Position = At(x, z, level);
                Boss = boss;
                Members = members;
            }

            public Squad Camp()
            {
                Routine = SquadRoutine.Camp;
                return this;
            }

            public Squad Patrol(params float[] xz)
            {
                Routine = SquadRoutine.Patrol;
                Waypoints = new Vector3[xz.Length / 2];
                for (int i = 0; i < Waypoints.Length; i++)
                    Waypoints[i] = At(xz[i * 2], xz[i * 2 + 1], Level);
                return this;
            }

            public Squad Optional(string variant)
            {
                Variant = variant;
                return this;
            }
        }

        public readonly struct ContainerSpot
        {
            public readonly string Model;
            public readonly OldTownZone Zone;
            public readonly float X, Z, Yaw;
            public readonly int Level;
            // only in raids that roll this variant (RaidVariety), null = always there
            public readonly string Variant;

            public ContainerSpot(string model, OldTownZone zone, float x, float z, int level = 0, float yaw = 0f, string variant = null)
            {
                Model = model;
                Zone = zone;
                X = x;
                Z = z;
                Level = level;
                Yaw = yaw;
                Variant = variant;
            }

            public Vector3 Position => At(X, Z, Level);
        }

        // A piece of OldTownKit (full name, "Town_Bench"). Front -z, turned by Yaw.
        public readonly struct Prop
        {
            public readonly string Piece;
            public readonly float X, Z, Yaw;
            public readonly int Level;
            public readonly string Variant;

            public Prop(string piece, float x, float z, float yaw = 0f, int level = 0, string variant = null)
            {
                Piece = piece;
                X = x;
                Z = z;
                Yaw = yaw;
                Level = level;
                Variant = variant;
            }

            public Vector3 Position => At(X, Z, Level);
        }

        public readonly struct QuestSpot
        {
            public readonly string Id;
            public readonly Vector2 Flat;
            public readonly float Radius;
            public readonly int Floor;

            public QuestSpot(string id, float x, float z, int floor, float radius)
            {
                Id = id;
                Flat = new Vector2(x, z);
                Floor = floor;
                Radius = radius;
            }

            public Vector3 Position => At(Flat.x, Flat.y, Floor);
        }

        // ----- zones -----

        public readonly struct ZoneArea
        {
            public readonly OldTownZone Zone;
            public readonly Rect Area;

            public ZoneArea(OldTownZone zone, Rect area)
            {
                Zone = zone;
                Area = area;
            }
        }

        // The first one that holds a point counts. Roofs are a zone of their own, whatever house they are on.
        public static readonly ZoneArea[] Zones =
        {
            new ZoneArea(OldTownZone.TownHall, Box(-32f, 42f, 24f, 80f)),
            new ZoneArea(OldTownZone.MarketSquare, Box(-21f, -21f, 21f, 42f)),
            new ZoneArea(OldTownZone.TramStreet, Box(-80f, -46f, 80f, -21f)),
            new ZoneArea(OldTownZone.LindenRow, Box(-80f, -21f, -21f, 80f)),
            new ZoneArea(OldTownZone.GuildRow, Box(21f, -21f, 80f, 80f)),
            new ZoneArea(OldTownZone.TheatrePlace, Box(14f, -80f, 80f, -46f)),
            new ZoneArea(OldTownZone.CityGate, Box(-80f, -80f, 14f, -46f)),
        };

        public static OldTownZone ZoneAt(Vector3 p)
        {
            if (OldTownPlan.InTunnel(p))
                return OldTownZone.Tunnel;
            if (LevelOf(p) == 2)
                return OldTownZone.Rooftops;
            foreach (ZoneArea zone in Zones)
                if (zone.Area.Contains(Flat(p)))
                    return zone.Zone;
            return OldTownZone.TramStreet;
        }

        // ----- starts and exits -----

        // One of these is rolled per raid (RaidSpawns), the first is PlayerStart. All on the streets at the edge: the green in
        // front of the city wall, the lawn behind it, the back of the theatre, the north east corner, the north west corner, the
        // western end of the tram street. No enemy stands within StartClear of any of them.
        public static readonly Vector2[] PlayerStarts = { V(-36f, -74f), V(8f, -74f), V(75f, -74f), V(76f, 46f), V(-76f, 46f), V(-76f, -22f) };
        public static readonly Vector3 PlayerStart = At(PlayerStarts[0].x, PlayerStarts[0].y);
        public const float StartClear = 25f;
        public static readonly Vector3 BossHome = OldTownPlan.BossHome;

        public const string GateExit = "city_gate", TramExit = "last_line", RopeExit = "tower_rope";

        public static readonly Exit[] Exits =
        {
            new Exit(GateExit, "City Gate", -76f, -74f, ExitRule.Always, 0f, 0f, 90f),
            // in the tunnel, a tram comes for you, and everybody down there hears it
            new Exit(TramExit, "Last Line", 58f, -140f, ExitRule.CallIn, 0f, 0f, 120f),
            // on the roof of nw3, clear of the start of the zip line tower_zip, open after the second stroke of the clock
            new Exit(RopeExit, "Tower Rope", -23.4f, 37f, ExitRule.TwoBells, 0f, 0f, 120f),
        };
        // Exit has no storey of its own
        public static int ExitLevel(Exit exit) => exit.Id == RopeExit ? 2 : 0;
        public static Vector3 ExitPosition(Exit exit) => At(exit.Position.x, exit.Position.z, ExitLevel(exit));

        public static readonly QuestSpot[] QuestPlaces =
        {
            new QuestSpot("t_gate", -66f, -64f, 0, 6f), new QuestSpot("t_fountain", 0f, 12f, 0, 5f), new QuestSpot("t_bakery", -45f, 11f, 0, 6f), new QuestSpot("t_dolls", -63f, 35f, 1, 6f),
            new QuestSpot("t_pigeons", -28f, 11f, 2, 6f), new QuestSpot("t_clockmaker", 45f, 11f, 0, 6f), new QuestSpot("t_printer", 63f, 35f, 1, 6f), new QuestSpot("t_garden", 28f, 35f, 2, 6f),
            new QuestSpot("t_tram", -8f, -30f, 0, 5f), new QuestSpot("t_stage", 56f, -59f, 0, 6f), new QuestSpot("t_platform", -20f, -132f, 0, 6f), new QuestSpot("t_hall", 0f, 60f, 0, 10f),
            // whole quarters, the exits and the hour doors
            new QuestSpot("t_linden", -46f, 11f, 0, 24f), new QuestSpot("t_tunnel", 0f, -140f, 0, 12f), new QuestSpot("t_theatre", 50f, -59f, 0, 13f),
            new QuestSpot("t_exit_gate", -76f, -74f, 0, 8f), new QuestSpot("t_exit_line", 58f, -140f, 0, 8f), new QuestSpot("t_exit_rope", -23f, 37f, 2, 8f),
            new QuestSpot("t_hour_1", -26f, 48f, 0, 3f), new QuestSpot("t_hour_2", 30f, -43f, 0, 3f), new QuestSpot("t_hour_3", -60f, -42f, 0, 3f),
        };

        // Marksmen on the roofs, behind the railing on the side they watch. Nobody else stands here.
        public readonly struct Sniper
        {
            public readonly string House;
            public readonly Vector3 Position;
            // where he looks, 0 = north, 90 = east
            public readonly float Yaw;

            public Sniper(string house, float x, float z, float yaw)
            {
                House = house;
                Position = At(x, z, 2);
                Yaw = yaw;
            }
        }

        public static readonly Sniper[] Snipers =
        {
            // over Linden Street, over the south of the market, over the market from the east, over the tram street
            new Sniper("nw2", -41f, 30.4f, 180f), new Sniper("sw3", -24.4f, -8.4f, 90f), new Sniper("e1", 24.4f, 15.6f, 270f), new Sniper("se2", 42f, -17.6f, 180f),
        };

        // ----- closed chambers -----

        // A strong room of a few square meters with one opening in its front, closed by an hour door or a shutter. Door = the
        // middle of the opening on the ground, the way out is -z turned by Yaw. The builder makes walls and roof, the mechanics
        // the leaf that closes it and what lies inside.
        public readonly struct Vault
        {
            public readonly string Id;
            public readonly Vector3 Door;
            public readonly float Yaw;
            // inside, without the walls
            public readonly float Width, Depth;

            public Vault(string id, Vector3 door, float yaw, float width, float depth)
            {
                Id = id;
                Door = door;
                Yaw = yaw;
                Width = width;
                Depth = depth;
            }

            // a point inside: right of the middle, and so far behind the door
            public Vector3 Inside(float right, float behind)
            {
                Vector2 off = Turn(new Vector2(right, behind), Yaw);
                return Door + new Vector3(off.x, 0f, off.y);
            }

            // where the crate stands: at the back wall
            public Vector3 Loot => Inside(0f, Depth - 0.55f);
            // beside the door, against the left wall: what is there in every raid, turned by Yaw + 90
            public Vector3 Beside => Inside(-1.1f, 1.25f);

            // the ground it takes, walls included
            public Rect Area
            {
                get
                {
                    Vector2 a = Flat(Inside(-Width * 0.5f - VaultWall, -0.25f)), b = Flat(Inside(Width * 0.5f + VaultWall, Depth + VaultWall));
                    return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
                }
            }
        }

        public const float VaultWall = 0.3f, VaultHeight = 3.4f;

        // behind the hour doors, in the order of OldTownPlan.HourDoors: the porch in front of the clock tower (its foot is solid), the property room of the
        // theatre, the old customs vault on the tram street
        public static readonly Vault[] HourVaults =
        {
            new Vault("tower", OldTownPlan.HourDoors[0], 0f, 3f, 2f), new Vault("theatre", OldTownPlan.HourDoors[1], 0f, 3f, 3f), new Vault("customs", OldTownPlan.HourDoors[2], 0f, 3f, 3f)
        };

        // Lights On: lock-up shops at the edge of the town, their shutters go up while there is power. 3 m wide.
        public static readonly Vault[] Shutters =
        {
            new Vault("shutter_north_west", At(-46f, 50.2f), 0f, 3f, 2.6f), new Vault("shutter_north_east", At(46f, 50.2f), 0f, 3f, 2.6f), new Vault("shutter_east", At(79.8f, -13f), 90f, 3f, 2.6f)
        };

        // ----- the events -----

        public readonly struct EventSpot
        {
            public readonly string Id;
            public readonly Vector3 Position;
            public readonly float Radius;

            public EventSpot(string id, float x, float z, float radius)
            {
                Id = id;
                Position = At(x, z);
                Radius = radius;
            }
        }

        // the middle of each event, for the map and the banner
        public static readonly EventSpot[] EventSpots =
        {
            new EventSpot("lights_on", 0f, 8f, 60f), new EventSpot("last_tram", 0f, -27.8f, 10f), new EventSpot("opera_night", 56f, -59f, 30f), new EventSpot("runaway_float", 75f, 40f, 8f),
            // the point where the minute hand sticks in the ground, on the square in front of the town hall
            new EventSpot("falling_hand", -13f, 35f, 4f)
        };

        public static EventSpot FindEvent(string id) => System.Array.Find(EventSpots, e => e.Id == id);

        // The tram street has two tracks. On the southern one stands a dead tram, the northern one is free: The Last Tram comes
        // from the east, stops at the market and leaves in the west. Its doors open to the north (the model is turned by 90).
        public const float TramNorthZ = -27.8f, TramSouthZ = -32.2f, TramYaw = 90f;
        public static readonly Vector3[] TramCourse = { At(112f, TramNorthZ), At(-112f, TramNorthZ) };
        public static readonly Vector3 TramStop = At(0f, TramNorthZ);
        // the dead one
        public static readonly Vector3 OldTram = At(-8f, TramSouthZ);
        public const float OldTramYaw = 270f;

        // The way of the parade float: down the east street, along Guild Street, around the fountain and out along Canal Street.
        // FloatLane meters wide and kept free.
        public static readonly Vector3[] FloatCourse =
        {
            At(75f, 40f), At(75f, 27f), At(72f, 23f), At(24f, 23f), At(14f, 21f), At(9f, 13f), At(8f, 4f), At(0f, -1f), At(-24f, -1f), At(-70f, -1f), At(-75f, -5f), At(-75f, -18f)
        };
        public const float FloatLane = 4.6f;

        // ----- the tunnel stairs -----

        // The stairs lead away from the point in front of them: 0 = to the north, 180 = to the south (Town_StationStair, 5 x 6 m,
        // begins 1 m behind the point). The same turn on both sides.
        public static float StairYaw(string id) => id == "market" ? 180f : 0f;

        public static Rect StairArea(Vector3 front, float yaw) =>
            yaw > 90f ? Box(front.x - 2.5f, front.z - 7f, front.x + 2.5f, front.z - 1f) : Box(front.x - 2.5f, front.z + 1f, front.x + 2.5f, front.z + 7f);

        // ----- houses -----

        // How a house of OldTownPlan looks: its model, the front before its south wall, the color of its plaster.
        public readonly struct HouseLook
        {
            public readonly string Id, Name, Model, Front;
            public readonly Plaster Color;

            public HouseLook(string id, string name, string model, string front, Plaster color)
            {
                Id = id;
                Name = name;
                Model = model;
                Front = front;
                Color = color;
            }
        }

        public enum Plaster { Mustard, Salmon, Sage, Dove, Cream }

        // The railings of D open to the market in the east, those of E in the west: what a zipline or an awning needs.
        public static readonly HouseLook[] HouseLooks =
        {
            new HouseLook("nw1", "Doll Doctor", "Town_House_A", "Town_Front_Dolls", Plaster.Salmon), new HouseLook("nw2", "Linden Street 14", "Town_House_B", "Town_Front_Plain_A", Plaster.Sage),
            new HouseLook("nw3", "Rope Maker", "Town_House_D", "Town_Front_Plain_B", Plaster.Mustard),
            new HouseLook("w1", "Linden Street 3", "Town_House_C", "Town_Front_Plain_B", Plaster.Dove), new HouseLook("w2", "Bakery", "Town_House_A", "Town_Front_Bakery", Plaster.Cream),
            new HouseLook("w3", "The Brass Tap", "Town_House_D", "Town_Front_Pub", Plaster.Salmon),
            new HouseLook("sw1", "Flower Shop", "Town_House_B", "Town_Front_Flowers", Plaster.Cream), new HouseLook("sw2", "Tram Street 9", "Town_House_C", "Town_Front_Plain_A", Plaster.Mustard),
            new HouseLook("sw3", "Tailor", "Town_House_D", "Town_Front_Plain_B", Plaster.Dove),
            new HouseLook("ne1", "Pharmacy", "Town_House_E", "Town_Front_Pharmacy", Plaster.Cream), new HouseLook("ne2", "Guild Street 8", "Town_House_C", "Town_Front_Plain_A", Plaster.Salmon),
            new HouseLook("ne3", "Print Shop", "Town_House_B", "Town_Front_Print", Plaster.Dove),
            new HouseLook("e1", "Guest House", "Town_House_E", "Town_Front_Plain_A", Plaster.Sage), new HouseLook("e2", "Clockmaker", "Town_House_B", "Town_Front_Clock", Plaster.Mustard),
            new HouseLook("e3", "Guild Street 2", "Town_House_A", "Town_Front_Plain_B", Plaster.Salmon),
            new HouseLook("se1", "Tram Street 20", "Town_House_E", "Town_Front_Plain_B", Plaster.Mustard), new HouseLook("se2", "Tram Street 22", "Town_House_A", "Town_Front_Plain_A", Plaster.Dove),
            new HouseLook("se3", "Tram Street 24", "Town_House_C", "Town_Front_Plain_B", Plaster.Sage),
        };

        public static HouseLook LookOf(string house) => System.Array.Find(HouseLooks, l => l.Id == house);

        // before the south wall
        public const float FrontDepth = 0.8f;

        // the way in on the street side, and the one in the back; one meter before the wall
        public static Vector3 SouthDoor(OldTownPlan.House h) => At(h.Area.center.x, h.Area.yMin - 1.4f);
        public static Vector3 NorthDoor(OldTownPlan.House h) => At(h.Area.center.x, h.Area.yMax + 1f);

        // ----- what else stands -----

        public sealed class Landmark
        {
            public readonly string Id, Model;
            public readonly OldTownZone Zone;
            public readonly Vector3 Center;
            public readonly float Yaw;
            // one walks into it or through it, only its walls stand in the way
            public readonly bool Open;
            // the ground it takes, before its turn
            public readonly Vector2 Size;

            public Landmark(string id, OldTownZone zone, string model, float x, float z, float yaw, float width, float depth, bool open)
            {
                Id = id;
                Zone = zone;
                Model = model;
                Center = At(x, z);
                Yaw = yaw;
                Size = new Vector2(width, depth);
                Open = open;
            }

            public Rect Area
            {
                get
                {
                    bool turned = Mathf.Abs(Mathf.Repeat(Yaw, 180f) - 90f) < 1f;
                    Vector2 size = turned ? new Vector2(Size.y, Size.x) : Size;
                    return new Rect(Flat(Center) - size * 0.5f, size);
                }
            }
        }

        public static readonly Landmark[] Landmarks =
        {
            new Landmark("city_gate", OldTownZone.CityGate, "Town_CityGate", -68f, -66f, 0f, 14f, 6f, true),
            new Landmark("fountain", OldTownZone.MarketSquare, "Town_Fountain", 0f, 12f, 0f, 7f, 7f, false),
            new Landmark("tower", OldTownZone.TownHall, "Town_ClockTower", OldTownPlan.ClockTower.x, OldTownPlan.ClockTower.z, 0f, 8f, 8f, false),
            new Landmark("hall", OldTownZone.TownHall, "Town_Hall", OldTownPlan.TownHall.center.x, OldTownPlan.TownHall.center.y, 0f, 40f, 30f, true),
            new Landmark("theatre", OldTownZone.TheatrePlace, "Town_Theatre", OldTownPlan.Theatre.center.x, OldTownPlan.Theatre.center.y, 0f, 32f, 26f, true),
            // the back room of the platform, open towards the track
            new Landmark("tunnel_room", OldTownZone.Tunnel, "Town_TunnelRoom", 11f, -131.1f, 0f, 8f, 6f, true),
            new Landmark("old_tram", OldTownZone.TramStreet, "Town_TramWreck", -8f, TramSouthZ, OldTramYaw, 2.6f, 14f, true),
        };

        // Rows of houses nobody walks into, 3 m deep: they close the town in the north and east, their backs to the edge. South
        // and west has the camera, there runs the low city wall. Center = the middle of the row on the ground.
        public readonly struct FacadeRow
        {
            public readonly string Model;
            public readonly Vector3 Center;
            // 0 = its front looks south, 90 = west
            public readonly float Yaw, Width;

            public FacadeRow(string kind, float x, float z, float yaw, float width)
            {
                Model = "Town_FacadeRow_" + kind;
                Center = At(x, z);
                Yaw = yaw;
                Width = width;
            }

            public Rect Area => Yaw == 0f ? new Rect(Center.x - Width * 0.5f, Center.z - RowDepth * 0.5f, Width, RowDepth) : new Rect(Center.x - RowDepth * 0.5f, Center.z - Width * 0.5f, RowDepth, Width);
        }

        // North: the line the rows begin at. RowModel: how wide the model is, it is stretched to Width.
        public const float RowDepth = 3f, RowModel = 16f, NorthEnd = 50f, EastEnd = Half;

        public static readonly FacadeRow[] FacadeRows =
        {
            // the lane north of Linden Row, up to the clock tower
            new FacadeRow("A", -72f, 51.5f, 0f, 16f), new FacadeRow("B", -56.1f, 51.5f, 0f, 15.8f), new FacadeRow("A", -37.1f, 51.5f, 0f, 14.2f),
            // the lane north of Guild Row
            new FacadeRow("B", 26.1f, 51.5f, 0f, 12.2f), new FacadeRow("A", 38.2f, 51.5f, 0f, 12f), new FacadeRow("A", 55.9f, 51.5f, 0f, 16.2f), new FacadeRow("B", 72f, 51.5f, 0f, 16f),
            // the east street
            new FacadeRow("A", 81.5f, 42f, 90f, 16f), new FacadeRow("B", 81.5f, 26f, 90f, 16f), new FacadeRow("A", 81.5f, 10f, 90f, 16f), new FacadeRow("B", 81.5f, -4.6f, 90f, 13.2f), new FacadeRow("A", 81.5f, -19.9f, 90f, 10.2f),
            // behind the theatre
            new FacadeRow("B", 81.5f, -42.5f, 90f, 15f), new FacadeRow("A", 81.5f, -57.5f, 90f, 15f), new FacadeRow("B", 81.5f, -72.5f, 90f, 15f),
        };

        // Only to look at, over the roofs of the first line. Nobody gets there, nothing collides.
        public static readonly FacadeRow[] Skyline =
        {
            new FacadeRow("B", -66f, 61f, 0f, 16f), new FacadeRow("A", -49f, 63f, 0f, 16f), new FacadeRow("B", 32f, 63f, 0f, 16f), new FacadeRow("A", 49f, 61f, 0f, 16f), new FacadeRow("B", 66f, 63f, 0f, 16f),
            new FacadeRow("A", -14f, 81f, 0f, 16f), new FacadeRow("B", 3f, 81f, 0f, 16f), new FacadeRow("A", 20f, 81f, 0f, 16f),
            new FacadeRow("A", 92f, 50f, 90f, 16f), new FacadeRow("B", 93f, 33f, 90f, 16f), new FacadeRow("A", 92f, 14f, 90f, 16f), new FacadeRow("B", 93f, -4f, 90f, 16f), new FacadeRow("B", 92f, -52f, 90f, 16f), new FacadeRow("A", 93f, -69f, 90f, 16f),
            // both sides of the tram street outside the town
            new FacadeRow("B", 92f, -23.5f, 0f, 16f), new FacadeRow("A", 108f, -23.5f, 0f, 16f),
        };

        // The old city wall, built by the builder: from corner to corner along one axis, Height with its battlements.
        public readonly struct CityWall
        {
            public readonly Vector2 From, To;
            public readonly float Height;

            public CityWall(float x1, float z1, float x2, float z2, float height = 2.6f)
            {
                From = new Vector2(x1, z1);
                To = new Vector2(x2, z2);
                Height = height;
            }

            public bool AlongX => Mathf.Abs(To.x - From.x) > Mathf.Abs(To.y - From.y);

            public Rect Area
            {
                get
                {
                    Vector2 low = Vector2.Min(From, To), high = Vector2.Max(From, To), side = AlongX ? new Vector2(0f, CityWallThick * 0.5f) : new Vector2(CityWallThick * 0.5f, 0f);
                    return Rect.MinMaxRect(low.x - side.x, low.y - side.y, high.x + side.x, high.y + side.y);
                }
            }
        }

        public const float CityWallThick = 0.9f;
        const float WallAt = Half + CityWallThick * 0.5f;

        public static readonly CityWall[] CityWalls =
        {
            // west of the houses, open where the tram street leaves
            new CityWall(-WallAt, -25f, -WallAt, 53f), new CityWall(-WallAt, -65.55f, -WallAt, -35f),
            // the gate wall, with a breach at its eastern end, and its corner to the south
            new CityWall(-Half, -66f, -75f, -66f), new CityWall(-61f, -66f, -32f, -66f), new CityWall(-27f, -66f, -23.55f, -66f), new CityWall(-24f, -80f, -24f, -66.45f),
            // the south of the town
            new CityWall(-24.45f, -WallAt, 83f, -WallAt),
            // the green outside the gate ends at a low parapet over the old moat
            new CityWall(-WallAt, -80f, -WallAt, -66.45f, 1.1f), new CityWall(-80.9f, -WallAt, -72f, -WallAt, 1.1f), new CityWall(-64f, -WallAt, -24.45f, -WallAt, 1.1f),
        };

        // where streets leave the town: they go on out there, but not for us
        public static readonly Prop[] Barricades =
        {
            new Prop("Town_Barricade", -70.3f, -79f), new Prop("Town_Barricade", -65.6f, -79f), new Prop("Town_Barricade", -79f, -32.6f, 90f), new Prop("Town_Barricade", 79f, -32.6f, 90f),
        };

        // the columns of the tunnel, 1.6 m behind the edges of the platforms
        public static readonly Prop[] TunnelColumns = Columns();

        static Prop[] Columns()
        {
            const float Beside = OldTownPlan.TunnelTrackWidth * 0.5f + 1.6f;
            var list = new System.Collections.Generic.List<Prop>();
            for (float x = -60f; x <= 60f; x += 16f)
                foreach (float side in new[] { -Beside, Beside })
                    list.Add(new Prop("Town_TunnelColumn", x, OldTownPlan.TunnelTrackZ + side));
            return list.ToArray();
        }

        // ----- ground -----

        public enum GroundKind { Paving, Street, Square, Court, Lawn }

        public readonly struct GroundArea
        {
            public readonly string Id;
            public readonly GroundKind Kind;
            public readonly Rect Area;

            public GroundArea(string id, GroundKind kind, float x1, float z1, float x2, float z2)
            {
                Id = id;
                Kind = kind;
                Area = Box(x1, z1, x2, z2);
            }
        }

        // Paving everywhere, the later one lies on the earlier one. The streets leave a sidewalk before the houses and go on
        // outside the town. Nothing solid stands on a Street except what is meant to block it.
        public static readonly GroundArea[] Ground =
        {
            new GroundArea("green", GroundKind.Lawn, -60f, -79f, -26f, -68.4f), new GroundArea("wall_park", GroundKind.Lawn, -55f, -53.4f, -19f, -38.4f), new GroundArea("theatre_garden", GroundKind.Lawn, -7f, -79f, 26f, -64.4f),
            new GroundArea("market", GroundKind.Square, -20f, -21f, 20f, 44f), new GroundArea("carriage_court", GroundKind.Court, 66f, -80f, 80f, -41f), new GroundArea("theatre_place", GroundKind.Square, 25f, -64f, 34f, -47f),
            // from the gate to the theatre
            new GroundArea("comedy_lane", GroundKind.Street, -68f, -62f, 25f, -55f),
            new GroundArea("market_lane", GroundKind.Street, -15f, -55f, -9f, -35f),
            new GroundArea("gate_street", GroundKind.Street, -71.5f, -112f, -64.5f, -35f),
            new GroundArea("wall_street", GroundKind.Street, -78f, -25f, -71.6f, 43.6f), new GroundArea("east_street", GroundKind.Street, 71.6f, -25f, 78.4f, 43.6f),
            new GroundArea("north_lane_west", GroundKind.Street, -78f, 43.6f, -31f, 48.6f), new GroundArea("north_lane_east", GroundKind.Street, 21.6f, 43.6f, 78.4f, 48.6f),
            new GroundArea("linden_street", GroundKind.Street, -71.6f, 19.6f, -20f, 26.4f), new GroundArea("guild_street", GroundKind.Street, 20f, 19.6f, 71.6f, 26.4f),
            new GroundArea("canal_street", GroundKind.Street, -71.6f, -4.4f, -20f, 2.4f), new GroundArea("cooper_street", GroundKind.Street, 20f, -4.4f, 71.6f, 2.4f),
            new GroundArea("tram_street", GroundKind.Street, -112f, -35f, 112f, -25f),
        };

        public static GroundKind GroundAt(Vector2 p)
        {
            for (int i = Ground.Length - 1; i >= 0; i--)
                if (Ground[i].Area.Contains(p))
                    return Ground[i].Kind;
            return GroundKind.Paving;
        }

        // the middle lines of the streets, for whatever wants a way with points
        static Road[] roads;

        public static Road[] Roads
        {
            get
            {
                if (roads != null)
                    return roads;
                var list = new List<Road>();
                foreach (GroundArea g in Ground)
                {
                    if (g.Kind != GroundKind.Street)
                        continue;
                    bool alongX = g.Area.width > g.Area.height;
                    list.Add(alongX
                        ? new Road(g.Id, RoadKind.Street, g.Area.height, g.Area.xMin, g.Area.center.y, g.Area.xMax, g.Area.center.y)
                        : new Road(g.Id, RoadKind.Street, g.Area.width, g.Area.center.x, g.Area.yMin, g.Area.center.x, g.Area.yMax));
                }
                return roads = list.ToArray();
            }
        }

        // Where a point stands: on the floor of a house or in the open.
        public static bool Indoors(Vector3 p) => LevelOf(p) < 2 && OldTownPlan.HouseAt(p.x, p.z) != null && !OldTownPlan.InTunnel(p);

        // The floors of the houses lie as high above their storey as the models have them, the ground and the tunnel do not.
        public static float StandHeight(Vector3 p) => p.y + (Indoors(p) ? MapFloor.Top : 0f);

        // all chambers, with doors or shutters
        public static IEnumerable<Vault> Vaults()
        {
            foreach (Vault v in HourVaults)
                yield return v;
            foreach (Vault v in Shutters)
                yield return v;
        }

        // the squad of a SquadBrain in the scene ("Squad <id>")
        public static Squad FindSquad(string brainName)
        {
            foreach (Squad squad in Squads)
                if (brainName == "Squad " + squad.Id)
                    return squad;
            return null;
        }

        public static IEnumerable<Vector3> BossHomes()
        {
            foreach (Squad squad in Squads)
                if (squad.Boss)
                    yield return squad.Position;
        }
    }
}
