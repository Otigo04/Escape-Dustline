using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    // A raid started at night (raid screen) is the hard way in and pays for it: the number of enemies comes from the upper
    // half of the map's range (EnemyRange), squads roll more veterans and champions and every enemy has more health.
    // In return containers and bodies hold a quarter more items and the raid gives a quarter more XP.
    // Not in the tutorial raid (always day) and not in the cheat arena.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class NightRaid
    {
        public const float LootBonus = 0.25f;
        public const float XpBonus = 0.25f;
        public const float EnemyHealth = 1.2f;
        // added to the difficulty of a squad's spot when its tiers are rolled (SquadTiers)
        public const float TierBonus = 0.15f;
        public const float ReinforceAt = 0.45f;
        public const float WaveEveryScale = 0.75f;
        public const int ExtraWaveSize = 1;
        public const int ExtraMaxAlive = 3;

        public static bool Active => RaidTimeChoice.Current == RaidTime.Night && !Cheats.ArenaSession.Active;

        public static int Xp(int xp, bool night) => night ? Mathf.RoundToInt(xp * (1f + XpBonus)) : xp;

        // Extra items for a container that holds min to max items: a quarter of the average, the rest by chance.
        // Draws no random number by day, so day seeds stay the same.
        public static int ExtraItems(int minItems, int maxItems, bool night, System.Random random)
        {
            if (!night)
                return 0;
            float bonus = (minItems + maxItems) * 0.5f * LootBonus;
            int whole = Mathf.FloorToInt(bonus);
            return whole + (random.NextDouble() < bonus - whole ? 1 : 0);
        }

        // The map's clock settings for a night raid (a copy, the map's own stay as they are).
        public static RaidClockSettings Clock(RaidClockSettings day)
        {
            RaidClockSettings night = day.Copy();
            night.ReinforceAt = Mathf.Min(day.ReinforceAt, ReinforceAt);
            night.WaveEvery = day.WaveEvery * WaveEveryScale;
            night.WaveSize = day.WaveSize + ExtraWaveSize;
            night.OvertimeWaveSize = day.OvertimeWaveSize + ExtraWaveSize;
            night.MaxAlive = day.MaxAlive + ExtraMaxAlive;
            return night;
        }

        // After SubsystemRegistration: there RangedEnemy puts its hooks back, in an order nobody promises.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hook()
        {
            RangedEnemy.HealthScale = enemy => (Active ? EnemyHealth : 1f) * Contract.EnemyHealth * WantedBoss.HealthOf(enemy);
        }
    }
}
