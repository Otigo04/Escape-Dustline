using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Player;
using Dustline.World;
using UnityEngine;

namespace Dustline.Raid
{
    // The ore ropeway: a bucket leaves the rim every 9 s and floats across the quarry. Whoever steps up to the one that stands
    // at the top is in it and stays in it to the end; he may shoot on the way and be shot at, on whatever storey he passes.
    // Enemies do not ride, and nobody rides up. Made and driven by QuarryDirector (RopewayLoop has the times).
    public sealed class OreRopeway : MonoBehaviour
    {
        const float BoardWithin = 1.35f, FloorHeight = 0.12f, HangHeight = 2.25f;
        const float LetGo = 5f;
        // how far beside the aim somebody below may stand (degrees)
        const float ShotCone = 12f;
        const int RopePoints = 24;

        Transform[] buckets;
        LineRenderer rope, back;
        float time;
        Health rider;
        PlayerController controller;
        PlayerWeapon weapon;
        int ridden;
        float nextSound;
        // has to step away first, so nobody is put in again against his will
        bool mustLeave;
        bool over;

        public bool Riding => rider != null;

        public static OreRopeway Create(Transform parent)
        {
            var go = new GameObject("Ore Ropeway");
            go.transform.SetParent(parent, false);
            var made = go.AddComponent<OreRopeway>();
            made.Build();
            return made;
        }

        void Build()
        {
            buckets = new Transform[RopewayLoop.Buckets];
            for (int i = 0; i < buckets.Length; i++)
            {
                buckets[i] = QuarryModels.Make(QuarryContent.OreBucket, transform, Vector3.zero, 0f);
                if (buckets[i] == null)
                    buckets[i] = PlainBucket();
                buckets[i].gameObject.AddComponent<CameraRig.StaysSolid>();
                Lay(i);
            }
            rope = AbilityFx.Line("Rope", transform, HazardParts.Dark, 0.09f, RopePoints);
            back = AbilityFx.Line("Rope Back", transform, HazardParts.Dark, 0.09f, RopePoints);
            for (int i = 0; i < RopePoints; i++)
            {
                float s = RopewayCourse.Length * i / (RopePoints - 1);
                Vector3 at = RopewayCourse.Point(s) + Vector3.up * HangHeight;
                rope.SetPosition(i, at);
                back.SetPosition(i, at + RopewayLoop.Aside(RopewayCourse.Way(s)));
            }
            rope.enabled = back.enabled = true;
        }

        Transform PlainBucket()
        {
            Transform root = QuarryModels.Empty(QuarryContent.OreBucket, transform, Vector3.zero);
            HazardParts.Box(root, "Floor", new Vector3(0f, 0.06f, 0f), new Vector3(1.9f, 0.12f, 1.9f), QuarryModels.Rust);
            HazardParts.Box(root, "Back", new Vector3(-0.95f, 0.5f, 0f), new Vector3(0.1f, 1f, 2f), QuarryModels.Rust);
            HazardParts.Box(root, "Side", new Vector3(0f, 0.5f, -0.95f), new Vector3(1.9f, 1f, 0.1f), QuarryModels.Rust);
            HazardParts.Box(root, "Side", new Vector3(0f, 0.5f, 0.95f), new Vector3(1.9f, 1f, 0.1f), QuarryModels.Rust);
            HazardParts.Box(root, "Hanger", new Vector3(-0.95f, 1.8f, 0f), new Vector3(0.1f, 1.6f, 0.1f), HazardParts.Dark);
            HazardParts.Box(root, "Arm", new Vector3(-0.5f, 2.55f, 0f), new Vector3(1f, 0.1f, 0.1f), HazardParts.Dark);
            return root;
        }

        BucketPhase Lay(int i) => Lay(i, out _);

        BucketPhase Lay(int i, out float along)
        {
            BucketPhase phase = RopewayLoop.At(time + i * RopewayLoop.Every, out Vector3 at, out Vector3 way, out along);
            // hangs on the rope and sways a little, while it runs
            float sway = phase == BucketPhase.Down || phase == BucketPhase.Up ? Mathf.Sin((time + i) * 1.9f) * 1.6f : 0f;
            buckets[i].SetPositionAndRotation(at, Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, sway));
            return phase;
        }

        // Before the player moves.
        public void Tick(float dt, Health player)
        {
            // whoever dies on the way stays where he is
            if (over || rider != null && rider.IsDead)
                return;
            time = Mathf.Repeat(time + dt, RopewayLoop.Round);
            bool near = false;
            for (int i = 0; i < buckets.Length; i++)
            {
                BucketPhase phase = Lay(i, out float along);
                if (rider != null)
                {
                    if (i != ridden)
                        continue;
                    if (phase != BucketPhase.Docked && phase != BucketPhase.Down)
                    {
                        Leave();
                        continue;
                    }
                    Sit();
                    if (phase == BucketPhase.Down && Time.time >= nextSound)
                    {
                        nextSound = Time.time + 2.5f;
                        Audio.Sfx.Play(QuarrySounds.BucketRun, buckets[i].position, 0.6f);
                    }
                }
                else if (RopewayLoop.CanBoard(phase, along))
                    near |= Offer(i, player);
            }
            mustLeave &= near;
        }

