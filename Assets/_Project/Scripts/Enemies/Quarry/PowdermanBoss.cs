using System.Collections.Generic;
using Dustline.Audio;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Powderman: Anton Rieker, blaster of Kestrel Quarry. The siren failed once and his brother stood in the pit; since
    // then he fires nothing without a warning, not even at you. So everything he does is called out and drawn on the
    // ground, but it comes one after the other: sticks that aim where the player runs, also on a circle, a keg that bounces,
    // a drill line that a second one crosses. From 65 % on he blows up the rocks people hide behind, and then he
    // needs somebody to have left one standing: The Big One goes over the whole yard. From 30 % on he lights the barrel
    // on his own back and runs. One hit in the back, and it goes off on him.
    public sealed class PowdermanBoss : BossBase, IDamageModifier
    {
        [SerializeField] GameObject stickModel;
        [SerializeField] GameObject kegModel;
        [SerializeField, Min(0f)] float stickDamage = 26f;
        [SerializeField, Min(0f)] float kegDamage = 34f;
        [SerializeField, Min(0f)] float drillDamage = 24f;
        [SerializeField, Min(0f)] float slamDamage = 30f;
        [SerializeField, Min(0f)] float clearDamage = 30f;
        [SerializeField, Min(0f)] float waveDamage = 56f;
        [SerializeField, Min(0f)] float barrelDamage = 48f;

        public const float StunSeconds = 4f, StunFactor = 1.5f;

        const float SticksEnd = 1.7f, KegEnd = 1.5f, DrillEnd = 1.45f, ClearEnd = 1.3f, SlamEnd = 0.65f, HornEnd = 0.9f, FuseEnd = 0.7f;
        // the second blow of the box: he comes after the player for it
        const float SlamAgain = 0.25f, SlamWithin = 8f, SlamLock = 0.35f, SlamStep = 6.2f, SlamNear = 1.6f;
        const float HomeSpeed = 5.6f, HomeWithin = 1.2f, HomeSeconds = 2.4f;
        const float LookEvery = 0.12f, ArenaReach = 26f, SparkEvery = 0.06f;
        // the safe strip behind a rock, a little narrower than what the rule allows, and above the red ground
        const float SafeStrip = 4.5f, SafeFrom = 0.9f, SafeShare = 0.85f, SafeLift = 0.04f;
        const float LastWordsAfter = 1.7f;

        enum Step { Warn, Follow, Run }

        static readonly string[] Counts = { "FIVE.", "FOUR.", "THREE.", "TWO.", "ONE." };

        readonly RunnerWatch runner = new RunnerWatch();
        readonly EnemyNavigator walk = new EnemyNavigator();
        readonly List<PowdermanCharge> charges = new List<PowdermanCharge>();
        readonly List<PowdermanKeg> aimed = new List<PowdermanKeg>(2);
        readonly List<GroundMark> safe = new List<GroundMark>();
        readonly PowdermanCharge[] sticks = new PowdermanCharge[PowdermanMath.Sticks];
        PowdermanPlan plan;
        PowdermanOutfit outfit;
        PowdermanWave wave, ripple;
        GroundMark ring;
        ArenaRock cover;
        PowdermanCharge satchel;
        PowdermanAttack attack;
        Step step;
        Vector3 direction, blast;
        float start, nextLook, nextSpark, stunUntil = float.NegativeInfinity;
        int rounds, armed, thrown, counted, rocks, horns;
        bool fired, crossed, wasStunned, wasLeashed;

        public override BossKind Kind => BossKind.Powderman;
        protected override float[] PhaseAt => PowdermanPlan.Phases;

        protected override float VaultDamage => 26f;
        protected override bool MayVault => !IsStunned;
        protected override float BasePace => PowdermanPlan.Pace(Phase);
        // the plan decides how long he breathes
        protected override float Rest => PowdermanPlan.ChainGap;
        protected override string VaultLine => "HEADS UP!";

        public bool IsStunned => Time.time < stunUntil;
        // the barrel on his back burns
        public bool IsLit => attack == PowdermanAttack.ShortFuse && !fired && step != Step.Follow && (step == Step.Run || Time.time - start >= PowdermanMath.FuseLight * 0.6f);
        public float DamageFactor(in DamageInfo info) => IsStunned ? StunFactor : 1f;

        protected override void Awake()
        {
            base.Awake();
            plan = new PowdermanPlan(Random.Range(0, int.MaxValue));
            // without his clothes the fight is the same
            if (!TryGetComponent(out outfit))
                outfit = null;
            Body.Damaged += OnDamaged;
        }

        protected override void Start()
        {
            base.Start();
            wave = new PowdermanWave(transform);
            ripple = new PowdermanWave(transform);
        }

        protected override void PhaseStarted(int phase) =>
            AbilityFx.Shout(Self, phase == 1 ? "Speak up. I can't hear you." : "The shift is over when I say so.", AbilityFx.Order);

        protected override bool Fight(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
            if (IsStunned)
            {
                if (!Shows(BossMove.Stun))
                    Show(BossMove.Stun, StunSeconds - (stunUntil - now));
                Hold(transform.position, 0f, dt);
                return true;
            }

            if (!Busy && MayAttack)
            {
                if (now >= nextLook)
                {
                    nextLook = now + LookEvery;
                    cover = RockBetween(target.transform.position, out rocks);
                }
                Begin(plan.Next(now, Phase, distance, clearShot, cover != null && cover.Stands, rocks, runner.Circling), target);
            }
            if (!Busy)
                return false;

            float age = now - start;
            switch (attack)
            {
                case PowdermanAttack.Sticks: Sticks(target, age, dt); break;
                case PowdermanAttack.Keg: Keg(target, age, dt); break;
                case PowdermanAttack.Drill: Drill(target, age, dt); break;
                case PowdermanAttack.Slam: Slam(target, age, dt); break;
                case PowdermanAttack.Clear: Clear(age, dt); break;
                case PowdermanAttack.BigOne: BigOne(target, age, dt); break;
                case PowdermanAttack.ShortFuse: ShortFuse(target, age, dt); break;
            }
            return true;
        }

        void Go(Step next)
        {
            step = next;
            start = Time.time;
        }

        void Begin(PowdermanAttack next, Health target)
        {
            if (next == PowdermanAttack.None)
                return;
            attack = next;
            Go(Step.Warn);
            fired = crossed = false;
            rounds = armed = thrown = counted = horns = 0;
            direction = DirectionTo(target.transform.position);
            switch (next)
            {
                case PowdermanAttack.Sticks:
                    AttackStarts("FIRE IN THE HOLE!", AbilityFx.Danger, PowdermanMath.StickRelease);
                    Show(BossMove.Throw);
                    break;
                case PowdermanAttack.Keg:
                    AttackStarts("ROLL IT DOWN!", AbilityFx.Danger, PowdermanMath.KegWarn);
                    for (int i = 0; i < PowdermanPlan.KegsIn(Phase); i++)
                        aimed.Add(PowdermanKeg.Create(kegModel, transform.lossyScale.x, gameObject, Self.Faction, kegDamage));
                    Show(BossMove.Roll);
                    break;
                case PowdermanAttack.Drill:
                    AttackStarts("DRILL. LOAD. STAND CLEAR.", AbilityFx.Danger, PowdermanMath.DrillWarn);
                    Show(BossMove.Drill);
                    break;
                case PowdermanAttack.Slam:
                    AttackStarts("MIND YOUR TOES!", AbilityFx.Danger, PowdermanMath.SlamWarn);
                    Show(BossMove.Slam);
                    break;
                case PowdermanAttack.Clear:
                    AttackStarts("THAT ROCK IS IN MY WAY!", AbilityFx.Heat, PowdermanMath.ClearRelease);
                    satchel = Free();
                    ArenaRock rock = cover;
                    satchel.Arm(OnFloor(rock.Ground), PowdermanMath.ClearRadius, clearDamage, 9f, 0f, PowdermanMath.ClearWarn, gameObject, Self.Faction, false, () =>
                    {
                        if (rock != null)
                            rock.Shatter();
                    });
                    Show(BossMove.Clear);
                    break;
                case PowdermanAttack.BigOne:
                    // the call comes with the horn, in the middle of his yard
                    Go(Step.Run);
                    Self.KeepsTrack = true;
                    AttackStarts("LAST WARNING.", AbilityFx.Heat, 0.5f);
                    Show(BossMove.Run);
                    break;
                case PowdermanAttack.ShortFuse:
                    Self.KeepsTrack = true;
                    AttackStarts("I COUNT. YOU RUN.", AbilityFx.Danger, PowdermanMath.FuseLight);
                    Show(BossMove.Fuse);
                    break;
            }
        }

        // ----- sticks -----

        // Three rings, one after the other: where he stands, where he runs, and where his circle takes him.
        void Sticks(Health target, float age, float dt)
        {
            Hold(target.transform.position, 1.5f, dt);
            if (armed < sticks.Length && age >= armed * PowdermanMath.StickGap)
            {
                sticks[armed] = null;
                Vector3 at = PowdermanMath.StickTarget(armed, target.transform.position, runner);
                if (Floor(at, out Vector3 ground))
                {
                    sticks[armed] = Free();
                    sticks[armed].Arm(ground, PowdermanMath.StickRadius, stickDamage, 7f, 0f, PowdermanMath.StickWarn, gameObject, Self.Faction, false);
                }
                armed++;
            }
            if (thrown < armed && age >= thrown * PowdermanMath.StickGap + PowdermanMath.StickRelease)
            {
                if (sticks[thrown] != null)
                    sticks[thrown].Fly(LeftHand, PowdermanMath.StickWarn - PowdermanMath.StickRelease);
                sticks[thrown] = null;
                thrown++;
                fired = true;
                CombatFx.PlaySound(FxSynth.Sound.Whoosh, transform.position, 0.6f, 0.9f);
            }
            outfit?.Hold(thrown < armed ? PowdermanOutfit.Held.Stick : PowdermanOutfit.Held.Nothing);
            if (age < SticksEnd)
                return;
            if (++rounds < PowdermanPlan.StickSetsIn(Phase))
            {
                armed = thrown = 0;
                Go(Step.Warn);
                Show(BossMove.Throw);
                return;
            }
            AttackEnds();
        }

        // ----- keg -----

        void Keg(Health target, float age, float dt)
        {
            Hold(transform.position + direction, 2f, dt);
            if (!fired)
            {
                if (age < PowdermanMath.KegWarn - PowdermanMath.KegLock)
                {
                    float far = BossMath.FlatDistance(transform.position, target.transform.position);
                    direction = DirectionTo(runner.Straight(target.transform.position, PowdermanMath.KegLock + far / PowdermanMath.KegSpeed));
                    for (int i = 0; i < aimed.Count; i++)
                        aimed[i].Aim(AbilityFx.GroundUnder(transform), PowdermanMath.Turned(direction, i == 0 ? 0f : PowdermanMath.KegTurn));
                }
                foreach (PowdermanKeg keg in aimed)
                    keg.Warn(age / PowdermanMath.KegWarn);
                outfit?.Hold(age >= 0.2f ? PowdermanOutfit.Held.Keg : PowdermanOutfit.Held.Nothing);
                if (age < PowdermanMath.KegWarn)
                    return;
                fired = true;
                foreach (PowdermanKeg keg in aimed)
                    keg.Roll();
                // from here on they go their own way
                aimed.Clear();
                outfit?.Hold(PowdermanOutfit.Held.Nothing);
            }
            if (age >= KegEnd)
                AttackEnds();
        }

        // ----- drill line -----

        void Drill(Health target, float age, float dt)
        {
            Vector3 here = AbilityFx.GroundUnder(transform);
            if (!fired)
            {
                fired = true;
                direction = DirectionTo(runner.Straight(target.transform.position, PowdermanMath.DrillWarn));
                Row(here, direction, 0);
            }
            if (!crossed && age >= PowdermanMath.DrillCross && PowdermanPlan.RowsIn(Phase) > 1)
            {
                crossed = true;
                Vector3 middle = runner.Round(target.transform.position, PowdermanMath.CrossLead);
                middle.y = here.y;
                Vector3 across = PowdermanMath.Turned(direction, Random.value < 0.5f ? 90f : -90f);
                Row(PowdermanMath.CrossStart(middle, across), across, 1);
            }
            Hold(transform.position + direction, 1.5f, dt);
            if (age >= DrillEnd)
                AttackEnds();
        }

        void Row(Vector3 from, Vector3 way, int row)
        {
            // the second row is laid when its time has come, so both count from now
            float late = PowdermanMath.DrillAt(row, 0) - PowdermanMath.DrillWarn;
            for (int i = 0; i < PowdermanMath.DrillCharges; i++)
                if (Floor(PowdermanMath.DrillPoint(from, way, i), out Vector3 ground))
                    Free().Arm(ground, PowdermanMath.DrillRadius, drillDamage, 6f, i * 0.05f, PowdermanMath.DrillAt(row, i) - late, gameObject, Self.Faction, true);
        }

        // ----- the box -----

        void Slam(Health target, float age, float dt)
        {
            Vector3 ground = AbilityFx.GroundUnder(transform);
            if (step == Step.Warn)
            {
                bool steps = rounds > 0 && age < PowdermanMath.SlamWarn - SlamLock && BossMath.FlatDistance(transform.position, target.transform.position) > SlamNear;
                Self.AbilityFace(DirectionTo(target.transform.position), dt);
                Self.AbilityMove(steps ? DirectionTo(target.transform.position) * SlamStep : Vector3.zero);
                Ring().ShowDisc(ground, PowdermanMath.SlamRadius, age / PowdermanMath.SlamWarn);
                if (age < PowdermanMath.SlamWarn)
                    return;
                fired = true;
                ring.Hide();
                AbilityFx.HurtCircle(ground, PowdermanMath.SlamRadius, slamDamage, gameObject, Self.Faction, 10f);
                ripple.Go(ground, PowdermanMath.SlamRadius, 0f, null);
                CombatFx.Shatter(ground, DestructibleKind.Sandbag, new Color(0.8f, 0.75f, 0.62f), 2f);
                CombatFx.PlaySound(FxSynth.Sound.Explosion, ground, 0.7f, 1.1f);
                CombatFx.Shake(0.45f, 0.25f);
                rounds++;
                Go(Step.Follow);
                return;
            }
            Hold(target.transform.position, 1f, dt);
            if (age >= SlamAgain && rounds < PowdermanPlan.SlamsIn(Phase) && BossMath.FlatDistance(transform.position, target.transform.position) <= SlamWithin)
            {
                Go(Step.Warn);
                Flash?.Flash(AbilityFx.Danger, PowdermanMath.SlamWarn);
                Show(BossMove.Slam);
                return;
            }
            if (age >= SlamEnd)
                AttackEnds();
        }

        // ----- clear the face -----

        void Clear(float age, float dt)
        {
            if (cover != null)
                Hold(cover.Ground, 2f, dt);
            else
                Hold(transform.position, 0f, dt);
            outfit?.Hold(!fired && age >= 0.1f ? PowdermanOutfit.Held.Stick : PowdermanOutfit.Held.Nothing);
            if (!fired && age >= PowdermanMath.ClearRelease)
            {
                fired = true;
                satchel.Fly(LeftHand, PowdermanMath.ClearLies - PowdermanMath.ClearRelease, 1.7f);
                satchel = null;
            }
            if (age >= ClearEnd)
                AttackEnds();
        }

        // The rock he can blow up between him and this point. count: how many still stand on his yard.
        ArenaRock RockBetween(Vector3 player, out int count)
        {
            count = 0;
            ArenaRock found = null;
            float nearest = float.MaxValue;
            foreach (ArenaRock rock in ArenaRock.Standing)
            {
                if (!OnMyYard(rock))
                    continue;
                count++;
                float far = BossMath.FlatDistance(rock.Ground, player);
                if (far < nearest && PowdermanMath.InShadow(transform.position, player, rock.Ground, rock.HalfWidth))
                {
                    nearest = far;
                    found = rock;
                }
            }
            return found;
        }

        bool OnMyYard(ArenaRock rock) =>
            rock != null && rock.Stands && Storeys.Same(rock.Ground.y, AbilityFx.GroundUnder(transform).y) && BossMath.FlatDistance(rock.Ground, Home) <= ArenaReach;

        // ----- the big one -----

        void BigOne(Health target, float age, float dt)
        {
            switch (step)
            {
                case Step.Run:
                    if (BossMath.FlatDistance(transform.position, Home) > HomeWithin && age < HomeSeconds)
                    {
                        Walk(Home, HomeSpeed, dt);
                        return;
                    }
                    Go(Step.Warn);
                    AbilityFx.Shout(Self, "EVERYBODY TAKES COVER. EVERYBODY.", AbilityFx.Danger);
                    Flash?.Flash(AbilityFx.Danger, PowdermanMath.HornWarn);
                    Show(BossMove.Horn);
                    break;

                case Step.Warn:
                    Hold(target.transform.position, 0.5f, dt);
                    blast = AbilityFx.GroundUnder(transform);
                    Ring().ShowDisc(blast, PowdermanMath.WaveEdge, age / PowdermanMath.HornWarn);
                    ShowSafe(age);
                    outfit?.Hold(age < 3.2f ? PowdermanOutfit.Held.Horn : PowdermanOutfit.Held.Nothing);
                    if (horns < 3 && age >= 0.45f + horns * 0.95f)
                    {
                        horns++;
                        Sound("powderman_horn", "train_horn", 1.35f);
                    }
                    if (age < PowdermanMath.HornWarn)
                        return;
                    fired = true;
                    ring.Hide();
                    HideSafe();
                    foreach (ArenaRock rock in ArenaRock.Standing)
                        if (OnMyYard(rock))
                            rock.Crack();
                    wave.Go(blast, PowdermanMath.WaveReach, waveDamage, WaveShare);
                    CombatFx.BigExplosion(blast + Vector3.up * 0.3f, 5f, true);
                    CombatFx.Shake(0.9f, 0.4f);
                    Go(Step.Follow);
                    break;

                default:
                    Hold(target.transform.position, 0.5f, dt);
                    if (age >= HornEnd)
                        AttackEnds();
                    break;
            }
        }

        float WaveShare(Health victim)
        {
            Vector3 at = victim.transform.position;
            foreach (ArenaRock rock in ArenaRock.Standing)
                if (OnMyYard(rock) && PowdermanMath.InShadow(blast, at, rock.Ground, rock.HalfWidth))
                    return 0f;
            // anything else as high as a chest and solid is as good as a rock
            Vector3 way = at - blast;
            way.y = 0f;
            float far = way.magnitude;
            bool covered = far > 1f && AbilityFx.FreeWay(blast + Vector3.up, way / far, far, 0.05f) < far - 0.4f;
            return PowdermanMath.WaveShare(blast, at, covered);
        }

        // Where one is safe, drawn on top of the red.
        void ShowSafe(float age)
        {
            int n = 0;
            foreach (ArenaRock rock in ArenaRock.Standing)
            {
                if (!OnMyYard(rock))
                    continue;
                if (n >= safe.Count)
                    safe.Add(Keep(GroundMark.Lane(AbilityFx.Current)));
                Vector3 away = rock.Ground - blast;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f)
                    continue;
                away.Normalize();
                safe[n++].ShowLane(new Vector3(rock.Ground.x, blast.y + SafeLift, rock.Ground.z) + away * SafeFrom, away, rock.HalfWidth * 2f * SafeShare, SafeStrip, 0.5f + 0.5f * Mathf.Sin(age * 7f));
            }
            for (; n < safe.Count; n++)
                safe[n].Hide();
        }

        void HideSafe()
        {
            foreach (GroundMark strip in safe)
                strip.Hide();
        }

        // ----- short fuse -----

        void ShortFuse(Health target, float age, float dt)
        {
            Vector3 ground = AbilityFx.GroundUnder(transform);
            switch (step)
            {
                case Step.Warn:
                    Hold(target.transform.position, 1f, dt);
                    if (IsLit)
                        Burn();
                    if (age < PowdermanMath.FuseLight)
                        return;
                    direction = transform.forward;
                    Go(Step.Run);
                    Show(BossMove.Run);
                    break;

                case Step.Run:
                    Burn();
                    if (counted < Counts.Length && age >= counted)
                        AbilityFx.Shout(Self, Counts[counted++], AbilityFx.Danger);
                    Ring().ShowDisc(ground, PowdermanMath.FuseRadius, age / PowdermanMath.FuseSeconds);
                    if (age < PowdermanMath.FuseSeconds - PowdermanMath.FuseLock)
                    {
                        // fast but heavy: he runs past whoever steps aside, and there is his back
                        Vector3 way = walk.Direction(transform.position, target.transform.position, Time.time);
                        direction = PowdermanMath.TurnTowards(direction, way != Vector3.zero ? way : DirectionTo(target.transform.position), PowdermanMath.FuseTurn * dt);
                        Self.AbilityFace(direction, dt * 3f);
                        Self.AbilityMove(direction * PowdermanMath.FuseSpeed);
                        return;
                    }
                    if (!Shows(BossMove.Brace))
                        Show(BossMove.Brace);
                    Hold(transform.position, 0f, dt);
                    if (age < PowdermanMath.FuseSeconds)
                        return;
                    fired = true;
                    ring.Hide();
                    AbilityFx.HurtCircle(ground, PowdermanMath.FuseRadius, barrelDamage, gameObject, Self.Faction, 12f);
                    ripple.Go(ground, PowdermanMath.FuseRadius, 0f, null);
                    CombatFx.BigExplosion(ground + Vector3.up * 0.6f, PowdermanMath.FuseRadius, true);
                    CombatFx.Shake(0.7f, 0.35f);
                    Go(Step.Follow);
                    break;

                default:
                    Hold(target.transform.position, 0.6f, dt);
                    if (age >= FuseEnd)
                        AttackEnds();
                    break;
            }
        }

        void Burn()
        {
            outfit?.Light(true);
            if (Time.time < nextSpark)
                return;
            nextSpark = Time.time + SparkEvery;
            CombatFx.FuseBurn(Bung);
        }

        Vector3 Bung => outfit != null ? outfit.Bung : transform.position - transform.forward * 0.6f + Vector3.up;

        void OnDamaged(Health body, DamageInfo info)
        {
            if (body.IsDead || !IsLit || !PowdermanMath.HitsBack(transform.forward, transform.position, info.HitPoint))
                return;
            fired = true;
            stunUntil = Time.time + StunSeconds;
            Break();
            outfit?.Barrel(false);
            CombatFx.BigExplosion(Bung, 2.6f, false);
            CombatFx.Shake(0.5f, 0.3f);
            Show(BossMove.Stun);
            AbilityFx.Shout(Self, "Didn't... hear the horn...", AbilityFx.Current);
        }

        // ----- always -----

        // The floor of his yard under this point. False where it goes down a level.
        bool Floor(Vector3 at, out Vector3 ground)
        {
            float level = AbilityFx.GroundUnder(transform).y;
            at.y = level + 1f;
            ground = at;
            ground.y = Storeys.GroundAt(at, level);
            return Mathf.Abs(ground.y - level) < 1.2f;
        }

        Vector3 OnFloor(Vector3 at) => Floor(at, out Vector3 ground) ? ground : at;

        void Walk(Vector3 goal, float speed, float dt)
        {
            Vector3 way = walk.Direction(transform.position, goal, Time.time);
            if (way == Vector3.zero)
                way = DirectionTo(goal);
            Self.AbilityFace(way, dt * 2f);
            Self.AbilityMove(way * speed);
        }

        GroundMark Ring() => ring ??= Keep(GroundMark.Disc(AbilityFx.Danger));

        Vector3 LeftHand => outfit != null ? outfit.LeftHand : HandPosition;

        PowdermanCharge Free()
        {
            foreach (PowdermanCharge charge in charges)
                if (charge != null && charge.Idle)
                    return charge;
            PowdermanCharge made = PowdermanCharge.Create(stickModel, transform.lossyScale.x);
            charges.Add(made);
            return made;
        }

        protected override void Update()
        {
            base.Update();
            wave?.Tick(Time.deltaTime, gameObject, Self.Faction);
            ripple?.Tick(Time.deltaTime, gameObject, Self.Faction);
            if (Body.IsDead)
                return;
            // also while he is busy or in the air, so the next throw knows where the player goes
            if (Self.Target != null)
                runner.See(Self.Target.transform.position, Time.time);
            if (wasStunned && !IsStunned)
                outfit?.Barrel(true);
            wasStunned = IsStunned;
            if (Leashed == wasLeashed)
                return;
            wasLeashed = Leashed;
            if (!Leashed)
                return;
            // the player is gone: nothing goes off behind him, and the next fight begins from the start
            if (Busy)
                Break();
            stunUntil = float.NegativeInfinity;
            Clean();
            plan.Reset();
        }

        // Also after every attack that ran to its end.
        protected override void Interrupt()
        {
            base.Interrupt();
            Self.KeepsTrack = false;
            for (int i = 0; i < sticks.Length; i++)
            {
                if (sticks[i] != null)
                    sticks[i].Cancel();
                sticks[i] = null;
            }
            if (satchel != null)
                satchel.Cancel();
            satchel = null;
            foreach (PowdermanKeg keg in aimed)
                if (keg != null)
                    Destroy(keg.gameObject);
            aimed.Clear();
            outfit?.Hold(PowdermanOutfit.Held.Nothing);
            outfit?.Light(false);
            if (fired)
                plan.Done(attack, Time.time, Phase);
            else
                plan.Broken(attack, Time.time, Phase);
            attack = PowdermanAttack.None;
        }

        // Nothing of his is left lying about.
        void Clean()
        {
            foreach (PowdermanCharge charge in charges)
                if (charge != null)
                    charge.Vanish();
            wave?.Stop();
            ripple?.Stop();
        }

        protected override void Dead()
        {
            stunUntil = float.NegativeInfinity;
            Clean();
            outfit?.Die();
            Invoke(nameof(LastWords), LastWordsAfter);
        }

        // The ear cups are off: for the first time since that morning he hears the falcons.
        void LastWords()
        {
            Sound("kestrel_cry", null, 1f);
            AbilityFx.Shout(Self, "Jonas. Shift's over.", AbilityFx.Order);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (Body != null)
                Body.Damaged -= OnDamaged;
            foreach (PowdermanCharge charge in charges)
                if (charge != null)
                    Destroy(charge.gameObject);
            foreach (PowdermanKeg keg in aimed)
                if (keg != null)
                    Destroy(keg.gameObject);
        }

        // Until it is recorded, an older sound takes its place, or none.
        void Sound(string id, string standIn, float pitch)
        {
            AudioService service = AudioService.Instance;
            bool there = service != null && service.Find(id) != null;
            if (there || standIn != null)
                Sfx.Play(there ? id : standIn, transform.position, 1f, there ? 1f : pitch);
        }
    }
}
