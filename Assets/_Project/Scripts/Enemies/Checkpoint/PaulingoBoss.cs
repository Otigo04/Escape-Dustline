using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // Paulingo, the robber of the no man's land. His pockets are full of bottles and he throws them at everything that is
    // not the other side of the border. The bottle glows when he winds up: shot out of his hand, it burns him instead. Four
    // hydrants on his plaza put out whatever burns, him too. The less health he has, the faster and harder he gets. What he
    // does is in PaulingoBoss.Attacks, what comes next in PaulingoPlan, all shapes and times in PaulingoMath, all that burns
    // in PaulingoFire. His crew comes when he whistles (PaulingoCrew says how many), only where bosses call help at all.
    public sealed partial class PaulingoBoss : BossBase, IDamageModifier
    {
        [SerializeField] GameObject crewPrefab;
        [SerializeField] GameObject bottleModel;
        [SerializeField] GameObject hydrantModel;
        [SerializeField] GameObject capModel;
        [SerializeField] GameObject carModel;
        [SerializeField, Min(0f)] float bottleDamage = 22f;
        [SerializeField, Min(0f)] float roundDamage = 20f;
        [SerializeField, Min(0f)] float sackDamage = 30f;
        [SerializeField, Min(0f)] float shotDamage = 26f;
        [SerializeField, Min(0f)] float carDamage = 45f;
        [SerializeField, Min(0f)] float chargeDamage = 28f;
        [SerializeField, Min(0f)] float rainDamage = 24f;
        // what his own bottle does to him
        [SerializeField, Min(0f)] float selfBurn = 60f;

        const float LastWordsAfter = 1.9f, Settle = 1.5f;

        // Warn: announced. Run: it happens. Follow: he gathers himself.
        enum Step { Warn, Run, Follow }

        readonly RunnerWatch runner = new RunnerWatch();
        readonly EnemyNavigator walk = new EnemyNavigator();
        readonly PaulingoCrew crew = new PaulingoCrew();
        readonly List<Matchstick> gang = new List<Matchstick>();
        readonly List<Health> struck = new List<Health>();
        PaulingoPlan plan;
        PaulingoOutfit outfit;
        PaulingoArena arena;
        PaulingoAttack attack;
        Step step;
        Vector3 direction;
        float start, dazedAt, dazeSeconds, dazedUntil = float.NegativeInfinity, calmUntil, rest;
        bool fired, dazeSkipped, wasLeashed, raging, over;

        public override BossKind Kind => BossKind.Paulingo;
        protected override float[] PhaseAt => PaulingoPlan.Phases;

        protected override float VaultDamage => 24f;
        protected override bool MayVault => !IsStunned && Time.time >= calmUntil;
        // he keeps his distance; he only jumps over what is in the way
        protected override bool Chases => false;
        protected override float BasePace => PaulingoPlan.Tempo(Missing);
        // the plan decides how long he breathes
        protected override float Rest => 0.1f;
        protected override string VaultLine => "MIND YOUR HEAD!";

        float Missing => 1f - Body.Fraction;
        float Power => PaulingoPlan.Power(Missing);

        public bool IsStunned => Time.time < dazedUntil;

        public float DamageFactor(in DamageInfo info) => IsStunned ? PaulingoMath.StunFactor : 1f;

        protected override void Awake()
        {
            base.Awake();
            plan = new PaulingoPlan(Random.Range(0, int.MaxValue));
            // without his clothes the fight is the same
            if (!TryGetComponent(out outfit))
                outfit = null;
            Body.Damaged += Hurt;
        }

        protected override void Start()
        {
            base.Start();
            arena = new PaulingoArena(Home);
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
            AbilityFx.Shout(Self, phase == 1 ? "Now it's getting warm." : "Nothing left to lose. Burn!", AbilityFx.Heat);
            PaulingoFire.Sound("paulingo_phase", "season_flare", transform.position, 0.9f);
        }

        protected override bool Fight(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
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
            if (!Busy && MayAttack)
                Begin(plan.Next(now, Phase, new PaulingoSight { Distance = distance, Missing = Missing, RingRuns = fire.RingRuns, HasLane = arena.IsPlaza && !car.Runs, CrewRoom = crewPrefab != null && CallsHelp ? crew.Room(Alive) : 0 }), target);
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

        void Stagger(float seconds, string line, Color color)
        {
            rest = 0f;
            End();
            dazedAt = Time.time;
            dazeSeconds = seconds;
            dazedUntil = dazedAt + seconds;
            dazeSkipped = false;
            Play(BossMove.Stun);
            AbilityFx.Shout(Self, line, color);
        }

        void Daze(float now, float dt)
        {
            float age = now - dazedAt;
            bool skip = !dazeSkipped && age >= PaulingoMath.DazeBreath;
            dazeSkipped |= skip;
            if (skip || !Shows(BossMove.Stun))
                Play(BossMove.Stun, PaulingoMath.DazeClip(age, dazeSeconds));
            Hold(transform.position, 0f, dt);
        }

        // His own fire got him: the bottle went up in his hand, or he stands on his burning line.
        void Backfire(string line)
        {
            Vector3 ground = AbilityFx.GroundUnder(transform);
            CombatFx.FireBurst(ground, 1.6f);
            CombatFx.Shake(0.5f, 0.2f);
            PaulingoFire.Sound("paulingo_backfire", "explosion", transform.position, 1.4f, 0.7f);
            Body.TakeDamage(new DamageInfo(selfBurn, Team.Player, transform.position, watched != null ? watched.gameObject : null));
            if (Body.IsDead)
                return;
            Stagger(PaulingoMath.StunSeconds, line, AbilityFx.Current);
            plan.Burnt(Time.time);
        }

        // ----- hurting -----

        // A blow with a shove that ends on the plaza. False: he rolled, or it was not his enemy.
        bool Strike(Health victim, Vector3 from, float damage, Vector3 way, float speed)
        {
            if (!AbilityFx.Hurt(victim, from, damage * Power, gameObject, Self.Faction))
                return false;
            if (!victim.IsDead)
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

        void Walk(Vector3 goal, float speed, float dt)
        {
            Vector3 way = walk.Direction(transform.position, goal, Time.time);
            if (way == Vector3.zero)
                way = DirectionTo(goal);
            Self.AbilityFace(way, dt * 2f);
            Self.AbilityMove(way * (speed / Mathf.Max(0.1f, Self.MovePace)));
        }

        // ----- the crew -----

        int Alive
        {
            get
            {
                int n = 0;
                for (int i = gang.Count - 1; i >= 0; i--)
                {
                    if (gang[i] == null)
                        gang.RemoveAt(i);
                    else if (gang[i].Alive)
                        n++;
                }
                return n;
            }
        }

        void SendIn(Vector3 at)
        {
            if (crewPrefab == null || Body.IsDead || Leashed || crew.Room(Alive) <= 0)
                return;
            float feet = AbilityFx.GroundUnder(transform).y;
            at.y = feet + 0.1f;
            if (!Storeys.Sample(at, feet, 2.5f, out Vector3 ground) || !arena.Inside(ground, 0.5f))
                return;
            crew.Take(Alive);
            GameObject made = Instantiate(crewPrefab, ground + Vector3.up * (Storeys.CentreHeight * crewPrefab.transform.localScale.y), Quaternion.LookRotation(DirectionFrom(ground)));
            made.name = "Matchstick";
            var one = made.GetComponent<Matchstick>();
            one.Join(fire, arena, Self.Faction);
            gang.Add(one);
        }

        Vector3 DirectionFrom(Vector3 ground)
        {
            Vector3 way = arena.Centre - ground;
            way.y = 0f;
            return way.sqrMagnitude > 0.01f ? way : Vector3.forward;
        }

        void Dismiss()
        {
            foreach (Matchstick one in gang)
                if (one != null)
                    one.Flee();
            gang.Clear();
            crew.Reset();
        }

        // ----- always -----

        protected override void Update()
        {
            base.Update();
            if (Body.IsDead)
                return;
            TickTools();
            // also while he is busy or in the air, so the next throw knows where the player goes
            if (Self.Target != null)
                runner.See(Self.Target.transform.position, Time.time);
            if (Leashed == wasLeashed)
                return;
            wasLeashed = Leashed;
            if (!Leashed)
                return;
            // the player is gone: nothing burns on behind him, and the next fight begins from the start
            if (Busy)
                Break();
            dazedUntil = calmUntil = float.NegativeInfinity;
            Clean();
            plan.Reset();
        }

        void Hurt(Health body, DamageInfo info)
        {
            // hit in the smoke: there he is
            if (outfit != null && outfit.Hidden || attack == PaulingoAttack.SmokeSack && step == Step.Run)
                seen = true;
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
            attack = PaulingoAttack.None;
        }

        protected override void Dead()
        {
            dazedUntil = float.NegativeInfinity;
            Clean();
            shots?.Release();
            outfit?.Die();
            Invoke(nameof(LastWords), LastWordsAfter);
        }

        // The mask is off, and under it is nobody special.
        void LastWords() => AbilityFx.Shout(Self, "Heh. I just wanted across.", AbilityFx.Order);

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (Body != null)
                Body.Damaged -= Hurt;
            DestroyTools();
        }
    }
}
