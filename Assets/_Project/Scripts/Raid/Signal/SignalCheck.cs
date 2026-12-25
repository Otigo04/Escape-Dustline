using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dustline.Raid
{
    // Is the layout of Signal Mountain sound? Used by the builder, the tests and tools/signal/dump.sh.
    public static class SignalCheck
    {
        public static List<string> Problems()
        {
            var found = new List<string>();
            foreach (SuburbsLayout.Road road in SignalLayout.Roads)
                Way(road, found);
            foreach (SignalLayout.Building b in SignalLayout.Buildings)
                Stand(b, found);
            foreach (SignalLayout.Yard y in SignalLayout.Yards)
                for (int i = 0; i < 24; i++)
                {
                    Vector2 p = y.Center + new Vector2(Mathf.Cos(i * Mathf.PI / 12f) * y.Radius.x, Mathf.Sin(i * Mathf.PI / 12f) * y.Radius.y);
                    if (Mathf.Abs(SignalPlan.GroundAt(p.x, p.y) - SignalPlan.GroundAt(y.Center.x, y.Center.y)) > 0.01f)
                    {
                        found.Add($"the yard at {y.Center} is not level at {p}");
                        break;
                    }
                }
            Things(found);
            Ground(found);
            return found;
        }

        // A way stays on its level over its whole width, inside the map and out of the houses, and never just ends.
        static void Way(SuburbsLayout.Road road, List<string> found)
        {
            road.Sample(0f, out Vector2 first, out _);
            float level = SignalPlan.GroundAt(Inside(first).x, Inside(first).y);
            for (float d = 0f; d <= road.Length; d += 1f)
            {
                road.Sample(d, out Vector2 at, out Vector2 way);
                foreach (float side in new[] { -1f, 0f, 1f })
                {
                    Vector2 p = at + new Vector2(way.y, -way.x) * (side * road.HalfWidth);
                    // its corners may touch the ramp it comes from
                    if (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) > SignalPlan.Half || side != 0f && (d < road.Width || d > road.Length - road.Width))
                        continue;
                    if (Mathf.Abs(SignalPlan.GroundAt(p.x, p.y) - level) > 0.3f)
                    {
                        found.Add($"way {road.Id} leaves its level at {p}");
                        return;
                    }
                    foreach (SignalLayout.Building b in SignalLayout.Buildings)
                        if (side == 0f && b.Covers(0f).Contains(p) && d > 2f && d < road.Length - 2f)
                        {
                            found.Add($"way {road.Id} runs through {b.Id} at {p}");
                            return;
                        }
                }
            }
            foreach (float d in new[] { 0f, road.Length })
            {
                road.Sample(d, out Vector2 end, out _);
                bool leaves = Mathf.Max(Mathf.Abs(end.x), Mathf.Abs(end.y)) > SignalPlan.Half;
                bool ramp = SignalPlan.Ramps.Any(r => Near(r.At(0f), end) || Near(r.At(SignalPlan.Ramp.Length), end));
                bool place = SignalPlan.Places.Any(p => Vector2.Distance(p.Center, end) < p.Radius + 1f);
                bool joins = SignalLayout.Roads.Any(r => r != road && r.DistanceTo(end) < r.HalfWidth + 0.5f);
                bool bridge = Vector2.Distance(end, SignalLayout.BridgeFrom) < 2.5f || Vector2.Distance(end, SignalLayout.BridgeTo) < 2.5f;
                if (!leaves && !ramp && !place && !joins && !bridge)
                    found.Add($"way {road.Id} just ends at {end}");
            }
        }

        static bool Near(Vector3 a, Vector2 b) => Vector2.Distance(new Vector2(a.x, a.z), b) < 2.5f;

        static Vector2 Inside(Vector2 p) => new Vector2(Mathf.Clamp(p.x, -SignalPlan.Half, SignalPlan.Half), Mathf.Clamp(p.y, -SignalPlan.Half, SignalPlan.Half));

        static void Stand(SignalLayout.Building b, List<string> found)
        {
            Rect covers = b.Covers(0f);
            float ground = b.Position.y;
            for (int i = 0; i <= 8; i++)
                for (int k = 0; k <= 8; k++)
                {
                    float x = Mathf.Lerp(covers.xMin, covers.xMax, i / 8f), z = Mathf.Lerp(covers.yMin, covers.yMax, k / 8f);
                    if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) > SignalPlan.Half || Mathf.Abs(SignalPlan.GroundAt(x, z) - ground) > 0.01f)
                    {
                        found.Add($"{b.Id} does not stand level at {x:0.0}, {z:0.0}");
                        i = k = 9;
                    }
                }
            foreach (SignalLayout.Building other in SignalLayout.Buildings)
                if (string.CompareOrdinal(b.Id, other.Id) < 0 && covers.Overlaps(other.Covers(0f)))
                    found.Add($"{b.Id} and {other.Id} stand in each other");
        }

        // What is placed by hand stands on the level of its middle, not in the walls and not in the way.
        static void Things(List<string> found)
        {
            foreach (SignalLayout.Spot s in SignalLayout.Props)
            {
                if (!SignalKit.Sizes.TryGetValue(s.Piece, out Vector3 size))
                {
                    found.Add("no piece " + s.Piece);
                    continue;
                }
                if (s.Piece == "Bridge" || s.Piece == "BridgeHead" || s.Piece == "Jetty" || s.Lift != 0f)
                    continue;
                float ground = SignalPlan.GroundAt(s.X, s.Z);
                float yaw = s.Yaw * Mathf.Deg2Rad;
                Vector2 right = new Vector2(Mathf.Cos(yaw), -Mathf.Sin(yaw)) * (size.x * s.Scale * 0.46f), ahead = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw)) * (size.z * s.Scale * 0.46f);
                string where = $"{s.Piece} at {s.X}, {s.Z}";
                var corners = new List<Vector2>();
                foreach (float a in new[] { -1f, 0f, 1f })
                    foreach (float b in new[] { -1f, 0f, 1f })
                        corners.Add(new Vector2(s.X, s.Z) + right * a + ahead * b);
                if (corners.Any(c => Mathf.Max(Mathf.Abs(c.x), Mathf.Abs(c.y)) > SignalPlan.Half))
                    found.Add(where + " stands outside");
                else if (corners.Any(c => Mathf.Abs(SignalPlan.GroundAt(c.x, c.y) - ground) > 0.01f))
                    found.Add(where + " stands on a border or a ramp");
                else if (corners.Any(c => SignalGround.ToBorder(c) is < 0f and > -1.9f))
                    found.Add(where + " stands in a face");
                if (SignalLayout.LakeShare(s.X, s.Z) < 1.02f)
                    found.Add(where + " stands in the lake");
                foreach (SignalLayout.Building b in SignalLayout.Buildings)
                {
                    int inside = corners.Count(c => (b.Enterable ? Room(b) : b.Covers(-0.3f)).Contains(c));
                    bool touches = corners.Any(c => (b.Enterable ? b.Walls : b.Covers(-0.3f)).Contains(c));
                    // the discs of the great dish and of the mast hang high up
                    if (touches && (!b.Enterable || inside < corners.Count) && b.Id != "west_dish")
                        found.Add($"{where} stands in the walls of {b.Id}");
                }
                bool thin = s.Piece == "Flags" || s.Piece == "RadioLine";
                if (!thin)
                    foreach (SuburbsLayout.Road road in SignalLayout.Roads)
                        if (corners.Any(c => road.DistanceTo(c) < road.HalfWidth - 0.4f) && s.Piece != "Barrier")
                        {
                            found.Add($"{where} stands on {road.Id}");
                            break;
                        }
            }
        }

        static Rect Room(SignalLayout.Building b)
        {
            const float Wall = 0.24f;
            return new Rect(b.Walls.x + Wall, b.Walls.y + Wall, b.Walls.width - Wall * 2f, b.Walls.height - Wall * 2f);
        }

        // The levels leave no hole and do not overlap: together with ramps and lake they are as large as the map.
        static void Ground(List<string> found)
        {
            float sum = Enumerable.Range(0, SignalPlan.Levels).Sum(i => Area(SignalGround.Level(i)));
            float want = 4f * SignalPlan.Half * SignalPlan.Half - SignalLayout.LakeBox.width * SignalLayout.LakeBox.height
                - SignalPlan.Ramps.Sum(r => r.Width * SignalPlan.Ramp.Length);
            if (Mathf.Abs(sum - want) > 2f)
                found.Add($"the ground covers {sum:0.0} instead of {want:0.0} square metres");
        }

        public static float Area(SignalGround.Surface s)
        {
            float sum = 0f;
            for (int i = 0; i < s.Triangles.Count; i += 3)
            {
                Vector3 a = s.Vertices[s.Triangles[i]], b = s.Vertices[s.Triangles[i + 1]], c = s.Vertices[s.Triangles[i + 2]];
                sum += Vector3.Cross(b - a, c - a).y * 0.5f;
            }
            return sum;
        }
    }
}
