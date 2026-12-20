using System;
using Dustline.Economy;

namespace Dustline.Profile
{
    // Renown ("Ansehen", docs/analyse-progression.md F8 / T8): the endless coin sink for the time after the content.
    // The player donates spare coins to the camp. Every level costs 12 % more than the one before (1500 x 1.12^n),
    // and gives only a little: +0.3 % sell price (up to level 50), a frame on the profile card, and every 10 levels
    // a camp decoration. No power, so it cannot run away; coins given are gone for good.
    public class Renown
    {
        public const int CostBase = 1500;
        public const double Growth = 1.12;
        // the sell bonus in tenths of a percent per level, and the level where it stops growing (+15 %)
        public const int SellBonusPermillePerLevel = 3;
        public const int SellBonusLevelCap = 50;
        public const int DecorationEvery = 10;

        // Decorations given at level 10, 20, 30 ... (repeats after the last).
        static readonly string[] DecorationRewards = { "banner", "campfire", "tent", "lamp", "bench", "tree" };

        public int Level { get; private set; }
        // coins already given towards the next level
        public long Progress { get; private set; }
        public long TotalDonated { get; private set; }

        public event Action Changed;
        // the level just reached
        public event Action<int> LevelUp;

        // Coins from a level to the next one: level 0 -> 1 costs 1500, 1 -> 2 costs 1680 ...
        public static long CostFor(int level) => (long)Math.Round(CostBase * Math.Pow(Growth, Math.Max(0, level)));

        public long ToNext => Math.Max(0, CostFor(Level) - Progress);

        public float Fraction => Math.Min(1f, Progress / (float)CostFor(Level));

        public static int SellBonusPermille(int level) => Math.Min(Math.Max(0, level), SellBonusLevelCap) * SellBonusPermillePerLevel;
        public int SellBonus => SellBonusPermille(Level);

        // Coins a sale pays with the bonus. Never less than the base price.
        public long ApplySellBonus(long coins) => coins <= 0 ? coins : coins + coins * SellBonus / 1000;

        // The decoration id earned at this level, or null.
        public static string DecorationFor(int level) =>
            level > 0 && level % DecorationEvery == 0 ? DecorationRewards[(level / DecorationEvery - 1) % DecorationRewards.Length] : null;

        // The frame on the profile card. Higher tiers come rarer.
        public static string FrameName(int level)
        {
            if (level >= 50) return "Legend";
            if (level >= 35) return "Gold";
            if (level >= 20) return "Silver";
            if (level >= 10) return "Bronze";
            if (level >= 1) return "Rope";
            return null;
        }

        public static int NextFrameLevel(int level)
        {
            foreach (int step in new[] { 1, 10, 20, 35, 50 })
                if (level < step)
                    return step;
            return 0;
        }

        // Takes up to coins from the wallet (never more than the wallet holds). Returns the levels gained.
        public int Donate(Wallet wallet, int coins)
        {
            if (wallet == null)
                return 0;
            coins = Math.Min(coins, wallet.Coins);
            if (coins <= 0 || !wallet.TrySpend(Currency.Coins, coins))
                return 0;

            Progress += coins;
            TotalDonated += coins;
            int gained = 0;
            while (Progress >= CostFor(Level))
            {
                Progress -= CostFor(Level);
                Level++;
                gained++;
            }

            Changed?.Invoke();
            for (int i = gained - 1; i >= 0; i--)
                LevelUp?.Invoke(Level - i);
            return gained;
        }

        public void Restore(int level, long progress, long totalDonated)
        {
            Level = Math.Max(0, level);
            Progress = Math.Max(0, Math.Min(progress, CostFor(Level) - 1));
            TotalDonated = Math.Max(0, totalDonated);
        }
    }
}
