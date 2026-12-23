using System.Collections.Generic;
using UnityEngine;
using Layout = Dustline.Raid.CheckpointLayout;

namespace Dustline.Raid
{
    // The dirt tracks of Checkpoint Zero as geometry: every safe path of the strip and every unpaved way of the layout is one
    // band from end to end, with trodden earth, footprints, white stones and grass along it. New ones in the layout come in by
    // themselves. No end is just an end: it joins another track, runs to the asphalt, into a door, off the map, or is lost in
    // the grass. CheckpointBuilder.Tracks lays it down; nothing here is walked on or in the way.
    // What lies on each other has one colour and one height per layer, so junctions need no seam.
    public static class CheckpointTracks
    {
        public enum End
        {
            Track, Paved, Door, Outside, Water,
            // gets narrower and is gone
            Fade
        }

        public enum Part { Soil, Mud, Print, Stone, Stake, Rag, Grass, GrassLight }

        public sealed class Track
        {
            public string Id;
            public bool Strip;
            // width of the worn ground, half widths of the earth and of the lighter lanes in it
            public float Width, Soil, Mud;
            // meters from the middle to each lane, 0: a single one, where people walk
            public float Lane;
            public Vector2[] Plan, Line;
            public End From, To;
            public int Seed;

            public float Distance(Vector2 p) => (TrackMesh.Nearest(Line, p) - p).magnitude;
        }

        // a thing that stands on or beside a track: three corners per triangle
        public sealed class Pile
        {
            public readonly List<Vector3> Corners = new List<Vector3>();
            public int Triangles => Corners.Count / 3;
        }

        const float FadeMeters = 3.8f, JoinReach = 1.3f, PavedReach = 4f, DoorReach = 4.5f, Stub = 5f;
        // from where nobody looks closely any more
        const float DetailX = 133f, DetailZ = 84f;
        // all tracks together stay below this; the more of them there are, the thinner lies what decorates them
        public const int MostTriangles = 25000;
        const float FullDetail = 800f;

        static bool Paved(Layout.GroundKind kind) =>
            kind == Layout.GroundKind.Road || kind == Layout.GroundKind.Concrete || kind == Layout.GroundKind.Cobbles || kind == Layout.GroundKind.Paving || kind == Layout.GroundKind.Quay;

        // the paved way of the far side this place lies on
        static SuburbsLayout.Road StreetAt(Vector2 p, float margin)
        {
            foreach (SuburbsLayout.Road way in Layout.Ways)
                if (way.Kind != RoadKind.Path && way.DistanceTo(p) < way.HalfWidth + margin)
                    return way;
            return null;
        }

        static bool OnPaved(Vector2 p, float margin = 0f) => Paved(Layout.GroundAt(p)) || StreetAt(p, margin) != null;

        // ----- the lines -----

