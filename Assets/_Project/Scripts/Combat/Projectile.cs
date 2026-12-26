using System.Collections.Generic;
using Dustline.Fx;
using Dustline.World;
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

        // the weapon if a hit does more than damage (fire, lightning, blast), else null; and the scale of its damage
        WeaponDefinition special;
        // what fired it, for the kill (weapon mastery)
        WeaponDefinition weapon;
        float scale = 1f;
        AmmoTier round;

        // Fires when this bullet hurt someone.
        public event System.Action<Health> HitTarget;

        // Creates a projectile for the weapon. Returns null if the weapon has no projectile prefab.
        public static Projectile Spawn(WeaponDefinition weapon, Team team, Vector3 origin, Vector3 direction, GameObject source, float damageScale = 1f,
            Faction faction = Faction.None, float rangeScale = 1f, AmmoTier round = AmmoTier.Plain)
        {
            if (weapon == null || weapon.ProjectilePrefab == null || direction.sqrMagnitude < 0.0001f)
                return null;

            Projectile projectile = Instantiate(weapon.ProjectilePrefab, origin, Quaternion.LookRotation(direction, Vector3.up));
            projectile.Launch(team, weapon.Damage * damageScale, direction.normalized, weapon.ProjectileSpeed, weapon.Range * rangeScale * 1.5f, source);
            projectile.weapon = weapon;
            projectile.pierceLeft = weapon.Pierce;
            projectile.faction = faction;
            projectile.flags = DamageFlags.Shown | (weapon.Pierce > 0 ? DamageFlags.Piercing : DamageFlags.None);
            if (weapon.BurnDamage > 0f || weapon.ChainTargets > 0 || weapon.BlastRadius > 0f)
                projectile.special = weapon;
            projectile.scale = damageScale;
            projectile.round = round;
            if (weapon.HasBeam)
                CombatFx.AttachTracer(projectile, team, weapon.Damage * damageScale, weapon.ProjectileSpeed, direction.normalized, weapon.BeamColor);
            return projectile;
        }

        // Where a shot may start: the muzzle, or in front of the wall when the gun of somebody close to it reaches through.
        // body: anywhere on the axis of the shooter.
        public static Vector3 ClearMuzzle(Vector3 body, Vector3 muzzle)
        {
            const float Radius = 0.15f, Skin = 0.02f;
            var from = new Vector3(body.x, muzzle.y, body.z);
            Vector3 way = muzzle - from;
            float length = way.magnitude;
            if (length < 0.01f)
                return muzzle;
            way /= length;
            // only a wall that is really between them: over low cover the gun reaches out freely
            if (!Solid(Physics.RaycastNonAlloc(from, way, hitBuffer, length, ~0, QueryTriggerInteraction.Ignore)))
                return muzzle;
            int count = Physics.SphereCastNonAlloc(from, Radius, way, hitBuffer, length, ~0, QueryTriggerInteraction.Ignore);
            float free = length;
            for (int i = 0; i < count; i++)
                // zero: he stands in it (the bucket of the ropeway)
                if (hitBuffer[i].distance > 0f && hitBuffer[i].distance < free && hitBuffer[i].collider.GetComponentInParent<Health>() == null)
                    free = Mathf.Max(0f, hitBuffer[i].distance - Skin);
            return from + way * free;
        }

        static bool Solid(int count)
        {
            for (int i = 0; i < count; i++)
                if (hitBuffer[i].collider.GetComponentInParent<Health>() == null)
                    return true;
            return false;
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
                // a sweep that starts inside something has no hit point (it says 0, 0, 0)
                Vector3 point = hit.distance > 0f ? hit.point : origin;
                bool applied = false;
                if (nearestHealth != null)
                    applied = nearestHealth.TakeDamage(new DamageInfo(damage, team, point, source, flags, faction, weapon, round));
                else if (hit.collider.GetComponentInParent<Destructible>() is Destructible prop)
                    prop.TakeDamage(new DamageInfo(damage, team, point, source, flags, faction, weapon, round));
                if (applied)
                    HitTarget?.Invoke(nearestHealth);

                // The effects need the result: damaged (numbers, shove), killed (burst), or ignored (a dodge: sparks only).
                bool killed = applied && nearestHealth.IsDead;
                if (special != null && special.IsFlame && !killed)
                    CombatFx.Flame(point, 1.2f);
                else
                    CombatFx.Impact(point, hit.normal, direction, team, damage, applied ? nearestHealth : null, killed);
                if (special != null)
                    Special(applied ? nearestHealth : null, point);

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
            {
                // a shell goes off at the end of its way, too
                if (special != null && special.BlastRadius > 0f)
                    Detonate(null, transform.position);
                End();
            }
        }

        // ----- Fire, lightning and blast (weapons that set them; all others never get here) -----

        void Special(Health victim, Vector3 point)
        {
            if (victim != null && special.BurnDamage > 0f)
                BurnStatus.Apply(victim, special.BurnDamage * scale, special.BurnSeconds, team, source, faction, weapon);
            if (victim != null && special.ChainTargets > 0)
                Chain(victim);
            if (special.BlastRadius > 0f)
                Detonate(victim, point);
        }

        // Everyone this shot may hurt, except the body it hit.
        List<Health> Hostile(Health except)
        {
            var list = new List<Health>();
            foreach (Health other in Health.Active)
                if (other != null && other != except && !other.IsDead && Factions.CanHurt(team, faction, other.Team, other.Faction))
                    list.Add(other);
            return list;
        }

        void Chain(Health first)
        {
            Vector3 from = first.transform.position;
            List<Health> near = Hostile(first);
            // lightning does not jump through walls
            near.RemoveAll(h => (h.transform.position - from).sqrMagnitude > 4f * special.ChainRange * special.ChainRange || Walled(from, h));
            var next = new List<Health>(special.ChainTargets);
            ChainHit.Pick(from, near, first, special.ChainTargets, special.ChainRange, next);
            foreach (Health other in next)
            {
                Vector3 at = other.transform.position;
                CombatFx.Arc(from, at, special.BeamColor);
                float amount = damage * special.ChainFactor;
                if (!other.TakeDamage(new DamageInfo(amount, team, at, source, flags, faction, weapon, round)))
                    continue;
                CombatFx.Impact(at, from - at, at - from, team, amount, other, other.IsDead);
                HitTarget?.Invoke(other);
            }
        }

        static bool Walled(Vector3 from, Health to)
        {
            int count = Physics.RaycastNonAlloc(from, to.transform.position - from, hitBuffer, Vector3.Distance(from, to.transform.position), ~0, QueryTriggerInteraction.Ignore);
            return Solid(count);
        }

        // The shell bursts: full damage in the middle, less at the edge. The body it hit already took the full damage.
        void Detonate(Health struck, Vector3 at)
        {
            NoiseBus.Emit(at, NoiseBus.Explosion);
            List<Health> near = Hostile(struck);
            near.RemoveAll(h => !Storeys.Same(at, h.transform.position));
            foreach (Health other in near)
            {
                Vector3 offset = other.transform.position - at;
                offset.y = 0f;
                float amount = BlastMath.DamageAt(offset.magnitude, damage, special.BlastRadius);
                if (amount > 0f && !Blast.Shielded(at, other) && other.TakeDamage(new DamageInfo(amount, team, other.transform.position, source, DamageFlags.Explosive | DamageFlags.Shown, faction, weapon, round)))
                    HitTarget?.Invoke(other);
            }

            Destructible.BlastAll(at, damage, special.BlastRadius, source);
            Blast.Throw(at, special.BlastRadius, near);
            CombatFx.Explosion(at, special.BlastRadius);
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
