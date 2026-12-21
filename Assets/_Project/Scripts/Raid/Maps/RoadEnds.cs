using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Where roads and paths end (Orhan, 21.12.: "Straßen und Wege enden nie einfach"). An end is fine at the map edge (the
    // road runs on into the forest), on another road or path (a junction), on a square, yard or other patch, at a door or
    // an exit, or with an explicit EndCap. Also the cap pieces and the raised-sidewalk test. Plain data, no scene.
    public static class RoadEnds
    {
        // how close an end has to come to count
        public const float EdgeReach = 1f;
        public const float JunctionSlack = 0.5f;
        public const float PlaceSlack = 1f;
        public const float DoorReach = 3.5f;
        public const float ExitReach = 4f;

        // Every end that leads nowhere, as "road start/end (x, z)". Empty when all ends are fine.
        public static List<string> OpenEnds(IList<SuburbsLayout.Road> roads, float half, IEnumerable<Rect> places,
            IEnumerable<Vector3> doors, IEnumerable<Vector3> exits)
        {
            var placeList = new List<Rect>(places);
            var doorList = new List<Vector3>(doors);
            var exitList = new List<Vector3>(exits);
            var open = new List<string>();
            foreach (SuburbsLayout.Road road in roads)
            {
                for (int e = 0; e < 2; e++)
                {
                    bool atEnd = e == 1;
                    Vector2 p = atEnd ? road.Points[road.Points.Length - 1] : road.Points[0];
                    if (road.CapAt(atEnd) != EndCap.None || AtEdge(p, half) || OnOtherRoad(road, p, roads) ||
                        InPlace(p, placeList) || Near(p, doorList, DoorReach) || Near(p, exitList, ExitReach))
                        continue;
                    open.Add($"{road.Id} {(atEnd ? "end" : "start")} ({p.x}, {p.y})");
                }
            }

            return open;
        }

        static bool AtEdge(Vector2 p, float half) => Mathf.Abs(p.x) >= half - EdgeReach || Mathf.Abs(p.y) >= half - EdgeReach;

        static bool OnOtherRoad(SuburbsLayout.Road road, Vector2 p, IList<SuburbsLayout.Road> roads)
        {
            foreach (SuburbsLayout.Road other in roads)
                if (other != road && other.DistanceTo(p) <= other.HalfWidth + JunctionSlack)
                    return true;
            return false;
        }

        static bool InPlace(Vector2 p, List<Rect> places)
        {
            foreach (Rect r in places)
                if (p.x >= r.xMin - PlaceSlack && p.x <= r.xMax + PlaceSlack && p.y >= r.yMin - PlaceSlack && p.y <= r.yMax + PlaceSlack)
                    return true;
            return false;
        }

        static bool Near(Vector2 p, List<Vector3> points, float reach)
        {
            foreach (Vector3 q in points)
                if ((new Vector2(q.x, q.z) - p).sqrMagnitude <= reach * reach)
                    return true;
            return false;
        }

        // The end point and the way out of the road there (pointing past the end).
        public static void EndOf(SuburbsLayout.Road road, bool atEnd, out Vector2 point, out Vector2 outward)
        {
            Vector2[] pts = road.Points;
            int n = pts.Length;
            point = atEnd ? pts[n - 1] : pts[0];
            outward = atEnd ? (pts[n - 1] - pts[n - 2]).normalized : (pts[0] - pts[1]).normalized;
        }

        // radius of the round asphalt end of a turning circle
        public static float TurningRadius(SuburbsLayout.Road road) => Mathf.Max(road.Width, 6f);

        // the piece a cap puts across the end, null for none or a turning circle
        public static string CapPiece(EndCap cap, bool valeria)
        {
            switch (cap)
            {
                case EndCap.Barrier: return "Roadblock";
                case EndCap.Gate: return "Gate_Garden";
                case EndCap.FieldGate: return valeria ? "Fence_Rural" : "Fence_Wood";
                default: return null;
            }
        }

        // Where the cap piece stands: on the end point, turned across the road (its width along x runs across).
        public static bool CapSpot(SuburbsLayout.Road road, bool atEnd, bool valeria, out PropSpot spot)
        {
            string piece = CapPiece(road.CapAt(atEnd), valeria);
            if (piece == null)
            {
                spot = default;
                return false;
            }

            EndOf(road, atEnd, out Vector2 point, out Vector2 outward);
            // half a meter back onto the road, so the barrier closes the way instead of standing beside its end
            Vector2 at = point - outward * 0.5f;
            spot = new PropSpot(piece, new Vector3(at.x, 0f, at.y), Mathf.Atan2(outward.x, outward.y) * Mathf.Rad2Deg);
            return true;
        }

        // every cap piece of the roads
        public static List<PropSpot> CapSpots(IEnumerable<SuburbsLayout.Road> roads, bool valeria)
        {
            var spots = new List<PropSpot>();
            foreach (SuburbsLayout.Road road in roads)
                for (int e = 0; e < 2; e++)
                    if (CapSpot(road, e == 1, valeria, out PropSpot spot))
                        spots.Add(spot);
            return spots;
        }

        // True if p lies on a raised sidewalk: beside a carriageway within its sidewalk, not on another carriageway, a
        // turning circle or a patch (where RoadMesh.Sidewalk leaves the slab out).
        public static bool OnSidewalk(IList<SuburbsLayout.Road> roads, IList<SuburbsLayout.Patch> patches, Vector2 p)
        {
            bool beside = false;
            foreach (SuburbsLayout.Road road in roads)
            {
                float d = road.DistanceTo(p);
                if (d < road.HalfWidth)
                    return false;
                if (road.HasRaisedSidewalk && d <= road.OuterHalfWidth)
                    beside = true;
            }

            if (!beside || InTurningCircle(roads, p))
                return false;
            foreach (SuburbsLayout.Patch patch in patches)
                if (patch.Area.Contains(p))
                    return false;
            return true;
        }

        public static bool InTurningCircle(IList<SuburbsLayout.Road> roads, Vector2 p)
        {
            foreach (SuburbsLayout.Road road in roads)
                for (int e = 0; e < 2; e++)
                {
                    if (road.CapAt(e == 1) != EndCap.TurningCircle)
                        continue;
                    EndOf(road, e == 1, out Vector2 point, out _);
                    if ((p - point).sqrMagnitude <= TurningRadius(road) * TurningRadius(road))
                        return true;
                }
            return false;
        }
    }
}
