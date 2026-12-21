using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The clutter of Valeria Village, generated from a seed: the walls and fences of ValeriaLayout.Walls, the
    // orchard, the forest edge in the north and east, bushes in the meadows, vegetable beds. Never on a road, in a building, on a container, an exit, a squad
    // post or a hand-placed prop (ValeriaLayout.Props). Same seed, same village.
    public static class ValeriaDressing
    {
        public const int Seed = 1871;

        static readonly string[] Trees = { "Tree_Leaf", "Tree_Leaf", "Tree_Pine" };

        const int Bushes = 90;

        static readonly Rect[] Orchards = { new Rect(-54f, -14f, 27f, 14f) };

        public static List<PropSpot> Generate()
        {
            var random = new System.Random(Seed);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var spots = new List<PropSpot>();

            // the farm walls, churchyard, pasture, guard post, scrapyard and hedges, with their gates
            foreach (ValeriaLayout.WallLine wall in ValeriaLayout.Walls)
                Fence(spots, wall.Piece, wall.From, wall.To);

            // the kitchen garden, trampled in the middle
            Add(spots, "VegBed", -27.5f, 26.5f, 0f);
            Add(spots, "VegBed", -27.5f, 29f, 0f);
            Add(spots, "VegBed", -21.5f, 26.5f, 0f);
            Add(spots, "VegBed", -21.5f, 29f, 0f);
            Add(spots, "Clothesline", -16f, 28.5f, 0f);
            Add(spots, "Bench", -1.5f, 6f, 270f);
            Add(spots, "Bicycle", -10.5f, 27.5f, 60f);
            Add(spots, "TrashBin", -8f, 27.5f, 0f);
            Add(spots, "Mailbox", -9.6f, 16.2f, 180f);
            Add(spots, "FireBarrel", 22.5f, -9f, 0f);

            // the orchard: leaf trees in a 5 m grid, some long gone
            foreach (Rect area in Orchards)
                for (float x = area.xMin + 2.5f; x < area.xMax; x += 5f)
                for (float z = area.yMin + 2f; z < area.yMax; z += 5f)
                {
                    var p = new Vector3(x + Next(-0.4f, 0.4f), 0f, z + Next(-0.4f, 0.4f));
                    if (Next(0f, 1f) < 0.85f && Free(p, ValeriaKit.Info("Tree_Leaf").Radius, spots, 0.6f))
                        spots.Add(new PropSpot("Tree_Leaf", p, Next(0f, 360f)));
                }

            // the gates and barriers across the road ends that lead nowhere else (SuburbsLayout.Road.CapEnd)
            spots.AddRange(RoadEnds.CapSpots(ValeriaLayout.Roads, true));

            // the forest edge in the north and east, thick with undergrowth
            for (int i = 0; i < 1500; i++)
            {
                bool north = Next(0f, 1f) < 0.65f;
                float x = north ? Next(-54f, 54f) : Next(46f, 54f);
                float z = north ? Next(45f, 54f) : Next(20f, 45f);
                string piece = Next(0f, 1f) < 0.6f ? Trees[random.Next(Trees.Length)] : "Bush";
                Scatter(piece, x, z, 0.1f);
            }

            // elsewhere only bushes: trees on the camera side would hide the player
            int limit = spots.Count + Bushes;
            for (int i = 0; i < 2400 && spots.Count < limit; i++)
                Scatter(Next(0f, 1f) < 0.95f ? "Bush" : "Tree_Fallen", Next(-54f, 54f), Next(-54f, 44f), 0.6f);

            void Scatter(string piece, float x, float z, float gap)
            {
                var p = new Vector3(x, 0f, z);
                if (Free(p, ValeriaKit.Info(piece).Radius + gap, spots))
                    spots.Add(new PropSpot(piece, p, Next(0f, 360f)));
            }

            return spots;
        }

        static void Add(List<PropSpot> spots, string piece, float x, float z, float yaw) => spots.Add(new PropSpot(piece, new Vector3(x, 0f, z), yaw));

        static void Fence(List<PropSpot> spots, string piece, Vector2 from, Vector2 to)
        {
            float length = ValeriaKit.Info(piece).Size.x;
            Vector2 dir = (to - from).normalized;
            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg + 90f;
            int n = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(from, to) / length));
            for (int i = 0; i < n; i++)
            {
                Vector2 at = Vector2.Lerp(from, to, (i + 0.5f) / n);
                spots.Add(new PropSpot(piece, new Vector3(at.x, 0f, at.y), yaw));
            }
        }

        // room for a piece of this radius here: off the roads, out of buildings and blockers, away from what matters
        public static bool Free(Vector3 p, float radius, List<PropSpot> placed, float buildingGap = 2f)
        {
            var flat = new Vector2(p.x, p.z);
            foreach (SuburbsLayout.Road road in ValeriaLayout.Roads)
                if (road.DistanceTo(flat) < road.OuterHalfWidth + radius + 0.5f)
                    return false;
            if (RoadEnds.InTurningCircle(ValeriaLayout.Roads, flat))
                return false;
            foreach (ValeriaLayout.Structure s in ValeriaLayout.Structures)
                if (s.Inside(p, radius + buildingGap))
                    return false;
            foreach (SuburbsLayout.Blocker b in ValeriaLayout.Blockers)
                if (p.x > b.Area.xMin - radius - 1f && p.x < b.Area.xMax + radius + 1f && p.z > b.Area.yMin - radius - 1f && p.z < b.Area.yMax + radius + 1f)
                    return false;
            foreach (SuburbsLayout.Patch patch in ValeriaLayout.Patches)
                if (patch.Kind != PatchKind.Field && patch.Area.Contains(flat))
                    return false;
            foreach (ValeriaLayout.ContainerSpot c in ValeriaLayout.Containers)
                if (Vector3.Distance(p, c.Position) < radius + 2f)
                    return false;
            foreach (ValeriaLayout.Exit e in ValeriaLayout.Exits)
                if (Vector3.Distance(p, e.Position) < radius + 5f)
                    return false;
            foreach (ValeriaLayout.Squad s in ValeriaLayout.Squads)
            {
                if (Vector3.Distance(p, s.Position) < radius + 4f)
                    return false;
                foreach (Vector3 w in s.Waypoints)
                    if (Vector3.Distance(p, w) < radius + 2f)
                        return false;
            }
            foreach (ValeriaLayout.Prop prop in ValeriaLayout.Props)
                if (Vector3.Distance(p, prop.Position) < radius + 1.5f)
                    return false;
            if (Vector3.Distance(p, ValeriaLayout.PlayerStart) < radius + 6f)
                return false;
            foreach (PropSpot other in placed)
                if (Vector3.Distance(p, other.Position) < radius + ValeriaKit.Info(other.Piece).Radius)
                    return false;
            return true;
        }
    }
}
