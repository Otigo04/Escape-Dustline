using UnityEngine;

namespace Dustline.Enemies
{
    // The Gasser's canister: a green cloud that hurts whoever stays in it.
    public sealed class GasCloud : LobbedHazard
    {
        ParticleSystem puffs;

        protected override Color Tint => AbilityFx.Gas;
        protected override float Radius => 3f;
        protected override float ActiveSeconds => 6f;
        protected override float DamagePerSecond => 9f;
        // it hisses first: time to walk out
        protected override float ArmSeconds => 0.4f;

        protected override void Build(GameObject model)
        {
            puffs = AbilityFx.Puffs("Gas", transform, false, new Color(0.62f, 0.82f, 0.28f, 0.4f), 2.6f, 1.8f, 12f, 22);
            puffs.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            ParticleSystem.ShapeModule shape = puffs.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 2.1f;
            shape.scale = new Vector3(1f, 0.25f, 1f);
        }

        protected override void Landed() => puffs.Play();

        protected override void Stopped() => puffs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }
}
