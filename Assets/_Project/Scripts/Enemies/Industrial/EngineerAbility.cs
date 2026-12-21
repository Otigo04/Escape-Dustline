using Dustline.Combat;
using UnityEngine;

namespace Dustline.Enemies
{
    // The Engineer kneels down once in a fight and sets up a turret in front of him. Hit hard enough while he builds
    // (a blast) he has to start again; when he falls the turret stops.
    public class EngineerAbility : EnemyAbility
    {
        [SerializeField, Min(0.1f)] float buildSeconds = 1.2f;
        [SerializeField, Min(1f)] float range = 12f;
        [SerializeField] WeaponDefinition turretWeapon;
        [SerializeField] GameObject turretModel;

        const float Ahead = 1.5f;

        MiniTurret turret;
        bool built;
        float nextTry;

        protected override bool Act(Health target, float distance, bool clearShot, float dt)
        {
            if (built || turretWeapon == null)
                return false;

            if (!Busy)
            {
                if (Time.time < nextTry || distance > range || !clearShot || !AbilityFx.OnScreen(transform.position))
                    return false;
                Vector3 facing = DirectionTo(target.transform.position);
                // room for it in front of him, not inside a crate
                if (AbilityFx.FreeWay(transform.position, facing, Ahead + 0.5f, 0.35f) < Ahead + 0.4f)
                {
                    nextTry = Time.time + 0.5f;
                    return false;
                }

                Busy = true;
                Vector3 ground = AbilityFx.GroundUnder(transform) + facing * Ahead;
                turret = MiniTurret.Place(Self, turretWeapon, turretModel, ground, facing, buildSeconds);
                AbilityFx.Shout(Self, "Turret going up!", AbilityFx.Order);
            }

            Hold(target.transform.position, 0.3f, dt);
            // ready, or shot before it was: he does not have a second one
            if (turret == null || turret.IsGone || turret.IsReady)
            {
                built = true;
                Busy = false;
            }
            return true;
        }

        protected override void Interrupt()
        {
            if (turret != null && !turret.IsReady)
                turret.ShutDown(0f);
            nextTry = Time.time + 2f;
        }

        protected override void Dead()
        {
            if (turret != null)
                turret.ShutDown(1f);
        }
    }
}
