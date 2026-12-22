using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Fx;
using Dustline.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Raid
{
    // The sled: whoever steps up to it at the top of the run sits on it and goes. The stick steers across the run and
    // brakes, a dodge jumps off at any time, braking to a stop gets off as well. Knocks enemies over. A new one stands at
    // the top 45 s after the last one left. Made and driven by ForestDirector.
    public sealed class SledRide : MonoBehaviour
    {
        public const float NewAfter = 45f;
        const float MountWithin = 1.3f, SeatHeight = 0.35f;
        const float HitReach = 1.35f, HitFrom = 4f, HitDamage = 45f;
        const float GetOffAfter = 0.35f;

        readonly HashSet<Health> struck = new HashSet<Health>();
        readonly RaycastHit[] hits = new RaycastHit[12];
        SledMotion motion;
        Transform sled;
        Health rider;
        PlayerController controller;
        PlayerWeapon weapon;
        DodgeAbility dodge;
        ParticleSystem spray;
        float left = float.NegativeInfinity;
        float nextSound;
        // has to step away first, so nobody is put on it again against his will
        bool mustLeave;

        public bool Riding => rider != null;
        // stands at the top and waits
        public bool Ready => !Riding && float.IsNegativeInfinity(left);

        public static SledRide Create(Transform parent)
        {
            var go = new GameObject("Sled Ride");
            go.transform.SetParent(parent, false);
            var made = go.AddComponent<SledRide>();
            made.sled = ForestModels.Make(ForestContent.Sled, go.transform, Vector3.zero, 0f);
            if (made.sled == null)
                made.sled = PlainSled(go.transform);
            made.spray = Enemies.AbilityFx.Puffs("Sled Spray", go.transform, false, ForestPuffs.Snow, 0.7f, 0.7f, 34f * Profile.GraphicsApplier.Knobs.ParticleDensity, 30);
            made.Place();
            return made;
        }

        static Transform PlainSled(Transform parent)
        {
            var root = new GameObject("Sled").transform;
            root.SetParent(parent, false);
            HazardParts.Box(root, "Seat", new Vector3(0f, 0.38f, 0f), new Vector3(0.75f, 0.08f, 1.8f), new Color(0.62f, 0.27f, 0.19f));
            HazardParts.Box(root, "Runner", new Vector3(-0.36f, 0.16f, 0f), new Vector3(0.07f, 0.32f, 2.1f), HazardParts.Dark);
            HazardParts.Box(root, "Runner", new Vector3(0.36f, 0.16f, 0f), new Vector3(0.07f, 0.32f, 2.1f), HazardParts.Dark);
            return root;
        }

        // Back at the top.
        void Place()
        {
            motion = default;
            left = float.NegativeInfinity;
            struck.Clear();
            Lay();
        }

        void Lay()
        {
            Vector2 at = motion.Position, way = SledCourse.Way(motion.At);
            sled.SetPositionAndRotation(new Vector3(at.x, 0.02f, at.y), Quaternion.LookRotation(new Vector3(way.x, 0f, way.y)));
        }

        // Before the player moves.
        public void Tick(float dt, Health player)
        {
            if (rider == null)
            {
                Wait(dt, player);
                return;
            }
            if (rider.IsDead)
            {
                Leave(false);
                return;
            }

            Vector2 way = SledCourse.Way(motion.At);
            Vector3 stick = controller != null ? controller.MoveDirection : Vector3.zero;
            motion.Tick(stick.x * way.x + stick.z * way.y, stick.x * way.y - stick.z * way.x, dt);
            Lay();
            Strike();
            if (Time.time >= nextSound && motion.Speed > 2f)
            {
                nextSound = Time.time + 1.4f;
                ForestSounds.Play("sled_ride", sled.position, 0.3f + 0.05f * motion.Speed, 1.2f);
            }
            // the roll starts from where he sits
            if (dodge != null && dodge.IsDodging)
                Leave(false);
            else if (motion.AtEnd || motion.Stopped > GetOffAfter || Blocked())
                Leave(true);
        }

        void Wait(float dt, Health player)
        {
            if (!Ready)
            {
                if (motion.Speed > 0f)
                {
                    motion.Slide(dt);
                    Lay();
                }
                Spray(motion.Speed > 3f);
                if (Time.time - left >= NewAfter)
                {
                    Place();
                    ForestPuffs.Burst(sled.position, 1f, ForestPuffs.Snow, 10);
                }
                return;
            }
            Vector3 d = player.transform.position - sled.position;
            float far = d.x * d.x + d.z * d.z;
            if (mustLeave)
            {
                mustLeave = far < MountWithin * MountWithin * 3f;
                return;
            }
            if (far > MountWithin * MountWithin || player.IsDead || ForestBodies.IsHeld(player.transform))
                return;
            if (player.TryGetComponent(out dodge) && dodge.IsDodging)
                return;
            player.TryGetComponent(out controller);
            player.TryGetComponent(out weapon);
            // a menu is open
            if (controller != null && !controller.InputEnabled)
                return;
            rider = player;
            ForestBodies.Seat(player.transform);
            ForestSounds.Play("sled_ride", sled.position, 0.8f);
            Spray(true);
        }

        void Spray(bool on)
        {
            if (spray.isEmitting == on)
                return;
            if (on)
                spray.Play();
            else
                spray.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        // Everybody in the way goes flying, once per ride.
        void Strike()
        {
            if (motion.Speed < HitFrom)
                return;
            Vector3 at = sled.position + sled.forward * 0.6f;
            var bodies = Health.Active;
            for (int i = bodies.Count - 1; i >= 0; i--)
            {
                if (i >= bodies.Count)
                    continue;
                Health body = bodies[i];
                if (body == null || body.IsDead || body.Team == rider.Team)
                    continue;
                Vector3 d = body.transform.position - at;
                d.y = 0f;
                if (d.sqrMagnitude > HitReach * HitReach || !struck.Add(body))
                    continue;
                float force = motion.Speed / SledMotion.Fastest;
                float side = Vector3.Dot(d, sled.right) < 0f ? -1f : 1f;
                body.TakeDamage(new DamageInfo(HitDamage * force, rider.Team, body.transform.position, rider.gameObject));
                if (body != null && !body.IsDead && !ForestBodies.IsBoss(body))
                    KnockbackReceiver.Throw(body.gameObject, (sled.forward + sled.right * (side * 1.2f)).normalized * (6f + 6f * force));
                ForestSounds.Play("sled_hit", at);
                ForestPuffs.Burst(at, 0.6f, ForestPuffs.Snow, 8, 1.5f);
                CombatFx.Shake(0.25f * force);
            }
        }

        // Something solid on the run that does not belong there.
        bool Blocked()
        {
            int count = Physics.SphereCastNonAlloc(sled.position + Vector3.up * 0.9f, 0.4f, sled.forward, hits, 0.9f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (hits[i].collider.GetComponentInParent<Health>() == null)
                    return true;
            return false;
        }

        // Gets off. aside: stands beside the sled then; otherwise he is on his way already (a dodge), or dead.
        void Leave(bool aside)
        {
            Health body = rider;
            rider = null;
            left = Time.time;
            mustLeave = true;
            if (aside)
                motion.Speed = 0f;
            Spray(false);
            ForestBodies.Seat(null);
            if (body == null)
                return;
            Vector3 at = aside && !body.IsDead ? Beside() : new Vector3(sled.position.x, 0f, sled.position.z);
            ForestBodies.Move(body.transform, at + Vector3.up * (ForestBodies.Middle * body.transform.lossyScale.y + 0.05f));
        }

        // A free place next to the sled: right, left, behind, then wherever one can walk, at last where it stands.
        Vector3 Beside()
        {
            Vector3 at = sled.position;
            at.y = 0f;
            for (int i = 0; i < 6; i++)
            {
                Vector3 to = at + (i % 3 == 0 ? sled.right : i % 3 == 1 ? -sled.right : sled.forward * -1.4f) * (i < 3 ? 1.1f : 1.9f);
                if (ForestBodies.HasRoom(to) && NavMesh.SamplePosition(to, out NavMeshHit near, 0.6f, NavMesh.AllAreas))
                    return new Vector3(near.position.x, 0f, near.position.z);
            }
            return NavMesh.SamplePosition(at, out NavMeshHit hit, 4f, NavMesh.AllAreas) ? new Vector3(hit.position.x, 0f, hit.position.z) : at;
        }

        // The raid is over: nobody sits on it any more.
        public void Stop()
        {
            if (rider != null)
                Leave(true);
            motion.Speed = 0f;
            Spray(false);
        }

        // After everybody moved, before the camera looks.
        public void Sit()
        {
            if (rider == null)
                return;
            Vector3 seat = sled.position - sled.forward * 0.45f + Vector3.up * (SeatHeight + ForestBodies.Middle * rider.transform.lossyScale.y);
            Vector3 here = rider.transform.position;
            if ((here - seat).sqrMagnitude > 16f)
            {
                // somebody put him elsewhere (cheats): let him be there
                Transform away = rider.transform;
                Leave(true);
                ForestBodies.Move(away, here);
                return;
            }
            ForestBodies.Move(rider.transform, seat);
            if (weapon == null || !weapon.IsAiming)
                rider.transform.rotation = sled.rotation;
            spray.transform.position = sled.position - sled.forward * 0.8f + Vector3.up * 0.1f;
        }
    }
}
