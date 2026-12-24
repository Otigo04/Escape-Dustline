using System.Collections.Generic;
using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    public enum ValeriaZone { Roadside, Farmstead, Village, GuardPost, WarlordCamp }

    public enum ValeriaPiece { Landmark, House, Ruin }

    // Everything fixed about Valeria Village, as plain data: a ruined farm village in a valley, 112 x 112 m, centered on
    // (0, 0). The camera looks from -x/-z and the player starts in that corner, on the country road where the truck
    // crashed. The road turns into the village street at the square (chapel, store, town houses) and
    // runs north to the North Road exit; the big farm lies south-east, the Obergasse leads west to the ruin and the radio
    // mast, the pond and the orchard lie south of it, the old guard post and the Scrap Warlord's camp in the north-east.
    // Built by Dustline > Build Valeria (ValeriaBuilder). Models come from the Suburbs kit (SuburbsKit).
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ValeriaLayout
    {
        public const float Half = 56f;
        public static readonly Vector3 PlayerStart = new Vector3(-47f, 0f, -45f);
        // one of these is rolled per raid (RaidSpawns), the first is PlayerStart
        public static readonly Vector2[] PlayerStarts =
        {
            new Vector2(-47f, -45f), new Vector2(53f, 15f), new Vector2(-53f, 7f), new Vector2(-10f, -53f), new Vector2(-28f, -17f), new Vector2(-52f, -17f)
        };

        public const string Scavenger = "Enemy_Ranged";
        public const string Raider = "Enemy_Raider";
        public const string Rifleman = "Enemy_Rifleman";
        public const string Shotgunner = "Enemy_Shotgunner";
        public const string Bomber = "Enemy_Bomber";
        public const string Stormer = "Enemy_Stormer";
        public const string Marksman = "Enemy_Marksman";
        public const string BossPrefab = "Enemy_Warlord";
        public const string BossName = "Scrap Warlord";

        // A building from the kit. Landmarks use BuildingKind (SuburbsKit.LandmarkModel), houses HouseType and a palette.
        // A ruin is a house without its roof. The model's door is on its local front (+z), turned by Yaw.
        public sealed class Structure
        {
            public readonly string Id;
            public readonly ValeriaZone Zone;
            public readonly ValeriaPiece Piece;
            public readonly BuildingKind Kind;
            public readonly HouseType House;
            public readonly int Palette;
            public readonly Vector3 Center;
            public readonly float Yaw;
            public readonly Vector2 Size;
            public readonly bool Enterable;

            Structure(string id, ValeriaZone zone, ValeriaPiece piece, BuildingKind kind, HouseType house, int palette,
                float x, float z, float yaw, Vector2 size, bool enterable)
            {
                Id = id;
                Zone = zone;
                Piece = piece;
                Kind = kind;
                House = house;
                Palette = palette;
                Center = new Vector3(x, 0f, z);
                Yaw = yaw;
                Size = size;
                Enterable = enterable;
            }

            public static Structure Landmark(string id, ValeriaZone zone, BuildingKind kind, float x, float z, float yaw, float width, float depth, bool enterable) =>
                new Structure(id, zone, ValeriaPiece.Landmark, kind, default, 0, x, z, yaw, new Vector2(width, depth), enterable);

            // a house turned so its door looks at (faceX, faceZ)
            public static Structure Home(string id, ValeriaZone zone, HouseType house, int palette, float x, float z, float faceX, float faceZ, bool ruin = false) =>
                new Structure(id, zone, ruin ? ValeriaPiece.Ruin : ValeriaPiece.House, default, house, palette, x, z,
                    Mathf.Atan2(faceX - x, faceZ - z) * Mathf.Rad2Deg, SuburbsLayout.SizeOf(house), true);

            // a house with its door looking along yaw (0 = north / +z, 90 = east), as the layout drafts write it
            public static Structure HouseAt(string id, ValeriaZone zone, HouseType house, int palette, float x, float z, float yaw, bool ruin = false) =>
                new Structure(id, zone, ruin ? ValeriaPiece.Ruin : ValeriaPiece.House, default, house, palette, x, z, yaw,
                    SuburbsLayout.SizeOf(house), true);

            public string Model => Piece == ValeriaPiece.Landmark ? SuburbsKit.LandmarkModel(Kind) : SuburbsKit.HouseModel(House, Palette);

            // True if the point lies inside the (turned) footprint, grown by margin on every side.
            public bool Inside(Vector3 p, float margin)
            {
                Vector3 local = Quaternion.Euler(0f, -Yaw, 0f) * (p - Center);
                return Mathf.Abs(local.x) <= Size.x * 0.5f + margin && Mathf.Abs(local.z) <= Size.y * 0.5f + margin;
            }

            // the main door; a house's door sits where its model has it (a bungalow with garage: 2 m west of the middle)
            public Vector3 Door => DoorAt(Piece == ValeriaPiece.Landmark ? 0f : SuburbsLayout.MainDoorOf(House).X);

            // every front door (a terrace has three), landmarks one in the middle
            public Vector3[] Doors => Piece == ValeriaPiece.Landmark
                ? new[] { Door }
                : System.Array.ConvertAll(SuburbsLayout.DoorsOf(House), d => DoorAt(d.X));

            // the x of each door opening in the model's front wall (InteriorPlanner keeps a lane free from each)
            public float[] DoorXs => Piece == ValeriaPiece.Landmark
                ? new[] { 0f }
                : System.Array.ConvertAll(SuburbsLayout.DoorsOf(House), d => d.X);

            Vector3 DoorAt(float x) => Center + Quaternion.Euler(0f, Yaw, 0f) * new Vector3(x, 0f, Size.y * 0.5f);
        }

        public sealed class Exit
        {
            public readonly string Id;
            public readonly string Name;
            public readonly Vector3 Position;
            public readonly ExitRule Rule;
            // OpensAfter: seconds from the raid start
            public readonly float OpensAfter;
            // walking time from the start at 4 m/s along the NavMesh (checked by a test)
            public readonly float MinSeconds, MaxSeconds;

            public Exit(string id, string name, float x, float z, ExitRule rule, float opensAfter, float minSeconds, float maxSeconds)
            {
                Id = id;
                Name = name;
                Position = new Vector3(x, 0f, z);
                Rule = rule;
                OpensAfter = opensAfter;
                MinSeconds = minSeconds;
                MaxSeconds = maxSeconds;
            }
        }

        public sealed class Squad
        {
            public readonly string Id;
            public readonly ValeriaZone Zone;
            public readonly Vector3 Position;
            public readonly bool Boss;
            public readonly SuburbsLayout.Member[] Members;
            public SquadRoutine Routine { get; private set; } = SquadRoutine.Guard;
            public Vector3[] Waypoints { get; private set; } = new Vector3[0];
            // only in raids that roll this variant (RaidVariety), null = always there
            public string Variant { get; private set; }

            public Squad(string id, ValeriaZone zone, float x, float z, bool boss, params SuburbsLayout.Member[] members)
            {
                Id = id;
                Zone = zone;
                Position = new Vector3(x, 0f, z);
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
                    Waypoints[i] = new Vector3(xz[i * 2], 0f, xz[i * 2 + 1]);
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
            public readonly ValeriaZone Zone;
            public readonly float X, Z, Yaw;
            // only in raids that roll this variant (RaidVariety), null = always there
            public readonly string Variant;
            // the storey it stands on: 1 is upstairs in one of the houses with a real upper floor
            public readonly int Level;

            public ContainerSpot(string model, ValeriaZone zone, float x, float z, float yaw = 0f, string variant = null, int level = 0)
            {
                Model = model;
                Zone = zone;
                X = x;
                Z = z;
                Yaw = yaw;
                Variant = variant;
                Level = level;
            }

            public Vector3 Position => new Vector3(X, Level * World.Storeys.Height, Z);
        }

        // a prop placed by hand (story spots); the dressing adds the rest (ValeriaDressing)
        public readonly struct Prop
        {
            public readonly string Piece;
            public readonly float X, Z, Yaw;
            public readonly string Variant;

            public Prop(string piece, float x, float z, float yaw = 0f, string variant = null)
            {
                Piece = piece;
                X = x;
                Z = z;
                Yaw = yaw;
                Variant = variant;
            }

            public Vector3 Position => new Vector3(X, 0f, Z);
        }

        static SuburbsLayout.Member M(string prefab, int count = 1) => new SuburbsLayout.Member(prefab, count);

        public static readonly Structure[] Structures =
        {
            // the way in: the burnt-out farm on the south side of the country road, the toll house before the village
            Structure.HouseAt("crash_farm", ValeriaZone.Roadside, HouseType.Bungalow, 0, -31f, -49f, 339f, ruin: true),
            Structure.HouseAt("tollhouse", ValeriaZone.Roadside, HouseType.Single, 2, -14f, -41.5f, 328f),
            Structure.HouseAt("house_crossing", ValeriaZone.Roadside, HouseType.Single, 1, 11f, -15.5f, 297f),

            // the square: chapel in the west, store and town house built onto each other in the north, two town houses
            // across the street, a low house in the south-east corner (the camera looks from the south-west)
            Structure.Landmark("chapel", ValeriaZone.Village, BuildingKind.Church, -21f, 2.5f, 90f, 14f, 10f, true),
            Structure.HouseAt("store", ValeriaZone.Village, HouseType.Shop, 1, -6f, 21.5f, 180f),
            Structure.HouseAt("house_well", ValeriaZone.Village, HouseType.TwoStorey, 2, -14f, 21.5f, 180f),
            Structure.HouseAt("house_square", ValeriaZone.Village, HouseType.Single, 3, -5f, -5.5f, 90f),
            Structure.HouseAt("townhouse_e1", ValeriaZone.Village, HouseType.TwoStorey, 0, 13f, 2f, 270f),
            Structure.HouseAt("townhouse_e2", ValeriaZone.Village, HouseType.TwoStorey, 3, 13f, 10f, 270f),

            // the village street north of the square, two storeys only on its east side
            Structure.HouseAt("cottage", ValeriaZone.Village, HouseType.BungalowGarage, 1, 12.5f, 22f, 270f),
            Structure.HouseAt("terrace_north", ValeriaZone.Village, HouseType.Terrace, 2, 5f, 41f, 248f),
            Structure.HouseAt("house_north", ValeriaZone.Village, HouseType.Double, 3, -13f, 36f, 68f),

            // along the Obergasse up to the ruin with its cellar and the radio mast; a ruin in the orchard
            Structure.HouseAt("house_lane", ValeriaZone.Village, HouseType.Bungalow, 3, -24f, 20.5f, 180f),
            Structure.HouseAt("house_nw", ValeriaZone.Village, HouseType.Single, 1, -35f, 25.5f, 213f),
            Structure.HouseAt("house_west", ValeriaZone.Village, HouseType.Bungalow, 2, -38.5f, 7.5f, 33f),
            Structure.HouseAt("ruin", ValeriaZone.Village, HouseType.Single, 0, -40.5f, 36.5f, 250f, ruin: true),
            Structure.HouseAt("ruin_west", ValeriaZone.Village, HouseType.Single, 3, -43.5f, -6.5f, 198f, ruin: true),

            // the big farm: farmhouse, barn and a roofless shed around the yard; the machine yard north of it
            Structure.HouseAt("farmhouse", ValeriaZone.Farmstead, HouseType.Farmhouse, 1, 26f, -26f, 180f),
            Structure.Landmark("barn", ValeriaZone.Farmstead, BuildingKind.Barn, 39.5f, -36.5f, 270f, 12f, 8f, true),
            Structure.HouseAt("tractor_shed", ValeriaZone.Farmstead, HouseType.Single, 0, 26f, -46.5f, 0f, ruin: true),
            Structure.Landmark("silo", ValeriaZone.Farmstead, BuildingKind.WaterTower, 48f, -24f, 0f, 6f, 6f, false),
            Structure.Landmark("machine_barn", ValeriaZone.Farmstead, BuildingKind.Barn, 34f, -13f, 270f, 12f, 8f, true),

            // the old guard post on the Postweg: smithy, barracks, store room and the booth at the barrier
            Structure.HouseAt("smithy", ValeriaZone.GuardPost, HouseType.Single, 0, 24.5f, 6.5f, 180f),
            Structure.HouseAt("guard_post", ValeriaZone.GuardPost, HouseType.Bungalow, 1, 41.5f, 14f, 180f),
            Structure.HouseAt("post_store", ValeriaZone.GuardPost, HouseType.Single, 2, 44.5f, -3.5f, 335f),
            Structure.Landmark("guard_booth", ValeriaZone.GuardPost, BuildingKind.BusShelter, 28f, -5.5f, 339f, 6f, 3f, false),
        };

        public static readonly SuburbsLayout.Road[] Roads =
        {
            // the country road: from the crash site in the south-west to the edge of the village
            new SuburbsLayout.Road("country_road", RoadKind.Street, 6f, -80f, -58f, -60f, -50f, -44f, -45f, -26f, -38f, -10f, -28f, 0f, -16f, 4f, -8f).WithVerge(1.2f),
            // narrower through the village, past the square and north
            new SuburbsLayout.Road("village_street", RoadKind.Street, 5f, 4f, -8f, 4f, 13f, 2f, 24f, -3f, 36f, -7f, 46f, -9f, 60f, -10f, 80f).WithVerge(1.2f),
            // Hofweg to the farm gate, Postweg through the guard post and on east, a side track to the camp
            new SuburbsLayout.Road("farm_lane", RoadKind.Path, 4.5f, -2f, -18.4f, 8f, -24f, 13f, -33f, 17f, -36f),
            new SuburbsLayout.Road("post_track", RoadKind.Path, 4.5f, 6.5f, -5.5f, 20f, -4f, 32f, 0.5f, 44f, 6f, 60f, 9f),
            new SuburbsLayout.Road("camp_track", RoadKind.Path, 3.5f, 33f, 1f, 31.5f, 18f, 30f, 34f),
            // Obergasse from the square to the radio mast, Teichweg to the pond and the orchard
            new SuburbsLayout.Road("obergasse", RoadKind.Path, 4.5f, 1.5f, 12.5f, -31f, 12.5f, -41f, 19f, -47f, 29f, -51f, 40f, -51.5f, 41.5f),
            new SuburbsLayout.Road("teichweg", RoadKind.Path, 3.5f, -14f, -30.5f, -26f, -21f, -38f, -17f, -53f, -12f).CapEnd(EndCap.FieldGate),
        };

        public static readonly SuburbsLayout.Patch[] Patches =
        {
            new SuburbsLayout.Patch("village_square", PatchKind.Paving, -16f, -0.5f, 17.5f, 10.75f),
            new SuburbsLayout.Patch("farmyard", PatchKind.Paving, 17.5f, -42.5f, 18f, 12f),
            new SuburbsLayout.Patch("machine_yard", PatchKind.Paving, 19f, -19f, 11f, 11.5f),
            new SuburbsLayout.Patch("wheat", PatchKind.Field, 44.5f, -54f, 10.5f, 21f),
            new SuburbsLayout.Patch("potato_field", PatchKind.Field, 11f, -54f, 9.5f, 13f),
            new SuburbsLayout.Patch("kitchen_garden", PatchKind.Garden, -29.5f, 25f, 10f, 6f),
            new SuburbsLayout.Patch("camp_ground", PatchKind.Asphalt, 24f, 32f, 20f, 18f),
        };

        // ponds and walls you cannot cross: the pond by the Teichweg, the fountain in the middle of the square
        public static readonly SuburbsLayout.Blocker[] Blockers =
        {
            new SuburbsLayout.Blocker("pond", -40f, -32f, 12f, 8f),
            new SuburbsLayout.Blocker("well", -8.5f, 3f, 3f, 3f),
        };

        // A wall, fence or hedge in a straight line of kit pieces; the gaps between lines are the gates. Solid, so the
        // NavMesh goes around (all under 2.3 m: ValeriaBuilder folds them into the dressing chunks).
        public readonly struct WallLine
        {
            public readonly string Piece;
            public readonly Vector2 From, To;

            public WallLine(string piece, float x1, float z1, float x2, float z2)
            {
                Piece = piece;
                From = new Vector2(x1, z1);
                To = new Vector2(x2, z2);
            }
        }

        public static readonly WallLine[] Walls =
        {
            // the farmyard: gate to the Hofweg in the west, a gap to the fields in the south
            new WallLine("Wall_Stone", 17.5f, -30.5f, 17.5f, -33.25f), new WallLine("Wall_Stone", 17.5f, -38.75f, 17.5f, -42.5f), new WallLine("Wall_Stone", 17.5f, -42.5f, 21.5f, -42.5f),
            new WallLine("Wall_Stone", 30.5f, -42.5f, 32.5f, -42.5f),
            // the churchyard, gates in the north and the south
            new WallLine("Wall_Stone", -26f, -6f, -13.5f, -6f), new WallLine("Wall_Stone", -26f, -15f, -19.5f, -15f), new WallLine("Wall_Stone", -16.5f, -15f, -10.4f, -15f),
            new WallLine("Wall_Stone", -26f, -15f, -26f, -6f), new WallLine("Wall_Stone", -10.4f, -15f, -10.4f, -6f),
            // north side of the country road before the village
            new WallLine("Wall_Stone", -35.5f, -36.6f, -27.4f, -33.5f),
            // the pasture (gates west and north-east) and the potato field
            new WallLine("Fence_Rural", 39f, -20f, 55f, -20f), new WallLine("Fence_Rural", 39f, -20f, 39f, -17f), new WallLine("Fence_Rural", 39f, -13.5f, 39f, -10.5f),
            new WallLine("Fence_Rural", 39f, -10.5f, 51f, -10.5f), new WallLine("Fence_Rural", 11f, -41f, 17f, -41f),
            // the guard post
            new WallLine("Fence_Wire", 34.5f, 19.5f, 50f, 19.5f), new WallLine("Fence_Wire", 50f, 19.5f, 50f, 10.5f),
            // the scrapyard, gates in the north and the west
            new WallLine("Fence_Wire", -7f, -39f, -3f, -39f), new WallLine("Fence_Wire", 0f, -39f, 3.5f, -39f), new WallLine("Fence_Wire", -7f, -39f, -7f, -43.5f),
            new WallLine("Fence_Wire", -7f, -46.5f, -7f, -50f), new WallLine("Fence_Wire", -7f, -50f, 3.5f, -50f), new WallLine("Fence_Wire", 3.5f, -50f, 3.5f, -39f),
            // behind the gardens of the Obergasse, the west edge
            new WallLine("Hedge", -30f, 31.5f, -19f, 31.5f), new WallLine("Hedge", -55f, -34f, -55f, -14f),
        };

        public static readonly Exit[] Exits =
        {
            // always open, the long way north past the village
            new Exit("north_road", "North Road", -9f, 52f, ExitRule.Always, 0f, 25f, 60f),
            // close to the start, but the ford is under water until the water drops after a few minutes
            new Exit("creek_ford", "Creek Ford", 8f, -52f, ExitRule.OpensAfter, 240f, 12f, 60f),
            // the old radio mast behind the ruin: call the camp, hold out while the noise brings everyone in
            new Exit("radio_mast", "Radio Mast", -52f, 44f, ExitRule.CallIn, 0f, 20f, 60f),
        };

        public static readonly Squad[] Squads =
        {
            // scavengers by a fire next to the crashed truck
            new Squad("road_fire", ValeriaZone.Roadside, -24f, -31f, false, M(Scavenger, 2)).Camp(),
            // a round through the farmyard and behind the barn
            new Squad("farm", ValeriaZone.Farmstead, 24f, -36f, false, M(Raider), M(Scavenger)).Patrol(10f, -27f, 17.5f, -36f, 27f, -36f, 34.25f, -29f, 47f, -34f, 45f, -47f, 33f, -45f, 27f, -38f),
            // on guard on the square before the chapel door, one of them with grenades
            new Squad("chapel", ValeriaZone.Village, -13.5f, 2.5f, false, M(Scavenger, 2), M(Bomber)),
            // up the Obergasse, back through the gardens and past the store
            new Squad("village", ValeriaZone.Village, -3f, 6f, false, M(Rifleman), M(Scavenger)).Patrol(-3f, 6f, -24f, 12.5f, -41f, 19.5f, -25f, 28f, -4f, 29f),
            // the guard post holds the barrier, a marksman watches the road
            new Squad("guard_post", ValeriaZone.GuardPost, 36f, 7f, false, M(Raider), M(Rifleman), M(Marksman)),
            // the Scrap Warlord in his camp, two raiders with him (questline-masterplan): one rushes you
            new Squad("boss", ValeriaZone.WarlordCamp, 34f, 44f, true, M(BossPrefab), M(Raider), M(Stormer)),

            // Build 5: a round through the machine yard, the west ruins, the lane north of the store, the toll house
            new Squad("machine_yard", ValeriaZone.Farmstead, 24f, -12f, false, M(Raider), M(Scavenger)).Patrol(12f, -7f, 24f, -13f, 40f, -22.5f, 44f, -12.5f, 33f, -2f),
            new Squad("west_ruins", ValeriaZone.Village, -41f, -0.5f, false, M(Shotgunner), M(Scavenger)),
            new Squad("north_lane", ValeriaZone.Village, 6f, 28f, false, M(Rifleman), M(Scavenger)).Patrol(5f, 26f, -3f, 46f, 14f, 52.5f, 17f, 33f),
            new Squad("toll", ValeriaZone.Roadside, -15f, -35.5f, false, M(Scavenger, 2)).Camp(),

            // 0.6.1: three more rounds through the land between the houses, which had nobody in it: the west meadow with the
            // football pitch, the orchard and the pond, the edge of the forest behind the guard post
            new Squad("meadow", ValeriaZone.Village, -44f, 15.5f, false, M(Scavenger, 2)).Patrol(-44f, 15.5f, -46f, 27f, -49.5f, 37f, -46f, 24f, -50f, 19f),
            new Squad("orchard", ValeriaZone.Village, -33f, -14f, false, M(Raider), M(Scavenger)).Patrol(-33f, -14f, -30f, -9f, -29f, -19.5f, -18f, -17.5f, -26f, -21f, -41f, -16f),
            new Squad("east_watch", ValeriaZone.GuardPost, 43.5f, 26f, false, M(Raider), M(Scavenger)).Patrol(43.5f, 26f, 47f, 33f, 47.5f, 24f, 34f, 22f, 31.5f, 14f),

            // only in some raids (Variants): camps at the mill, by the pond, in the scrapyard and in the north
            new Squad("camp_mill", ValeriaZone.Farmstead, 47f, -47f, false, M(Raider), M(Scavenger)).Camp().Optional("camp_mill"),
            new Squad("camp_pond", ValeriaZone.Village, -46f, -19f, false, M(Scavenger, 2)).Camp().Optional("camp_pond"),
            new Squad("camp_scrap", ValeriaZone.Roadside, -1f, -45.5f, false, M(Rifleman), M(Scavenger)).Camp().Optional("camp_scrap"),
            new Squad("camp_north", ValeriaZone.Village, -28f, 40f, false, M(Raider), M(Bomber)).Camp().Optional("camp_north"),
        };

        // What only some raids have (RaidVariety, rolled at raid start by RaidVariants): the camps above with their
        // loot, two roadblocks, a wrecked convoy on the Obergasse and one stash in the south and one in the north.
        public static readonly MapVariant[] Variants =
        {
            new MapVariant("camp_mill", 0.5f), new MapVariant("camp_pond", 0.5f), new MapVariant("camp_scrap", 0.45f), new MapVariant("camp_north", 0.4f),
            new MapVariant("block_road", 0.5f), new MapVariant("block_farm", 0.5f), new MapVariant("convoy", 0.4f),
            new MapVariant("stash_west", 1f, "stash_south"), new MapVariant("stash_mill", 1f, "stash_south"),
            new MapVariant("stash_post", 1f, "stash_north"), new MapVariant("stash_lane", 1f, "stash_north"),
        };

        public static readonly ContainerSpot[] Containers =
        {
            // roadside: the crash site and the fire
            new ContainerSpot("SupplyCrate", ValeriaZone.Roadside, -37.4f, -37.5f), new ContainerSpot("Suitcase", ValeriaZone.Roadside, -44f, -38.5f),
            new ContainerSpot("Toolbox", ValeriaZone.Roadside, -11.5f, -34f), new ContainerSpot("DuffelBag", ValeriaZone.Roadside, -6f, -33.5f),

            // farmstead: in the farmhouse, in the barn, at the silo, in the yard
            new ContainerSpot("MedicalBox", ValeriaZone.Farmstead, 20.24f, -22.36f, 180f), new ContainerSpot("Suitcase", ValeriaZone.Farmstead, 28.52f, -22.36f, 180f),
            new ContainerSpot("SupplyCrate", ValeriaZone.Farmstead, 39.6f, -41.6f), new ContainerSpot("Toolbox", ValeriaZone.Farmstead, 38.5f, -33.5f),
            new ContainerSpot("DuffelBag", ValeriaZone.Farmstead, 43f, -28.5f), new ContainerSpot("SupplyCrate", ValeriaZone.Farmstead, 36.5f, -24.5f),

            // village: chapel, houses, store, ruin and its cellar
            new ContainerSpot("Suitcase", ValeriaZone.Village, -22f, -1.5f), new ContainerSpot("MedicalBox", ValeriaZone.Village, -20f, 6.5f),
            new ContainerSpot("DuffelBag", ValeriaZone.Village, -11.36f, 18.09f, 270f, null, 1), new ContainerSpot("Toolbox", ValeriaZone.Village, -21.75f, 17.86f, 0f),
            new ContainerSpot("MedicalBox", ValeriaZone.Village, -9.14f, 18.55f, 90f), new ContainerSpot("SupplyCrate", ValeriaZone.Village, -42.01f, 33.97f, 70f),
            new ContainerSpot("Suitcase", ValeriaZone.Village, -37.54f, 33.7f, 340f), new ContainerSpot("DuffelBag", ValeriaZone.Village, -3.5f, 9f),

            // guard post
            new ContainerSpot("WeaponCase", ValeriaZone.GuardPost, 44.06f, 11.36f, 0f), new ContainerSpot("SupplyCrate", ValeriaZone.GuardPost, 23f, -6.5f),
            new ContainerSpot("MedicalBox", ValeriaZone.GuardPost, 45.76f, 16.64f, 180f), new ContainerSpot("Toolbox", ValeriaZone.GuardPost, 49f, 13f),

            // the Warlord's camp
            new ContainerSpot("WeaponCase", ValeriaZone.WarlordCamp, 30f, 47f), new ContainerSpot("WeaponCase", ValeriaZone.WarlordCamp, 39f, 46f),
            new ContainerSpot("SupplyCrate", ValeriaZone.WarlordCamp, 28f, 39f), new ContainerSpot("DuffelBag", ValeriaZone.WarlordCamp, 41f, 37f),
            new ContainerSpot("MedicalBox", ValeriaZone.WarlordCamp, 32f, 35f),

            // Build 5: two in every new building (the middle and a free corner, make_suburbs_kit.furnish), a second
            // one in two village houses, small finds outside (scrapyard, sandbags, wrecks)
            new ContainerSpot("Suitcase", ValeriaZone.Roadside, -11.39f, -38.81f, 238f), new ContainerSpot("Footlocker", ValeriaZone.Roadside, -13.49f, -40.46f, 328f),
            new ContainerSpot("Toolbox", ValeriaZone.Roadside, -35.22f, -47.79f, 159f), new ContainerSpot("ScrapPile", ValeriaZone.Roadside, -27.3f, -45.69f, 249f),
            new ContainerSpot("MedicalBox", ValeriaZone.Village, -1.86f, -3.34f, 270f), new ContainerSpot("Footlocker", ValeriaZone.Village, -8.14f, -6.95f, 90f),
            new ContainerSpot("SupplyCrate", ValeriaZone.Village, -46.97f, -5.41f, 108f), new ContainerSpot("ScrapPile", ValeriaZone.Village, -42.74f, -11.62f, 198f),
            new ContainerSpot("Suitcase", ValeriaZone.Village, -34.13f, 7.81f, 213f), new ContainerSpot("Footlocker", ValeriaZone.Village, -37.98f, 4.01f, 33f),
            new ContainerSpot("DuffelBag", ValeriaZone.Village, -33.01f, 24.61f, 213f), new ContainerSpot("Footlocker", ValeriaZone.Village, -39.05f, 25.94f, 123f),
            new ContainerSpot("Footlocker", ValeriaZone.Village, 9.86f, 16.5f, 90f), new ContainerSpot("MedicalBox", ValeriaZone.Village, 15.14f, 17.34f, 270f),
            new ContainerSpot("Suitcase", ValeriaZone.Village, -9.38f, 31.33f, 338f), new ContainerSpot("Footlocker", ValeriaZone.Village, -12.38f, 35.91f, 68f),
            new ContainerSpot("Toolbox", ValeriaZone.Farmstead, 23.34f, -43.36f, 180f), new ContainerSpot("ScrapPile", ValeriaZone.Farmstead, 29.64f, -44.22f, 270f),
            new ContainerSpot("AmmoCan", ValeriaZone.GuardPost, 47.42f, -1.15f, 245f), new ContainerSpot("MedicalBox", ValeriaZone.GuardPost, 45.14f, -2.53f, 335f),
            new ContainerSpot("SupplyCrate", ValeriaZone.Farmstead, 34f, -11.5f), new ContainerSpot("Toolbox", ValeriaZone.Farmstead, 32f, -14.5f),
            new ContainerSpot("Footlocker", ValeriaZone.Village, -11.36f, 24.92f, 270f), new ContainerSpot("Footlocker", ValeriaZone.Village, -26.03f, 21.76f, 270f),
            new ContainerSpot("ScrapPile", ValeriaZone.Roadside, -2.5f, -42.5f), new ContainerSpot("ScrapPile", ValeriaZone.Roadside, -5f, -47.5f),
            new ContainerSpot("AmmoCan", ValeriaZone.Farmstead, 19.5f, -9.5f), new ContainerSpot("AmmoCan", ValeriaZone.GuardPost, 35f, 6f),
            new ContainerSpot("AmmoCan", ValeriaZone.Village, -44f, 0f), new ContainerSpot("ScrapPile", ValeriaZone.Village, -22.3f, 47f),

            // layout B: the new houses (both town houses with one of the two upstairs, the terrace, the smithy, the house at the crossing)
            new ContainerSpot("Suitcase", ValeriaZone.Village, 9.36f, 4.27f, 90f, null, 1), new ContainerSpot("Footlocker", ValeriaZone.Village, 14.45f, -0.64f, 0f),
            new ContainerSpot("MedicalBox", ValeriaZone.Village, 9.36f, 7.73f, 90f, null, 1), new ContainerSpot("Footlocker", ValeriaZone.Village, 14.6f, 7.36f, 0f),
            new ContainerSpot("DuffelBag", ValeriaZone.Village, 6.3f, 35.12f, 248f), new ContainerSpot("Footlocker", ValeriaZone.Village, 1.85f, 46.27f, 248f),
            new ContainerSpot("Toolbox", ValeriaZone.GuardPost, 20.86f, 4.21f, 90f), new ContainerSpot("AmmoCan", ValeriaZone.GuardPost, 27.16f, 3.36f, 0f),
            new ContainerSpot("Suitcase", ValeriaZone.Roadside, 10.32f, -17.58f, 297f), new ContainerSpot("Footlocker", ValeriaZone.Roadside, 6.63f, -14.52f, 297f),

            // only in some raids (Variants)
            new ContainerSpot("DuffelBag", ValeriaZone.Farmstead, 47f, -51f, 0f, "camp_mill"), new ContainerSpot("AmmoCan", ValeriaZone.Farmstead, 45.2f, -44.7f, 0f, "camp_mill"),
            new ContainerSpot("SupplyCrate", ValeriaZone.Village, -43f, -23.5f, 0f, "camp_pond"), new ContainerSpot("Footlocker", ValeriaZone.Village, -48.5f, -24f, 0f, "camp_pond"),
            new ContainerSpot("AmmoCan", ValeriaZone.Roadside, 2.2f, -46.3f, 0f, "camp_scrap"),
            new ContainerSpot("Toolbox", ValeriaZone.Village, -30f, 43f, 0f, "camp_north"), new ContainerSpot("AmmoCan", ValeriaZone.Village, -25f, 41.5f, 0f, "camp_north"),
            new ContainerSpot("AmmoCan", ValeriaZone.Village, -5.5f, 30.5f, 0f, "block_road"),
            new ContainerSpot("AmmoCan", ValeriaZone.Farmstead, 2f, -25f, 0f, "block_farm"),
            new ContainerSpot("DuffelBag", ValeriaZone.Village, -29f, 7f, 0f, "convoy"), new ContainerSpot("Suitcase", ValeriaZone.Village, -34.4f, 11.2f, 0f, "convoy"),
            new ContainerSpot("SupplyCrate", ValeriaZone.Village, -51.5f, -6f, 0f, "stash_west"),
            new ContainerSpot("DuffelBag", ValeriaZone.Farmstead, 53f, -29f, 0f, "stash_mill"),
            new ContainerSpot("DuffelBag", ValeriaZone.GuardPost, 52.5f, 25f, 0f, "stash_post"),
            new ContainerSpot("SupplyCrate", ValeriaZone.Village, -20f, 50f, 0f, "stash_lane"),
        };

        // the story spots: your truck in the ditch, the scavengers' fire, the barricades of the camp, the barrier
        public static readonly Prop[] Props =
        {
            new Prop("Wreck_Van", -40.5f, -39.5f, 115f), new Prop("Wreck_Burned", -21.5f, -41f, 40f), new Prop("Cart_Overturned", -23f, -44.5f, 10f),
            new Prop("Campfire", -22f, -30f), new Prop("Tent_Small", -25.6f, -28.6f, 200f), new Prop("JerryCans", -23f, -28f, 70f),
            new Prop("Scarecrow", 24f, -52f, 180f), new Prop("Wreck_Pickup", 22.5f, -16.5f, 80f), new Prop("Barrels_Group", 46.5f, -37.5f),
            new Prop("Shed", 8f, -44f, 90f), new Prop("Clothesline_Colorful", 16f, -27f),
            new Prop("TrashBin", 30.7f, -6.5f), new Prop("Roadblock", 29f, -1f, 110f), new Prop("Sandbags", 39f, 8.5f, 0f), new Prop("Sandbags", 32.5f, -3f, 90f), new Prop("Lantern_Post", 28f, 15f),
            new Prop("Campfire", 34f, 41f), new Prop("Tarp_Shelter", 29f, 44f, 20f), new Prop("Tent_Small", 40f, 42f, 250f), new Prop("Crates_Stack", 37f, 48f),
            new Prop("Board_Graffiti", 26f, 36f, 300f), new Prop("Board_Graffiti", 43f, 33f, 30f), new Prop("Roadblock", 36f, 31f, 10f),
            new Prop("Wreck_Flipped", 46f, 42f, 75f), new Prop("FireBarrel", 31f, 38f), new Prop("FireBarrel", 42f, 47f), new Prop("Lantern_Post", 38f, 36f),
            new Prop("Dumpster", -5f, 27.1f, 90f), new Prop("Bench", -10.5f, 4.5f, 90f), new Prop("Lamp", -10f, 6f), new Prop("Lamp", 7f, 17f),
            new Prop("Fridge_Dumped", -40f, 30f, 30f), new Prop("Mattress", -33f, 37f, 10f), new Prop("Planter_Overgrown", -33.4f, 30.9f),
            new Prop("RoadSign_Bent", -11.5f, 48f, 180f), new Prop("Roadblock", -9f, 46f, 0f), new Prop("RoadSign_Bent", -42f, -40f, 45f),
            new Prop("Lantern_Post", -48f, 40f), new Prop("Crates_Stack", -48f, 46f, 90f),
            new Prop("Sandbags", 6f, -48f, 0f), new Prop("Cones", 10f, -48f),
            // the farm of the valley (Valeria kit): the mill on the field, hay, the cart, the trough, the tower of the guard post
            new Prop("Windmill", 52f, -50f, 220f), new Prop("HayBale", 35.5f, -46f, 20f), new Prop("HayBale", 37f, -46.5f, 80f),
            new Prop("Haystack", 33f, -47f, 0f), new Prop("HayCart", 6f, -36.5f, 30f), new Prop("Trough", 33.5f, -25f, 90f),
            new Prop("Watchtower", 44f, 22f, 0f), new Prop("Sign_Valeria", -26.4f, -32.5f, 60f),

            // the grain silo behind the barn
            new Prop("Silo", 46.5f, -41.5f),

            // Build 5: the scrapyard south of the crossing, sandbag nests and wrecks for cover in the open land,
            // sheds, a barricade in the west, junk in the north
            new Prop("Wreck_Kombi", -4.75f, -40.1f, 90f), new Prop("Wreck_Burned", 1f, -43f, 100f), new Prop("Barrels_Group", -9.5f, -48.5f, 10f),
            new Prop("Crates_Stack", 0.5f, -38f, 15f), new Prop("Trash_Burnt", -5f, -44.5f), new Prop("Fridge_Dumped", -9.1f, -37.2f, 200f),
            new Prop("Sandbags", 18.5f, -8f, 0f), new Prop("Sandbags", 17f, -9.5f, 90f), new Prop("Wreck_Pickup", 7.7f, -31.5f, 60f),
            new Prop("Sandbags", 36f, -3.5f, 0f), new Prop("Sandbags", 41f, 1f, 0f), new Prop("Crates_Stack", 52f, 2f, 90f),
            new Prop("Shed", 16.5f, -24.5f, 0f), new Prop("Shed", -36f, 49f, 180f), new Prop("Shed", -2f, -52.5f, 0f),
            new Prop("Roadblock", -39f, 0.8f, 0f), new Prop("Sandbags", -42f, 2.5f, 90f), new Prop("JerryCans", -37.5f, -1f, 30f),
            new Prop("Wreck_Van", -18f, 48f, 70f), new Prop("Board_Graffiti", -22f, 42f, 30f), new Prop("Wreck_Flipped", 20f, 22f, 15f),
            new Prop("Barrels_Group", 18.1f, -19f, 90f), new Prop("Cart_Overturned", 27f, -17f, 40f), new Prop("Wreck_Kombi", 46f, -16f, 170f),
            new Prop("Sandbags", -21f, -19f, 45f), new Prop("Sandbags", 22f, 30f, 90f), new Prop("Tree_Fallen", 0f, 4f, 80f),

            // only in some raids (Variants)
            new Prop("Campfire", 38f, -51f, 0f, "camp_mill"), new Prop("Tent_Small", 41f, -53f, 200f, "camp_mill"), new Prop("Sandbags", 34.4f, -44.6f, 20f, "camp_mill"),
            new Prop("Campfire", -46f, -22f, 0f, "camp_pond"), new Prop("Tarp_Shelter", -49.5f, -20.5f, 160f, "camp_pond"),
            new Prop("Campfire", -1.5f, -48f, 0f, "camp_scrap"), new Prop("Tarp_Shelter", 0.9f, -48.3f, 250f, "camp_scrap"),
            new Prop("Campfire", -38f, 43f, 0f, "camp_north"), new Prop("Tent_Small", -43f, 46f, 30f, "camp_north"), new Prop("FireBarrel", -35f, 39f, 0f, "camp_north"),
            new Prop("Roadblock", 0f, 30f, 20f, "block_road"), new Prop("Sandbags", 6.5f, 30.5f, 90f, "block_road"), new Prop("Cones", 2f, 27f, 0f, "block_road"),
            new Prop("Board_Graffiti", 1f, -23.5f, 75f, "block_farm"), new Prop("Sandbags", 4.2f, -26f, 0f, "block_farm"), new Prop("Wreck_Burned", 6f, -27.9f, 20f, "block_farm"),
            new Prop("Wreck_Pickup", -31f, 15f, 125f, "convoy"), new Prop("Wreck_Van", -29.1f, 10.4f, 60f, "convoy"), new Prop("JerryCans", -32.9f, 9.3f, 0f, "convoy"),
            new Prop("Crates_Stack", -54f, -8f, 0f, "stash_west"), new Prop("Mattress", -53.5f, -4.5f, 80f, "stash_west"),
            new Prop("Tarp_Shelter", 52f, -33f, 0f, "stash_mill"),
            new Prop("Tarp_Shelter", 52f, 29f, 0f, "stash_post"), new Prop("JerryCans", 50f, 25f, 0f, "stash_post"),
            new Prop("Fridge_Dumped", -22f, 52.5f, 90f, "stash_lane"), new Prop("Crates_Stack", -18f, 54f, 0f, "stash_lane"),
        };

        // The way in is plain, the farm and the village a little better, the guard post and the camp the best of the map
        // (GDD: Common to Rare). Containers of a zone with tier 1 or 2 get extra items from Loot_Tier<n>.
        public static int LootTier(ValeriaZone zone)
        {
            switch (zone)
            {
                case ValeriaZone.Farmstead:
                case ValeriaZone.Village: return 1;
                case ValeriaZone.GuardPost:
                case ValeriaZone.WarlordCamp: return 2;
                default: return 0;
            }
        }

        // where reinforcements walk in from (RaidEscalation): the ends of the roads and the forest edge
        public static readonly Vector2[] ReinforcementSpots =
        {
            new Vector2(-10f, 54f), new Vector2(54f, 14f), new Vector2(50f, -50f), new Vector2(-54f, 10f), new Vector2(0f, -54f), new Vector2(-30f, 52f),
        };

        // How hard a zone is for veterans and champions (SquadTiers): the road is plain, the Warlord's camp the hardest.
        public static float Difficulty(ValeriaZone zone)
        {
            switch (zone)
            {
                case ValeriaZone.Roadside: return 0f;
                case ValeriaZone.Farmstead: return 0.15f;
                case ValeriaZone.Village: return 0.2f;
                case ValeriaZone.GuardPost: return 0.35f;
                default: return 0.5f;
            }
        }

        // the squad whose spot is nearest to a point (to find the layout entry of a SquadBrain in the scene)
        public static Squad Nearest(Vector3 p)
        {
            Squad best = null;
            float bestDistance = float.MaxValue;
            foreach (Squad squad in Squads)
            {
                float d = (squad.Position - new Vector3(p.x, 0f, p.z)).sqrMagnitude;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = squad;
                }
            }

            return best;
        }

        public static IEnumerable<Vector3> BossHomes()
        {
            foreach (Squad squad in Squads)
                if (squad.Boss)
                    yield return squad.Position;
        }

        // True if the point is inside a blocker or a building nobody can enter.
        public static bool IsSolid(Vector3 p)
        {
            foreach (SuburbsLayout.Blocker b in Blockers)
                if (p.x >= b.Area.xMin && p.x <= b.Area.xMax && p.z >= b.Area.yMin && p.z <= b.Area.yMax)
                    return true;
            foreach (Structure s in Structures)
                if (!s.Enterable && s.Inside(p, 0f))
                    return true;
            return false;
        }
    }
}
