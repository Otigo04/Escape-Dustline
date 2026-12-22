using System;
using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Enemies
{
    // A shock wave that runs over the yard: everybody is asked once, in the moment it reaches him, how much of it he gets.
    public sealed class PowdermanWave
    {
        const int Points = 48;
        const float Lift = 0.35f, DustEvery = 2.6f;
        static readonly Color Stone = new Color(0.8f, 0.75f, 0.62f);

        readonly LineRenderer line;
        readonly List<Health> passed = new List<Health>();
        Func<Health, float> share;
        Vector3 ground;
        float gone, reach, damage, nextDust;

        public bool Runs { get; private set; }

        public PowdermanWave(Transform owner) => line = AbilityFx.Line("Shock Wave", owner, AbilityFx.Heat, 0.45f, Points);

        // shareOf: 0 for somebody behind a rock, 1 for the whole blow. Null: only to be seen.
        public void Go(Vector3 from, float metres, float hurt, Func<Health, float> shareOf)
        {
            ground = from;
            reach = metres;
            damage = hurt;
            share = shareOf;
            gone = nextDust = 0f;
            passed.Clear();
            Runs = true;
        }

        public void Stop()
        {
            Runs = false;
            if (line != null)
                line.enabled = false;
        }

        public void Tick(float dt, GameObject source, Faction side)
        {
            if (!Runs)
                return;
            gone = Mathf.Min(reach, gone + PowdermanMath.WaveSpeed * dt);
            line.loop = true;
            line.enabled = true;
            line.widthMultiplier = Mathf.Lerp(0.5f, 0.12f, gone / reach);
            for (int i = 0; i < Points; i++)
                line.SetPosition(i, ground + Vector3.up * Lift + PowdermanMath.Turned(Vector3.forward, i * 360f / Points) * gone);
            if (gone >= nextDust)
            {
                nextDust += DustEvery;
                float turn = UnityEngine.Random.value * 60f;
                for (int i = 0; i < 6; i++)
                    CombatFx.Splinters(ground + Vector3.up * 0.2f + PowdermanMath.Turned(Vector3.forward, turn + i * 60f) * gone, DestructibleKind.Sandbag, Stone);
            }

            for (int i = Health.Active.Count - 1; share != null && i >= 0; i--)
            {
                if (i >= Health.Active.Count)
                    continue;
                Health victim = Health.Active[i];
                if (victim.gameObject == source || passed.Contains(victim) || BossMath.FlatDistance(ground, victim.transform.position) > gone)
                    continue;
                passed.Add(victim);
                float much = share(victim);
                if (much > 0f)
                    AbilityFx.Hurt(victim, ground, damage * much, source, side, 10f);
            }
            if (gone >= reach)
                Stop();
        }
    }
}
