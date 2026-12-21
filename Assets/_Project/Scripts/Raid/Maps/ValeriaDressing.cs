using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The clutter of Valeria Village, generated from a seed: trees and bushes in the meadows, fences along the farm and
    // the village gardens, vegetable beds, wood piles. Never on a road, in a building, on a container, an exit, a squad
    // post or a hand-placed prop (ValeriaLayout.Props). Same seed, same village.
    public static class ValeriaDressing
    {
        public const int Seed = 1871;

        static readonly string[] Trees = { "Tree_Leaf", "Tree_Leaf", "Tree_Pine" };

        public static List<PropSpot> Generate()
        {
            var random = new System.Random(Seed);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var spots = new List<PropSpot>();

            // fence lines: the farmyard to the south and west, the village gardens
            Fence(spots, "Fence_Rural", new Vector2(8f, -48f), new Vector2(8f, -36f));
            Fence(spots, "Fence_Rural", new Vector2(10f, -50f), new Vector2(30f, -50f));
            Fence(spots, "Fence_Wood", new Vector2(-27f, 38.5f), new Vector2(-17f, 38.5f));
            Fence(spots, "Fence_Wire", new Vector2(46f, 2f), new Vector2(46f, 10f));
            Fence(spots, "Fence_Rural", new Vector2(-50f, -10f), new Vector2(-50f, 2f));
            Fence(spots, "Hedge", new Vector2(-24f, 34f), new Vector2(-24f, 30f));

            Add(spots, "VegBed", -21f, 33f, 0f);
            Add(spots, "VegBed", -21f, 35.5f, 0f);
            Add(spots, "Clothesline", -18f, 12f, 30f);
            Add(spots, "Bench", -2f, 8f, 200f);
            Add(spots, "Bicycle", -9f, 26f, 60f);
            Add(spots, "TrashBin", 1f, 26f, 0f);
            Add(spots, "Mailbox", -7f, 14f, 140f);
            Add(spots, "FireBarrel", 18f, -24f, 0f);

            // the gates and barriers across the road ends that lead nowhere else (SuburbsLayout.Road.CapEnd)
            spots.AddRange(RoadEnds.CapSpots(ValeriaLayout.Roads, true));

            // trees and bushes in the open land, thicker towards the edge
            int tries = 0;
            while (tries++ < 2400 && spots.Count < 260)
            {
                float x = Next(-ValeriaLayout.Half + 2f, ValeriaLayout.Half - 2f);
                float z = Next(-ValeriaLayout.Half + 2f, ValeriaLayout.Half - 2f);
                float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) / ValeriaLayout.Half;
                bool tree = Next(0f, 1f) < 0.35f + edge * 0.45f;
                string piece = tree ? Trees[random.Next(Trees.Length)] : (Next(0f, 1f) < 0.8f ? "Bush" : "Tree_Fallen");
                // trees on the camera side (-x/-z) near the edge would hide the player
                if (tree && x + z < -70f)
                    piece = "Bush";
                var p = new Vector3(x, 0f, z);
                if (!Free(p, ValeriaKit.Info(piece).Radius + 0.6f, spots))
                    continue;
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
        public static bool Free(Vector3 p, float radius, List<PropSpot> placed)
        {
            var flat = new Vector2(p.x, p.z);
            foreach (SuburbsLayout.Road road in ValeriaLayout.Roads)
                if (road.DistanceTo(flat) < road.OuterHalfWidth + radius + 0.5f)
                    return false;
            if (RoadEnds.InTurningCircle(ValeriaLayout.Roads, flat))
                return false;
            foreach (ValeriaLayout.Structure s in ValeriaLayout.Structures)
                if (s.Inside(p, radius + 2f))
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
