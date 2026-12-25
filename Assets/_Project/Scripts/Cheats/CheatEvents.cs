using System;
using System.Collections.Generic;
using Dustline.Raid;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Cheats
{
    // Every event a raid can have, for the "Events" tab: start it now, planned or not, and go where it happens.
    // The list for people is docs/events.md.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CheatEvents
    {
        public sealed class Entry
        {
            // map id (RaidMaps), null = every map with a raid clock
            public string Map;
            public string Name;
            public string Hint;
            public Func<string> Start;
            public Func<bool> Running = () => false;
            // null: it has no place
            public Func<Vector3> Place;
            // where to stand and look at it; null: a few steps south west of the place
            public Func<Vector3> Beside;
        }

        public static readonly IReadOnlyList<Entry> All = Build();

        // The id of the raid map that is loaded, null outside.
        public static string CurrentMap => RaidMaps.ForScene(SceneManager.GetActiveScene().name)?.Id;

        static List<Entry> Build()
        {
            var list = new List<Entry>
            {
                Clock("Storm warning", "Banner, 2 min to the storm", RaidPhase.Calm),
                Clock("Last call", "Every exit opens, 60 s left", RaidPhase.LastCall),
                Clock("Overtime", "The storm takes 3 health/s, 1 indoors", RaidPhase.Overtime)
            };
            foreach (IndustrialEvent kind in Enum.GetValues(typeof(IndustrialEvent)))
                list.Add(Industrial(kind));
            foreach (HarvestEvent kind in Enum.GetValues(typeof(HarvestEvent)))
                list.Add(Harvest(kind));
            foreach (DepotEvent kind in Enum.GetValues(typeof(DepotEvent)))
                list.Add(Depot(kind));
            foreach (ForestEvent kind in Enum.GetValues(typeof(ForestEvent)))
                list.Add(Forest(kind));
            foreach (QuarryEvent kind in Enum.GetValues(typeof(QuarryEvent)))
                list.Add(Quarry(kind));
            list.Add(NextBlast());
            foreach (OldTownEvent kind in Enum.GetValues(typeof(OldTownEvent)))
                list.Add(OldTown(kind));
            list.Add(NextBell());
            foreach (CheckpointEvent kind in Enum.GetValues(typeof(CheckpointEvent)))
                list.Add(Checkpoint(kind));
            foreach (HarborEvent kind in Enum.GetValues(typeof(HarborEvent)))
                list.Add(Harbor(kind));
            foreach (MineEvent kind in Enum.GetValues(typeof(MineEvent)))
                list.Add(Mine(kind));
            foreach (ValeriaEvent kind in Enum.GetValues(typeof(ValeriaEvent)))
                list.Add(Valeria(kind));
            foreach (SuburbsEvent kind in Enum.GetValues(typeof(SuburbsEvent)))
                list.Add(Suburbs(kind));
            return list;
        }

        // Calm stands for the warning, the only thing the clock says before its first phase.
        static Entry Clock(string name, string hint, RaidPhase phase) => new Entry
        {
            Name = name, Hint = hint,
            Start = () =>
            {
                if (!CheatActions.InRaid || RaidEscalation.Current == null)
                    return "Only in a raid with a clock.";
                bool done = phase == RaidPhase.Calm ? RaidEscalation.Current.SkipToWarning() : RaidEscalation.Current.SkipTo(phase);
                return done ? $"{name}: now." : $"{name}: the raid is past that.";
            }
        };

        static Entry Industrial(IndustrialEvent kind) => new Entry
        {
            Map = IndustrialDirector.MapId, Name = NameOf(kind), Hint = HintOf(kind),
            Running = () => IndustrialDirector.Current != null && IndustrialDirector.Current.IsRunning(kind),
            Place = kind == IndustrialEvent.Blackout ? null : () => IndustrialDirector.PlaceOf(kind),
            Start = () =>
            {
                IndustrialDirector director = IndustrialDirector.Current;
                return Force(IndustrialDirector.MapId, NameOf(kind), director != null, () => director.IsRunning(kind), () => director.Force(kind));
            }
        };

        static Entry Harvest(HarvestEvent kind) => new Entry
        {
            Map = HarvestLayout.MapId, Name = NameOf(kind), Hint = HintOf(kind),
            Running = () => HarvestDirector.Current != null && HarvestDirector.Current.IsRunning(kind),
            Place = kind == HarvestEvent.DustStorm ? null : () => HarvestDirector.Current != null ? HarvestDirector.Current.PlaceOf(kind) : Vector3.zero,
            Start = () =>
            {
                HarvestDirector director = HarvestDirector.Current;
                return Force(HarvestLayout.MapId, NameOf(kind), director != null, () => director.IsRunning(kind), () => director.Force(kind));
            }
        };

        static Entry Depot(DepotEvent kind) => new Entry
        {
            Map = DepotPlan.MapId, Name = NameOf(kind), Hint = HintOf(kind),
            Running = () => DepotDirector.Current != null && DepotDirector.Current.IsRunning(kind),
            Place = kind == DepotEvent.SignalFailure ? null : () => DepotDirector.Current != null ? DepotDirector.Current.PlaceOf(kind) : Vector3.zero,
            Beside = () => DepotDirector.Current.BesideOf(kind),
            Start = () =>
            {
                DepotDirector director = DepotDirector.Current;
                return Force(DepotPlan.MapId, NameOf(kind), director != null, () => director.IsRunning(kind), () => director.Force(kind));
            }
        };

        static Entry Forest(ForestEvent kind) => new Entry
        {
            Map = ForestPlan.MapId, Name = NameOf(kind), Hint = HintOf(kind),
            Running = () => ForestDirector.Current != null && ForestDirector.Current.IsRunning(kind),
            Place = kind == ForestEvent.Whiteout ? null : () => ForestDirector.Current != null ? ForestDirector.Current.PlaceOf(kind) : Vector3.zero,
            Beside = () => ForestDirector.Current.BesideOf(kind),
            Start = () =>
            {
                ForestDirector director = ForestDirector.Current;
                return Force(ForestPlan.MapId, NameOf(kind), director != null, () => director.IsRunning(kind), () => director.Force(kind));
            }
        };

        static Entry Quarry(QuarryEvent kind) => new Entry
        {
            Map = QuarryPlan.MapId, Name = NameOf(kind), Hint = HintOf(kind),
            Running = () => QuarryDirector.Current != null && QuarryDirector.Current.IsRunning(kind),
            Place = () => QuarryDirector.Current != null ? QuarryDirector.Current.PlaceOf(kind) : Vector3.zero,
            Beside = () => QuarryDirector.Current.BesideOf(kind),
            Start = () =>
            {
                QuarryDirector director = QuarryDirector.Current;
                return Force(QuarryPlan.MapId, NameOf(kind), director != null, () => director.IsRunning(kind), () => director.Force(kind));
            }
        };

        static Entry Mine(MineEvent kind) => new Entry
        {
            Map = MinePlan.MapId, Name = NameOf(kind), Hint = HintOf(kind),
            Running = () => MineDirector.Current != null && MineDirector.Current.IsRunning(kind),
            Place = kind == MineEvent.LampsOut ? null : () => MineDirector.Current != null ? MineDirector.Current.PlaceOf(kind) : Vector3.zero,
            Beside = () => MineDirector.Current.BesideOf(kind),
            Start = () =>
            {
                MineDirector director = MineDirector.Current;
                return Force(MinePlan.MapId, NameOf(kind), director != null, () => director.IsRunning(kind), () => director.Force(kind));
            }
        };

        // Not an event: the charge that would be next goes off after its full warning.
        static Entry NextBlast() => new Entry
        {
            Map = QuarryPlan.MapId, Name = "Next blast", Hint = "15 s warning, then a way opens",
            Running = () => QuarryBlasts.Current != null && QuarryBlasts.Current.AnyCounting,
            Start = () =>
            {
                QuarryBlasts blasts = QuarryBlasts.Current;
                if (blasts == null || !CheatActions.InRaid)
                    return $"Only in a raid on {RaidMaps.Get(QuarryPlan.MapId).Name} (not in the arena).";
                return blasts.TriggerNext() ? "Next blast in 15 s." : "One is counting already, or all four ways are open.";
            }
        };

        static Entry OldTown(OldTownEvent kind) => new Entry
        {
            Map = OldTownPlan.MapId, Name = NameOf(kind), Hint = HintOf(kind),
            Running = () => OldTownDirector.Current != null && OldTownDirector.Current.IsRunning(kind),
            Place = () => OldTownDirector.Current != null ? OldTownDirector.Current.PlaceOf(kind) : Vector3.zero,
            Beside = () => OldTownDirector.Current.BesideOf(kind),
            Start = () =>
            {
                OldTownDirector director = OldTownDirector.Current;
                return Force(OldTownPlan.MapId, NameOf(kind), director != null, () => director.IsRunning(kind), () => director.Force(kind));
            }
        };

        // Not an event: the town clock strikes now. The second stroke opens the exit Tower Rope.
        static Entry NextBell() => new Entry
        {
            Map = OldTownPlan.MapId, Name = "Next bell", Hint = "14 s nobody hears you, an hour door opens",
            Running = () => TownClock.Current != null && TownClock.Current.Ringing,
            Start = () =>
            {
                TownClock clock = TownClock.Current;
                if (clock == null || !CheatActions.InRaid)
                    return $"Only in a raid on {RaidMaps.Get(OldTownPlan.MapId).Name} (not in the arena).";
                if (clock.Ringing)
                    return "It is ringing already.";
                clock.StrikeNow();
                return $"Bell {clock.Strikes + 1} strikes.";
            }
        };

        // Only one at a time: while one runs the others say they cannot start.
        static Entry Checkpoint(CheckpointEvent kind) => new Entry
        {
            Map = CheckpointPlan.MapId, Name = NameOf(kind), Hint = HintOf(kind),
            Running = () => CheckpointDirector.Current != null && CheckpointDirector.Current.IsRunning(kind),
            Place = () => CheckpointDirector.Current != null ? CheckpointDirector.Current.PlaceOf(kind) : Vector3.zero,
            Beside = () => CheckpointDirector.Current.BesideOf(kind),
            Start = () =>
            {
                CheckpointDirector director = CheckpointDirector.Current;
                return Force(CheckpointPlan.MapId, NameOf(kind), director != null, () => director.IsRunning(kind), () => director.Force(kind));
            }
        };

        static Entry Harbor(HarborEvent kind) => new Entry
        {
            Map = HarborPlan.MapId, Name = NameOf(kind), Hint = HintOf(kind),
            Running = () => HarborDirector.Current != null && HarborDirector.Current.IsRunning(kind),
            Place = () => HarborDirector.Current != null ? HarborDirector.Current.PlaceOf(kind) : Vector3.zero,
            Beside = () => HarborDirector.Current.BesideOf(kind),
            Start = () =>
            {
                HarborDirector director = HarborDirector.Current;
                return Force(HarborPlan.MapId, NameOf(kind), director != null, () => director.IsRunning(kind), () => director.Force(kind));
            }
        };

        // Only one at a time, like at Checkpoint Zero.
        static Entry Valeria(ValeriaEvent kind) => new Entry
        {
            Map = ValeriaEventPlan.MapId, Name = NameOf(kind), Hint = HintOf(kind),
            Running = () => ValeriaDirector.Current != null && ValeriaDirector.Current.IsRunning(kind),
            Place = () => ValeriaDirector.Current != null ? ValeriaDirector.Current.PlaceOf((int)kind) : Vector3.zero,
            Beside = () => ValeriaDirector.Current.BesideOf((int)kind),
            Start = () =>
            {
                ValeriaDirector director = ValeriaDirector.Current;
                return Force(ValeriaEventPlan.MapId, NameOf(kind), director != null, () => director.IsRunning(kind), () => director.Force(kind));
            }
        };

        // Only one at a time, like at Checkpoint Zero.
        static Entry Suburbs(SuburbsEvent kind) => new Entry
        {
            Map = SuburbsEventPlan.MapId, Name = NameOf(kind), Hint = HintOf(kind),
            Running = () => SuburbsDirector.Current != null && SuburbsDirector.Current.IsRunning(kind),
            Place = () => SuburbsDirector.Current != null ? SuburbsDirector.Current.PlaceOf((int)kind) : Vector3.zero,
            Beside = () => SuburbsDirector.Current.BesideOf((int)kind),
            Start = () =>
            {
                SuburbsDirector director = SuburbsDirector.Current;
                return Force(SuburbsEventPlan.MapId, NameOf(kind), director != null, () => director.IsRunning(kind), () => director.Force(kind));
            }
        };

        static string Force(string map, string name, bool here, Func<bool> running, Action start)
        {
            if (!here || !CheatActions.InRaid)
                return $"Only in a raid on {RaidMaps.Get(map).Name} (not in the arena).";
            if (running())
                return $"{name} is running already.";
            start();
            return running() ? $"{name} started." : $"{name} cannot start right now (its place is busy or used up).";
        }

        public static string GoTo(Entry entry)
        {
            if (entry.Place == null || !CheatActions.InRaid || entry.Map != CurrentMap)
                return "Only in a raid on its map.";
            // also when it is over: the crate it brought is still there
            Vector3 place = entry.Place();
            if (place == Vector3.zero)
                return "Start it first.";
            // beside it, not in the middle: some of them kill
            CheatActions.Teleport(entry.Beside != null ? entry.Beside() : place + new Vector3(-7f, 0f, -7f));
            return $"At: {entry.Name}.";
        }

        static string NameOf(IndustrialEvent kind)
        {
            switch (kind)
            {
                case IndustrialEvent.NightFreight: return "Freight train";
                case IndustrialEvent.ShiftSiren: return "Shift change";
                case IndustrialEvent.Blackout: return "Blackout";
                case IndustrialEvent.ToxicLeak: return "Gas leak";
                case IndustrialEvent.MagnetDrop: return "Crane drop";
                default: return "Furnace tapping";
            }
        }

        static string HintOf(IndustrialEvent kind)
        {
            switch (kind)
            {
                case IndustrialEvent.NightFreight: return "Train with 2 crates and guards";
                case IndustrialEvent.ShiftSiren: return "2 squads move, weapon case left open";
                case IndustrialEvent.Blackout: return "60 s dark, the vault opens";
                case IndustrialEvent.ToxicLeak: return "Gas spreads, better loot near by";
                case IndustrialEvent.MagnetDrop: return "Crane drops a crate";
                default: return "Slag channel hot, 3 times";
            }
        }

        static string NameOf(HarvestEvent kind)
        {
            switch (kind)
            {
                case HarvestEvent.DustStorm: return "Dust storm";
                case HarvestEvent.CombineRun: return "Runaway combine";
                case HarvestEvent.FieldFire: return "Field fire";
                case HarvestEvent.SupplyDrop: return "Supply drop";
                default: return "Irrigation";
            }
        }

        static string HintOf(HarvestEvent kind)
        {
            switch (kind)
            {
                case HarvestEvent.DustStorm: return "Nobody sees far";
                case HarvestEvent.CombineRun: return "Mows a lane, deadly, loses 2 crates";
                case HarvestEvent.FieldFire: return "A field burns with the wind";
                case HarvestEvent.SupplyDrop: return "Plane drops a weapon case";
                default: return "Mud slows, water puts out fire";
            }
        }

        static string NameOf(DepotEvent kind)
        {
            switch (kind)
            {
                case DepotEvent.ArmoredTrain: return "Armored train";
                case DepotEvent.UnscheduledArrival: return "Unscheduled arrival";
                case DepotEvent.Derailment: return "Derailment";
                case DepotEvent.SignalFailure: return "Signal failure";
                default: return "Mail run";
            }
        }

        static string HintOf(DepotEvent kind)
        {
            switch (kind)
            {
                case DepotEvent.ArmoredTrain: return "Stops 80 s, turret, 2 squads, vault";
                case DepotEvent.UnscheduledArrival: return "Lamps go out, dark train with 2 cases";
                case DepotEvent.Derailment: return "3 wagons tip over, 3 crates, fire";
                case DepotEvent.SignalFailure: return "60 s no bell, 2 s warning";
                default: return "Express throws out 5 mail bags";
            }
        }

        static string NameOf(ForestEvent kind)
        {
            switch (kind)
            {
                case ForestEvent.WhiteStag: return "White stag";
                case ForestEvent.Whiteout: return "Whiteout";
                case ForestEvent.WolfMoon: return "Wolf moon";
                case ForestEvent.LightsComeOn: return "Lights come on";
                default: return "Open season";
            }
        }

        static string HintOf(ForestEvent kind)
        {
            switch (kind)
            {
                case ForestEvent.WhiteStag: return "Glowing trail to a case, do not shoot";
                case ForestEvent.Whiteout: return "60 s snow, no tracks, short sight";
                case ForestEvent.WolfMoon: return "7 wolves hunt you, alpha has loot";
                case ForestEvent.LightsComeOn: return "Market lights up, presents, 2 squads";
                default: return "Flare over you, 2 squads follow tracks";
            }
        }

        static string NameOf(QuarryEvent kind)
        {
            switch (kind)
            {
                case QuarryEvent.FireInTheHole: return "Fire in the hole";
                case QuarryEvent.LakeDrains: return "Lake drains";
                case QuarryEvent.RunawayTruck: return "Runaway truck";
                case QuarryEvent.LunchBreak: return "Lunch break";
                default: return "Falcon hour";
            }
        }

        static string HintOf(QuarryEvent kind)
        {
            switch (kind)
            {
                case QuarryEvent.FireInTheHole: return "8 charges along the terrace, gold seam";
                case QuarryEvent.LakeDrains: return "90 s dry, crate at the sunken truck";
                case QuarryEvent.RunawayTruck: return "Down the haul road, deadly, 3 crates";
                case QuarryEvent.LunchBreak: return "45 s, everybody goes to the canteen";
                default: return "Falcons circle a camp: leader, 2 crates";
            }
        }

        static string NameOf(MineEvent kind)
        {
            switch (kind)
            {
                case MineEvent.CaveIn: return "Cave-in";
                case MineEvent.GhostTrain: return "Ghost train";
                case MineEvent.CrystalSong: return "Crystal song";
                default: return "Lamps out";
            }
        }

        static string HintOf(MineEvent kind)
        {
            switch (kind)
            {
                case MineEvent.CaveIn: return "6 s circles in a tunnel, rocks, ore with a case";
                case MineEvent.GhostTrain: return "Runs the rails, deadly, loses a crate at the lift";
                case MineEvent.CrystalSong: return "60 s, the grotto hears nothing, rare crystal";
                default: return "45 s dark, only crystals and your flashlight";
            }
        }

        static string NameOf(OldTownEvent kind)
        {
            switch (kind)
            {
                case OldTownEvent.LightsOn: return "Lights on";
                case OldTownEvent.LastTram: return "Last tram";
                case OldTownEvent.OperaNight: return "Opera night";
                case OldTownEvent.RunawayFloat: return "Runaway float";
                default: return "Falling hand";
            }
        }

        static string HintOf(OldTownEvent kind)
        {
            switch (kind)
            {
                case OldTownEvent.LightsOn: return "60 s power, 3 shutters with loot open";
                case OldTownEvent.LastTram: return "Stops 20 s at the market, 3 crates, ride it";
                case OldTownEvent.OperaNight: return "75 s, 3 crates on the stage, music hides shots";
                case OldTownEvent.RunawayFloat: return "Rolls through the streets, deadly, 4 crates";
                default: return "Clock hand crashes down, brass rains";
            }
        }

        static string NameOf(CheckpointEvent kind)
        {
            switch (kind)
            {
                case CheckpointEvent.Breakthrough: return "Breakthrough";
                case CheckpointEvent.PatchworkBalloon: return "Patchwork balloon";
                case CheckpointEvent.BorderOpen: return "Border open";
                case CheckpointEvent.LostLuggage: return "Lost luggage";
                case CheckpointEvent.Fireworks: return "Fireworks";
                default: return "Thunderstorm";
            }
        }

        static string HintOf(CheckpointEvent kind)
        {
            switch (kind)
            {
                case CheckpointEvent.Breakthrough: return "Tank rolls from the queue to the poppies, deadly, 3 crates";
                case CheckpointEvent.PatchworkBalloon: return "Drops 5 bags, lands beyond the river, 3 crates";
                case CheckpointEvent.BorderOpen: return "60 s green lights, gate and vault open, no alarm";
                case CheckpointEvent.LostLuggage: return "20 suitcases fly, each bursts with loot";
                case CheckpointEvent.Fireworks: return "Shed blows up, 40 s rockets, some fly flat, 3 crates";
                default: return "Lightning in mines and wire, 4 cabinets open";
            }
        }

        static string NameOf(HarborEvent kind)
        {
            switch (kind)
            {
                case HarborEvent.SheIsBack: return "She is back";
                case HarborEvent.GhostLiner: return "Ghost liner";
                case HarborEvent.Waterspout: return "Waterspout";
                case HarborEvent.FireBarge: return "Fire barge";
                case HarborEvent.ShoreLeave: return "Shore leave";
                default: return "Bloom";
            }
        }

        static string HintOf(HarborEvent kind)
        {
            switch (kind)
            {
                case HarborEvent.SheIsBack: return "Whale leaps 3 times, waves over the quay, 3 crates";
                case HarborEvent.GhostLiner: return "Lies 60 s at the north quay, 3 crates on deck";
                case HarborEvent.Waterspout: return "Whirls up enemies, rains fish, 3 crates";
                case HarborEvent.FireBarge: return "Put the fire out for 3 crates, or she blows up";
                case HarborEvent.ShoreLeave: return "45 s neon, enemies dance 30 s, safe opens";
                default: return "80 s blossoms: mangos heal, coconuts blow up";
            }
        }

        static string NameOf(ValeriaEvent kind)
        {
            switch (kind)
            {
                case ValeriaEvent.ChapelBell: return "Chapel bell";
                case ValeriaEvent.RunawayHay: return "Runaway hay cart";
                case ValeriaEvent.StuckTrader: return "Stuck trader";
                case ValeriaEvent.HenRun: return "Hen run";
                default: return "Pond fog";
            }
        }

        static string HintOf(ValeriaEvent kind)
        {
            switch (kind)
            {
                case ValeriaEvent.ChapelBell: return "45 s, up to 3 squads go to the square, crate in the churchyard";
                case ValeriaEvent.RunawayHay: return "Rolls down the main road, shoves, crate at the end";
                case ValeriaEvent.StuckTrader: return "Hold the wheel for 8 s, he pays with a crate";
                case ValeriaEvent.HenRun: return "8 hens cross the village, 4 carry something";
                default: return "76 s, enemies see 55 %, crate at the lantern";
            }
        }

        static string NameOf(SuburbsEvent kind)
        {
            switch (kind)
            {
                case SuburbsEvent.IceCreamTruck: return "Ice cream truck";
                case SuburbsEvent.PowerBack: return "Power back";
                case SuburbsEvent.CarAlarms: return "Car alarms";
                case SuburbsEvent.ClosingSale: return "Closing sale";
                default: return "Fire drill";
            }
        }

        static string HintOf(SuburbsEvent kind)
        {
            switch (kind)
            {
                case SuburbsEvent.IceCreamTruck: return "3 stops, a cone heals 20, crate at the end";
                case SuburbsEvent.PowerBack: return "60 s light, lotto machine pays after 10 s";
                case SuburbsEvent.CarAlarms: return "4 cars in a row, the last boot opens, shuts after 65 s";
                case SuburbsEvent.ClosingSale: return "Store room behind the supermarket opens for 60 s";
                default: return "50 s, up to 3 squads line up in the yard, crate behind the school";
            }
        }
    }
}
