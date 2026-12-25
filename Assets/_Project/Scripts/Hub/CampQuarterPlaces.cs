using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Hub
{
    // Where a moved quarter stands, in the save file.
    [Serializable]
    public class SavedQuarter
    {
        public string id;
        public int x;
        public int z;
    }

    public enum QuarterMoveResult
    {
        Ok,
        OutOfBounds,   // some of its things would stand outside of the plot
        Structure,     // on the tent or the signpost
        OtherQuarter   // on the heart of another quarter
    }

    // Where the player has put the quarters of the camp. Plain C#. Buildings do not matter here: a quarter can be moved
    // under them, and its things move aside (CampDressingPlan). Its heart has to stay free, the build mode asks CampRoom.
    public class CampQuarterPlaces
    {
        readonly Vector2Int[] anchors = new Vector2Int[CampQuarters.All.Length];

        public CampQuarterPlaces(int width = BaseBuilding.PlaceableCatalog.DefaultPlotWidth, int depth = BaseBuilding.PlaceableCatalog.DefaultPlotDepth)
        {
            Width = width;
            Depth = depth;
            Defaults();
        }

        public int Width { get; }
        public int Depth { get; }

        // Fires after a quarter has moved.
        public event Action Changed;

        public Vector2Int At(QuarterId id) => anchors[(int)id];

        public bool IsMoved(QuarterId id) => At(id) != CampQuarters.Of(id).Anchor;

        void Defaults()
        {
            foreach (CampQuarters.Quarter quarter in CampQuarters.All)
                anchors[(int)quarter.Id] = quarter.Anchor;
        }

        public static RectInt CoreAt(Vector2Int anchor) =>
            new RectInt(anchor.x - CampQuarters.CoreHalf, anchor.y - CampQuarters.CoreHalf, 2 * CampQuarters.CoreHalf, 2 * CampQuarters.CoreHalf);

        // All its things at the anchor, as one rectangle.
        public static Rect ExtentOf(CampQuarters.Quarter quarter, Vector2Int anchor)
        {
            Rect all = CampQuarters.AreaOf(quarter.Pieces[0], anchor);
            foreach (CampQuarters.Piece piece in quarter.Pieces)
            {
                // what the story adds finds its own place and must not make a saved quarter impossible
                if (piece.Flag != null)
                    continue;
                Rect area = CampQuarters.AreaOf(piece, anchor);
                all = Rect.MinMaxRect(Mathf.Min(all.xMin, area.xMin), Mathf.Min(all.yMin, area.yMin), Mathf.Max(all.xMax, area.xMax), Mathf.Max(all.yMax, area.yMax));
            }
            return all;
        }

        public QuarterMoveResult Check(QuarterId id, Vector2Int anchor) => Check(id, anchor, anchors);

        QuarterMoveResult Check(QuarterId id, Vector2Int anchor, Vector2Int[] others)
        {
            Rect extent = ExtentOf(CampQuarters.Of(id), anchor);
            RectInt core = CoreAt(anchor);
            if (extent.xMin < 0f || extent.yMin < 0f || extent.xMax > Width || extent.yMax > Depth || core.xMin < 0 || core.yMin < 0 || core.xMax > Width || core.yMax > Depth)
                return QuarterMoveResult.OutOfBounds;
            foreach (RectInt structure in HubLayout.Obstacles)
                if (core.Overlaps(structure))
                    return QuarterMoveResult.Structure;
            for (int i = 0; i < others.Length; i++)
                if (i != (int)id && core.Overlaps(CoreAt(others[i])))
                    return QuarterMoveResult.OtherQuarter;
            return QuarterMoveResult.Ok;
        }

        // The nearest anchor that keeps the things of the quarter on the plot, for dragging along the edge.
        public Vector2Int Clamp(QuarterId id, Vector2Int anchor)
        {
            Rect e = ExtentOf(CampQuarters.Of(id), Vector2Int.zero);
            const int half = CampQuarters.CoreHalf;
            return new Vector2Int(
                Mathf.Clamp(anchor.x, Mathf.Max(half, Mathf.CeilToInt(-e.xMin)), Mathf.Min(Width - half, Mathf.FloorToInt(Width - e.xMax))),
                Mathf.Clamp(anchor.y, Mathf.Max(half, Mathf.CeilToInt(-e.yMin)), Mathf.Min(Depth - half, Mathf.FloorToInt(Depth - e.yMax))));
        }

        public QuarterMoveResult TryMove(QuarterId id, Vector2Int anchor)
        {
            QuarterMoveResult result = Check(id, anchor);
            if (result != QuarterMoveResult.Ok || anchor == At(id))
                return result;

            anchors[(int)id] = anchor;
            Changed?.Invoke();
            return QuarterMoveResult.Ok;
        }

        // Back to where the quarter stood at first. Fails when another quarter is in the way.
        public QuarterMoveResult TryReset(QuarterId id) => TryMove(id, CampQuarters.Of(id).Anchor);

        // The quarter whose ground is at this point (the one the point lies deepest in), or null.
        public QuarterId? QuarterAt(Vector2 point)
        {
            QuarterId? best = null;
            float depth = 0f;
            foreach (CampQuarters.Quarter quarter in CampQuarters.All)
            {
                float d = CampQuarters.GroundDepth(quarter, At(quarter.Id), point);
                if (d <= depth)
                    continue;
                depth = d;
                best = quarter.Id;
            }
            return best;
        }

        public static string Describe(QuarterMoveResult result)
        {
            switch (result)
            {
                case QuarterMoveResult.OutOfBounds: return "That is outside of your plot";
                case QuarterMoveResult.Structure: return "Your tent and the signpost need their space";
                case QuarterMoveResult.OtherQuarter: return "There is already another quarter";
                default: return string.Empty;
            }
        }

        // ----- Save -----

        // Only the moved ones: a quarter that was never touched follows the default place, also after an update.
        public List<SavedQuarter> ToSave()
        {
            var list = new List<SavedQuarter>();
            foreach (CampQuarters.Quarter quarter in CampQuarters.All)
                if (IsMoved(quarter.Id))
                    list.Add(new SavedQuarter { id = quarter.Key, x = At(quarter.Id).x, z = At(quarter.Id).y });
            return list;
        }

        // Older files have no list: every quarter at its default place. A set of places that does not work out (damaged file,
        // another plot) is dropped as a whole, so the result is always possible.
        public void Restore(List<SavedQuarter> saved)
        {
            Defaults();
            if (saved != null)
            {
                foreach (SavedQuarter s in saved)
                    foreach (CampQuarters.Quarter quarter in CampQuarters.All)
                        if (s != null && s.id == quarter.Key)
                            anchors[(int)quarter.Id] = new Vector2Int(s.x, s.z);
                foreach (CampQuarters.Quarter quarter in CampQuarters.All)
                    if (Check(quarter.Id, At(quarter.Id), anchors) != QuarterMoveResult.Ok)
                    {
                        Defaults();
                        break;
                    }
            }
            Changed?.Invoke();
        }
    }
}
