using UnityEngine;

namespace Dustline.Enemies
{
    // The rules behind the industrial enemies and bosses as plain C#, so they can be tested without a scene.
    public static class BossMath
    {
        public const float HealPerSecond = 0.04f;
        public const float GridFactor = 0.5f;
        public const float MaskOffFactor = 1.2f;
        public const float StunFactor = 2f;
        public const float StunSeconds = 2.5f;

        // Which phase a boss with this share of its health is in: how many of the thresholds (falling) it is at or below.
        public static int PhaseFor(float fraction, float[] phaseAt)
        {
            int phase = 0;
            while (phaseAt != null && phase < phaseAt.Length && fraction <= phaseAt[phase])
                phase++;
            return phase;
        }

        // The Dynamo takes only a part of the damage while one of her fuse boxes is alive.
        public static float ShieldedBy(int boxesAlive) => boxesAlive > 0 ? GridFactor : 1f;

        // Health given back in this time by a boss that went home.
        public static float Healing(float maxHealth, float dt) => maxHealth * HealPerSecond * Mathf.Max(0f, dt);

        // A player who shoots him from outside the arena is hunted this much farther, and nothing heals meanwhile.
        public const float ProvokedLeash = 16f;
        public const float ProvokedSeconds = 5f;

        public static float Leash(float leash, bool provoked) => provoked ? leash + ProvokedLeash : leash;

        public static bool Heals(bool leashed, bool provoked) => leashed && !provoked;

        public static float FlatDistance(Vector3 a, Vector3 b)
        {
            float x = a.x - b.x, z = a.z - b.z;
            return Mathf.Sqrt(x * x + z * z);
        }

        // Has the player left the fight? Once out he has to come a little closer again, so the boss does not dither.
        public static bool OutOfLeash(Vector3 home, Vector3 player, float leash, bool wasOut) =>
            FlatDistance(home, player) > (wasOut ? leash - 4f : leash);

        // Is the point inside a cone (flat) of this range and full opening angle?
        public static bool InSector(Vector3 origin, Vector3 forward, Vector3 point, float range, float degrees)
        {
            Vector3 to = point - origin;
            to.y = 0f;
            forward.y = 0f;
            if (to.sqrMagnitude > range * range)
                return false;
            return to.sqrMagnitude < 0.01f || Vector3.Angle(forward, to) <= degrees * 0.5f;
        }

        // Is the point inside a straight lane (flat) from origin?
        public static bool InLane(Vector3 origin, Vector3 direction, Vector3 point, float length, float halfWidth)
        {
            Vector3 to = point - origin;
            to.y = 0f;
            direction.y = 0f;
            direction.Normalize();
            float along = Vector3.Dot(to, direction);
            return along >= -halfWidth && along <= length + halfWidth && (to - direction * along).sqrMagnitude <= halfWidth * halfWidth;
        }

        // The direction of bullet i of a fan with even gaps, so there is always a way between two bullets.
        public static Vector3 Fan(Vector3 forward, int i, int count, float degrees)
        {
            float angle = count <= 1 ? 0f : Mathf.Lerp(-degrees * 0.5f, degrees * 0.5f, i / (count - 1f));
            float sin = Mathf.Sin(angle * Mathf.Deg2Rad), cos = Mathf.Cos(angle * Mathf.Deg2Rad);
            return new Vector3(forward.x * cos + forward.z * sin, forward.y, forward.z * cos - forward.x * sin);
        }
    }

    // Counts up the phases of a boss, one at a time and never back: a boss that heals does not start over.
    public sealed class PhaseGate
    {
        public int Phase { get; private set; }

        // True once for every threshold passed. Call it until it returns false: a big hit can pass two at once.
        public bool Advance(float fraction, float[] phaseAt)
        {
            if (BossMath.PhaseFor(fraction, phaseAt) <= Phase)
                return false;
            Phase++;
            return true;
        }
    }

    public enum ChargeStep { Idle, Warn, Run, Stunned }

    // The Compactor's charge: warned, then straight ahead until the way is run or a wall ends it, which stuns him.
    public sealed class ChargeState
    {
        readonly float warnSeconds, speed, stunSeconds;
        float left, metersLeft;

        public ChargeState(float warnSeconds, float speed, float stunSeconds)
        {
            this.warnSeconds = warnSeconds;
            this.speed = speed;
            this.stunSeconds = stunSeconds;
        }

        public ChargeStep Step { get; private set; }
        // how far the warning has filled, 0 to 1
        public float Warned => Step == ChargeStep.Warn ? 1f - left / warnSeconds : Step == ChargeStep.Idle ? 0f : 1f;

        public void Begin(float meters)
        {
            Step = ChargeStep.Warn;
            left = warnSeconds;
            metersLeft = meters;
        }

        public void Cancel() => Step = ChargeStep.Idle;

        // One frame. hitWall: something solid is right ahead (only counts while running). Returns the speed to move with.
        public float Tick(float dt, bool hitWall)
        {
            switch (Step)
            {
                case ChargeStep.Warn:
                    left -= dt;
                    if (left <= 0f)
                        Step = ChargeStep.Run;
                    return 0f;
                case ChargeStep.Run:
                    if (hitWall)
                    {
                        Step = ChargeStep.Stunned;
                        left = stunSeconds;
                        return 0f;
                    }
                    metersLeft -= speed * dt;
                    if (metersLeft <= 0f)
                        Step = ChargeStep.Idle;
                    return speed;
                case ChargeStep.Stunned:
                    left -= dt;
                    if (left <= 0f)
                        Step = ChargeStep.Idle;
                    return 0f;
                default:
                    return 0f;
            }
        }
    }
}
