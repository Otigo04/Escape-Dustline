using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The five events of the quarry.
    public sealed partial class QuarryDirector
    {
        // an event that finds no place right now tries again a little later
        const float TryAgain = 20f;
        static readonly int KindCount = System.Enum.GetValues(typeof(QuarryEvent)).Length;

        readonly bool[] running = new bool[KindCount];
        readonly Vector3[] places = new Vector3[KindCount];
        // where one can stand and look at it ("go there")
        readonly Vector3[] beside = new Vector3[KindCount];
        PlannedQuarryEvent[] plan = new PlannedQuarryEvent[0];
        float[] due = new float[0];
        FireInTheHole chain;
        LakeDrain lake;
        RunawayTruck truck;
        LunchBreak lunch;
        FalconHour hour;

        public IReadOnlyList<PlannedQuarryEvent> Plan => plan;
        public bool IsRunning(QuarryEvent kind) => running[(int)kind];
        // Where it happens, or happened last. Zero: it did not happen yet.
        public Vector3 PlaceOf(QuarryEvent kind) => places[(int)kind];
        public Vector3 BesideOf(QuarryEvent kind) => beside[(int)kind];

        void PlanEvents(int seed, float duration)
        {
            chain = new FireInTheHole(transform);
            lake = new LakeDrain();
            truck = new RunawayTruck(transform);
            lunch = new LunchBreak();
            hour = new FalconHour();
            plan = QuarryEventPlan.Roll(seed, duration);
            due = new float[plan.Length];
            for (int i = 0; i < plan.Length; i++)
                due[i] = plan[i].At;
        }

        void TickEventClock(float now)
        {
            for (int i = 0; i < plan.Length; i++)
            {
                if (now < due[i])
                    continue;
                due[i] = HazardMath.StartAt(due[i], now, AtExit() || AnyRunning() || ropeway.Riding || blasts.AnyCounting);
                if (now < due[i])
                    continue;
                Force(plan[i].Kind);
                due[i] = running[(int)plan[i].Kind] ? float.PositiveInfinity : now + TryAgain;
            }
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

        // Planned charges wait while something else needs the ways.
        bool EventHoldsBlasts()
        {
            for (int i = 0; i < running.Length; i++)
                if (running[i] && QuarryEventPlan.HoldsBlasts((QuarryEvent)i))
                    return true;
            return false;
        }

        // Starts an event now, planned or not, also beside another one (cheats, tests). Does nothing while the same one is
        // running, or when it finds no place.
        public void Force(QuarryEvent kind)
        {
            RaidManager manager = RaidManager.Instance;
            if (!ready || over || running[(int)kind] || manager == null || manager.Player == null || !Begin(kind, manager.Player.transform.position))
                return;
            running[(int)kind] = true;
            RaidEscalation.AnnounceEvent(QuarryEventPlan.Banner(kind), EventIcons.Of(kind));
            Changed?.Invoke(kind, places[(int)kind], true);
        }

        bool Begin(QuarryEvent kind, Vector3 player)
        {
            switch (kind)
            {
                case QuarryEvent.FireInTheHole:
                    chain.Begin();
                    Place(kind, chain.Place, QuarryLayout.On(-16f, 30f));
                    return true;
                case QuarryEvent.LakeDrains:
                    lake.Begin(loot);
                    Place(kind, new Vector3(QuarryLayout.LakeTruck.x, 0f, QuarryLayout.LakeTruck.z), LakeDrain.Beside);
                    return true;
                case QuarryEvent.RunawayTruck:
                    if (!truck.Begin())
                        return false;
                    // beside the road on the rim, not on it
                    Place(kind, truck.Place, QuarryLayout.On(60f, 40f));
                    return true;
                case QuarryEvent.LunchBreak:
                    lunch.Begin();
                    Place(kind, LunchBreak.Place, LunchBreak.Beside);
                    return true;
                default:
                    if (!hour.Begin(player, random, loot, falcons))
                        return false;
                    Vector3 way = player - hour.Place;
                    way.y = 0f;
                    Vector3 stand = hour.Place + way.normalized * 14f;
                    Place(kind, hour.Place, QuarryModels.Stand(new Vector3(stand.x, hour.Place.y, stand.z), 6f, out Vector3 at) ? at : hour.Place);
                    return true;
            }
        }

        void Place(QuarryEvent kind, Vector3 at, Vector3 stand)
        {
            places[(int)kind] = at;
            beside[(int)kind] = stand;
        }

        void End(QuarryEvent kind)
        {
            if (!running[(int)kind])
                return;
            running[(int)kind] = false;
            Changed?.Invoke(kind, places[(int)kind], false);
        }

        void TickEvents(float dt)
        {
            if (IsRunning(QuarryEvent.FireInTheHole))
            {
                chain.Tick(dt, loot);
                places[(int)QuarryEvent.FireInTheHole] = chain.Place;
                if (!chain.Running)
                    End(QuarryEvent.FireInTheHole);
            }
            if (IsRunning(QuarryEvent.LakeDrains))
            {
                lake.Tick(dt);
                if (!lake.Running)
                    End(QuarryEvent.LakeDrains);
            }
            // also afterwards: the wreck becomes solid as soon as there is room
            truck.Tick(dt, loot);
            if (IsRunning(QuarryEvent.RunawayTruck))
            {
                places[(int)QuarryEvent.RunawayTruck] = truck.Place;
                if (!truck.Running)
                    End(QuarryEvent.RunawayTruck);
            }
            if (IsRunning(QuarryEvent.LunchBreak))
            {
                lunch.Tick(dt);
                if (!lunch.Running)
                    End(QuarryEvent.LunchBreak);
            }
            if (IsRunning(QuarryEvent.FalconHour))
            {
                hour.Tick(dt, falcons);
                if (!hour.Running)
                    End(QuarryEvent.FalconHour);
            }
        }

        void StopEvents()
        {
            truck.Stop();
            chain.Destroy();
        }

        void EndEvents()
        {
            chain?.Destroy();
            truck?.Destroy();
        }
    }
}
