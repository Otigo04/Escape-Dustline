using Dustline.Combat;
using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Raid
{
    // Bodies that cannot walk as they like: in a trap, in the water, on the sled, or slow with wet boots. Asked by
    // PlayerController and RangedEnemy before every step; 1 (as fast as ever) on every other map.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ForestBodies
    {
        // the middle of a body above its feet, at scale 1
        public const float Middle = 1.1f;

        static readonly BodyHolds holds = new BodyHolds();
        // sits on the sled
        static Transform rider;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            holds.Clear();
            rider = null;
        }

        public static float SpeedOf(Transform body)
        {
            if (rider != null && ReferenceEquals(rider, body))
                return 0f;
            return holds.Count == 0 ? 1f : holds.Speed(body, Time.time);
        }

        public static bool IsHeld(Transform body) => holds.IsHeld(body, Time.time);

        public static bool CanHold(Transform body) => !ReferenceEquals(rider, body) && holds.CanHold(body, Time.time);

        public static bool Hold(Transform body, Vector3 at, float seconds) => CanHold(body) && holds.Hold(body, at, seconds, Time.time);

        public static void Slow(Transform body, float factor, float seconds) => holds.Slow(body, factor, seconds, Time.time);

        public static void Free(Transform body) => holds.Free(body);

        public static void Seat(Transform body) => rider = body;

        // After everybody moved: who is held is where he is held. A dodge or a shove does not get out either.
        public static void Pin()
        {
            float now = Time.time;
            for (int i = holds.Count - 1; i >= 0; i--)
            {
                BodyHolds.Entry entry = holds[i];
                var body = entry.Body as Transform;
                if (body == null)
                    holds.Free(entry.Body);
                else if (now < entry.HeldUntil && (body.position - entry.At).sqrMagnitude > 0.0001f)
                    Move(body, entry.At);
            }
            holds.Tidy(now);
        }

        public static void Move(Transform body, Vector3 to)
        {
            body.TryGetComponent(out CharacterController controller);
            bool on = controller != null && controller.enabled;
            if (on)
                controller.enabled = false;
            body.position = to;
            if (on)
                controller.enabled = true;
        }

        public static bool IsBoss(Health body) =>
            body.TryGetComponent(out RangedEnemy enemy) && enemy.Definition != null && enemy.Definition.Rank == EnemyRank.Boss;

        // Goes about its day: these know the forest and tread on nothing bad. Wolves only when nobody is there to see it.
        public static bool KnowsTheWay(Health body)
        {
            if (body.Team == Team.Player)
                return false;
            if (body.TryGetComponent(out RangedEnemy enemy))
                return enemy.Asleep || enemy.Mind != null && enemy.Mind.IsIdle;
            RaidManager manager = RaidManager.Instance;
            return manager == null || manager.Player == null || (manager.Player.transform.position - body.transform.position).sqrMagnitude > 25f * 25f;
        }

        // The forest hurts somebody. When it kills an enemy the player was near enough to lure, the kill is his.
        public static bool Hurt(Health body, float amount, GameObject forest, bool byPlayer)
        {
            if (body == null || body.IsDead || IsBoss(body))
                return false;
            Team side = body.Team == Team.Enemy ? Team.Player : Team.Enemy;
            GameObject source = byPlayer && body.Current <= amount * 1.5f ? null : forest;
            return body.TakeDamage(new DamageInfo(amount, side, body.transform.position, source));
        }

        // Is there room to stand for a body here (y: its feet)?
        public static bool HasRoom(Vector3 ground)
        {
            int count = Physics.OverlapCapsuleNonAlloc(ground + Vector3.up * 0.55f, ground + Vector3.up * 1.7f, 0.36f, near, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (near[i].GetComponentInParent<Health>() == null)
                    return false;
            return true;
        }

        static readonly Collider[] near = new Collider[8];
    }
}
