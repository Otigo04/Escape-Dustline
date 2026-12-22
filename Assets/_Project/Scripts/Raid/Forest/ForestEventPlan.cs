using UnityEngine;

namespace Dustline.Raid
{
    public enum ForestEvent { WhiteStag, Whiteout, WolfMoon, LightsComeOn, OpenSeason }

    // At: seconds on the raid clock.
    public readonly struct PlannedForestEvent
    {
        public readonly ForestEvent Kind;
        public readonly float At;

        public PlannedForestEvent(ForestEvent kind, float at)
        {
            Kind = kind;
            At = at;
        }
    }

    // What happens in a raid in Blackpine Forest and when: two different ones of the five, an early and a late one. Same
    // seed, same plan. The windows are shares of the raid clock.
    public static class ForestEventPlan
    {
        public const float FirstFrom = 0.14f, FirstTo = 0.32f;
        public const float LastFrom = 0.52f, LastTo = 0.74f;
        const int Kinds = 5;

        public static PlannedForestEvent[] Roll(int seed, float duration)
        {
            var random = new System.Random(seed);
            int first = random.Next(Kinds);
            int second = (first + 1 + random.Next(Kinds - 1)) % Kinds;
            return new[]
            {
                new PlannedForestEvent((ForestEvent)first, Between(random, FirstFrom, FirstTo) * duration),
                new PlannedForestEvent((ForestEvent)second, Between(random, LastFrom, LastTo) * duration),
            };
        }

        public static string Banner(ForestEvent kind)
        {
            switch (kind)
            {
                case ForestEvent.WhiteStag: return "THE WHITE STAG";
                case ForestEvent.Whiteout: return "WHITEOUT";
                case ForestEvent.WolfMoon: return "WOLF MOON";
                case ForestEvent.LightsComeOn: return "THE LIGHTS COME ON";
                default: return "OPEN SEASON";
            }
        }

        // On the big map. The whiteout is everywhere and has none.
        public static string MapLabel(ForestEvent kind)
        {
            switch (kind)
            {
                case ForestEvent.WhiteStag: return "Glowing trail";
                case ForestEvent.WolfMoon: return "Wolf pack";
                case ForestEvent.LightsComeOn: return "Lights at the market";
                case ForestEvent.OpenSeason: return "Hunters";
                default: return "";
            }
        }

        static float Between(System.Random random, float from, float to) => from + (float)random.NextDouble() * (to - from);
    }
}
