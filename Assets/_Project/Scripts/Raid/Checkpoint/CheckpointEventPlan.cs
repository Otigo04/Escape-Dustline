using UnityEngine;

namespace Dustline.Raid
{
    public enum CheckpointEvent { Breakthrough, PatchworkBalloon, BorderOpen, LostLuggage, Fireworks, Thunderstorm }

    // At: seconds on the raid clock.
    public readonly struct PlannedCheckpointEvent
    {
        public readonly CheckpointEvent Kind;
        public readonly float At;

        public PlannedCheckpointEvent(CheckpointEvent kind, float at)
        {
            Kind = kind;
            At = at;
        }
    }

    // What happens in a raid at Checkpoint Zero, and when: three different ones of the six, an early, a middle and a late
    // one. Same seed, same plan. The windows are shares of the raid clock. None of them brings enemies.
    public static class CheckpointEventPlan
    {
        public const int PerRaid = 3;
        // from, to
        public static readonly Vector2[] Windows = { new Vector2(0.1f, 0.19f), new Vector2(0.36f, 0.47f), new Vector2(0.62f, 0.74f) };
        const int Kinds = 6;

        public static PlannedCheckpointEvent[] Roll(int seed, float duration)
        {
            var random = new System.Random(seed ^ 0x2C07);
            var kinds = new CheckpointEvent[Kinds];
            for (int i = 0; i < Kinds; i++)
                kinds[i] = (CheckpointEvent)i;
            var plan = new PlannedCheckpointEvent[PerRaid];
            for (int i = 0; i < PerRaid; i++)
            {
                int pick = random.Next(i, Kinds);
                (kinds[i], kinds[pick]) = (kinds[pick], kinds[i]);
                plan[i] = new PlannedCheckpointEvent(kinds[i], Mathf.Lerp(Windows[i].x, Windows[i].y, (float)random.NextDouble()) * duration);
            }
            return plan;
        }

        public static string Banner(CheckpointEvent kind)
        {
            switch (kind)
            {
                case CheckpointEvent.Breakthrough: return "SOMETHING HEAVY IS COMING";
                case CheckpointEvent.PatchworkBalloon: return "LOOK UP";
                case CheckpointEvent.BorderOpen: return "THE BORDER IS OPEN FOR SIXTY SECONDS";
                case CheckpointEvent.LostLuggage: return "ALL BAGS MUST GO";
                case CheckpointEvent.Fireworks: return "WHO KEEPS FIREWORKS IN A SHED";
                default: return "THE WIRE HUMS";
            }
        }

        // on the big map
        public static string MapLabel(CheckpointEvent kind)
        {
            switch (kind)
            {
                case CheckpointEvent.Breakthrough: return "Tank";
                case CheckpointEvent.PatchworkBalloon: return "Balloon";
                case CheckpointEvent.BorderOpen: return "Open vault";
                case CheckpointEvent.LostLuggage: return "Lost luggage";
                case CheckpointEvent.Fireworks: return "Fireworks";
                default: return "Lightning";
            }
        }

        // the entry of CheckpointLayout.EventSpots
        public static string SpotOf(CheckpointEvent kind)
        {
            switch (kind)
            {
                case CheckpointEvent.Breakthrough: return "breakthrough";
                case CheckpointEvent.PatchworkBalloon: return "balloon";
                case CheckpointEvent.BorderOpen: return "border_open";
                case CheckpointEvent.LostLuggage: return "lost_luggage";
                case CheckpointEvent.Fireworks: return "fireworks";
                default: return "thunderstorm";
            }
        }
    }

    // When the planned events really start: never two at once, never while the player is about to leave or rides somewhere,
    // always some calm after the last one, and none so late that the storm of the raid clock cuts it off.
    public sealed class CheckpointAgenda
    {
        // seconds of calm after an event, and how long one waits that finds no place or a busy player
        public const float Calm = 75f, TryAgain = 20f;
        // no event starts within this time before the last call
        public const float LastStart = 130f;

        readonly PlannedCheckpointEvent[] plan;
        readonly float[] due;
        readonly float duration;
        float quietUntil;

        public CheckpointAgenda(PlannedCheckpointEvent[] planned, float raidSeconds)
        {
            plan = planned;
            duration = raidSeconds;
            due = new float[plan.Length];
            for (int i = 0; i < plan.Length; i++)
                due[i] = plan[i].At;
        }

        public PlannedCheckpointEvent this[int i] => plan[i];

        // The one that starts now, or -1. busy: something runs, or the player has his hands full. Tell what came of it with
        // Started or Failed.
        public int Next(float now, bool busy)
        {
            if (busy || now < quietUntil || now > duration - LastStart)
                return -1;
            for (int i = 0; i < plan.Length; i++)
                if (now >= due[i])
                    return i;
            return -1;
        }

        public void Started(int i) => due[i] = float.PositiveInfinity;

        public void Failed(int i, float now) => due[i] = now + TryAgain;

        // Something ended (also what a cheat started): calm now.
        public void Ended(float now) => quietUntil = Mathf.Max(quietUntil, now + Calm);

        // The player stood at an exit or rode a raft: not in the moment he steps off.
        public void Hold(float now, float seconds) => quietUntil = Mathf.Max(quietUntil, now + seconds);
    }
}
