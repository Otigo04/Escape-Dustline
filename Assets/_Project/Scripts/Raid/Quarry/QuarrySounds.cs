namespace Dustline.Raid
{
    // Every sound the mechanics of the quarry ask for (Icon Dump/Anforderungen/SOUND-LISTE.md). Silent until it is recorded.
    public static class QuarrySounds
    {
        public const string Horn = "blast_horn", Siren = "quarry_siren", Bang = "quarry_blast", Rubble = "rubble_fall", Plunger = "blast_plunger";
        public const string BucketRun = "ropeway_run", BucketDock = "ropeway_dock", Lever = "crusher_lever", CrusherStart = "crusher_start", CrusherRun = "crusher_run", CrusherBite = "crusher_bite";
        public const string RockCrack = "rock_crack", RockRoll = "rock_roll", Kestrel = "kestrel_call", KestrelRise = "kestrel_rise";
        public const string LakeDrain = "lake_drain", LakeFill = "lake_fill", TruckHorn = "truck_horn", TruckEngine = "truck_engine", TruckCrash = "truck_crash", Whistle = "shift_whistle";

        public static readonly string[] All =
        {
            Horn, Siren, Bang, Rubble, Plunger, BucketRun, BucketDock, Lever, CrusherStart, CrusherRun, CrusherBite, RockCrack, RockRoll, Kestrel, KestrelRise,
            LakeDrain, LakeFill, TruckHorn, TruckEngine, TruckCrash, Whistle
        };
    }
}
