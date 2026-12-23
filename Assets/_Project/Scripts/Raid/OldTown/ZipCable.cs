using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Player;
using Dustline.World;
using UnityEngine;

namespace Dustline.Raid
{
    // Slide along a cable over the market, one way only. Whoever hangs on it may shoot, also at somebody below.
    public sealed class ZipCable : OldTownWay
    {
        const int Points = 20;
        const float CableWidth = 0.06f, PostBehind = 1.2f, TiedAt = 2.65f;

        readonly ZipMotion motion;

        public ZipCable(Transform parent, RoofThings things, Vector3 from, Vector3 to) : base(from, to, RoofJump.GapHalf, 0.35f)
        {
            motion = new ZipMotion(from, to);
            Vector3 way = OldTownPathsMath.Way(from, to);
            Vector3 first = Post(parent, things, from - way * PostBehind, way), last = Post(parent, things, to + way * PostBehind, -way);
            LineRenderer cable = AbilityFx.Line("Zip Cable", parent, HazardParts.Dark, CableWidth, Points + 2);
            cable.SetPosition(0, first);
            for (int i = 0; i < Points; i++)
                cable.SetPosition(i + 1, motion.Cable(motion.Length * i / (Points - 1)));
            cable.SetPosition(Points + 1, last);
            cable.enabled = true;
        }

        // The frame behind the place where one takes hold: its front (-z) looks along the cable. Returns where the cable is tied.
        static Vector3 Post(Transform parent, RoofThings things, Vector3 at, Vector3 way)
        {
            float yaw = OldTownModels.YawTo(way);
            Transform post = OldTownModels.Make(OldTownContent.ZipPost, parent, at, yaw);
            if (post == null)
            {
                post = QuarryModels.Empty(OldTownContent.ZipPost, parent, at, yaw);
                foreach (float x in new[] { -0.6f, 0.6f })
                    HazardParts.Box(post, "Post", new Vector3(x, TiedAt * 0.5f, 0f), new Vector3(0.13f, TiedAt, 0.13f), HazardParts.Dark);
                HazardParts.Box(post, "Beam", new Vector3(0f, TiedAt, 0f), new Vector3(1.4f, 0.14f, 0.14f), OldTownPathParts.Brass);
            }
            if (at.y > 1f)
                things.Add(post);
            OldTownPathParts.Rail(parent, "Zip Frame", at + way * 0.1f + Vector3.up * 1.3f, new Vector3(1.3f, 2.6f, 0.5f), yaw, true);
            return at + way * 0.12f + Vector3.up * TiedAt;
        }

        public override OldTownTravel Begin(Vector3 feet, Health player) =>
            OldTownPathParts.Landing(0f, From, To, out _) ? new Ride(this, feet) : null;

        sealed class Ride : OldTownTravel
        {
            const float ToHandle = 0.3f, SoundEvery = 2.4f;
            // how far beside the aim somebody below may stand (degrees)
            const float ShotCone = 12f;

            readonly ZipCable owner;
            readonly Vector3 start;
            float time, nextSound;
            Health rider;
            PlayerWeapon weapon;

            public Ride(ZipCable owner, Vector3 feet)
            {
                this.owner = owner;
                start = feet;
                Feet = feet;
            }

            public override void Begun(Health player)
            {
                rider = player;
                if (player.TryGetComponent(out weapon))
                    weapon.Fired += ShootDown;
            }

            public override void Over()
            {
                if (weapon != null)
                    weapon.Fired -= ShootDown;
                weapon = null;
            }

            public override OldTownTravel Fallen() => new OldTownFall(Feet);

            public override bool Advance(float dt)
            {
                time += dt;
                ZipMotion motion = owner.motion;
                float along = motion.Along(time);
                Vector3 at = motion.Feet(along);
                // from where he stood to the handle
                Feet = time < ToHandle ? at + (start - owner.From) * (1f - time / ToHandle) : at;
                if (time >= nextSound && time < motion.Seconds - 0.5f)
                {
                    nextSound = time + SoundEvery;
                    OldTownPathSounds.Play(OldTownPathSounds.Cable, Feet, 0.7f);
                }
                if (time < motion.Seconds)
                    return true;
                Feet = OldTownPathParts.Landing(0f, owner.From, owner.To, out Vector3 down) ? down : owner.To;
                OldTownPathSounds.Play(OldTownPathSounds.CableEnd, Feet);
                return false;
            }

            // The weapon keeps to its storey, so from up here its bullets fly over everybody. When the aim points at an enemy
            // on another storey in plain view, and at nobody on the own one, the same shot goes to him as well (OreRopeway).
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
}
