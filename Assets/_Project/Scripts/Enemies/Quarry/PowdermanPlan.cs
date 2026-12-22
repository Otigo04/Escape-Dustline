using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Enemies
{
    public enum PowdermanAttack { None, Sticks, Keg, Drill, Slam, Clear, BigOne, ShortFuse }

    // What the Powderman does next, as plain C#. Close: the plunger box. Farther off he takes turns with sticks, a keg and a
    // drill line, two or three in a row before he breathes. From 65 % on he blows up the rock somebody hides behind and,
    // now and then, everything at once. From 30 % on he lights the barrel on his own back.
    public sealed class PowdermanPlan
    {
        // at or below this share of his health
        public static readonly float[] Phases = { 0.65f, 0.3f };

        // nothing new begins for this long after a chain of attacks; inside a chain only the gap
        static readonly float[] Breathers = { 0.9f, 0.65f, 0.45f };
        public const float ChainGap = 0.15f;
        // attacks that follow the first one of a chain, blows of the box in one go, sets of sticks, kegs, drill rows
        static readonly int[] Chains = { 1, 2, 2 }, Slams = { 1, 2, 2 }, StickSets = { 1, 1, 2 }, Kegs = { 1, 1, 2 }, Rows = { 1, 2, 2 };
        // times his ordinary walk
        static readonly float[] Paces = { 1.1f, 1.2f, 1.3f };

        static int At(int phase) => Mathf.Clamp(phase, 0, 2);
        public static float Breather(int phase) => Breathers[At(phase)];
        public static float Pace(int phase) => Paces[At(phase)];
        public static int ChainIn(int phase) => Chains[At(phase)];
        public static int SlamsIn(int phase) => Slams[At(phase)];
        public static int StickSetsIn(int phase) => StickSets[At(phase)];
        public static int KegsIn(int phase) => Kegs[At(phase)];
        public static int RowsIn(int phase) => Rows[At(phase)];

        // He never blasts away more than this: two rocks stay for The Big One, in the last phase one.
        public static int RocksKept(int phase) => phase >= 2 ? 1 : 2;
        public static bool MayClear(int phase, int standing) => phase >= 1 && standing > RocksKept(phase);

        public const float SlamReach = 3.6f;
        public const float SticksMin = 2.5f, SticksMax = 17f;
        public const float KegMin = 3.5f, KegMax = 16f;
        public const float DrillMin = 3f, DrillMax = 14f;
        public const float SlamEvery = 1.4f, SticksEvery = 1.5f, KegEvery = 6f, DrillEvery = 5.5f, ClearEvery = 8f, BigEvery = 26f, FuseEvery = 15f;
        const float FirstAttack = 0.8f, Retry = 3f;

        readonly System.Random random;
        readonly PowdermanAttack[] ready = new PowdermanAttack[3];
        float nextAny, nextSlam, nextSticks, nextKeg, nextDrill, nextClear, nextBig, nextFuse;
        int chained;
        bool begun;

        public PowdermanPlan(int seed) => random = new System.Random(seed);

        public PowdermanAttack Last { get; private set; }

        // The player left and may come back: the fight begins like the first time.
        public void Reset()
        {
            begun = false;
            chained = 0;
            Last = PowdermanAttack.None;
        }

        // hidden: a rock he can blow up is between them. circling: the player runs round something.
        public PowdermanAttack Next(float now, int phase, float distance, bool clearShot, bool hidden, int rocks, bool circling)
        {
            if (!begun)
            {
                begun = true;
                nextAny = now + FirstAttack;
                nextSlam = nextSticks = nextKeg = nextDrill = nextClear = nextBig = nextFuse = now;
            }
            if (now < nextAny)
                return PowdermanAttack.None;

            if (phase >= 2 && now >= nextFuse && Last != PowdermanAttack.BigOne)
                return PowdermanAttack.ShortFuse;
            if (phase >= 1 && now >= nextBig && Last != PowdermanAttack.ShortFuse)
                return PowdermanAttack.BigOne;
            if (hidden && MayClear(phase, rocks) && now >= nextClear)
                return PowdermanAttack.Clear;
            if (distance <= SlamReach && now >= nextSlam)
                return PowdermanAttack.Slam;

            int count = 0;
            if (distance >= SticksMin && distance <= SticksMax && now >= nextSticks)
                ready[count++] = PowdermanAttack.Sticks;
            // whoever runs in circles gets what reaches him there
            if (clearShot && !circling && distance >= KegMin && distance <= KegMax && now >= nextKeg)
                ready[count++] = PowdermanAttack.Keg;
            if (distance >= DrillMin && distance <= DrillMax && now >= nextDrill)
                ready[count++] = PowdermanAttack.Drill;
            if (count == 0)
                return PowdermanAttack.None;
            int pick = random.Next(count);
            // the same thing twice only when nothing else is ready
            return count > 1 && ready[pick] == Last ? ready[(pick + 1) % count] : ready[pick];
        }

        // He was stopped before anything went off.
        public void Broken(PowdermanAttack attack, float now, int phase)
        {
            if (attack == PowdermanAttack.None)
                return;
            nextAny = now + Breather(phase);
            chained = 0;
            if (attack == PowdermanAttack.BigOne)
                nextBig = now + Retry;
            else if (attack == PowdermanAttack.ShortFuse)
                nextFuse = now + Retry;
        }

        public void Done(PowdermanAttack attack, float now, int phase)
        {
            if (attack == PowdermanAttack.None)
                return;
            Last = attack;
            bool big = attack == PowdermanAttack.BigOne || attack == PowdermanAttack.ShortFuse;
            chained = !big && chained < ChainIn(phase) ? chained + 1 : 0;
            nextAny = now + (chained > 0 ? ChainGap : Breather(phase));
            switch (attack)
            {
                case PowdermanAttack.Slam: nextSlam = now + SlamEvery; break;
                case PowdermanAttack.Sticks: nextSticks = now + SticksEvery; break;
                case PowdermanAttack.Keg: nextKeg = now + KegEvery; break;
                case PowdermanAttack.Drill: nextDrill = now + DrillEvery; break;
                case PowdermanAttack.Clear: nextClear = now + ClearEvery; break;
                case PowdermanAttack.BigOne: nextBig = now + BigEvery; break;
                case PowdermanAttack.ShortFuse: nextFuse = now + FuseEvery; break;
            }
        }
    }

    // Which way somebody runs, and whether he runs round something: his turn is followed like his speed, so a circle is no
    // safer than a straight line.
    public sealed class RunnerWatch
    {
        const float Sample = 0.08f, Lost = 0.5f, Fastest = 6f, Runs = 1.5f;
        // so far round in one direction without a stop
        public const float CircleDegrees = 200f;

        Vector3 last, heading;
        float seen = float.NegativeInfinity;

        public Vector3 Speed { get; private set; }
        // degrees per second, + is to his right
        public float Turn { get; private set; }
        public float Circled { get; private set; }
        public bool Circling => Mathf.Abs(Circled) >= CircleDegrees;

        public void See(Vector3 at, float now)
        {
            float passed = now - seen;
            if (passed < Sample)
                return;
            if (passed > Lost)
            {
                Speed = heading = Vector3.zero;
                Turn = Circled = 0f;
            }
            else
            {
                Vector3 raw = at - last;
                raw.y = 0f;
                raw = Vector3.ClampMagnitude(raw / passed, Fastest);
                bool running = raw.magnitude > Runs && heading.magnitude > Runs;
                float angle = running ? PowdermanMath.SignedAngle(heading, raw) : 0f;
                Turn = running ? Mathf.Lerp(Turn, angle / passed, 0.4f) : 0f;
                Circled = !running || Mathf.Abs(angle) < 1.5f || angle * Circled < 0f ? Circled * 0.8f : Circled + angle;
                Speed = Vector3.Lerp(Speed, raw, 0.6f);
                heading = raw;
            }
            last = at;
            seen = now;
        }

        // Where he is after this time if he goes on straight, or on his circle.
        public Vector3 Straight(Vector3 at, float seconds) => ReaperMath.Lead(at, Speed, seconds);
        public Vector3 Round(Vector3 at, float seconds) => PowdermanMath.Arc(at, Speed, Turn, seconds);
    }

    // Times, ways and shapes of his attacks. Flat, on the ground, seconds from the start of the attack.
    public static class PowdermanMath
    {
        // three sticks: at him, ahead of him, and round the corner he is about to take
        public const int Sticks = 3;
        public const float StickWarn = 1.2f, StickGap = 0.45f, StickRelease = 0.35f, StickRadius = 2.3f;

        public static Vector3 StickTarget(int i, Vector3 at, RunnerWatch runner) =>
            i == 0 ? at : i == 1 ? runner.Straight(at, StickWarn) : runner.Round(at, StickWarn);

        // the row that walks towards the player; the second one crosses his way
        public const int DrillCharges = 7;
        public const float DrillWarn = 1f, DrillStep = 0.13f, DrillGap = 1.9f, DrillFirst = 1.7f, DrillRadius = 1.5f, DrillCross = 0.55f;

        public static float DrillAt(int row, int i) => row * DrillCross + DrillWarn + i * DrillStep;

        public static Vector3 DrillPoint(Vector3 from, Vector3 way, int i) => from + way * (DrillFirst + i * DrillGap);

        // The second row lies across the first one with its middle where the player will be.
        public static Vector3 CrossStart(Vector3 middle, Vector3 across) => middle - across * (DrillFirst + (DrillCharges - 1) * 0.5f * DrillGap);

        public static float CrossLead => DrillWarn + (DrillCharges - 1) * 0.5f * DrillStep;

        public const float SlamWarn = 0.8f, SlamRadius = 4f;

        public const float KegWarn = 0.9f, KegLock = 0.35f, KegSpeed = 7.5f, KegRadius = 3f, KegTouch = 1.1f, KegLength = 24f, KegTurn = 24f;
        public const int KegBounces = 2;

        // The way of the keg: corners from the hand to where it goes off. cast: how far it is free in this direction, and the
        // face of what stops it (zero: nothing).
        public static void KegPath(Vector3 from, Vector3 way, Func<Vector3, Vector3, float, (float free, Vector3 face)> cast, List<Vector3> corners)
        {
            corners.Clear();
            corners.Add(from);
            float left = KegLength;
            for (int i = 0; i <= KegBounces && left > 0.1f; i++)
            {
                (float free, Vector3 face) = cast(from, way, left);
                from += way * free;
                corners.Add(from);
                left -= free;
                face.y = 0f;
                if (face.sqrMagnitude < 0.01f)
                    return;
                way = Vector3.Reflect(way, face.normalized);
                way.y = 0f;
                way.Normalize();
            }
        }

        public const float ClearRelease = 0.5f, ClearLies = 1.1f, ClearWarn = 1.7f, ClearRadius = 3.4f;

        // The Big One: everything up to here, half of it farther off, nothing behind a rock
        public const float HornWarn = 4f, WaveSpeed = 26f, WaveEdge = 13f, WaveReach = 28f;

        // Is this point behind the rock, seen from the blast?
        public static bool InShadow(Vector3 blast, Vector3 at, Vector3 rock, float halfWidth)
        {
            Vector3 way = at - blast, to = rock - blast;
            way.y = to.y = 0f;
            float far = way.magnitude;
            if (far < 0.1f || to.magnitude > far)
                return false;
            float along = Vector3.Dot(to, way) / far;
            return along > 0f && (to - way * (along / far)).magnitude <= halfWidth;
        }

        // Share of the damage at this point: 0, 0.5 or 1.
        public static float WaveShare(Vector3 blast, Vector3 at, bool covered)
        {
            float far = BossMath.FlatDistance(blast, at);
            return covered || far > WaveReach ? 0f : far > WaveEdge ? 0.5f : 1f;
        }

        // he lights the barrel, runs, and stands still for the last moment: the time to get away
        public const float FuseLight = 0.7f, FuseSeconds = 5f, FuseLock = 1.1f, FuseSpeed = 5.6f, FuseTurn = 130f, FuseRadius = 5f, BackDegrees = 150f;

        // Did this hit land on the barrel on his back?
        public static bool HitsBack(Vector3 forward, Vector3 centre, Vector3 hit)
        {
            Vector3 to = hit - centre;
            to.y = 0f;
            return to.magnitude > 0.05f && Mathf.Abs(SignedAngle(new Vector3(-forward.x, 0f, -forward.z), to)) <= BackDegrees * 0.5f;
        }

        public static float SignedAngle(Vector3 from, Vector3 to) =>
            Mathf.Atan2(from.z * to.x - from.x * to.z, from.x * to.x + from.z * to.z) * Mathf.Rad2Deg;

        // Turned to the right by these degrees.
        public static Vector3 Turned(Vector3 way, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
            return new Vector3(way.x * cos + way.z * sin, 0f, way.z * cos - way.x * sin);
        }

        public static Vector3 TurnTowards(Vector3 way, Vector3 goal, float degrees) =>
            Turned(way, Mathf.Clamp(SignedAngle(way, goal), -degrees, degrees));

        public static Vector3 Arc(Vector3 at, Vector3 speed, float turn, float seconds)
        {
            const int Steps = 12;
            float dt = seconds / Steps;
            speed.y = 0f;
            for (int i = 0; i < Steps; i++)
                at += Turned(speed, turn * dt * (i + 0.5f)) * dt;
            return at;
        }
    }
}
