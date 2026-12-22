using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Enemies
{
    // Sparks along a line on the ground: first the warning over its whole length, then they run and hurt everyone once.
    // The Switchman's answer where no gate opens. They go on when he is stopped.
    public sealed class SwitchmanTrack
    {
        public const float SparkSpeed = 22f;
        const float EffectEvery = 0.05f;

        static readonly Color Iron = new Color(1f, 0.72f, 0.36f);

        readonly GroundMark lane = GroundMark.Lane(AbilityFx.Danger);
        readonly List<Health> hit = new List<Health>();
        Vector3 from, direction;
        float width, length, start, warn, gone, nextEffect, damage;

        public bool Active { get; private set; }

        public void Warn(Vector3 ground, Vector3 way, float metres, float wide, float warnSeconds, float hurt)
        {
            from = ground;
            direction = way;
            length = metres;
            width = wide;
            warn = warnSeconds;
            damage = hurt;
            start = Time.time;
            gone = 0f;
            hit.Clear();
            Active = true;
        }

        public void Tick(GameObject source, Faction side)
        {
            if (!Active)
                return;
            float age = Time.time - start;
            lane.ShowLane(from, direction, width, length, age / warn);
            if (age < warn)
                return;
            Run(Mathf.Min(length, (age - warn) * SparkSpeed), source, side);
            if (gone >= length)
                Stop();
        }

        void Run(float now, GameObject source, Faction side)
        {
            // the whole way of this frame counts, however slow the phone is
            Vector3 behind = from + direction * gone;
            for (int i = Health.Active.Count - 1; i >= 0; i--)
            {
                if (i >= Health.Active.Count)
                    continue;
                Health victim = Health.Active[i];
                if (victim.gameObject == source || hit.Contains(victim) || !BossMath.InLane(behind, direction, victim.transform.position, now - gone, width * 0.5f))
                    continue;
                if (AbilityFx.Hurt(victim, behind, damage, source, side, 6f))
                    hit.Add(victim);
            }
            if (Time.time >= nextEffect)
            {
                nextEffect = Time.time + EffectEvery;
                Vector3 head = from + direction * now + Vector3.up * 0.12f, side3 = Vector3.Cross(Vector3.up, direction) * (width * 0.3f);
                CombatFx.Arc(behind + side3 + Vector3.up * 0.12f, head + side3, Iron);
                CombatFx.Arc(behind - side3 + Vector3.up * 0.12f, head - side3, Iron);
                CombatFx.Splinters(head, DestructibleKind.Wood, Iron);
            }
            gone = now;
        }

        public void Stop()
        {
            Active = false;
            lane.Hide();
        }

        public void Destroy() => lane.Destroy();
    }
}
