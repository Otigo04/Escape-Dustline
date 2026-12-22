using UnityEngine;

namespace Dustline.Raid
{
    public enum HarvestEvent { DustStorm, CombineRun, FieldFire, SupplyDrop, NightShift }

    // At: seconds on the raid clock.
    public readonly struct PlannedHarvestEvent
    {
        public readonly HarvestEvent Kind;
        public readonly float At;

        public PlannedHarvestEvent(HarvestEvent kind, float at)
        {
            Kind = kind;
            At = at;
        }
    }

    // What happens in a raid on Harvest Fields and when: the dust storm always, one event before it and one after. Same
    // seed, same plan, in the order of time. The windows are shares of the raid clock.
    public static class HarvestEventPlan
    {
        public const float FirstFrom = 0.12f, FirstTo = 0.24f;
        public const float StormFrom = 0.3f, StormTo = 0.55f;
        public const float LastFrom = 0.66f, LastTo = 0.82f;
        const int Others = 4;

        public static PlannedHarvestEvent[] Roll(int seed, float duration)
        {
            var random = new System.Random(seed);
            int first = random.Next(Others);
            // one of the other three
            int second = (first + 1 + random.Next(Others - 1)) % Others;
            return new[]
            {
                new PlannedHarvestEvent((HarvestEvent)(first + 1), Between(random, FirstFrom, FirstTo) * duration),
                new PlannedHarvestEvent(HarvestEvent.DustStorm, Between(random, StormFrom, StormTo) * duration),
                new PlannedHarvestEvent((HarvestEvent)(second + 1), Between(random, LastFrom, LastTo) * duration),
            };
        }

        public static string Banner(HarvestEvent kind)
        {
            switch (kind)
            {
                case HarvestEvent.DustStorm: return "DUST STORM INCOMING";
                case HarvestEvent.CombineRun: return "RUNAWAY COMBINE";
                case HarvestEvent.FieldFire: return "FIELD FIRE";
                case HarvestEvent.SupplyDrop: return "SUPPLY DROP INBOUND";
                default: return "IRRIGATION ONLINE";
            }
        }

        // On the big map. The storm is everywhere and has none.
        public static string MapLabel(HarvestEvent kind)
        {
            switch (kind)
            {
                case HarvestEvent.CombineRun: return "Runaway combine";
                case HarvestEvent.FieldFire: return "Fire";
                case HarvestEvent.SupplyDrop: return "Supply drop";
                case HarvestEvent.NightShift: return "Irrigation";
                default: return "";
            }
        }

        static float Between(System.Random random, float from, float to) => from + (float)random.NextDouble() * (to - from);
    }

    // The course of the storm in numbers. t: seconds since the banner.
    public static class StormMath
    {
        public const float WarnSeconds = 8f;
        public const float FrontSpeed = 16f;
        // from corner to corner of the map, and the bank behind it
        public const float FrontFrom = -130f, FrontTo = 160f;
        // from the moment it reaches the player
        public const float HoldSeconds = 45f;
        public const float ClearSeconds = 10f;
        public const float Sight = 0.45f;

        public static float Longest => WarnSeconds + (FrontTo - FrontFrom) / FrontSpeed + HoldSeconds + ClearSeconds;

        // How far along the wind the dust has come.
        public static float Front(float t) => Mathf.Min(FrontTo, FrontFrom + Mathf.Max(0f, t - WarnSeconds) * FrontSpeed);

        // 1 while it blows, down to 0 when it clears. reached: when the front came to the player.
        public static float Density(float t, float reached) => 1f - Mathf.Clamp01((t - reached - HoldSeconds) / ClearSeconds);

        // A factor on how far everybody sees.
        public static float SightAt(float dust) => Mathf.Lerp(1f, Sight, dust);
    }
}