        public static List<Track> All()
        {
            var all = new List<Track>();
            void Add(string id, bool strip, float width, Vector2[] plan, End? from = null, End? to = null)
            {
                // a cart has two wheels, a narrow way is for feet
                bool cart = !strip && width > 3.2f;
                int seed = 17;
                foreach (char c in id)
                    seed = unchecked(seed * 31 + c);
                all.Add(new Track
                {
                    Id = id, Strip = strip, Width = width, Soil = cart ? width * 0.36f : 0.8f, Mud = cart ? 0.3f : 0.42f, Lane = cart ? width * 0.19f : 0f,
                    Plan = plan, Line = TrackMesh.Curve(plan), From = from ?? End.Fade, To = to ?? End.Fade, Seed = seed & 0xFFFF
                });
            }

            foreach (Layout.SafePath path in Layout.SafePaths)
                Add(path.Id, true, path.Width, path.Points);
            foreach (SuburbsLayout.Road way in Layout.Ways)
                if (way.Kind == RoadKind.Path)
                    Add(way.Id, false, way.Width, way.Points);
            int planned = all.Count;

            // The last meters the plan leaves out. Out of the wall: from the door, the rubble, or the end of the belt.
            foreach (CheckpointPlan.Passage p in CheckpointPlan.Passages)
                if (p.Kind != CheckpointPlan.PassageKind.Gate)
                    Spur("from_" + p.Id, new Vector2(p.Kind == CheckpointPlan.PassageKind.Belt ? CheckpointPlan.ApronEast + 1f : CheckpointPlan.WallEast + 0.3f, p.Z), End.Door);
            // down to the water: the raft and the pier
            Spur("to_raft", new Vector2(CheckpointPlan.RiverWest - 0.3f, CheckpointPlan.RaftWest.z), End.Water);
            foreach (Layout.Prop pier in Layout.Piers)
                if (pier.X < CheckpointPlan.ZeroLineX)
                    Spur("to_pier", new Vector2(CheckpointPlan.RiverWest - 0.3f, pier.Z), End.Water);

            void Spur(string id, Vector2 at, End end)
            {
                Track next = null;
                for (int i = 0; i < planned; i++)
                    if (all[i].Strip && (next == null || all[i].Distance(at) < next.Distance(at)))
                        next = all[i];
                if (next != null && next.Distance(at) < 14f)
                    Add(id, true, 3f, new[] { at, TrackMesh.Nearest(next.Line, at) }, end);
            }

            // each end against the lines as they are planned, then all of them at once
            var plans = new List<Vector2[]>();
            foreach (Track track in all)
            {
                var plan = new List<Vector2>(track.Plan);
                if (track.From == End.Fade)
                    track.From = Settle(track, plan, all);
                plan.Reverse();
                track.To = Settle(track, plan, all);
                plan.Reverse();
                plans.Add(plan.ToArray());
            }
            // where another track turns off just before the end, the way goes round that corner and leaves no stub
            for (int i = 0; i < all.Count; i++)
                foreach (bool first in new[] { true, false })
                {
                    if ((first ? all[i].From : all[i].To) != End.Fade)
                        continue;
                    var plan = new List<Vector2>(plans[i]);
                    if (!first)
                        plan.Reverse();
                    for (int k = 0; k < all.Count; k++)
                        foreach (Vector2 p in new[] { all[k].From == End.Track ? plans[k][0] : plan[0], all[k].To == End.Track ? plans[k][plans[k].Length - 1] : plan[0] })
                            if (k != i && p != plan[0] && (p - plan[0]).magnitude < Stub && (TrackMesh.Nearest(new[] { plan[0], plan[1] }, p) - p).magnitude < 0.9f)
                            {
                                plan[0] = p;
                                if (first)
                                    all[i].From = End.Track;
                                else
                                    all[i].To = End.Track;
                            }
                    if (!first)
                        plan.Reverse();
                    plans[i] = plan.ToArray();
                }
            for (int i = 0; i < all.Count; i++)
            {
                all[i].Plan = plans[i];
                all[i].Line = TrackMesh.Curve(plans[i]);
            }
            return all;
        }

        // Where the first point of the plan leads; moves it there.
        static End Settle(Track track, List<Vector2> plan, List<Track> all)
        {
            Vector2 at = plan[0], way = (at - plan[1]).normalized;
            foreach (Track other in all)
                if (other != track && other.Distance(at) < JoinReach)
                {
                    // onto its middle, or onto the nearer lane of a cart track
                    Vector2 middle = TrackMesh.Nearest(other.Line, at);
                    plan[0] = middle + (plan[1] - middle).normalized * other.Lane;
                    return End.Track;
                }
            if (Mathf.Abs(at.x) >= Layout.OutsideX - 1f || Mathf.Abs(at.y) >= Layout.OutsideZ - 1f)
                return End.Outside;
            for (float d = 0f; d <= PavedReach; d += 0.1f)
            {
                Vector2 p = at + way * d;
                // below the paving, up to its middle
                if (StreetAt(p, 0f) is SuburbsLayout.Road street)
                {
                    plan[0] = TrackMesh.Nearest(street.Points, p);
                    return End.Paved;
                }
                if (Paved(Layout.GroundAt(p)))
                {
                    // far enough that a slanting end is cut off as a whole
                    plan[0] = at + way * (d + track.Width);
                    return End.Paved;
                }
            }
            // a door, a wreck, the tower: straight on, or the last meters to its side
            for (float d = 0f; d <= DoorReach; d += 0.1f)
                if (Standing(at + way * d, 0f, out _))
                {
                    if (d > 0f)
                        plan[0] = at + way * (d + 0.5f);
                    return End.Door;
                }
            if (Standing(at, DoorReach, out Vector2 near))
            {
                plan.Insert(0, near + (near - at).normalized * 0.5f);
                return End.Door;
            }
            if (track.Strip && Mathf.Abs(at.y) > 70f && way.y * at.y > 0f && Mathf.Abs(way.y) > 0.8f)
            {
                // the guards went on before there was a wire
                plan.Insert(0, new Vector2(at.x + way.x * 3f, Mathf.Sign(at.y) * Layout.OutsideZ));
                return End.Outside;
            }
            return End.Fade;
        }

