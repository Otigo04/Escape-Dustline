using System.Collections.Generic;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.UI
{
    // The storage is six cells high and grows in width (that is how it is saved). On screen it is broken into bands that lie
    // under each other, like a line of text, so it uses the width there is and scrolls down instead of sideways. Only the
    // picture is folded: no item ever changes its place in the grid.
    public static class StorageFold
    {
        // between two bands: the last row of one and the first of the next are no neighbours in the grid
        public const float Gap = 10f;

        // The columns From (included) to To (not included) of the grid.
        public readonly struct Band
        {
            public readonly int From, To;

            public Band(int from, int to)
            {
                From = from;
                To = to;
            }

            public int Columns => To - From;
            public bool Shows(GridInventory.Entry e) => e.X < To && e.X + e.Width > From;
        }

        // A band breaks before an item that would be cut, up to a third of its width earlier. Where that does not help the
        // item is drawn in both bands, each with its part.
        public static List<Band> Bands(GridInventory grid, int perBand)
        {
            perBand = Mathf.Max(1, perBand);
            var bands = new List<Band>();
            for (int from = 0; from < grid.Width;)
            {
                int to = Mathf.Min(from + perBand, grid.Width);
                if (to < grid.Width)
                    for (int early = to; early > from && early >= to - perBand / 3; early--)
                        if (!Cuts(grid, early))
                        {
                            to = early;
                            break;
                        }

                bands.Add(new Band(from, to));
                from = to;
            }

            return bands;
        }

        // An item lies on both sides of this column's left edge.
        static bool Cuts(GridInventory grid, int column)
        {
            foreach (GridInventory.Entry e in grid.Entries)
                if (e.X < column && e.X + e.Width > column)
                    return true;
            return false;
        }

        public static float Top(int band, int rows, float cell) => band * (rows * cell + Gap);

        public static float Height(int bands, int rows, float cell) => Mathf.Max(0f, bands * (rows * cell + Gap) - Gap);

        // The cell of the grid under a point of the folded picture. False between the bands and right of a short one.
        public static bool CellAt(IReadOnlyList<Band> bands, int rows, float cell, Vector2 point, out int x, out int y)
        {
            x = y = -1;
            int band = Mathf.FloorToInt(point.y / (rows * cell + Gap));
            if (point.x < 0f || band < 0 || band >= bands.Count)
                return false;

            int row = Mathf.FloorToInt((point.y - Top(band, rows, cell)) / cell);
            int column = bands[band].From + Mathf.FloorToInt(point.x / cell);
            if (row >= rows || column >= bands[band].To)
                return false;

            x = column;
            y = row;
            return true;
        }

        public static int BandOf(IReadOnlyList<Band> bands, int column)
        {
            for (int i = 0; i < bands.Count; i++)
                if (column < bands[i].To)
                    return i;
            return Mathf.Max(0, bands.Count - 1);
        }
    }
}
