using Dustline.Combat;
using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    // Falcon hour: all falcons circle over a camp nobody knew about: a squad with a leader and the best crates of the raid.
    public sealed class FalconHour
    {
        const float Seconds = 170f, FarFrom = 40f;
        static readonly string[] Who = { EnemyRoster.Raider, EnemyRoster.Marksman, EnemyRoster.Shotgunner, EnemyRoster.Bomber };

        SquadBrain squad;
        float t;

        public bool Running { get; private set; }
        public Vector3 Place { get; private set; }

        // False when the player is too close to every camp, or looks at it.
        public bool Begin(Vector3 player, System.Random random, EventLoot loot, Kestrels falcons)
        {
            Vector3[] camps = QuarryLayout.FalconCamps;
            Camera view = Camera.main;
            int first = random.Next(camps.Length);
            for (int i = 0; i < camps.Length; i++)
            {
                Vector3 at = camps[(first + i) % camps.Length], d = at - player;
                d.y = 0f;
                if (d.magnitude < FarFrom || view != null && RangedEnemy.IsOnScreen(view, at, 0.05f))
                    continue;
                squad = EventSquads.Spawn("Squad (Falcon Hour)", Who, at, 0.7f, SquadRoutine.Camp, null);
                if (squad == null)
                    continue;
                if (squad.Members.Count > 0 && squad.Members[0] != null)
                    squad.Members[0].SetTier(EnemyTier.Champion);
                loot.Make(EventLoot.Weapons, at + new Vector3(-1.2f, 0f, 2.4f), Quaternion.Euler(0f, 195f, 0f), null);
                loot.Make(EventLoot.Crate, at + new Vector3(1.4f, 0f, 2.4f), Quaternion.Euler(0f, 170f, 0f), null);
                falcons.Gather(at);
                Place = at;
                t = 0f;
                Running = true;
                Audio.Sfx.PlayFlat(QuarrySounds.Kestrel, 0.8f);
                return true;
            }
            return false;
        }

        public void Tick(float dt, Kestrels falcons)
        {
            t += dt;
            if (t < Seconds && squad != null && squad.Alive(out _) > 0)
                return;
            Running = false;
            falcons.Scatter();
        }
    }
}
