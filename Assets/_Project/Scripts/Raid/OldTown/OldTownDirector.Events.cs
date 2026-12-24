using System.Collections.Generic;
using Dustline.Combat;
using UnityEngine;

namespace Dustline.Raid
{
    // The five events of the old town.
    public sealed partial class OldTownDirector
    {
        // an event that finds no place right now tries again a little later
        const float TryAgain = 20f;
        static readonly int KindCount = System.Enum.GetValues(typeof(OldTownEvent)).Length;

        readonly bool[] running = new bool[KindCount];
        readonly Vector3[] places = new Vector3[KindCount];
        // where one can stand and look at it ("go there")
        readonly Vector3[] beside = new Vector3[KindCount];
        PlannedOldTownEvent[] plan = new PlannedOldTownEvent[0];
        float[] due = new float[0];
        LightsOn lights;
        LastTram tram;
        OperaNight opera;
        RunawayFloat parade;
        FallingHand hand;

        public IReadOnlyList<PlannedOldTownEvent> Plan => plan;
        public LastTram Tram => tram;
        public bool IsRunning(OldTownEvent kind) => running[(int)kind];
        // Where it happens, or happened last. Zero: it did not happen yet.
        public Vector3 PlaceOf(OldTownEvent kind) => places[(int)kind];
        public Vector3 BesideOf(OldTownEvent kind) => beside[(int)kind];

        void PlanEvents(int seed, float duration)
        {
            lights = new LightsOn(transform);
            tram = new LastTram(transform);
            opera = new OperaNight(transform);
            parade = new RunawayFloat(transform);
            hand = new FallingHand(transform);
            plan = OldTownEventPlan.Roll(seed, duration);
            due = new float[plan.Length];
            for (int i = 0; i < plan.Length; i++)
                due[i] = plan[i].At;
        }

        void TickEventClock(float now, Health player)
        {
            // the storm is enough of an event
            if (RaidEscalation.ExitsForced)
                return;
            for (int i = 0; i < plan.Length; i++)
            {
                if (now < due[i])
                    continue;
                // whoever is in the tunnel would miss it
                due[i] = HazardMath.StartAt(due[i], now, AtExit() || AnyRunning() || OldTownPlan.InTunnel(player.transform.position));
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

        // Starts an event now, planned or not, also beside another one (cheats, tests). Does nothing while the same one is
        // running, or when it is used up.
        public void Force(OldTownEvent kind)
        {
            RaidManager manager = RaidManager.Instance;
            if (!ready || over || running[(int)kind] || manager == null || manager.Player == null || !Begin(kind, manager.Player.transform.position))
                return;
            running[(int)kind] = true;
            RaidEscalation.AnnounceEvent(OldTownEventPlan.Banner(kind), EventIcons.Of(kind));
            Changed?.Invoke(kind, places[(int)kind], true);
        }

        bool Begin(OldTownEvent kind, Vector3 player)
        {
            switch (kind)
            {
                case OldTownEvent.LightsOn:
                    lights.Begin(loot);
                    OldTownLayout.Vault near = LightsOn.Nearest(player);
                    Place(kind, near.Door, near.Inside(0f, -4f));
                    return true;
                case OldTownEvent.LastTram:
                    tram.Begin(loot);
                    Place(kind, tram.Place, LastTram.Beside);
                    return true;
                case OldTownEvent.OperaNight:
                    opera.Begin(loot);
                    Place(kind, OperaNight.Place, OperaNight.Beside);
                    return true;
                case OldTownEvent.RunawayFloat:
                    if (!parade.Begin())
                        return false;
                    Place(kind, parade.Place, RunawayFloat.Beside);
                    return true;
                default:
                    if (!hand.Begin(random))
                        return false;
                    Place(kind, FallingHand.Place, FallingHand.Beside);
                    return true;
            }
        }

        void Place(OldTownEvent kind, Vector3 at, Vector3 stand)
        {
            places[(int)kind] = at;
            beside[(int)kind] = stand;
        }

        // Ends an event once its part says it no longer runs.
        void Close(OldTownEvent kind, bool runs)
        {
            if (runs || !running[(int)kind])
                return;
            running[(int)kind] = false;
            Changed?.Invoke(kind, places[(int)kind], false);
        }

        void TickEvents(float dt, Health player)
        {
            // also afterwards: the shutters wait for whoever is inside, and the wreck becomes solid when there is room
            lights.Tick(dt, player);
            Close(OldTownEvent.LightsOn, lights.Running);
            // the colliders of the tram moved, and who is on it: before he walks on
            if (tram.Tick(dt))
            {
                places[(int)OldTownEvent.LastTram] = tram.Place;
                Physics.SyncTransforms();
            }
            Close(OldTownEvent.LastTram, tram.Running);
            opera.Tick(dt);
            Close(OldTownEvent.OperaNight, opera.Running);
            parade.Tick(dt, loot);
            if (parade.Running)
                places[(int)OldTownEvent.RunawayFloat] = parade.Place;
            Close(OldTownEvent.RunawayFloat, parade.Running);
            hand.Tick(dt);
            Close(OldTownEvent.FallingHand, hand.Running);
        }

        void StopEvents()
        {
            tram.Stop();
            parade.Stop();
            hand.Stop();
        }

        void EndEvents()
        {
            tram?.Destroy();
            parade?.Destroy();
            hand?.Destroy();
        }
    }
}
