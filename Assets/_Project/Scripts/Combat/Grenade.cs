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
        LineRenderer ring;
        Transform body;

        // Fires for every victim of this grenade (statistics).
        public event System.Action<Health> Hit;

        public static Grenade Throw(GrenadeDefinition definition, Team team, Vector3 from, Vector3 to, GameObject source, Faction faction = Faction.None)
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
            grenade.Build();
            return grenade;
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

        void Build()
        {
            GameObject model;
            if (definition.Model != null)
            {
                model = Instantiate(definition.Model, transform);
                model.transform.localScale *= 1.8f;
            }
            else
            {
                model = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                model.transform.SetParent(transform, false);
                model.transform.localScale = Vector3.one * 0.25f;
            }

            foreach (Collider c in model.GetComponentsInChildren<Collider>())
                Destroy(c);
            body = model.transform;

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
            position.y += 4f * 1.6f * t * (1f - t);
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
            if (SpecialGrenades.Explode(definition, to, team, faction, source, Hit)) { Destroy(gameObject); return; }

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
                float damage = definition.DamageAt(offset.magnitude);
                if (damage > 0f && health.TakeDamage(new DamageInfo(damage, team, health.transform.position, source, DamageFlags.Explosive, faction)))
                    Hit?.Invoke(health);
            }

            Destructible.BlastAll(to, definition.Damage, definition.Radius, source);
            Blast.Throw(to, definition.Radius, thrown);
            CombatFx.Explosion(centre, definition.Radius);
            Destroy(gameObject);
        }
    }
}
