using Dustline.Fx;
using UnityEngine;

namespace Dustline.Combat
{
    // A bullet. It moves in a straight line and sweeps a sphere each frame, so it cannot tunnel through targets.
    // No collider or rigidbody is needed on the prefab.
    public class Projectile : MonoBehaviour
    {
        const int HitBufferSize = 16;
        static readonly RaycastHit[] hitBuffer = new RaycastHit[HitBufferSize];

        [SerializeField, Min(0.01f)] float radius = 0.15f;

        Team team;
        float damage;
        float speed;
        float remainingDistance;
        Vector3 direction;
        GameObject source;
        TracerVisual tracer;
        bool launched;
        int pierceLeft;
        DamageFlags flags;
        // the shooter's faction: a scavenger's bullet hits raiders (Factions), not its own kind
        Faction faction;
        readonly System.Collections.Generic.List<Health> alreadyHit = new System.Collections.Generic.List<Health>(2);

        // Fires when this bullet hurt someone.
        public event System.Action<Health> HitTarget;

        // Creates a projectile for the weapon. Returns null if the weapon has no projectile prefab.
        public static Projectile Spawn(WeaponDefinition weapon, Team team, Vector3 origin, Vector3 direction, GameObject source, float damageScale = 1f,
            Faction faction = Faction.None)
        {
            if (weapon == null || weapon.ProjectilePrefab == null || direction.sqrMagnitude < 0.0001f)
                return null;

            Projectile projectile = Instantiate(weapon.ProjectilePrefab, origin, Quaternion.LookRotation(direction, Vector3.up));
            projectile.Launch(team, weapon.Damage * damageScale, direction.normalized, weapon.ProjectileSpeed, weapon.Range * 1.5f, source);
            projectile.pierceLeft = weapon.Pierce;
            projectile.faction = faction;
            projectile.flags = weapon.Pierce > 0 ? DamageFlags.Piercing : DamageFlags.None;
            if (weapon.HasBeam)
                CombatFx.AttachTracer(projectile, team, weapon.Damage * damageScale, weapon.ProjectileSpeed, direction.normalized, weapon.BeamColor);
            return projectile;
        }

        public void Launch(Team ownerTeam, float hitDamage, Vector3 travelDirection, float travelSpeed, float maxDistance, GameObject shooter)
        {
            team = ownerTeam;
            damage = hitDamage;
            direction = travelDirection;
            speed = travelSpeed;
            remainingDistance = maxDistance;
            source = shooter;
            launched = true;
            CombatFx.AttachTracer(this, ownerTeam, hitDamage, travelSpeed, travelDirection);
            tracer = GetComponent<TracerVisual>();
        }

        void Update()
        {
            if (!launched)
                return;

            float step = Mathf.Min(speed * Time.deltaTime, remainingDistance);
            if (step <= 0f)
            {
                End();
                return;
            }

            Vector3 origin = transform.position;
            int count = Physics.SphereCastNonAlloc(origin, radius, direction, hitBuffer, step, ~0, QueryTriggerInteraction.Ignore);

            float nearest = float.MaxValue;
            int nearestIndex = -1;
            Health nearestHealth = null;

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hitBuffer[i];
                if (hit.distance >= nearest)
                    continue;

                Health target = hit.collider.GetComponentInParent<Health>();
                if (target != null && (!Factions.CanHurt(team, faction, target.Team, target.Faction) || target.IsDead || alreadyHit.Contains(target)))
                    continue;

                nearest = hit.distance;
                nearestIndex = i;
                nearestHealth = target;
            }

            if (nearestIndex >= 0)
            {
                RaycastHit hit = hitBuffer[nearestIndex];
                bool applied = false;
                if (nearestHealth != null)
                    applied = nearestHealth.TakeDamage(new DamageInfo(damage, team, hit.point, source, flags, faction));
                else if (hit.collider.GetComponentInParent<Destructible>() is Destructible prop)
                    prop.TakeDamage(new DamageInfo(damage, team, hit.point, source, flags, faction));
                if (applied)
                    HitTarget?.Invoke(nearestHealth);

                // The effects need the result: damaged (numbers, shove), killed (burst), or ignored (a dodge: sparks only).
                CombatFx.Impact(hit.point, hit.normal, direction, team, damage, applied ? nearestHealth : null, applied && nearestHealth.IsDead);

                // a piercing shot flies on through the body (never through a wall)
                if (nearestHealth != null && pierceLeft > 0)
                {
                    pierceLeft--;
                    alreadyHit.Add(nearestHealth);
                    return;
                }

                transform.position = origin + direction * hit.distance;
                End();
                return;
            }

            transform.position = origin + direction * step;
            remainingDistance -= step;
            if (remainingDistance <= 0f)
                End();
        }

        // Removes the bullet; its trail stays behind for a moment and fades.
        void End()
        {
            launched = false;
            if (tracer != null)
                tracer.Detach();
            Destroy(gameObject);
        }
    }
}
