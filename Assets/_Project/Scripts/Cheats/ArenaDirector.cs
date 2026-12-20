using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.Cheats
{
    // Runs the waves of an arena session in the raid scene. Created by the cheat menu when a raid scene loads while
    // ArenaSession is active. When the scene goes, the arena session ends (the real save comes back).
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class ArenaDirector : MonoBehaviour
    {
        const float SpawnDelay = 2.5f;
        const float MinRing = 11f;
        const float MaxRing = 17f;

        readonly List<RangedEnemy> alive = new List<RangedEnemy>();
        int generation;
        float nextSpawn;

        public static ArenaDirector Instance { get; private set; }

        public int Wave { get; private set; }
        public int Kills { get; private set; }
        public int Alive => alive.Count;
        public bool Finished { get; private set; }

        public static ArenaDirector Begin()
        {
            var director = new GameObject("Arena Director").AddComponent<ArenaDirector>();
            return director;
        }

        void Awake()
        {
            Instance = this;
            generation = ArenaSession.Generation;
        }

        void Start()
        {
            ArenaConfig config = ArenaSession.Config;
            if (!config.KeepMapEnemies)
            {
                foreach (SquadBrain squad in FindObjectsByType<SquadBrain>())
                    Destroy(squad.gameObject);
                foreach (RangedEnemy enemy in FindObjectsByType<RangedEnemy>())
                    Destroy(enemy.gameObject);
            }

            CheatActions.EnsureGodComponent();
            nextSpawn = Time.time + SpawnDelay;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            // the raid scene is going: back to the real save (not when a restart already began a new session)
            if (ArenaSession.Active && ArenaSession.Generation == generation)
                ArenaSession.Exit();
        }

        void Update()
        {
            if (RaidManager.Instance == null || RaidManager.Instance.State != RaidState.Running || Finished)
                return;

            alive.RemoveAll(e => e == null || e.Health == null || e.Health.IsDead);
            ArenaConfig config = ArenaSession.Config;
            int target = Mathf.Max(1, config.WaveSize + Mathf.Max(0, Wave - 1) * Mathf.Max(0, config.Growth));

            if (config.Continuous)
            {
                if (Wave == 0)
                    Wave = 1;
                if (alive.Count < target && Time.time >= nextSpawn)
                {
                    SpawnGroup(Mathf.Min(target - alive.Count, 3));
                    nextSpawn = Time.time + 1.2f;
                }

                return;
            }

            if (alive.Count > 0)
            {
                nextSpawn = Time.time + SpawnDelay;
                return;
            }

            if (Time.time < nextSpawn)
                return;

            if (config.Waves > 0 && Wave >= config.Waves)
            {
                Finished = true;
                return;
            }

            Wave++;
            target = Mathf.Max(1, config.WaveSize + (Wave - 1) * Mathf.Max(0, config.Growth));
            SpawnGroup(target);
        }

        void SpawnGroup(int count)
        {
            Health player = CheatActions.Player;
            if (player == null || count <= 0)
                return;

            List<GameObject> pool = Pool(ArenaSession.Config.Enemies);
            if (pool.Count == 0)
                return;

            // one squad per group, from one side, so they come together and the fight has a direction
            float angle = Random.Range(0f, 360f);
            float ring = Random.Range(MinRing, MaxRing);
            Vector3 center = player.transform.position + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * ring;

            var byPrefab = new Dictionary<GameObject, List<Vector3>>();
            for (int i = 0; i < count; i++)
            {
                GameObject prefab = pool[Random.Range(0, pool.Count)];
                if (!byPrefab.TryGetValue(prefab, out List<Vector3> points))
                    byPrefab[prefab] = points = new List<Vector3>();
                points.Add(center + SquadBrain.SpreadAround(i, count) * 1.4f);
            }

            foreach (var pair in byPrefab)
            {
                foreach (RangedEnemy enemy in CheatActions.Spawn(pair.Key, pair.Value, false, true))
                {
                    alive.Add(enemy);
                    enemy.Health.Died += _ => Kills++;
                }
            }
        }

        // The prefabs for a mix. Bosses only in "Bosses" and "Everything", and rarely in "Everything".
        static List<GameObject> Pool(ArenaEnemies mix)
        {
            var pool = new List<GameObject>();
            foreach (GameObject prefab in CheatActions.EnemyPrefabs)
            {
                if (prefab == null || !prefab.TryGetComponent(out RangedEnemy enemy) || enemy.Definition == null)
                    continue;
                EnemyRank rank = enemy.Definition.Rank;
                bool take = mix switch
                {
                    ArenaEnemies.Scavengers => rank == EnemyRank.Scavenger,
                    ArenaEnemies.Raiders => rank == EnemyRank.Raider,
                    ArenaEnemies.Mixed => rank != EnemyRank.Boss,
                    ArenaEnemies.Bosses => rank == EnemyRank.Boss,
                    _ => true
                };
                if (!take)
                    continue;
                pool.Add(prefab);
                // in "Everything" the regular ones come three times as often as a boss
                if (mix == ArenaEnemies.Everything && rank != EnemyRank.Boss)
                {
                    pool.Add(prefab);
                    pool.Add(prefab);
                }
            }

            return pool;
        }
    }
}
