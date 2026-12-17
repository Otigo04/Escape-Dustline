using Dustline.Combat;
using UnityEngine;

namespace Dustline.Player
{
    // Auto-aim weapon: shoots at the nearest living enemy in range, no aiming input needed (GDD).
    // Does not fire while dodging. Line of sight is not checked yet, the slice map has no walls.
    [RequireComponent(typeof(Health))]
    public class PlayerWeapon : MonoBehaviour
    {
        [SerializeField] WeaponDefinition weapon;
        [SerializeField] float muzzleHeight = 0.3f;
        [SerializeField] float muzzleForward = 0.6f;

        Health health;
        DodgeAbility dodge;
        float nextFireTime;

        public WeaponDefinition Weapon => weapon;

        // The enemy the weapon is currently aiming at, or null.
        public Health Target { get; private set; }

        void Awake()
        {
            health = GetComponent<Health>();
            dodge = GetComponent<DodgeAbility>();
        }

        void OnDisable() => Target = null;

        void Update()
        {
            if (weapon == null || health.IsDead)
            {
                Target = null;
                return;
            }

            Target = FindTarget();
            if (Target == null)
                return;

            if (dodge != null && dodge.IsDodging)
                return;

            if (Time.time < nextFireTime)
                return;

            Fire(Target);
            nextFireTime = Time.time + weapon.FireInterval;
        }

        Health FindTarget()
        {
            Health best = null;
            float bestSqr = weapon.Range * weapon.Range;
            Vector3 position = transform.position;

            var all = Health.Active;
            for (int i = 0; i < all.Count; i++)
            {
                Health candidate = all[i];
                if (candidate.Team == health.Team || candidate.IsDead)
                    continue;

                Vector3 offset = candidate.transform.position - position;
                offset.y = 0f;
                float sqr = offset.sqrMagnitude;
                if (sqr > bestSqr)
                    continue;

                bestSqr = sqr;
                best = candidate;
            }

            return best;
        }

        void Fire(Health target)
        {
            Vector3 toTarget = target.transform.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude < 0.0001f)
                return;

            Vector3 direction = toTarget.normalized;
            float spread = Random.Range(-weapon.SpreadDegrees, weapon.SpreadDegrees) * 0.5f;
            direction = Quaternion.AngleAxis(spread, Vector3.up) * direction;

            Vector3 origin = transform.position + Vector3.up * muzzleHeight + direction * muzzleForward;
            Projectile.Spawn(weapon, health.Team, origin, direction, gameObject);
        }
    }
}
