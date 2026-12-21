using System.Collections.Generic;
using Dustline.Combat;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Overseer: his people around him take less damage as long as he stands (a pale ring under each of them, a wide
    // one around him), and he whistles the neighbourhood together. Killed during the whistle, nobody comes.
    public class OverseerAura : EnemyAbility
    {
        public const float Radius = 10f;
        public const float WardFactor = 0.75f;
        const float WardEvery = 0.4f;
        const float WhistleSeconds = 0.8f;
        const float WhistleEvery = 22f;
        const float WhistleRadius = 26f;

        GroundMark aura;
        float nextWard, whistleEnd, nextWhistle = float.PositiveInfinity;

        protected override bool Act(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
            if (float.IsPositiveInfinity(nextWhistle))
                nextWhistle = now + 1.5f;

            aura ??= Keep(GroundMark.Disc(AbilityFx.Order));
            aura.ShowDisc(AbilityFx.GroundUnder(transform), Radius, 0f);
            if (now >= nextWard)
            {
                nextWard = now + WardEvery;
                WardMates();
            }

            if (!Busy)
            {
                if (now < nextWhistle || !AbilityFx.OnScreen(transform.position))
                    return false;
                Busy = true;
                whistleEnd = now + WhistleSeconds;
                Flash?.Flash(AbilityFx.Order, WhistleSeconds);
                AbilityFx.Shout(Self, "FWEEEET!", AbilityFx.Order);
            }

            Hold(target.transform.position, 1f, dt);
            if (now >= whistleEnd)
            {
                Busy = false;
                nextWhistle = now + WhistleEvery;
                NoiseBus.Emit(transform.position, WhistleRadius);
            }
            return true;
        }

        void WardMates()
        {
            IReadOnlyList<RangedEnemy> all = RangedEnemy.Active;
            Vector3 here = transform.position;
            for (int i = 0; i < all.Count; i++)
            {
                RangedEnemy mate = all[i];
                if (mate == Self || mate.Health.IsDead || mate.Faction != Self.Faction || mate.Definition == null || mate.Definition.Rank == EnemyRank.Boss
                    || BossMath.FlatDistance(here, mate.transform.position) > Radius || !Storeys.SameFeet(transform, mate.transform))
                    continue;
                if (!mate.TryGetComponent(out OverseerWard ward))
                    ward = mate.gameObject.AddComponent<OverseerWard>();
                ward.Hold(WardEvery * 2f);
            }
        }

        protected override void Update()
        {
            base.Update();
            if (!Fighting && aura != null && aura.Visible)
                aura.Hide();
        }

        protected override void Interrupt() => nextWhistle = Time.time + 4f;
    }

    // On an enemy next to an Overseer. Two Overseers do not add up.
    public sealed class OverseerWard : MonoBehaviour, IDamageModifier
    {
        Transform ring;
        float until;

        public void Hold(float seconds)
        {
            until = Time.time + seconds;
            enabled = true;
            if (ring == null)
                ring = EnemyAccents.Ring(transform, 0.62f, 0.18f, AbilityFx.Order);
            ring.gameObject.SetActive(true);
        }

        public float DamageFactor(in DamageInfo info) => Time.time < until ? OverseerAura.WardFactor : 1f;

        void Update()
        {
            if (Time.time < until && TryGetComponent(out Health health) && !health.IsDead)
                return;
            until = 0f;
            enabled = false;
            if (ring != null)
                ring.gameObject.SetActive(false);
        }
    }
}
