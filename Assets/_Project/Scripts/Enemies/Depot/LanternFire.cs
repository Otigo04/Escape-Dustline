using Dustline.Fx;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Switchman's lantern where it broke: burning oil for a while. The ring lies on the ground from the windup on.
    public sealed class LanternFire : LobbedHazard
    {
        public const float FireRadius = 2.2f;
        const float FlameEvery = 0.14f, Spin = 620f;

        Transform lantern, thrown;
        float nextFlame;

        protected override Color Tint => AbilityFx.Heat;
        protected override float Radius => FireRadius;
        protected override float ActiveSeconds => 6f;
        protected override float DamagePerSecond => 12f;
        protected override float ImpactDamage => 16f;

        protected override void Build(GameObject model)
        {
            if (model == null)
                return;
            lantern = new GameObject("Lantern").transform;
            lantern.SetParent(transform, false);
            Transform t = Instantiate(model, lantern).transform;
            // turns about its middle, not about the handle
            t.localPosition += Vector3.up * 0.22f;
            if (Owner != null)
                lantern.localScale = Vector3.one * (Characters.CharacterVisual.ModelScale * Owner.transform.lossyScale.x);
            foreach (Collider c in lantern.GetComponentsInChildren<Collider>())
                Destroy(c);
            foreach (Renderer r in lantern.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (r.name.StartsWith(SwitchmanOutfit.Green))
                    r.enabled = false;
                else if (r.name.StartsWith(SwitchmanOutfit.Red))
                    r.sharedMaterial = EnemyAccents.MaterialFor(SwitchmanOutfit.Stop);
            }
            lantern.gameObject.SetActive(false);
        }

        // The base moves a glowing ball; the lantern flies in its place.
        void LateUpdate()
        {
            if (lantern == null)
                return;
            if (thrown == null)
            {
                thrown = transform.Find("Thrown");
                if (thrown == null)
                    return;
                thrown.GetComponent<Renderer>().enabled = false;
            }
            bool flies = thrown.gameObject.activeSelf;
            if (lantern.gameObject.activeSelf != flies)
                lantern.gameObject.SetActive(flies);
            if (!flies)
                return;
            lantern.position = thrown.position;
            lantern.Rotate(Spin * Time.deltaTime, 0f, 0f, Space.Self);
        }

        protected override void Landed()
        {
            CombatFx.FireBurst(Ground, FireRadius);
            CombatFx.Splinters(Ground + Vector3.up * 0.2f, Dustline.Combat.DestructibleKind.Wood, new Color(0.73f, 0.55f, 0.24f));
            CombatFx.Shake(0.25f, 0.1f);
        }

        protected override void Running()
        {
            if (Time.time < nextFlame)
                return;
            nextFlame = Time.time + FlameEvery;
            Vector2 at = Random.insideUnitCircle * (FireRadius * 0.85f);
            CombatFx.Flame(Ground + new Vector3(at.x, 0.1f, at.y), 0.9f);
        }
    }
}
