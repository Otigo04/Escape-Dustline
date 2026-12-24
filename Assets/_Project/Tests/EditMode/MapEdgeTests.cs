using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class MapEdgeTests
    {
        static bool Covers(MapEdge.Piece p, Vector2 at, float by)
        {
            Vector2 local = at - p.At;
            bool along = Mathf.Abs(Mathf.Sin(p.Yaw * Mathf.Deg2Rad)) < 0.7f;
            float s = along ? local.x : local.y, d = along ? local.y : local.x;
            return Mathf.Abs(s) <= p.Wide + by && Mathf.Abs(d) <= p.Deep + by;
        }

        // Where the player is stopped by the edge there is something to see, right before him.
        [Test]
        public void Edge_ShowsSomethingWhereverItBlocks()
        {
            foreach (MapEdges.Course c in MapEdges.All)
                Closed(c);
        }

        static void Closed(MapEdges.Course c)
        {
            List<MapEdge.Piece> row = MapEdge.Row(c.HalfX, c.HalfZ, c.KindAt, c.Seed);
            var open = new List<string>();
            foreach (var (along, outward) in new[] { (Vector2.right, Vector2.up), (Vector2.right, Vector2.down), (Vector2.up, Vector2.right), (Vector2.up, Vector2.left) })
            {
                float half = along.x > 0f ? c.HalfX : c.HalfZ, edge = along.x > 0f ? c.HalfZ : c.HalfX;
                for (float s = -half + 0.4f; s < half - 0.4f; s += 0.25f)
                {
                    Vector2 at = outward * edge + along * s;
                    // rails, water and fences: next to them a piece may end a little earlier
                    if (new[] { -0.6f, 0f, 0.6f }.Any(o => c.KindAt(outward * (edge + 0.5f) + along * (s + o)) == MapEdge.Kind.None))
                        continue;
                    if (!row.Any(p => !p.Behind && Covers(p, at, 0.12f)))
                        open.Add($"{at.x:0.0} {at.y:0.0}");
                }
            }
            Assert.IsEmpty(open, c.Scene + " " + string.Join(", ", open.Take(12)));
        }

        // Nothing reaches into the ground the player can stand on, and on the side of the camera nothing hides him.
        [Test]
        public void Edge_StaysOutsideAndLowBeforeTheCamera()
        {
            foreach (MapEdges.Course c in MapEdges.All)
                foreach (MapEdge.Piece piece in MapEdge.Row(c.HalfX, c.HalfZ, c.KindAt, c.Seed))
                {
                    var corners = new[] { new List<Vector3>(), new List<Vector3>(), new List<Vector3>() };
                    MapEdge.Shape(piece, corners);
                    foreach (Vector3 p in corners.SelectMany(l => l))
                    {
                        float inside = Mathf.Min(c.HalfX - Mathf.Abs(p.x), c.HalfZ - Mathf.Abs(p.z));
                        Assert.Less(inside, 0.3f, $"{c.Scene} {piece.Kind} at {piece.At}");
                        if (piece.At.x < -c.HalfX || piece.At.y < -c.HalfZ)
                            Assert.LessOrEqual(p.y, MapEdge.HighSide * 1.3f + 0.01f);
                        if ((piece.At.x < -c.HalfX || piece.At.y < -c.HalfZ) && !piece.Behind && piece.At.x < c.HalfX && piece.At.y < c.HalfZ)
                            Assert.LessOrEqual(p.y, MapEdge.LowSide + 0.01f, $"{c.Scene} at {piece.At}");
                    }
                }
        }

        [Test]
        public void Shapes_LookOutward()
        {
            foreach (MapEdge.Kind kind in new[] { MapEdge.Kind.Bush, MapEdge.Kind.Rock, MapEdge.Kind.Barrier })
            {
                var piece = new MapEdge.Piece(kind, new Vector2(3f, -2f), 90f, 0.8f, 0.6f, 1f, 5, false);
                var corners = new[] { new List<Vector3>(), new List<Vector3>(), new List<Vector3>() };
                MapEdge.Shape(piece, corners);
                var middle = new Vector3(3f, 0.4f, -2f);
                int wrong = 0, all = 0;
                foreach (List<Vector3> list in corners)
                    for (int i = 0; i < list.Count; i += 3)
                    {
                        Vector3 n = Vector3.Cross(list[i + 1] - list[i], list[i + 2] - list[i]);
                        all++;
                        if (Vector3.Dot(n, (list[i] + list[i + 1] + list[i + 2]) / 3f - middle) <= 0f)
                            wrong++;
                    }
                Assert.AreEqual(0, wrong, $"{kind}: {wrong} of {all} look inward");
            }
        }
    }
}