        // Something built within reach of p, and its nearest point.
        static bool Standing(Vector2 p, float reach, out Vector2 near)
        {
            near = p;
            float best = reach + 0.001f;
            foreach (Layout.Landmark m in Layout.Landmarks)
            {
                Vector2 middle = Layout.Flat(m.Center), q;
                if (m.Id == "eye")
                    q = middle + Vector2.ClampMagnitude(p - middle, CheckpointPlan.EyeRadius);
                else
                {
                    Vector2 own = Layout.Turn(p - middle, -m.Yaw);
                    q = middle + Layout.Turn(new Vector2(Mathf.Clamp(own.x, -m.Size.x * 0.5f, m.Size.x * 0.5f), Mathf.Clamp(own.y, -m.Size.y * 0.5f, m.Size.y * 0.5f)), m.Yaw);
                }
                if ((q - p).magnitude < best)
                {
                    best = (q - p).magnitude;
                    near = q;
                }
            }
            return best <= reach;
        }

        // ----- the bands -----

        // wide at a junction, narrow where it gets lost: over is how much of the fade a layer sees
        static float Widen(Track track, float from, float to, float over)
        {
            float One(End end, float d)
            {
                if (end == End.Track)
                    return 1f + 0.35f * Square(1f - d / 2.4f);
                if (end == End.Fade)
                    return Mathf.Clamp01((d - (1f - over) * FadeMeters) / (over * FadeMeters));
                return 1f;
            }
            return One(track.From, from) * One(track.To, to);
        }

        static float Square(float x) => x <= 0f ? 0f : x * x;

        static float Rough(int seed, float at)
        {
            int i = Mathf.FloorToInt(at);
            return Mathf.Lerp(TrackMesh.Chance(seed, i), TrackMesh.Chance(seed, i + 1), at - i) * 2f - 1f;
        }

        static Vector2[] Corners(Rect r) => new[] { r.min, new Vector2(r.xMax, r.yMin), r.max, new Vector2(r.xMin, r.yMax) };

        // what no earth lies on
        static List<Vector2[]> PavedAreas()
        {
            var holes = new List<Vector2[]>();
            foreach (Layout.GroundArea area in Layout.Ground)
                if (Paved(area.Kind))
                    holes.Add(Corners(area.Area));
            return holes;
        }

