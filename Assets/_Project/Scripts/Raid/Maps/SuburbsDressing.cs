using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    public readonly struct PropSpot
    {
        public readonly string Piece;
        public readonly Vector3 Position;
        public readonly float Yaw;

        public PropSpot(string piece, Vector3 position, float yaw)
        {
            Piece = piece;
            Position = position;
            Yaw = yaw;
        }
    }

    public readonly struct LifeSpot
    {
        public readonly string Kind;
        public readonly Vector3 Position;

        public LifeSpot(string kind, Vector3 position)
        {
            Kind = kind;
            Position = position;
        }
    }

    // Everything small that makes Tungelheim look lived in: fences and hedges around the gardens, garden things,
    // street lamps, parked and wrecked cars, benches, the playground, sheds in the allotments, fire barrels at the
    // squad posts, trees. Worked out from the layout and a seed, so the same seed always gives the same village.
    // Nothing lands on a road, in a house, in front of a door or next to a container, exit, squad post or the start.
    public static class SuburbsDressing
    {
        public const int Seed = 1312;
        const float Margin = 2f;
        const float CorridorLength = 8f;
        const float CorridorHalfWidth = 1.5f;
        const float KeepClear = 1.5f;

        static readonly string[] Cars = { "Car_Kombi", "Car_Small", "Car_Van", "Wreck_Kombi", "Wreck_Van" };
        static readonly string[] GardenThings = { "Tree_Leaf", "Bush", "Bush", "Clothesline", "Gnome", "Bicycle", "VegBed", "TrashBin" };
        static readonly string[] PlotFence = { "Fence_Wood", "Hedge", "Fence_Wood", "Fence_Wire" };

        sealed class Village
        {
            public readonly System.Random Random;
            public readonly List<PropSpot> Spots = new List<PropSpot>();
            readonly List<(Vector3 position, float radius)> taken = new List<(Vector3, float)>();

            public Village(int seed) => Random = new System.Random(seed);

            public float Range(float a, float b) => a + (float)Random.NextDouble() * (b - a);
            public T Pick<T>(T[] options) => options[Random.Next(options.Length)];

            // Places the piece if the spot is free, keeping `radius` around it for later pieces (0 = do not reserve).
            public bool TryAdd(string piece, Vector3 p, float yaw, float radius, float gap = 0.3f)
            {
                if (!IsFree(p, radius))
                    return false;
                foreach (var (q, r) in taken)
                    if ((Flat(p) - Flat(q)).sqrMagnitude < (radius + r + gap) * (radius + r + gap))
                        return false;

                Spots.Add(new PropSpot(piece, p, yaw));
                if (radius > 0f)
                    taken.Add((p, radius));
                return true;
            }
        }

        public static List<PropSpot> Generate(int seed = Seed)
        {
            var village = new Village(seed);
            FenceLine(village);
            Fences(village);
            Mailboxes(village);
            Lamps(village);
            Square(village);
            Parking(village);
            StreetCars(village);
            Park(village);
            Allotments(village);
            Barrels(village);
            Roadblocks(village);
            Gardens(village);
            Trees(village);
            return village.Spots;
        }

        // ----- the rules -----

        // True if a piece of the given radius can stand here.
        public static bool IsFree(Vector3 p, float radius)
        {
            float limit = SuburbsLayout.Half - Margin - radius;
            if (Mathf.Abs(p.x) > limit || Mathf.Abs(p.z) > limit)
                return false;

            var flat = new Vector2(p.x, p.z);
            foreach (SuburbsLayout.Road road in SuburbsLayout.Roads)
                if (road.DistanceTo(flat) < road.Width * 0.5f + radius)
                    return false;

            foreach (SuburbsLayout.Building b in SuburbsLayout.Buildings)
            {
                if (Grow(b.Footprint, radius).Contains(flat))
                    return false;
                if (b.Enterable && InCorridor(b.DoorPoint, b.Front, p, radius))
                    return false;
            }

            foreach (SuburbsLayout.Plot plot in SuburbsLayout.Plots)
                if (plot.InsideHouse(p, radius) || InCorridor(plot.Door, plot.Front, p, radius))
                    return false;

            foreach (SuburbsLayout.Blocker b in SuburbsLayout.Blockers)
                if (Grow(b.Area, radius).Contains(flat))
                    return false;

            float clear = KeepClear + radius;
            if (Near(p, SuburbsLayout.PlayerStart, clear))
                return false;
            foreach (var e in SuburbsLayout.Extractions)
                if (Near(p, e.Position, clear))
                    return false;
            foreach (var s in SuburbsLayout.Squads)
            {
                if (Near(p, s.Position, clear))
                    return false;
                // nothing on a patrol's round, it would walk into it forever
                foreach (Vector3 w in s.Waypoints)
                    if (Near(p, w, clear + 1f))
                        return false;
            }
            foreach (var c in SuburbsLayout.Containers)
                if (Near(p, new Vector3(c.X, 0f, c.Z), clear))
                    return false;

            return true;
        }

        static bool InCorridor(Vector3 door, Vector3 front, Vector3 p, float radius)
        {
            Vector3 d = Flat(p) - Flat(door);
            float along = Vector3.Dot(d, front);
            float side = Vector3.Cross(front, d).y;
            return along > -0.5f - radius && along < CorridorLength + radius && Mathf.Abs(side) < CorridorHalfWidth + radius;
        }

        static bool Near(Vector3 a, Vector3 b, float distance) => (Flat(a) - Flat(b)).sqrMagnitude < distance * distance;
        static Rect Grow(Rect r, float by) => new Rect(r.xMin - by, r.yMin - by, r.width + by * 2f, r.height + by * 2f);
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
        static float YawOf(Vector2 direction) => Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;

        static bool InAnyPatch(Vector3 p, float by)
        {
            foreach (SuburbsLayout.Patch patch in SuburbsLayout.Patches)
                if (Grow(patch.Area, by).Contains(new Vector2(p.x, p.z)))
                    return true;
            return false;
        }

        // ----- the parts -----

        // the wire fence in front of Sunset Heights: the blocker keeps people out, these pieces show it
        static void FenceLine(Village v)
        {
            foreach (SuburbsLayout.Blocker b in SuburbsLayout.Blockers)
            {
                if (!b.Id.StartsWith("fence"))
                    continue;
                for (float x = b.Area.xMin + 1f; x <= b.Area.xMax - 1f + 0.01f; x += 2f)
                    v.Spots.Add(new PropSpot("Fence_Wire", new Vector3(x, 0f, b.Area.center.y), 0f));
            }
        }

        // 2 m pieces along every plot edge, a little inside; the door corridor leaves the gate open
        static void Fences(Village v)
        {
            foreach (SuburbsLayout.Plot plot in SuburbsLayout.Plots)
            {
                string piece = PlotFence[plot.Palette % PlotFence.Length];
                Rect r = plot.Area;
                float inset = 0.3f;
                int count = Mathf.RoundToInt(r.width / 2f);
                for (int i = 0; i < count; i++)
                {
                    float along = r.xMin + 1f + i * 2f;
                    v.TryAdd(piece, new Vector3(along, 0f, r.yMin + inset), 0f, 0f);
                    v.TryAdd(piece, new Vector3(along, 0f, r.yMax - inset), 0f, 0f);
                    float up = r.yMin + 1f + i * 2f;
                    v.TryAdd(piece, new Vector3(r.xMin + inset, 0f, up), 90f, 0f);
                    v.TryAdd(piece, new Vector3(r.xMax - inset, 0f, up), 90f, 0f);
                }
            }
        }

        // one mailbox beside the garden gate, where the door corridor leaves the plot
        static void Mailboxes(Village v)
        {
            foreach (SuburbsLayout.Plot plot in SuburbsLayout.Plots)
            {
                Vector3 gate = plot.Door;
                for (float t = 0f; t < 12f; t += 0.25f)
                {
                    gate = plot.Door + plot.Front * t;
                    if (!plot.Area.Contains(new Vector2(gate.x, gate.z)))
                        break;
                }

                Vector3 right = Vector3.Cross(Vector3.up, plot.Front);
                v.TryAdd("Mailbox", gate - plot.Front * 0.8f + right * 2.2f, plot.Yaw, 0.3f);
            }
        }

        // a lamp every 16 m along the streets, sides taking turns
        static void Lamps(Village v)
        {
            foreach (SuburbsLayout.Road road in SuburbsLayout.Roads)
            {
                if (road.Kind != RoadKind.Street)
                    continue;
                int n = 0;
                for (float d = 6f; d < road.Length; d += 16f, n++)
                {
                    road.Sample(d, out Vector2 point, out Vector2 direction);
                    float side = n % 2 == 0 ? 1f : -1f;
                    Vector2 at = point + new Vector2(-direction.y, direction.x) * side * (road.Width * 0.5f + 0.9f);
                    v.TryAdd("Lamp", new Vector3(at.x, 0f, at.y), YawOf(direction), 0.3f);
                }
            }
        }

        static void Square(Village v)
        {
            foreach (var (x, z) in new[] { (-9f, -17f), (9f, -17f), (-9f, -3f), (9f, -3f) })
            {
                var p = new Vector3(x, 0f, z);
                v.TryAdd("Bench", p, YawOf(new Vector2(-x, -10f - z)), 1f);
            }

            v.TryAdd("TrashBin", new Vector3(-10.5f, 0f, -10f), 0f, 0.4f);
            v.TryAdd("TrashBin", new Vector3(10.5f, 0f, -10f), 0f, 0.4f);
        }

        static void Parking(Village v)
        {
            foreach (float z in new[] { 14.6f, 21.4f })
                for (float x = 15f; x <= 39f; x += 2.6f)
                    if (v.Random.NextDouble() < 0.55)
                        v.TryAdd(v.Pick(Cars), new Vector3(x, 0f, z), v.Random.Next(2) * 180f, 1f, 0.1f);
        }

        // cars left at the side of the streets, some of them burnt out
        static void StreetCars(Village v)
        {
            var streets = System.Array.FindAll(SuburbsLayout.Roads, r => r.Kind == RoadKind.Street);
            int placed = 0;
            for (int attempt = 0; attempt < 120 && placed < 16; attempt++)
            {
                SuburbsLayout.Road road = v.Pick(streets);
                road.Sample(v.Range(4f, road.Length - 4f), out Vector2 point, out Vector2 direction);
                float side = v.Random.Next(2) == 0 ? 1f : -1f;
                Vector2 at = point + new Vector2(-direction.y, direction.x) * side * (road.Width * 0.5f + 1.3f);
                float yaw = YawOf(direction) + (v.Random.Next(2) * 180f) + v.Range(-12f, 12f);
                if (v.TryAdd(v.Pick(Cars), new Vector3(at.x, 0f, at.y), yaw, 1f, 1.5f))
                    placed++;
            }
        }

        static void Park(Village v)
        {
            v.TryAdd("Swing", new Vector3(-32f, 0f, 34f), 20f, 1.8f);
            v.TryAdd("Slide", new Vector3(-26f, 0f, 30f), -30f, 1.8f);
            SuburbsLayout.Road path = System.Array.Find(SuburbsLayout.Roads, r => r.Id == "park");
            for (float d = 5f; d < path.Length; d += 9f)
            {
                path.Sample(d, out Vector2 point, out Vector2 direction);
                Vector2 normal = new Vector2(-direction.y, direction.x);
                Vector2 at = point + normal * (path.Width * 0.5f + 1.2f);
                v.TryAdd("Bench", new Vector3(at.x, 0f, at.y), YawOf(-normal), 1f);
            }
        }

        // a shed and beds in each little garden of the allotments
        static void Allotments(Village v)
        {
            SuburbsLayout.Patch patch = System.Array.Find(SuburbsLayout.Patches, p => p.Id == "allotments");
            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 3; j++)
                {
                    float cx = patch.Area.xMin + 5f + i * 10f, cz = patch.Area.yMin + 5f + j * 10f;
                    v.TryAdd("Shed", new Vector3(cx - 2.5f, 0f, cz + 2.5f), v.Random.Next(4) * 90f, 1.6f);
                    v.TryAdd("VegBed", new Vector3(cx + 1.5f, 0f, cz - 0.5f), 0f, 1f);
                    v.TryAdd("VegBed", new Vector3(cx + 1.5f, 0f, cz - 3f), 0f, 1f);
                    if ((i + j) % 3 == 0)
                        v.TryAdd("Clothesline", new Vector3(cx - 1f, 0f, cz - 3.5f), 90f, 1f);
                    for (int k = 0; k < 5; k++)
                    {
                        float along = cx - 4f + k * 2f;
                        v.TryAdd("Fence_Wire", new Vector3(along, 0f, cz - 4.8f), 0f, 0f);
                    }
                }
            }
        }

        // the squads keep a fire going
        static void Barrels(Village v)
        {
            foreach (SuburbsLayout.Squad squad in SuburbsLayout.Squads)
                foreach (Vector3 offset in new[] { new Vector3(2.5f, 0f, 2.5f), new Vector3(-2.5f, 0f, 2.5f), new Vector3(2.5f, 0f, -2.5f), new Vector3(-2.5f, 0f, -2.5f) })
                    if (v.TryAdd("FireBarrel", squad.Position + offset, 0f, 0.5f))
                        break;
        }

        // barricades along the way to the boss and at the way in
        static void Roadblocks(Village v)
        {
            foreach (string id in new[] { "heights", "main" })
            {
                SuburbsLayout.Road road = System.Array.Find(SuburbsLayout.Roads, r => r.Id == id);
                int placed = 0;
                for (int attempt = 0; attempt < 40 && placed < (id == "heights" ? 5 : 2); attempt++)
                {
                    road.Sample(v.Range(2f, id == "main" ? 30f : road.Length - 2f), out Vector2 point, out Vector2 direction);
                    float side = v.Random.Next(2) == 0 ? 1f : -1f;
                    Vector2 at = point + new Vector2(-direction.y, direction.x) * side * (road.Width * 0.5f + 1.1f);
                    if (v.TryAdd("Roadblock", new Vector3(at.x, 0f, at.y), YawOf(direction) + v.Range(-15f, 15f), 1f, 0.5f))
                        placed++;
                }
            }
        }

        static void Gardens(Village v)
        {
            foreach (SuburbsLayout.Plot plot in SuburbsLayout.Plots)
            {
                int placed = 0;
                for (int attempt = 0; attempt < 30 && placed < 4; attempt++)
                {
                    string piece = v.Pick(GardenThings);
                    float radius = Mathf.Min(SuburbsKit.Props[piece].Radius, 1.6f);
                    var p = new Vector3(v.Range(plot.Area.xMin + 1f, plot.Area.xMax - 1f), 0f, v.Range(plot.Area.yMin + 1f, plot.Area.yMax - 1f));
                    if (v.TryAdd(piece, p, v.Range(0f, 360f), radius))
                        placed++;
                }
            }
        }

        // trees and bushes on the free ground between everything, pines towards the edges
        static void Trees(Village v)
        {
            int trees = 0, bushes = 0;
            for (int attempt = 0; attempt < 2500 && (trees < 150 || bushes < 50); attempt++)
            {
                var p = new Vector3(v.Range(-SuburbsLayout.Half, SuburbsLayout.Half), 0f, v.Range(-SuburbsLayout.Half, SuburbsLayout.Half));
                if (InAnyPatch(p, 1f))
                    continue;
                bool tree = trees < 150 && (bushes >= 50 || v.Random.NextDouble() < 0.7);
                if (tree)
                {
                    bool edge = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) > 62f;
                    string piece = edge || v.Random.NextDouble() < 0.25 ? "Tree_Pine" : "Tree_Leaf";
                    if (v.TryAdd(piece, p, v.Range(0f, 360f), 1.4f, 1.2f))
                        trees++;
                }
                else if (v.TryAdd("Bush", p, v.Range(0f, 360f), 0.7f, 0.4f))
                {
                    bushes++;
                }
            }
        }

        // ----- animals and moving things -----

        public static List<LifeSpot> Life(int seed = Seed)
        {
            var random = new System.Random(seed + 1);
            float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var spots = new List<LifeSpot>();

            void TryIn(string kind, Rect area, int tries)
            {
                for (int i = 0; i < tries; i++)
                {
                    var p = new Vector3(Range(area.xMin + 1f, area.xMax - 1f), 0f, Range(area.yMin + 1f, area.yMax - 1f));
                    if (IsFree(p, 0.4f))
                    {
                        spots.Add(new LifeSpot(kind, p));
                        return;
                    }
                }
            }

            foreach (SuburbsLayout.Plot plot in SuburbsLayout.Plots)
                if (random.NextDouble() < 0.45)
                    TryIn("Cat", plot.Area, 20);

            foreach (string id in new[] { "main", "allee", "market", "heights" })
            {
                SuburbsLayout.Road road = System.Array.Find(SuburbsLayout.Roads, r => r.Id == id);
                road.Sample(Range(5f, road.Length - 5f), out Vector2 point, out _);
                spots.Add(new LifeSpot("Dog", new Vector3(point.x, 0f, point.y)));
            }

            foreach (var area in new[] { new Rect(-48f, -80f, 30f, 9f), new Rect(-70f, 10f, 40f, 30f), new Rect(-40f, 62f, 60f, 12f), new Rect(46f, -76f, 30f, 30f), new Rect(-60f, -35f, 20f, 20f), new Rect(40f, 40f, 30f, 12f) })
                TryIn("Crow", area, 30);

            foreach (SuburbsLayout.Road road in SuburbsLayout.Roads)
                if (road.Kind == RoadKind.Street)
                {
                    road.Sample(road.Length * 0.5f, out Vector2 point, out _);
                    spots.Add(new LifeSpot("Leaves", new Vector3(point.x, 0f, point.y)));
                }

            spots.Add(new LifeSpot("Leaves", new Vector3(0f, 0f, -5f)));
            return spots;
        }
    }
}
