using System;
using UnityEngine;

namespace Dustline.Enemies
{
    // When a boss has had enough of running round a crate after the player: his patience runs out while something stands
    // between them, slower while the player only keeps his distance. Plain C#, tested without a scene.
    public sealed class ChasePatience
    {
        public const float Blocked = 1.1f, Chasing = 3.6f, Calms = 3f;
        public const float FirstAfter = 3f, Every = 5.5f, EveryLater = 3.8f;

        float spent, nextJump;

        public bool Hurries => spent >= 0.45f;

        public void Begin(float now) => nextJump = Mathf.Max(nextJump, now + FirstAfter);

        // blocked: he cannot walk straight to the player. chasing: he can, but the player stays out of reach.
        public bool Tick(float now, float dt, bool blocked, bool chasing)
        {
            spent = Mathf.Clamp01(spent + dt * (blocked ? 1f / Blocked : chasing ? 1f / Chasing : -1f / Calms));
            return spent >= 1f && now >= nextJump;
        }

        // Nowhere to land, or something too high in the way: he looks again in a moment.
        public void Failed() => spent = 0.6f;

        // Now, if the player is out of reach.
        public void Enrage(float now)
        {
            spent = 1f;
            nextJump = Mathf.Min(nextJump, now);
        }

        public void Jumped(float now, int phase)
        {
            spent = 0f;
            nextJump = now + (phase > 0 ? EveryLater : Every);
        }
    }

    // The jump itself: a crouch while the ring follows the player, a flight over whatever is in the way, a landing that
    // hurts. The times are those of BossMove.Leap.
    public static class VaultMath
    {
        public const float Follow = 0.35f, Start = 0.45f, Land = 1.1f, End = 1.75f;
        public const float Nearest = 2.5f, Farthest = 13f;
        public const float Radius = 2.4f, Shove = 8f;
        // he clears what is lower than this over his feet; a house or a locomotive he has to walk around
        static readonly float[] Heights = { 1.2f, 2.2f, 3.2f, 4.2f };
        const float Above = 0.9f;
        static readonly float[] Turns = { 180f, 0f, 90f, -90f };

        // The lowest height at which the way is free. False: too high for him.
        public static bool Clears(Func<float, bool> free, out float lift)
        {
            foreach (float height in Heights)
                if (free(height))
                {
                    lift = height + Above;
                    return true;
                }
            lift = 0f;
            return false;
        }

        // Beside the player and not on his head: before him, behind him, left, right. i from 0 to Spots - 1.
        public const int Spots = 4;

        public static Vector3 Spot(Vector3 player, Vector3 way, int i) => player + Quaternion.Euler(0f, Turns[i], 0f) * way * 1.2f;

        // Share of the way at this second, and how high he is there.
        public static float Way(float age) => Mathf.InverseLerp(Start, Land, age);

        public static float Height(float way, float lift) => lift * 4f * way * (1f - way);
    }
}
