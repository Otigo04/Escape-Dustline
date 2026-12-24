using System;
using UnityEngine;

namespace Dustline.Profile
{
    // Name, level and experience of the player. Plain C#.
    // Levelling is a long grind but not a wall (docs/analyse-progression.md): 500 XP for level 2, then 922, 1388, ...
    // (500 + 400·s + 22·s², s = level - 1). Level 8 needs 13.9k XP in total and is about 20 good raids away, level 22 158k,
    // level 50 about 1.3 million. Feedback 0.6.1: the old curve was at level 20 after 20 raids.
    // Levels open trader ranks (TraderRank.minLevel). Every level gives 1 skill point (GDD) for the skill tree (SkillTree).
    // The save stores the total XP and the curve it was earned on (SaveData.xpCurve): a file from an older curve keeps its
    // level and the progress inside it (FromOldCurve), so nobody loses a level, a building, a map or a skill point.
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
            return 500 + 400 * step + 22 * step * step;
        }

        // The curve XpForLevel follows. Raise it with every change of the curve and keep the old one below.
        public const int Curve = 1;

        // The curve up to version 0.6.2 (SaveData.xpCurve 0).
        public static int OldXpForLevel(int level)
        {
            int step = Mathf.Max(1, level) - 1;
            return 350 + 160 * step + 18 * step * step;
        }

        // Total XP on today's curve for the same level and the same share of the next one.
        public static int FromOldCurve(int totalXp)
        {
            int at = 1;
            long left = Mathf.Max(0, totalXp), total = 0;
            while (at < MaxLevel && left >= OldXpForLevel(at))
            {
                left -= OldXpForLevel(at);
                total += XpForLevel(at);
                at++;
            }
            if (at < MaxLevel)
                total += (long)((double)left / OldXpForLevel(at) * XpForLevel(at));
            return (int)Math.Min(total, int.MaxValue);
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

        // Whether something is left of it that can be a name.
        public static bool IsName(string raw) => Strip(raw).Length > 0;

        // The name as it is kept and shown: see Strip. Empty becomes the default name.
        public static string CleanName(string raw)
        {
            string name = Strip(raw);
            return name.Length > 0 ? name : DefaultName;
        }

        // Takes out rich text tags (and every < and >, so a name never changes how a text looks), control and invisible
        // characters and double spaces, and limits the length.
        static string Strip(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;

            string text = System.Text.RegularExpressions.Regex.Replace(raw, "<[^<>]*>", "");
            var name = new System.Text.StringBuilder();
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (char.IsWhiteSpace(c))
                {
                    if (name.Length > 0 && name[name.Length - 1] != ' ')
                        name.Append(' ');
                    continue;
                }

                // an emoji is two characters: both or none
                bool pair = i + 1 < text.Length && char.IsSurrogatePair(c, text[i + 1]);
                if (name.Length + (pair ? 2 : 1) > MaxNameLength)
                    break;
                if (pair)
                    name.Append(c).Append(text[++i]);
                else if (c != '<' && c != '>' && !char.IsControl(c) && !char.IsSurrogate(c)
                         && char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.Format)
                    name.Append(c);
            }

            return name.ToString().Trim();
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
