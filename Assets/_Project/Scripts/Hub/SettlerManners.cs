using System;
using UnityEngine;

namespace Dustline.Hub
{
    // How the people of the camp keep out of each other: nobody walks into anybody, and whoever stands in the way of the
    // player makes room when he keeps walking against them. Plain rules on the ground plan, used by CampLife.
    public static class SettlerManners
    {
        public const float BodyRadius = 0.3f;
        // from middle to middle: the player's body and a little air, and two of them
        public const float FromPlayer = 0.8f, FromEachOther = 0.75f;
        // the player pushes this long before they step aside, so that brushing past does not scare them
        public const float Patience = 0.2f;
        public const float AsideStep = 1.3f;
        const float Reach = 0.25f;

        // Would this step end in somebody? Walking away from him is always allowed, also out of an overlap.
        public static bool Blocks(Vector2 from, Vector2 to, Vector2 other, float gap)
        {
            float after = (to - other).sqrMagnitude;
            return after < gap * gap && after <= (from - other).sqrMagnitude;
        }

        // Does the player walk against somebody who stands here?
        public static bool Pushed(Vector2 at, Vector2 player, Vector2 walking)
        {
            Vector2 way = at - player;
            float distance = way.magnitude;
            if (distance > FromPlayer + Reach || walking.sqrMagnitude < 0.04f)
                return false;
            return distance < 0.01f || Vector2.Dot(way / distance, walking.normalized) > 0.35f;
        }

        // Where to make room: to the side they already stand on, then to the other one, then ahead of him. False if all of it
        // is built up; then the player has to pass through them.
        public static bool Aside(Vector2 at, Vector2 player, Vector2 walking, Func<Vector2, bool> free, out Vector2 place)
        {
            Vector2 ahead = walking.normalized, side = new Vector2(-ahead.y, ahead.x);
            if (Vector2.Dot(at - player, side) < 0f)
                side = -side;
            foreach (Vector2 way in new[] { side, (side + ahead).normalized, -side, (ahead - side).normalized, ahead })
            {
                place = at + way * AsideStep;
                if (free(place))
                    return true;
            }
            place = at;
            return false;
        }

        // The nearest place around a spot that nobody stands on.
        public static Vector2 FreeSpot(Vector2 spot, Func<Vector2, bool> free)
        {
            if (free(spot))
                return spot;
            for (int ring = 1; ring <= 3; ring++)
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI * 0.25f;
                    Vector2 p = spot + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (ring * 0.9f);
                    if (free(p))
                        return p;
                }
            return spot;
        }
    }
}
