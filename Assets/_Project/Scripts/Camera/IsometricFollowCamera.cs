using UnityEngine;

namespace Dustline.CameraRig
{
    // Follows the target and keeps the offset the camera has in the scene.
    // Rotation and orthographic size stay as authored.
    public class IsometricFollowCamera : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] float smoothTime = 0.15f;

        Vector3 offset;
        Vector3 velocity;

        void Start()
        {
            if (target != null)
                offset = transform.position - target.position;
        }

        void LateUpdate()
        {
            if (target == null)
                return;

            transform.position = Vector3.SmoothDamp(transform.position, target.position + offset, ref velocity, smoothTime);
        }
    }
}
