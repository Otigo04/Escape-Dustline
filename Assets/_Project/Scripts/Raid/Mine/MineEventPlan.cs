using System.Collections.Generic;

namespace Dustline.Raid
{
    // At: seconds on the raid clock.
    public readonly struct PlannedMineEvent
    {
        public readonly MineEvent Kind;
        public readonly float At;

        public PlannedMineEvent(MineEvent kind, float at)
        {
            Kind = kind;
            At = at;
        }
    }

    // What happens in a raid in Hollow Mine, and when: two or three different ones of the four, each in its own window.
    // Same seed, same plan. The windows are shares of the raid clock.
    public static class MineEventPlan
    {
        public const int Fewest = 2, Most = 3;
        public static readonly IReadOnlyList<float> From = new[] { 0.12f, 0.40f, 0.66f }, To = new[] { 0.26f, 0.54f, 0.78f };
        const int Kinds = 4;

        public static PlannedMineEvent[] Roll(int seed, float duration)
        {
            var random = new System.Random(seed ^ 0x3A17);
            var kinds = new MineEvent[Kinds];
            for (int i = 0; i < Kinds; i++)
                kinds[i] = (MineEvent)i;
            for (int i = Kinds - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (kinds[i], kinds[j]) = (kinds[j], kinds[i]);
            }
            var plan = new PlannedMineEvent[random.Next(Fewest, Most + 1)];
            for (int i = 0; i < plan.Length; i++)
                plan[i] = new PlannedMineEvent(kinds[i], (From[i] + (float)random.NextDouble() * (To[i] - From[i])) * duration);
            return plan;
        }

        public static string Banner(MineEvent kind)
        {
            switch (kind)
            {
                case MineEvent.CaveIn: return "CAVE-IN";
                case MineEvent.GhostTrain: return "GHOST TRAIN";
                case MineEvent.CrystalSong: return "THE CRYSTALS SING";
                default: return "LAMPS OUT";
            }
        }

        // on the big map; empty: it is everywhere
        public static string MapLabel(MineEvent kind)
        {
            switch (kind)
            {
                case MineEvent.CaveIn: return "Cave-in";
                case MineEvent.GhostTrain: return "Ghost train";
                case MineEvent.CrystalSong: return "Singing crystals";
                default: return "";
            }
        }
    }
}
