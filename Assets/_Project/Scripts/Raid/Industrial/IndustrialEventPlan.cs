namespace Dustline.Raid
{
    public enum IndustrialEvent { NightFreight, ShiftSiren, Blackout, ToxicLeak, MagnetDrop, Tapping }

    // At: seconds on the raid clock.
    public readonly struct PlannedEvent
    {
        public readonly IndustrialEvent Kind;
        public readonly float At;

        public PlannedEvent(IndustrialEvent kind, float at)
        {
            Kind = kind;
            At = at;
        }
    }

    // Which two events a raid in the Industrial Zone has and when. Same seed, same plan.
    public static class IndustrialEventPlan
    {
        public const float FirstFrom = 180f, FirstTo = 480f, SecondFrom = 660f, SecondTo = 960f;
        const int Kinds = 6;

        public static PlannedEvent[] Roll(int seed)
        {
            var random = new System.Random(seed);
            int first = random.Next(Kinds);
            // one of the other five
            int second = (first + 1 + random.Next(Kinds - 1)) % Kinds;
            return new[]
            {
                new PlannedEvent((IndustrialEvent)first, Between(random, FirstFrom, FirstTo)),
                new PlannedEvent((IndustrialEvent)second, Between(random, SecondFrom, SecondTo)),
            };
        }

        public static string Banner(IndustrialEvent kind)
        {
            switch (kind)
            {
                case IndustrialEvent.NightFreight: return "FREIGHT TRAIN INBOUND";
                case IndustrialEvent.ShiftSiren: return "SHIFT CHANGE";
                case IndustrialEvent.Blackout: return "POWER FAILURE";
                case IndustrialEvent.ToxicLeak: return "GAS LEAK: REFINERY";
                case IndustrialEvent.MagnetDrop: return "CRANE OVERLOAD";
                default: return "FURNACE TAPPING";
            }
        }

        // On the big map. A blackout is everywhere and has none.
        public static string MapLabel(IndustrialEvent kind)
        {
            switch (kind)
            {
                case IndustrialEvent.NightFreight: return "Freight train";
                case IndustrialEvent.ShiftSiren: return "Shift change";
                case IndustrialEvent.ToxicLeak: return "Gas leak";
                case IndustrialEvent.MagnetDrop: return "Crane drop";
                case IndustrialEvent.Tapping: return "Furnace tapping";
                default: return "";
            }
        }

        static float Between(System.Random random, float from, float to) => from + (float)random.NextDouble() * (to - from);
    }
}
