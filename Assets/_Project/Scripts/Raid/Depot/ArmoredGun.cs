using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;
using WarnMark = Dustline.Enemies.GroundMark;

namespace Dustline.Raid
{
    // The turret on the armored train. Fires only while the train stands: a red lane shows for a second where the shot
    // goes, then it goes there and nowhere else. It can be shot to pieces.
    public sealed class ArmoredGun : MonoBehaviour
    {
        public const float MaxHealth = 450f, AimSeconds = 1f, Every = 2.8f, Reach = 24f, Damage = 32f;
        const float LaneWidth = 1.3f;

        DepotCar car;
        HazardZone striker;
        Health health;
        WarnMark mark;
        Quaternion rest;
        Vector3 aim = Vector3.back;
        float firesAt = float.PositiveInfinity, nextAim, length;
        bool dead;

        public bool Active { get; set; }

        public static ArmoredGun Create(DepotCar car, HazardZone striker)
        {
            var gun = car.Root.gameObject.AddComponent<ArmoredGun>();
            gun.car = car;
            gun.striker = striker;
            gun.mark = WarnMark.Lane(AbilityFx.Danger);
            gun.rest = car.Turret != null ? Quaternion.Inverse(Quaternion.LookRotation(car.Root.forward)) * car.Turret.rotation : Quaternion.identity;
            gun.health = car.Root.gameObject.AddComponent<Health>();
            gun.health.Configure(Team.Enemy, MaxHealth);
            gun.health.Armor = ArmorClass.Heavy;
            gun.health.Died += gun.OnDied;
            car.Root.gameObject.AddComponent<EnemyHealthBar>().Height = 5f;
            return gun;
        }

        void OnDied(Health source)
        {
            dead = true;
            mark.Hide();
            CombatFx.BigExplosion(car.Position + Vector3.up * 4f, 3f, false);
            Audio.Sfx.Play("steam_burst", car.Position);
        }

        void Update()
        {
            RaidManager manager = RaidManager.Instance;
            Health player = manager != null && manager.State == RaidState.Running ? manager.Player : null;
            if (dead || !Active || player == null || player.IsDead)
            {
                mark.Hide();
                firesAt = float.PositiveInfinity;
                return;
            }

            if (float.IsPositiveInfinity(firesAt))
            {
                Vector3 to = player.transform.position - car.Position;
                to.y = 0f;
                if (to.sqrMagnitude > Reach * Reach || to.sqrMagnitude < 1f)
                    return;
                Turn(Vector3.RotateTowards(aim, to.normalized, 2.4f * Time.deltaTime, 0f));
                if (Time.time < nextAim || Vector3.Angle(aim, to) > 4f || !AbilityFx.OnScreen(car.Position))
                    return;
                // the shot starts at the side of the wagon, and walls stop it
                length = AbilityFx.FreeWay(Edge() + Vector3.up * 1.4f, aim, Reach, 0.3f);
                if (length < 2f)
                {
                    nextAim = Time.time + 0.5f;
                    return;
                }
                firesAt = Time.time + AimSeconds;
                Audio.Sfx.Play("press_lever", car.Position);
                return;
            }

            float left = firesAt - Time.time;
            mark.ShowLane(Edge(), aim, LaneWidth, length, 1f - Mathf.Clamp01(left / AimSeconds));
            if (left > 0f)
                return;
            firesAt = float.PositiveInfinity;
            nextAim = Time.time + Every - AimSeconds;
            mark.Hide();
            Fire(player);
        }

        // Where a line from the middle of the wagon leaves its box, along the ground.
        Vector3 Edge()
        {
            float x = Mathf.Abs(aim.x) > 0.001f ? car.HalfLength / Mathf.Abs(aim.x) : float.MaxValue;
            float z = Mathf.Abs(aim.z) > 0.001f ? DepotPlan.TrainWidth * 0.5f / Mathf.Abs(aim.z) : float.MaxValue;
            return car.Position + aim * (Mathf.Min(x, z) + 0.4f);
        }

        void Turn(Vector3 to)
        {
            aim = to;
            if (car.Turret != null)
                car.Turret.rotation = Quaternion.LookRotation(aim) * rest;
        }

        void Fire(Health player)
        {
            Vector3 from = Edge(), end = from + aim * length;
            CombatFx.Explosion(end + Vector3.up * 0.5f, 1.2f);
            Audio.Sfx.Play("press_slam", car.Position, 1f, 1.4f);
            NoiseBus.Emit(car.Position, 30f);
            Vector3 d = player.transform.position - from;
            d.y = 0f;
            float along = Vector3.Dot(d, aim), off = (d - aim * along).magnitude;
            if (along < 0f || along > length + 0.5f || off > LaneWidth * 0.5f + 0.4f)
                return;
            if (striker.Strike(player, Damage))
            {
                KnockbackReceiver.Throw(player.gameObject, aim * 7f);
                CombatFx.Shake(0.5f);
            }
        }

        void OnDestroy() => mark?.Destroy();
    }
}
