using Dustline.Fx;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.Raid
{
    // The mark of every way out: a green smoke flare. A tall column of smoke that can be seen from far away, a flickering
    // flame and light, and a ring on the ground that shows where to stand. Sits on the ExtractionZone.
    [RequireComponent(typeof(ExtractionZone))]
    public class ExtractionFlare : MonoBehaviour
    {
        static readonly Color Green = new Color(0.25f, 1f, 0.42f);

        [SerializeField] GameObject flareModel;
        // Where the flare stands, a little behind the middle so the player does not hide it.
        [SerializeField] Vector3 offset = new Vector3(1.2f, 0f, 1.2f);
        [SerializeField] float modelScale = 1.4f;
        [SerializeField] float tipHeight = 1.35f;

        ExtractionZone zone;
        Light glow;
        LineRenderer ring, innerRing;
        float seed;

        void Start()
        {
            zone = GetComponent<ExtractionZone>();
            seed = Random.value * 10f;
            Vector3 foot = transform.position + offset;
            if (flareModel != null)
            {
                GameObject model = Instantiate(flareModel, transform);
                model.transform.position = foot;
                model.transform.localScale *= modelScale;
            }

            FxAssets assets = FxAssets.Load();
            if (assets == null)
                return;

            Vector3 tip = foot + Vector3.up * tipHeight;
            Smoke(assets.smoke, tip);
            Flame(assets.glow, tip);
            Sparks(assets.spark, tip);
            ring = Ring("Ring", assets.beam, zone.Radius, 0.14f);
            innerRing = Ring("RingInner", assets.beam, zone.Radius * 0.7f, 0.07f);

            var lightObject = new GameObject("FlareLight");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.position = tip + Vector3.up * 0.5f;
            glow = lightObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = Green;
            glow.range = 9f;
            glow.shadows = LightShadows.None;
        }

        void Update()
        {
            if (ring == null)
                return;

            float time = Time.time + seed;
            // FloorTracker hides the exit together with its roof, but knows nothing of lights
            glow.enabled = !ring.forceRenderingOff;
            glow.intensity = 5f + Mathf.PerlinNoise(time * 9f, 0f) * 4f;

            // the rings breathe, faster while the player is leaving
            float speed = zone.PlayerInside ? 9f : 2.4f;
            float pulse = 0.5f + 0.5f * Mathf.Sin(time * speed);
            Tint(ring, 0.45f + 0.4f * pulse);
            Tint(innerRing, 0.15f + 0.35f * (1f - pulse));
        }

        static void Tint(LineRenderer line, float alpha)
        {
            var color = new Color(Green.r, Green.g, Green.b, alpha);
            line.startColor = color;
            line.endColor = color;
        }

        LineRenderer Ring(string name, Material material, float radius, float width)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(transform, false);
            var line = holder.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.useWorldSpace = false;
            line.loop = true;
            line.widthMultiplier = width;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.positionCount = 48;
            for (int i = 0; i < line.positionCount; i++)
            {
                float a = i * Mathf.PI * 2f / line.positionCount;
                line.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, 0.08f, Mathf.Sin(a) * radius));
            }

            return line;
        }

        ParticleSystem Emitter(string name, Material material, Vector3 position, float rate, int max)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(transform, false);
            holder.transform.position = position;
            holder.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);   // cone points up

            var system = holder.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.loop = true;
            main.prewarm = true;
            main.maxParticles = max;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = system.emission;
            emission.rateOverTime = rate;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 6f;
            shape.radius = 0.1f;

            var renderer = holder.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return system;
        }

        static void Fade(ParticleSystem system, Color from, Color to, float alpha, float fadeIn)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(from, 0f), new GradientColorKey(to, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(alpha, fadeIn), new GradientAlphaKey(alpha * 0.6f, 0.55f), new GradientAlphaKey(0f, 1f) });
            var color = system.colorOverLifetime;
            color.enabled = true;
            color.color = gradient;
        }

        void Smoke(Material material, Vector3 position)
        {
            ParticleSystem system = Emitter("FlareSmoke", material, position, 16f, 100);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.2f, 5.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 2.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.8f, 1.2f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 3.2f));

            // a light wind bends the column
            var wind = system.velocityOverLifetime;
            wind.enabled = true;
            wind.space = ParticleSystemSimulationSpace.World;
            wind.x = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            wind.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            wind.z = new ParticleSystem.MinMaxCurve(-0.35f, -0.05f);

            Fade(system, new Color(0.45f, 1f, 0.55f), new Color(0.14f, 0.7f, 0.32f), 1f, 0.06f);
            system.Play();
        }

        void Flame(Material material, Vector3 position)
        {
            ParticleSystem system = Emitter("FlareFlame", material, position, 14f, 12);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            Fade(system, new Color(0.85f, 1f, 0.85f), Green, 0.9f, 0.2f);
            system.Play();
        }

        void Sparks(Material material, Vector3 position)
        {
            ParticleSystem system = Emitter("FlareSparks", material, position, 9f, 20);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.14f);
            main.gravityModifier = 0.8f;
            var shape = system.shape;
            shape.angle = 35f;
            Fade(system, new Color(0.9f, 1f, 0.8f), Green, 1f, 0.05f);
            system.Play();
        }
    }
}
