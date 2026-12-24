using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Camp Chief leads the guards of a camp. His war cry is announced with a ring: whoever stands next to him then is
    // thrown back, and his people walk and shoot faster for a few seconds. When he falls they lose heart for a moment.
    public class ChiefAbility : EnemyAbility
    {
        [SerializeField, Min(1f)] float every = 13f;
        [SerializeField, Min(0.1f)] float windup = 1.1f;
        [SerializeField, Min(0.5f)] float shoveRadius = 3.2f;
        [SerializeField, Min(0f)] float shoveDamage = 12f;

        public const float Hears = 11f;
        public const float CryPace = 1.25f, CrySeconds = 6f;
        public const float FearPace = 0.6f, FearSeconds = 4f;
        const float Shove = 7f;

        GroundMark mark;
        float cryAt, next = float.PositiveInfinity;

        protected override bool Act(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
            if (float.IsPositiveInfinity(next))
                next = now + 2f;

            if (!Busy)
            {
                if (now < next || !AbilityFx.OnScreen(transform.position) || distance > shoveRadius && !HasMates() || !AbilityFx.TryStartArea())
                    return false;
                Busy = true;
                cryAt = now + windup;
                mark ??= Keep(GroundMark.Disc(AbilityFx.Danger));
                Flash?.Flash(AbilityFx.Danger, windup);
                AbilityFx.Shout(Self, "MY CAMP! MY RULES!", AbilityFx.Danger);
            }

            Hold(target.transform.position, 0.5f, dt);
            Vector3 ground = AbilityFx.GroundUnder(transform);
            mark.ShowDisc(ground, shoveRadius, 1f - (cryAt - now) / windup);
            if (now < cryAt)
                return true;

            Busy = false;
            mark.Hide();
            next = now + every;
            AbilityFx.HurtCircle(ground, shoveRadius, shoveDamage, gameObject, Self.Faction, Shove);
            CombatFx.Shock(ground, shoveRadius);
            CombatFx.Shake(0.25f);
            Tell(CryPace, CrySeconds, AbilityFx.Heat);
            return true;
        }

        bool HasMates()
        {
            IReadOnlyList<RangedEnemy> all = RangedEnemy.Active;
            for (int i = 0; i < all.Count; i++)
                if (Listens(all[i]) && all[i].IsEngaged)
                    return true;
            return false;
        }

        bool Listens(RangedEnemy mate) => mate != Self && !mate.Health.IsDead && mate.Faction == Self.Faction && mate.Definition != null && mate.Definition.Rank != EnemyRank.Boss
                                          && BossMath.FlatDistance(transform.position, mate.transform.position) <= Hears && Storeys.SameFeet(transform, mate.transform);

        void Tell(float pace, float seconds, Color color)
        {
            IReadOnlyList<RangedEnemy> all = RangedEnemy.Active;
            for (int i = 0; i < all.Count; i++)
            {
                if (!Listens(all[i]))
                    continue;
                if (!all[i].TryGetComponent(out ChiefsWord word))
                    word = all[i].gameObject.AddComponent<ChiefsWord>();
                word.Hold(pace, seconds, color);
            }
        }

        protected override void Interrupt() => next = Time.time + 3f;

        protected override void Dead() => Tell(FearPace, FearSeconds, new Color(0.55f, 0.6f, 0.7f));
    }

    // On an enemy that heard its chief: faster or slower for a while, with a ring at its feet, then as before.
    public sealed class ChiefsWord : MonoBehaviour
    {
        RangedEnemy self;
        Transform cry, fear;
        float until;

        public void Hold(float pace, float seconds, Color color)
        {
            if (self == null && !TryGetComponent(out self))
                return;
            until = Time.time + seconds;
            enabled = true;
            self.MovePace = self.WeaponPace = pace;
            bool brave = pace > 1f;
            if (brave && cry == null)
                cry = EnemyAccents.Ring(transform, 0.66f, 0.18f, color);
            if (!brave && fear == null)
                fear = EnemyAccents.Ring(transform, 0.66f, 0.18f, color);
            Show(cry, brave);
            Show(fear, !brave);
        }

        static void Show(Transform ring, bool on)
        {
            if (ring != null)
                ring.gameObject.SetActive(on);
        }

        void Update()
        {
            if (Time.time < until && !self.Health.IsDead)
                return;
            self.MovePace = self.WeaponPace = 1f;
            Show(cry, false);
            Show(fear, false);
            enabled = false;
        }
    }
}
