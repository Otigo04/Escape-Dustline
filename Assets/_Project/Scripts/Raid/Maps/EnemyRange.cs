using System.Collections.Generic;
using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    // How many enemies a raid has. Every map has a range (RaidMap.EnemiesMin to EnemiesMax, the boss included,
    // the lower end higher on hard maps, DifficultyRules.Fewest); the raid rolls
    // a number in it and takes squads away from the scene until it fits. Nobody comes later, except a small group now and then on hard maps (RaidArrivals): whoever an event or a boss
    // brings along is swapped for somebody far away (MakeRoom), so the number does not grow.
    // Not in the tutorial and not in the cheat arena. Beginners in Valeria have rules of their own (BeginnerValeria).
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class EnemyRange
    {
        // squads this close to the start go first
        public const float StartClear = 28f;
        // bigger squads are cut down to this before whole squads go
        public const int SquadMost = 3;
        // an enemy that makes room for another one is at least this far from the player
        public const float SwapDistance = 32f;

        public readonly struct Squad
        {
            public readonly Vector3 At;
            public readonly int Size;
            public readonly EnemyRank Rank;

            public Squad(Vector3 at, int size, EnemyRank rank)
            {
                At = at;
                Size = size;
                Rank = rank;
            }
        }

        public static bool AppliesTo(RaidMap map) => map != null && map.EnemiesMax > 0 && !Cheats.ArenaSession.Active;

        // The number for one raid. By night it comes from the upper half of the range.
        public static int Roll(int min, int max, bool night, System.Random random)
        {
            int from = night ? min + (max - min + 1) / 2 : min;
            return random.Next(from, Mathf.Max(from, max) + 1);
        }

        // How many members of each squad stay, target in all. A boss who is there (BossPresence) always stays, and so does at least one squad of raiders
        // and one of scavengers (quests ask for both).
        public static int[] Choose(IReadOnlyList<Squad> squads, Vector3 start, int target, System.Random random)
        {
            var keep = new int[squads.Count];
            int total = 0;
            for (int i = 0; i < keep.Length; i++)
                total += keep[i] = squads[i].Size;

            // nobody waits next to the start
            var order = new List<int>();
            for (int i = 0; i < keep.Length; i++)
                if (Flat(squads[i].At, start) < StartClear)
                    order.Add(i);
            order.Sort((a, b) => Flat(squads[a].At, start).CompareTo(Flat(squads[b].At, start)));
            foreach (int i in order)
                if (total - keep[i] >= target && MayGo(squads, keep, i))
                {
                    total -= keep[i];
                    keep[i] = 0;
                }

            for (int i = 0; i < keep.Length; i++)
            {
                int most = squads[i].Rank == EnemyRank.Boss ? SquadMost + 1 : SquadMost;
                while (keep[i] > most && total > target)
                {
                    keep[i]--;
                    total--;
                }
            }

            // whole squads, of three at random the one with the closest neighbour, so the rest spreads over the map
            while (true)
            {
                order.Clear();
                for (int i = 0; i < keep.Length; i++)
                    if (keep[i] > 0 && total - keep[i] >= target && MayGo(squads, keep, i))
                        order.Add(i);
                if (order.Count == 0)
                    break;
                int gone = -1;
                float closest = float.MaxValue;
                for (int tries = 0; tries < 3; tries++)
                {
                    int i = order[random.Next(order.Count)];
                    float near = Neighbour(squads, keep, i);
                    if (gone >= 0 && near >= closest)
                        continue;
                    gone = i;
                    closest = near;
                }
                total -= keep[gone];
                keep[gone] = 0;
            }

            // the last few one by one from the biggest squads
            while (total > target)
            {
                int big = -1;
                for (int i = 0; i < keep.Length; i++)
                    if (keep[i] > 1 && (big < 0 || keep[i] > keep[big]))
                        big = i;
                if (big < 0)
                    break;
                keep[big]--;
                total--;
            }
            return keep;
        }

        static bool MayGo(IReadOnlyList<Squad> squads, int[] keep, int index)
        {
            if (squads[index].Rank == EnemyRank.Boss)
                return false;
            for (int i = 0; i < keep.Length; i++)
                if (i != index && keep[i] > 0 && squads[i].Rank == squads[index].Rank)
                    return true;
            return false;
        }

        static float Neighbour(IReadOnlyList<Squad> squads, int[] keep, int index)
        {
            float near = float.MaxValue;
            for (int i = 0; i < keep.Length; i++)
                if (i != index && keep[i] > 0)
                    near = Mathf.Min(near, (squads[i].At - squads[index].At).sqrMagnitude);
            return near;
        }

        static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        // Thins out the scene for this raid. Called by RaidVariants once the start is settled, before anybody counts the
        // enemies. Returns how many are left. reserved: places to keep free for those who still join (BossGuards).
        public static int Apply(IEnumerable<GameObject> roots, RaidMap map, Vector3 start, bool night, int seed, int reserved = 0)
        {
            var random = new System.Random(seed ^ 0x3A7F19C5);
            var brains = new List<SquadBrain>();
            var members = new List<List<RangedEnemy>>();
            var squads = new List<Squad>();
            var inSquad = new HashSet<RangedEnemy>();
            var everybody = new List<RangedEnemy>();
            foreach (GameObject root in roots)
            {
                if (root == null)
                    continue;
                everybody.AddRange(root.GetComponentsInChildren<RangedEnemy>(true));
                foreach (SquadBrain brain in root.GetComponentsInChildren<SquadBrain>(true))
                {
                    var list = new List<RangedEnemy>();
                    foreach (RangedEnemy enemy in brain.Members)
                        if (enemy != null && inSquad.Add(enemy))
                            list.Add(enemy);
                    if (list.Count > 0)
                        Add(brain, list);
                }
            }
            foreach (RangedEnemy enemy in everybody)
                if (!inSquad.Contains(enemy))
                    Add(null, new List<RangedEnemy> { enemy });

            void Add(SquadBrain brain, List<RangedEnemy> list)
            {
                // a boss first, he is the last to go
                int boss = list.FindIndex(e => Rank(e) == EnemyRank.Boss);
                if (boss > 0)
                    (list[0], list[boss]) = (list[boss], list[0]);
                brains.Add(brain);
                members.Add(list);
                squads.Add(new Squad(list[0].transform.position, list.Count, Rank(list[0])));
            }

            int left = 0;
            int[] keep = Choose(squads, start, Mathf.Min(Roll(DifficultyRules.Fewest(map), map.EnemiesMax, night, random), map.EnemiesMax - reserved), random);
            for (int i = 0; i < keep.Length; i++)
            {
                left += keep[i];
                List<RangedEnemy> list = members[i];
                if (keep[i] == list.Count)
                    continue;
                while (list.Count > keep[i])
                {
                    int first = keep[i] > 0 && Rank(list[0]) == EnemyRank.Boss ? 1 : 0;
                    int at = random.Next(first, list.Count);
                    Object.DestroyImmediate(list[at].gameObject);
                    list.RemoveAt(at);
                }
                if (brains[i] == null)
                    continue;
                if (list.Count == 0)
                {
                    // only the brain: its object may carry the camp's things
                    Object.DestroyImmediate(brains[i]);
                    continue;
                }
                var route = new Vector3[brains[i].Waypoints.Count];
                for (int w = 0; w < route.Length; w++)
                    route[w] = brains[i].Waypoints[w];
                brains[i].Setup(brains[i].Routine, route, list.ToArray());
            }
            return left;
        }

        static EnemyRank Rank(RangedEnemy enemy) => enemy.Definition != null ? enemy.Definition.Rank : EnemyRank.Scavenger;

        // Somebody wants to bring in so many enemies (an event, a boss that calls help). As many calm ones, far from the player
        // and out of the picture, leave the map for them, the farthest first. Returns how many may come.
        public static int MakeRoom(int wanted)
        {
            RaidManager manager = RaidManager.Instance;
            if (manager == null || !AppliesTo(RaidMaps.ForScene(manager.gameObject.scene.name)))
                return wanted;
            if (manager.Player == null)
                return 0;

            Vector3 player = manager.Player.transform.position;
            Camera view = Camera.main;
            var free = new List<RangedEnemy>();
            foreach (RangedEnemy enemy in Object.FindObjectsByType<RangedEnemy>())
            {
                if (enemy.Health == null || enemy.Health.IsDead || Rank(enemy) == EnemyRank.Boss)
                    continue;
                if (enemy.Mind == null || enemy.Mind.State != MindState.Routine)
                    continue;
                Vector3 at = enemy.transform.position;
                if (Flat(at, player) >= SwapDistance && (view == null || !RangedEnemy.IsOnScreen(view, at, 0.05f)))
                    free.Add(enemy);
            }
            free.Sort((a, b) => Flat(b.transform.position, player).CompareTo(Flat(a.transform.position, player)));
            int room = Mathf.Min(Mathf.Max(0, wanted), free.Count);
            for (int i = 0; i < room; i++)
            {
                // gone at once for everybody who looks for enemies in this frame
                free[i].gameObject.SetActive(false);
                Object.Destroy(free[i].gameObject);
            }
            return room;
        }
    }
}
