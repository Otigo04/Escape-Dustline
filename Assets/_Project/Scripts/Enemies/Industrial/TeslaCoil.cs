using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Electrician's coil: stands on the ground, charges for a moment and then shocks everyone in its circle. A few
    // bullets break it.
    public sealed class TeslaCoil : LobbedHazard
    {
        const float MaxHealth = 25f;
        const float JagSeconds = 0.07f;

        Health health;
        CapsuleCollider body;
        Transform tower;
        LineRenderer arc;
        float nextJag;

        protected override Color Tint => AbilityFx.Current;
        protected override float Radius => 2.5f;
        protected override float ActiveSeconds => 8f;
        protected override float DamagePerSecond => 10f;
        protected override float ArmSeconds => 0.8f;

        protected override void Build(GameObject model)
        {
            body = gameObject.AddComponent<CapsuleCollider>();
            body.center = new Vector3(0f, 0.9f, 0f);
            body.height = 1.8f;
            body.radius = 0.32f;
            body.enabled = false;
            health = gameObject.AddComponent<Health>();
            health.Configure(Team.Enemy, MaxHealth);
            health.Armor = ArmorClass.Heavy;
            health.enabled = false;
            health.Died += _ => Break();

            tower = new GameObject("Tower").transform;
            tower.SetParent(transform, false);
            if (model != null)
            {
                GameObject instance = Instantiate(model, tower);
                foreach (Collider c in instance.GetComponentsInChildren<Collider>())
                    Destroy(c);
            }
            else
            {
                EnemyAccents.Part(tower, "Foot", PrimitiveType.Cylinder, new Vector3(0f, 0.1f, 0f), new Vector3(0.55f, 0.1f, 0.55f), new Color(0.25f, 0.27f, 0.3f));
                EnemyAccents.Part(tower, "Coil", PrimitiveType.Cylinder, new Vector3(0f, 0.6f, 0f), new Vector3(0.24f, 0.45f, 0.24f), new Color(0.62f, 0.36f, 0.2f));
                EnemyAccents.Part(tower, "Head", PrimitiveType.Sphere, new Vector3(0f, 1.15f, 0f), Vector3.one * 0.36f, AbilityFx.Current, glow: true);
            }
            tower.gameObject.SetActive(false);
            arc = AbilityFx.Line("Arc", transform, AbilityFx.Current, 0.05f, 7);
        }

        protected override void Landed()
        {
            health.Configure(Team.Enemy, MaxHealth);
            health.Armor = ArmorClass.Heavy;
            health.Faction = Side;
            health.enabled = true;
            body.enabled = true;
            tower.gameObject.SetActive(true);
        }

        protected override void Running()
        {
            if (Time.time < nextJag)
                return;
            nextJag = Time.time + JagSeconds;
            Vector2 rim = Random.insideUnitCircle.normalized * Radius;
            AbilityFx.Jag(arc, Ground + Vector3.up * 1.15f, Ground + new Vector3(rim.x, 0.1f, rim.y), 0.25f);
        }

        void Break()
        {
            Fx.CombatFx.Shatter(Ground + Vector3.up * 0.6f, DestructibleKind.Wood, AbilityFx.Current, 0.6f);
            Stop();
        }

        protected override void Stopped()
        {
            health.enabled = false;
            body.enabled = false;
            arc.enabled = false;
            tower.gameObject.SetActive(false);
        }
    }
}
