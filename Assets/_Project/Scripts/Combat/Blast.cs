using System.Collections.Generic;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Combat
{
    // The numbers of every blast (grenades, vests, barrels), as plain C# so they can be tested.
    public static class BlastMath
    {
        // damage at the edge of the radius, as a share of the full damage
        public const float EdgeFactor = 0.35f;
        // bodies are thrown a little beyond the damage radius
        public const float KnockReach = 1.25f;
        // speed of the throw in the middle and at the edge (m/s); KnockbackReceiver brakes it down within ~0.4 s,
        // so the middle throws about 2 m, the edge half a meter: short and readable, never across the map
        public const float MaxThrow = 13f;
        public const float MinThrow = 3.5f;
        // a barrel or vest caught in a blast goes off this long after it, plus a little per link, so a row ripples
        public const float ChainDelay = 0.14f;
        public const float ChainStep = 0.05f;

        // Full damage in the middle, 35 % at the edge, nothing outside.
        public static float DamageAt(float distance, float damage, float radius)
        {
            if (distance > radius || radius <= 0f)
                return 0f;
            return damage * Mathf.Lerp(1f, EdgeFactor, Mathf.Clamp01(distance / radius));
        }

        // How fast a body is thrown away from the blast, 0 outside the reach.
        public static float ThrowSpeed(float distance, float radius)
        {
            float reach = radius * KnockReach;
            if (distance > reach || reach <= 0f)
                return 0f;
            return Mathf.Lerp(MaxThrow, MinThrow, Mathf.Clamp01(distance / reach));
        }

        // The direction of the throw, flat. Right in the middle there is no "away": then along fallback.
        public static Vector3 ThrowDirection(Vector3 centre, Vector3 body, Vector3 fallback)
        {
            Vector3 away = body - centre;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0004f)
                return away.normalized;
            fallback.y = 0f;
            return fallback.sqrMagnitude > 0.0001f ? fallback.normalized : Vector3.forward;
        }

        // Delay of the n-th link in a chain (0 = the first barrel set off by a blast).
        public static float ChainDelayFor(int link) => ChainDelay + ChainStep * Mathf.Clamp(link, 0, 6);

        // Camera trauma for a blast this far from the player: a big jolt close by, a rumble across the street.
        public static float ShakeFor(float distanceToPlayer, float radius)
        {
            float near = Mathf.Max(1f, radius * 1.5f);
            float far = near + 22f;
            return Mathf.Lerp(0.75f, 0.12f, Mathf.InverseLerp(near, far, distanceToPlayer));
        }
    }

    // A blast that hurts everyone around it, the player and enemies alike (barrels, vests), breaks cover and throws bodies.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Blast
    {
        static readonly List<Health> buffer = new List<Health>(64);
        static int depth;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            buffer.Clear();
            depth = 0;
        }

        // Damage for every body in the radius (no team spared), props in the radius, and the throw. Returns how many were hurt.
        public static int Explode(Vector3 at, float damage, float radius, GameObject source, Health except = null)
        {
            // a blast inside a blast (a vest that dies and goes off at once) gets its own list
            List<Health> victims = depth == 0 ? buffer : new List<Health>(Health.Active.Count);
            victims.Clear();
            for (int i = 0; i < Health.Active.Count; i++)
                victims.Add(Health.Active[i]);

            depth++;
            try
            {
                int hurt = Hurt(at, damage, radius, source, victims, except);
                Destructible.BlastAll(at, damage, radius, source);
                Throw(at, radius, victims);
                return hurt;
            }
            finally
            {
                depth--;
                if (depth == 0)
                    buffer.Clear();
            }
        }

        // The damage part, with a given list of who could be hurt (tests).
        public static int Hurt(Vector3 at, float damage, float radius, GameObject source, IReadOnlyList<Health> victims, Health except)
        {
            NoiseBus.Emit(at, NoiseBus.Explosion);
            int hurt = 0;
            float ground = Storeys.GroundAt(at, 0f);
            for (int i = 0; i < victims.Count; i++)
            {
                Health victim = victims[i];
                if (victim == null || victim == except || victim.IsDead || !Storeys.Same(ground, Storeys.Feet(victim.transform)))
                    continue;

                Vector3 offset = victim.transform.position - at;
                offset.y = 0f;
                float amount = BlastMath.DamageAt(offset.magnitude, damage, radius);
                if (amount <= 0f || Shielded(at, victim))
                    continue;

                // a team never hurts itself, so the blast counts as the other side for each victim
                Team side = victim.Team == Team.Enemy ? Team.Player : Team.Enemy;
                if (victim.TakeDamage(new DamageInfo(amount, side, victim.transform.position, source, DamageFlags.Explosive)))
                    hurt++;
            }

            return hurt;
        }

        // things lower than this are no wall: a blast reaches over crates and sandbags, that is what grenades are for
        const float WallHeight = 1.6f;
        const float HalfBody = 0.4f;
        static readonly RaycastHit[] walls = new RaycastHit[16];

        // Does a wall stand between the blast and this body? Only if it hides the whole body, a post or a tree does not. What a
        // blast breaks (Destructible) and other bodies are no shelter.
        public static bool Shielded(Vector3 at, Health body)
        {
            Vector3 end = body.transform.position, start = at;
            float ground = Storeys.GroundAt(at, 0f);
            start.y = ground + WallHeight;
            end.y = Mathf.Max(ground, Storeys.Feet(body.transform)) + WallHeight;
            Vector3 way = end - start;
            way.y = 0f;
            if (way.sqrMagnitude < 0.09f || !Walled(start, end))
                return false;
            Vector3 side = Vector3.Cross(Vector3.up, way.normalized) * HalfBody;
            return (Walled(start, start + side) || Walled(start + side, end + side)) && (Walled(start, start - side) || Walled(start - side, end - side));
        }

        static bool Walled(Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            int count = Physics.RaycastNonAlloc(from, way.normalized, walls, way.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (walls[i].collider.GetComponentInParent<Health>() == null && walls[i].collider.GetComponentInParent<Destructible>() == null)
                    return true;
            return false;
        }

        // Throws every living body in reach away from the blast (CharacterController, see KnockbackReceiver). Dodging
        // through it (invulnerable) is not thrown either.
        public static void Throw(Vector3 at, float radius, IReadOnlyList<Health> bodies)
        {
            float ground = Storeys.GroundAt(at, 0f);
            // whom it has just killed
            Characters.CharacterRagdoll.Blast(at, radius);
            for (int i = 0; i < bodies.Count; i++)
            {
                Health body = bodies[i];
                if (body == null || body.IsDead || body.IsInvulnerable || !Storeys.Same(ground, Storeys.Feet(body.transform)))
                    continue;

                Vector3 position = body.transform.position;
                Vector3 offset = position - at;
                offset.y = 0f;
                // a boss stands in the blast: it hurts him, but it does not break off what he is doing (trains and presses still throw him)
                float speed = BlastMath.ThrowSpeed(offset.magnitude, radius) * Dustline.Enemies.HitWeight.Of(body.gameObject).Blast;
                if (speed <= 0f || Shielded(at, body))
                    continue;

                KnockbackReceiver.Throw(body.gameObject, BlastMath.ThrowDirection(at, position, body.transform.forward * -1f) * speed);
            }
        }
    }
}
