using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The wood of Blackpine Forest, grown from a seed: pines, birches at the water and around the market, dead ones near the
    // den, young firs at the edges, and below them bushes, stumps, rocks, reeds and drifts; lanterns along the ways, snow
    // banks where the plough went, fences (ForestLayout.Walls). Nothing on a way, the sled run, the ice, a trap, a crate, an exit,
    // a start or in the clearing of the Poacher. The camera looks to +x/+z: a tall tree hides what lies behind it there, so
    // none stands before a door, a crate or an exit, and only few before a way. No crown and no drift reaches into anything else
    // (Body). Same seed, same forest.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ForestDressing
    {
        public const int Seed = 1807;
        const int TreeTries = 26000, UnderTries = 16000;
        // how far a thing of one meter hides the ground behind it (camera pitch 50 degrees)
        public const float Hides = 0.84f;
        // so many of the trees that would hide a bit of a way stay all the same
        const float HidesWay = 0.35f;
        // the fight with the Poacher: nothing but what the layout puts there
        const float ArenaClear = ForestPlan.ArenaRadius + 0.5f;

        static List<PropSpot> cache;

        // a fresh list of the same spots
        public static List<PropSpot> Generate()
        {
            cache ??= Make();
            return new List<PropSpot>(cache);
        }

        // Trees are not all of one size. The young firs differ most.
        public static float Scale(PropSpot s)
        {
            if (!ForestKit.IsTree(s.Piece))
                return 1f;
            float roll = Hash(Mathf.RoundToInt(s.Position.x * 100f), Mathf.RoundToInt(s.Position.z * 100f));
            return s.Piece == "Forest_Pine_D" ? Mathf.Lerp(0.5f, 1.05f, roll) : Mathf.Lerp(0.86f, 1.12f, roll);
        }

        static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + Seed);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        // smooth 0..1, features about size meters wide
        public static float Noise(Vector2 p, float size)
        {
            p = p / size + new Vector2(200f, 200f);
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y);
            float u = p.x - x, v = p.y - y;
            u = u * u * (3f - 2f * u);
            v = v * v * (3f - 2f * v);
            return Mathf.Lerp(Mathf.Lerp(Hash(x, y), Hash(x + 1, y), u), Mathf.Lerp(Hash(x, y + 1), Hash(x + 1, y + 1), u), v);
        }

        static List<PropSpot> Make()
        {
            var random = new System.Random(Seed);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var spots = new List<PropSpot>();

            foreach (ValeriaLayout.WallLine wall in ForestLayout.Walls)
                Line(spots, wall.Piece, wall.From, wall.To);
            foreach (var (id, side, step) in new[]
                     {
                         ("forest_road", 1f, 23f), ("market_lane", -1f, 9f), ("ranger_path", 1f, 15f), ("ridge_road", -1f, 21f), ("mill_road", 1f, 8f), ("hunters_path", -1f, 17f),
                         ("upper_path", -1f, 17f), ("west_shore", 1f, 27f), ("south_shore", 1f, 24f), ("lake_path", 1f, 14f), ("shore_north", -1f, 19f), ("camp_east", 1f, 15f), ("den_path", 1f, 24f), ("circle_path", 1f, 15f),
                         ("mill_trail", 1f, 18f), ("mill_bypass", -1f, 24f),
                     })
                Along(spots, id, side, step);

            // the wood itself: one tree after the other where there is still room
            var cells = new Dictionary<(int, int), List<PropSpot>>();
            foreach (PropSpot s in spots)
                Remember(cells, s);
            for (int i = 0; i < TreeTries; i++)
            {
                var p = new Vector2(Next(-87f, 87f), Next(-87f, 87f));
                // here and there a glade
                float glade = Noise(p, 11f);
                bool deep = InDeepWood(p);
                if (glade < (deep ? 0.14f : 0.24f))
                    continue;
                string piece = Kind(p, Next(0f, 1f), deep);
                var spot = new PropSpot(piece, ForestLayout.On(p), Next(0f, 360f));
                if (!Stands(p, 0.35f, 1f))
                    continue;
                float height = ForestKit.Info(piece).Size.y * Scale(spot);
                bool way = false;
                if (HidesSomething(p, height, ForestKit.Info(piece).Radius, out way) || way && Next(0f, 1f) > HidesWay)
                {
                    // a young one is low enough, perhaps
                    spot = new PropSpot("Forest_Pine_D", spot.Position, spot.Yaw);
                    height = ForestKit.Info(spot.Piece).Size.y * Scale(spot);
                    if (piece == spot.Piece || HidesSomething(p, height, ForestKit.Info(spot.Piece).Radius * Scale(spot), out way) || way)
                        continue;
                }
                if (Crowded(cells, spot, deep ? 0.86f : 1f) || Overhangs(spot) || Collides(cells, spot))
                    continue;
                spots.Add(spot);
                Remember(cells, spot);
            }

            // below: bushes, stumps and stones, thick in the glades and along the edges of the wood
            for (int i = 0; i < UnderTries; i++)
            {
                var p = new Vector2(Next(-87f, 87f), Next(-87f, 87f));
                float open = 1f - Noise(p, 11f), roll = Next(0f, 1f);
                if (Next(0f, 1f) > 0.2f + open * 0.8f)
                    continue;
                string piece = roll < 0.34f ? "Forest_Bush_A" : roll < 0.62f ? "Forest_Bush_B" : roll < 0.72f ? "Forest_Stump_A" : roll < 0.8f ? "Forest_Stump_B" : roll < 0.89f ? "Forest_Rock_A" : roll < 0.94f ? "Forest_Rock_B" :
                    roll < 0.97f ? "Forest_Drift_A" : "Forest_Drift_B";
                float yaw = Next(0f, 360f);
                var spot = new PropSpot(piece, ForestLayout.On(p), IsDrift(piece) ? LeeYaw + (yaw - 180f) * 0.2f : yaw);
                SuburbsKit.Piece info = ForestKit.Info(piece);
                if (!Stands(p, info.Radius, info.Solid ? 0.8f : 0.3f) || HidesSomething(p, info.Size.y, info.Radius, out _) || Crowded(cells, spot, 1f) || Overhangs(spot) || Collides(cells, spot))
                    continue;
                spots.Add(spot);
                Remember(cells, spot);
            }

            // reeds in the frozen shore, not where people step onto the ice
            for (float a = 0f; a < 360f; a += Next(1.2f, 5f))
            {
                float share = Next(1f, 1.06f);
                var p = ForestPlan.LakeCenter + new Vector2(Mathf.Sin(a * Mathf.Deg2Rad) * ForestPlan.LakeRadius.x, Mathf.Cos(a * Mathf.Deg2Rad) * ForestPlan.LakeRadius.y) * share;
                var spot = new PropSpot("Forest_Reeds", ForestLayout.On(p), Next(0f, 360f));
                if (Noise(p, 7f) < 0.42f || !Stands(p, 0.5f, 0.2f, true) || Crowded(cells, spot, 0.8f) || Collides(cells, spot))
                    continue;
                spots.Add(spot);
                Remember(cells, spot);
            }

            // the plough went once: banks of snow along the roads
            foreach (SuburbsLayout.Road road in ForestLayout.Roads)
            {
                if (road.Kind != RoadKind.Street)
                    continue;
                for (float d = 2f; d < road.Length - 2f; d += Next(1.8f, 3.4f))
                {
                    road.Sample(d, out Vector2 at, out Vector2 way);
                    float side = random.Next(2) * 2 - 1;
                    string piece = Next(0f, 1f) < 0.5f ? "Forest_Drift_C" : Next(0f, 1f) < 0.5f ? "Forest_Drift_B" : "Forest_Drift_A";
                    Vector3 size = ForestKit.Info(piece).Size;
                    at += new Vector2(-way.y, way.x) * side * (road.HalfWidth + size.z * 0.5f + Next(0.4f, 0.9f));
                    // its long side along the road, its steep one out of the wind
                    float yaw = Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg + 90f + Next(-8f, 8f);
                    if (Mathf.Abs(Mathf.DeltaAngle(yaw, LeeYaw)) > 90f)
                        yaw += 180f;
                    var spot = new PropSpot(piece, ForestLayout.On(at), yaw);
                    if (Fits(at, size.z * 0.5f) && !Crowded(cells, spot, 0.7f) && !Overhangs(spot) && !Collides(cells, spot))
                    {
                        spots.Add(spot);
                        Remember(cells, spot);
                    }
                }
            }

            // the wind blew the snow against the walls it meets, those towards the camera
            foreach (ForestLayout.Structure s in ForestLayout.Structures)
                for (int i = 0; i < 26; i++)
                {
                    bool front = random.Next(2) == 0;
                    string piece = Next(0f, 1f) < 0.5f ? "Forest_Drift_A" : "Forest_Drift_B";
                    float deep = ForestKit.Info(piece).Size.z * 0.5f, off = deep + Middle(piece) + 0.05f, along = Next(-0.5f, 0.5f);
                    Vector2 local = front ? new Vector2(along * s.Size.x, -s.Size.y * 0.5f - off) : new Vector2(-s.Size.x * 0.5f - off, along * s.Size.y);
                    Vector2 p = ForestLayout.Flat(s.Center) + ForestLayout.Turn(local, s.Yaw);
                    var spot = new PropSpot(piece, ForestLayout.On(p), s.Yaw + (front ? 0f : 90f));
                    if (Fits(p, deep) && !Crowded(cells, spot, 0.9f) && !Overhangs(spot) && !Collides(cells, spot))
                    {
                        spots.Add(spot);
                        Remember(cells, spot);
                    }
                }
            return spots;
        }

        static bool InDeepWood(Vector2 p) => p.y > 38f && p.x < 34f && p.x > -56f;

        static string Kind(Vector2 p, float roll, bool deep)
        {
            float lake = ForestPlan.LakeShare(p.x, p.y);
            if (lake < 1.45f && Noise(p + new Vector2(50f, 0f), 9f) > 0.55f)
                return roll < 0.5f ? "Forest_Birch_A" : "Forest_Birch_B";
            if ((p - ForestLayout.WolfHome).magnitude < 24f && roll < 0.3f)
                return "Forest_Pine_Dead";
            if (deep)
                return roll < 0.44f ? "Forest_Pine_C" : roll < 0.78f ? "Forest_Pine_B" : roll < 0.94f ? "Forest_Pine_A" : roll < 0.96f ? "Forest_Pine_Dead" : "Forest_Pine_D";
            // groves of birches among the pines
            if (Noise(p + new Vector2(0f, 90f), 14f) > 0.8f && roll < 0.7f)
                return roll < 0.35f ? "Forest_Birch_A" : "Forest_Birch_B";
            return roll < 0.32f ? "Forest_Pine_B" : roll < 0.62f ? "Forest_Pine_A" : roll < 0.8f ? "Forest_Pine_C" : roll < 0.82f ? "Forest_Pine_Dead" : "Forest_Pine_D";
        }

        // Would something of this height at p hide what one has to see: a door, a crate, an exit, a start, the fight? way: a bit of
        // a way.
        public static bool HidesSomething(Vector2 p, float height, float radius, out bool way)
        {
            way = false;
            float reach = height * Hides;
            var behind = new Vector2(0.7071f, 0.7071f);
            for (float t = 0.6f; t < reach; t += 0.7f)
            {
                Vector2 q = p + behind * t;
                // it gets thinner towards the top
                float half = Mathf.Max(0.3f, radius * (1f - t / reach));
                way |= ForestLayout.ToWay(q) < half - 1f;
                if ((q - ForestLayout.Flat(ForestPlan.BossHome)).magnitude < ForestPlan.ArenaRadius - 1f + half)
                    return true;
                foreach (ForestLayout.ContainerSpot c in ForestLayout.Containers)
                    if ((c.At - q).sqrMagnitude < (half + 0.7f) * (half + 0.7f))
                        return true;
                foreach (ForestLayout.Trap trap in ForestLayout.Traps)
                    if ((trap.At - q).sqrMagnitude < (half + 0.6f) * (half + 0.6f))
                        return true;
                foreach (ForestLayout.Structure s in ForestLayout.Structures)
                    for (int i = 0; i < s.Doors.Length; i++)
                        if ((ForestLayout.Flat(s.Door(i) + s.Front(i)) - q).magnitude < half + 1.6f)
                            return true;
                foreach (ValeriaLayout.Exit e in ForestLayout.Exits)
                    if ((ForestLayout.Flat(e.Position) - q).magnitude < half + 2f)
                        return true;
                foreach (Vector2 start in ForestLayout.PlayerStarts)
                    if ((start - q).magnitude < half + 1f)
                        return true;
                foreach (HarvestLayout.Place place in ForestLayout.QuestPlaces)
                    if ((place.At - q).magnitude < half + 1f)
                        return true;
            }
            return false;
        }

        // Room to stand for something small or placed by hand: never in the way of anything.
        public static bool Fits(Vector2 p, float radius) => Stands(p, radius, 0f);

        // generous: 0 only keeps out of things, 1 leaves room to walk and fight around them
        static bool Stands(Vector2 p, float radius, float generous, bool onShore = false)
        {
            if (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) > ForestLayout.Half - 0.4f - radius * 0.7f)
                return false;
            if (ForestLayout.ToWay(p) < radius + generous * 0.7f || ForestLayout.SledLine.DistanceTo(p) < ForestLayout.SledLine.HalfWidth + radius + 0.4f + generous * 0.6f)
                return false;
            if (!onShore && ForestPlan.LakeShare(p.x, p.y) < 1.04f + radius * 0.04f)
                return false;
            if (ForestLayout.Brook.DistanceTo(p) < ForestLayout.Brook.HalfWidth + radius + 0.1f && !onShore)
                return false;
            if ((p - ForestLayout.Flat(ForestPlan.BossHome)).magnitude < ArenaClear + radius)
                return false;
            if (generous > 0f)
            {
                foreach (ForestLayout.Clearing c in ForestLayout.Clearings)
                    if (c.Distance(p) < radius)
                        return false;
                foreach (ForestLayout.View v in ForestLayout.Views)
                    if (generous >= 1f && v.Distance(p) < v.Width * 0.5f + radius)
                        return false;
            }
            if (Grow(ForestLayout.GondolaWay, radius + 0.4f).Contains(p))
                return false;
            Vector3 at = ForestLayout.On(p);
            foreach (ForestLayout.Structure s in ForestLayout.Structures)
            {
                if (s.Inside(at, radius * 0.8f + generous * 1.5f))
                    return false;
                for (int i = 0; i < s.Doors.Length; i++)
                    if ((ForestLayout.Flat(s.Door(i)) - p).magnitude < radius + s.Doors[i].Width * 0.5f + 1.5f)
                        return false;
            }
            foreach (ForestLayout.ContainerSpot c in ForestLayout.Containers)
                if ((c.At - p).magnitude < radius + 1.2f + generous * 0.6f)
                    return false;
            foreach (ForestLayout.Trap trap in ForestLayout.Traps)
                if ((trap.At - p).magnitude < radius + trap.Radius + 0.6f + generous * 0.4f)
                    return false;
            foreach (ValeriaLayout.Exit e in ForestLayout.Exits)
                if ((ForestLayout.Flat(e.Position) - p).magnitude < radius + 2.6f + generous * 1.6f)
                    return false;
            foreach (HarvestLayout.Place place in ForestLayout.QuestPlaces)
                if ((place.At - p).magnitude < radius + 1.5f + generous)
                    return false;
            foreach (ForestLayout.Squad s in ForestLayout.Squads)
            {
                if ((ForestLayout.Flat(s.Position) - p).magnitude < radius + 1.5f + generous)
                    return false;
                foreach (Vector3 w in s.Waypoints)
                    if ((ForestLayout.Flat(w) - p).magnitude < radius + 1f)
                        return false;
            }
            foreach (ValeriaLayout.Prop prop in ForestLayout.Props)
                if (Hits(prop, p, radius + 0.3f + generous * 0.7f))
                    return false;
            foreach (Vector2 start in ForestLayout.PlayerStarts)
                if ((start - p).magnitude < radius + 2.4f + generous)
                    return false;
            foreach (Vector2 spot in ForestLayout.ReinforcementSpots)
                if ((spot - p).magnitude < radius + 1.5f)
                    return false;
            foreach (Vector2 stag in ForestLayout.StagPlaces)
                if ((stag - p).magnitude < radius + 3f)
                    return false;
            // what runs in a pack needs a lane
            foreach (Vector2[] path in ForestLayout.WolfPaths)
                for (int i = 0; i < path.Length; i++)
                    if (ToLine(p, path[i], path[(i + 1) % path.Length]) < radius + 0.8f)
                        return false;
            for (int i = 1; i < ForestLayout.WolfMoonWay.Length; i++)
                if (ToLine(p, ForestLayout.WolfMoonWay[i - 1], ForestLayout.WolfMoonWay[i]) < radius + 0.8f)
                    return false;
            return true;
        }

        public static float ToLine(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 way = b - a;
            return Vector2.Distance(p, a + way * Mathf.Clamp01(Vector2.Dot(p - a, way) / way.sqrMagnitude));
        }

        static bool Hits(ValeriaLayout.Prop prop, Vector2 p, float gap)
        {
            Vector2 local = ForestLayout.Turn(new Vector2(p.x - prop.X, p.y - prop.Z), -prop.Yaw);
            Rect[] boxes = ForestKit.Footprint(prop.Piece);
            foreach (Rect r in boxes)
                if (Grow(r, gap).Contains(local))
                    return true;
            // a fire is walked over, but nothing grows in it
            return boxes.Length == 0 && local.magnitude < ForestKit.Info(prop.Piece).Radius + gap;
        }

        static Rect Grow(Rect r, float by) => new Rect(r.xMin - by, r.yMin - by, r.width + by * 2f, r.height + by * 2f);

        // ----- distance between the small things -----

        const float CellSize = 4f;

        // how much room a piece takes for itself, half the way to its neighbour
        static float RoomFor(string piece)
        {
            switch (piece)
            {
                case "Forest_Pine_A":
                case "Forest_Birch_A":
                case "Forest_Birch_B": return 1.5f;
                case "Forest_Pine_B": return 1.75f;
                case "Forest_Pine_C": return 2f;
                case "Forest_Pine_D":
                case "Forest_Pine_Dead": return 1.2f;
                case "Forest_Fence": return 1f;
                case "Forest_Lantern": return 0.7f;
                default: return ForestKit.Info(piece).Radius * 0.9f;
            }
        }

        static (int, int) CellOf(Vector3 p) => (Mathf.FloorToInt(p.x / CellSize), Mathf.FloorToInt(p.z / CellSize));

        static void Remember(Dictionary<(int, int), List<PropSpot>> cells, PropSpot s)
        {
            if (!cells.TryGetValue(CellOf(s.Position), out List<PropSpot> list))
                cells[CellOf(s.Position)] = list = new List<PropSpot>();
            list.Add(s);
        }

        static bool Crowded(Dictionary<(int, int), List<PropSpot>> cells, PropSpot s, float thin)
        {
            var (cx, cz) = CellOf(s.Position);
            float room = RoomFor(s.Piece);
            for (int x = cx - 1; x <= cx + 1; x++)
                for (int z = cz - 1; z <= cz + 1; z++)
                    if (cells.TryGetValue((x, z), out List<PropSpot> list))
                        foreach (PropSpot other in list)
                            if (Vector3.Distance(other.Position, s.Position) < (room + RoomFor(other.Piece)) * thin)
                                return true;
            return false;
        }

        // ----- what reaches into what -----

        // All of a piece, not only what one bumps into: the crown of a tree as a cone, everything else as a box.
        public readonly struct Body
        {
            public readonly string Name;
            public readonly float Low, High;
            readonly Vector2 at, half;
            readonly float yaw, crown;

            public float Reach => crown > 0f ? crown : half.magnitude;

            public Body(string name, Vector2 at, Vector2 size, float yaw, float low, float high)
            {
                Name = name;
                this.at = at;
                half = size * 0.5f;
                this.yaw = yaw;
                Low = low;
                High = high;
                crown = 0f;
            }

            public Body(PropSpot s)
            {
                Vector3 size = ForestKit.Info(s.Piece).Size;
                float scale = Scale(s);
                Name = $"{s.Piece} at {s.Position.x:0.#},{s.Position.z:0.#}";
                at = ForestLayout.Flat(s.Position) + ForestLayout.Turn(new Vector2(0f, Middle(s.Piece)), s.Yaw);
                half = new Vector2(size.x, size.z) * 0.5f;
                yaw = s.Yaw;
                (float from, float wide) = Crown(s.Piece);
                crown = wide * scale;
                Low = from * scale;
                High = size.y * scale;
            }

            // how far the branches reach at this height
            float CrownAt(float height) => crown * (1f - 0.9f * Mathf.Clamp01((height - Low) / (High - Low)));

            // meters from the edge of it to p, 0 inside; for a tree at this height
            public float Distance(Vector2 p, float height)
            {
                if (crown > 0f)
                    return Mathf.Max(0f, (p - at).magnitude - CrownAt(height));
                Vector2 local = ForestLayout.Turn(p - at, -yaw);
                return new Vector2(Mathf.Max(0f, Mathf.Abs(local.x) - half.x), Mathf.Max(0f, Mathf.Abs(local.y) - half.y)).magnitude;
            }

            // Branches grow into each other, and their tips may touch what stands there.
            public static bool Cuts(Body a, Body b)
            {
                float low = Mathf.Max(a.Low, b.Low), high = Mathf.Min(a.High, b.High);
                if (high < low + 0.05f || a.crown > 0f && b.crown > 0f || (a.at - b.at).magnitude > a.Reach + b.Reach)
                    return false;
                if (a.crown > 0f)
                    return b.Distance(a.at, low) < a.CrownAt(low) - 0.15f;
                if (b.crown > 0f)
                    return a.Distance(b.at, low) < b.CrownAt(low) - 0.15f;
                return Overlap(a, b) && Overlap(b, a);
            }

            // along the two axes of a
            static bool Overlap(Body a, Body b)
            {
                Vector2 to = ForestLayout.Turn(b.at - a.at, -a.yaw), x = ForestLayout.Turn(new Vector2(b.half.x, 0f), b.yaw - a.yaw), z = ForestLayout.Turn(new Vector2(0f, b.half.y), b.yaw - a.yaw);
                return Mathf.Abs(to.x) < a.half.x + Mathf.Abs(x.x) + Mathf.Abs(z.x) - 0.05f && Mathf.Abs(to.y) < a.half.y + Mathf.Abs(x.y) + Mathf.Abs(z.y) - 0.05f;
            }

            // the least distance of its edge to a way, below 0 on it
            public float ToWay()
            {
                float best = float.MaxValue;
                for (int x = -2; x <= 2; x++)
                    for (int z = -1; z <= 1; z++)
                        best = Mathf.Min(best, ForestLayout.ToWay(at + ForestLayout.Turn(new Vector2(half.x * x * 0.5f, half.y * z), yaw)));
                return best;
            }
        }

        // where the crown of a tree begins and how wide it is there (from the models)
        static (float from, float wide) Crown(string piece)
        {
            switch (piece)
            {
                case "Forest_Pine_A": return (1f, 2.2f);
                case "Forest_Pine_B": return (0.7f, 1.75f);
                case "Forest_Pine_C": return (2f, 3.3f);
                case "Forest_Pine_D": return (0.3f, 2f);
                case "Forest_Pine_Dead": return (0f, 1.6f);
                case "Forest_Birch_A": return (1.55f, 1.6f);
                case "Forest_Birch_B": return (1.55f, 2.15f);
                default: return (0f, 0f);
            }
        }

        // The wind comes from the south-west, from the camera: the long slope of a drift looks there, its steep side (+z) away.
        const float LeeYaw = 45f;

        public static bool IsDrift(string piece) => piece.StartsWith("Forest_Drift");

        // a drift does not lie around its origin, but this far along its z
        static float Middle(string piece) => piece == "Forest_Drift_A" ? 0.235f : piece == "Forest_Drift_B" ? 0.105f : piece == "Forest_Drift_C" ? 0.4f : 0f;

        // width and depth of the containers (from the models)
        public static Vector2 Crate(string model)
        {
            switch (model)
            {
                case "ArmoredCrate": return new Vector2(1.9f, 1f);
                case "WeaponCase": return new Vector2(1.7f, 0.75f);
                case "SupplyCrate": return new Vector2(1.4f, 1f);
                case "DuffelBag": return new Vector2(1.4f, 0.8f);
                case "ScrapPile": return new Vector2(1.25f, 1.05f);
                case "Suitcase": return new Vector2(1.2f, 0.9f);
                case "AmmoCan": return new Vector2(0.65f, 0.4f);
                default: return new Vector2(1f, 0.7f);
            }
        }

        static Body[] standing;

        // What the layout puts there, for all that grows or was blown there: the roofs, the props, the crates of every variant,
        // the cabin on its cable and the cliffs behind the edge. Walls are kept free by Stands.
        public static Body[] Standing()
        {
            if (standing != null)
                return standing;
            var list = new List<Body>();
            foreach (ForestLayout.Structure s in ForestLayout.Structures)
                list.Add(new Body("roof of " + s.Id, ForestLayout.Flat(s.Center), s.Size, s.Yaw, s.Enterable ? 2.2f : 0f, ForestKit.Info(s.Model).Size.y));
            foreach (ValeriaLayout.Prop p in ForestLayout.Props)
                list.Add(new Body(new PropSpot(p.Piece, p.Position, p.Yaw)));
            foreach (ForestLayout.ContainerSpot c in ForestLayout.Containers)
                list.Add(new Body($"container {c.Model} at {c.X:0.#},{c.Z:0.#}", c.At, Crate(c.Model), c.Yaw, 0f, 0.8f));
            foreach (PropSpot cliff in Rim())
                list.Add(new Body(cliff));
            list.Add(new Body("the way of the gondola", ForestLayout.GondolaWay.center, ForestLayout.GondolaWay.size, 0f, 0f, 12f));
            return standing = list.ToArray();
        }

        // branches at the height of a head, over the run or far over a way; a drift that lies on one
        public static bool Overhangs(PropSpot s)
        {
            var body = new Body(s);
            if (IsDrift(s.Piece))
                return body.ToWay() < 0f;
            if (!ForestKit.IsTree(s.Piece))
                return false;
            Vector2 at = ForestLayout.Flat(s.Position);
            float reach = body.Low < 1.9f ? body.Reach : 0f;
            return ForestLayout.ToWay(at) < reach - 0.6f || ForestLayout.SledLine.DistanceTo(at) - ForestLayout.SledLine.HalfWidth < body.Reach - 0.1f;
        }

        static bool Collides(Dictionary<(int, int), List<PropSpot>> cells, PropSpot s)
        {
            var body = new Body(s);
            foreach (Body other in Standing())
                if (Body.Cuts(body, other))
                    return true;
            var (cx, cz) = CellOf(s.Position);
            for (int x = cx - 2; x <= cx + 2; x++)
                for (int z = cz - 2; z <= cz + 2; z++)
                    if (cells.TryGetValue((x, z), out List<PropSpot> list))
                        foreach (PropSpot other in list)
                            if (Body.Cuts(body, new Body(other)))
                                return true;
            return false;
        }

        // ----- lines -----

        // Lanterns beside a way, every step meters, a little to and fro where something is in the way.
        static void Along(List<PropSpot> spots, string id, float side, float step)
        {
            SuburbsLayout.Road road = System.Array.Find(ForestLayout.Roads, r => r.Id == id);
            for (float d = 4f; d < road.Length - 2f; d += step)
                foreach (float shift in new[] { 0f, 1.5f, -1.5f, 3f, -3f, 4.5f, -4.5f })
                {
                    road.Sample(d + shift, out Vector2 point, out Vector2 direction);
                    Vector2 at = point + new Vector2(-direction.y, direction.x) * side * (road.HalfWidth + 0.55f);
                    if (!Fits(at, 0.3f) || Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.y)) > ForestLayout.Half - 1.5f || spots.Exists(s => Vector3.Distance(s.Position, ForestLayout.On(at)) < 4f))
                        continue;
                    // its arm over the way
                    var spot = new PropSpot("Forest_Lantern", ForestLayout.On(at), Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg + side * 90f);
                    var body = new Body(spot);
                    if (System.Array.Exists(Standing(), b => Body.Cuts(body, b)))
                        continue;
                    spots.Add(spot);
                    break;
                }
        }

        // a fence as pieces side by side, each turned along the line
        static void Line(List<PropSpot> spots, string piece, Vector2 from, Vector2 to)
        {
            float length = ForestKit.Info(piece).Size.x;
            Vector2 dir = (to - from).normalized;
            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg + 90f;
            int n = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(from, to) / length));
            for (int i = 0; i < n; i++)
                spots.Add(new PropSpot(piece, ForestLayout.On(Vector2.Lerp(from, to, (i + 0.5f) / n)), yaw));
        }

        // Cliffs behind the north and the east edge, where no way leaves the map: outside, so they are only to be seen; their face is -z.
        public static List<PropSpot> Rim()
        {
            var random = new System.Random(Seed + 3);
            var rim = new List<PropSpot>();
            float deep = ForestKit.Info("Forest_Cliff_A").Size.z, width = ForestKit.Info("Forest_Cliff_A").Size.x, line = ForestLayout.Half + 1.2f + deep * 0.5f;
            for (int side = 0; side < 2; side++)
                for (float d = -ForestLayout.Half + width * 0.5f; d < ForestLayout.Half; d += width - 0.3f)
                {
                    Vector2 at = side == 0 ? new Vector2(d, line) : new Vector2(line, d);
                    // rock and wood take turns
                    if (Noise(at + new Vector2(31f, 7f), 26f) < 0.3f || side == 1 && Mathf.Abs(at.y - ForestPlan.GondolaStop.z) < 14f)
                        continue;
                    bool way = false;
                    foreach (SuburbsLayout.Road road in ForestLayout.Roads)
                        way |= road.DistanceTo(at) < road.HalfWidth + width * 0.5f + 1f;
                    if (!way)
                        rim.Add(new PropSpot(random.Next(2) == 0 ? "Forest_Cliff_A" : "Forest_Cliff_B", ForestLayout.On(at), side == 0 ? 0f : 90f));
                }
            return rim;
        }
    }
}
