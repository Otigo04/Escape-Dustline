using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    public enum WallSide { Front, Back, Left, Right }

    // When is the player inside a building, and which of its walls stand between the camera and the room.
    // Local +z is the front (the door side), +x the right side, as in the kit models.
    public static class CutawayMath
    {
        // The room stays solid in the cutaway, so nothing in it may reach higher than this (furniture stays below).
        // Taller parts standing in the footprint, like the church tower or a ceiling beam band (pub, school), would cover
        // the player; they are merged with the roof and hidden with it.
        public const float RoomMaxHeight = 2.5f;

        static readonly WallSide[] Sides = { WallSide.Front, WallSide.Back, WallSide.Left, WallSide.Right };

        public static Vector3 Normal(WallSide side)
        {
            switch (side)
            {
                case WallSide.Front: return Vector3.forward;
                case WallSide.Back: return Vector3.back;
                case WallSide.Left: return Vector3.left;
                default: return Vector3.right;
            }
        }

        // True if the point lies in the turned footprint, grown by margin on every side.
        public static bool Inside(Vector3 center, float yaw, Vector2 size, Vector3 point, float margin)
        {
            Vector3 local = Quaternion.Euler(0f, -yaw, 0f) * (point - center);
            return Mathf.Abs(local.x) <= size.x * 0.5f + margin && Mathf.Abs(local.z) <= size.y * 0.5f + margin;
        }

        // The two sides whose outside faces the camera most. toCamera points from the building to the camera.
        public static List<WallSide> NearSides(float yaw, Vector3 toCamera)
        {
            var flat = new Vector3(toCamera.x, 0f, toCamera.z);
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            var ranked = new List<(WallSide side, float facing)>();
            foreach (WallSide side in Sides)
                ranked.Add((side, Vector3.Dot(turn * Normal(side), flat)));
            ranked.Sort((a, b) => b.facing.CompareTo(a.facing));
            return new List<WallSide> { ranked[0].side, ranked[1].side };
        }
    }
}
