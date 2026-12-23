using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The houses of Checkpoint Zero as plain boxes, for the searchlights: their light ends on a roof or a wall and does not
    // come through the ceiling. No scene and no colliders, so it is the same whether a roof is folded away or not.
    public static class BeamRoofs
    {
        // lower things do not hold the light up, these have no roof, and the lamps of The Eye stand on it
        const float Lowest = 2.4f;
        static readonly HashSet<string> open = new HashSet<string>
        {
            "Eye_Tower", "Place_Plaza", "Place_Bridge", "Imp_Carousel", "Tank_Wreck", "Car_RamTruck", "Place_FarmRuin", "Place_PlaneWreck",
            "Place_SpeakerTower", "Place_FerrisWheel", "Place_Treehouse", "Place_Windmill"
        };

        public readonly struct Box
        {
            readonly Vector2 center, half, right;
            readonly float height;

            public Box(Vector2 center, Vector2 size, float yaw, float height)
            {
                this.center = center;
                half = size * 0.5f;
                float a = yaw * Mathf.Deg2Rad;
                right = new Vector2(Mathf.Cos(a), -Mathf.Sin(a));
                this.height = height;
            }

            Vector2 Local(Vector2 v) => new Vector2(v.x * right.x + v.y * right.y, -v.x * right.y + v.y * right.x);

            public bool Covers(float x, float z)
            {
                Vector2 p = Local(new Vector2(x, z) - center);
                return Mathf.Abs(p.x) <= half.x && Mathf.Abs(p.y) <= half.y;
            }

            // Share of the way at which it goes into the box, 1 if it does not.
            public float Enters(Vector3 from, Vector3 to)
            {
                Vector2 a = Local(new Vector2(from.x, from.z) - center), b = Local(new Vector2(to.x, to.z) - center);
                float start = 0f, end = 1f;
                return Slab(a.x, b.x, -half.x, half.x, ref start, ref end) && Slab(a.y, b.y, -half.y, half.y, ref start, ref end) &&
                       Slab(from.y, to.y, -1f, height, ref start, ref end) ? start : 1f;
            }

            static bool Slab(float a, float b, float least, float most, ref float start, ref float end)
            {
                float way = b - a;
                if (Mathf.Abs(way) < 0.0001f)
                    return a >= least && a <= most;
                float first = (least - a) / way, second = (most - a) / way;
                start = Mathf.Max(start, Mathf.Min(first, second));
                end = Mathf.Min(end, Mathf.Max(first, second));
                return start < end;
            }
        }

        static Box[] boxes;

        public static Box[] All => boxes ??= Make();

        static Box[] Make()
        {
            var made = new List<Box>();
            foreach (CheckpointLayout.Landmark m in CheckpointLayout.Landmarks)
            {
                float height = CheckpointKit.Info(m.Model).Size.y;
                if (height >= Lowest && !open.Contains(m.Model))
                    made.Add(new Box(new Vector2(m.Center.x, m.Center.z), m.Size, m.Yaw, height));
            }
            return made.ToArray();
        }

        public static bool Covers(float x, float z)
        {
            foreach (Box box in All)
                if (box.Covers(x, z))
                    return true;
            return false;
        }

        public static float Enters(Vector3 from, Vector3 to)
        {
            float share = 1f;
            foreach (Box box in All)
                share = Mathf.Min(share, box.Enters(from, to));
            return share;
        }

        // How far the light on the ground reaches from its middle in one direction before a house begins.
        public static float Reach(Vector3 middle, Vector3 way, float radius) => Covers(middle.x, middle.z) ? 0f : radius * Enters(middle, middle + way * radius);
    }
}
