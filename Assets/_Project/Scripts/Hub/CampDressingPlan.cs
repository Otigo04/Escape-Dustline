using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Hub
{
    // Which dressing pieces of the quarters are there, given what the player has built. Pure logic, shared by the scene
    // (CampDressing), Mara's suggestions (CampPlanner) and the tests.
    //
    // A piece gives way while something stands on it or right beside it, on the tent or the signpost, outside of the plot,
    // or on a piece of a quarter before it. Loose things then move aside to the nearest free ground (Shift) and go back as
    // soon as there is room again. The heart of a quarter (IsHeart) never moves: the build mode does not let anything be put
    // there (CampRoom). Only a camp from before that rule, or one without any free ground, has pieces that are hidden.
    public class CampDressingPlan
    {
        public struct Entry
        {
            public CampQuarters.Quarter Quarter;
            public CampQuarters.Piece Piece;
            public Rect Area;
            public RectInt Cells;
            public bool Visible;
            // how far from its own place it stands right now; Area and Cells are where it stands
            public Vector2Int Shift;
        }

        // the player appears here
        const float SpawnRoom = 1.2f;

        // how far a piece may move aside, in cells
        const int Reach = 7;
        // this close to where the ways of a quarter meet nothing moves in
        const float HubRoom = 1.5f;

        readonly Entry[] entries;
        // the pieces at their own places
        readonly Entry[] home;
        readonly Vector2[] hubs;
        readonly int width, depth;
        // solid pieces that are visible as long as nothing is built there: true if fixed things or another quarter forbid it
        readonly bool[] never;
        // pieces the story has not brought yet: not even beside their place
        readonly bool[] absent;

        public IReadOnlyList<Entry> Entries => entries;

        // flags: the story flags that are set, null for none.
        public CampDressingPlan(CampQuarterPlaces places, ICollection<string> flags = null)
        {
            var list = new List<Entry>();
            foreach (CampQuarters.Quarter quarter in CampQuarters.All)
                foreach (CampQuarters.Piece piece in quarter.Pieces)
                {
                    Rect area = CampQuarters.AreaOf(piece, places.At(quarter.Id));
                    list.Add(new Entry { Quarter = quarter, Piece = piece, Area = area, Cells = CellsOf(area) });
                }

            entries = list.ToArray();
            home = list.ToArray();
            width = places.Width;
            depth = places.Depth;
            hubs = new Vector2[CampQuarters.All.Length];
            foreach (CampQuarters.Quarter quarter in CampQuarters.All)
                hubs[(int)quarter.Id] = places.At(quarter.Id) + quarter.Hub;
            never = new bool[entries.Length];
            absent = new bool[entries.Length];
            for (int i = 0; i < entries.Length; i++)
                absent[i] = entries[i].Piece.Flag != null && (flags == null || !flags.Contains(entries[i].Piece.Flag));
            for (int i = 0; i < entries.Length; i++)
                never[i] = absent[i] || Forbidden(i, places.Width, places.Depth);
            Apply(null);
        }

        bool Forbidden(int index, int width, int depth)
        {
            Entry e = entries[index];
            const float slack = 0.05f;
            if (e.Area.xMin < -slack || e.Area.yMin < -slack || e.Area.xMax > width + slack || e.Area.yMax > depth + slack)
                return true;
            foreach (RectInt structure in HubLayout.Obstacles)
                if (e.Cells.Overlaps(structure))
                    return true;
            var spawn = new Vector2(HubLayout.SpawnPoint.x, HubLayout.SpawnPoint.z);
            if (e.Piece.Solid && Wide(e.Area, SpawnRoom).Contains(spawn))
                return true;
            for (int i = 0; i < index; i++)
                if (!never[i] && entries[i].Quarter != e.Quarter && (entries[i].Piece.Solid || e.Piece.Solid) && entries[i].Area.Overlaps(e.Area))
                    return true;
            return false;
        }

        // What makes the quarter: the fire with its lights, the coal drum, the workshop, the map table.
        public static bool IsHeart(CampQuarters.Piece piece) => piece.Core || !piece.Solid;

        // Updates what is visible and where. Returns true if a piece came, went or moved.
        public bool Apply(IReadOnlyList<Rect> taken)
        {
            var before = (Entry[])entries.Clone();
            // first everything that can stand at its own place, then the rest finds a place between
            for (int i = 0; i < entries.Length; i++)
            {
                entries[i] = home[i];
                entries[i].Visible = !never[i] && !Hits(home[i].Area, taken) && HasPartner(i);
            }
            for (int i = 0; i < entries.Length; i++)
                if (!absent[i] && !entries[i].Visible && !IsHeart(entries[i].Piece) && HasPartner(i))
                    MoveAside(i, taken);

            for (int i = 0; i < entries.Length; i++)
                if (before[i].Visible != entries[i].Visible || before[i].Shift != entries[i].Shift)
                    return true;
            return false;
        }

        static bool Hits(Rect area, IReadOnlyList<Rect> taken)
        {
            if (taken != null)
                for (int t = 0; t < taken.Count; t++)
                    if (taken[t].Overlaps(area))
                        return true;
            return false;
        }

        // the piece it belongs to is listed before it
        bool HasPartner(int i) => entries[i].Piece.With == null || IsVisible(entries[i].Quarter, entries[i].Piece.With, i);

        void MoveAside(int index, IReadOnlyList<Rect> taken)
        {
            foreach (Vector2Int shift in Shifts)
            {
                Entry e = home[index];
                e.Shift = shift;
                e.Area.position += shift;
                e.Cells.position += shift;
                if (!IsFree(index, e, taken))
                    continue;
                e.Visible = true;
                entries[index] = e;
                return;
            }
        }

        // Room for the piece and one free cell all around it, so it never closes a way.
        bool IsFree(int index, Entry e, IReadOnlyList<Rect> taken)
        {
            if (e.Area.xMin < 0f || e.Area.yMin < 0f || e.Area.xMax > width || e.Area.yMax > depth)
                return false;
            // everything else stands on whole cells: a quarter of the next cell is enough to notice it there
            const float rim = 0.25f;
            var around = new Rect(e.Cells.x - rim, e.Cells.y - rim, e.Cells.width + 2f * rim, e.Cells.height + 2f * rim);
            if (Hits(e.Area, taken) || Hits(around, taken))
                return false;
            foreach (RectInt structure in HubLayout.Obstacles)
                if (around.Overlaps(ToRect(structure)))
                    return false;
            if (Wide(e.Area, SpawnRoom).Contains(new Vector2(HubLayout.SpawnPoint.x, HubLayout.SpawnPoint.z)))
                return false;
            foreach (Vector2 hub in hubs)
                if (Wide(e.Area, HubRoom).Contains(hub))
                    return false;
            for (int i = 0; i < entries.Length; i++)
            {
                if (i == index || !entries[i].Visible)
                    continue;
                if (entries[i].Area.Overlaps(e.Area) || entries[i].Piece.Solid && around.Overlaps(ToRect(entries[i].Cells)))
                    return false;
            }
            return true;
        }

        static Rect Wide(Rect r, float by) => new Rect(r.x - by, r.y - by, r.width + 2f * by, r.height + 2f * by);

        static Rect ToRect(RectInt r) => new Rect(r.x, r.y, r.width, r.height);

        // The steps aside, the shortest first and always in the same order.
        static readonly Vector2Int[] Shifts = BuildShifts();

        static Vector2Int[] BuildShifts()
        {
            var list = new List<Vector2Int>();
            for (int z = -Reach; z <= Reach; z++)
                for (int x = -Reach; x <= Reach; x++)
                    if ((x != 0 || z != 0) && x * x + z * z <= Reach * Reach)
                        list.Add(new Vector2Int(x, z));
            list.Sort((a, b) =>
            {
                int byLength = (a.x * a.x + a.y * a.y).CompareTo(b.x * b.x + b.y * b.y);
                return byLength != 0 ? byLength : a.y != b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x);
            });
            return list.ToArray();
        }

        bool IsVisible(CampQuarters.Quarter quarter, string model, int before)
        {
            for (int i = 0; i < before; i++)
                if (entries[i].Quarter == quarter && entries[i].Piece.Model == model)
                    return entries[i].Visible;
            return false;
        }

        // Is the piece there? For the fire and the coal drum, which carry effects.
        public bool IsVisible(QuarterId quarter, string model) => IsVisible(CampQuarters.Of(quarter), model, entries.Length);

        // The cells the visible solid pieces fill.
        public void Blocked(List<RectInt> into)
        {
            foreach (Entry e in entries)
                if (e.Visible && e.Piece.Solid)
                    into.Add(e.Cells);
        }

        // The cells a piece really fills: one that only reaches a little into a cell leaves it free.
        public static RectInt CellsOf(Rect area)
        {
            const float slack = 0.25f;
            int x0 = Mathf.FloorToInt(area.xMin + slack), z0 = Mathf.FloorToInt(area.yMin + slack);
            int x1 = Mathf.CeilToInt(area.xMax - slack), z1 = Mathf.CeilToInt(area.yMax - slack);
            return new RectInt(x0, z0, Mathf.Max(1, x1 - x0), Mathf.Max(1, z1 - z0));
        }

        // The ground a building needs around it: a hand's width beside a decoration, room to walk around everything with a
        // door, and more in front of the door. Rotation in quarter turns: 0 opens toward -z, 1 -x, 2 +z, 3 +x.
        public static Rect KeepClear(RectInt rect, int rotation, bool hasDoor)
        {
            float side = hasDoor ? 0.7f : 0.05f, front = hasDoor ? 1.8f : side;
            float left = side, right = side, near = side, far = side;
            switch (((rotation % 4) + 4) % 4)
            {
                case 1: left = front; break;
                case 2: far = front; break;
                case 3: right = front; break;
                default: near = front; break;
            }

            return Rect.MinMaxRect(rect.xMin - left, rect.yMin - near, rect.xMax + right, rect.yMax + far);
        }
    }
}
