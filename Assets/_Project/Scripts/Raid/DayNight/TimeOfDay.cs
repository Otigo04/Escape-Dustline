namespace Dustline.Raid
{
    // The clock of a raid, in game hours (0 to 24). One real minute is 30 game minutes, so a day lasts 48 real minutes.
    // Plain C#, no scene needed, so it can be tested.
    public sealed class TimeOfDay
    {
        public const float GameMinutesPerRealMinute = 30f;
        public const float HoursPerRealSecond = GameMinutesPerRealMinute / 3600f;

        // Night is 22:00 to 05:00 (the night keyframes sit at 22:00 and 04:00, dawn at 05:00).
        public const float NightStartHour = 22f;
        public const float NightEndHour = 5f;

        public float Hour { get; private set; }

        public TimeOfDay(float startHour) => Hour = Wrap(startHour);

        public bool IsNight => Hour >= NightStartHour || Hour < NightEndHour;

        public void Advance(float realSeconds)
        {
            if (realSeconds <= 0f)
                return;

            Hour = Wrap(Hour + realSeconds * HoursPerRealSecond);
        }

        public void Set(float hour) => Hour = Wrap(hour);

        // Into [0, 24).
        public static float Wrap(float hour)
        {
            hour %= 24f;
            if (hour < 0f)
                hour += 24f;
            if (hour >= 24f)
                hour -= 24f;
            return hour;
        }
    }
}
