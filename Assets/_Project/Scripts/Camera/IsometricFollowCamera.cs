using UnityEngine;

namespace Dustline.CameraRig
{
    // Follows the target and keeps the offset the camera has in the scene.
    // Rotation and orthographic size stay as authored.
    public class IsometricFollowCamera : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] float smoothTime = 0.15f;

        // The view leans towards where the player looks, by this fraction of the view size.
        [SerializeField] float lookAhead = 0.28f;

        Vector3 offset;
        Vector3 velocity;
        readonly LookAhead ahead = new LookAhead();

        Camera cam;

        void Start()
        {
            cam = GetComponent<Camera>();
            if (target != null)
                offset = transform.position - target.position;
        }

        void LateUpdate()
        {
            if (target == null)
                return;

            transform.position = Vector3.SmoothDamp(transform.position, target.position + offset + ahead.Update(target, lookAhead * (cam != null ? cam.orthographicSize : 8f), Time.deltaTime), ref velocity, smoothTime);
        }
    }
}
