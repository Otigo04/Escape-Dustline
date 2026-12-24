using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Fences, garden walls and hedges out of single pieces. A piece brings a post on both of its ends, so two neighbours share
    // the place of a post: a run is divided by the distance from post to post, not by the width of the piece, and every piece
    // is stretched to fit (PropSpot.Stretch). Then nothing stands apart, whatever the length of the run, and two runs that
    // begin at the same point meet at one corner post. Wider gaps are gates and breaches and stay.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class FenceRun
    {
        // From the outer post to the outer post of a piece as it was modelled (tools/blender/kit2/street.py, plants.py, forest and
        // quarry props.py). Rails and cables of the last two run to the very end, walls and hedges grow into each other a little.
        static readonly Dictionary<string, float> spans = new Dictionary<string, float>
        {
            { "Fence_Wire", 1.92f }, { "Fence_Wood", 1.88f }, { "Fence_Rural", 2.8f }, { "Forest_Fence", 2.98f }, { "Quarry_Fence", 3.98f },
            { "Wall_Garden", 1.98f }, { "Wall_Stone", 1.94f }, { "Hedge", 1.86f },
        };

        // Two ends closer than this belong together. The player (0.76 m) does not fit through.
        public const float Reach = 0.75f;
        // so far off a post still covers the joint
        public const float Touch = 0.06f;
        // a piece is not drawn out further than this
        const float LongestStretch = 1.45f, ShortestStretch = 0.35f;

        public static bool IsLine(string piece) => spans.ContainsKey(piece);

        public static float Span(string piece) => spans[piece];

        // One piece from post to post.
        public static PropSpot Piece(string piece, Vector2 from, Vector2 to, float height = 0f)
        {
            Vector2 way = to - from, middle = (from + to) * 0.5f;
            return new PropSpot(piece, new Vector3(middle.x, height, middle.y), Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg + 90f, way.magnitude / spans[piece]);
        }

        // A run from one end post to the other. width: of the piece in the kit, it decides how many there are.
        public static void Lay(List<PropSpot> spots, string piece, float width, Vector2 from, Vector2 to, System.Func<Vector2, Vector3> ground = null)
        {
            int n = CountOf(piece, width, Vector2.Distance(from, to));
            for (int i = 0; i < n; i++)
            {
                PropSpot spot = Piece(piece, Vector2.Lerp(from, to, i / (float)n), Vector2.Lerp(from, to, (i + 1f) / n));
                spots.Add(ground == null ? spot : new PropSpot(piece, ground(new Vector2(spot.Position.x, spot.Position.z)), spot.Yaw, spot.Stretch));
            }
        }

        static int CountOf(string piece, float width, float length)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(length / width));
            return length / n / spans[piece] > 1.25f ? n + 1 : n;
        }

        // The two end posts of a piece.
        public static void Ends(in PropSpot spot, out Vector2 a, out Vector2 b)
        {
            Vector2 middle = Flat(spot.Position), half = Along(spot.Yaw) * (spans[spot.Piece] * spot.Stretch * 0.5f);
            a = middle - half;
            b = middle + half;
        }

        // Pulls ends that nearly meet onto each other: corners of two runs, pieces placed by hand beside a run, neighbours that
        // stand a little further in. Gates are wider than Reach.
        public static void Join(List<PropSpot> spots)
        {
            var lines = new List<int>();
            for (int i = 0; i < spots.Count; i++)
                if (IsLine(spots[i].Piece))
                    lines.Add(i);

            for (int round = 0; round < 3; round++)
                foreach (int i in lines)
                    for (int side = 0; side < 2; side++)
                    {
                        if (!Loose(spots, lines, i, side, out int other, out Vector2 meet))
                            continue;
                        // the other end comes along if nothing hangs on it yet, else only this one goes there
                        Ends(spots[other], out Vector2 a, out Vector2 b);
                        int theirs = Vector2.Distance(a, meet) < Vector2.Distance(b, meet) ? 0 : 1;
                        Vector2 end = theirs == 0 ? a : b;
                        if (Vector2.Distance(end, meet) > 0.001f && Vector2.Distance(end, meet) <= Reach && !HasNeighbour(spots, lines, other, end))
                            Move(spots, other, theirs, meet);
                        Move(spots, i, side, meet);
                    }
        }

        // The places where a piece ends just short of another one, for the tests.
        public static List<string> Gaps(List<PropSpot> spots)
        {
            var lines = new List<int>();
            for (int i = 0; i < spots.Count; i++)
                if (IsLine(spots[i].Piece))
                    lines.Add(i);
            var gaps = new List<string>();
            foreach (int i in lines)
                for (int side = 0; side < 2; side++)
                    if (Loose(spots, lines, i, side, out int other, out _))
                    {
                        Ends(spots[i], out Vector2 a, out Vector2 b);
                        Vector2 end = side == 0 ? a : b;
                        gaps.Add(System.FormattableString.Invariant($"{spots[i].Piece} ends at ({end.x:0.00}, {end.y:0.00}), {FromPiece(end, spots[other], out _):0.00} m short of {spots[other].Piece} at ({spots[other].Position.x:0.0}, {spots[other].Position.z:0.0})"));
                    }
            return gaps;
        }

        // True if this end stands alone although another piece is right beside it. meet: where the two should come together.
        static bool Loose(List<PropSpot> spots, List<int> lines, int index, int side, out int other, out Vector2 meet)
        {
            Ends(spots[index], out Vector2 a, out Vector2 b);
            Vector2 end = side == 0 ? a : b, back = side == 0 ? b : a;
            other = -1;
            meet = end;
            float best = Reach;
            Vector2 near = end;
            foreach (int k in lines)
            {
                if (k == index)
                    continue;
                float d = FromPiece(end, spots[k], out Vector2 at);
                if (d <= Touch)
                    return false;
                if (d >= best)
                    continue;
                best = d;
                other = k;
                near = at;
            }
            if (other < 0)
                return false;

            Ends(spots[other], out Vector2 p, out Vector2 q);
            Vector2 post = Vector2.Distance(p, end) < Vector2.Distance(q, end) ? p : q;
            bool atPost = Vector2.Distance(post, end) <= Reach;
            // two that run into the same direction meet at a post, a corner where the lines cross
            if (Cross(end, back, p, q, out Vector2 crossing) && Vector2.Distance(crossing, end) <= Reach && FromPiece(crossing, spots[other], out _) <= Reach)
                meet = crossing;
            else
                meet = atPost ? post : near;
            // the post at the end of another run stays where it is
            if (atPost && Vector2.Distance(post, meet) <= Reach && HasNeighbour(spots, lines, other, post, index))
                meet = Vector2.Distance(post, meet) < 0.35f || FromPiece(meet, spots[other], out _) > Touch ? post : meet;
            return true;
        }

        static bool HasNeighbour(List<PropSpot> spots, List<int> lines, int index, Vector2 end, int except = -1)
        {
            foreach (int k in lines)
                if (k != index && k != except && FromPiece(end, spots[k], out _) <= Touch)
                    return true;
            return false;
        }

        static void Move(List<PropSpot> spots, int index, int side, Vector2 to)
        {
            PropSpot spot = spots[index];
            Ends(spot, out Vector2 a, out Vector2 b);
            PropSpot moved = side == 0 ? Piece(spot.Piece, to, b, spot.Position.y) : Piece(spot.Piece, a, to, spot.Position.y);
            if (moved.Stretch <= LongestStretch && moved.Stretch >= ShortestStretch)
                spots[index] = moved;
        }

        // from a point to the line between the end posts
        static float FromPiece(Vector2 p, in PropSpot spot, out Vector2 at)
        {
            Ends(spot, out Vector2 a, out Vector2 b);
            Vector2 way = b - a;
            at = a + way * Mathf.Clamp01(Vector2.Dot(p - a, way) / way.sqrMagnitude);
            return Vector2.Distance(p, at);
        }

        // where two lines cross; false if they run (nearly) the same way
        static bool Cross(Vector2 a, Vector2 b, Vector2 p, Vector2 q, out Vector2 at)
        {
            Vector2 r = b - a, s = q - p;
            float turn = r.x * s.y - r.y * s.x;
            at = a;
            if (Mathf.Abs(turn) < 0.35f * r.magnitude * s.magnitude)
                return false;
            at = a + r * (((p.x - a.x) * s.y - (p.y - a.y) * s.x) / turn);
            return true;
        }

        static Vector2 Along(float yaw)
        {
            float a = yaw * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a), -Mathf.Sin(a));
        }

        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.z);
    }
}
