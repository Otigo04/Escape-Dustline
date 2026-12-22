using UnityEngine;

namespace Dustline.Raid
{
    public enum DepotEvent { ArmoredTrain, UnscheduledArrival, Derailment, SignalFailure, MailRun }

    // At: seconds on the raid clock.
    public readonly struct PlannedDepotEvent
    {
        public readonly DepotEvent Kind;
        public readonly float At;

        public PlannedDepotEvent(DepotEvent kind, float at)
        {
            Kind = kind;
            At = at;
        }
    }

    // What happens in a raid on Tungelheim Depot and when: two different ones of the five, an early and a late one. Same
    // seed, same plan. The windows are shares of the raid clock.
    public static class DepotEventPlan
    {
        public const float FirstFrom = 0.14f, FirstTo = 0.32f;
        public const float LastFrom = 0.52f, LastTo = 0.74f;
        const int Kinds = 5;

        public static PlannedDepotEvent[] Roll(int seed, float duration)
        {
            var random = new System.Random(seed);
            int first = random.Next(Kinds);
            int second = (first + 1 + random.Next(Kinds - 1)) % Kinds;
            return new[]
            {
                new PlannedDepotEvent((DepotEvent)first, Between(random, FirstFrom, FirstTo) * duration),
                new PlannedDepotEvent((DepotEvent)second, Between(random, LastFrom, LastTo) * duration),
            };
        }

        public static string Banner(DepotEvent kind)
        {
            switch (kind)
            {
                case DepotEvent.ArmoredTrain: return "ARMORED TRAIN";
                case DepotEvent.UnscheduledArrival: return "UNSCHEDULED ARRIVAL";
                case DepotEvent.Derailment: return "DERAILMENT";
                case DepotEvent.SignalFailure: return "SIGNAL FAILURE";
                default: return "MAIL RUN";
            }
        }

        // On the big map. The signals fail everywhere, that one has no place.
        public static string MapLabel(DepotEvent kind)
        {
            switch (kind)
            {
                case DepotEvent.ArmoredTrain: return "Armored train";
                case DepotEvent.UnscheduledArrival: return "Train without a number";
                case DepotEvent.Derailment: return "Wreck";
                case DepotEvent.MailRun: return "Mail bags";
                default: return "";
            }
        }

        static float Between(System.Random random, float from, float to) => from + (float)random.NextDouble() * (to - from);
    }
}
