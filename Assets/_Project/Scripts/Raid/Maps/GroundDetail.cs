using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    public enum GroundMark { GrassLight, GrassDark, Dirt, Mud, Puddle, Oil, Crack, Repair, Rut, LaneMark, Leaves, Tuft, TuftDry }

    // One flat mark on the ground: an irregular patch (Size across, stretched along its yaw) or a strip (Size.x wide,
    // Size.y long). Height decides what it lies on, see GroundDetail.
    public readonly struct GroundSpot
    {
        public readonly GroundMark Mark;
        public readonly Vector2 Position;
        public readonly float Height, Yaw;
        public readonly Vector2 Size;
        public readonly int Seed;

        public GroundSpot(GroundMark mark, Vector2 position, float height, float yaw, Vector2 size, int seed)
        {
            Mark = mark;
            Position = position;
            Height = height;
            Yaw = yaw;
            Size = size;
            Seed = seed;
        }
    }

    // What the ground of a map tells: lighter and darker grass, trodden earth before the doors, ruts on the dirt ways,
    // cracks, repairs, puddles and oil on the asphalt, worn lane marks, leaves under the trees. Flat marks without
    // collision, worked out from the layout and a seed; the builders fold them into a few meshes (GroundDetailBuilder).
    public static class GroundDetail
    {
        // The heights slip between the ground layers of SuburbsGeometry (garden 0.006, fields 0.01, curb and verge 0.012,
        // paths 0.014, streets 0.016/0.017, paving 0.02): a mark that runs over the edge of its layer disappears under the
        // next higher one instead of lying on it.
        public const float OnMeadow = 0.003f, OnLawn = 0.008f, OnRoad = 0.0185f, OnPaving = 0.023f;

        public sealed class Map
        {
            public float Half;
            public SuburbsLayout.Road[] Roads;
            public SuburbsLayout.Patch[] Patches;
            // where people walk in and out: the point before the door and the way out
            public List<(Vector3 door, Vector3 front)> Doors;
            public List<PropSpot> Props;
            // inside a building or a blocker
            public System.Func<Vector3, float, bool> Covered;
            public bool LaneMarks;
            // how far curb or verge reach beyond a street without sidewalk
            public float Frame = 0.4f;
            // grass tufts per square meter where the grass grows thick, 0: no meadow
            public float Tufts = 1f;
        }

        public static Map Suburbs()
        {
            var doors = new List<(Vector3, Vector3)>();
            foreach (SuburbsLayout.Plot plot in SuburbsLayout.Plots)
                foreach (Vector3 door in plot.Doors)
                    doors.Add((door, plot.Front));
            foreach (SuburbsLayout.Building b in SuburbsLayout.Buildings)
                if (b.Enterable)
                    doors.Add((b.DoorPoint, b.Front));
            var props = SuburbsDressing.Generate();
            props.AddRange(SuburbsDressing.OnRoads());
            props.AddRange(SuburbsDressing.Stories());
            return new Map
            {
                Half = SuburbsLayout.Half, Roads = SuburbsLayout.Roads, Patches = SuburbsLayout.Patches, Doors = doors, Props = props, LaneMarks = true,
                Covered = (p, by) =>
                {
                    foreach (SuburbsLayout.Plot plot in SuburbsLayout.Plots)
                        if (plot.InsideHouse(p, by))
                            return true;
                    foreach (SuburbsLayout.Building b in SuburbsLayout.Buildings)
                        if (Grow(b.Footprint, by).Contains(new Vector2(p.x, p.z)))
                            return true;
                    return InBlocker(SuburbsLayout.Blockers, p, by);
                },
            };
        }

        public static Map Valeria()
        {
            var doors = new List<(Vector3, Vector3)>();
            foreach (ValeriaLayout.Structure s in ValeriaLayout.Structures)
                if (s.Enterable)
                {
                    Vector3 front = Quaternion.Euler(0f, s.Yaw, 0f) * Vector3.forward;
                    doors.Add((s.Center + front * (s.Size.y * 0.5f), front));
                }
            var props = ValeriaDressing.Generate();
            foreach (ValeriaLayout.Prop p in ValeriaLayout.Props)
                if (p.Variant == null)
                    props.Add(new PropSpot(p.Piece, p.Position, p.Yaw));
            return new Map
            {
                Half = ValeriaLayout.Half, Roads = ValeriaLayout.Roads, Patches = ValeriaLayout.Patches, Doors = doors, Props = props, Frame = 0.7f,
                Covered = (p, by) =>
                {
                    foreach (ValeriaLayout.Structure s in ValeriaLayout.Structures)
                        if (s.Inside(p, by))
                            return true;
                    return InBlocker(ValeriaLayout.Blockers, p, by);
                },
            };
        }

        public static List<GroundSpot> Generate(Map map, int seed)
        {
            var random = new System.Random(seed);
            var spots = new List<GroundSpot>();
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);

            void Add(GroundMark mark, Vector2 at, float height, float yaw, float width, float length)
            {
                if (Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.y)) < map.Half - 0.5f)
                    spots.Add(new GroundSpot(mark, at, height, yaw, new Vector2(width, length), random.Next()));
            }

            Edges(map, Next, Add);
            Tufts(map, Next, Add);

            // trodden earth from every door outwards
            foreach (var (door, front) in map.Doors)
            {
                float yaw = Mathf.Atan2(front.x, front.z) * Mathf.Rad2Deg;
                Vector3 a = door + front * 1.1f, b = door + front * 2.8f;
                Add(GroundMark.Dirt, new Vector2(a.x, a.z), OnLawn, yaw + Next(-8f, 8f), Next(2f, 2.6f), Next(2f, 2.6f));
                Add(GroundMark.Dirt, new Vector2(b.x, b.z), OnLawn, yaw + Next(-12f, 12f), Next(1.2f, 1.7f), Next(2.4f, 3.4f));
            }

            foreach (SuburbsLayout.Road road in map.Roads)
            {
                bool street = road.Kind == RoadKind.Street;
                for (float d = 1f; d < road.Length - 1f; d += street ? 4.5f : 2.4f)
                {
                    road.Sample(d, out Vector2 point, out Vector2 direction);
                    if (Mathf.Max(Mathf.Abs(point.x), Mathf.Abs(point.y)) > map.Half || !Alone(map, road, point, 0.5f) || map.Covered(new Vector3(point.x, 0f, point.y), 0.5f))
                        continue;
                    var side = new Vector2(-direction.y, direction.x);
                    float yaw = Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
                    if (!street)
                    {
                        // two ruts with gaps, mud and puddles in them
                        foreach (float s in new[] { -0.75f, 0.75f })
                            if (road.Width >= 3f && Next(0f, 1f) < 0.8f)
                                Add(GroundMark.Rut, point + side * (s + Next(-0.06f, 0.06f)), OnRoad, yaw + Next(-2.5f, 2.5f), 0.36f, 3.1f);
                        if (Next(0f, 1f) < 0.2f)
                            Add(Next(0f, 1f) < 0.4f ? GroundMark.Puddle : GroundMark.Mud, point + side * Next(-0.6f, 0.6f), OnRoad + 0.001f, yaw, Next(0.6f, 1f), Next(1f, 1.8f));
                        // grass grows back in from the edges
                        if (Next(0f, 1f) < 0.35f)
                            Add(GroundMark.GrassDark, point + side * (Next(0f, 1f) < 0.5f ? -1f : 1f) * (road.HalfWidth - 0.15f), OnRoad, yaw, 0.5f, Next(1f, 2f));
                        continue;
                    }

                    if (map.LaneMarks && Next(0f, 1f) < 0.8f)
                        Add(GroundMark.LaneMark, point, OnRoad, yaw, 0.13f, Next(1.3f, 1.9f));
                    float room = road.HalfWidth - 1.2f;
                    float roll = Next(0f, 1f);
                    Vector2 beside = point + side * Next(-room, room) + direction * Next(-1.5f, 1.5f);
                    if (roll < 0.28f)
                        Add(GroundMark.Crack, beside, OnRoad + 0.001f, yaw + Next(-70f, 70f), 0.07f, Next(1.4f, 3f));
                    else if (roll < 0.42f)
                        Add(GroundMark.Repair, beside, OnRoad - 0.0005f, yaw + Next(-4f, 4f), Next(0.9f, 1.7f), Next(1f, 2f));
                    else if (roll < 0.5f)
                        Add(GroundMark.Puddle, beside, OnRoad + 0.001f, yaw, Next(0.7f, 1.1f), Next(1.1f, 1.9f));
                    else if (roll < 0.56f)
                        Add(GroundMark.Oil, beside, OnRoad + 0.001f, Next(0f, 360f), Next(0.5f, 0.9f), Next(0.6f, 1.1f));
                }
            }

            // paving and parking lots: cracks, oil, puddles; fields and gardens: darker and lighter earth
            foreach (SuburbsLayout.Patch patch in map.Patches)
            {
                bool hard = patch.Kind == PatchKind.Paving || patch.Kind == PatchKind.Asphalt;
                int count = Mathf.RoundToInt(patch.Area.width * patch.Area.height / 16f);
                for (int i = 0; i < count; i++)
                {
                    float size = Next(0.6f, 1.6f);
                    Rect inner = Grow(patch.Area, -size - 0.3f);
                    if (inner.width <= 0f || inner.height <= 0f)
                        continue;
                    var at = new Vector2(Next(inner.xMin, inner.xMax), Next(inner.yMin, inner.yMax));
                    if (map.Covered(new Vector3(at.x, 0f, at.y), size))
                        continue;
                    float roll = Next(0f, 1f);
                    if (!hard)
                        Add(patch.Kind == PatchKind.Field ? (roll < 0.5f ? GroundMark.Dirt : GroundMark.Mud) : (roll < 0.5f ? GroundMark.GrassLight : GroundMark.GrassDark),
                            at, 0.0115f, Next(0f, 360f), size, size * Next(1f, 1.8f));
                    else if (roll < 0.35f)
                        Add(GroundMark.Crack, at, OnPaving + 0.001f, Next(0f, 360f), 0.07f, size * 1.5f);
                    else if (roll < 0.55f)
                        Add(GroundMark.Dirt, at, OnPaving, Next(0f, 360f), size, size * 1.3f);
                    else if (roll < 0.68f)
                        Add(GroundMark.Puddle, at, OnPaving + 0.001f, Next(0f, 360f), size * 0.8f, size);
                    else if (roll < 0.8f && patch.Kind == PatchKind.Asphalt)
                        Add(GroundMark.Oil, at, OnPaving + 0.001f, Next(0f, 360f), size * 0.6f, size * 0.7f);
                }
            }

            // under what stands there: leaves below the leaf trees, oil below the cars, soot around the fires
            foreach (PropSpot p in map.Props)
            {
                if (p.Position.y > 0.01f)
                    continue;
                var at = new Vector2(p.Position.x, p.Position.z);
                float height = HeightAt(map, at);
                if (p.Piece == "Tree_Leaf")
                {
                    Add(GroundMark.Dirt, at, height, Next(0f, 360f), 1.6f, 2f);
                    Add(GroundMark.Leaves, at, height + 0.002f, Next(0f, 360f), 4f, 4f);
                }
                else if (p.Piece.StartsWith("Car_") || p.Piece.StartsWith("Wreck_"))
                    Add(p.Piece == "Wreck_Burned" ? GroundMark.Oil : height < OnRoad ? GroundMark.Mud : GroundMark.Oil, at, height + 0.001f, p.Yaw + Next(-15f, 15f), 1.9f, 3.4f);
                else if (p.Piece == "Campfire" || p.Piece == "FireBarrel" || p.Piece == "Trash_Burnt")
                    Add(GroundMark.Oil, at, height + 0.001f, Next(0f, 360f), 1.8f, 2f);
                else if (p.Piece == "Bench" || p.Piece == "Shed" || p.Piece.StartsWith("Swing") || p.Piece == "Slide" || p.Piece == "Trough")
                    Add(GroundMark.Dirt, at, height, p.Yaw, 2.6f, 2.6f);
            }

            return Separate(spots);
        }

        // Two marks of different color at the same height flicker where they lie on each other: the later one goes.
        // Heights are kept to a 1024th of a meter (MeshShrinker), so less than this is the same.
        public const float LeastStep = 0.00095f;

        public static List<GroundSpot> Separate(List<GroundSpot> spots)
        {
            const float Cell = 4f;
            var kept = new List<GroundSpot>(spots.Count);
            var cells = new Dictionary<(int, int), List<GroundSpot>>();
            foreach (GroundSpot spot in spots)
            {
                if (Family(spot.Mark) < 0)
                {
                    kept.Add(spot);
                    continue;
                }
                int x = Mathf.FloorToInt(spot.Position.x / Cell), z = Mathf.FloorToInt(spot.Position.y / Cell);
                bool free = true;
                for (int i = x - 1; i <= x + 1 && free; i++)
                    for (int k = z - 1; k <= z + 1 && free; k++)
                        if (cells.TryGetValue((i, k), out List<GroundSpot> near))
                            foreach (GroundSpot other in near)
                                if (Flickers(spot, other))
                                {
                                    free = false;
                                    break;
                                }
                if (!free)
                    continue;
                kept.Add(spot);
                if (!cells.TryGetValue((x, z), out List<GroundSpot> own))
                    cells[(x, z)] = own = new List<GroundSpot>();
                own.Add(spot);
            }
            return kept;
        }

        // Marks that look the same where they meet: grass is cut from one texture, earth from another. -1: blades and
        // leaves, they do not lie flat over anything for long.
        static int Family(GroundMark mark)
        {
            switch (mark)
            {
                case GroundMark.Tuft:
                case GroundMark.TuftDry:
                case GroundMark.Leaves: return -1;
                case GroundMark.GrassLight:
                case GroundMark.GrassDark: return 100;
                case GroundMark.Dirt:
                case GroundMark.Mud: return 101;
                default: return (int)mark;
            }
        }

        public static bool Flickers(GroundSpot a, GroundSpot b)
        {
            if (Family(a.Mark) == Family(b.Mark) || Family(a.Mark) < 0 || Family(b.Mark) < 0 || Mathf.Abs(a.Height - b.Height) >= LeastStep)
                return false;
            // as turned boxes, a little smaller than they are: the corners of a patch are cut off
            Vector2 way = b.Position - a.Position;
            foreach (float yaw in new[] { a.Yaw, a.Yaw + 90f, b.Yaw, b.Yaw + 90f })
            {
                float r = yaw * Mathf.Deg2Rad;
                var axis = new Vector2(Mathf.Sin(r), Mathf.Cos(r));
                if (Mathf.Abs(Vector2.Dot(way, axis)) > Half(a, axis) + Half(b, axis))
                    return false;
            }
            return true;
        }

        static float Half(GroundSpot s, Vector2 axis)
        {
            float r = s.Yaw * Mathf.Deg2Rad;
            var along = new Vector2(Mathf.Sin(r), Mathf.Cos(r));
            return 0.45f * (Mathf.Abs(Vector2.Dot(along, axis)) * s.Size.y + Mathf.Abs(Vector2.Dot(new Vector2(along.y, -along.x), axis)) * s.Size.x);
        }

        // No straight cut between grass and road: tongues of grass reach over the edges of ways, streets and paved places.
        static void Edges(Map map, System.Func<float, float, float> next, System.Action<GroundMark, Vector2, float, float, float, float> add)
        {
            foreach (SuburbsLayout.Road road in map.Roads)
            {
                if (road.HasRaisedSidewalk)
                    continue;
                bool street = road.Kind == RoadKind.Street;
                float frame = !street ? 0f : road.Edge == RoadEdge.Verge && road.Sidewalk > 0f ? road.Sidewalk : map.Frame;
                for (float d = 0.3f; d < road.Length - 0.3f; d += next(0.45f, 0.8f))
                {
                    road.Sample(d, out Vector2 point, out Vector2 direction);
                    var side = new Vector2(-direction.y, direction.x);
                    float yaw = Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
                    foreach (float s in new[] { -1f, 1f })
                    {
                        Vector2 at = point + side * (s * (road.HalfWidth + frame + next(-0.05f, 0.14f)));
                        if (Alone(map, road, at, 0.7f))
                            add(GroundMark.GrassDark, at, OnRoad, yaw + next(-14f, 14f), next(0.4f, 0.85f), next(0.7f, 1.4f));
                        // earth crumbles over the edge of the asphalt
                        if (street && frame > 0.5f && next(0f, 1f) < 0.6f)
                        {
                            at = point + side * (s * (road.HalfWidth + next(-0.02f, 0.1f)));
                            if (Alone(map, road, at, 0.3f))
                                add(GroundMark.Dirt, at, OnRoad - 0.0007f, yaw + next(-10f, 10f), next(0.3f, 0.6f), next(0.7f, 1.5f));
                        }
                    }
                }
            }

            foreach (SuburbsLayout.Patch patch in map.Patches)
            {
                Rect r = patch.Area;
                float around = 2f * (r.width + r.height);
                for (float d = 0f; d < around; d += next(0.45f, 0.85f))
                {
                    float t = d;
                    Vector2 at, outward;
                    if (t < r.width) { at = new Vector2(r.xMin + t, r.yMin); outward = Vector2.down; }
                    else if ((t -= r.width) < r.height) { at = new Vector2(r.xMax, r.yMin + t); outward = Vector2.right; }
                    else if ((t -= r.height) < r.width) { at = new Vector2(r.xMax - t, r.yMax); outward = Vector2.up; }
                    else { at = new Vector2(r.xMin, r.yMax - (t - r.width)); outward = Vector2.left; }
                    if (Grass(map, at + outward * 0.7f, 0.5f))
                        add(GroundMark.GrassDark, at + outward * next(-0.05f, 0.12f), OnPaving + 0.0005f, Mathf.Atan2(outward.y, -outward.x) * Mathf.Rad2Deg + next(-14f, 14f), next(0.4f, 0.8f), next(0.7f, 1.3f));
                }
            }
        }

        // Standing tufts in clumps over the whole meadow, dry ones among them.
        static void Tufts(Map map, System.Func<float, float, float> next, System.Action<GroundMark, Vector2, float, float, float, float> add)
        {
            if (map.Tufts <= 0f)
                return;
            float step = 1f / Mathf.Sqrt(map.Tufts);
            for (float x = -map.Half + 1f; x < map.Half - 1f; x += step)
            for (float z = -map.Half + 1f; z < map.Half - 1f; z += step)
            {
                var at = new Vector2(x + next(-0.5f, 0.5f) * step, z + next(-0.5f, 0.5f) * step);
                float thick = Mathf.PerlinNoise(at.x * 0.23f + 100f, at.y * 0.23f + 100f);
                if (next(0.28f, 0.72f) > thick || !Grass(map, at, 0.15f) || map.Covered(new Vector3(at.x, 0f, at.y), 0.2f))
                    continue;
                add(next(0f, 1f) < 0.16f ? GroundMark.TuftDry : GroundMark.Tuft, at, 0f, 0f, next(0.1f, 0.2f), next(0.12f, 0.2f) + thick * 0.1f);
            }
        }

        // open grass: no way, no street with its frame, no paved place and no field within by meters
        static bool Grass(Map map, Vector2 p, float by)
        {
            foreach (SuburbsLayout.Road road in map.Roads)
            {
                float frame = road.Kind != RoadKind.Street ? 0f : Mathf.Max(map.Frame, road.Sidewalk);
                if (road.DistanceTo(p) < road.HalfWidth + frame + by)
                    return false;
            }
            foreach (SuburbsLayout.Patch patch in map.Patches)
                if (patch.Kind != PatchKind.Garden && Grow(patch.Area, by).Contains(p))
                    return false;
            return true;
        }

        // the height of a mark on whatever layer lies at p
        static float HeightAt(Map map, Vector2 p)
        {
            foreach (SuburbsLayout.Patch patch in map.Patches)
                if (patch.Area.Contains(p) && (patch.Kind == PatchKind.Paving || patch.Kind == PatchKind.Asphalt))
                    return OnPaving;
            foreach (SuburbsLayout.Road road in map.Roads)
                if (road.DistanceTo(p) < road.HalfWidth)
                    return OnRoad;
            foreach (SuburbsLayout.Patch patch in map.Patches)
                if (patch.Area.Contains(p))
                    return 0.0115f;
            return OnLawn;
        }

        // no other road and no paving here (crossings stay clean)
        static bool Alone(Map map, SuburbsLayout.Road road, Vector2 p, float by)
        {
            foreach (SuburbsLayout.Road other in map.Roads)
                if (other != road && other.DistanceTo(p) < other.HalfWidth + by)
                    return false;
            foreach (SuburbsLayout.Patch patch in map.Patches)
                if ((patch.Kind == PatchKind.Paving || patch.Kind == PatchKind.Asphalt) && Grow(patch.Area, by).Contains(p))
                    return false;
            return true;
        }

        static bool InBlocker(SuburbsLayout.Blocker[] blockers, Vector3 p, float by)
        {
            foreach (SuburbsLayout.Blocker b in blockers)
                if (Grow(b.Area, by).Contains(new Vector2(p.x, p.z)))
                    return true;
            return false;
        }

        static Rect Grow(Rect r, float by) => new Rect(r.xMin - by, r.yMin - by, r.width + by * 2f, r.height + by * 2f);

        // The shape of a mark in world x/z, triangles facing up. Same spot, same shape.
        public static void Shape(GroundSpot spot, List<Vector3> vertices, List<int> triangles)
        {
            var random = new System.Random(spot.Seed);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            float angle = spot.Yaw * Mathf.Deg2Rad;
            var along = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            var across = new Vector2(along.y, -along.x);

            int Vertex(Vector2 local)
            {
                Vector2 p = spot.Position + across * local.x + along * local.y;
                vertices.Add(new Vector3(p.x, spot.Height, p.y));
                return vertices.Count - 1;
            }

            // corners clockwise seen from above
            void Quad(Vector2 center, float width, float length)
            {
                int a = Vertex(center + new Vector2(-width, -length) * 0.5f), b = Vertex(center + new Vector2(-width, length) * 0.5f);
                int c = Vertex(center + new Vector2(width, length) * 0.5f), d = Vertex(center + new Vector2(width, -length) * 0.5f);
                triangles.AddRange(new[] { a, b, c, a, c, d });
            }

            switch (spot.Mark)
            {
                case GroundMark.Rut:
                {
                    // a worn track with uneven edges, thin at both ends so the next one runs into it
                    const int steps = 8;
                    int left = -1, right = -1;
                    for (int i = 0; i <= steps; i++)
                    {
                        float t = i / (float)steps, half = spot.Size.x * 0.5f * Mathf.Min(1f, 0.15f + 2.6f * Mathf.Min(t, 1f - t));
                        int l = Vertex(new Vector2(-half * Next(0.7f, 1.2f), (t - 0.5f) * spot.Size.y));
                        int r = Vertex(new Vector2(half * Next(0.7f, 1.2f), (t - 0.5f) * spot.Size.y));
                        if (i > 0)
                            triangles.AddRange(new[] { left, l, r, left, r, right });
                        left = l;
                        right = r;
                    }
                    break;
                }
                case GroundMark.LaneMark:
                case GroundMark.Repair:
                    Quad(Vector2.zero, spot.Size.x, spot.Size.y);
                    break;
                case GroundMark.Tuft:
                case GroundMark.TuftDry:
                {
                    // a fan of blades, Size.x across and Size.y high, turned to the camera (it always looks to +x/+z) and
                    // leaning away from it, so one side of each blade is enough
                    var right = new Vector3(0.707f, 0f, -0.707f);
                    var away = new Vector3(0.707f, 0f, 0.707f);
                    var foot = new Vector3(spot.Position.x, spot.Height, spot.Position.y);
                    int blades = 4 + random.Next(3);
                    for (int i = 0; i < blades; i++)
                    {
                        float place = Next(-0.5f, 0.5f), width = Next(0.016f, 0.03f), tall = spot.Size.y * Next(0.65f, 1.1f);
                        Vector3 root = foot + right * (place * spot.Size.x) + away * Next(-0.06f, 0.06f);
                        int first = vertices.Count;
                        vertices.Add(root - right * width);
                        vertices.Add(root + Vector3.up * tall + right * ((place + Next(-0.25f, 0.25f)) * tall * 0.9f) + away * (tall * 0.3f));
                        vertices.Add(root + right * width);
                        triangles.AddRange(new[] { first, first + 1, first + 2 });
                    }
                    break;
                }
                case GroundMark.Leaves:
                    for (int i = 0; i < 16; i++)
                    {
                        float a = Next(0f, Mathf.PI * 2f), r = Mathf.Sqrt(Next(0f, 1f)) * spot.Size.x * 0.5f, size = Next(0.08f, 0.16f), turn = Next(0f, Mathf.PI * 2f);
                        var center = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                        var corners = new int[3];
                        for (int k = 0; k < 3; k++)
                        {
                            float t = turn - k * Mathf.PI * 2f / 3f;
                            corners[k] = Vertex(center + new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * size);
                        }
                        triangles.AddRange(corners);
                    }
                    break;
                case GroundMark.Crack:
                {
                    // a zigzag line, thin at both ends
                    const int steps = 5;
                    int left = -1, right = -1;
                    for (int i = 0; i <= steps; i++)
                    {
                        float t = i / (float)steps;
                        float half = spot.Size.x * 0.5f * (i == 0 || i == steps ? 0.25f : Next(0.7f, 1.4f));
                        var center = new Vector2(i == 0 || i == steps ? 0f : Next(-0.18f, 0.18f), (t - 0.5f) * spot.Size.y);
                        int l = Vertex(center + Vector2.left * half), r = Vertex(center + Vector2.right * half);
                        if (i > 0)
                            triangles.AddRange(new[] { left, l, r, left, r, right });
                        left = l;
                        right = r;
                    }
                    break;
                }
                default:
                {
                    // an uneven round patch
                    const int corners = 13;
                    int middle = Vertex(Vector2.zero);
                    for (int i = 0; i < corners; i++)
                    {
                        float t = -i * Mathf.PI * 2f / corners, r = Next(0.33f, 0.55f);
                        Vertex(new Vector2(Mathf.Cos(t) * spot.Size.x, Mathf.Sin(t) * spot.Size.y) * r);
                    }
                    for (int i = 0; i < corners; i++)
                        triangles.AddRange(new[] { middle, middle + 1 + i, middle + 1 + (i + 1) % corners });
                    break;
                }
            }
        }
    }
}
