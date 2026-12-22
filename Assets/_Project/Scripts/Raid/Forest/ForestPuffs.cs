using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    // Snow that flies up, water that splashes: one small particle system for all of it.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ForestPuffs
    {
        public static readonly Color Snow = new Color(0.93f, 0.96f, 0.98f, 0.8f), Water = new Color(0.55f, 0.78f, 0.86f, 0.8f), Glow = new Color(0.62f, 0.93f, 1f, 0.9f);
        const int Most = 90;

        static ParticleSystem system;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => system = null;

        public static void Begin(Transform parent)
        {
            system = AbilityFx.Puffs("Snow Puffs", parent, false, Color.white, 0.5f, 0.9f, 0f, Most);
            ParticleSystem.MainModule main = system.main;
            main.gravityModifier = 0.35f;
            system.Play();
        }

        // count puffs over a circle, thrown up and outwards.
        public static void Burst(Vector3 at, float radius, Color color, int count, float force = 1f)
        {
            if (system == null)
                return;
            count = Mathf.CeilToInt(count * Profile.GraphicsApplier.Knobs.ParticleDensity);
            for (int i = 0; i < count; i++)
            {
                Vector2 around = Random.insideUnitCircle;
                var one = new ParticleSystem.EmitParams
                {
                    position = at + new Vector3(around.x * radius, 0.1f, around.y * radius), startColor = color, startSize = Random.Range(0.25f, 0.6f) * Mathf.Max(0.7f, force),
                    startLifetime = Random.Range(0.5f, 1f), velocity = new Vector3(around.x, Random.Range(0.8f, 1.8f), around.y) * (1.6f * force)
                };
                system.Emit(one, 1);
            }
        }
    }
}
