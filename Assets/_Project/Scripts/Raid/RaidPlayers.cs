using System.Collections.Generic;
using Dustline.Combat;
using UnityEngine;

namespace Dustline.Raid
{
    // Who plays this raid. Two questions the code has to keep apart:
    // Local: the player of this device. Screen, sound, own gear, own shots and everything that hurts the own body.
    // All, NearestBody: what the enemies and the events of the map look at.
    public sealed class RaidPlayers
    {
        readonly List<RaidPlayer> all = new List<RaidPlayer>();

        public RaidPlayers(RaidPlayer local)
        {
            Local = local;
            all.Add(local);
        }

        public RaidPlayer Local { get; }
        public IReadOnlyList<RaidPlayer> All => all;

        public void Add(RaidPlayer player)
        {
            if (player != null && !all.Contains(player))
                all.Add(player);
        }

        // The player of this device stays until the raid is over.
        public void Remove(RaidPlayer player)
        {
            if (player != Local)
                all.Remove(player);
        }

        public RaidPlayer Of(Health body)
        {
            if (body != null)
                foreach (RaidPlayer player in all)
                    if (player.Body == body)
                        return player;
            return null;
        }

        // The living player next to this place, null if there is none. Also without a raid (arena, tests).
        public static Health NearestBody(Vector3 at)
        {
            Health best = null;
            float bestSqr = float.MaxValue;
            IReadOnlyList<Health> bodies = Health.Active;
            for (int i = 0; i < bodies.Count; i++)
            {
                Health body = bodies[i];
                if (body == null || body.Team != Team.Player || body.IsDead)
                    continue;
                float sqr = (body.transform.position - at).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = body;
                }
            }
            return best;
        }
    }
}
