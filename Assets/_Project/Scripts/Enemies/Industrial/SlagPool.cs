using UnityEngine;

namespace Dustline.Enemies
{
    // Molten slag: hits where it lands and burns on the ground for a while. Thrown by the Slagger, and poured in a row by
    // the Foreman when the furnace itself is not there to be tapped.
    public sealed class SlagPool : LobbedHazard
    {
        ParticleSystem embers;
        Transform glow;

        // the Foreman's pour is stronger and lasts longer
        public bool Tapped { get; set; }

        protected override Color Tint => AbilityFx.Heat;
        protected override float Radius => 2f;
        protected override float ActiveSeconds => Tapped ? 8f : 4f;
        protected override float DamagePerSecond => Tapped ? 14f : 10f;
        protected override float ImpactDamage => Tapped ? 0f : 20f;

        protected override void Build(GameObject model)
        {
            embers = AbilityFx.Puffs("Embers", transform, true, new Color(1f, 0.5f, 0.15f, 0.8f), 0.45f, 0.9f, 10f, 12);
            embers.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            ParticleSystem.MainModule main = embers.main;
            main.gravityModifier = -0.15f;
            ParticleSystem.ShapeModule shape = embers.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 1.4f;
            shape.scale = new Vector3(1f, 0.05f, 1f);
            glow = EnemyAccents.Part(transform, "Core", PrimitiveType.Cylinder, new Vector3(0f, 0.09f, 0f), new Vector3(2.2f, 0.008f, 2.2f), new Color(1f, 0.82f, 0.54f), glow: true);
            glow.gameObject.SetActive(false);
        }

        protected override void Landed()
        {
            embers.Play();
            glow.gameObject.SetActive(true);
        }

        protected override void Running()
        {
            float pulse = 2.1f + 0.15f * Mathf.Sin(Time.time * 9f);
            glow.localScale = new Vector3(pulse, 0.008f, pulse);
        }

        protected override void Stopped()
        {
            embers.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            glow.gameObject.SetActive(false);
        }
    }
}
