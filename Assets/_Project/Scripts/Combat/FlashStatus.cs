using Dustline.Enemies;
using Dustline.Fx;
using UnityEngine;

namespace Dustline.Combat
{
    // A boss is not held by one gadget after another: current and flashes last a good deal shorter on him, and once he has
    // shaken one off nothing holds him for a while. Everybody else gets the full time, every time.
    public sealed class BossPoise : MonoBehaviour
    {
        public const float ImmuneSeconds = 10f;

        float freeUntil;

        // How long it holds him now, 0 = not at all. A moment of its own per throw, whatever else he was hit by.
        public static float Hold(float seconds, float factor, float now, ref float freeUntil)
        {
            if (seconds <= 0f || now < freeUntil)
                return 0f;
            seconds *= factor;
            freeUntil = now + seconds + ImmuneSeconds;
            return seconds;
        }

        // The seconds that are left of an effect on this body.
        public static float For(Health target, float seconds, float bossFactor)
        {
            if (target == null || !target.TryGetComponent(out RangedEnemy enemy) || enemy.Definition == null || enemy.Definition.Rank != EnemyRank.Boss)
                return seconds;
            if (!target.TryGetComponent(out BossPoise poise))
                poise = target.gameObject.AddComponent<BossPoise>();
            return Hold(seconds, bossFactor, Time.time, ref poise.freeUntil);
        }
    }

    // Blinded by a flashbang: first it stands there with its hands before its eyes, then it staggers about and neither sees
    // nor shoots until the time is up (RangedEnemy asks On).
    public sealed class FlashStatus : MonoBehaviour
    {
        public const float BossFactor = 0.3f;
        // the part of the time in which it does not even walk
        public const float FrozenShare = 0.4f;

        static readonly Color Dazzled = new Color(1f, 0.97f, 0.8f);

        float until;
        float nextSpark;

        public static bool On(GameObject body) => body != null && body.TryGetComponent(out FlashStatus flash) && Time.time < flash.until;

        public static void Apply(Health target, float seconds)
        {
            if (target == null || target.IsDead)
                return;
            seconds = BossPoise.For(target, seconds, BossFactor);
            if (seconds <= 0f)
                return;
            if (!target.TryGetComponent(out FlashStatus flash))
                flash = target.gameObject.AddComponent<FlashStatus>();
            flash.until = Mathf.Max(flash.until, Time.time + seconds);
            flash.enabled = true;
            KnockbackReceiver.Stun(target.gameObject, seconds * FrozenShare);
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
            nextSpark = Time.time + 0.35f;
            // small stars over the head, so the player sees who is blind
            float turn = Time.time * 5f;
            CombatFx.Twinkle(transform.position + new Vector3(Mathf.Cos(turn) * 0.35f, 1.1f * transform.lossyScale.y, Mathf.Sin(turn) * 0.35f), Dazzled);
        }
    }
}
