using System.Collections.Generic;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.Enemies
{
    public enum SwitchmanAttack { None, Lever, Points, Lantern, Turntable, LastTrain }

    // The light in his hand. Green: he comes to you. Red: something else does.
    public enum LanternSignal { Off, Green, Red }

    // What the Switchman does next, as plain C#. He always announces it first: the lantern changes its colour, and for at
    // least Lead seconds nothing begins. A green light may take as long as the walk; a red one that finds no way turns green.
    public sealed class SwitchmanPlan
    {
        // at or below this share of his health
        public static readonly float[] Phases = { 0.65f, 0.3f };

        // the lantern shows the colour of an attack at least this long before it begins
        public const float Lead = 0.7f;
        // after every attack at least this long nothing new begins
        public const float Breather = 1.2f;
        public const float LeverReach = 3.4f;
        // he runs after nobody for longer than this
        public const float HuntSeconds = 4.5f;
        public const float RedPatience = 2.5f;
        public const float PointsEvery = 6f, LanternEvery = 9f, TurntableEvery = 17f, LastTrainEvery = 34f, LastTrainRetry = 4f;
        public const float LanternMin = 3f, LanternMax = 12f;
        // closer than this he would rather use the lever
        public const float Close = 5f;
        const int SameColour = 2;

        float nextAny, nextPoints, nextLantern, nextTurntable, nextLastTrain;
        float announcedAt;
        int greens, reds;

        public SwitchmanAttack Announced { get; private set; }
        public SwitchmanAttack Last { get; private set; }
        public LanternSignal Signal => SignalOf(Announced);

        public static LanternSignal SignalOf(SwitchmanAttack attack) =>
            attack == SwitchmanAttack.None ? LanternSignal.Off : attack == SwitchmanAttack.Lever ? LanternSignal.Green : LanternSignal.Red;

        // Call it in every frame in which he is free: announces the next attack and returns it once it may begin. turntable:
        // he stands in his roundhouse. The attack counts from Done on.
        public SwitchmanAttack Next(float now, int phase, float distance, bool clearShot, bool turntable)
        {
            if (Announced == SwitchmanAttack.None)
                Announce(Pick(now, phase, distance, clearShot, turntable), now);
            // the last train waits for nobody
            else if (Announced != SwitchmanAttack.LastTrain && phase >= 2 && now >= nextLastTrain)
                Announce(SwitchmanAttack.LastTrain, now);
            else if (Announced == SwitchmanAttack.Lever && now - announcedAt > HuntSeconds)
                Announce(Ranged(now, turntable), now);
            else if (Signal == LanternSignal.Red && now - announcedAt > RedPatience && !Reaches(Announced, distance, clearShot, turntable))
                Announce(SwitchmanAttack.Lever, now);

            if (now < nextAny || now - announcedAt < Lead)
                return SwitchmanAttack.None;
            return Reaches(Announced, distance, clearShot, turntable) ? Announced : SwitchmanAttack.None;
        }

        void Announce(SwitchmanAttack attack, float now)
        {
            Announced = attack;
            announcedAt = now;
        }

        SwitchmanAttack Pick(float now, int phase, float distance, bool clearShot, bool turntable)
        {
            if (phase >= 2 && now >= nextLastTrain)
                return SwitchmanAttack.LastTrain;
            if (phase >= 1 && turntable && now >= nextTurntable && Last != SwitchmanAttack.Turntable)
                return SwitchmanAttack.Turntable;
            bool ranged = now >= nextPoints || now >= nextLantern;
            // never the same colour all the time, wherever the player stands
            if (greens >= SameColour)
                return Ranged(now, turntable);
            if (reds >= SameColour || distance <= Close || !ranged || !clearShot && !turntable)
                return SwitchmanAttack.Lever;
            return Ranged(now, turntable);
        }

        // Whichever of the two has rested longer.
        SwitchmanAttack Ranged(float now, bool turntable) =>
            now - nextPoints >= now - nextLantern && Last != SwitchmanAttack.Points ? SwitchmanAttack.Points : SwitchmanAttack.Lantern;

        static bool Reaches(SwitchmanAttack attack, float distance, bool clearShot, bool turntable)
        {
            switch (attack)
            {
                case SwitchmanAttack.Lever: return distance <= LeverReach;
                case SwitchmanAttack.Lantern: return clearShot && distance >= LanternMin && distance <= LanternMax;
                case SwitchmanAttack.Points: return turntable || clearShot;
                case SwitchmanAttack.Turntable: return turntable;
                default: return attack != SwitchmanAttack.None;
            }
        }

        // The attack is over, landed or broken off.
        public void Done(SwitchmanAttack attack, float now)
        {
            if (attack == SwitchmanAttack.None)
                return;
            Last = attack;
            Announced = SwitchmanAttack.None;
            nextAny = now + Breather;
            bool green = SignalOf(attack) == LanternSignal.Green;
            greens = green ? greens + 1 : 0;
            reds = green ? 0 : reds + 1;
            switch (attack)
            {
                case SwitchmanAttack.Points: nextPoints = now + PointsEvery; break;
                case SwitchmanAttack.Lantern: nextLantern = now + LanternEvery; break;
                case SwitchmanAttack.Turntable: nextTurntable = now + TurntableEvery; break;
                case SwitchmanAttack.LastTrain: nextLastTrain = now + LastTrainEvery; break;
            }
        }

        // The last train was stopped before the first gate opened: it does not count, he tries again a little later.
        public void LastTrainStopped(float now)
        {
            Announced = SwitchmanAttack.None;
            nextAny = now + Breather;
            nextLastTrain = now + LastTrainRetry;
        }
    }

    // Tracks over the turntable, the order and the times of the trains. Flat, on the ground.
    public static class SwitchmanMath
    {
        // a wagon hits this far from the middle of its track (DepotTurntable)
        public const float WagonHalf = 1.3f;

        // the last train: time to read three numbers, then one gate after the other
        public const float ReadSeconds = 3f, Gap = 2.2f, TrainWarn = 1.3f;
        // a wagon is through this long after its gate opened (45 m at DepotTurntable.RollSpeed)
        public const float Passing = 2.9f;
        public const int Trains = 3;
        // two trains in a row never use tracks that lie closer together than this
        public const float ApartDegrees = 45f;

        static int[][] orders;

        // Seconds from the first look at the board until gate i lights up.
        public static float LaunchAt(int i) => ReadSeconds + i * Gap;
        public static float LastTrainSeconds => LaunchAt(Trains - 1) + TrainWarn + Passing;

        // Degrees between two tracks. The track of a stall runs on across the turntable, so 0 and 7 share one.
        public static float Between(int a, int b)
        {
            float d = Mathf.Abs(DepotPlan.StallAngle(a) - DepotPlan.StallAngle(b)) % 180f;
            return Mathf.Min(d, 180f - d);
        }

        // Metres from a point to the middle of the track of a stall.
        public static float TrackDistance(int stall, Vector3 point)
        {
            Vector3 to = point - DepotPlan.Turntable, way = DepotPlan.StallDirection(stall);
            return Mathf.Abs(to.x * way.z - to.z * way.x);
        }

        // The gate whose track runs over this point, the one farther away when both ends have a gate. Not the last one again
        // while another does nearly as well.
        public static int StallThrough(Vector3 point, int last)
        {
            int best = 0;
            float bestScore = float.MaxValue;
            for (int i = 0; i < DepotPlan.Stalls; i++)
            {
                float score = TrackDistance(i, point) - 0.02f * BossMath.FlatDistance(DepotPlan.StallMouth(i), point) + (i == last ? 1.2f : 0f);
                if (score >= bestScore)
                    continue;
                bestScore = score;
                best = i;
            }
            return best;
        }

        // Another gate far enough from the first one, the best for this point.
        public static int SecondStall(int first, Vector3 point)
        {
            int best = (first + DepotPlan.Stalls / 2) % DepotPlan.Stalls;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < DepotPlan.Stalls; i++)
            {
                float d = TrackDistance(i, point);
                if (Between(first, i) < ApartDegrees || d >= bestDistance)
                    continue;
                bestDistance = d;
                best = i;
            }
            return best;
        }

        // Every order the last train may come in: three different tracks, none beside the one before.
        public static int[][] Orders
        {
            get
            {
                if (orders != null)
                    return orders;
                var all = new List<int[]>();
                for (int a = 0; a < DepotPlan.Stalls; a++)
                    for (int b = 0; b < DepotPlan.Stalls; b++)
                        for (int c = 0; c < DepotPlan.Stalls; c++)
                            if (Between(a, b) >= ApartDegrees && Between(b, c) >= ApartDegrees && Between(a, c) > 1f)
                                all.Add(new[] { a, b, c });
                return orders = all.ToArray();
            }
        }

        public static int[] Order(float random01) => Orders[Mathf.Min((int)(Mathf.Clamp01(random01) * Orders.Length), Orders.Length - 1)];

        // Seconds a body needs to leave a strip. inside: how far from its middle it stands. carry: speed of the ground that
        // works against the short way out (and for the long one).
        public static float EscapeSeconds(float half, float inside, float speed, float carry)
        {
            float near = Mathf.Max(0f, half - inside) / Mathf.Max(0.01f, speed - carry), far = (half + inside) / (speed + carry);
            return Mathf.Min(near, far);
        }
    }
}
