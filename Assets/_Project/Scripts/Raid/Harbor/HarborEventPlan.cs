using UnityEngine;

namespace Dustline.Raid
{
    public enum HarborEvent { SheIsBack, GhostLiner, Waterspout, FireBarge, ShoreLeave, Bloom }

    // At: seconds on the raid clock.
    public readonly struct PlannedHarborEvent
    {
        public readonly HarborEvent Kind;
        public readonly float At;

        public PlannedHarborEvent(HarborEvent kind, float at)
        {
            Kind = kind;
            At = at;
        }
    }

    // What happens in a raid at Rust Harbor, and when: three different ones of the six, an early, a middle and a late one.
    // Same seed, same plan. The windows are shares of the raid clock. None of them brings enemies.
    public static class HarborEventPlan
    {
        public const int PerRaid = 3;
        // from, to
        public static readonly Vector2[] Windows = { new Vector2(0.1f, 0.2f), new Vector2(0.37f, 0.47f), new Vector2(0.64f, 0.74f) };
        const int Kinds = 6;

        public static PlannedHarborEvent[] Roll(int seed, float duration)
        {
            var random = new System.Random(seed ^ 0x4A8B);
            var kinds = new HarborEvent[Kinds];
            for (int i = 0; i < Kinds; i++)
                kinds[i] = (HarborEvent)i;
            var plan = new PlannedHarborEvent[PerRaid];
            for (int i = 0; i < PerRaid; i++)
            {
                int pick = random.Next(i, Kinds);
                (kinds[i], kinds[pick]) = (kinds[pick], kinds[i]);
                plan[i] = new PlannedHarborEvent(kinds[i], Mathf.Lerp(Windows[i].x, Windows[i].y, (float)random.NextDouble()) * duration);
            }
            return plan;
        }

        // The same rules for when they start as at Checkpoint Zero. The agenda only reads the times, the kinds stay here.
        public static CheckpointAgenda Agenda(PlannedHarborEvent[] plan, float duration)
        {
            var times = new PlannedCheckpointEvent[plan.Length];
            for (int i = 0; i < plan.Length; i++)
                times[i] = new PlannedCheckpointEvent(default, plan[i].At);
            return new CheckpointAgenda(times, duration);
        }

        public static string Banner(HarborEvent kind)
        {
            switch (kind)
            {
                case HarborEvent.SheIsBack: return "SOMETHING BIG IS UNDER THE BOATS";
                case HarborEvent.GhostLiner: return "NOBODY IS AT THE WHEEL";
                case HarborEvent.Waterspout: return "HATS OFF";
                case HarborEvent.FireBarge: return "THAT IS NOT A LANTERN";
                case HarborEvent.ShoreLeave: return "LAST ORDERS, SAILORS";
                default: return "IT SMELLS OF BANANAS";
            }
        }

        // on the big map
        public static string MapLabel(HarborEvent kind)
        {
            switch (kind)
            {
                case HarborEvent.SheIsBack: return "Whale";
                case HarborEvent.GhostLiner: return "Ghost liner";
                case HarborEvent.Waterspout: return "Waterspout";
                case HarborEvent.FireBarge: return "Fire barge";
                case HarborEvent.ShoreLeave: return "Shore leave";
                default: return "Bloom";
            }
        }

        // the entry of HarborLayout.EventSpots
        public static string SpotOf(HarborEvent kind)
        {
            switch (kind)
            {
                case HarborEvent.SheIsBack: return "whale";
                case HarborEvent.GhostLiner: return "ghost_liner";
                case HarborEvent.Waterspout: return "waterspout";
                case HarborEvent.FireBarge: return "fire_barge";
                case HarborEvent.ShoreLeave: return "shore_leave";
                default: return "bloom";
            }
        }

        public static Vector3 Spot(HarborEvent kind) => HarborLayout.FindEvent(SpotOf(kind)).Position;
    }
}
