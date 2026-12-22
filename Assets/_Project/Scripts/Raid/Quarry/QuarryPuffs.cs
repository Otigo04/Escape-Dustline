using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    // Limestone dust: small puffs that fly up, and a few large slow clouds after a blast.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class QuarryPuffs
    {
        public static readonly Color Dust = new Color(0.87f, 0.82f, 0.7f, 0.7f), Water = new Color(0.4f, 0.85f, 0.82f, 0.7f), Smoke = new Color(0.3f, 0.27f, 0.24f, 0.6f);
        const int MostSmall = 80, MostClouds = 30;

        static ParticleSystem small, clouds;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => small = clouds = null;

        public static void Begin(Transform parent)
        {
            small = AbilityFx.Puffs("Dust Puffs", parent, false, Color.white, 0.5f, 0.9f, 0f, MostSmall);
            ParticleSystem.MainModule main = small.main;
            main.gravityModifier = 0.3f;
            small.Play();
            clouds = AbilityFx.Puffs("Dust Clouds", parent, false, Color.white, 4f, 4f, 0f, MostClouds);
            clouds.Play();
        }

        // count puffs over a circle, thrown up and outwards.
        public static void Burst(Vector3 at, float radius, Color color, int count, float force = 1f) =>
            Emit(small, at, radius, color, count, 0.25f, 0.65f, Mathf.Max(0.7f, force), 0.5f, 1f, 1.6f * force);

        // Hangs over a place for some seconds.
        public static void Cloud(Vector3 at, float radius, Color color, int count, float seconds) =>
            Emit(clouds, at, radius, color, count, 3f, 5.5f, 1f, seconds * 0.6f, seconds, 0.7f);

        static void Emit(ParticleSystem system, Vector3 at, float radius, Color color, int count, float sizeFrom, float sizeTo, float size, float lifeFrom, float lifeTo, float speed)
        {
            if (system == null)
                return;
            count = Mathf.CeilToInt(count * Profile.GraphicsApplier.Knobs.ParticleDensity);
            for (int i = 0; i < count; i++)
            {
                Vector2 around = Random.insideUnitCircle;
                var one = new ParticleSystem.EmitParams
                {
                    position = at + new Vector3(around.x * radius, 0.1f, around.y * radius), startColor = color, startSize = Random.Range(sizeFrom, sizeTo) * size,
                    startLifetime = Random.Range(lifeFrom, lifeTo), velocity = new Vector3(around.x, Random.Range(0.8f, 1.8f), around.y) * speed
                };
                system.Emit(one, 1);
            }
        }
    }
}
