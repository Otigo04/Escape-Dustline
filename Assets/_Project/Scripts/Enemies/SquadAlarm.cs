using System.Collections.Generic;
using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    // When a squad goes looking: a mate in a fight calls the others to where the player was seen, else a noise one of
    // them heard (hearing: from how much of the distance, less behind walls). Plain C#, used by SquadBrain.
    public static class SquadAlarm
    {
        public struct Member
        {
            public MindState State;
            public Vector3 Position;
            public Vector3 LastKnown;
        }

        public static bool Decide(IReadOnlyList<Member> members, float since, out Vector3 at, float hearing = 1f)
        {
            foreach (Member m in members)
            {
                if (m.State == MindState.Engaged)
                {
                    at = m.LastKnown;
                    return true;
                }
            }

            foreach (Member m in members)
                if (NoiseBus.Heard(m.Position, since, out at, hearing))
                    return true;

            at = default;
            return false;
        }
    }
}
