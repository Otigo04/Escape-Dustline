using UnityEngine;

namespace Dustline.Fx
{
    // A short shove when a bullet hits (added at runtime to enemies that are hit). Works with the CharacterController, next to
    // the enemy's own movement.
    [RequireComponent(typeof(CharacterController))]
    public class KnockbackReceiver : MonoBehaviour
    {
        const float MaxSpeed = 7f;
        const float Damping = 12f;

        CharacterController controller;
        Vector3 velocity;

        public void Add(Vector3 impulse)
        {
            impulse.y = 0f;
            velocity = Vector3.ClampMagnitude(velocity + impulse, MaxSpeed);
        }

        void Update()
        {
            if (velocity.sqrMagnitude < 0.01f)
            {
                velocity = Vector3.zero;
                return;
            }

            if (controller == null)
                controller = GetComponent<CharacterController>();
            if (controller != null && controller.enabled)
                controller.Move(velocity * Time.deltaTime);

            velocity *= Mathf.Exp(-Damping * Time.deltaTime);
        }
    }
}
