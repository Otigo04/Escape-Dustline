using UnityEngine;

namespace Dustline.Raid
{
    // Kind: the number of the event in the enum of its map. At: seconds on the raid clock.
    public readonly struct PlannedPlaceEvent
    {
        public readonly int Kind;
        public readonly float At;

        public PlannedPlaceEvent(int kind, float at)
        {
            Kind = kind;
            At = at;
        }
    }

    // When the events of the first two maps happen: two different ones per raid, an early and a late one. Same seed, same
    // plan. The windows are shares of the raid clock.
    public static class PlaceEventPlan
    {
        public const int PerRaid = 2;
        // from, to
        public static readonly Vector2[] Windows = { new Vector2(0.14f, 0.28f), new Vector2(0.52f, 0.68f) };

        // kinds: what may happen in this raid, at least two
        public static PlannedPlaceEvent[] Roll(int seed, float duration, int[] kinds)
        {
            var random = new System.Random(seed);
            var left = (int[])kinds.Clone();
            var plan = new PlannedPlaceEvent[PerRaid];
            for (int i = 0; i < PerRaid; i++)
            {
                int pick = random.Next(i, left.Length);
                (left[i], left[pick]) = (left[pick], left[i]);
                plan[i] = new PlannedPlaceEvent(left[i], Mathf.Lerp(Windows[i].x, Windows[i].y, (float)random.NextDouble()) * duration);
            }
            return plan;
        }

        // The same rules for when they start as at Checkpoint Zero. The agenda only reads the times, the kinds stay here.
        public static CheckpointAgenda Agenda(PlannedPlaceEvent[] plan, float duration)
        {
            var times = new PlannedCheckpointEvent[plan.Length];
            for (int i = 0; i < plan.Length; i++)
                times[i] = new PlannedCheckpointEvent(default, plan[i].At);
            return new CheckpointAgenda(times, duration);
        }
    }
}
