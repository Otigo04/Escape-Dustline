using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Every raid starts somewhere else: one of the map's start points (RaidMap.Spawns) is rolled at raid start, never the
    // same one twice in a row and none with an enemy close by. An exit near the start stays closed for the first minutes,
    // so nobody walks straight out again; the far ones are not touched. The scene keeps its player at the first point.
    public static class RaidSpawns
    {
        // an enemy this close rules a start point out
        public const float EnemyDistance = 14f;
        // exits closer than this open late
        public const float NearExit = 50f;
        public const float NearExitOpensAfter = 240f;

        static readonly Dictionary<string, int> last = new Dictionary<string, int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => last.Clear();

        // The index of the start point; 0 when none is free. last: the one of the raid before, -1 = none.
        public static int Pick(IReadOnlyList<Vector2> spawns, IReadOnlyList<Vector3> enemies, int seed, int last = -1)
        {
            var free = new List<int>();
            for (int i = 0; i < spawns.Count; i++)
                if (Clear(spawns[i], enemies))
                    free.Add(i);
            if (free.Count > 1)
                free.Remove(last);
            return free.Count == 0 ? 0 : free[new System.Random(seed ^ 0x5F3759DF).Next(free.Count)];
        }

        // The raid time at which an exit opens for this start point, 0 = not held back.
        public static float ExitDelay(Vector2 spawn, Vector3 exit) =>
            Flat(spawn, exit) < NearExit ? NearExitOpensAfter : 0f;

        static bool Clear(Vector2 spawn, IReadOnlyList<Vector3> enemies)
        {
            for (int i = 0; i < enemies.Count; i++)
                if (Flat(spawn, enemies[i]) < EnemyDistance)
                    return false;
            return true;
        }

        static float Flat(Vector2 a, Vector3 b) => Vector2.Distance(a, new Vector2(b.x, b.z));

        // Called by RaidVariants once the variants of this raid are settled, before every other Awake of the scene.
        // fixedSeed: a cheat or a test wants the same raid again, so the raid before does not count.
        public static void Apply(string scene, GameObject[] roots, int seed, bool fixedSeed)
        {
            RaidMap map = RaidMaps.ForScene(scene);
            if (map == null || map.Spawns.Length == 0)
                return;

            Transform player = null, camera = null;
            var enemies = new List<Vector3>();
            var exits = new List<ExtractionZone>();
            foreach (GameObject root in roots)
            {
                if (root == null)
                    continue;
                if (player == null)
                {
                    var controller = root.GetComponentInChildren<Player.PlayerController>(true);
                    player = controller != null ? controller.transform : null;
                }
                if (camera == null)
                {
                    var follow = root.GetComponentInChildren<CameraRig.IsometricFollowCamera>(true);
                    camera = follow != null ? follow.transform : null;
                }
                foreach (Enemies.RangedEnemy enemy in root.GetComponentsInChildren<Enemies.RangedEnemy>(true))
                    enemies.Add(enemy.transform.position);
                exits.AddRange(root.GetComponentsInChildren<ExtractionZone>(true));
            }

            if (player == null)
                return;

            int index = Pick(map.Spawns, enemies, seed, !fixedSeed && last.TryGetValue(scene, out int before) ? before : -1);
            last[scene] = index;
            Vector2 spawn = map.Spawns[index];
            Move(player, camera, new Vector3(spawn.x, player.position.y, spawn.y));
            foreach (ExtractionZone exit in exits)
                exit.HoldBack(ExitDelay(spawn, exit.transform.position));
        }

        // The camera keeps its offset: IsometricFollowCamera measures it in Start.
        static void Move(Transform player, Transform camera, Vector3 to)
        {
            Vector3 by = to - player.position;
            var body = player.GetComponent<CharacterController>();
            bool enabled = body != null && body.enabled;
            if (enabled)
                body.enabled = false;
            player.position = to;
            if (enabled)
                body.enabled = true;
            if (camera != null && !camera.IsChildOf(player))
                camera.position += by;
        }
    }
}
