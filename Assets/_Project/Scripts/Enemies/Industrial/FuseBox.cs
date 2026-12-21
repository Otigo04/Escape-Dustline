using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Enemies
{
    // A fuse box that feeds the Dynamo's shield. Bullets break it; she can bring it back with half its health. The map
    // places them (or the Dynamo herself, when there are none), each builds its look from blocks if it has no model.
    [RequireComponent(typeof(Health))]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class FuseBox : MonoBehaviour
    {
        public const float MaxHealth = 60f;

        [SerializeField] GameObject model;

        static readonly List<FuseBox> all = new List<FuseBox>();

        Health health;
        LineRenderer cable;
        Transform lamp;
        bool built;
        float nextJag;

        public static IReadOnlyList<FuseBox> All => all;
        public bool Alive => health != null && !health.IsDead;
        public Vector3 Top => transform.position + Vector3.up * 1.5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => all.Clear();

        // One on the floor at this point, looking this way.
        public static FuseBox Create(Vector3 ground, Quaternion rotation)
        {
            var go = new GameObject("Fuse Box");
            go.transform.SetPositionAndRotation(ground, rotation);
            go.AddComponent<Health>();
            return go.AddComponent<FuseBox>();
        }

        void Awake()
        {
            health = GetComponent<Health>();
            health.Configure(Team.Enemy, MaxHealth);
            health.Died += OnDied;
            Build();
        }

        void OnEnable() => all.Add(this);

        void OnDisable() => all.Remove(this);

        void Build()
        {
            if (built)
                return;
            built = true;
            if (GetComponentInChildren<Collider>() == null)
            {
                var box = gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.9f, 0f);
                box.size = new Vector3(0.9f, 1.8f, 0.5f);
            }
            if (model != null)
            {
                // the kit models carry their collision boxes as meshes
                foreach (Renderer part in Instantiate(model, transform).GetComponentsInChildren<Renderer>(true))
                    if (part.name.StartsWith("COL_"))
                        part.enabled = false;
            }
            else if (GetComponentInChildren<Renderer>() == null)
            {
                EnemyAccents.Part(transform, "Case", PrimitiveType.Cube, new Vector3(0f, 0.85f, 0f), new Vector3(0.85f, 1.5f, 0.42f), new Color(0.24f, 0.37f, 0.47f));
                EnemyAccents.Part(transform, "Stripe", PrimitiveType.Cube, new Vector3(0f, 1.3f, 0.22f), new Vector3(0.7f, 0.14f, 0.03f), new Color(0.79f, 0.6f, 0.18f));
                EnemyAccents.Part(transform, "Foot", PrimitiveType.Cube, new Vector3(0f, 0.06f, 0f), new Vector3(0.95f, 0.12f, 0.5f), new Color(0.2f, 0.21f, 0.23f));
            }
            lamp = EnemyAccents.Part(transform, "Lamp", PrimitiveType.Sphere, new Vector3(0f, 1.68f, 0f), Vector3.one * 0.3f, AbilityFx.Current, glow: true);
            cable = AbilityFx.Line("Cable", transform, AbilityFx.Current, 0.07f, 9);
            gameObject.AddComponent<EnemyHealthBar>();
            if (!TryGetComponent(out HitFlash _))
                gameObject.AddComponent<HitFlash>();
        }

        // Shows the current running to her. Called every frame while she fights and the box lives.
        public void Feed(Vector3 to)
        {
            if (!Alive || Time.time < nextJag)
                return;
            nextJag = Time.time + 0.09f;
            AbilityFx.Jag(cable, Top, to, 0.22f);
        }

        public void Unplug()
        {
            if (cable != null)
                cable.enabled = false;
        }

        // Back in service with this share of its health.
        public void Restore(float share)
        {
            if (Alive)
                return;
            health.Configure(Team.Enemy, MaxHealth);
            health.TakeDamage(new DamageInfo(MaxHealth * (1f - Mathf.Clamp(share, 0.05f, 1f)), Team.Player, transform.position, gameObject));
            lamp.gameObject.SetActive(true);
            CombatFx.Splinters(Top, DestructibleKind.Wood, AbilityFx.Current);
        }

        void OnDied(Health source)
        {
            Unplug();
            lamp.gameObject.SetActive(false);
            CombatFx.Shatter(transform.position + Vector3.up, DestructibleKind.Wood, new Color(0.24f, 0.37f, 0.47f), 0.9f);
            CombatFx.Shake(0.2f);
        }
    }
}