        static void Lay(TrackMesh.Surface into, Track track, float middle, float half, float rough, float over, float sway, int layer, IList<Vector2[]> holes)
        {
            Vector2[] line = track.Line;
            int n = line.Length;
            float length = TrackMesh.Length(line), step = length / (n - 1);
            var left = new float[n];
            var right = new float[n];
            for (int i = 0; i < n; i++)
            {
                float from = i * step, wide = Widen(track, from, length - from, over);
                // at a junction the edges run straight into the other track
                float mid = middle + sway * Mathf.Sin(from * 1.6f + track.Seed);
                left[i] = mid + Mathf.Max(0f, half * wide + rough * Rough(track.Seed + layer, i) * Mathf.Min(1f, wide));
                right[i] = mid - Mathf.Max(0f, half * wide + rough * Rough(track.Seed + layer + 7, i) * Mathf.Min(1f, wide));
            }
            TrackMesh.Band(into, line, left, right, holes);
            // a round end lies below the other track and fills the corner where two ends meet
            foreach (bool first in new[] { true, false })
                if ((first ? track.From : track.To) == End.Track)
                {
                    var disc = new TrackMesh.Surface();
                    disc.Disc(line[first ? 0 : n - 1], half * 0.96f, 10);
                    for (int i = 0; i < disc.Corners.Count; i += 3)
                        TrackMesh.Cut(into, new[] { disc.Corners[i], disc.Corners[i + 1], disc.Corners[i + 2] }, holes, 0);
                }
        }

        // The worn ground below the tracks: flattened grass in the strip, bare earth in the camp and on the far side.
        public static TrackMesh.Surface Worn(List<Track> all, bool strip)
        {
            var surface = new TrackMesh.Surface();
            List<Vector2[]> holes = PavedAreas();
            if (strip)
                foreach (Layout.GroundArea area in Layout.Ground)
                    // no grass to flatten
                    if (area.Kind == Layout.GroundKind.Mud || area.Kind == Layout.GroundKind.Bank)
                        holes.Add(Corners(area.Area));
            foreach (Track track in all)
                if (track.Strip == strip)
                    Lay(surface, track, 0f, track.Width * 0.5f, 0.2f, 1f, 0f, 1, holes);
            return surface;
        }

        // The layers of the tracks themselves, from below: dark earth, lighter trodden lanes, footprints.
        public static Dictionary<Part, TrackMesh.Surface> Flat(List<Track> all)
        {
            var parts = new Dictionary<Part, TrackMesh.Surface> { { Part.Soil, new TrackMesh.Surface() }, { Part.Mud, new TrackMesh.Surface() }, { Part.Print, new TrackMesh.Surface() } };
            List<Vector2[]> paved = PavedAreas();
            float thin = Thin(all);
            for (int t = 0; t < all.Count; t++)
            {
                Track track = all[t];
                Lay(parts[Part.Soil], track, 0f, track.Soil, 0.16f, 0.82f, 0f, 20, paved);
                foreach (float lane in track.Lane > 0f ? new[] { -track.Lane, track.Lane } : new[] { 0f })
                    Lay(parts[Part.Mud], track, lane, track.Mud, 0.11f, 0.62f, track.Lane > 0f ? 0.06f : 0.12f, lane > 0f ? 40 : 60, paved);

                // boots, one way only
                float length = TrackMesh.Length(track.Line);
                int k = 0;
                for (float d = 0.5f; d < length - 0.3f; d += 0.62f * thin, k++)
                {
                    Vector2 at = At(track.Line, d, out Vector2 way), side = new Vector2(-way.y, way.x);
                    if (Mathf.Min(track.From == End.Fade ? d : 99f, track.To == End.Fade ? length - d : 99f) < FadeMeters * 0.6f || Far(at) || TrackMesh.Chance(track.Seed + 90, k) < 0.08f)
                        continue;
                    at += side * (0.12f * Mathf.Sin(d * 1.6f + track.Seed) + (k % 2 == 0 ? 0.13f : -0.13f) + 0.03f * Rough(track.Seed + 91, k));
                    if (OnPaved(at + way * 0.17f) || OnPaved(at - way * 0.17f) || OnEarlier(all, t, at, 0.3f))
                        continue;
                    TrackMesh.Surface prints = parts[Part.Print];
                    prints.Fan(new[] { at + way * 0.02f - side * 0.05f, at + way * 0.02f + side * 0.05f, at + way * 0.16f + side * 0.035f, at + way * 0.16f - side * 0.035f });
                    prints.Fan(new[] { at - way * 0.1f - side * 0.045f, at - way * 0.1f + side * 0.045f, at - way * 0.02f + side * 0.045f, at - way * 0.02f - side * 0.045f });
                }
            }
            return parts;
        }

