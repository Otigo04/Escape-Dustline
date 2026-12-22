using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    // Lunch break: the whistle goes, and everybody who does not guard an exit or the magazine walks up to the canteen. Whoever
    // is in a fight stays in it. Afterwards they go back to their posts by themselves (EnemyMind).
    public sealed class LunchBreak
    {
        public const float Seconds = 45f;
        // an alarm is looked into for some seconds only: called again before they lose interest
        const float CallEvery = 3f;
        public const float GuardsWithin = 32f;

        float t, nextCall;

        public bool Running { get; private set; }
        public static Vector3 Place => QuarryLayout.LunchSeats[1];
        public static Vector3 Beside => QuarryLayout.On(-1f, 54.6f);

        public void Begin()
        {
            t = nextCall = 0f;
            Running = true;
            Audio.Sfx.PlayFlat(QuarrySounds.Whistle, 0.8f);
        }

        public void Tick(float dt)
        {
            t += dt;
            if (t >= Seconds)
            {
                Running = false;
                return;
            }
            if (t < nextCall)
                return;
            nextCall = t + CallEvery;
            int seat = 0;
            for (int i = 0; i < SquadBrain.All.Count; i++)
            {
                SquadBrain squad = SquadBrain.All[i];
                if (squad == null || Stays(squad.Home))
                    continue;
                foreach (RangedEnemy member in squad.Members)
                {
                    if (member == null || member.Mind == null || member.Health == null || member.Health.IsDead || ForestBodies.IsBoss(member.Health))
                        continue;
                    // counted before the fight is asked for, so nobody changes his seat
                    Vector3 to = QuarryLayout.LunchSeats[seat % QuarryLayout.LunchSeats.Length] + Vector3.right * (seat / QuarryLayout.LunchSeats.Length * 0.8f);
                    seat++;
                    if (member.IsEngaged || member.Mind.State == MindState.Engaged || member.Mind.State == MindState.Search)
                        continue;
                    member.Mind.Alarm(to);
                }
            }
        }

        // The guards: at the exits and before the magazine.
        public static bool Stays(Vector3 home)
        {
            if (Near(home, QuarryPlan.BossHome))
                return true;
            foreach (var exit in QuarryLayout.Exits)
                if (Near(home, exit.Position))
                    return true;
            return false;
        }

        static bool Near(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return dx * dx + dz * dz < GuardsWithin * GuardsWithin;
        }
    }
}
