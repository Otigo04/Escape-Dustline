using System.Collections.Generic;
using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    // Whether a boss is there in a raid: on every map the same chance, for every boss by himself, whatever quest or wanted
    // poster is after him. Rolled by RaidVariants before anybody wakes up. When he is away his squad stays without him.
    // Not in the tutorial and not in the cheat arena.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class BossPresence
    {
        public const float Chance = 0.4f;

        static readonly HashSet<BossKind> away = new HashSet<BossKind>();

        // He belongs to this map, but not to this raid.
        public static bool IsAway(BossKind boss) => away.Contains(boss);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => away.Clear();

        // For each of so many bosses: is he there?
        public static bool[] Roll(int bosses, int seed)
        {
            var random = new System.Random(seed ^ 0x2B0555ED);
            var there = new bool[bosses];
            for (int i = 0; i < bosses; i++)
                there[i] = random.NextDouble() < Chance;
            return there;
        }

        // Takes the bosses who are away out of the scene. Returns those who are there.
        public static List<BossKind> Apply(IEnumerable<GameObject> roots, int seed)
        {
            away.Clear();
            var bosses = new List<BossBase>();
            var brains = new List<SquadBrain>();
            foreach (GameObject root in roots)
            {
                bosses.AddRange(root.GetComponentsInChildren<BossBase>(true));
                brains.AddRange(root.GetComponentsInChildren<SquadBrain>(true));
            }

            // the attacks of a boss are not on the line yet: a co-op raid has none
            bool[] rolled = Coop.CoopSession.InRaid ? new bool[bosses.Count] : Roll(bosses.Count, seed);
            var there = new List<BossKind>();
            for (int i = 0; i < bosses.Count; i++)
            {
                if (rolled[i])
                {
                    there.Add(bosses[i].Kind);
                    continue;
                }
                away.Add(bosses[i].Kind);
                var self = bosses[i].GetComponent<RangedEnemy>();
                SquadBrain brain = brains.Find(b => b != null && Has(b, self));
                Object.DestroyImmediate(bosses[i].gameObject);
                if (brain != null)
                    Close(brain);
            }
            return there;
        }

        static bool Has(SquadBrain brain, RangedEnemy enemy)
        {
            foreach (RangedEnemy member in brain.Members)
                if (enemy != null && member == enemy)
                    return true;
            return false;
        }

        // The squad goes on with whoever is left.
        static void Close(SquadBrain brain)
        {
            var left = new List<RangedEnemy>();
            foreach (RangedEnemy member in brain.Members)
                if (member != null)
                    left.Add(member);
            if (left.Count == 0)
            {
                // only the brain: its object may carry the camp's things
                Object.DestroyImmediate(brain);
                return;
            }
            var route = new Vector3[brain.Waypoints.Count];
            for (int w = 0; w < route.Length; w++)
                route[w] = brain.Waypoints[w];
            brain.Setup(brain.Routine, route, left.ToArray());
        }
    }
}
