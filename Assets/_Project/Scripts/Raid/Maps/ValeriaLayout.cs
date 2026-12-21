using System.Collections.Generic;
using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    public enum ValeriaZone { Roadside, Farmstead, Village, GuardPost, WarlordCamp }

    public enum ValeriaPiece { Landmark, House, Ruin }

    // Everything fixed about Valeria Village, as plain data: a ruined farm village in a valley, 112 x 112 m, centered on
    // (0, 0). The camera looks from -x/-z and the player starts in that corner, on the country road where the truck
    // crashed. The road climbs north through the village to the North Road exit; the farm lies east of the crossing,
    // the chapel and the ruin west of it, the old guard post and the Scrap Warlord's camp in the north-east.
    // Built by Dustline > Build Valeria (ValeriaBuilder). Models come from the Suburbs kit (SuburbsKit).
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ValeriaLayout
    {
        public const float Half = 56f;
        public static readonly Vector3 PlayerStart = new Vector3(-47f, 0f, -45f);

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

            public ContainerSpot(string model, ValeriaZone zone, float x, float z, float yaw = 0f, string variant = null)
            {
                Model = model;
                Zone = zone;
                X = x;
                Z = z;
                Yaw = yaw;
                Variant = variant;
            }

            public Vector3 Position => new Vector3(X, 0f, Z);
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
            // the farm east of the crossing: farmhouse, barn, the silo seen from far
            Structure.Home("farmhouse", ValeriaZone.Farmstead, HouseType.Double, 1, 18f, -40f, 18f, -28f),
            Structure.Landmark("barn", ValeriaZone.Farmstead, BuildingKind.Barn, 38f, -40f, 0f, 12f, 8f, true),
            Structure.Landmark("silo", ValeriaZone.Farmstead, BuildingKind.WaterTower, 48f, -24f, 0f, 6f, 6f, false),

            // the village west of the road: chapel, two houses, the old store and the ruin with its cellar
            Structure.Landmark("chapel", ValeriaZone.Village, BuildingKind.Church, -30f, -8f, 90f, 14f, 10f, true),
            Structure.Home("house_well", ValeriaZone.Village, HouseType.Single, 2, -14f, 18f, -6f, 6f),
            Structure.Home("house_lane", ValeriaZone.Village, HouseType.Bungalow, 3, -30f, 24f, -22f, 12f),
            Structure.Landmark("store", ValeriaZone.Village, BuildingKind.Bakery, -2f, 30f, 270f, 8f, 7f, true),
            Structure.Home("ruin", ValeriaZone.Village, HouseType.Single, 0, -44f, 34f, -40f, 20f, ruin: true),

            // the old guard post on the east track: barracks and a booth at the barrier
            Structure.Home("guard_post", ValeriaZone.GuardPost, HouseType.Bungalow, 1, 38f, 6f, 26f, 8f),
            Structure.Landmark("guard_booth", ValeriaZone.GuardPost, BuildingKind.BusShelter, 26f, 18f, 180f, 6f, 3f, false),

            // Build 5, more to search and more cover (Orhan: "too much open space"): the toll house and a burnt-out
            // farm by the road, a house on the way to the chapel, a ruin and a house in the west, two houses and a
            // cottage north of the store, the machine barn and the tractor shed between farm and guard post, and the
            // guard post's store room
            Structure.Home("tollhouse", ValeriaZone.Roadside, HouseType.Single, 2, -14f, -49f, -14f, -38f),
            Structure.Home("crash_farm", ValeriaZone.Roadside, HouseType.Bungalow, 0, -28f, -50f, -28f, -40f, ruin: true),
            Structure.Home("house_square", ValeriaZone.Village, HouseType.Single, 3, -14f, -16f, -4f, -16f),
            Structure.Home("ruin_west", ValeriaZone.Village, HouseType.Single, 3, -45f, -16f, -36f, -14f, ruin: true),
            Structure.Home("house_west", ValeriaZone.Village, HouseType.Bungalow, 2, -45f, 10f, -36f, 14f),
            Structure.Home("house_nw", ValeriaZone.Village, HouseType.Single, 1, -30f, 46f, -24f, 40f),
            Structure.Home("cottage", ValeriaZone.Village, HouseType.Single, 1, 14f, 30f, 4f, 28f),
            Structure.Home("house_north", ValeriaZone.Village, HouseType.Double, 3, 12f, 46f, 4f, 40f),
            Structure.Home("tractor_shed", ValeriaZone.Farmstead, HouseType.Single, 0, 36f, -13f, 36f, -4f, ruin: true),
            Structure.Home("post_store", ValeriaZone.GuardPost, HouseType.Single, 2, 48f, -6f, 38f, -6f),
            Structure.Landmark("machine_barn", ValeriaZone.Farmstead, BuildingKind.Barn, 22f, -12f, 0f, 12f, 8f, true),
        };

        public static readonly SuburbsLayout.Road[] Roads =
        {
            // the country road: from the crash site in the south-west up through the village to the north
            new SuburbsLayout.Road("country_road", RoadKind.Street, 6f, -80f, -58f, -60f, -50f, -44f, -45f, -22f, -36f, -2f, -22f, 6f, -2f, 4f, 22f, -6f, 42f, -9f, 60f, -10f, 80f),
            new SuburbsLayout.Road("farm_lane", RoadKind.Path, 4f, -2f, -22f, 16f, -27f, 32f, -30f, 46f, -32f).CapEnd(EndCap.FieldGate),
            new SuburbsLayout.Road("post_track", RoadKind.Path, 4f, 6f, -2f, 22f, 6f, 40f, 12f, 52f, 14f).CapEnd(EndCap.Barrier),
            new SuburbsLayout.Road("camp_track", RoadKind.Path, 3f, 40f, 12f, 40f, 28f, 34f, 40f),
            new SuburbsLayout.Road("village_path", RoadKind.Path, 3f, 6f, -2f, -8f, 4f, -24f, 10f, -38f, 20f, -50f, 30f).CapEnd(EndCap.FieldGate),
        };

        public static readonly SuburbsLayout.Patch[] Patches =
        {
            new SuburbsLayout.Patch("farmyard", PatchKind.Paving, 10f, -34f, 34f, 8f),
            new SuburbsLayout.Patch("wheat", PatchKind.Field, 14f, -54f, 36f, 8f),
            new SuburbsLayout.Patch("kitchen_garden", PatchKind.Garden, -26f, 30f, 10f, 8f),
            new SuburbsLayout.Patch("camp_ground", PatchKind.Asphalt, 26f, 34f, 18f, 16f),
            new SuburbsLayout.Patch("village_square", PatchKind.Paving, -18f, 0f, 12f, 10f),
        };

        // ponds and walls you cannot cross: the creek pool south of the chapel, the well on the square
        public static readonly SuburbsLayout.Blocker[] Blockers =
        {
            new SuburbsLayout.Blocker("pond", -40f, -32f, 12f, 8f),
            new SuburbsLayout.Blocker("well", -13.5f, 3.5f, 3f, 3f),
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
            new Squad("road_fire", ValeriaZone.Roadside, -20f, -30f, false, M(Scavenger, 2)).Camp(),
            // a round through the farmyard and behind the barn
            new Squad("farm", ValeriaZone.Farmstead, 22f, -30f, false, M(Raider), M(Scavenger)).Patrol(12f, -30f, 30f, -31f, 46f, -34f, 46f, -46f, 28f, -48f),
            // on guard at the chapel door, one of them with grenades
            new Squad("chapel", ValeriaZone.Village, -22f, -6f, false, M(Scavenger, 2), M(Bomber)),
            // along the village path, past the well and the ruin
            new Squad("village", ValeriaZone.Village, -10f, 8f, false, M(Rifleman), M(Scavenger)).Patrol(-6f, 6f, -22f, 10f, -36f, 18f, -20f, 30f, -8f, 22f),
            // the guard post holds the barrier, a marksman watches the road
            new Squad("guard_post", ValeriaZone.GuardPost, 30f, 10f, false, M(Raider), M(Rifleman), M(Marksman)),
            // the Scrap Warlord in his camp, two raiders with him (questline-masterplan): one rushes you
            new Squad("boss", ValeriaZone.WarlordCamp, 34f, 44f, true, M(BossPrefab), M(Raider), M(Stormer)),

            // Build 5: a round through the machine yard, the west ruins, the lane north of the store, the toll house
            new Squad("machine_yard", ValeriaZone.Farmstead, 28f, -4f, false, M(Raider), M(Scavenger)).Patrol(14f, -4f, 30f, -4f, 43f, -19f, 28f, -19f),
            new Squad("west_ruins", ValeriaZone.Village, -40f, -6f, false, M(Shotgunner), M(Scavenger)),
            new Squad("north_lane", ValeriaZone.Village, 6f, 36f, false, M(Rifleman), M(Scavenger)).Patrol(6f, 36f, 20f, 36f, 20f, 54f, 2f, 52f),
            new Squad("toll", ValeriaZone.Roadside, -12f, -40f, false, M(Scavenger, 2)).Camp(),

            // only in some raids (Variants): camps at the mill, by the pond, in the scrapyard and in the north
            new Squad("camp_mill", ValeriaZone.Farmstead, 38f, -48f, false, M(Raider), M(Scavenger)).Camp().Optional("camp_mill"),
            new Squad("camp_pond", ValeriaZone.Village, -34f, -19f, false, M(Scavenger, 2)).Camp().Optional("camp_pond"),
            new Squad("camp_scrap", ValeriaZone.Roadside, 0f, -46f, false, M(Rifleman), M(Scavenger)).Camp().Optional("camp_scrap"),
            new Squad("camp_north", ValeriaZone.Village, -38f, 40f, false, M(Raider), M(Bomber)).Camp().Optional("camp_north"),
        };

        // What only some raids have (RaidVariety, rolled at raid start by RaidVariants): the camps above with their
        // loot, two roadblocks, a wrecked convoy on the village path and one stash in the south and one in the north.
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
            new ContainerSpot("SupplyCrate", ValeriaZone.Roadside, -38f, -38f), new ContainerSpot("Suitcase", ValeriaZone.Roadside, -33f, -46f),
            new ContainerSpot("Toolbox", ValeriaZone.Roadside, -14f, -36f), new ContainerSpot("DuffelBag", ValeriaZone.Roadside, -4f, -30f),

            // farmstead: in the farmhouse, in the barn, at the silo, in the yard
            new ContainerSpot("MedicalBox", ValeriaZone.Farmstead, 15f, -41f), new ContainerSpot("Suitcase", ValeriaZone.Farmstead, 21f, -39f),
            new ContainerSpot("SupplyCrate", ValeriaZone.Farmstead, 35f, -41f), new ContainerSpot("Toolbox", ValeriaZone.Farmstead, 41f, -39f),
            new ContainerSpot("DuffelBag", ValeriaZone.Farmstead, 44f, -28f), new ContainerSpot("SupplyCrate", ValeriaZone.Farmstead, 28f, -24f),

            // village: chapel, houses, store, ruin and its cellar
            new ContainerSpot("Suitcase", ValeriaZone.Village, -31f, -12f), new ContainerSpot("MedicalBox", ValeriaZone.Village, -29f, -4f),
            new ContainerSpot("DuffelBag", ValeriaZone.Village, -14f, 18f), new ContainerSpot("Toolbox", ValeriaZone.Village, -30f, 24f),
            new ContainerSpot("MedicalBox", ValeriaZone.Village, -2f, 30f), new ContainerSpot("SupplyCrate", ValeriaZone.Village, -44f, 34f),
            new ContainerSpot("Suitcase", ValeriaZone.Village, -46f, 33f), new ContainerSpot("DuffelBag", ValeriaZone.Village, -10f, 0f),

            // guard post
            new ContainerSpot("WeaponCase", ValeriaZone.GuardPost, 38f, 6f), new ContainerSpot("SupplyCrate", ValeriaZone.GuardPost, 24f, 13f),
            new ContainerSpot("MedicalBox", ValeriaZone.GuardPost, 40f, 4f), new ContainerSpot("Toolbox", ValeriaZone.GuardPost, 46f, 14f),

            // the Warlord's camp
            new ContainerSpot("WeaponCase", ValeriaZone.WarlordCamp, 30f, 47f), new ContainerSpot("WeaponCase", ValeriaZone.WarlordCamp, 39f, 46f),
            new ContainerSpot("SupplyCrate", ValeriaZone.WarlordCamp, 28f, 39f), new ContainerSpot("DuffelBag", ValeriaZone.WarlordCamp, 41f, 37f),
            new ContainerSpot("MedicalBox", ValeriaZone.WarlordCamp, 32f, 35f),

            // Build 5: two in every new building (the middle and a free corner, make_suburbs_kit.furnish), a second
            // one in two village houses, small finds outside (scrapyard, sandbags, wrecks)
            new ContainerSpot("Suitcase", ValeriaZone.Roadside, -14f, -49f), new ContainerSpot("Footlocker", ValeriaZone.Roadside, -16.8f, -46.7f),
            new ContainerSpot("Toolbox", ValeriaZone.Roadside, -28f, -50f), new ContainerSpot("ScrapPile", ValeriaZone.Roadside, -24.6f, -48.2f),
            new ContainerSpot("MedicalBox", ValeriaZone.Village, -14f, -16f), new ContainerSpot("Footlocker", ValeriaZone.Village, -11.7f, -13.2f),
            new ContainerSpot("SupplyCrate", ValeriaZone.Village, -45f, -16f), new ContainerSpot("ScrapPile", ValeriaZone.Village, -43.4f, -12.8f),
            new ContainerSpot("Suitcase", ValeriaZone.Village, -45f, 10f), new ContainerSpot("Footlocker", ValeriaZone.Village, -42f, 7.6f),
            new ContainerSpot("DuffelBag", ValeriaZone.Village, -30f, 46f), new ContainerSpot("Footlocker", ValeriaZone.Village, -26.4f, 46.4f),
            new ContainerSpot("Footlocker", ValeriaZone.Village, 14f, 30f), new ContainerSpot("MedicalBox", ValeriaZone.Village, 12.3f, 26.8f),
            new ContainerSpot("Suitcase", ValeriaZone.Village, 11.8f, 45.9f), new ContainerSpot("Footlocker", ValeriaZone.Village, 8.1f, 47.6f),
            new ContainerSpot("Toolbox", ValeriaZone.Farmstead, 36f, -13f), new ContainerSpot("ScrapPile", ValeriaZone.Farmstead, 33.2f, -10.7f),
            new ContainerSpot("AmmoCan", ValeriaZone.GuardPost, 48f, -6f), new ContainerSpot("MedicalBox", ValeriaZone.GuardPost, 45.7f, -8.8f),
            new ContainerSpot("SupplyCrate", ValeriaZone.Farmstead, 23.5f, -12f), new ContainerSpot("Toolbox", ValeriaZone.Farmstead, 20.5f, -9.8f),
            new ContainerSpot("Footlocker", ValeriaZone.Village, -10.4f, 17.7f), new ContainerSpot("Footlocker", ValeriaZone.Village, -31.8f, 20.6f),
            new ContainerSpot("ScrapPile", ValeriaZone.Roadside, -2.5f, -41f), new ContainerSpot("ScrapPile", ValeriaZone.Roadside, -7f, -41.5f),
            new ContainerSpot("AmmoCan", ValeriaZone.Farmstead, 15.5f, -7.5f), new ContainerSpot("AmmoCan", ValeriaZone.GuardPost, 42.5f, 1.5f),
            new ContainerSpot("AmmoCan", ValeriaZone.Village, -40f, 4f), new ContainerSpot("ScrapPile", ValeriaZone.Village, -17f, 46f),

            // only in some raids (Variants)
            new ContainerSpot("DuffelBag", ValeriaZone.Farmstead, 35.5f, -52.5f, 0f, "camp_mill"), new ContainerSpot("AmmoCan", ValeriaZone.Farmstead, 42f, -50f, 0f, "camp_mill"),
            new ContainerSpot("SupplyCrate", ValeriaZone.Village, -38f, -22.5f, 0f, "camp_pond"), new ContainerSpot("Footlocker", ValeriaZone.Village, -31f, -21f, 0f, "camp_pond"),
            new ContainerSpot("AmmoCan", ValeriaZone.Roadside, -5f, -47.5f, 0f, "camp_scrap"),
            new ContainerSpot("Toolbox", ValeriaZone.Village, -41f, 43f, 0f, "camp_north"), new ContainerSpot("AmmoCan", ValeriaZone.Village, -35f, 43.5f, 0f, "camp_north"),
            new ContainerSpot("AmmoCan", ValeriaZone.Village, 9.5f, 10.5f, 0f, "block_road"),
            new ContainerSpot("AmmoCan", ValeriaZone.Farmstead, 12f, -20f, 0f, "block_farm"),
            new ContainerSpot("DuffelBag", ValeriaZone.Village, -28f, 8f, 0f, "convoy"), new ContainerSpot("Suitcase", ValeriaZone.Village, -34f, 12.5f, 0f, "convoy"),
            new ContainerSpot("SupplyCrate", ValeriaZone.Village, -52f, -8f, 0f, "stash_west"),
            new ContainerSpot("DuffelBag", ValeriaZone.Farmstead, 51f, -36f, 0f, "stash_mill"),
            new ContainerSpot("DuffelBag", ValeriaZone.GuardPost, 52f, 26f, 0f, "stash_post"),
            new ContainerSpot("SupplyCrate", ValeriaZone.Village, -20f, 52f, 0f, "stash_lane"),
        };

        // the story spots: your truck in the ditch, the scavengers' fire, the barricades of the camp, the barrier
        public static readonly Prop[] Props =
        {
            new Prop("Wreck_Van", -40f, -42f, 120f), new Prop("Wreck_Burned", -28f, -44f, 40f), new Prop("Cart_Overturned", -36f, -48f, 10f),
            new Prop("Campfire", -20f, -32f), new Prop("Tent_Small", -16f, -27f, 200f), new Prop("JerryCans", -23f, -28f, 70f),
            new Prop("Scarecrow", 24f, -52f, 180f), new Prop("Wreck_Pickup", 30f, -20f, 80f), new Prop("Barrels_Group", 46.5f, -38f),
            new Prop("Shed", 8f, -44f, 90f), new Prop("Clothesline_Colorful", 12f, -33f),
            new Prop("Roadblock", 22f, 7f, 70f), new Prop("Sandbags", 32f, 15f, 0f), new Prop("Sandbags", 31f, 1f, 90f), new Prop("Lantern_Post", 28f, 15f),
            new Prop("Campfire", 34f, 41f), new Prop("Tarp_Shelter", 29f, 44f, 20f), new Prop("Tent_Small", 40f, 42f, 250f), new Prop("Crates_Stack", 37f, 48f),
            new Prop("Board_Graffiti", 26f, 36f, 300f), new Prop("Board_Graffiti", 43f, 33f, 30f), new Prop("Roadblock", 36f, 31f, 10f),
            new Prop("Wreck_Flipped", 46f, 42f, 75f), new Prop("FireBarrel", 31f, 38f), new Prop("FireBarrel", 42f, 47f), new Prop("Lantern_Post", 38f, 36f),
            new Prop("Dumpster", 3f, 35f, 90f), new Prop("Bench", -18f, -3f, 90f), new Prop("Lamp", -10f, 6f), new Prop("Lamp", 4f, 18f),
            new Prop("Fridge_Dumped", -40f, 30f, 30f), new Prop("Mattress", -38f, 40f, 10f), new Prop("Planter_Overgrown", -34f, 30f),
            new Prop("RoadSign_Bent", -8f, 48f, 180f), new Prop("Roadblock", -9f, 46f, 0f), new Prop("RoadSign_Bent", -42f, -40f, 45f),
            new Prop("Lantern_Post", -48f, 40f), new Prop("Crates_Stack", -48f, 46f, 90f),
            new Prop("Sandbags", 6f, -48f, 0f), new Prop("Cones", 10f, -48f),
            // the farm of the valley (Valeria kit): the mill on the field, hay, the cart, the trough, the tower of the guard post
            new Prop("Windmill", 52f, -50f, 220f), new Prop("HayBale", 27f, -46f, 20f), new Prop("HayBale", 25.4f, -46.6f, 80f),
            new Prop("Haystack", 33f, -47f, 0f), new Prop("HayCart", 4f, -38f, 30f), new Prop("Trough", 34f, -25f, 90f),
            new Prop("Watchtower", 44f, 22f, 0f), new Prop("Sign_Valeria", -27f, -32.5f, 60f),

            // Build 5: the scrapyard south of the crossing, sandbag nests and wrecks for cover in the open land,
            // sheds, a barricade in the west, junk in the north
            new Prop("Wreck_Kombi", -4f, -38.5f, 30f), new Prop("Wreck_Burned", 1f, -43f, 100f), new Prop("Barrels_Group", -8.5f, -44.5f, 10f),
            new Prop("Crates_Stack", 0.5f, -38f, 15f), new Prop("Trash_Burnt", -5f, -44.5f), new Prop("Fridge_Dumped", -9.5f, -38f, 200f),
            new Prop("Sandbags", 14f, -5.5f, 0f), new Prop("Sandbags", 12.6f, -7f, 90f), new Prop("Wreck_Pickup", 9.5f, -14f, 60f),
            new Prop("Sandbags", 44f, 0.5f, 0f), new Prop("Sandbags", 41f, 0.5f, 0f), new Prop("Crates_Stack", 52f, 2f, 90f),
            new Prop("Shed", 26f, -1f, 0f), new Prop("Shed", -36f, 49f, 180f), new Prop("Shed", 4f, -50f, 0f),
            new Prop("Roadblock", -39f, 1.5f, 0f), new Prop("Sandbags", -42f, 2.5f, 90f), new Prop("JerryCans", -37f, 4f, 30f),
            new Prop("Wreck_Van", -18f, 48f, 70f), new Prop("Board_Graffiti", -22f, 42f, 30f), new Prop("Wreck_Flipped", 20f, 22f, 15f),
            new Prop("Barrels_Group", 18.5f, -18.5f, 90f), new Prop("Cart_Overturned", 30f, -18.5f, 40f), new Prop("Wreck_Kombi", 46f, -16f, 170f),
            new Prop("Sandbags", -22f, -22f, 45f), new Prop("Sandbags", 22f, 30f, 90f), new Prop("Tree_Fallen", 0f, 4f, 80f),

            // only in some raids (Variants)
            new Prop("Campfire", 38f, -51f, 0f, "camp_mill"), new Prop("Tent_Small", 41f, -53f, 200f, "camp_mill"), new Prop("Sandbags", 35f, -45f, 20f, "camp_mill"),
            new Prop("Campfire", -35f, -22f, 0f, "camp_pond"), new Prop("Tarp_Shelter", -30f, -18.5f, 160f, "camp_pond"),
            new Prop("Campfire", 0f, -49f, 0f, "camp_scrap"), new Prop("Tarp_Shelter", 4.5f, -46f, 250f, "camp_scrap"),
            new Prop("Campfire", -38f, 43f, 0f, "camp_north"), new Prop("Tent_Small", -43f, 46f, 30f, "camp_north"), new Prop("FireBarrel", -35f, 39f, 0f, "camp_north"),
            new Prop("Roadblock", 3.6f, 12f, 0f, "block_road"), new Prop("Sandbags", 9.2f, 13f, 90f, "block_road"), new Prop("Cones", 6.5f, 9f, 0f, "block_road"),
            new Prop("Board_Graffiti", 6f, -23f, 75f, "block_farm"), new Prop("Sandbags", 9.5f, -19.5f, 0f, "block_farm"), new Prop("Wreck_Burned", 3f, -27f, 20f, "block_farm"),
            new Prop("Wreck_Pickup", -31f, 15f, 125f, "convoy"), new Prop("Wreck_Van", -25.5f, 9f, 60f, "convoy"), new Prop("JerryCans", -31.5f, 11f, 0f, "convoy"),
            new Prop("Crates_Stack", -53f, -10.5f, 0f, "stash_west"), new Prop("Mattress", -53.5f, -5f, 80f, "stash_west"),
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