        // True while the player is at this bucket.
        bool Offer(int i, Health player)
        {
            Vector3 d = player.transform.position - buckets[i].position;
            float reach = mustLeave ? BoardWithin * 1.7f : BoardWithin;
            if (d.x * d.x + d.z * d.z > reach * reach || !Storeys.Same(QuarryModels.Feet(player), buckets[i].position.y))
                return false;
            if (mustLeave || player.IsDead || ForestBodies.IsHeld(player.transform) || player.TryGetComponent(out DodgeAbility dodge) && dodge.IsDodging)
                return true;
            player.TryGetComponent(out controller);
            player.TryGetComponent(out weapon);
            // a menu is open
            if (controller != null && !controller.InputEnabled)
                return true;
            rider = player;
            ridden = i;
            nextSound = 0f;
            if (controller != null)
                controller.Carried = true;
            if (weapon != null)
                weapon.Fired += ShootDown;
            Audio.Sfx.Play(QuarrySounds.BucketDock, buckets[i].position);
            Sit();
            return true;
        }

        Vector3 Seat => buckets[ridden].position + Vector3.up * (FloorHeight + ForestBodies.Middle * rider.transform.lossyScale.y);

        // Once before and once after everybody moved: neither a roll nor a shove gets out of the bucket.
        public void Sit()
        {
            if (rider == null)
                return;
            if ((rider.transform.position - Seat).sqrMagnitude > LetGo * LetGo)
            {
                // somebody put him elsewhere (cheats): let him be there
                Release();
                return;
            }
            ForestBodies.Move(rider.transform, Seat);
        }

        void Release()
        {
            LetGoOfHim();
            rider = null;
            mustLeave = true;
        }

        // At the end: out on the open side of the bucket, or wherever there is room.
        void Leave()
        {
            Transform body = rider.transform;
            Release();
            Vector3 end = RopewayCourse.Point(RopewayCourse.Length), way = RopewayCourse.Way(RopewayCourse.Length);
            QuarryModels.PutDown(body, Beside(end, way));
            QuarryPuffs.Burst(end, 0.8f, QuarryPuffs.Dust, 6);
            Audio.Sfx.Play(QuarrySounds.BucketDock, end);
        }

        static Vector3 Beside(Vector3 end, Vector3 way)
        {
            var right = new Vector3(way.z, 0f, -way.x);
            for (int i = 0; i < 6; i++)
            {
                Vector3 to = end + (i % 3 == 0 ? right : i % 3 == 1 ? way : -right) * (i < 3 ? 1.9f : 3f);
                if (QuarryModels.Stand(to, 0.7f, out Vector3 at) && ForestBodies.HasRoom(at))
                    return at;
            }
            return QuarryModels.Stand(end, 5f, out Vector3 near) ? near : end;
        }

        // The raid is over: the buckets stand still, and whoever rides stays in his. Nobody falls out of the sky.
        public void Stop() => over = true;

        void OnDestroy()
        {
            if (rider != null)
                LetGoOfHim();
        }

        void LetGoOfHim()
        {
            if (controller != null)
                controller.Carried = false;
            if (weapon != null)
                weapon.Fired -= ShootDown;
        }

        // ---------- shots from above ----------

        // The weapon keeps to its storey (Storeys), so from up here its bullets fly over everybody. The bucket adds what is
        // missing: when the aim points at an enemy on another storey who is in plain view, and at nobody on the own one, the
        // same shot goes down to him as well. Enemies still only shoot at the bucket when it passes at their height.
        void ShootDown()
        {
            WeaponDefinition gun = weapon != null ? weapon.Weapon : null;
            if (gun == null || rider == null || rider.IsDead)
                return;
            Vector3 aim = weapon.AimDirection;
            aim.y = 0f;
            aim.Normalize();
            Vector3 muzzle = rider.transform.position + Vector3.up * 0.3f + aim * 0.6f;
            Health target = Below(aim, muzzle, gun.Range);
            if (target == null)
                return;
            float scale = GearEffects.Damage * (Save.GameSession.Current != null ? Save.GameSession.Current.Tree.DamageMultiplier : 1f);
            Vector3 way = (target.transform.position - muzzle).normalized;
            for (int i = 0; i < gun.Pellets; i++)
                Projectile.Spawn(gun, rider.Team, muzzle, Quaternion.AngleAxis(Random.Range(-0.5f, 0.5f) * gun.SpreadDegrees, Vector3.up) * way, rider.gameObject, scale);
        }

        Health Below(Vector3 aim, Vector3 muzzle, float range)
        {
            Health best = null;
            float nearest = range;
            var bodies = Health.Active;
            for (int i = 0; i < bodies.Count; i++)
            {
                Health body = bodies[i];
                if (body == null || body.IsDead || body.Team == rider.Team)
                    continue;
                Vector3 flat = body.transform.position - muzzle;
                flat.y = 0f;
                float far = flat.magnitude;
                if (far >= range || Vector3.Angle(aim, flat) > ShotCone || !InView(muzzle, body))
                    continue;
                // the weapon itself reaches this one
                if (Storeys.SameFeet(rider.transform, body.transform))
                    return null;
                if (far >= nearest)
                    continue;
                nearest = far;
                best = body;
            }
            return best;
        }

        static bool InView(Vector3 from, Health body) =>
            !Physics.Linecast(from, body.transform.position, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(body.transform);
    }
}
