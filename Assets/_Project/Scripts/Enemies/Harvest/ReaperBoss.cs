using Dustline.Combat;
using Dustline.Fx;
using Dustline.Raid;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Reaper: Lindner, the harvest master, who still mows because the field is not finished. Close he sweeps with the
    // scythe, farther off he throws a sickle that comes back. From 65 % he dives into the tall wheat, where nothing can
    // hit him, and only his trail shows until he leaps out. Mowing or burning the wheat over him throws him out dizzy,
    // and without wheat he cannot do it at all. At 30 % he loses his hat, burns a side of the ring and throws two sickles.
    public sealed class ReaperBoss : BossBase, IInvulnerable, IDamageModifier
    {
        [SerializeField] GameObject sickleModel;
        [SerializeField, Min(0f)] float sweepDamage = 30f;
        [SerializeField, Min(0f)] float sickleDamage = 22f;
        [SerializeField, Min(0f)] float leapDamage = 36f;
        // middle of the wheat around his threshing floor, from his home
        [SerializeField, Min(1f)] float ringRadius = 18.5f;

        public const float SweepWarn = 1f;
        public const float SweepRange = 5f;
        const float SweepDegrees = 130f, SweepLock = 0.45f, SweepEnd = 1.35f;

        public const float ThrowWarn = 0.9f;
        public const float CatchLead = 0.35f;
        const float SickleLock = 0.35f, SickleLength = 11f, SecondSickle = 24f;

        public const float DiveSeconds = 0.5f;
        const float RunSpeed = 7.5f, RunSeconds = 2.4f, WheatWithin = 14f;
        const float TrailSpeed = 8f, TrailMin = 1.4f, TrailMax = 5f;
        // his body on the way there, and how far below his middle it is tested, so that low bales count too
        const float BodyRadius = 0.6f, TestBelow = 0.5f;
        // a warning lies on top of the crop, not under it
        const float OverCrop = 1.55f;
        const float WakeRadius = 1.3f, RustleEvery = 0.35f;

        public const float LeapWarn = 1.1f;
        // out of the wheat at this second of the leap
        public const float LeapStart = 0.45f;
        const float LeapFollow = 0.3f, LeapReach = 10f, LeapLongest = 13f, LeapHigh = 2.2f, LeapRadius = 2.6f, LeapEnd = 1.75f;

        public const float HarvestWarn = 1.4f;
        const float HarvestEnd = 1.9f, KeepOff = 5f, FireRadius = 1.6f, FireSide = 100f;
        const int Fires = 5, FireHeat = 10;

        public const float StunSeconds = 2f;
        public const float StunFactor = 1.5f;

        enum Step { Warn, Follow, Run, Dive, Trail, Leap }

        static readonly System.Func<Vector3, bool> Tall = Wheat.IsTall;
        static readonly Color Chaff = new Color(0.82f, 0.66f, 0.3f);

        readonly ReaperPlan plan = new ReaperPlan();
        readonly ReaperSickle[] sickles = new ReaperSickle[2];
        ReaperOutfit outfit;
        GroundMark cone, ring;
        ReaperAttack attack;
        Step step;
        Vector3 direction, spot, from;
        float start, length, nextLook, nextRustle, stunUntil = float.NegativeInfinity;
        float standing, secondTurn;
        bool wheatNear, two, caught;
        System.Func<Vector3, bool> reach;
        readonly System.Collections.Generic.List<Health> cutOut = new System.Collections.Generic.List<Health>(), cutBack = new System.Collections.Generic.List<Health>();

        public override BossKind Kind => BossKind.Reaper;
        protected override float[] PhaseAt => ReaperPlan.Phases;

        // under the wheat: no bullet, no blast, no aim finds him
        public bool IsHidden { get; private set; }
        public bool IsInvulnerable => IsHidden;
        public bool IsStunned => Time.time < stunUntil;
        public float DamageFactor(in DamageInfo info) => IsStunned ? StunFactor : 1f;

        protected override void Awake()
        {
            base.Awake();
            // without his clothes the fight is the same
            if (!TryGetComponent(out outfit))
                outfit = null;
            reach = CanRunTo;
            // it is his field: nobody hides from him in it
            Self.SeesThroughCover = true;
        }

        protected override void PhaseStarted(int phase)
        {
            if (phase == 1)
            {
                AbilityFx.Shout(Self, "Eleven are in. One is missing.", AbilityFx.Order);
                return;
            }
            ThrowOff("Hat");
            if (TryGetComponent(out IndustrialGear gear))
                foreach (string eye in new[] { "Glow L", "Glow R" })
                {
                    Transform t = gear.Find(eye);
                    if (t != null)
                        t.localScale *= 1.5f;
                }
        }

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

            if (MayAttack)
            {
                if (now >= nextLook)
                {
                    nextLook = now + 0.4f;
                    wheatNear = Phase >= 1 && Wheat.Active && ReaperMath.FindWheat(transform.position, Tall, WheatWithin, out _, reach);
                    standing = Phase >= 2 ? RingStanding() : 1f;
                }
                Begin(plan.Next(now, Phase, distance, clearShot, wheatNear, standing), target);
            }
            if (!Busy)
                return false;

            float age = now - start;
            switch (attack)
            {
                case ReaperAttack.Sweep: Sweep(target, age, dt); break;
                case ReaperAttack.Sickle: Sickle(target, age, dt); break;
                case ReaperAttack.Harvest: Harvest(target, age, dt); break;
                case ReaperAttack.Stalk: Stalk(target, distance, age, dt); break;
            }
            return true;
        }

        void Begin(ReaperAttack next, Health target)
        {
            if (next == ReaperAttack.None)
                return;
            if (next == ReaperAttack.Stalk && !ReaperMath.FindWheat(transform.position, Tall, WheatWithin, out spot, reach))
            {
                wheatNear = false;
                return;
            }

            attack = next;
            Go(Step.Warn);
            direction = DirectionTo(target.transform.position);
            switch (next)
            {
                case ReaperAttack.Sweep:
                    AttackStarts("HOLD STILL!", AbilityFx.Danger, SweepWarn);
                    Show(BossMove.Sweep);
                    break;
                case ReaperAttack.Sickle:
                    AttackStarts("STAY IN YOUR ROW!", AbilityFx.Danger, ThrowWarn);
                    BeginSickle(target);
                    break;
                case ReaperAttack.Harvest:
                    AttackStarts("BURN THE STUBBLE!", AbilityFx.Heat, HarvestWarn);
                    Show(BossMove.Harvest);
                    break;
                default:
                    Go(Step.Run);
                    // the nearest wheat may lie outside the picture
                    Self.KeepsTrack = true;
                    AttackStarts("HIDE IN THE WHEAT!", AbilityFx.Order, 0.4f);
                    Show(BossMove.Run);
                    break;
            }
        }

        // Nothing solid on the straight line, he runs it without looking for a way.
        bool CanRunTo(Vector3 at)
        {
            Vector3 way = at - transform.position;
            way.y = 0f;
            float far = way.magnitude;
            return far < 0.1f || AbilityFx.FreeWay(transform.position + Vector3.down * TestBelow, way / far, far, BodyRadius) >= far;
        }

        // Where a warning is drawn for somebody who stands here: over the crop, which would hide it.
        static Vector3 Raise(Vector3 ground, Vector3 at) => Wheat.IsTall(at) ? ground + Vector3.up * OverCrop : ground;

        void Go(Step next)
        {
            step = next;
            start = Time.time;
        }

        // ----- sweep -----

        void Sweep(Health target, float age, float dt)
        {
            Vector3 ground = AbilityFx.GroundUnder(transform);
            if (step == Step.Warn)
            {
                // the cone stands still for the last moment: that is the time to step out
                if (age < SweepWarn - SweepLock)
                    direction = DirectionTo(target.transform.position);
                Hold(transform.position + direction, 2f, dt);
                cone ??= Keep(GroundMark.Sector(AbilityFx.Danger, SweepDegrees));
                cone.ShowSector(Raise(ground, target.transform.position), direction, SweepRange, age / SweepWarn);
                if (age < SweepWarn)
                    return;
                step = Step.Follow;
                cone.Hide();
                for (int i = Health.Active.Count - 1; i >= 0; i--)
                    if (i < Health.Active.Count && Health.Active[i] != Body && BossMath.InSector(transform.position, direction, Health.Active[i].transform.position, SweepRange, SweepDegrees))
                        AbilityFx.Hurt(Health.Active[i], ground, sweepDamage, gameObject, Self.Faction, 7f);
                for (int i = -1; i <= 1; i++)
                    Wheat.Cut(ground + Quaternion.Euler(0f, i * 42f, 0f) * direction * 3f, 1.9f);
                CombatFx.Shake(0.25f, 0.12f);
                return;
            }
            Hold(transform.position, 0f, dt);
            if (age >= SweepEnd)
                AttackEnds();
        }

        // ----- sickle -----

        void BeginSickle(Health target)
        {
            attack = ReaperAttack.Sickle;
            Go(Step.Warn);
            two = Phase >= 2;
            caught = false;
            cutOut.Clear();
            cutBack.Clear();
            secondTurn = Random.value < 0.5f ? SecondSickle : -SecondSickle;
            direction = DirectionTo(target.transform.position);
            for (int i = 0; i < sickles.Length; i++)
                if (sickles[i] == null)
                    sickles[i] = ReaperSickle.Create(sickleModel, transform.lossyScale.x);
            Show(BossMove.Throw);
        }

        void Sickle(Health target, float age, float dt)
        {
            if (step == Step.Warn)
            {
                if (age < ThrowWarn - SickleLock)
                    direction = DirectionTo(target.transform.position);
                Hold(transform.position + direction, 2f, dt);
                length = 0f;
                for (int i = 0; i < (two ? 2 : 1); i++)
                {
                    Vector3 way = i == 0 ? direction : Quaternion.Euler(0f, secondTurn, 0f) * direction;
                    float free = Mathf.Max(1.5f, AbilityFx.FreeWay(transform.position, way, SickleLength, 0.3f));
                    sickles[i].Warn(AbilityFx.GroundUnder(transform), way, free, age / ThrowWarn, Wheat.IsTall(target.transform.position) ? OverCrop : 0f);
                    length = Mathf.Max(length, free);
                }
                outfit?.Sickles(age >= 0.24f ? 1 : 0, age >= 0.24f);
                if (age < ThrowWarn)
                    return;
                for (int i = 0; i < (two ? 2 : 1); i++)
                    sickles[i].Throw(sickleDamage, gameObject, Self.Faction, cutOut, cutBack);
                outfit?.Sickles(two ? 2 : 1, false);
                Go(Step.Follow);
                return;
            }

            // he waits for it: the time to hurt him, beside the lane
            Hold(transform.position + direction, 1f, dt);
            float back = ReaperMath.SickleSeconds(length);
            if (!caught && age >= back - CatchLead)
            {
                caught = true;
                Show(BossMove.Catch, age - (back - CatchLead));
            }
            if (age < back)
                return;
            outfit?.Sickles(1, true);
            if (age >= back + 0.37f)
                AttackEnds();
        }

        // ----- harvest -----

        void Harvest(Health target, float age, float dt)
        {
            Hold(target.transform.position, 1f, dt);
            if (step == Step.Warn && age >= HarvestWarn)
            {
                step = Step.Follow;
                Burn(target);
                CombatFx.Shake(0.4f, 0.2f);
            }
            if (age < HarvestEnd)
                return;
            // and two sickles right after it
            plan.Done(ReaperAttack.Harvest, Time.time);
            Flash?.Flash(AbilityFx.Danger, ThrowWarn);
            BeginSickle(target);
        }

        // One side of the ring, the one the player is nearer to, but never the wheat he stands in.
        void Burn(Health target)
        {
            Vector3 toward = target.transform.position - Home;
            for (int i = 0; i < Fires; i++)
            {
                Vector3 at = ReaperMath.RingPoint(Home, toward, ringRadius, i, Fires, FireSide);
                if (!Wheat.IsTall(at) || BossMath.FlatDistance(at, target.transform.position) < KeepOff)
                    continue;
                Wheat.Ignite(at, FireRadius, FireHeat);
                CombatFx.FireBurst(at, FireRadius);
            }
        }

        float RingStanding()
        {
            const int Looks = 10;
            float sum = 0f;
            for (int i = 0; i < Looks; i++)
                sum += Wheat.Cover(ReaperMath.RingPoint(Home, Vector3.forward, ringRadius, i, Looks, 324f), 3.5f);
            return sum / Looks;
        }

        // ----- stalk -----

        void Stalk(Health target, float distance, float age, float dt)
        {
            Vector3 here = transform.position;
            switch (step)
            {
                case Step.Run:
                    Vector3 way = spot - here;
                    way.y = 0f;
                    if (way.magnitude < 0.7f)
                    {
                        Go(Step.Dive);
                        Show(BossMove.Dive);
                        Rustle(here);
                        break;
                    }
                    if (age > RunSeconds || !Tall(spot))
                    {
                        // something stands in the way, or his cover is gone
                        AttackEnds();
                        break;
                    }
                    Self.AbilityFace(way, dt * 2f);
                    Self.AbilityMove(way.normalized * RunSpeed);
                    break;

                case Step.Dive:
                    Hold(here, 0f, dt);
                    if (age < DiveSeconds)
                        break;
                    if (!Tall(here))
                    {
                        AttackEnds();
                        break;
                    }
                    Hide(true);
                    Go(Step.Trail);
                    break;

                case Step.Trail:
                    if (!Tall(here))
                    {
                        ThrownOut();
                        break;
                    }
                    if (age >= TrailMin && distance <= LeapReach || age >= TrailMax)
                    {
                        Go(Step.Leap);
                        from = here;
                        spot = LeapTo(target);
                        AbilityFx.Shout(Self, "NOT FINISHED!", AbilityFx.Danger);
                        Show(BossMove.Leap);
                        break;
                    }
                    Vector3 steer = distance > 3f ? ReaperMath.Steer(here, target.transform.position, Tall, 1.6f) : Vector3.zero;
                    Self.AbilityFace(steer != Vector3.zero ? steer : DirectionTo(target.transform.position), dt * 2f);
                    Self.AbilityMove(steer * TrailSpeed);
                    Wheat.Wake(here, WakeRadius);
                    Rustle(here);
                    break;

                case Step.Leap:
                    Leap(target, age, dt);
                    break;
            }
        }

        Vector3 LeapTo(Health target)
        {
            Vector3 way = DirectionTo(target.transform.position);
            float far = Mathf.Min(LeapLongest, BossMath.FlatDistance(transform.position, target.transform.position));
            far = Mathf.Min(far, AbilityFx.FreeWay(transform.position, way, far, BodyRadius));
            Vector3 at = transform.position + way * far;
            at.y = Storeys.GroundAt(at, AbilityFx.GroundUnder(transform).y);
            return at;
        }

        void Leap(Health target, float age, float dt)
        {
            if (age < LeapFollow)
                spot = LeapTo(target);
            // mown away under him while he crouches: he does not get up
            if (IsHidden && age < LeapStart && !Tall(transform.position))
            {
                ThrownOut();
                return;
            }

            Vector3 way = spot - from;
            way.y = 0f;
            float gone = ReaperMath.LeapWay(age, LeapStart, LeapWarn);
            Self.AbilityFace(way, dt * 3f);
            if (age >= LeapStart && IsHidden)
            {
                Hide(false);
                Rustle(transform.position);
                CombatFx.Splinters(transform.position, DestructibleKind.Sandbag, Chaff);
            }
            if (IsHidden)
                Wheat.Wake(transform.position, WakeRadius);

            // the last frame of the way counts too, then he stands
            bool lands = ring == null || ring.Visible;
            Vector3 left = from + way * gone - transform.position;
            left.y = 0f;
            Self.AbilityMove(lands && dt > 0f ? Vector3.ClampMagnitude(left / dt, 32f) : Vector3.zero);
            outfit?.Lift(LeapHigh * ReaperMath.LeapHeight(gone));

            if (age < LeapWarn)
            {
                ring ??= Keep(GroundMark.Disc(AbilityFx.Danger));
                ring.ShowDisc(Raise(spot, spot), LeapRadius, age / LeapWarn);
                return;
            }
            if (ring != null && ring.Visible)
            {
                ring.Hide();
                AbilityFx.HurtCircle(spot, LeapRadius, leapDamage, gameObject, Self.Faction, 8f);
                Wheat.Cut(spot, LeapRadius);
                CombatFx.Splinters(spot + Vector3.up * 0.2f, DestructibleKind.Sandbag, Chaff);
                CombatFx.Shake(0.45f, 0.25f);
            }
            // the blade is stuck in the ground for a moment
            if (age >= LeapEnd)
                AttackEnds();
        }

        // His cover was cut or burned over him.
        void ThrownOut()
        {
            stunUntil = Time.time + StunSeconds;
            AttackEnds();
            Show(BossMove.Stun);
            Flash?.Flash(AbilityFx.Current, 0.4f);
            AbilityFx.Shout(Self, "Where... are the rows...", AbilityFx.Current);
            CombatFx.Splinters(transform.position, DestructibleKind.Sandbag, Chaff);
            CombatFx.Shake(0.3f, 0.15f);
        }

        void Rustle(Vector3 at)
        {
            if (Time.time < nextRustle)
                return;
            nextRustle = Time.time + RustleEvery;
            CombatFx.Rustle(at);
        }

        void Hide(bool hide)
        {
            IsHidden = hide;
            outfit?.Hide(hide);
            // off the list of bodies: nothing aims at him
            Body.enabled = !hide;
        }

        // Also after every attack that ran to its end.
        protected override void Interrupt()
        {
            base.Interrupt();
            Self.KeepsTrack = false;
            if (IsHidden)
                Hide(false);
            outfit?.Lift(0f);
            outfit?.Sickles(0, false);
            foreach (ReaperSickle sickle in sickles)
                if (sickle != null)
                    sickle.Unwarn();
            if (attack == ReaperAttack.Harvest && step == Step.Warn)
                plan.HarvestBroken(Time.time);
            else
                plan.Done(attack, Time.time);
            attack = ReaperAttack.None;
        }

        protected override void Dead()
        {
            foreach (ReaperSickle sickle in sickles)
                if (sickle != null)
                    sickle.Vanish();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            foreach (ReaperSickle sickle in sickles)
                if (sickle != null)
                    Destroy(sickle.gameObject);
        }
    }
}
