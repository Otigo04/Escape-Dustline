using Dustline.Enemies;
using UnityEngine;

namespace Dustline.Fx
{
    // A short shove when a bullet hits (added at runtime to enemies that are hit), or a throw from a blast. Works with the
    // CharacterController, next to the body's own movement, so walls stop it and nothing flies off the map.
    [RequireComponent(typeof(CharacterController))]
    public class KnockbackReceiver : MonoBehaviour
    {
        const float MaxSpeed = 7f;
        const float MaxThrow = 14f;
        public const float Damping = 12f;
        // a thrown body brakes softer, so the throw reads as a throw (about 2 m from the middle of a barrel)
        const float ThrowDamping = 6.5f;
        // above this speed the body is staggered: an enemy does not shoot or walk until it lands
        public const float StaggerSpeed = 3f;

        CharacterController controller;
        Vector3 velocity;
        bool thrown;
        float stunnedUntil;
        HitWeight.Share weight = HitWeight.Full;

        // thrown by a blast or stunned: an enemy neither walks nor shoots (RangedEnemy)
        public bool IsStaggered => Time.time < stunnedUntil || (thrown && velocity.sqrMagnitude > StaggerSpeed * StaggerSpeed);

        // Added on the first hit, when the tier of the enemy is settled.
        void Awake() => weight = HitWeight.Of(gameObject);

        public void Add(Vector3 impulse)
        {
            impulse *= weight.Bullet;
            impulse.y = 0f;
            velocity = Vector3.ClampMagnitude(velocity + impulse, Mathf.Max(MaxSpeed, thrown ? velocity.magnitude : 0f));
        }

        // A blast throws the body (flat), stronger than a bullet's shove.
        public void AddThrow(Vector3 impulse)
        {
            // a boss stands in the blast: it hurts him, but it does not break off what he is doing
            if (weight.Blast <= 0f)
                return;
            impulse *= weight.Blast;
            impulse.y = 0f;
            velocity = Vector3.ClampMagnitude(velocity + impulse, MaxThrow);
            thrown = true;
            enabled = true;
        }

        // Holds a body still for a while (Shock Grenade), see StunStatus.
        public static void Stun(GameObject body, float seconds)
        {
            if (body == null || !body.TryGetComponent(out CharacterController _))
                return;
            if (!body.TryGetComponent(out KnockbackReceiver receiver))
                receiver = body.AddComponent<KnockbackReceiver>();
            receiver.stunnedUntil = Mathf.Max(receiver.stunnedUntil, Time.time + seconds);
        }

        // Throws any body with a CharacterController (adds the receiver on first use). Bodies without one stay.
        public static void Throw(GameObject body, Vector3 impulse)
        {
            if (body == null || !body.TryGetComponent(out CharacterController cc) || !cc.enabled)
                return;
            if (!body.TryGetComponent(out KnockbackReceiver receiver))
                receiver = body.AddComponent<KnockbackReceiver>();
            receiver.AddThrow(impulse);
        }

        void Update()
        {
            if (velocity.sqrMagnitude < 0.01f)
            {
                velocity = Vector3.zero;
                thrown = false;
                return;
            }

            if (controller == null)
                controller = GetComponent<CharacterController>();
            if (controller != null && controller.enabled)
                controller.Move(velocity * Time.deltaTime);

            velocity *= Mathf.Exp(-(thrown ? ThrowDamping : Damping) * Time.deltaTime);
        }
    }
}
