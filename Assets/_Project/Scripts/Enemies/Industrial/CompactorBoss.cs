using Dustline.Combat;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Enemies
{
    // The Compactor hides behind a car door (ShieldPlate) and shoots scrap at short range. He charges down a lane: when
    // that ends at a wall he is stunned, the door is down and everything hurts him double. His magnet pulls the player
    // in, and below half his health the crane throws cubes of scrap that stay as cover, and stop his charge too.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class CompactorBoss : BossBase, IDamageModifier
    {
        // The crane of the map may swing to this point. The cube itself comes from here.
        public static event System.Action<Vector3> CubeThrown;

        [SerializeField, Min(0f)] float chargeDamage = 45f;
        [SerializeField, Min(1f)] float chargeLength = 14f;
        [SerializeField, Min(0f)] float cubeDamage = 35f;
        [SerializeField, Min(0.5f)] float cubeRadius = 2.5f;

        public const float ChargeWarn = 0.9f;
        const float ChargeSpeed = 9f;
        const float ChargeEvery = 6.5f;
        // below half his health a charge that hit no wall is followed by a second one
        const float ChargeAgain = 0.5f;
        const float ChargeWidth = 2.2f;
        public const float MagnetWarn = 0.8f;
        public const float MagnetSeconds = 2f;
        const float MagnetSpeed = 2.2f;
        const float MagnetRange = 9f;
        const float MagnetEvery = 11f;
        const float CubeEvery = 7f;
        public const float CubeWarn = 1.3f;

        static readonly float[] phases = { 0.5f };

        enum Attack { Charge, Magnet }

        readonly ChargeState charge = new ChargeState(ChargeWarn, ChargeSpeed, BossMath.StunSeconds);
        readonly ScrapCube[] cubes = new ScrapCube[2];
        GroundMark lane, pull;
        ShieldPlate shield;
        Attack attack;
        Vector3 direction, last;
        CharacterController pulled;
        float way, start, nextCharge = float.PositiveInfinity, nextMagnet, nextCube;
        bool struck, again, dizzy;

        public override BossKind Kind => BossKind.Compactor;
        protected override float[] PhaseAt => phases;
        protected override float VaultDamage => 34f;
        protected override string VaultLine => "FLATTEN!";
        protected override BossMove VaultMove => BossMove.Warn;
        protected override float BasePace => 1f + 0.2f * Phase;
        public bool IsStunned => charge.Step == ChargeStep.Stunned;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => CubeThrown = null;

        public float DamageFactor(in DamageInfo info) => IsStunned ? BossMath.StunFactor : 1f;

        protected override void Awake()
        {
            base.Awake();
            shield = GetComponent<ShieldPlate>();
        }

        protected override void PhaseStarted(int phase) => nextCube = Time.time + 1f;

        protected override bool Fight(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
            if (float.IsPositiveInfinity(nextCharge))
            {
                nextCharge = now + 4f;
                nextMagnet = now + 8f;
            }

            // the crane works while he fights on
            if (Phase >= 1 && now >= nextCube && !IsStunned)
            {
                nextCube = now + CubeEvery;
                ThrowCube(AbilityFx.GroundUnder(target.transform));
            }

            if (MayAttack && clearShot)
            {
                if (now >= nextCharge && distance > 3.5f && distance < chargeLength)
                    BeginCharge(target);
                else if (now >= nextMagnet && distance > 3f && distance < MagnetRange)
                {
                    attack = Attack.Magnet;
                    start = now;
                    pulled = target.GetComponent<CharacterController>();
                    AttackStarts("COME HERE!", AbilityFx.Danger, MagnetWarn);
                    Show(BossMove.Magnet);
                }
            }
            if (!Busy)
                return false;

            if (attack == Attack.Charge)
                Charge(dt);
            else
                Magnet(target, distance, dt);
            return true;
        }

        // ----- charge -----

        void BeginCharge(Health target)
        {
            attack = Attack.Charge;
            struck = false;
            direction = DirectionTo(target.transform.position);
            float body = 0.5f * transform.lossyScale.x;
            // the lane is drawn as far as he can run
            way = Mathf.Min(chargeLength, AbilityFx.FreeWay(transform.position, direction, chargeLength + body, body * 0.8f) + body);
            charge.Begin(chargeLength);
            last = transform.position;
            AttackStarts("CRUSH!", AbilityFx.Danger, ChargeWarn);
            Show(BossMove.Warn);
        }

        void Charge(float dt)
        {
            bool running = charge.Step == ChargeStep.Run;
            bool wall = running && AbilityFx.FreeWay(transform.position, direction, 0.35f + ChargeSpeed * dt, 0.4f * transform.lossyScale.x) < 0.3f + ChargeSpeed * dt;
            float speed = charge.Tick(dt, wall);

            if (charge.Step == ChargeStep.Warn)
            {
                Hold(transform.position + direction, 3f, dt);
                lane ??= Keep(GroundMark.Lane(AbilityFx.Danger));
                lane.ShowLane(AbilityFx.GroundUnder(transform), direction, ChargeWidth, way, charge.Warned);
                last = transform.position;
                return;
            }

            if (charge.Step == ChargeStep.Run && !Shows(BossMove.Run))
                Show(BossMove.Run);
            if (running && !struck)
                Trample();
            // the frame in which the warning ends has no speed yet, but the run has begun
            if (speed > 0f || charge.Step == ChargeStep.Run)
            {
                // the lane says how far and how fast, whatever his pace
                Self.AbilityMove(direction * (speed / Self.MovePace));
                return;
            }

            if (charge.Step == ChargeStep.Stunned)
            {
                dizzy = true;
                if (running)
                {
                    Show(BossMove.Stun);
                    lane?.Hide();
                    if (shield != null)
                        shield.Lowered = true;
                    Flash?.Flash(AbilityFx.Current, 0.4f);
                    AbilityFx.Shout(Self, "Ugh... my head...", AbilityFx.Current);
                    CombatFx.Shatter(transform.position + direction * 0.8f, DestructibleKind.Wood, new Color(0.54f, 0.3f, 0.17f), 1.2f);
                    CombatFx.Shake(0.5f, 0.3f);
                }
                else if (!Shows(BossMove.Stun))
                {
                    // he was thrown or out of sight meanwhile and is still dizzy
                    Show(BossMove.Stun, 0.6f);
                }
                Hold(transform.position, 0f, dt);
                return;
            }

            again = Phase > 0 && !again && !dizzy;
            dizzy = false;
            nextCharge = Time.time + (again ? ChargeAgain : ChargeEvery);
            if (shield != null)
                shield.Lowered = false;
            AttackEnds();
        }

        // Everyone on the way of this frame, once per charge.
        void Trample()
        {
            Vector3 here = transform.position;
            Vector3 ground = AbilityFx.GroundUnder(transform);
            float gone = BossMath.FlatDistance(last, here) + 0.6f;
            for (int i = Health.Active.Count - 1; i >= 0; i--)
            {
                if (i >= Health.Active.Count)
                    continue;
                Health victim = Health.Active[i];
                if (victim == Body || !BossMath.InLane(last, direction, victim.transform.position, gone, ChargeWidth * 0.5f))
                    continue;
                // thrown to the side he stands on, out of the way
                Vector3 side = victim.transform.position - here;
                side -= direction * Vector3.Dot(side, direction);
                struck |= AbilityFx.Hurt(victim, ground, chargeDamage, gameObject, Self.Faction);
                if (struck && !victim.IsDead && !victim.IsInvulnerable)
                    KnockbackReceiver.Throw(victim.gameObject, (BlastMath.ThrowDirection(Vector3.zero, side, Vector3.Cross(Vector3.up, direction)) + direction * 0.4f).normalized * 11f);
            }
            last = here;
        }

        // ----- magnet -----

        void Magnet(Health target, float distance, float dt)
        {
            float now = Time.time;
            float age = now - start;
            Hold(target.transform.position, 0.8f, dt);
            // rings run towards him, that is the way the pull goes
            pull ??= Keep(GroundMark.Disc(AbilityFx.Danger));
            pull.ShowDisc(AbilityFx.GroundUnder(transform), Mathf.Lerp(MagnetRange, 1.2f, Mathf.Repeat(age * 1.6f, 1f)), 0f);
            if (age < MagnetWarn)
                return;

            // out of reach or dodging: the pull lets go of him
            if (distance > 1.8f && distance <= MagnetRange && pulled != null && pulled.enabled && !target.IsInvulnerable)
                pulled.Move(-DirectionTo(target.transform.position) * (MagnetSpeed * dt));
            if (age >= MagnetWarn + MagnetSeconds)
            {
                nextMagnet = now + MagnetEvery;
                // pulled in, now run him over
                nextCharge = Mathf.Min(nextCharge, now + 1f);
                AttackEnds();
            }
        }

        // ----- crane -----

        void ThrowCube(Vector3 ground)
        {
            for (int i = 0; i < cubes.Length; i++)
            {
                if (cubes[i] == null)
                    cubes[i] = ScrapCube.Create();
                if (!cubes[i].IsIdle)
                    continue;
                cubes[i].Drop(ground, CubeWarn, cubeDamage, cubeRadius, gameObject, Self.Faction);
                AbilityFx.Shout(Self, "DROP IT!", AbilityFx.Heat);
                Show(BossMove.Crane);
                CubeThrown?.Invoke(ground);
                return;
            }
        }

        protected override void Interrupt()
        {
            base.Interrupt();
            // a blast or a lost sight does not wake him up: the stun goes on when the fight does
            if (IsStunned && !Body.IsDead)
            {
                Busy = true;
                return;
            }
            // a blast in the middle of a run ends it; the next one takes its time
            if (charge.Step != ChargeStep.Idle)
                nextCharge = Time.time + ChargeEvery;
            charge.Cancel();
            if (shield != null)
                shield.Lowered = false;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            foreach (ScrapCube cube in cubes)
                if (cube != null)
                    Destroy(cube.gameObject);
        }
    }

    // A pressed car from the crane: a shadow that fills, the fall, and then a block of cover for a while.
    public sealed class ScrapCube : MonoBehaviour
    {
        const float Size = 1.7f;
        const float FallSeconds = 0.45f;
        const float DropHeight = 11f;
        const float StaySeconds = 12f;

        static readonly Color Rust = new Color(0.54f, 0.29f, 0.16f);

        GroundMark mark;
        Transform block;
        BoxCollider wall;
        NavMeshObstacle obstacle;
        Vector3 ground;
        float start, lands, gone, damage, radius;
        GameObject source;
        Faction side;
        bool landed;

        public bool IsIdle => !gameObject.activeSelf;

        public static ScrapCube Create()
        {
            var go = new GameObject("Scrap Cube");
            var cube = go.AddComponent<ScrapCube>();
            cube.Build();
            go.SetActive(false);
            return cube;
        }

        void Build()
        {
            mark = GroundMark.Disc(AbilityFx.Danger);
            block = new GameObject("Block").transform;
            block.SetParent(transform, false);
            EnemyAccents.Part(block, "Core", PrimitiveType.Cube, new Vector3(0f, Size * 0.5f, 0f), Vector3.one * Size, Rust);
            EnemyAccents.Part(block, "Door", PrimitiveType.Cube, new Vector3(0.1f, Size * 0.55f, -Size * 0.5f), new Vector3(1.1f, 0.8f, 0.1f), new Color(0.24f, 0.37f, 0.47f));
            EnemyAccents.Part(block, "Bonnet", PrimitiveType.Cube, new Vector3(-0.2f, Size, 0.15f), new Vector3(1f, 0.1f, 1.1f), new Color(0.42f, 0.45f, 0.47f));
            wall = gameObject.AddComponent<BoxCollider>();
            wall.center = new Vector3(0f, Size * 0.5f, 0f);
            wall.size = Vector3.one * Size;
            obstacle = gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = wall.center;
            obstacle.size = wall.size;
            obstacle.carving = true;
            wall.enabled = obstacle.enabled = false;
        }

        public void Drop(Vector3 at, float warn, float hitDamage, float hitRadius, GameObject owner, Faction faction)
        {
            ground = at;
            start = Time.time;
            lands = start + warn;
            damage = hitDamage;
            radius = hitRadius;
            source = owner;
            side = faction;
            landed = false;
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, Random.Range(0, 4) * 90f + Random.Range(-12f, 12f), 0f));
            block.gameObject.SetActive(false);
            wall.enabled = obstacle.enabled = false;
            gameObject.SetActive(true);
        }

        void OnDestroy() => mark?.Destroy();

        void Update()
        {
            float now = Time.time;
            if (!landed)
            {
                mark.ShowDisc(ground, radius, Mathf.InverseLerp(start, lands, now));
                float left = lands - now;
                if (left < FallSeconds)
                {
                    block.gameObject.SetActive(true);
                    float t = Mathf.Clamp01(left / FallSeconds);
                    block.localPosition = Vector3.up * (DropHeight * (1f - (1f - t) * (1f - t)));
                }
                if (left > 0f)
                    return;

                landed = true;
                gone = now + StaySeconds;
                block.localPosition = Vector3.zero;
                mark.Hide();
                AbilityFx.HurtCircle(ground, radius, damage, source, side, 9f);
                CombatFx.Explosion(ground + Vector3.up * 0.2f, radius * 0.7f);
                CombatFx.Shake(0.4f, 0.25f);
                NoiseBus.Emit(ground, NoiseBus.EnemyShot);
                return;
            }

            // solid only when nobody stands inside, so it never locks anyone in
            if (!wall.enabled && Clear())
                wall.enabled = obstacle.enabled = true;

            if (now >= gone)
            {
                CombatFx.Shatter(ground + Vector3.up * 0.8f, DestructibleKind.Wood, Rust, 1.4f);
                wall.enabled = obstacle.enabled = false;
                gameObject.SetActive(false);
            }
        }

        bool Clear()
        {
            for (int i = 0; i < Health.Active.Count; i++)
            {
                Health body = Health.Active[i];
                if (body.IsDead || BossMath.FlatDistance(body.transform.position, ground) > Size * 0.5f * 1.42f + 0.6f || !Storeys.Same(body.transform.position.y, ground.y + 1.1f))
                    continue;
                // gently out of the way
                KnockbackReceiver.Throw(body.gameObject, BlastMath.ThrowDirection(ground, body.transform.position, Vector3.right) * 4f);
                return false;
            }
            return true;
        }
    }
}
