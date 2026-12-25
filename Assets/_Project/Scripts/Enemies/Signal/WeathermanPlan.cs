using System.Collections.Generic;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    public enum WeathermanAttack { None, Gust, Storm, Hail, Fog, Slam, Rest, Balloon, Open }

    // What the Weatherman does next, as plain C#: a gust, a weather, he reads his barometer (quiet, the umbrella hangs down).
    // The weathers take turns: storm, hail, fog. From 40 % on the balloon carries him, at once and then in place of every
    // second gust.
    public sealed class WeathermanPlan
    {
        public static readonly float[] Phases = { 0.4f };
        public const float Breather = 0.6f, SlamReach = 2.4f, SlamEvery = 6f;
        const float FirstAttack = 0.9f;

        static readonly WeathermanAttack[] weathers = { WeathermanAttack.Storm, WeathermanAttack.Hail, WeathermanAttack.Fog };

        float ready, nextSlam;
        int step, weather, round;
        bool begun, flies, flightDue;

        public void Reset() => begun = false;

        public void Inflate() => flies = flightDue = true;

        WeathermanAttack Now => step == 0 ? flies && round % 2 == 1 ? WeathermanAttack.Balloon : WeathermanAttack.Gust : step == 1 ? weathers[weather] : WeathermanAttack.Rest;

        public WeathermanAttack Next(float now, float distance)
        {
            if (!begun)
            {
                begun = true;
                ready = now + FirstAttack;
                nextSlam = now;
                step = weather = round = 0;
            }
            if (now < ready)
                return WeathermanAttack.None;
            if (flightDue)
                return WeathermanAttack.Balloon;
            if (Now != WeathermanAttack.Rest && distance <= SlamReach && now >= nextSlam)
                return WeathermanAttack.Slam;
            return Now;
        }

        // began: what this attack was when it began. Thrown on the ground (Open) it is over like any other.
        public void Done(WeathermanAttack began, float now)
        {
            ready = now + Breather;
            if (began == WeathermanAttack.Slam)
            {
                nextSlam = now + SlamEvery;
                return;
            }
            if (began == WeathermanAttack.Balloon && flightDue)
            {
                flightDue = false;
                // that was this round's flight: the next one begins with a gust
                step = 1;
                round = 1;
                return;
            }
            if (began != Now)
                return;
            if (step == 1)
                weather = (weather + 1) % weathers.Length;
            if (++step < 3)
                return;
            step = 0;
            round++;
        }
    }

    public static class WeathermanMath
    {
        // a hard gust along a line, twice
        public const float GustWarn = 1.2f, GustAgain = 1.1f, GustLock = 0.8f, GustHalf = 0.9f, GustLength = 14f, GustEnd = 0.35f, GustShove = 13f;
        public const int Gusts = 2;
        public const float HailCall = 1.3f, HailWarn = 1.1f, HailEvery = 0.38f, HailRadius = 1.75f, HailNear = 4.4f, HailFar = 7.5f;
        public const int HailStones = 10;
        // the storm gathers over him while he follows; then he stands, and it strikes the highest point beside him
        public const float StormRaise = 0.7f, StormFollow = 5f, StormStill = 0.9f, StormSpeed = 2.3f, StormRadius = 4f, StormEnd = 0.6f, RodReach = 4f;
        // small bolts at the player meanwhile
        public const float BoltWarn = 1.1f, BoltRadius = 1.5f, BoltFirst = 1.2f, BoltEvery = 1.7f;
        public const float FogSeconds = 4.6f, FogSpeed = 3.4f, FogBehind = 2.2f, FogTick = 0.55f, FogRadius = 8f;
        public const float SlamWarn = 1.3f, SlamRadius = 3.2f, SlamEnd = 0.5f;
        public const float RestSeconds = 2.8f, RestFactor = 1.1f, OpenSeconds = 4.2f, OpenFactor = 1.35f, FallSeconds = 0.5f, DownSeconds = 0.8f;
        // the umbrella stops nearly everything from the front; broken, it takes him a while to mend it
        public const float FrontHalfAngle = 70f, FrontFactor = 0.12f, BackHalfAngle = 60f, BackFactor = 1.15f, MendSeconds = 14f;
        public const float RiseSeconds = 1.2f, FlySeconds = 12f, FlyHeight = 4.4f, FlySpeed = 2f, FlyKeeps = 3.5f, FlyHailEvery = 1.15f, TetherHealth = 150f;

        public const float PlayerWalk = 4f * Pace.Walk;

        public static float StormSeconds => StormRaise + StormFollow + StormStill;

        public static float Busy(WeathermanAttack attack)
        {
            switch (attack)
            {
                case WeathermanAttack.Gust: return GustWarn + (Gusts - 1) * (GustEnd + GustAgain) + GustEnd;
                case WeathermanAttack.Storm: return StormSeconds + StormEnd;
                case WeathermanAttack.Hail: return HailCall + (HailStones - 1) * HailEvery + HailWarn;
                case WeathermanAttack.Fog: return FogSeconds + SlamWarn + SlamEnd;
                case WeathermanAttack.Slam: return SlamWarn + SlamEnd;
                case WeathermanAttack.Rest: return RestSeconds;
                case WeathermanAttack.Balloon: return RiseSeconds + FlySeconds + DownSeconds;
                case WeathermanAttack.Open: return OpenSeconds;
                default: return 0f;
            }
        }

        public static float FactorOf(WeathermanAttack attack) => attack == WeathermanAttack.Open ? OpenFactor : attack == WeathermanAttack.Rest ? RestFactor : 1f;

        // Does the umbrella stand between them? Not while it is broken, hangs down or is folded in the fog.
        public static bool Covers(WeathermanAttack attack, bool broken) =>
            !broken && attack != WeathermanAttack.Open && attack != WeathermanAttack.Rest && attack != WeathermanAttack.Fog;

        // The rod the lightning takes instead of him: the nearest in reach, -1 without one.
        public static int RodFor(IReadOnlyList<Vector3> rods, Vector3 boss)
        {
            int best = -1;
            float least = RodReach;
            for (int i = 0; i < rods.Count; i++)
            {
                float far = BossMath.FlatDistance(rods[i], boss);
                if (far > least)
                    continue;
                least = far;
                best = i;
            }
            return best;
        }
    }

    // The field of the weather garden (SignalLayout places the same pieces, WeathermanTests compares them).
    public static class WeathermanArena
    {
        public const float Leash = 32f;
        public static readonly Vector3 Home = new Vector3(96f, 8f, -91f);
        public static readonly Vector3[] Rods = { new Vector3(106f, 8f, -84.6f), new Vector3(105f, 8f, -94.4f), new Vector3(90.6f, 8f, -101f), new Vector3(82f, 8f, -95.8f) };
    }
}
