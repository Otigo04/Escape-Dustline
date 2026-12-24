using System.Collections.Generic;
using Dustline.Combat;
using UnityEngine;

namespace Dustline.Raid
{
    // The five events of the forest.
    public sealed partial class ForestDirector
    {
        const int MoonWolves = 7;
        const float MoonSeconds = 150f;
        // an event that finds no place right now tries again a little later
        const float TryAgain = 20f;
        static readonly int KindCount = System.Enum.GetValues(typeof(ForestEvent)).Length;

        readonly bool[] running = new bool[KindCount];
        readonly Vector3[] places = new Vector3[KindCount];
        // where one can stand and look at it ("go there")
        readonly Vector3[] beside = new Vector3[KindCount];
        PlannedForestEvent[] plan = new PlannedForestEvent[0];
        float[] due = new float[0];
        Whiteout whiteout;
        WhiteStag stag;
        MarketLights market;
        OpenSeason season;
        WolfPack moonPack;
        float moonEnds;

        public IReadOnlyList<PlannedForestEvent> Plan => plan;
        public bool IsRunning(ForestEvent kind) => running[(int)kind];
        // Where it happens, or happened last. Zero: it did not happen yet, or everywhere.
        public Vector3 PlaceOf(ForestEvent kind) => places[(int)kind];
        public Vector3 BesideOf(ForestEvent kind) => beside[(int)kind];

        void PlanEvents(int seed, float duration)
        {
            var storm = new GameObject("Whiteout");
            storm.transform.SetParent(transform, false);
            whiteout = storm.AddComponent<Whiteout>();
            stag = new WhiteStag(transform);
            market = new MarketLights(transform);
            season = new OpenSeason(transform);
            plan = ForestEventPlan.Roll(seed, duration);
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
                due[i] = HazardMath.StartAt(due[i], now, AtExit() || AnyRunning() || sled.Riding);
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

        // Starts an event now, planned or not, also beside another one (cheats, tests, the quest at the market tree). Does
        // nothing while the same one is running, or when it finds no place.
        public void Force(ForestEvent kind)
        {
            RaidManager manager = RaidManager.Instance;
            if (!ready || over || running[(int)kind] || manager == null || manager.Player == null || !Begin(kind, manager.Player.transform.position))
                return;
            running[(int)kind] = true;
            RaidEscalation.AnnounceEvent(ForestEventPlan.Banner(kind), EventIcons.Of(kind));
            Changed?.Invoke(kind, places[(int)kind], true);
        }

        bool Begin(ForestEvent kind, Vector3 player)
        {
            player.y = 0f;
            switch (kind)
            {
                case ForestEvent.WhiteStag:
                    if (!stag.Begin(player, random))
                        return false;
                    // the mark on the map is where the trail begins, following it is up to the player
                    Place(kind, stag.TrailStart, stag.TrailStart);
                    return true;
                case ForestEvent.Whiteout:
                    whiteout.Begin();
                    return true;
                case ForestEvent.WolfMoon:
                    return StartMoon(player);
                case ForestEvent.LightsComeOn:
                    market.Begin(loot);
                    Place(kind, ForestPlan.MarketTree, ForestPlan.MarketTree + new Vector3(-6f, 0f, -11f));
                    return true;
                default:
                    if (!season.Begin(player, random))
                        return false;
                    Place(kind, season.Place, season.Place + Aside(player - season.Place));
                    return true;
            }
        }

        static Vector3 Aside(Vector3 way)
        {
            way.y = 0f;
            return way.normalized * 14f;
        }

        void Place(ForestEvent kind, Vector3 at, Vector3 stand)
        {
            places[(int)kind] = at;
            beside[(int)kind] = stand;
        }

        void End(ForestEvent kind)
        {
            if (!running[(int)kind])
                return;
            running[(int)kind] = false;
            Changed?.Invoke(kind, places[(int)kind], false);
        }

        // From the end of its way that is further from the player.
        bool StartMoon(Vector3 player)
        {
            Vector2[] line = ForestLayout.WolfMoonWay;
            bool back = (ForestModels.Ground(line[0]) - player).sqrMagnitude < (ForestModels.Ground(line[line.Length - 1]) - player).sqrMagnitude;
            moonPack = null;
            for (int i = 0; i < 3 && moonPack == null; i++)
                moonPack = WolfPack.Spawn(ForestModels.Ground(line[back ? line.Length - 1 - i : i]), MoonWolves, true);
            if (moonPack == null)
                return false;
            var way = new List<Vector3>(line.Length);
            for (int i = 0; i < line.Length; i++)
                way.Add(ForestModels.Ground(line[back ? line.Length - 1 - i : i]));
            moonPack.Walk(way);
            moonEnds = Time.time + MoonSeconds;
            ForestSounds.PlayFlat("wolf_howl", 0.9f);
            Place(ForestEvent.WolfMoon, moonPack.Position, moonPack.Position + Aside(player - moonPack.Position));
            return true;
        }

        void TickEvents(float dt, Health player)
        {
            if (running[(int)ForestEvent.WhiteStag])
            {
                stag.Tick(dt, player, loot);
                if (!stag.Running)
                    End(ForestEvent.WhiteStag);
            }
            if (running[(int)ForestEvent.Whiteout] && !whiteout.Running)
                End(ForestEvent.Whiteout);
            if (running[(int)ForestEvent.WolfMoon])
            {
                bool gone = moonPack == null || moonPack.Alive == 0;
                if (!gone)
                    Place(ForestEvent.WolfMoon, moonPack.Position, moonPack.Position + Aside(player.transform.position - moonPack.Position));
                if (gone || Time.time > moonEnds)
                {
                    moonPack = null;
                    End(ForestEvent.WolfMoon);
                }
            }
            if (running[(int)ForestEvent.LightsComeOn])
            {
                market.Tick(dt);
                if (!market.Running)
                    End(ForestEvent.LightsComeOn);
            }
            else
                market.Rest(dt);
            if (running[(int)ForestEvent.OpenSeason])
            {
                season.Tick(dt, player, loot);
                Place(ForestEvent.OpenSeason, season.Place, season.Place + Aside(player.transform.position - season.Place));
                if (!season.Running)
                    End(ForestEvent.OpenSeason);
            }
        }

        // The scene is going away and the objects go with it. The whiteout takes its sky away itself: ended from here it would
        // put back the one of a map that is gone.
        void EndEvents() => stag?.Destroy();
    }
}
