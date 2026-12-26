using System.Collections.Generic;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Combat
{
    // A thrown grenade: flies an arc to the target, lies there until the fuse runs out, then hurts everyone of the other
    // team around it (and the hostile faction, Factions), breaks cover, sets off barrels and throws bodies. A ring on the
    // ground shows where it will go off, so it can be avoided.
    public class Grenade : MonoBehaviour
    {
        GrenadeDefinition definition;
        Team team;
        GameObject source;
        Faction faction;
        Vector3 from, to;
        float age;
        // 0: thrown by a friend, whose own device does the damage
        float harm = 1f;
        LineRenderer ring;
        Transform body;

        // Every grenade thrown on this device (co-op tells the others).
        public static event System.Action<GrenadeDefinition, Team, Vector3, Vector3, GameObject, Faction> Thrown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Thrown = null;

        // Fires for every victim of this grenade (statistics).
        public event System.Action<Health> Hit;

        public static Grenade Throw(GrenadeDefinition definition, Team team, Vector3 from, Vector3 to, GameObject source, Faction faction = Faction.None)
        {
            Grenade grenade = Fly(definition, team, from, to, source, faction);
            if (grenade != null)
                Thrown?.Invoke(definition, team, from, to, source, faction);
            return grenade;
        }

        // The one a friend, or an enemy on the device of the host, has thrown.
        public static Grenade ThrowAsTold(GrenadeDefinition definition, Team team, Vector3 from, Vector3 to, GameObject source, Faction faction)
        {
            Grenade grenade = Fly(definition, team, from, to, source, faction);
            if (grenade != null && team == Team.Player)
                grenade.harm = 0f;
            return grenade;
        }

        static Grenade Fly(GrenadeDefinition definition, Team team, Vector3 from, Vector3 to, GameObject source, Faction faction)
        {
            if (definition == null)
                return null;

            var go = new GameObject("Grenade");
            go.transform.position = from;
            var grenade = go.AddComponent<Grenade>();
            grenade.definition = definition;
            grenade.team = team;
            grenade.source = source;
            grenade.faction = faction;
            grenade.from = from;
            grenade.to = Landing(to);
            if (!FliesFree(from, grenade.to, out Vector3 stop))
                grenade.to = Landing(stop);
            grenade.Build();
            return grenade;
        }

        // how high the arc is over the straight line
        static float Rise(float t) => 4f * 1.6f * t * (1f - t);

        static readonly RaycastHit[] hits = new RaycastHit[16];

        // Does the arc get there, over fences and cover, without going through a wall? Else stop is the place in front of the
        // wall. Floors, ceilings and bodies do not count.
        public static bool FliesFree(Vector3 from, Vector3 to, out Vector3 stop)
        {
            const int Steps = 12;
            const float Back = 0.35f;
            stop = to;
            Vector3 last = from;
            for (int i = 1; i <= Steps; i++)
            {
                float t = i / (float)Steps;
                Vector3 next = Vector3.Lerp(from, to, t);
                next.y += Rise(t);
                Vector3 way = next - last;
                float length = way.magnitude, nearest = float.MaxValue;
                if (length < 0.001f)
                    continue;
                int count = Physics.RaycastNonAlloc(last, way / length, hits, length, ~0, QueryTriggerInteraction.Ignore);
                for (int k = 0; k < count; k++)
                {
                    if (hits[k].distance >= nearest || Mathf.Abs(hits[k].normal.y) > 0.5f || hits[k].collider.GetComponentInParent<Health>() != null)
                        continue;
                    nearest = hits[k].distance;
                    stop = hits[k].point;
                }

                if (nearest < float.MaxValue)
                {
                    var flat = new Vector3(stop.x - from.x, 0f, stop.z - from.z);
                    float far = Mathf.Max(0f, flat.magnitude - Back);
                    // Landing looks for the ground from here on maps with storeys
                    float height = Storeys.Active ? stop.y : to.y;
                    stop = from + flat.normalized * far;
                    stop.y = height;
                    return false;
                }

                last = next;
            }

            return true;
        }

        // Where it comes down: over the edge of a gallery that is the hall below. Unchanged on flat maps.
        static Vector3 Landing(Vector3 to)
        {
            if (Storeys.Active)
                to.y = Storeys.GroundAt(to, 0f) + Storeys.CentreHeight;
            return to;
        }

        // Heights of the warning ring and of the blast, over the ground below the target.
        public static float RingHeight(Vector3 to) => Storeys.GroundAt(to, 0f) + 0.07f;
        public static float BlastHeight(Vector3 to) => Storeys.GroundAt(to, 0f) + 0.3f;

        // The thing itself, also for what stays on the ground after the throw.
        public static Transform ModelOf(GrenadeDefinition definition, Transform parent)
        {
            GameObject model;
            if (definition.Model != null)
            {
                model = Instantiate(definition.Model, parent);
                model.transform.localScale *= 1.8f;
            }
            else
            {
                model = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                model.transform.SetParent(parent, false);
                model.transform.localScale = Vector3.one * 0.25f;
            }

            foreach (Collider c in model.GetComponentsInChildren<Collider>())
                Destroy(c);
            return model.transform;
        }

        void Build()
        {
            body = ModelOf(definition, transform);

            var ringObject = new GameObject("Blast Ring");
            ringObject.transform.SetParent(transform, false);
            ring = ringObject.AddComponent<LineRenderer>();
            ring.useWorldSpace = true;
            ring.loop = true;
            ring.widthMultiplier = 0.09f;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.receiveShadows = false;
            FxAssets assets = FxAssets.Load();
            if (assets != null)
                ring.sharedMaterial = assets.solid;
            Color color = team == Team.Enemy ? new Color(1f, 0.25f, 0.18f) : new Color(1f, 0.8f, 0.25f);
            ring.startColor = ring.endColor = color;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            ring.SetPropertyBlock(block);

            const int Points = 40;
            ring.positionCount = Points;
            float height = RingHeight(to);
            for (int i = 0; i < Points; i++)
            {
                float a = i * Mathf.PI * 2f / Points;
                ring.SetPosition(i, new Vector3(to.x + Mathf.Cos(a) * definition.Radius, height, to.z + Mathf.Sin(a) * definition.Radius));
            }
        }

        void Update()
        {
            age += Time.deltaTime;
            float t = Mathf.Clamp01(age / definition.FlightSeconds);
            Vector3 position = Vector3.Lerp(from, to, t);
            position.y += Rise(t);
            body.position = position;
            if (t < 1f)
                body.Rotate(720f * Time.deltaTime, 300f * Time.deltaTime, 0f);

            // the ring pulses faster the closer the explosion is
            float left = Mathf.Max(0f, definition.FuseSeconds - age);
            ring.widthMultiplier = 0.07f + 0.07f * Mathf.Abs(Mathf.Sin(age * (6f + 14f * (1f - left / definition.FuseSeconds))));

            if (age >= definition.FuseSeconds)
                Explode();
        }

        void Explode()
        {
            if (!SpecialGrenades.Explode(definition, to, team, faction, source, Hit, harm))
                BlastAt(definition, to, team, faction, source, Hit, harm);
            Destroy(gameObject);
        }

        // The blast of a grenade or a placed charge: hurts everyone this side may hurt, breaks cover, throws bodies.
        public static void BlastAt(GrenadeDefinition definition, Vector3 to, Team team, Faction faction, GameObject source, System.Action<Health> hit, float harm = 1f)
        {
            Vector3 centre = to;
            centre.y = BlastHeight(to);
            NoiseBus.Emit(to, NoiseBus.Explosion);
            var all = new List<Health>(Health.Active);
            var thrown = new List<Health>(all.Count);
            float ground = Storeys.GroundAt(to, 0f);
            foreach (Health health in all)
            {
                if (health == null || health.IsDead || !Factions.CanHurt(team, faction, health.Team, health.Faction) || !Storeys.Same(ground, Storeys.Feet(health.transform)))
                    continue;

                thrown.Add(health);
                Vector3 offset = health.transform.position - to;
                offset.y = 0f;
                float damage = definition.DamageAt(offset.magnitude) * harm;
                if (damage > 0f && !Blast.Shielded(to, health) && health.TakeDamage(new DamageInfo(damage, team, health.transform.position, source, DamageFlags.Explosive | DamageFlags.Shown, faction)))
                    hit?.Invoke(health);
            }

            Destructible.BlastAll(to, definition.Damage * harm, definition.Radius, source);
            Blast.Throw(to, definition.Radius, thrown);
            CombatFx.Explosion(centre, definition.Radius);
        }
    }
}
