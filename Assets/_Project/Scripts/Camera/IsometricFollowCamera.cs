using UnityEngine;

namespace Dustline.CameraRig
{
    // Follows the target and keeps the offset the camera has in the scene.
    // Rotation and orthographic size stay as authored.
    public class IsometricFollowCamera : MonoBehaviour
    {
        [SerializeField] Transform target;
        [SerializeField] float smoothTime = 0.10f;

        // While the player aims or shoots, the view leans a little that way (fraction of the view size).
        // Kept small on purpose: a camera that moves a lot is tiring to look at.
        [SerializeField] float lookAhead = 0.07f;

        Vector3 offset;
        Vector3 velocity;
        readonly LookAhead ahead = new LookAhead();

        Camera cam;
        Dustline.Player.PlayerWeapon weapon;

        void Start()
        {
            cam = GetComponent<Camera>();
            if (target != null)
                weapon = target.GetComponentInParent<Dustline.Player.PlayerWeapon>();
            if (target != null)
                offset = transform.position - target.position;
            // whatever covers the player turns see-through
            if (target != null && GetComponent<OcclusionFader>() == null)
                gameObject.AddComponent<OcclusionFader>().Init(target);
        }

        void LateUpdate()
        {
            if (target == null)
                return;

            Vector3 aim = weapon != null && weapon.IsAiming ? weapon.AimDirection : Vector3.zero;
            Vector3 lean = ahead.Update(aim, lookAhead * (cam != null ? cam.orthographicSize : 8f), Time.deltaTime);
            transform.position = Vector3.SmoothDamp(transform.position, target.position + offset + lean, ref velocity, smoothTime);
        }
    }
}
