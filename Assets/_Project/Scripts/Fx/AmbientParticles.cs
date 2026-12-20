using UnityEngine;

namespace Dustline.Fx
{
    // Soft looping particles for air and fire: flames, sparks, smoke, dust, leaves. They rise (or drift) from a box,
    // fade in and out, cast no shadows and keep running in world space. Used by the camp and the suburbs.
    public static class AmbientParticles
    {
        public static ParticleSystem Create(Transform parent, string name, Vector3 position, float rate, float life, float speed, float size,
            Color color, Vector3 box, Material material, Vector2? drift = null)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var system = go.AddComponent<ParticleSystem>();
            var main = system.main;
            main.startLifetime = life;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.3f);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 150;
            main.prewarm = true;
            main.loop = true;

            var emission = system.emission;
            emission.rateOverTime = rate;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;

            // without a drift things rise and lean a little to +x, with one they blow along it
            Vector2 wind = drift ?? new Vector2(0.2f, 0f);
            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(wind.x * 0.25f, wind.x * 1.75f);
            velocity.y = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            velocity.z = new ParticleSystem.MinMaxCurve(wind.y - 0.15f, wind.y + 0.15f);

            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.SetActive(true);
            return system;
        }
    }
}
