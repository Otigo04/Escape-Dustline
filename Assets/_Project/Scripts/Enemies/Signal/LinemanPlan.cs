using System.Collections.Generic;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    public enum LinemanAttack { None, Bolt, Cables, Rest, Wires, Open, Dish, Butt }

    // What the Lineman does next, as plain C#. A round that can be learned: bolts, cables, bolts, he winds the drum (quiet),
    // up on the wires. Shot down from there he lies open. From half his health on the great dish takes the place of the
    // second bolts. The butt of his gun only for somebody on his toes.
    public sealed class LinemanPlan
    {
        public static readonly float[] Phases = { 0.5f };

        public const float Breather = 0.6f, GivesUp = 1.6f, BoltReach = 16f, ButtReach = 2.2f, ButtEvery = 5f;
        const float FirstAttack = 0.9f;

        static readonly LinemanAttack[] round = { LinemanAttack.Bolt, LinemanAttack.Cables, LinemanAttack.Bolt, LinemanAttack.Rest, LinemanAttack.Wires };

        float ready, nextButt;
        int at;
        bool begun, dishDue;

        public bool Dish { get; private set; }

        public void Reset() => begun = false;

        // Half his health is gone: the dish comes at once, and then in every round.
        public void WakeDish() => Dish = dishDue = true;

        LinemanAttack Now => at == 2 && Dish ? LinemanAttack.Dish : round[at];

        public LinemanAttack Next(float now, float distance, bool clearShot)
        {
            if (!begun)
            {
                begun = true;
                ready = now + FirstAttack;
                nextButt = now;
                at = 0;
            }
            if (now < ready)
                return LinemanAttack.None;
            if (dishDue)
                return LinemanAttack.Dish;
            LinemanAttack next = Now;
            if (next == LinemanAttack.Rest)
                return next;
            if (distance <= ButtReach && now >= nextButt)
                return LinemanAttack.Butt;
            if (next == LinemanAttack.Bolt && (!clearShot || distance > BoltReach))
            {
                if (now < ready + GivesUp)
                    return LinemanAttack.None;
                at++;
                next = Now;
            }
            return next;
        }

        public void Done(LinemanAttack attack, float now)
        {
            ready = now + Breather;
            if (attack == LinemanAttack.Butt)
            {
                nextButt = now + ButtEvery;
                return;
            }
            if (attack == LinemanAttack.Dish && dishDue)
            {
                dishDue = false;
                // not a second time in the same round
                at = 3;
                return;
            }
            // what he was shot out of is over too
            if (attack == LinemanAttack.Open)
                attack = LinemanAttack.Wires;
            if (attack == Now)
                at = (at + 1) % round.Length;
        }
    }

    // Times and sizes of the Lineman. All of it can be walked out of (LinemanTests).
    public static class LinemanMath
    {
        // a straight bolt: it follows, lies still for the last moment, then it is there at once
        public const float BoltWarn = 1.2f, BoltAgain = 1f, BoltLock = 0.7f, BoltHalf = 0.5f, BoltLength = 20f, BoltEnd = 0.25f;
        public const int Bolts = 3;
        // cables like the fingers of a hand: they never close a ring, and one can roll over them
        public const float CableThrow = 0.55f, CableGlow = 1.2f, CableLive = 6f, CableHalf = 0.35f, CableLength = 16f, CableDegrees = 36f, CableHurtsAgain = 0.9f, CableEnd = 0.6f;
        public const int Cables = 3;
        public const float RestSeconds = 2.6f, RestFactor = 1.1f;
        public const float ButtWarn = 0.9f, ButtRadius = 2.6f, ButtEnd = 0.5f;
        // on the wires: nothing hurts him, the masts of his rope can be shot
        public const float ClimbSeconds = 0.9f, WireHeight = 5.2f, WireSpeed = 5f, WireSeconds = 13f, FromMast = 2.4f, FallSeconds = 0.45f, DownSeconds = 0.6f;
        public const float DropWarn = 1.1f, DropEvery = 1.35f, DropRadius = 1.6f;
        public const float FuseHealth = 110f;
        public const float OpenSeconds = 4f, OpenFactor = 1.35f;
        // the dish goes round once; it begins behind the back of the player
        public const float DishWarn = 2.5f, DishTurn = 40f, DishHalf = 0.6f, DishFrom = 2.4f, DishLength = 24f, DishHurtsAgain = 1f, LightHeight = 1.1f;
        public const float DishSeconds = 360f / DishTurn;

        public const float PlayerWalk = 4f * Pace.Walk;

        public static float Busy(LinemanAttack attack)
        {
            switch (attack)
            {
                case LinemanAttack.Bolt: return BoltWarn + (Bolts - 1) * (BoltEnd + BoltAgain) + BoltEnd;
                case LinemanAttack.Cables: return CableThrow + CableEnd;
                case LinemanAttack.Rest: return RestSeconds;
                case LinemanAttack.Wires: return ClimbSeconds + WireSeconds + DownSeconds;
                case LinemanAttack.Open: return FallSeconds + OpenSeconds;
                case LinemanAttack.Dish: return DishWarn + DishSeconds;
                case LinemanAttack.Butt: return ButtWarn + ButtEnd;
                default: return 0f;
            }
        }

        public static float FactorOf(LinemanAttack attack) => attack == LinemanAttack.Open ? OpenFactor : attack == LinemanAttack.Rest ? RestFactor : 1f;

        // clockwise from above, like a turn around the vertical
        public static Vector3 Turned(Vector3 way, float degrees)
        {
            float sin = Mathf.Sin(degrees * Mathf.Deg2Rad), cos = Mathf.Cos(degrees * Mathf.Deg2Rad);
            return new Vector3(way.x * cos + way.z * sin, way.y, way.z * cos - way.x * sin);
        }

        public static Vector3 CableWay(Vector3 toPlayer, int i) => Turned(toPlayer, (i - (Cables - 1) * 0.5f) * CableDegrees);

        // Where the beam of the dish points, in degrees round the vertical, seconds after it began to burn.
        public static float DishAngle(float start, float side, float age) => start + side * Mathf.Clamp(age, 0f, DishSeconds) * DishTurn;

        public static float Bearing(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;

        // How long one rope takes him, and where on it he is.
        public static float RopeSeconds(Vector3 a, Vector3 b) => Mathf.Max(0.1f, (BossMath.FlatDistance(a, b) - 2f * FromMast) / WireSpeed);

        public static Vector3 OnRope(Vector3 a, Vector3 b, float share)
        {
            Vector3 way = b - a;
            way.y = 0f;
            float length = way.magnitude;
            return length < 2f * FromMast ? Vector3.Lerp(a, b, share) : a + way / length * Mathf.Lerp(FromMast, length - FromMast, Mathf.Clamp01(share));
        }

        // The mast he shoots his line to: the nearest one to him that is not next to the player.
        public static int FirstMast(IReadOnlyList<Vector3> masts, Vector3 boss, Vector3 player)
        {
            int best = 0;
            float least = float.PositiveInfinity;
            for (int i = 0; i < masts.Count; i++)
            {
                float way = BossMath.FlatDistance(masts[i], boss) + Mathf.Max(0f, 8f - BossMath.FlatDistance(masts[i], player)) * 4f;
                if (way >= least)
                    continue;
                least = way;
                best = i;
            }
            return best;
        }
    }

    // The square around the west dish (SignalLayout places the same pieces, LinemanTests compares them).
    public static class LinemanArena
    {
        public const float X = -82f, Z = 80f, MastRing = 18f, PlinthRing = 12.6f, PlinthHalf = 1.15f, Leash = 36f;
        public const int Masts = 3, Plinths = 6;

        public static readonly Vector3 Centre = new Vector3(X, 8f, Z);
        // before the dish, where one comes up from the farm
        public static readonly Vector3 Home = new Vector3(X, 8f, Z - 10.2f);

        public static Vector3 Mast(int i) => Centre + LinemanMath.Turned(Vector3.forward, i * 120f) * MastRing;
        public static Vector3 Plinth(int i) => Centre + LinemanMath.Turned(Vector3.forward, 30f + i * 60f) * PlinthRing;
    }
}
