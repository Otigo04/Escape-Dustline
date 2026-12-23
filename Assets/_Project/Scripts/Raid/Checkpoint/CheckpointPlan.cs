using UnityEngine;

namespace Dustline.Raid
{
    public enum CheckpointZone { LongQueue, WaitingTown, Inspection, CustomsHall, Impound, TheWall, WallWalk, PoppyStrip, TheEye, River, FarSide, ZeroPlaza }

    // The numbers of Checkpoint Zero that the layout, the mechanics, the events and the models share (contract, see
    // docs/superpowers/specs/2026-12-23-checkpoint-zero-design.md). Everything else about the map is in CheckpointLayout.
    // Meters, centered on (0, 0), +x is east, +z is north, the camera looks from (-x, -z). The map is NOT square: one long
    // journey from west to east. All ground lies at 0; only the wall and The Eye have storeys (0, 4, 8, World/Storeys).
    public static class CheckpointPlan
    {
        public const string MapId = "checkpoint";
        public const string SceneName = "Raid_Checkpoint";
        public const float HalfX = 130f, HalfZ = 80f;

        // The wall runs through the whole map from south to north and is a building: ground floor, upper floor, and the
        // wall walk on top at WalkLevel. Its sections stand side by side without a gap.
        public const float WallWest = -30f, WallEast = -16f, WalkLevel = 8f;
        public static readonly Rect Wall = Rect.MinMaxRect(WallWest, -HalfZ, WallEast, HalfZ);
        // Wire and dragon's teeth at its eastern foot: nobody walks here (the wall would hide them), except in the Passages.
        public const float ApronEast = -10f;

        public enum SectionKind { Barracks, Breach, Armoury, Gatehouse, Scanner, Cells, Signals }

        public readonly struct Section
        {
            public readonly string Id;
            public readonly SectionKind Kind;
            public readonly float South, North;
            // stairs that lead up to the wall walk
            public readonly bool WalkStairs;

            public Section(string id, SectionKind kind, float south, float north, bool walkStairs)
            {
                Id = id;
                Kind = kind;
                South = south;
                North = north;
                WalkStairs = walkStairs;
            }

            public Rect Area => Rect.MinMaxRect(WallWest, South, WallEast, North);
        }

        public static readonly Section[] Sections =
        {
            new Section("barracks", SectionKind.Barracks, -80f, -56f, true),
            // a truck went through here: rubble on the ground, a steel footbridge carries the walk across the gap
            new Section("breach", SectionKind.Breach, -56f, -44f, false),
            new Section("armoury", SectionKind.Armoury, -44f, -12f, true),
            new Section("gatehouse", SectionKind.Gatehouse, -12f, 12f, false),
            new Section("scanner", SectionKind.Scanner, 12f, 36f, false),
            new Section("cells", SectionKind.Cells, 36f, 60f, true),
            new Section("signals", SectionKind.Signals, 60f, 80f, false),
        };

        // The ways through the wall on the ground, each from x = WallWest to ApronEast. Center z and free width.
        public enum PassageKind
        {
            // the main gate: wide and loud, falls shut in an alarm
            Gate,
            // always open, over rubble, slow and in the open
            Breach,
            // a door on both sides, through the armoury
            Service,
            // the luggage belt through the scanner tunnel, carries whoever stands on it
            Belt,
            // a door on both sides, through the cell block
            Cells
        }

        public readonly struct Passage
        {
            public readonly string Id;
            public readonly PassageKind Kind;
            public readonly float Z, Width;

            public Passage(string id, PassageKind kind, float z, float width)
            {
                Id = id;
                Kind = kind;
                Z = z;
                Width = width;
            }
        }

        public static readonly Passage[] Passages =
        {
            new Passage("breach", PassageKind.Breach, -50f, 7f),
            new Passage("service", PassageKind.Service, -28f, 2.4f),
            new Passage("gate", PassageKind.Gate, 0f, 10f),
            new Passage("belt", PassageKind.Belt, 24f, 3f),
            new Passage("cells", PassageKind.Cells, 48f, 2.4f),
        };

        // West of the wall. The road runs along z = 0 through the whole map.
        public const float RoadWidth = 14f;
        public static readonly Rect Queue = Rect.MinMaxRect(-128f, -14f, -82f, 14f);
        public static readonly Rect Town = Rect.MinMaxRect(-124f, 22f, -84f, 72f);
        public static readonly Rect Canopy = Rect.MinMaxRect(-74f, -13f, -44f, 13f);
        public static readonly Rect CustomsHall = Rect.MinMaxRect(-76f, 24f, -36f, 54f);
        public static readonly Rect ImpoundYard = Rect.MinMaxRect(-84f, -72f, -38f, -26f);

        // The strip between the wall and the river, full of poppies because nobody has set foot in it for years.
        public static readonly Rect Strip = Rect.MinMaxRect(ApronEast, -HalfZ, 46f, HalfZ);
        // The round observation tower in it: ground floor and control room above.
        public static readonly Vector3 Eye = new Vector3(20f, 0f, 46f);
        public const float EyeRadius = 8f;
        // Mines lie in these fields only (visible, and marked by signs); the paths between them are safe.
        public static readonly Rect[] MineFields =
        {
            Rect.MinMaxRect(-4f, 14f, 38f, 32f), Rect.MinMaxRect(-4f, -36f, 38f, -14f), Rect.MinMaxRect(2f, -74f, 36f, -56f),
        };

