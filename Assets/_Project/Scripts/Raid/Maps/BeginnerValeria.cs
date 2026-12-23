using System.Collections.Generic;
using Dustline.Enemies;
using Dustline.Save;
using UnityEngine;

namespace Dustline.Raid
{
    // Valeria is the first map. Up to level 10 it goes easy on the player: the enemies stand alone, now and then two of them,
    // the Warlord has no guards, nobody is a veteran or champion, and reinforcements come one at a time. From level 11 on
    // everything is as the map was built. The tutorial has its own scene and is not touched, nor is the cheat arena.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class BeginnerValeria
    {
        public const string MapId = "valeria";
        public const int LastEasyLevel = 10;
        public const float PairChance = 0.2f;
        public const int MostPairs = 2;

        public static bool AppliesTo(string mapId, int level) => mapId == MapId && level <= LastEasyLevel;

        // for the raid in this scene and the player who is in it
        public static bool ActiveIn(string scene)
        {
            GameState state = GameSession.Current;
            return state != null && !Cheats.ArenaSession.Active && AppliesTo(RaidMaps.ForScene(scene)?.Id, state.Profile.Level);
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
            easy.MaxAlive = Mathf.Min(normal.MaxAlive, 3);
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
    }
}
