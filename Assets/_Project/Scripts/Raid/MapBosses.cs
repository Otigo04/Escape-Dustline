using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // Where the skull of one boss is drawn: at his home until the player has met him, from then on where he is, for the rest
    // of the raid (also after he let go of the player and walks back).
    public struct BossMark
    {
        public Vector3 Home;
        public bool Met { get; private set; }

        // engaged: he fights or hunts; hurt: he was shot at, maybe from far away; seen: he is in view with nothing in between
        public void Notice(bool engaged, bool hurt, bool seen) => Met |= engaged || hurt || seen;

        public Vector3 At(Vector3 boss) => Met ? boss : Home;
    }

    // Where the bosses of a map live, from the layouts' boss squads (for the minimap's boss markers), and which boss of
    // the scene belongs to which home.
    public static class MapBosses
    {
        // a boss counts as the one of a home when it stands this close at the start of the raid
        public const float MatchRadius = 12f;

        public static List<Vector3> HomesFor(string sceneName)
        {
            var homes = new List<Vector3>();
            if (sceneName == Core.SceneNames.Raid)
                homes.AddRange(ValeriaLayout.BossHomes());
            else if (sceneName == Core.SceneNames.RaidSuburbs)
            {
                foreach (SuburbsLayout.Squad squad in SuburbsLayout.Squads)
                    if (squad.Boss)
                        homes.Add(squad.Position);
            }
            else if (sceneName == Core.SceneNames.RaidIndustrial)
                homes.AddRange(IndustrialLayout.BossHomes());
            else if (sceneName == Core.SceneNames.RaidHarvest)
                homes.AddRange(HarvestLayout.BossHomes());
            else if (sceneName == Core.SceneNames.RaidDepot)
                homes.AddRange(DepotLayout.BossHomes());
            else if (sceneName == Core.SceneNames.RaidForest)
                homes.AddRange(ForestLayout.BossHomes());
            else if (sceneName == Core.SceneNames.RaidQuarry)
                homes.AddRange(QuarryLayout.BossHomes());
            else if (sceneName == Core.SceneNames.RaidOldTown)
                homes.AddRange(OldTownLayout.BossHomes());
            else if (sceneName == Core.SceneNames.RaidCheckpoint)
                homes.AddRange(CheckpointLayout.BossHomes());
            else if (sceneName == Core.SceneNames.RaidHarbor)
                homes.AddRange(HarborLayout.BossHomes());
            return homes;
        }

        // For every home the index of the nearest boss within MatchRadius (flat distance), or -1. One boss per home.
        public static int[] Match(IReadOnlyList<Vector3> homes, IReadOnlyList<Vector3> bosses)
        {
            var result = new int[homes.Count];
            var taken = new bool[bosses.Count];
            for (int h = 0; h < homes.Count; h++)
            {
                result[h] = -1;
                float best = MatchRadius * MatchRadius;
                for (int b = 0; b < bosses.Count; b++)
                {
                    if (taken[b])
                        continue;
                    Vector3 d = bosses[b] - homes[h];
                    float sq = d.x * d.x + d.z * d.z;
                    if (sq <= best)
                    {
                        best = sq;
                        result[h] = b;
                    }
                }

                if (result[h] >= 0)
                    taken[result[h]] = true;
            }

            return result;
        }
    }
}
