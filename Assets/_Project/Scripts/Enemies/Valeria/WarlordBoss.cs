using Dustline.Combat;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Scrap Warlord, the boss of Valeria. His SMG is the ordinary gun of RangedEnemy; on top of it he kicks whoever
    // comes too close, charges down a lane (into a wall: stunned, everything hurts him more), throws three grenades at
    // once and at half his health calls his men or, on an easy map, gets furious. When and why: WarlordPlan.
    public sealed class WarlordBoss : BossBase, IDamageModifier
    {
        [SerializeField, Min(0f)] float kickDamage = 18f;
        [SerializeField, Min(0f)] float chargeDamage = 28f;

        static readonly float[] phases = { 0.5f };

        readonly WarlordPlan plan = new WarlordPlan();
        readonly ChargeState charge = new ChargeState(WarlordPlan.ChargeWarn, WarlordPlan.ChargeSpeed, WarlordPlan.ChargeStun);
        GroundMark ring, lane;
        WarlordMove move;
        Vector3 direction, last;
        float start, end, way;
        bool struck;

        public override BossKind Kind => BossKind.Warlord;
        protected override float[] PhaseAt => phases;
        protected override bool AnnouncesHelp => true;
        public bool IsStunned => charge.Step == ChargeStep.Stunned;

        public float DamageFactor(in DamageInfo info) => IsStunned ? WarlordPlan.StunFactor : 1f;

        protected override void Awake()
        {
            base.Awake();
            // he comes after a player behind a crate instead of forgetting him
            Self.Relentless = true;
            Self.MovePace = WarlordPlan.WalkPace(0);
        }

        protected override void PhaseStarted(int phase)
        {
            Self.WeaponPace = WarlordPlan.WeaponPace(phase);
            Self.MovePace = WarlordPlan.WalkPace(phase);
            plan.Calls = CallsHelp;
            plan.Furious = Furious;
            if (!CallsHelp)
                AbilityFx.Shout(Self, "NOW YOU MADE ME ANGRY!", AbilityFx.Danger);
        }

        protected override bool Fight(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
            if (!Busy)
            {
                Self.MovePace = WarlordPlan.WalkPace(Phase, distance, Self.Definition.MoveSpeed);
                plan.Watch(WarlordPlan.Leaves(VelocityOf(target), DirectionTo(target.transform.position), distance), dt);
            }
            if (MayAttack)
            {
                WarlordMove next = plan.Next(now, Phase, distance, clearShot);
                if (next != WarlordMove.None)
                    Begin(next, target);
            }
            if (!Busy)
                return false;

            if (move == WarlordMove.Charge)
            {
                Charge(target, dt);
                return true;
            }

            Hold(target.transform.position, move == WarlordMove.Kick ? 0.3f : 1f, dt);
            if (move == WarlordMove.Kick)
            {
                ring ??= Keep(GroundMark.Disc(AbilityFx.Danger));
                ring.ShowDisc(AbilityFx.GroundUnder(transform), WarlordPlan.KickRadius, Mathf.InverseLerp(start, end, now));
            }
            if (now < end)
                return true;

            switch (move)
            {
                case WarlordMove.Kick:
                    Vector3 ground = AbilityFx.GroundUnder(transform);
                    AbilityFx.HurtCircle(ground, WarlordPlan.KickRadius, kickDamage, gameObject, Self.Faction, 8f);
                    CombatFx.Shake(0.3f, 0.15f);
                    break;
                case WarlordMove.Volley:
                    Throw(target);
                    break;
                case WarlordMove.Rally:
                    CallReserve(target);
                    break;
            }
            plan.Done(move, now, Phase);
            AttackEnds();
            return true;
        }

        void Begin(WarlordMove next, Health target)
        {
            move = next;
            start = Time.time;
            switch (next)
            {
                case WarlordMove.Kick:
                    end = start + WarlordPlan.KickWarn;
                    AttackStarts("GET OFF ME!", AbilityFx.Danger, WarlordPlan.KickWarn);
                    break;
                case WarlordMove.Volley:
                    end = start + WarlordPlan.VolleyWarn;
                    AttackStarts("EAT THIS!", AbilityFx.Heat, WarlordPlan.VolleyWarn);
                    break;
                case WarlordMove.Rally:
                    end = start + WarlordPlan.RallyWarn;
                    AttackStarts("BOYS! TO ME!", AbilityFx.Order, WarlordPlan.RallyWarn);
                    CombatFx.Shake(0.35f, 0.3f);
                    break;
                case WarlordMove.Charge:
                    struck = false;
                    AimCharge(target);
                    charge.Begin(WarlordPlan.ChargeLength);
                    last = transform.position;
                    AttackStarts("OUT OF MY CAMP!", AbilityFx.Danger, WarlordPlan.ChargeWarn);
                    break;
            }
        }

        // ----- charge -----

        void AimCharge(Health target)
        {
            direction = DirectionTo(WarlordPlan.ChargeAt(transform.position, target.transform.position, VelocityOf(target), Mathf.Max(0f, start + WarlordPlan.ChargeWarn - Time.time)));
            float body = 0.5f * transform.lossyScale.x;
            way = Mathf.Min(WarlordPlan.ChargeLength, AbilityFx.FreeWay(transform.position, direction, WarlordPlan.ChargeLength + body, body * 0.8f) + body);
        }

        static Vector3 VelocityOf(Health target) => target.TryGetComponent(out CharacterController body) ? body.velocity : Vector3.zero;

        void Charge(Health target, float dt)
        {
            bool running = charge.Step == ChargeStep.Run;
            float ahead = WarlordPlan.ChargeSpeed * dt;
            bool wall = running && AbilityFx.FreeWay(transform.position, direction, 0.35f + ahead, 0.4f * transform.lossyScale.x) < 0.3f + ahead;
            float speed = charge.Tick(dt, wall);

            if (charge.Step == ChargeStep.Warn)
            {
                if (Time.time < start + WarlordPlan.ChargeFollow)
                    AimCharge(target);
                Hold(transform.position + direction, 3f, dt);
                lane ??= Keep(GroundMark.Lane(AbilityFx.Danger));
                lane.ShowLane(AbilityFx.GroundUnder(transform), direction, WarlordPlan.ChargeWidth, way, charge.Warned);
                last = transform.position;
                return;
            }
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
                if (running)
                {
                    lane?.Hide();
                    Flash?.Flash(AbilityFx.Current, 0.5f);
                    AbilityFx.Shout(Self, "Ugh... who put that there...", AbilityFx.Current);
                    CombatFx.Shatter(transform.position + direction * 0.8f, DestructibleKind.Wood, new Color(0.5f, 0.38f, 0.26f), 1f);
                    CombatFx.Shake(0.45f, 0.25f);
                }
                Hold(transform.position, 0f, dt);
                return;
            }
            plan.Done(WarlordMove.Charge, Time.time, Phase);
            AttackEnds();
        }

        // Everyone on the way of this frame, once per charge; thrown aside.
        void Trample()
        {
            Vector3 here = transform.position, ground = AbilityFx.GroundUnder(transform);
            float gone = BossMath.FlatDistance(last, here) + 0.6f;
            for (int i = Health.Active.Count - 1; i >= 0; i--)
            {
                if (i >= Health.Active.Count)
                    continue;
                Health victim = Health.Active[i];
                if (victim == Body || !BossMath.InLane(last, direction, victim.transform.position, gone, WarlordPlan.ChargeWidth * 0.5f)
                    || !AbilityFx.Hurt(victim, ground, chargeDamage, gameObject, Self.Faction))
                    continue;
                struck = true;
                if (victim.IsDead)
                    continue;
                Vector3 side = victim.transform.position - here;
                side -= direction * Vector3.Dot(side, direction);
                KnockbackReceiver.Throw(victim.gameObject, (BlastMath.ThrowDirection(Vector3.zero, side, Vector3.Cross(Vector3.up, direction)) + direction * 0.4f).normalized * 9f);
            }
            last = here;
        }

        // ----- grenades -----

        void Throw(Health target)
        {
            GrenadeDefinition grenade = Self.Definition.Grenade;
            if (grenade == null)
                return;
            Vector3 at = target.transform.position, toward = DirectionTo(at);
            Vector3 velocity = VelocityOf(target);
            Vector3 hand = transform.position + Vector3.up * 1.2f;
            for (int i = 0; i < WarlordPlan.VolleyCount; i++)
            {
                Vector3 spot = WarlordPlan.Spot(at, velocity, toward, i, grenade.FuseSeconds);
                // the ones beside him only where there is a way: not over a house
                if (i == 0 || Grenade.FliesFree(hand, spot, out _))
                    Grenade.Throw(grenade, Team.Enemy, hand, spot, gameObject, Self.Faction);
            }
            Audio.Sfx.GrenadeThrow(transform.position);
        }

        protected override void Interrupt()
        {
            base.Interrupt();
            // the stun goes on when the fight does
            if (IsStunned && !Body.IsDead)
            {
                Busy = true;
                return;
            }
            if (charge.Step != ChargeStep.Idle)
                plan.Done(WarlordMove.Charge, Time.time, Phase);
            charge.Cancel();
        }
    }
}
