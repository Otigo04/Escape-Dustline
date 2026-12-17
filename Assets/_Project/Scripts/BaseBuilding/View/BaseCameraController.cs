using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Dustline.BaseBuilding.View
{
    // Isometric camera for the base: drag to move, mouse wheel or pinch to zoom.
    // Same angle as the raid camera (pitch 50, yaw 45). The focus point stays near the plot.
    [RequireComponent(typeof(Camera))]
    public class BaseCameraController : MonoBehaviour
    {
        [SerializeField] float pitch = 50f;
        [SerializeField] float yaw = 45f;
        [SerializeField] float distance = 60f;
        [SerializeField] float startSize = 14.5f;
        [SerializeField] float minSize = 5f;
        [SerializeField] float maxSize = 18f;

        // How far past the plot edge the focus may go, in meters.
        [SerializeField] float margin = 3f;

        // View sizes (half the visible height in meters): close while walking, wide while building.
        [SerializeField] float followSize = 5.2f;
        [SerializeField] float buildSize = 13f;

        // While walking the view leans towards where the player looks, by this fraction of the view size.
        [SerializeField] float lookAhead = 0.26f;

        // Mouse wheel: change of the view size per notch, as a fraction.
        [SerializeField] float wheelZoomStep = 0.1f;

        Camera cam;
        Vector3 focus;
        Vector2 plotSize = new Vector2(32f, 32f);
        bool dragAllowed;
        Vector2 lastMousePosition;
        Transform followTarget;
        Vector3 followVelocity;
        float targetSize;
        float sizeVelocity;
        readonly Dustline.CameraRig.LookAhead ahead = new Dustline.CameraRig.LookAhead();

        // The ground point in the middle of the screen.
        public Vector3 Focus => focus;

        // Set by the placement tool while it drags an object, so the camera stays still.
        public bool InputBlocked { get; set; }

        // Returns true when the screen position is over UI. Set by the base screen.
        public Func<Vector2, bool> IsOverUi { get; set; }

        void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = Mathf.Clamp(startSize, minSize, maxSize);
            targetSize = cam.orthographicSize;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 200f;
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            focus = new Vector3(plotSize.x * 0.5f, 0f, plotSize.y * 0.5f);
            Apply();
        }

        // Tells the camera how big the plot is (in cells) and centers it.
        public void Configure(int plotWidth, int plotDepth)
        {
            plotSize = new Vector2(plotWidth, plotDepth);
            focus = new Vector3(plotWidth * 0.5f, 0f, plotDepth * 0.5f);
            Apply();
        }

        // Walking mode: the camera stays on the target and the player cannot drag it.
        public void Follow(Transform target)
        {
            followTarget = target;
            targetSize = followSize;
            if (target != null)
                followVelocity = Vector3.zero;
        }

        // Building mode: the camera is free again, zoomed out.
        public void Free()
        {
            followTarget = null;
            ahead.Reset();
            HasUserZoomed = false;
            targetSize = Mathf.Clamp(buildSize, minSize, maxSize);
            dragAllowed = false;
        }

        public bool IsFollowing => followTarget != null;

        void Update()
        {
            // glide to the wanted view size
            if (!Mathf.Approximately(cam.orthographicSize, targetSize) && (followTarget != null || !HasUserZoomed))
                cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, targetSize, ref sizeVelocity, 0.25f);

            if (followTarget != null)
            {
                Vector3 aheadOffset = ahead.Update(followTarget, lookAhead * cam.orthographicSize, Time.deltaTime);
                focus = Vector3.SmoothDamp(focus, new Vector3(followTarget.position.x + aheadOffset.x, 0f, followTarget.position.z + aheadOffset.z), ref followVelocity, 0.12f);
                Apply();
                return;
            }

            if (InputBlocked)
            {
                dragAllowed = false;
                return;
            }

            if (!HandleTouch())
                HandleMouse();
        }

        // ----- Touch -----

        // Returns true while at least one finger is down, so the mouse is ignored then.
        bool HandleTouch()
        {
            Touchscreen screen = Touchscreen.current;
            if (screen == null)
                return false;

            int count = 0;
            Vector2 firstPos = default, firstDelta = default, secondPos = default, secondDelta = default;
            bool began = false;

            foreach (var touch in screen.touches)
            {
                if (!touch.press.isPressed)
                    continue;

                if (count == 0)
                {
                    firstPos = touch.position.ReadValue();
                    firstDelta = touch.delta.ReadValue();
                    began = touch.press.wasPressedThisFrame;
                }
                else if (count == 1)
                {
                    secondPos = touch.position.ReadValue();
                    secondDelta = touch.delta.ReadValue();
                }

                count++;
            }

            if (count == 0)
            {
                dragAllowed = false;
                return false;
            }

            if (count == 1)
            {
                if (began)
                    dragAllowed = !IsPointerOverUi(firstPos);

                if (dragAllowed)
                    Pan(firstPos - firstDelta, firstPos);

                return true;
            }

            // Two fingers: pinch to zoom and move with the middle point.
            Vector2 previousFirst = firstPos - firstDelta;
            Vector2 previousSecond = secondPos - secondDelta;
            float previousDistance = Vector2.Distance(previousFirst, previousSecond);
            float currentDistance = Vector2.Distance(firstPos, secondPos);

            if (previousDistance > 1f && currentDistance > 1f)
                Zoom(previousDistance / currentDistance);

            Pan((previousFirst + previousSecond) * 0.5f, (firstPos + secondPos) * 0.5f);
            dragAllowed = false;
            return true;
        }

        // ----- Mouse -----

        void HandleMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
                return;

            Vector2 position = mouse.position.ReadValue();

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f && !IsPointerOverUi(position))
                Zoom(1f - Mathf.Sign(scroll) * wheelZoomStep);

            if (mouse.leftButton.wasPressedThisFrame)
            {
                dragAllowed = !IsPointerOverUi(position);
                lastMousePosition = position;
            }

            if (!mouse.leftButton.isPressed)
            {
                dragAllowed = false;
                return;
            }

            // The previous position is tracked here instead of using mouse.delta, which is not always filled.
            if (dragAllowed)
                Pan(lastMousePosition, position);

            lastMousePosition = position;
        }

        // ----- Movement -----

        // Moves the focus so the ground point under "from" ends up under "to".
        void Pan(Vector2 from, Vector2 to)
        {
            if (from == to)
                return;

            if (!TryGroundPoint(from, out Vector3 fromPoint) || !TryGroundPoint(to, out Vector3 toPoint))
                return;

            focus += fromPoint - toPoint;
            Apply();
        }

        bool HasUserZoomed;

        void Zoom(float factor)
        {
            HasUserZoomed = true;
            targetSize = cam.orthographicSize = Mathf.Clamp(cam.orthographicSize * factor, minSize, maxSize);
            Apply();
        }

        bool TryGroundPoint(Vector2 screenPosition, out Vector3 point)
        {
            Ray ray = cam.ScreenPointToRay(screenPosition);
            var ground = new Plane(Vector3.up, Vector3.zero);
            if (ground.Raycast(ray, out float enter))
            {
                point = ray.GetPoint(enter);
                return true;
            }

            point = default;
            return false;
        }

        public bool IsPointerOverUi(Vector2 screenPosition) => IsOverUi != null && IsOverUi(screenPosition);

        void Apply()
        {
            focus.x = Mathf.Clamp(focus.x, -margin, plotSize.x + margin);
            focus.z = Mathf.Clamp(focus.z, -margin, plotSize.y + margin);
            transform.position = focus - transform.forward * distance;
        }
    }
}