        // A searchlight stands at Post (level of its lamp: Height) and sweeps along Path on the ground and back.
        public readonly struct Searchlight
        {
            public readonly string Id;
            public readonly Vector3 Post;
            public readonly Vector2[] Path;

            public Searchlight(string id, Vector3 post, params Vector2[] path)
            {
                Id = id;
                Post = post;
                Path = path;
            }
        }

        public static readonly Searchlight[] Searchlights =
        {
            new Searchlight("gate_west", new Vector3(-27f, 10f, 14f), new Vector2(-39.5f, 17f), new Vector2(-39.5f, -17f)),
            new Searchlight("gate_east", new Vector3(-19f, 10f, 14f), new Vector2(0f, 9f), new Vector2(38f, 9f), new Vector2(38f, -9f)),
            new Searchlight("south", new Vector3(-19f, 10f, -44f), new Vector2(0f, -46f), new Vector2(40f, -46f)),
            new Searchlight("north", new Vector3(20f, 10f, 46f), new Vector2(0f, 58f), new Vector2(2f, 38f), new Vector2(40f, 36f)),
            new Searchlight("river", new Vector3(20f, 10f, 46f), new Vector2(43f, 60f), new Vector2(43f, 14f)),
        };
        public const float BeamRadius = 3.5f, BeamSpeed = 5f;
        // seconds in the light until the alarm, and how long the gate stays shut and the guns stay awake
        public const float SpottedAfter = 1.4f, AlarmSeconds = 35f, AlarmPause = 25f;

        // Automatic guns on the wall. They sleep until an alarm, and each covers its half circle only.
        public static readonly Vector3[] WallTurrets = { new Vector3(-29f, 8f, 20f), new Vector3(-29f, 8f, -20f), new Vector3(-17f, 8f, 30f), new Vector3(-17f, 8f, -36f) };
        // Heavy guns on the wall walk that the player can man. Yaw: where the barrel points.
        public static readonly (Vector3 at, float yaw)[] MannedGuns = { (new Vector3(-17.5f, 8f, 4f), 90f), (new Vector3(-28.5f, 8f, -4f), 270f) };

        // The river runs from north to south, its water is not walkable.
        public const float RiverWest = 50f, RiverEast = 66f;
        public static readonly Rect Bridge = Rect.MinMaxRect(46f, -7f, 70f, 7f);
        // the white line: Haldenmark ends here
        public const float ZeroLineX = 58f;
        // a raft on a rope, pulled across by whoever stands on it
        public static readonly Vector3 RaftWest = new Vector3(48.5f, 0f, -52f), RaftEast = new Vector3(67.5f, 0f, -52f);
        // the cable somebody stretched from the wall walk over the strip and the river, one way
        public static readonly Vector3 EscapeLineFrom = new Vector3(-16.8f, 8f, 64f), EscapeLineTo = new Vector3(74f, 0f, 24f);

        // East of the river: a tidy little place that has been waiting for guests.
        public static readonly Rect FarVillage = Rect.MinMaxRect(74f, -72f, 126f, 14f);
        // The arena of Paulingo: a round, flat plaza. Nothing of the other packages reaches into it.
        public static readonly Vector3 BossHome = new Vector3(100f, 0f, 48f);
        public const float ArenaRadius = 21f, BossLeash = 28f;
        // Shot open they put out the fire around them. They stand just inside the edge of the arena.
        public static readonly Vector3[] Hydrants = { new Vector3(86.5f, 0f, 34.5f), new Vector3(113.5f, 0f, 34.5f), new Vector3(86.5f, 0f, 61.5f), new Vector3(113.5f, 0f, 61.5f) };
        // His getaway car races through here from east to west: free of everything up to the edge of the map.
        public static readonly Rect GetawayLane = Rect.MinMaxRect(74f, 45.5f, 130f, 50.5f);

        // Offices that stamp an exit visa, one is enough for the Border House.
        public static readonly Vector3[] VisaDesks = { new Vector3(-56f, 0f, 48f), new Vector3(-23f, 4f, 0f), new Vector3(20f, 4f, 46f) };

        public static bool InMap(float x, float z) => Mathf.Abs(x) <= HalfX && Mathf.Abs(z) <= HalfZ;

        public static bool InArena(Vector3 point) =>
            new Vector2(point.x - BossHome.x, point.z - BossHome.z).sqrMagnitude <= ArenaRadius * ArenaRadius;

        // On the side of the wall where every raid starts.
        public static bool IsWest(Vector3 point) => point.x < WallWest;

        public static bool IsFarSide(Vector3 point) => point.x > ZeroLineX;

        // The section of the wall at this z, null outside the wall.
        public static Section? SectionAt(float x, float z)
        {
            foreach (Section s in Sections)
                if (s.Area.Contains(new Vector2(x, z)))
                    return s;
            return null;
        }
    }
}
