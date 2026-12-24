using System;
using UnityEngine;

namespace Dustline.Enemies
{
    public enum ReaperAttack { None, Sweep, Sickle, Stalk, Harvest, Rows, Hands }

    // What the Reaper does next, as plain C#. Close: the sweep. Farther off with a clear line: the sickle. From the second
    // phase he hunts through the wheat, but only where some still stands. In the last phase he burns a side of his ring.
    // Rows reach a player behind cover, and at the start of the second and the last phase his harvest hands get up.
    public sealed class ReaperPlan
    {
        // at or below this share of his health
        public static readonly float[] Phases = { 0.65f, 0.3f };

        // after every attack at least this long nothing new begins; he gets faster from phase to phase
        static readonly float[] Breathers = { 0.9f, 0.65f, 0.45f };
        // how fast he walks, times his ordinary pace: in the end faster than the player, who has to break away
        static readonly float[] Paces = { 1.1f, 1.2f, 1.32f };
        // blows in one go, leaps out of one dive, sickles of one throw, sets of rows, scarecrows that get up
        static readonly int[] Sweeps = { 2, 2, 3 }, Leaps = { 1, 2, 3 }, Sickles = { 1, 2, 3 }, RowSets = { 2, 2, 3 }, HandCount = { 0, 3, 4 };

        static int At(int phase) => Mathf.Clamp(phase, 0, 2);
        public static float Breather(int phase) => Breathers[At(phase)];
        public static float Pace(int phase) => Paces[At(phase)];
        public static int SweepsIn(int phase) => Sweeps[At(phase)];
        public static int LeapsIn(int phase) => Leaps[At(phase)];
        public static int SicklesIn(int phase) => Sickles[At(phase)];
        public static int RowSetsIn(int phase) => RowSets[At(phase)];
        public static int HandsIn(int phase) => HandCount[At(phase)];

        public const float SweepReach = 4.2f;
        public const float SweepEvery = 2.2f;
        public const float SickleMin = 3.5f, SickleMax = 11f;
        public const float SickleEvery = 4f;
        public const float StalkEvery = 9f;
        public const float RowsMin = 3.2f, RowsMax = 13f;
        public const float RowsEvery = 8f;
        public const float HarvestEvery = 26f;
        // the field burns a second time only while this much of the ring stands, never a third time
        public const float HarvestNeeds = 0.6f;
        public const int HarvestsAtMost = 2;
        public const float HarvestRetry = 4f;

        const float FirstSickle = 1.5f, FirstRows = 5f, HandsRetry = 2f;

        float nextAny, nextSweep, nextSickle, nextStalk, nextHarvest, nextRows, nextHands;
        int harvests, handsPhase, phaseNow;
        bool begun;

        // No men come to him on this map: from the second phase on rows, sickle and the hunt through the wheat come sooner.
        public bool Furious;
        const float FuriousEvery = 0.75f;

        public ReaperAttack Last { get; private set; }

        // wheatNear: tall wheat he can reach. ring: share of the wheat ring that still stands, 0 to 1.
        public ReaperAttack Next(float now, int phase, float distance, bool clearShot, bool wheatNear, float ring)
        {
            if (!begun)
            {
                begun = true;
                nextSickle = now + FirstSickle;
                nextRows = now + FirstRows;
            }
            phaseNow = phase;
            if (now < nextAny)
                return ReaperAttack.None;

            if (phase >= 2 && now >= nextHarvest && (harvests == 0 || harvests < HarvestsAtMost && ring >= HarvestNeeds))
                return ReaperAttack.Harvest;
            if (HandsIn(phase) > 0 && handsPhase < phase && now >= nextHands)
                return ReaperAttack.Hands;
            if (distance <= SweepReach && now >= nextSweep)
                return ReaperAttack.Sweep;
            if (phase >= 1 && wheatNear && now >= nextStalk && Last != ReaperAttack.Stalk)
                return ReaperAttack.Stalk;
            // under the ground nothing stops them: they need no clear line
            if (distance >= RowsMin && distance <= RowsMax && now >= nextRows)
                return ReaperAttack.Rows;
            if (clearShot && distance >= SickleMin && distance <= SickleMax && now >= nextSickle)
                return ReaperAttack.Sickle;
            return ReaperAttack.None;
        }

        // The harvest was broken off before anything burned: it does not count, he tries again a little later.
        public void HarvestBroken(float now)
        {
            nextAny = now + Breather(phaseNow);
            nextHarvest = now + HarvestRetry;
        }

        // He was stopped before anybody got up.
        public void HandsBroken(float now)
        {
            nextAny = now + Breather(phaseNow);
            nextHands = now + HandsRetry;
        }

