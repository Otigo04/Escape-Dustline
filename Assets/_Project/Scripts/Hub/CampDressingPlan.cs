using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Hub
{
    // Which dressing pieces of the quarters are there, given what the player has built. Pure logic, shared by the scene
    // (CampDressing), Mara's suggestions (CampPlanner) and the tests.
    //
    // A piece goes away while something stands on it or right beside it, on the tent or the signpost, outside of the plot,
    // or on a piece of a quarter before it. It comes back as soon as there is room again.
    public class CampDressingPlan
    {
        public struct Entry
        {
            public CampQuarters.Quarter Quarter;
            public CampQuarters.Piece Piece;
            public Rect Area;
            public RectInt Cells;
            public bool Visible;
        }

        // the player appears here
        const float SpawnRoom = 1.2f;

        readonly Entry[] entries;
        // solid pieces that are visible as long as nothing is built there: true if fixed things or another quarter forbid it
        readonly bool[] never;

        public IReadOnlyList<Entry> Entries => entries;

        public CampDressingPlan(CampQuarterPlaces places)
        {
            var list = new List<Entry>();
            foreach (CampQuarters.Quarter quarter in CampQuarters.All)
                foreach (CampQuarters.Piece piece in quarter.Pieces)
                {
                    Rect area = CampQuarters.AreaOf(piece, places.At(quarter.Id));
                    list.Add(new Entry { Quarter = quarter, Piece = piece, Area = area, Cells = CellsOf(area) });
                }

            entries = list.ToArray();
            never = new bool[entries.Length];
            for (int i = 0; i < entries.Length; i++)
                never[i] = Forbidden(i, places.Width, places.Depth);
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
            if (e.Piece.Solid && new Rect(e.Area.x - SpawnRoom, e.Area.y - SpawnRoom, e.Area.width + 2f * SpawnRoom, e.Area.height + 2f * SpawnRoom).Contains(spawn))
                return true;
            for (int i = 0; i < index; i++)
                if (!never[i] && entries[i].Quarter != e.Quarter && (entries[i].Piece.Solid || e.Piece.Solid) && entries[i].Area.Overlaps(e.Area))
                    return true;
            return false;
        }

        // Updates Visible. Returns true if a piece came or went.
        public bool Apply(IReadOnlyList<Rect> taken)
        {
            bool changed = false;
            for (int i = 0; i < entries.Length; i++)
            {
                bool visible = !never[i];
                if (visible && taken != null)
                    for (int t = 0; t < taken.Count && visible; t++)
                        visible = !taken[t].Overlaps(entries[i].Area);
                // the piece it belongs to is listed before it
                if (visible && entries[i].Piece.With != null)
                    visible = IsVisible(entries[i].Quarter, entries[i].Piece.With, i);
                changed |= visible != entries[i].Visible;
                entries[i].Visible = visible;
            }
            return changed;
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
