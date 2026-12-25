using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Combat
{
    // An explosive barrel or gas canister. Shot through (its Destructible breaks), it catches fire: a red ring shows the
    // blast for a short fuse, flames spit, then it goes off and hurts everyone around, the player too, throws bodies,
    // breaks cover and sets off the barrels next to it a moment later (chain). The player gets the kills of a chain the
    // player started (IKillCreditRelay).
    [RequireComponent(typeof(Destructible))]
    public class ExplosiveProp : MonoBehaviour, IKillCreditRelay
    {
        [SerializeField, Min(1f)] float damage = 75f;
        [SerializeField, Min(0.5f)] float radius = 4.5f;
        // from the last bullet to the blast: time to run (or to watch it happen to the enemies next to it)
        [SerializeField, Min(0.05f)] float shotFuse = 0.7f;
        // a big barrel shakes harder and throws a bigger fireball
        [SerializeField] bool big = true;

        static readonly Color RingColor = new Color(1f, 0.22f, 0.08f);

        Destructible prop;
        float fuseEnd = float.PositiveInfinity;
        float nextSpit;
        LineRenderer ring;
        MaterialPropertyBlock block;

        public float Damage => damage;
        public float Radius => radius;
        public float ShotFuse => shotFuse;
        public bool IsLit => !float.IsPositiveInfinity(fuseEnd);
        public bool Detonated { get; private set; }
        public bool CreditsPlayer { get; private set; }
        public Health Creditor { get; private set; }

        // For builders and tests.
        public void Configure(float newDamage, float newRadius, float newFuse, bool isBig)
        {
            damage = newDamage;
            radius = newRadius;
            shotFuse = newFuse;
            big = isBig;
        }

        // How long until the blast once it is set off: bullets give the full fuse, a blast next to it only a short delay.
        public static float FuseFor(bool byBlast, float shotFuse, int chainLink) => byBlast ? BlastMath.ChainDelayFor(chainLink) : shotFuse;

        Destructible Prop => prop != null ? prop : prop = GetComponent<Destructible>();

        void Awake() => Prop.Broken += OnBroken;

        void OnDestroy()
        {
            if (prop != null)
                prop.Broken -= OnBroken;
        }

        void OnBroken(Destructible source) => Ignite(source.LastDamage);

        // Lights the fuse because of this hit (the hit decides the fuse and who gets the kills).
        public void Ignite(in DamageInfo cause)
        {
            if (IsLit || Detonated)
                return;

            CreditsPlayer = KillCredit.IsPlayerKill(cause);
            Creditor = KillCredit.Killer(cause);
            bool byBlast = cause.Has(DamageFlags.Explosive);
            int link = cause.Source != null && cause.Source.TryGetComponent(out ExplosiveProp parent) ? parent.Link + 1 : 0;
            Link = link;
            fuseEnd = Time.time + FuseFor(byBlast, shotFuse, link);
            enabled = true;
            if (Application.isPlaying && !byBlast)
                ShowRing();
        }

        // how many barrels came before this one in its chain
        public int Link { get; private set; }

        void ShowRing()
        {
            var go = new GameObject("Blast Ring");
            go.transform.SetParent(transform, false);
            ring = go.AddComponent<LineRenderer>();
            ring.useWorldSpace = true;
            ring.loop = true;
            ring.widthMultiplier = 0.1f;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.receiveShadows = false;
            FxAssets assets = FxAssets.Load();
            if (assets != null)
                ring.sharedMaterial = assets.solid;
            ring.startColor = ring.endColor = RingColor;
            block ??= new MaterialPropertyBlock();
            block.SetColor("_BaseColor", RingColor);
            ring.SetPropertyBlock(block);

            const int Points = 40;
            ring.positionCount = Points;
            Vector3 c = transform.position;
            for (int i = 0; i < Points; i++)
            {
                float a = i * Mathf.PI * 2f / Points;
                ring.SetPosition(i, new Vector3(c.x + Mathf.Cos(a) * radius, c.y + 0.08f, c.z + Mathf.Sin(a) * radius));
            }
        }

        void Update()
        {
            if (Detonated || !IsLit)
            {
                enabled = false;
                return;
            }

            float left = fuseEnd - Time.time;
            if (ring != null)
                ring.widthMultiplier = 0.08f + 0.08f * Mathf.Abs(Mathf.Sin(Time.time * (10f + 30f * (1f - Mathf.Clamp01(left / shotFuse)))));
            if (Time.time >= nextSpit)
            {
                CombatFx.FuseBurn(transform.position + Vector3.up * 0.8f);
                nextSpit = Time.time + 0.06f;
            }

            if (left <= 0f)
                Detonate();
        }

        // Goes off now.
        public void Detonate()
        {
            if (Detonated)
                return;
            Detonated = true;
            enabled = false;
            if (ring != null)
                Destroy(ring.gameObject);

            Vector3 at = transform.position;
            Blast.Explode(at, damage, radius, gameObject);
            Vector3 centre = at;
            centre.y = Storeys.GroundAt(at, 0f) + 0.35f;
            CombatFx.BigExplosion(centre, radius, big);
        }
    }
}
