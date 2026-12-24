using Dustline.Combat;
using UnityEngine;

namespace Dustline.Raid
{
    // The six events of Checkpoint Zero. Never two at once, whoever starts them.
    public sealed partial class CheckpointDirector
    {
        // not in the moment somebody steps off the raft or out of an exit
        const float AfterTravel = 6f;
        static readonly int KindCount = System.Enum.GetValues(typeof(CheckpointEvent)).Length;

        readonly bool[] running = new bool[KindCount];
        readonly Vector3[] places = new Vector3[KindCount];
        PlannedCheckpointEvent[] plan = new PlannedCheckpointEvent[0];
        CheckpointAgenda agenda;
        Breakthrough tank;
        PatchworkBalloon balloon;
        BorderOpen border;
        LostLuggage luggage;
        ShedFireworks fireworks;
        WireStorm storm;
        int raidSeed;

        public System.Collections.Generic.IReadOnlyList<PlannedCheckpointEvent> Plan => plan;
        public bool IsRunning(CheckpointEvent kind) => running[(int)kind];
        // Where it happens, or happened last. Zero: it did not happen yet.
        public Vector3 PlaceOf(CheckpointEvent kind) => places[(int)kind];

        // where one can stand and look at it ("go there")
        public Vector3 BesideOf(CheckpointEvent kind)
        {
            switch (kind)
            {
                // it moves: beside it now, or beside what is left of it
                case CheckpointEvent.Breakthrough: return tank.StartsIn > 0f ? Breakthrough.Beside : landing.Find(tank.Place + new Vector3(-5f, 0f, -6f));
                case CheckpointEvent.PatchworkBalloon: return landing.Find(balloon.Beside);
                case CheckpointEvent.BorderOpen: return BorderOpen.Beside;
                case CheckpointEvent.LostLuggage: return LostLuggage.Beside;
                case CheckpointEvent.Fireworks: return ShedFireworks.Beside;
                default: return WireStorm.Beside;
            }
        }

        void PlanEvents(int seed, float duration)
        {
            raidSeed = seed;
            tank = new Breakthrough(transform);
            balloon = new PatchworkBalloon(transform);
            border = new BorderOpen(transform);
            luggage = new LostLuggage(transform);
            fireworks = new ShedFireworks(transform);
            storm = new WireStorm(transform);
            plan = CheckpointEventPlan.Roll(seed, duration);
            agenda = new CheckpointAgenda(plan, duration);
        }

        void TickEventClock(float now)
        {
            // the storm is enough of an event
            if (RaidEscalation.ExitsForced)
                return;
            bool away = AtExit() || BorderPaths.Travelling;
            if (away)
                agenda.Hold(now, AfterTravel);
            int i = agenda.Next(now, away || AnyRunning());
            if (i < 0)
                return;
            CheckpointEvent kind = agenda[i].Kind;
            // a cheat may have used it up already: then it is not tried again and again
            Force(kind);
            if (IsRunning(kind) || UsedUp(kind))
                agenda.Started(i);
            else
                agenda.Failed(i, now);
        }

        bool UsedUp(CheckpointEvent kind) => places[(int)kind] != Vector3.zero;

        bool AtExit()
        {
            foreach (ExtractionZone exit in exits)
                if (exit != null && exit.PlayerInside)
                    return true;
            return false;
        }

        bool AnyRunning()
        {
            foreach (bool on in running)
                if (on)
                    return true;
            return false;
        }

        // Starts an event now, planned or not (cheats, tests). Does nothing while one is running, or when it is used up.
        public void Force(CheckpointEvent kind)
        {
            RaidManager manager = RaidManager.Instance;
            if (!ready || over || AnyRunning() || manager == null || manager.Player == null || !Begin(kind))
                return;
            running[(int)kind] = true;
            RaidEscalation.AnnounceEvent(CheckpointEventPlan.Banner(kind), EventIcons.Of(kind));
            Changed?.Invoke(kind, places[(int)kind], true);
        }

        bool Begin(CheckpointEvent kind)
        {
            bool began;
            Vector3 at;
            switch (kind)
            {
                case CheckpointEvent.Breakthrough:
                    began = tank.Begin();
                    at = tank.Place;
                    break;
                case CheckpointEvent.PatchworkBalloon:
                    began = balloon.Begin(random);
                    at = balloon.Place;
                    break;
                case CheckpointEvent.BorderOpen:
                    began = border.Begin(loot);
                    at = BorderOpen.Place;
                    break;
                case CheckpointEvent.LostLuggage:
                    began = luggage.Begin(raidSeed);
                    at = LostLuggage.Place;
                    break;
                case CheckpointEvent.Fireworks:
                    began = fireworks.Begin(raidSeed);
                    at = ShedFireworks.Place;
                    break;
                default:
                    began = storm.Begin(raidSeed);
                    at = storm.Place;
                    break;
            }
            if (began)
                places[(int)kind] = at;
            return began;
        }

        // Ends an event once its part says it no longer runs.
        void Close(CheckpointEvent kind, bool runs)
        {
            if (runs || !running[(int)kind])
                return;
            running[(int)kind] = false;
            agenda.Ended(RaidEscalation.Elapsed);
            Changed?.Invoke(kind, places[(int)kind], false);
        }

        // Also what is over is asked: wrecks become solid when there is room, the vault waits for whoever is inside, the sky
        // clears slowly.
        void TickEvents(float dt, Health player)
        {
            tank.Tick(dt, landing, loot);
            if (tank.Running)
                places[(int)CheckpointEvent.Breakthrough] = tank.Place;
            Close(CheckpointEvent.Breakthrough, tank.Running);
            balloon.Tick(dt, landing, loot);
            if (balloon.Running)
                places[(int)CheckpointEvent.PatchworkBalloon] = balloon.Place;
            Close(CheckpointEvent.PatchworkBalloon, balloon.Running);
            border.Tick(dt, player);
            Close(CheckpointEvent.BorderOpen, border.Running);
            luggage.Tick(dt, landing);
            Close(CheckpointEvent.LostLuggage, luggage.Running);
            fireworks.Tick(dt, landing, loot);
            Close(CheckpointEvent.Fireworks, fireworks.Running);
            storm.Tick(dt, player, loot);
            if (storm.Running)
                places[(int)CheckpointEvent.Thunderstorm] = storm.Place;
            Close(CheckpointEvent.Thunderstorm, storm.Running);
        }

        void StopEvents()
        {
            tank.Stop();
            balloon.Stop();
            border.Stop();
            luggage.Stop();
            fireworks.Stop();
            storm.Stop();
        }

        void EndEvents()
        {
            tank?.Destroy();
            balloon?.Destroy();
            border?.Destroy();
            luggage?.Destroy();
            fireworks?.Destroy();
            storm?.Destroy();
        }
    }
}
