using System.Collections.Generic;
using Dustline.Audio;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Bullnuss: Bruno Nussbaum, strong man at the fair and doorman of the town hall. On the night of the evacuation the
    // mayor asked him to hold the door until he was back. He still holds it. He rushes at whoever comes in, and the columns
    // of his own hall are what stops him: bait him into one, and he is dazed. What he does is in BullnussBoss.Attacks, what
    // comes next in BullnussPlan, all shapes and times in BullnussMath. He never calls for help.
    public sealed partial class BullnussBoss : BossBase, IDamageModifier
    {
        [SerializeField] GameObject nutModel;
        [SerializeField] GameObject stoneModel;
        [SerializeField] GameObject splinterModel;
        [SerializeField, Min(0f)] float rushDamage = 40f;
        [SerializeField, Min(0f)] float nutDamage = 30f;
        [SerializeField, Min(0f)] float pullDamage = 22f;
        [SerializeField, Min(0f)] float carouselDamage = 28f;
        [SerializeField, Min(0f)] float crackerDamage = 38f;
        [SerializeField, Min(0f)] float crackDamage = 16f;
        [SerializeField, Min(0f)] float bellDamage = 20f;
        [SerializeField, Min(0f)] float doormanDamage = 35f;
        [SerializeField, Min(0f)] float stoneDamage = 20f;
        [SerializeField, Min(0f)] float splinterDamage = 12f;

        // without the iron on his shoulders every hit goes a little deeper
        public const float BareFactor = 1.15f;
        const float LookEvery = 0.12f, LastWordsAfter = 1.9f;

        // Warn: announced. Run: it happens. Wait, Back: the nut lies out there, and comes home. Follow: he gathers himself.
        enum Step { Walk, Warn, Run, Wait, Back, Follow }

        readonly RunnerWatch runner = new RunnerWatch();
        readonly EnemyNavigator walk = new EnemyNavigator();
        readonly List<HallColumn> columns = new List<HallColumn>();
        readonly List<Vector3> columnSpots = new List<Vector3>(), solidSpots = new List<Vector3>();
        readonly List<Health> struck = new List<Health>();
        BullnussPlan plan;
        BullnussOutfit outfit;
        BullnussAttack attack;
        Step step;
        Rect field;
        Vector3 direction;
        float start, nextLook, dazedAt, dazeSeconds, dazedUntil = float.NegativeInfinity, rest, restUntil;
        bool fired, shells = true, hidden, dazeSkipped, wasLeashed;

        public override BossKind Kind => BossKind.Bullnuss;
        protected override float[] PhaseAt => BullnussPlan.Phases;

        protected override float VaultDamage => 26f;
        protected override bool MayVault => !IsStunned && Time.time >= restUntil;
        protected override float BasePace => BullnussPlan.Pace(Phase, shells);
        // the plan decides how long he breathes
        protected override float Rest => 0.1f;
        protected override string VaultLine => "MIND THE STEP!";

        public bool IsStunned => Time.time < dazedUntil;
        // the shells are closed in front of him
        public bool IsShut => attack == BullnussAttack.HardShell && step == Step.Run;

        public float DamageFactor(in DamageInfo info)
        {
            float factor = (IsStunned ? BullnussMath.StunFactor : 1f) * (shells ? 1f : BareFactor);
            return IsShut && Before(info) ? 0f : factor;
        }

        // Did this hit come from where the shells are? Bullets end on the shield itself, this is for all the rest.
        bool Before(in DamageInfo info)
        {
            Vector3 from = info.Source != null && info.Source != gameObject ? info.Source.transform.position : info.HitPoint;
            return BullnussMath.ShellStops(transform.forward, from - transform.position);
        }

        protected override void Awake()
        {
            base.Awake();
            plan = new BullnussPlan(Random.Range(0, int.MaxValue));
            // without his clothes the fight is the same
            if (!TryGetComponent(out outfit))
                outfit = null;
        }

        protected override void Start()
        {
            base.Start();
            field = BullnussMath.Field(Home);
            MakeTools();
        }

        protected override void PhaseStarted(int phase) =>
            AbilityFx.Shout(Self, phase == 1 ? "He said ten minutes." : "I was told to hold this door.", AbilityFx.Order);

        protected override bool Fight(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
            if (IsStunned)
            {
                Daze(now, dt);
                return true;
            }

            if (!Busy && MayAttack && now >= restUntil)
            {
                if (now >= nextLook)
                {
                    nextLook = now + LookEvery;
                    SeeColumns();
                    hidden = BullnussMath.Crosses(transform.position, target.transform.position, columnSpots);
                }
                Begin(plan.Next(now, Phase, new BullnussSight { Distance = distance, Circling = runner.Circling, Hidden = hidden, Shells = shells }), target);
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

        // ----- dazed -----

        void Stagger(float seconds, string line)
        {
            rest = 0f;
            AttackEnds();
            if (seconds <= 0f)
                return;
            dazedAt = Time.time;
            dazeSeconds = seconds;
            dazedUntil = dazedAt + seconds;
            dazeSkipped = false;
            Show(BossMove.Stun);
            AbilityFx.Shout(Self, line, AbilityFx.Current);
        }

        void Daze(float now, float dt)
        {
            float age = now - dazedAt;
            bool skip = !dazeSkipped && age >= BullnussMath.DazeBreath;
            dazeSkipped |= skip;
            if (skip || !Shows(BossMove.Stun))
                Show(BossMove.Stun, BullnussMath.DazeClip(age, dazeSeconds));
            Hold(transform.position, 0f, dt);
        }

        // ----- what he knows of his hall -----

        void SeeColumns()
        {
            columns.Clear();
            columnSpots.Clear();
            solidSpots.Clear();
            float level = AbilityFx.GroundUnder(transform).y;
            foreach (HallColumn column in HallColumn.Standing)
            {
                if (!InHall(column, level))
                    continue;
                columns.Add(column);
                columnSpots.Add(column.Ground);
                solidSpots.Add(column.Ground);
            }
            foreach (HallColumn stump in HallColumn.Stumps)
                if (InHall(stump, level))
                    solidSpots.Add(stump.Ground);
            if (Bell != null)
                solidSpots.Add(Bell.Ground);
        }

        bool InHall(HallColumn column, float level) => column != null && Storeys.Same(column.Ground.y, level) && BullnussMath.Inside(field, column.Ground, -1f);

        HallBell Bell => HallBell.Current != null && BullnussMath.Inside(field, HallBell.Current.Ground, -1f) && Storeys.Same(HallBell.Current.Ground.y, AbilityFx.GroundUnder(transform).y) ? HallBell.Current : null;

        // The floor of the hall under this point. False where it goes down a level.
        bool Floor(Vector3 at, out Vector3 ground)
        {
            float level = AbilityFx.GroundUnder(transform).y;
            at.y = level + 1f;
            ground = at;
            ground.y = Storeys.GroundAt(at, level);
            return Mathf.Abs(ground.y - level) < 1.2f;
        }

        void Walk(Vector3 goal, float speed, float dt)
        {
            Vector3 way = walk.Direction(transform.position, goal, Time.time);
            if (way == Vector3.zero)
                way = DirectionTo(goal);
            Self.AbilityFace(way, dt * 2f);
            Self.AbilityMove(way * speed);
        }

        Vector3 HandAt => outfit != null ? outfit.RightHand : HandPosition;

        // ----- hurting -----

        // A blow with a shove that ends inside the hall. False: he rolled, or it was not his enemy.
        bool Strike(Health victim, Vector3 from, float damage, Vector3 way, float speed)
        {
            if (!AbilityFx.Hurt(victim, from, damage, gameObject, Self.Faction))
                return false;
            if (!victim.IsDead)
                Push(victim, way, BullnussMath.Shove(field, victim.transform.position, way, speed));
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

        // The jump over things shoves everybody the same way (BossBase): what would go over the edge is taken back.
        protected override void Vaulted(Vector3 ground)
        {
            foreach (Health victim in Others(gameObject))
            {
                Vector3 at = victim.transform.position;
                if (BossMath.FlatDistance(at, ground) > VaultMath.Radius || !victim.TryGetComponent(out KnockbackReceiver knock) || !knock.IsStaggered)
                    continue;
                Vector3 way = BlastMath.ThrowDirection(ground, at, Vector3.forward);
                Push(victim, -way, VaultMath.Shove - BullnussMath.Shove(field, at, way, VaultMath.Shove));
            }
        }

        // ----- always -----

        protected override void Update()
        {
            base.Update();
            if (Body.IsDead)
                return;
            TickTools();
            // also while he is busy or in the air, so the next leap knows where the player goes
            if (Self.Target != null)
                runner.See(Self.Target.transform.position, Time.time);
            if (Leashed == wasLeashed)
                return;
            wasLeashed = Leashed;
            if (!Leashed)
                return;
            // the player is gone: nothing goes on behind him, and the next fight begins from the start
            if (Busy)
                Break();
            dazedUntil = restUntil = float.NegativeInfinity;
            Clean();
            plan.Reset();
        }

        // Also after every attack that ran to its end.
        protected override void Interrupt()
        {
            base.Interrupt();
            Self.KeepsTrack = false;
            PutAway();
            if (fired)
                plan.Done(attack, Time.time, Phase, rest);
            else
                plan.Broken(attack, Time.time, Phase);
            restUntil = Time.time + rest;
            rest = 0f;
            attack = BullnussAttack.None;
        }

        protected override void Dead()
        {
            dazedUntil = float.NegativeInfinity;
            Clean();
            outfit?.Die();
            Invoke(nameof(LastWords), LastWordsAfter);
        }

        // He sits down in his door and takes the helmet off.
        void LastWords() => AbilityFx.Shout(Self, "Tell him... I held the door.", AbilityFx.Order);

        protected override void OnDestroy()
        {
            base.OnDestroy();
            DestroyTools();
        }

        // Until it is recorded, an older sound takes its place.
        void Sound(string id, string standIn, float pitch = 1f, float volume = 1f)
        {
            AudioService service = AudioService.Instance;
            bool there = service != null && service.Find(id) != null;
            Sfx.Play(there ? id : standIn, transform.position, volume, there ? 1f : pitch);
        }
    }
}
