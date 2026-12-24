using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // When somebody new walks into a raid: rolled once at the start, a few times at most, never early and never two close
    // together (numbers per difficulty, DifficultyRules). A group that is due waits until the player has quiet; the gap then
    // counts from when it really came. Plain C#, driven by RaidArrivals.
    public sealed class ArrivalClock
    {
        // after this share of the raid's time nobody comes any more
        public const float LatestShare = 0.8f;
        // seconds of quiet after a fight, and after one with a boss
        public const float AfterFight = 25f, AfterBoss = 60f;
        // somebody who is due but finds no way in tries again after
        public const float RetrySeconds = 15f;

        readonly List<float> times = new List<float>();
        readonly float gap, latest;
        int next;
        float notBefore;

        public ArrivalClock(DifficultyRules.Row rules, float duration, System.Random random)
        {
            gap = rules.ArrivalGap;
            latest = duration * LatestShare;
            int groups = random.Next(rules.ArrivalsMin, Mathf.Max(rules.ArrivalsMin, rules.ArrivalsMax) + 1);
            while (groups > 0 && Spare(groups, rules) < 0f)
                groups--;
            float spare = groups > 0 ? Spare(groups, rules) : 0f;
            for (int i = 0; i < groups; i++)
                times.Add((float)random.NextDouble() * spare);
            times.Sort();
            for (int i = 0; i < groups; i++)
                times[i] += rules.FirstArrival + i * gap;
        }

        float Spare(int groups, DifficultyRules.Row rules) => latest - rules.FirstArrival - (groups - 1) * gap;

        public IReadOnlyList<float> Times => times;
        public int Left => times.Count - next;

        public bool Due(float elapsed, bool quiet) => quiet && next < times.Count && elapsed >= times[next] && elapsed >= notBefore && elapsed <= latest;

        public void Came(float elapsed)
        {
            next++;
            notBefore = elapsed + gap;
        }

        public void NoWayIn(float elapsed) => notBefore = elapsed + RetrySeconds;

        // Not while he fights, faces a boss or stands in an exit.
        public static bool Quiet(float sinceFight, float sinceBoss, bool nearBoss, bool inExit) => !nearBoss && !inExit && sinceFight >= AfterFight && sinceBoss >= AfterBoss;

        // How many come: rolled, but never more than the map may hold.
        public static int Size(DifficultyRules.Row rules, int alive, System.Random random) =>
            Mathf.Clamp(rules.Most - alive, 0, random.Next(rules.ArrivalSizeMin, Mathf.Max(rules.ArrivalSizeMin, rules.ArrivalSizeMax) + 1));
    }

    // Where they come in, and where they do not go. Plain C#.
    public static class ArrivalPlan
    {
        // out of sight and earshot: a shot of the player carries 22 m, a blast 28
        public const float FromPlayer = 55f;
        public const float FromBoss = 28f;
        // between two places of a round
        public const float NextMin = 12f, NextMax = 60f;
        public const int Places = 5;

        public static bool MayEnter(Vector3 at, Vector3 player, bool onScreen, IReadOnlyList<Vector3> bosses) =>
            !onScreen && Flat(at, player) >= FromPlayer && ClearOf(at, bosses, FromBoss);

        public static bool ClearOf(Vector3 at, IReadOnlyList<Vector3> places, float distance)
        {
            for (int i = 0; i < places.Count; i++)
                if (Flat(at, places[i]) < distance)
                    return false;
            return true;
        }

        // The mines at Checkpoint Zero lie on ground that can be walked on; nobody who knows the place goes through there.
        public static bool Dangerous(string mapId, Vector3 a, Vector3 b)
        {
            if (mapId != CheckpointPlan.MapId)
                return false;
            int steps = Mathf.Max(1, Mathf.CeilToInt(Flat(a, b)));
            for (int i = 0; i <= steps; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / (float)steps);
                foreach (Rect field in CheckpointPlan.MineFields)
                    if (p.x > field.xMin - 1f && p.x < field.xMax + 1f && p.z > field.yMin - 1f && p.z < field.yMax + 1f)
                        return true;
            }
            return false;
        }

        public static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    }
}
