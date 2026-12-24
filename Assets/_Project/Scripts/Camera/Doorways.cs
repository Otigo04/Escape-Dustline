using System.Collections.Generic;
using UnityEngine;

namespace Dustline.CameraRig
{
    // An opening in the outer wall of a building: its middle on the wall line, the way out, how wide it is.
    public readonly struct Doorway
    {
        public readonly Vector3 Position, Out;
        public readonly float Width;

        public Doorway(Vector3 position, Vector3 @out, float width)
        {
            Position = position;
            Out = @out;
            Width = width;
        }
    }

    // Finds the entrances of a building by feeling along its outer walls, so it holds for every map without marks in the
    // models. Without Unity's physics: the caller says whether one can walk in at a point.
    public static class Doorways
    {
        public const float Step = 0.25f;
        // narrower is a crack, wider is a missing wall that nobody needs to be shown
        public const float Narrowest = 0.75f, Widest = 5.5f;

        // free(point on the wall line, way out). size: width along the building's x, depth along its z.
        public static List<Doorway> Find(Vector3 center, float yaw, Vector2 size, System.Func<Vector3, Vector3, bool> free)
        {
            var found = new List<Doorway>();
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            for (int side = 0; side < 4; side++)
            {
                Vector3 outward = turn * (Quaternion.Euler(0f, side * 90f, 0f) * Vector3.forward);
                Vector3 along = turn * (Quaternion.Euler(0f, side * 90f, 0f) * Vector3.right);
                float half = (side % 2 == 0 ? size.x : size.y) * 0.5f, reach = (side % 2 == 0 ? size.y : size.x) * 0.5f;
                Vector3 middle = center + outward * reach;
                int steps = Mathf.FloorToInt(half * 2f / Step);
                int from = -1;
                for (int i = 1; i <= steps; i++)
                {
                    bool open = i < steps && free(middle + along * (i * Step - half), outward);
                    if (open && from < 0)
                        from = i;
                    if (open || from < 0)
                        continue;
                    float width = (i - from) * Step;
                    if (width >= Narrowest && width <= Widest)
                        found.Add(new Doorway(middle + along * ((from + i - 1) * 0.5f * Step - half), outward, width));
                    from = -1;
                }
            }

            return found;
        }
    }
}
