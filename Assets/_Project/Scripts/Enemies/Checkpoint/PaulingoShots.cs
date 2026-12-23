using System;
using Dustline.Combat;
using Dustline.Player;
using Dustline.Raid;
using UnityEngine;

namespace Dustline.Enemies
{
    // What of Paulingo's things the player shoots at. The weapon shoots level and at bodies, so a bottle in a hand, one in
    // the air, a line on the ground and a hydrant are out of its reach. Every shot that is fired is shown to him with the
    // direction of the thumb, before the help with aiming; what is meant is decided in PaulingoMath.
    public sealed class PaulingoShots
    {
        // no weapon is too short for the things on the plaza
        const float LeastRange = 14f, LineSeconds = 0.07f;

        readonly Func<Vector3, Vector3, float, Vector3?> hits;
        readonly LineRenderer tracer;
        Health player;
        PlayerWeapon weapon;
        float seenUntil;

        // hits: muzzle, aim, range; gives back where the shot ends, or nothing.
        public PaulingoShots(Transform owner, Func<Vector3, Vector3, float, Vector3?> hits)
        {
            this.hits = hits;
            tracer = AbilityFx.Line("Aimed Shot", owner, new Color(1f, 0.92f, 0.6f), 0.05f, 2);
        }

        public void Watch(Health who)
        {
            if (who == player)
                return;
            Release();
            player = who;
            if (player != null && player.TryGetComponent(out weapon))
                weapon.Fired += Fired;
        }

        public void Release()
        {
            if (weapon != null)
                weapon.Fired -= Fired;
            weapon = null;
            player = null;
        }

        public void Tick()
        {
            if (tracer != null && tracer.enabled && Time.time >= seenUntil)
                tracer.enabled = false;
        }

        void Fired()
        {
            WeaponDefinition gun = weapon != null ? weapon.Weapon : null;
            if (gun == null || player == null || player.IsDead)
                return;
            Vector3 aim = weapon.AimDirection;
            aim.y = 0f;
            if (aim.sqrMagnitude < 0.01f)
                return;
            aim.Normalize();
            Vector3 muzzle = player.transform.position + Vector3.up * 0.3f + aim * 0.6f;
            Vector3? end = hits(muzzle, aim, Mathf.Max(LeastRange, gun.Range * GearEffects.WeaponRange));
            if (end == null || tracer == null)
                return;
            tracer.SetPosition(0, muzzle);
            tracer.SetPosition(1, end.Value);
            tracer.enabled = true;
            seenUntil = Time.time + LineSeconds;
        }

        // Nothing solid in between. root: the thing itself does not count.
        public static bool Sees(Vector3 from, Vector3 at, Transform root) => BorderShots.InView(from, at, root);
    }
}
