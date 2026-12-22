using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;
using Mark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // Fire in the hole: a chain of eight charges runs along the terrace, one after the other, each of them red before it goes
    // off. Behind the last one a seam of gold is left in the wall, with good loot before it.
    public sealed class FireInTheHole
    {
        public const float WarnSeconds = 1.5f, Seconds = 20f, Radius = 3.4f;
        const float Damage = 60f, Throw = 10f;

        readonly Transform root;
        readonly HazardZone hand;
        Mark mark;
        Transform[] charges;
        int next;
        float t;
        bool seam;

        public bool Running { get; private set; }
        public Vector3 Place => QuarryLayout.ChargeChain[Mathf.Min(next, QuarryLayout.ChargeChain.Length - 1)];

        // when charge i goes off
        public static float At(int charge) => WarnSeconds + charge * (Seconds - WarnSeconds) / (QuarryLayout.ChargeChain.Length - 1);

        public FireInTheHole(Transform parent)
        {
            root = QuarryModels.Empty("Fire in the Hole", parent, Vector3.zero);
            hand = QuarryModels.Hand(root, "Chain");
        }

        public void Begin()
        {
            t = 0f;
            next = 0;
            Running = true;
            if (mark == null)
                mark = Mark.Disc(QuarryModels.Red);
            charges = new Transform[QuarryLayout.ChargeChain.Length];
            for (int i = 0; i < charges.Length; i++)
            {
                Vector3 at = QuarryLayout.ChargeChain[i];
                charges[i] = QuarryModels.Make(QuarryContent.Charge, root, at + Vector3.up * 0.2f, 180f);
                if (charges[i] == null)
                    charges[i] = HazardParts.Box(root, "Charge", at + Vector3.up * 0.3f, new Vector3(0.35f, 0.6f, 0.35f), HazardParts.Red).transform;
            }
            Audio.Sfx.PlayFlat(QuarrySounds.Horn, 0.4f + 0.6f * QuarryModels.Near(QuarryLayout.ChargeChain[0], 90f));
        }

        public void Tick(float dt, EventLoot loot)
        {
            t += dt;
            float left = At(next) - t;
            if (left > 0f)
            {
                if (left < WarnSeconds)
                    mark.ShowDisc(QuarryLayout.ChargeChain[next], Radius, 1f - left / WarnSeconds);
                return;
            }
            mark.Hide();
            Bang(next);
            if (++next < charges.Length)
                return;
            Running = false;
            Uncover(loot);
        }

        void Bang(int i)
        {
            Vector3 at = QuarryLayout.ChargeChain[i];
            if (charges[i] != null)
                Object.Destroy(charges[i].gameObject);
            CombatFx.BigExplosion(at + Vector3.up * 0.6f, 3f, true);
            CombatFx.Shake(0.4f * QuarryModels.Near(at, 30f));
            QuarryPuffs.Burst(at, 1.6f, QuarryPuffs.Dust, 10, 1.6f);
            QuarryPuffs.Cloud(at + Vector3.up, 2f, QuarryPuffs.Dust, 2, 3f);
            Audio.Sfx.Play(QuarrySounds.Bang, at, 0.7f);
            NoiseBus.Emit(at, NoiseBus.Explosion);
            var bodies = Health.Active;
            for (int n = bodies.Count - 1; n >= 0; n--)
            {
                if (n >= bodies.Count)
                    continue;
                Health body = bodies[n];
                if (body == null || body.IsDead || !World.Storeys.Same(QuarryModels.Feet(body), at.y))
                    continue;
                Vector3 d = body.transform.position - at;
                d.y = 0f;
                if (d.sqrMagnitude > Radius * Radius || !hand.Strike(body, Damage) || body == null || body.IsDead)
                    continue;
                if (!QuarryModels.IsBoss(body))
                    KnockbackReceiver.Throw(body.gameObject, BlastMath.ThrowDirection(at, body.transform.position, Vector3.back) * Throw);
            }
            Destructible.BlastAll(at + Vector3.up * 0.2f, Damage, Radius, hand.gameObject);
        }

        // The seam stays once it is there.
        void Uncover(EventLoot loot)
        {
            if (seam)
                return;
            seam = true;
            Vector3 at = QuarryLayout.ChainSeam;
            for (int i = 0; i < 7; i++)
            {
                Transform block = HazardParts.Box(root, "Gold", Vector3.zero, new Vector3(0.9f, 0.5f + i % 3 * 0.25f, 0.6f), QuarryModels.Gold, i % 2 == 0).transform;
                block.SetPositionAndRotation(at + new Vector3((i - 3) * 0.62f, 0.5f + i * 5 % 4 * 0.55f, 0.35f), Quaternion.Euler(i * 23f, i * 41f, i * 17f));
            }
            var front = new Vector3(at.x, at.y, at.z - 1.8f);
            loot.Make(EventLoot.Weapons, front + Vector3.left * 1.1f, Quaternion.Euler(0f, 190f, 0f), null);
            loot.Make(EventLoot.Crate, front + Vector3.right * 1.1f, Quaternion.Euler(0f, 165f, 0f), null);
            CombatFx.Sparkle(front + Vector3.up);
        }

        public void Destroy()
        {
            mark?.Destroy();
            mark = null;
        }
    }
}