        static bool Far(Vector2 p) => Mathf.Abs(p.x) > DetailX || Mathf.Abs(p.y) > DetailZ;

        // the earth of a track that came before this one
        static bool OnEarlier(List<Track> all, int before, Vector2 p, float margin)
        {
            for (int i = 0; i < before; i++)
                if (all[i].Distance(p) < all[i].Soil + margin)
                    return true;
            return false;
        }

        static float Thin(List<Track> all)
        {
            float length = 0f;
            foreach (Track track in all)
                for (int i = 1; i < track.Line.Length; i++)
                    if (!Far(track.Line[i]))
                        length += (track.Line[i] - track.Line[i - 1]).magnitude;
            return Mathf.Max(1f, length / FullDetail);
        }

        static Vector2 At(Vector2[] line, float d, out Vector2 way)
        {
            float step = TrackMesh.Length(line) / (line.Length - 1);
            int i = Mathf.Clamp(Mathf.FloorToInt(d / step), 0, line.Length - 2);
            way = (line[i + 1] - line[i]).normalized;
            return Vector2.Lerp(line[i], line[i + 1], d / step - i);
        }

        // ----- beside them -----

        // White stones on both sides, a stake with a rag now and then in the strip, tufts of grass at the edge.
        public static Dictionary<Part, Pile> Standing(List<Track> all)
        {
            var piles = new Dictionary<Part, Pile>();
            foreach (Part part in new[] { Part.Stone, Part.Stake, Part.Rag, Part.Grass, Part.GrassLight })
                piles[part] = new Pile();
            float thin = Thin(all);
            for (int t = 0; t < all.Count; t++)
            {
                Track track = all[t];
                float length = TrackMesh.Length(track.Line), edge = track.Soil + 0.14f;
                bool Free(float d, float off, out Vector2 at)
                {
                    at = At(track.Line, d, out Vector2 way) + new Vector2(-way.y, way.x) * off;
                    // before a door, on other ground and in the middle of a junction lies nothing
                    if (Far(at) || track.From != End.Fade && track.From != End.Outside && d < 0.9f || track.To != End.Fade && track.To != End.Outside && length - d < 0.9f)
                        return false;
                    if (OnPaved(at, 0.6f) || Layout.GroundAt(at) == Layout.GroundKind.Mud || Standing(at, 0.15f, out _))
                        return false;
                    for (int i = 0; i < all.Count; i++)
                        if (i != t && all[i].Distance(at) < all[i].Soil + 0.12f)
                            return false;
                    return true;
                }

                int k = 0;
                for (float d = 0.6f; d < length - 0.4f; d += (track.Strip ? 1.05f : 1.7f) * thin, k++)
                {
                    float by = 0.12f * Rough(track.Seed + 100, k), off = (k % 2 == 0 ? 1f : -1f) * (edge + 0.06f * Rough(track.Seed + 101, k));
                    // some rolled away
                    if (TrackMesh.Chance(track.Seed + 102, k) > 0.07f && Free(d + by, off, out Vector2 at))
                        Stone(piles[Part.Stone], at, 0.1f + 0.045f * TrackMesh.Chance(track.Seed + 103, k), track.Seed + k);
                }
                k = 0;
                for (float d = 1.1f; d < length - 0.4f; d += 1.5f * thin, k++)
                {
                    float off = (TrackMesh.Chance(track.Seed + 110, k) < 0.5f ? 1f : -1f) * (edge + 0.12f * Rough(track.Seed + 111, k));
                    if (Free(d + 0.5f * Rough(track.Seed + 112, k), off, out Vector2 at))
                        Tuft(piles[k % 3 == 0 ? Part.GrassLight : Part.Grass], at, track.Seed + k * 5);
                }
                if (!track.Strip)
                    continue;
                k = 0;
                for (float d = 5f; d < length - 3f; d += 13f + 5f * TrackMesh.Chance(track.Seed + 120, k), k++)
                    if (Free(d, (k % 2 == 0 ? -1f : 1f) * (edge + 0.12f), out Vector2 at))
                        Stake(piles[Part.Stake], piles[Part.Rag], at, TrackMesh.Chance(track.Seed + 121, k) * 360f);
            }
            return piles;
        }

