#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using Box = Dustline.Raid.DepotCheck.Box;

namespace Dustline.Raid
{
    // The small things of Kestrel Quarry, grown from a seed, and each where it belongs: stones that fell from the faces lie at their
    // foot, crumbs around every heap, dry grass on the ledges and in the dry patches, bushes where nobody drives, small crooked
    // pines on the rim, reeds at the lake, a fence towards the plain. Nothing on a way, in the lane of the runaway truck, below a
    // loose rock, in a red zone's way, at a crate, an exit or a start, or in the yard of the Powderman. The camera looks to
    // +x/+z: nothing tall stands before what one has to see. Same seed, same quarry.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class QuarryDressing
    {
        public const int Seed = 1402;
        // how far a thing of one meter hides the ground behind it (camera pitch 50 degrees)
        public const float Hides = 0.84f;
        const float ArenaClear = QuarryPlan.ArenaRadius + 0.6f;

        static List<PropSpot> cache;

        // a fresh list of the same spots
        public static List<PropSpot> Generate()
        {
            cache ??= Make();
            return new List<PropSpot>(cache);
        }

        public static bool IsGreen(string piece) => piece == "Quarry_GrassDry" || piece == "Quarry_Reeds" || piece.StartsWith("Quarry_Bush");

        // Plants and stones are not all of one size.
        public static float Scale(PropSpot s)
        {
            float roll = Hash(Mathf.RoundToInt(s.Position.x * 100f), Mathf.RoundToInt(s.Position.z * 100f));
            if (s.Piece == "Quarry_Pine")
                return Mathf.Lerp(0.72f, 1.18f, roll);
            return IsGreen(s.Piece) || s.Piece.StartsWith("Quarry_Rock") ? Mathf.Lerp(0.75f, 1.15f, roll) : 1f;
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

        // Where the ground is green instead of bare: more on the rim, little in the pit. The builder lays its patches by the same rule.
        public static bool Dry(Vector2 p)
        {
            int level = QuarryPlan.LevelAt(p.x, p.y);
            return Noise(p + new Vector2(60f, 20f), 9f) > (level == 2 ? 0.56f : level == 1 ? 0.7f : 0.76f);
        }

        static List<PropSpot> Make()
        {
            var random = new System.Random(Seed);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var spots = new List<PropSpot>();
            var cells = new Dictionary<(int, int), List<PropSpot>>();
            bool Put(string piece, Vector2 p, float yaw, float room, float gap, float crowd = 1f)
            {
                float radius = QuarryKit.Info(piece).Radius * (piece == "Quarry_Pine" ? 0.5f : 1.1f);
                var spot = new PropSpot(piece, QuarryLayout.On(p), yaw);
                if (!Stands(p, radius, room, gap) || Crowded(cells, spot, crowd) || HidesSomething(p, QuarryKit.Info(piece).Size.y, radius) || Misplaced(cells, spot))
                    return false;
                spots.Add(spot);
                Remember(cells, spot);
                return true;
            }

            Fences(spots);
            foreach (PropSpot s in spots)
                Remember(cells, s);

            // what broke off the faces lies at their foot, in piles
            foreach (QuarryWalls.Solid wall in QuarryWalls.Solids())
            {
                if (wall.Name != "cliff" || Mathf.Abs(wall.Center.x) > QuarryLayout.Half)
                    continue;
                bool alongX = wall.Size.x > wall.Size.z;
                float length = alongX ? wall.Size.x : wall.Size.z;
                // the side towards the lower level
                Vector2 down = !alongX && wall.Center.x < 6f && wall.Center.x > 4f ? Vector2.right : alongX ? Vector2.down : Vector2.left;
                var from = new Vector2(wall.Center.x, wall.Center.z) + down * (QuarryWalls.FaceDepth * 0.5f) - (alongX ? Vector2.right : Vector2.up) * (length * 0.5f);
                for (float d = 0.6f; d < length - 0.6f; d += Next(0.35f, 1f))
                {
                    Vector2 foot = from + (alongX ? Vector2.right : Vector2.up) * d;
                    float pile = Noise(foot, 6f), roll = Next(0f, 1f);
                    if (pile < 0.3f)
                        continue;
                    string piece = roll < 0.4f ? "Quarry_Rock_D" : roll < 0.58f ? "Quarry_Rock_C" : roll < 0.64f && pile > 0.7f ? "Quarry_Rock_B" : roll < 0.9f ? "Quarry_GrassDry" : "Quarry_Bush_B";
                    // stones lean on the face, or there is a slit behind them
                    bool green = IsGreen(piece);
                    float off = QuarryKit.Info(piece).Radius * 1.1f + 0.1f + Next(0f, green ? 1.6f : 0.15f);
                    Put(piece, foot + down * off, Next(0f, 360f), 0f, green ? 0.2f : 0.1f, 0.75f);
                }
            }

            // crumbs around the heaps
            foreach (QuarryLayout.Heap h in QuarryLayout.Heaps)
                for (int i = 0; i < 16; i++)
                {
                    float a = Next(0f, Mathf.PI * 2f);
                    string piece = Next(0f, 1f) < 0.7f ? "Quarry_Rock_D" : "Quarry_Rock_C";
                    Put(piece, QuarryLayout.Flat(h.Position) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (h.Radius + QuarryKit.Info(piece).Radius * 1.1f + Next(0.05f, 0.9f)), Next(0f, 360f), 0f, 0.05f, 0.9f);
                }

            // pines: groves on the rim, a few old ones on the terrace and at the lake
            for (int i = 0; i < 9000; i++)
            {
                var p = new Vector2(Next(-86f, 86f), Next(-86f, 86f));
                int level = QuarryPlan.LevelAt(p.x, p.y);
                float grove = Noise(p + new Vector2(10f, 90f), 13f), lake = QuarryPlan.LakeShare(p.x, p.y);
                if (grove > (level == 2 ? 0.52f : level == 1 ? 0.8f : lake < 1.7f ? 0.66f : 0.86f))
                    Put("Quarry_Pine", p, Next(0f, 360f), 1f, 0.8f);
            }

            // bushes and single stones where nobody drives
            for (int i = 0; i < 7000; i++)
            {
                var p = new Vector2(Next(-87f, 87f), Next(-87f, 87f));
                bool dry = Dry(p);
                if (!dry && Next(0f, 1f) > 0.12f)
                    continue;
                float roll = Next(0f, 1f);
                string piece = dry ? roll < 0.5f ? "Quarry_Bush_A" : roll < 0.92f ? "Quarry_Bush_B" : "Quarry_Rock_D" : roll < 0.45f ? "Quarry_Rock_D" : roll < 0.7f ? "Quarry_Rock_C" : roll < 0.8f ? "Quarry_Rock_B" : "Quarry_Bush_B";
                Put(piece, p, Next(0f, 360f), IsGreen(piece) ? 0.5f : 0.8f, 0.3f, 1.5f);
            }

            // dry grass: thick in the patches, a tuft here and there
            for (int i = 0; i < 9000; i++)
            {
                var p = new Vector2(Next(-87.4f, 87.4f), Next(-87.4f, 87.4f));
                if (Dry(p) || Next(0f, 1f) < 0.05f)
                    Put("Quarry_GrassDry", p, Next(0f, 360f), 0.2f, 0.1f, 1.15f);
            }

            // reeds around the lake, open where people went in
            for (float a = 0f; a < 360f; a += Next(1.2f, 4f))
            {
                var way = new Vector2(Mathf.Sin(a * Mathf.Deg2Rad) * QuarryPlan.LakeRadius.x, Mathf.Cos(a * Mathf.Deg2Rad) * QuarryPlan.LakeRadius.y);
                Vector2 p = QuarryPlan.LakeCenter + way * Next(0.95f, 1.03f);
                bool beach = p.y < -36f && p.x > -48f && p.x < -22f;
                if (beach || Noise(p, 6f) < 0.36f)
                    continue;
                var spot = new PropSpot("Quarry_Reeds", new Vector3(p.x, QuarryLayout.BedAt(p.x, p.y), p.y), Next(0f, 360f));
                if (!Stands(p, 0.5f, 0f, 0.1f, true) || Crowded(cells, spot, 0.8f))
                    continue;
                spots.Add(spot);
                Remember(cells, spot);
            }
            return spots;
        }

        // Would something of this height at p hide a door, a crate, an exit, a start, a box, a lever or the fight?
        static bool HidesSomething(Vector2 p, float height, float radius)
        {
            float ground = QuarryPlan.GroundAt(p.x, p.y);
            for (float t = 0.6f; t < height * Hides; t += 0.6f)
            {
                Vector2 q = p + new Vector2(0.7071f, 0.7071f) * t;
                float half = Mathf.Max(0.3f, radius * (1f - t / (height * Hides)));
                // up on the next level it is no longer in the way
                if (QuarryPlan.GroundAt(q.x, q.y) > ground + 1f)
                    return false;
                foreach (var (at, room) in Seen)
                    if ((at - q).sqrMagnitude < (half + room) * (half + room))
                        return true;
            }
            return false;
        }

        static List<(Vector2 at, float room)> seen;

        static List<(Vector2 at, float room)> Seen
        {
            get
            {
                if (seen != null)
                    return seen;
                seen = new List<(Vector2, float)> { (QuarryLayout.Flat(QuarryPlan.BossHome), QuarryPlan.ArenaRadius - 1f), (QuarryLayout.Flat(QuarryLayout.CrusherLever), 1f) };
                foreach (QuarryLayout.ContainerSpot c in QuarryLayout.Containers)
                    seen.Add((c.At, 0.6f));
                foreach (QuarryLayout.Structure s in QuarryLayout.Structures)
                    for (int i = 0; i < s.Doors.Length; i++)
                        seen.Add((QuarryLayout.Flat(s.Door(i) + s.Front(i)), 1.6f));
                foreach (ValeriaLayout.Exit e in QuarryLayout.Exits)
                    seen.Add((QuarryLayout.Flat(e.Position), 2f));
                foreach (Vector2 start in QuarryLayout.PlayerStarts)
                    seen.Add((start, 1f));
                foreach (QuarryLayout.BlastBoxSpot b in QuarryLayout.BlastBoxes)
                    seen.Add((QuarryLayout.Flat(b.Position), 0.8f));
                foreach (QuarryLayout.QuestSpot q in QuarryLayout.QuestPlaces)
                    seen.Add((q.At, 1f));
                foreach (Vector3 cache in QuarryLayout.FalconCaches)
                    seen.Add((QuarryLayout.Flat(cache), 0.6f));
                return seen;
            }
        }

        static List<Box> solids;
        static List<(Vector2 at, float room)> free;

        // Room to stand: room 0 keeps out of the ways, 1 leaves space to walk and fight around it; gap to everything solid.
        public static bool Stands(Vector2 p, float radius, float room, float gap, bool inLake = false)
        {
            if (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) > QuarryLayout.Half - 0.3f - radius)
                return false;
            if (QuarryLayout.ToWay(p) < radius + 0.1f + room * 0.6f || !inLake && QuarryPlan.LakeShare(p.x, p.y) < 1.02f + radius * 0.05f)
                return false;
            for (int i = 1; i < QuarryLayout.HaulRoad.Length; i++)
                if (ToLine(p, QuarryLayout.Flat(QuarryLayout.HaulRoad[i - 1]), QuarryLayout.Flat(QuarryLayout.HaulRoad[i])) < QuarryLayout.HaulLane * 0.5f + radius)
                    return false;
            if (room > 0f)
                foreach (QuarryLayout.Yard y in QuarryLayout.Yards)
                    if (y.Share(p) < 1f)
                        return false;
            // on one level, never over an edge
            float ground = QuarryPlan.GroundAt(p.x, p.y);
            foreach (Vector2 off in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
                if (Mathf.Abs(QuarryPlan.GroundAt(p.x + off.x * radius, p.y + off.y * radius) - ground) > 0.01f)
                    return false;
            foreach (QuarryLayout.Structure s in QuarryLayout.Structures)
                if (s.Inside(p, radius + 0.1f))
                    return false;
            solids ??= QuarryCheck.Solids();
            foreach (Box b in solids)
                if (b.Distance(p) < radius + gap)
                    return false;
            foreach (Box lane in QuarryCheck.Lanes())
                if (lane.Distance(p) < radius)
                    return false;
            free ??= Free();
            foreach (var (at, need) in free)
                if ((at - p).sqrMagnitude < (radius + need) * (radius + need))
                    return false;
            return true;
        }

        // what needs room around it
        static List<(Vector2, float)> Free()
        {
            var list = new List<(Vector2, float)> { (QuarryLayout.Flat(QuarryPlan.BossHome), ArenaClear), (QuarryLayout.Flat(QuarryPlan.Ropeway[QuarryPlan.Ropeway.Length - 1]), 2.5f), (QuarryLayout.Flat(QuarryPlan.Ropeway[0]), 2.5f), (QuarryLayout.Flat(QuarryLayout.CrusherLever), 1.4f), (QuarryLayout.Flat(QuarryLayout.CrusherThrow), 1.2f) };
            foreach (QuarryLayout.Structure s in QuarryLayout.Structures)
                for (int i = 0; i < s.Doors.Length; i++)
                    list.Add((QuarryLayout.Flat(s.Door(i)), s.Doors[i].Width * 0.5f + 1.5f));
            foreach (QuarryLayout.ContainerSpot c in QuarryLayout.Containers)
                list.Add((c.At, 1.1f));
            foreach (ValeriaLayout.Exit e in QuarryLayout.Exits)
                list.Add((QuarryLayout.Flat(e.Position), 3f));
            foreach (QuarryLayout.QuestSpot q in QuarryLayout.QuestPlaces)
                list.Add((q.At, 1.4f));
            foreach (QuarryLayout.Squad s in QuarryLayout.Squads)
            {
                list.Add((QuarryLayout.Flat(s.Position), 1.6f));
                foreach (Vector3 w in s.Waypoints)
                    list.Add((QuarryLayout.Flat(w), 1f));
            }
            foreach (Vector2 start in QuarryLayout.PlayerStarts)
                list.Add((start, 2.4f));
            foreach (Vector2 spot in QuarryLayout.ReinforcementSpots)
                list.Add((spot, 1.5f));
            foreach (Vector3 c in QuarryLayout.FalconCaches)
                list.Add((QuarryLayout.Flat(c), 1.2f));
            foreach (Vector3 c in QuarryLayout.FalconCamps)
                list.Add((QuarryLayout.Flat(c), 4f));
            foreach (Vector3 c in QuarryLayout.ChargeChain)
                list.Add((QuarryLayout.Flat(c), 1.2f));
            foreach (Vector3 c in QuarryLayout.LunchSeats)
                list.Add((QuarryLayout.Flat(c), 0.7f));
            foreach (QuarryLayout.BlastBoxSpot b in QuarryLayout.BlastBoxes)
                list.Add((QuarryLayout.Flat(b.Position), 1.5f));
            foreach (QuarryPlan.Ramp r in QuarryPlan.Ramps)
            {
                list.Add((QuarryLayout.Flat(r.From), r.Width * 0.5f + 1f));
                list.Add((QuarryLayout.Flat(r.To), r.Width * 0.5f + 1f));
            }
            return list;
        }

        public static float ToLine(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 way = b - a;
            return Vector2.Distance(p, a + way * Mathf.Clamp01(Vector2.Dot(p - a, way) / way.sqrMagnitude));
        }

        // ----- distance between the small things -----

        const float CellSize = 4f;

        static float RoomFor(string piece)
        {
            switch (piece)
            {
                case "Quarry_Pine": return 1.5f;
                case "Quarry_GrassDry": return 0.45f;
                case "Quarry_Fence": return 0.4f;
                default: return QuarryKit.Info(piece).Radius * 0.9f;
            }
        }

        static (int, int) CellOf(Vector3 p) => (Mathf.FloorToInt(p.x / CellSize), Mathf.FloorToInt(p.z / CellSize));

        static void Remember(Dictionary<(int, int), List<PropSpot>> cells, PropSpot s)
        {
            if (!cells.TryGetValue(CellOf(s.Position), out List<PropSpot> list))
                cells[CellOf(s.Position)] = list = new List<PropSpot>();
            list.Add(s);
        }

        static bool Crowded(Dictionary<(int, int), List<PropSpot>> cells, PropSpot s, float wide)
        {
            var (cx, cz) = CellOf(s.Position);
            float room = RoomFor(s.Piece);
            for (int x = cx - 1; x <= cx + 1; x++)
                for (int z = cz - 1; z <= cz + 1; z++)
                    if (cells.TryGetValue((x, z), out List<PropSpot> list))
                        foreach (PropSpot other in list)
                            if (Vector2.Distance(QuarryLayout.Flat(other.Position), QuarryLayout.Flat(s.Position)) < (room + RoomFor(other.Piece)) * wide)
                                return true;
            return false;
        }

        static List<Box> hard;

        // Would it stand in something, or would the player see a way beside it that he does not fit through?
        static bool Misplaced(Dictionary<(int, int), List<PropSpot>> cells, PropSpot s)
        {
            if (hard == null)
            {
                hard = QuarryCheck.Solids();
                // the edge of the map stops him like a wall
                foreach (float side in new[] { -1f, 1f })
                {
                    hard.Add(new Box("edge", new Vector2(side * (QuarryLayout.Half + 0.5f), 0f), 1f, QuarryLayout.Half * 2f, 0f, 4f));
                    hard.Add(new Box("edge", new Vector2(0f, side * (QuarryLayout.Half + 0.5f)), QuarryLayout.Half * 2f, 1f, 0f, 4f));
                }
                foreach (QuarryLayout.ContainerSpot c in QuarryLayout.Containers)
                {
                    Vector2 size = DepotCheck.SizeOf(c.Model);
                    hard.Add(new Box(c.Model, c.At, size.x, size.y, c.Yaw, 1f));
                }
            }
            var (cx, cz) = CellOf(s.Position);
            foreach (Box own in Boxes(s))
            {
                foreach (Box b in hard)
                    if (Box.Slit(own, b) || Box.Overlap(own, b) > 0.04f)
                        return true;
                for (int x = cx - 1; x <= cx + 1; x++)
                    for (int z = cz - 1; z <= cz + 1; z++)
                        if (cells.TryGetValue((x, z), out List<PropSpot> list))
                            foreach (PropSpot other in list)
                                foreach (Box b in Boxes(other))
                                    if (Box.Slit(own, b))
                                        return true;
            }
            return false;
        }

        static IEnumerable<Box> Boxes(PropSpot s) => QuarryCheck.Of(s.Piece, s.Position.x, s.Position.z, s.Yaw, null, Scale(s));

        // ----- lines -----

        // A wire fence towards the plain, along the pit in the south and the west, open at the gate and for the stone truck.
        static void Fences(List<PropSpot> spots)
        {
            const float Edge = QuarryPlan.Half - 0.4f;
            Line(spots, new Vector2(-Edge, -Edge), new Vector2(Edge, -Edge));
            Line(spots, new Vector2(-Edge, -69f), new Vector2(-Edge, QuarryPlan.TerraceNorth - 2f));
            Line(spots, new Vector2(-Edge, -Edge), new Vector2(-Edge, -84f));
            Line(spots, new Vector2(Edge, -Edge), new Vector2(Edge, -78f));
        }

        static void Line(List<PropSpot> spots, Vector2 from, Vector2 to)
        {
            float length = QuarryKit.Info("Quarry_Fence").Size.x;
            Vector2 dir = (to - from).normalized;
            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg + 90f;
            int n = Mathf.Max(1, Mathf.FloorToInt(Vector2.Distance(from, to) / length));
            for (int i = 0; i < n; i++)
                spots.Add(new PropSpot("Quarry_Fence", QuarryLayout.On(from + dir * ((i + 0.5f) * length)), yaw));
        }

        // Pines and bushes beyond the edges, where nobody walks: on the plateau behind the high rock (its top). What grows on the plain
        // in the south and west is the matter of MapBorders.
        public static List<PropSpot> Outside()
        {
            var random = new System.Random(Seed + 5);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var list = new List<PropSpot>();
            for (int i = 0; i < 2600; i++)
            {
                var p = new Vector2(Next(-112f, 112f), Next(-112f, 112f));
                float out_ = Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) - QuarryLayout.Half;
                if (out_ < 3f || Noise(p + new Vector2(5f, 70f), 12f) < 0.5f)
                    continue;
                float y = PlateauAt(p.x, p.y);
                bool way = y <= 0f;
                foreach (SuburbsLayout.Road road in QuarryLayout.Roads)
                    way |= road.DistanceTo(p) < road.HalfWidth + 2f;
                // not on the brink
                foreach (Vector2 off in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
                    way |= Mathf.Abs(PlateauAt(p.x + off.x * 1.8f, p.y + off.y * 1.8f) - y) > 0.1f;
                if (way || list.Exists(s => (QuarryLayout.Flat(s.Position) - p).sqrMagnitude < 7f))
                    continue;
                list.Add(new PropSpot(Next(0f, 1f) < 0.62f ? "Quarry_Pine" : Next(0f, 1f) < 0.5f ? "Quarry_Bush_A" : "Quarry_Rock_C", new Vector3(p.x, y, p.y), Next(0f, 360f)));
            }
            return list;
        }

        // the height of the ground outside the map
        public static float PlateauAt(float x, float z)
        {
            const float Behind = QuarryPlan.Half + QuarryWalls.HighDepth;
            float rim = 2f * World.Storeys.Height;
            if (z > Behind || x > QuarryPlan.Half && z > QuarryPlan.SouthEnd)
                return rim + QuarryWalls.HighHeight;
            // where the trail leaves the rim
            if (x < -QuarryPlan.Half && z > QuarryWalls.TrailFrom)
                return rim;
            return x > QuarryPlan.Half && z > QuarryWalls.HighEnd ? QuarryWalls.HighHeight : 0f;
        }
    }
}
#endif
