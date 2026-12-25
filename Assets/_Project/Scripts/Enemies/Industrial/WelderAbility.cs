using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Welder walks up and burns a cone in front of him: the cone is shown before the flame comes, then he only turns
    // slowly, so stepping to the side works. The gas bottle on his back takes more damage and goes off when he falls,
    // a moment later and with a ring.
    public class WelderAbility : EnemyAbility, IDamageModifier, IKillCreditRelay
    {
        [SerializeField, Min(1f)] float range = 5f;
        [SerializeField, Min(1f)] float damagePerSecond = 16f;
        [SerializeField, Range(5f, 120f)] float cone = 35f;
        [SerializeField, Min(0.1f)] float warnSeconds = 0.6f;
        [SerializeField, Min(0.1f)] float burnSeconds = 2f;
        [SerializeField, Min(0.1f)] float restSeconds = 1.3f;
        [SerializeField, Min(1f)] float backFactor = 1.6f;
        [SerializeField, Min(0f)] float blastDamage = 25f;
        [SerializeField, Min(0.5f)] float blastRadius = 3f;

        const float TickSeconds = 0.25f;
        const float BlastDelay = 0.8f;

        GroundMark mark, blastMark;
        ParticleSystem flame;
        float warnEnd, burnEnd, nextStart, nextTick;
        float blastAt = float.PositiveInfinity;

        public bool CreditsPlayer { get; private set; }
        public Health Creditor { get; private set; }

        public float DamageFactor(in DamageInfo info)
        {
            Vector3 from = info.Source != null ? info.Source.transform.position : info.HitPoint;
            return ShieldPlate.FactorFor(transform.forward, from - transform.position, info.Flags & ~DamageFlags.Piercing, 0f, 1f, 55f, backFactor);
        }

        protected override bool Act(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
            if (!Busy)
            {
                if (now < nextStart || distance > range * 0.85f || !clearShot || !AbilityFx.OnScreen(transform.position))
                    return false;
                Busy = true;
                warnEnd = now + warnSeconds;
                burnEnd = warnEnd + burnSeconds;
                nextTick = warnEnd;
                mark ??= Keep(GroundMark.Sector(AbilityFx.Heat, cone));
                if (flame == null)
                    BuildFlame();
                Flash?.Flash(AbilityFx.Heat, warnSeconds);
            }

            // slow while it burns, so the way out is always to the side or back
            Hold(target.transform.position, now < warnEnd ? 0.5f : 0.16f, dt);
            mark.ShowSector(AbilityFx.GroundUnder(transform), transform.forward, range, 1f - (warnEnd - now) / warnSeconds);
            if (now < warnEnd)
                return true;

            if (!flame.isEmitting)
                flame.Play();
            if (now >= nextTick)
            {
                nextTick += TickSeconds;
                Burn();
            }
            if (now >= burnEnd)
            {
                nextStart = now + restSeconds;
                Break();
            }
            return true;
        }

        void Burn()
        {
            Vector3 ground = AbilityFx.GroundUnder(transform);
            for (int i = Health.Active.Count - 1; i >= 0; i--)
            {
                if (i >= Health.Active.Count)
                    continue;
                Health victim = Health.Active[i];
                Vector3 at = victim.transform.position;
                if (victim != Body && BossMath.InSector(transform.position, transform.forward, at, range, cone) && Self.ClearShotTo(at))
                    AbilityFx.Hurt(victim, ground, damagePerSecond * TickSeconds, gameObject, Self.Faction);
            }
        }

        void BuildFlame()
        {
            flame = AbilityFx.Puffs("Flame", transform, true, new Color(1f, 0.55f, 0.18f, 0.8f), 1.1f, 0.42f, 45f, 26);
            flame.transform.localPosition = new Vector3(0.15f, 0.2f, 0.6f);
            ParticleSystem.MainModule main = flame.main;
            main.startSpeed = range / 0.42f;
            ParticleSystem.ShapeModule shape = flame.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = cone * 0.4f;
            shape.radius = 0.05f;
        }

        protected override void Interrupt()
        {
            if (flame != null)
                flame.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        protected override void Dead()
        {
            CreditsPlayer = KillCredit.IsPlayerKill(Body.LastDamage);
            Creditor = KillCredit.Killer(Body.LastDamage);
            blastAt = Time.time + BlastDelay;
            blastMark = Keep(GroundMark.Disc(AbilityFx.Danger));
        }

        protected override void Update()
        {
            base.Update();
            if (float.IsPositiveInfinity(blastAt))
                return;

            Vector3 ground = AbilityFx.GroundUnder(transform);
            blastMark.ShowDisc(ground, blastRadius, 1f - (blastAt - Time.time) / BlastDelay);
            if (Time.time < blastAt)
                return;

            blastAt = float.PositiveInfinity;
            blastMark.Hide();
            Transform bottle = TryGetComponent(out IndustrialGear gear) ? gear.Find("Gas Tank") : null;
            if (bottle != null)
                bottle.gameObject.SetActive(false);
            Blast.Explode(transform.position, blastDamage, blastRadius, gameObject, Body);
            Fx.CombatFx.Explosion(ground + Vector3.up * 0.3f, blastRadius);
        }
    }
}
