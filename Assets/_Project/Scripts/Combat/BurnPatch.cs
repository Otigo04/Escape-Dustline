using System.Collections.Generic;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Combat
{
    // Burning ground (Fire Bottle): sets everyone who stands in it on fire, the thrower too. No damage of its own, only
    // BurnStatus, so a dodge through it costs a moment of fire and not the whole patch.
    public sealed class BurnPatch : MonoBehaviour
    {
        // how long a body burns on after it left the patch
        public const float AfterSeconds = 1f;
        const float CheckEvery = 0.2f;

        static readonly Color Edge = new Color(1f, 0.42f, 0.12f);

        readonly List<Health> bodies = new List<Health>();
        float radius, perSecond, until, nextCheck, nextFlame;
        GameObject source;
        LineRenderer ring;

        public static BurnPatch Create(Vector3 ground, float radius, float perSecond, float seconds, GameObject source)
        {
            var go = new GameObject("Burning Patch");
            go.transform.position = ground;
            var patch = go.AddComponent<BurnPatch>();
            patch.radius = radius;
            patch.perSecond = perSecond;
            patch.until = Time.time + seconds;
            patch.source = source;
            patch.BuildRing();
            return patch;
        }

        void Update()
        {
            float left = until - Time.time;
            if (left <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            if (Time.time >= nextFlame)
            {
                nextFlame = Time.time + 0.04f;
                Vector2 spot = Random.insideUnitCircle * radius * 0.92f;
                CombatFx.Flame(transform.position + new Vector3(spot.x, 0.15f, spot.y), left < 1f ? 0.7f : 1.1f);
            }

            if (ring != null)
                ring.widthMultiplier = 0.08f * Mathf.Clamp01(left) * (0.8f + 0.2f * Mathf.Sin(Time.time * 11f));

            if (Time.time < nextCheck)
                return;
            nextCheck = Time.time + CheckEvery;
            // a burning body may die and leave the list, so work on a copy
            bodies.Clear();
            bodies.AddRange(Health.Active);
            // 1 m up: the patch lies on the floor, bodies are measured at their middle
            Vector3 at = transform.position + Vector3.up;
            foreach (Health body in bodies)
                if (SpecialGrenades.Reaches(at, body, radius) && !Blast.Shielded(at, body))
                    // a team never hurts itself, so the fire counts as the other side for each body (like Blast)
                    BurnStatus.Apply(body, perSecond, AfterSeconds, body.Team == Team.Enemy ? Team.Player : Team.Enemy, source);
        }

        void BuildRing()
        {
            FxAssets assets = FxAssets.Load();
            if (assets == null)
                return;

            const int Points = 36;
            ring = gameObject.AddComponent<LineRenderer>();
            ring.useWorldSpace = true;
            ring.loop = true;
            ring.widthMultiplier = 0.08f;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.receiveShadows = false;
            ring.sharedMaterial = assets.solid;
            ring.startColor = ring.endColor = Edge;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", Edge);
            ring.SetPropertyBlock(block);
            ring.positionCount = Points;
            for (int i = 0; i < Points; i++)
            {
                float a = i * Mathf.PI * 2f / Points;
                ring.SetPosition(i, transform.position + new Vector3(Mathf.Cos(a) * radius, 0.07f, Mathf.Sin(a) * radius));
            }
        }
    }
}
