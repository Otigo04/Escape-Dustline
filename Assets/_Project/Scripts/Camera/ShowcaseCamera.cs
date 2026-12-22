using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dustline.CameraRig
{
    // Takes the main camera over for a promo shot: it glides sideways over the scene and zooms slowly in or out.
    // The follow camera is switched off while the shot runs and back on when it ends. Optionally hides the HUD
    // (screen-space canvases and UI Toolkit documents) so the clip shows only the world. Used by the Shorts recorder.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class ShowcaseCamera : MonoBehaviour
    {
        public static ShowcaseCamera Active { get; private set; }

        Camera cam;
        IsometricFollowCamera follow;
        readonly List<Canvas> hiddenCanvases = new List<Canvas>();
        readonly List<(VisualElement root, DisplayStyle display)> hiddenDocuments = new List<(VisualElement, DisplayStyle)>();
        Vector3 restorePos;
        Vector3 startPos;
        Vector3 pan;
        float sizeFrom, sizeTo, startSize, duration, elapsed;

        public bool Running => elapsed < duration;

        // pan: world units per second along the camera's screen right (x) and screen up projected on the ground (y).
        // sizeFrom/sizeTo: orthographic size at start and end (perspective cameras ignore it); 0 keeps the current size.
        // focus: ground point the shot starts centred on; null keeps the current view.
        public static ShowcaseCamera Begin(Vector2 pan, float sizeFrom, float sizeTo, float duration, bool hideHud,
            Vector3? focus = null)
        {
            Camera main = Camera.main;
            if (main == null)
            {
                Debug.LogWarning("ShowcaseCamera: no main camera.");
                return null;
            }

            if (Active != null)
                Active.End();

            ShowcaseCamera shot = main.gameObject.AddComponent<ShowcaseCamera>();
            shot.Setup(main, pan, sizeFrom, sizeTo, duration, hideHud, focus);
            return shot;
        }

        void Setup(Camera main, Vector2 panInput, float from, float to, float seconds, bool hideHud, Vector3? focus)
        {
            Active = this;
            cam = main;
            follow = GetComponent<IsometricFollowCamera>();
            if (follow != null)
                follow.enabled = false;

            Vector3 right = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
            Vector3 up = Vector3.ProjectOnPlane(transform.up, Vector3.up).normalized;
            pan = right * panInput.x + up * panInput.y;

            restorePos = transform.position;
            startPos = transform.position;
            if (focus.HasValue && GroundUnderCentre(out Vector3 centre))
                startPos += focus.Value - centre;
            transform.position = startPos;

            startSize = cam.orthographicSize;
            sizeFrom = from > 0f ? from : startSize;
            sizeTo = to > 0f ? to : sizeFrom;
            duration = Mathf.Max(0.1f, seconds);
            elapsed = 0f;

            if (hideHud)
                HideHud();
        }

        // Where the view's centre meets the ground plane through the focus height (y = 0 is close enough here).
        bool GroundUnderCentre(out Vector3 point)
        {
            Ray ray = new Ray(transform.position, transform.forward);
            var ground = new Plane(Vector3.up, Vector3.zero);
            if (ground.Raycast(ray, out float distance))
            {
                point = ray.GetPoint(distance);
                return true;
            }
            point = Vector3.zero;
            return false;
        }

        void HideHud()
        {
            foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
            {
                if (c.renderMode == RenderMode.WorldSpace || !c.enabled || !c.isRootCanvas)
                    continue;
                c.enabled = false;
                hiddenCanvases.Add(c);
            }

            foreach (UIDocument doc in FindObjectsByType<UIDocument>(FindObjectsInactive.Exclude))
            {
                VisualElement root = doc.rootVisualElement;
                if (root == null)
                    continue;
                hiddenDocuments.Add((root, root.style.display.value));
                root.style.display = DisplayStyle.None;
            }
        }

        void LateUpdate()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            // ease in and out so the zoom does not start or stop with a jolt
            float eased = t * t * (3f - 2f * t);
            transform.position = startPos + pan * Mathf.Min(elapsed, duration);
            if (cam.orthographic)
                cam.orthographicSize = Mathf.Lerp(sizeFrom, sizeTo, eased);
        }

        public void End()
        {
            if (Active == this)
                Active = null;
            transform.position = restorePos;
            if (follow != null)
                follow.enabled = true;
            if (cam != null)
                cam.orthographicSize = startSize;
            foreach (Canvas c in hiddenCanvases)
                if (c != null)
                    c.enabled = true;
            foreach ((VisualElement root, DisplayStyle display) in hiddenDocuments)
                if (root != null)
                    root.style.display = display;
            hiddenCanvases.Clear();
            hiddenDocuments.Clear();
            Destroy(this);
        }
    }
}
