namespace Dustline.Raid
{
    public enum OldTownEvent { LightsOn, LastTram, OperaNight, RunawayFloat, FallingHand }

    // At: seconds on the raid clock.
    public readonly struct PlannedOldTownEvent
    {
        public readonly OldTownEvent Kind;
        public readonly float At;

        public PlannedOldTownEvent(OldTownEvent kind, float at)
        {
            Kind = kind;
            At = at;
        }
    }

    // What happens in a raid in Old Tungelheim besides the clock, and when: two different ones of the five, an early and a
    // late one. Same seed, same plan. The windows are shares of the raid clock. None of them brings enemies.
    public static class OldTownEventPlan
    {
        public const float FirstFrom = 0.14f, FirstTo = 0.3f;
        public const float LastFrom = 0.5f, LastTo = 0.72f;
        const int Kinds = 5;

        public static PlannedOldTownEvent[] Roll(int seed, float duration)
        {
            var random = new System.Random(seed ^ 0x0B11);
            int first = random.Next(Kinds);
            int second = (first + 1 + random.Next(Kinds - 1)) % Kinds;
            return new[]
            {
                new PlannedOldTownEvent((OldTownEvent)first, Between(random, FirstFrom, FirstTo) * duration),
                new PlannedOldTownEvent((OldTownEvent)second, Between(random, LastFrom, LastTo) * duration),
            };
        }

        public static string Banner(OldTownEvent kind)
        {
            switch (kind)
            {
                case OldTownEvent.LightsOn: return "THE LIGHTS ARE ON";
                case OldTownEvent.LastTram: return "THE LAST TRAM IS RUNNING";
                case OldTownEvent.OperaNight: return "THE CURTAIN RISES";
                case OldTownEvent.RunawayFloat: return "THE PARADE ROLLS AGAIN";
                default: return "THE CLOCK LOSES A HAND";
            }
        }

        // on the big map
        public static string MapLabel(OldTownEvent kind)
        {
            switch (kind)
            {
                case OldTownEvent.LightsOn: return "Open shutter";
                case OldTownEvent.LastTram: return "Last tram";
                case OldTownEvent.OperaNight: return "Opera night";
                case OldTownEvent.RunawayFloat: return "Runaway float";
                default: return "Clock hand";
            }
        }

        // the entry of OldTownLayout.EventSpots
        public static string SpotOf(OldTownEvent kind)
        {
            switch (kind)
            {
                case OldTownEvent.LightsOn: return "lights_on";
                case OldTownEvent.LastTram: return "last_tram";
                case OldTownEvent.OperaNight: return "opera_night";
                case OldTownEvent.RunawayFloat: return "runaway_float";
                default: return "falling_hand";
            }
        }

        static float Between(System.Random random, float from, float to) => from + (float)random.NextDouble() * (to - from);
    }
}