        static void Up(Pile pile, Vector3 a, Vector3 b, Vector3 c, Vector3 from)
        {
            bool right = Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3f - from) > 0f;
            pile.Corners.Add(a);
            pile.Corners.Add(right ? b : c);
            pile.Corners.Add(right ? c : b);
        }

        // a pebble of four sides, narrower on top
        static void Stone(Pile pile, Vector2 at, float radius, int seed)
        {
            const int Sides = 4;
            var low = new Vector3[Sides];
            var high = new Vector3[Sides];
            float turn = TrackMesh.Chance(seed, 1) * 6f, tall = radius * (0.85f + 0.4f * TrackMesh.Chance(seed, 2));
            for (int i = 0; i < Sides; i++)
            {
                float a = turn + i * Mathf.PI * 2f / Sides, r = radius * (0.88f + 0.3f * TrackMesh.Chance(seed, 10 + i));
                low[i] = new Vector3(at.x + Mathf.Cos(a) * r, 0f, at.y + Mathf.Sin(a) * r * 0.85f);
                high[i] = new Vector3(at.x + Mathf.Cos(a) * r * 0.6f, tall * (0.85f + 0.3f * TrackMesh.Chance(seed, 20 + i)), at.y + Mathf.Sin(a) * r * 0.5f);
            }
            var inside = new Vector3(at.x, tall * 0.3f, at.y);
            for (int i = 0; i < Sides; i++)
            {
                int next = (i + 1) % Sides;
                Up(pile, low[i], high[i], high[next], inside);
                Up(pile, low[i], high[next], low[next], inside);
                if (i > 1)
                    Up(pile, high[0], high[i - 1], high[i], inside);
            }
        }

        // three blades, seen from both sides
        static void Tuft(Pile pile, Vector2 at, int seed)
        {
            for (int i = 0; i < 3; i++)
            {
                float a = TrackMesh.Chance(seed, i) * 6.28f, tall = 0.12f + 0.14f * TrackMesh.Chance(seed, 5 + i);
                var away = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Vector3 foot = new Vector3(at.x, 0f, at.y) + away * 0.05f, side = new Vector3(-away.z, 0f, away.x) * 0.025f, tip = foot + away * 0.07f + Vector3.up * tall;
                pile.Corners.AddRange(new[] { foot - side, tip, foot + side, foot - side, foot + side, tip });
            }
        }

        static void Stake(Pile wood, Pile rag, Vector2 at, float yaw)
        {
            const float Tall = 0.62f, Half = 0.025f;
            var foot = new Vector3(at.x, 0f, at.y);
            var ring = new[] { new Vector3(-Half, 0f, -Half), new Vector3(Half, 0f, -Half), new Vector3(Half, 0f, Half), new Vector3(-Half, 0f, Half) };
            Vector3 up = Vector3.up * Tall, inside = foot + up * 0.5f;
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = foot + ring[i], b = foot + ring[(i + 1) % 4];
                Up(wood, a, a + up, b + up, inside);
                Up(wood, a, b + up, b, inside);
            }
            Up(wood, foot + ring[0] + up, foot + ring[1] + up, foot + ring[2] + up, inside);
            Up(wood, foot + ring[0] + up, foot + ring[2] + up, foot + ring[3] + up, inside);
            float turn = yaw * Mathf.Deg2Rad;
            Vector3 way = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)), wave = new Vector3(-way.z, 0f, way.x);
            Vector3 p = foot + way * 0.02f + Vector3.up * 0.61f, q = foot + way * 0.42f + wave * 0.05f + Vector3.up * 0.55f, r = foot + way * 0.34f + wave * 0.02f + Vector3.up * 0.44f, s = foot + way * 0.02f + Vector3.up * 0.36f;
            rag.Corners.AddRange(new[] { p, q, r, p, r, s, p, r, q, p, s, r });
        }
    }
}
