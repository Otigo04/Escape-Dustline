using System;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Profile
{
    // Skills that level up by use. Plain C#. For now: Searching (faster container search and faster reveal of what is inside).
    // The bonus is a multiplier on the times: 7 % faster per level, never below 40 % of the base time.
    public class PlayerSkills
    {
        public const int MaxLevel = 10;
        public const float SpeedBonusPerLevel = 0.07f;
        public const float MinTimeMultiplier = 0.4f;

        int searchingXp;

        public PlayerSkills() { }

        public int SearchingTotalXp => searchingXp;
        public int SearchingLevel => LevelFor(searchingXp);
        public bool SearchingMaxed => SearchingLevel >= MaxLevel;

        // XP collected inside the current level, and what the level needs.
        public int SearchingXpInLevel => XpInLevel(searchingXp);
        public int SearchingXpToNext => SearchingMaxed ? 0 : XpForLevel(SearchingLevel);
        public float SearchingProgress => SearchingMaxed ? 1f : Mathf.Clamp01(SearchingXpInLevel / (float)SearchingXpToNext);

        // Multiplier for the time a container needs to open (1 = base time).
        public float SearchTimeMultiplier => Mathf.Max(MinTimeMultiplier, 1f - SpeedBonusPerLevel * (SearchingLevel - 1));

        // Multiplier for the time each item needs to show up.
        public float RevealTimeMultiplier => SearchTimeMultiplier;

        public event Action Changed;
        public event Action<int> SearchingLevelUp;

        // XP that level -> level + 1 needs.
        public static int XpForLevel(int level) => 60 + 40 * (Mathf.Max(1, level) - 1);

        public static int LevelFor(int totalXp)
        {
            int level = 1;
            long left = Mathf.Max(0, totalXp);
            while (level < MaxLevel && left >= XpForLevel(level))
            {
                left -= XpForLevel(level);
                level++;
            }

            return level;
        }

        static int XpInLevel(int totalXp)
        {
            int level = 1;
            long left = Mathf.Max(0, totalXp);
            while (level < MaxLevel && left >= XpForLevel(level))
            {
                left -= XpForLevel(level);
                level++;
            }

            return level >= MaxLevel ? 0 : (int)left;
        }

        // Searching XP for finding an item of this rarity.
        public static int XpForFind(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Common: return 10;
                case Rarity.Uncommon: return 18;
                case Rarity.Rare: return 35;
                case Rarity.Epic: return 70;
                case Rarity.Legendary: return 140;
                default: return 250;
            }
        }

        // For finishing the search of a container.
        public const int XpForOpening = 12;

        // Returns the levels gained.
        public int AddSearchingXp(int amount, bool silent = false)
        {
            if (amount <= 0 || SearchingMaxed)
                return 0;

            int before = SearchingLevel;
            searchingXp = (int)Math.Min((long)searchingXp + amount, int.MaxValue);
            int gained = SearchingLevel - before;
            if (!silent)
            {
                if (gained > 0)
                    SearchingLevelUp?.Invoke(SearchingLevel);
                Changed?.Invoke();
            }

            return gained;
        }

        // For loading a save.
        public void RestoreSearching(int totalXp) => searchingXp = Mathf.Max(0, totalXp);
    }
}