        // The attack is over, landed or broken off.
        public void Done(ReaperAttack attack, float now)
        {
            if (attack == ReaperAttack.None)
                return;
            Last = attack;
            nextAny = now + Breather(phaseNow);
            float pace = phaseNow > 0 && Furious ? FuriousEvery : 1f;
            switch (attack)
            {
                case ReaperAttack.Sweep: nextSweep = now + SweepEvery; break;
                case ReaperAttack.Sickle: nextSickle = now + SickleEvery * pace; break;
                case ReaperAttack.Stalk: nextStalk = now + StalkEvery * pace; break;
                case ReaperAttack.Rows: nextRows = now + RowsEvery * pace; break;
                case ReaperAttack.Hands: handsPhase = phaseNow; break;
                case ReaperAttack.Harvest:
                    harvests++;
                    nextHarvest = now + HarvestEvery;
                    nextSickle = now + SickleEvery;
                    break;
            }
        }
    }

    // Ways of the sickle, of the trail in the wheat and of the leap. Flat, on the ground.
    public static class ReaperMath
    {
        public const float SickleSpeed = 14f;
        public const float SickleHang = 0.25f;

        // Seconds from the hand and back into it.
        public static float SickleSeconds(float length) => 2f * length / SickleSpeed + SickleHang;

        // Metres from the hand after this many seconds in the air.
        public static float SickleAt(float age, float length)
        {
            float way = length / SickleSpeed;
            if (age <= way)
                return Mathf.Max(0f, age) * SickleSpeed;
            return age <= way + SickleHang ? length : Mathf.Max(0f, length - (age - way - SickleHang) * SickleSpeed);
        }

        public static bool SickleReturns(float age, float length) => age > length / SickleSpeed + SickleHang * 0.5f;

        static readonly float[] Turns = { 0f, 25f, -25f, 50f, -50f, 80f, -80f, 110f, -110f };

        // The way towards goal that stays in the tall wheat; zero if there is none.
        public static Vector3 Steer(Vector3 at, Vector3 goal, Func<Vector3, bool> tall, float look)
        {
            Vector3 to = goal - at;
            to.y = 0f;
            if (to.sqrMagnitude < 0.01f)
                return Vector3.zero;
            to.Normalize();
            foreach (float turn in Turns)
            {
                Vector3 way = Quaternion.Euler(0f, turn, 0f) * to;
                if (tall(at + way * look) && tall(at + way * (look * 0.5f)))
                    return way;
            }
            return Vector3.zero;
        }

        // The nearest place where the wheat is deep enough to dive into. reach: can he run there in a straight line?
        public static bool FindWheat(Vector3 at, Func<Vector3, bool> tall, float within, out Vector3 spot, Func<Vector3, bool> reach = null)
        {
            const int Ways = 20;
            for (float r = 0f; r <= within; r += 1.5f)
                for (int i = 0; i < Ways; i++)
                {
                    Vector3 way = Quaternion.Euler(0f, i * 360f / Ways, 0f) * Vector3.forward;
                    spot = at + way * r;
                    if (tall(spot) && tall(spot + way * 1.5f) && tall(spot + Vector3.Cross(Vector3.up, way)) && tall(spot - Vector3.Cross(Vector3.up, way)) && (reach == null || reach(spot)))
                        return true;
                }
            spot = at;
            return false;
        }

        // Point i of count on one side of the ring round home, the middle one towards the direction.
        public static Vector3 RingPoint(Vector3 home, Vector3 toward, float radius, int i, int count, float degrees)
        {
            toward.y = 0f;
            if (toward.sqrMagnitude < 0.0001f)
                toward = Vector3.forward;
            float turn = count > 1 ? Mathf.Lerp(-degrees * 0.5f, degrees * 0.5f, i / (count - 1f)) : 0f;
            return home + Quaternion.Euler(0f, turn, 0f) * toward.normalized * radius;
        }

        // Share of the leap that is behind him at this second.
        public static float LeapWay(float age, float start, float land) => Mathf.InverseLerp(start, land, age);

        public static float LeapHeight(float way) => 4f * way * (1f - way);

        // Where to aim at somebody who keeps running like this, so that walking in a circle does not help.
        public const float LongestLead = 3.5f;

        public static Vector3 Lead(Vector3 at, Vector3 speed, float seconds)
        {
            speed.y = 0f;
            return at + Vector3.ClampMagnitude(speed * seconds, LongestLead);
        }

        // The rows of one set as turns from the middle: three with room between them, then four through that room.
        public const float RowTurn = 36f, RowWidth = 1.5f, RowLength = 15f, RowSpeed = 22f;

        public static int RowsOf(int set) => set % 2 == 0 ? 3 : 4;

        public static float RowAngle(int set, int i) => (i - (RowsOf(set) - 1) * 0.5f) * RowTurn;
    }
}
