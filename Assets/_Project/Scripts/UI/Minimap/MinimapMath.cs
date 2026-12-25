using UnityEngine;

namespace Dustline.UI
{
    // World <-> minimap math. The map is a square of `size` meters around `center` (world x/z), turned by `yaw` degrees
    // like the game camera, so up on the map is up on the screen. Map coordinates run 0..1, (0, 0) bottom left.
    public static class MinimapMath
    {
        // Where the name of a mark goes without lying on another name: beside it (left first if asked), then above, then below.
        // -1: nowhere. at: the upper left corner of the mark.
        public static int FreeSide(Vector2 at, float mark, Vector2 name, bool leftFirst, System.Collections.Generic.IReadOnlyList<Rect> taken, out Rect rect)
        {
            const float Gap = 4f;
            float middle = at.y + (mark - name.y) * 0.5f, across = at.x + (mark - name.x) * 0.5f;
            for (int side = 0; side < 4; side++)
            {
                bool left = side == 0 == leftFirst;
                Vector2 corner = side < 2 ? new Vector2(left ? at.x - Gap - name.x : at.x + mark + Gap, middle)
                    : new Vector2(across, side == 2 ? at.y - name.y : at.y + mark);
                rect = new Rect(corner, name);
                bool free = true;
                foreach (Rect other in taken)
                    free &= !rect.Overlaps(other);
                if (free)
                    return side;
            }

            rect = default;
            return -1;
        }

        // The map's right and up directions on the ground, for a top-down camera with Euler(90, yaw, 0).
        public static Vector2 Right(float yaw)
        {
            float r = yaw * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(r), -Mathf.Sin(r));
        }

        public static Vector2 Up(float yaw)
        {
            float r = yaw * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(r), Mathf.Cos(r));
        }

        public static Vector2 WorldToMap(Vector3 world, Vector2 center, float size, float yaw)
        {
            var d = new Vector2(world.x - center.x, world.z - center.y);
            return new Vector2(0.5f + Vector2.Dot(d, Right(yaw)) / size, 0.5f + Vector2.Dot(d, Up(yaw)) / size);
        }

        public static Vector3 MapToWorld(Vector2 map, Vector2 center, float size, float yaw)
        {
            Vector2 d = Right(yaw) * ((map.x - 0.5f) * size) + Up(yaw) * ((map.y - 0.5f) * size);
            return new Vector3(center.x + d.x, 0f, center.y + d.y);
        }

        // Clockwise degrees from map-up for a world direction: what a UI arrow pointing up is turned by.
        public static float Heading(Vector3 forward, float yaw)
        {
            var f = new Vector2(forward.x, forward.z);
            return Mathf.Atan2(Vector2.Dot(f, Right(yaw)), Vector2.Dot(f, Up(yaw))) * Mathf.Rad2Deg;
        }

        // Side of the smallest map square, turned by yaw, that holds a world rectangle with these half-extents (x, z).
        public static float FitSize(Vector2 halfExtents, float yaw)
        {
            Vector2 r = Right(yaw), u = Up(yaw);
            float alongRight = Mathf.Abs(halfExtents.x * r.x) + Mathf.Abs(halfExtents.y * r.y);
            float alongUp = Mathf.Abs(halfExtents.x * u.x) + Mathf.Abs(halfExtents.y * u.y);
            return 2f * Mathf.Max(alongRight, alongUp);
        }

        // Keeps an offset from the view center inside a square of half-width `half`, along the same direction.
        // Used to pin far exits to the edge of the small map.
        public static Vector2 ClampToSquare(Vector2 offset, float half, out bool clamped)
        {
            float m = Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.y));
            clamped = m > half;
            return clamped ? offset * (half / m) : offset;
        }
    }
}
