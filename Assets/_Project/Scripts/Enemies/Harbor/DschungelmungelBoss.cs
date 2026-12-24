using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Raid;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Dschungelmungel. Manfred Ungel, cook of the Queen of Bananas, "M. Ungel" on the payroll, stayed when the ship was
    // given up: somebody had to water the plants. The jungle thanked him for it. His parrot calls every attack; the ground
    // shows it too, and the ground never lies. What he does is in DschungelmungelBoss.Attacks and .Green, what comes next in
    // DschungelmungelPlan, all shapes and times in MungelMath. Men come to him like to every boss (BossBase).
    public sealed partial class DschungelmungelBoss : BossBase, IDamageModifier
    {
        [Header("Models")]
        [SerializeField] GameObject parrotModel;
        [SerializeField] GameObject gertrudeModel;
        [SerializeField] GameObject nutModel;
        [SerializeField] GameObject goldModel;
        [SerializeField] GameObject mangoModel;
        [SerializeField] GameObject peelModel;
        [SerializeField] GameObject rootModel;
        [SerializeField] GameObject bushModel;
        [SerializeField] GameObject vineModel;
        [SerializeField] GameObject bulbModel;
        [SerializeField] GameObject postModel;
        [SerializeField] GameObject blossomModelA;
        [SerializeField] GameObject blossomModelB;

        [Header("Damage")]
        [SerializeField, Min(0f)] float nutDamage = 22f;
        [SerializeField, Min(0f)] float chargeDamage = 26f;
        [SerializeField, Min(0f)] float swingDamage = 24f;
        [SerializeField, Min(0f)] float landDamage = 20f;
        [SerializeField, Min(0f)] float drumDamage = 16f;
        [SerializeField, Min(0f)] float fruitDamage = 14f;
        [SerializeField, Min(0f)] float rootDamage = 16f;
        [SerializeField, Min(0f)] float whipDamage = 8f;
        [SerializeField, Min(0f)] float hugDamage = 6f;
        [SerializeField, Min(0f)] float jumpDamage = 26f;
        [SerializeField, Min(0f)] float seedDamage = 12f;
        [SerializeField, Min(0f)] float vineDamage = 28f;

        [Header("What his own things do to him")]
        [SerializeField, Min(0f)] float goldenHit = 70f;
        [SerializeField, Min(0f)] float throneFall = 60f;

        const float LastWordsAfter = 1.9f, Settle = 1.5f, FallSpeed = 22f, LandShove = 7f;
        const string Offended = "UNGH!";

        // Warn: announced. Run: it happens. Follow: he gathers himself.
        enum Step { Warn, Run, Follow }

        // In Old Gertrude: not there, in her mouth, on the way out.
        enum Mouth { None, Chewed, Flying }

        readonly List<Health> struck = new List<Health>();
        DschungelmungelPlan plan;
        ParrotTongue tongue;
        MungelOutfit outfit;
        MungelArena arena;
        MungelAttack attack;
        Step step;
        Mouth mouth;
        Vector3 direction, slideWay, spitFrom, spitTo;
        float start, dazedAt, dazeSeconds, dazedUntil = float.NegativeInfinity, calmUntil, looksUntil, rest, height, mouthSince;
        bool fired, dazeSkipped, slipped, wasLeashed, raging, over;

        public override BossKind Kind => BossKind.Dschungelmungel;
        protected override float[] PhaseAt => DschungelmungelPlan.Phases;

        protected override float VaultDamage => 24f;
        protected override bool MayVault => !IsStunned && mouth == Mouth.None && Time.time >= calmUntil && Time.time >= looksUntil;
        protected override float BasePace => DschungelmungelPlan.Tempo(Missing);
        // the plan decides how long he breathes
        protected override float Rest => 0.1f;
        protected override string VaultLine => parrot != null && parrot.Sits ? "MAKE ROOM!" : Offended;

        float Missing => 1f - Body.Fraction;
        float Power => DschungelmungelPlan.Power(Missing);

        public bool IsStunned => Time.time < dazedUntil;

        // Nothing gets at him in her mouth, and up on the vine only its bulbs count.
        public float DamageFactor(in DamageInfo info) => mouth != Mouth.None || throned ? 0f : IsStunned ? MungelMath.DazeFactor : 1f;

        protected override void Awake()
        {
            base.Awake();
            plan = new DschungelmungelPlan(Random.Range(0, int.MaxValue));
            tongue = new ParrotTongue(Random.Range(0, int.MaxValue));
            // without his clothes the fight is the same
            if (!TryGetComponent(out outfit))
                outfit = null;
            Body.Damaged += Hurt;
        }

        protected override void Start()
        {
            base.Start();
            Vector3 home = Home;
            home.y = AbilityFx.GroundUnder(transform).y;
            arena = new MungelArena(home);
            MakeTools();
        }

        protected override void PhaseStarted(int phase)
        {
            // whatever he was at, this comes first
            if (Busy && !IsVaulting)
                Break();
            raging = true;
            calmUntil = Time.time + Settle;
            outfit?.Phase(phase);
            AbilityFx.Shout(Self, phase == 1 ? "It grows. It ALL grows!" : "I AM THE JUNGLE!", AbilityFx.Gas);
            PaulingoFire.Sound("mungel_phase", "storm_gust", transform.position, 0.9f, 0.8f);
        }

        protected override bool Fight(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
            // Update moves him
            if (mouth != Mouth.None)
                return true;
            if (raging)
            {
                raging = false;
                if (Shows(BossMove.Rage))
                    outfit?.Play(BossMove.Rage);
            }
            if (IsStunned)
            {
                Daze(now, dt);
                return true;
            }
            if (now < calmUntil)
            {
                Hold(target.transform.position, 0.5f, dt);
                return true;
            }
            if (now < looksUntil)
            {
                // where did he go?
                Hold(parrot != null ? parrot.transform.position : target.transform.position, 0.6f, dt);
                return true;
            }
            if (!Busy && MayAttack)
            {
                var sight = new MungelSight
                {
                    Distance = distance, Missing = Missing, Rains = monsoon.Runs, Peels = peels.Any,
                    HasLianas = arena.IsGrove && MungelMath.Post(HarborPlan.LianaPosts, arena, transform.position, target.transform.position) >= 0
                };
                Begin(plan.Next(now, Phase, sight), target);
            }
            if (!Busy)
                return false;
            Attack(target, now - start, dt);
            return true;
        }

        void Go(Step next)
        {
            step = next;
            start = Time.time;
        }

        // The clip, and what he has in his hands during it.
        void Play(BossMove move, float age = 0f)
        {
            Show(move, age);
            outfit?.Play(move, age);
        }

        // It is through: the rest of the clip still belongs to it.
        void End()
        {
            over = true;
            AttackEnds();
            over = false;
        }

        // ----- dazed -----

        // onBack: he lies there and kicks. slide: metres and way he slides at first.
        void Stagger(float seconds, bool onBack, string line, Vector3 slide = default)
        {
            rest = 0f;
            End();
            dazedAt = Time.time;
            dazeSeconds = seconds;
            dazedUntil = dazedAt + seconds;
            dazeSkipped = false;
            slipped = onBack;
            slideWay = slide;
            looksUntil = 0f;
            Play(onBack ? BossMove.Slip : BossMove.Stun);
            AbilityFx.Shout(Self, line, AbilityFx.Current);
        }

        void Daze(float now, float dt)
        {
            float age = now - dazedAt, clip = MungelMath.DazeClip(slipped, age, dazeSeconds);
            BossMove move = slipped ? BossMove.Slip : BossMove.Stun;
            bool skip = !dazeSkipped && age >= MungelMath.DazeSkipsAt(slipped);
            dazeSkipped |= skip;
            if ((skip || !Shows(move)) && clip < MungelMath.StunClip - 0.4f)
                Play(move, clip);
            float slides = 1f - age / MungelMath.SlideSeconds;
            if (slides > 0f && slideWay != Vector3.zero)
                Self.AbilityMove(slideWay * (2f * slides / MungelMath.SlideSeconds / Mathf.Max(0.1f, Self.MovePace)));
            else
                Hold(transform.position, 0f, dt);
        }

        // ----- hurting -----

        // A blow with a shove that ends on the clearing. False: he rolled, or it was not his enemy.
        bool Strike(Health victim, Vector3 from, float damage, Vector3 way, float speed)
        {
            if (!AbilityFx.Hurt(victim, from, damage * Power, gameObject, Self.Faction))
                return false;
            if (!victim.IsDead && !MungelHold.Has(victim))
                Push(victim, way, arena.Shove(victim.transform.position, way, speed));
            return true;
        }

        static void Push(Health victim, Vector3 way, float speed)
        {
            if (speed > 0.5f)
                KnockbackReceiver.Throw(victim.gameObject, way * speed);
        }

        // Everybody but himself, last one first: a blow may take somebody off the list.
        static IEnumerable<Health> Others(GameObject self)
        {
            for (int i = Health.Active.Count - 1; i >= 0; i--)
                if (i < Health.Active.Count && Health.Active[i].gameObject != self && !Health.Active[i].IsDead)
                    yield return Health.Active[i];
        }

        // Everybody in a circle on the ground, unless a wall is in between.
        void Circle(Vector3 ground, float radius, float damage, float speed)
        {
            foreach (Health victim in Others(gameObject))
                if (!struck.Contains(victim) && BossMath.FlatDistance(victim.transform.position, ground) <= radius && !Blast.Shielded(ground, victim))
                    Strike(victim, ground, damage, BlastMath.ThrowDirection(ground, victim.transform.position, transform.forward), speed);
        }

        // The jump over things shoves everybody the same way (BossBase): what would go over the edge is taken back.
        protected override void Vaulted(Vector3 ground)
        {
            foreach (Health victim in Others(gameObject))
            {
                Vector3 at = victim.transform.position;
                if (BossMath.FlatDistance(at, ground) > VaultMath.Radius || !victim.TryGetComponent(out KnockbackReceiver knock) || !knock.IsStaggered)
                    continue;
                Vector3 way = BlastMath.ThrowDirection(ground, at, Vector3.forward);
                Push(victim, -way, VaultMath.Shove - arena.Shove(at, way, VaultMath.Shove));
            }
        }

        // ----- always -----

        Vector3 OnGround(Vector3 at) => new Vector3(at.x, arena.Centre.y, at.z);

        // His middle when he stands here.
        Vector3 Stand(Vector3 ground) => new Vector3(ground.x, arena.Centre.y + Storeys.CentreHeight * transform.lossyScale.y, ground.z);

        void Lift(float metres)
        {
            height = metres;
            outfit?.Lift(metres);
        }

        // In the air or not to be seen: nobody means the parrot, and nothing throws him down.
        bool Away => height > 0.05f || mouth != Mouth.None || throned || hidden;

        protected override void Update()
        {
            base.Update();
            float dt = Time.deltaTime;
            // broken off in the air: he comes down
            if (height > 0f && !flies)
                Lift(Mathf.Max(0f, height - FallSpeed * dt));
            grove?.Tick();
            if (Body.IsDead)
                return;
            TickTools(dt);
            if (Self.Target != null && Self.Target.Team == Team.Player)
                shots.Watch(Self.Target);
            TickMouth(Time.time);
            if (Leashed == wasLeashed)
                return;
            wasLeashed = Leashed;
            if (!Leashed)
                return;
            // the player is gone: nothing lies on behind him, and the next fight begins from the start
            if (Busy)
                Break();
            dazedUntil = calmUntil = looksUntil = float.NegativeInfinity;
            Clean();
            if (gertrude != null)
                gertrude.Refresh();
            if (parrot != null)
                parrot.Refresh();
            plan.Reset();
        }

        void Hurt(Health body, DamageInfo info)
        {
            squeezed += info.Amount;
            // hit in the bush: there he is
            if (hidden && step == Step.Run)
                foundOut = true;
        }

        // Also after every attack that ran to its end.
        protected override void Interrupt()
        {
            base.Interrupt();
            Self.KeepsTrack = false;
            PutAway();
            if (!over)
                outfit?.Stop();
            if (fired)
                plan.Done(attack, Time.time, Phase, Missing, rest);
            else
                plan.Broken(attack, Time.time, Phase, Missing);
            rest = 0f;
            fired = false;
            attack = MungelAttack.None;
        }

        protected override void Dead()
        {
            dazedUntil = float.NegativeInfinity;
            Clean();
            shots?.Release();
            outfit?.Die();
            if (gertrude != null)
                gertrude.Calm();
            // up, once round, and down on the shoulder of the man who takes his mask off
            if (parrot != null)
                parrot.Fly(LastWordsAfter);
            Invoke(nameof(LastWords), LastWordsAfter);
        }

        // Everything he ever watered opens.
        void LastWords()
        {
            AbilityFx.Shout(Self, "Who waters them now?", AbilityFx.Order);
            PaulingoFire.Sound("mungel_grove_blooms", "loot_reveal", transform.position, 0.6f, 0.8f);
            grove?.OpenAll();
        }

        void OnDisable()
        {
            if (holding != null)
                holding.LetGo();
            holding = null;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (Body != null)
                Body.Damaged -= Hurt;
            DestroyTools();
        }
    }
}
