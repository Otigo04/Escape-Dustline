using System;
using System.Collections.Generic;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    public enum LampmanAttack { None, Guns, Reload, Beam, Sweep, Barrage, Slam, Cool }

    // What the Lampman does next, as plain C#. His fight goes in rounds that can be learned: the machine gun, he reloads,
    // two different things out of beam, sweep and barrage, the lamp cools. Reload and Cool are the quiet times: he stands
    // there and does nothing. Only the big box on somebody's toes comes in between. A player who stays behind a rock
    // does not stop the round, the gun is skipped then. The same in both halves of the fight.
    public sealed class LampmanPlan
    {
        // at half his health: Eternal Death
        public static readonly float[] Phases = { 0.5f };

        // between two attacks, and how long he looks for a line before he does something that needs none
        public const float Breather = 0.7f, GivesUp = 2f;
        public const float GunReach = 15f, SlamReach = 3f, SlamEvery = 6f;
        const float FirstAttack = 0.9f;

        static readonly LampmanAttack[] heavy = { LampmanAttack.Beam, LampmanAttack.Barrage, LampmanAttack.Sweep };

        readonly System.Random random;
        readonly LampmanAttack[] round = { LampmanAttack.Guns, LampmanAttack.Reload, LampmanAttack.None, LampmanAttack.None, LampmanAttack.Cool };
        float ready, waits, nextSlam;
        int at;
        LampmanAttack left = LampmanAttack.Sweep;
        bool begun;

        public LampmanPlan(int seed) => random = new System.Random(seed);

        public static bool IsQuiet(LampmanAttack attack) => attack == LampmanAttack.Reload || attack == LampmanAttack.Cool;

        // The player left, or Eternal Death is over: from the first shots again.
        public void Reset() => begun = false;

        public LampmanAttack Next(float now, float distance, bool clearShot)
        {
            if (!begun)
            {
                begun = true;
                ready = now + FirstAttack;
                nextSlam = now;
                Shuffle();
            }
            if (now < ready)
                return LampmanAttack.None;
            LampmanAttack next = round[at];
            // the quiet times are his word: nobody gets the box on the head in them
            if (IsQuiet(next))
                return next;
            if (distance <= SlamReach && now >= nextSlam)
                return LampmanAttack.Slam;
            if (next == LampmanAttack.Guns && (!clearShot || distance > GunReach))
            {
                if (now < ready + GivesUp)
                    return LampmanAttack.None;
                // no gun, no reload
                at += 2;
                next = round[at];
            }
            return next;
        }

        public void Done(LampmanAttack attack, float now)
        {
            ready = now + (IsQuiet(attack) ? Breather * 0.5f : Breather);
            if (attack == LampmanAttack.Slam)
            {
                nextSlam = now + SlamEvery;
                return;
            }
            if (attack == LampmanAttack.None || attack != round[at])
                return;
            // the gun is empty and the lamp hot at once: no walk in between
            if (at + 1 < round.Length && IsQuiet(round[at + 1]))
                ready = now;
            if (++at >= round.Length)
                Shuffle();
        }

        // Two different heavy ones; the one left out comes for sure the next time.
        void Shuffle()
        {
            at = 0;
            int other = random.Next(heavy.Length);
            while (heavy[other] == left)
                other = (other + 1) % heavy.Length;
            bool first = random.Next(2) == 0;
            round[2] = first ? left : heavy[other];
            round[3] = first ? heavy[other] : left;
            foreach (LampmanAttack a in heavy)
                if (a != round[2] && a != round[3])
                {
                    left = a;
                    break;
                }
        }
    }

    // Times and sizes of the Lampman, and the rules of Eternal Death.
    public static class LampmanMath
    {
        // the machine gun: the aim lies still for the last moment before every salvo
        public const float GunWarn = 0.9f, GunLock = 0.4f, GunAgain = 0.65f, GunCone = 13f, GunHeight = 1.3f, GunRange = 15f, ShotEvery = 0.11f, GunNear = 2.5f;
        public const int Salvos = 3, Shots = 7;
        public const float SalvoSeconds = ShotEvery * Shots;
        // quiet times: what he takes meanwhile
        public const float ReloadSeconds = 3f, CoolSeconds = 3.6f, ReloadFactor = 1.1f, CoolFactor = 1.25f;
        // the beam: shown, still for the last moment, then it stands for a while. Twice.
        public const float BeamWarn = 1.3f, BeamAgain = 1.05f, BeamLock = 0.75f, BeamStands = 0.35f, BeamHalf = 0.55f, BeamLength = 26f;
        public const int Beams = 2;
        // the slow one goes over the player from one side to the other
        public const float SweepWarn = 1.4f, SweepDegrees = 84f, SweepTurn = 23f, SweepSeconds = SweepDegrees / SweepTurn, SweepHurtsAgain = 0.8f;
        // from above: every other shell is meant for him, the rest falls round him
        public const float BarrageCall = 1.3f, ShellWarn = 1.15f, ShellEvery = 0.4f, ShellRadius = 1.9f, ShellNear = 4.6f, ShellFar = 7.5f;
        public const int Shells = 8;
        public const float SlamWarn = 1.3f, SlamRadius = 3.4f, SlamEnd = 0.5f;

        // Eternal Death
        public const float AimSeconds = 5f, DeathStands = 0.9f, DeathHalf = 0.7f, RiseWarn = 1.2f, RiseSeconds = 0.7f, SinkSeconds = 1.6f;
        public const int DeathShots = 3;
        public const float Gloom = 0.8f, GloomSeconds = 1.2f;
        public const float ShortestPause = 1.6f, LongestPause = 7f;
        // a walking player, and how long he needs to see where to go
        public const float PlayerWalk = 4f * Pace.Walk, React = 0.6f;
        // a middle of a body this far inside the edge of the shadow is surely safe
        public const float ShadowMargin = 0.2f;
        const float BodyHalf = 0.45f, BossHalf = 1.1f;

        public static float Busy(LampmanAttack attack)
        {
            switch (attack)
            {
                case LampmanAttack.Guns: return GunWarn + SalvoSeconds + (Salvos - 1) * (GunAgain + SalvoSeconds);
                case LampmanAttack.Reload: return ReloadSeconds;
                case LampmanAttack.Beam: return BeamWarn + BeamStands + (Beams - 1) * (BeamAgain + BeamStands);
                case LampmanAttack.Sweep: return SweepWarn + SweepSeconds;
                case LampmanAttack.Barrage: return BarrageCall + (Shells - 1) * ShellEvery + ShellWarn;
                case LampmanAttack.Slam: return SlamWarn + SlamEnd;
                case LampmanAttack.Cool: return CoolSeconds;
                default: return 0f;
            }
        }

        public static float FactorOf(LampmanAttack attack) => attack == LampmanAttack.Cool ? CoolFactor : attack == LampmanAttack.Reload ? ReloadFactor : 1f;

        // Degrees to the side of the player at which the slow beam is now.
        public static float SweepAngle(float age) => -SweepDegrees * 0.5f + Mathf.Clamp(age * SweepTurn, 0f, SweepDegrees);

        // A shot of the gun: from the barrel to where the shown direction reaches the player, at the height of a body. The
        // barrel is high and at his side, so the bullet comes down and inwards. Never from behind somebody who stands
        // closer than the barrel is long. feet: the ground under him, way: level.
        public static (Vector3 from, Vector3 to) GunShot(Vector3 barrel, Vector3 feet, Vector3 way, float distance)
        {
            const float Before = 0.7f;
            float over = Vector3.Dot(barrel - feet, way) - (distance - Before);
            if (over > 0f)
                barrel -= way * over;
            return (barrel, (feet + way * distance + Vector3.up * GunHeight - barrel).normalized);
        }

        public static Vector3 Turned(Vector3 way, float degrees) => Quaternion.Euler(0f, degrees, 0f) * way;

        // Where shell i comes down. turn and far (0 to 1) are thrown by the caller.
        public static Vector3 Shell(int i, Vector3 player, float turn, float far) =>
            i % 2 == 0 ? player : player + Turned(Vector3.forward, turn * 360f) * Mathf.Lerp(ShellNear, ShellFar, far);

        // Is this stone between the lamp and the middle of somebody? He has to be past the middle of it.
        public static bool Covered(Vector3 lamp, Vector3 body, Vector3 stone, float radius, float margin = 0f)
        {
            Vector2 way = Flat(body - lamp), to = Flat(stone - lamp);
            float length = way.magnitude;
            if (length < 0.01f)
                return false;
            way /= length;
            float along = Vector2.Dot(to, way);
            return along > 0f && along < length && Mathf.Abs(to.x * way.y - to.y * way.x) < radius - margin;
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        // How far somebody has to walk at most to stand behind the nearest of these stones. With every way round a stone or
        // the boss on the straight line, so it is rather too long than too short.
        public static float WayToCover(Vector3 player, Vector3 middle, IReadOnlyList<Vector3> stones, float radius)
        {
            float best = float.PositiveInfinity;
            for (int i = 0; i < stones.Count; i++)
                if (Covered(middle, player, stones[i], radius, ShadowMargin))
                    return 0f;
            for (int i = 0; i < stones.Count; i++)
            {
                Vector2 away = Flat(stones[i] - middle).normalized;
                Vector2 goal = Flat(stones[i]) + away * (radius + BodyHalf + 0.1f), from = Flat(player);
                float way = Vector2.Distance(from, goal) + Round(from, goal, Flat(middle), BossHalf + BodyHalf);
                for (int k = 0; k < stones.Count; k++)
                    way += Round(from, goal, Flat(stones[k]), radius + BodyHalf);
                best = Mathf.Min(best, way);
            }
            return best;
        }

        // The extra way round a circle that lies on a line: at most half its edge instead of its width.
        static float Round(Vector2 from, Vector2 to, Vector2 centre, float radius)
        {
            Vector2 way = to - from;
            float t = way.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(centre - from, way) / way.sqrMagnitude);
            return Vector2.Distance(centre, from + way * t) < radius ? (Mathf.PI - 2f) * radius : 0f;
        }

        // How long he waits before he takes aim: so long that even a slow walker gets behind a stone that still stands before
        // the shot, wherever he is and whichever stones are gone.
        public static float Pause(float wayToCover) =>
            float.IsInfinity(wayToCover) ? ShortestPause : Mathf.Clamp(wayToCover / PlayerWalk + React - AimSeconds, ShortestPause, LongestPause);

        // Every step of the count: 5 when he takes aim, 1 in the last second.
        public static int Count(float age) => Mathf.Clamp(Mathf.CeilToInt(AimSeconds - age), 1, Mathf.CeilToInt(AimSeconds));
    }
}
