using UnityEngine;

namespace Dustline.Enemies
{
    // All enemy types by prefab name (Assets/_Project/Prefabs/Enemies, also in Resources/Enemies/EnemyContent.asset) and a
    // spawn table for maps, squads and reinforcements that do not want to hand-pick: Pick(difficulty) gives a type and a
    // tier. Difficulty 0 = entrance of an easy map, 1 = boss quarter; add EnemyTiers.Escalation(minutes) for a long raid.
    // Bosses (Warlord, Captain) are never picked: one per map, placed by the map.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class EnemyRoster
    {
        public const string Scavenger = "Enemy_Ranged";
        public const string Raider = "Enemy_Raider";
        public const string Rifleman = "Enemy_Rifleman";
        public const string Shotgunner = "Enemy_Shotgunner";
        public const string Tank = "Enemy_Tank";
        public const string Bomber = "Enemy_Bomber";
        public const string Stormer = "Enemy_Stormer";
        public const string Marksman = "Enemy_Marksman";
        public const string Warlord = "Enemy_Warlord";
        public const string Captain = "Enemy_Captain";

        public const string PrefabFolder = "Assets/_Project/Prefabs/Enemies";

        public static readonly string[] Regular = { Scavenger, Raider, Rifleman, Shotgunner, Tank, Bomber, Stormer, Marksman };
        public static readonly string[] Bosses = { Warlord, Captain };

        // How often a type comes at a difficulty; 0 = not yet. Scavengers thin out, tanks only from the middle on.
        public static float Weight(string prefab, float difficulty)
        {
            float d = Mathf.Clamp01(difficulty);
            switch (prefab)
            {
                case Scavenger: return Mathf.Lerp(5f, 1f, d);
                case Raider: return 4f;
                case Rifleman: return 2f;
                case Shotgunner: return 2f;
                case Bomber: return d >= 0.15f ? 1.5f : 0f;
                case Stormer: return d >= 0.2f ? Mathf.Lerp(1f, 3f, d) : 0f;
                case Marksman: return d >= 0.3f ? Mathf.Lerp(1f, 2f, d) : 0f;
                case Tank: return d >= 0.5f ? Mathf.Lerp(0.5f, 1.5f, d) : 0f;
                default: return 0f;
            }
        }

        // One enemy for a spawn: its prefab name and tier.
        public static (string prefab, EnemyTier tier) Pick(float difficulty, System.Random random)
        {
            float total = 0f;
            foreach (string prefab in Regular)
                total += Weight(prefab, difficulty);

            double roll = random.NextDouble() * total;
            string chosen = Scavenger;
            foreach (string prefab in Regular)
            {
                roll -= Weight(prefab, difficulty);
                if (roll < 0)
                {
                    chosen = prefab;
                    break;
                }
            }

            return (chosen, EnemyTiers.Roll(difficulty, random));
        }

        // Spawns a picked enemy at a point (reinforcements) and registers it with the raid. Null if the prefab is unknown.
        // The caller adds it to a squad (SquadBrain.Setup, or JoinSquad with its own EnemyMind) or lets it fight alone.
        public static RangedEnemy Spawn(string prefab, EnemyTier tier, Vector3 position, Quaternion rotation)
        {
            EnemyContent content = EnemyContent.Load();
            GameObject source = content != null ? content.Prefab(prefab) : null;
            if (source == null)
                return null;

            GameObject instance = Object.Instantiate(source, position, rotation);
            var enemy = instance.GetComponent<RangedEnemy>();
            if (enemy != null)
            {
                enemy.SetTier(tier);
                // counts for kills, XP and the raid result
                Dustline.Raid.RaidManager.Instance?.Register(enemy);
            }
            return enemy;
        }
    }
}
