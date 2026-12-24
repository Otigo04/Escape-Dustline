#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Whether a prop stands in a wall (the bicycle in the ruin of Valeria), and which way it gets out. A wall is an
    // upright box that is long, thin and high: the colliders of houses, partitions, fences and hedges are. Plain
    // geometry; Editor/DressingGuard asks it for every prop a builder sets down, Editor/MapAudit for the finished map.
    public static class WallCut
    {
        // touching is fine, and so is what leans against the plaster
        public const float Skin = 0.05f;
        // a prop is pushed this far at most, else it goes
        public const float Farthest = 0.9f;
        const float ThickestWall = 0.75f, LowestWall = 0.8f, ShortestWall = 0.5f;
        // a threshold, a carpet and grass at the foot of a wall reach under it
        const float Foot = 0.12f;

        public readonly struct Wall
        {
            // into the space of the wall: in meters, its middle at 0, x along it, y up, z through it
            public readonly Matrix4x4 Into;
            public readonly Vector3 Half;
            public readonly Bounds Bounds;

            public Wall(Matrix4x4 into, Vector3 half)
            {
                Into = into;
                Half = half;
                Matrix4x4 back = into.inverse;
                Bounds = new Bounds(back.MultiplyPoint3x4(Vector3.zero), Vector3.zero);
                for (int i = 0; i < 8; i++)
                    Bounds.Encapsulate(back.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? half.x : -half.x, (i & 2) == 0 ? half.y : -half.y, (i & 4) == 0 ? half.z : -half.z)));
            }

            // the way through the wall, in the world
            public Vector3 Through => Into.inverse.MultiplyVector(Vector3.forward);
        }

        // A box (its place in the world, its middle and size in its own space, any axis up) as a wall, null if it is none.
        public static Wall? Of(Matrix4x4 place, Vector3 middle, Vector3 size)
        {
            var axes = new Vector3[3];
            var half = new float[3];
            int up = 0;
            for (int i = 0; i < 3; i++)
            {
                Vector3 axis = place.GetColumn(i);
                float length = axis.magnitude;
                if (length < 1e-5f)
                    return null;
                axes[i] = axis / length;
                half[i] = Mathf.Abs(size[i]) * length * 0.5f;
                if (Mathf.Abs(axes[i].y) > Mathf.Abs(axes[up].y))
                    up = i;
            }

            int a = (up + 1) % 3, b = (up + 2) % 3;
            int along = half[a] >= half[b] ? a : b, through = along == a ? b : a;
            if (Mathf.Abs(axes[up].y) < 0.95f || half[up] * 2f < LowestWall || half[through] * 2f > ThickestWall || half[along] * 2f < ShortestWall)
                return null;
            Vector3 x = axes[along], y = axes[up].y > 0f ? axes[up] : -axes[up], z = Vector3.Cross(x, y).normalized;
            Vector3 at = place.MultiplyPoint3x4(middle);
            var into = Matrix4x4.identity;
            into.SetRow(0, new Vector4(x.x, x.y, x.z, -Vector3.Dot(x, at)));
            into.SetRow(1, new Vector4(y.x, y.y, y.z, -Vector3.Dot(y, at)));
            into.SetRow(2, new Vector4(z.x, z.y, z.z, -Vector3.Dot(z, at)));
            return new Wall(into, new Vector3(half[along], half[up], half[through]));
        }

        // whether an edge of the triangle runs through the inside of the wall
        public static bool Cuts(in Wall w, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 min = Vector3.Min(a, Vector3.Min(b, c)), max = Vector3.Max(a, Vector3.Max(b, c));
            Vector3 low = w.Bounds.min, high = w.Bounds.max;
            if (min.x > high.x || max.x < low.x || min.y > high.y || max.y < low.y || min.z > high.z || max.z < low.z)
                return false;
            Vector3 p = w.Into.MultiplyPoint3x4(a), q = w.Into.MultiplyPoint3x4(b), r = w.Into.MultiplyPoint3x4(c);
            var half = new Vector3(w.Half.x - Skin, w.Half.y - Foot, w.Half.z - Mathf.Min(Skin, w.Half.z * 0.6f));
            return half.x > 0f && half.y > 0f && (Through(half, p, q) || Through(half, q, r) || Through(half, r, p));
        }

        static bool Through(Vector3 half, Vector3 from, Vector3 to)
        {
            float enter = 0f, leave = 1f;
            for (int i = 0; i < 3; i++)
            {
                float step = to[i] - from[i];
                if (Mathf.Abs(step) < 1e-6f)
                {
                    if (Mathf.Abs(from[i]) >= half[i])
                        return false;
                    continue;
                }
                float one = (-half[i] - from[i]) / step, other = (half[i] - from[i]) / step;
                enter = Mathf.Max(enter, Mathf.Min(one, other));
                leave = Mathf.Min(leave, Mathf.Max(one, other));
                if (enter >= leave)
                    return false;
            }
            return true;
        }

        // corners: three points of the world per triangle
        public static bool Cuts(in Wall w, IReadOnlyList<Vector3> corners, Vector3 shift)
        {
            for (int i = 0; i + 2 < corners.Count; i += 3)
                if (Cuts(w, corners[i] + shift, corners[i + 1] + shift, corners[i + 2] + shift))
                    return true;
            return false;
        }

        // How far the prop must move so that it stands in no wall: straight off the wall it cuts, to the side most of it is
        // on, and off the next one in a corner. Zero if nothing cuts it, null if there is no way out nearby.
        public static Vector3? WayOut(IReadOnlyList<Wall> walls, IReadOnlyList<Vector3> corners)
        {
            Vector3 shift = Vector3.zero;
            for (int turn = 0; turn < 3; turn++)
            {
                int hit = -1;
                for (int i = 0; i < walls.Count && hit < 0; i++)
                    if (Cuts(walls[i], corners, shift))
                        hit = i;
                if (hit < 0)
                    return shift;

                Wall w = walls[hit];
                float low = float.MaxValue, high = float.MinValue;
                foreach (Vector3 corner in corners)
                {
                    float z = w.Into.MultiplyPoint3x4(corner + shift).z;
                    low = Mathf.Min(low, z);
                    high = Mathf.Max(high, z);
                }
                float move = low + high >= 0f ? w.Half.z + 0.02f - low : -w.Half.z - 0.02f - high;
                shift += w.Through * move;
                if (shift.magnitude > Farthest)
                    return null;
            }
            foreach (Wall w in walls)
                if (Cuts(w, corners, shift))
                    return null;
            return shift;
        }
    }
}
#endif
