using System;
using UnityEngine;

namespace Dustline.Profile
{
    // Name, level and experience of the player. Plain C#.
    // Levelling is a long grind but not a wall (docs/analyse-progression.md, F1): 350 XP for level 2,
    // then 528, 742, ... (350 + 160·s + 18·s², s = level - 1). Level 10 needs 12.6k XP in total, level 20 72k,
    // level 50 about 890k. Raids give roughly 30 to 120 XP, quests and contracts the rest.
    // Levels open trader ranks (TraderRank.minLevel). Every level gives 1 skill point (GDD); the skill tree is not built yet.
    // The save stores only the total XP, so a curve change recomputes the level on load and never loses XP.
    public class PlayerProfile
    {
        public const int MaxLevel = 50;
        public const int MaxNameLength = 16;
        public const string DefaultName = "Survivor";

        string playerName = DefaultName;
        int level = 1;
        int xp;

        public PlayerProfile() { }

        public PlayerProfile(string name, int totalXp)
        {
            playerName = CleanName(name);
            AddXp(totalXp, silent: true);
        }

        public string Name => playerName;
        public int Level => level;

        // XP collected inside the current level.
        public int Xp => xp;

        public bool IsMaxLevel => level >= MaxLevel;
        public int XpToNext => IsMaxLevel ? 0 : XpForLevel(level);
        public float Progress => IsMaxLevel ? 1f : Mathf.Clamp01(xp / (float)XpToNext);
        public int SkillPoints => level - 1;

        public event Action Changed;
        public event Action<int> LevelUp;

        public static int XpForLevel(int level)
        {
            int step = Mathf.Max(1, level) - 1;
            return 350 + 160 * step + 18 * step * step;
        }

        // All XP ever earned, used for the save file.
        public int TotalXp
        {
            get
            {
                long total = xp;
                for (int l = 1; l < level; l++)
                    total += XpForLevel(l);
                return (int)Math.Min(total, int.MaxValue);
            }
        }

        // Trims, removes control characters, limits the length. Empty becomes the default name.
        public static string CleanName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return DefaultName;

            var chars = new System.Text.StringBuilder();
            foreach (char c in raw.Trim())
            {
                if (!char.IsControl(c))
                    chars.Append(c);
            }

            string cleaned = chars.ToString().Trim();
            if (cleaned.Length == 0)
                return DefaultName;

            return cleaned.Length > MaxNameLength ? cleaned.Substring(0, MaxNameLength).TrimEnd() : cleaned;
        }

        public void Rename(string newName)
        {
            string cleaned = CleanName(newName);
            if (cleaned == playerName)
                return;

            playerName = cleaned;
            Changed?.Invoke();
        }

        // Adds XP and returns how many levels were gained. Negative amounts are ignored.
        public int AddXp(int amount, bool silent = false)
        {
            if (amount <= 0 || IsMaxLevel)
                return 0;

            long pool = (long)xp + amount;
            int gained = 0;
            while (!IsMaxLevel && pool >= XpForLevel(level))
            {
                pool -= XpForLevel(level);
                level++;
                gained++;
                if (!silent)
                    LevelUp?.Invoke(level);
            }

            xp = IsMaxLevel ? 0 : (int)pool;
            if (!silent)
                Changed?.Invoke();
            return gained;
        }
    }
}
