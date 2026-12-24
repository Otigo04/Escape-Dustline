using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // A pond with a natural shore inside the area a layout keeps free for it: round corners, bays and tongues, no straight
    // bank. What is seen and what blocks come from the same line (PondBuilder).
    public sealed class Pond
    {
        // mud around the water
        public const float Bank = 0.75f;
        // the dark middle begins this far from the shore
        public const float Shallow = 1.1f;

        public readonly Rect Area;
        readonly float turn;

        public Pond(Rect area, float turn)
        {
            Area = area;
            this.turn = turn;
        }

        public static readonly Pond Valeria = new Pond(Find(ValeriaLayout.Blockers), 0.8f);
        public static readonly Pond Suburbs = new Pond(Find(SuburbsLayout.Blockers), 2.6f);

        static Rect Find(SuburbsLayout.Blocker[] blockers) => System.Array.Find(blockers, b => b.Id == "pond").Area;

        // The way to the shore as a share of the half area, at most 1.
        float Share(float angle)
        {
            float c = Mathf.Abs(Mathf.Cos(angle)), s = Mathf.Abs(Mathf.Sin(angle));
            float round = Mathf.Pow(Mathf.Pow(c, 2.5f) + Mathf.Pow(s, 2.5f), -1f / 2.5f);
            return round * (0.88f + 0.06f * Mathf.Sin(2f * angle + turn) + 0.04f * Mathf.Sin(3f * angle + turn * 2.3f) + 0.02f * Mathf.Sin(7f * angle + turn));
        }

        // A point on the shore, by meters further out (angle on the unit circle that is stretched to the area).
        public Vector2 Shore(float angle, float by)
        {
            var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 at = Vector2.Scale(way, Area.size * 0.5f) * Share(angle);
            return Area.center + at + at.normalized * by;
        }

        float AngleOf(Vector2 p)
        {
            Vector2 d = p - Area.center;
            return Mathf.Atan2(d.y / Area.height, d.x / Area.width);
        }

        public bool Contains(Vector2 p)
        {
            Vector2 d = p - Area.center;
            return d.sqrMagnitude < (Shore(AngleOf(p), 0f) - Area.center).sqrMagnitude;
        }

        // The place at the shore next to p, by meters from the water.
        public Vector2 Beside(Vector2 p, float by) => Shore(AngleOf(p), by);

        // The uneven outer edge of the bank.
        public float BankAt(float angle) => Bank + 0.22f * Mathf.Sin(angle * 9f + turn) * Mathf.Sin(angle * 4f + 1f) + 0.12f * Mathf.Sin(angle * 5f);

        // Boxes that keep people out of the water, as strips along x.
        public List<Rect> Strips(float strip)
        {
            var list = new List<Rect>();
            for (float z = Area.yMin; z < Area.yMax - 0.01f; z += strip)
            {
                float left = float.MaxValue, right = float.MinValue;
                for (float x = Area.xMin; x <= Area.xMax; x += 0.1f)
                    if (Contains(new Vector2(x, z + strip * 0.5f)))
                    {
                        left = Mathf.Min(left, x);
                        right = Mathf.Max(right, x);
                    }
                if (right > left)
                    list.Add(Rect.MinMaxRect(left, z, right, z + strip));
            }
            return list;
        }

        // How far a natural bank reaches into the water at s meters along a straight one: for rivers and the sea.
        public static float Tongue(float s) =>
            0.75f + 0.38f * Mathf.Sin(s * 0.31f) + 0.24f * Mathf.Sin(s * 0.83f + 1.7f) + 0.11f * Mathf.Sin(s * 2.1f + 0.4f);
    }
}
