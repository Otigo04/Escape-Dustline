using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Combat
{
    // A body under current (Shock Grenade): it neither walks nor shoots (KnockbackReceiver.Stun) and its shield is down
    // (TankPlate and other plates ask On). Bosses shake it off sooner.
    public sealed class StunStatus : MonoBehaviour
    {
        public const float BossFactor = 0.4f;

        static readonly Color Current = new Color(0.37f, 0.89f, 1f);

        float until;
        float nextSpark;

        public static float SecondsFor(EnemyRank rank, float seconds) => rank == EnemyRank.Boss ? seconds * BossFactor : seconds;

        public static bool On(GameObject body) => body != null && body.TryGetComponent(out StunStatus stun) && Time.time < stun.until;

        public static void Apply(Health target, float seconds)
        {
            if (target == null || target.IsDead || seconds <= 0f)
                return;

            // a boss who has just shaken one off is not held again at once (BossPoise)
            seconds = BossPoise.For(target, seconds, BossFactor);
            if (seconds <= 0f)
                return;
            if (!target.TryGetComponent(out StunStatus stun))
                stun = target.gameObject.AddComponent<StunStatus>();
            stun.until = Mathf.Max(stun.until, Time.time + seconds);
            stun.enabled = true;
            KnockbackReceiver.Stun(target.gameObject, seconds);
        }

        void Update()
        {
            if (Time.time >= until)
            {
                enabled = false;
                return;
            }

            if (Time.time < nextSpark)
                return;
            nextSpark = Time.time + 0.14f;
            Vector3 at = transform.position;
            CombatFx.Arc(at + Random.insideUnitSphere * 0.6f, at + Random.insideUnitSphere * 0.6f + Vector3.up * 0.4f, Current);
        }
    }
}
