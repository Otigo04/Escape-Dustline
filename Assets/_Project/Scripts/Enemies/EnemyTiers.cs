using UnityEngine;

namespace Dustline.Enemies
{
    public enum EnemyTier
    {
        Standard,
        // tougher, aims better, orange marks, one extra item of tier 2
        Veteran,
        // a named mini boss: much tougher, gold marks and a banner, one or two items of tier 3
        Champion
    }

    // The tiers on top of every enemy type, and the hook for map builders and spawners: how likely veterans and champions
    // are at a given difficulty (0 = entrance of an easy map, 1 = the boss quarter or late in a long raid).
    // Used by RangedEnemy.SetTier, SuburbsEnemyTiers and EnemyRoster.Pick. Layout agnostic: any map can call it.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class EnemyTiers
    {
        public readonly struct Stats
        {
            public readonly float Health;       // factor on max health
            public readonly float Damage;       // factor on bullet damage
            public readonly float LeadBonus;    // added to the aim lead (capped at 1)
            public readonly float Noise;        // factor on the aim error
            public readonly float Spread;       // factor on the spread of the gun
            public readonly float DamageTaken;  // own armor: 0.85 = takes 85 %
            public readonly float Scale;        // body size
            public readonly Color Color;        // marks, ring and health bar
            public readonly int BonusMin, BonusMax;

            public Stats(float health, float damage, float leadBonus, float noise, float spread, float damageTaken, float scale,
                Color color, int bonusMin, int bonusMax)
            {
                Health = health;
                Damage = damage;
                LeadBonus = leadBonus;
                Noise = noise;
                Spread = spread;
                DamageTaken = damageTaken;
                Scale = scale;
                Color = color;
                BonusMin = bonusMin;
                BonusMax = bonusMax;
            }
        }

        public static readonly Color VeteranColor = new Color(1f, 0.55f, 0.1f);
        public static readonly Color ChampionColor = new Color(1f, 0.82f, 0.15f);

        static readonly Stats standard = new Stats(1f, 1f, 0f, 1f, 1f, 1f, 1f, new Color(0.85f, 0.2f, 0.2f), 0, 0);
        static readonly Stats veteran = new Stats(1.45f, 1.2f, 0.15f, 0.7f, 0.8f, 0.85f, 1.1f, VeteranColor, 1, 1);
        static readonly Stats champion = new Stats(2.4f, 1.35f, 0.25f, 0.5f, 0.65f, 0.75f, 1.22f, ChampionColor, 1, 2);

        public static Stats For(EnemyTier tier) => tier == EnemyTier.Champion ? champion : tier == EnemyTier.Veteran ? veteran : standard;

        // Chance of a veteran / champion at this difficulty (0..1, more is clamped).
        public static float VeteranChance(float difficulty) => Mathf.Lerp(0.05f, 0.45f, Mathf.Clamp01(difficulty));
        public static float ChampionChance(float difficulty) => Mathf.Lerp(0f, 0.12f, Mathf.Clamp01(difficulty));

        public static EnemyTier Roll(float difficulty, System.Random random)
        {
            double roll = random.NextDouble();
            if (roll < ChampionChance(difficulty))
                return EnemyTier.Champion;
            if (roll < ChampionChance(difficulty) + VeteranChance(difficulty))
                return EnemyTier.Veteran;
            return EnemyTier.Standard;
        }

        // Raid time escalation: what a running raid adds to the difficulty of the map (reinforcements, late spawns).
        // 0 for the first 4 minutes, then +0.06 per minute, at most +0.5.
        public static float Escalation(float raidMinutes) => Mathf.Clamp((raidMinutes - 4f) * 0.06f, 0f, 0.5f);

        // "Veteran Raider", "Champion Tank": for kill messages and the cheat menu.
        public static string Title(EnemyTier tier, string typeName) => tier == EnemyTier.Standard ? typeName : $"{tier} {typeName}";

        // A champion's name, the same for the same seed.
        static readonly string[] championNames = { "Rustjaw", "Mother Kettle", "Two-Bolts", "Grey Hannes", "The Plumber", "Big Lotte", "Scrapknee", "Old Viktor" };
        public static string ChampionName(int seed) => championNames[(seed & 0x7fffffff) % championNames.Length];
    }
}
