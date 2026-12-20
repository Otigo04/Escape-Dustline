using Dustline.Economy;

namespace Dustline.Profile
{
    // Daily login reward. A 7 day cycle: more coins every day, crystals on day 7.
    // A missed day pauses the streak instead of resetting it (docs/analyse-progression.md, F6), so players who
    // do not log in every day still reach day 7.
    // The day is a whole number (days since 1970 in UTC) so tests can pass any date.
    public class DailyBonus
    {
        public const int CycleLength = 7;

        public int LastClaimDay { get; private set; } = -1;
        public int Streak { get; private set; }

        public void Restore(int lastClaimDay, int streak)
        {
            LastClaimDay = lastClaimDay;
            Streak = System.Math.Max(0, System.Math.Min(streak, CycleLength));
        }

        public bool CanClaim(int today) => today > LastClaimDay;

        // The streak day (1..7) the next claim would count as. Gaps between claims do not matter.
        public int NextDay(int today)
        {
            int next = LastClaimDay >= 0 ? Streak + 1 : 1;
            return next > CycleLength ? 1 : next;
        }

        public static int CoinsFor(int day) => 50 + 25 * (day - 1);
        public static int CrystalsFor(int day) => day == CycleLength ? 10 : 0;

        // Pays today's reward. Returns the streak day that was paid, or 0 if it was already claimed today.
        public int Claim(int today, Wallet wallet)
        {
            if (!CanClaim(today))
                return 0;

            int day = NextDay(today);
            wallet.Add(Currency.Coins, CoinsFor(day));
            wallet.Add(Currency.Crystals, CrystalsFor(day));
            Streak = day;
            LastClaimDay = today;
            return day;
        }

        public static int DayNumber(System.DateTime utcNow) => (int)(utcNow.Date - new System.DateTime(1970, 1, 1)).TotalDays;
    }
}
