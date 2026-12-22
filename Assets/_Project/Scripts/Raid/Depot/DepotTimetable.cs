using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    public enum DepotService { Freight, Express, The415, Shunter }

    // How the nose of a train moves along its track: a steady speed, or with one stop: brake, stand, pull away again.
    // Way 0 is Edge meters west or east of the middle of the map, outside the picture. Everything in closed form, so a
    // train is always where the raid clock says.
    public readonly struct TrainMotion
    {
        // trains come and go this far from the middle; the map ends at DepotPlan.Half
        public const float Edge = 108f;

        public readonly float Speed, Pull, Length, StopAt, Stand;

        // stopAt: way of the nose at the stop, 0 = never stops
        public TrainMotion(float speed, float pull, float length, float stopAt = 0f, float stand = 0f)
        {
            Speed = speed;
            Pull = pull;
            Length = length;
            StopAt = stopAt;
            Stand = stand;
        }

        public bool Stops => StopAt > 0f;
        // way until everything is outside again
        public float Way => 2f * Edge + Length;
        float BrakeWay => Speed * Speed / (2f * Pull);

        // when it stands, and when it pulls away
        public float ArriveTime => Stops ? (StopAt - BrakeWay) / Speed + Speed / Pull : 0f;
        public float LeaveTime => ArriveTime + (Stops ? Stand : 0f);
        public float Duration => TimeAt(Way);

        public float WayAt(float t)
        {
            if (t <= 0f)
                return 0f;
            if (!Stops)
                return Speed * t;
            float brake = (StopAt - BrakeWay) / Speed;
            if (t <= brake)
                return Speed * t;
            if (t < ArriveTime)
            {
                float left = ArriveTime - t;
                return StopAt - 0.5f * Pull * left * left;
            }
            if (t <= LeaveTime)
                return StopAt;
            float gone = t - LeaveTime, ramp = Speed / Pull;
            return StopAt + (gone < ramp ? 0.5f * Pull * gone * gone : BrakeWay + Speed * (gone - ramp));
        }

        // The first moment the nose is this far.
        public float TimeAt(float way)
        {
            if (way <= 0f)
                return 0f;
            if (!Stops || way <= StopAt - BrakeWay)
                return way / Speed;
            if (way <= StopAt)
                return ArriveTime - Mathf.Sqrt(2f * (StopAt - way) / Pull);
            float on = way - StopAt;
            return LeaveTime + (on < BrakeWay ? Mathf.Sqrt(2f * on / Pull) : Speed / Pull + (on - BrakeWay) / Speed);
        }

        public float SpeedAt(float t)
        {
            if (t < 0f || t > Duration)
                return 0f;
            if (!Stops)
                return Speed;
            if (t < ArriveTime)
                return Mathf.Min(Speed, (ArriveTime - t) * Pull);
            return t <= LeaveTime ? 0f : Mathf.Min(Speed, (t - LeaveTime) * Pull);
        }

        // when the nose comes onto the map
        public float EnterTime => TimeAt(Edge - DepotPlan.Half);
    }

    // One train of the plan. Start: raid time at which it leaves the edge.
    public readonly struct DepotRun
    {
        public readonly DepotService Service;
        public readonly int Number;
        public readonly float Start;
        // drives towards -x
        public readonly bool West;
        public readonly TrainMotion Motion;
        // raid time for the board: at the stop, or in the middle of the map
        public readonly float Due;

        public DepotRun(DepotService service, int number, float start, bool west, TrainMotion motion)
        {
            Service = service;
            Number = number;
            Start = start;
            West = west;
            Motion = motion;
            Due = start + (motion.Stops ? motion.ArriveTime : motion.TimeAt(TrainMotion.Edge));
        }

        public DepotTrack Track => DepotTimetable.TrackOf(Service);
        public float End => Start + Motion.Duration;
        public float Enter => Start + Motion.EnterTime;

        // every third freight has a crate, every fourth two guards
        public bool Crate => Service == DepotService.Freight && Number % 3 == 1;
        public bool Guards => Service == DepotService.Freight && Number % 4 == 2;
    }

    // The timetable of one raid: same seed, same trains. The shunter has times only, his moves are in ShuntYard.
    public sealed class DepotTimetable
    {
        // announced this long before the nose is on the map; during a signal failure only the glow, much later
        public const float WarnSeconds = 6f, BlindWarnSeconds = 2f;

        public const float FreightSpeed = 5f, FreightStand = 20f, FreightStopX = -42f;
        public const float FreightGapFrom = 90f, FreightGapTo = 120f;
        public const float ExpressSpeed = 24f, ExpressGapFrom = 70f, ExpressGapTo = 110f;
        public const float The415Speed = 9f;
        public const float ShuntGapFrom = 100f, ShuntGapTo = 140f;

        public const float Coupling = 0.4f;
        // the lengths of the trains, as DepotTrain builds them
        public const float FreightLength = 12f + 5f * (10f + Coupling);
        public const float ExpressLength = 16f + 3f * (16f + Coupling);
        public const float The415Length = 12f + 2f * (14f + Coupling);

        static readonly int Services = System.Enum.GetValues(typeof(DepotService)).Length;
        readonly List<DepotRun>[] runs = new List<DepotRun>[Services];
        readonly float[] shunts;

        public IReadOnlyList<DepotRun> Runs(DepotService service) => runs[(int)service];
        // raid times at which the shunter starts to work
        public IReadOnlyList<float> Shunts => shunts;

        DepotTimetable(List<DepotRun> freight, List<DepotRun> express, List<DepotRun> evening, float[] shuntTimes)
        {
            runs[(int)DepotService.Freight] = freight;
            runs[(int)DepotService.Express] = express;
            runs[(int)DepotService.The415] = evening;
            runs[(int)DepotService.Shunter] = new List<DepotRun>();
            shunts = shuntTimes;
        }

        public static DepotTrack TrackOf(DepotService service) =>
            service == DepotService.Express ? DepotTrack.Main : service == DepotService.The415 ? DepotTrack.Platform : DepotTrack.Freight;

        // 1 to 3, as painted on the board
        public static int TrackNumber(DepotTrack track) => (int)track + 1;

        // until: the raid clock runs on after the storm, so plan for more than its length
        public static DepotTimetable Roll(int seed, float until, float stop415X = 0f)
        {
            var random = new System.Random(seed ^ 0x415);

            var evening = new List<DepotRun>();
            TrainMotion slow = Motion415(stop415X);
            for (int i = 0; ; i++)
            {
                float arrive = ExitRules.TrainFirst + i * ExitRules.TrainEvery;
                if (arrive > until)
                    break;
                evening.Add(new DepotRun(DepotService.The415, i, arrive - slow.ArriveTime, true, slow));
            }

            var freight = new List<DepotRun>();
            bool west = random.Next(2) == 0;
            float at = Between(random, 18f, 34f);
            for (int i = 0; at < until; i++)
            {
                freight.Add(new DepotRun(DepotService.Freight, i, at, west, FreightMotion(west)));
                west = !west;
                at += Between(random, FreightGapFrom, FreightGapTo);
            }

            var express = new List<DepotRun>();
            var fast = new TrainMotion(ExpressSpeed, 1f, ExpressLength);
            at = Between(random, 36f, 60f);
            for (int i = 0; at < until; i++)
            {
                express.Add(new DepotRun(DepotService.Express, i, at, random.Next(2) == 0, fast));
                at = NextExpress(random, at, fast.Duration, evening);
            }

            var shuntTimes = new List<float>();
            for (at = Between(random, 45f, 70f); at < until; at += Between(random, ShuntGapFrom, ShuntGapTo))
                shuntTimes.Add(at);

            return new DepotTimetable(freight, express, evening, shuntTimes.ToArray());
        }

        public static TrainMotion FreightMotion(bool west)
        {
            // the middle of the wagons at the goods shed
            float nose = 12f + (FreightLength - 12f) * 0.5f;
            float toShed = TrainMotion.Edge + (west ? -FreightStopX : FreightStopX);
            return new TrainMotion(FreightSpeed, 1f, FreightLength, toShed + nose, FreightStand);
        }

        // stopX: the middle of its two coaches
        public static TrainMotion Motion415(float stopX) =>
            new TrainMotion(The415Speed, 1.2f, The415Length, TrainMotion.Edge - stopX + 12f + (The415Length - 12f) * 0.5f, ExitRules.TrainStands);

        // The express never passes while the 4:15 is rolling beside it: two moving trains in one picture are enough.
        static float NextExpress(System.Random random, float last, float seconds, List<DepotRun> evening)
        {
            float at = last + Between(random, ExpressGapFrom, ExpressGapTo);
            for (int i = 0; i < 24 && Meets(at, seconds, evening); i++)
                at = last + Between(random, ExpressGapFrom, ExpressGapTo);
            for (float gap = ExpressGapFrom; gap <= ExpressGapTo && Meets(at, seconds, evening); gap += 1f)
                at = last + gap;
            return at;
        }

        static bool Meets(float at, float seconds, List<DepotRun> evening)
        {
            foreach (DepotRun run in evening)
            {
                if (at < run.Start + run.Motion.ArriveTime && at + seconds > run.Start)
                    return true;
                if (at < run.End && at + seconds > run.Start + run.Motion.LeaveTime)
                    return true;
            }
            return false;
        }

        static float Between(System.Random random, float from, float to) => from + (float)random.NextDouble() * (to - from);
    }
}
