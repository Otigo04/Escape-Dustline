using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Enemies
{
    // The sound of the bell: rings that run over the floor of the hall, each with a gap. Once struck they run on, whatever
    // he does. Everybody is asked once by each, in the moment it reaches him; a roll goes through.
    public sealed class BullnussRings
    {
        const float Thick = 1.1f, GapStrip = 0.12f;

        sealed class Wave
        {
            public readonly List<Health> Passed = new List<Health>();
            public BullnussBand Red;
            public GroundMark Way;
            public float Gap, Out;
            public bool Runs;
        }

        readonly Wave[] waves = new Wave[BullnussMath.BellRings];
        Vector3 bell;
        Rect field;
        int next;

        public BullnussRings()
        {
            for (int i = 0; i < waves.Length; i++)
                waves[i] = new Wave
                {
                    Red = new BullnussBand("Sound Ring", AbilityFx.Danger, 0.55f, 0.01f * i),
                    Way = GroundMark.Sector(AbilityFx.Current, BullnussMath.GapHalf * 2f)
                };
        }

        public void Begin(Vector3 at, Rect hall)
        {
            bell = at;
            field = hall;
            next = 0;
        }

        // Before the blow: where the gap of the next ring will be.
        public void Announce(float gap, float filled)
        {
            Wave wave = waves[next];
            wave.Gap = gap;
            // a slice that ends with the ring behind it: short enough to stay in the hall
            wave.Way.ShowSector(bell + Vector3.up * (GapStrip * 0.1f * next), PowdermanMath.Turned(Vector3.forward, gap), 7f, filled);
        }

        public void Strike()
        {
            Wave wave = waves[next];
            next = (next + 1) % waves.Length;
            wave.Out = 0f;
            wave.Runs = true;
            wave.Passed.Clear();
        }

        public void Tick(float dt, float damage, GameObject source, Faction side)
        {
            foreach (Wave wave in waves)
            {
                if (!wave.Runs)
                    continue;
                float before = wave.Out;
                wave.Out += BullnussMath.RingSpeed * dt;
                wave.Red.Show(bell, Mathf.Max(0f, wave.Out - Thick), wave.Out, field, wave.Gap, BullnussMath.GapHalf);
                if (wave.Out > 8f)
                    wave.Way.Hide();
                for (int i = Health.Active.Count - 1; i >= 0; i--)
                {
                    if (i >= Health.Active.Count)
                        continue;
                    Health victim = Health.Active[i];
                    Vector3 at = victim.transform.position;
                    if (victim.gameObject == source || wave.Passed.Contains(victim) || !BullnussMath.Inside(field, at) || BossMath.FlatDistance(bell, at) > wave.Out)
                        continue;
                    wave.Passed.Add(victim);
                    // whoever ran inwards through the gap has it behind him
                    if (BullnussMath.RingHits(bell, wave.Gap, before - Thick, wave.Out, at))
                        AbilityFx.Hurt(victim, bell, damage, source, side);
                }
                if (wave.Out >= BullnussMath.RingReach)
                    Stop(wave);
            }
        }

        // What is announced but not struck yet goes away with the attack.
        public void Quiet()
        {
            foreach (Wave wave in waves)
                if (!wave.Runs)
                    wave.Way.Hide();
        }

        public void Stop()
        {
            foreach (Wave wave in waves)
                Stop(wave);
        }

        static void Stop(Wave wave)
        {
            wave.Runs = false;
            wave.Red.Hide();
            wave.Way.Hide();
        }

        public void Destroy()
        {
            foreach (Wave wave in waves)
            {
                wave.Red.Destroy();
                wave.Way.Destroy();
            }
        }
    }
}
