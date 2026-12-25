using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Raid
{
    // The skull of one boss. It stays at his home and never gives away where he walks or hides; only its color tells
    // whether the player has him in view right now.
    public struct BossMark
    {
        public Vector3 Home;
        public bool Seen;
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
            else if (sceneName == Core.SceneNames.RaidMine)
                homes.AddRange(MineLayout.BossHomes());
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
