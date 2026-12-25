using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // The bomber's vest (GDD "Sprengstoff"): RangedEnemy lights the fuse next to the player, the vest blinks and shows its
    // blast ring for FuseSeconds, then goes off and hurts everyone around, enemies too. Shot before that, it goes off where
    // the bomber falls, a moment later. Blasts hit vests three times as hard, so bombers standing together go off in a chain.
    // The player gets the kills of the blast only if the player brought the bomber down (IKillCreditRelay); a bomber that
    // reaches the player and goes off gives nobody a kill.
    [RequireComponent(typeof(Health))]
    public class ExplosiveVest : MonoBehaviour, IDamageModifier, IKillCreditRelay
    {
        public const float BlastSensitivity = 3f;

        [SerializeField, Min(1f)] float damage = 45f;
        [SerializeField, Min(0.5f)] float radius = 3.5f;
        [SerializeField, Min(0.1f)] float fuseSeconds = 0.9f;
        [SerializeField, Min(0f)] float chainDelay = 0.15f;

        static readonly Color VestColor = new Color(0.95f, 0.75f, 0.1f);
        static readonly Color Charge = new Color(0.85f, 0.15f, 0.1f);
        static readonly Color LightOn = new Color(1f, 0.1f, 0.05f);

        Health health;
        HitFlash flash;
        Transform blinker;
        Transform ring;
        float fuseEnd = float.PositiveInfinity;
        float nextBlink;

        public float Damage => damage;
        public float Radius => radius;
        public float FuseSeconds => fuseSeconds;
        public bool IsLit => !float.IsPositiveInfinity(fuseEnd);
        public bool Detonated { get; private set; }
        public bool CreditsPlayer { get; private set; }
        public Health Creditor { get; private set; }

        void Awake()
        {
            health = GetComponent<Health>();
            flash = GetComponent<HitFlash>();
        }

        void OnEnable() => health.Died += OnDied;

        void OnDisable() => health.Died -= OnDied;

        void Start()
        {
            Transform chest = EnemyAccents.Chest(gameObject);
            EnemyAccents.Attach(gameObject, chest, "Vest", PrimitiveType.Cube, new Vector3(0f, -0.04f, 0.02f), new Vector3(0.68f, 0.52f, 0.5f), VestColor);
            EnemyAccents.Attach(gameObject, chest, "Charge L", PrimitiveType.Cylinder, new Vector3(-0.15f, -0.04f, 0.29f), new Vector3(0.13f, 0.2f, 0.13f), Charge);
            EnemyAccents.Attach(gameObject, chest, "Charge R", PrimitiveType.Cylinder, new Vector3(0.15f, -0.04f, 0.29f), new Vector3(0.13f, 0.2f, 0.13f), Charge);
            blinker = EnemyAccents.Attach(gameObject, chest, "Vest Light", PrimitiveType.Sphere, new Vector3(0f, 0.2f, 0.28f), Vector3.one * 0.15f, LightOn, glow: true);
            flash?.Refresh();
        }

        public float DamageFactor(in DamageInfo info) => info.Has(DamageFlags.Explosive) ? BlastSensitivity : 1f;

        // Next to the player: the countdown starts, readable by blinking, a red ring of the blast and the bomber's flash.
        public void LightFuse()
        {
            if (IsLit || Detonated)
                return;

            fuseEnd = Time.time + fuseSeconds;
            ring = EnemyAccents.Ring(transform, radius / Mathf.Max(0.01f, transform.lossyScale.x), 0.05f, LightOn, glow: true);
            flash?.Flash(LightOn, fuseSeconds);
            CombatFx.PlaySound(FxSynth.Sound.Whoosh, transform.position, 0.6f, 1.6f);
        }

        void OnDied(Health source)
        {
            // shot (or caught in a blast) before it went off: it goes off where it fell, a moment later
            if (!Detonated)
                fuseEnd = Mathf.Min(fuseEnd, Time.time + chainDelay);
        }

        void Update()
        {
            if (Detonated)
                return;

            if (blinker != null && IsLit && Time.time >= nextBlink)
            {
                blinker.gameObject.SetActive(!blinker.gameObject.activeSelf);
                nextBlink = Time.time + 0.08f;
            }

            if (Time.time >= fuseEnd)
                Detonate();
        }

        // Goes off now: hurts everyone in the radius (falloff like a grenade), the bomber dies, the vest is gone. Breaks
        // cover, sets off barrels and throws bodies (Blast).
        public void Detonate()
        {
            if (Detonated)
                return;
            Detonate(new List<Health>(Health.Active));
            Vector3 at = transform.position;
            Destructible.BlastAll(at, damage, radius, gameObject);
            Combat.Blast.Throw(at, radius, new List<Health>(Health.Active));
        }

        // The same with a given list of who could be hurt (tests).
        public void Detonate(IEnumerable<Health> victims)
        {
            if (Detonated)
                return;
            Detonated = true;

            if (health == null)
                health = GetComponent<Health>();
            // decided before the bomber's own death below, which would point back at this vest
            CreditsPlayer = health.IsDead && KillCredit.IsPlayerKill(health.LastDamage);
            Creditor = CreditsPlayer ? KillCredit.Killer(health.LastDamage) : null;
            Vector3 at = transform.position;
            Blast(at, damage, radius, gameObject, victims, health);
            if (!health.IsDead)
                health.TakeDamage(new DamageInfo(health.Current * 10f + 1f, health.Team == Team.Enemy ? Team.Player : Team.Enemy, at, gameObject));

            if (ring != null)
                Destroy(ring.gameObject);
            foreach (Transform part in GetComponentsInChildren<Transform>(true))
                if (part.name.StartsWith("Vest") || part.name.StartsWith("Charge"))
                    part.gameObject.SetActive(false);

            Vector3 centre = at;
            centre.y = Storeys.GroundAt(at, 0f) + 0.3f;
            CombatFx.Explosion(centre, radius);
            CombatFx.Shake(0.5f, 0.3f);
        }

        // Damage for everyone around: the player and enemies alike. Returns how many were hurt.
        public static int Blast(Vector3 at, float damage, float radius, GameObject source, Health except = null) =>
            Blast(at, damage, radius, source, new List<Health>(Health.Active), except);

        public static int Blast(Vector3 at, float damage, float radius, GameObject source, IEnumerable<Health> victims, Health except) =>
            Combat.Blast.Hurt(at, damage, radius, source, victims as IReadOnlyList<Health> ?? new List<Health>(victims), except);

        // Full damage in the middle, 35 % at the edge, nothing outside (as a grenade).
        public static float DamageAt(float distance, float damage, float radius) => BlastMath.DamageAt(distance, damage, radius);
    }
}
