using Dustline.Combat;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Foreman. His rivet cannon is the ordinary gun of RangedEnemy (a red line for the whole windup, then three
    // rivets along it). On top: a hammer blow for whoever comes too close; from 60 % he has the furnace tapped, which
    // cuts the arena in two; at 30 % he calls the next shift once, shoots faster, and his mask comes off.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class ForemanBoss : BossBase, IDamageModifier
    {
        // The furnace of the map listens to this. Without a listener he pours a row of slag himself.
        public static event System.Action TapRequested;

        [SerializeField, Min(0f)] float slamDamage = 40f;
        [SerializeField, Min(0.5f)] float slamRadius = 3.5f;
        // where the next shift comes in, from his home (the west gate of the foundry)
        [SerializeField] Vector3 gate = new Vector3(-21f, 0f, 3f);

        const float SlamTrigger = 3f;
        public const float SlamWarn = 0.9f;
        const float SlamEvery = 4.5f;
        const float TapEvery = 16f;
        const float TapWarn = 2f;
        public const float TapCall = 0.8f;
        public const float ShiftWarn = 1.4f;
        const int Pours = 5;

        static readonly float[] phases = { 0.6f, 0.3f };

        enum Attack { Slam, Tap, Shift }

        readonly SlagPool[] pours = new SlagPool[Pours];
        GroundMark ring;
        Attack attack;
        float start, end, nextSlam, nextTap;
        bool shiftPending, maskOff;

        public override BossKind Kind => BossKind.Foreman;
        protected override bool AnnouncesHelp => true;
        protected override float[] PhaseAt => phases;
        // whoever keeps away from the hammer gets it from above
        protected override float VaultDamage => 32f;
        protected override string VaultLine => "MIND YOUR HEAD!";
        protected override BossMove VaultMove => BossMove.Slam;
        protected override float BasePace => 1f + 0.12f * Phase;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => TapRequested = null;

        // Without the mask a hit in the face hurts more.
        public float DamageFactor(in DamageInfo info)
        {
            if (!maskOff)
                return 1f;
            Vector3 from = info.Source != null ? info.Source.transform.position : info.HitPoint;
            return ShieldPlate.FactorFor(transform.forward, from - transform.position, info.Flags & ~DamageFlags.Piercing, 60f, BossMath.MaskOffFactor, 0f, 1f);
        }

        protected override void PhaseStarted(int phase)
        {
            if (phase == 1)
            {
                nextTap = Time.time + 1f;
                return;
            }

            shiftPending = CallsHelp;
            // no shift to send: the furnace has to do it
            if (!CallsHelp)
                nextTap = Mathf.Min(nextTap, Time.time + 1f);
            maskOff = true;
            Self.WeaponPace = 1.25f;
            Transform mask = TryGetComponent(out IndustrialGear gear) ? gear.Find("Mask") : null;
            if (mask != null && !ThrowOff("Mask"))
                mask.gameObject.SetActive(false);
            Fx.CombatFx.Splinters(transform.position + Vector3.up, DestructibleKind.Wood, new Color(0.35f, 0.3f, 0.26f));
        }

        protected override bool Fight(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
            if (MayAttack)
            {
                if (distance < SlamTrigger && now >= nextSlam)
                    Begin(Attack.Slam, "OUT OF MY SHOP!", AbilityFx.Danger, SlamWarn);
                else if (shiftPending)
                    Begin(Attack.Shift, "NEXT SHIFT, MOVE!", AbilityFx.Order, ShiftWarn);
                else if (Phase >= 1 && now >= nextTap && clearShot)
                    Begin(Attack.Tap, "TAP THE FURNACE!", AbilityFx.Heat, TapCall);
            }
            if (!Busy)
                return false;

            Hold(target.transform.position, attack == Attack.Slam ? 0f : 1f, dt);
            float done = Mathf.InverseLerp(start, end, now);
            if (attack == Attack.Slam)
            {
                ring ??= Keep(GroundMark.Disc(AbilityFx.Danger));
                ring.ShowDisc(AbilityFx.GroundUnder(transform), slamRadius, done);
            }
            if (now < end)
                return true;

            switch (attack)
            {
                case Attack.Slam:
                    nextSlam = now + SlamEvery;
                    Vector3 ground = AbilityFx.GroundUnder(transform);
                    AbilityFx.HurtCircle(ground, slamRadius, slamDamage, gameObject, Self.Faction, 9f);
                    Fx.CombatFx.Explosion(ground + Vector3.up * 0.2f, slamRadius * 0.7f);
                    Fx.CombatFx.Shake(0.45f, 0.25f);
                    break;
                case Attack.Tap:
                    nextTap = now + TapEvery;
                    if (TapRequested != null)
                        TapRequested.Invoke();
                    else
                        Pour(target);
                    break;
                case Attack.Shift:
                    shiftPending = false;
                    // through the gate, unless the player is looking at it
                    if (Camera.main != null && RangedEnemy.IsOnScreen(Camera.main, Home + gate, -0.08f))
                        CallReserve(target);
                    else
                        CallSquad(Home + gate, target.transform.position);
                    break;
            }
            AttackEnds();
            return true;
        }

        void Begin(Attack next, string line, Color color, float seconds)
        {
            attack = next;
            start = Time.time;
            end = start + seconds;
            AttackStarts(line, color, seconds);
            Show(next == Attack.Slam ? BossMove.Slam : next == Attack.Tap ? BossMove.Tap : BossMove.Shift);
        }

        // A row of slag between him and the player, across the line between them: go round one end or wait.
        void Pour(Health target)
        {
            Vector3 toward = DirectionTo(target.transform.position);
            Vector3 middle = Vector3.Lerp(transform.position, target.transform.position, 0.55f);
            Vector3 across = Vector3.Cross(Vector3.up, toward);
            for (int i = 0; i < Pours; i++)
            {
                Vector3 at = middle + across * ((i - (Pours - 1) * 0.5f) * 3.6f);
                // on his own floor only, not behind a wall
                if (!Storeys.SameFeet(transform, target.transform) || !Self.ClearShotTo(at))
                    continue;
                if (pours[i] == null)
                {
                    pours[i] = LobbedHazard.Create<SlagPool>(Self, null);
                    pours[i].Tapped = true;
                }
                if (!pours[i].IsIdle)
                    continue;
                at.y = Storeys.GroundAt(at, AbilityFx.GroundUnder(transform).y);
                pours[i].Announce(at, TapWarn);
                pours[i].Launch(at + Vector3.up * 5f);
            }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            foreach (SlagPool pour in pours)
                if (pour != null)
                    pour.Release();
        }
    }
}
