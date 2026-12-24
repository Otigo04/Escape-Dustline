using System.Collections.Generic;
using Dustline.Raid;
using Dustline.World;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Dustline.Enemies
{
    // Nobody finds a boss alone. The maps place him with the squad of their layout; when a raid starts his guards join it
    // here, fitting the map: some that keep the player busy, some that come close. They are part of the number of enemies a
    // map may have (EnemyRange leaves room for them), stand on free floor around him and are at least veterans, like
    // everybody in a boss's squad. For beginners in Valeria (BeginnerValeria) there is none at first, then one.
    // Reserve: who comes to help when his first phase is over. They come out of sight and are swapped for enemies far
    // away (EnemyRange.MakeRoom). Not in Old Tungelheim, at Checkpoint Zero and in the harbor: nobody comes there.
    public static class BossGuards
    {
        static readonly string[] none = new string[0];

        // beside him, but not on his toes
        public const float Nearest = 3f, Farthest = 7.5f;
        // nobody stands this close to where the player starts
        public const float StartClear = 28f;

        public static string[] Of(BossKind boss)
        {
            switch (boss)
            {
                case BossKind.Warlord: return new[] { EnemyRoster.Shotgunner, EnemyRoster.Rifleman };
                case BossKind.Captain: return new[] { EnemyRoster.Shotgunner, EnemyRoster.Rifleman, EnemyRoster.Raider };
                case BossKind.Reaper: return new[] { EnemyRoster.Raider, EnemyRoster.Shotgunner, EnemyRoster.Stormer };
                case BossKind.Foreman: return new[] { EnemyRoster.Riveter, EnemyRoster.Welder };
                case BossKind.Dynamo: return new[] { EnemyRoster.Riveter, EnemyRoster.Overseer };
                case BossKind.Compactor: return new[] { EnemyRoster.Loader, EnemyRoster.Riveter };
                case BossKind.Switchman: return new[] { EnemyRoster.Raider, EnemyRoster.Rifleman, EnemyRoster.Stormer };
                case BossKind.Powderman: return new[] { EnemyRoster.Raider, EnemyRoster.Shotgunner, EnemyRoster.Bomber };
                case BossKind.Poacher: return new[] { EnemyRoster.Marksman, EnemyRoster.Raider, EnemyRoster.Shotgunner };
                case BossKind.Bullnuss: return new[] { EnemyRoster.Tank, EnemyRoster.Raider, EnemyRoster.Stormer };
                case BossKind.Paulingo: return new[] { EnemyRoster.Raider, EnemyRoster.Stormer, EnemyRoster.Rifleman };
                case BossKind.Dschungelmungel: return new[] { EnemyRoster.Raider, EnemyRoster.Stormer, EnemyRoster.Raider };
                default: return none;
            }
        }

        // Warlord, Captain and Foreman call their men themselves, with an announcement of their own.
        public static string[] Reserve(BossKind boss, int phase)
        {
            if (phase != 1)
                return none;
            switch (boss)
            {
                case BossKind.Reaper: return new[] { EnemyRoster.Raider, EnemyRoster.Stormer };
                case BossKind.Dynamo: return new[] { EnemyRoster.Electrician, EnemyRoster.Riveter };
                case BossKind.Compactor: return new[] { EnemyRoster.Ripper, EnemyRoster.Ripper };
                case BossKind.Switchman: return new[] { EnemyRoster.Raider, EnemyRoster.Shotgunner };
                case BossKind.Powderman: return new[] { EnemyRoster.Raider, EnemyRoster.Bomber };
                case BossKind.Poacher: return new[] { EnemyRoster.Raider, EnemyRoster.Stormer };
                default: return none;
            }
        }

        static readonly Dictionary<string, BossKind[]> bosses = new Dictionary<string, BossKind[]>
        {
            { "valeria", new[] { BossKind.Warlord } },
            { "suburbs", new[] { BossKind.Captain } },
            { "fields", new[] { BossKind.Reaper } },
            { "industrial", new[] { BossKind.Foreman, BossKind.Dynamo, BossKind.Compactor } },
            { "depot", new[] { BossKind.Switchman } },
            { "quarry", new[] { BossKind.Powderman } },
            { "harbor", new[] { BossKind.Dschungelmungel } },
            { "oldtown", new[] { BossKind.Bullnuss } },
            { "forest", new[] { BossKind.Poacher } },
            { "checkpoint", new[] { BossKind.Paulingo } }
        };

        public static IReadOnlyList<BossKind> On(string mapId) => mapId != null && bosses.TryGetValue(mapId, out BossKind[] list) ? list : System.Array.Empty<BossKind>();

        // How many guards join the bosses of this map: so many places EnemyRange keeps free.
        public static int Extra(string mapId)
        {
            int count = 0;
            foreach (BossKind boss in On(mapId))
                count += Of(boss).Length;
            return count;
        }

        // The guards of one raid; level counts in Valeria only.
        public static string[] For(BossKind boss, string mapId, int playerLevel)
        {
            if (!BeginnerValeria.AppliesTo(mapId, playerLevel))
                return Of(boss);
            return playerLevel <= BeginnerValeria.LastFirstLevel ? none : new[] { EnemyRoster.Raider };
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // After every Awake, before SquadBrain.Start gives the squad its minds and before RaidManager.Start counts everybody.
        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            RaidMap map = RaidMaps.ForScene(scene.name);
            if (map == null || Cheats.ArenaSession.Active || On(map.Id).Count == 0)
                return;
            int level = Save.GameSession.Current != null ? Save.GameSession.Current.Profile.Level : int.MaxValue;
            Transform player = null;
            var brains = new List<SquadBrain>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                brains.AddRange(root.GetComponentsInChildren<SquadBrain>());
                if (player == null)
                {
                    var controller = root.GetComponentInChildren<Player.PlayerController>();
                    player = controller != null ? controller.transform : null;
                }
            }

            var random = new System.Random(System.Environment.TickCount);
            foreach (SquadBrain brain in brains)
            {
                BossBase boss = Boss(brain);
                if (boss != null)
                    Join(brain, boss, For(boss.Kind, map.Id, level), BeginnerValeria.AppliesTo(map.Id, level), player, random);
            }
        }

        static BossBase Boss(SquadBrain brain)
        {
            foreach (RangedEnemy member in brain.Members)
                if (member != null && member.TryGetComponent(out BossBase boss))
                    return boss;
            return null;
        }

        static void Join(SquadBrain brain, BossBase boss, string[] guards, bool plain, Transform player, System.Random random)
        {
            EnemyContent content = guards.Length > 0 ? EnemyContent.Load() : null;
            if (content == null)
                return;
            float difficulty = SquadTiers.DifficultyOf(brain, out _) + RaidThreat.Of(brain.gameObject.scene.name).Elite;
            var taken = new List<Vector3>();
            foreach (RangedEnemy member in brain.Members)
                if (member != null)
                    taken.Add(member.transform.position);

            for (int i = 0; i < guards.Length; i++)
            {
                GameObject prefab = content.Prefab(guards[i]);
                if (prefab == null || !FindPost(boss.transform, i, guards.Length, taken, player, out Vector3 floor))
                    continue;
                taken.Add(floor);
                Vector3 outward = floor - boss.transform.position;
                outward.y = 0f;
                GameObject guard = Object.Instantiate(prefab, floor + Vector3.up * (Storeys.CentreHeight * prefab.transform.localScale.y), Quaternion.LookRotation(outward.sqrMagnitude > 0.01f ? outward : Vector3.forward));
                SceneManager.MoveGameObjectToScene(guard, brain.gameObject.scene);
                guard.name = guards[i] + " (Guard)";
                var enemy = guard.GetComponent<RangedEnemy>();
                if (!plain)
                {
                    EnemyTier tier = EnemyTiers.Roll(difficulty, random);
                    enemy.SetTier(tier == EnemyTier.Standard ? EnemyTier.Veteran : tier);
                }
                brain.AddMember(enemy);
            }
        }

        // A free place on the boss's floor which he can walk to, not on top of another one and not near the player.
        static bool FindPost(Transform boss, int index, int count, List<Vector3> taken, Transform player, out Vector3 floor)
        {
            Vector3 centre = boss.position;
            float feet = Storeys.Feet(boss);
            var path = new NavMeshPath();
            if (Storeys.Sample(centre, feet, 2f, out Vector3 from))
                for (int tries = 0; tries < 16; tries++)
                {
                    Vector3 wish = centre + Offset(index, count, tries);
                    if (!Storeys.Sample(wish, feet, 1f, out floor) || Crowded(taken, floor))
                        continue;
                    if (player != null && BossMath.FlatDistance(floor, player.position) < StartClear)
                        continue;
                    if (NavMesh.CalculatePath(from, floor, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete && Length(path) < Farthest * 2f)
                        return true;
                }
            floor = centre;
            return false;
        }

        static bool Crowded(List<Vector3> taken, Vector3 at)
        {
            foreach (Vector3 other in taken)
                if (BossMath.FlatDistance(other, at) < 1.8f)
                    return true;
            return false;
        }

        // Try after try: evenly round him, then further round and closer in.
        public static Vector3 Offset(int index, int count, int tries)
        {
            float angle = 45f + index * 360f / Mathf.Max(1, count) + tries * 37f;
            float far = Mathf.Lerp(Farthest, Nearest, tries % 8 / 7f);
            return Quaternion.Euler(0f, angle, 0f) * Vector3.forward * far;
        }

        static float Length(NavMeshPath path)
        {
            Vector3[] corners = path.corners;
            float length = 0f;
            for (int i = 1; i < corners.Length; i++)
                length += Vector3.Distance(corners[i - 1], corners[i]);
            return length;
        }
    }
}
