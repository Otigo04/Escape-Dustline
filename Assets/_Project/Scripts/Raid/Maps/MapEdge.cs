using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // What stands along the edge of a map, so that the player is stopped by something he sees. The invisible walls stay where
    // they are; bushes, rocks and road barriers follow them without a gap, with their front a hand's breadth before the
    // wall. Behind them the woods of the builders go on. Drawn by MapEdgeBuilder, nothing here has a collider.
    public static class MapEdge
    {
        public enum Kind { None, Bush, Rock, Barrier }

        // The player's middle stops at PlayerController.BodyRadius + BodySkin before the wall: a front this far inside
        // it stays clear of his body.
        public const float Front = 0.14f;
        public const float BarrierLength = 2.3f, BarrierDeep = 0.55f, BarrierHigh = 0.85f;
        // The camera looks from the south-west: there the row stays below the player's chest.
        public const float LowSide = 0.95f, HighSide = 1.7f;

        public readonly struct Piece
        {
            public readonly Kind Kind;
            public readonly Vector2 At;
            // along the edge
            public readonly float Yaw;
            // half the width along the edge, half the depth across it, and the height
            public readonly float Wide, Deep, High;
            public readonly int Seed;
            public readonly bool Behind;

            public Piece(Kind kind, Vector2 at, float yaw, float wide, float deep, float high, int seed, bool behind)
            {
                Kind = kind;
                At = at;
                Yaw = yaw;
                Wide = wide;
                Deep = deep;
                High = high;
                Seed = seed;
                Behind = behind;
            }
        }

        // Four sides: a point on the edge, the way along it, and out of the map.
        static readonly (Vector2 along, Vector2 outward)[] sides =
        {
            (Vector2.right, Vector2.up), (Vector2.right, Vector2.down), (Vector2.up, Vector2.right), (Vector2.up, Vector2.left)
        };

        // All pieces around a map of halfX by halfZ. kindAt gets a point just outside and says what stands there.
        public static List<Piece> Row(float halfX, float halfZ, Func<Vector2, Kind> kindAt, int seed)
        {
            var list = new List<Piece>();
            var random = new System.Random(seed);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            foreach (var (along, outward) in sides)
            {
                bool wide = along.x > 0.5f;
                float half = wide ? halfX : halfZ, edge = wide ? halfZ : halfX;
                bool low = outward.x + outward.y < 0f;
                float yaw = wide ? 0f : 90f;
                float s = -half - 0.5f;
                while (s < half + 0.5f)
                {
                    Kind kind = kindAt(outward * (edge + 0.5f) + along * s);
                    if (kind == Kind.Barrier)
                    {
                        list.Add(new Piece(kind, outward * (edge - Front + BarrierDeep * 0.5f) + along * (s + BarrierLength * 0.5f - 0.3f), yaw + Next(-3f, 3f), BarrierLength * 0.5f, BarrierDeep * 0.5f, BarrierHigh, random.Next(), false));
                        s += BarrierLength + 0.05f;
                        continue;
                    }
                    if (kind == Kind.None)
                    {
                        s += 0.4f;
                        continue;
                    }
                    float r = Next(0.62f, 0.85f), deep = Next(0.6f, 0.75f);
                    float high = low ? Next(0.65f, LowSide) : Next(1f, HighSide);
                    if (kind == Kind.Rock)
                        high *= 0.85f;
                    list.Add(new Piece(kind, outward * (edge - Front + deep) + along * s, yaw, r, deep, high, random.Next(), false));
                    // a second row closes the view between the first and the woods
                    if (random.NextDouble() < 0.6)
                        list.Add(new Piece(kind, outward * (edge + 1.75f + Next(-0.15f, 0.25f)) + along * (s + Next(-0.4f, 0.4f)), yaw, r * 1.25f, deep * 1.15f, high * (low ? 1.1f : 1.3f), random.Next(), true));
                    s += r * 1.3f;
                }
            }
            return list;
        }

        // What stands there on a map with roads: a barrier across a street, rocks on a trodden way, elsewhere wild.
        public static Func<Vector2, Kind> ByRoads(IReadOnlyList<SuburbsLayout.Road> roads, Kind wild, Func<Vector2, bool> open = null) => p =>
        {
            if (open != null && open(p))
                return Kind.None;
            Kind kind = wild;
            foreach (SuburbsLayout.Road road in roads)
            {
                if (road.DistanceTo(p) > road.HalfWidth + 0.2f)
                    continue;
                if (road.Kind == RoadKind.Street)
                    return Kind.Barrier;
                kind = Kind.Rock;
            }
            return kind;
        };

        // The triangles of a piece around its place, three corners each, sorted by color: 0 dark, 1 middle, 2 light.
        public static void Shape(Piece piece, List<Vector3>[] byColor)
        {
            float turn = piece.Yaw * Mathf.Deg2Rad, sin = Mathf.Sin(turn), cos = Mathf.Cos(turn);
            Vector3 Place(float x, float y, float z) => new Vector3(piece.At.x + x * cos + z * sin, y, piece.At.y - x * sin + z * cos);
            void Side(int color, Vector3 a, Vector3 b, Vector3 c)
            {
                byColor[color].Add(a);
                byColor[color].Add(b);
                byColor[color].Add(c);
            }

            if (piece.Kind == Kind.Barrier)
            {
                // a concrete road block: a broad foot, a narrow top, a stripe
                (float y, float z)[] cut = { (0f, 1f), (0.25f, 0.95f), (0.45f, 0.5f), (1f, 0.34f) };
                for (int i = 0; i + 1 < cut.Length; i++)
                    foreach (float s in new[] { -1f, 1f })
                    {
                        Vector3 a = Place(-piece.Wide * s, cut[i].y * piece.High, -piece.Deep * cut[i].z * s), b = Place(piece.Wide * s, cut[i].y * piece.High, -piece.Deep * cut[i].z * s);
                        Vector3 c = Place(piece.Wide * s, cut[i + 1].y * piece.High, -piece.Deep * cut[i + 1].z * s), d = Place(-piece.Wide * s, cut[i + 1].y * piece.High, -piece.Deep * cut[i + 1].z * s);
                        int color = i == 0 ? 0 : 1;
                        Side(color, a, d, c);
                        Side(color, a, c, b);
                        // the ends
                        Vector3 e = Place(piece.Wide * s, cut[i].y * piece.High, piece.Deep * cut[i].z * s), f = Place(piece.Wide * s, cut[i + 1].y * piece.High, piece.Deep * cut[i + 1].z * s);
                        Side(0, b, c, f);
                        Side(0, b, f, e);
                    }
                float top = piece.High, t = piece.Deep * 0.34f;
                Side(2, Place(-piece.Wide, top, -t), Place(-piece.Wide, top, t), Place(piece.Wide, top, t));
                Side(2, Place(-piece.Wide, top, -t), Place(piece.Wide, top, t), Place(piece.Wide, top, -t));
                return;
            }

            var random = new System.Random(piece.Seed);
            float Next(float a, float b) => a + (float)random.NextDouble() * (b - a);
            bool rock = piece.Kind == Kind.Rock;
            int n = rock ? 6 : 8;
            (float y, float r)[] rings = rock ? new[] { (0f, 1f), (0.55f, 0.9f), (0.95f, 0.45f) } : new[] { (0f, 0.8f), (0.38f, 1f), (0.8f, 0.72f) };
            float rough = rock ? 0.14f : 0.09f, begin = Next(0f, 1f);
            var ring = new Vector3[rings.Length, n];
            for (int i = 0; i < rings.Length; i++)
                for (int k = 0; k < n; k++)
                {
                    float a = (k + begin + (i % 2) * 0.5f) / n * Mathf.PI * 2f;
                    // never beyond its measures: the front must stay where the plan says
                    float r = rings[i].r * (1f - Next(0f, rough * 1.6f));
                    ring[i, k] = Place(Mathf.Cos(a) * r * piece.Wide, i == 0 ? -0.04f : Mathf.Clamp01(rings[i].y + Next(-rough, rough) * 0.5f) * piece.High, Mathf.Sin(a) * r * piece.Deep);
                }
            Vector3 tip = Place(Next(-0.15f, 0.15f) * piece.Wide, piece.High, Next(-0.15f, 0.15f) * piece.Deep);
            for (int i = 0; i + 1 < rings.Length; i++)
                for (int k = 0; k < n; k++)
                {
                    int m = (k + 1) % n;
                    // the upper ring is turned by half a corner
                    Vector3 a = ring[i, k], b = ring[i, m];
                    if (i % 2 == 0)
                    {
                        Side(i, a, ring[i + 1, k], b);
                        Side(i, b, ring[i + 1, k], ring[i + 1, m]);
                    }
                    else
                    {
                        Side(i, a, ring[i + 1, m], b);
                        Side(i, a, ring[i + 1, k], ring[i + 1, m]);
                    }
                }
            for (int k = 0; k < n; k++)
                Side(2, ring[rings.Length - 1, k], tip, ring[rings.Length - 1, (k + 1) % n]);
        }
    }
}
