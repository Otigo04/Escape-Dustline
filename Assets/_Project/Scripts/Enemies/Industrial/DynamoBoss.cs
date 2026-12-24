using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.World;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Dynamo. While one of her fuse boxes is alive she takes only half of the damage: break the boxes first (the
    // current runs visibly from them to her). She shoots an even fan with gaps to stand in, shown as a cone, and
    // discharges in a wide ring. At 50 % the boxes come back once with half their health.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class DynamoBoss : BossBase, IDamageModifier
    {
        // The boxes come back: the lights of the hall may flicker.
        public static event System.Action Shorted;

        [SerializeField] WeaponDefinition arc;
        [SerializeField, Range(1, 9)] int bullets = 5;
        [SerializeField, Range(5f, 90f)] float fan = 40f;
        [SerializeField, Min(0f)] float burstDamage = 45f;
        [SerializeField, Min(1f)] float burstRadius = 6f;

        const float ArcEvery = 1.5f;
        public const float ArcWarn = 0.6f;
        const float ArcLock = 0.2f;
        public const float BurstWarn = 1.4f;
        const float BurstEvery = 9f;
        // after a jump the discharge follows at once: get out of the ring
        const float BurstAfterJump = 0.5f;
        const float BoxDistance = 8f;

        static readonly float[] phases = { 0.5f };

        enum Attack { Arc, Burst }

        readonly List<FuseBox> boxes = new List<FuseBox>(3);
        GroundMark cone, ring;
        Attack attack;
        Vector3 aim;
        float start, end, nextArc, nextBurst = float.PositiveInfinity;
        bool linked, shorted;

        public override BossKind Kind => BossKind.Dynamo;
        public override bool Carried => Fighting && BoxesAlive > 0;
        protected override float[] PhaseAt => phases;
        protected override float VaultDamage => 26f;
        protected override string VaultLine => "GROUND FAULT!";
        protected override BossMove VaultMove => BossMove.Burst;
        protected override float BasePace => 1f + 0.15f * Phase;
        protected override void Vaulted(Vector3 ground) => nextBurst = Mathf.Min(nextBurst, Time.time + BurstAfterJump);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Shorted = null;

        // The boxes that feed her, set by the map. Without a call she takes the ones near her home, or puts up her own.
        public void Link(IReadOnlyList<FuseBox> fuseBoxes)
        {
            boxes.Clear();
            for (int i = 0; fuseBoxes != null && i < fuseBoxes.Count; i++)
                if (fuseBoxes[i] != null)
                    boxes.Add(fuseBoxes[i]);
            linked = boxes.Count > 0;
        }

        public int BoxesAlive
        {
            get
            {
                int alive = 0;
                for (int i = 0; i < boxes.Count; i++)
                    if (boxes[i] != null && boxes[i].Alive)
                        alive++;
                return alive;
            }
        }

        public float DamageFactor(in DamageInfo info) => BossMath.ShieldedBy(BoxesAlive);

        protected override void Start()
        {
            base.Start();
            FindBoxes();
        }

        void FindBoxes()
        {
            if (linked)
                return;
            linked = true;
            foreach (FuseBox box in FuseBox.All)
                if (BossMath.FlatDistance(box.transform.position, Home) < 30f)
                    boxes.Add(box);
            if (boxes.Count > 0)
                return;

            // the places of the layout when this is her hall, else three around her
            Vector2[] spots = Raid.IndustrialLayout.FuseBoxes;
            bool ownHall = Raid.RaidMaps.ForScene(gameObject.scene.name)?.Id == EnemyRoster.IndustrialMap && spots.Length > 0
                           && BossMath.FlatDistance(new Vector3(spots[0].x, 0f, spots[0].y), Home) < 30f;
            float ground = AbilityFx.GroundUnder(transform).y;
            int count = ownHall ? spots.Length : 3;
            for (int i = 0; i < count; i++)
            {
                Vector3 at = ownHall
                    ? new Vector3(spots[i].x, ground, spots[i].y)
                    : Home + Quaternion.Euler(0f, 60f + i * 120f, 0f) * Vector3.forward * BoxDistance;
                if (!ownHall && Storeys.Sample(at, ground, 4f, out Vector3 free))
                    at = free;
                at.y = ground;
                Vector3 look = Home - at;
                look.y = 0f;
                boxes.Add(FuseBox.Create(at, look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.identity));
            }
        }

        protected override void PhaseStarted(int phase)
        {
            if (shorted)
                return;
            shorted = true;
            AbilityFx.Shout(Self, "SHORT CIRCUIT!", AbilityFx.Current);
            foreach (FuseBox box in boxes)
                if (box != null)
                    box.Restore(0.5f);
            CombatFx.Shake(0.35f);
            Shorted?.Invoke();
        }

        protected override bool Fight(Health target, float distance, bool clearShot, float dt)
        {
            float now = Time.time;
            if (float.IsPositiveInfinity(nextBurst))
                nextBurst = now + BurstEvery * 0.5f;
            foreach (FuseBox box in boxes)
                if (box != null)
                    box.Feed(transform.position + Vector3.up * 0.3f);

            if (MayAttack && now >= nextBurst && distance < burstRadius + 1.5f)
                Begin(Attack.Burst, "CLEAR!", BurstWarn);
            else if (!Busy && arc != null && now >= nextArc && clearShot && distance <= arc.Range && AbilityFx.OnScreen(transform.position))
                Begin(Attack.Arc, null, ArcWarn);
            if (!Busy)
                return false;

            float done = Mathf.InverseLerp(start, end, now);
            if (attack == Attack.Burst)
            {
                Hold(target.transform.position, 0.3f, dt);
                Vector3 ground = AbilityFx.GroundUnder(transform);
                ring ??= Keep(GroundMark.Disc(AbilityFx.Current));
                ring.ShowDisc(ground, burstRadius, done);
                if (now >= end)
                {
                    nextBurst = now + BurstEvery;
                    AbilityFx.HurtCircle(ground, burstRadius, burstDamage, gameObject, Self.Faction, 7f);
                    for (int i = 0; i < 6; i++)
                        CombatFx.Arc(transform.position, ground + Quaternion.Euler(0f, i * 60f + 20f, 0f) * Vector3.forward * burstRadius, AbilityFx.Current);
                    CombatFx.Shake(0.5f, 0.2f);
                    AttackEnds();
                }
                return true;
            }

            // the direction is fixed for the last moment: whoever moves then stands in a gap
            if (end - now > ArcLock || aim == Vector3.zero)
                aim = DirectionTo(target.transform.position);
            Hold(transform.position + aim, 2f, dt);
            cone ??= Keep(GroundMark.Sector(AbilityFx.Current, fan));
            cone.ShowSector(AbilityFx.GroundUnder(transform), aim, arc.Range * 0.6f, done);
            if (now >= end)
            {
                Shoot();
                nextArc = now + ArcEvery - ArcWarn;
                aim = Vector3.zero;
                Busy = false;
                cone.Hide();
            }
            return true;
        }

        void Begin(Attack next, string line, float seconds)
        {
            attack = next;
            start = Time.time;
            end = start + seconds;
            if (line != null)
                AttackStarts(line, AbilityFx.Current, seconds);
            else
            {
                Busy = true;
                Flash?.Flash(AbilityFx.Current, seconds);
            }
            Show(next == Attack.Burst ? BossMove.Burst : BossMove.Arc);
        }

        void Shoot()
        {
            Vector3 origin = Projectile.ClearMuzzle(transform.position, transform.position + Vector3.up * 0.3f + aim * 0.7f);
            // without the first set of boxes the fan is denser; the gaps are still wide enough to stand in
            int count = Phase > 0 ? bullets + 2 : bullets;
            for (int i = 0; i < count; i++)
                Projectile.Spawn(arc, Team.Enemy, origin, BossMath.Fan(aim, i, count, fan), gameObject, 1f, Self.Faction);
            CombatFx.Muzzle(origin, aim, Team.Enemy, arc);
            NoiseBus.Emit(transform.position, NoiseBus.EnemyShot);
        }

        protected override void Update()
        {
            base.Update();
            if (!Fighting)
                Unplug();
        }

        void Unplug()
        {
            foreach (FuseBox box in boxes)
                if (box != null)
                    box.Unplug();
        }

        protected override void Interrupt()
        {
            base.Interrupt();
            aim = Vector3.zero;
        }

        protected override void Dead() => Unplug();
    }
}
