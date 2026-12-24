using System;

namespace Dustline.Pass
{
    // The only time source of live content (docs/liveops-konzept.md 3.6, season pass spec section 10).
    // Now never goes back: it is the latest time ever seen, so turning the device clock back does not open a day twice.
    // The server can correct it (Correct). From then on the device clock no longer counts, and this is the only way back for
    // somebody whose clock once stood in the future.
    // Days start at 04:00 local time, weeks on Monday 04:00. Plain C#: tests pass their own clock and time zone.
    public class LiveClock
    {
        public const int DayStartHour = 4;
        static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);

        readonly Func<DateTime> deviceUtc;
        readonly Func<DateTime, TimeSpan> utcOffset;

        readonly Func<double> uptime;
        long trustedUtc;
        double trustedAt;

        // True once the server has told the time.
        public bool Trusted { get; private set; }

        // The high-water mark in unix seconds (saved with the game).
        public long LastSeenUtc { get; private set; }

        public LiveClock(Func<DateTime> deviceUtc = null, Func<DateTime, TimeSpan> utcOffset = null, Func<double> uptime = null)
        {
            this.uptime = uptime ?? (() => System.Diagnostics.Stopwatch.GetTimestamp() / (double)System.Diagnostics.Stopwatch.Frequency);
            this.deviceUtc = deviceUtc ?? (() => DateTime.UtcNow);
            this.utcOffset = utcOffset ?? (utc => TimeZoneInfo.Local.GetUtcOffset(utc));
        }

        // The mark of a save file. It cannot overrule the server.
        public void Restore(long lastSeenUtc)
        {
            if (!Trusted)
                LastSeenUtc = Math.Max(LastSeenUtc, lastSeenUtc);
        }

        // The time of the server in unix seconds. It may lie before the mark: then the device clock was wrong, not the server.
        // Has to be called again when the app comes back to the front, the uptime may stand still while the phone sleeps.
        public void Correct(long serverUtc)
        {
            if (serverUtc <= 0)
                return;
            trustedUtc = serverUtc;
            trustedAt = uptime();
            LastSeenUtc = serverUtc;
            Trusted = true;
        }

        // The server's time plus what has passed since, or without a server max(device clock, latest time seen). Moves the mark forward.
        public DateTime NowUtc
        {
            get
            {
                long device = Trusted ? trustedUtc + (long)Math.Max(0, uptime() - trustedAt) : ToUnix(deviceUtc());
                if (device > LastSeenUtc)
                    LastSeenUtc = device;
                return FromUnix(LastSeenUtc);
            }
        }

        // Wall time on the player's device, used for windows written as local time ("tz": "local").
        public DateTime NowLocal
        {
            get
            {
                DateTime utc = NowUtc;
                return DateTime.SpecifyKind(utc + utcOffset(utc), DateTimeKind.Unspecified);
            }
        }

        public int DayKey => DayKeyOf(NowLocal);
        public int WeekKey => WeekKeyOf(DayKey);

        // Days since 1970 counted from 04:00 local.
        public static int DayKeyOf(DateTime local)
        {
            // whole seconds, no floating point: 04:00:00 sharp must already be the new day
            long seconds = (long)Math.Floor((local - Epoch).TotalSeconds) - DayStartHour * 3600L;
            return (int)Math.Floor(seconds / 86400.0);
        }

        // Weeks since 1970 counted from Monday (day 0 was a Thursday, so Monday is 3 days later).
        public static int WeekKeyOf(int dayKey) => (int)Math.Floor((dayKey + 3) / 7.0);

        // The local moment the given day key starts (04:00).
        public static DateTime DayStart(int dayKey) => Epoch.AddDays(dayKey).AddHours(DayStartHour);

        public static long ToUnix(DateTime utc) => (long)(DateTime.SpecifyKind(utc, DateTimeKind.Unspecified) - Epoch).TotalSeconds;
        public static DateTime FromUnix(long seconds) => DateTime.SpecifyKind(Epoch.AddSeconds(seconds), DateTimeKind.Utc);
    }
}
