using System;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Profile
{
    public enum Skill
    {
        Searching,
        Marksmanship,
        Reloading,
        Throwing
    }

    // Skills that level up by use (Tarkov style). Plain C#.
    // Searching: faster container search and reveal. Marksmanship: less spread. Reloading: faster reload.
    // Throwing: grenades fly further.
    public class PlayerSkills
    {
        public const int MaxLevel = 10;
        public const float SpeedBonusPerLevel = 0.07f;
        public const float MinTimeMultiplier = 0.4f;
        public const float SpreadBonusPerLevel = 0.05f;
        public const float ReloadBonusPerLevel = 0.05f;
        public const float ThrowBonusPerLevel = 0.04f;

        public const int SkillCount = 4;

        readonly int[] xp = new int[SkillCount];
        // Levels bought with skill points, on top of the levels earned by use.
        readonly int[] bonus = new int[SkillCount];

        public event Action Changed;
        public event Action<Skill, int> LevelUp;
        public event Action<int> SearchingLevelUp;

        // ----- Per skill -----

        public int TotalXp(Skill skill) => xp[(int)skill];
        public int Level(Skill skill) => Math.Min(MaxLevel, LevelFor(skill, xp[(int)skill], out _) + bonus[(int)skill]);
        public int Bonus(Skill skill) => bonus[(int)skill];
        public int SpentPoints => bonus[0] + bonus[1] + bonus[2] + bonus[3];
        public bool Maxed(Skill skill) => Level(skill) >= MaxLevel;
        public int XpInCurrentLevel(Skill skill)
        {
            int level = LevelFor(skill, xp[(int)skill], out int inLevel);
            return level >= MaxLevel ? 0 : inLevel;
        }
        public int XpToNext(Skill skill) => Maxed(skill) ? 0 : XpForLevel(skill, LevelFor(skill, xp[(int)skill], out _));
        public float Progress(Skill skill) => Maxed(skill) ? 1f : Mathf.Clamp01(XpInCurrentLevel(skill) / (float)XpToNext(skill));

        // Returns the levels gained.
        public int AddXp(Skill skill, int amount, bool silent = false)
        {
            if (amount <= 0 || Maxed(skill))
                return 0;

            int before = Level(skill);
            xp[(int)skill] = (int)Math.Min((long)xp[(int)skill] + amount, int.MaxValue);
            int gained = Level(skill) - before;
            if (!silent)
            {
                if (gained > 0)
                {
                    LevelUp?.Invoke(skill, Level(skill));
                    if (skill == Skill.Searching)
                        SearchingLevelUp?.Invoke(Level(skill));
                }

                Changed?.Invoke();
            }

            return gained;
        }

        // One skill point is one level. Whether a point is free is up to the caller (GameState).
        public bool AddBonusLevel(Skill skill)
        {
            if (Maxed(skill))
                return false;

            bonus[(int)skill]++;
            if (skill == Skill.Searching)
                SearchingLevelUp?.Invoke(Level(skill));
            LevelUp?.Invoke(skill, Level(skill));
            Changed?.Invoke();
            return true;
        }

        public void RestoreBonus(Skill skill, int levels) => bonus[(int)skill] = Mathf.Clamp(levels, 0, MaxLevel - 1);

        // For loading a save.
        public void Restore(Skill skill, int totalXp) => xp[(int)skill] = Mathf.Max(0, totalXp);

        // ----- Effects -----

        float Steps(Skill skill) => Level(skill) - 1;

        // Multiplier for the time a container needs to open (1 = base time).
        public float SearchTimeMultiplier => Mathf.Max(MinTimeMultiplier, 1f - SpeedBonusPerLevel * Steps(Skill.Searching));

        // Multiplier for the time each item needs to show up.
        public float RevealTimeMultiplier => SearchTimeMultiplier;

        public float SpreadMultiplier => 1f - SpreadBonusPerLevel * Steps(Skill.Marksmanship);
        public float ReloadTimeMultiplier => 1f - ReloadBonusPerLevel * Steps(Skill.Reloading);
        public float ThrowRangeMultiplier => 1f + ThrowBonusPerLevel * Steps(Skill.Throwing);

        // ----- Searching (kept short, it is used a lot) -----

        public int SearchingTotalXp => TotalXp(Skill.Searching);
        public int SearchingLevel => Level(Skill.Searching);
        public bool SearchingMaxed => Maxed(Skill.Searching);
        public int SearchingXpInLevel => XpInCurrentLevel(Skill.Searching);
        public int SearchingXpToNext => XpToNext(Skill.Searching);
        public float SearchingProgress => Progress(Skill.Searching);
        public int AddSearchingXp(int amount, bool silent = false) => AddXp(Skill.Searching, amount, silent);
        public void RestoreSearching(int totalXp) => Restore(Skill.Searching, totalXp);

        // The curve below. A save stores the total XP and the curve it was earned on (SaveData.skillCurve): files from the old
        // one keep their level and the progress inside it (FromOldCurve). Raise it with every change and keep the old curve.
        public const int Curve = 1;

        // How much of the curve a skill needs: a raid brings a lot of finds, fewer hits and only some reloads and throws.
        static readonly float[] share = { 1f, 0.5f, 0.3f, 0.3f };

        // XP that level -> level + 1 needs. The first ranks come within a few raids, the last ones after hundreds
        // (raids per rank: tools/economy/sim/skills.js).
        public static int XpForLevel(Skill skill, int level)
        {
            int step = Mathf.Max(1, level) - 1;
            return Mathf.RoundToInt((600 + 500 * step + 350 * step * step) * share[(int)skill]);
        }

        // The curve up to version 0.6.2, the same for all four.
        static int OldXpForLevel(int level)
        {
            int step = Mathf.Max(1, level) - 1;
            return 300 + 200 * step + 60 * step * step;
        }

        // Total XP on today's curve for the same level and the same share of the next one.
        public static int FromOldCurve(Skill skill, int totalXp)
        {
            int level = 1, total = 0;
            long left = Mathf.Max(0, totalXp);
            while (level < MaxLevel && left >= OldXpForLevel(level))
            {
                left -= OldXpForLevel(level);
                total += XpForLevel(skill, level);
                level++;
            }

            // rounded down: nobody is lifted into the next level either
            return level >= MaxLevel ? total : total + (int)(XpForLevel(skill, level) * (left / (double)OldXpForLevel(level)));
        }

        static int LevelFor(Skill skill, int totalXp, out int inLevel)
        {
            int level = 1;
            inLevel = Mathf.Max(0, totalXp);
            while (level < MaxLevel && inLevel >= XpForLevel(skill, level))
            {
                inLevel -= XpForLevel(skill, level);
                level++;
            }

            return level;
        }

        // XP by use. A shot counts once, however many pellets hit; a reload counts when at least half the magazine was empty.
        public const int XpForHit = 1;
        public const int XpForKill = 5;
        public const int XpForReload = 1;
        public const int XpForThrow = 3;
        public const int XpForGrenadeHit = 4;
        public const int XpForGrenadeKill = 8;

        // Searching XP for finding an item of this rarity.
        public static int XpForFind(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Common: return 3;
                case Rarity.Uncommon: return 5;
                case Rarity.Rare: return 9;
                case Rarity.Epic: return 16;
                case Rarity.Legendary: return 30;
                default: return 50;
            }
        }

        // For finishing the search of a container.
        public const int XpForOpening = 5;
    }
}
