using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The clutter of Harvest Fields, generated from a seed: fences and walls (HarvestLayout.Walls), the orchard, poles along
    // the county road, markers along the airstrip, reed at the pond, hay on the stubble, scrap in the graveyard, a tree
    // belt in the north and east, bushes and grass. Never on a road, in a crop field, the fair or a building, never on a
    // container, an exit, a squad post, a quest place or a story prop. Same seed, same farmland.
    public static class HarvestDressing
    {
        public const int Seed = 1897;
        const int Clumps = 60;

        // the apple trees west of the lane; the camp and the graves keep their clearings
        static readonly Rect Orchard = new Rect(-83f, -51f, 14f, 34f);

        static List<PropSpot> cache;

        // a fresh list of the same spots
        public static List<PropSpot> Generate()
        {
            cache ??= Make();
            return new List<PropSpot>(cache);
        }

        static List<PropSpot> Make()
        {
            var random = new System.Random(Seed);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var spots = new List<PropSpot>();

            foreach (ValeriaLayout.WallLine wall in HarvestLayout.Walls)
                Line(spots, wall.Piece, wall.From, wall.To);
            Poles(spots);

            void Add(string piece, float x, float z, float yaw) => spots.Add(new PropSpot(piece, new Vector3(x, 0f, z), yaw));

            void Scatter(string piece, float x, float z, float gap)
            {
                var p = new Vector3(x, 0f, z);
                if (Free(p, RoomFor(piece) + gap, spots) && !Hard(p))
                    spots.Add(new PropSpot(piece, p, Next(0f, 360f)));
            }

            // tries times somewhere in the area
            void Strew(Rect area, int tries, float gap, params string[] pieces)
            {
                for (int i = 0; i < tries; i++)
                    Scatter(pieces[random.Next(pieces.Length)], Next(area.xMin, area.xMax), Next(area.yMin, area.yMax), gap);
            }

            // homestead: the kitchen garden in rows, washing, the dog's corner
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < 3; col++)
                    Add("VegBed", -64.4f + col * 2.6f, -47f + row * 2.4f, 0f);
            Add("Flower_Patch", -39.6f, -51.4f, 0f);
            Add("Bicycle", -31.4f, -33.6f, 80f);
            Add("TrashBin", -27f, -46.6f, 0f);

            // the orchard: apple trees in rows, some long gone, crates under them
            for (float x = Orchard.xMin + 2f; x < Orchard.xMax; x += 4.6f)
                for (float z = Orchard.yMin + 2f; z < Orchard.yMax; z += 4.8f)
                    if (Next(0f, 1f) < 0.88f)
                    {
                        var p = new Vector3(x + Next(-0.3f, 0.3f), 0f, z + Next(-0.3f, 0.3f));
                        if (Free(p, HarvestKit.Info("Tree_Leaf").Radius, spots))
                            spots.Add(new PropSpot("Tree_Leaf", p, Next(0f, 360f)));
                    }

            // markers on both sides of the airstrip
            for (float x = -76f; x < -48f; x += 5.5f)
                foreach (float z in new[] { 59.2f, 71.4f })
                    if (Fits(new Vector3(x, 0f, z), 0.4f) && !NearAny(new Vector3(x, 0f, z), spots, 1f))
                        Add("Cones", x, z, Next(0f, 360f));

            // the stubble: what fell off the carts
            foreach (SuburbsLayout.Patch patch in HarvestLayout.Patches)
            {
                Rect a = patch.Area;
                if (patch.Id == "stubble")
                {
                    Strew(a, 40, 0.6f, "HayBale", "Haystack");
                    Strew(a, 60, 0.1f, "Grass_Tuft");
                }
                else if (patch.Id == "scrapyard")
                    Strew(a, 60, 0.7f, "Barrels_Group", "JerryCans", "Trash_Burnt", "Crates_Stack", "Fridge_Dumped", "Wreck_Burned");
                else if (patch.Id == "precinct" || patch.Id == "loading_yard" || patch.Id == "grain_yard")
                    Strew(a, 26, 0.8f, "Crates_Stack", "Haystack", "Barrels_Group", "HayBale", "Trash_Burnt");
            }

            // reed around the pond
            Rect pond = HarvestLayout.Blockers[0].Area;
            for (int i = 0; i < 46; i++)
            {
                bool side = random.Next(2) == 0, low = random.Next(2) == 0;
                var p = side
                    ? new Vector3(low ? pond.xMin - 0.95f : pond.xMax + 0.95f, 0f, Next(pond.yMin, pond.yMax))
                    : new Vector3(Next(pond.xMin, pond.xMax), 0f, low ? pond.yMin - 0.95f : pond.yMax + 0.95f);
                if (Fits(p, 0.5f) && !NearAny(p, spots, 0.9f))
                    spots.Add(new PropSpot("Reed_Clump", p, Next(0f, 360f)));
            }

            // the tree belt: along the north and east edge, where trees never stand between camera and player
            for (int i = 0; i < 2600; i++)
            {
                bool north = Next(0f, 1f) < 0.45f;
                float x = north ? Next(-29f, 83f) : Next(79.4f, 83f), z = north ? Next(80.4f, 83f) : Next(-60f, 83f);
                Scatter(Next(0f, 1f) < 0.65f ? "Tree_Pine" : "Bush", x, z, 0.1f);
            }
            // wind-bent corners: between graveyard and threshing floor, east of the pivot field, behind the hangar
            Strew(new Rect(68f, 24.5f, 14f, 9f), 60, 0.3f, "Tree_Leaf", "Bush", "Tree_Pine");
            Strew(new Rect(78f, 72f, 5f, 10f), 30, 0.2f, "Tree_Leaf", "Tree_Pine");
            Strew(new Rect(33f, 70f, 8f, 7f), 20, 0.3f, "Bush", "Tree_Leaf");

            // elsewhere bushes in clumps with high grass around them
            for (int i = 0, clumps = 0; i < 2400 && clumps < Clumps; i++)
            {
                var middle = new Vector3(Next(-82f, 82f), 0f, Next(-82f, 82f));
                string first = Next(0f, 1f) < 0.93f ? "Bush" : "Tree_Fallen";
                if (Hard(middle) || !Free(middle, RoomFor(first) + 0.2f, spots))
                    continue;
                clumps++;
                spots.Add(new PropSpot(first, middle, Next(0f, 360f)));
                for (int k = 0; k < 10; k++)
                {
                    float angle = Next(0f, Mathf.PI * 2f), distance = Next(1.2f, 3.6f);
                    Scatter(k < 3 ? "Bush" : k < 8 ? "Grass_Tuft" : "Flower_Patch", middle.x + Mathf.Cos(angle) * distance, middle.z + Mathf.Sin(angle) * distance, 0f);
                }
            }

            // the grass comes back between the stalls, in patches
            for (int i = 0; i < 260; i++)
            {
                var p = new Vector3(Next(HarvestLayout.FairGround.xMin, HarvestLayout.FairGround.xMax), 0f, Next(HarvestLayout.FairGround.yMin, HarvestLayout.FairGround.yMax));
                if (Mathf.Sin(p.x * 0.55f) + Mathf.Sin(p.z * 0.47f + p.x * 0.2f) > 0.15f && Fits(p, 0.7f) && !Hard(p) && !NearAny(p, spots, 0.8f))
                    spots.Add(new PropSpot(Next(0f, 1f) < 0.15f ? "Flower_Patch" : "Grass_Tuft", p, Next(0f, 360f)));
            }

            // high grass and flowers at the foot of fences, walls and trunks
            foreach (PropSpot at in spots.ToArray())
            {
                bool line = at.Piece.StartsWith("Fence") || at.Piece.StartsWith("Wall") || at.Piece == "Hedge";
                if (!(line && Next(0f, 1f) < 0.5f) && !(at.Piece == "Tree_Leaf" && Next(0f, 1f) < 0.5f))
                    continue;
                float reach = line ? 0.75f : HarvestKit.Info(at.Piece).Radius * 0.6f;
                Vector2 off = HarvestLayout.Turn(new Vector2(line ? Next(-0.8f, 0.8f) : 0f, reach), line ? at.Yaw + random.Next(2) * 180f : Next(0f, 360f));
                Vector3 p = at.Position + new Vector3(off.x, 0f, off.y);
                if (Fits(p, 0.35f) && !Hard(p))
                    spots.Add(new PropSpot(Next(0f, 1f) < 0.2f ? "Flower_Patch" : "Grass_Tuft", p, Next(0f, 360f)));
            }

            // the reed follows the round shore; placed last, so the chances of everything above stay what they are
            Vector2 heart = pond.center;
            for (int i = 0; i < spots.Count; i++)
                if (spots[i].Piece == "Reed_Clump")
                {
                    Vector3 at = spots[i].Position;
                    Vector2 shore = HarvestLayout.PondShore(Mathf.Atan2((at.z - heart.y) / pond.height, (at.x - heart.x) / pond.width), 0.75f);
                    spots[i] = new PropSpot("Reed_Clump", new Vector3(shore.x, 0f, shore.y), spots[i].Yaw);
                }

            return spots;
        }

        // power poles along the county road, and along the lane to the grain yard (PowerLines hangs the wires)
        static void Poles(List<PropSpot> spots)
        {
            foreach (var (id, side, step) in new[] { ("county_road", 1f, 19f), ("east_lane", -1f, 18f) })
            {
                SuburbsLayout.Road road = System.Array.Find(HarvestLayout.Roads, r => r.Id == id);
                for (float d = 5f; d < road.Length - 3f; d += step)
                    foreach (float shift in new[] { 0f, 1.5f, -1.5f, 3f, -3f, 4.5f, -4.5f, 6f, -6f, 7.5f, -7.5f, 9f, -9f })
                    {
                        road.Sample(d + shift, out Vector2 point, out Vector2 direction);
                        Vector2 at = point + new Vector2(-direction.y, direction.x) * side * (road.OuterHalfWidth + 1.3f);
                        var p = new Vector3(at.x, 0f, at.y);
                        if (!Fits(p, 1f) || Hard(p) || NearAny(p, spots, 1.8f))
                            continue;
                        spots.Add(new PropSpot("Pole_Power", p, Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg));
                        break;
                    }
            }
        }

        // Where crows sit (HarvestAmbience): on the bare places in and around the fields, they fly up when somebody comes.
        public static readonly Vector2[] Crows =
        {
            new Vector2(-6f, -13.6f), new Vector2(20f, -13f), new Vector2(11f, 7f), new Vector2(-28f, 8f), new Vector2(6f, 24f), new Vector2(-14f, 3f),
            new Vector2(34f, -46f), new Vector2(46f, -68f), new Vector2(4f, -47f), new Vector2(-73f, -47f), new Vector2(66f, 5f), new Vector2(54f, 48f), new Vector2(-66f, 60f),
        };

        static bool NearAny(Vector3 p, List<PropSpot> spots, float distance)
        {
            foreach (PropSpot s in spots)
                if (Flat(s.Position, p) < distance)
                    return true;
            return false;
        }

        // the fallen tree reaches further to one side than its size says
        static float RoomFor(string piece) => HarvestKit.Info(piece).Radius + (piece == "Tree_Fallen" ? 0.6f : 0f);

        static float Flat(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // a fence or wall as pieces side by side, each turned along the line
        static void Line(List<PropSpot> spots, string piece, Vector2 from, Vector2 to)
        {
            float length = HarvestKit.Info(piece).Size.x;
            Vector2 dir = (to - from).normalized;
            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg + 90f;
            int n = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(from, to) / length));
            for (int i = 0; i < n; i++)
            {
                Vector2 at = Vector2.Lerp(from, to, (i + 0.5f) / n);
                spots.Add(new PropSpot(piece, new Vector3(at.x, 0f, at.y), yaw));
            }
        }

        // gravel, concrete or cobbles: nothing grows there
        static bool Hard(Vector3 p)
        {
            foreach (SuburbsLayout.Patch patch in HarvestLayout.Patches)
                if (patch.Kind != PatchKind.Garden && patch.Kind != PatchKind.Field && patch.Area.Contains(new Vector2(p.x, p.z)))
                    return true;
            return false;
        }

        // Room for something small or placed by hand: closer to things than Free allows, but never in the way.
        public static bool Fits(Vector3 p, float radius) => Room(p, radius, 0f);

        // room for a piece of this radius: also away from what matters and from everything placed already
        public static bool Free(Vector3 p, float radius, List<PropSpot> placed)
        {
            if (!Room(p, radius, 1f))
                return false;
            foreach (PropSpot other in placed)
                if (Flat(p, other.Position) < radius + RoomFor(other.Piece))
                    return false;
            return true;
        }

        // generous: 0 only keeps out of things, 1 leaves room to walk and fight around them
        static bool Room(Vector3 p, float radius, float generous)
        {
            var flat = new Vector2(p.x, p.z);
            if (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)) > HarvestLayout.Half - Mathf.Max(0.5f, radius * 0.7f))
                return false;
            foreach (HarvestLayout.Field f in HarvestLayout.Fields)
                if (f.Outer > 0f ? (flat - f.Center).magnitude < f.Outer + radius : Grow(f.Area, radius).Contains(flat))
                    return false;
            foreach (SuburbsLayout.Road road in HarvestLayout.Roads)
                if (road.DistanceTo(flat) < (generous > 0f ? road.OuterHalfWidth + 0.4f : road.HalfWidth) + radius)
                    return false;
            // nothing big grew back on the fairground yet
            if (generous > 0f && Grow(HarvestLayout.FairGround, 0.6f + radius).Contains(flat))
                return false;
            foreach (HarvestLayout.Structure s in HarvestLayout.Structures)
            {
                if (s.Inside(p, radius + 1f + generous))
                    return false;
                for (int i = 0; i < s.LocalDoors.Length; i++)
                    if (Flat(p, s.Door(i)) < radius + s.DoorWidth * 0.5f + 1.5f)
                        return false;
            }
            foreach (SuburbsLayout.Blocker b in HarvestLayout.Blockers)
                if (Grow(b.Area, 0.3f + generous * (radius + 0.7f)).Contains(flat))
                    return false;
            for (int i = 1; i < HarvestLayout.Rails.Length; i++)
                if (new HarvestLayout.Lane(HarvestLayout.Rails[i - 1].x, HarvestLayout.Rails[i - 1].y, HarvestLayout.Rails[i].x, HarvestLayout.Rails[i].y, 4f + radius * 2f).Contains(flat))
                    return false;
            foreach (HarvestLayout.ContainerSpot c in HarvestLayout.Containers)
                if (Flat(p, c.Position) < radius + 1.2f + generous * 0.6f)
                    return false;
            foreach (ValeriaLayout.Exit e in HarvestLayout.Exits)
                if (Flat(p, e.Position) < radius + 2.6f + generous * 2f)
                    return false;
            foreach (HarvestLayout.Place place in HarvestLayout.QuestPlaces)
                if ((flat - place.At).magnitude < radius + 1.5f + generous)
                    return false;
            foreach (HarvestLayout.Squad s in HarvestLayout.Squads)
            {
                if (Flat(p, s.Position) < radius + 1.5f + generous * 1.5f)
                    return false;
                foreach (Vector3 w in s.Waypoints)
                    if (Flat(p, w) < radius + 1.2f)
                        return false;
            }
            foreach (ValeriaLayout.Prop prop in HarvestLayout.Props)
            {
                Vector3 size = HarvestKit.Info(prop.Piece).Size;
                Vector2 local = HarvestLayout.Turn(new Vector2(p.x - prop.X, p.z - prop.Z), -prop.Yaw);
                float gap = radius + 0.45f + generous * 0.4f;
                if (Mathf.Abs(local.x) < size.x * 0.5f + gap && Mathf.Abs(local.y) < size.z * 0.5f + gap)
                    return false;
            }
            foreach (Vector2 start in HarvestLayout.PlayerStarts)
                if ((flat - start).magnitude < radius + 3f + generous)
                    return false;
            return true;
        }

        static Rect Grow(Rect r, float by) => new Rect(r.xMin - by, r.yMin - by, r.width + by * 2f, r.height + by * 2f);
    }
}
