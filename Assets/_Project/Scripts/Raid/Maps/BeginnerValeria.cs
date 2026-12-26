using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.Save;
using UnityEngine;

namespace Dustline.Raid
{
    // Valeria is the first map. Up to level 10 it goes easy on the player: the enemies stand alone, now and then two of them,
    // the Warlord has no guards (from level 4 on one raider, BossGuards), nobody is a veteran or champion, and reinforcements come one at a time. Nobody stands near
    // the start, the squads keep their distance from each other and do not go to war with each other. From level 11 on
    // everything is as the map was built. The tutorial has its own scene and is not touched, nor is the cheat arena.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class BeginnerValeria
    {
        public const string MapId = "valeria";
        public const int LastEasyLevel = 10;
        public const float PairChance = 0.2f;
        public const int MostPairs = 2;

        // nobody this close to where the raid starts, and no round leads by there
        public const float StartClear = 32f;
        public const float RouteClear = 25f;
        // between two squads: a shot (NoiseBus.PlayerShot) calls the next one only from in between
        public const float Apart = 20f;
        // the very first levels are quieter still
        public const int LastFirstLevel = 3;
        public const int FewestAtFirst = 7;
        public const int MostAtFirst = 9;
        public const int Fewest = 10;
        public const int Most = 13;

        // How many of the scene's enemies stand on the map at the start, the Warlord included. On top of them come the people in
        // the houses (IndoorPlan.Homes), from level 2 on a raider and a scavenger who are after each other, from level 5 on two such pairs (RaiderCamps.PlaceQuarrels)
        // and from level 4 on a small stronghold one can walk around (FortPlan.EasyMen).
        public static int MostEnemies(int level) => level <= LastFirstLevel ? MostAtFirst : Most;
        public static int FewestEnemies(int level) => level <= LastFirstLevel ? FewestAtFirst : Fewest;

        public static bool AppliesTo(string mapId, int level) => mapId == MapId && level <= LastEasyLevel;

        // for the raid in this scene and the player who is in it
        public static bool ActiveIn(string scene)
        {
            GameState state = GameSession.Current;
            return state != null && !Cheats.ArenaSession.Active && AppliesTo(RaidMaps.ForScene(scene)?.Id, Coop.CoopSession.LevelOf(state));
        }

        public readonly struct Member
        {
            public readonly EnemyRank Rank;
            public readonly EnemyRole Role;

            public Member(EnemyRank rank, EnemyRole role)
            {
                Rank = rank;
                Role = role;
            }
        }

        // Which members of a squad stay (indexes): of a boss squad only the boss, of any other one member, or two if this is a
        // pair. Plain gunners go before bombers, stormers and marksmen.
        public static List<int> Keep(IReadOnlyList<Member> squad, bool pair, System.Random random)
        {
            var keep = new List<int>();
            for (int i = 0; i < squad.Count; i++)
                if (squad[i].Rank == EnemyRank.Boss)
                    keep.Add(i);
            if (keep.Count > 0)
                return keep;

            var plain = new List<int>();
            var special = new List<int>();
            for (int i = 0; i < squad.Count; i++)
                (squad[i].Role == EnemyRole.Gunner ? plain : special).Add(i);
            int wanted = Mathf.Min(pair ? 2 : 1, squad.Count);
            while (keep.Count < wanted)
            {
                List<int> from = plain.Count > 0 ? plain : special;
                int at = random.Next(from.Count);
                keep.Add(from[at]);
                from.RemoveAt(at);
            }
            keep.Sort();
            return keep;
        }

        // The map's clock with single reinforcements (a copy).
        public static RaidClockSettings Clock(RaidClockSettings normal)
        {
            RaidClockSettings easy = normal.Copy();
            easy.WaveSize = 1;
            easy.OvertimeWaveSize = Mathf.Min(normal.OvertimeWaveSize, 2);
            easy.MaxAlive = Mathf.Min(normal.MaxAlive, 2);
            return easy;
        }

        // Thins out the squads of the scene. Called while the scene wakes up, before anybody counts the enemies.
        public static void Thin(IEnumerable<GameObject> roots, int seed)
        {
            var brains = new List<SquadBrain>();
            foreach (GameObject root in roots)
                brains.AddRange(root.GetComponentsInChildren<SquadBrain>(true));

            var random = new System.Random(seed ^ 0x2C1B3C6D);
            // in a random order, so the pairs are not always the first squads of the scene
            for (int i = brains.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (brains[i], brains[j]) = (brains[j], brains[i]);
            }

            int pairs = 0;
            foreach (SquadBrain brain in brains)
            {
                var members = new List<RangedEnemy>();
                var kinds = new List<Member>();
                foreach (RangedEnemy enemy in brain.Members)
                    if (enemy != null && enemy.Definition != null)
                    {
                        members.Add(enemy);
                        kinds.Add(new Member(enemy.Definition.Rank, enemy.Definition.Role));
                    }
                if (members.Count < 2)
                    continue;

                bool pair = pairs < MostPairs && random.NextDouble() < PairChance;
                List<int> keep = Keep(kinds, pair, random);
                if (keep.Count == 2)
                    pairs++;
                var stay = new List<RangedEnemy>();
                for (int i = 0; i < members.Count; i++)
                    if (keep.Contains(i))
                        stay.Add(members[i]);
                    else
                        Object.DestroyImmediate(members[i].gameObject);
                var route = new Vector3[brain.Waypoints.Count];
                for (int i = 0; i < route.Length; i++)
                    route[i] = brain.Waypoints[i];
                brain.Setup(brain.Routine, route, stay.ToArray());
            }
        }

        // Which squads stay (indexes). The boss always does. Of the others raiders and scavengers take turns, so quests for
        // both stay possible; each one far enough from the start and from those already chosen, until the map is full.
        public static List<int> Choose(IReadOnlyList<Vector3> at, IReadOnlyList<EnemyRank> ranks, IReadOnlyList<int> sizes, Vector3 start,
            int most, System.Random random)
        {
            var chosen = new List<int>();
            var raiders = new List<int>();
            var others = new List<int>();
            int count = 0;
            for (int i = 0; i < at.Count; i++)
                if (ranks[i] == EnemyRank.Boss)
                {
                    chosen.Add(i);
                    count += sizes[i];
                }
                else if (Flat(at[i], start) >= StartClear)
                    (ranks[i] == EnemyRank.Raider ? raiders : others).Insert(random.Next((ranks[i] == EnemyRank.Raider ? raiders : others).Count + 1), i);

            for (bool raider = true; raiders.Count + others.Count > 0; raider = !raider)
            {
                List<int> from = raider && raiders.Count > 0 || others.Count == 0 ? raiders : others;
                int next = from[0];
                from.RemoveAt(0);
                if (count + sizes[next] > most || chosen.Exists(c => Flat(at[c], at[next]) < Apart))
                    continue;
                chosen.Add(next);
                count += sizes[next];
            }
            return chosen;
        }

        static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        // Takes away the squads that are too close to the start or to each other. Called once the start of this raid is
        // settled, after Thin and before anybody counts the enemies.
        public static void Space(IEnumerable<GameObject> roots, Vector3 start, int level, int seed)
        {
            var brains = new List<SquadBrain>();
            var at = new List<Vector3>();
            var ranks = new List<EnemyRank>();
            var sizes = new List<int>();
            foreach (GameObject root in roots)
                foreach (SquadBrain brain in root.GetComponentsInChildren<SquadBrain>(true))
                {
                    RangedEnemy first = null;
                    foreach (RangedEnemy enemy in brain.Members)
                        if (enemy != null && enemy.Definition != null && (first == null || enemy.Definition.Rank == EnemyRank.Boss))
                            first = enemy;
                    if (first == null)
                        continue;
                    brains.Add(brain);
                    at.Add(first.transform.position);
                    ranks.Add(first.Definition.Rank);
                    sizes.Add(brain.Members.Count);
                }

            var random = new System.Random(seed ^ 0x51ED270B);
            // fewer than rolled when the rules on distance leave no more room
            List<int> stay = Choose(at, ranks, sizes, start, EnemyRange.Roll(FewestEnemies(level), MostEnemies(level), false, random), random);
            for (int i = 0; i < brains.Count; i++)
            {
                SquadBrain brain = brains[i];
                var members = new List<RangedEnemy>(brain.Members);
                if (!stay.Contains(i))
                {
                    foreach (RangedEnemy enemy in members)
                        if (enemy != null)
                            Object.DestroyImmediate(enemy.gameObject);
                    // only the brain: its object may carry the camp's things
                    Object.DestroyImmediate(brain);
                    continue;
                }

                foreach (Vector3 point in brain.Waypoints)
                    if (Flat(point, start) < RouteClear)
                    {
                        brain.Setup(SquadRoutine.Guard, null, members.ToArray());
                        break;
                    }
            }
        }
    }
}
