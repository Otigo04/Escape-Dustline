namespace Dustline.Raid
{
    public enum RaidTime
    {
        Day,
        Night
    }

    // What the player picked on the raid screen: start the next raid by day or by night. Lives for the session only,
    // not in the save. The Deploy button sets it, DayNightCycle reads it when the raid scene has loaded.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class RaidTimeChoice
    {
        public const float DayStartHour = 13f;
        public const float NightStartHour = 22f;

        public static RaidTime Current { get; set; } = RaidTime.Day;

        public static float StartHour => StartHourOf(Current);

        // anything that is not Night counts as Day
        public static float StartHourOf(RaidTime time) => time == RaidTime.Night ? NightStartHour : DayStartHour;

        public static void Reset() => Current = RaidTime.Day;
    }
}
