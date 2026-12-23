using UnityEngine;

namespace Dustline.CameraRig
{
    // Follows the target and keeps the offset the camera has in the scene.
    // The rotation stays as authored. Pinching (or the mouse wheel) zooms, a scope allows a wider view (RaidView); the size is
    // kept in the settings.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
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
        float sizeVelocity;

        public static IsometricFollowCamera Current { get; private set; }

        // The HUD says where a pinch may not start and lets go of its sticks while one runs.
        public PinchZoom Pinch { get; } = new PinchZoom();

        void OnEnable() => Current = this;

        void OnDisable()
        {
            if (Current == this)
                Current = null;
        }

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
            if (cam != null && cam.orthographic)
                cam.orthographicSize = Wanted(1f);
        }

        // The view size the player wants, after this frame's zoom.
        static float Wanted(float factor)
        {
            Save.GameState state = Save.GameSession.Current;
            if (state == null)
                return RaidView.Normal;
            float scope = Raid.GearEffects.Now.View;
            if (!Mathf.Approximately(factor, 1f))
                state.Settings.raidView = RaidView.Clamp(RaidView.Clamp(state.Settings.raidView, scope) * factor, scope);
            return RaidView.Clamp(state.Settings.raidView, scope);
        }

        void LateUpdate()
        {
            if (target == null)
                return;

            float back = 0f;
            if (cam != null && cam.orthographic)
            {
                cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, Wanted(Pinch.Read()), ref sizeVelocity, 0.1f);
                back = RaidView.StepBack(cam.orthographicSize);
            }

            Vector3 aim = weapon != null && weapon.IsAiming ? weapon.AimDirection : Vector3.zero;
            Vector3 lean = ahead.Update(aim, lookAhead * (cam != null ? cam.orthographicSize : 8f), Time.deltaTime);
            transform.position = Vector3.SmoothDamp(transform.position, target.position + offset + lean - transform.forward * back, ref velocity, smoothTime);
        }
    }
}
