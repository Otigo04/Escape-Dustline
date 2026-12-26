using System;
using System.Collections.Generic;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Combat
{
    // What a prop is made of: how it takes bullets and blasts, and how it breaks.
    public enum DestructibleKind
    {
        // crates, fences, planks: splinter under fire, a blast smashes them
        Wood,
        // sandbags: hold a lot of bullets, a blast tears them open
        Sandbag,
        // explosive barrels and gas canisters (ExplosiveProp): a few bullets set them off
        Explosive
    }

    // Cover that breaks: a prop with its own hit points, hurt by every bullet that hits its collider (Projectile) and by
    // blasts around it (Blast, Grenade, ExplosiveVest). Not a Health, on purpose: enemies and the aim assist look only at
    // Health, so nobody targets a crate. Broken, its collider and NavMeshObstacle switch off, the model collapses into a
    // low heap and debris flies (CombatFx). Built by Dustline > Build Destructibles, scattered by DestructibleScatter.
    [DisallowMultipleComponent]
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class Destructible : MonoBehaviour
    {
        static readonly List<Destructible> active = new List<Destructible>();
        static readonly List<Destructible> blastBuffer = new List<Destructible>(32);

        [SerializeField] DestructibleKind kind = DestructibleKind.Wood;
        [SerializeField, Min(1f)] float maxHealth = 60f;
        // the model that collapses (the first child when empty)
        [SerializeField] Transform visual;
        [SerializeField] Color debrisColor = new Color(0.55f, 0.38f, 0.2f);
        // what is left: height of the heap as a share of the model, 0 = nothing (barrels)
        [SerializeField, Range(0f, 1f)] float rubbleHeight = 0.2f;

        float current;
        bool initialized;
        float wobble;
        Vector3 visualScale;
        Vector3 visualPosition;

        public static IReadOnlyList<Destructible> Active => active;

        public DestructibleKind Kind => kind;
        public float Max => maxHealth;
        public bool IsBroken { get; private set; }
        public DamageInfo LastDamage { get; private set; }
        public Color DebrisColor => debrisColor;

        public float Current
        {
            get
            {
                EnsureInitialized();
                return current;
            }
        }

        // Co-op: the host decides about the props. True: the hit went there.
        public static Func<Destructible, DamageInfo, bool> Elsewhere { get; set; }

        public event Action<Destructible, DamageInfo> Damaged;
        public event Action<Destructible> Broken;

        // For builders and tests.
        public void Configure(DestructibleKind newKind, float newMax, Transform model, Color debris, float rubble)
        {
            kind = newKind;
            maxHealth = Mathf.Max(1f, newMax);
            visual = model;
            debrisColor = debris;
            rubbleHeight = Mathf.Clamp01(rubble);
            current = maxHealth;
            initialized = true;
        }

        // How much of a hit a prop takes: sandbags shrug off bullets, wood flies apart in a blast.
        public static float DamageFactor(DestructibleKind kind, bool explosive)
        {
            switch (kind)
            {
                case DestructibleKind.Sandbag: return explosive ? 1.4f : 0.3f;
                case DestructibleKind.Wood: return explosive ? 2f : 1f;
                default: return explosive ? 3f : 1f;
            }
        }

        public bool TakeDamage(in DamageInfo info)
        {
            EnsureInitialized();
            if (IsBroken || info.Amount <= 0f)
                return false;
            if (Elsewhere != null && Elsewhere(this, info))
                return true;

            current = Mathf.Max(0f, current - info.Amount * DamageFactor(kind, info.Has(DamageFlags.Explosive)));
            LastDamage = info;
            Damaged?.Invoke(this, info);

            if (current <= 0f)
            {
                Break();
                return true;
            }

            if (Application.isPlaying)
            {
                if (!info.Has(DamageFlags.Explosive))
                    CombatFx.Splinters(info.HitPoint, kind, debrisColor);
                Wobble();
            }

            return true;
        }

        // Breaks it now, whatever its hit points.
        public void Break()
        {
            if (IsBroken)
                return;
            IsBroken = true;
            current = 0f;

            foreach (Collider c in GetComponentsInChildren<Collider>())
                c.enabled = false;
            if (TryGetComponent(out UnityEngine.AI.NavMeshObstacle obstacle))
                obstacle.enabled = false;

            Transform model = Model;
            if (model != null)
            {
                if (rubbleHeight <= 0f)
                {
                    model.gameObject.SetActive(false);
                }
                else
                {
                    // a low heap where it stood, a little skewed, no collider: it is no cover any more
                    model.localScale = Vector3.Scale(visualScale == Vector3.zero ? model.localScale : visualScale, new Vector3(1.08f, rubbleHeight, 1.08f));
                    model.localRotation *= Quaternion.Euler(0f, UnityEngine.Random.Range(-14f, 14f), 0f);
                }
            }

            wobble = 0f;
            if (Application.isPlaying)
                CombatFx.Shatter(transform.position, kind, debrisColor, Size());
            Broken?.Invoke(this);
        }

        Transform Model => visual != null ? visual : transform.childCount > 0 ? transform.GetChild(0) : null;

        float Size()
        {
            Collider c = GetComponentInChildren<Collider>(true);
            return c != null ? Mathf.Max(0.5f, c.bounds.size.x + c.bounds.size.z) * 0.5f : 1f;
        }

        // A short shake of the model on every hit, so the player sees the cover is giving way.
        void Wobble()
        {
            Transform model = Model;
            if (model == null)
                return;
            if (wobble <= 0f)
            {
                visualScale = model.localScale;
                visualPosition = model.localPosition;
            }
            wobble = 0.18f;
            enabled = true;
        }

        void Update()
        {
            if (wobble <= 0f)
            {
                enabled = false;
                return;
            }

            Transform model = Model;
            wobble -= Time.deltaTime;
            if (model == null || IsBroken)
                return;
            if (wobble <= 0f)
            {
                model.localScale = visualScale;
                model.localPosition = visualPosition;
                return;
            }

            float k = wobble / 0.18f;
            float squash = 1f - 0.08f * k * Mathf.Abs(Mathf.Sin(wobble * 70f));
            model.localScale = new Vector3(visualScale.x * (2f - squash), visualScale.y * squash, visualScale.z * (2f - squash));
            model.localPosition = visualPosition + new Vector3(Mathf.Sin(wobble * 90f), 0f, Mathf.Cos(wobble * 77f)) * (0.03f * k);
        }

        void Awake()
        {
            EnsureInitialized();
            Transform model = Model;
            if (model != null)
            {
                visualScale = model.localScale;
                visualPosition = model.localPosition;
            }
            // registered here, not in OnEnable: the component sleeps (disabled) until a hit makes it wobble
            if (!active.Contains(this))
                active.Add(this);
            enabled = false;
        }

        void OnDestroy() => active.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            active.Clear();
            blastBuffer.Clear();
        }

        void EnsureInitialized()
        {
            if (initialized)
                return;
            maxHealth = Mathf.Max(1f, maxHealth);
            current = maxHealth;
            initialized = true;
        }

        // Every prop in the radius takes the blast (falloff as for bodies). Returns how many were hit.
        public static int BlastAll(Vector3 at, float damage, float radius, GameObject source)
        {
            blastBuffer.Clear();
            for (int i = 0; i < active.Count; i++)
                blastBuffer.Add(active[i]);
            int hit = BlastAll(at, damage, radius, source, blastBuffer);
            blastBuffer.Clear();
            return hit;
        }

        public static int BlastAll(Vector3 at, float damage, float radius, GameObject source, IReadOnlyList<Destructible> props)
        {
            int hit = 0;
            float ground = Storeys.GroundAt(at, 0f);
            for (int i = 0; i < props.Count; i++)
            {
                Destructible prop = props[i];
                if (prop == null || prop.IsBroken || (source != null && prop.gameObject == source) || !Storeys.Same(ground, prop.transform.position.y))
                    continue;

                // to the nearest point of the prop, so a long fence next to a barrel breaks too
                Vector3 nearest = prop.transform.position;
                Collider c = prop.GetComponentInChildren<Collider>();
                if (c != null && c.enabled)
                    nearest = c.ClosestPointOnBounds(at);
                Vector3 offset = nearest - at;
                offset.y = 0f;
                float amount = BlastMath.DamageAt(offset.magnitude, damage, radius);
                if (amount > 0f && prop.TakeDamage(new DamageInfo(amount, Team.Enemy, nearest, source, DamageFlags.Explosive)))
                    hit++;
            }

            return hit;
        }
    }
}
