using Dustline.Enemies;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Dustline.Raid
{
    // A raid started at night (raid screen) is the hard way in and pays for it: every squad has one more member, squads
    // roll more veterans and champions, every enemy has more health and reinforcements come earlier and in larger numbers.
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
        public const int ExtraPerSquad = 1;
        public const float ReinforceAt = 0.45f;
        public const float WaveEveryScale = 0.75f;
        public const int ExtraWaveSize = 1;
        public const int ExtraMaxAlive = 3;

        const float SpawnRing = 1.8f;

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

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Hook()
        {
            RangedEnemy.HealthScale = () => Active ? EnemyHealth : 1f;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // Runs before the squads' Start, so the new members get their minds like the others. RaidManager.Start counts
        // every enemy in the scene, so they are not registered here.
        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            RaidMap map = RaidMaps.ForScene(scene.name);
            if (!Active || map == null || map.Clock == null || Object.FindAnyObjectByType<RaidManager>() == null)
                return;

            // beginners in Valeria meet single enemies at night too, only tougher ones
            if (BeginnerValeria.ActiveIn(scene.name))
                return;

            EnemyContent content = EnemyContent.Load();
            if (content == null)
                return;

            var random = new System.Random(System.Environment.TickCount);
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (SquadBrain brain in root.GetComponentsInChildren<SquadBrain>(true))
                    for (int i = 0; i < ExtraPerSquad; i++)
                        AddMember(brain, content, map.Id, random);
        }

        static void AddMember(SquadBrain brain, EnemyContent content, string mapId, System.Random random)
        {
            RangedEnemy anchor = null;
            foreach (RangedEnemy member in brain.Members)
                if (member != null)
                {
                    anchor = member;
                    break;
                }
            if (anchor == null)
                return;

            float difficulty = SquadTiers.DifficultyOf(brain, out bool bossSquad) + TierBonus;
            // scavengers carry their look in the scene, not in the prefab: a spawned one would be a bare capsule
            var pick = EnemyRoster.Pick(mapId, difficulty, random);
            for (int tries = 0; tries < 6 && pick.prefab == EnemyRoster.Scavenger; tries++)
                pick = EnemyRoster.Pick(mapId, difficulty, random);
            GameObject prefab = pick.prefab == EnemyRoster.Scavenger ? null : content.Prefab(pick.prefab);
            if (prefab == null)
                return;

            float angle = (float)random.NextDouble() * Mathf.PI * 2f;
            Vector3 point = anchor.transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * SpawnRing;
            if (NavMesh.SamplePosition(point, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                point = hit.position;
            else
                point = anchor.transform.position;

            GameObject instance = Object.Instantiate(prefab, point, anchor.transform.rotation);
            SceneManager.MoveGameObjectToScene(instance, brain.gameObject.scene);
            var enemy = instance.GetComponent<RangedEnemy>();
            if (enemy == null)
            {
                Object.Destroy(instance);
                return;
            }

            EnemyTier tier = pick.tier;
            if (bossSquad && tier == EnemyTier.Standard)
                tier = EnemyTier.Veteran;
            enemy.SetTier(tier);
            brain.AddMember(enemy);
        }
    }
}
