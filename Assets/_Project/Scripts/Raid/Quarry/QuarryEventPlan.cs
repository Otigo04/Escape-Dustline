using UnityEngine;

namespace Dustline.Raid
{
    public enum QuarryEvent { FireInTheHole, LakeDrains, RunawayTruck, LunchBreak, FalconHour }

    // At: seconds on the raid clock.
    public readonly struct PlannedQuarryEvent
    {
        public readonly QuarryEvent Kind;
        public readonly float At;

        public PlannedQuarryEvent(QuarryEvent kind, float at)
        {
            Kind = kind;
            At = at;
        }
    }

    // What happens in a raid in Kestrel Quarry besides the blasts, and when: two different ones of the five, an early and a
    // late one. Same seed, same plan. The windows are shares of the raid clock.
    public static class QuarryEventPlan
    {
        public const float FirstFrom = 0.15f, FirstTo = 0.32f;
        public const float LastFrom = 0.52f, LastTo = 0.74f;
        const int Kinds = 5;

        public static PlannedQuarryEvent[] Roll(int seed, float duration)
        {
            var random = new System.Random(seed ^ 0x71C5);
            int first = random.Next(Kinds);
            int second = (first + 1 + random.Next(Kinds - 1)) % Kinds;
            return new[]
            {
                new PlannedQuarryEvent((QuarryEvent)first, Between(random, FirstFrom, FirstTo) * duration),
                new PlannedQuarryEvent((QuarryEvent)second, Between(random, LastFrom, LastTo) * duration),
            };
        }

        public static string Banner(QuarryEvent kind)
        {
            switch (kind)
            {
                case QuarryEvent.FireInTheHole: return "FIRE IN THE HOLE";
                case QuarryEvent.LakeDrains: return "THE LAKE DRAINS";
                case QuarryEvent.RunawayTruck: return "RUNAWAY TRUCK";
                case QuarryEvent.LunchBreak: return "LUNCH BREAK";
                default: return "FALCON HOUR";
            }
        }

        // on the big map
        public static string MapLabel(QuarryEvent kind)
        {
            switch (kind)
            {
                case QuarryEvent.FireInTheHole: return "Blasting";
                case QuarryEvent.LakeDrains: return "Dry lake";
                case QuarryEvent.RunawayTruck: return "Runaway truck";
                case QuarryEvent.LunchBreak: return "Everybody eats";
                default: return "Falcons circle";
            }
        }

        // Does it need the ways free of blasts? Planned charges wait for these.
        public static bool HoldsBlasts(QuarryEvent kind) => kind == QuarryEvent.FireInTheHole || kind == QuarryEvent.RunawayTruck;

        static float Between(System.Random random, float from, float to) => from + (float)random.NextDouble() * (to - from);
    }
}
