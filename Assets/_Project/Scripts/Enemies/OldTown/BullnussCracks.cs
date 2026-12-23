using System.Collections.Generic;
using Dustline.Audio;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Enemies
{
    // The five cracks of the nutcracker: they lie there like a star, and a moment later the floor tears open along them,
    // from the middle outwards. Between two of them nothing happens. They end at whatever is solid.
    public sealed class BullnussCracks
    {
        const float DustEvery = 1.3f;
        static readonly Color Stone = new Color(0.7f, 0.65f, 0.58f);

        readonly GroundMark[] lanes = new GroundMark[BullnussMath.Cracks];
        readonly Vector3[] ways = new Vector3[BullnussMath.Cracks];
        readonly float[] lengths = new float[BullnussMath.Cracks];
        readonly List<Health> passed = new List<Health>();
        Vector3 ground;
        float start, nextDust;
        bool runs, torn;

        public BullnussCracks()
        {
            for (int i = 0; i < lanes.Length; i++)
                lanes[i] = GroundMark.Lane(AbilityFx.Heat);
        }

        public void Go(Vector3 from, Vector3 toPlayer, Rect field, GameObject source)
        {
            ground = from;
            start = Time.time;
            nextDust = BullnussMath.CrackFirst;
            passed.Clear();
            runs = true;
            torn = false;
            for (int i = 0; i < lanes.Length; i++)
            {
                ways[i] = BullnussMath.CrackWay(toPlayer, i);
                lengths[i] = Mathf.Min(BullnussMath.CrackLength, BullnussMath.ToEdge(field, from, ways[i], 0f), AbilityFx.FreeWay(from + Vector3.up * 0.8f, ways[i], BullnussMath.CrackLength, 0.3f) + 0.3f);
            }
        }

        public void Tick(float damage, GameObject source, Faction side)
        {
            if (!runs)
                return;
            float age = Time.time - start, front = BullnussMath.CrackFront(age);
            if (!torn && age >= BullnussMath.CrackWarn)
            {
                torn = true;
                Sfx.Play("rock_crack", ground, 1f, 0.9f);
                CombatFx.Shake(0.25f, 0.08f);
            }
            bool dust = torn && front >= nextDust;
            if (dust)
                nextDust += DustEvery;
            for (int i = 0; i < lanes.Length; i++)
            {
                if (lengths[i] < BullnussMath.CrackFirst)
                    continue;
                lanes[i].ShowLane(ground, ways[i], BullnussMath.CrackHalf * 2f, lengths[i], torn ? front / lengths[i] : 0f);
                if (dust && front <= lengths[i])
                    CombatFx.Splinters(ground + ways[i] * front + Vector3.up * 0.15f, DestructibleKind.Sandbag, Stone);
            }
            if (torn)
                Hurt(Mathf.Max(0f, front), damage, source, side);
            if (front >= BullnussMath.CrackLength)
                Stop();
        }

        void Hurt(float front, float damage, GameObject source, Faction side)
        {
            for (int n = Health.Active.Count - 1; n >= 0; n--)
            {
                if (n >= Health.Active.Count)
                    continue;
                Health victim = Health.Active[n];
                if (victim.gameObject == source || passed.Contains(victim))
                    continue;
                Vector3 to = victim.transform.position - ground;
                to.y = 0f;
                for (int i = 0; i < ways.Length; i++)
                {
                    float along = Vector3.Dot(to, ways[i]);
                    // only where it tears just now, not where it has been
                    if (along < front - 1.6f || along > Mathf.Min(front, lengths[i]) || (to - ways[i] * along).magnitude > BullnussMath.CrackHalf)
                        continue;
                    if (AbilityFx.Hurt(victim, ground, damage, source, side))
                        passed.Add(victim);
                    break;
                }
            }
        }

        public void Stop()
        {
            runs = false;
            foreach (GroundMark lane in lanes)
                lane.Hide();
        }

        public void Destroy()
        {
            foreach (GroundMark lane in lanes)
                lane.Destroy();
        }
    }
}
