using Dustline.Combat;
using Dustline.Player;
using UnityEngine;

namespace Dustline.Enemies
{
    // The player in the hand of The Bullnuss, and then in the air. Moves the CharacterController, so walls and columns stop
    // him whatever was planned, and he comes down on the height he left.
    [RequireComponent(typeof(CharacterController))]
    public sealed class BullnussToss : MonoBehaviour
    {
        CharacterController body;
        PlayerController player;
        Health health;
        Vector3 way;
        float start, seconds, height, high;
        bool flies;

        public bool Active { get; private set; }

        // Takes hold of somebody. Null: there is no player to hold (another boss, a dummy) or something carries him already.
        public static BullnussToss Grab(Health victim)
        {
            if (victim == null || !victim.TryGetComponent(out PlayerController player) || player.Carried || !victim.TryGetComponent(out CharacterController body) || !body.enabled)
                return null;
            if (!victim.TryGetComponent(out BullnussToss toss))
                toss = victim.gameObject.AddComponent<BullnussToss>();
            toss.body = body;
            toss.player = player;
            toss.health = victim;
            toss.flies = false;
            toss.high = 0f;
            toss.Active = toss.enabled = true;
            player.Carried = true;
            return toss;
        }

        // In his fist, a little off the ground.
        public void Hold(Vector3 at, float dt)
        {
            if (!Active || flies)
                return;
            Vector3 to = at - transform.position;
            to.y = 0f;
            body.Move(Vector3.ClampMagnitude(to, 9f * dt) + Vector3.up * Lift(Mathf.MoveTowards(high, 0.6f, 3f * dt)));
        }

        public void Throw(Vector3 flatWay, float duration, float arc)
        {
            if (!Active)
                return;
            way = flatWay;
            seconds = Mathf.Max(0.1f, duration);
            height = arc;
            start = Time.time;
            flies = true;
        }

        float Lift(float now)
        {
            float step = now - high;
            high = now;
            return step;
        }

        void Update()
        {
            if (!Active)
            {
                enabled = false;
                return;
            }
            if (health.IsDead)
            {
                LetGo();
                return;
            }
            if (!flies)
                return;
            float age = Time.time - start, gone = Mathf.Clamp01(age / seconds), before = Mathf.Clamp01((age - Time.deltaTime) / seconds);
            float from = 0.6f * (1f - gone);
            body.Move(way * (gone - before) + Vector3.up * Lift(from + height * 4f * gone * (1f - gone)));
            if (gone >= 1f)
                LetGo();
        }

        public void LetGo()
        {
            if (Active && player != null)
                player.Carried = false;
            Active = flies = false;
        }

        void OnDisable() => LetGo();
    }
}
