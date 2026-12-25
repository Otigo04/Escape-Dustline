using System;
using System.Collections.Generic;

namespace Dustline.Raid
{
    // The picture of a map event on its banner (Resources/Icons). Eight pictures for all events: what kind of thing is it?
    public static class EventIcons
    {
        const string Loot = "event_loot", Danger = "event_danger", Weather = "event_weather", Alarm = "event_alarm";
        const string Vehicle = "event_vehicle", People = "event_people", Animals = "event_animals", Mystery = "event_mystery";

        static readonly Dictionary<Enum, string> icons = new Dictionary<Enum, string>
        {
            { ValeriaEvent.ChapelBell, Alarm },
            { ValeriaEvent.RunawayHay, Vehicle },
            { ValeriaEvent.StuckTrader, People },
            { ValeriaEvent.HenRun, Animals },
            { ValeriaEvent.PondFog, Mystery },

            { SuburbsEvent.IceCreamTruck, Vehicle },
            { SuburbsEvent.PowerBack, Loot },
            { SuburbsEvent.CarAlarms, Alarm },
            { SuburbsEvent.ClosingSale, Loot },
            { SuburbsEvent.FireDrill, Alarm },

            { HarvestEvent.DustStorm, Weather },
            { HarvestEvent.CombineRun, Vehicle },
            { HarvestEvent.FieldFire, Danger },
            { HarvestEvent.SupplyDrop, Loot },
            { HarvestEvent.NightShift, Mystery },

            { IndustrialEvent.NightFreight, Vehicle },
            { IndustrialEvent.ShiftSiren, Alarm },
            { IndustrialEvent.Blackout, Mystery },
            { IndustrialEvent.ToxicLeak, Danger },
            { IndustrialEvent.MagnetDrop, Loot },
            { IndustrialEvent.Tapping, Danger },

            { DepotEvent.ArmoredTrain, Vehicle },
            { DepotEvent.UnscheduledArrival, Vehicle },
            { DepotEvent.Derailment, Danger },
            { DepotEvent.SignalFailure, Alarm },
            { DepotEvent.MailRun, Loot },

            { QuarryEvent.FireInTheHole, Danger },
            { QuarryEvent.LakeDrains, Mystery },
            { QuarryEvent.RunawayTruck, Vehicle },
            { QuarryEvent.LunchBreak, People },
            { QuarryEvent.FalconHour, Animals },

            { HarborEvent.SheIsBack, Animals },
            { HarborEvent.GhostLiner, Mystery },
            { HarborEvent.Waterspout, Weather },
            { HarborEvent.FireBarge, Danger },
            { HarborEvent.ShoreLeave, People },
            { HarborEvent.Bloom, Mystery },

            { OldTownEvent.LightsOn, Mystery },
            { OldTownEvent.LastTram, Vehicle },
            { OldTownEvent.OperaNight, People },
            { OldTownEvent.RunawayFloat, Vehicle },
            { OldTownEvent.FallingHand, Danger },

            { ForestEvent.WhiteStag, Animals },
            { ForestEvent.Whiteout, Weather },
            { ForestEvent.WolfMoon, Animals },
            { ForestEvent.LightsComeOn, Mystery },
            { ForestEvent.OpenSeason, People },

            { CheckpointEvent.Breakthrough, Vehicle },
            { CheckpointEvent.PatchworkBalloon, Loot },
            { CheckpointEvent.BorderOpen, Alarm },
            { CheckpointEvent.LostLuggage, Loot },
            { CheckpointEvent.Fireworks, Danger },
            { CheckpointEvent.Thunderstorm, Weather },

            { MineEvent.CaveIn, Danger },
            { MineEvent.GhostTrain, Vehicle },
            { MineEvent.CrystalSong, Loot },
            { MineEvent.LampsOut, Mystery },
        };

        public static bool Has(Enum kind) => icons.ContainsKey(kind);
        public static string Of(Enum kind) => icons.TryGetValue(kind, out string icon) ? icon : Mystery;
    }
}
