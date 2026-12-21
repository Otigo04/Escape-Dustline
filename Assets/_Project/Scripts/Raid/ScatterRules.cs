using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The rules of DestructibleScatter as plain C#, so they can be tested: where a piece may not stand (start, exits,
    // loot, enemies, narrow ways, other pieces) and how much a free spot suits each kind of piece.
    public static class ScatterRules
    {
        // the player starts in peace
        public const float StartClear = 13f;
        // nobody blows up an exit or blocks its way
        public const float ExitClear = 7f;
        // loot stays reachable
        public const float ContainerClear = 2.2f;
        public const float EnemyClear = 2f;
        // between two separate pieces (a cluster stands closer)
        public const float Spacing = 3f;
        public const float ClusterSpacing = 1.15f;
        // the free width of the walkable ground through the spot, along its narrowest axis: a piece never closes a way
        public const float MinOpenWidth = 4.5f;

        // What a spot has around it, measured by DestructibleScatter.
        public struct Spot
        {
            public Vector3 Position;
            // to the nearest solid thing at body height (wall, car, cover), large if none close
            public float ToCover;
            // to the nearest squad (its home)
            public float ToCamp;
            // to the nearest container (houses, sheds, camps hold them)
            public float ToBuilding;
            // narrowest walkable width through the spot
            public float OpenWidth;
        }

        // Places a piece may never be.
        public struct Keepout
        {
            public Vector3 Start;
            public IReadOnlyList<Vector3> Exits;
            public IReadOnlyList<Vector3> Containers;
            public IReadOnlyList<Vector3> Enemies;
            // hand-placed no-scatter areas (x, z, radius in w)
            public IReadOnlyList<Vector4> Blocked;
        }

        public static bool Allowed(in Spot spot, in Keepout keep, IReadOnlyList<Vector3> placed, float spacing = Spacing)
        {
            Vector3 p = spot.Position;
            if (spot.OpenWidth < MinOpenWidth)
                return false;
            if (FlatDistance(p, keep.Start) < StartClear)
                return false;
            if (Near(p, keep.Exits, ExitClear) || Near(p, keep.Containers, ContainerClear) || Near(p, keep.Enemies, EnemyClear) || Near(p, placed, spacing))
                return false;
            if (keep.Blocked != null)
                for (int i = 0; i < keep.Blocked.Count; i++)
                {
                    Vector4 b = keep.Blocked[i];
                    if (FlatDistance(p, new Vector3(b.x, 0f, b.z)) < b.w)
                        return false;
                }
            return true;
        }

        // How well a free spot suits a kind of piece, 0 = not at all. Pieces end up where fights happen: barrels by camps,
        // crates and sandbags as extra cover next to existing cover, fences by houses.
        public static float Score(ScatterSpot kind, in Spot s)
        {
            float cover = s.ToCover <= 0.6f ? 0f : Falloff(s.ToCover, 1.2f, 4f);
            float camp = Falloff(s.ToCamp, 7f, 20f);
            float building = Falloff(s.ToBuilding, 4f, 12f);
            switch (kind)
            {
                case ScatterSpot.Camp: return 0.05f + camp * 1.5f + cover * 0.5f;
                case ScatterSpot.Cover: return 0.03f + cover * 1.2f + camp * 0.6f + building * 0.3f;
                default: return 0.03f + building * 1.2f + cover * 0.5f;
            }
        }

        // One index by weight (scores <= 0 never), -1 if none.
        public static int PickWeighted(IReadOnlyList<float> weights, System.Random random)
        {
            float total = 0f;
            for (int i = 0; i < weights.Count; i++)
                if (weights[i] > 0f)
                    total += weights[i];
            if (total <= 0f)
                return -1;

            double roll = random.NextDouble() * total;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] <= 0f)
                    continue;
                roll -= weights[i];
                if (roll < 0)
                    return i;
            }

            for (int i = weights.Count - 1; i >= 0; i--)
                if (weights[i] > 0f)
                    return i;
            return -1;
        }

        // A uniform point on a triangle (a, b, c).
        public static Vector3 PointOnTriangle(Vector3 a, Vector3 b, Vector3 c, double r1, double r2)
        {
            float s = Mathf.Sqrt((float)r1);
            float t = (float)r2;
            return a * (1f - s) + b * (s * (1f - t)) + c * (s * t);
        }

        // 1 up to `full`, falling to 0 at `none`.
        static float Falloff(float distance, float full, float none) => 1f - Mathf.Clamp01((distance - full) / Mathf.Max(0.01f, none - full));

        static bool Near(Vector3 p, IReadOnlyList<Vector3> points, float radius)
        {
            if (points == null)
                return false;
            for (int i = 0; i < points.Count; i++)
                if (FlatDistance(p, points[i]) < radius)
                    return true;
            return false;
        }

        public static float FlatDistance(Vector3 a, Vector3 b)
        {
            float x = a.x - b.x, z = a.z - b.z;
            return Mathf.Sqrt(x * x + z * z);
        }
    }
}
