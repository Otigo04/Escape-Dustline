using Dustline.Combat;
using UnityEngine;

namespace Dustline.Raid
{
    // The six events of Rust Harbor. Never two at once, whoever starts them.
    public sealed partial class HarborDirector
    {
        // not in the moment somebody steps out of a boat or an exit
        const float AfterTravel = 6f;
        static readonly int KindCount = System.Enum.GetValues(typeof(HarborEvent)).Length;

        readonly bool[] running = new bool[KindCount];
        readonly Vector3[] places = new Vector3[KindCount];
        PlannedHarborEvent[] plan = new PlannedHarborEvent[0];
        CheckpointAgenda agenda;
        WhaleBreach whale;
        GhostLiner liner;
        Waterspout spout;
        FireBarge barge;
        ShoreLeave shore;
        JungleBloom bloom;
        int raidSeed;

        public System.Collections.Generic.IReadOnlyList<PlannedHarborEvent> Plan => plan;
        public bool IsRunning(HarborEvent kind) => running[(int)kind];
        // Where it happens, or happened last. Zero: it did not happen yet.
        public Vector3 PlaceOf(HarborEvent kind) => places[(int)kind];

        // where one can stand and look at it ("go there")
        public Vector3 BesideOf(HarborEvent kind)
        {
            switch (kind)
            {
                case HarborEvent.SheIsBack: return landing.Find(WhaleBreach.Beside);
                case HarborEvent.GhostLiner: return landing.Find(GhostLiner.Beside);
                case HarborEvent.Waterspout: return landing.Find(spout.Beside);
                case HarborEvent.FireBarge: return landing.Find(FireBarge.Beside);
                case HarborEvent.ShoreLeave: return landing.Find(HarborEventPlan.Spot(kind));
                default: return landing.Find(HarborEventPlan.Spot(kind));
            }
        }

        void PlanEvents(int seed, float duration)
        {
            raidSeed = seed;
            whale = new WhaleBreach(transform);
            liner = new GhostLiner(transform);
            spout = new Waterspout(transform);
            barge = new FireBarge(transform);
            shore = new ShoreLeave(transform);
            bloom = new JungleBloom(transform);
            plan = HarborEventPlan.Roll(seed, duration);
            agenda = HarborEventPlan.Agenda(plan, duration);
        }

        void TickEventClock(float now)
        {
            // the storm is enough of an event
            if (RaidEscalation.ExitsForced)
                return;
            bool away = AtExit();
            if (away)
                agenda.Hold(now, AfterTravel);
            int i = agenda.Next(now, away || AnyRunning());
            if (i < 0)
                return;
            HarborEvent kind = plan[i].Kind;
            // a cheat may have used it up already: then it is not tried again and again
            Force(kind);
            if (IsRunning(kind) || places[(int)kind] != Vector3.zero)
                agenda.Started(i);
            else
                agenda.Failed(i, now);
        }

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
        public void Force(HarborEvent kind)
        {
            RaidManager manager = RaidManager.Instance;
            if (!ready || over || AnyRunning() || manager == null || manager.Player == null || !Begin(kind))
                return;
            running[(int)kind] = true;
            RaidEscalation.AnnounceEvent(HarborEventPlan.Banner(kind), EventIcons.Of(kind));
            Changed?.Invoke(kind, places[(int)kind], true);
        }

        bool Begin(HarborEvent kind)
        {
            bool began;
            switch (kind)
            {
                case HarborEvent.SheIsBack: began = whale.Begin(raidSeed); break;
                case HarborEvent.GhostLiner: began = liner.Begin(); break;
                case HarborEvent.Waterspout: began = spout.Begin(raidSeed); break;
                case HarborEvent.FireBarge: began = barge.Begin(); break;
                case HarborEvent.ShoreLeave: began = shore.Begin(loot); break;
                default: began = bloom.Begin(raidSeed); break;
            }
            if (began)
                places[(int)kind] = PlaceNow(kind);
            return began;
        }

        Vector3 PlaceNow(HarborEvent kind)
        {
            switch (kind)
            {
                case HarborEvent.SheIsBack: return whale.Place;
                case HarborEvent.Waterspout: return spout.Place;
                case HarborEvent.FireBarge: return barge.Place;
                default: return HarborEventPlan.Spot(kind);
            }
        }

        // Follows an event that moves, and ends it once its part says it no longer runs.
        void Follow(HarborEvent kind, bool runs)
        {
            if (!running[(int)kind])
                return;
            if (runs)
            {
                places[(int)kind] = PlaceNow(kind);
                return;
            }
            running[(int)kind] = false;
            agenda.Ended(RaidEscalation.Elapsed);
            Changed?.Invoke(kind, places[(int)kind], false);
        }

        // Also what is over is asked: the sky clears slowly, the safe swings open, a wreck sinks.
        void TickEvents(float dt, Health player)
        {
            whale.Tick(dt, landing, loot);
            Follow(HarborEvent.SheIsBack, whale.Running);
            liner.Tick(dt, player, landing, loot);
            Follow(HarborEvent.GhostLiner, liner.Running);
            spout.Tick(dt, player, landing, loot);
            Follow(HarborEvent.Waterspout, spout.Running);
            barge.Tick(dt, landing, loot);
            Follow(HarborEvent.FireBarge, barge.Running);
            shore.Tick(dt);
            Follow(HarborEvent.ShoreLeave, shore.Running);
            bloom.Tick(dt, player, landing, loot);
            Follow(HarborEvent.Bloom, bloom.Running);
        }

        void StopEvents()
        {
            whale.Stop();
            liner.Stop();
            spout.Stop();
            barge.Stop();
            shore.Stop();
            bloom.Stop();
        }

        void EndEvents()
        {
            whale?.Destroy();
            liner?.Destroy();
            spout?.Destroy();
            barge?.Destroy();
            shore?.Destroy();
            bloom?.Destroy();
        }
    }
}
