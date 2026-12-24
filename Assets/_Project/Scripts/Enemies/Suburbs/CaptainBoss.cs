using Dustline.Combat;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Block Captain, the boss of the Suburbs. His rifle is the ordinary gun of RangedEnemy; on top of it come a wide
    // volley with gaps to stand in, mortar shells that follow the player in steps, a dash out of the line of fire, and
    // at 60 % of his health his guard or, below Hard, more of the mortar. When and why: CaptainPlan.
    public sealed class CaptainBoss : BossBase
    {
        [SerializeField, Min(0f)] float shellDamage = 30f;

        static readonly float[] phases = { 0.6f, 0.25f };
        const int MostShells = 5;
        const float UnderFireSeconds = 0.8f;

        struct Shell
        {
            public GroundMark Mark;
            public Vector3 At;
            public float Falls, Lands;
            public bool Waiting, Marked;
        }

        readonly CaptainPlan plan = new CaptainPlan();
        readonly Shell[] shells = new Shell[MostShells];
        GroundMark cone;
        CaptainMove move;
        Vector3 aim, side;
        float start, end, lastHit = float.NegativeInfinity;
        int volleys;
        Health marked;

        public override BossKind Kind => BossKind.Captain;
        protected override float[] PhaseAt => phases;
        protected override bool AnnouncesHelp => true;

        protected override void Awake()
        {
            base.Awake();
            Self.Relentless = true;
            Self.MovePace = CaptainPlan.WalkPace(0);
            Body.Damaged += Hit;
        }

        protected override void OnDestroy()
        {
            if (Body != null)
                Body.Damaged -= Hit;
            for (int i = 0; i < shells.Length; i++)
                shells[i].Mark?.Destroy();
            base.OnDestroy();
        }

        void Hit(Health hurt, DamageInfo info) => lastHit = Time.time;

        protected override void PhaseStarted(int phase)
        {
            Self.WeaponPace = CaptainPlan.WeaponPace(phase);
            Self.MovePace = CaptainPlan.WalkPace(phase);
            plan.Calls = CallsHelp;
            plan.Furious = Furious;
            if (phase == 1 && !CallsHelp)
                AbilityFx.Shout(Self, "I'LL DO THIS MYSELF!", AbilityFx.Danger);
        }

        protected override bool Fight(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
            if (MayAttack)
            {
                CaptainMove next = plan.Next(now, Phase, distance, clearShot, now - lastHit < UnderFireSeconds);
                if (next == CaptainMove.Dash && !FindSide(target))
                {
                    plan.Done(next, now, Phase);
                    next = CaptainMove.None;
                }
                if (next != CaptainMove.None)
                    Begin(next, target);
            }
            if (!Busy)
                return false;

            switch (move)
            {
                case CaptainMove.Dash:
                    Self.AbilityFace(DirectionTo(target.transform.position), dt * 2f);
                    Self.AbilityMove(side * (CaptainPlan.DashSpeed / Self.MovePace));
                    if (now < end)
                        return true;
                    break;
                case CaptainMove.Fan:
                    if (!Volley(target, now, dt))
                        return true;
                    break;
                default:
                    Hold(target.transform.position, 1f, dt);
                    if (now < end)
                        return true;
                    if (move == CaptainMove.Mortar)
                        Mark(target, now);
                    else
                        CallReserve(target);
                    break;
            }
            plan.Done(move, now, Phase);
            AttackEnds();
            return true;
        }

        void Begin(CaptainMove next, Health target)
        {
            move = next;
            start = Time.time;
            switch (next)
            {
                case CaptainMove.Dash:
                    end = start + CaptainPlan.DashSeconds;
                    Busy = true;
                    break;
                case CaptainMove.Fan:
                    volleys = 0;
                    aim = DirectionTo(target.transform.position);
                    end = start + CaptainPlan.FanWarn;
                    AttackStarts("SUPPRESS HIM!", AbilityFx.Danger, CaptainPlan.FanWarn);
                    break;
                case CaptainMove.Mortar:
                    end = start + CaptainPlan.MortarCall;
                    AttackStarts("MORTAR! ON HIS POSITION!", AbilityFx.Heat, CaptainPlan.MortarCall);
                    break;
                case CaptainMove.Rally:
                    end = start + CaptainPlan.RallyWarn;
                    AttackStarts("BLOCK GUARD, TO ME!", AbilityFx.Order, CaptainPlan.RallyWarn);
                    break;
            }
        }

        // The freer side, across the line to the player; no dash into a wall.
        bool FindSide(Health target)
        {
            float far = CaptainPlan.DashSpeed * CaptainPlan.DashSeconds;
            Vector3 across = Vector3.Cross(Vector3.up, DirectionTo(target.transform.position)) * (Random.value < 0.5f ? -1f : 1f);
            float feet = Storeys.Feet(transform);
            for (int i = 0; i < 2; i++, across = -across)
                if (EnemySteps.IsFree(transform.position, feet, across, far))
                {
                    side = across;
                    return true;
                }
            return false;
        }

        // Two waves, the second in the gaps of the first. True when both are out.
        bool Volley(Health target, float now, float dt)
        {
            // the direction is fixed for the last moment: whoever moves then stands in a gap or outside
            if (volleys == 0 && end - now > CaptainPlan.FanLock)
                aim = DirectionTo(target.transform.position);
            Hold(transform.position + aim, 2f, dt);
            cone ??= Keep(GroundMark.Sector(AbilityFx.Danger, CaptainPlan.FanDegrees));
            cone.ShowSector(AbilityFx.GroundUnder(transform), aim, CaptainPlan.FanReach * 0.7f, volleys > 0 ? 1f : Mathf.InverseLerp(start, end, now));
            if (now < end)
                return false;

            WeaponDefinition gun = Self.Definition.Weapon;
            int count = CaptainPlan.Bullets(Phase) - volleys;
            Vector3 way = aim;
            Vector3 origin = Projectile.ClearMuzzle(transform.position, transform.position + Vector3.up * 0.3f + way * 0.7f);
            float degrees = CaptainPlan.FanDegrees - (volleys > 0 ? CaptainPlan.HalfGap(CaptainPlan.Bullets(Phase)) * 2f : 0f);
            for (int i = 0; i < count; i++)
                Projectile.Spawn(gun, Team.Enemy, origin, BossMath.Fan(way, i, count, degrees), gameObject, CaptainPlan.FanDamage, Self.Faction);
            CombatFx.Muzzle(origin, way, Team.Enemy, gun);
            NoiseBus.Emit(transform.position, NoiseBus.EnemyShot);
            volleys++;
            end = now + CaptainPlan.FanAgain;
            if (volleys < 2)
                return false;
            cone.Hide();
            return true;
        }

        // ----- mortar: falls while he fights on -----

        void Mark(Health target, float now)
        {
            marked = target;
            int count = Mathf.Min(CaptainPlan.Shells(Phase), MostShells);
            for (int i = 0; i < count; i++)
            {
                shells[i].Waiting = true;
                shells[i].Marked = false;
                shells[i].Falls = now + i * CaptainPlan.ShellEvery;
            }
        }

        // No shell comes through a ceiling: who runs into a house has to be fetched.
        static bool UnderRoof(Health body) =>
            Physics.Raycast(body.transform.position + Vector3.up * 0.8f, Vector3.up, 12f, ~0, QueryTriggerInteraction.Ignore);

        protected override void Update()
        {
            base.Update();
            float now = Time.time;
            for (int i = 0; i < shells.Length; i++)
            {
                if (!shells[i].Waiting || now < shells[i].Falls)
                    continue;
                if (!shells[i].Marked)
                {
                    // nobody left to mark, or he himself is gone: what has not been fired stays in the tube
                    if (marked == null || marked.IsDead || Body.IsDead || Leashed || UnderRoof(marked))
                    {
                        shells[i].Waiting = false;
                        continue;
                    }
                    shells[i].Marked = true;
                    shells[i].At = AbilityFx.GroundUnder(marked.transform);
                    shells[i].Lands = now + CaptainPlan.ShellWarn;
                    shells[i].Mark ??= GroundMark.Disc(AbilityFx.Heat);
                }
                shells[i].Mark.ShowDisc(shells[i].At, CaptainPlan.ShellRadius, 1f - (shells[i].Lands - now) / CaptainPlan.ShellWarn);
                if (now < shells[i].Lands)
                    continue;
                shells[i].Waiting = false;
                shells[i].Mark.Hide();
                AbilityFx.HurtCircle(shells[i].At, CaptainPlan.ShellRadius, shellDamage, gameObject, Self.Faction, 6f);
                CombatFx.Explosion(shells[i].At + Vector3.up * 0.2f, CaptainPlan.ShellRadius);
                CombatFx.Shake(0.3f, 0.15f);
            }
        }
    }
}
