using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    // One enemy who lost the player in the snow: goes from print to print until the trail ends (a road, the ice, the sled
    // run, or simply blown away). Only who was in a fight with the player follows, nobody stumbles over old prints.
    public sealed class TrailFollower
    {
        public const float Sight = 8f;
        // shorter hops would count as arrived already (EnemyMind.AlarmReach)
        public const float ShortestHop = 3f;
        const float LookEvery = 0.25f;

        bool lost, hopping;
        float after = float.NegativeInfinity, nextLook;
        Vector3 goal;

        // On the way along the trail right now.
        public bool Following { get; private set; }

        // state, hasDestination, lastKnown: of the enemy's mind. True: go to `next` now.
        public bool Tick(MindState state, bool targetIsPlayer, bool hasDestination, Vector3 lastKnown, Vector3 at, SnowTrackLog log, float now, out Vector3 next)
        {
            next = at;
            if (state == MindState.Engaged || state == MindState.Routine || state == MindState.Return)
            {
                lost = state == MindState.Engaged && targetIsPlayer;
                after = float.NegativeInfinity;
                Following = hopping = false;
                return false;
            }
            if (!lost)
                return false;

            bool onHop = hopping && state == MindState.Alerted && Flat(lastKnown - goal) < 0.25f;
            // called somewhere else
            if (hopping && state == MindState.Alerted && !onHop)
                hopping = false;
            Following = onHop;
            bool there = state == MindState.Search && !hasDestination || onHop && Flat(goal - at) < ShortestHop * ShortestHop;
            if (!there || now < nextLook)
                return false;

            nextLook = now + LookEvery;
            int slot = log.Newest(at.x, at.z, TrackKind.Player, Sight, after, now);
            if (slot < 0 || log.Sqr(slot, at.x, at.z) < ShortestHop * ShortestHop)
                return false;
            after = log[slot].Born;
            goal = next = new Vector3(log[slot].X, 0f, log[slot].Z);
            Following = hopping = true;
            return true;
        }

        static float Flat(Vector3 d) => d.x * d.x + d.z * d.z;
    }
}
