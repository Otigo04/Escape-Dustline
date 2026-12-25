using UnityEngine;

namespace Dustline.UI
{
    // World <-> minimap math. The map is a square of `size` meters around `center` (world x/z), turned by `yaw` degrees
    // like the game camera, so up on the map is up on the screen. Map coordinates run 0..1, (0, 0) bottom left.
    public static class MinimapMath
    {
        // The places of a name around its mark.
        public const int RightSide = 0, LeftSide = 1, Above = 2, Below = 3, Sides = 8;

        // Where the name of a mark goes without lying on anything taken: on the side asked for, then beside it, above, below and
        // at the corners. Places inside the frame come first. -1: nowhere. at: the upper left corner of the mark.
        public static int FreeSide(Vector2 at, float mark, Vector2 name, int first, System.Collections.Generic.IReadOnlyList<Rect> taken, Rect frame, out Rect rect)
        {
            for (int round = 0; round < 2; round++)
                for (int i = -1; i < Sides; i++)
                {
                    int side = i < 0 ? first : i;
                    rect = new Rect(Corner(at, mark, name, side), name);
                    // above and below it can slide along the edge and still belongs to its mark
                    if (side == Above || side == Below)
                        rect.x = Mathf.Max(frame.xMin, Mathf.Min(rect.x, frame.xMax - name.x));
                    bool free = round == 1 || rect.xMin >= frame.xMin && rect.xMax <= frame.xMax && rect.yMin >= frame.yMin && rect.yMax <= frame.yMax;
                    for (int k = 0; free && k < taken.Count; k++)
                        free = !rect.Overlaps(taken[k]);
                    if (free)
                        return side;
                }

            rect = default;
            return -1;
        }

        // The upper left corner of a name on one side of its mark. 4 to 7: right above, right below, left above, left below.
        public static Vector2 Corner(Vector2 at, float mark, Vector2 name, int side)
        {
            const float Gap = 4f;
            float right = at.x + mark + Gap, left = at.x - Gap - name.x, over = at.y - name.y, under = at.y + mark;
            switch (side)
            {
                case RightSide: return new Vector2(right, at.y + (mark - name.y) * 0.5f);
                case LeftSide: return new Vector2(left, at.y + (mark - name.y) * 0.5f);
                case Above: return new Vector2(at.x + (mark - name.x) * 0.5f, over);
                case Below: return new Vector2(at.x + (mark - name.x) * 0.5f, under);
                case 4: return new Vector2(right, over);
                case 5: return new Vector2(right, under);
                case 6: return new Vector2(left, over);
                default: return new Vector2(left, under);
            }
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
