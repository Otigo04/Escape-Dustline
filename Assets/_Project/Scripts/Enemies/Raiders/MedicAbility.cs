using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Raid;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Medic patches up whoever of his people is hurt worst, on a green line everybody can see. A hit on him tears it,
    // and he needs a moment before he starts again: shoot him first, or keep him busy. Never a boss.
    public class MedicAbility : EnemyAbility
    {
        [SerializeField, Min(0.5f)] float healSeconds = 3.5f;
        [SerializeField, Min(0.5f)] float restSeconds = 3f;
        [SerializeField, Min(0.5f)] float tornSeconds = 5f;

        public static readonly Color Green = new Color(0.42f, 0.95f, 0.5f);
        const float LookEvery = 0.4f;

        readonly List<RangedEnemy> mates = new List<RangedEnemy>();
        readonly List<float> shares = new List<float>(), distances = new List<float>();
        LineRenderer line;
        GroundMark mark;
        RangedEnemy patient;
        float until, next, nextLook;

        protected override void Awake()
        {
            base.Awake();
            Body.Damaged += Hit;
        }

        protected override void OnDestroy()
        {
            if (Body != null)
                Body.Damaged -= Hit;
            base.OnDestroy();
        }

        protected override bool Act(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
            if (!Busy)
            {
                if (now < next || now < nextLook)
                    return false;
                nextLook = now + LookEvery;
                patient = Look();
                if (patient == null)
                    return false;
                Busy = true;
                until = now + healSeconds;
                line ??= AbilityFx.Line("Bandage", transform, Green, 0.09f, 2);
                mark ??= Keep(GroundMark.Disc(Green));
                AbilityFx.Shout(Self, "Hold still!", Green);
            }

            if (now >= until || patient == null || patient.Health.IsDead || patient.Health.Fraction >= 1f
                || BossMath.FlatDistance(transform.position, patient.transform.position) > RaiderMath.MedicReach + 2f)
            {
                next = now + restSeconds;
                Busy = false;
                Off();
                return false;
            }

            patient.Health.Heal(patient.Health.Max * RaiderMath.HealPerSecond * dt);
            line.enabled = true;
            line.SetPosition(0, HandPosition);
            line.SetPosition(1, patient.transform.position + Vector3.up * 0.3f);
            mark.ShowDisc(AbilityFx.GroundUnder(patient.transform), 0.8f, patient.Health.Fraction);
            Hold(patient.transform.position, 1f, dt);
            return true;
        }

        RangedEnemy Look()
        {
            mates.Clear();
            shares.Clear();
            distances.Clear();
            IReadOnlyList<RangedEnemy> all = RangedEnemy.Active;
            for (int i = 0; i < all.Count; i++)
            {
                RangedEnemy mate = all[i];
                if (mate == Self || mate.Health.IsDead || mate.Faction != Self.Faction || mate.Definition == null || mate.Definition.Rank == EnemyRank.Boss
                    || !Storeys.SameFeet(transform, mate.transform))
                    continue;
                mates.Add(mate);
                shares.Add(mate.Health.Fraction);
                distances.Add(BossMath.FlatDistance(transform.position, mate.transform.position));
            }
            int pick = RaiderMath.PickPatient(shares, distances);
            return pick < 0 ? null : mates[pick];
        }

        void Hit(Health source, DamageInfo info)
        {
            if (Busy)
                Break();
        }

        void Off()
        {
            patient = null;
            if (line != null)
                line.enabled = false;
            mark?.Hide();
        }

        protected override void Interrupt()
        {
            Off();
            next = Time.time + tornSeconds;
        }
    }
}
