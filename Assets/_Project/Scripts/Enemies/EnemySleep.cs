using Dustline.Raid;
using UnityEngine;

namespace Dustline.Enemies
{
    // Big maps with many enemies: squad members that go about their routine far from the player stand still, their thinking
    // and animation switched off. Twice a second it looks who has to wake up: the player comes closer, or the squad sends
    // them somewhere (noise and a mate's fight arrive that way). Damage wakes at once (RangedEnemy). One for the scene,
    // added by World.FloorTracker, so the flat maps have none.
    public sealed class EnemySleep : MonoBehaviour
    {
        public const float SleepFrom = 45f;
        public const float WakeWithin = 40f;
        // The people in the houses: nobody sees them from farther away than the picture reaches, and there are many.
        public const float HomeSleepFrom = 30f;
        public const float HomeWakeWithin = 26f;
        const float CheckSeconds = 0.5f;

        float nextCheck;

        public int Sleeping { get; private set; }

        // The rule: whoever has something to do is awake; between the two distances it stays as it is.
        public static bool ShouldSleep(bool asleep, bool idle, float distance, bool atHome = false) =>
            idle && distance > (atHome ? asleep ? HomeWakeWithin : HomeSleepFrom : asleep ? WakeWithin : SleepFrom);

        void Update()
        {
            if (Time.time < nextCheck)
                return;
            nextCheck = Time.time + CheckSeconds;

            if (RaidManager.Instance == null || RaidPlayers.NearestBody(Vector3.zero) == null)
                return;

            Sleeping = 0;
            for (int i = 0; i < RangedEnemy.Active.Count; i++)
            {
                RangedEnemy enemy = RangedEnemy.Active[i];
                // no mind: a lone enemy, or the squad has not started yet
                if (enemy == null || enemy.Mind == null || enemy.Health.IsDead)
                    continue;
                // whoever is next to it keeps it awake
                Vector3 offset = enemy.transform.position - RaidPlayers.NearestBody(enemy.transform.position).transform.position;
                offset.y = 0f;
                enemy.Asleep = ShouldSleep(enemy.Asleep, enemy.Mind.IsIdle && !enemy.IsEngaged && !enemy.StaysAwake, offset.magnitude, enemy.AtHome);
                if (enemy.Asleep)
                    Sleeping++;
            }
        }

        void OnDisable()
        {
            for (int i = 0; i < RangedEnemy.Active.Count; i++)
                if (RangedEnemy.Active[i] != null)
                    RangedEnemy.Active[i].Asleep = false;
        }
    }
}
